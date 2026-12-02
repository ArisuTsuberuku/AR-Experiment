"""Phân tích vật lí thí nghiệm Định luật Boyle từ video đã đồng bộ (truoc.mp4).

Quy trình đo thật từ video (1280x720, 30 fps, 25.0 s):
  1. Bù rung/xê dịch nhỏ của bộ thí nghiệm bằng template matching trên đỉnh vỏ áp kế và đỉnh thước
     (cả cụm 2 ống + thước + áp kế gắn cứng trên cùng một đế gang).
  2. Theo dõi mặt thoáng nước (meniscus) ở cả ống trái (nối bơm) và ống phải (cột khí kín),
     bám theo độ nghiêng thật của ống thuỷ tinh, loại bỏ nhiễu ống silicon xanh dương và vùng tay che,
     quy đổi ra cm theo đường hiệu chuẩn bậc 2 đọc trực tiếp trên thước (0, 5, 10, 20, 30 cm).
  3. Theo dõi góc kim áp kế Bourdon (đã khử phối cảnh nghiêng elip của mặt đồng hồ), đổi sang
     áp suất tuyệt đối p_abs (kPa).
  4. Đo nhịp quay của bánh đà bơm để đồng bộ chuyển động tay quay 3D.
  5. Khớp định luật Boyle-Mariotte: p_abs * (h_khi + h_chet) = C, xuất CSV + JSON + đồ thị + ảnh chẩn đoán.

Chạy (từ gốc repo):
  python pipeline/3_theo_doi/phan_tich_boyle.py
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
VID_PATH = GOC / "work" / "dong-bo" / "boyle" / "truoc.mp4"
OUT_DIR = GOC / "work" / "phan-tich" / "boyle"

# Các điểm hiệu chuẩn thước đọc từ work/phan-tich/boyle/cal_ruler.png (khung t=1.0s, 1280x720)
RULER_CAL_Y = np.array([64.0, 132.0, 201.0, 334.0, 448.0], dtype=float)
RULER_CAL_CM = np.array([0.0, 5.0, 10.0, 20.0, 30.0], dtype=float)
RULER_POLY = np.polyfit(RULER_CAL_Y, RULER_CAL_CM, 2)
H_TOP_KHI_CM = 1.10  # mặt trong đỉnh vòm ống phải (~y=80 px -> ~1.1 cm trên vạch thước)
P_ATM_KPA = 101.325


def y_to_cm(y_px: float) -> float:
    return float(np.polyval(RULER_POLY, y_px))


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


def track_shift(gray: np.ndarray, tpl: np.ndarray, ref_xy: tuple, search_pad: int = 30):
    rx, ry = ref_xy
    th, tw = tpl.shape
    x0 = max(0, rx - search_pad)
    y0 = max(0, ry - search_pad)
    x1 = min(gray.shape[1], rx + tw + search_pad)
    y1 = min(gray.shape[0], ry + th + search_pad)
    roi = gray[y0:y1, x0:x1]
    res = cv2.matchTemplate(roi, tpl, cv2.TM_CCOEFF_NORMED)
    _, max_val, _, max_loc = cv2.minMaxLoc(res)
    dx = (x0 + max_loc[0]) - rx
    dy = (y0 + max_loc[1]) - ry
    return int(dx), int(dy), float(max_val)


def x_range_left_tube(y_local: float):
    # Ống trái hơi nghiêng sang trái nhẹ khi đi xuống: đỉnh y=100 -> x=812, đáy y=450 -> x=796
    cx = 812.0 - 0.045 * (y_local - 100.0)
    return int(round(cx - 20)), int(round(cx + 20))


def x_range_right_tube(y_local: float):
    # Ống phải hơi nghiêng: đỉnh y=100 -> x=928, đáy y=450 -> x=908
    cx = 928.0 - 0.055 * (y_local - 100.0)
    return int(round(cx - 20)), int(round(cx + 20))


def detect_meniscus(fr_bgr: np.ndarray, x_fn, dx: int, dy: int, y_pred_local: float, y_min: int, y_max: int, search_up: int = 24, search_dn: int = 16):
    ya_loc = max(y_min, int(round(y_pred_local - search_up)))
    yb_loc = min(y_max, int(round(y_pred_local + search_dn)))
    if yb_loc - ya_loc < 10:
        return np.nan, True

    row_scores = np.full(yb_loc - ya_loc, np.nan)
    skin_cnt = 0
    tot_cnt = 0
    for k, y_loc in enumerate(range(ya_loc, yb_loc)):
        yy = int(np.clip(y_loc + dy, 0, fr_bgr.shape[0] - 1))
        x0, x1 = x_fn(y_loc)
        xa = int(np.clip(x0 + dx, 0, fr_bgr.shape[1] - 1))
        xb = int(np.clip(x1 + dx, 0, fr_bgr.shape[1]))
        if xb - xa < 12:
            continue
        row = fr_bgr[yy, xa:xb].astype(np.float32)
        b, g, r = row[:, 0], row[:, 1], row[:, 2]
        skin = (r - b > 30) & (r - g > 10) & (r > 100)
        skin_cnt += int(np.sum(skin))
        tot_cnt += len(b)
        blue = (b - r > 22) | skin
        valid = ~blue
        if np.sum(valid) >= 6:
            gray_row = 0.299 * r + 0.587 * g + 0.114 * b
            row_scores[k] = float(np.percentile(gray_row[valid], 25))

    if tot_cnt == 0 or (skin_cnt / tot_cnt) > 0.22:
        return np.nan, True
    ok_idx = np.where(np.isfinite(row_scores))[0]
    if len(ok_idx) < 8:
        return np.nan, True
    row_scores = np.interp(np.arange(len(row_scores)), ok_idx, row_scores[ok_idx])

    best_k = None
    best_val = -1e9
    for k in range(3, len(row_scores) - 3):
        above = float(np.mean(row_scores[max(0, k - 6) : k - 1]))
        below = float(np.mean(row_scores[k + 2 : min(len(row_scores), k + 7)]))
        # Mặt thoáng meniscus là dải tối hẹp (contrast so với trên và dưới + độ tối tuyệt đối)
        contrast = 0.5 * (above + below) - row_scores[k]
        val = contrast + 0.25 * (180.0 - row_scores[k]) - 0.35 * abs((ya_loc + k) - y_pred_local)
        if val > best_val:
            best_val = val
            best_k = k

    if best_k is None or best_val < 6.0:
        return np.nan, True
    return float(ya_loc + best_k), False


def detect_gauge_angle(fr_bgr: np.ndarray, cx: float, cy: float, prev_deg: float):
    """Đo góc kim áp kế quanh tâm mặt đồng hồ (chỉ quét vùng sạch bên trong vòng chữ số)."""
    x0, x1 = max(0, int(cx - 24)), min(fr_bgr.shape[1], int(cx))
    y0, y1 = max(0, int(cy - 30)), min(fr_bgr.shape[0], int(cy + 10))
    patch = fr_bgr[y0:y1, x0:x1].astype(np.float32)
    b, g, r = patch[:, :, 0], patch[:, :, 1], patch[:, :, 2]
    if np.mean((r - b > 34) & (r - g > 12) & (r > 115)) > 0.20:
        return np.nan, True

    gray = cv2.cvtColor(fr_bgr, cv2.COLOR_BGR2GRAY).astype(np.float32)
    # Tinh chỉnh tâm trục kim (tìm điểm tối nhất trong ±3 px quanh (cx, cy))
    ix, iy = int(round(cx)), int(round(cy))
    hub = gray[iy - 3 : iy + 4, ix - 3 : ix + 4]
    if hub.size > 0:
        hy, hx = np.unravel_index(np.argmin(hub), hub.shape)
        cx_ref = ix - 3 + hx
        cy_ref = iy - 3 + hy
    else:
        cx_ref, cy_ref = cx, cy

    a_min = max(92.0, prev_deg - 4.5) if prev_deg is not None else 118.0
    a_max = min(135.0, prev_deg + 4.5) if prev_deg is not None else 130.0
    angles = np.linspace(a_min, a_max, int(round((a_max - a_min) * 5)) + 1)
    # Quét chỉ từ r=10..26 px để hoàn toàn không chạm vòng vạch chia & chữ số ở r > 28 px
    radii = np.linspace(10.0, 26.0, 17)
    best_deg = prev_deg if prev_deg is not None else 124.0
    best_score = -1e9
    for deg in angles:
        rad = math.radians(deg)
        ux, uy = math.cos(rad), -math.sin(rad)
        xs = np.clip(np.round(cx_ref + radii * ux).astype(int), 0, gray.shape[1] - 1)
        ys = np.clip(np.round(cy_ref + radii * uy).astype(int), 0, gray.shape[0] - 1)
        # Kim là dải tối sắc; trừ bớt cường độ lân cận lệch ±4° để tránh dính mảng tối rộng (bóng/vỏ)
        darkness = float(255.0 - np.mean(gray[ys, xs]))
        pen = 0.40 * abs(deg - prev_deg) if prev_deg is not None else 0.0
        if darkness - pen > best_score:
            best_score = darkness - pen
            best_deg = float(deg)
    return best_deg, False


def main():
    OUT_DIR.mkdir(parents=True, exist_ok=True)
    if not VID_PATH.is_file():
        raise FileNotFoundError(f"Chưa có video đồng bộ: {VID_PATH}")

    cap = cv2.VideoCapture(str(VID_PATH))
    fps = cap.get(cv2.CAP_PROP_FPS) or 30.0
    frames = []
    while True:
        ok, fr = cap.read()
        if not ok:
            break
        frames.append(fr)
    cap.release()
    n = len(frames)
    print(f"Đọc {n} khung từ {VID_PATH.name} ({fps:.2f} fps)")

    g0 = cv2.cvtColor(frames[15], cv2.COLOR_BGR2GRAY)
    # Template đỉnh vỏ áp kế (cạnh nền trắng xám tương phản rất cao, không bị che)
    ref_gauge_xy = (1010, 342)
    tpl_gauge = g0[342:388, 1010:1075].copy()
    # Template kẹp kim loại trên đỉnh 2 ống (y=115..155, x=835..895)
    ref_clamp_xy = (835, 112)
    tpl_clamp = g0[112:154, 835:895].copy()

    # Quỹ đạo xê dịch đế: dùng trung bình hợp lệ của clamp & gauge
    dx_arr = np.zeros(n)
    dy_arr = np.zeros(n)
    for i, fr in enumerate(frames):
        gray = cv2.cvtColor(fr, cv2.COLOR_BGR2GRAY)
        dxg, dyg, sg = track_shift(gray, tpl_gauge, ref_gauge_xy, 30)
        dxc, dyc, sc = track_shift(gray, tpl_clamp, ref_clamp_xy, 30)
        if sc > 0.72 and abs(dxc - dxg) <= 6 and abs(dyc - dyg) <= 6:
            dx_arr[i] = 0.5 * (dxg + dxc)
            dy_arr[i] = 0.5 * (dyg + dyc)
        else:
            dx_arr[i] = dxg
            dy_arr[i] = dyg
    dx_smooth = np.round(smooth_1d(median_1d(dx_arr, 5), 7)).astype(int)
    dy_smooth = np.round(smooth_1d(median_1d(dy_arr, 5), 7)).astype(int)

    # Khởi tạo tại t=0: trái y~337, phải y~355, kim áp kế ~124°
    yL_cur, yR_cur = 337.0, 355.0
    ang_cur = 124.0
    prev_wheel = None

    yL_arr = np.full(n, np.nan)
    yR_arr = np.full(n, np.nan)
    occ_L = np.zeros(n, dtype=bool)
    occ_R = np.zeros(n, dtype=bool)
    ang_arr = np.full(n, np.nan)
    occ_G = np.zeros(n, dtype=bool)
    wheel_energy = np.zeros(n)

    for i, fr in enumerate(frames):
        dx, dy = int(dx_smooth[i]), int(dy_smooth[i])
        # 1. Mực nước ống trái (chỉ đi xuống từ ~337 -> ~448)
        yL, oL = detect_meniscus(fr, x_range_left_tube, dx, dy, yL_cur, 320, 455, search_up=10, search_dn=22)
        if not oL:
            yL_cur = 0.6 * yL_cur + 0.4 * yL
            yL_arr[i] = yL
        else:
            occ_L[i] = True

        # 2. Mực nước ống phải (chỉ đi lên từ ~355 -> ~215)
        yR, oR = detect_meniscus(fr, x_range_right_tube, dx, dy, yR_cur, 195, 370, search_up=26, search_dn=10)
        if not oR:
            yR_cur = 0.6 * yR_cur + 0.4 * yR
            yR_arr[i] = yR
        else:
            occ_R[i] = True

        # 3. Kim áp kế quanh tâm (1016 + dx, 425 + dy)
        ang, oG = detect_gauge_angle(fr, 1016.0 + dx, 425.0 + dy, ang_cur)
        if not oG:
            ang_cur = 0.65 * ang_cur + 0.35 * ang
            ang_arr[i] = ang
        else:
            occ_G[i] = True

        # 4. Năng lượng quay vành bánh đà
        gray = cv2.cvtColor(fr, cv2.COLOR_BGR2GRAY)
        wheel_roi = gray[380:490, 350:460].astype(np.float32)
        if prev_wheel is not None:
            wheel_energy[i] = float(np.mean(np.abs(wheel_roi - prev_wheel)))
        prev_wheel = wheel_roi

    yL_clean = smooth_1d(median_1d(interp_occluded(yL_arr, occ_L), 7), 11)
    yR_clean = smooth_1d(median_1d(interp_occluded(yR_arr, occ_R), 7), 11)
    ang_clean = smooth_1d(median_1d(interp_occluded(ang_arr, occ_G), 9), 13)

    h_ruler_L = np.array([y_to_cm(y) for y in yL_clean])
    h_ruler_R = np.array([y_to_cm(y) for y in yR_clean])
    h_khi_cm = np.maximum(2.0, h_ruler_R - H_TOP_KHI_CM)

    # Khử phối cảnh elip mặt đồng hồ (trục ngang co ~0.58 lần do nghiêng)
    # Thang 0..4 (x10^5 Pa) của áp kế Bourdon trải chuẩn 270° -> 100 kPa = 67.5° trên mặt tròn
    def img_deg_to_face_deg(deg_arr):
        rad = np.radians(deg_arr)
        return np.degrees(np.arctan2(np.sin(rad), np.cos(rad) / 0.58))

    face_deg = img_deg_to_face_deg(ang_clean)
    t_arr = np.arange(n) / fps
    mask_idle0 = (t_arr >= 0.2) & (t_arr <= 1.4)
    face_0 = float(np.median(face_deg[mask_idle0]))

    deg_per_100kpa = 67.5
    p_du_kpa = np.maximum(0.0, (face_0 - face_deg) * (100.0 / deg_per_100kpa))
    p_abs_kpa = P_ATM_KPA + p_du_kpa

    # Khớp Boyle: 1/p_abs = (1/C)*h_khi + h_chet/C trên các khung không che
    valid = (~occ_R) & (~occ_G)
    hk_v = h_khi_cm[valid]
    p_v = p_abs_kpa[valid]
    inv_p_v = 1.0 / p_v
    a_fit, b_fit = np.linalg.lstsq(np.vstack([hk_v, np.ones_like(hk_v)]).T, inv_p_v, rcond=None)[0]
    h_chet_fit = float(b_fit / a_fit) if abs(a_fit) > 1e-9 else 3.0
    if 0.0 <= h_chet_fit <= 10.0:
        h_chet_cm = h_chet_fit
    else:
        # Tìm h_chet tối ưu trong dải vật lí [0.5, 6.0] cm
        best_r2, h_chet_cm = -1e9, 2.5
        for hc in np.linspace(0.5, 6.0, 111):
            c_try = float(np.mean(p_v * (hk_v + hc)))
            p_try = c_try / (hk_v + hc)
            r2 = 1.0 - np.sum((p_v - p_try) ** 2) / (np.sum((p_v - np.mean(p_v)) ** 2) + 1e-9)
            if r2 > best_r2:
                best_r2 = r2
                h_chet_cm = float(hc)

    pV_arr = p_abs_kpa * (h_khi_cm + h_chet_cm)
    C_mean = float(np.mean(pV_arr[valid]))
    C_std = float(np.std(pV_arr[valid]))
    p_boyle_model = C_mean / (h_khi_cm + h_chet_cm)
    r2_boyle = float(
        1.0
        - np.sum((p_v - p_boyle_model[valid]) ** 2)
        / (np.sum((p_v - np.mean(p_v)) ** 2) + 1e-9)
    )
    rmse_kpa = float(np.sqrt(np.mean((p_v - p_boyle_model[valid]) ** 2)))

    # Góc quay bánh đà
    we_smooth = smooth_1d(wheel_energy, 7)
    active_w = np.maximum(0.0, we_smooth - 3.5)
    total_int = float(np.sum(active_w))
    scale_deg = (6.0 * 360.0 / total_int) if total_int > 1e-3 else 0.0
    phi_banh_da = np.cumsum(active_w) * scale_deg

    h_nuoc_trai_m = np.clip((30.5 - h_ruler_L) / 100.0, 0.012, 0.235)
    h_nuoc_phai_m = np.clip((30.5 - h_ruler_R) / 100.0, 0.012, 0.235)

    # Ảnh chẩn đoán theo dõi tại 6 mốc
    dbg_tiles = []
    for idx in [30, 180, 315, 450, 600, 684]:
        fr_d = frames[idx].copy()
        dx, dy = int(dx_smooth[idx]), int(dy_smooth[idx])
        xl0, xl1 = x_range_left_tube(yL_clean[idx])
        xr0, xr1 = x_range_right_tube(yR_clean[idx])
        cv2.line(fr_d, (xl0 + dx, int(round(yL_clean[idx] + dy))), (xl1 + dx, int(round(yL_clean[idx] + dy))), (0, 255, 0), 2)
        cv2.line(fr_d, (xr0 + dx, int(round(yR_clean[idx] + dy))), (xr1 + dx, int(round(yR_clean[idx] + dy))), (0, 255, 255), 2)
        cx, cy = 1016.0 + dx, 425.0 + dy
        rad = math.radians(ang_clean[idx])
        cv2.line(fr_d, (int(cx), int(cy)), (int(cx + 42 * math.cos(rad)), int(cy - 42 * math.sin(rad))), (0, 0, 255), 2)
        crop = cv2.resize(fr_d[100:490, 750:1110], (360, 390))
        cv2.putText(crop, f"t={t_arr[idx]:.1f}s h={h_khi_cm[idx]:.1f}cm p={p_abs_kpa[idx]:.0f}kPa", (8, 22),
                    cv2.FONT_HERSHEY_SIMPLEX, 0.48, (0, 255, 255), 1)
        dbg_tiles.append(crop)
    cv2.imwrite(str(OUT_DIR / "debug_track_boyle.png"), np.vstack([np.hstack(dbg_tiles[:3]), np.hstack(dbg_tiles[3:])]))

    # Xuất CSV
    csv_path = OUT_DIR / "boyle_thuc_nghiem.csv"
    with open(csv_path, "w", newline="", encoding="utf-8") as f:
        w = csv.writer(f)
        w.writerow(["t", "phi_banh_da_deg", "h_trai_m", "h_phai_m", "h_khi_cm", "p_du_kPa", "p_abs_kPa", "pV_kPa_cm", "goc_kim_deg", "occluded"])
        for i in range(n):
            w.writerow([
                f"{t_arr[i]:.4f}", f"{phi_banh_da[i]:.2f}", f"{h_nuoc_trai_m[i]:.4f}", f"{h_nuoc_phai_m[i]:.4f}",
                f"{h_khi_cm[i]:.3f}", f"{p_du_kpa[i]:.2f}", f"{p_abs_kpa[i]:.2f}", f"{pV_arr[i]:.1f}",
                f"{(face_0 - face_deg[i]):.2f}", int(occ_R[i] or occ_G[i]),
            ])

    def moc_stats(ta, tb):
        m = (t_arr >= ta) & (t_arr <= tb)
        return {
            "t_window_s": [ta, tb],
            "h_trai_ruler_cm": round(float(np.mean(h_ruler_L[m])), 2),
            "h_phai_ruler_cm": round(float(np.mean(h_ruler_R[m])), 2),
            "h_khi_cm": round(float(np.mean(h_khi_cm[m])), 2),
            "p_du_kPa": round(float(np.mean(p_du_kpa[m])), 2),
            "p_abs_kPa": round(float(np.mean(p_abs_kpa[m])), 2),
            "pV_kPa_cm": round(float(np.mean(pV_arr[m])), 1),
        }

    m0 = moc_stats(0.4, 2.0)
    m1 = moc_stats(10.0, 13.0)
    m2 = moc_stats(21.5, 24.2)

    ket_qua = {
        "id": "boyle",
        "source": "work/dong-bo/boyle/truoc.mp4 (02_Video_Goc/Boyle)",
        "frames": n,
        "fps": 30,
        "duration_s": round(n / fps, 3),
        "p_atm_kPa": P_ATM_KPA,
        "h_top_khi_ruler_cm": H_TOP_KHI_CM,
        "h_chet_cm": round(h_chet_cm, 2),
        "pV_const_kPa_cm": round(C_mean, 1),
        "pV_uncertainty_kPa_cm": round(C_std, 1),
        "pV_rel_uncertainty_pct": round(100.0 * C_std / C_mean, 2),
        "R2": round(r2_boyle, 4),
        "rmse_p_kPa": round(rmse_kpa, 2),
        "occluded_frames": int(np.sum(occ_R | occ_G)),
        "h_khi_0_cm": m0["h_khi_cm"],
        "h_khi_min_cm": m2["h_khi_cm"],
        "p_abs_max_kPa": m2["p_abs_kPa"],
        "states": {"ban_dau": m0, "sau_bom_1": m1, "sau_bom_2": m2},
        "method": "Theo doi mat thoang meniscus theo vach thuoc cm + goc kim ap ke Bourdon khu phoi canh elip; khop dang nhiet p_abs*(h_khi + h_chet) = C.",
    }
    (OUT_DIR / "ket_qua_boyle.json").write_text(json.dumps(ket_qua, ensure_ascii=False, indent=2) + "\n", encoding="utf-8")

    fig, axs = plt.subplots(2, 2, figsize=(12, 8.5), dpi=130)
    fig.suptitle(
        f"Phân tích thực nghiệm Định luật Boyle (R² = {r2_boyle:.4f}, sai lệch p·V = ±{100*C_std/C_mean:.1f}%)",
        fontsize=13,
        fontweight="bold",
    )
    axs[0, 0].plot(t_arr, h_khi_cm, color="#1f77b4", lw=2, label="Cột khí ống phải h_khí (cm)")
    axs[0, 0].plot(t_arr, h_ruler_L, color="#2ca02c", lw=1.6, ls="--", label="Vạch nước ống trái (cm)")
    axs[0, 0].set_title("Chiều dài cột khí & mực nước theo t")
    axs[0, 0].set_xlabel("t (s)")
    axs[0, 0].set_ylabel("Chiều dài / vạch (cm)")
    axs[0, 0].grid(True, alpha=0.3)
    axs[0, 0].legend(fontsize=9)

    axs[0, 1].plot(t_arr, p_abs_kpa, color="#d62728", lw=2, label="p_abs đo từ áp kế (kPa)")
    axs[0, 1].plot(t_arr, p_boyle_model, color="#111111", lw=1.5, ls=":", label="p = C / (h_khí + h_chết)")
    axs[0, 1].set_title("Áp suất tuyệt đối p_abs(t)")
    axs[0, 1].set_xlabel("t (s)")
    axs[0, 1].set_ylabel("Áp suất (kPa)")
    axs[0, 1].grid(True, alpha=0.3)
    axs[0, 1].legend(fontsize=9)

    v_eff = h_khi_cm + h_chet_cm
    v_line = np.linspace(v_eff.min() * 0.95, v_eff.max() * 1.05, 120)
    axs[1, 0].scatter(v_eff[valid][::3], p_abs_kpa[valid][::3], s=14, alpha=0.65, color="#f5a524", label="Điểm đo thực nghiệm")
    axs[1, 0].plot(v_line, C_mean / v_line, color="#0077cc", lw=2.2, label=f"Đẳng nhiệt p·V = {C_mean:.0f} kPa·cm")
    axs[1, 0].set_title("Đường đẳng nhiệt p theo V (quy đổi h + h_chết)")
    axs[1, 0].set_xlabel("h_khí + h_chết (cm)")
    axs[1, 0].set_ylabel("p_abs (kPa)")
    axs[1, 0].grid(True, alpha=0.3)
    axs[1, 0].legend(fontsize=9)

    axs[1, 1].plot(t_arr, pV_arr, color="#9467bd", lw=1.8, label="Tích p·(h_khí + h_chết)")
    axs[1, 1].axhline(C_mean, color="#111111", ls="--", label=f"Trung bình = {C_mean:.0f} ± {C_std:.0f}")
    axs[1, 1].fill_between(t_arr, C_mean - C_std, C_mean + C_std, color="#9467bd", alpha=0.15)
    axs[1, 1].set_title("Kiểm chứng bất biến p·V theo thời gian")
    axs[1, 1].set_xlabel("t (s)")
    axs[1, 1].set_ylabel("p·(h + h_chết) (kPa·cm)")
    axs[1, 1].grid(True, alpha=0.3)
    axs[1, 1].legend(fontsize=9)

    plt.tight_layout()
    plt.savefig(OUT_DIR / "do_thi_boyle.png")
    plt.close(fig)
    print(json.dumps(ket_qua, ensure_ascii=False, indent=2))


if __name__ == "__main__":
    main()
