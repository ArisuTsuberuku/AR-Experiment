using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;
using UnityEngine.UIElements;

/// <summary>
/// Tái tạo vật lí thời gian thực + đồng bộ theo video 5 góc + lớp "Ghép AR" cho Boyle và Oersted.
/// Chạy nhất quán trên cả màn Xem 3D và màn AR.
/// </summary>
public class MoPhongThiNghiem : MonoBehaviour
{
    public Func<string> LayGocHienTai;
    public Material vatLieuVector;   // dùng shader ARLab/ChuPhang hoặc URP Unlit
    public Font phongChu;

    public bool CoMoPhong => loai == "boyle" || loai == "ostet";
    public bool DangHienBang => bang != null && !bang.ClassListContains("an");
    public bool DangGhepAR => ghepAR;
    public bool CheDoTuongTac => cheDoTuongTac;
    public event Action TrangThaiThayDoi;

    // UI references
    VisualElement bang, noiDung;
    Button nutCheDoVideo, nutCheDoTuongTac;
    Label lbChiSo1, lbChiSo2, lbChiSo3, lbTrangThaiVideo;
    VisualElement khungDoThi;
    Slider thanhTua, thanhMoVideo;

    // Scene / data references
    GoiThiNghiem goi;
    Transform hopMoHinh;
    TrinhPhatVideoLuoi videoLuoi;
    DocQuyDao quyDao;
    string loai;
    bool cheDoTuongTac, dangPhatNoiBo = true, ghepAR;
    float tNoiBo, tocDo = 1f, doMoVideo = 1f;   // màn chiếu Ghép AR mặc định đặc, che khít vật
    int luotTai;

    // Boyle nodes & state
    Transform boyleMucTrai, boyleMucPhai, boyleCotKhi, boyleKim, boyleBanhDa;
    ThongSoBoyle tsBoyle = new ThongSoBoyle();
    float hKhiCm = 21.45f, gocBanhDaDeg, apSuatTruocKPa = 101.325f;
    readonly List<(float hCm, float pKPa)> diemDoBoyle = new List<(float, float)>();
    Texture2D texDoThiBoyle;
    bool hienDoThiBoyle;

    // Oersted nodes & state
    Transform ostetKim, ostetConChay, ostetNum, ostetLedMoc;
    Vector3 ostetConChayGoc;
    ThongSoOstet tsOstet = new ThongSoOstet();
    float dongIA = 0.0424f, rBienTroOhm = 30f, dienApV = 1.5f;
    int chieuDong = 1;
    float kimAlphaDeg, kimOmegaDegS;
    TextMesh ledRedText, ledBlueText;
    Transform nhomTuTruong;
    LineRenderer lrB0, lrBDay, lrBTong;
    bool hienTuTruong = true;

    // Ghép AR virtual cameras & screen
    Transform nhomGhepAR, manChieu3D;
    Material matManChieu;
    readonly Dictionary<string, Renderer> truCamera = new Dictionary<string, Renderer>();
    Material matTruThuong, matTruChon;
    float banKinhGhep = 0.34f, caoTamMoHinh = 0.14f;
    float banKinhVat = 0.12f, dinhVat = 0.25f, dayVat;
    string cheDoVideoGhep = CheDoVideoGhep.Tren;
    string gocDangChinh;                       // góc máy quay đang chỉnh khớp trong bảng (null = theo góc đang nhìn)
    readonly Dictionary<string, ThongSoMayQuay> khop = new Dictionary<string, ThongSoMayQuay>();
    readonly List<Renderer> moHinhDaAn = new List<Renderer>();

    /// <summary>Vị trí màn chiếu so với mô hình 3D: tren (trước) | sau | an3D (xem <see cref="CheDoVideoGhep"/>).</summary>
    public string CheDoVideo => cheDoVideoGhep;

    public void Gan(VisualElement gocUI)
    {
        bang = gocUI.Q("bangThiNghiem");
        noiDung = gocUI.Q("noiDungThiNghiem");
        var nutDong = gocUI.Q<Button>("nutDongBangTN");
        if (nutDong != null) nutDong.clicked += () => BatTatBang(false);
    }

    public async void Nap(GoiThiNghiem g, Transform hop, TrinhPhatVideoLuoi vl)
    {
        Don();
        goi = g;
        hopMoHinh = hop;
        videoLuoi = vl;
        loai = NhanDienLoai(g, hop);
        if (!CoMoPhong)
        {
            TrangThaiThayDoi?.Invoke();
            return;
        }

        var b = HopBaoVat(hop);
        banKinhVat = Mathf.Max(b.size.x, b.size.z) * 0.5f;
        // Máy quay ảo phải đứng ngoài vật (cách tâm ≥ 1,8 bán kính vật), nếu không màn chiếu "cửa sổ" co về 0.
        banKinhGhep = Mathf.Max(Mathf.Clamp(Mathf.Max(b.size.x, b.size.z) * 1.15f, 0.28f, 0.55f), banKinhVat * 1.8f);
        caoTamMoHinh = Mathf.Clamp(b.center.y - hop.position.y, 0.08f, 0.25f);
        dinhVat = b.max.y - hop.position.y;
        dayVat = b.min.y - hop.position.y;
        khop.Clear();
        foreach (var k in new[] { "truoc", "trai", "phai", "sau", "tren" })
            khop[k] = KhopMayQuay.Lay(g.id, k);
        gocDangChinh = null;

        if (loai == "boyle") GanNutBoyle(g, hop);
        else GanNutOstet(g, hop);

        TaoNhomGhepAR(hop);
        cheDoTuongTac = false;
        dangPhatNoiBo = true;
        tNoiBo = 0f;
        VeBangDieuKhien();
        TrangThaiThayDoi?.Invoke();

        int luot = ++luotTai;
        string csvRel = g.DuongDanTrackChinh;
        if (!string.IsNullOrEmpty(csvRel))
        {
            try
            {
                string txt = await KhoGoi.LayTepText(g, csvRel);
                if (luot == luotTai && !string.IsNullOrEmpty(txt))
                    quyDao = DocQuyDao.TuChuoi(txt);
            }
            catch (Exception e) { Debug.LogWarning("ARLAB mophong: khong nap duoc CSV " + csvRel + ": " + e.Message); }
        }
    }

