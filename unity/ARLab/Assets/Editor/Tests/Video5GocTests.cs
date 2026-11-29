using System.Collections.Generic;
using NUnit.Framework;

public class Video5GocTests
{
    const string ID = "dQw4w9WgXcQ";

    [TestCase("dQw4w9WgXcQ")]
    [TestCase("https://www.youtube.com/watch?v=dQw4w9WgXcQ")]
    [TestCase("https://www.youtube.com/watch?v=dQw4w9WgXcQ&t=12s")]
    [TestCase("m.youtube.com/watch?feature=share&v=dQw4w9WgXcQ")]
    [TestCase("https://youtu.be/dQw4w9WgXcQ")]
    [TestCase("https://youtu.be/dQw4w9WgXcQ?si=abc")]
    [TestCase("youtube.com/shorts/dQw4w9WgXcQ")]
    [TestCase("https://www.youtube.com/embed/dQw4w9WgXcQ?autoplay=1")]
    [TestCase("https://youtube.com/live/dQw4w9WgXcQ?feature=share")]
    [TestCase("  https://youtu.be/dQw4w9WgXcQ \n")]
    [TestCase("https://music.youtube.com/watch?v=dQw4w9WgXcQ&list=RD")]
    [TestCase("http://www.youtube-nocookie.com/embed/dQw4w9WgXcQ")]
    public void TachDuocMa(string link) => Assert.AreEqual(ID, LinkYouTube.TachMa(link));

    [TestCase(null)]
    [TestCase("")]
    [TestCase("   ")]
    [TestCase("dQw4w9WgXc")]                                            // 10 kí tự
    [TestCase("dQw4w9WgXcQQ")]                                          // 12 kí tự
    [TestCase("https://vimeo.com/dQw4w9WgXcQ")]
    [TestCase("https://www.youtube.com/playlist?list=PL1234567890")]   // danh sách phát, không có v=
    [TestCase("https://www.youtube.com/watch?list=PL1234567890")]
    [TestCase("https://youtu.be/")]
    [TestCase("https://notyoutube.com/watch?v=dQw4w9WgXcQ")]
    [TestCase("https://www.youtube.com/@kenh")]
    [TestCase("xin chào thầy")]
    public void TuChoi(string link) => Assert.IsNull(LinkYouTube.TachMa(link));

    [Test]
    public void ChuoiCauHinhChepDan()
    {
        var ma = new Dictionary<string, string> { ["truoc"] = ID, ["sau"] = "abcdefghij_" };
        string s = KhoVideo5Goc.ChuoiCauHinh("den-soi-dot", ma);
        Assert.AreEqual("ARLAB-V5|den-soi-dot|dQw4w9WgXcQ,,,abcdefghij_,", s);
        Assert.IsTrue(KhoVideo5Goc.DocChuoiCauHinh(" " + s + "\n", out var id, out var doc));
        Assert.AreEqual("den-soi-dot", id);
        CollectionAssert.AreEquivalent(ma, doc);

        Assert.IsFalse(KhoVideo5Goc.DocChuoiCauHinh("ARLAB-V5|x|a,b", out _, out _));
        Assert.IsFalse(KhoVideo5Goc.DocChuoiCauHinh("ARLAB-V4|x|,,,,", out _, out _));
        Assert.IsFalse(KhoVideo5Goc.DocChuoiCauHinh("ARLAB-V5|x|khong phai ma,,,,", out _, out _));
    }

    static bool Co(string k, params string[] coLink) => System.Array.IndexOf(coLink, k) >= 0;

    [Test]
    public void GocChieuThayThe()
    {
        Assert.AreEqual("sau", KhoVideo5Goc.GocChieu("sau", k => Co(k, "sau", "truoc")));
        Assert.AreEqual("truoc", KhoVideo5Goc.GocChieu("tren", k => Co(k, "truoc", "trai")));
        Assert.AreEqual("truoc", KhoVideo5Goc.GocChieu("trai", k => Co(k, "truoc", "sau")));
        Assert.AreEqual("sau", KhoVideo5Goc.GocChieu("phai", k => Co(k, "sau", "trai")));
        Assert.AreEqual("trai", KhoVideo5Goc.GocChieu("sau", k => Co(k, "trai", "phai")));
        Assert.AreEqual("phai", KhoVideo5Goc.GocChieu("sau", k => Co(k, "phai", "truoc")));
        Assert.AreEqual("trai", KhoVideo5Goc.GocChieu("truoc", k => Co(k, "trai", "phai")));
        Assert.AreEqual("tren", KhoVideo5Goc.GocChieu("truoc", k => Co(k, "tren")));   // hết danh sách: góc bất kì còn video
        Assert.IsNull(KhoVideo5Goc.GocChieu("sau", k => false));
    }
}
