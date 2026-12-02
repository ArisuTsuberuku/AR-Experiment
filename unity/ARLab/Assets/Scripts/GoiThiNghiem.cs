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
    [Serializable] public class DoiTuongDong { public string id, label, node, track; }
    [Serializable] public class ThoiGianBieu { public string t0, videoGrid; public float durationS, duration, sampleRateHz, fps, defaultSpeed; }
    [Serializable] public class KetQuaDo { public string symbol, label, unit, method, note; public float value, uncertainty; }
    [Serializable] public class NguonGoc { public string session, method, scaleSource, createdAt; }

    public string id, title, version, status, minAppVersion;
    public MonHoc subject;
    public Canh scene;
    public DoiTuongDong[] objects;
    public ThoiGianBieu timeline;
    public KetQuaDo[] results;
    public NguonGoc provenance;

    [NonSerialized] public string url;          // thư mục gói trên máy chủ, kết thúc bằng "/" (null nếu chỉ có bản trong app)
    [NonSerialized] public string urlTrongApp;  // thư mục gói đóng sẵn trong APK nếu cùng phiên bản, ngược lại null
    [NonSerialized] public string thuMucDem;    // thư mục lưu gói trong máy (persistentDataPath/goi/<mã>/<phiên bản>)
    [NonSerialized] public bool canAppMoi;      // minAppVersion cao hơn app đang chạy
    [NonSerialized] public long dungLuong;      // sizeBytes trong danh mục (byte)
    [NonSerialized] public string nhanMoi;      // "Mới" / "Bản cập nhật" khi chưa tải mô hình của phiên bản này
    [NonSerialized] public Texture2D anh;       // media/thumb.png (null nếu chưa có)
    [NonSerialized] public ThongSoThauKinh thauKinh;   // extras của nút ThauKinh trong GLB
    [NonSerialized] public ThongSoBoyle thongSoBoyle;  // extras của nút CumBoyle trong GLB
    [NonSerialized] public ThongSoOstet thongSoOstet;  // extras của nút KhungDayLaBan trong GLB

    public bool CoMoHinh => !string.IsNullOrEmpty(scene?.staticModel);
    /// <summary>Mở được khi không có mạng: mô hình đã lưu trong máy hoặc có sẵn trong app.</summary>
    public bool DaTai => !CoMoHinh || urlTrongApp != null || File.Exists(Path.Combine(thuMucDem ?? "", scene.staticModel));
    public string DuongDanVideo5Goc => timeline?.videoGrid;
    public string DuongDanTrackChinh => objects != null ? objects.Select(o => o.track).FirstOrDefault(t => !string.IsNullOrEmpty(t)) : null;
    public float ThoiLuongVideo => timeline != null ? Mathf.Max(timeline.durationS, timeline.duration) : 0f;
}

/// <summary>Thông số quang học ghi trong extras của nút ThauKinh (pipeline Blender). Chỉ để hiển thị và vẽ kính; chưa đo.</summary>
[Serializable]
public class ThongSoThauKinh { public float f_m, n, R_m, ban_kinh_kinh_m; }

[Serializable]
public class ThongSoBoyle
{
    public string loai;
    public float h_ong_m = 0.25f, h_trai_0_m = 0.088f, h_phai_0_m = 0.078f;
    public float h_khi_0_cm = 21.45f, h_chet_cm = 0.5f, p_atm_kPa = 101.325f;
    public float pV_const_kPa_cm = 2425.7f, p_abs_max_kPa = 160.93f;
    public float goc_kim_0_deg = 225f, goc_kim_0_unity_deg = 135f, deg_per_100kpa = 67.5f;
}

