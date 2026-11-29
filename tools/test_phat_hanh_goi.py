"""Test cho tools/phat_hanh_goi.py: mỗi quy tắc từ chối phát hành một ca. Chạy: python -m unittest tools/test_phat_hanh_goi.py"""
import contextlib
import io
import json
import sys
import tempfile
import unittest
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent))
import phat_hanh_goi as ph  # noqa: E402


def goi_mau(**doi):
    g = {"schemaVersion": "0.1", "id": "thu", "title": "Thử", "version": "1.0.0", "status": "published",
         "minAppVersion": "0.1.0", "scene": {"staticModel": "model/scene.glb"}}
    g.update(doi)
    return {k: v for k, v in g.items() if v is not None}


class PhatHanhGoi(unittest.TestCase):
    def setUp(self):
        self.tmp = tempfile.TemporaryDirectory()
        self.nguon = Path(self.tmp.name) / "experiments"
        self.ra = Path(self.tmp.name) / "public"
        self.may_chu = {}            # url → bytes giả lập máy chủ; thiếu = 404
        self.mat_mang = False
        self.tai_goc = ph.tai
        ph.tai = self.tai_gia

    def tearDown(self):
        ph.tai = self.tai_goc
        self.tmp.cleanup()

    def tai_gia(self, url):
        if self.mat_mang:
            raise ph.LoiMang(url)
        return self.may_chu.get(url)

    def tao_goi(self, goi, glb=b"glTF" + b"\0" * 100, id_thu_muc=None):
        d = self.nguon / (id_thu_muc or goi.get("id", "thu"))
        (d / "model").mkdir(parents=True)
        if glb is not None:
            (d / "model" / "scene.glb").write_bytes(glb)
        raw = json.dumps(goi, ensure_ascii=False).encode("utf-8")
        (d / "experiment.json").write_bytes(raw)
        return d, raw

    def dung(self):
        with contextlib.redirect_stdout(io.StringIO()) as ra:
            danh_muc, so_loi = ph.dung(self.ra, nguon=self.nguon)
        return danh_muc, so_loi, ra.getvalue()

    def dat_may_chu(self, goi, raw, size):
        self.may_chu[ph.MAY_CHU + "/catalog.json"] = json.dumps({"experiments": [
            {"id": goi["id"], "version": goi["version"], "path": f"{goi['id']}/{goi['version']}/", "sizeBytes": size}]}).encode()
        self.may_chu[f"{ph.MAY_CHU}/{goi['id']}/{goi['version']}/experiment.json"] = raw

    def test_goi_dung_duoc_phat_hanh(self):
        self.tao_goi(goi_mau())
        dm, so_loi, _ = self.dung()
        self.assertEqual(so_loi, 0)
        self.assertEqual(dm["experiments"][0]["path"], "thu/1.0.0/")
        self.assertTrue((self.ra / "thu" / "1.0.0" / "model" / "scene.glb").is_file())
        self.assertTrue((self.ra / "catalog.json").is_file())

    def test_thieu_truong_bat_buoc(self):
        for truong in ("id", "title", "version", "minAppVersion", "scene"):
            with self.subTest(truong=truong):
                self.tearDown(); self.setUp()
                self.tao_goi(goi_mau(**{truong: None}), id_thu_muc="thu")
                _, so_loi, ra = self.dung()
                self.assertGreater(so_loi, 0, ra)
                self.assertIn("thiếu trường " + truong if truong != "id" else "id", ra)

    def test_phien_ban_sai_dang(self):
        self.tao_goi(goi_mau(version="1.0", minAppVersion="0.4"))
        _, so_loi, ra = self.dung()
        self.assertEqual(so_loi, 2, ra)
        self.assertIn("không theo dạng chính.phụ.sửa", ra)

    def test_tep_qua_20_mb(self):
        d, _ = self.tao_goi(goi_mau())
        with open(d / "model" / "scene.glb", "r+b") as f:   # tệp thưa: không ghi thật 21 MB
            f.seek(21 * 1024 * 1024)
            f.write(b"\0")
        _, so_loi, ra = self.dung()
        self.assertEqual(so_loi, 1, ra)
        self.assertIn("tối đa 20 MB", ra)

    def test_thieu_tep_mo_hinh(self):
        self.tao_goi(goi_mau(), glb=None)
        _, so_loi, ra = self.dung()
        self.assertIn("thiếu tệp mô hình", ra)

    def test_ban_nhap_can_publish(self):
        self.tao_goi(goi_mau(status="draft"))
        _, so_loi, ra = self.dung()
        self.assertEqual(so_loi, 1, ra)
        self.assertIn('"publish": true', ra)

    def test_ban_nhap_co_publish_thi_duoc(self):
        self.tao_goi(goi_mau(status="draft", publish=True))
        self.assertEqual(self.dung()[1], 0)

    def test_ban_nhap_da_co_tren_may_chu_thi_giu_nguyen(self):
        g = goi_mau(status="draft")
        d, raw = self.tao_goi(g)
        self.dat_may_chu(g, raw, sum(p.stat().st_size for p in ph.cac_tep(d)))
        _, so_loi, ra = self.dung()
        self.assertEqual(so_loi, 0, ra)
        self.assertIn("giữ nguyên", ra)

    def test_cung_phien_ban_noi_dung_khac(self):
        g = goi_mau()
        d, raw = self.tao_goi(g)
        self.dat_may_chu(g, raw.replace(b"Th", b"Kh"), sum(p.stat().st_size for p in ph.cac_tep(d)))
        _, so_loi, ra = self.dung()
        self.assertEqual(so_loi, 1, ra)
        self.assertIn("tăng 'version'", ra)

    def test_mat_mang_thi_dung(self):
        self.tao_goi(goi_mau())
        self.mat_mang = True
        with self.assertRaises(ph.LoiMang):
            self.dung()


if __name__ == "__main__":
    unittest.main()
