using System;
using System.Collections.Generic;
using System.Linq;
using GLTFast;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

/// <summary>
/// Điều khiển giao diện app (UI Toolkit): màn Thư viện và màn Chi tiết 3D.
/// Mở app không bật XR, không mở camera của máy.
/// </summary>
public class AppARLab : MonoBehaviour
{
    public UIDocument giaoDien;
    public XemMoHinh3D xem3D;
    public Transform gocMoHinh;
    public ManHinhAR manAR;
    public LopVideo lopVideo;
    public ManHinhVideo5Goc manVideo5;
    public TrinhPhatVideoLuoi videoLuoi;
    public MoPhongThiNghiem moPhong;
    public Shader shaderKinh;        // ARLab/KinhKhucXa
    public Material vatLieuBong;     // ARLab/BongDo

    static readonly (string ma, string ten)[] s_ChuDe =
        { (null, "Tất cả"), ("dien-hoc", "Điện"), ("quang-hoc", "Quang"), ("co-hoc", "Cơ"), ("nhiet-hoc", "Nhiệt"), ("tu-hoc", "Từ") };
    static readonly string[] s_MauCham = { "cham--1", "cham--2", "cham--3", "cham--4", "cham--5" };

    VisualElement manThuVien, manChiTiet, danhSach, noiDungTab;
    Label trangThai, tieuDeChiTiet, phuDeChiTiet, dangNap;
    TextField oTim;
    readonly List<Button> chips = new List<Button>();
    readonly List<Button> tabs = new List<Button>();
    string chuDe;
    bool chiDaTai;   // tab "Đã tải": chỉ hiện gói mở được khi không có mạng
    readonly List<Label> tabDuoi = new List<Label>();

    List<GoiThiNghiem> goi = new List<GoiThiNghiem>();
    GoiThiNghiem dangXem;
    GltfImport moHinh;
    Transform hopMoHinh;
    Button nutAR, nutThiNghiem3D, nutGhepAR3D, nutVideo3D, nutViTriVideo3D;
    VisualElement hangNut3D;
    float chieuCao;
    int luotNap;
    Vector3 tamMoHinh;   // tâm hộp bao mô hình ở màn Xem 3D
    string gocXem3D;

    async void Start()
    {
        var r = giaoDien.rootVisualElement;
        manThuVien = r.Q("manThuVien");
        manChiTiet = r.Q("manChiTiet");
        danhSach = r.Q("danhSach");
        noiDungTab = r.Q("noiDungTab");
        trangThai = r.Q<Label>("trangThai");
        tieuDeChiTiet = r.Q<Label>("tieuDeChiTiet");
        phuDeChiTiet = r.Q<Label>("phuDeChiTiet");
        dangNap = r.Q<Label>("dangNap");
        oTim = r.Q<TextField>("oTim");

        oTim.RegisterValueChangedCallback(_ => VeThuVien());
        var dongChip = r.Q("dongChip");
        foreach (var (ma, ten) in s_ChuDe)
        {
            var b = new Button(() => { chuDe = ma; VeThuVien(); }) { text = ten };
            b.AddToClassList("chip");
            b.userData = ma;
            dongChip.Add(b);
            chips.Add(b);
        }
        tabs.AddRange(r.Query<Button>(className: "tab").ToList());
        for (int i = 0; i < tabs.Count; i++)
        {
            int k = i;
            tabs[i].clicked += () => ChonTab(k);
        }
        r.Q<Button>("nutQuayLai").clicked += VeManThuVien;
        tabDuoi.AddRange(r.Query<Label>(className: "tab-duoi").ToList());
        for (int i = 0; i < 2; i++)   // "Thư viện", "Đã tải"; "Bài học" chưa có
        {
            bool daTai = i == 1;
            tabDuoi[i].RegisterCallback<ClickEvent>(_ => { chiDaTai = daTai; VeThuVien(); });
        }

        nutAR = r.Q<Button>("nutAR");
        nutAR.SetEnabled(false);
        nutAR.clicked += VaoAR;
        manAR.Gan(r);
        manAR.DaDong += () =>
        {
            manChiTiet.RemoveFromClassList("an");
            xem3D.Hien(true);
            lopVideo.LayGocNhin = GocXem3D;
            if (moPhong != null) moPhong.LayGocHienTai = GocXem3D;
            CapNhatNut3D();
        };
        if (lopVideo != null) lopVideo.videoLuoi = videoLuoi;
        lopVideo.Gan(r);
        manVideo5.Gan(r);
        lopVideo.CanNhapLink += MoNhapLink;
        r.Q<Button>("nutVideo5").clicked += MoNhapLink;

        hangNut3D = r.Q("hangNut3D");
        nutThiNghiem3D = r.Q<Button>("nutThiNghiem3D");
        nutGhepAR3D = r.Q<Button>("nutGhepAR3D");
        nutVideo3D = r.Q<Button>("nutVideo3D");
        if (nutVideo3D != null) nutVideo3D.clicked += () => lopVideo.BatTat();
        lopVideo.GiuVideoChay = () => moPhong != null && moPhong.DangGhepAR;
        lopVideo.DoiHienThi += CapNhatNut3D;
        if (moPhong != null)
        {
            moPhong.Gan(r);
            moPhong.TrangThaiThayDoi += CapNhatNut3D;
        }
        if (nutThiNghiem3D != null) nutThiNghiem3D.clicked += () => moPhong?.BatTatBang();
        if (nutGhepAR3D != null) nutGhepAR3D.clicked += () => moPhong?.BatTatGhepAR();
        nutViTriVideo3D = r.Q<Button>("nutViTriVideo3D");
        if (nutViTriVideo3D != null) nutViTriVideo3D.clicked += () => moPhong?.DoiTruocSau();

        xem3D.GanKhung(r.Q("khung3D"));
        VeManThuVien();

        try
        {
            goi = await KhoGoi.NapDanhMuc();
            foreach (var g in goi) await KhoGoi.NapAnh(g);
            if (KhoGoi.NguonDanhMuc == KhoGoi.NguonMayChu) { trangThai.AddToClassList("an"); KiemBanMoi(); }
            else trangThai.text = $"Không kết nối được máy chủ — đang dùng {KhoGoi.NguonDanhMuc}. Thí nghiệm chưa tải về thì cần có mạng.";
        }
        catch (Exception e)
        {
            trangThai.text = "Không nạp được danh sách thí nghiệm. " + e.Message;
            Debug.LogError("ARLAB danh muc: " + e);
        }
        VeThuVien();
    }

