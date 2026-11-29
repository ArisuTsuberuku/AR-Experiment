using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEngine;
using UnityEngine.XR.ARFoundation;

/// <summary>
/// Nhật ký của app: mọi dòng Debug.Log ghi ra persistentDataPath/logs/arlab.log, quá 1 MB thì đổi thành arlab.1.log (giữ 1 tệp cũ).
/// "Gửi nhật ký": gom thông tin máy + 500 dòng log cuối thành tệp .txt rồi mở bảng chia sẻ của Android (Zalo, email…),
/// thay cho adb logcat qua cáp USB khi mang máy đi nơi khác.
/// </summary>
public static class NhatKy
{
    public const long ToiDa = 1024 * 1024;
    static readonly object khoa = new object();
    static string thuMuc;
    static StreamWriter ghi;

    public static string TepHienTai => Path.Combine(thuMuc, "arlab.log");
    public static string TepCu => Path.Combine(thuMuc, "arlab.1.log");

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void TuBat() => BatDau(Path.Combine(Application.persistentDataPath, "logs"));

    /// <summary>Bắt đầu ghi vào <paramref name="thuMucLog"/> (tự kiểm tra truyền thư mục tạm).</summary>
    public static void BatDau(string thuMucLog)
    {
        Dung();
        thuMuc = thuMucLog;
        Directory.CreateDirectory(thuMuc);
        Application.logMessageReceivedThreaded += KhiCoLog;
        Ghi($"===== mở app AR Lab {Application.version} · {SystemInfo.deviceModel} · {SystemInfo.operatingSystem}");
    }

    public static void Dung()
    {
        Application.logMessageReceivedThreaded -= KhiCoLog;
        lock (khoa) { ghi?.Dispose(); ghi = null; }
    }

    static void KhiCoLog(string chu, string vet, LogType loai)
    {
        string dong = loai == LogType.Log ? chu : $"[{loai}] {chu}";
        if (loai == LogType.Exception || loai == LogType.Error) dong += "\n" + vet.TrimEnd();
        Ghi(dong);
    }

    /// <summary>Ghi một dòng (kèm giờ); xoay vòng khi tệp vượt <see cref="ToiDa"/>.</summary>
    public static void Ghi(string dong)
    {
        lock (khoa)
        {
            try
            {
                if (ghi == null) ghi = new StreamWriter(TepHienTai, true, new UTF8Encoding(false)) { AutoFlush = true };
                ghi.WriteLine(DateTime.Now.ToString("HH:mm:ss.fff ") + dong);
                if (ghi.BaseStream.Length > ToiDa)
                {
                    ghi.Dispose();
                    ghi = null;
                    if (File.Exists(TepCu)) File.Delete(TepCu);
                    File.Move(TepHienTai, TepCu);
                }
            }
            catch (Exception) { ghi = null; }   // không để lỗi ghi log làm hỏng app (không được Debug.Log ở đây: lặp vô hạn)
        }
    }

    /// <summary>n dòng cuối, tính cả tệp cũ.</summary>
    public static List<string> DongCuoi(int n)
    {
        lock (khoa)
        {
            ghi?.Flush();
            var ds = new List<string>();
            foreach (var p in new[] { TepCu, TepHienTai })
                if (File.Exists(p))
                    using (var r = new StreamReader(new FileStream(p, FileMode.Open, FileAccess.Read, FileShare.ReadWrite), Encoding.UTF8))
                        ds.AddRange(r.ReadToEnd().Split('\n').Select(x => x.TrimEnd('\r')).Where(x => x.Length > 0));
            return ds.Skip(Math.Max(0, ds.Count - n)).ToList();
        }
    }

