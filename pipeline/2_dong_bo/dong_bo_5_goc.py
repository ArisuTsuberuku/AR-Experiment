"""Đồng bộ 5 góc quay của thí nghiệm Boyle và Oersted từ kho video gốc.

Đọc video gốc (CHỈ ĐỌC) qua config.local.json -> captures_root/videos_dir,
tính độ lệch thời gian giữa 5 góc bằng GCC-PHAT âm thanh 16 kHz và kiểm tra
chéo bằng chớp đèn flash LED điện thoại, cắt đúng đoạn đồng bộ chung, ép về
CFR 30 fps, ẩn/crop vùng có khuôn mặt người, xoay góc Trên về đúng hướng
Trái-Phải của góc Trước, xuất:
  work/dong-bo/<id>/truoc.mp4, trai.mp4, phai.mp4, sau.mp4, tren.mp4
  work/dong-bo/<id>/video_5goc.mp4      (lưới 3x2, 1536x576, 30 fps CFR, -g 15)
  work/dong-bo/<id>/kiem_chung_dong_bo.png
  work/dong-bo/<id>/dong_bo.json

Chạy (từ gốc repo):
  python pipeline/2_dong_bo/dong_bo_5_goc.py --exp all
"""
import argparse
import json
import os
import shutil
import subprocess
import sys
from pathlib import Path

import cv2
import numpy as np
from PIL import Image, ImageDraw, ImageFont

sys.stdout.reconfigure(encoding="utf-8")

GOC = Path(__file__).resolve().parents[2]
CONFIG_PATH = GOC / "config.local.json"

CAU_HINH_EXP = {
    "boyle": {
        "thu_muc": "Boyle",
        "tieu_de": "Dinh luat Boyle",
        "duration_s": 25.0,
        "flash_search_s": (1.5, 4.0),
        "tep": {
            "truoc": "trước vào.mp4",
            "trai": "trái vào.mp4",
            "phai": "phải vào.mp4",
            "sau": "Boyle nhìn từ trước.mp4",
            "tren": "trên xuống.mp4",
        },
        # Crop riêng cho góc trai để loại bỏ hoàn toàn phần trán/kính ở góc trên phải
        "vf_rieng": {
            "trai": "crop=iw*0.86:ih*0.86:0:ih*0.14",
            "tren": "transpose=2",
        },
    },
    "ostet": {
        "thu_muc": "Ostet",
        "tieu_de": "Tac dung tu - Oersted",
        "duration_s": 31.5,
        "flash_search_s": (3.0, 6.0),
        "tep": {
            "truoc": "trước vào.mp4",
            "trai": "trái vào.mp4",
            "phai": "phải vào.mp4",
            "sau": "bài thí nghiệm thứ 2; sau vào.mp4",
            "tren": "trên xuống.mp4",
        },
        "vf_rieng": {
            "tren": "transpose=2",
        },
    },
}

THU_TU_GOC = ["truoc", "trai", "phai", "sau", "tren"]
NHAN_GOC = {
    "truoc": "TRUOC",
    "trai": "TRAI",
    "phai": "PHAI",
    "sau": "SAU",
    "tren": "TREN",
}


def doc_kho_video() -> Path:
    if CONFIG_PATH.is_file():
        cfg = json.loads(CONFIG_PATH.read_text(encoding="utf-8"))
        return Path(cfg["captures_root"]) / cfg.get("videos_dir", "02_Video_Goc")
    return Path(
        r"D:\OneDrive\Công việc\04_Kho_Tai_Nguyen_Chung\05_Du_An_Code_&_EdTech\AR_experiment_website\02_Video_Goc"
    )


def ffprobe_info(path: Path) -> dict:
    r = subprocess.run(
        [
            "ffprobe",
            "-v",
            "error",
            "-show_entries",
            "format=duration,size:stream=codec_type,codec_name,width,height,r_frame_rate,avg_frame_rate,nb_frames,sample_rate",
            "-of",
            "json",
            str(path),
        ],
        capture_output=True,
        text=True,
        encoding="utf-8",
        check=True,
    )
    data = json.loads(r.stdout)
    v_stream = next((s for s in data["streams"] if s.get("codec_type") == "video"), {})
    a_stream = next((s for s in data["streams"] if s.get("codec_type") == "audio"), {})
    num, den = v_stream.get("avg_frame_rate", "30/1").split("/")
    avg_fps = float(num) / float(den) if float(den) else 30.0
    return {
        "duration_s": float(data["format"]["duration"]),
        "size_bytes": int(data["format"]["size"]),
        "width": int(v_stream.get("width", 0)),
        "height": int(v_stream.get("height", 0)),
        "avg_fps": round(avg_fps, 4),
        "r_frame_rate": v_stream.get("r_frame_rate", "30/1"),
        "audio_sr": int(a_stream.get("sample_rate", 0)),
    }