    // Kênh cập nhật app (app.json trên máy chủ): có bản mới thì hiện dải "Có bản … — Tải về".
    async void KiemBanMoi()
    {
        var t = await BanApp.Doc();
        if (t != null) CheDoVideoGhep.GhiMacDinhMayChu(t.videoGhepAR);   // cài đặt từ xa, áp dụng lần mở Ghép AR kế tiếp
        var bao = BanApp.CanBao(t, BanApp.MaDangChay());
        if (bao == null) return;
        var r = giaoDien.rootVisualElement;
        var dai = r.Q("daiBanMoi");
        r.Q<Label>("chuBanMoi").text = bao.Value.chu;
        dai.EnableInClassList("dai-ban-moi--manh", bao.Value.manh);
        dai.RemoveFromClassList("an");
        var nutTai = r.Q<Button>("nutTaiBanMoi");
        nutTai.text = "Cập nhật";
        bool dangTai = false;
        nutTai.clicked += async () =>
        {
            if (dangTai) return;
            if (CapNhatApp.CanBatQuyen) { if (CapNhatApp.CaiLai()) return; }   // vừa bật quyền cài → mở trình cài, không tải lại
            dangTai = true;
            nutTai.SetEnabled(false);
            string chuCu = r.Q<Label>("chuBanMoi").text;
            // Tải ngay trong app rồi mở trình cài của Android; lỗi thì mở trình duyệt như trước.
            bool ok = await CapNhatApp.TaiVaCai(t.url, t.phienBan, chu => r.Q<Label>("chuBanMoi").text = chu);
            if (!ok)
            {
                r.Q<Label>("chuBanMoi").text = chuCu;
                Application.OpenURL(t.url);
            }
            else if (CapNhatApp.CanBatQuyen)
            {
                r.Q<Label>("chuBanMoi").text = "Bật \"Cho phép từ nguồn này\" cho AR Lab, quay lại rồi bấm \"Cài\".";
                nutTai.text = "Cài";
            }
            nutTai.SetEnabled(true);
            dangTai = false;
        };
        r.Q<Button>("nutDeSauBanMoi").clicked += () => dai.AddToClassList("an");
        Debug.Log($"ARLAB app: co ban {t.phienBan} (ma {t.maPhienBan}), dang chay ma {BanApp.MaDangChay()}");
    }

