"""Phát hành gói thí nghiệm lên Firebase Hosting (GĐ 5).

Dựng firebase/public/ từ experiments/:
    <mã>/<phiên bản>/...   bản chép gói (bỏ .gitkeep)
    catalog.json           danh mục theo docs/05 mục 5
    phat5goc.html          trang phát video 5 góc (tools/video-5-goc)
Kiểm từng gói; gói có cùng phiên bản với bản đang trên máy chủ mà nội dung khác thì dừng (phải tăng "version").

Chạy:
    python tools/phat_hanh_goi.py              dựng và kiểm, không đẩy lên
    python tools/phat_hanh_goi.py --trien-khai dựng, kiểm rồi firebase deploy
"""
import argparse
import hashlib
import json
import re
import shutil
import subprocess
import sys
import urllib.error
import urllib.request
from datetime import datetime
from pathlib import Path

sys.stdout.reconfigure(encoding="utf-8")

GOC = Path(__file__).resolve().parents[1]
MAY_CHU = "https://arlab-thi-nghiem.web.app"
DU_AN = "arlab-thi-nghiem"
SEMVER = re.compile(r"^\d+\.\d+\.\d+$")
TRANG_THAI = {"draft", "review", "published"}
GLB_TOI_DA = 10 * 1024 * 1024   # docs/01: GLB dưới 10 MB


def tai(url):
    """Tải một tệp từ máy chủ; None nếu chưa có (404) hoặc không có mạng."""
    try:
        with urllib.request.urlopen(url, timeout=15) as r:
            return r.read()
    except (urllib.error.URLError, TimeoutError):
        return None


def kiem_goi(thu_muc, goi):
    """Trả danh sách lỗi của một gói (rỗng = đạt)."""
    loi = []
    for truong in ("schemaVersion", "id", "title", "version", "status", "minAppVersion"):
        if not goi.get(truong):
            loi.append(f"thiếu trường {truong}")
    if goi.get("id") != thu_muc.name:
        loi.append(f"id '{goi.get('id')}' khác tên thư mục '{thu_muc.name}'")
    for truong in ("version", "minAppVersion"):
        if goi.get(truong) and not SEMVER.match(goi[truong]):
            loi.append(f"{truong} '{goi[truong]}' không theo dạng chính.phụ.sửa")
    if goi.get("status") not in TRANG_THAI:
        loi.append(f"status '{goi.get('status')}' không thuộc {sorted(TRANG_THAI)}")
    mo_hinh = (goi.get("scene") or {}).get("staticModel")
    if mo_hinh:
        p = thu_muc / mo_hinh
        if not p.is_file():
            loi.append(f"thiếu tệp mô hình {mo_hinh}")
        elif p.stat().st_size > GLB_TOI_DA:
            loi.append(f"{mo_hinh} nặng {p.stat().st_size / 1048576:.1f} MB (tối đa 10 MB)")
    return loi


def cac_tep(thu_muc):
    return sorted(p for p in thu_muc.rglob("*") if p.is_file() and not p.name.startswith("."))


