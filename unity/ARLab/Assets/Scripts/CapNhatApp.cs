using System;
using System.IO;
using System.Threading.Tasks;
using UnityEngine;

/// <summary>
/// Cập nhật app ngay trong app (không qua trình duyệt): tải APK bằng DownloadManager của Android vào thư mục riêng
/// của app, rồi mở trình cài đặt của Android. Người dùng chỉ cần bấm "Cài đặt" (lần đầu: bật "Cho phép từ nguồn này").
/// APK phải ký cùng khoá phát hành thì mới cài đè được, dữ liệu trong app giữ nguyên.
/// Lỗi bất kì → trả về false để nơi gọi mở link bằng trình duyệt như cũ.
/// </summary>
public static class CapNhatApp
{
    const string KieuApk = "application/vnd.android.package-archive";

    /// <summary>Tên tệp APK an toàn theo phiên bản (chỉ giữ chữ, số, dấu chấm, gạch).</summary>
    public static string TenTep(string phienBan)
    {
        var sb = new System.Text.StringBuilder("ARLab-");
        foreach (char c in string.IsNullOrEmpty(phienBan) ? "moi" : phienBan)
            sb.Append(char.IsLetterOrDigit(c) || c == '.' || c == '-' ? c : '_');
        return sb.Append(".apk").ToString();
    }

    /// <summary>Chữ tiến độ, ví dụ "Đang tải 12,3 / 48,2 MB (25%)".</summary>
    public static string ChuTienDo(long daTai, long tong)
    {
        string mb(long b) => (b / 1048576.0).ToString("0.0", System.Globalization.CultureInfo.InvariantCulture).Replace('.', ',');
        if (tong <= 0) return $"Đang tải {mb(daTai)} MB…";
        int pt = (int)Math.Round(100.0 * daTai / tong);
        return $"Đang tải {mb(daTai)} / {mb(tong)} MB ({pt}%)";
    }

#if UNITY_ANDROID && !UNITY_EDITOR
    static long idDangTai = -1;

    /// <summary>Tải và mở trình cài. <paramref name="baoTienDo"/> nhận chữ trạng thái để hiện lên dải báo.</summary>
    public static async Task<bool> TaiVaCai(string url, string phienBan, Action<string> baoTienDo)
    {
        try
        {
            var hoatDong = UnityEngine.Android.AndroidApplication.currentActivity;
            using var dm = hoatDong.Call<AndroidJavaObject>("getSystemService", "download");
            string ten = TenTep(phienBan);

            // Xoá bản tải cũ cùng tên (nếu không DownloadManager sẽ đặt tên "-1", "-2"…)
            using (var thuMuc = hoatDong.Call<AndroidJavaObject>("getExternalFilesDir", "Download"))
            {
                if (thuMuc != null)
                {
                    string cu = Path.Combine(thuMuc.Call<string>("getAbsolutePath"), ten);
                    if (File.Exists(cu)) File.Delete(cu);
                }
            }

            using var lopUri = new AndroidJavaClass("android.net.Uri");
            using var uri = lopUri.CallStatic<AndroidJavaObject>("parse", url);
            using var yeuCau = new AndroidJavaObject("android.app.DownloadManager$Request", uri);
            yeuCau.Call<AndroidJavaObject>("setTitle", "AR Lab " + phienBan);
            yeuCau.Call<AndroidJavaObject>("setDescription", "Bản cập nhật AR Lab");
            yeuCau.Call<AndroidJavaObject>("setMimeType", KieuApk);
            yeuCau.Call<AndroidJavaObject>("setNotificationVisibility", 1);   // hiện thông báo, cả khi xong
            yeuCau.Call<AndroidJavaObject>("setDestinationInExternalFilesDir", hoatDong, "Download", ten);
            idDangTai = dm.Call<long>("enqueue", yeuCau);
            Debug.Log($"ARLAB capnhat: bat dau tai {url} -> {ten} (id {idDangTai})");

            while (true)
            {
                await Task.Delay(500);
                var (trangThai, daTai, tong) = DocTrangThai(dm, idDangTai);
                if (trangThai == 8) break;                                   // STATUS_SUCCESSFUL
                if (trangThai == 16 || trangThai < 0)                        // STATUS_FAILED / mất bản ghi
                {
                    Debug.LogWarning($"ARLAB capnhat: tai loi (trang thai {trangThai})");
                    baoTienDo?.Invoke("Tải bản mới không được. Mở bằng trình duyệt…");
                    return false;
                }
                baoTienDo?.Invoke(ChuTienDo(daTai, tong));
            }

            baoTienDo?.Invoke("Tải xong. Bấm \"Cài đặt\" trên màn hình của Android.");
            return MoTrinhCai(hoatDong, dm, idDangTai);
        }
        catch (Exception e)
        {
            Debug.LogWarning("ARLAB capnhat: " + e.Message);
            return false;
        }
    }