    void Update()
    {
        // Nút Back của Android = phím Escape trong Input System
        if (Keyboard.current == null || !Keyboard.current.escapeKey.wasPressedThisFrame) return;
        if (manVideo5.DangMo) manVideo5.Dong();
        else if (moPhong != null && moPhong.DangHienBang) moPhong.BatTatBang(false);
        else if (manAR.DangMo) manAR.Dong();
        else if (dangXem != null) VeManThuVien();
        else Application.Quit();
    }

    // ------------------------------------------------------------------ Thư viện
    void VeManThuVien()
    {
        dangXem = null;
        luotNap++;
        lopVideo.Dong();
        BoMoHinh();
        manChiTiet.AddToClassList("an");
        manThuVien.RemoveFromClassList("an");
        xem3D.Hien(false);
        VeThuVien();   // nhãn "Mới" / "Đã tải" có thể đổi sau khi vừa tải mô hình
    }

    void VeThuVien()
    {
        foreach (var c in chips) c.EnableInClassList("chip--chon", (string)c.userData == chuDe);
        for (int i = 0; i < tabDuoi.Count; i++) tabDuoi[i].EnableInClassList("tab-duoi--chon", i == (chiDaTai ? 1 : 0));

        string tim = oTim.value?.Trim() ?? "";
        var ds = goi.Where(g => (chuDe == null || g.subject?.topic == chuDe) && (!chiDaTai || (g.CoMoHinh && g.DaTai)) &&
                                (tim.Length == 0 || g.title.IndexOf(tim, StringComparison.CurrentCultureIgnoreCase) >= 0))
                    .ToList();
        danhSach.Clear();
        if (chiDaTai) danhSach.Add(TaoTheNgoaiTuyen());
        if (ds.Count == 0 && goi.Count > 0)
        {
            danhSach.Add(TaoNhan(chiDaTai ? "Chưa có thí nghiệm nào tải về máy." : "Không có thí nghiệm phù hợp.", "trang-thai"));
            return;
        }

        VisualElement luoi = null;
        for (int i = 0; i < ds.Count; i++)
        {
            bool lon = i == 0;
            var the = TaoThe(ds[i], lon);
            if (lon) { danhSach.Add(the); continue; }
            if (luoi == null || luoi.childCount == 2)
            {
                luoi = new VisualElement();
                luoi.AddToClassList("luoi");
                danhSach.Add(luoi);
            }
            luoi.Add(the);
        }
        if (luoi != null && luoi.childCount == 1)
        {
            var dem = new VisualElement();   // giữ thẻ lẻ cuối cùng ở nửa trái
            dem.AddToClassList("the--dem");
            luoi.Add(dem);
        }
    }

    // ------------------------------------------------------------------ Tab Đã tải: dùng ngoại tuyến, xoá bộ nhớ đệm, gửi nhật ký
    bool dangTaiTatCa;

