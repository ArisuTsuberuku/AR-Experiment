using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using GLTFast;
using UnityEngine;
using UnityEngine.Networking;

/// <summary>Một gói thí nghiệm (đọc từ experiment.json, xem docs/05). Chỉ lấy các trường app cần.</summary>
[Serializable]
public class GoiThiNghiem
{
    [Serializable] public class MonHoc { public int[] grades; public string topic; }
    [Serializable] public class Canh { public string staticModel; }
    [Serializable] public class NguonGoc { public string session, method, scaleSource, createdAt; }

    public string id, title, version, status, minAppVersion;
    public MonHoc subject;
    public Canh scene;
    public NguonGoc provenance;

    [NonSerialized] public string url;          // thư mục gói trên máy chủ, kết thúc bằng "/" (null nếu chỉ có bản trong app)
    [NonSerialized] public string urlTrongApp;  // thư mục gói đóng sẵn trong APK nếu cùng phiên bản, ngược lại null
    [NonSerialized] public string thuMucDem;    // thư mục lưu gói trong máy (persistentDataPath/goi/<mã>/<phiên bản>)
    [NonSerialized] public bool canAppMoi;      // minAppVersion cao hơn app đang chạy
    [NonSerialized] public long dungLuong;      // sizeBytes trong danh mục (byte)
    [NonSerialized] public string nhanMoi;      // "Mới" / "Bản cập nhật" khi chưa tải mô hình của phiên bản này
    [NonSerialized] public Texture2D anh;    // media/thumb.png (null nếu chưa có)
    [NonSerialized] public ThongSoThauKinh thauKinh;   // extras của nút ThauKinh trong GLB (null nếu không có)

    public bool CoMoHinh => !string.IsNullOrEmpty(scene?.staticModel);
    /// <summary>Mở được khi không có mạng: mô hình đã lưu trong máy hoặc có sẵn trong app.</summary>
    public bool DaTai => !CoMoHinh || urlTrongApp != null || File.Exists(Path.Combine(thuMucDem ?? "", scene.staticModel));
}

/// <summary>Thông số quang học ghi trong extras của nút ThauKinh (pipeline Blender). Chỉ để hiển thị và vẽ kính; chưa đo.</summary>
[Serializable]
public class ThongSoThauKinh { public float f_m, n, R_m, ban_kinh_kinh_m; }

/// <summary>
/// Nạp gói thí nghiệm theo danh mục catalog.json (docs/05 mục 5), không cần cài lại app khi có gói mới.
/// Danh mục: máy chủ (<see cref="MayChu"/>) → bản lưu lần trước trong máy → bản đóng sẵn trong APK.
/// Tệp của gói: bộ nhớ đệm (persistentDataPath/goi/&lt;mã&gt;/&lt;phiên bản&gt;/) → APK nếu cùng phiên bản → tải từ máy chủ rồi lưu.
/// </summary>
public static class KhoGoi
{
    [Serializable] class DanhMuc { public string updatedAt; public MucDanhMuc[] experiments; }
    [Serializable] class MucDanhMuc { public string id, version, minAppVersion, path; public long sizeBytes; }
    [Serializable] class GltfJson { public GltfNut[] nodes; }
    [Serializable] class GltfNut { public string name; public ThongSoThauKinh extras; }

    public const string MayChuMacDinh = "https://arlab-thi-nghiem.web.app";
    public const string NguonMayChu = "máy chủ", NguonDaLuu = "bản lưu trong máy", NguonTrongApp = "bản có sẵn trong app";

    // đổi được để tự kiểm tra (máy chủ giả bằng thư mục file://, bộ nhớ đệm tạm)
    public static string MayChu = MayChuMacDinh;
    public static string TrongApp = DuongDanThanhUrl(Path.Combine(Application.streamingAssetsPath, "experiments"));
    public static string ThuMucDem = Path.Combine(Application.persistentDataPath, "goi");

    /// <summary>Danh mục lần nạp gần nhất lấy từ đâu (một trong ba hằng Nguon…).</summary>
    public static string NguonDanhMuc { get; private set; }
    /// <summary>Ngày cập nhật ghi trong danh mục (updatedAt), null nếu không có.</summary>
    public static string NgayDanhMuc { get; private set; }

    public static string DuongDanThanhUrl(string p) => p.Contains("://") ? p.Replace('\\', '/') : new Uri(p).AbsoluteUri;

