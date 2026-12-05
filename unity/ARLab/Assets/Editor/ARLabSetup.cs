using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEditor.XR.Management;
using UnityEditor.XR.Management.Metadata;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UIElements;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;
using UnityEngine.XR.Management;
using Unity.XR.CoreUtils;
using InputTrackedPoseDriver = UnityEngine.InputSystem.XR.TrackedPoseDriver;
using Object = UnityEngine.Object;

/// <summary>
/// Thiết lập dự án AR Lab và build APK — chạy được trong Editor (menu "AR Lab")
/// hoặc ở chế độ nền:
///   Unity.exe -batchmode -projectPath unity/ARLab -buildTarget Android
///             -executeMethod ARLabSetup.SetupAndBuild -logFile work/logs/build.log
/// Mã thoát 0 = APK tạo xong ở work/build/ARLab.apk.
/// </summary>
public static class ARLabSetup
{
    const string ScenePath = "Assets/Scenes/ARLab.unity";
    const string StreamingDir = "Assets/StreamingAssets/experiments";
    const string ModelsDir = "Assets/Models";
    const string VariantDir = "Assets/Resources/BienTheShader";
    const string UiDir = "Assets/UI";
    const string PanelSettingsPath = UiDir + "/ARLab_PanelSettings.asset";
    const string PlanePrefabPath = "Assets/Prefabs/ARPlaneHienThi.prefab";
    const string PlaneMatPath = "Assets/Materials/MatPhangAR.mat";
    const string AppId = "vn.arexperiment.arlab";

    [MenuItem("AR Lab/1. Thiết lập dự án và dựng cảnh")]
    public static void Setup()
    {
        ConfigurePlayer();
        ConfigureXR();
        ConfigureUrp();
        CopyPackages();
        CopyVideoPage();
        KeepGltfShaderVariants();
        BuildScene();
        AssetDatabase.SaveAssets();
        Debug.Log("ARLAB_SETUP_OK");
    }

    [MenuItem("AR Lab/2. Build APK")]
    public static void BuildApkMenu() => BuildApk();

    public static void SetupAndBuild()
    {
        int code = 1;
        try
        {
            Setup();
            code = BuildApk();
        }
        catch (Exception e)
        {
            Debug.LogError("ARLAB_FAIL " + e);
        }
        EditorApplication.Exit(code);
    }

