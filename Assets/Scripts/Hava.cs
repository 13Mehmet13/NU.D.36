using UnityEngine;

// Dağ havası: rüzgâr yamaca çarpınca yükselir (yelken etkisi), sırtın arkasında çöker ve çalkalanır.
public static class Hava
{
    static readonly Vector2[] ruzgar = { new Vector2(3f, 1f), new Vector2(4f, 1.5f), new Vector2(4.5f, -2f), new Vector2(3f, 2f), new Vector2(8f, 2.5f), new Vector2(6f, -2f) };
    public static float Calkanti { get; private set; }
    public static float Dikey { get; private set; }

    // Uçağa eklenen hava hareketi (m/s). calkanti: 0 durgun, 1 sert
    public static Vector3 Akim(Vector3 p, int bolum, float dt)
    {
        const float e = 55f; Vector2 r = ruzgar[Mathf.Clamp(bolum, 0, 5)]; float t = Time.time;
        float gx = (Dunya.AraziYuksekligi(p.x + e, p.z) - Dunya.AraziYuksekligi(p.x - e, p.z)) / (2f * e), gz = (Dunya.AraziYuksekligi(p.x, p.z + e) - Dunya.AraziYuksekligi(p.x, p.z - e)) / (2f * e);
        float h = Mathf.Max(0f, p.y - Dunya.ZeminYuksekligi(p)), son = Mathf.Exp(-h / 170f), yer = Mathf.InverseLerp(14f, 70f, h);
        float dik = (r.x * gx + r.y * gz) * son * 1.5f, sicak = (Mathf.PerlinNoise(p.x / 260f, p.z / 260f) - .45f) * 2.2f * Mathf.InverseLerp(500f, 120f, h);
        float siper = Mathf.Max(0f, -dik) * .16f, egim = Mathf.Sqrt(gx * gx + gz * gz) * son; float hedef = Mathf.Clamp01(.10f + r.magnitude * .018f + egim * .55f + siper) * yer;
        Calkanti = Mathf.Lerp(Calkanti, hedef, dt * 1.2f); Dikey = Mathf.Lerp(Dikey, Mathf.Clamp(dik + sicak, -5f, 5.5f) * yer, dt * .9f);
        float g = Calkanti * 5.5f; return new Vector3((Mathf.PerlinNoise(t * .9f, 4f) - .5f) * g, Dikey + (Mathf.PerlinNoise(7f, t * 1.5f) - .5f) * g * 1.5f, (Mathf.PerlinNoise(t * .8f, 11f) - .5f) * g);
    }
}
