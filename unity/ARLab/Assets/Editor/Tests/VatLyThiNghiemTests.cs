using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using UnityEngine;

public class VatLyThiNghiemTests
{
    static string RepoRoot => Path.GetFullPath(Path.Combine(Application.dataPath, "../../.."));

    [TestCase(21.45f)]
    [TestCase(18.37f)]
    [TestCase(14.47f)]
    public void Boyle_BatBienPV(float hKhiCm)
    {
        const float pV = 2425.7f, hChet = 0.5f;
        float p = VatLyThiNghiem.TinhApSuatBoyle(hKhiCm, pV, hChet);
        Assert.AreEqual(pV, p * (hKhiCm + hChet), 0.1f);
        float hNguoc = VatLyThiNghiem.TinhChieuCaoCotKhi(p, pV, hChet);
        Assert.AreEqual(hKhiCm, hNguoc, 0.01f);
    }

    [Test]
    public void Boyle_GocKimApKe()
    {
        Assert.AreEqual(203.394f, VatLyThiNghiem.GocKimApKeUnityDeg(101.325f), 0.1f);
        Assert.AreEqual(270f, VatLyThiNghiem.GocKimApKeUnityDeg(200f), 0.01f);
    }

    [Test]
    public void Boyle_BaoToanTongMucNuoc()
    {
        var (l0, r0, k0) = VatLyThiNghiem.TinhMucNuocBoyle(21.45f, 21.45f, 0.088f, 0.078f, 0.25f);
        var (l1, r1, k1) = VatLyThiNghiem.TinhMucNuocBoyle(18.0f, 21.45f, 0.088f, 0.078f, 0.25f);
        Assert.AreEqual(l0 + r0, l1 + r1, 1e-4f);
        Assert.Greater(r1, r0);
        Assert.Less(l1, l0);
        Assert.Less(k1, k0);
    }

    [Test]
    public void Boyle_VeDoThiKhongLoiVaToDiem()
    {
        var tex = new Texture2D(160, 100, TextureFormat.RGBA32, false);
        var pts = new List<(float, float)> { (21.45f, 110.5f), (18.0f, 131.1f), (14.47f, 162.0f) };
        VatLyThiNghiem.VeDoThiBoyle(tex, pts, 2425.7f, 0.5f, 16.0f, 147.0f);
        var px = tex.GetPixels32();
        bool coMauDoDiemNay = false;
        foreach (var c in px)
            if (c.r > 200 && c.g < 100) { coMauDoDiemNay = true; break; }
        Object.DestroyImmediate(tex);
        Assert.IsTrue(coMauDoDiemNay);
    }

    [Test]
    public void Ostet_GocCanBangVaDaoChieu()
    {
        const float k = 23.6f;
        Assert.AreEqual(0f, VatLyThiNghiem.TinhGocCanBangOstet(0f, k), 1e-4f);
        Assert.AreEqual(45f, VatLyThiNghiem.TinhGocCanBangOstet(1f / k, k), 0.05f);
        Assert.AreEqual(-45f, VatLyThiNghiem.TinhGocCanBangOstet(-1f / k, k), 0.05f);
    }

    [Test]
    public void Ostet_DaoDongTatDanHoiTu()
    {
        float a = 0f, w = 0f;
        for (int i = 0; i < 250; i++)
            (a, w) = VatLyThiNghiem.BuocKimDaoDongTatDan(a, w, 45f, 0.02f);
        Assert.AreEqual(45f, a, 0.5f);
    }

    [Test]
    public void Ostet_DongDienVaCamUngTu()
    {
        float iThuan = VatLyThiNghiem.TinhDongDienMach(1.5f, 30f, 6f, 1);
        float iNguoc = VatLyThiNghiem.TinhDongDienMach(1.5f, 30f, 6f, -1);
        Assert.AreEqual(-iThuan, iNguoc, 1e-5f);
        float b = VatLyThiNghiem.TinhBDayMicroTesla(0.0424f, 200, 0.095f);
        float bKyVong = 4e-7f * Mathf.PI * 200f * 0.0424f / (2f * 0.095f) * 1e6f;
        Assert.AreEqual(bKyVong, b, 0.01f);
    }

    [Test]
    public void OVideo5Goc_RectUVKhongChongLanVaDungHang()
    {
        var keys = new[] { "truoc", "trai", "phai", "sau", "tren" };
        var rects = new Rect[keys.Length];
        for (int i = 0; i < keys.Length; i++)
        {
            Vector4 uv = OVideo5Goc.RectUV(keys[i]);
            Assert.GreaterOrEqual(uv.x, 0f);
            Assert.GreaterOrEqual(uv.y, 0f);
            Assert.LessOrEqual(uv.x + uv.z, 1.001f);
            Assert.LessOrEqual(uv.y + uv.w, 1.001f);
            rects[i] = new Rect(uv.x + 0.005f, uv.y + 0.005f, uv.z - 0.01f, uv.w - 0.01f);
            if (i < 3) Assert.AreEqual(0.5f, uv.y, 1e-4f);
            else Assert.AreEqual(0.0f, uv.y, 1e-4f);
        }
        for (int i = 0; i < rects.Length; i++)
            for (int j = i + 1; j < rects.Length; j++)
                Assert.IsFalse(rects[i].Overlaps(rects[j]), $"Trùng UV giữa {keys[i]} và {keys[j]}");
    }

    [Test]
    public void DocQuyDao_BoyleCSVThat()
    {
        string p = Path.Combine(RepoRoot, "experiments", "boyle", "tracks", "boyle_thuc_nghiem.csv");
        Assert.IsTrue(File.Exists(p), "Thiếu CSV Boyle: " + p);
        var q = DocQuyDao.TuChuoi(File.ReadAllText(p));
        Assert.GreaterOrEqual(q.SoMau, 700);
        Assert.IsTrue(q.CoCot("h_khi_cm"));
        Assert.IsTrue(q.CoCot("p_abs_kPa"));
        float v0 = q.NoiSuy("h_khi_cm", -1f);
        Assert.AreEqual(q.NoiSuy("h_khi_cm", 0f), v0, 1e-4f);
        float vEnd = q.NoiSuy("p_abs_kPa", 999f);
        Assert.AreEqual(q.NoiSuy("p_abs_kPa", q.ThoiLuong), vEnd, 1e-4f);
        float vMid = q.NoiSuy("p_abs_kPa", 12.5f);
        Assert.Greater(vMid, 100f);
    }

    [Test]
    public void DocQuyDao_OstetCSVThat()
    {
        string p = Path.Combine(RepoRoot, "experiments", "ostet", "tracks", "ostet_thuc_nghiem.csv");
        Assert.IsTrue(File.Exists(p), "Thiếu CSV Oersted: " + p);
        var q = DocQuyDao.TuChuoi(File.ReadAllText(p));
        Assert.GreaterOrEqual(q.SoMau, 900);
        Assert.IsTrue(q.CoCot("I_A"));
        Assert.IsTrue(q.CoCot("alpha_deg"));
        Assert.Less(q.NoiSuy("I_A", 1f), 0.01f);
        Assert.Greater(q.NoiSuy("alpha_deg", 19f), 50f);
    }
}