    VisualElement TaoTheNgoaiTuyen()
    {
        var the = new VisualElement();
        the.AddToClassList("the-ngoai-tuyen");
        var chua = goi.Where(g => g.CoMoHinh && !g.canAppMoi && !g.DaTai).ToList();
        float mb = chua.Sum(g => g.dungLuong) / 1048576f;
        var tt = TaoNhan(chua.Count == 0 ? "Mọi thí nghiệm đã tải về máy: dùng được khi không có mạng."
                                         : $"{chua.Count} thí nghiệm chưa tải, tổng {mb:0.0} MB.", "chu-huong-dan");
        the.Add(tt);
        var hang = new VisualElement();
        hang.AddToClassList("hang-nut-video5");
        the.Add(hang);

        Button nutTai = null;
        nutTai = new Button(async () =>
        {
            if (dangTaiTatCa) return;
            dangTaiTatCa = true;
            nutTai.SetEnabled(false);
            try
            {
                for (int i = 0; i < chua.Count; i++)
                {
                    var g = chua[i];
                    int thu = i + 1;
                    await KhoGoi.TaiTruoc(g, p => tt.text = $"Đang tải {thu}/{chua.Count}: {g.title} — {p * 100f:0} %");
                    g.nhanMoi = null;
                    await KhoGoi.NapAnh(g);
                }
                Debug.Log($"ARLAB goi: tai truoc {chua.Count} goi");
                VeThuVien();
            }
            catch (Exception e)
            {
                tt.text = "Tải chưa xong (cần mạng): " + e.Message;
                nutTai.SetEnabled(true);
            }
            finally { dangTaiTatCa = false; }
        }) { text = mb > 0f ? $"Tải tất cả ({mb:0.0} MB)" : "Tải tất cả" };
        nutTai.AddToClassList("nut-phu");
        nutTai.SetEnabled(chua.Count > 0);
        hang.Add(nutTai);

        var xacNhan = new VisualElement();
        xacNhan.AddToClassList("hop-xac-nhan");
        xacNhan.AddToClassList("an");
        xacNhan.Add(TaoNhan("Xoá mọi thí nghiệm đã tải về máy? Gói có sẵn trong app vẫn còn; lần sau mở cần mạng để tải lại.", "chu-huong-dan"));
        var hangXn = new VisualElement();
        hangXn.AddToClassList("hang-nut-video5");
        var nutXoaThat = new Button(async () =>
        {
            KhoGoi.XoaBoNhoDem();
            Debug.Log("ARLAB goi: da xoa bo nho dem");
            goi = await KhoGoi.NapDanhMuc();
            foreach (var g in goi) await KhoGoi.NapAnh(g);
            VeThuVien();
        }) { text = "Xoá" };
        nutXoaThat.AddToClassList("nut-phu");
        var nutHuy = new Button(() => xacNhan.AddToClassList("an")) { text = "Huỷ" };
        nutHuy.AddToClassList("nut-phu");
        hangXn.Add(nutXoaThat);
        hangXn.Add(nutHuy);
        xacNhan.Add(hangXn);

        var nutXoa = new Button(() => xacNhan.RemoveFromClassList("an")) { text = "Xoá bộ nhớ đệm" };
        nutXoa.AddToClassList("nut-phu");
        hang.Add(nutXoa);
        var nutNhatKy = new Button(() => NhatKy.GuiCo(lopVideo, s => tt.text = s)) { text = "Gửi nhật ký" };
        nutNhatKy.AddToClassList("nut-phu");
        hang.Add(nutNhatKy);
        the.Add(xacNhan);
        return the;
    }

    VisualElement TaoThe(GoiThiNghiem g, bool lon)
    {
        var the = new Button(() => MoChiTiet(g));
        the.AddToClassList("the");
        the.AddToClassList(lon ? "the--lon" : "the--nho");

        var anh = new VisualElement();
        anh.AddToClassList("anh-the");
        if (g.anh != null) anh.style.backgroundImage = new StyleBackground(g.anh);   // ảnh lấy từ gói lúc chạy
        the.Add(anh);

        the.Add(TaoNhan(g.title, "ten-the"));
        the.Add(TaoNhan(MoTaNgan(g), "phu-the"));

        if (!g.CoMoHinh)
        {
            the.SetEnabled(false);
            the.AddToClassList("the--sap-co");
            anh.Add(TaoNhan("Sắp có", "nhan-sap-co"));
        }
        else if (g.canAppMoi)
        {
            the.SetEnabled(false);
            the.AddToClassList("the--sap-co");
            anh.Add(TaoNhan("Cần cập nhật app", "nhan-sap-co"));
        }
        else
        {
            if (g.status == "draft") anh.Add(TaoNhan("Bản nháp", "nhan-nhap"));
            if (g.nhanMoi != null) anh.Add(TaoNhan(g.nhanMoi, "nhan-moi"));
        }
        return the;
    }

    static string MoTaNgan(GoiThiNghiem g)
    {
        string lop = g.subject?.grades != null && g.subject.grades.Length > 0 ? "Lớp " + string.Join(", ", g.subject.grades) : "";
        string cd = s_ChuDe.FirstOrDefault(c => c.ma != null && c.ma == g.subject?.topic).ten;
        return string.Join(" · ", new[] { lop, cd }.Where(s => !string.IsNullOrEmpty(s)));
    }

