using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// Vị trí và cách vẽ màn chiếu video trong chế độ "Ghép AR" so với mô hình 3D (góp ý của thầy hướng dẫn 02–05/12,
/// thầy Linh 10/12/2026: cả hai cách đặt trước / sau đều cần, tuỳ mục đích):
/// <list type="bullet">
/// <item><c>tren</c> — <b>video trước 3D</b>: màn chiếu nằm giữa máy quay và mô hình, luôn vẽ đè lên mô hình
/// (học sinh xem kĩ chi tiết trong video; nhìn từ trên xuống vẫn rõ). Mặc định.</item>
/// <item><c>sau</c> — <b>video sau 3D</b>: màn chiếu lùi ra sau mô hình (góc Trên: nằm dưới đáy), mô hình 3D
/// đứng trước video như vật thật → lồng mô hình 3D vào hình thí nghiệm thật.</item>
/// <item><c>an3D</c> — tạm ẩn mô hình 3D khi đang Ghép AR, chỉ còn video và 5 trụ máy quay.</item>
/// </list>
/// Tên mã giữ nguyên như bản 0.5.1 để <c>app.json</c> cũ vẫn đọc đúng.
/// Thứ tự ưu tiên: lựa chọn người dùng (lưu trong máy) → giá trị <c>videoGhepAR</c> trong app.json trên máy chủ
/// (đổi mặc định cho mọi máy mà không cần cài lại app) → <c>tren</c>.
/// </summary>
public static class CheDoVideoGhep
{
    public const string Tren = "tren", An3D = "an3D", Sau = "sau";
    /// <summary>Thứ tự nút trong bảng Ghép AR: Trước | Sau | Ẩn 3D.</summary>
    public static readonly string[] TatCa = { Tren, Sau, An3D };

    const string KhoaChon = "ARLAB_videoGhepAR_chon";
    const string KhoaMayChu = "ARLAB_videoGhepAR_maychu";

    /// <summary>Hàng đợi vẽ khi video đè lên: sau mọi vật trong suốt khác (Transparent = 3000).</summary>
    public const int HangDoiTren = 3100;
    /// <summary>Hàng đợi vẽ bình thường (Transparent).</summary>
    public const int HangDoiThuong = 3000;

    public static bool HopLe(string m) => m == Tren || m == An3D || m == Sau;

    /// <summary>Nhãn nút trong bảng Ghép AR.</summary>
    public static string Nhan(string m) => m switch
    {
        An3D => "Ẩn 3D",
        Sau => "Video sau 3D",
        _ => "Video trước 3D",
    };

    /// <summary>Nhãn nút nhanh trên thanh công cụ (cho biết vị trí đang dùng; chạm để đổi trước ⇄ sau).</summary>
    public static string NhanNutNhanh(string m) => m switch
    {
        An3D => "Video: ẩn 3D",
        Sau => "Video: sau 3D",
        _ => "Video: trước 3D",
    };

    /// <summary>Một dòng giải thích dưới hàng nút.</summary>
    public static string MoTa(string m) => m switch
    {
        An3D => "Tạm ẩn mô hình 3D, chỉ còn video thật.",
        Sau => "Video làm nền phía sau: mô hình 3D lồng vào thí nghiệm thật.",
        _ => "Video nằm trước mô hình: xem rõ chi tiết trong video.",
    };

    /// <summary>Màn chiếu có lùi ra sau mô hình không (chỉ chế độ <c>sau</c>).</summary>
    public static bool ManChieuSauVat(string m) => m == Sau;

    /// <summary>Nút nhanh: trước → sau → trước; đang ẩn 3D thì về trước.</summary>
    public static string DoiTruocSau(string m) => m == Tren ? Sau : Tren;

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

    /// <summary>
    /// Đặt ZTest và hàng đợi vẽ cho vật liệu màn chiếu (shader ARLab/CatO5Goc).
    /// <c>sau</c>: so chiều sâu thật — màn chiếu đã lùi ra sau vật nên mô hình 3D che lên video.
    /// </summary>
    public static void ApDung(Material m, string cheDo)
    {
        if (m == null) return;
        bool deLen = cheDo != Sau;   // an3D: mô hình đã ẩn, vẽ đè cho chắc (5 trụ máy quay không che video)
        if (m.HasProperty("_ZTest"))
            m.SetFloat("_ZTest", (float)(deLen ? CompareFunction.Always : CompareFunction.LessEqual));
        m.renderQueue = deLen ? HangDoiTren : HangDoiThuong;
    }
}