def doc_am_thanh(path: Path, sr: int = 16000) -> np.ndarray:
    p = subprocess.run(
        ["ffmpeg", "-v", "error", "-i", str(path), "-ac", "1", "-ar", str(sr), "-f", "f32le", "-"],
        capture_output=True,
        check=True,
    )
    return np.frombuffer(p.stdout, dtype=np.float32)


def gcc_phat(ref: np.ndarray, sig: np.ndarray, sr: int = 16000, max_lag_s: float = 8.0):
    n = 1 << (len(ref) + len(sig) - 1).bit_length()
    r_fft = np.fft.rfft(ref - ref.mean(), n)
    s_fft = np.fft.rfft(sig - sig.mean(), n)
    g = s_fft * np.conj(r_fft)
    g /= np.abs(g) + 1e-8
    cc = np.fft.irfft(g, n)
    max_s = int(max_lag_s * sr)
    comb = np.concatenate([cc[-max_s:], cc[:max_s]])
    idx = int(np.argmax(comb))
    lag = idx - max_s
    snr = float((comb[idx] - np.mean(comb)) / (np.std(comb) + 1e-9))
    return lag / sr, snr


def do_lech_va_troi_am_thanh(ref_audio: np.ndarray, sig_audio: np.ndarray, sr: int = 16000):
    lag_all, snr = gcc_phat(ref_audio, sig_audio, sr=sr)
    half = len(ref_audio) // 2
    lag_1, _ = gcc_phat(ref_audio[:half], sig_audio[: min(len(sig_audio), half + sr * 6)], sr=sr)
    off2 = max(0, int((half / sr + lag_all - 3.0) * sr))
    lag_2_rel, _ = gcc_phat(ref_audio[half:], sig_audio[off2:], sr=sr)
    lag_2 = lag_2_rel + (off2 - half) / sr
    drift_ms = (lag_2 - lag_1) * 1000.0
    return lag_all, snr, drift_ms


def tim_flash_led(path: Path, t_min: float, t_max: float):
    """Tìm khung chớp đèn flash LED điện thoại trong cửa sổ [t_min, t_max] (s).

    Dùng ffmpeg trích khung để đọc được mọi đường dẫn tiếng Việt an toàn,
    sau đó tìm khung đầu tiên có lượng điểm ảnh bão hoà (Y >= 248) tăng vọt.
    """
    info = ffprobe_info(path)
    fps = info["avg_fps"] or 30.0
    w, h = info["width"], info["height"]
    # Lấy dải frame bằng ffmpeg pipe rawvideo gray để tránh lỗi Unicode của VideoCapture nếu có
    dur = max(0.5, t_max - t_min + 0.5)
    t_start = max(0.0, t_min - 0.25)
    cmd = [
        "ffmpeg",
        "-v",
        "error",
        "-ss",
        f"{t_start:.3f}",
        "-i",
        str(path),
        "-t",
        f"{dur:.3f}",
        "-vf",
        "format=gray",
        "-f",
        "rawvideo",
        "-",
    ]
    raw = subprocess.run(cmd, capture_output=True, check=True).stdout
    frame_size = w * h
    n_frames = len(raw) // frame_size
    if n_frames < 5:
        return None
    frames = np.frombuffer(raw[: n_frames * frame_size], dtype=np.uint8).reshape((n_frames, h, w))
    sat_cnt = np.sum(frames >= 250, axis=(1, 2)).astype(float)
    med = float(np.median(sat_cnt))
    diff = sat_cnt - med
    pk_idx = int(np.argmax(diff))
    pk_val = float(diff[pk_idx])
    if pk_val < 25:
        return None
    onset = pk_idx
    for k in range(pk_idx, max(-1, pk_idx - 15), -1):
        if diff[k] < 0.25 * pk_val:
            onset = k + 1
            break
    return {
        "t_onset_s": round(t_start + onset / fps, 3),
        "t_peak_s": round(t_start + pk_idx / fps, 3),
        "peak_px": int(pk_val),
    }


