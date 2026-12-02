"""Đóng gói 2 thí nghiệm Boyle và Oersted (từ kết quả phân tích & đồng bộ 5 góc) sang experiments/.

Chuẩn định dạng gói schemaVersion "0.1" (docs/05-DINH-DANG-GOI-THI-NGHIEM.md), trạng thái "draft"
(KHÔNG thêm "publish": true để chờ thầy kiểm chứng trước khi phát hành).

Chạy (từ gốc repo):
  python pipeline/6_dong_goi/dong_goi_thi_nghiem.py
"""
import json
import shutil
import sys
from pathlib import Path

sys.stdout.reconfigure(encoding="utf-8")

GOC = Path(__file__).resolve().parents[2]
WORK_DB = GOC / "work" / "dong-bo"
WORK_PT = GOC / "work" / "phan-tich"
EXP_DIR = GOC / "experiments"


def _doc_json(p: Path) -> dict:
    if not p.is_file():
        raise FileNotFoundError(f"Thiếu tệp đầu vào: {p}")
    return json.loads(p.read_text(encoding="utf-8"))


def _tom_tat_dong_bo(db: dict) -> dict:
    out = {}
    for k, v in (db.get("angles") or {}).items():
        if isinstance(v, dict):
            out[k] = {
                "offset_s": v.get("offset_s", 0.0),
                "snr": v.get("snr"),
                "drift_end_ms": v.get("drift_end_ms"),
            }
    return {
        "fps": db.get("fps", 30),
        "duration_s": db.get("duration_s"),
        "grid_layout": "3x2 (truoc, trai, phai / sau, tren, trong) 1536x576",
        "angles": out,
    }


