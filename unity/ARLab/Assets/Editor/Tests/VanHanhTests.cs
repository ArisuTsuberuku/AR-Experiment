using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

public class VanHanhTests
{
    static BanApp.ThongTin App(int ma, int toiThieu, string url = "https://example.invalid/a.apk") =>
        new BanApp.ThongTin { phienBan = "0.4.1", maPhienBan = ma, toiThieu = toiThieu, url = url };

    [Test]
    public void BaoBanMoi()
    {
        Assert.IsNull(BanApp.CanBao(null, 4));
        Assert.IsNull(BanApp.CanBao(App(4, 3), 4), "cùng mã: không báo");
        Assert.IsNull(BanApp.CanBao(App(3, 3), 4), "máy chủ cũ hơn: không báo");
        Assert.IsNull(BanApp.CanBao(App(5, 3, url: ""), 4), "không có link: không báo");
        var nhe = BanApp.CanBao(App(5, 3), 4);
        Assert.IsFalse(nhe.Value.manh);
        StringAssert.Contains("Có bản 0.4.1", nhe.Value.chu);
        Assert.IsTrue(BanApp.CanBao(App(5, 5), 4).Value.manh, "dưới mức tối thiểu: nhắc mạnh");
    }

    [Test]
    public void NhatKyXoayVong()
    {
        string thu = Path.Combine(Path.GetTempPath(), "arlab-nhatky-test");
        if (Directory.Exists(thu)) Directory.Delete(thu, true);
        NhatKy.BatDau(thu);
        try
        {
            string dong = new string('x', 1000);
            for (int i = 0; i < 1200; i++) NhatKy.Ghi($"dòng {i} {dong}");   // ~1,2 MB
            Assert.IsTrue(File.Exists(NhatKy.TepCu), "vượt 1 MB phải đổi sang arlab.1.log");
            Assert.LessOrEqual(new FileInfo(NhatKy.TepHienTai).Length, NhatKy.ToiDa);
            Assert.LessOrEqual(new FileInfo(NhatKy.TepCu).Length, NhatKy.ToiDa + 2048);
            var cuoi = NhatKy.DongCuoi(3);
            Assert.AreEqual(3, cuoi.Count);
            StringAssert.Contains("dòng 1199 ", cuoi.Last());
            string bc = NhatKy.BaoCao("{\"goc\":\"sau\"}");
            StringAssert.Contains("500 dòng log cuối", bc);
            StringAssert.Contains("{\"goc\":\"sau\"}", bc);
            StringAssert.Contains(Application.version, bc);
            string tep = NhatKy.Gui("").Substring("Đã tạo ".Length);
            CollectionAssert.AreEqual(new byte[] { 0xEF, 0xBB, 0xBF }, File.ReadAllBytes(tep).Take(3).ToArray(), "tệp gửi đi phải có BOM UTF-8");
        }
        finally
        {
            NhatKy.Dung();
            Directory.Delete(thu, true);
        }
    }

    [Test]
    public void CheDoVideoGhepAR()
    {
        Assert.AreEqual("tren", CheDoVideoGhep.Chon("", ""), "mặc định: video đè lên 3D");
        Assert.AreEqual("an3D", CheDoVideoGhep.Chon("", "an3D"), "máy chủ đổi mặc định");
        Assert.AreEqual("sau", CheDoVideoGhep.Chon("sau", "an3D"), "lựa chọn người dùng thắng máy chủ");
        Assert.AreEqual("tren", CheDoVideoGhep.Chon("lung tung", "sai"), "giá trị sai bỏ qua");

        // Vị trí màn chiếu: chỉ "sau" lùi màn chiếu ra sau mô hình; nút nhanh đổi trước ⇄ sau
        Assert.IsFalse(CheDoVideoGhep.ManChieuSauVat("tren"));
        Assert.IsTrue(CheDoVideoGhep.ManChieuSauVat("sau"));
        Assert.IsFalse(CheDoVideoGhep.ManChieuSauVat("an3D"));
        Assert.AreEqual("sau", CheDoVideoGhep.DoiTruocSau("tren"));
        Assert.AreEqual("tren", CheDoVideoGhep.DoiTruocSau("sau"));
        Assert.AreEqual("tren", CheDoVideoGhep.DoiTruocSau("an3D"), "đang ẩn 3D thì nút nhanh về video trước");
        CollectionAssert.AreEqual(new[] { "tren", "sau", "an3D" }, CheDoVideoGhep.TatCa, "thứ tự nút: Trước | Sau | Ẩn 3D");
        Assert.AreEqual("Video trước 3D", CheDoVideoGhep.Nhan("tren"));
        Assert.AreEqual("Video sau 3D", CheDoVideoGhep.Nhan("sau"));
        Assert.AreEqual("Video: sau 3D", CheDoVideoGhep.NhanNutNhanh("sau"));

        var sh = Shader.Find("ARLab/CatO5Goc");
        Assert.IsNotNull(sh, "thiếu shader ARLab/CatO5Goc");
        var m = new Material(sh);
        try
        {
            CheDoVideoGhep.ApDung(m, "tren");
            Assert.AreEqual((float)UnityEngine.Rendering.CompareFunction.Always, m.GetFloat("_ZTest"));
            Assert.AreEqual(CheDoVideoGhep.HangDoiTren, m.renderQueue);
            CheDoVideoGhep.ApDung(m, "sau");
            Assert.AreEqual((float)UnityEngine.Rendering.CompareFunction.LessEqual, m.GetFloat("_ZTest"));
            Assert.AreEqual(CheDoVideoGhep.HangDoiThuong, m.renderQueue);
        }
        finally { Object.DestroyImmediate(m); }

        var t = JsonUtility.FromJson<BanApp.ThongTin>("{\"maPhienBan\":7,\"videoGhepAR\":\"an3D\"}");
        Assert.AreEqual("an3D", t.videoGhepAR, "app.json đọc được cài đặt từ xa");
    }