def chuan_hoa_font() -> Path:
    font_dst = GOC / "work" / "dong-bo" / "font.ttf"
    font_dst.parent.mkdir(parents=True, exist_ok=True)
    if not font_dst.is_file():
        src = GOC / "unity" / "ARLab" / "Assets" / "UI" / "Fonts" / "BeVietnamPro-Regular.ttf"
        if src.is_file():
            shutil.copy2(src, font_dst)
    return font_dst


def xuat_video_le(src: Path, t_start: float, dur: float, out_path: Path, vf_extra: str = "", target_w: int = 854, target_h: int = 480):
    filters = ["fps=30"]
    if vf_extra:
        filters.append(vf_extra)
    filters.append(f"scale={target_w}:{target_h}:force_original_aspect_ratio=decrease")
    filters.append(f"pad={target_w}:{target_h}:(ow-iw)/2:(oh-ih)/2:color=black")
    filters.append("setsar=1")
    vf = ",".join(filters)
    cmd = [
        "ffmpeg",
        "-y",
        "-v",
        "error",
        "-i",
        str(src),
        "-ss",
        f"{t_start:.4f}",
        "-t",
        f"{dur:.4f}",
        "-vf",
        vf,
        "-c:v",
        "libx264",
        "-profile:v",
        "baseline",
        "-level",
        "3.1",
        "-pix_fmt",
        "yuv420p",
        "-crf",
        "19",
        "-g",
        "15",
        "-c:a",
        "aac",
        "-b:a",
        "96k",
        "-ar",
        "44100",
        "-movflags",
        "+faststart",
        str(out_path),
    ]
    subprocess.run(cmd, check=True)


def ghep_luoi_3x2(out_dir: Path, tieu_de: str, dur: float, font_path: Path, grid_out: Path):
    """Ghép 5 video đã cắt đồng bộ + ô đồng hồ thứ 6 thành video lưới 3x2 (1536x576)."""
    font_rel = os.path.relpath(font_path, out_dir).replace("\\", "/")
    inputs = []
    for k in THU_TU_GOC:
        inputs.extend(["-i", f"{k}.mp4"])

    tile_w, tile_h = 512, 288
    v_filters = []
    for i, k in enumerate(THU_TU_GOC):
        nhan = NHAN_GOC[k]
        v_filters.append(
            f"[{i}:v]scale={tile_w}:{tile_h},setsar=1,"
            f"drawbox=x=8:y=8:w=96:h=28:color=black@0.65:t=fill,"
            f"drawtext=fontfile='{font_rel}':text='{nhan}':fontcolor=white:fontsize=16:x=16:y=14[v{i}]"
        )
    # Ô thứ 6: nền tối, tên thí nghiệm và đồng hồ t (s) lớn rõ ràng
    v_filters.append(
        f"color=c=#0E1116:s={tile_w}x{tile_h}:r=30:d={dur:.4f},"
        f"drawbox=x=12:y=12:w={tile_w-24}:h={tile_h-24}:color=#2A3444:t=2,"
        f"drawtext=fontfile='{font_rel}':text='{tieu_de}':fontcolor=#9AA4B2:fontsize=20:x=(w-text_w)/2:y=72,"
        f"drawtext=fontfile='{font_rel}':text='t = %{{pts\\:hms}}':fontcolor=#4CC3FF:fontsize=30:x=(w-text_w)/2:y=128,"
        f"drawtext=fontfile='{font_rel}':text='5 GOC DONG BO - 30 FPS':fontcolor=#F5A524:fontsize=16:x=(w-text_w)/2:y=192[v5]"
    )
    layout = (
        "0_0"
        f"|{tile_w}_0"
        f"|{tile_w*2}_0"
        f"|0_{tile_h}"
        f"|{tile_w}_{tile_h}"
        f"|{tile_w*2}_{tile_h}"
    )
    v_filters.append(f"[v0][v1][v2][v3][v4][v5]xstack=inputs=6:layout={layout}[vout]")
    filter_complex = ";".join(v_filters)

    cmd = [
        "ffmpeg",
        "-y",
        "-v",
        "error",
        *inputs,
        "-filter_complex",
        filter_complex,
        "-map",
        "[vout]",
        "-map",
        "0:a?",
        "-t",
        f"{dur:.4f}",
        "-c:v",
        "libx264",
        "-profile:v",
        "baseline",
        "-level",
        "3.1",
        "-pix_fmt",
        "yuv420p",
        "-crf",
        "26",
        "-r",
        "30",
        "-g",
        "15",
        "-c:a",
        "aac",
        "-b:a",
        "64k",
        "-ar",
        "44100",
        "-movflags",
        "+faststart",
        str(grid_out),
    ]
    subprocess.run(cmd, cwd=str(out_dir), check=True)


