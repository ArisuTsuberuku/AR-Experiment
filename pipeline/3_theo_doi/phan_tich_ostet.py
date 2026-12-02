"""Phân tích vật lí thí nghiệm Tác dụng từ / La bàn tang (Oersted) từ video đồng bộ.

Đầu vào:
  - work/dong-bo/ostet/tren.mp4  (nhìn thẳng xuống mặt la bàn 0-90-0-90, 945 khung @ 30 fps)
  - work/dong-bo/ostet/truoc.mp4 (màn hình LED 2 dòng U đỏ / I xanh dương trên nguồn DC KHST)

Chạy (từ gốc repo):
  python pipeline/3_theo_doi/phan_tich_ostet.py
"""
import csv
import json
import math
import sys
from pathlib import Path

import cv2
import matplotlib
matplotlib.use("Agg")
import matplotlib.pyplot as plt
import numpy as np

sys.stdout.reconfigure(encoding="utf-8")

GOC = Path(__file__).resolve().parents[2]
DIR_SYNC = GOC / "work" / "dong-bo" / "ostet"
OUT_DIR = GOC / "work" / "phan-tich" / "ostet"

MU_0 = 4e-7 * math.pi
R_VONG_M_EST = 0.095
N_VONG_EST = 200


def smooth_1d(arr: np.ndarray, win: int = 9) -> np.ndarray:
    pad = win // 2
    ext = np.pad(arr, (pad, pad), mode="edge")
    return np.convolve(ext, np.ones(win) / win, mode="valid")


def median_1d(arr: np.ndarray, win: int = 7) -> np.ndarray:
    pad = win // 2
    ext = np.pad(arr, (pad, pad), mode="edge")
    out = np.empty_like(arr)
    for i in range(len(arr)):
        out[i] = np.median(ext[i : i + win])
    return out


def interp_occluded(vals: np.ndarray, occ: np.ndarray) -> np.ndarray:
    idx = np.arange(len(vals))
    good = (~occ) & np.isfinite(vals)
    if np.sum(good) < 2:
        return np.nan_to_num(vals, nan=0.0)
    return np.interp(idx, idx[good], vals[good])


def _read_frames(vid_path: Path):
    cap = cv2.VideoCapture(str(vid_path))
    fps = cap.get(cv2.CAP_PROP_FPS) or 30.0
    frames = []
    while True:
        ok, fr = cap.read()
        if not ok:
            break
        frames.append(fr)
    cap.release()
    if not frames:
        raise RuntimeError(f"Không đọc được khung hình nào từ {vid_path}")
    return fps, frames