    // ------------------------------------------------------------------ Chi tiết 3D
    async void MoChiTiet(GoiThiNghiem g)
    {
        dangXem = g;
        tieuDeChiTiet.text = g.title;
        phuDeChiTiet.text = MoTaNgan(g);
        manThuVien.AddToClassList("an");
        manChiTiet.RemoveFromClassList("an");
        dangNap.text = "Đang nạp mô hình…";
        dangNap.RemoveFromClassList("an");
        noiDungTab.Clear();
        BoMoHinh();
        nutAR.SetEnabled(false);
        xem3D.Hien(true);
        gocXem3D = null;
        lopVideo.LayGocNhin = GocXem3D;
        lopVideo.Mo(g);

        int luot = ++luotNap;
        var hop = new GameObject(g.id).transform;
        hop.SetParent(gocMoHinh, false);
        try
        {
            var imp = await KhoGoi.NapMoHinh(g, hop, tienDo: p =>
            {
                if (luot == luotNap) dangNap.text = $"Đang tải mô hình… {p * 100f:0} %";
            });
            if (luot != luotNap)   // người dùng đã rời màn này trong lúc nạp
            {
                Destroy(hop.gameObject);
                imp.Dispose();
                return;
            }
            moHinh = imp;
            hopMoHinh = hop;
            nutAR.SetEnabled(true);
            var b = KhoGoi.HopBao(hop);
            chieuCao = b.size.y;
            tamMoHinh = b.center;
            ThauKinhKhucXa.Gan(hop, shaderKinh, g.thauKinh);
            TaoMatBong(hop, b);
            if (moPhong != null)
            {
                moPhong.LayGocHienTai = GocXem3D;
                moPhong.Nap(g, hop, videoLuoi);
            }
            CapNhatNut3D();
            xem3D.NhinVao(b);
            dangNap.AddToClassList("an");
            ChonTab(0);
        }
        catch (Exception e)
        {
            if (luot == luotNap)
                dangNap.text = g.DaTai ? "Không nạp được mô hình. " + e.Message
                                       : "Chưa tải được mô hình: cần kết nối mạng ở lần mở đầu tiên. " + e.Message;
            Debug.LogError("ARLAB mo hinh " + g.id + ": " + e);
        }
    }

    // Góc nhìn ở màn Xem 3D: vị trí camera ảo so với tâm mô hình (kéo xoay là đổi video).
    string GocXem3D()
    {
        if (hopMoHinh == null || manAR.DangMo) return null;
        Vector3 v = Quaternion.Inverse(hopMoHinh.rotation) * (xem3D.transform.position - tamMoHinh);
        gocXem3D = GocNhin.Tinh(v, 0f, gocXem3D).key;
        return gocXem3D;
    }

    // Màn nhập 5 link (nút "Video 5 góc", giữ nút Video ở màn AR, hoặc bấm Video khi chưa có link).
    void MoNhapLink()
    {
        var g = dangXem;
        if (g == null) return;
        lopVideo.TamDung(true);
        manVideo5.Mo(g, () =>
        {
            lopVideo.TamDung(false);
            if (dangXem == g) lopVideo.Mo(g);   // nạp lại link vừa lưu
        });
    }

    // Camera của máy chỉ bật từ đây (PhienAR nạp XR khi vào màn AR).
    void VaoAR()
    {
        if (hopMoHinh == null) return;
        manChiTiet.AddToClassList("an");
        moPhong?.BatTatBang(false);
        if (moPhong != null) moPhong.LayGocHienTai = () => manAR.GocHienTai;
        manAR.Mo(dangXem, hopMoHinh, chieuCao);
    }

    void CapNhatNut3D()
    {
        bool co = moPhong != null && moPhong.CoMoPhong && dangXem != null && !manAR.DangMo;
        bool coVideo = lopVideo != null && lopVideo.CoVideo && dangXem != null && !manAR.DangMo;
        // Khung video góc đang mở thì ẩn hàng nút (khung đè lên hàng nút; tắt bằng nút Đóng trong khung).
        hangNut3D?.EnableInClassList("an", (!co && !coVideo) || (coVideo && lopVideo.DangHien));
        nutThiNghiem3D?.EnableInClassList("an", !co);
        nutGhepAR3D?.EnableInClassList("an", !co);
        nutVideo3D?.EnableInClassList("an", !coVideo);
        nutVideo3D?.EnableInClassList("nut-cong-cu--bat", coVideo && lopVideo.DangHien);
        nutThiNghiem3D?.EnableInClassList("nut-cong-cu--bat", co && moPhong.DangHienBang);
        nutGhepAR3D?.EnableInClassList("nut-cong-cu--bat", co && moPhong.DangGhepAR);
        // nút đổi vị trí màn chiếu video (trước ⇄ sau mô hình) chỉ hiện khi đang Ghép AR
        bool coViTri = co && moPhong.DangGhepAR;
        nutViTriVideo3D?.EnableInClassList("an", !coViTri);
        if (coViTri && nutViTriVideo3D != null) nutViTriVideo3D.text = CheDoVideoGhep.NhanNutNhanh(moPhong.CheDoVideo);
    }