def dong_goi_boyle():
    kq = _doc_json(WORK_PT / "boyle" / "ket_qua_boyle.json")
    db = _doc_json(WORK_DB / "boyle" / "dong_bo.json")

    dst = EXP_DIR / "boyle"
    (dst / "tracks").mkdir(parents=True, exist_ok=True)
    (dst / "media").mkdir(parents=True, exist_ok=True)
    if not (dst / "model" / "scene.glb").is_file():
        raise FileNotFoundError(f"Thiếu GLB: {dst / 'model' / 'scene.glb'}")
    if not (dst / "media" / "thumb.png").is_file():
        raise FileNotFoundError(f"Thiếu thumb: {dst / 'media' / 'thumb.png'}")

    csv_src = WORK_PT / "boyle" / "boyle_thuc_nghiem.csv"
    vid_src = WORK_DB / "boyle" / "video_5goc.mp4"
    shutil.copy2(csv_src, dst / "tracks" / "boyle_thuc_nghiem.csv")
    shutil.copy2(vid_src, dst / "media" / "video_5goc.mp4")

    pV = float(kq["pV_const_kPa_cm"])
    dpV = float(kq["pV_uncertainty_kPa_cm"])

    manifest = {
        "schemaVersion": "0.1",
        "id": "boyle",
        "title": "Khảo sát định luật Boyle (quá trình đẳng nhiệt)",
        "subject": {"grades": [10, 12], "topic": "nhiet-hoc"},
        "version": "0.1.0",
        "status": "draft",
        "minAppVersion": "0.5.0",
        "world": {"handedness": "right", "up": "+Y", "unit": "m"},
        "anchor": {"type": "plane", "markerId": None, "physicalWidthM": None},
        "scene": {"staticModel": "model/scene.glb"},
        "objects": [
            {"id": "muc-nuoc-trai", "label": "Cột nước nhánh trái", "node": "MucNuocTrai", "track": "tracks/boyle_thuc_nghiem.csv"},
            {"id": "muc-nuoc-phai", "label": "Cột nước nhánh phải", "node": "MucNuocPhai", "track": "tracks/boyle_thuc_nghiem.csv"},
            {"id": "cot-khi", "label": "Cột khí nén đẳng nhiệt", "node": "CotKhi", "track": "tracks/boyle_thuc_nghiem.csv"},
            {"id": "kim-ap-ke", "label": "Kim áp kế Bourdon", "node": "KimApKe", "track": "tracks/boyle_thuc_nghiem.csv"},
            {"id": "banh-da", "label": "Bánh đà bơm tay quay", "node": "BanhDa", "track": "tracks/boyle_thuc_nghiem.csv"},
        ],
        "timeline": {
            "t0": "bat-dau-dong-bo",
            "durationS": kq["duration_s"],
            "sampleRateHz": 30,
            "duration": kq["duration_s"],
            "fps": 30,
            "defaultSpeed": 1.0,
            "videoGrid": "media/video_5goc.mp4",
        },
        "overlays": [
            {"type": "graph", "object": "cot-khi", "x": "h_khi_cm", "y": "p_abs_kPa"},
            {"type": "ruler", "from": [0.095, 0.024, 0], "to": [0.095, 0.274, 0]},
        ],
        "results": [
            {
                "symbol": "p(h+h0)",
                "label": "Tích áp suất – chiều cao cột khí",
                "value": round(pV, 1),
                "uncertainty": dpV,
                "unit": "kPa·cm",
                "method": "Khớp p_abs·(h_khí + h_chết) trên 750 khung từ video đồng bộ 5 góc",
                "note": f"h_chết = {kq['h_chet_cm']} cm; 3 bậc nén: 103,0 → 133,2 → 160,9 kPa.",
            },
            {
                "symbol": "R²",
                "label": "Hệ số xác định mô hình đẳng nhiệt",
                "value": kq["R2"],
                "uncertainty": 0.01,
                "unit": "",
                "method": "Đối chiếu p_đo từ góc kim áp kế Bourdon với C/(h_khí + h_chết)",
            },
            {
                "symbol": "RMSE_p",
                "label": "Sai số toàn phương trung bình áp suất",
                "value": kq["rmse_p_kPa"],
                "uncertainty": 0.5,
                "unit": "kPa",
                "method": "Sai lệch thực nghiệm trên 750 khung (15 khung bị tay che được nội suy)",
            },
        ],
        "provenance": {
            "session": "02_Video_Goc/Boyle (5 góc quay @ 30 fps, đồng bộ GCC-PHAT <= 0,81 ms)",
            "cameras": 5,
            "pipelineVersion": "0.5.0",
            "method": kq["method"],
            "scaleSource": "Thước 0-30 cm trên giá chuẩn hoá trực tiếp chiều cao cột khí/nước; kích thước bệ bơm & áp kế ước lượng theo tỉ lệ ảnh, chưa đo thước kẹp.",
            "syncSummary": _tom_tat_dong_bo(db),
            "createdAt": "2026-12-01",
        },
    }
    (dst / "experiment.json").write_text(json.dumps(manifest, ensure_ascii=False, indent=2) + "\n", encoding="utf-8")
    print(f"ĐÓNG GÓI XONG boyle: {(dst / 'media' / 'video_5goc.mp4').stat().st_size / 1048576:.2f} MB video, GLB {(dst / 'model' / 'scene.glb').stat().st_size / 1024:.0f} KB")


