using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;
#if UNITY_ANDROID && !UNITY_EDITOR
using Gree.UnityWebView;
#endif

/// <summary>
/// Lớp video tham chiếu 5 góc: WebView (gree/unity-webview) chạy trang phat5goc.html, đặt khít ô "oVideo" của giao diện.
/// Khung nhỏ góc trên phải; chạm video → toàn màn hình, ✕ → thu nhỏ / tắt. Tự động: chiếu góc theo <see cref="LayGocNhin"/>;
/// bấm một nút góc → tắt Tự động. Chỉ gọi chonGoc khi góc chiếu đổi. Trong Editor không có WebView: chỉ ghi log.
/// </summary>
public class LopVideo : MonoBehaviour
{
    [Serializable] class CauHinh { public string urlTrang; }

    /// <summary>Góc người xem (truoc|trai|phai|sau|tren) theo màn đang mở; trả null khi chưa biết.</summary>
    public Func<string> LayGocNhin;
    /// <summary>Mở màn nhập link (nút Video khi chưa có link).</summary>
    public event Action CanNhapLink;
    /// <summary>Các lệnh chonGoc đã gửi (để tự kiểm tra).</summary>
    public readonly List<string> LenhDaGui = new List<string>();

    public bool CoVideo => ma.Count > 0;
    public bool DangHien => lop != null && !lop.ClassListContains("an");
    public string GocChieu => gocChieu;
    public string ChuTrangThai => chu.text;

    VisualElement goc, lop, oVideo;
    Label chu;
    Button nutTuDong, nutDong;
    readonly Dictionary<string, Button> nutGoc = new Dictionary<string, Button>();

    GoiThiNghiem goi;
    Dictionary<string, string> ma = new Dictionary<string, string>();
    string gocChieu, gocNhin;
    bool tuDong = true, lon, tamDung, sanSang;
#if UNITY_ANDROID && !UNITY_EDITOR
    WebViewObject web;
#endif

    public void Gan(VisualElement gocUI)
    {
        goc = gocUI;
        lop = goc.Q("lopVideo");
        oVideo = goc.Q("oVideo");
        chu = goc.Q<Label>("chuVideo");
        var hang = goc.Q("hangNutVideo");
        foreach (var k in KhoVideo5Goc.ThuTu)
        {
            var b = new Button(() => { DatTuDong(false); Chieu(k); }) { text = GocNhin.Ten(k) };
            b.AddToClassList("nut-goc-video");
            hang.Add(b);
            nutGoc[k] = b;
        }
        nutTuDong = new Button(() => DatTuDong(!tuDong)) { text = "Tự động" };
        nutTuDong.AddToClassList("nut-goc-video");
        hang.Add(nutTuDong);
        nutDong = new Button(() => { if (lon) DatLon(false); else Hien(false); }) { text = "✕" };
        nutDong.AddToClassList("nut-goc-video");
        hang.Add(nutDong);
        // chạm khung (trong Editor; trên máy WebView nhận chạm và báo "cham")
        oVideo.RegisterCallback<ClickEvent>(_ => DatLon(!lon));
        lop.RegisterCallback<GeometryChangedEvent>(_ => KhopKhung());
#if UNITY_ANDROID && !UNITY_EDITOR
        goc.Q("chuThayVideo")?.AddToClassList("an");
#endif
    }

    // ------------------------------------------------------------------ Mở / đóng
    /// <summary>Nạp link của thí nghiệm; có link thì hiện khung và nạp trang.</summary>
    public void Mo(GoiThiNghiem g)
    {
        DongWeb();
        goi = g;
        ma = KhoVideo5Goc.Doc(g.id);
        gocChieu = gocNhin = null;
        DatTuDong(true);
        DatLon(false);
        Hien(CoVideo);
    }

    public void Dong()
    {
        Hien(false);
        DongWeb();
        goi = null;
        ma.Clear();
    }

    /// <summary>Nút Video: bật/tắt khung; chưa có link thì mở màn nhập link.</summary>
    public void YeuCauNhapLink() => CanNhapLink?.Invoke();

    public void BatTat()
    {
        if (!CoVideo) YeuCauNhapLink();
        else Hien(!DangHien);
    }

    public void Hien(bool bat)
    {
        bat &= CoVideo;
        lop.EnableInClassList("an", !bat);
        if (bat) TaoWeb();
        CapNhatWeb();
    }

    /// <summary>Tạm dừng khi app vào nền, AR tự tắt, hoặc màn khác che (màn nhập link).</summary>
    public void TamDung(bool dung)
    {
        tamDung = dung;
        CapNhatWeb();
    }

    void OnApplicationPause(bool vaoNen) => TamDung(vaoNen);

    void DatLon(bool bat)
    {
        lon = bat;
        lop.EnableInClassList("lop-video--lon", bat);
    }

    void DatTuDong(bool bat)
    {
        tuDong = bat;
        nutTuDong?.EnableInClassList("nut-goc-video--chon", bat);
        if (bat) gocNhin = null;   // tính lại ngay ở khung hình sau
    }

    // ------------------------------------------------------------------ Chọn góc
    void Update()
    {
        if (!DangHien || !tuDong || LayGocNhin == null) return;
        string k = LayGocNhin();
        if (k == null || k == gocNhin) return;
        gocNhin = k;
        Chieu(KhoVideo5Goc.GocChieu(k, ma.ContainsKey));
    }