    public void Don()
    {
        HienLaiMoHinh();
        luotTai++;
        loai = null;
        goi = null;
        hopMoHinh = null;
        quyDao = null;
        ghepAR = false;
        boyleMucTrai = boyleMucPhai = boyleCotKhi = boyleKim = boyleBanhDa = null;
        ostetKim = ostetConChay = ostetNum = ostetLedMoc = null;
        ledRedText = ledBlueText = null;
        nhomTuTruong = null;
        nhomGhepAR = manChieu3D = null;
        if (matManChieu != null) { Destroy(matManChieu); matManChieu = null; }
        truCamera.Clear();
        noiDung?.Clear();
        if (bang != null) bang.AddToClassList("an");
        TrangThaiThayDoi?.Invoke();
    }

    public void BatTatBang(bool? bat = null)
    {
        if (bang == null) return;
        bool mo = (bat ?? bang.ClassListContains("an")) && CoMoPhong;
        bang.EnableInClassList("an", !mo);
        TrangThaiThayDoi?.Invoke();
    }

    public void BatTatGhepAR(bool? bat = null)
    {
        if (!CoMoPhong || nhomGhepAR == null) return;
        ghepAR = bat ?? !ghepAR;
        nhomGhepAR.gameObject.SetActive(ghepAR);
        ApDungCheDoVideo();
        if (ghepAR && videoLuoi != null && !videoLuoi.DangPhat) videoLuoi.Phat();
        VeBangDieuKhien();
        TrangThaiThayDoi?.Invoke();
    }

    public void DatCheDoTuongTac(bool tuongTac)
    {
        if (!CoMoPhong) return;
        cheDoTuongTac = tuongTac;
        if (loai == "ostet")
        {
            kimOmegaDegS = 0f;
        }
        VeBangDieuKhien();
        ApDungNgayMotKhung();
    }

    static string NhanDienLoai(GoiThiNghiem g, Transform hop)
    {
        if (g?.id == "boyle" || Tim(hop, "CumBoyle") != null) return "boyle";
        if (g?.id == "ostet" || Tim(hop, "KhungDayLaBan") != null) return "ostet";
        return null;
    }

    static Transform Tim(Transform goc, string ten)
    {
        foreach (var t in goc.GetComponentsInChildren<Transform>(true))
            if (t.name == ten) return t;
        return null;
    }

    void GanNutBoyle(GoiThiNghiem g, Transform hop)
    {
        tsBoyle = g?.thongSoBoyle ?? new ThongSoBoyle();
        boyleMucTrai = Tim(hop, "MucNuocTrai");
        boyleMucPhai = Tim(hop, "MucNuocPhai");
        boyleCotKhi = Tim(hop, "CotKhi");
        boyleKim = Tim(hop, "KimApKe");
        boyleBanhDa = Tim(hop, "BanhDa");
        hKhiCm = tsBoyle.h_khi_0_cm;
        apSuatTruocKPa = tsBoyle.p_atm_kPa;
        diemDoBoyle.Clear();
    }

    void GanNutOstet(GoiThiNghiem g, Transform hop)
    {
        tsOstet = g?.thongSoOstet ?? new ThongSoOstet();
        ostetKim = Tim(hop, "KimLaBan");
        ostetConChay = Tim(hop, "ConChay");
        ostetNum = Tim(hop, "NumChinhDong");
        ostetLedMoc = Tim(hop, "ManHinhLED");
        if (ostetConChay != null) ostetConChayGoc = ostetConChay.localPosition;

        dongIA = tsOstet.I45_A;
        rBienTroOhm = Mathf.Max(10f, tsOstet.R_mach_ohm);
        dienApV = dongIA * (rBienTroOhm + 6f);
        chieuDong = 1;
        kimAlphaDeg = 0f;
        kimOmegaDegS = 0f;

        if (ostetLedMoc != null) TaoLed3D(ostetLedMoc);
        TaoVectorTuTruong(Tim(hop, "KhungDayLaBan") ?? hop);
    }

    // ------------------------------------------------------------------ LED 3D & Vector từ trường (Oersted)
    void TaoLed3D(Transform moc)
    {
        var sh = Shader.Find("ARLab/ChuPhang") ?? Shader.Find("GUI/Text Shader");
        TextMesh TaoDong(string ten, float dy, Color32 mau, string macDinh)
        {
            var go = new GameObject(ten);
            go.transform.SetParent(moc, false);
            go.transform.localPosition = new Vector3(0f, dy, 0.002f);
            go.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
            go.transform.localScale = Vector3.one * 0.0042f;
            var tm = go.AddComponent<TextMesh>();
            tm.font = phongChu;
            tm.fontSize = 36;
            tm.characterSize = 0.25f;
            tm.anchor = TextAnchor.MiddleCenter;
            tm.alignment = TextAlignment.Center;
            tm.text = macDinh;
            tm.color = mau;
            var mr = tm.GetComponent<MeshRenderer>();
            if (phongChu != null && sh != null)
                mr.sharedMaterial = new Material(sh) { mainTexture = phongChu.material.mainTexture };
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return tm;
        }
        ledRedText = TaoDong("LED_U", 0.0055f, new Color32(0xFF, 0x45, 0x45, 0xFF), "0.0 V");
        ledBlueText = TaoDong("LED_I", -0.0045f, new Color32(0x3B, 0xA8, 0xFF, 0xFF), "0.00 A");
    }

