using System.Collections.Generic;
using UnityEngine;

// A* yol bulma: 16 m'lik kareler. Çayır 1, kumsal 1,5; su, dik yamaç ve enkaz geçilmez.
public class YolIzgarasi
{
    const float K = 16f; readonly int w, h; readonly float x0, z0; readonly float[] maliyet;
    public int Surum { get; private set; }

    public YolIzgarasi(float x0, float z0, float x1, float z1)
    {
        this.x0 = x0; this.z0 = z0; w = Mathf.CeilToInt((x1 - x0) / K); h = Mathf.CeilToInt((z1 - z0) / K); maliyet = new float[w * h];
        for (int j = 0; j < h; j++)
            for (int i = 0; i < w; i++)
            {
                Vector3 p = Orta(i, j); float y = Dunya.AraziYuksekligi(p.x, p.z);
                maliyet[j * w + i] = y < .3f || Dunya.Egim(p) > .45f ? 0f : y < 6f ? 1.5f : 1f;
            }
    }
    Vector3 Orta(int i, int j) { return new Vector3(x0 + (i + .5f) * K, 0f, z0 + (j + .5f) * K); }

    public void EngelKoy(Vector3 p, float yaricap)
    {
        for (int j = 0; j < h; j++)
            for (int i = 0; i < w; i++)
            { Vector3 o = Orta(i, j); if ((o.x - p.x) * (o.x - p.x) + (o.z - p.z) * (o.z - p.z) < yaricap * yaricap) maliyet[j * w + i] = 0f; }
        Surum++;
    }

    int Hucre(Vector3 p, bool enYakin)
    {
        int i = Mathf.Clamp((int)((p.x - x0) / K), 0, w - 1), j = Mathf.Clamp((int)((p.z - z0) / K), 0, h - 1);
        if (!enYakin || maliyet[j * w + i] > 0f) return j * w + i;
        for (int r = 1; r < 14; r++)
            for (int b = -r; b <= r; b++)
                for (int a = -r; a <= r; a++)
                    if (Mathf.Max(Mathf.Abs(a), Mathf.Abs(b)) == r && i + a >= 0 && i + a < w && j + b >= 0 && j + b < h && maliyet[(j + b) * w + i + a] > 0f) return (j + b) * w + i + a;
        return j * w + i;
    }

    public List<Vector3> Bul(Vector3 bas, Vector3 son)
    {
        int s = Hucre(bas, true), e = Hucre(son, true); int n = w * h;
        var g = new float[n]; var once = new int[n]; var kapali = new bool[n];
        for (int i = 0; i < n; i++) { g[i] = float.MaxValue; once[i] = -1; }
        var acik = new SortedSet<(float f, int k)>(); g[s] = 0f; acik.Add((Tahmin(s, e), s));
        while (acik.Count > 0)
        {
            var en = acik.Min; acik.Remove(en); int k = en.k;
            if (k == e) break;
            kapali[k] = true; int x = k % w, z = k / w;
            for (int b = -1; b <= 1; b++)
                for (int a = -1; a <= 1; a++)
                {
                    if (a == 0 && b == 0 || x + a < 0 || x + a >= w || z + b < 0 || z + b >= h) continue;
                    int m = (z + b) * w + x + a;
                    if (kapali[m] || maliyet[m] <= 0f) continue;
                    if (a != 0 && b != 0 && (maliyet[z * w + x + a] <= 0f || maliyet[(z + b) * w + x] <= 0f)) continue;   // köşeyi kesme
                    float yeni = g[k] + maliyet[m] * (a != 0 && b != 0 ? 1.4142f : 1f);
                    if (yeni >= g[m]) continue;
                    if (g[m] < float.MaxValue) acik.Remove((g[m] + Tahmin(m, e), m));
                    g[m] = yeni; once[m] = k; acik.Add((yeni + Tahmin(m, e), m));
                }
        }
        if (once[e] < 0 && e != s) return null;
        var yol = new List<Vector3>();
        for (int k = e; k != -1; k = once[k]) yol.Add(Orta(k % w, k / w));
        yol.Reverse(); return yol;
    }
    float Tahmin(int a, int b) { int dx = Mathf.Abs(a % w - b % w), dz = Mathf.Abs(a / w - b / w); return Mathf.Max(dx, dz) + .4142f * Mathf.Min(dx, dz); }
}
