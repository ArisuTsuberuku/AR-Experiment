using System;
using System.Threading.Tasks;
using UnityEngine;

/// <summary>
/// Kênh cập nhật app: đọc &lt;máy chủ&gt;/app.json (phiếu vận hành không phụ thuộc PC, phần B):
/// { "phienBan": "0.4.1", "maPhienBan": 5, "toiThieu": 3, "url": "…", "ghiChu": "…" }.
/// Mã app đang chạy lớn hơn hoặc bằng maPhienBan thì không báo; nhỏ hơn toiThieu thì nhắc mạnh hơn (vẫn cho dùng).
/// Thêm (0.5.1): "videoGhepAR" — cài đặt từ xa, xem <see cref="CheDoVideoGhep"/>.
/// </summary>
public static class BanApp
{
    [Serializable]
    public class ThongTin
    {
        public string phienBan, url, ghiChu;
        public int maPhienBan, toiThieu;
        /// <summary>Cài đặt từ xa (không cần cài lại app): cách vẽ màn chiếu Ghép AR — tren | an3D | sau. Bỏ trống = tren.</summary>
        public string videoGhepAR;
    }

    /// <summary>Câu báo và mức nhắc; null nếu không cần báo.</summary>
    public static (string chu, bool manh)? CanBao(ThongTin t, int maDangChay)
    {
        if (t == null || string.IsNullOrEmpty(t.url) || t.maPhienBan <= maDangChay) return null;
        string ghiChu = string.IsNullOrEmpty(t.ghiChu) ? "" : $" ({t.ghiChu})";
        return maDangChay < t.toiThieu
            ? ($"Bản app này đã cũ. Cài bản {t.phienBan}{ghiChu} để dùng các thí nghiệm mới; gói đã tải vẫn dùng được.", true)
            : ($"Có bản {t.phienBan}{ghiChu}.", false);
    }

    /// <summary>Mã phiên bản (versionCode) của app đang chạy.</summary>
    public static int MaDangChay()
    {
#if UNITY_EDITOR
        return UnityEditor.PlayerSettings.Android.bundleVersionCode;
#elif UNITY_ANDROID
        var hoatDong = UnityEngine.Android.AndroidApplication.currentActivity;
        using var pm = hoatDong.Call<AndroidJavaObject>("getPackageManager");
        using var info = pm.Call<AndroidJavaObject>("getPackageInfo", Application.identifier, 0);
        return info.Get<int>("versionCode");
#else
        return 0;
#endif
    }

    /// <summary>Đọc app.json (giới hạn 5 s); lỗi mạng thì trả null.</summary>
    public static async Task<ThongTin> Doc()
    {
        try { return JsonUtility.FromJson<ThongTin>(System.Text.Encoding.UTF8.GetString(await KhoGoi.TaiMang(KhoGoi.MayChu + "/app.json", giay: 5))); }
        catch (Exception e)
        {
            Debug.LogWarning("ARLAB app.json: " + e.Message);
            return null;
        }
    }
}