    void TaoVectorTuTruong(Transform khung)
    {
        nhomTuTruong = new GameObject("__VectorTuTruong").transform;
        nhomTuTruong.SetParent(khung, false);
        nhomTuTruong.localPosition = new Vector3(0f, 0.145f, 0f);

        LineRenderer TaoMui(string ten, Color32 mau, float rong)
        {
            var go = new GameObject(ten);
            go.transform.SetParent(nhomTuTruong, false);
            var lr = go.AddComponent<LineRenderer>();
            lr.useWorldSpace = false;
            lr.startColor = lr.endColor = mau;
            lr.widthMultiplier = rong;
            lr.positionCount = 2;
            lr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            lr.sharedMaterial = TaoVatLieuMau(mau);
            return lr;
        }

        lrB0 = TaoMui("Vec_B0", new Color32(0x3B, 0xD1, 0x6F, 0xFF), 0.003f);
        lrBDay = TaoMui("Vec_BDay", new Color32(0x3B, 0x9C, 0xFF, 0xFF), 0.0035f);
        lrBTong = TaoMui("Vec_BTong", new Color32(0xF5, 0xA5, 0x24, 0xFF), 0.004f);

        // Vòng đường sức từ mờ minh hoạ quanh tâm cuộn dây đồng
        for (int rIdx = 0; rIdx < 2; rIdx++)
        {
            float rad = 0.032f + rIdx * 0.022f;
            var go = new GameObject($"DuongSuc_{rIdx}");
            go.transform.SetParent(nhomTuTruong, false);
            var lr = go.AddComponent<LineRenderer>();
            lr.useWorldSpace = false;
            lr.loop = true;
            lr.widthMultiplier = 0.0014f;
            lr.sharedMaterial = TaoVatLieuMau(new Color(0.3f, 0.72f, 1f, 0.45f));
            lr.startColor = lr.endColor = new Color(0.3f, 0.72f, 1f, 0.45f);
            lr.positionCount = 28;
            for (int i = 0; i < 28; i++)
            {
                float g = i * Mathf.PI * 2f / 28f;
                lr.SetPosition(i, new Vector3(Mathf.Cos(g) * rad, 0.003f, Mathf.Sin(g) * rad));
            }
        }
        nhomTuTruong.gameObject.SetActive(hienTuTruong);
    }

    Material TaoVatLieuMau(Color col)
    {
        Material m = vatLieuVector != null
            ? new Material(vatLieuVector)
            : new Material(Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("ARLab/ChuPhang"));
        m.mainTexture = null;
        m.color = col;
        if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", col);
        if (m.HasProperty("_Color")) m.SetColor("_Color", col);
        return m;
    }

    // ------------------------------------------------------------------ Nhóm "Ghép AR": 5 trụ máy quay + Màn chiếu 3D đồng bộ
    void TaoNhomGhepAR(Transform hop)
    {
        nhomGhepAR = new GameObject("__GhepAR").transform;
        nhomGhepAR.SetParent(hop, false);

        matTruThuong = TaoVatLieuMau(new Color(0.30f, 0.75f, 1f, 0.45f));
        matTruChon = TaoVatLieuMau(new Color(0.96f, 0.65f, 0.14f, 0.92f));

        var viTri = new (string key, Vector3 pos)[]
        {
            ("truoc", new Vector3(0f, caoTamMoHinh, banKinhGhep)),
            ("trai",  new Vector3(banKinhGhep, caoTamMoHinh, 0f)),
            ("sau",   new Vector3(0f, caoTamMoHinh, -banKinhGhep)),
            ("phai",  new Vector3(-banKinhGhep, caoTamMoHinh, 0f)),
            ("tren",  new Vector3(0f, caoTamMoHinh + banKinhGhep * 0.95f, 0.01f)),
        };

        foreach (var (key, p) in viTri)
        {
            var camObj = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Destroy(camObj.GetComponent<Collider>());
            camObj.name = "MayQuayAo_" + key;
            camObj.transform.SetParent(nhomGhepAR, false);
            camObj.transform.localPosition = p;
            camObj.transform.localScale = new Vector3(0.032f, 0.022f, 0.044f);
            camObj.transform.localRotation = Quaternion.LookRotation((new Vector3(0f, caoTamMoHinh, 0f) - p).normalized, Vector3.up);
            var mr = camObj.GetComponent<MeshRenderer>();
            mr.sharedMaterial = matTruThuong;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            truCamera[key] = mr;
        }

        var quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
        Destroy(quad.GetComponent<Collider>());
        quad.name = "ManChieuAR";
        manChieu3D = quad.transform;
        manChieu3D.SetParent(nhomGhepAR, false);
        manChieu3D.localScale = new Vector3(banKinhGhep * 1.45f, banKinhGhep * 0.82f, 1f);
        if (videoLuoi != null) matManChieu = videoLuoi.TaoVatLieuManChieu3D(doMoVideo);
        else matManChieu = TaoVatLieuMau(new Color(0.1f, 0.1f, 0.1f, doMoVideo));
        var qmr = quad.GetComponent<MeshRenderer>();
        qmr.sharedMaterial = matManChieu;
        qmr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

        cheDoVideoGhep = CheDoVideoGhep.HienTai;
        nhomGhepAR.gameObject.SetActive(ghepAR);
        ApDungCheDoVideo();
    }

