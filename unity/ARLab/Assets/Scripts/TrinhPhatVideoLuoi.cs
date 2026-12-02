using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.Video;

/// <summary>
/// Trình phát một tệp video lưới 5 góc (3×2: 1536×576 @ 30 fps) qua duy nhất 1 VideoPlayer,
/// cắt 1 ô góc ra RenderTexture (512×288) bằng shader ARLab/CatO5Goc để chuyển góc 0 ms và đồng bộ khung hình tuyệt đối.
/// Dùng chung RenderTexture nguồn cho tấm màn chiếu 3D trong chế độ "Ghép AR".
/// </summary>
public class TrinhPhatVideoLuoi : MonoBehaviour
{
    public Material vatLieuCatO;

    public RenderTexture AnhGocHienTai => rtO;
    public RenderTexture NguonLuoi => rtNguon;
    public string GocHienTai => gocHienTai;
    public float ThoiGian => coPlayer ? (float)vp.time : thoiGianGia;
    public float ThoiLuong => coPlayer && vp.length > 0.1 ? (float)vp.length : thoiLuongMacDinh;
    public bool DangPhat => dangPhat;
    public bool SanSang => sanSang;
    public float TocDo => tocDo;

    VideoPlayer vp;
    RenderTexture rtNguon, rtO;
    Material matBlit;
    readonly List<Material> mat3D = new List<Material>();

    string gocHienTai = "truoc";
    bool coVideo, coPlayer, sanSang, dangPhat;
    float thoiGianGia, thoiLuongMacDinh = 25f, tocDo = 1f;

    void DamBaoTaiNguyen()
    {
        if (rtNguon == null)
        {
            rtNguon = new RenderTexture(1536, 576, 0, RenderTextureFormat.ARGB32) { name = "VideoLuoi5Goc_RT" };
            rtNguon.Create();
        }
        if (rtO == null)
        {
            rtO = new RenderTexture(512, 288, 0, RenderTextureFormat.ARGB32) { name = "VideoO5Goc_RT" };
            rtO.Create();
        }
        if (matBlit == null)
        {
            if (vatLieuCatO != null) matBlit = new Material(vatLieuCatO);
            else
            {
                var sh = Shader.Find("ARLab/CatO5Goc") ?? Shader.Find("Universal Render Pipeline/Unlit");
                if (sh != null) matBlit = new Material(sh);
            }
        }
        if (vp == null)
        {
            vp = gameObject.AddComponent<VideoPlayer>();
            vp.playOnAwake = false;
            vp.isLooping = true;
            vp.renderMode = VideoRenderMode.RenderTexture;
            vp.targetTexture = rtNguon;
            vp.audioOutputMode = VideoAudioOutputMode.None;
            vp.skipOnDrop = true;
            vp.prepareCompleted += _ =>
            {
                sanSang = true;
                coPlayer = true;
                if (vp.canSetPlaybackSpeed) vp.playbackSpeed = tocDo;
                if (dangPhat) vp.Play();
                CatO();
            };
            vp.errorReceived += (_, msg) =>
            {
                Debug.LogWarning("ARLAB_VIDEOLUOI loi VideoPlayer: " + msg);
                sanSang = true;
                coPlayer = false;
            };
        }
    }

    public void Mo(string duongDanCucBo, float thoiLuongDuPhong)
    {
        DamBaoTaiNguyen();
        Dong();
        coVideo = true;
        thoiLuongMacDinh = Mathf.Max(1f, thoiLuongDuPhong);
        thoiGianGia = 0f;
        gocHienTai = "truoc";
        dangPhat = true;

        bool coThePhatThat = SystemInfo.graphicsDeviceType != UnityEngine.Rendering.GraphicsDeviceType.Null &&
                             !string.IsNullOrEmpty(duongDanCucBo) &&
                             File.Exists(duongDanCucBo);
        if (coThePhatThat)
        {
            sanSang = false;
            coPlayer = false;
            vp.source = VideoSource.Url;
            vp.url = "file://" + duongDanCucBo.Replace('\\', '/');
            vp.Prepare();
        }
        else
        {
            sanSang = true;
            coPlayer = false;
        }
        CapNhatManChieu3D();
    }

    public void Dong()
    {
        coVideo = false;
        coPlayer = false;
        sanSang = false;
        dangPhat = false;
        thoiGianGia = 0f;
        if (vp != null) vp.Stop();
    }

    public void ChonGoc(string key)
    {
        gocHienTai = string.IsNullOrEmpty(key) ? "truoc" : key;
        if (!coVideo) return;
        CatO();
        CapNhatManChieu3D();
    }

    public void Phat()
    {
        if (!coVideo) return;
        dangPhat = true;
        if (coPlayer && vp != null && vp.isPrepared) vp.Play();
    }

    public void TamDung()
    {
        dangPhat = false;
        if (coPlayer && vp != null && vp.isPlaying) vp.Pause();
    }

    public void Tua(float giay)
    {
        if (!coVideo) return;
        float t = Mathf.Clamp(giay, 0f, Mathf.Max(0.1f, ThoiLuong - 0.02f));
        thoiGianGia = t;
        if (coPlayer && vp != null && vp.isPrepared) vp.time = t;
        CatO();
    }

    public void DatTocDo(float td)
    {
        tocDo = Mathf.Clamp(td, 0.25f, 2f);
        if (vp != null && vp.canSetPlaybackSpeed) vp.playbackSpeed = tocDo;
    }

    public Material TaoVatLieuManChieu3D(float alpha = 0.72f)
    {
        DamBaoTaiNguyen();
        Material m = matBlit != null
            ? new Material(matBlit.shader)
            : new Material(Shader.Find("ARLab/CatO5Goc") ?? Shader.Find("Universal Render Pipeline/Unlit"));
        m.mainTexture = rtNguon;
        m.SetTexture("_MainTex", rtNguon);
        m.SetVector("_TileRect", OVideo5Goc.RectUV(gocHienTai));
        m.SetFloat("_Alpha", alpha);
        mat3D.Add(m);
        return m;
    }

    void Update()
    {
        if (!coVideo) return;
        if (coPlayer && vp != null && vp.isPrepared)
        {
            thoiGianGia = (float)vp.time;
            CatO();
        }
        else if (dangPhat)
        {
            float dur = Mathf.Max(1f, ThoiLuong);
            thoiGianGia = (thoiGianGia + Time.unscaledDeltaTime * tocDo) % dur;
        }
    }

    void CatO()
    {
        if (rtNguon == null || rtO == null || matBlit == null) return;
        matBlit.SetVector("_TileRect", OVideo5Goc.RectUV(gocHienTai));
        matBlit.SetFloat("_Alpha", 1f);
        Graphics.Blit(rtNguon, rtO, matBlit);
    }

    void CapNhatManChieu3D()
    {
        var rect = OVideo5Goc.RectUV(gocHienTai);
        for (int i = mat3D.Count - 1; i >= 0; i--)
        {
            if (mat3D[i] == null) { mat3D.RemoveAt(i); continue; }
            mat3D[i].SetTexture("_MainTex", rtNguon);
            mat3D[i].SetVector("_TileRect", rect);
        }
    }

    void OnDestroy()
    {
        Dong();
        if (rtNguon != null) rtNguon.Release();
        if (rtO != null) rtO.Release();
        if (matBlit != null) Destroy(matBlit);
    }
}
