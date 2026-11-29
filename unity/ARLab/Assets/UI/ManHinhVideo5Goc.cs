using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;

/// <summary>
/// Màn "Video 5 góc": 5 ô dán link YouTube (Trước · Trái · Phải · Sau · Trên) cho một thí nghiệm, lưu trong máy.
/// Chép / dán cả 5 link thành một dòng "ARLAB-V5|…" để gửi sang máy khác.
/// </summary>
public class ManHinhVideo5Goc : MonoBehaviour
{
    static readonly Dictionary<string, Color32> MauGoc = new Dictionary<string, Color32>
    {
        ["truoc"] = new Color32(0xd6, 0x45, 0x41, 0xff), ["trai"] = new Color32(0x2f, 0x6f, 0xd6, 0xff),
        ["phai"] = new Color32(0x2e, 0x9e, 0x5b, 0xff), ["sau"] = new Color32(0xe0, 0xa4, 0x00, 0xff),
        ["tren"] = new Color32(0x6b, 0x72, 0x80, 0xff),
    };

    public bool DangMo => man != null && !man.ClassListContains("an");

    VisualElement goc, man, hopXacNhan;
    ScrollView cuon;
    Label tieuDe, chuXacNhan, thongBao;
    readonly Dictionary<string, (TextField o, Label trangThai)> hang = new Dictionary<string, (TextField, Label)>();

    GoiThiNghiem goi;
    Action khiDong;
    Dictionary<string, string> choGhiDe;

    public void Gan(VisualElement gocUI)
    {
        goc = gocUI;
        man = goc.Q("manVideo5");
        cuon = goc.Q<ScrollView>("cuonVideo5");
        hopXacNhan = goc.Q("hopXacNhan");
        tieuDe = goc.Q<Label>("tieuDeVideo5");
        chuXacNhan = goc.Q<Label>("chuXacNhan");
        thongBao = goc.Q<Label>("thongBaoVideo5");

        var ds = goc.Q("dsVideo5");
        foreach (var k in KhoVideo5Goc.ThuTu)
        {
            var h = new VisualElement();
            h.AddToClassList("hang-video5");
            var dau = new VisualElement();
            dau.AddToClassList("dau-hang-video5");
            var cham = new VisualElement();
            cham.AddToClassList("cham-goc");
            cham.style.backgroundColor = (Color)MauGoc[k];
            dau.Add(cham);
            var ten = new Label(GocNhin.Ten(k));
            ten.AddToClassList("ten-goc");
            dau.Add(ten);
            var tt = new Label();
            tt.AddToClassList("trang-thai-link");
            dau.Add(tt);
            h.Add(dau);

            var duoi = new VisualElement();
            duoi.AddToClassList("duoi-hang-video5");
            var o = new TextField { name = "oLink_" + k };
            o.AddToClassList("o-tim");
            o.AddToClassList("o-link");
            o.textEdition.placeholder = "Dán link YouTube hoặc mã 11 kí tự";
            o.RegisterValueChangedCallback(_ => KiemO(k));
            // bàn phím điện thoại: cuộn ô đang gõ lên trên
            o.RegisterCallback<FocusInEvent>(_ => o.schedule.Execute(() => cuon.ScrollTo(h)).StartingIn(300));
            duoi.Add(o);
            var dan = new Button(() => { o.value = GUIUtility.systemCopyBuffer?.Trim() ?? ""; }) { text = "Dán" };
            dan.AddToClassList("nut-phu");
            duoi.Add(dan);
            h.Add(duoi);
            ds.Add(h);
            hang[k] = (o, tt);
        }

        goc.Q<Button>("nutDongVideo5").clicked += () => Dong();
        goc.Q<Button>("nutLuuVideo5").clicked += Luu;
        goc.Q<Button>("nutXoaVideo5").clicked += () => { foreach (var (o, _) in hang.Values) o.value = ""; BaoTin("Đã xoá các ô. Bấm Lưu để ghi."); };
        goc.Q<Button>("nutChepCauHinh").clicked += ChepCauHinh;
        goc.Q<Button>("nutDanCauHinh").clicked += DanCauHinh;
        goc.Q<Button>("nutGhiDe").clicked += () => { ApDung(choGhiDe); AnXacNhan(); BaoTin("Đã dán cấu hình. Bấm Lưu để ghi."); };
        goc.Q<Button>("nutHuyDan").clicked += AnXacNhan;
    }