def track_compass(vid_path: Path):
    fps, frames = _read_frames(vid_path)
    n = len(frames)

    cx0, cy0, Rc = 713, 369, 95
    f0 = cv2.cvtColor(frames[30], cv2.COLOR_BGR2GRAY)
    tpl = f0[cy0 - Rc : cy0 + Rc + 1, cx0 - Rc : cx0 + Rc + 1].copy()
    yy, xx = np.ogrid[-Rc : Rc + 1, -Rc : Rc + 1]
    rr = np.sqrt(xx ** 2 + yy ** 2)
    ecc_mask = ((rr >= 48) & (rr <= 76) & ((yy < -22) | (yy > 28))).astype(np.uint8) * 255
    criteria = (cv2.TERM_CRITERIA_EPS | cv2.TERM_CRITERIA_COUNT, 25, 1e-3)

    # 1) Khớp dịch thô mọi khung + tinh chỉnh ECC Euclidean mỗi 5 khung
    grays = [cv2.cvtColor(fr, cv2.COLOR_BGR2GRAY) for fr in frames]
    x0, y0 = cx0 - Rc - 35, cy0 - Rc - 45
    x1, y1 = cx0 + Rc + 35, cy0 + Rc + 55
    cx_coarse = np.zeros(n, dtype=np.float64)
    cy_coarse = np.zeros(n, dtype=np.float64)
    for i, g in enumerate(grays):
        res = cv2.matchTemplate(g[y0:y1, x0:x1], tpl, cv2.TM_CCORR_NORMED, mask=ecc_mask)
        _, _, _, ml = cv2.minMaxLoc(res)
        cx_coarse[i] = x0 + ml[0] + Rc
        cy_coarse[i] = y0 + ml[1] + Rc

    key_idx = list(range(0, n, 5))
    if key_idx[-1] != n - 1:
        key_idx.append(n - 1)
    gx_key = np.zeros(len(key_idx), dtype=np.float64)
    gy_key = np.zeros(len(key_idx), dtype=np.float64)
    th_key = np.zeros(len(key_idx), dtype=np.float64)
    for k_i, fi in enumerate(key_idx):
        cxi, cyi = int(cx_coarse[fi]), int(cy_coarse[fi])
        pg = grays[fi][cyi - Rc : cyi + Rc + 1, cxi - Rc : cxi + Rc + 1]
        warp = np.eye(2, 3, dtype=np.float32)
        try:
            cv2.findTransformECC(tpl, pg, warp, cv2.MOTION_EUCLIDEAN, criteria, ecc_mask, 1)
            th_key[k_i] = math.atan2(float(warp[1, 0]), float(warp[0, 0]))
            gx_key[k_i] = cxi - Rc + float(warp[0, 2])
            gy_key[k_i] = cyi - Rc + float(warp[1, 2])
        except cv2.error:
            th_key[k_i] = 0.0
            gx_key[k_i] = cxi - Rc
            gy_key[k_i] = cyi - Rc

    th_unwrapped = np.unwrap(th_key)
    all_idx = np.arange(n, dtype=np.float64)
    gx_all = np.interp(all_idx, key_idx, gx_key)
    gy_all = np.interp(all_idx, key_idx, gy_key)
    th_all = np.interp(all_idx, key_idx, th_unwrapped)

    size_patch = (2 * Rc + 1, 2 * Rc + 1)
    aligned_g = np.zeros((n, 2 * Rc + 1, 2 * Rc + 1), dtype=np.float32)
    aligned_bgr = np.zeros((n, 2 * Rc + 1, 2 * Rc + 1, 3), dtype=np.float32)
    for i in range(n):
        c, s = math.cos(th_all[i]), math.sin(th_all[i])
        M = np.float32([[c, -s, gx_all[i]], [s, c, gy_all[i]]])
        aligned_g[i] = cv2.warpAffine(grays[i].astype(np.float32), M, size_patch, flags=cv2.INTER_LINEAR + cv2.WARP_INVERSE_MAP)
        aligned_bgr[i] = cv2.warpAffine(frames[i].astype(np.float32), M, size_patch, flags=cv2.INTER_LINEAR + cv2.WARP_INVERSE_MAP)

    # Chuẩn hoá độ sáng theo vòng trắng trong mặt số
    dm = (rr >= 22) & (rr <= 44) & ((yy < -22) | (yy > 28))
    ref_med = float(np.median(aligned_g[30, dm]))
    for i in range(n):
        m = float(np.median(aligned_g[i, dm]))
        if m > 10.0:
            aligned_g[i] *= ref_med / m

    # 2) Tự động hiệu chuẩn tâm giao chữ thập (px, py) và góc vạch 0-0 a0
    bg_med = np.median(aligned_g[30::15], axis=0)
    rs_cal = np.linspace(22.0, 46.0, 25)
    best_p, best_s = (Rc, Rc), -1e9
    for px_c in range(Rc - 6, Rc + 7):
        for py_c in range(Rc - 6, Rc + 9):
            s = 0.0
            for a_deg in (6.0, 51.0, -39.0):
                rad = math.radians(a_deg)
                ux, uy = -math.sin(rad), -math.cos(rad)
                nx, ny = -uy, ux
                for sgn in (1.0, -1.0):
                    xs = np.round(px_c + sgn * rs_cal * ux).astype(int)
                    ys = np.round(py_c + sgn * rs_cal * uy).astype(int)
                    keep = (ys < Rc - 14) | (ys > Rc + 26)
                    if np.sum(keep) >= 8:
                        c_val = bg_med[ys[keep], xs[keep]]
                        l_val = bg_med[
                            np.round(py_c + sgn * rs_cal[keep] * uy + 3.0 * ny).astype(int),
                            np.round(px_c + sgn * rs_cal[keep] * ux + 3.0 * nx).astype(int),
                        ]
                        r_val = bg_med[
                            np.round(py_c + sgn * rs_cal[keep] * uy - 3.0 * ny).astype(int),
                            np.round(px_c + sgn * rs_cal[keep] * ux - 3.0 * nx).astype(int),
                        ]
                        s += float(np.mean(0.5 * (l_val + r_val) - c_val))
            if s > best_s:
                best_s = s
                best_p = (px_c, py_c)
    px, py = best_p

    a0_grid = np.linspace(-5.0, 15.0, 201)
    a0_sc = []
    rs_a0 = np.linspace(20.0, 48.0, 29)
    for a_deg in a0_grid:
        rad = math.radians(a_deg)
        ux, uy = -math.sin(rad), -math.cos(rad)
        nx, ny = -uy, ux
        vals = []
        for sgn in (1.0, -1.0):
            xs = np.round(px + sgn * rs_a0 * ux).astype(int)
            ys = np.round(py + sgn * rs_a0 * uy).astype(int)
            keep = (ys < py - 14) | (ys > py + 26)
            if np.sum(keep) >= 8:
                c_val = bg_med[ys[keep], xs[keep]]
                l_val = bg_med[
                    np.round(py + sgn * rs_a0[keep] * uy + 3.0 * ny).astype(int),
                    np.round(px + sgn * rs_a0[keep] * ux + 3.0 * nx).astype(int),
                ]
                r_val = bg_med[
                    np.round(py + sgn * rs_a0[keep] * uy - 3.0 * ny).astype(int),
                    np.round(px + sgn * rs_a0[keep] * ux - 3.0 * nx).astype(int),
                ]
                vals.append(float(np.mean(0.5 * (l_val + r_val) - c_val)))
        a0_sc.append(float(np.mean(vals)) if vals else 0.0)
    a0_exact = float(a0_grid[int(np.argmax(a0_sc))])

    # Dải cuộn dây đồng từ aligned_bgr[30] quanh (px, py)
    ab0 = aligned_bgr[30]
    sub_c = ab0[py - 25 : py + 35, px - 55 : px + 55]
    cop = (sub_c[:, :, 2] - sub_c[:, :, 0] > 28) & (sub_c[:, :, 2] > 60)
    ci = np.where(np.mean(cop, axis=1) > 0.35)[0]
    y_top = (py - 25 + int(ci[0]) - 2) if len(ci) >= 5 else (py - 14)
    y_bot = (py - 25 + int(ci[-1]) + 2) if len(ci) >= 5 else (py + 18)

    # 3) Nền sạch đầu đỏ (t=0.5..3.0s lúc đầu đỏ ẩn sau cuộn dây) & hồ sơ tĩnh 1D kim chỉ
    lo_slice_b = aligned_bgr[15 : min(n, 90) : 5]
    r_exc = lambda ab: ab[..., 2] - 0.5 * (ab[..., 0] + ab[..., 1])
    bg_r = np.median(r_exc(lo_slice_b), axis=0)

    # 4) Tính điểm 2 chế độ trên lưới alpha [0..82] bước 0.5°
    alphas = np.linspace(0.0, 82.0, 165)
    r_long = np.linspace(18.0, 48.0, 31)
    r_red = np.linspace(18.0, 32.0, 15)
    H_p, W_p = aligned_g.shape[1], aligned_g.shape[2]

    def _clip_xy(xs, ys):
        return np.clip(xs, 0, W_p - 1), np.clip(ys, 0, H_p - 1)

    def _raw_prof(ag):
        sc = np.zeros(len(alphas), dtype=np.float64)
        for j, alp in enumerate(alphas):
            rad = math.radians(a0_exact + alp)
            ux, uy = -math.sin(rad), -math.cos(rad)
            nx, ny = -uy, ux
            vals = []
            for sgn in (1.0, -1.0):
                xs = np.round(px + sgn * r_long * ux).astype(int)
                ys = np.round(py + sgn * r_long * uy).astype(int)
                keep = (ys < y_top - 4) | (ys > y_bot + 4)
                if np.sum(keep) >= 8:
                    xk, yk = _clip_xy(xs[keep], ys[keep])
                    xl, yl = _clip_xy(
                        np.round(px + sgn * r_long[keep] * ux + 3.0 * nx).astype(int),
                        np.round(py + sgn * r_long[keep] * uy + 3.0 * ny).astype(int),
                    )
                    xr, yr = _clip_xy(
                        np.round(px + sgn * r_long[keep] * ux - 3.0 * nx).astype(int),
                        np.round(py + sgn * r_long[keep] * uy - 3.0 * ny).astype(int),
                    )
                    vals.append(float(np.mean(0.5 * (ag[yl, xl] + ag[yr, xr]) - ag[yk, xk])))
            sc[j] = float(np.mean(vals)) if vals else 0.0
        return sc

    rest_indices = [k for k in range(20, min(n, 85), 10)]
    base_prof = np.median([_raw_prof(aligned_g[k]) for k in rest_indices], axis=0)
    base_dil = np.maximum.reduce([np.roll(base_prof, k) for k in (-2, -1, 0, 1, 2)])

    emit = np.zeros((n, len(alphas)), dtype=np.float64)
    for i in range(n):
        ab = aligned_bgr[i]
        red = np.maximum(0.0, r_exc(ab) - bg_r)
        sc_r = np.zeros(len(alphas), dtype=np.float64)

        for j, alp in enumerate(alphas):
            rad = math.radians(a0_exact + alp)
            mx, my = -math.cos(rad), math.sin(rad)
            xs_r = np.round(px + r_red * mx).astype(int)
            ys_r = np.round(py + r_red * my).astype(int)
            keep_r = ys_r > y_bot
            if np.sum(keep_r) >= 4:
                xrk, yrk = _clip_xy(xs_r[keep_r], ys_r[keep_r])
                sc_r[j] = float(np.mean(red[yrk, xrk]))

        if np.max(sc_r) >= 3.2:
            emit[i] = sc_r * 3.5
        else:
            exc_l = _raw_prof(aligned_g[i]) - np.maximum(0.0, base_dil)
            em = np.full(len(alphas), -5.0)
            m_mid = (alphas >= 6.0) & (alphas <= 40.0)
            em[m_mid] = exc_l[m_mid] * 1.5
            em[0] = 3.2
            emit[i] = em

    # 5) Viterbi mượt với bước ±12 (±6°/khung), phạt bước 0.14*|Δα|
    step_pen = 0.14
    dp = np.zeros_like(emit)
    back = np.zeros(emit.shape, dtype=int)
    dp[0] = emit[0] - 0.5 * np.abs(alphas)
    num_a = len(alphas)
    for i in range(1, n):
        for j in range(num_a):
            j0 = max(0, j - 12)
            j1 = min(num_a, j + 13)
            prev = dp[i - 1, j0:j1] - step_pen * np.abs(alphas[j] - alphas[j0:j1])
            b_rel = int(np.argmax(prev))
            back[i, j] = j0 + b_rel
            dp[i, j] = emit[i, j] + prev[b_rel]

    path = np.zeros(n, dtype=int)
    path[-1] = int(np.argmax(dp[-1]))
    for i in range(n - 2, -1, -1):
        path[i] = back[i + 1, path[i + 1]]

    alpha_deg = smooth_1d(median_1d(alphas[path], 7), 9)
    a0_final = a0_exact

    return fps, aligned_bgr, (px, py), a0_final, alpha_deg, (a0_exact, len(key_idx))