    // ------------------------------------------------------------------ Player
    static void ConfigurePlayer()
    {
        var android = NamedBuildTarget.Android;
        PlayerSettings.companyName = "AR Experiment";
        PlayerSettings.productName = "AR Lab";
        PlayerSettings.bundleVersion = "0.5.1";
        PlayerSettings.Android.bundleVersionCode = 7;
        PlayerSettings.SetApplicationIdentifier(android, AppId);
        PlayerSettings.SetScriptingBackend(android, ScriptingImplementation.IL2CPP);
        PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
        if ((int)PlayerSettings.Android.minSdkVersion < 26)
            PlayerSettings.Android.minSdkVersion = (AndroidSdkVersions)26;
        PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.Android, false);
        PlayerSettings.SetGraphicsAPIs(BuildTarget.Android, new[] { GraphicsDeviceType.OpenGLES3 });
        PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;
        PlayerSettings.Android.forceSDCardPermission = true;   // nút Chụp trên Android 8–9 cần quyền ghi bộ nhớ (10+ không dùng)
        Debug.Log($"ARLAB player: {AppId}, minSdk {PlayerSettings.Android.minSdkVersion}, IL2CPP ARM64, GLES3");
    }

    // ------------------------------------------------------------------ XR (ARCore)
    static void ConfigureXR()
    {
        EnsureFolder("Assets/XR");
        EditorBuildSettings.TryGetConfigObject(XRGeneralSettings.k_SettingsKey, out XRGeneralSettingsPerBuildTarget perTarget);
        if (perTarget == null)
        {
            perTarget = ScriptableObject.CreateInstance<XRGeneralSettingsPerBuildTarget>();
            AssetDatabase.CreateAsset(perTarget, "Assets/XR/XRGeneralSettingsPerBuildTarget.asset");
            EditorBuildSettings.AddConfigObject(XRGeneralSettings.k_SettingsKey, perTarget, true);
        }
        string assetPath = AssetDatabase.GetAssetPath(perTarget);

        // Android: ARCore. Standalone: XR Simulation để thử màn AR trong Editor (không vào APK).
        AssignLoader(perTarget, assetPath, BuildTargetGroup.Android, "Android", "UnityEngine.XR.ARCore.ARCoreLoader");
        AssignLoader(perTarget, assetPath, BuildTargetGroup.Standalone, "Standalone", "UnityEngine.XR.Simulation.SimulationLoader");
        ConfigureARCoreRequirements();
    }

    static void AssignLoader(XRGeneralSettingsPerBuildTarget perTarget, string assetPath, BuildTargetGroup group, string ten, string loader)
    {
        var settings = perTarget.SettingsForBuildTarget(group);
        if (settings == null)
        {
            settings = ScriptableObject.CreateInstance<XRGeneralSettings>();
            settings.name = ten + " Settings";
            AssetDatabase.AddObjectToAsset(settings, assetPath);
            perTarget.SetSettingsForBuildTarget(group, settings);
        }
        if (settings.Manager == null)
        {
            var manager = ScriptableObject.CreateInstance<XRManagerSettings>();
            manager.name = ten + " Providers";
            AssetDatabase.AddObjectToAsset(manager, assetPath);
            settings.Manager = manager;
        }
        settings.InitManagerOnStart = false;   // XR chỉ nạp khi vào màn AR (PhienAR)
        EditorUtility.SetDirty(settings);
        EditorUtility.SetDirty(perTarget);
        AssetDatabase.SaveAssets();

        bool ok = XRPackageMetadataStore.AssignLoader(settings.Manager, loader, group);
        AssetDatabase.SaveAssets();
        var loaders = string.Join(", ", settings.Manager.activeLoaders.Select(l => l.GetType().FullName));
        Debug.Log($"ARLAB xr: {ten}: gan {loader} = {ok}; loader [{loaders}], InitManagerOnStart = {settings.InitManagerOnStart}");
        if (!settings.Manager.activeLoaders.Any(l => l.GetType().FullName == loader))
            throw new Exception($"Chua gan duoc {loader} cho {ten}");
    }

    // ARCore bắt buộc (app cần AR), nhưng Depth chỉ là tuỳ chọn để máy không có Depth vẫn cài được.
    static void ConfigureARCoreRequirements()
    {
        var t = Type.GetType("UnityEditor.XR.ARCore.ARCoreSettings, Unity.XR.ARCore.Editor");
        var get = t?.GetMethod("GetOrCreateSettings", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
        var settings = get?.Invoke(null, null) as Object;
        var depth = t?.GetProperty("depth", BindingFlags.Instance | BindingFlags.Public);
        if (settings == null || depth == null)
        {
            Debug.LogWarning("ARLAB arcore: khong tim thay ARCoreSettings.depth, giu mac dinh");
            return;
        }
        depth.SetValue(settings, Enum.Parse(depth.PropertyType, "Optional"));
        EditorUtility.SetDirty(settings);
        AssetDatabase.SaveAssets();
        Debug.Log($"ARLAB arcore: depth = {depth.GetValue(settings)}");
    }

    // ------------------------------------------------------------------ URP: nền camera AR
    static void ConfigureUrp()
    {
        // Kính khúc xạ cần Opaque Texture; bóng của vật cao ~15 cm cần khoảng cách bóng ngắn để đủ nét.
        foreach (var guid in AssetDatabase.FindAssets("t:UniversalRenderPipelineAsset"))
        {
            var path = AssetDatabase.GUIDToAssetPath(guid);
            if (!path.StartsWith("Assets/")) continue;
            var so = new SerializedObject(AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(path));
            so.FindProperty("m_RequireOpaqueTexture").boolValue = true;
            so.FindProperty("m_ShadowDistance").floatValue = 3f;
            so.FindProperty("m_SoftShadowsSupported").boolValue = true;
            so.ApplyModifiedPropertiesWithoutUndo();
            Debug.Log($"ARLAB urp: {path}: opaque texture, bong 3 m, bong mem");
        }
        foreach (var guid in AssetDatabase.FindAssets("t:UniversalRendererData"))
        {
            var path = AssetDatabase.GUIDToAssetPath(guid);
            if (!path.StartsWith("Assets/")) continue;   // không sửa tài nguyên nằm trong gói
            var data = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(path);
            var soR = new SerializedObject(data);   // mặt nhận bóng ARLab/BongDo là vật trong suốt
            soR.FindProperty("m_ShadowTransparentReceive").boolValue = true;
            soR.ApplyModifiedPropertiesWithoutUndo();
            if (data == null || data.rendererFeatures.Any(f => f is ARBackgroundRendererFeature)) continue;

            var feature = ScriptableObject.CreateInstance<ARBackgroundRendererFeature>();
            feature.name = "ARBackgroundRendererFeature";
            AssetDatabase.AddObjectToAsset(feature, data);
            AssetDatabase.SaveAssets();
            AssetDatabase.TryGetGUIDAndLocalFileIdentifier(feature, out _, out long localId);

            var so = new SerializedObject(data);
            var feats = so.FindProperty("m_RendererFeatures");
            var map = so.FindProperty("m_RendererFeatureMap");
            feats.arraySize++;
            feats.GetArrayElementAtIndex(feats.arraySize - 1).objectReferenceValue = feature;
            map.arraySize++;
            map.GetArrayElementAtIndex(map.arraySize - 1).longValue = localId;
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(data);
            Debug.Log($"ARLAB urp: them ARBackgroundRendererFeature vao {path}");
        }
        AssetDatabase.SaveAssets();
    }

    // ------------------------------------------------------------------ Gói thí nghiệm
    static string RepoRoot => Path.GetFullPath(Path.Combine(Application.dataPath, "../../.."));

    // Gói đóng sẵn trong APK để mở được ngay lần đầu khi chưa có mạng; gói mới / bản mới tải từ Firebase (KhoGoi).
    // Chép experiment.json + media/thumb.png + model/scene.glb của mọi gói, sinh catalog.json theo docs/05 mục 5.
    // Bản chép scene.glb vào Assets/Models chỉ để lấy biến thể shader glTFast (xem KeepGltfShaderVariants).
    // Trang phát 5 góc và cấu hình nơi đặt trang: bản gốc ở tools/video-5-goc, app đọc từ Resources.
    static void CopyVideoPage()
    {
        EnsureFolder("Assets/Resources");
        string src = Path.Combine(RepoRoot, "tools", "video-5-goc");
        File.Copy(Path.Combine(src, "phat5goc.html"), "Assets/Resources/phat5goc.html", true);
        File.Copy(Path.Combine(src, "cau-hinh-video.json"), "Assets/Resources/cau-hinh-video.json", true);
        AssetDatabase.ImportAsset("Assets/Resources/phat5goc.html");
        AssetDatabase.ImportAsset("Assets/Resources/cau-hinh-video.json");
    }

    static void CopyPackages()
    {
        string src = Path.Combine(RepoRoot, "experiments");
        string dst = Path.GetFullPath(StreamingDir);
        if (Directory.Exists(dst)) Directory.Delete(dst, true);
        var muc = new System.Collections.Generic.List<string>();
        foreach (var dir in Directory.GetDirectories(src).OrderBy(d => d))
        {
            string json = Path.Combine(dir, "experiment.json");
            if (!File.Exists(json)) continue;
            string id = Path.GetFileName(dir);
            var goi = JsonUtility.FromJson<GoiThiNghiem>(File.ReadAllText(json));
            var rels = new List<string> { "experiment.json", "media/thumb.png", goi.scene?.staticModel, goi.DuongDanVideo5Goc };
            if (goi.objects != null)
                foreach (var obj in goi.objects)
                    if (!string.IsNullOrEmpty(obj?.track)) rels.Add(obj.track);
            foreach (var rel in rels.Where(s => !string.IsNullOrEmpty(s)).Distinct())
            {
                if (!File.Exists(Path.Combine(dir, rel))) continue;
                string to = Path.Combine(dst, id, rel);
                Directory.CreateDirectory(Path.GetDirectoryName(to));
                File.Copy(Path.Combine(dir, rel), to, true);
            }
            if (goi.CoMoHinh && File.Exists(Path.Combine(dir, goi.scene.staticModel)))
            {
                string model = Path.GetFullPath(Path.Combine(ModelsDir, id, "scene.glb"));
                Directory.CreateDirectory(Path.GetDirectoryName(model));
                File.Copy(Path.Combine(dir, goi.scene.staticModel), model, true);
            }
            muc.Add($"    {{ \"id\": \"{id}\", \"title\": \"{goi.title}\", \"version\": \"{goi.version}\", \"path\": \"{id}/\" }}");
        }
        File.WriteAllText(Path.Combine(dst, "catalog.json"),
            "{\n  \"catalogVersion\": 1,\n  \"updatedAt\": \"" + DateTime.Now.ToString("yyyy-MM-dd") + "\",\n  \"experiments\": [\n" +
            string.Join(",\n", muc) + "\n  ]\n}\n");
        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
        Debug.Log($"ARLAB goi: chep {muc.Count} goi vao {StreamingDir}");
    }

    // glTFast tạo vật liệu lúc chạy bằng shader graph của nó; shader và biến thể phải có sẵn trong build.
    // Cách của tài liệu glTFast: để vật liệu mẫu (cùng shader, cùng keyword) trong thư mục Resources.
    // shortcut: chỉ phủ các tổ hợp vật liệu của gói đóng sẵn; khi tải gói mới từ mạng cần ShaderVariantCollection đầy đủ hơn.
    static void KeepGltfShaderVariants()
    {
        if (AssetDatabase.IsValidFolder(VariantDir)) AssetDatabase.DeleteAsset(VariantDir);
        EnsureFolder(VariantDir);
        int n = 0;
        foreach (var glb in Directory.GetFiles(ModelsDir, "scene.glb", SearchOption.AllDirectories))
        {
            string path = glb.Replace('\\', '/');
            string id = Path.GetFileName(Path.GetDirectoryName(path));
            foreach (var m in AssetDatabase.LoadAllAssetsAtPath(path).OfType<Material>())
            {
                var mau = new Material(m);
                foreach (var tex in mau.GetTexturePropertyNames()) mau.SetTexture(tex, null);   // giữ keyword, bỏ ảnh cho nhẹ APK
                AssetDatabase.CreateAsset(mau, $"{VariantDir}/{id}_{m.name}.mat");
                n++;
            }
        }
        if (n == 0) throw new Exception("Khong lay duoc vat lieu glTFast nao tu " + ModelsDir);
        AssetDatabase.SaveAssets();
        Debug.Log($"ARLAB shader: {n} vat lieu mau trong {VariantDir}");
    }

    // ------------------------------------------------------------------ Giao diện (UI Toolkit)
    static PanelSettings CreatePanelSettings()
    {
        var ps = AssetDatabase.LoadAssetAtPath<PanelSettings>(PanelSettingsPath);
        if (ps == null)
        {
            ps = ScriptableObject.CreateInstance<PanelSettings>();
            AssetDatabase.CreateAsset(ps, PanelSettingsPath);
        }
        ps.themeStyleSheet = AssetDatabase.LoadAssetAtPath<ThemeStyleSheet>(UiDir + "/ARLab.tss")
                             ?? throw new Exception("Khong nap duoc " + UiDir + "/ARLab.tss");
        ps.scaleMode = PanelScaleMode.ScaleWithScreenSize;
        ps.referenceResolution = new Vector2Int(390, 844);   // khung mockup
        ps.screenMatchMode = PanelScreenMatchMode.MatchWidthOrHeight;
        ps.match = 0f;
        EditorUtility.SetDirty(ps);
        AssetDatabase.SaveAssets();
        return ps;
    }

    // ------------------------------------------------------------------ Cảnh
    static void BuildScene()
    {
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        // Nạp asset SAU NewScene: mở cảnh mới (Single) gỡ các asset đang không được tham chiếu,
        // PanelSettings nạp trước đó bị huỷ → cảnh lưu m_PanelSettings = 0 → app không vẽ UI (màn đen, 16/11).
        var uxml = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>(UiDir + "/ARLab.uxml")
                   ?? throw new Exception("Khong nap duoc " + UiDir + "/ARLab.uxml");
        var panel = CreatePanelSettings();

        var lightGO = new GameObject("Den chieu sang");
        var light = lightGO.AddComponent<Light>();
        light.type = LightType.Directional;
        light.intensity = 1.2f;
        light.shadows = LightShadows.Soft;
        lightGO.transform.rotation = Quaternion.Euler(50f, -30f, 0f);

        // Camera thường để xem 3D: không phải camera của máy, không cần XR.
        var camGO = new GameObject("Camera Xem3D") { tag = "MainCamera" };
        var cam = camGO.AddComponent<Camera>();
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color32(0x16, 0x1B, 0x23, 0xFF);
        var xem = camGO.AddComponent<XemMoHinh3D>();

        var gocMoHinh = new GameObject("MoHinh").transform;

        var uiGO = new GameObject("Giao dien");
        var doc = uiGO.AddComponent<UIDocument>();
        doc.panelSettings = panel;
        doc.visualTreeAsset = uxml;
        var app = uiGO.AddComponent<AppARLab>();
        app.giaoDien = doc;
        app.xem3D = xem;
        app.gocMoHinh = gocMoHinh;

        var phien = uiGO.AddComponent<PhienAR>();
        phien.mauKhungAR = CreateKhungARPrefab();
        phien.cameraXem = camGO;
        var manAR = uiGO.AddComponent<ManHinhAR>();
        manAR.phien = phien;
        manAR.vatLieuVong = CreateVongMaterial();
        manAR.den = light;
        manAR.shaderChu = Shader.Find("ARLab/ChuPhang") ?? throw new Exception("Khong tim thay shader ARLab/ChuPhang");
        manAR.phongChu = AssetDatabase.LoadAssetAtPath<Font>(UiDir + "/Fonts/BeVietnamPro-Regular.ttf") ?? throw new Exception("Khong tim thay font BeVietnamPro");
        app.shaderKinh = Shader.Find("ARLab/KinhKhucXa") ?? throw new Exception("Khong tim thay shader ARLab/KinhKhucXa");
        app.vatLieuBong = CreateBongMaterial();
        app.manAR = manAR;
        app.lopVideo = uiGO.AddComponent<LopVideo>();
        app.manVideo5 = uiGO.AddComponent<ManHinhVideo5Goc>();
        var videoLuoi = uiGO.AddComponent<TrinhPhatVideoLuoi>();
        videoLuoi.vatLieuCatO = CreateCatOMaterial();
        app.videoLuoi = videoLuoi;
        app.lopVideo.videoLuoi = videoLuoi;
        var moPhong = uiGO.AddComponent<MoPhongThiNghiem>();
        moPhong.phongChu = manAR.phongChu;
        moPhong.vatLieuVector = manAR.vatLieuVong;
        app.moPhong = moPhong;
        manAR.moPhong = moPhong;
        manAR.lopVideo = app.lopVideo;

        EnsureFolder("Assets/Scenes");
        EditorSceneManager.SaveScene(scene, ScenePath);
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };

        var names = string.Join(", ", scene.GetRootGameObjects().Select(g => g.name));
        Debug.Log($"ARLAB scene: {ScenePath} [{names}]");
        if (!File.ReadAllText(ScenePath).Contains("m_PanelSettings: {fileID: 11400000"))
            throw new Exception("Canh luu ra UIDocument khong co PanelSettings (app se man den)");
    }

    // ------------------------------------------------------------------ Tự kiểm tra (chạy nền)
    // Unity.exe -batchmode -projectPath unity/ARLab -executeMethod ARLabSetup.KiemTra -logFile work/logs/...
    // Chạy đúng lớp nạp gói của app: đọc catalog, ảnh, nạp GLB bằng glTFast. Tìm dòng ARLAB_KIEMTRA trong log.
    public static void KiemTra()
    {
        CopyPackages();
        ChayKiemTra();   // không thoát ở đây: Editor tiếp tục chạy để các tác vụ bất đồng bộ xong
    }

    static async void ChayKiemTra()
    {
        int loi = 0;
        void Sai(string s) { loi++; Debug.LogError("ARLAB_KIEMTRA sai: " + s); }
        try
        {
            var ds = await KhoGoi.NapDanhMuc();
            Debug.Log("ARLAB_KIEMTRA danh muc: " + string.Join(", ", ds.Select(g => $"{g.id} ({g.title}, mo hinh {g.CoMoHinh})")));
            if (ds.Count(g => g.CoMoHinh) < 2) Sai("can it nhat 2 goi co mo hinh");
            foreach (var g in ds)
            {
                var anh = await KhoGoi.NapAnh(g);
                if (g.CoMoHinh && anh == null) Sai(g.id + ": khong co anh thumb");
                if (!g.CoMoHinh) continue;

                var hop = new GameObject("KiemTra_" + g.id);
                var imp = await KhoGoi.NapMoHinh(g, hop.transform, new GLTFast.UninterruptedDeferAgent());
                var b = KhoGoi.HopBao(hop.transform);
                var nut = hop.GetComponentsInChildren<Transform>().Select(t => t.name).ToList();
                var bp = BangTenBoPhan.LietKe(hop.transform).Select(x => x.ten);
                Debug.Log($"ARLAB_KIEMTRA {g.id}: anh {anh?.width}x{anh?.height}, cao {b.size.y * 100f:0.0} cm, " +
                          $"{hop.GetComponentsInChildren<Renderer>().Length} renderer, bo phan [{string.Join("; ", bp)}]");
                if (b.size.y < 0.05f || b.size.y > 0.5f) Sai($"{g.id}: chieu cao {b.size.y} m bat thuong");
                if (g.id == "thau-kinh-f200" && (g.thauKinh == null || Mathf.Abs(g.thauKinh.f_m - 0.2f) > 1e-4f))
                    Sai("thau-kinh-f200: khong doc duoc f = 0,2 m tu extras cua nut ThauKinh");
                if (g.id == "thau-kinh-f200" && !(nut.Contains("DeKep") && nut.Contains("ThauKinh") && nut.Contains("TamQuang")))
                    Sai("thau-kinh-f200: thieu nut DeKep / ThauKinh / TamQuang");
                if (g.id == "boyle" && (g.thongSoBoyle == null || !(nut.Contains("CumBoyle") && nut.Contains("KimApKe") && nut.Contains("MucNuocTrai") && nut.Contains("MucNuocPhai") && nut.Contains("BanhDa"))))
                    Sai("boyle: thieu thongSoBoyle hoac nut CumBoyle / KimApKe / MucNuocTrai / MucNuocPhai / BanhDa");
                if (g.id == "ostet" && (g.thongSoOstet == null || !(nut.Contains("KhungDayLaBan") && nut.Contains("KimLaBan") && nut.Contains("ManHinhLED") && nut.Contains("ConChay"))))
                    Sai("ostet: thieu thongSoOstet hoac nut KhungDayLaBan / KimLaBan / ManHinhLED / ConChay");
                if (hop.GetComponentsInChildren<Renderer>().Any(r => r.sharedMaterials.Any(m => m == null || m.shader == null)))
                    Sai(g.id + ": co renderer thieu vat lieu");
                imp.Dispose();
                Object.DestroyImmediate(hop);
            }
        }
        catch (Exception e) { Sai(e.ToString()); }
        Debug.Log(loi == 0 ? "ARLAB_KIEMTRA OK" : $"ARLAB_KIEMTRA LOI {loi}");
        EditorApplication.Exit(loi == 0 ? 0 : 1);
    }

    // ------------------------------------------------------------------ Khung AR (prefab, PhienAR tạo khi vào màn AR)
    const string KhungARPath = "Assets/Prefabs/KhungAR.prefab";
    const string VongMatPath = "Assets/Materials/VongNgam.mat";
    const string CatOMatPath = "Assets/Materials/CatO5Goc.mat";

    static Material CreateCatOMaterial()
    {
        EnsureFolder("Assets/Materials");
        var mat = AssetDatabase.LoadAssetAtPath<Material>(CatOMatPath);
        var sh = Shader.Find("ARLab/CatO5Goc") ?? throw new Exception("Khong tim thay shader ARLab/CatO5Goc");
        if (mat == null)
        {
            mat = new Material(sh);
            AssetDatabase.CreateAsset(mat, CatOMatPath);
        }
        else if (mat.shader != sh)
        {
            mat.shader = sh;
            EditorUtility.SetDirty(mat);
        }
        return mat;
    }

    static GameObject CreateKhungARPrefab()
    {
        EnsureFolder("Assets/Prefabs");
        var root = new GameObject("KhungAR");

        var sessionGO = new GameObject("AR Session");
        sessionGO.transform.SetParent(root.transform, false);
        sessionGO.AddComponent<ARSession>();
        sessionGO.AddComponent<ARInputManager>();

        var originGO = new GameObject("XR Origin");
        originGO.transform.SetParent(root.transform, false);
        var origin = originGO.AddComponent<XROrigin>();
        var offset = new GameObject("Camera Offset");
        offset.transform.SetParent(originGO.transform, false);
        var camGO = new GameObject("AR Camera") { tag = "MainCamera" };
        camGO.transform.SetParent(offset.transform, false);
        var cam = camGO.AddComponent<Camera>();
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = Color.black;
        cam.nearClipPlane = 0.03f;
        cam.farClipPlane = 30f;
        camGO.AddComponent<ARCameraManager>();
        camGO.AddComponent<ARCameraBackground>();
        var tpd = camGO.AddComponent<InputTrackedPoseDriver>();
        var pos = new InputAction("Vi tri", InputActionType.Value, expectedControlType: "Vector3");
        pos.AddBinding("<XRHMD>/centerEyePosition");
        pos.AddBinding("<HandheldARInputDevice>/devicePosition");
        var rot = new InputAction("Huong", InputActionType.Value, expectedControlType: "Quaternion");
        rot.AddBinding("<XRHMD>/centerEyeRotation");
        rot.AddBinding("<HandheldARInputDevice>/deviceRotation");
        tpd.positionInput = new InputActionProperty(pos);
        tpd.rotationInput = new InputActionProperty(rot);
        origin.Camera = cam;
        origin.CameraFloorOffsetObject = offset;

        var planeManager = originGO.AddComponent<ARPlaneManager>();
        planeManager.planePrefab = CreatePlanePrefab();
        planeManager.requestedDetectionMode = PlaneDetectionMode.Horizontal;
        originGO.AddComponent<ARRaycastManager>();
        originGO.AddComponent<ARAnchorManager>();

        var prefab = PrefabUtility.SaveAsPrefabAsset(root, KhungARPath);
        Object.DestroyImmediate(root);
        return prefab;
    }

    static Material CreateBongMaterial()
    {
        const string path = "Assets/Materials/BongDo.mat";
        var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat != null) return mat;
        mat = new Material(Shader.Find("ARLab/BongDo") ?? throw new Exception("Khong tim thay shader ARLab/BongDo"));
        AssetDatabase.CreateAsset(mat, path);
        return mat;
    }

    static Material CreateVongMaterial()
    {
        var mat = AssetDatabase.LoadAssetAtPath<Material>(VongMatPath);
        if (mat != null) return mat;
        var shader = Shader.Find("Universal Render Pipeline/Unlit") ?? throw new Exception("Khong tim thay shader URP Unlit");
        mat = new Material(shader);
        mat.SetColor("_BaseColor", new Color32(0x4C, 0xC3, 0xFF, 0xFF));   // xanh lơ của mockup
        AssetDatabase.CreateAsset(mat, VongMatPath);
        return mat;
    }

    // ------------------------------------------------------------------ Tự kiểm tra AR (Play Mode + XR Simulation)
    // Unity.exe -batchmode -projectPath unity/ARLab -executeMethod ARLabSetup.KiemTraAR -logFile work/logs/...
    // Mở cảnh, vào Play Mode, kiểm tra: mở app không nạp XR; vào màn AR thì nạp, rời thì gỡ (2 lượt).
    const string CoKiemTraAR = "ARLAB_KIEMTRA_AR";

    public static void KiemTraAR()
    {
        Setup();
        EditorSceneManager.OpenScene(ScenePath);
        SessionState.SetBool(CoKiemTraAR, true);
        EditorApplication.playModeStateChanged += KhiVaoPlay;   // dự án tắt Reload Domain: không có nạp lại
        EditorApplication.EnterPlaymode();
    }

    [InitializeOnLoadMethod]   // phòng khi bật lại Reload Domain: đăng ký lại sau lúc nạp lại mã
    static void TheoDoiKiemTraAR()
    {
        if (SessionState.GetBool(CoKiemTraAR, false)) EditorApplication.playModeStateChanged += KhiVaoPlay;
    }

    static void KhiVaoPlay(PlayModeStateChange s)
    {
        if (s != PlayModeStateChange.EnteredPlayMode || !SessionState.GetBool(CoKiemTraAR, false)) return;
        SessionState.SetBool(CoKiemTraAR, false);
        EditorApplication.playModeStateChanged -= KhiVaoPlay;
        ChayKiemTraAR();
    }

    static async void ChayKiemTraAR()
    {
        int loi = 0;
        void Sai(string s) { loi++; Debug.LogError("ARLAB_KIEMTRA_AR sai: " + s); }
        static XRManagerSettings QuanLy() => XRGeneralSettings.Instance != null ? XRGeneralSettings.Instance.Manager : null;
        try
        {
            await Awaitable.WaitForSecondsAsync(2f);
            var m = QuanLy();
            if (m == null) throw new Exception("khong co XRGeneralSettings cho Editor (Standalone)");
            if (m.activeLoader != null) Sai("mo app da nap XR: " + m.activeLoader.name);
            if (Object.FindAnyObjectByType<ARSession>() != null) Sai("mo app da co ARSession trong canh");
            Debug.Log("ARLAB_KIEMTRA_AR mo app: XR chua nap, khong co ARSession");

            var man = Object.FindAnyObjectByType<ManHinhAR>();
            var phien = Object.FindAnyObjectByType<PhienAR>();
            for (int lan = 1; lan <= 2; lan++)
            {
                var gia = new GameObject("MoHinhGia").transform;
                man.Mo(new GoiThiNghiem { id = "thu", title = "Thử" }, gia, 0.151f);
                float t0 = Time.realtimeSinceStartup;
                while (!phien.DangChay && phien.Loi == null && Time.realtimeSinceStartup - t0 < 30f)
                    await Awaitable.NextFrameAsync();
                if (!phien.DangChay) { Sai($"lan {lan}: khong bat duoc AR ({phien.Loi ?? "qua 30 s"})"); break; }

                await Awaitable.WaitForSecondsAsync(5f);
                int matPhang = Object.FindAnyObjectByType<UnityEngine.XR.ARFoundation.ARPlaneManager>()?.trackables.count ?? -1;
                Debug.Log($"ARLAB_KIEMTRA_AR lan {lan}: loader {QuanLy().activeLoader?.name}, ARSession.state {ARSession.state}, " +
                          $"{matPhang} mat phang, camera xem 3D {(phien.cameraXem.activeSelf ? "BAT" : "tat")}");
                if (phien.cameraXem.activeSelf) Sai("camera xem 3D van bat khi o man AR");

                man.Dong();
                await Awaitable.WaitForSecondsAsync(1f);
                if (QuanLy().activeLoader != null) Sai($"lan {lan}: roi man AR nhung XR van nap");
                if (Object.FindAnyObjectByType<ARSession>() != null) Sai($"lan {lan}: roi man AR nhung van con ARSession");
                if (!phien.cameraXem.activeSelf) Sai($"lan {lan}: camera xem 3D khong bat lai");
                Debug.Log($"ARLAB_KIEMTRA_AR lan {lan}: roi man AR -> XR da go");
                Object.Destroy(gia.gameObject);
            }
        }
        catch (Exception e) { Sai(e.ToString()); }
        Debug.Log(loi == 0 ? "ARLAB_KIEMTRA_AR OK" : $"ARLAB_KIEMTRA_AR LOI {loi}");
        EditorApplication.Exit(loi == 0 ? 0 : 1);
    }

    // ------------------------------------------------------------------ Chụp giao diện (Play Mode → PNG trong work/logs)
    // Unity.exe -batchmode -projectPath unity/ARLab -executeMethod ARLabSetup.ChupGiaoDien -logFile work/logs/...
    const string CoChup = "ARLAB_CHUP";

    public static void ChupGiaoDien()
    {
        Setup();
        EditorSceneManager.OpenScene(ScenePath);
        SessionState.SetBool(CoChup, true);
        EditorApplication.playModeStateChanged += KhiVaoPlayChup;
        EditorApplication.EnterPlaymode();
    }

    static void KhiVaoPlayChup(PlayModeStateChange s)
    {
        if (s != PlayModeStateChange.EnteredPlayMode || !SessionState.GetBool(CoChup, false)) return;
        SessionState.SetBool(CoChup, false);
        EditorApplication.playModeStateChanged -= KhiVaoPlayChup;
        ChayChup();
    }

    static async void ChayChup()
    {
        int code = 1;
        var doc = Object.FindAnyObjectByType<UIDocument>();
        var rt = new RenderTexture(780, 1688, 24);
        try
        {
            var app = Object.FindAnyObjectByType<AppARLab>();
            var cam = Object.FindAnyObjectByType<XemMoHinh3D>().GetComponent<Camera>();
            cam.targetTexture = rt;
            doc.panelSettings.targetTexture = rt;
            await Awaitable.WaitForSecondsAsync(4f);
            MoTaGiaoDien(doc.rootVisualElement, "thu vien");
            LuuAnh(rt, "18-chup-thu-vien.png");

            {
                const BindingFlags an0 = BindingFlags.NonPublic | BindingFlags.Instance;
                // Dải "Có bản mới": app.json giả (mã cao hơn bản đang chạy) trên máy chủ giả file://
                string thuApp = Path.Combine(RepoRoot, "work", "thu-app-json");
                Directory.CreateDirectory(thuApp);
                int maKe = BanApp.MaDangChay() + 1;
                File.WriteAllText(Path.Combine(thuApp, "app.json"),
                    $"{{\"phienBan\":\"0.5.1\",\"maPhienBan\":{maKe},\"toiThieu\":3,\"url\":\"https://github.com/ArisuTsuberuku/AR-Experiment/releases\",\"ghiChu\":\"thử\"}}");
                string mayChuCu = KhoGoi.MayChu;
                KhoGoi.MayChu = KhoGoi.DuongDanThanhUrl(thuApp);
                typeof(AppARLab).GetMethod("KiemBanMoi", an0).Invoke(app, null);
                await Awaitable.WaitForSecondsAsync(1.5f);
                KhoGoi.MayChu = mayChuCu;
                bool hienDai = !doc.rootVisualElement.Q("daiBanMoi").ClassListContains("an");
                Debug.Log($"ARLAB_CHUP ban moi: dai {(hienDai ? "HIEN" : "khong hien")}, '{doc.rootVisualElement.Q<Label>("chuBanMoi").text}'");
                if (!hienDai) throw new Exception("app.json ma 5 nhung khong hien dai Co ban moi");
                LuuAnh(rt, "22-chup-ban-moi.png");
                doc.rootVisualElement.Q("daiBanMoi").AddToClassList("an");

                // Tab Đã tải: Tải tất cả / Xoá bộ nhớ đệm / Gửi nhật ký
                typeof(AppARLab).GetField("chiDaTai", an0).SetValue(app, true);
                typeof(AppARLab).GetMethod("VeThuVien", an0).Invoke(app, null);
                await Awaitable.WaitForSecondsAsync(0.5f);
                MoTaGiaoDien(doc.rootVisualElement, "da tai");
                LuuAnh(rt, "22-chup-da-tai.png");
                typeof(AppARLab).GetField("chiDaTai", an0).SetValue(app, false);
                typeof(AppARLab).GetMethod("VeThuVien", an0).Invoke(app, null);
            }

            var goi = (System.Collections.IList)typeof(AppARLab).GetField("goi", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(app);
            if (goi.Count > 0)
            {
                typeof(AppARLab).GetMethod("MoChiTiet", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(app, new[] { goi[0] });
                await Awaitable.WaitForSecondsAsync(5f);
                MoTaGiaoDien(doc.rootVisualElement, "chi tiet");
                LuuAnh(rt, "18-chup-chi-tiet.png");

                // Màn Video 5 góc: 1 ô đúng (✓), 1 ô sai (✗), 3 ô trống
                var manV = app.manVideo5;
                manV.Mo((GoiThiNghiem)goi[0], null);
                doc.rootVisualElement.Q<TextField>("oLink_truoc").value = "https://youtu.be/AAAAAAAAAA1?si=abc";
                doc.rootVisualElement.Q<TextField>("oLink_trai").value = "https://vimeo.com/123456";
                foreach (var k in new[] { "phai", "sau", "tren" }) doc.rootVisualElement.Q<TextField>("oLink_" + k).value = "";
                await Awaitable.WaitForSecondsAsync(0.5f);
                MoTaGiaoDien(doc.rootVisualElement, "video 5 goc");
                LuuAnh(rt, "20-chup-video5.png");
                manV.Dong();
            }

            // Thấu kính: màn chi tiết, rồi màn AR (XR Simulation), mô hình đặt trước camera
            object tk = null;
            foreach (var x in goi) if (((GoiThiNghiem)x).id == "thau-kinh-f200") tk = x;
            if (tk != null)
            {
                const BindingFlags an = BindingFlags.NonPublic | BindingFlags.Instance;
                KhoVideo5Goc.Ghi(((GoiThiNghiem)tk).id, MaThu);   // để màn Xem 3D và AR có khung video
                typeof(AppARLab).GetMethod("MoChiTiet", an).Invoke(app, new[] { tk });
                await Awaitable.WaitForSecondsAsync(5f);
                LuuAnh(rt, "18-chup-thau-kinh.png");
                Debug.Log($"ARLAB_CHUP video xem 3D: hien {app.lopVideo.DangHien}, chieu {app.lopVideo.GocChieu}, chu '{app.lopVideo.ChuTrangThai}'");
                // Kiểm chứng khúc xạ: tấm hình mẫu sau kính (trái đỏ, phải xanh dương, dải trên xanh lá)
                var camXem = Object.FindAnyObjectByType<XemMoHinh3D>().transform;
                var tam = GameObject.Find("TamQuang").transform;
                var mau = TaoHinhMau(camXem, tam);
                // d < f: ảnh cùng chiều (đỏ bên trái quang tâm); d > f: ảnh ngược chiều (đỏ sang phải)
                foreach (var (d, ten, doBenTrai) in new[] { (0.1f, "18-chup-kinh-d010.png", true), (0.6f, "18-chup-kinh-d060.png", false) })
                {
                    mau.position = tam.position + (tam.position - camXem.position).normalized * d;
                    ThauKinhKhucXa.KhoangCachNen = d;
                    await Awaitable.WaitForSecondsAsync(0.5f);
                    var anh = LuuAnh(rt, ten);
                    Vector3 c = camXem.GetComponent<Camera>().WorldToScreenPoint(tam.position);
                    Color trai = anh.GetPixel((int)c.x - 12, (int)c.y), phai = anh.GetPixel((int)c.x + 12, (int)c.y);
                    bool dung = doBenTrai ? trai.r > trai.b && phai.b > phai.r : trai.b > trai.r && phai.r > phai.b;
                    Debug.Log($"ARLAB_CHUP khuc xa d = {d} m: trai {trai}, phai {phai} -> {(dung ? "DUNG" : "SAI")} ({(doBenTrai ? "cung chieu" : "nguoc chieu")})");
                    if (!dung) throw new Exception($"kinh khuc xa sai chieu anh o d = {d} m");
                }
                Object.Destroy(mau.gameObject);
                ThauKinhKhucXa.KhoangCachNen = ThauKinhKhucXa.NenMacDinh;

                typeof(AppARLab).GetMethod("VaoAR", an).Invoke(app, null);
                var phien = Object.FindAnyObjectByType<PhienAR>();
                float t0 = Time.realtimeSinceStartup;
                while (!phien.DangChay && Time.realtimeSinceStartup - t0 < 30f) await Awaitable.NextFrameAsync();
                if (!phien.DangChay) throw new Exception("khong bat duoc AR: " + phien.Loi);
                await Awaitable.WaitForSecondsAsync(3f);
                Camera.main.targetTexture = rt;
                var man = Object.FindAnyObjectByType<ManHinhAR>();
                man.DatDeKiemTra(0.35f, 0.12f);
                await Awaitable.WaitForSecondsAsync(3f);
                Debug.Log($"ARLAB_CHUP ar: kinh = {Object.FindAnyObjectByType<ThauKinhKhucXa>() != null}, nen sau kinh = {ThauKinhKhucXa.KhoangCachNen} m");
                LuuAnh(rt, "18-chup-ar-thau-kinh.png");
                typeof(ManHinhAR).GetMethod("TachRoi", an).Invoke(man, null);   // chú thích + vòng phương hướng đã bật sẵn khi đặt
                await Awaitable.WaitForSecondsAsync(1.5f);
                LuuAnh(rt, "18-chup-ar-tach-roi.png");
                typeof(ManHinhAR).GetMethod("HienThongTin", an).Invoke(man, null);
                await Awaitable.WaitForSecondsAsync(0.5f);
                LuuAnh(rt, "22-chup-thong-tin.png");
                Debug.Log("ARLAB_CHUP thong tin: '" + doc.rootVisualElement.Q<Label>("noiDungBang").text.Replace('\n', '|') + "'");
                Debug.Log("ARLAB_CHUP nhan: " + string.Join("; ", doc.rootVisualElement.Query<Label>(className: "nhan-bo-phan").ToList()
                    .Select(l => $"{l.text}@{l.resolvedStyle.left:0},{l.resolvedStyle.top:0} {l.resolvedStyle.width:0}x{l.resolvedStyle.height:0} hien={l.resolvedStyle.display}")));
                man.Dong();
                await Awaitable.WaitForSecondsAsync(1.5f);
            }

            foreach (var eid in new[] { "boyle", "ostet" })
            {
                const BindingFlags an = BindingFlags.NonPublic | BindingFlags.Instance;
                var eg = goi.Cast<GoiThiNghiem>().FirstOrDefault(x => x.id == eid);
                if (eg == null) continue;
                cam.targetTexture = rt;
                KhoVideo5Goc.Xoa(eg.id);
                typeof(AppARLab).GetMethod("MoChiTiet", an).Invoke(app, new object[] { eg });
                await Awaitable.WaitForSecondsAsync(3.5f);
                LuuAnh(rt, $"23-chup-{eid}-3d.png");

                // Khung video góc (mặc định tắt) bật bằng nút Video: chụp kiểu mới
                if (app.lopVideo.DangHien) throw new Exception("khung video tu mo khi vao chi tiet " + eid);
                if (doc.rootVisualElement.Q<Button>("nutVideo3D") == null) throw new Exception("thieu nut Video o Xem 3D");
                app.lopVideo.BatTat();   // cùng việc nút Video làm
                await Awaitable.WaitForSecondsAsync(1.5f);
                MoTaGiaoDien(doc.rootVisualElement, eid + " video goc");
                LuuAnh(rt, $"23-chup-{eid}-video-goc.png");
                app.lopVideo.Hien(false);

                // Ghép AR ở Xem 3D, camera ảo đặt ở góc Trước: màn chiếu phải che khít mô hình
                var xem3 = Object.FindAnyObjectByType<XemMoHinh3D>();
                typeof(XemMoHinh3D).GetField("yaw", an).SetValue(xem3, 180f);   // yaw 180 = góc Trước (yaw 0 = Sau)
                typeof(XemMoHinh3D).GetMethod("DatCamera", an).Invoke(xem3, null);
                app.moPhong.BatTatGhepAR(true);
                await Awaitable.WaitForSecondsAsync(1.5f);
                var mc = GameObject.Find("ManChieuAR");
                var camX = xem3.GetComponent<Camera>();
                Debug.Log($"ARLAB_CHUP {eid} ghep AR: goc {app.moPhong.LayGocHienTai?.Invoke()}, man chieu " +
                    (mc == null ? "KHONG CO" : $"hien {mc.activeInHierarchy}, vi tri {mc.transform.position}, co {mc.transform.lossyScale}, " +
                    $"man hinh {camX.WorldToViewportPoint(mc.transform.position)}, camera {camX.transform.position}, queue {mc.GetComponent<Renderer>().sharedMaterial.renderQueue}"));
                LuuAnh(rt, $"23-chup-{eid}-ghep-truoc.png");

                // Góc Trên: camera nhìn xuống (pitch lớn)
                var pitchF = typeof(XemMoHinh3D).GetField("pitch", an);
                object pitchCu = pitchF.GetValue(xem3);
                pitchF.SetValue(xem3, 85f);
                typeof(XemMoHinh3D).GetMethod("DatCamera", an).Invoke(xem3, null);
                await Awaitable.WaitForSecondsAsync(1.5f);
                Debug.Log($"ARLAB_CHUP {eid} ghep AR tren: goc {app.moPhong.LayGocHienTai?.Invoke()}, man chieu co {GameObject.Find("ManChieuAR")?.transform.lossyScale}");
                LuuAnh(rt, $"23-chup-{eid}-ghep-tren.png");
                pitchF.SetValue(xem3, pitchCu);
                typeof(XemMoHinh3D).GetMethod("DatCamera", an).Invoke(xem3, null);
                app.moPhong.BatTatGhepAR(false);

                app.moPhong.BatTatBang(true);
                app.moPhong.DatCheDoTuongTac(true);
                app.moPhong.BatTatGhepAR(true);
                await Awaitable.WaitForSecondsAsync(0.8f);
                LuuAnh(rt, $"23-chup-{eid}-tuong-tac.png");
                {
                    var bangTN = doc.rootVisualElement.Q("bangThiNghiem");
                    var sv = doc.rootVisualElement.Q<ScrollView>("noiDungThiNghiem");
                    Debug.Log($"ARLAB_CHUP {eid} bang TN: bang {bangTN.layout}, scroll {sv?.layout} mode {sv?.mode}, viewport {sv?.contentViewport.layout} overflow {sv?.contentViewport.style.overflow.value}, noi dung {sv?.contentContainer.layout}, so con {sv?.contentContainer.childCount}");
                }
                app.moPhong.BatTatGhepAR(false);
                app.moPhong.BatTatBang(false);
            }
            code = 0;
        }
        catch (Exception e) { Debug.LogError("ARLAB_CHUP loi: " + e); }
        finally
        {
            if (doc != null && doc.panelSettings != null) doc.panelSettings.targetTexture = null;   // không để lại thay đổi trên asset
        }
        Debug.Log("ARLAB_CHUP xong " + code);
        EditorApplication.Exit(code);
    }

    // ------------------------------------------------------------------ Kiểm tải gói từ máy chủ (GĐ 5, không cần Play Mode)
    // Unity.exe -batchmode -projectPath unity/ARLab -executeMethod ARLabSetup.KiemTraTaiGoi -logFile work/logs/...
    // Máy chủ giả = thư mục file:// dựng từ firebase/public (chạy python tools/phat_hanh_goi.py trước); bộ nhớ đệm tạm trong work/.
    // A: máy mới, máy chủ có 2 gói → tải về và lưu. B: phát hành thêm 1 gói → app thấy, mở được, không build lại.
    // C: tăng phiên bản 1 gói → nhãn "Bản cập nhật". D: gói cần app mới hơn. E: mất mạng → dùng bản lưu. F: máy chủ Firebase thật.
    public static void KiemTraTaiGoi() => ChayKiemTraTaiGoi();

    static async void ChayKiemTraTaiGoi()
    {
        int loi = 0;
        void Sai(string s) { loi++; Debug.LogError("ARLAB_TAIGOI sai: " + s); }
        string mayChuCu = KhoGoi.MayChu, trongAppCu = KhoGoi.TrongApp, demCu = KhoGoi.ThuMucDem;
        string thu = Path.Combine(RepoRoot, "work", "thu-tai-goi");
        string mc = Path.Combine(thu, "may-chu");
        async Task<GoiThiNghiem> MoDuoc(List<GoiThiNghiem> ds, string id)
        {
            var g = ds.First(x => x.id == id);
            var hop = new GameObject("KiemTraTai_" + id);
            var imp = await KhoGoi.NapMoHinh(g, hop.transform, new GLTFast.UninterruptedDeferAgent());
            int soRenderer = hop.GetComponentsInChildren<Renderer>().Length;
            imp.Dispose();
            Object.DestroyImmediate(hop);
            if (soRenderer == 0) Sai($"{id}: nap mo hinh nhung khong co renderer");
            return g;
        }
        void GhiDanhMuc(params (string id, string version, string minApp)[] muc) =>
            File.WriteAllText(Path.Combine(mc, "catalog.json"), "{ \"catalogVersion\": 1, \"experiments\": [" +
                string.Join(",", muc.Select(m => $"{{ \"id\": \"{m.id}\", \"version\": \"{m.version}\", \"minAppVersion\": \"{m.minApp}\", \"path\": \"{m.id}/{m.version}/\" }}")) + "] }");
        string Mo(List<GoiThiNghiem> ds) => string.Join(", ", ds.Select(g => $"{g.id} {g.version} [{g.nhanMoi ?? (g.DaTai ? "da tai" : "-")}{(g.canAppMoi ? ", can app moi" : "")}]"));
        try
        {
            string pub = Path.Combine(RepoRoot, "firebase", "public");
            if (!File.Exists(Path.Combine(pub, "catalog.json"))) throw new Exception("chua co firebase/public: chay python tools/phat_hanh_goi.py");
            if (Directory.Exists(thu)) Directory.Delete(thu, true);
            foreach (var f in Directory.GetFiles(pub, "*", SearchOption.AllDirectories))
            {
                string to = Path.Combine(mc, Path.GetRelativePath(pub, f));
                Directory.CreateDirectory(Path.GetDirectoryName(to));
                File.Copy(f, to);
            }
            KhoGoi.MayChu = KhoGoi.DuongDanThanhUrl(mc);
            KhoGoi.TrongApp = KhoGoi.DuongDanThanhUrl(Path.Combine(thu, "khong-co-trong-app"));   // máy chưa có gói đóng sẵn
            KhoGoi.ThuMucDem = Path.Combine(thu, "bo-nho-dem");

            GhiDanhMuc(("den-soi-dot", "0.2.0", "0.1.0"), ("roi-tu-do", "0.0.0", "0.1.0"));
            var ds = await KhoGoi.NapDanhMuc();
            Debug.Log($"ARLAB_TAIGOI A may moi ({KhoGoi.NguonDanhMuc}): {Mo(ds)}");
            if (KhoGoi.NguonDanhMuc != KhoGoi.NguonMayChu || ds.Count != 2) Sai("A: khong doc duoc danh muc tu may chu");
            if (ds.First(g => g.id == "den-soi-dot").nhanMoi != "Mới") Sai("A: goi chua tai phai co nhan Moi");
            var den = await MoDuoc(ds, "den-soi-dot");
            if (!den.DaTai) Sai("A: tai mo hinh xong nhung chua luu trong may");

            GhiDanhMuc(("den-soi-dot", "0.2.0", "0.1.0"), ("roi-tu-do", "0.0.0", "0.1.0"), ("thau-kinh-f200", "0.1.0", "0.1.0"));
            ds = await KhoGoi.NapDanhMuc();
            Debug.Log($"ARLAB_TAIGOI B phat hanh them thau-kinh-f200: {Mo(ds)}");
            if (ds.Count != 3 || ds.First(g => g.id == "thau-kinh-f200").nhanMoi != "Mới" || ds.First(g => g.id == "den-soi-dot").nhanMoi != null)
                Sai("B: goi moi khong hien hoac nhan sai");
            var tk = await MoDuoc(ds, "thau-kinh-f200");
            if (tk.thauKinh == null || Mathf.Abs(tk.thauKinh.f_m - 0.2f) > 1e-4f) Sai("B: goi tai ve khong doc duoc f cua thau kinh");

            // C: tăng phiên bản đèn (thư mục mới, không ghi đè bản cũ)
            string cu = Path.Combine(mc, "den-soi-dot", "0.2.0"), moi = Path.Combine(mc, "den-soi-dot", "0.2.1");
            foreach (var f in Directory.GetFiles(cu, "*", SearchOption.AllDirectories))
            {
                string to = Path.Combine(moi, Path.GetRelativePath(cu, f));
                Directory.CreateDirectory(Path.GetDirectoryName(to));
                File.Copy(f, to);
            }
            string ej = Path.Combine(moi, "experiment.json");
            File.WriteAllText(ej, File.ReadAllText(ej).Replace("\"version\": \"0.2.0\"", "\"version\": \"0.2.1\""));
            // D: thấu kính cần app 9.0.0
            GhiDanhMuc(("den-soi-dot", "0.2.1", "0.1.0"), ("roi-tu-do", "0.0.0", "0.1.0"), ("thau-kinh-f200", "0.1.0", "9.0.0"));
            ds = await KhoGoi.NapDanhMuc();
            Debug.Log($"ARLAB_TAIGOI C+D den 0.2.1, thau kinh can app 9.0.0: {Mo(ds)}");
            var den2 = ds.First(g => g.id == "den-soi-dot");
            if (den2.version != "0.2.1" || den2.nhanMoi != "Bản cập nhật") Sai("C: phien ban moi khong co nhan Ban cap nhat");
            if (!ds.First(g => g.id == "thau-kinh-f200").canAppMoi) Sai("D: khong bao can cap nhat app");
            await MoDuoc(ds, "den-soi-dot");
            GhiDanhMuc(("den-soi-dot", "0.2.1", "0.1.0"), ("roi-tu-do", "0.0.0", "0.1.0"), ("thau-kinh-f200", "0.1.0", "0.1.0"));
            await KhoGoi.NapDanhMuc();   // lưu danh mục này để lần sau mất mạng dùng lại

            // E: mất mạng
            KhoGoi.MayChu = KhoGoi.DuongDanThanhUrl(Path.Combine(thu, "may-chu-tat"));
            ds = await KhoGoi.NapDanhMuc();
            Debug.Log($"ARLAB_TAIGOI E mat mang ({KhoGoi.NguonDanhMuc}): {Mo(ds)}");
            if (KhoGoi.NguonDanhMuc != KhoGoi.NguonDaLuu || ds.Count != 3) Sai("E: mat mang nhung khong dung danh muc da luu");
            await MoDuoc(ds, "den-soi-dot");
            await MoDuoc(ds, "thau-kinh-f200");

            // F: máy chủ Firebase thật, máy mới
            KhoGoi.MayChu = KhoGoi.MayChuMacDinh;
            KhoGoi.ThuMucDem = Path.Combine(thu, "bo-nho-dem-that");
            ds = await KhoGoi.NapDanhMuc();
            Debug.Log($"ARLAB_TAIGOI F {KhoGoi.MayChuMacDinh} ({KhoGoi.NguonDanhMuc}): {Mo(ds)}");
            if (KhoGoi.NguonDanhMuc != KhoGoi.NguonMayChu || ds.Count(g => g.CoMoHinh) < 2) Sai("F: khong tai duoc danh muc tu Firebase");
            foreach (var g in ds.Where(g => g.CoMoHinh)) { await KhoGoi.NapAnh(g); await MoDuoc(ds, g.id); }
            Debug.Log("ARLAB_TAIGOI F tep da luu: " + string.Join(", ", Directory.GetFiles(KhoGoi.ThuMucDem, "*", SearchOption.AllDirectories)
                .Select(f => Path.GetRelativePath(KhoGoi.ThuMucDem, f).Replace('\\', '/'))));
        }
        catch (Exception e) { Sai(e.ToString()); }
        finally
        {
            KhoGoi.MayChu = mayChuCu;
            KhoGoi.TrongApp = trongAppCu;
            KhoGoi.ThuMucDem = demCu;
        }
        Debug.Log(loi == 0 ? "ARLAB_TAIGOI OK" : $"ARLAB_TAIGOI LOI {loi}");
        EditorApplication.Exit(loi == 0 ? 0 : 1);
    }

    // ------------------------------------------------------------------ Kiểm góc nhìn (Play Mode + XR Simulation)
    // Unity.exe -batchmode -projectPath unity/ARLab -executeMethod ARLabSetup.KiemTraGocNhin -logFile work/logs/...
    // Đặt mô hình, tắt TrackedPoseDriver rồi tự đưa camera ra 5 góc: chip phải đúng, hướng neo không đổi;
    // dịch camera sang tay trái → "Trái"; chạm ngắn / kéo 1 ngón (Xoay tay tắt) không xoay, không dời; Dời chỗ giữ hướng.
    // Ảnh mỗi góc: work/logs/19-gocnhin-*.png. Tìm dòng ARLAB_GOCNHIN trong log.
    const string CoGocNhin = "ARLAB_GOCNHIN";

    public static void KiemTraGocNhin()
    {
        Setup();
        EditorSceneManager.OpenScene(ScenePath);
        SessionState.SetBool(CoGocNhin, true);
        EditorApplication.playModeStateChanged += KhiVaoPlayGocNhin;
        EditorApplication.EnterPlaymode();
    }

    static void KhiVaoPlayGocNhin(PlayModeStateChange s)
    {
        if (s != PlayModeStateChange.EnteredPlayMode || !SessionState.GetBool(CoGocNhin, false)) return;
        SessionState.SetBool(CoGocNhin, false);
        EditorApplication.playModeStateChanged -= KhiVaoPlayGocNhin;
        ChayKiemTraGocNhin();
    }

    static async void ChayKiemTraGocNhin()
    {
        int loi = 0;
        void Sai(string s) { loi++; Debug.LogError("ARLAB_GOCNHIN sai: " + s); }
        const BindingFlags an = BindingFlags.NonPublic | BindingFlags.Instance;
        var doc = Object.FindAnyObjectByType<UIDocument>();
        var rt = new RenderTexture(780, 1688, 24);
        try
        {
            var app = Object.FindAnyObjectByType<AppARLab>();
            await Awaitable.WaitForSecondsAsync(4f);
            var ds = (System.Collections.IList)typeof(AppARLab).GetField("goi", an).GetValue(app);
            GoiThiNghiem g = null;
            foreach (GoiThiNghiem x in ds) if (g == null && x.CoMoHinh) g = x;
            if (g == null) throw new Exception("khong co goi nao co mo hinh");
            typeof(AppARLab).GetMethod("MoChiTiet", an).Invoke(app, new object[] { g });
            await Awaitable.WaitForSecondsAsync(5f);
            typeof(AppARLab).GetMethod("VaoAR", an).Invoke(app, null);
            var phien = Object.FindAnyObjectByType<PhienAR>();
            float t0 = Time.realtimeSinceStartup;
            while (!phien.DangChay && Time.realtimeSinceStartup - t0 < 30f) await Awaitable.NextFrameAsync();
            if (!phien.DangChay) throw new Exception("khong bat duoc AR: " + phien.Loi);
            await Awaitable.WaitForSecondsAsync(3f);

            var man = Object.FindAnyObjectByType<ManHinhAR>();
            var cam = Camera.main.transform;
            Camera.main.targetTexture = rt;
            doc.panelSettings.targetTexture = rt;
            man.DatDeKiemTra(0.4f, 0.12f);
            await Awaitable.WaitForSecondsAsync(1f);
            cam.GetComponent<InputTrackedPoseDriver>().enabled = false;   // từ đây test tự đặt vị trí camera

            var neo = GameObject.Find("MoHinhNeo").transform;
            var pivot = GameObject.Find("XoayTiLe").transform;
            var chipGoc = doc.rootVisualElement.Q<Label>("chipGoc");
            Quaternion huong0 = neo.rotation;
            Vector3 viTri0 = neo.position;
            Debug.Log($"ARLAB_GOCNHIN goi {g.id}: neo {viTri0} huong {huong0.eulerAngles}, vong phuong huong {GameObject.Find("VongPhuongHuong")?.activeInHierarchy}, " +
                      $"ban kinh {GameObject.Find("Cung_truoc").GetComponent<LineRenderer>().GetPosition(8).magnitude * 100f:0.0} cm");

            // đặt camera theo phương vị az, nhìn vào tâm mô hình; dùng hệ của neo (không co giãn)
            async Awaitable DatCamera(float az, float ngang, float cao)
            {
                float a = az * Mathf.Deg2Rad;
                cam.position = neo.TransformPoint(new Vector3(Mathf.Sin(a) * ngang, cao, Mathf.Cos(a) * ngang));
                cam.LookAt(neo.position + Vector3.up * 0.05f);
                await Awaitable.NextFrameAsync();
                await Awaitable.NextFrameAsync();
            }

            foreach (var (key, az, ngang, cao) in new[] { ("truoc", 0f, 0.5f, 0.3f), ("trai", 90f, 0.5f, 0.3f), ("sau", 180f, 0.5f, 0.3f),
                                                          ("phai", 270f, 0.5f, 0.3f), ("tren", 30f, 0.15f, 0.9f) })
            {
                await DatCamera(az, ngang, cao);
                await Awaitable.WaitForSecondsAsync(0.3f);
                LuuAnh(rt, $"19-gocnhin-{key}.png");
                Debug.Log($"ARLAB_GOCNHIN {key}: chip '{chipGoc.text}', goc {man.GocHienTai}");
                if (man.GocHienTai != key || !chipGoc.text.Contains(GocNhin.Ten(key))) Sai($"camera o {key} nhung chip bao '{chipGoc.text}'");
            }

            // Kiểm dấu trái/phải: đứng trước, nhìn vào mô hình, dịch sang tay trái của camera
            await DatCamera(0f, 0.5f, 0.3f);
            cam.position -= cam.right * 0.9f;
            await Awaitable.NextFrameAsync();
            await Awaitable.NextFrameAsync();
            Debug.Log($"ARLAB_GOCNHIN dich sang tay trai camera: chip '{chipGoc.text}'");
            if (man.GocHienTai != "trai") Sai($"dich camera sang tay trai nhung chip bao '{chipGoc.text}' (sai dau trai/phai?)");

            if (Quaternion.Angle(huong0, neo.rotation) > 0.01f || Vector3.Distance(viTri0, neo.position) > 1e-4f)
                Sai($"neo doi khi di vong: {neo.position} {neo.rotation.eulerAngles}");

            // Chạm ngắn và kéo 1 ngón khi Xoay tay tắt: mô hình không xoay, không dời
            var vung = doc.rootVisualElement.Q("vungChamAR");
            Vector2 giua = vung.worldBound.center;
            void Gui(EventType loai, Vector2 p)
            {
                // panel vẽ vào RenderTexture: toạ độ sự kiện chính là toạ độ panel
                var su = new Event { type = loai, mousePosition = p, button = 0 };
                using EventBase e = loai == EventType.MouseDown ? PointerDownEvent.GetPooled(su)
                                  : loai == EventType.MouseDrag ? (EventBase)PointerMoveEvent.GetPooled(su)
                                  : PointerUpEvent.GetPooled(su);
                e.target = vung;
                vung.SendEvent(e);
            }
            async Awaitable Keo(float dx)
            {
                Gui(EventType.MouseDown, giua);
                await Awaitable.NextFrameAsync();
                if (dx != 0f)
                {
                    for (int i = 1; i <= 5; i++) { Gui(EventType.MouseDrag, giua + new Vector2(dx * i / 5f, 0f)); await Awaitable.NextFrameAsync(); }
                }
                Gui(EventType.MouseUp, giua + new Vector2(dx, 0f));
                await Awaitable.NextFrameAsync();
            }
            Quaternion xoay0 = pivot.localRotation;
            await DatCamera(180f, 0.5f, 0.3f);   // ra phía sau rồi chạm (lỗi cũ: mô hình quay mặt trước lại)
            await Keo(0f);
            await Keo(150f);
            bool dungYen = Quaternion.Angle(xoay0, pivot.localRotation) < 0.01f && Quaternion.Angle(huong0, neo.rotation) < 0.01f &&
                           Vector3.Distance(viTri0, neo.position) < 1e-4f;
            Debug.Log($"ARLAB_GOCNHIN cham ngan + keo 1 ngon (xoay tay tat): mo hinh {(dungYen ? "dung yen" : "BI XOAY/DOI")}, chip '{chipGoc.text}'");
            if (!dungYen) Sai("cham ngan / keo 1 ngon lam mo hinh xoay hoac doi");

            // Xoay tay bật thì kéo phải xoay (xác nhận sự kiện chạm thật sự tới vùng chạm)
            typeof(ManHinhAR).GetMethod("DatXoayTay", an).Invoke(man, new object[] { true });
            await Keo(150f);
            float daXoay = Quaternion.Angle(xoay0, pivot.localRotation);
            Debug.Log($"ARLAB_GOCNHIN xoay tay bat, keo 150 diem: mo hinh xoay {daXoay:0.0} do");
            if (daXoay < 1f) Sai("bat Xoay tay nhung keo khong xoay (su kien cham khong toi?)");
            typeof(ManHinhAR).GetMethod("DatXoayTay", an).Invoke(man, new object[] { false });
            pivot.localRotation = xoay0;

            // Dời chỗ từ phía bên: giữ nguyên hướng neo (lỗi cũ: quay mặt trước về camera, lệch 90°)
            await DatCamera(90f, 0.5f, 0.3f);
            typeof(ManHinhAR).GetMethod("BatDauDoiCho", an).Invoke(man, null);
            man.DatDeKiemTra(0.3f, 0.3f);
            await Awaitable.NextFrameAsync();
            var neoMoi = GameObject.Find("MoHinhNeo").transform;
            float lech = Quaternion.Angle(huong0, neoMoi.rotation);
            Debug.Log($"ARLAB_GOCNHIN doi cho: neo moi {neoMoi.position}, lech huong {lech:0.00} do");
            if (lech > 0.01f) Sai($"doi cho lam doi huong neo {lech:0.0} do");
            await Awaitable.WaitForSecondsAsync(0.3f);
            LuuAnh(rt, "19-gocnhin-doi-cho.png");
            man.Dong();
        }
        catch (Exception e) { Sai(e.ToString()); }
        finally
        {
            if (doc != null && doc.panelSettings != null) doc.panelSettings.targetTexture = null;   // không để lại thay đổi trên asset
        }
        Debug.Log(loi == 0 ? "ARLAB_GOCNHIN OK" : $"ARLAB_GOCNHIN LOI {loi}");
        EditorApplication.Exit(loi == 0 ? 0 : 1);
    }

    // ------------------------------------------------------------------ Kiểm video 5 góc (Play Mode + XR Simulation)
    // Unity.exe -batchmode -projectPath unity/ARLab -executeMethod ARLabSetup.KiemTraVideo5 -logFile work/logs/...
    // Lưu link còn sau khi thoát Play Mode (chạy 2 lần); Xem 3D kéo xoay đổi video; AR đi qua 5 góc → mỗi lần đổi một lệnh chonGoc;
    // góc thiếu link chiếu góc thay thế; nút chọn tay tắt Tự động; chép cấu hình gói này, dán sang gói khác.
    const string CoVideo5 = "ARLAB_VIDEO5_KIEM";

    public static void KiemTraVideo5()
    {
        Setup();
        EditorSceneManager.OpenScene(ScenePath);
        SessionState.SetBool(CoVideo5, true);
        EditorApplication.playModeStateChanged += KhiVaoPlayVideo5;
        EditorApplication.EnterPlaymode();
    }

    static void KhiVaoPlayVideo5(PlayModeStateChange s)
    {
        if (s != PlayModeStateChange.EnteredPlayMode || !SessionState.GetBool(CoVideo5, false)) return;
        SessionState.SetBool(CoVideo5, false);
        EditorApplication.playModeStateChanged -= KhiVaoPlayVideo5;
        ChayKiemTraVideo5();
    }

    static void BamNut(Button b)   // giả lập bấm nút (sự kiện "submit" của UI Toolkit)
    {
        using var e = NavigationSubmitEvent.GetPooled();
        e.target = b;
        b.SendEvent(e);
    }

    static readonly Dictionary<string, string> MaThu = new Dictionary<string, string>
    {
        ["truoc"] = "AAAAAAAAAA1", ["trai"] = "AAAAAAAAAA2", ["phai"] = "AAAAAAAAAA3", ["sau"] = "AAAAAAAAAA4", ["tren"] = "AAAAAAAAAA5",
    };

    static async void ChayKiemTraVideo5()
    {
        int loi = 0;
        void Sai(string s) { loi++; Debug.LogError("ARLAB_VIDEO5 sai: " + s); }
        const BindingFlags an = BindingFlags.NonPublic | BindingFlags.Instance;
        try
        {
            // 1. Link lưu trong máy còn sau khi thoát Play Mode: lần chạy trước đã ghi khoá này
            const string idLuu = "kiem-tra-luu";
            var conLai = KhoVideo5Goc.Doc(idLuu);
            Debug.Log($"ARLAB_VIDEO5 link luu tu lan chay truoc: {(conLai.Count == 5 ? "CON DU 5" : $"{conLai.Count} (lan chay dau thi binh thuong)")}");
            KhoVideo5Goc.Ghi(idLuu, MaThu);

            var app = Object.FindAnyObjectByType<AppARLab>();
            var lop = app.lopVideo;
            var doc = Object.FindAnyObjectByType<UIDocument>();
            await Awaitable.WaitForSecondsAsync(4f);
            var ds = ((System.Collections.IList)typeof(AppARLab).GetField("goi", an).GetValue(app)).Cast<GoiThiNghiem>().Where(x => x.CoMoHinh).ToList();
            var g = ds[0];
            var khac = ds[1];
            KhoVideo5Goc.Ghi(g.id, MaThu);

            // 2. Xem 3D: kéo xoay (đổi yaw camera ảo) là đổi video
            typeof(AppARLab).GetMethod("MoChiTiet", an).Invoke(app, new object[] { g });
            await Awaitable.WaitForSecondsAsync(5f);
            // Khung video mặc định tắt (05/12): bấm nút Video như người dùng rồi mới kiểm.
            if (lop.DangHien) Sai("khung video tu mo khi vao chi tiet (phai mac dinh tat)");
            lop.BatTat();
            await Awaitable.WaitForSecondsAsync(1f);
            if (!lop.DangHien) Sai("bam Video nhung khung video khong hien");
            var xem = Object.FindAnyObjectByType<XemMoHinh3D>();
            var yaw = typeof(XemMoHinh3D).GetField("yaw", an);
            var gocXem = new List<string>();
            foreach (float y in new[] { 0f, 90f, 180f, 270f })
            {
                yaw.SetValue(xem, y);
                typeof(XemMoHinh3D).GetMethod("DatCamera", an).Invoke(xem, null);
                await Awaitable.WaitForSecondsAsync(0.3f);
                gocXem.Add(lop.GocChieu);
            }
            Debug.Log("ARLAB_VIDEO5 xem 3D yaw 0/90/180/270 -> " + string.Join(", ", gocXem));
            if (gocXem.Distinct().Count() != 4 || gocXem.Contains("tren")) Sai("xem 3D xoay 4 huong khong ra du 4 goc ngang");

            // 3. Màn AR: đưa camera qua 5 góc
            typeof(AppARLab).GetMethod("VaoAR", an).Invoke(app, null);
            var phien = Object.FindAnyObjectByType<PhienAR>();
            float t0 = Time.realtimeSinceStartup;
            while (!phien.DangChay && Time.realtimeSinceStartup - t0 < 30f) await Awaitable.NextFrameAsync();
            if (!phien.DangChay) throw new Exception("khong bat duoc AR: " + phien.Loi);
            await Awaitable.WaitForSecondsAsync(3f);
            var man = Object.FindAnyObjectByType<ManHinhAR>();
            man.DatDeKiemTra(0.4f, 0.12f);
            await Awaitable.WaitForSecondsAsync(0.5f);
            var cam = Camera.main.transform;
            cam.GetComponent<InputTrackedPoseDriver>().enabled = false;
            var neo = GameObject.Find("MoHinhNeo").transform;
            async Awaitable DatCamera(float az, float ngang, float cao)
            {
                float a = az * Mathf.Deg2Rad;
                cam.position = neo.TransformPoint(new Vector3(Mathf.Sin(a) * ngang, cao, Mathf.Cos(a) * ngang));
                cam.LookAt(neo.position + Vector3.up * 0.05f);
                for (int i = 0; i < 3; i++) await Awaitable.NextFrameAsync();
            }
            var duong = new[] { ("truoc", 0f, 0.5f, 0.3f), ("trai", 90f, 0.5f, 0.3f), ("sau", 180f, 0.5f, 0.3f), ("phai", 270f, 0.5f, 0.3f), ("tren", 30f, 0.15f, 0.9f) };
            await DatCamera(0f, 0.5f, 0.3f);
            string truocDo = lop.GocChieu;
            lop.LenhDaGui.Clear();
            var mong = new List<string>();
            foreach (var (key, az, ngang, cao) in duong)
            {
                await DatCamera(az, ngang, cao);
                if (key != truocDo) mong.Add(key);
                truocDo = key;
            }
            Debug.Log($"ARLAB_VIDEO5 AR 5 goc: lenh chonGoc [{string.Join(", ", lop.LenhDaGui)}], mong [{string.Join(", ", mong)}]");
            if (!lop.LenhDaGui.SequenceEqual(mong)) Sai("chuoi lenh chonGoc khong dung (thua, thieu hoac lap)");

            // 4. Góc thiếu link: Sau → Trái, Trên → Trước; chip ghi rõ
            KhoVideo5Goc.Ghi(g.id, MaThu.Where(kv => kv.Key != "sau" && kv.Key != "tren").ToDictionary(kv => kv.Key, kv => kv.Value));
            lop.Mo(g);
            lop.BatTat();   // mở lại thì khung mặc định tắt: bấm Video
            foreach (var (key, az, ngang, cao, chieu) in new[] { ("sau", 180f, 0.5f, 0.3f, "trai"), ("tren", 30f, 0.15f, 0.9f, "truoc") })
            {
                await DatCamera(az, ngang, cao);
                Debug.Log($"ARLAB_VIDEO5 thieu link {key}: chieu {lop.GocChieu}, chu '{lop.ChuTrangThai}'");
                if (lop.GocChieu != chieu || !lop.ChuTrangThai.Contains("chưa có video")) Sai($"{key} thieu link nhung chieu {lop.GocChieu}");
            }

            // 5. Chọn tay: bấm "Phải" → tắt Tự động, đi vòng không đổi; bật lại Tự động → theo góc nhìn
            var nutPhai = doc.rootVisualElement.Q("hangNutVideo").Query<Button>().Where(b => b.text == "Phải").First();
            var nutTuDong = doc.rootVisualElement.Q("hangNutVideo").Query<Button>().Where(b => b.text == "Tự động").First();
            BamNut(nutPhai);
            await DatCamera(0f, 0.5f, 0.3f);
            bool giuTay = lop.GocChieu == "phai";
            BamNut(nutTuDong);
            await Awaitable.NextFrameAsync();
            await Awaitable.NextFrameAsync();
            Debug.Log($"ARLAB_VIDEO5 chon tay Phai roi di ra truoc: {(giuTay ? "giu Phai" : "BI DOI")}; bat lai Tu dong: {lop.GocChieu}");
            if (!giuTay || lop.GocChieu != "truoc") Sai("nut chon tay / Tu dong khong dung");
            man.Dong();
            await Awaitable.WaitForSecondsAsync(1f);

            // 6. Chép cấu hình gói g, dán sang gói khác (hỏi trước khi ghi đè), lưu
            KhoVideo5Goc.Ghi(g.id, MaThu);
            KhoVideo5Goc.Xoa(khac.id);
            var r = doc.rootVisualElement;
            app.manVideo5.Mo(g, null);
            BamNut(r.Q<Button>("nutChepCauHinh"));
            string chuoi = GUIUtility.systemCopyBuffer;
            app.manVideo5.Dong();
            app.manVideo5.Mo(khac, null);
            BamNut(r.Q<Button>("nutDanCauHinh"));
            bool hoi = !r.Q("hopXacNhan").ClassListContains("an");
            BamNut(r.Q<Button>("nutGhiDe"));
            BamNut(r.Q<Button>("nutLuuVideo5"));
            var daDan = KhoVideo5Goc.Doc(khac.id);
            Debug.Log($"ARLAB_VIDEO5 chep '{chuoi}' -> dan sang {khac.id}: hoi ghi de {hoi}, luu {daDan.Count} ma");
            if (!hoi || daDan.Count != 5 || daDan.Any(kv => MaThu[kv.Key] != kv.Value)) Sai("chep / dan cau hinh sang goi khac khong dung");
            KhoVideo5Goc.Xoa(khac.id);
        }
        catch (Exception e) { Sai(e.ToString()); }
        Debug.Log(loi == 0 ? "ARLAB_VIDEO5 OK" : $"ARLAB_VIDEO5 LOI {loi}");
        EditorApplication.Exit(loi == 0 ? 0 : 1);
    }

    static Transform TaoHinhMau(Transform cam, Transform tam)
    {
        var tex = new Texture2D(64, 64) { filterMode = FilterMode.Point };
        for (int y = 0; y < 64; y++)
            for (int x = 0; x < 64; x++)
                tex.SetPixel(x, y, y > 44 ? Color.green : x < 32 ? Color.red : Color.blue);
        tex.Apply();
        var q = GameObject.CreatePrimitive(PrimitiveType.Quad);
        q.name = "HinhMauKiemTra";
        var vl = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
        vl.SetTexture("_BaseMap", tex);
        q.GetComponent<Renderer>().sharedMaterial = vl;
        q.transform.rotation = Quaternion.LookRotation(tam.position - cam.position);   // mặt hình quay về camera
        q.transform.localScale = Vector3.one * 0.12f;
        return q.transform;
    }

    static void MoTaGiaoDien(VisualElement goc, string ten)
    {
        var chu = goc.Query<Label>().ToList().Where(l => l.resolvedStyle.display == DisplayStyle.Flex && !string.IsNullOrEmpty(l.text))
                     .Take(12).Select(l => $"'{l.text}' {l.worldBound.width:0}x{l.worldBound.height:0} font={l.resolvedStyle.unityFontDefinition.font?.name ?? l.resolvedStyle.unityFontDefinition.fontAsset?.name ?? "NULL"} mau={l.resolvedStyle.color}");
        Debug.Log($"ARLAB_CHUP {ten}: goc {goc.worldBound}, so phan tu {goc.Query<VisualElement>().ToList().Count}\n  " + string.Join("\n  ", chu));
    }

    static Texture2D LuuAnh(RenderTexture rt, string tenFile)
    {
        var cu = RenderTexture.active;
        RenderTexture.active = rt;
        var tex = new Texture2D(rt.width, rt.height, TextureFormat.RGBA32, false);
        tex.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
        tex.Apply();
        RenderTexture.active = cu;
        string path = Path.Combine(RepoRoot, "work", "logs", tenFile);
        File.WriteAllBytes(path, tex.EncodeToPNG());
        Debug.Log("ARLAB_CHUP luu " + path);
        return tex;
    }

    static GameObject CreatePlanePrefab()
    {
        EnsureFolder("Assets/Materials");
        EnsureFolder("Assets/Prefabs");
        var mat = AssetDatabase.LoadAssetAtPath<Material>(PlaneMatPath);
        if (mat == null)
        {
            var shader = Shader.Find("Universal Render Pipeline/Unlit");
            if (shader == null) throw new Exception("Khong tim thay shader URP Unlit");
            mat = new Material(shader);
            mat.SetFloat("_Surface", 1f);
            mat.SetFloat("_Blend", 0f);
            mat.SetOverrideTag("RenderType", "Transparent");
            mat.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            mat.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            mat.SetFloat("_ZWrite", 0f);
            mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            mat.renderQueue = (int)RenderQueue.Transparent;
            mat.SetColor("_BaseColor", new Color(0.3f, 0.75f, 1f, 0.25f));
            AssetDatabase.CreateAsset(mat, PlaneMatPath);
        }

        var go = new GameObject("ARPlaneHienThi");
        go.AddComponent<ARPlane>();
        go.AddComponent<MeshFilter>();
        var mr = go.AddComponent<MeshRenderer>();
        mr.sharedMaterial = mat;
        mr.shadowCastingMode = ShadowCastingMode.Off;
        go.AddComponent<ARPlaneMeshVisualizer>();
        var prefab = PrefabUtility.SaveAsPrefabAsset(go, PlanePrefabPath);
        Object.DestroyImmediate(go);
        return prefab;
    }

    // ------------------------------------------------------------------ Build
    [Serializable] class CauHinhMay { public string keystore; }

    // Khoá ký phát hành: đường dẫn trong config.local.json ("keystore"), mật khẩu trong biến môi trường ARLAB_KS_PASS / ARLAB_KEY_PASS.
    // Thiếu thì ký bằng khoá debug của máy này (vẫn build thử được) và cảnh báo: APK như vậy không cài đè được bản ký bằng khoá phát hành.
    static bool DatKhoaKy()
    {
        string cfg = Path.Combine(RepoRoot, "config.local.json");
        string ks = File.Exists(cfg) ? JsonUtility.FromJson<CauHinhMay>(File.ReadAllText(cfg)).keystore : null;
        // đọc cả biến của tài khoản Windows: Unity Hub / terminal mở trước khi đặt biến không có chúng trong tiến trình
        string Bien(string ten) => Environment.GetEnvironmentVariable(ten) ?? Environment.GetEnvironmentVariable(ten, EnvironmentVariableTarget.User);
        string mkKho = Bien("ARLAB_KS_PASS"), mkKhoa = Bien("ARLAB_KEY_PASS");
        if (string.IsNullOrEmpty(ks) || !File.Exists(ks) || string.IsNullOrEmpty(mkKho) || string.IsNullOrEmpty(mkKhoa))
        {
            PlayerSettings.Android.useCustomKeystore = false;
            string thieu = string.IsNullOrEmpty(ks) ? "chua co \"keystore\" trong config.local.json" : !File.Exists(ks) ? "khong thay tep khoa " + ks : "chua dat bien moi truong ARLAB_KS_PASS / ARLAB_KEY_PASS";
            Debug.LogWarning(string.Join("\n",
                "ARLAB_KY ==================== CANH BAO ====================",
                "ARLAB_KY APK NAY KY BANG KHOA DEBUG CUA MAY NAY (" + thieu + ").",
                "ARLAB_KY Chi de thu: khong cai de duoc len ban ky bang khoa phat hanh. Xem unity/README.md muc Khoa ky.",
                "ARLAB_KY ======================================================"));
            return false;
        }
        PlayerSettings.Android.useCustomKeystore = true;
        PlayerSettings.Android.keystoreName = ks;
        PlayerSettings.Android.keystorePass = mkKho;
        PlayerSettings.Android.keyaliasName = "arlab";
        PlayerSettings.Android.keyaliasPass = mkKhoa;
        Debug.Log("ARLAB_KY ky bang khoa phat hanh " + Path.GetFileName(ks));
        return true;
    }

    // Không để đường dẫn khoá, mật khẩu lại trong ProjectSettings (repo công khai).
    static void BoKhoaKy()
    {
        PlayerSettings.Android.useCustomKeystore = false;
        PlayerSettings.Android.keystoreName = "";
        PlayerSettings.Android.keystorePass = "";
        PlayerSettings.Android.keyaliasName = "";
        PlayerSettings.Android.keyaliasPass = "";
        AssetDatabase.SaveAssets();
    }

    static int BuildApk()
    {
        bool khoaPhatHanh = DatKhoaKy();
        try { return BuildApkVoiKhoa(khoaPhatHanh); }
        finally { BoKhoaKy(); }
    }

    static int BuildApkVoiKhoa(bool khoaPhatHanh)
    {
        string apk = Path.GetFullPath(Path.Combine(Application.dataPath, "../../../work/build/ARLab.apk"));
        Directory.CreateDirectory(Path.GetDirectoryName(apk));
        EditorUserBuildSettings.buildAppBundle = false;
        if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.Android)
            EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Android, BuildTarget.Android);

        var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
        {
            scenes = new[] { ScenePath },
            locationPathName = apk,
            target = BuildTarget.Android,
            targetGroup = BuildTargetGroup.Android,
            options = BuildOptions.None,
        });
        var s = report.summary;
        Debug.Log($"ARLAB_BUILD {s.result} | {s.totalSize / 1048576f:0.0} MB | loi {s.totalErrors} | canh bao {s.totalWarnings} | {s.totalTime} | ky {(khoaPhatHanh ? "khoa phat hanh" : "KHOA DEBUG")} | {apk}");
        return s.result == BuildResult.Succeeded ? 0 : 1;
    }

    static void EnsureFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path)) return;
        var parent = Path.GetDirectoryName(path).Replace('\\', '/');
        EnsureFolder(parent);
        AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
    }
}
