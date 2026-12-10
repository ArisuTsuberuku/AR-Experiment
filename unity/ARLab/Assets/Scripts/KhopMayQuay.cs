using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>Thông số chỉnh khớp 1 máy quay ảo trong "Ghép AR" (so với vị trí mặc định).</summary>
[Serializable]
public class ThongSoMayQuay
{
    public string goc = "truoc";
    /// <summary>Hệ số khoảng cách từ tâm mô hình tới máy quay (1 = mặc định).</summary>
    public float xa = 1f;
    /// <summary>Nâng / hạ máy quay (m).</summary>
    public float cao;
    /// <summary>Xoay máy quay quanh trục đứng qua tâm mô hình (độ).</summary>
    public float lechDo;
    /// <summary>Góc nhìn ngang của ống kính (độ).</summary>
    public float fov = KhopMayQuay.FovMacDinh;

    public ThongSoMayQuay Sao() => (ThongSoMayQuay)MemberwiseClone();
}

/// <summary>
/// Ghép AR: tính tư thế 5 máy quay ảo và vị trí màn chiếu sao cho, đứng đúng chỗ máy quay,
/// hình trong video nằm chồng lên đúng mô hình 3D. Màn chiếu vuông góc trục ngắm, kích thước theo góc nhìn ống kính
/// — như một "cửa sổ" của máy quay — đặt ngay trước mô hình (phía máy quay) hoặc ngay sau mô hình (phía xa).
/// Đứng đúng chỗ máy quay thì hai vị trí trông như nhau (cùng phủ khung nhìn); chỉ khác cái nào che cái nào.
/// Thông số chỉnh khớp lưu theo từng gói trong máy (PlayerPrefs) và chép ra JSON được.
/// </summary>
public static class KhopMayQuay
{
    public const float FovMacDinh = 64f;      // góc nhìn ngang điển hình của camera chính điện thoại khi quay 16:9
    public const float TiLeVideo = 16f / 9f;  // mỗi ô video 5 góc là 512×288

    [Serializable] class Bo { public List<ThongSoMayQuay> ds = new List<ThongSoMayQuay>(); }

    static string Khoa(string goiId) => "ARLAB_khopMayQuay_" + goiId;

    /// <summary>Hướng ngang từ tâm mô hình tới máy quay ở vị trí mặc định (khớp 5 trụ máy quay cũ).</summary>
    public static Vector3 HuongGoc(string goc) => goc switch
    {
        "trai" => Vector3.right,
        "sau" => Vector3.back,
        "phai" => Vector3.left,
        "tren" => Vector3.up,
        _ => Vector3.forward,
    };

    public static ThongSoMayQuay Lay(string goiId, string goc)
    {
        var bo = DocBo(goiId);
        var t = bo.ds.Find(x => x.goc == goc);
        return t != null ? t.Sao() : new ThongSoMayQuay { goc = goc };
    }

    public static void Luu(string goiId, ThongSoMayQuay t)
    {
        if (string.IsNullOrEmpty(goiId) || t == null) return;
        var bo = DocBo(goiId);
        bo.ds.RemoveAll(x => x.goc == t.goc);
        bo.ds.Add(t.Sao());
        PlayerPrefs.SetString(Khoa(goiId), JsonUtility.ToJson(bo));
        PlayerPrefs.Save();
    }

    public static void DatLai(string goiId, string goc)
    {
        var bo = DocBo(goiId);
        bo.ds.RemoveAll(x => x.goc == goc);
        PlayerPrefs.SetString(Khoa(goiId), JsonUtility.ToJson(bo));
        PlayerPrefs.Save();
    }

    /// <summary>JSON của mọi góc đã chỉnh (để chép gửi lại, sau này đưa vào gói).</summary>
    public static string XuatJson(string goiId) => JsonUtility.ToJson(DocBo(goiId), true);