def _norm_cell(m: np.ndarray) -> np.ndarray:
    mx = float(np.percentile(m, 99))
    if mx < 20.0:
        return np.zeros_like(m, dtype=np.float32)
    return np.clip((m - 0.25 * mx) / (0.75 * mx + 1e-6), 0.0, 1.0).astype(np.float32)


def _ncc_match(patch: np.ndarray, tmps: dict, allowed):
    best_d = list(allowed)[0]
    best_sc = -1e9
    for d in allowed:
        t = tmps[d]
        tm = t - t.mean()
        t_norm = float(np.linalg.norm(tm))
        if t_norm < 1e-6:
            continue
        for dy in (-1, 0, 1):
            for dx in (-1, 0, 1):
                p = np.roll(np.roll(patch, dy, axis=0), dx, axis=1)
                pm = p - p.mean()
                sc = float(np.sum(pm * tm) / (float(np.linalg.norm(pm)) * t_norm + 1e-9))
                if sc > best_sc:
                    best_sc = sc
                    best_d = d
    return best_d, best_sc


def _build_grid_tmps(cell_22x19_samples: dict, h: int, is_red: bool = False) -> dict:
    tmps = dict(cell_22x19_samples)
    t0 = tmps[0]
    t1 = tmps[1]
    t3 = tmps[3]
    t4 = tmps[4]
    t5 = tmps[5]

    if 8 not in tmps:
        tmps[8] = np.clip(np.maximum(t0, t5), 0.0, 1.0)
    if 6 not in tmps:
        tmps[6] = np.clip(np.maximum(t5, np.maximum(0.0, t0 - t3)), 0.0, 1.0)
    if 7 not in tmps:
        top_bar = np.zeros_like(t0)
        r_top = 5 if is_red else 6
        top_bar[:r_top, :] = np.maximum(0.0, t3[:r_top, :] - t4[:r_top, :])
        tmps[7] = np.clip(np.maximum(t1, top_bar), 0.0, 1.0)
    if 9 not in tmps:
        t9 = np.clip(np.maximum(t5, t1), 0.0, 1.0).copy()
        y_cut = (h // 2, h - 1)
        t9[y_cut[0] : y_cut[1], 0:7] = 0.0  # xoá nét e dưới-trái để không nhầm với 8
        tmps[9] = t9
    return tmps


def read_led_series(vid_path: Path):
    fps, frames = _read_frames(vid_path)
    n = len(frames)

    g0 = cv2.cvtColor(frames[30], cv2.COLOR_BGR2GRAY)
    rx, ry, rw, rh = 280, 130, 155, 80
    tpl_psu = g0[ry : ry + rh, rx : rx + rw].copy()
    src_led0 = np.float32([[348, 232], [438, 200], [451, 278], [360, 310]])
    dst_led = np.float32([[0, 0], [160, 0], [160, 125], [0, 125]])

    M0 = cv2.getPerspectiveTransform(src_led0, dst_led)
    rect0 = cv2.warpPerspective(frames[30], M0, (160, 125))
    bezel_tpl = cv2.cvtColor(rect0[12:55, 10:145], cv2.COLOR_BGR2GRAY)

    rects = []
    bezel_scores = np.zeros(n, dtype=np.float32)

    for i, fr in enumerate(frames):
        g = cv2.cvtColor(fr, cv2.COLOR_BGR2GRAY)
        roi = g[ry - 40 : ry + rh + 40, rx - 40 : rx + rw + 40]
        res = cv2.matchTemplate(roi, tpl_psu, cv2.TM_CCOEFF_NORMED)
        _, _, _, ml = cv2.minMaxLoc(res)
        dx = (rx - 40 + ml[0]) - rx
        dy = (ry - 40 + ml[1]) - ry
        M = cv2.getPerspectiveTransform(src_led0 + np.float32([dx, dy]), dst_led)
        rect = cv2.warpPerspective(fr, M, (160, 125))

        rg = cv2.cvtColor(rect, cv2.COLOR_BGR2GRAY)
        res2 = cv2.matchTemplate(rg[2:65, 0:155], bezel_tpl, cv2.TM_CCOEFF_NORMED)
        _, sc2, _, ml2 = cv2.minMaxLoc(res2)
        fdx = ml2[0] - 10
        fdy = (2 + ml2[1]) - 12
        rect_f = cv2.warpAffine(rect, np.float32([[1, 0, -fdx], [0, 1, -fdy]]), (160, 125))
        rects.append(rect_f)
        bezel_scores[i] = sc2

    def _rf(idx: int):
        return rects[idx].astype(np.float32)

    def _bm(idx: int):
        rf = _rf(idx)
        return np.maximum(0.0, rf[:, :, 0] - rf[:, :, 2])

    def _rm(idx: int):
        rf = _rf(idx)
        return np.maximum(0.0, rf[:, :, 2] - rf[:, :, 0])

    def _fi(ts: float) -> int:
        return min(n - 1, max(0, int(round(ts * fps))))

    # Trích mẫu không co giãn trực tiếp từ video (khung sạch đã kiểm chứng trên doc_so_led.png)
    # Xanh dương ô 1 (x=65:84): '0' tại t=1.0s, '1' tại t=17.0s
    b1_tmps = {
        0: _norm_cell(_bm(_fi(1.0))[79:101, 65:84]),
        1: _norm_cell(_bm(_fi(17.0))[79:101, 65:84]),
    }

    # Xanh dương ô 2 (x=85:104): 0,1,2,3,4,5,8 trích thật; 6,7,9 tổng hợp trên cùng lưới 22x19
    b2_raw = {
        0: _norm_cell(_bm(_fi(1.0))[79:101, 85:104]),
        1: _norm_cell(_bm(_fi(17.0))[79:101, 85:104]),
        2: _norm_cell(_bm(_fi(25.0))[79:101, 85:104]),
        3: _norm_cell(_bm(_fi(23.0))[79:101, 85:104]),
        4: _norm_cell(_bm(_fi(13.0))[79:101, 85:104]),
        5: _norm_cell(_bm(_fi(15.0))[79:101, 85:104]),
        8: _norm_cell(_bm(_fi(19.0))[79:101, 85:104]),
    }
    b2_tmps = _build_grid_tmps(b2_raw, h=22, is_red=False)

    # Đỏ U(t) (y=58:78, ô 1=64:83, ô 2=84:103): 0,1,2,3,4,5,6 trích thật; 7,8,9 tổng hợp trên lưới 20x19
    r_raw = {
        0: _norm_cell(_rm(_fi(1.0))[58:78, 84:103]),
        1: _norm_cell(_rm(_fi(13.0))[58:78, 84:103]),
        2: _norm_cell(_rm(_fi(15.0))[58:78, 64:83]),
        3: _norm_cell(_rm(_fi(17.0))[58:78, 64:83]),
        4: _norm_cell(_rm(_fi(17.0))[58:78, 84:103]),
        5: _norm_cell(_rm(_fi(19.0))[58:78, 64:83]),
        6: _norm_cell(_rm(_fi(23.0))[58:78, 84:103]),
    }
    r_tmps = _build_grid_tmps(r_raw, h=20, is_red=True)

    occ_I = np.zeros(n, dtype=bool)
    occ_U = np.zeros(n, dtype=bool)
    I_raw = np.full(n, np.nan)
    U_raw = np.full(n, np.nan)

    for i in range(n):
        rf = _rf(i)
        sc2 = float(bezel_scores[i])
        bm = np.maximum(0.0, rf[:, :, 0] - rf[:, :, 2])
        rm = np.maximum(0.0, rf[:, :, 2] - rf[:, :, 0])

        sub_b = rf[79:101, 45:104]
        skin_b = float(np.mean((sub_b[:, :, 2] - sub_b[:, :, 0] > 28) & (sub_b[:, :, 2] > 90)))
        if skin_b > 0.20 or float(np.max(bm[79:101, 45:104])) < 75.0 or sc2 < 0.72:
            occ_I[i] = True
        else:
            d1, s1 = _ncc_match(_norm_cell(bm[79:101, 65:84]), b1_tmps, [0, 1])
            d2, s2 = _ncc_match(_norm_cell(bm[79:101, 85:104]), b2_tmps, range(10))
            if min(s1, s2) < 0.55:
                occ_I[i] = True
            else:
                I_raw[i] = 0.1 * d1 + 0.01 * d2

        if sc2 < 0.72 or float(np.max(rm[58:78, 64:103])) < 35.0:
            occ_U[i] = True
        else:
            u0, su0 = _ncc_match(_norm_cell(rm[58:78, 64:83]), r_tmps, range(7))
            u1, su1 = _ncc_match(_norm_cell(rm[58:78, 84:103]), r_tmps, range(10))
            if min(su0, su1) < 0.45:
                occ_U[i] = True
            else:
                U_raw[i] = u0 + 0.1 * u1

    return rects, occ_I, occ_U, I_raw, U_raw


def main():
    OUT_DIR.mkdir(parents=True, exist_ok=True)
    tren_p = DIR_SYNC / "tren.mp4"
    truoc_p = DIR_SYNC / "truoc.mp4"

    fps, aligned_bgr, (px, py), a0, alpha_deg, (a0_static, n_ecc_keys) = track_compass(tren_p)
    n = len(alpha_deg)
    t_arr = np.arange(n) / fps

    rects, occ_I, occ_U, I_raw, U_raw = read_led_series(truoc_p)

    eye_checks = [
        (1.0, 0.00, 0.0), (3.0, 0.00, 0.0), (5.0, 0.00, 0.3), (9.0, 0.04, 1.1),
        (13.0, 0.04, 1.1), (15.0, 0.05, 2.0), (17.0, 0.11, 3.4), (19.0, 0.18, 5.1),
        (21.0, 0.08, 2.4), (23.0, 0.03, 1.6), (25.0, 0.02, 1.0), (27.0, 0.02, 1.4),
        (29.0, 0.04, 1.5), (30.8, 0.04, 1.5),
    ]
    print(f"Hiệu chuẩn la bàn: pivot=({px},{py}), a0_static={a0_static:.2f}°, a0_final={a0:.2f}°, ecc_keys={n_ecc_keys}")
    print("Đối chiếu tự động vs đọc mắt trên LED và La bàn:")
    for ts, v_eye_I, v_eye_U in eye_checks:
        idx = min(n - 1, int(round(ts * fps)))
        i_str = "OCC" if occ_I[idx] or not np.isfinite(I_raw[idx]) else f"{I_raw[idx]:.2f}"
        u_str = "OCC" if occ_U[idx] or not np.isfinite(U_raw[idx]) else f"{U_raw[idx]:.1f}"
        print(f"  t={ts:4.1f}s | eye I={v_eye_I:.2f}A auto={i_str:>4s} | eye U={v_eye_U:.1f}V auto={u_str:>4s} | alpha={alpha_deg[idx]:5.1f}°")

    occ_I_dil = np.convolve(occ_I.astype(int), np.ones(13, dtype=int), mode="same") > 0

    bad_U = occ_U | (~np.isfinite(U_raw)) | (U_raw > 8.0)
    U_filled = interp_occluded(np.where(bad_U, np.nan, U_raw), bad_U)
    U_smooth = smooth_1d(median_1d(U_filled, 15), 15)
    U_smooth[t_arr < 3.5] = 0.0

    bad_I = occ_I_dil | (~np.isfinite(I_raw)) | (I_raw > 0.25) | (I_raw > (U_smooth / 20.0 + 0.012))
    I_clean = np.where(bad_I, np.nan, I_raw)
    I_clean[U_smooth < 0.22] = 0.0
    bad_I_eff = ~np.isfinite(I_clean)
    I_filled = interp_occluded(I_clean, bad_I_eff)
    I_smooth = smooth_1d(median_1d(I_filled, 11), 11)
    I_smooth[t_arr < 4.5] = 0.0

    tan_alpha = np.tan(np.radians(np.clip(alpha_deg, -85.0, 85.0)))
    eval_mask = (~bad_I_eff) & (alpha_deg >= 0.0) & (alpha_deg <= 82.0)
    if np.sum(eval_mask) < 15:
        eval_mask = (alpha_deg >= 0.0) & (alpha_deg <= 82.0)
    if np.sum(eval_mask) < 5:
        raise RuntimeError(f"Quá ít khung hợp lệ để khớp la bàn tang (count={int(np.sum(eval_mask))})")

    a_obs = alpha_deg[eval_mask]
    I_eval = I_smooth[eval_mask]
    ks = np.linspace(5.0, 45.0, 801)
    errs = [float(np.mean((a_obs - np.degrees(np.arctan(k * I_eval))) ** 2)) for k in ks]
    k_tan = float(ks[int(np.argmin(errs))])
    if k_tan <= 1e-6:
        raise RuntimeError(f"Hệ số khớp k_tan không hợp lệ ({k_tan}); kiểm tra lại theo dõi góc la bàn.")

    alpha_pred = np.degrees(np.arctan(k_tan * I_smooth))
    a_prd = alpha_pred[eval_mask]
    rmse_deg = float(np.sqrt(np.mean((a_obs - a_prd) ** 2)))
    r2_alpha = float(1.0 - np.sum((a_obs - a_prd) ** 2) / (np.sum((a_obs - np.mean(a_obs)) ** 2) + 1e-9))

    # Quét thêm độ trễ quán tính kim (lag_frames in 0..30) bằng cùng tiêu chí cực tiểu sai số góc
    best_lag = 0
    best_lag_rmse = rmse_deg
    best_lag_r2 = r2_alpha
    best_lag_k = k_tan
    for lag in range(0, 31):
        I_shifted = np.roll(I_smooth, lag)
        I_shifted[:lag] = I_smooth[0]
        I_sh_eval = I_shifted[eval_mask]
        es = [float(np.mean((a_obs - np.degrees(np.arctan(k * I_sh_eval))) ** 2)) for k in ks[::4]]
        k_l = float(ks[::4][int(np.argmin(es))])
        if k_l <= 1e-6:
            continue
        a_l = np.degrees(np.arctan(k_l * I_sh_eval))
        rmse_l = float(np.sqrt(np.mean((a_obs - a_l) ** 2)))
        if rmse_l < best_lag_rmse:
            best_lag_rmse = rmse_l
            best_lag = lag
            best_lag_k = k_l
            best_lag_r2 = float(1.0 - np.sum((a_obs - a_l) ** 2) / (np.sum((a_obs - np.mean(a_obs)) ** 2) + 1e-9))

    # Sai số k_tan theo Gauss-Newton góc (rad) + bất định lượng tử LED (±0.005 A)
    jac = I_eval / (1.0 + (k_tan * I_eval) ** 2)
    sigma_rad = math.radians(rmse_deg)
    dk_fit = float(sigma_rad / math.sqrt(max(1e-12, float(np.sum(jac ** 2)))))
    dk_total = math.sqrt(dk_fit ** 2 + (k_tan * 0.005 / 0.05) ** 2)
    I45 = 1.0 / k_tan
    dI45 = dk_total / (k_tan ** 2)

    fit_mask = (~bad_I_eff) & (alpha_deg >= 5.0) & (alpha_deg <= 80.0) & (I_smooth >= 0.01)
    if np.sum(fit_mask) < 10:
        fit_mask = eval_mask
    I_fit = I_smooth[fit_mask]
    tan_fit = tan_alpha[fit_mask]

    B0_T = MU_0 * N_VONG_EST * I45 / (2.0 * R_VONG_M_EST)
    B0_uT = B0_T * 1e6

    dbg_tiles = []
    for ts in [1.0, 9.0, 13.0, 15.0, 17.0, 19.0, 21.0, 25.0, 30.8]:
        idx = min(n - 1, int(round(ts * fps)))
        vis = np.clip(aligned_bgr[idx], 0, 255).astype(np.uint8).copy()
        a_img = a0 + alpha_deg[idx]
        rad = math.radians(a_img)
        p1 = (int(px - 66 * math.sin(rad)), int(py - 66 * math.cos(rad)))
        p2 = (int(px + 66 * math.sin(rad)), int(py + 66 * math.cos(rad)))
        cv2.line(vis, p1, p2, (0, 255, 0), 2)
        q1 = (int(px - 34 * math.cos(rad)), int(py + 34 * math.sin(rad)))
        q2 = (int(px + 34 * math.cos(rad)), int(py - 34 * math.sin(rad)))
        cv2.line(vis, q1, q2, (0, 0, 255), 2)
        cv2.circle(vis, (px, py), 3, (0, 255, 255), -1)
        vis = cv2.resize(vis, (220, 220))
        led_r = cv2.resize(rects[idx], (220, 170))
        col = np.vstack([vis, led_r])
        cv2.putText(col, f"t={ts:.1f} a={alpha_deg[idx]:.1f} I={I_smooth[idx]:.2f}A", (4, 20), cv2.FONT_HERSHEY_SIMPLEX, 0.43, (0, 255, 255), 1)
        dbg_tiles.append(col)
    cv2.imwrite(str(OUT_DIR / "debug_track_ostet.png"), np.hstack(dbg_tiles))

    b_ratio = k_tan * I_smooth
    csv_path = OUT_DIR / "ostet_thuc_nghiem.csv"
    with open(csv_path, "w", newline="", encoding="utf-8") as f:
        w = csv.writer(f)
        w.writerow(["t", "I_A", "U_V", "alpha_deg", "tan_alpha", "B_ratio", "occluded"])
        for i in range(n):
            w.writerow([
                f"{t_arr[i]:.4f}", f"{I_smooth[i]:.4f}", f"{U_smooth[i]:.3f}",
                f"{alpha_deg[i]:.2f}", f"{tan_alpha[i]:.4f}", f"{b_ratio[i]:.4f}", int(bad_I_eff[i]),
            ])

    ket_qua = {
        "id": "ostet",
        "source": "work/dong-bo/ostet/{tren.mp4,truoc.mp4} (02_Video_Goc/Ostet)",
        "frames": n,
        "fps": 30,
        "duration_s": round(n / fps, 3),
        "compass_pivot_px": [int(px), int(py)],
        "a0_compass_img_deg": round(a0, 2),
        "k_tan_per_A": round(k_tan, 2),
        "k_uncertainty": round(dk_total, 2),
        "I45_A": round(I45, 4),
        "I45_uncertainty_A": round(dI45, 4),
        "I_max_A": round(float(np.max(I_smooth)), 3),
        "U_max_V": round(float(np.max(U_smooth)), 2),
        "alpha_max_deg": round(float(np.max(alpha_deg)), 2),
        "R2_alpha": round(r2_alpha, 4),
        "rmse_alpha_deg": round(rmse_deg, 2),
        "lag_s_inertia": round(best_lag / fps, 3),
        "k_tan_lagged_per_A": round(best_lag_k, 2),
        "R2_alpha_lagged": round(best_lag_r2, 4),
        "rmse_alpha_lagged_deg": round(best_lag_rmse, 2),
        "occluded_led_frames": int(np.sum(bad_I_eff)),
        "R_mach_ohm_est": round(float(np.median(U_smooth[I_smooth > 0.03] / I_smooth[I_smooth > 0.03])), 1) if np.any(I_smooth > 0.03) else 29.0,
        "R_vong_m_est": R_VONG_M_EST,
        "N_vong_est": N_VONG_EST,
        "B0_uT_est": round(B0_uT, 1),
        "note_B0": "Gia tri B0 la uoc luong voi ban kinh khung day R=0.095 m va N=200 vong; can thay do R va xac nhan coc cam N de chot B0 tuyet doi.",
        "method": "ECC sub-pixel tren vanh chia do tren.mp4 + dau do thuan (r_pure) ket hop ho so 1D tru nen tinh (raw_prof - base_dil) + Viterbi; doc I(t), U(t) tu LED KHST bang vien khop 2 tang + NCC 7-seg khong co gian + kiem tra dinh luat Ohm (R_min=20 Ohm); khop Angular MLE min_k sum(alpha - arctan(k*I))^2 tranh phong dai phuong sai sec^4.",
    }
    (OUT_DIR / "ket_qua_ostet.json").write_text(json.dumps(ket_qua, ensure_ascii=False, indent=2) + "\n", encoding="utf-8")

    fig, axs = plt.subplots(2, 2, figsize=(12, 8.5), dpi=130)
    fig.suptitle(
        f"Phân tích thực nghiệm La bàn tang / Oersted (R² = {r2_alpha:.4f}, RMSE = {rmse_deg:.1f}°, I₄₅ = {I45:.3f} A)",
        fontsize=12.5,
        fontweight="bold",
    )
    axs[0, 0].plot(t_arr, I_smooth, color="#0066cc", lw=2, label="Dòng điện I(t) (A)")
    axs[0, 0].plot(t_arr, U_smooth * 0.03, color="#d62728", lw=1.3, ls="--", label="0.03·U(t) (tỉ lệ tham chiếu)")
    axs[0, 0].set_title("Cường độ dòng điện I(t) đọc từ LED KHST")
    axs[0, 0].set_xlabel("t (s)")
    axs[0, 0].set_ylabel("I (A)")
    axs[0, 0].grid(True, alpha=0.3)
    axs[0, 0].legend(fontsize=9)

    axs[0, 1].plot(t_arr, alpha_deg, color="#2ca02c", lw=2, label="α(t) đo từ la bàn (°)")
    axs[0, 1].plot(t_arr, alpha_pred, color="#111111", lw=1.5, ls=":", label="α = arctan(k·I)")
    axs[0, 1].axhline(45.0, color="#f5a524", ls="--", lw=1.2, label="Mốc 45° (B_dây = B₀)")
    axs[0, 1].set_title("Góc lệch kim la bàn α(t)")
    axs[0, 1].set_xlabel("t (s)")
    axs[0, 1].set_ylabel("Góc α (°)")
    axs[0, 1].grid(True, alpha=0.3)
    axs[0, 1].legend(fontsize=9)

    i_line = np.linspace(0.0, float(np.max(I_smooth)) * 1.05, 100)
    axs[1, 0].scatter(I_fit[::2], tan_fit[::2], s=14, alpha=0.65, color="#f5a524", label="Điểm đo (tan α, I)")
    axs[1, 0].plot(i_line, k_tan * i_line, color="#0066cc", lw=2.2, label=f"tan α = {k_tan:.1f}·I")
    axs[1, 0].set_title("Kiểm chứng tuyến tính tan α theo I")
    axs[1, 0].set_xlabel("I (A)")
    axs[1, 0].set_ylabel("tan α")
    axs[1, 0].grid(True, alpha=0.3)
    axs[1, 0].legend(fontsize=9)

    axs[1, 1].plot(t_arr, alpha_deg - alpha_pred, color="#9467bd", lw=1.5)
    axs[1, 1].axhline(0.0, color="#111111", ls="--")
    axs[1, 1].set_title(f"Sai số góc α_đo − α_lí thuyết (RMSE = {rmse_deg:.1f}°)")
    axs[1, 1].set_xlabel("t (s)")
    axs[1, 1].set_ylabel("Δα (°)")
    axs[1, 1].grid(True, alpha=0.3)

    plt.tight_layout()
    plt.savefig(OUT_DIR / "do_thi_ostet.png")
    plt.close(fig)
    print(json.dumps(ket_qua, ensure_ascii=False, indent=2))


if __name__ == "__main__":
    main()