    void Chieu(string k)
    {
        if (k == null || !ma.ContainsKey(k)) return;
        if (k != gocChieu)
        {
            gocChieu = k;
            LenhDaGui.Add(k);
            Debug.Log($"ARLAB_VIDEO5 chonGoc({k})");
            GuiJS($"chonGoc('{k}')");
        }
        foreach (var (key, b) in nutGoc)
        {
            b.EnableInClassList("nut-goc-video--chon", key == gocChieu);
            b.SetEnabled(ma.ContainsKey(key));
        }
        chu.text = tuDong && gocNhin != null && gocNhin != gocChieu
            ? $"{GocNhin.Ten(gocNhin)} — chưa có video, đang chiếu {GocNhin.Ten(gocChieu)}"
            : $"Đang chiếu: {GocNhin.Ten(gocChieu)}" + (tuDong ? "" : " (chọn tay)");
    }

    // ------------------------------------------------------------------ WebView
    string ThamSo() => "?v=" + string.Join(",", KhoVideo5Goc.ThuTu.Select(k => ma.TryGetValue(k, out var v) ? v : "")) + "&nhung=1&tuchay=1";

    void TaoWeb()
    {
#if UNITY_ANDROID && !UNITY_EDITOR
        if (web != null) return;
        sanSang = false;
        web = new GameObject("WebViewVideo5").AddComponent<WebViewObject>();
        web.Init(cb: KhiTrangBao, err: e => BaoLoi("Không nạp được trang phát: " + e), httpErr: e => BaoLoi("Trang phát lỗi HTTP " + e),
                 ld: _ => CapNhatWeb(), transparent: false, zoom: false);
        string url = JsonUtility.FromJson<CauHinh>(Resources.Load<TextAsset>("cau-hinh-video").text).urlTrang;
        if (!string.IsNullOrEmpty(url)) web.LoadURL(url + ThamSo());
        else
        {
            // chưa có nơi đặt trang: nạp nội dung trang với baseUrl https (YouTube có thể báo lỗi 153, xem phiếu v0.3b)
            string html = Resources.Load<TextAsset>("phat5goc").text;
            int i = html.IndexOf("<head>", StringComparison.Ordinal) + "<head>".Length;
            html = html.Insert(i, $"<script>window.THAM_SO='{ThamSo()}';</script>");
            web.LoadHTML(html, "https://arlab.invalid/");
        }
        KhopKhung();
#endif
        Debug.Log("ARLAB_VIDEO5 nap trang " + ThamSo());
    }

    void DongWeb()
    {
#if UNITY_ANDROID && !UNITY_EDITOR
        if (web != null) Destroy(web.gameObject);
        web = null;
#endif
        sanSang = false;
    }

    Action<string> choBaoCao;

    /// <summary>Lấy baoCao() của trang phát (JSON) để gửi kèm nhật ký; trả null nếu không có trang đang chạy.</summary>
    public void XinBaoCao(Action<string> xong)
    {
#if UNITY_ANDROID && !UNITY_EDITOR
        if (web != null && sanSang)
        {
            choBaoCao = xong;
            web.EvaluateJS("Unity.call('baocao:' + baoCao())");
            return;
        }
#endif
        xong(null);
    }

    void KhiTrangBao(string tin)
    {
        if (tin.StartsWith("baocao:"))
        {
            var x = choBaoCao;
            choBaoCao = null;
            x?.Invoke(tin.Substring("baocao:".Length));
        }
        else if (tin == "san-sang")
        {
            sanSang = true;
            string k = gocChieu;
            gocChieu = null;   // gửi lại góc đang chọn: lệnh trước lúc trang sẵn sàng bị mất
            if (k != null) Chieu(k);
            CapNhatWeb();
        }
        else if (tin == "cham") DatLon(!lon);
        else if (tin.StartsWith("loi:"))
            BaoLoi($"Trình phát YouTube báo lỗi {tin.Substring(4)}. Nếu là lỗi 153: cần đặt trang phát trên https.");
    }

    void BaoLoi(string s)
    {
        chu.text = s;
        Debug.LogWarning("ARLAB_VIDEO5 " + s);
    }

    void GuiJS(string js)
    {
#if UNITY_ANDROID && !UNITY_EDITOR
        if (web != null && sanSang) web.EvaluateJS(js);
#endif
    }

    // Hiện / ẩn WebView theo khung giao diện; phát / tạm dừng trang theo đó.
    void CapNhatWeb()
    {
        bool hien = DangHien && !tamDung;
#if UNITY_ANDROID && !UNITY_EDITOR
        if (web == null) return;
        web.SetVisibility(hien);
        GuiJS(hien ? "batDau()" : "tamDung()");
#endif
        if (hien) KhopKhung();
    }

    // Đặt WebView khít ô oVideo (toạ độ panel → điểm ảnh màn hình); khung nhỏ giữ tỉ lệ 16:9.
    void KhopKhung()
    {
        if (!lon && oVideo.resolvedStyle.width > 0)
        {
            float h = oVideo.resolvedStyle.width * 9f / 16f;
            if (Mathf.Abs(oVideo.resolvedStyle.height - h) > 0.5f) oVideo.style.height = h;
        }
        else if (lon) oVideo.style.height = StyleKeyword.Auto;
#if UNITY_ANDROID && !UNITY_EDITOR
        if (web == null || goc.panel == null) return;
        var r = oVideo.worldBound;
        float s = Screen.width / goc.panel.visualTree.worldBound.width;
        web.SetMargins(Mathf.RoundToInt(r.xMin * s), Mathf.RoundToInt(r.yMin * s),
                       Mathf.RoundToInt(Screen.width - r.xMax * s), Mathf.RoundToInt(Screen.height - r.yMax * s));
#endif
    }
}