    /// <summary>Đổi vị trí màn chiếu (nút trong bảng Ghép AR); lưu lại cho lần mở sau.</summary>
    public void DatCheDoVideo(string cheDo)
    {
        if (!CheDoVideoGhep.HopLe(cheDo)) return;
        cheDoVideoGhep = cheDo;
        CheDoVideoGhep.LuuLuaChon(cheDo);
        ApDungCheDoVideo();
        CapNhatGhepAR();   // dời màn chiếu ngay, không chờ khung hình sau
        VeBangDieuKhien();
        TrangThaiThayDoi?.Invoke();
    }

    /// <summary>Nút nhanh trên thanh công cụ: video trước 3D ⇄ video sau 3D.</summary>
    public void DoiTruocSau()
    {
        if (!ghepAR) return;
        DatCheDoVideo(CheDoVideoGhep.DoiTruocSau(cheDoVideoGhep));
    }

    void ApDungCheDoVideo()
    {
        CheDoVideoGhep.ApDung(matManChieu, cheDoVideoGhep);
        if (ghepAR && cheDoVideoGhep == CheDoVideoGhep.An3D) AnMoHinh();
        else HienLaiMoHinh();
    }

    // Ẩn mọi renderer của mô hình (trừ nhóm Ghép AR); chỉ bật lại đúng những cái đã ẩn.
    void AnMoHinh()
    {
        if (hopMoHinh == null || moHinhDaAn.Count > 0) return;
        foreach (var r in hopMoHinh.GetComponentsInChildren<Renderer>())
        {
            if (!r.enabled || (nhomGhepAR != null && r.transform.IsChildOf(nhomGhepAR))) continue;
            r.enabled = false;
            moHinhDaAn.Add(r);
        }
    }

    void HienLaiMoHinh()
    {
        foreach (var r in moHinhDaAn)
            if (r != null) r.enabled = true;
        moHinhDaAn.Clear();
    }

    // ------------------------------------------------------------------ Cập nhật vật lí mỗi khung hình
    void Update()
    {
        if (!CoMoPhong || hopMoHinh == null) return;

        if (!cheDoTuongTac)
        {
            if (videoLuoi != null && videoLuoi.SanSang)
                tNoiBo = videoLuoi.ThoiGian;
            else if (dangPhatNoiBo)
            {
                float dur = quyDao != null && quyDao.ThoiLuong > 0.1f ? quyDao.ThoiLuong : Mathf.Max(5f, goi?.ThoiLuongVideo ?? 25f);
                tNoiBo = (tNoiBo + Time.deltaTime * tocDo) % dur;
            }
            CapNhatUITheoVideo();
        }

        ApDungNgayMotKhung();
        CapNhatGhepAR();
    }

    void ApDungNgayMotKhung()
    {
        if (loai == "boyle") CapNhatBoyle();
        else if (loai == "ostet") CapNhatOstet();
    }

    void CapNhatBoyle()
    {
        float pAbs = tsBoyle.p_atm_kPa;
        if (!cheDoTuongTac && quyDao != null && quyDao.SoMau > 0)
        {
            hKhiCm = quyDao.NoiSuy("h_khi_cm", tNoiBo, tsBoyle.h_khi_0_cm);
            pAbs = quyDao.NoiSuy("p_abs_kPa", tNoiBo, tsBoyle.p_atm_kPa);
            float dp = pAbs - apSuatTruocKPa;
            if (dp > 0.05f) gocBanhDaDeg = (gocBanhDaDeg + dp * 28f) % 360f;
            apSuatTruocKPa = pAbs;
        }
        else
        {
            pAbs = VatLyThiNghiem.TinhApSuatBoyle(hKhiCm, tsBoyle.pV_const_kPa_cm, tsBoyle.h_chet_cm);
        }

        var (hTraiM, hPhaiM, hKhiM) = VatLyThiNghiem.TinhMucNuocBoyle(
            hKhiCm, tsBoyle.h_khi_0_cm, tsBoyle.h_trai_0_m, tsBoyle.h_phai_0_m, tsBoyle.h_ong_m);

        if (boyleMucTrai != null) boyleMucTrai.localScale = new Vector3(1f, hTraiM, 1f);
        if (boyleMucPhai != null) boyleMucPhai.localScale = new Vector3(1f, hPhaiM, 1f);
        if (boyleCotKhi != null) boyleCotKhi.localScale = new Vector3(1f, hKhiM, 1f);
        if (boyleKim != null)
        {
            float zDeg = VatLyThiNghiem.GocKimApKeUnityDeg(pAbs, tsBoyle.goc_kim_0_unity_deg, tsBoyle.deg_per_100kpa);
            boyleKim.localRotation = Quaternion.Euler(0f, 0f, zDeg);
        }
        if (boyleBanhDa != null)
            boyleBanhDa.localRotation = Quaternion.Euler(0f, 0f, gocBanhDaDeg);

        if (lbChiSo1 != null) lbChiSo1.text = $"h khí: {So(hKhiCm, "0.00")} cm";
        if (lbChiSo2 != null) lbChiSo2.text = $"p tuyệt đối: {So(pAbs, "0.0")} kPa ({So(pAbs / 100f, "0.00")}×10⁵ Pa)";
        if (lbChiSo3 != null) lbChiSo3.text = $"p·(h+h₀): {So(pAbs * (hKhiCm + tsBoyle.h_chet_cm), "0")} kPa·cm";
        if (hienDoThiBoyle && texDoThiBoyle != null)
            VatLyThiNghiem.VeDoThiBoyle(texDoThiBoyle, diemDoBoyle, tsBoyle.pV_const_kPa_cm, tsBoyle.h_chet_cm, hKhiCm, pAbs);
    }