    public static async Task<byte[]> TaiMang(string url, Action<float> tienDo = null, int giay = 20)
    {
        using var req = UnityWebRequest.Get(url);
        req.timeout = giay;
        var op = req.SendWebRequest();
        while (!op.isDone)
        {
            tienDo?.Invoke(req.downloadProgress);
            await Task.Yield();
        }
        if (req.result != UnityWebRequest.Result.Success)
            throw new IOException($"Không tải được {url}: {req.error}");
        return req.downloadHandler.data;
    }

    // ghi qua tệp tạm rồi đổi tên: mất mạng / tắt app giữa chừng không để lại tệp hỏng trong bộ nhớ đệm
    static void GhiTep(string p, byte[] b)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(p));
        string tam = p + ".tam";
        File.WriteAllBytes(tam, b);
        if (File.Exists(p)) File.Delete(p);
        File.Move(tam, p);
    }

    static string Chu(byte[] b) => System.Text.Encoding.UTF8.GetString(b);

    /// <summary>Một tệp của gói: bộ nhớ đệm → APK (cùng phiên bản) → tải từ máy chủ rồi lưu.</summary>
    static async Task<byte[]> LayTep(GoiThiNghiem g, string rel, Action<float> tienDo = null)
    {
        string p = Path.Combine(g.thuMucDem, rel);
        if (File.Exists(p)) return File.ReadAllBytes(p);
        if (g.urlTrongApp != null) return await TaiMang(g.urlTrongApp + rel);
        if (g.url == null) throw new IOException("Chưa tải gói này về máy");
        var b = await TaiMang(g.url + rel, tienDo);
        GhiTep(p, b);
        return b;
    }

    static async Task<Dictionary<string, MucDanhMuc>> DanhMucTrongApp()
    {
        try
        {
            var dm = JsonUtility.FromJson<DanhMuc>(Chu(await TaiMang(TrongApp + "/catalog.json")));
            return dm.experiments.ToDictionary(m => m.id);
        }
        catch (Exception) { return new Dictionary<string, MucDanhMuc>(); }
    }

    static bool CanAppMoiHon(string minAppVersion) =>
        Version.TryParse(minAppVersion, out var can) && Version.TryParse(Application.version, out var co) && can > co;

    // Máy đã từng có mô hình của một phiên bản khác của gói này (trong APK hoặc trong bộ nhớ đệm)?
    static bool DaCoBanKhac(GoiThiNghiem g, Dictionary<string, MucDanhMuc> trongApp)
    {
        if (trongApp.ContainsKey(g.id)) return true;
        string goc = Path.Combine(ThuMucDem, g.id);
        return Directory.Exists(goc) && Directory.GetDirectories(goc)
            .Any(d => Path.GetFullPath(d) != Path.GetFullPath(g.thuMucDem) && File.Exists(Path.Combine(d, g.scene.staticModel)));
    }

    /// <summary>Đọc danh mục rồi từng experiment.json; gói có mô hình xếp trước.</summary>
    public static async Task<List<GoiThiNghiem>> NapDanhMuc()
    {
        var trongApp = await DanhMucTrongApp();
        string fileDanhMuc = Path.Combine(ThuMucDem, "catalog.json");
        byte[] b;
        string goc;
        try
        {
            b = await TaiMang(MayChu + "/catalog.json", giay: 8);
            GhiTep(fileDanhMuc, b);
            NguonDanhMuc = NguonMayChu;
            goc = MayChu;
        }
        catch (IOException e)
        {
            Debug.LogWarning("ARLAB goi: khong tai duoc danh muc tu may chu (" + e.Message + ")");
            if (File.Exists(fileDanhMuc)) { b = File.ReadAllBytes(fileDanhMuc); NguonDanhMuc = NguonDaLuu; goc = MayChu; }
            else { b = await TaiMang(TrongApp + "/catalog.json"); NguonDanhMuc = NguonTrongApp; goc = null; }
        }

        var dm = JsonUtility.FromJson<DanhMuc>(Chu(b));
        NgayDanhMuc = string.IsNullOrEmpty(dm.updatedAt) ? null : dm.updatedAt;
        var ds = new List<GoiThiNghiem>();
        foreach (var m in dm.experiments)
        {
            var tam = new GoiThiNghiem
            {
                url = goc != null ? goc + "/" + m.path.TrimEnd('/') + "/" : null,
                thuMucDem = Path.Combine(ThuMucDem, m.id, m.version ?? "0.0.0"),
                urlTrongApp = trongApp.TryGetValue(m.id, out var a) && a.version == m.version ? TrongApp + "/" + a.path.TrimEnd('/') + "/" : null,
            };
            try
            {
                var g = JsonUtility.FromJson<GoiThiNghiem>(Chu(await LayTep(tam, "experiment.json")));
                g.url = tam.url;
                g.thuMucDem = tam.thuMucDem;
                g.urlTrongApp = tam.urlTrongApp;
                g.canAppMoi = CanAppMoiHon(m.minAppVersion ?? g.minAppVersion);
                g.dungLuong = m.sizeBytes;
                g.nhanMoi = !g.CoMoHinh || g.DaTai ? null : DaCoBanKhac(g, trongApp) ? "Bản cập nhật" : "Mới";
                ds.Add(g);
            }
            catch (Exception e) { Debug.LogWarning($"ARLAB goi {m.id}: bo qua ({e.Message})"); }
        }
        Debug.Log($"ARLAB goi: {ds.Count} goi, nguon {NguonDanhMuc}");
        return ds.OrderBy(g => g.CoMoHinh ? 0 : 1).ToList();
    }

    /// <summary>Tải trước mô hình và ảnh của gói để dùng khi không có mạng.</summary>
    public static async Task TaiTruoc(GoiThiNghiem g, Action<float> tienDo = null)
    {
        if (g.CoMoHinh) await LayTep(g, g.scene.staticModel, tienDo);
        try { await LayTep(g, "media/thumb.png"); } catch (IOException) { }
    }

    /// <summary>Xoá mọi gói đã tải (gói đóng sẵn trong APK vẫn còn).</summary>
    public static void XoaBoNhoDem()
    {
        if (Directory.Exists(ThuMucDem)) Directory.Delete(ThuMucDem, true);
    }

    public static async Task<Texture2D> NapAnh(GoiThiNghiem g)
    {
        if (g.anh != null) return g.anh;
        try
        {
            var tex = new Texture2D(2, 2);
            if (tex.LoadImage(await LayTep(g, "media/thumb.png"))) g.anh = tex;
        }
        catch (IOException) { }   // gói chưa có ảnh hoặc chưa tải được: thẻ hiện nền trơn
        return g.anh;
    }

    /// <summary>Nạp scene.glb bằng glTFast, gắn các nút gốc vào <paramref name="cha"/>. Trả về GltfImport để giải phóng khi bỏ mô hình.</summary>
    /// <param name="hoan">Bộ hoãn của glTFast; để null khi chạy app, truyền UninterruptedDeferAgent khi kiểm tra ngoài Play Mode.</param>
    /// <param name="tienDo">Tiến độ tải 0–1 khi phải tải mô hình từ máy chủ.</param>
    public static async Task<GltfImport> NapMoHinh(GoiThiNghiem g, Transform cha, IDeferAgent hoan = null, Action<float> tienDo = null)
    {
        if (!g.CoMoHinh) throw new InvalidOperationException($"Gói {g.id} chưa có mô hình");
        string url = (g.url ?? g.urlTrongApp ?? DuongDanThanhUrl(g.thuMucDem) + "/") + g.scene.staticModel;   // glTFast cần URI tuyệt đối
        var bytes = await LayTep(g, g.scene.staticModel, tienDo);
        g.thauKinh = DocThauKinh(bytes);
        var gltf = new GltfImport(deferAgent: hoan);
        if (!await gltf.Load(bytes, new Uri(url)) || !await gltf.InstantiateMainSceneAsync(cha))
        {
            gltf.Dispose();
            throw new IOException($"glTFast không nạp được {url}");
        }
        return gltf;
    }

    // GLB: 12 byte đầu tệp, rồi khối JSON (4 byte độ dài, 4 byte loại, nội dung). glTFast không đưa extras ra.
    static ThongSoThauKinh DocThauKinh(byte[] glb)
    {
        if (glb.Length < 20 || BitConverter.ToUInt32(glb, 0) != 0x46546C67) return null;   // "glTF"
        int n = (int)BitConverter.ToUInt32(glb, 12);
        var json = JsonUtility.FromJson<GltfJson>(System.Text.Encoding.UTF8.GetString(glb, 20, n));
        var nut = json.nodes?.FirstOrDefault(x => x.name == "ThauKinh");
        return nut?.extras != null && nut.extras.f_m > 0f ? nut.extras : null;
    }

    /// <summary>Hộp bao (toạ độ thế giới) của mọi Renderer bên dưới.</summary>
    public static Bounds HopBao(Transform t)
    {
        var rs = t.GetComponentsInChildren<Renderer>();
        if (rs.Length == 0) return new Bounds(t.position, Vector3.zero);
        var b = rs[0].bounds;
        foreach (var r in rs) b.Encapsulate(r.bounds);
        return b;
    }
}
