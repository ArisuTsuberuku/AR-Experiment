using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Các hàm vật lí thuần cho thí nghiệm Boyle (đẳng nhiệt), Oersted (la bàn tang)
/// và ánh xạ UV của video lưới 5 góc 3×2. Tách rời MonoBehaviour để kiểm thử EditMode trực tiếp.
/// </summary>
public static class VatLyThiNghiem
{
    public const float Mu0 = 4e-7f * Mathf.PI;

    // ------------------------------------------------------------------ Định luật Boyle: p(h + h_chết) = const
    public static float TinhApSuatBoyle(float hKhiCm, float pVConst, float hChetCm)
    {
        return pVConst / Mathf.Max(0.5f, hKhiCm + hChetCm);
    }

    public static float TinhChieuCaoCotKhi(float pAbsKPa, float pVConst, float hChetCm)
    {
        return Mathf.Max(0.5f, pVConst / Mathf.Max(10f, pAbsKPa) - hChetCm);
    }

    /// <summary>Góc xoay trục Z (độ) của nút KimApKe trong Unity: 0×10^5 Pa = 135°, 1×10^5 = 202.5°, 2×10^5 = 270°.</summary>
    public static float GocKimApKeUnityDeg(float pAbsKPa, float goc0Deg = 135f, float degPer100kPa = 67.5f)
    {
        return goc0Deg + (pAbsKPa / 100f) * degPer100kPa;
    }

    /// <summary>
    /// Bảo toàn thể tích nước giữa hai nhánh thông nhau: khi cột khí nén giảm Δh, mực nước nhánh phải tăng Δh và nhánh trái giảm Δh.
    /// </summary>
    public static (float hTraiM, float hPhaiM, float hCotKhiM) TinhMucNuocBoyle(
        float hKhiCm, float hKhi0Cm, float hTrai0M, float hPhai0M, float hOngM)
    {
        float deltaM = (hKhi0Cm - hKhiCm) * 0.01f;
        float hMin = 0.015f;
        float hMax = Mathf.Max(hMin + 0.01f, hOngM - 0.015f);
        float hPhai = Mathf.Clamp(hPhai0M + deltaM, hMin, hMax);
        float hTrai = Mathf.Clamp(hTrai0M - deltaM, hMin, hMax);
        float hKhiM = Mathf.Clamp(hOngM - 0.004f - hPhai, 0.01f, hOngM - 0.01f);
        return (hTrai, hPhai, hKhiM);
    }

    /// <summary>Vẽ đồ thị p(h_khi) lên Texture2D (đường cong Boyle + điểm đo + trạng thái hiện tại).</summary>
    public static void VeDoThiBoyle(
        Texture2D tex, IReadOnlyList<(float hCm, float pKPa)> diemDo,
        float pVConst, float hChetCm, float hHienTai, float pHienTai)
    {
        if (tex == null) return;
        int w = tex.width, h = tex.height;
        var buf = new Color32[w * h];
        var nen = new Color32(0x14, 0x1A, 0x22, 0xFF);
        var luoi = new Color32(0x28, 0x33, 0x42, 0xFF);
        var duongLt = new Color32(0x4C, 0xC3, 0xFF, 0xFF);
        var diemGhi = new Color32(0xF5, 0xA5, 0x24, 0xFF);
        var diemNay = new Color32(0xF0, 0x52, 0x52, 0xFF);
        for (int i = 0; i < buf.Length; i++) buf[i] = nen;

        int padL = 18, padR = 10, padB = 16, padT = 10;
        int pw = Mathf.Max(10, w - padL - padR), ph = Mathf.Max(10, h - padB - padT);
        const float hMin = 8f, hMax = 25f, pMin = 80f, pMax = 230f;

        int ToX(float hc) => padL + Mathf.RoundToInt(Mathf.Clamp01((hc - hMin) / (hMax - hMin)) * (pw - 1));
        int ToY(float pk) => padB + Mathf.RoundToInt(Mathf.Clamp01((pk - pMin) / (pMax - pMin)) * (ph - 1));

        void Cham(int cx, int cy, int r, Color32 c)
        {
            for (int dy = -r; dy <= r; dy++)
            {
                int yy = cy + dy;
                if (yy < 0 || yy >= h) continue;
                for (int dx = -r; dx <= r; dx++)
                {
                    int xx = cx + dx;
                    if (xx < 0 || xx >= w || dx * dx + dy * dy > r * r) continue;
                    buf[yy * w + xx] = c;
                }
            }
        }

        // Lưới & trục
        for (int x = padL; x < w - padR; x++) buf[padB * w + x] = luoi;
        for (int y = padB; y < h - padT; y++) buf[y * w + padL] = luoi;
        for (float hg = 10f; hg <= 24f; hg += 4f)
        {
            int xg = ToX(hg);
            for (int y = padB; y < h - padT; y += 3) buf[y * w + xg] = luoi;
        }
        for (float pg = 100f; pg <= 220f; pg += 40f)
        {
            int yg = ToY(pg);
            for (int x = padL; x < w - padR; x += 3) buf[yg * w + x] = luoi;
        }

        // Đường hyperbol p(h+h_chet) = pVConst
        int prevX = -1, prevY = -1;
        for (int k = 0; k <= 80; k++)
        {
            float hc = Mathf.Lerp(hMin, hMax, k / 80f);
            float pk = TinhApSuatBoyle(hc, pVConst, hChetCm);
            int px = ToX(hc), py = ToY(pk);
            if (prevX >= 0)
            {
                int steps = Mathf.Max(Mathf.Abs(px - prevX), Mathf.Abs(py - prevY), 1);
                for (int s = 0; s <= steps; s++)
                {
                    int lx = Mathf.RoundToInt(Mathf.Lerp(prevX, px, s / (float)steps));
                    int ly = Mathf.RoundToInt(Mathf.Lerp(prevY, py, s / (float)steps));
                    Cham(lx, ly, 1, duongLt);
                }
            }
            prevX = px; prevY = py;
        }

        if (diemDo != null)
        {
            for (int i = 0; i < diemDo.Count; i++)
                Cham(ToX(diemDo[i].hCm), ToY(diemDo[i].pKPa), 4, diemGhi);
        }
        Cham(ToX(hHienTai), ToY(pHienTai), 5, diemNay);

        tex.SetPixels32(buf);
        tex.Apply(false);
    }

