using UnityEngine;

/// <summary>
/// Người xem đang nhìn mô hình từ phía nào (hàm thuần, dùng chung cho camera AR và camera ảo màn Xem 3D).
/// Hệ toạ độ của mô hình, không co giãn: +z = mặt trước, +x = tay trái người đứng trước mô hình, +y = lên.
/// Góc phương vị: 0 = Trước, 90 = Trái, 180 = Sau, 270 = Phải (giống gocTuViTri trong phat5goc.html).
/// </summary>
public static class GocNhin
{
    public const float NguongVaoTren = 55f;   // độ ngẩng để vào góc Trên
    public const float NguongRaTren = 45f;    // đang ở Trên: hạ dưới mức này mới ra
    public const float VungDem = 10f;         // giữ cung cũ khi còn trong ±(45 + 10)°

    public static readonly string[] CacCung = { "truoc", "trai", "sau", "phai" };   // theo thứ tự 0/90/180/270°

    /// <param name="v">Vị trí camera trong hệ mô hình (m), gốc ở đáy mô hình.</param>
    /// <param name="caoTam">Độ cao tâm mô hình so với đáy (m).</param>
    /// <param name="dangGiu">Góc đang hiển thị (null nếu chưa có).</param>
    /// <returns>key ∈ truoc|trai|phai|sau|tren và góc phương vị 0–360°.</returns>
    public static (string key, float doAz) Tinh(Vector3 v, float caoTam, string dangGiu)
    {
        float az = Mathf.Atan2(v.x, v.z) * Mathf.Rad2Deg;
        if (az < 0f) az += 360f;
        float el = Mathf.Atan2(v.y - caoTam, new Vector2(v.x, v.z).magnitude) * Mathf.Rad2Deg;

        if (el > (dangGiu == "tren" ? NguongRaTren : NguongVaoTren)) return ("tren", az);
        int cu = System.Array.IndexOf(CacCung, dangGiu);
        if (cu >= 0 && Mathf.Abs(Mathf.DeltaAngle(az, cu * 90f)) <= 45f + VungDem) return (dangGiu, az);
        return (CacCung[Mathf.RoundToInt(az / 90f) % 4], az);
    }

    public static string Ten(string key) => key switch
    {
        "truoc" => "Trước",
        "trai" => "Trái",
        "phai" => "Phải",
        "sau" => "Sau",
        "tren" => "Trên",
        _ => "—",
    };
}
