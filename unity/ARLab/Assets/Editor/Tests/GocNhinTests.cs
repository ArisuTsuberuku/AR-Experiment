using NUnit.Framework;
using UnityEngine;

public class GocNhinTests
{
    const float CaoTam = 0.1f;

    // camera cách tâm mô hình 0,5 m, phương vị az, độ ngẩng el (độ)
    static Vector3 ViTri(float az, float el)
    {
        float a = az * Mathf.Deg2Rad, e = el * Mathf.Deg2Rad;
        return new Vector3(Mathf.Sin(a) * Mathf.Cos(e), 0f, Mathf.Cos(a) * Mathf.Cos(e)) * 0.5f +
               Vector3.up * (CaoTam + 0.5f * Mathf.Sin(e));
    }

    static string Key(float az, float el, string dangGiu = null) => GocNhin.Tinh(ViTri(az, el), CaoTam, dangGiu).key;

    [TestCase(0f, "truoc")]
    [TestCase(90f, "trai")]
    [TestCase(180f, "sau")]
    [TestCase(270f, "phai")]
    public void NamGocChuan(float az, string mong)
    {
        var (key, doAz) = GocNhin.Tinh(ViTri(az, 10f), CaoTam, null);
        Assert.AreEqual(mong, key);
        Assert.AreEqual(az, doAz, 0.01f);
        Assert.AreEqual("tren", Key(az, 80f));
    }

    [Test]
    public void TayTraiNguoiXemLaTrai()
    {
        // người đứng ở +z nhìn về -z: tay trái là +x
        Assert.AreEqual("trai", GocNhin.Tinh(new Vector3(0.5f, CaoTam, 0.01f), CaoTam, null).key);
        Assert.AreEqual("phai", GocNhin.Tinh(new Vector3(-0.5f, CaoTam, 0.01f), CaoTam, null).key);
    }

    [Test]
    public void RanhGioi45()
    {
        Assert.AreEqual("truoc", Key(44f, 0f));
        Assert.AreEqual("trai", Key(46f, 0f));
        Assert.AreEqual("truoc", Key(316f, 0f));
        Assert.AreEqual("phai", Key(314f, 0f));
        Assert.AreEqual("sau", Key(136f, 0f));
        Assert.AreEqual("trai", Key(134f, 0f));
    }

    [Test]
    public void VungDem10()
    {
        Assert.AreEqual("truoc", Key(54f, 0f, "truoc"));
        Assert.AreEqual("trai", Key(56f, 0f, "truoc"));
        Assert.AreEqual("trai", Key(36f, 0f, "trai"));
        Assert.AreEqual("truoc", Key(34f, 0f, "trai"));
        Assert.AreEqual("truoc", Key(306f, 0f, "truoc"));   // qua mốc 0/360
        Assert.AreEqual("phai", Key(304f, 0f, "truoc"));
    }

    [Test]
    public void VaoRaGocTren()
    {
        Assert.AreEqual("sau", Key(180f, 50f, "sau"));
        Assert.AreEqual("tren", Key(180f, 56f, "sau"));
        Assert.AreEqual("tren", Key(180f, 46f, "tren"));
        Assert.AreEqual("sau", Key(180f, 44f, "tren"));
        Assert.AreEqual("sau", Key(180f, 50f, null));      // chưa giữ góc nào: ngưỡng vào 55°
    }
}