def dung(ra, kiem_may_chu=True):
    """Dựng thư mục hosting; trả (danh mục, số lỗi)."""
    if ra.exists():
        shutil.rmtree(ra)
    ra.mkdir(parents=True)
    cu = {}
    if kiem_may_chu:
        b = tai(MAY_CHU + "/catalog.json")
        cu = {m["id"]: m for m in json.loads(b)["experiments"]} if b else {}
        print(f"Máy chủ hiện có {len(cu)} gói" if b else "Máy chủ chưa có catalog.json (lần phát hành đầu hoặc không có mạng)")

    muc, so_loi = [], 0
    for thu_muc in sorted(p for p in (GOC / "experiments").iterdir() if (p / "experiment.json").is_file()):
        raw = (thu_muc / "experiment.json").read_bytes()
        goi = json.loads(raw)
        loi = kiem_goi(thu_muc, goi)
        m = cu.get(goi.get("id"))
        if not loi and m and m.get("version") == goi["version"]:
            # cùng phiên bản: nội dung phải y hệt bản đã phát hành (không ghi đè phiên bản cũ)
            ban_cu = tai(f"{MAY_CHU}/{m['path']}experiment.json")
            tong = sum(p.stat().st_size for p in cac_tep(thu_muc))
            if ban_cu is not None and (ban_cu != raw or m.get("sizeBytes") != tong):
                loi.append(f"nội dung khác bản {goi['version']} đã phát hành: tăng 'version' rồi phát hành lại")
        if loi:
            so_loi += len(loi)
            for s in loi:
                print(f"  LỖI {thu_muc.name}: {s}")
            continue

        dich = ra / goi["id"] / goi["version"]
        tong = 0
        for p in cac_tep(thu_muc):
            q = dich / p.relative_to(thu_muc)
            q.parent.mkdir(parents=True, exist_ok=True)
            shutil.copy2(p, q)
            tong += p.stat().st_size
        muc.append({"id": goi["id"], "title": goi["title"], "version": goi["version"],
                    "minAppVersion": goi["minAppVersion"], "path": f"{goi['id']}/{goi['version']}/", "sizeBytes": tong})
        moi = "mới" if goi["id"] not in cu else ("cập nhật" if cu[goi["id"]]["version"] != goi["version"] else "giữ nguyên")
        print(f"  {goi['id']} {goi['version']} ({goi['status']}, {tong / 1024:.0f} KB): {moi}")

    # shortcut: chỉ giữ phiên bản hiện tại của mỗi gói trên máy chủ (deploy thay cả site); app cũ vẫn chạy nhờ bản đã lưu trong máy.
    # Khi cần giữ nhiều phiên bản cùng lúc thì tải bản cũ về firebase/public trước khi deploy.
    danh_muc = {"catalogVersion": 1, "updatedAt": datetime.now().strftime("%Y-%m-%d %H:%M"), "experiments": muc}
    (ra / "catalog.json").write_text(json.dumps(danh_muc, ensure_ascii=False, indent=2) + "\n", encoding="utf-8")
    shutil.copy2(GOC / "tools" / "video-5-goc" / "phat5goc.html", ra / "phat5goc.html")
    return danh_muc, so_loi


def kiem_sau_trien_khai(danh_muc):
    """Tải lại từ máy chủ: catalog khớp, mọi tệp experiment.json đọc được."""
    b = tai(MAY_CHU + "/catalog.json")
    if b is None or json.loads(b)["experiments"] != danh_muc["experiments"]:
        print("LỖI: catalog.json trên máy chủ không khớp bản vừa dựng")
        return False
    for m in danh_muc["experiments"]:
        if tai(f"{MAY_CHU}/{m['path']}experiment.json") is None:
            print(f"LỖI: không tải được {m['path']}experiment.json")
            return False
    print(f"Máy chủ đã có {len(danh_muc['experiments'])} gói: {MAY_CHU}/catalog.json")
    return True


def main():
    ap = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    ap.add_argument("--trien-khai", action="store_true", help="đẩy lên Firebase Hosting sau khi dựng")
    ap.add_argument("--ra", type=Path, default=GOC / "firebase" / "public", help="thư mục dựng (mặc định firebase/public)")
    a = ap.parse_args()

    danh_muc, so_loi = dung(a.ra)
    if so_loi:
        print(f"Dừng: {so_loi} lỗi, chưa phát hành.")
        return 1
    print(f"Đã dựng {a.ra} ({len(danh_muc['experiments'])} gói).")
    if not a.trien_khai:
        return 0
    firebase = shutil.which("firebase") or "firebase"
    r = subprocess.run([firebase, "deploy", "--only", "hosting", "--project", DU_AN, "--non-interactive"], cwd=GOC / "firebase")
    if r.returncode:
        print("LỖI: firebase deploy thất bại")
        return 1
    return 0 if kiem_sau_trien_khai(danh_muc) else 1


if __name__ == "__main__":
    sys.exit(main())