[Serializable]
public class ThongSoOstet
{
    public string loai;
    public float k_tan_per_A = 23.6f, I45_A = 0.0424f, I_max_A = 0.18f, U_max_V = 5.5f;
    public float R_vong_m = 0.095f, B0_uT = 56.0f, R_mach_ohm = 34.2f;
    public int N_vong = 200;
}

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
    [Serializable] class GltfNut { public string name; public GltfExtras extras; }
    [Serializable]
    class GltfExtras
    {
        // thau-kinh
        public float f_m, n, R_m, ban_kinh_kinh_m;
        // boyle
        public string loai;
        public float h_ong_m, h_trai_0_m, h_phai_0_m, h_khi_0_cm, h_chet_cm, p_atm_kPa;
        public float pV_const_kPa_cm, p_abs_max_kPa, goc_kim_0_deg, goc_kim_0_unity_deg, deg_per_100kpa;
        // ostet
        public float k_tan_per_A, I45_A, I_max_A, U_max_V, R_vong_m, B0_uT, R_mach_ohm;
        public int N_vong;
    }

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

    public static async Task<string> LayTepText(GoiThiNghiem g, string rel)
    {
        if (g == null || string.IsNullOrEmpty(rel)) return null;
        return Chu(await LayTep(g, rel));
    }

    /// <summary>
    /// Đảm bảo tệp nằm trên hệ thống tệp cục bộ (trả đường dẫn thực để VideoPlayer đọc ổn định trên Android, thay vì StreamingAssets jar://).
    /// </summary>
    public static async Task<string> DamBaoTepCucBo(GoiThiNghiem g, string rel, Action<float> tienDo = null)
    {
        if (g == null || string.IsNullOrEmpty(rel)) return null;
        string p = Path.Combine(g.thuMucDem, rel);
        if (File.Exists(p)) return Path.GetFullPath(p);
        if (g.urlTrongApp != null && g.urlTrongApp.StartsWith("file://", StringComparison.OrdinalIgnoreCase))
        {
            string local = new Uri(g.urlTrongApp + rel).LocalPath;
            if (File.Exists(local)) return local;
        }
        var b = await LayTep(g, rel, tienDo);
        GhiTep(p, b);
        return Path.GetFullPath(p);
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
        foreach (var a in trongApp.Values)
        {
            if (ds.Any(x => x.id == a.id)) continue;
            var tam = new GoiThiNghiem
            {
                url = null,
                thuMucDem = Path.Combine(ThuMucDem, a.id, a.version ?? "0.0.0"),
                urlTrongApp = TrongApp + "/" + a.path.TrimEnd('/') + "/",
            };
            try
            {
                var g = JsonUtility.FromJson<GoiThiNghiem>(Chu(await LayTep(tam, "experiment.json")));
                g.url = null;
                g.thuMucDem = tam.thuMucDem;
                g.urlTrongApp = tam.urlTrongApp;
                g.canAppMoi = CanAppMoiHon(a.minAppVersion ?? g.minAppVersion);
                g.dungLuong = a.sizeBytes;
                ds.Add(g);
            }
            catch (Exception e) { Debug.LogWarning($"ARLAB goi trong app {a.id}: bo qua ({e.Message})"); }
        }
        Debug.Log($"ARLAB goi: {ds.Count} goi, nguon {NguonDanhMuc}");
        return ds.OrderBy(g => g.CoMoHinh ? 0 : 1).ToList();
    }

    /// <summary>Tải trước mô hình, ảnh, quỹ đạo và video đồng bộ 5 góc (nếu có) để dùng ngoại tuyến.</summary>
    public static async Task TaiTruoc(GoiThiNghiem g, Action<float> tienDo = null)
    {
        if (g.CoMoHinh) await LayTep(g, g.scene.staticModel, tienDo);
        try { await LayTep(g, "media/thumb.png"); } catch (IOException) { }
        if (!string.IsNullOrEmpty(g.DuongDanTrackChinh))
            try { await LayTep(g, g.DuongDanTrackChinh); } catch (IOException) { }
        if (!string.IsNullOrEmpty(g.DuongDanVideo5Goc))
            try { await DamBaoTepCucBo(g, g.DuongDanVideo5Goc, tienDo); } catch (IOException) { }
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
        DocExtrasGlb(bytes, g);
        var gltf = new GltfImport(deferAgent: hoan);
        if (!await gltf.Load(bytes, new Uri(url)) || !await gltf.InstantiateMainSceneAsync(cha))
        {
            gltf.Dispose();
            throw new IOException($"glTFast không nạp được {url}");
        }
        return gltf;
    }

    // GLB: 12 byte đầu tệp, rồi khối JSON (4 byte độ dài, 4 byte loại, nội dung). glTFast không đưa extras ra.
    static void DocExtrasGlb(byte[] glb, GoiThiNghiem g)
    {
        if (glb.Length < 20 || BitConverter.ToUInt32(glb, 0) != 0x46546C67) return;
        int n = (int)BitConverter.ToUInt32(glb, 12);
        var json = JsonUtility.FromJson<GltfJson>(System.Text.Encoding.UTF8.GetString(glb, 20, n));
        if (json?.nodes == null) return;

        var tk = json.nodes.FirstOrDefault(x => x.name == "ThauKinh");
        if (tk?.extras != null && tk.extras.f_m > 0f)
            g.thauKinh = new ThongSoThauKinh { f_m = tk.extras.f_m, n = tk.extras.n, R_m = tk.extras.R_m, ban_kinh_kinh_m = tk.extras.ban_kinh_kinh_m };

        var by = json.nodes.FirstOrDefault(x => x.name == "CumBoyle");
        if (by?.extras != null && by.extras.h_ong_m > 0f)
        {
            var e = by.extras;
            g.thongSoBoyle = new ThongSoBoyle
            {
                loai = e.loai,
                h_ong_m = e.h_ong_m,
                h_trai_0_m = e.h_trai_0_m > 0f ? e.h_trai_0_m : 0.088f,
                h_phai_0_m = e.h_phai_0_m > 0f ? e.h_phai_0_m : 0.078f,
                h_khi_0_cm = e.h_khi_0_cm > 0f ? e.h_khi_0_cm : 21.45f,
                h_chet_cm = e.h_chet_cm > 0f ? e.h_chet_cm : 0.5f,
                p_atm_kPa = e.p_atm_kPa > 0f ? e.p_atm_kPa : 101.325f,
                pV_const_kPa_cm = e.pV_const_kPa_cm > 0f ? e.pV_const_kPa_cm : 2425.7f,
                p_abs_max_kPa = e.p_abs_max_kPa > 0f ? e.p_abs_max_kPa : 160.93f,
                goc_kim_0_deg = e.goc_kim_0_deg > 0f ? e.goc_kim_0_deg : 225f,
                goc_kim_0_unity_deg = e.goc_kim_0_unity_deg > 0f ? e.goc_kim_0_unity_deg : 135f,
                deg_per_100kpa = e.deg_per_100kpa > 0f ? e.deg_per_100kpa : 67.5f,
            };
        }

        var os = json.nodes.FirstOrDefault(x => x.name == "KhungDayLaBan");
        if (os?.extras != null && os.extras.k_tan_per_A > 0f)
        {
            var e = os.extras;
            g.thongSoOstet = new ThongSoOstet
            {
                loai = e.loai,
                k_tan_per_A = e.k_tan_per_A,
                I45_A = e.I45_A > 0f ? e.I45_A : 1f / e.k_tan_per_A,
                I_max_A = e.I_max_A > 0f ? e.I_max_A : 0.18f,
                U_max_V = e.U_max_V > 0f ? e.U_max_V : 5.5f,
                R_vong_m = e.R_vong_m > 0f ? e.R_vong_m : 0.095f,
                N_vong = e.N_vong > 0 ? e.N_vong : 200,
                B0_uT = e.B0_uT > 0f ? e.B0_uT : 56f,
                R_mach_ohm = e.R_mach_ohm > 0f ? e.R_mach_ohm : 34.2f,
            };
        }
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
