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
}