    void CapNhatOstet()
    {
        if (!cheDoTuongTac && quyDao != null && quyDao.SoMau > 0)
        {
            dongIA = quyDao.NoiSuy("I_A", tNoiBo, 0f);
            dienApV = quyDao.NoiSuy("U_V", tNoiBo, 0f);
            kimAlphaDeg = quyDao.NoiSuy("alpha_deg", tNoiBo, 0f);
        }
        else
        {
            float mucTieu = VatLyThiNghiem.TinhGocCanBangOstet(dongIA, tsOstet.k_tan_per_A);
            (kimAlphaDeg, kimOmegaDegS) = VatLyThiNghiem.BuocKimDaoDongTatDan(kimAlphaDeg, kimOmegaDegS, mucTieu, Time.deltaTime);
        }

        if (ostetKim != null) ostetKim.localRotation = Quaternion.Euler(0f, -kimAlphaDeg, 0f);
        if (ostetConChay != null)
        {
            float frac = Mathf.Clamp01((rBienTroOhm - 10f) / 110f);
            ostetConChay.localPosition = ostetConChayGoc + new Vector3(Mathf.Lerp(0.04f, -0.04f, frac), 0f, 0f);
        }
        if (ostetNum != null) ostetNum.localRotation = Quaternion.Euler(0f, 0f, -dienApV * 24f);

        if (ledRedText != null) ledRedText.text = dienApV.ToString("0.0", CultureInfo.InvariantCulture) + " V";
        if (ledBlueText != null) ledBlueText.text = Mathf.Abs(dongIA).ToString("0.00", CultureInfo.InvariantCulture) + " A";

        if (nhomTuTruong != null)
        {
            nhomTuTruong.gameObject.SetActive(hienTuTruong);
            if (hienTuTruong && lrB0 != null && lrBDay != null && lrBTong != null)
            {
                float l0 = 0.045f;
                float ratio = dongIA * tsOstet.k_tan_per_A;
                Vector3 v0 = new Vector3(l0, 0f, 0f);
                Vector3 vd = new Vector3(0f, 0f, Mathf.Clamp(ratio, -2.5f, 2.5f) * l0);
                lrB0.SetPosition(0, Vector3.zero); lrB0.SetPosition(1, v0);
                lrBDay.SetPosition(0, Vector3.zero); lrBDay.SetPosition(1, vd);
                lrBTong.SetPosition(0, Vector3.zero); lrBTong.SetPosition(1, v0 + vd);
            }
        }

        float tanA = Mathf.Tan(kimAlphaDeg * Mathf.Deg2Rad);
        float bDay = VatLyThiNghiem.TinhBDayMicroTesla(dongIA, tsOstet.N_vong, tsOstet.R_vong_m);
        if (lbChiSo1 != null) lbChiSo1.text = $"U = {So(dienApV, "0.0")} V · I = {So(dongIA, "0.000")} A";
        if (lbChiSo2 != null) lbChiSo2.text = $"Góc lệch α = {So(kimAlphaDeg, "0.0")}° · tan α = {So(tanA, "0.00")}";
        if (lbChiSo3 != null) lbChiSo3.text = $"B_dây = {So(bDay, "0.0")} µT · B₀ ≈ {So(tsOstet.B0_uT, "0.0")} µT";
    }

    void CapNhatGhepAR()
    {
        if (!ghepAR || nhomGhepAR == null) return;
        string goc = LayGocHienTai?.Invoke() ?? videoLuoi?.GocHienTai ?? "truoc";
        foreach (var kv in truCamera)
            kv.Value.sharedMaterial = kv.Key == goc ? matTruChon : matTruThuong;

        // 5 trụ máy quay theo thông số chỉnh khớp
        foreach (var kv in truCamera)
        {
            var (p, h, len) = TuTheMayQuay(kv.Key);
            kv.Value.transform.localPosition = p;
            kv.Value.transform.localRotation = Quaternion.LookRotation(h, len);
        }

        if (manChieu3D != null)
        {
            // Màn chiếu = "cửa sổ" của máy quay trên trục ngắm, phủ đúng góc nhìn ống kính: ngay trước vật
            // (video trước 3D) hoặc ngay sau vật (video sau 3D, mô hình lồng vào hình thật).
            // Đứng đúng chỗ máy quay thì hình trong video chồng khít lên mô hình 3D.
            var (cam, huong, len) = TuTheMayQuay(goc);
            float kc = CheDoVideoGhep.ManChieuSauVat(cheDoVideoGhep)
                ? KhopMayQuay.KhoangCachSauVat(goc, cam, caoTamMoHinh, banKinhVat, dayVat)
                : KhopMayQuay.KhoangCachToiVat(goc, cam, caoTamMoHinh, banKinhVat, dinhVat);
            var (viTri, xoay, kt) = KhopMayQuay.ManChieu(cam, huong, len, kc, khop.TryGetValue(goc, out var t) ? t.fov : KhopMayQuay.FovMacDinh);
            manChieu3D.localPosition = viTri;
            manChieu3D.localRotation = xoay;
            manChieu3D.localScale = new Vector3(kt.x, kt.y, 1f);
            if (matManChieu != null)
            {
                CheDoVideoGhep.ApDung(matManChieu, cheDoVideoGhep);
                matManChieu.SetVector("_TileRect", OVideo5Goc.RectUV(goc));
                matManChieu.SetFloat("_Alpha", doMoVideo);
            }
        }
    }

    (Vector3, Vector3, Vector3) TuTheMayQuay(string goc) =>
        KhopMayQuay.TuThe(goc, khop.TryGetValue(goc, out var t) ? t : null, banKinhGhep, caoTamMoHinh);