    // Mặt phẳng trong suốt dưới đáy mô hình chỉ để nhận bóng đổ (đi theo mô hình sang màn AR).
    void TaoMatBong(Transform hop, Bounds b)
    {
        var q = GameObject.CreatePrimitive(PrimitiveType.Quad);
        Destroy(q.GetComponent<Collider>());
        q.name = "BongDo";
        q.transform.SetParent(hop, true);
        q.transform.SetPositionAndRotation(new Vector3(b.center.x, b.min.y + 0.0005f, b.center.z), Quaternion.Euler(90f, 0f, 0f));
        float c = Mathf.Max(b.size.x, b.size.z) * 3f;
        q.transform.localScale = new Vector3(c, c, 1f);
        var r = q.GetComponent<MeshRenderer>();
        r.sharedMaterial = vatLieuBong;
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
    }

    void BoMoHinh()
    {
        moPhong?.Don();
        CapNhatNut3D();
        foreach (Transform c in gocMoHinh) Destroy(c.gameObject);
        moHinh?.Dispose();
        moHinh = null;
        hopMoHinh = null;
    }

    void ChonTab(int k)
    {
        for (int i = 0; i < tabs.Count; i++) tabs[i].EnableInClassList("tab--chon", i == k);
        noiDungTab.Clear();
        var g = dangXem;
        if (g == null || moHinh == null) return;

        if (k == 0)
        {
            var bp = BangTenBoPhan.LietKe(gocMoHinh);
            for (int i = 0; i < bp.Count; i++)
            {
                var dong = new VisualElement();
                dong.AddToClassList("dong-bo-phan");
                var cham = new VisualElement();
                cham.AddToClassList("cham");
                cham.AddToClassList(s_MauCham[i % s_MauCham.Length]);
                dong.Add(cham);
                dong.Add(TaoNhan(bp[i].ten, "chu-dong"));
                noiDungTab.Add(dong);
            }
        }
        else if (k == 1)
        {
            ThemDong("Chiều cao mô hình", SoViet(chieuCao * 100f) + " cm");
            if (g.thauKinh != null)
            {
                ThemDong("Tiêu cự f", SoViet(g.thauKinh.f_m * 1000f).Replace(",0", "") + " mm (nhãn trên giá; ghi trong mô hình)");
                ThemDong("Chiết suất kính n", g.thauKinh.n.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture).Replace('.', ',') + " (giả định thuỷ tinh crown, chưa đo)");
            }
            if (g.results != null)
            {
                foreach (var kq in g.results)
                {
                    string tieuDe = string.IsNullOrEmpty(kq.label) ? kq.symbol : $"{kq.symbol} · {kq.label}";
                    string gtri = $"{kq.value.ToString(System.Globalization.CultureInfo.InvariantCulture).Replace('.', ',')} ± {kq.uncertainty.ToString(System.Globalization.CultureInfo.InvariantCulture).Replace('.', ',')} {kq.unit}".Trim();
                    if (!string.IsNullOrEmpty(kq.note)) gtri += $"\n({kq.note})";
                    ThemDong(tieuDe, gtri);
                }
            }
            ThemDong("Kích thước", g.provenance?.scaleSource);
            ThemDong("Phiên bản gói", g.version);
            ThemDong("Trạng thái", g.status == "draft" ? "Bản nháp — số đo chưa kiểm" : g.status);
        }
        else
        {
            ThemDong("Phiên chụp", g.provenance?.session);
            ThemDong("Cách dựng", g.provenance?.method);
            ThemDong("Ngày tạo", g.provenance?.createdAt);
        }
    }

    void ThemDong(string ten, string giaTri)
    {
        if (string.IsNullOrEmpty(giaTri)) return;
        var dong = new VisualElement();
        dong.AddToClassList("dong-thong-so");
        dong.Add(TaoNhan(ten, "ten-thong-so"));
        dong.Add(TaoNhan(giaTri, "gia-tri-thong-so"));
        noiDungTab.Add(dong);
    }

    static string SoViet(float x) => x.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture).Replace('.', ',');

    static Label TaoNhan(string chu, string lop)
    {
        var l = new Label(chu);
        l.AddToClassList(lop);
        return l;
    }
}