def tao_anh_kiem_chung(out_dir: Path, dur: float, out_png: Path):
    """Tạo bảng ảnh 3 mốc (t=0.05s, t=giữa, t=cuối-1s) x 5 góc để mắt kiểm đồng bộ và mặt người."""
    moc = [0.05, round(dur * 0.45, 2), round(max(1.0, dur - 1.5), 2)]
    cw, ch = 320, 180
    pad_top = 32
    pad_left = 90
    canvas = Image.new("RGB", (pad_left + cw * 5, pad_top + ch * len(moc)), (14, 17, 22))
    draw = ImageDraw.Draw(canvas)
    try:
        font = ImageFont.truetype(str(out_dir.parent / "font.ttf"), 16)
    except Exception:
        font = ImageFont.load_default()

    for c_idx, k in enumerate(THU_TU_GOC):
        draw.text((pad_left + c_idx * cw + 10, 6), f"{k.upper()}", fill=(245, 165, 36), font=font)

    for r_idx, t in enumerate(moc):
        draw.text((8, pad_top + r_idx * ch + ch // 2 - 10), f"t={t:.2f}s", fill=(76, 195, 255), font=font)
        for c_idx, k in enumerate(THU_TU_GOC):
            vid_p = out_dir / f"{k}.mp4"
            cap = cv2.VideoCapture(str(vid_p))
            cap.set(cv2.CAP_PROP_POS_MSEC, t * 1000.0)
            ok, fr = cap.read()
            cap.release()
            if ok:
                fr = cv2.cvtColor(cv2.resize(fr, (cw, ch)), cv2.COLOR_BGR2RGB)
                canvas.paste(Image.fromarray(fr), (pad_left + c_idx * cw, pad_top + r_idx * ch))
    canvas.save(out_png)


def xu_ly_thi_nghiem(exp_id: str, kho_video: Path, font_path: Path):
    cfg = CAU_HINH_EXP[exp_id]
    src_dir = kho_video / cfg["thu_muc"]
    out_dir = GOC / "work" / "dong-bo" / exp_id
    out_dir.mkdir(parents=True, exist_ok=True)
    print(f"\n=== ĐỒNG BỘ 5 GÓC: {exp_id} ({src_dir}) ===")

    info_goc = {}
    for k, fname in cfg["tep"].items():
        p = src_dir / fname
        if not p.is_file():
            raise FileNotFoundError(f"Thiếu file video gốc: {p}")
        info_goc[k] = ffprobe_info(p)

    # 1. Đo offset âm thanh bằng GCC-PHAT so với góc truoc
    ref_audio = doc_am_thanh(src_dir / cfg["tep"]["truoc"])
    offsets = {}
    for k in THU_TU_GOC:
        p = src_dir / cfg["tep"][k]
        if k == "truoc":
            offsets[k] = {"offset_s": 0.0, "snr": 999.0, "drift_ms": 0.0}
        else:
            sig = doc_am_thanh(p)
            lag, snr, drift = do_lech_va_troi_am_thanh(ref_audio, sig)
            offsets[k] = {"offset_s": round(lag, 4), "snr": round(snr, 2), "drift_ms": round(drift, 2)}

    # 2. Tìm mốc flash LED trên truoc để làm t = 0.00 s (ngay trước khoảnh khắc flash sáng)
    t_fmin, t_fmax = cfg["flash_search_s"]
    flash_truoc = tim_flash_led(src_dir / cfg["tep"]["truoc"], t_fmin, t_fmax)
    if flash_truoc is None:
        raise RuntimeError(f"Không tìm thấy flash LED trong {exp_id}/truoc")
    # Lấy t0_ref ngay trước khi flash bật (trừ 0.03s để thấy flash ở đầu t=0.03..0.15s)
    t0_ref = max(0.0, round(flash_truoc["t_onset_s"] - 0.03, 3))

    # Kiểm tra chéo flash ở các góc còn lại
    flash_kiem = {}
    for k in THU_TU_GOC:
        off = offsets[k]["offset_s"]
        fl = tim_flash_led(src_dir / cfg["tep"][k], max(0.0, t_fmin + off - 0.5), t_fmax + off + 0.5)
        if fl:
            fl["t_ref_from_audio_s"] = round(fl["t_onset_s"] - off, 3)
            fl["av_diff_ms"] = round((fl["t_ref_from_audio_s"] - flash_truoc["t_onset_s"]) * 1000.0, 1)
        flash_kiem[k] = fl

    # 3. Cắt 5 góc đồng bộ về t = 0..duration_s ở 30 fps CFR
    dur = cfg["duration_s"]
    vf_rieng = cfg.get("vf_rieng", {})
    cat_info = {}
    for k in THU_TU_GOC:
        p = src_dir / cfg["tep"][k]
        off = offsets[k]["offset_s"]
        t_start = t0_ref + off
        if t_start < 0:
            raise RuntimeError(f"Góc {k} có t_start âm ({t_start:.3f}s)")
        avail = info_goc[k]["duration_s"] - t_start
        if avail < dur:
            raise RuntimeError(f"Góc {k} chỉ còn {avail:.2f}s < {dur:.2f}s")
        tw, th = (1280, 720) if k in ("truoc", "tren") else (854, 480)
        out_vid = out_dir / f"{k}.mp4"
        xuat_video_le(p, t_start, dur, out_vid, vf_extra=vf_rieng.get(k, ""), target_w=tw, target_h=th)
        cat_info[k] = {
            "source_file": cfg["tep"][k],
            "src_size": f"{info_goc[k]['width']}x{info_goc[k]['height']}",
            "src_avg_fps": info_goc[k]["avg_fps"],
            "offset_s": off,
            "audio_snr": offsets[k]["snr"],
            "drift_ms": offsets[k]["drift_ms"],
            "cut_start_s": round(t_start, 4),
            "flash": flash_kiem[k],
            "out_size_bytes": out_vid.stat().st_size,
        }
        print(
            f"  {k:5s} | src={info_goc[k]['width']}x{info_goc[k]['height']} | off={off:+7.4f}s (SNR={offsets[k]['snr']:5.1f}, drift={offsets[k]['drift_ms']:+4.1f}ms) | cut={t_start:6.3f}s..{t_start+dur:6.3f}s"
        )

    # 4. Ghép video lưới 3x2
    grid_path = out_dir / "video_5goc.mp4"
    ghep_luoi_3x2(out_dir, cfg["tieu_de"], dur, font_path, grid_path)
    grid_mb = grid_path.stat().st_size / 1048576.0
    print(f"  -> Đã ghép {grid_path.name}: {grid_mb:.2f} MB (1536x576, 30 fps CFR, {dur} s)")

    # 5. Ảnh kiểm chứng
    img_path = out_dir / "kiem_chung_dong_bo.png"
    tao_anh_kiem_chung(out_dir, dur, img_path)

    bao_cao = {
        "id": exp_id,
        "t0_ref_truoc_s": t0_ref,
        "flash_truoc_onset_s": flash_truoc["t_onset_s"],
        "duration_s": dur,
        "fps_cfr": 30,
        "frames": int(round(dur * 30)),
        "grid_video": {"file": str(grid_path), "width": 1536, "height": 576, "size_bytes": grid_path.stat().st_size},
        "views": cat_info,
    }
    (out_dir / "dong_bo.json").write_text(json.dumps(bao_cao, ensure_ascii=False, indent=2) + "\n", encoding="utf-8")


def main():
    ap = argparse.ArgumentParser(description=__doc__)
    ap.add_argument("--exp", choices=["boyle", "ostet", "all"], default="all")
    args = ap.parse_args()
    kho = doc_kho_video()
    font_path = chuan_hoa_font()
    ds = ["boyle", "ostet"] if args.exp == "all" else [args.exp]
    for exp_id in ds:
        xu_ly_thi_nghiem(exp_id, kho, font_path)


if __name__ == "__main__":
    main()