    void CapNhatUITheoVideo()
    {
        float dur = quyDao != null && quyDao.ThoiLuong > 0.1f ? quyDao.ThoiLuong : Mathf.Max(1f, goi?.ThoiLuongVideo ?? 25f);
        if (thanhTua != null) thanhTua.SetValueWithoutNotify(Mathf.Clamp(tNoiBo, 0f, dur));
        if (lbTrangThaiVideo != null)
            lbTrangThaiVideo.text = $"t = {So(tNoiBo, "0.0")} / {So(dur, "0.0")} s";
    }

    // ------------------------------------------------------------------ Giao diện điều khiển động trong bangThiNghiem
    void VeBangDieuKhien()
    {
        if (noiDung == null) return;
        noiDung.Clear();
        if (!CoMoPhong) return;

        // Hàng chuyển chế độ: Theo video | Tương tác
        var hangCheDo = new VisualElement();
        hangCheDo.AddToClassList("tn-hang");
        nutCheDoVideo = new Button(() => DatCheDoTuongTac(false)) { text = "Theo video" };
        nutCheDoTuongTac = new Button(() => DatCheDoTuongTac(true)) { text = "Tương tác AR" };
        nutCheDoVideo.AddToClassList("nut-phu");
        nutCheDoTuongTac.AddToClassList("nut-phu");
        nutCheDoVideo.style.flexGrow = 1;
        nutCheDoTuongTac.style.flexGrow = 1;
        nutCheDoVideo.style.marginRight = 6;
        if (!cheDoTuongTac) nutCheDoVideo.AddToClassList("nut-cong-cu--bat");
        else nutCheDoTuongTac.AddToClassList("nut-cong-cu--bat");
        hangCheDo.Add(nutCheDoVideo);
        hangCheDo.Add(nutCheDoTuongTac);
        noiDung.Add(hangCheDo);

        // Khối đọc số thực nghiệm / tương tác
        var theSo = new VisualElement();
        theSo.AddToClassList("tn-chi-so");
        lbChiSo1 = TaoNhan("", "tn-dong-so");
        lbChiSo2 = TaoNhan("", "tn-dong-so");
        lbChiSo3 = TaoNhan("", "tn-dong-so-phu");
        theSo.Add(lbChiSo1); theSo.Add(lbChiSo2); theSo.Add(lbChiSo3);
        noiDung.Add(theSo);

        if (!cheDoTuongTac) VeDieuKhienVideo();
        else if (loai == "boyle") VeDieuKhienBoyle();
        else if (loai == "ostet") VeDieuKhienOstet();

        if (ghepAR)
        {
            var nh = new VisualElement();
            nh.AddToClassList("tn-nhom");
            nh.Add(TaoNhan($"Độ mờ màn chiếu Ghép AR ({Mathf.RoundToInt(doMoVideo * 100f)}%)", "tn-nhan-nho"));
            thanhMoVideo = new Slider(0.1f, 1f) { value = doMoVideo };
            thanhMoVideo.RegisterValueChangedCallback(e => doMoVideo = e.newValue);
            nh.Add(thanhMoVideo);

            // Vị trí màn chiếu: trước mô hình (mặc định) / sau mô hình / ẩn mô hình
            nh.Add(TaoNhan("Vị trí màn chiếu video", "tn-nhan-nho"));
            var hangVideo = new VisualElement();
            hangVideo.AddToClassList("tn-hang");
            var dsCheDo = CheDoVideoGhep.TatCa;
            for (int i = 0; i < dsCheDo.Length; i++)
            {
                string cd = dsCheDo[i];
                var nut = new Button(() => DatCheDoVideo(cd)) { text = CheDoVideoGhep.Nhan(cd) };
                nut.name = "nutVideoGhep_" + cd;
                nut.AddToClassList("nut-phu");
                nut.style.flexGrow = 1;
                if (i < dsCheDo.Length - 1) nut.style.marginRight = 6;
                if (cd == cheDoVideoGhep) nut.AddToClassList("nut-cong-cu--bat");
                hangVideo.Add(nut);
            }
            nh.Add(hangVideo);
            var moTa = TaoNhan(CheDoVideoGhep.MoTa(cheDoVideoGhep), "tn-nhan-nho");
            moTa.style.whiteSpace = WhiteSpace.Normal;
            nh.Add(moTa);
            noiDung.Add(nh);
            VeChinhKhop();
        }

        // Bảng có max-height: không cho khối nào co lại (co thì các dòng đè lên nhau), phần thừa cuộn trong ScrollView.
        KhongCo(noiDung);
        ApDungNgayMotKhung();
    }

    // Hộp bao của riêng dụng cụ: bỏ mặt nhận bóng "BongDo" (rộng gấp mấy lần vật) và nhóm Ghép AR.
    static Bounds HopBaoVat(Transform hop)
    {
        Bounds? b = null;
        foreach (var r in hop.GetComponentsInChildren<Renderer>())
        {
            if (r.name == "BongDo" || r.name == "ManChieuAR" || r.name.StartsWith("MayQuayAo_")) continue;
            if (b == null) b = r.bounds; else { var x = b.Value; x.Encapsulate(r.bounds); b = x; }
        }
        return b ?? new Bounds(hop.position, Vector3.zero);
    }

    static void KhongCo(VisualElement e)
    {
        foreach (var c in e.Children())
        {
            c.style.flexShrink = 0;
            if (!(c is Slider || c is Button || c.ClassListContains("tn-hang"))) KhongCo(c);
        }
    }

