using System;
using System.Text.RegularExpressions;

/// <summary>Tách mã video YouTube (11 kí tự) từ link người dùng dán vào.</summary>
public static class LinkYouTube
{
    static readonly Regex MaHopLe = new Regex("^[A-Za-z0-9_-]{11}$");

    /// <summary>
    /// Nhận mã trơn, youtube.com/watch?v=, youtu.be/, /shorts/, /embed/, /live/ (có hay không có https://, www., m.).
    /// Trả null nếu không phải link video YouTube (kể cả danh sách phát không có v=).
    /// </summary>
    public static string TachMa(string s)
    {
        if (string.IsNullOrWhiteSpace(s)) return null;
        s = s.Trim();
        if (MaHopLe.IsMatch(s)) return s;
        if (!s.Contains("://")) s = "https://" + s;
        if (!Uri.TryCreate(s, UriKind.Absolute, out var u)) return null;

        string may = u.Host.ToLowerInvariant();
        foreach (var dau in new[] { "www.", "m.", "music." })
            if (may.StartsWith(dau)) may = may.Substring(dau.Length);

        string ma = null;
        var doan = u.AbsolutePath.Trim('/').Split('/');
        if (may == "youtu.be") ma = doan[0];
        else if (may == "youtube.com" || may == "youtube-nocookie.com")
        {
            if (doan[0] == "watch") ma = ThamSo(u.Query, "v");
            else if (doan.Length >= 2 && (doan[0] == "shorts" || doan[0] == "embed" || doan[0] == "live" || doan[0] == "v")) ma = doan[1];
        }
        return ma != null && MaHopLe.IsMatch(ma) ? ma : null;
    }

    static string ThamSo(string query, string ten)
    {
        foreach (var cap in query.TrimStart('?').Split('&'))
        {
            int i = cap.IndexOf('=');
            if (i > 0 && cap.Substring(0, i) == ten) return Uri.UnescapeDataString(cap.Substring(i + 1));
        }
        return null;
    }
}