    /// <summary>Mở màn cho thí nghiệm <paramref name="g"/>; <paramref name="xong"/> gọi khi đóng (lưu hay không).</summary>
    public void Mo(GoiThiNghiem g, Action xong)
    {
        goi = g;
        khiDong = xong;
        tieuDe.text = "Video 5 góc · " + g.title;
        ApDung(KhoVideo5Goc.Doc(g.id));
        AnXacNhan();
        BaoTin("");
        man.RemoveFromClassList("an");
    }

    public void Dong()
    {
        man.AddToClassList("an");
        var x = khiDong;
        khiDong = null;
        x?.Invoke();
    }

    void Update()
    {
        if (!DangMo) return;
        // chừa chỗ cho bàn phím điện thoại ở cuối danh sách để cuộn được ô dưới cùng lên
        float k = TouchScreenKeyboard.visible ? TouchScreenKeyboard.area.height : 0f;
        float s = goc.panel != null ? goc.panel.visualTree.worldBound.height / Screen.height : 1f;
        cuon.contentContainer.style.paddingBottom = k * s;
    }

    void ApDung(Dictionary<string, string> ma)
    {
        foreach (var k in KhoVideo5Goc.ThuTu)
            hang[k].o.SetValueWithoutNotify(ma != null && ma.TryGetValue(k, out var v) ? v : "");
        foreach (var k in KhoVideo5Goc.ThuTu) KiemO(k);
    }

    // ✓ + mã / ✗ Link không đúng / trống
    void KiemO(string k)
    {
        var (o, tt) = hang[k];
        string s = o.value?.Trim() ?? "";
        string m = LinkYouTube.TachMa(s);
        tt.text = s.Length == 0 ? "" : m != null ? "✓ " + m : "✗ Link không đúng";
        tt.EnableInClassList("trang-thai-link--dung", m != null);
        tt.EnableInClassList("trang-thai-link--sai", s.Length > 0 && m == null);
    }

    Dictionary<string, string> MaHienTai(out int soSai)
    {
        var kq = new Dictionary<string, string>();
        soSai = 0;
        foreach (var k in KhoVideo5Goc.ThuTu)
        {
            string s = hang[k].o.value?.Trim() ?? "";
            if (s.Length == 0) continue;
            string m = LinkYouTube.TachMa(s);
            if (m == null) soSai++;
            else kq[k] = m;
        }
        return kq;
    }

    void Luu()
    {
        var ma = MaHienTai(out int soSai);
        if (soSai > 0) { BaoTin($"Còn {soSai} ô link không đúng (✗). Sửa hoặc xoá trước khi lưu."); return; }
        KhoVideo5Goc.Ghi(goi.id, ma);
        Debug.Log($"ARLAB_VIDEO5 luu {goi.id}: {KhoVideo5Goc.ChuoiCauHinh(goi.id, ma)}");
        Dong();
    }

    void ChepCauHinh()
    {
        var ma = MaHienTai(out int soSai);
        GUIUtility.systemCopyBuffer = KhoVideo5Goc.ChuoiCauHinh(goi.id, ma);
        BaoTin($"Đã chép cấu hình ({ma.Count} video)" + (soSai > 0 ? $", bỏ qua {soSai} ô sai." : ". Gửi qua Zalo rồi dán ở máy khác."));
    }

    void DanCauHinh()
    {
        if (!KhoVideo5Goc.DocChuoiCauHinh(GUIUtility.systemCopyBuffer, out string id, out var ma))
        {
            BaoTin("Bộ nhớ tạm không có chuỗi cấu hình ARLAB-V5 hợp lệ.");
            return;
        }
        if (id == goi.id) { ApDung(ma); BaoTin("Đã dán cấu hình. Bấm Lưu để ghi."); return; }
        choGhiDe = ma;
        chuXacNhan.text = $"Chuỗi này là của thí nghiệm \"{id}\". Dán {ma.Count} video vào \"{goi.title}\"?";
        hopXacNhan.RemoveFromClassList("an");
    }

    void AnXacNhan()
    {
        choGhiDe = null;
        hopXacNhan.AddToClassList("an");
    }

    void BaoTin(string s) => thongBao.text = s;
}