    static Bo DocBo(string goiId)
    {
        if (string.IsNullOrEmpty(goiId)) return new Bo();
        try { return JsonUtility.FromJson<Bo>(PlayerPrefs.GetString(Khoa(goiId), "")) ?? new Bo(); }
        catch { return new Bo(); }
    }

    /// <summary>Tư thế máy quay (toạ độ cục bộ của mô hình): vị trí, hướng ngắm, hướng "lên" của khung hình.</summary>
    public static (Vector3 viTri, Vector3 huong, Vector3 len) TuThe(string goc, ThongSoMayQuay t, float banKinh, float caoTam)
    {
        t ??= new ThongSoMayQuay { goc = goc };
        var tam = new Vector3(0f, caoTam, 0f);
        var xoay = Quaternion.AngleAxis(t.lechDo, Vector3.up);
        if (goc == "tren")
        {
            var cam = tam + Vector3.up * (banKinh * 0.95f * Mathf.Max(0.2f, t.xa) + t.cao);
            // Khung "Trên" của video: mép dưới là phía người đứng trước (máy "Trước", +Z) → mép trên hướng −Z.
            // (bản cũ đặt ngược, hình bị quay 180°)
            return (cam, Vector3.down, xoay * Vector3.back);
        }
        var viTri = tam + xoay * HuongGoc(goc) * (banKinh * Mathf.Max(0.2f, t.xa)) + Vector3.up * t.cao;
        var huong = (tam - viTri).normalized;
        return (viTri, huong, Vector3.up);
    }

    /// <summary>
    /// Màn chiếu cách máy quay <paramref name="khoangCach"/> theo trục ngắm, phủ đúng khung nhìn của ống kính.
    /// Trả về vị trí, hướng (trục +Z của Quad theo hướng ngắm: nhìn từ máy quay không bị lật gương) và kích thước.
    /// </summary>
    public static (Vector3 viTri, Quaternion xoay, Vector2 kichThuoc) ManChieu(
        Vector3 cam, Vector3 huong, Vector3 len, float khoangCach, float fovNgang)
    {
        float k = Mathf.Max(0.02f, khoangCach);
        float rong = 2f * k * Mathf.Tan(Mathf.Clamp(fovNgang, 20f, 120f) * 0.5f * Mathf.Deg2Rad);
        return (cam + huong * k, Quaternion.LookRotation(huong, len), new Vector2(rong, rong / TiLeVideo));
    }

    /// <summary>Khoảng cách từ máy quay tới mặt gần của mô hình (để màn chiếu nằm ngay trước vật).</summary>
    public static float KhoangCachToiVat(string goc, Vector3 cam, float caoTam, float banKinhVat, float dinhVat)
    {
        if (goc == "tren") return Mathf.Max(0.02f, cam.y - dinhVat - 0.005f);
        var ngang = new Vector3(cam.x, 0f, cam.z).magnitude;
        float doc = cam.y - caoTam;
        float tongCach = Mathf.Sqrt(ngang * ngang + doc * doc);
        return Mathf.Max(0.02f, tongCach - banKinhVat - 0.005f);
    }

    /// <summary>
    /// Khoảng cách từ máy quay tới ngay sau mặt xa của mô hình (màn chiếu làm nền, mô hình 3D đứng trước video).
    /// Góc Trên: màn chiếu nằm ngay dưới đáy vật (<paramref name="dayVat"/> = độ cao đáy so với gốc mô hình).
    /// </summary>
    public static float KhoangCachSauVat(string goc, Vector3 cam, float caoTam, float banKinhVat, float dayVat)
    {
        if (goc == "tren") return Mathf.Max(0.02f, cam.y - dayVat + 0.005f);
        var ngang = new Vector3(cam.x, 0f, cam.z).magnitude;
        float doc = cam.y - caoTam;
        float tongCach = Mathf.Sqrt(ngang * ngang + doc * doc);
        return Mathf.Max(0.02f, tongCach + banKinhVat + 0.005f);
    }
}