    // Chỉnh khớp máy quay ảo cho từng góc: kéo đến khi vật trong video trùng mô hình 3D. Lưu trong máy theo gói.
    void VeChinhKhop()
    {
        string goc = gocDangChinh ?? LayGocHienTai?.Invoke() ?? videoLuoi?.GocHienTai ?? "truoc";
        if (!khop.TryGetValue(goc, out var t)) khop[goc] = t = new ThongSoMayQuay { goc = goc };

        var nh = new VisualElement();
        nh.AddToClassList("tn-nhom");
        nh.Add(TaoNhan("Chỉnh khớp video với mô hình — đứng đúng góc rồi kéo", "tn-nhan-nho"));

        var hangGoc = new VisualElement();
        hangGoc.AddToClassList("tn-hang");
        foreach (var k in new[] { "truoc", "trai", "phai", "sau", "tren" })
        {
            string kk = k;
            var nut = new Button(() => { gocDangChinh = kk; VeBangDieuKhien(); }) { text = GocNhin.Ten(kk) };
            nut.AddToClassList("nut-phu");
            nut.style.flexGrow = 1;
            nut.style.marginRight = 4;
            if (kk == goc) nut.AddToClassList("nut-cong-cu--bat");
            hangGoc.Add(nut);
        }
        nh.Add(hangGoc);

        void ThanhTruot(string ten, float min, float max, Func<float> lay, Action<float> dat, string dinhDang, string donVi)
        {
            var nhan = TaoNhan($"{ten}: {So(lay(), dinhDang)}{donVi}", "tn-nhan-nho");
            var tt = new Slider(min, max) { value = lay() };
            tt.RegisterValueChangedCallback(e =>
            {
                dat(e.newValue);
                nhan.text = $"{ten}: {So(e.newValue, dinhDang)}{donVi}";
                KhopMayQuay.Luu(goi?.id, t);
            });
            nh.Add(nhan);
            nh.Add(tt);
        }
        ThanhTruot("Xa / gần", 0.4f, 3f, () => t.xa, v => t.xa = v, "0.00", "×");
        ThanhTruot("Cao / thấp", -0.3f, 0.4f, () => t.cao * 100f, v => t.cao = v / 100f, "0", " cm");
        ThanhTruot("Xoay quanh vật", -45f, 45f, () => t.lechDo, v => t.lechDo = v, "0", "°");
        ThanhTruot("Góc ống kính", 35f, 100f, () => t.fov, v => t.fov = v, "0", "°");

        var hangNut = new VisualElement();
        hangNut.AddToClassList("tn-hang");
        var nutDatLai = new Button(() =>
        {
            KhopMayQuay.DatLai(goi?.id, goc);
            khop[goc] = new ThongSoMayQuay { goc = goc };
            VeBangDieuKhien();
        }) { text = "Đặt lại góc này" };
        var nutChep = new Button(() =>
        {
            GUIUtility.systemCopyBuffer = KhopMayQuay.XuatJson(goi?.id);
            Debug.Log("ARLAB khop may quay " + goi?.id + ": " + KhopMayQuay.XuatJson(goi?.id));
        }) { text = "Chép thông số" };
        foreach (var b in new[] { nutDatLai, nutChep })
        {
            b.AddToClassList("nut-phu");
            b.style.flexGrow = 1;
            hangNut.Add(b);
        }
        nutDatLai.style.marginRight = 6;
        nh.Add(hangNut);
        noiDung.Add(nh);
    }

    void VeDieuKhienVideo()
    {
        float dur = quyDao != null && quyDao.ThoiLuong > 0.1f ? quyDao.ThoiLuong : Mathf.Max(5f, goi?.ThoiLuongVideo ?? 25f);
        lbTrangThaiVideo = TaoNhan($"t = 0,0 / {So(dur, "0.0")} s", "tn-nhan-nho");
        noiDung.Add(lbTrangThaiVideo);

        thanhTua = new Slider(0f, dur) { value = tNoiBo };
        thanhTua.RegisterValueChangedCallback(e =>
        {
            tNoiBo = e.newValue;
            videoLuoi?.Tua(tNoiBo);
            ApDungNgayMotKhung();
        });
        noiDung.Add(thanhTua);

        var hang = new VisualElement();
        hang.AddToClassList("tn-hang");
        Button nutPhat = null;
        nutPhat = new Button(() =>
        {
            if (videoLuoi != null && videoLuoi.SanSang)
            {
                if (videoLuoi.DangPhat) videoLuoi.TamDung();
                else videoLuoi.Phat();
                nutPhat.text = videoLuoi.DangPhat ? "Tạm dừng" : "Phát đồng bộ";
            }
            else
            {
                dangPhatNoiBo = !dangPhatNoiBo;
                nutPhat.text = dangPhatNoiBo ? "Tạm dừng" : "Phát đồng bộ";
            }
        }) { text = (videoLuoi != null ? videoLuoi.DangPhat : dangPhatNoiBo) ? "Tạm dừng" : "Phát đồng bộ" };
        nutPhat.AddToClassList("nut-phu");
        nutPhat.style.flexGrow = 1;
        nutPhat.style.marginRight = 6;

        Button nutTocDo = null;
        nutTocDo = new Button(() =>
        {
            tocDo = tocDo > 0.75f ? 0.5f : 1f;
            videoLuoi?.DatTocDo(tocDo);
            nutTocDo.text = $"{tocDo:0.#}×";
        }) { text = $"{tocDo:0.#}×" };
        nutTocDo.AddToClassList("nut-phu");
        hang.Add(nutPhat); hang.Add(nutTocDo);
        noiDung.Add(hang);
    }