    /// <summary>Nội dung tệp nhật ký gửi đi.</summary>
    public static string BaoCao(string baoCaoVideo)
    {
        var sb = new StringBuilder();
        sb.AppendLine("AR Lab — nhật ký gửi lúc " + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
        sb.AppendLine($"App: {Application.version} ({Application.identifier})");
        sb.AppendLine($"Máy: {SystemInfo.deviceModel} · {SystemInfo.operatingSystem} · RAM {SystemInfo.systemMemorySize} MB");
        sb.AppendLine($"ARCore: trạng thái phiên {ARSession.state}");
        sb.AppendLine($"Danh mục: {KhoGoi.NguonDanhMuc ?? "chưa nạp"}, cập nhật {KhoGoi.NgayDanhMuc ?? "?"}, máy chủ {KhoGoi.MayChu}");
        sb.AppendLine("Video 5 góc (baoCao): " + (baoCaoVideo ?? "không mở"));
        sb.AppendLine("----- 500 dòng log cuối -----");
        foreach (var d in DongCuoi(500)) sb.AppendLine(d);
        return sb.ToString();
    }

    /// <summary>Lấy baoCao() của lớp video (chờ tối đa 1,5 s) rồi gửi nhật ký; <paramref name="baoTin"/> nhận câu báo kết quả.</summary>
    public static async void GuiCo(LopVideo lop, Action<string> baoTin)
    {
        string bc = null;
        bool xong = lop == null || !lop.DangHien;
        if (!xong) lop.XinBaoCao(s => { bc = s; xong = true; });
        float t0 = Time.unscaledTime;
        while (!xong && Time.unscaledTime - t0 < 1.5f) await Awaitable.NextFrameAsync();
        baoTin(Gui(bc));
    }

    /// <summary>Ghi tệp ARLab-nhatky-&lt;ngày giờ&gt;.txt rồi mở bảng chia sẻ; trả câu báo cho người dùng.</summary>
    public static string Gui(string baoCaoVideo)
    {
        string ten = "ARLab-nhatky-" + DateTime.Now.ToString("yyyyMMdd-HHmmss") + ".txt";
        string bc = BaoCao(baoCaoVideo);
        var utf8 = new UTF8Encoding(true);
        // có BOM để app xem trên máy tính đọc đúng tiếng Việt; GetBytes không tự thêm BOM
        byte[] noiDung = utf8.GetPreamble().Concat(utf8.GetBytes(bc)).ToArray();
#if UNITY_ANDROID && !UNITY_EDITOR
        try
        {
            using var phienBan = new AndroidJavaClass("android.os.Build$VERSION");
            if (phienBan.GetStatic<int>("SDK_INT") >= 29) ChiaSeTep(noiDung, ten);
            else ChiaSeChu(bc);   // Android 8–9: gửi nội dung dạng chữ (không cần FileProvider)
            return "Đã tạo " + ten;
        }
        catch (Exception e)
        {
            Debug.LogError("ARLAB nhat ky: " + e);
            return "Không gửi được nhật ký";
        }
#else
        string p = Path.Combine(thuMuc ?? Application.persistentDataPath, ten);
        File.WriteAllBytes(p, noiDung);
        Debug.Log("ARLAB nhat ky: " + p);
        return "Đã tạo " + p;
#endif
    }

#if UNITY_ANDROID && !UNITY_EDITOR
    // Android 10+: ghi vào Tải xuống/AR Lab qua MediaStore (không cần quyền, không cần FileProvider), chia sẻ content:// đó.
    static void ChiaSeTep(byte[] b, string ten)
    {
        var hoatDong = UnityEngine.Android.AndroidApplication.currentActivity;
        using var resolver = hoatDong.Call<AndroidJavaObject>("getContentResolver");
        using var giaTri = new AndroidJavaObject("android.content.ContentValues");
        giaTri.Call("put", "_display_name", ten);
        giaTri.Call("put", "mime_type", "text/plain");
        giaTri.Call("put", "relative_path", "Download/AR Lab");
        using var taiXuong = new AndroidJavaClass("android.provider.MediaStore$Downloads");
        using var noiLuu = taiXuong.GetStatic<AndroidJavaObject>("EXTERNAL_CONTENT_URI");
        using var uri = resolver.Call<AndroidJavaObject>("insert", noiLuu, giaTri);
        if (uri == null) throw new IOException("MediaStore không tạo được tệp");
        using (var luong = resolver.Call<AndroidJavaObject>("openOutputStream", uri))
        {
            luong.Call("write", (sbyte[])(Array)b);
            luong.Call("close");
        }
        using var y = new AndroidJavaObject("android.content.Intent", "android.intent.action.SEND");
        y.Call<AndroidJavaObject>("setType", "text/plain");
        y.Call<AndroidJavaObject>("putExtra", "android.intent.extra.STREAM", uri);
        y.Call<AndroidJavaObject>("putExtra", "android.intent.extra.SUBJECT", ten);
        y.Call<AndroidJavaObject>("addFlags", 1);   // FLAG_GRANT_READ_URI_PERMISSION
        MoBangChiaSe(hoatDong, y);
    }

    static void ChiaSeChu(string chu)
    {
        var hoatDong = UnityEngine.Android.AndroidApplication.currentActivity;
        using var y = new AndroidJavaObject("android.content.Intent", "android.intent.action.SEND");
        y.Call<AndroidJavaObject>("setType", "text/plain");
        y.Call<AndroidJavaObject>("putExtra", "android.intent.extra.TEXT", chu);
        MoBangChiaSe(hoatDong, y);
    }

    static void MoBangChiaSe(AndroidJavaObject hoatDong, AndroidJavaObject y)
    {
        using var lop = new AndroidJavaClass("android.content.Intent");
        using var chon = lop.CallStatic<AndroidJavaObject>("createChooser", y, "Gửi nhật ký AR Lab");
        hoatDong.Call("startActivity", chon);
    }
#endif
}
