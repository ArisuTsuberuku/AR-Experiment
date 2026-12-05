using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// Cách vẽ màn chiếu video trong chế độ "Ghép AR" so với mô hình 3D (góp ý của thầy hướng dẫn, 02–05/12/2026):
/// <list type="bullet">
/// <item><c>tren</c> — video luôn vẽ đè lên mô hình 3D (mặc định; nhìn từ trên xuống vẫn thấy rõ video).</item>
/// <item><c>an3D</c> — tạm ẩn mô hình 3D khi đang Ghép AR, chỉ còn video và 5 trụ máy quay.</item>
/// <item><c>sau</c> — như cũ: video bị mô hình 3D che theo chiều sâu thật.</item>
/// </list>
/// Thứ tự ưu tiên: lựa chọn người dùng (lưu trong máy) → giá trị <c>videoGhepAR</c> trong app.json trên máy chủ
/// (đổi mặc định cho mọi máy mà không cần cài lại app) → <c>tren</c>.
/// </summary>
public static class CheDoVideoGhep
{
    public const string Tren = "tren", An3D = "an3D", Sau = "sau";
    public static readonly string[] TatCa = { Tren, An3D, Sau };

    const string KhoaChon = "ARLAB_videoGhepAR_chon";
    const string KhoaMayChu = "ARLAB_videoGhepAR_maychu";

    /// <summary>Hàng đợi vẽ khi video đè lên: sau mọi vật trong suốt khác (Transparent = 3000).</summary>
    public const int HangDoiTren = 3100;
    /// <summary>Hàng đợi vẽ bình thường (Transparent).</summary>
    public const int HangDoiThuong = 3000;

    public static bool HopLe(string m) => m == Tren || m == An3D || m == Sau;

    public static string Nhan(string m) => m switch
    {
        An3D => "Ẩn mô hình 3D",
        Sau => "3D che video",
        _ => "Video đè lên 3D",
    };

    /// <summary>Chọn chế độ đang dùng từ lựa chọn người dùng và giá trị máy chủ (hàm thuần, để kiểm thử).</summary>
    public static string Chon(string nguoiDung, string mayChu) =>
        HopLe(nguoiDung) ? nguoiDung : HopLe(mayChu) ? mayChu : Tren;

    public static string HienTai => Chon(PlayerPrefs.GetString(KhoaChon, ""), PlayerPrefs.GetString(KhoaMayChu, ""));

    public static void LuuLuaChon(string m)
    {
        if (!HopLe(m)) return;
        PlayerPrefs.SetString(KhoaChon, m);
        PlayerPrefs.Save();
    }

    /// <summary>Ghi giá trị mặc định đọc từ app.json (rỗng hoặc sai thì xoá, quay về "tren").</summary>
    public static void GhiMacDinhMayChu(string m)
    {
        if (HopLe(m)) PlayerPrefs.SetString(KhoaMayChu, m);
        else PlayerPrefs.DeleteKey(KhoaMayChu);
        PlayerPrefs.Save();
    }

    /// <summary>Đặt ZTest và hàng đợi vẽ cho vật liệu màn chiếu (shader ARLab/CatO5Goc).</summary>
    public static void ApDung(Material m, string cheDo)
    {
        if (m == null) return;
        bool deLen = cheDo != Sau;   // an3D: mô hình đã ẩn, vẽ đè cho chắc (5 trụ máy quay không che video)
        if (m.HasProperty("_ZTest"))
            m.SetFloat("_ZTest", (float)(deLen ? CompareFunction.Always : CompareFunction.LessEqual));
        m.renderQueue = deLen ? HangDoiTren : HangDoiThuong;
    }
}