    [Test]
    public void CapNhatTrongApp()
    {
        Assert.AreEqual("ARLab-0.5.1.apk", CapNhatApp.TenTep("0.5.1"));
        Assert.AreEqual("ARLab-0.5_1.apk", CapNhatApp.TenTep("0.5/1"), "không để ký tự đường dẫn lọt vào tên tệp");
        Assert.AreEqual("ARLab-moi.apk", CapNhatApp.TenTep(null));
        Assert.AreEqual("Đang tải 1,0 / 4,0 MB (25%)", CapNhatApp.ChuTienDo(1048576, 4 * 1048576));
        StringAssert.StartsWith("Đang tải 2,0 MB", CapNhatApp.ChuTienDo(2 * 1048576, -1));
    }

    [Test]
    public void KhopMayQuayManChieu()
    {
        // Máy "Trước" mặc định nằm ở +Z, ngắm vào tâm mô hình
        var (cam, huong, len) = KhopMayQuay.TuThe("truoc", null, 0.4f, 0.1f);
        Assert.AreEqual(0.4f, cam.z, 1e-4f);
        Assert.AreEqual(0.1f, cam.y, 1e-4f);
        Assert.AreEqual(-1f, huong.z, 1e-4f);

        // Màn chiếu nằm trên trục ngắm, rộng đúng 2·k·tan(fov/2), tỉ lệ 16:9
        var (vt, xoay, kt) = KhopMayQuay.ManChieu(cam, huong, len, 0.2f, 90f);
        Assert.AreEqual(0.2f, vt.z, 1e-4f);
        Assert.AreEqual(0.4f, kt.x, 1e-4f);
        Assert.AreEqual(0.4f * 9f / 16f, kt.y, 1e-4f);
        Assert.Greater(Vector3.Dot(xoay * Vector3.forward, huong), 0.999f, "trục +Z của màn chiếu theo hướng ngắm");

        // Màn chiếu ở trước mặt gần của vật
        float kc = KhopMayQuay.KhoangCachToiVat("truoc", cam, 0.1f, 0.12f, 0.25f);
        Assert.AreEqual(0.4f - 0.12f - 0.005f, kc, 1e-4f);

        // Góc Trên: nhìn thẳng xuống, màn chiếu ngay trên đỉnh vật
        var (camT, huongT, lenT) = KhopMayQuay.TuThe("tren", null, 0.4f, 0.1f);
        Assert.AreEqual(-1f, huongT.y, 1e-4f);
        Assert.AreEqual(-1f, lenT.z, 1e-4f, "mép trên khung Trên hướng ra sau (−Z), mép dưới về phía máy Trước");
        var (_, xoayT, _) = KhopMayQuay.ManChieu(camT, huongT, lenT, 0.1f, 64f);
        Assert.Less((xoayT * Vector3.right).x, -0.999f, "chiều phải của khung Trên = −X Unity (phía giá ống, như khung Trước)");
        Assert.AreEqual(camT.y - 0.25f - 0.005f, KhopMayQuay.KhoangCachToiVat("tren", camT, 0.1f, 0.12f, 0.25f), 1e-4f);

        // Video sau 3D: màn chiếu lùi ra ngay sau mặt xa của vật (Trên: ngay dưới đáy vật)
        float kcSau = KhopMayQuay.KhoangCachSauVat("truoc", cam, 0.1f, 0.12f, 0f);
        Assert.AreEqual(0.4f + 0.12f + 0.005f, kcSau, 1e-4f);
        Assert.Greater(kcSau, kc, "màn chiếu sau xa máy quay hơn màn chiếu trước");
        Assert.AreEqual(camT.y - 0f + 0.005f, KhopMayQuay.KhoangCachSauVat("tren", camT, 0.1f, 0.12f, 0f), 1e-4f);
        // Đứng ở máy quay, màn chiếu trước và sau phủ cùng một khung nhìn (rộng / khoảng cách như nhau)
        var (_, _, ktTruoc) = KhopMayQuay.ManChieu(cam, huong, len, kc, 64f);
        var (vtSau, _, ktSau) = KhopMayQuay.ManChieu(cam, huong, len, kcSau, 64f);
        Assert.AreEqual(ktTruoc.x / kc, ktSau.x / kcSau, 1e-4f);
        Assert.Less(vtSau.z, 0f, "màn chiếu sau nằm ở phía bên kia tâm vật (−Z)");

        // Chỉnh khớp: xoay 90° quanh vật đưa máy Trước sang phía +X
        var t = new ThongSoMayQuay { goc = "truoc", lechDo = 90f, cao = 0.05f, xa = 1.5f };
        var (cam2, _, _) = KhopMayQuay.TuThe("truoc", t, 0.4f, 0.1f);
        Assert.AreEqual(0.6f, cam2.x, 1e-3f);
        Assert.AreEqual(0.15f, cam2.y, 1e-4f);

        // Lưu / đọc / đặt lại theo gói
        KhopMayQuay.Luu("__test", t);
        Assert.AreEqual(90f, KhopMayQuay.Lay("__test", "truoc").lechDo, 1e-4f);
        StringAssert.Contains("lechDo", KhopMayQuay.XuatJson("__test"));
        KhopMayQuay.DatLai("__test", "truoc");
        Assert.AreEqual(0f, KhopMayQuay.Lay("__test", "truoc").lechDo, 1e-4f);
        PlayerPrefs.DeleteKey("ARLAB_khopMayQuay___test");
    }
}
