using System;
using System.Collections.Generic;
using System.Globalization;

/// <summary>
/// Đọc file quỹ đạo CSV đo thực nghiệm (`t, ...`) và nội suy tuyến tính mọi cột tại thời điểm t.
/// </summary>
public class DocQuyDao
{
    public float[] ThoiGian { get; private set; } = Array.Empty<float>();
    public int SoMau => ThoiGian.Length;
    public float ThoiLuong => ThoiGian.Length > 0 ? ThoiGian[ThoiGian.Length - 1] : 0f;

    readonly Dictionary<string, float[]> cot = new Dictionary<string, float[]>(StringComparer.OrdinalIgnoreCase);

    public bool CoCot(string tenCot) => !string.IsNullOrEmpty(tenCot) && cot.ContainsKey(tenCot);

    public static DocQuyDao TuChuoi(string csv)
    {
        var kq = new DocQuyDao();
        if (string.IsNullOrWhiteSpace(csv)) return kq;

        var dong = csv.Split(new[] { "\r\n", "\n" }, StringSplitOptions.RemoveEmptyEntries);
        if (dong.Length < 2) return kq;

        var tieuDe = dong[0].Split(',');
        int soCot = tieuDe.Length;
        for (int i = 0; i < soCot; i++) tieuDe[i] = tieuDe[i].Trim();

        int tIdx = Array.FindIndex(tieuDe, s => string.Equals(s, "t", StringComparison.OrdinalIgnoreCase));
        if (tIdx < 0) tIdx = 0;

        var tList = new List<float>(dong.Length - 1);
        var lists = new List<float>[soCot];
        for (int c = 0; c < soCot; c++) lists[c] = new List<float>(dong.Length - 1);

        for (int r = 1; r < dong.Length; r++)
        {
            var o = dong[r].Split(',');
            if (o.Length < soCot) continue;
            if (!float.TryParse(o[tIdx].Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out float tVal)) continue;
            tList.Add(tVal);
            for (int c = 0; c < soCot; c++)
            {
                float.TryParse(o[c].Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out float v);
                lists[c].Add(v);
            }
        }

        kq.ThoiGian = tList.ToArray();
        for (int c = 0; c < soCot; c++)
            kq.cot[tieuDe[c]] = lists[c].ToArray();
        return kq;
    }

    public float NoiSuy(string tenCot, float t, float macDinh = 0f)
    {
        if (ThoiGian.Length == 0 || string.IsNullOrEmpty(tenCot) || !cot.TryGetValue(tenCot, out var mang) || mang.Length == 0)
            return macDinh;
        if (t <= ThoiGian[0]) return mang[0];
        int last = ThoiGian.Length - 1;
        if (t >= ThoiGian[last]) return mang[last];

        int lo = 0, hi = last;
        while (lo + 1 < hi)
        {
            int mid = (lo + hi) >> 1;
            if (ThoiGian[mid] <= t) lo = mid;
            else hi = mid;
        }
        float dt = ThoiGian[hi] - ThoiGian[lo];
        if (dt <= 1e-6f) return mang[lo];
        float u = (t - ThoiGian[lo]) / dt;
        return mang[lo] + (mang[hi] - mang[lo]) * u;
    }
}