    static (int trangThai, long daTai, long tong) DocTrangThai(AndroidJavaObject dm, long id)
    {
        using var hoi = new AndroidJavaObject("android.app.DownloadManager$Query");
        hoi.Call<AndroidJavaObject>("setFilterById", new long[] { id });
        using var con = dm.Call<AndroidJavaObject>("query", hoi);
        try
        {
            if (con == null || !con.Call<bool>("moveToFirst")) return (-1, 0, 0);
            int Cot(string ten) => con.Call<int>("getColumnIndex", ten);
            return (con.Call<int>("getInt", Cot("status")),
                    con.Call<long>("getLong", Cot("bytes_so_far")),
                    con.Call<long>("getLong", Cot("total_size")));
        }
        finally { con?.Call("close"); }
    }

    static bool MoTrinhCai(AndroidJavaObject hoatDong, AndroidJavaObject dm, long id)
    {
        using var tep = dm.Call<AndroidJavaObject>("getUriForDownloadedFile", id);
        if (tep == null) return false;

        // Android 8+: app phải được phép "cài ứng dụng không rõ nguồn". Chưa có thì mở trang cài đặt để bật.
        using var pm = hoatDong.Call<AndroidJavaObject>("getPackageManager");
        if (!pm.Call<bool>("canRequestPackageInstalls"))
        {
            using var lopUri = new AndroidJavaClass("android.net.Uri");
            using var goi = lopUri.CallStatic<AndroidJavaObject>("parse", "package:" + Application.identifier);
            using var caiDat = new AndroidJavaObject("android.content.Intent", "android.settings.MANAGE_UNKNOWN_APP_SOURCES", goi);
            hoatDong.Call("startActivity", caiDat);
            CanBatQuyen = true;
            return true;
        }

        using var y = new AndroidJavaObject("android.content.Intent", "android.intent.action.VIEW");
        y.Call<AndroidJavaObject>("setDataAndType", tep, KieuApk);
        y.Call<AndroidJavaObject>("addFlags", 1 | 0x10000000);   // GRANT_READ_URI_PERMISSION | NEW_TASK
        hoatDong.Call("startActivity", y);
        CanBatQuyen = false;
        return true;
    }

    /// <summary>Đã tải xong, đang chờ người dùng bật quyền cài; bấm nút lần nữa sẽ mở trình cài mà không tải lại.</summary>
    public static bool CanBatQuyen { get; private set; }

    /// <summary>Mở lại trình cài cho bản vừa tải (sau khi người dùng bật quyền).</summary>
    public static bool CaiLai()
    {
        if (idDangTai < 0) return false;
        try
        {
            var hoatDong = UnityEngine.Android.AndroidApplication.currentActivity;
            using var dm = hoatDong.Call<AndroidJavaObject>("getSystemService", "download");
            return MoTrinhCai(hoatDong, dm, idDangTai);
        }
        catch (Exception e)
        {
            Debug.LogWarning("ARLAB capnhat: " + e.Message);
            return false;
        }
    }
#else
    public static bool CanBatQuyen => false;
    public static Task<bool> TaiVaCai(string url, string phienBan, Action<string> baoTienDo) => Task.FromResult(false);
    public static bool CaiLai() => false;
#endif
}
