using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// <summary>
/// 5 mã video YouTube (Trước · Trái · Phải · Sau · Trên) của từng thí nghiệm, lưu trong máy (PlayerPrefs "arlab.video5.&lt;idGoi&gt;").
/// Chuỗi cấu hình để chép sang máy khác: ARLAB-V5|&lt;idGoi&gt;|&lt;truoc&gt;,&lt;trai&gt;,&lt;phai&gt;,&lt;sau&gt;,&lt;tren&gt;.
/// </summary>
public static class KhoVideo5Goc
{
    public static readonly string[] ThuTu = { "truoc", "trai", "phai", "sau", "tren" };   // thứ tự ?v= của phat5goc.html
    const string DauChuoi = "ARLAB-V5";

    [Serializable]
    class DuLieu { public string truoc, trai, phai, sau, tren, capNhat; }

    static string Khoa(string idGoi) => "arlab.video5." + idGoi;

    /// <summary>key → mã 11 kí tự; góc chưa có link thì không có trong từ điển.</summary>
    public static Dictionary<string, string> Doc(string idGoi)
    {
        // shortcut: chưa đọc trường referenceVideos của experiment.json (schema chưa duyệt ⏸); khi duyệt thì dùng của gói nếu máy chưa có link riêng.
        var kq = new Dictionary<string, string>();
        string json = PlayerPrefs.GetString(Khoa(idGoi), "");
        if (string.IsNullOrEmpty(json)) return kq;
        var d = JsonUtility.FromJson<DuLieu>(json);
        foreach (var (k, v) in new[] { ("truoc", d.truoc), ("trai", d.trai), ("phai", d.phai), ("sau", d.sau), ("tren", d.tren) })
            if (!string.IsNullOrEmpty(v)) kq[k] = v;
        return kq;
    }

    public static void Ghi(string idGoi, IReadOnlyDictionary<string, string> ma)
    {
        string Lay(string k) => ma.TryGetValue(k, out var v) ? v : "";
        var d = new DuLieu { truoc = Lay("truoc"), trai = Lay("trai"), phai = Lay("phai"), sau = Lay("sau"), tren = Lay("tren"), capNhat = DateTime.UtcNow.ToString("o") };
        PlayerPrefs.SetString(Khoa(idGoi), JsonUtility.ToJson(d));
        PlayerPrefs.Save();
    }

    public static void Xoa(string idGoi)
    {
        PlayerPrefs.DeleteKey(Khoa(idGoi));
        PlayerPrefs.Save();
    }

    public static string ChuoiCauHinh(string idGoi, IReadOnlyDictionary<string, string> ma) =>
        $"{DauChuoi}|{idGoi}|" + string.Join(",", ThuTu.Select(k => ma.TryGetValue(k, out var v) ? v : ""));

    /// <summary>Đọc chuỗi cấu hình; false nếu sai dạng hoặc có ô không phải mã YouTube.</summary>
    public static bool DocChuoiCauHinh(string s, out string idGoi, out Dictionary<string, string> ma)
    {
        idGoi = null;
        ma = new Dictionary<string, string>();
        var phan = (s ?? "").Trim().Split('|');
        if (phan.Length != 3 || phan[0] != DauChuoi || phan[1].Length == 0) return false;
        var o = phan[2].Split(',');
        if (o.Length != ThuTu.Length) return false;
        for (int i = 0; i < o.Length; i++)
        {
            if (o[i].Trim().Length == 0) continue;
            string m = LinkYouTube.TachMa(o[i]);
            if (m == null) return false;
            ma[ThuTu[i]] = m;
        }
        idGoi = phan[1];
        return true;
    }

    // Góc chưa có video thì chiếu góc gần nhất có video (phiếu v0.3b mục 3.5.5), cuối cùng là bất kì góc nào có.
    static readonly Dictionary<string, string[]> ThayThe = new Dictionary<string, string[]>
    {
        ["tren"] = new[] { "truoc" },
        ["trai"] = new[] { "truoc", "sau" },
        ["phai"] = new[] { "truoc", "sau" },
        ["sau"] = new[] { "trai", "phai" },
        ["truoc"] = new[] { "trai", "phai" },
    };

    /// <summary>Góc sẽ chiếu khi người xem ở góc <paramref name="key"/>; null nếu không góc nào có video.</summary>
    public static string GocChieu(string key, Func<string, bool> coVideo)
    {
        if (key != null && coVideo(key)) return key;
        if (key != null && ThayThe.TryGetValue(key, out var ds))
            foreach (var k in ds) if (coVideo(k)) return k;
        return ThuTu.FirstOrDefault(coVideo);
    }
}