    // ------------------------------------------------------------------ La bàn tang / Oersted: tan(alpha) = k * I
    public static float TinhGocCanBangOstet(float dongIA, float kTanPerA)
    {
        return Mathf.Atan(kTanPerA * dongIA) * Mathf.Rad2Deg;
    }

    /// <summary>Một bước dao động tắt dần bậc 2: a = ωn²(α_eq - α) - 2ζωn·ω (trả về góc & vận tốc góc mới).</summary>
    public static (float alphaMoi, float omegaMoi) BuocKimDaoDongTatDan(
        float alphaHienTai, float omegaHienTai, float alphaMucTieu, float dt,
        float omegaN = 5.5f, float zeta = 0.45f)
    {
        if (dt <= 0f) return (alphaHienTai, omegaHienTai);
        int buocCon = Mathf.Clamp(Mathf.CeilToInt(dt / 0.02f), 1, 20);
        float h = dt / buocCon;
        float a = alphaHienTai, w = omegaHienTai;
        for (int i = 0; i < buocCon; i++)
        {
            float acc = omegaN * omegaN * (alphaMucTieu - a) - 2f * zeta * omegaN * w;
            w += acc * h;
            a += w * h;
        }
        return (a, w);
    }

    public static float TinhDongDienMach(float uNguonV, float rBienTroOhm, float rCuonOhm = 6.0f, int chieu = 1)
    {
        int dau = chieu >= 0 ? 1 : -1;
        return dau * uNguonV / Mathf.Max(1f, rBienTroOhm + rCuonOhm);
    }

    public static float TinhBDayMicroTesla(float dongIA, int nVong, float rVongM)
    {
        if (nVong <= 0 || rVongM <= 1e-4f) return 0f;
        return Mu0 * nVong * dongIA / (2f * rVongM) * 1e6f;
    }
}

/// <summary>Ánh xạ vùng UV (uMin, vMin, uSize, vSize) cho video lưới 3×2 chuẩn dong_bo_5_goc.py (v=0 ở đáy).</summary>
public static class OVideo5Goc
{
    public static Vector4 RectUV(string key) => key switch
    {
        "truoc" => new Vector4(0f / 3f, 0.5f, 1f / 3f, 0.5f),
        "trai"  => new Vector4(1f / 3f, 0.5f, 1f / 3f, 0.5f),
        "phai"  => new Vector4(2f / 3f, 0.5f, 1f / 3f, 0.5f),
        "sau"   => new Vector4(0f / 3f, 0.0f, 1f / 3f, 0.5f),
        "tren"  => new Vector4(1f / 3f, 0.0f, 1f / 3f, 0.5f),
        _       => new Vector4(0f, 0.5f, 1f / 3f, 0.5f),
    };
}