    void VeDieuKhienBoyle()
    {
        noiDung.Add(TaoNhan("Chiều cao cột khí h (cm)", "tn-nhan-nho"));
        var thanhH = new Slider(10f, 24f) { value = hKhiCm };
        thanhH.RegisterValueChangedCallback(e =>
        {
            float dh = hKhiCm - e.newValue;
            hKhiCm = e.newValue;
            if (dh > 0f) gocBanhDaDeg = (gocBanhDaDeg + dh * 120f) % 360f;
            ApDungNgayMotKhung();
        });
        noiDung.Add(thanhH);

        var hang1 = new VisualElement();
        hang1.AddToClassList("tn-hang");
        var nutBom = new Button(() =>
        {
            thanhH.value = Mathf.Max(10f, hKhiCm - 1.6f);
            gocBanhDaDeg = (gocBanhDaDeg + 180f) % 360f;
        }) { text = "Quay bơm (+nén)" };
        nutBom.AddToClassList("nut-phu"); nutBom.style.flexGrow = 1; nutBom.style.marginRight = 6;
        var nutXa = new Button(() => thanhH.value = tsBoyle.h_khi_0_cm) { text = "Xả van" };
        nutXa.AddToClassList("nut-phu"); nutXa.style.flexGrow = 1;
        hang1.Add(nutBom); hang1.Add(nutXa);
        noiDung.Add(hang1);

        var hang2 = new VisualElement();
        hang2.AddToClassList("tn-hang");
        var nutGhi = new Button(() =>
        {
            if (diemDoBoyle.Count >= 8) diemDoBoyle.RemoveAt(0);
            float p = VatLyThiNghiem.TinhApSuatBoyle(hKhiCm, tsBoyle.pV_const_kPa_cm, tsBoyle.h_chet_cm);
            diemDoBoyle.Add((hKhiCm, p));
            hienDoThiBoyle = true;
            if (khungDoThi != null) khungDoThi.EnableInClassList("an", false);
            ApDungNgayMotKhung();
        }) { text = "Ghi điểm đo" };
        nutGhi.AddToClassList("nut-phu"); nutGhi.style.marginRight = 4;

        var nutXoa = new Button(() => { diemDoBoyle.Clear(); ApDungNgayMotKhung(); }) { text = "Xoá" };
        nutXoa.AddToClassList("nut-phu"); nutXoa.style.marginRight = 4;

        var nutDoThi = new Button(() =>
        {
            hienDoThiBoyle = !hienDoThiBoyle;
            khungDoThi?.EnableInClassList("an", !hienDoThiBoyle);
            ApDungNgayMotKhung();
        }) { text = "Đồ thị p(V)" };
        nutDoThi.AddToClassList("nut-phu"); nutDoThi.style.flexGrow = 1;
        hang2.Add(nutGhi); hang2.Add(nutXoa); hang2.Add(nutDoThi);
        noiDung.Add(hang2);

        if (texDoThiBoyle == null) texDoThiBoyle = new Texture2D(280, 150, TextureFormat.RGBA32, false);
        khungDoThi = new VisualElement();
        khungDoThi.AddToClassList("tn-do-thi");
        if (!hienDoThiBoyle) khungDoThi.AddToClassList("an");
        khungDoThi.style.backgroundImage = new StyleBackground(texDoThiBoyle);
        noiDung.Add(khungDoThi);
    }

    void VeDieuKhienOstet()
    {
        noiDung.Add(TaoNhan("Cường độ dòng điện I (A)", "tn-nhan-nho"));
        var thanhI = new Slider(0f, 0.20f) { value = Mathf.Abs(dongIA) };
        noiDung.Add(thanhI);

        noiDung.Add(TaoNhan("Biến trở R (Ω)", "tn-nhan-nho"));
        var thanhR = new Slider(10f, 120f) { value = rBienTroOhm };
        noiDung.Add(thanhR);

        thanhI.RegisterValueChangedCallback(e =>
        {
            dongIA = chieuDong * e.newValue;
            dienApV = Mathf.Abs(dongIA) * (rBienTroOhm + 6f);
        });
        thanhR.RegisterValueChangedCallback(e =>
        {
            rBienTroOhm = e.newValue;
            dongIA = VatLyThiNghiem.TinhDongDienMach(Mathf.Max(1.2f, dienApV), rBienTroOhm, 6f, chieuDong);
            thanhI.SetValueWithoutNotify(Mathf.Clamp(Mathf.Abs(dongIA), 0f, 0.20f));
        });

        var hang = new VisualElement();
        hang.AddToClassList("tn-hang");
        var nut45 = new Button(() =>
        {
            thanhI.value = tsOstet.I45_A;
        }) { text = "Chỉnh 45°" };
        nut45.AddToClassList("nut-phu"); nut45.style.marginRight = 4;

        var nutDao = new Button(() =>
        {
            chieuDong = -chieuDong;
            dongIA = chieuDong * Mathf.Abs(dongIA);
        }) { text = "Đảo chiều I" };
        nutDao.AddToClassList("nut-phu"); nutDao.style.marginRight = 4;

        Button nutTu = null;
        nutTu = new Button(() =>
        {
            hienTuTruong = !hienTuTruong;
            nutTu.EnableInClassList("nut-cong-cu--bat", hienTuTruong);
        }) { text = "Từ trường 3D" };
        nutTu.AddToClassList("nut-phu"); nutTu.style.flexGrow = 1;
        if (hienTuTruong) nutTu.AddToClassList("nut-cong-cu--bat");
        hang.Add(nut45); hang.Add(nutDao); hang.Add(nutTu);
        noiDung.Add(hang);
    }

    static Label TaoNhan(string text, string cls)
    {
        var l = new Label(text);
        l.AddToClassList(cls);
        return l;
    }

    static string So(float v, string fmt) => v.ToString(fmt, CultureInfo.InvariantCulture).Replace('.', ',');

    void OnDestroy()
    {
        if (texDoThiBoyle != null) Destroy(texDoThiBoyle);
        if (matManChieu != null) Destroy(matManChieu);
    }
}