def dong_goi_ostet():
    kq = _doc_json(WORK_PT / "ostet" / "ket_qua_ostet.json")
    db = _doc_json(WORK_DB / "ostet" / "dong_bo.json")

    dst = EXP_DIR / "ostet"
    (dst / "tracks").mkdir(parents=True, exist_ok=True)
    (dst / "media").mkdir(parents=True, exist_ok=True)
    if not (dst / "model" / "scene.glb").is_file():
        raise FileNotFoundError(f"Thiếu GLB: {dst / 'model' / 'scene.glb'}")
    if not (dst / "media" / "thumb.png").is_file():
        raise FileNotFoundError(f"Thiếu thumb: {dst / 'media' / 'thumb.png'}")

    csv_src = WORK_PT / "ostet" / "ostet_thuc_nghiem.csv"
    vid_src = WORK_DB / "ostet" / "video_5goc.mp4"
    shutil.copy2(csv_src, dst / "tracks" / "ostet_thuc_nghiem.csv")
    shutil.copy2(vid_src, dst / "media" / "video_5goc.mp4")

    db0 = round(float(kq["B0_uT_est"]) * float(kq["I45_uncertainty_A"]) / max(1e-4, float(kq["I45_A"])), 1)
    manifest = {
        "schemaVersion": "0.1",
        "id": "ostet",
        "title": "Khảo sát tác dụng từ của dòng điện (La bàn tang)",
        "subject": {"grades": [11, 12], "topic": "tu-hoc"},
        "version": "0.1.0",
        "status": "draft",
        "minAppVersion": "0.5.0",
        "world": {"handedness": "right", "up": "+Y", "unit": "m"},
        "anchor": {"type": "plane", "markerId": None, "physicalWidthM": None},
        "scene": {"staticModel": "model/scene.glb"},
        "objects": [
            {"id": "kim-la-ban", "label": "Cụm kim la bàn & kim chỉ nhôm", "node": "KimLaBan", "track": "tracks/ostet_thuc_nghiem.csv"},
            {"id": "con-chay", "label": "Con chạy biến trở", "node": "ConChay", "track": "tracks/ostet_thuc_nghiem.csv"},
            {"id": "num-chinh-dong", "label": "Núm chỉnh điện áp nguồn KHST", "node": "NumChinhDong", "track": "tracks/ostet_thuc_nghiem.csv"},
            {"id": "man-hinh-led", "label": "Màn hình LED U / I (KHST)", "node": "ManHinhLED", "track": "tracks/ostet_thuc_nghiem.csv"},
        ],
        "timeline": {
            "t0": "bat-dau-dong-bo",
            "durationS": kq["duration_s"],
            "sampleRateHz": 30,
            "duration": kq["duration_s"],
            "fps": 30,
            "defaultSpeed": 1.0,
            "videoGrid": "media/video_5goc.mp4",
        },
        "overlays": [
            {"type": "vector", "object": "kim-la-ban", "quantity": "magnetic_field"},
            {"type": "graph", "object": "kim-la-ban", "x": "I_A", "y": "alpha_deg"},
        ],
        "results": [
            {
                "symbol": "k",
                "label": "Hệ số la bàn tang tan(α)/I",
                "value": kq["k_tan_per_A"],
                "uncertainty": kq["k_uncertainty"],
                "unit": "A⁻¹",
                "method": "Khớp Angular MLE α = arctan(k·I) trên 945 khung từ tren.mp4 & truoc.mp4",
            },
            {
                "symbol": "I₄₅",
                "label": "Dòng điện ứng với góc lệch α = 45°",
                "value": kq["I45_A"],
                "uncertainty": kq["I45_uncertainty_A"],
                "unit": "A",
                "method": "Suy từ 1/k (B_dây = B₀); khớp trực quan mốc t = 13 s & 29 s (0,04 A)",
            },
            {
                "symbol": "B₀ (ước lượng)",
                "label": "Thành phần ngang từ trường Trái Đất ước lượng",
                "value": kq["B0_uT_est"],
                "uncertainty": db0,
                "unit": "µT",
                "method": "B₀ = μ₀·N·I₄₅ / (2R) với R = 0,095 m, N = 200 vòng (ƯỚC LƯỢNG)",
                "note": kq["note_B0"],
            },
            {
                "symbol": "R²",
                "label": "Hệ số xác định đường cong α = arctan(k·I)",
                "value": kq["R2_alpha"],
                "uncertainty": 0.02,
                "unit": "",
                "method": f"RMSE góc = {kq['rmse_alpha_deg']}° (nếu bù trễ quán tính kim {kq['lag_s_inertia']} s: R² = {kq['R2_alpha_lagged']}, RMSE = {kq['rmse_alpha_lagged_deg']}°)",
            },
        ],
        "provenance": {
            "session": "02_Video_Goc/Ostet (5 góc quay @ 30 fps, đồng bộ GCC-PHAT <= 0,76 ms)",
            "cameras": 5,
            "pipelineVersion": "0.5.0",
            "method": kq["method"],
            "scaleSource": "ƯỚC LƯỢNG kích thước vỏ nguồn KHST, biến trở và bán kính vòng dây R=0,095 m, N=200 vòng; cần thầy đo R và xác nhận cọc N để chốt B₀ tuyệt đối.",
            "syncSummary": _tom_tat_dong_bo(db),
            "createdAt": "2026-12-01",
        },
    }
    (dst / "experiment.json").write_text(json.dumps(manifest, ensure_ascii=False, indent=2) + "\n", encoding="utf-8")
    print(f"ĐÓNG GÓI XONG ostet: {(dst / 'media' / 'video_5goc.mp4').stat().st_size / 1048576:.2f} MB video, GLB {(dst / 'model' / 'scene.glb').stat().st_size / 1024:.0f} KB")


def main():
    dong_goi_boyle()
    dong_goi_ostet()


if __name__ == "__main__":
    main()
