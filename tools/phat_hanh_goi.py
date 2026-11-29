"""Phát hành gói thí nghiệm lên Firebase Hosting (GĐ 5).

Dựng firebase/public/ từ experiments/:
    <mã>/<phiên bản>/...   bản chép gói (bỏ .gitkeep)
    catalog.json           danh mục theo docs/05 mục 5
    phat5goc.html          trang phát video 5 góc (tools/video-5-goc)
    app.json               kênh cập nhật app (chép từ tools/app.json)
    app/                   trang cài app có mã QR (chép từ firebase/app)
Từ chối phát hành (thoát mã 1, in lí do) khi một gói: thiếu id / title / version / minAppVersion / scene (docs/05);
version hoặc minAppVersion sai dạng x.y.z; id khác tên thư mục; thiếu tệp mô hình; có tệp > 20 MB;
cùng phiên bản với bản đang trên máy chủ mà nội dung khác (thư mục gói lưu đệm 1 năm: phải tăng "version");
status "draft" ở phiên bản chưa có trên máy chủ mà chưa ghi "publish": true.

Chạy:
    python tools/phat_hanh_goi.py              dựng và kiểm, không đẩy lên (giống --kiem-tra)
    python tools/phat_hanh_goi.py --kiem-tra   dùng trong GitHub Actions trước bước deploy
    python tools/phat_hanh_goi.py --trien-khai dựng, kiểm rồi firebase deploy (máy có Firebase CLI đã đăng nhập)
Test: python -m unittest tools/test_phat_hanh_goi.py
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
from datetime import datetime, timedelta, timezone
from pathlib import Path

sys.stdout.reconfigure(encoding="utf-8")

GOC = Path(__file__).resolve().parents[1]
MAY_CHU = "https://arlab-thi-nghiem.web.app"
DU_AN = "arlab-thi-nghiem"
SEMVER = re.compile(r"^\d+\.\d+\.\d+$")
TRANG_THAI = {"draft", "review", "published"}
TEP_TOI_DA = 20 * 1024 * 1024   # phiếu vận hành không phụ thuộc PC, mục 3.A
GLB_NEN = 10 * 1024 * 1024      # docs/01: GLB nên dưới 10 MB (chỉ cảnh báo)
GIO_VN = timezone(timedelta(hours=7))   # máy GitHub Actions chạy giờ UTC; app hiện updatedAt cho thầy đọc


class LoiMang(Exception):
    """Không kết nối được máy chủ: không được bỏ qua bước so với bản đã phát hành."""


def tai(url):
    """Tải một tệp từ máy chủ; None nếu máy chủ trả 404; LoiMang nếu không kết nối được."""
    try:
        with urllib.request.urlopen(url, timeout=15) as r:
            return r.read()
    except urllib.error.HTTPError as e:
        if e.code == 404:
            return None
        raise LoiMang(f"{url}: HTTP {e.code}") from e
    except (urllib.error.URLError, TimeoutError) as e:
        raise LoiMang(f"{url}: {e}") from e


def kiem_goi(thu_muc, goi, ban_tren_may_chu=None):
    """Trả danh sách lỗi của một gói (rỗng = đạt). ban_tren_may_chu: phiên bản gói này đang có trên máy chủ (None nếu chưa có)."""
    loi = []
    for truong in ("schemaVersion", "id", "title", "version", "status", "minAppVersion"):
        if not goi.get(truong):
            loi.append(f"thiếu trường {truong}")
    if not isinstance(goi.get("scene"), dict):
        loi.append("thiếu trường scene")
    if goi.get("id") != thu_muc.name:
        loi.append(f"id '{goi.get('id')}' khác tên thư mục '{thu_muc.name}'")
    for truong in ("version", "minAppVersion"):
        if goi.get(truong) and not SEMVER.match(goi[truong]):
            loi.append(f"{truong} '{goi[truong]}' không theo dạng chính.phụ.sửa")
    if goi.get("status") not in TRANG_THAI:
        loi.append(f"status '{goi.get('status')}' không thuộc {sorted(TRANG_THAI)}")
    # gói nháp đã lên máy chủ đúng phiên bản này thì giữ nguyên; phiên bản nháp mới phải ghi rõ "publish": true
    if goi.get("status") == "draft" and goi.get("publish") is not True and ban_tren_may_chu != goi.get("version"):
        loi.append('gói đang "draft": thêm "publish": true vào experiment.json nếu muốn phát hành bản nháp này')
    mo_hinh = (goi.get("scene") or {}).get("staticModel") if isinstance(goi.get("scene"), dict) else None
    if mo_hinh and not (thu_muc / mo_hinh).is_file():
        loi.append(f"thiếu tệp mô hình {mo_hinh}")
    for p in cac_tep(thu_muc):
        if p.stat().st_size > TEP_TOI_DA:
            loi.append(f"{p.relative_to(thu_muc).as_posix()} nặng {p.stat().st_size / 1048576:.1f} MB (tối đa 20 MB)")
        elif p.suffix == ".glb" and p.stat().st_size > GLB_NEN:
            print(f"  CẢNH BÁO {thu_muc.name}: {p.name} nặng {p.stat().st_size / 1048576:.1f} MB, nên dưới 10 MB")
    return loi


def cac_tep(thu_muc):
    return sorted(p for p in thu_muc.rglob("*") if p.is_file() and not p.name.startswith("."))


def dung(ra, kiem_may_chu=True, nguon=None):
    """Dựng thư mục hosting từ thư mục gói <nguon> (mặc định experiments/); trả (danh mục, số lỗi)."""
    nguon = nguon or GOC / "experiments"
    if ra.exists():
        shutil.rmtree(ra)
    ra.mkdir(parents=True)
    cu = {}
    if kiem_may_chu:
        b = tai(MAY_CHU + "/catalog.json")
        cu = {m["id"]: m for m in json.loads(b)["experiments"]} if b else {}
        print(f"Máy chủ hiện có {len(cu)} gói" if b else "Máy chủ chưa có catalog.json (lần phát hành đầu hoặc không có mạng)")

    muc, so_loi = [], 0
    for thu_muc in sorted(p for p in nguon.iterdir() if (p / "experiment.json").is_file()):
        raw = (thu_muc / "experiment.json").read_bytes()
        try:
            goi = json.loads(raw)
        except json.JSONDecodeError as e:
            print(f"  LỖI {thu_muc.name}: experiment.json không đọc được ({e})")
            so_loi += 1
            continue
        m = cu.get(goi.get("id"))
        loi = kiem_goi(thu_muc, goi, m.get("version") if m else None)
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
    danh_muc = {"catalogVersion": 1, "updatedAt": datetime.now(GIO_VN).strftime("%Y-%m-%d %H:%M"), "experiments": muc}
    (ra / "catalog.json").write_text(json.dumps(danh_muc, ensure_ascii=False, indent=2) + "\n", encoding="utf-8")
    shutil.copy2(GOC / "tools" / "video-5-goc" / "phat5goc.html", ra / "phat5goc.html")
    if (GOC / "tools" / "app.json").is_file():
        shutil.copy2(GOC / "tools" / "app.json", ra / "app.json")
    shutil.copytree(GOC / "firebase" / "app", ra / "app")
    return danh_muc, so_loi


def kiem_sau_trien_khai(danh_muc):
    """Tải lại từ máy chủ: catalog khớp, mọi tệp experiment.json đọc được."""
    try:
        b = tai(MAY_CHU + "/catalog.json")
    except LoiMang as e:
        print(f"LỖI: không tải lại được catalog để đối chiếu ({e})")
        return False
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
    ap.add_argument("--kiem-tra", action="store_true", help="chỉ dựng và kiểm (mặc định); dùng trong GitHub Actions")
    ap.add_argument("--ra", type=Path, default=GOC / "firebase" / "public", help="thư mục dựng (mặc định firebase/public)")
    a = ap.parse_args()

    try:
        danh_muc, so_loi = dung(a.ra)
    except LoiMang as e:
        print(f"Dừng: không đọc được danh mục trên máy chủ để so phiên bản ({e}). Chưa phát hành.")
        return 1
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
