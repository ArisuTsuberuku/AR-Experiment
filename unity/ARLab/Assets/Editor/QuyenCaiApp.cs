#if UNITY_ANDROID
using System.IO;
using UnityEditor.Android;
using UnityEngine;

/// <summary>
/// Thêm quyền REQUEST_INSTALL_PACKAGES vào AndroidManifest khi build, để nút "Cập nhật" mở được trình cài APK
/// ngay trong app (<see cref="CapNhatApp"/>). Không dùng manifest tuỳ chỉnh để khỏi ghi đè phần ARCore / Unity sinh ra.
/// </summary>
public class QuyenCaiApp : IPostGenerateGradleAndroidProject
{
    const string Quyen = "android.permission.REQUEST_INSTALL_PACKAGES";
    public int callbackOrder => 100;

    public void OnPostGenerateGradleAndroidProject(string path)
    {
        string tep = Path.Combine(path, "src", "main", "AndroidManifest.xml");
        if (!File.Exists(tep)) { Debug.LogWarning("ARLAB quyen cai: khong thay " + tep); return; }
        string xml = File.ReadAllText(tep);
        if (xml.Contains(Quyen)) return;
        int i = xml.IndexOf("<application", System.StringComparison.Ordinal);
        if (i < 0) { Debug.LogWarning("ARLAB quyen cai: manifest khong co <application>"); return; }
        xml = xml.Insert(i, $"<uses-permission android:name=\"{Quyen}\" />\n  ");
        File.WriteAllText(tep, xml);
        Debug.Log("ARLAB quyen cai: da them " + Quyen);
    }
}
#endif
