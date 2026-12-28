using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

// Bölümlerin dünyası: arazi, deniz, gökyüzü, ışık, ağaç ve kayalar.
// Yerler sabittir (tohumlu gürültü); oyuncu haritayı öğrenebilir.
public class Dunya : MonoBehaviour
{
    public static Dunya Ben { get; private set; }
    public static bool SuVar { get { return Ben != null && Ben.suVar; } }

    public const float Boy = 8000f;                 // arazi kenarı (m)
    const int N = 960;                              // hücre sayısı: 8,3 m
    const float Hucre = Boy / N;
    const int Parca = 64;                           // çizim ayıklaması için 15 x 15 parça

    float[] yuk;
    bool suVar;
    public Light Gunes { get; private set; }
    Material gokMalzemesi, suMalzemesi;
    readonly List<Orman> ormanlar = new List<Orman>();

    // ------------------------------------------------------------------ gürültü
    static float P(float x, float z) { return Mathf.PerlinNoise(x + 517.3f, z + 913.7f); }
    public static float Fbm(float x, float z, float olcek, int oktav)
    {
        float t = 0f, g = 0.5f, f = 1f / olcek;
        for (int i = 0; i < oktav; i++) { t += (P(x * f + i * 17.1f, z * f - i * 9.7f) - 0.5f) * 2f * g; g *= 0.5f; f *= 2.03f; }
        return t;
    }
    public static float Sirt(float x, float z, float olcek, int oktav)
    {
        // Eğimli bükme + sırt gürültüsü: aşınmış dağ sırtları gibi keskin çizgiler
        float bx = Fbm(x, z, olcek * 0.9f, 2) * olcek * 0.28f, bz = Fbm(z + 800f, x, olcek * 0.9f, 2) * olcek * 0.28f;
        float t = 0f, g = 0.55f, f = 1f / olcek, agirlik = 1f;
        for (int i = 0; i < oktav; i++)
        {
            float s = 1f - Mathf.Abs(P((x + bx) * f + i * 31.7f, (z + bz) * f + i * 11.3f) * 2f - 1f);
            s *= s * agirlik; agirlik = Mathf.Clamp01(s * 1.8f);
            t += s * g; g *= 0.5f; f *= 2.07f;
        }
        return t;
    }
    public static float Yumusak(float a, float b, float v) { float t = Mathf.Clamp01((v - a) / (b - a)); return t * t * (3f - 2f * t); }
    static float Tepe(float x, float z, float cx, float cz, float r, float h)
    {
        float d = Mathf.Sqrt((x - cx) * (x - cx) + (z - cz) * (z - cz)) / r;
        return d >= 1f ? 0f : h * Mathf.Pow(1f - d * d, 1.6f) * (0.8f + 0.4f * Sirt(x, z, 260f, 4));
    }
    static float Duzle(float h, float x, float z, float cx, float cz, float yariX, float yariZ, float gecis, float hedef)
    {
        float dx = Mathf.Max(0f, Mathf.Abs(x - cx) - yariX), dz = Mathf.Max(0f, Mathf.Abs(z - cz) - yariZ);
        return Mathf.Lerp(hedef, h, Yumusak(0f, gecis, Mathf.Sqrt(dx * dx + dz * dz)));
    }

    // ------------------------------------------------------------ bölüm haritaları
    public static float RayX(float z) { return 260f * Mathf.Sin(z / 760f) + 110f * Mathf.Sin(z / 330f + 1f); }
    public static float RayY(float z) { return 60f + 22f * Mathf.Sin(z / 1100f + 0.6f); }
    public static float GecitX(float z) { return 230f * Mathf.Sin(z / 520f); }

    public static float Harita(int bolum, float x, float z)
    {
        float kaba = Fbm(x, z, 900f, 5);
        switch (bolum)
        {
            case 0:
            case 1:                                  // Çakıl Burnu: güneyde tepeler, kuzeyde Bakır Deniz, doğuda burun
            {
                float kiyi = 620f + 130f * Fbm(x, 0f, 700f, 3) + 420f * Mathf.Exp(-Mathf.Pow((x - 520f) / 170f, 2f)) + 330f * Mathf.Exp(-Mathf.Pow((x + 640f) / 260f, 2f));
                float h = Mathf.Lerp(16f + kaba * 14f, -26f, Yumusak(kiyi - 110f, kiyi + 130f, z));
                h += Yumusak(500f, 2300f, -z) * 330f * Sirt(x, z, 1300f, 6) + Yumusak(1100f, 2600f, Mathf.Abs(x)) * Yumusak(900f, 100f, z) * 260f * Sirt(x, z, 1000f, 6);
                h += Tepe(x, z, -150f, 1150f, 170f, 44f);      // açıktaki adacık
                h = Duzle(h, x, z, 0f, -60f, 70f, 330f, 170f, 12f);
                h = Duzle(h, x, z, 520f, 820f, 26f, 26f, 60f, 20f);
                h = Duzle(h, x, z, -600f, 550f, 45f, 45f, 90f, 14f);
                h = Duzle(h, x, z, -150f, 1150f, 22f, 22f, 70f, 30f);
                return h;
            }
            case 2:                                  // Sınır Hattı: üç tepe siper olur, mevziler aralarda
            {
                float h = 22f + kaba * 22f + 34f * Sirt(x, z, 620f, 4);
                h += Yumusak(1300f, 2700f, Mathf.Sqrt(x * x + (z + 200f) * (z + 200f))) * 420f * Sirt(x, z, 1200f, 6);
                h += Tepe(x, z, -330f, -420f, 380f, 150f) + Tepe(x, z, 520f, -160f, 400f, 180f) + Tepe(x, z, -40f, 520f, 420f, 230f);
                h = Duzle(h, x, z, 0f, -1500f, 90f, 360f, 260f, 26f);
                foreach (Vector2 m in Mevziler2) h = Duzle(h, x, z, m.x, m.y, 48f, 48f, 120f, 34f);
                return h;
            }
            case 3:                                  // Gece Köprüsü: 2400 x 1800 m'lik kâğıt harita, 1 kare = 200 m
            {
                float nehir = 70f * Mathf.Sin(z / 620f) * Yumusak(120f, 600f, Mathf.Abs(z - 300f));
                float d = Mathf.Abs(x - nehir);
                float h = Mathf.Lerp(-16f, 24f + kaba * 12f, Yumusak(215f, 330f, d));
                h += Yumusak(420f, 700f, d) * (Tepe(x, z, -1040f, 0f, 330f, 130f) + Tepe(x, z, 760f, -250f, 360f, 150f) + Tepe(x, z, 620f, 720f, 340f, 140f) + Tepe(x, z, -900f, 760f, 330f, 125f));
                h += Yumusak(1300f, 2700f, Mathf.Max(Mathf.Abs(x), Mathf.Abs(z)) + kaba * 200f) * Yumusak(330f, 900f, d) * 330f * Sirt(x, z, 1100f, 6);
                h = Duzle(h, x, z, 0f, 300f, 420f, 60f, 130f, h < 0f && d < 300f ? h : Mathf.Lerp(h, 26f, Yumusak(270f, 330f, d)));
                h = Duzle(h, x, z, -620f, -900f, 90f, 360f, 230f, 24f);
                return h;
            }
            case 4:                                  // Kurşun Dağları: tek ray hattı sarp dağların arasından geçer
            {
                float d = Mathf.Abs(x - RayX(z)), ry = RayY(z);
                float vadi = 120f + 70f * Fbm(z, 40f, 500f, 2);
                float dag = 40f + 760f * Sirt(x, z, 1250f, 6) + kaba * 60f;
                float h = Mathf.Lerp(ry + kaba * 6f, ry + dag, Yumusak(vadi, vadi + 560f, d));
                h = Mathf.Lerp(ry, h, Yumusak(12f, 60f, d));
                float uy = RayY(-2050f);
                h = Duzle(h, x, z, RayX(-2050f) + 210f, -2050f, 60f, 380f, 210f, uy);
                return h;
            }
            default:                                 // Kartal Geçidi: dar geçit, aydınlık göl, uçaksavar boğazı, Kartal Koyu
            {
                float merkez = GecitX(z) * Yumusak(-300f, -900f, z);
                float d = Mathf.Abs(x - merkez);
                float acik = 95f;                                                       // geçidin yarı genişliği
                acik += 430f * Yumusak(-1900f, -1650f, z) * Yumusak(-1000f, -1250f, z);   // göl
                acik += 1500f * Yumusak(-560f, 40f, z);                                  // koy açılır
                float dag = 90f + 640f * Sirt(x, z, 1150f, 6) + kaba * 50f;
                float taban = 18f + kaba * 7f;
                float gol = Yumusak(430f, 300f, Mathf.Sqrt(d * d + Mathf.Pow((z + 1450f) * 1.25f, 2f)));
                taban = Mathf.Lerp(taban, -10f, gol);
                float h = Mathf.Lerp(taban, taban + dag, Yumusak(acik, acik + 330f, d + 40f * Fbm(x, z, 180f, 3)));
                float kiyi = 640f + 60f * Fbm(x, 3f, 500f, 3) - 0.00022f * x * x * 0.4f;
                h = Mathf.Lerp(h, -30f, Yumusak(kiyi - 150f, kiyi + 260f, z));
                h += Tepe(x, z, GecitX(-3000f) - 420f, -2850f, 330f, 420f);               // Kartal Kayası: uzaktan görünen işaret
                return h;
            }
        }
    }
    public static readonly Vector2[] Mevziler2 = { new Vector2(-640f, 60f), new Vector2(560f, 420f), new Vector2(-420f, 900f), new Vector2(430f, 1080f) };

    // Bölüm 2'de hareketli mevzinin gidip geldiği toprak yol
    public static readonly Vector2[] AracYolu = { new Vector2(-70f, 960f), new Vector2(40f, 1010f), new Vector2(150f, 1000f), new Vector2(210f, 930f) };
    static float YolaUzaklik(float x, float z) { float en = 1e9f; Vector2 p = new Vector2(x, z); for (int i = 0; i + 1 < AracYolu.Length; i++) { Vector2 a = AracYolu[i], d = AracYolu[i + 1] - a; en = Mathf.Min(en, (p - a - d * Mathf.Clamp01(Vector2.Dot(p - a, d) / d.sqrMagnitude)).magnitude); } return en; }

    static float YolMaskesi(int b, float x, float z)
    {
        float k = 0f;
        if (b <= 1) k = Kutu(x, z, 0f, -60f, 24f, 300f);
        else if (b == 2) { k = Kutu(x, z, 0f, -1500f, 26f, 330f); foreach (var m in Mevziler2) k = Mathf.Max(k, Kutu(x, z, m.x, m.y, 26f, 26f)); k = Mathf.Max(k, 1f - Yumusak(3f, 9f, YolaUzaklik(x, z))); }
        else if (b == 3) k = Kutu(x, z, -620f, -900f, 26f, 330f);
        else if (b == 4) k = Mathf.Max(1f - Yumusak(5f, 13f, Mathf.Abs(x - RayX(z))), Kutu(x, z, RayX(-2050f) + 210f, -2050f, 26f, 350f));
        return k;
    }
    static float Kutu(float x, float z, float cx, float cz, float a, float b)
    {
        float d = Mathf.Max(Mathf.Abs(x - cx) - a, Mathf.Abs(z - cz) - b);
        return 1f - Yumusak(-2f, 10f, d);
    }

    // ----------------------------------------------------------------- sorgular
    public static float ZeminYuksekligi(Vector3 p)
    {
        if (Ben == null) return 0f;
        float h = Ben.Oku(p.x, p.z);
        return Ben.suVar ? Mathf.Max(0f, h) : h;
    }
    public static float AraziYuksekligi(float x, float z) { return Ben.Oku(x, z); }
    public static float Egim(Vector3 p)
    {
        float a = Ben.Oku(p.x + 6f, p.z) - Ben.Oku(p.x - 6f, p.z), b = Ben.Oku(p.x, p.z + 6f) - Ben.Oku(p.x, p.z - 6f);
        return Mathf.Sqrt(a * a + b * b) / 12f;
    }
    public static Vector3 Yere(float x, float z, float ek = 0f) { return new Vector3(x, Ben.Oku(x, z) + ek, z); }

    // Köşegen, yükseklik farkı küçük olan iki köşeyi bağlar: çapraz sırtlar testere dişi gibi görünmez
    static bool Ters(float h00, float h10, float h01, float h11) { return Mathf.Abs(h00 - h11) < Mathf.Abs(h10 - h01); }
    float Oku(float x, float z)
    {
        float u = Mathf.Clamp((x + Boy / 2f) / Hucre, 0f, N - 0.001f), v = Mathf.Clamp((z + Boy / 2f) / Hucre, 0f, N - 0.001f);
        int i = (int)u, j = (int)v; float a = u - i, b = v - j; int w = N + 1;
        float h00 = yuk[j * w + i], h10 = yuk[j * w + i + 1], h01 = yuk[(j + 1) * w + i], h11 = yuk[(j + 1) * w + i + 1];
        // Ağdaki iki üçgenin tam yüzeyi: uçak ile görünen zemin birbirini tutar
        if (Ters(h00, h10, h01, h11)) return a > b ? h00 + (h10 - h00) * a + (h11 - h10) * b : h00 + (h11 - h01) * a + (h01 - h00) * b;
        return a + b < 1f ? h00 + (h10 - h00) * a + (h01 - h00) * b : h11 + (h01 - h11) * (1f - a) + (h10 - h11) * (1f - b);
    }

    // ------------------------------------------------------------------- kurulum
    public static Dunya Kur(int bolum)
    {
        var d = new GameObject("Dunya").AddComponent<Dunya>();
        Ben = d;
        d.suVar = bolum != 2 && bolum != 4;
        d.AraziKur(bolum);
        d.GokKur(bolum);
        if (d.suVar) d.SuKur(bolum);
        d.BitkiKur(bolum); if (bolum != 3) d.BulutlarKur(bolum);
        return d;
    }

    void AraziKur(int bolum)
    {
        int w = N + 1;
        yuk = new float[w * w];
        System.Threading.Tasks.Parallel.For(0, w, j =>
        {
            for (int i = 0; i < w; i++) yuk[j * w + i] = Harita(bolum, i * Hucre - Boy / 2f, j * Hucre - Boy / 2f);
        });
        Asindir(bolum, bolum >= 4 ? 210000 : 120000);
        SivriTorpule(); IsikHaritasi(bolum);
        var gt = new Texture2D(N + 1, N + 1, TextureFormat.RG16, false, true) { wrapMode = TextureWrapMode.Clamp, name = "AraziGolge" }; var gp = new byte[golgeH.Length * 2]; for (int i = 0; i < golgeH.Length; i++) { gp[i * 2] = (byte)(golgeH[i] * 255f); gp[i * 2 + 1] = (byte)(aoH[i] * 255f); } gt.LoadRawTextureData(gp); gt.Apply(false, true); Shader.SetGlobalTexture("_AraziGolge", gt); Shader.SetGlobalVector("_AraziGolgeOlcek", new Vector4(1f / (N * Hucre), 0f, 0f, 0f)); Shader.SetGlobalVector("_AgacRenk", new Vector4(.60f, .68f, .62f, 1f));
        var m = Resources.Load<Material>("Malzeme/Arazi");
        m = new Material(m);
        m.SetFloat("_KumUst", suVar ? 6f : -50f);
        m.SetFloat("_KarAlt", bolum == 4 ? 330f : bolum == 5 ? 390f : 9999f);
        m.SetColor("_Ton", bolum == 4 ? new Color(.86f, .88f, .92f) : Color.white);
        for (int pj = 0; pj < N; pj += Parca)
            for (int pi = 0; pi < N; pi += Parca)
            {
                var o = new GameObject("Parca") { layer = Katman.Arazi }; o.transform.SetParent(transform); var p = new AraziParca { mf = o.AddComponent<MeshFilter>(), mr = o.AddComponent<MeshRenderer>() };
                for (int l = 0; l < 3; l++) p.ag[l] = ParcaAgi(bolum, pi, pj, 1 << l);
                p.mf.sharedMesh = p.ag[0]; p.mr.sharedMaterial = m; o.AddComponent<MeshCollider>().sharedMesh = p.ag[0]; p.kutu = p.ag[0].bounds; parcalar.Add(p);
            }
    }

    // Arazi parçası üç ayrıntı düzeyinde: 8, 17 ve 33 m. Kenar etekleri düzeyler arasındaki çatlakları kapatır.
    class AraziParca { public MeshFilter mf; public MeshRenderer mr; public Mesh[] ag = new Mesh[3]; public Bounds kutu; public int duzey; }
    readonly List<AraziParca> parcalar = new List<AraziParca>(); float lodSayac;
    Mesh ParcaAgi(int bolum, int pi, int pj, int adim)
    {
        int w = N + 1, h = Parca / adim, g = h + 1, top = g * g; var v = new Vector3[top + 4 * g]; var n = new Vector3[v.Length]; var c = new Color32[v.Length]; var t = new int[h * h * 6 + 4 * h * 6];
        for (int j = 0; j < g; j++)
            for (int i = 0; i < g; i++)
            {
                int I = pi + i * adim, J = pj + j * adim, k = j * g + i; float x = I * Hucre - Boy / 2f, z = J * Hucre - Boy / 2f; v[k] = new Vector3(x, yuk[J * w + I], z);
                float sol = yuk[J * w + Mathf.Max(0, I - 1)], sag = yuk[J * w + Mathf.Min(N, I + 1)], alt = yuk[Mathf.Max(0, J - 1) * w + I], ust = yuk[Mathf.Min(N, J + 1) * w + I]; n[k] = new Vector3(sol - sag, 2f * Hucre, alt - ust).normalized;
                c[k] = new Color(YolMaskesi(bolum, x, z), OrmanOrani(bolum, x, z, yuk[J * w + I]), golgeH[J * w + I], aoH[J * w + I]);
            }
        int q = 0;
        for (int j = 0; j < h; j++)
            for (int i = 0; i < h; i++)
            {
                int k = j * g + i;
                if (Ters(v[k].y, v[k + 1].y, v[k + g].y, v[k + g + 1].y)) { t[q++] = k; t[q++] = k + g; t[q++] = k + g + 1; t[q++] = k; t[q++] = k + g + 1; t[q++] = k + 1; }
                else { t[q++] = k; t[q++] = k + g; t[q++] = k + 1; t[q++] = k + 1; t[q++] = k + g; t[q++] = k + g + 1; }
            }
        for (int e = 0; e < 4; e++)
            for (int i = 0; i < g; i++)
            {
                int k = e == 0 ? i : e == 1 ? h * g + i : e == 2 ? i * g : i * g + h, y = top + e * g + i; v[y] = v[k] + Vector3.down * 9f * adim; n[y] = n[k]; c[y] = c[k]; if (i == h) continue; int k2 = e < 2 ? k + 1 : k + g; bool cev = e == 0 || e == 3;
                t[q++] = k; t[q++] = cev ? k2 : y; t[q++] = cev ? y : k2; t[q++] = k2; t[q++] = cev ? y + 1 : y; t[q++] = cev ? y : y + 1;
            }
        var ag = new Mesh { name = "Arazi" + adim }; ag.vertices = v; ag.normals = n; ag.colors32 = c; ag.triangles = t; ag.RecalculateBounds(); return ag;
    }
    void AraziDuzey(Vector3 k)
    {
        if ((lodSayac -= Time.deltaTime) > 0f) return; lodSayac = .2f;
        foreach (var u in uzakOrman) { var g = u.bounds.SqrDistance(k) < 430f * 430f ? ShadowCastingMode.On : ShadowCastingMode.Off; if (u.shadowCastingMode != g) u.shadowCastingMode = g; }
        foreach (var p in parcalar)
        {
            float d = Mathf.Sqrt(p.kutu.SqrDistance(k)); int l = d < 520f ? 0 : d < 1500f ? 1 : 2; if (l > p.duzey && d < (p.duzey == 0 ? 580f : 1620f)) l = p.duzey;       // sınırda gidip gelmesin
            if (l != p.duzey) { p.duzey = l; p.mf.sharedMesh = p.ag[l]; }
            var g = d < 430f ? ShadowCastingMode.On : ShadowCastingMode.Off; if (p.mr.shadowCastingMode != g) p.mr.shadowCastingMode = g;       // uzağın gölgesi açılışta hesaplandı
        }
    }

    // Yağmur aşındırması: binlerce damla yamaçtan iner, dik yeri oyar, taşıdığını düzde bırakır.
    // Dere yatakları ve moloz yelpazeleri böyle oluşur. Pist, ray ve mevziler korunur.
    void Asindir(int bolum, int damla)
    {
        int w = N + 1; var once = (float[])yuk.Clone(); var izin = new float[w * w];
        System.Threading.Tasks.Parallel.For(0, w, j => { for (int i = 0; i < w; i++) { float x = i * Hucre - Boy / 2f, z = j * Hucre - Boy / 2f; izin[j * w + i] = YolMaskesi(bolum, x, z) > 0f || AcikAlan(bolum, x, z) || suVar && once[j * w + i] < 3f ? 0f : 1f; } });
        // yatay şeritler birbirinden bağımsız işlenir: sonuç her açılışta aynıdır
        const int serit = 8; System.Threading.Tasks.Parallel.For(0, serit, s =>
        {
            var r = new System.Random(500 + bolum * 31 + s); int j0 = s * N / serit + 3, j1 = (s + 1) * N / serit - 3;
            for (int q = 0; q < damla / serit; q++)
            {
                float px = 3f + (float)r.NextDouble() * (N - 6), py = j0 + (float)r.NextDouble() * (j1 - j0), dx = 0f, dy = 0f, hiz = 1f, su = 1f, yuk_ = 0f;
                for (int a = 0; a < 42; a++)
                {
                    int i = (int)px, j = (int)py; float u = px - i, v = py - j; int k = j * w + i; float h00 = yuk[k], h10 = yuk[k + 1], h01 = yuk[k + w], h11 = yuk[k + w + 1];
                    float gx = (h10 - h00) * (1f - v) + (h11 - h01) * v, gy = (h01 - h00) * (1f - u) + (h11 - h10) * u, h = h00 * (1f - u) * (1f - v) + h10 * u * (1f - v) + h01 * (1f - u) * v + h11 * u * v;
                    dx = dx * .12f - gx * .88f; dy = dy * .12f - gy * .88f; float b = Mathf.Sqrt(dx * dx + dy * dy); if (b < 1e-4f) break; dx /= b; dy /= b; px += dx; py += dy; if (px < 2f || px > N - 3 || py < j0 - 2 || py > j1 + 2) break;
                    int i2 = (int)px, j2 = (int)py; float u2 = px - i2, v2 = py - j2; int k2 = j2 * w + i2; float hy = yuk[k2] * (1f - u2) * (1f - v2) + yuk[k2 + 1] * u2 * (1f - v2) + yuk[k2 + w] * (1f - u2) * v2 + yuk[k2 + w + 1] * u2 * v2, fark = hy - h;
                    float kap = Mathf.Max(-fark * .12f, .01f) * hiz * su * 3.2f;
                    if (yuk_ > kap || fark > 0f) { float bir = fark > 0f ? Mathf.Min(fark, yuk_) : (yuk_ - kap) * .3f; yuk_ -= bir; yuk[k] += bir * (1f - u) * (1f - v); yuk[k + 1] += bir * u * (1f - v); yuk[k + w] += bir * (1f - u) * v; yuk[k + w + 1] += bir * u * v; }
                    else { float al = Mathf.Min((kap - yuk_) * .3f, -fark) * .25f; yuk_ += al * 4f; yuk[k] -= al; yuk[k + 1] -= al; yuk[k + w] -= al; yuk[k + w + 1] -= al; }
                    hiz = Mathf.Sqrt(Mathf.Max(.05f, hiz * hiz - fark * .12f)); if (hiz > 5f) hiz = 5f; su *= .975f;
                }
            }
        });
        // korunan alanlara yumuşak geçiş
        var g = (float[])izin.Clone(); for (int t = 0; t < 2; t++) { var o = (float[])g.Clone(); System.Threading.Tasks.Parallel.For(2, w - 2, j => { for (int i = 2; i < w - 2; i++) { float m = 0f; for (int b = -2; b <= 2; b++) for (int a = -2; a <= 2; a++) m += o[(j + b) * w + i + a]; g[j * w + i] = m / 25f; } }); }
        for (int k = 0; k < yuk.Length; k++) yuk[k] = Mathf.Lerp(once[k], Mathf.Clamp(yuk[k], once[k] - 46f, once[k] + 14f), izin[k] * g[k] * g[k]);
    }
    // Dağların birbirine düşürdüğü gölge ve vadi karanlığı açılışta bir kez hesaplanır: gerçek zamanlı gölgenin yetmediği uzaklar da gölgelenir
    float[] golgeH, aoH;
    void IsikHaritasi(int bolum)
    {
        int w = N + 1; golgeH = new float[w * w]; aoH = new float[w * w]; float az = bolum == 3 ? 0f : bolum == 5 || bolum == 2 ? 306f : 304f, yk = bolum == 5 ? 19f : bolum == 2 ? 24f : bolum == 4 ? 46f : bolum == 0 ? 34f : 44f;
        Vector3 g = -(Quaternion.Euler(yk, az, 0f) * Vector3.forward); Vector2 yon = new Vector2(g.x, g.z).normalized; float tan = g.y / Mathf.Sqrt(g.x * g.x + g.z * g.z); float enUst = 0f; foreach (float h in yuk) if (h > enUst) enUst = h;
        System.Threading.Tasks.Parallel.For(0, w, j =>
        {
            for (int i = 0; i < w; i++)
            {
                float h0 = yuk[j * w + i] + 1.5f, ac = 1f; if (bolum != 3) for (float a = 1.5f; a < 420f; a += 1f + a * .02f)
                {
                    float x = i + yon.x * a, z = j + yon.y * a; if (x < 0f || z < 0f || x >= N || z >= N) break; float isin = h0 + a * Hucre * tan; if (isin > enUst) break; int X = (int)x, Z = (int)z; float u = x - X, v = z - Z; int k = Z * w + X;
                    float h = (yuk[k] * (1f - u) + yuk[k + 1] * u) * (1f - v) + (yuk[k + w] * (1f - u) + yuk[k + w + 1] * u) * v; ac = Mathf.Min(ac, .5f + (isin - h) / (a * Hucre * .035f + 1.2f)); if (ac <= 0f) break;
                }
                golgeH[j * w + i] = Mathf.Clamp01(ac); float kapali = 0f;
                for (int d = 0; d < 8; d++) { float cx = Mathf.Cos(d * .7854f), cz = Mathf.Sin(d * .7854f), en = 0f; for (int a = 2; a <= 40; a += a < 8 ? 2 : 8) { int x = Mathf.Clamp(i + Mathf.RoundToInt(cx * a), 0, N), z = Mathf.Clamp(j + Mathf.RoundToInt(cz * a), 0, N); en = Mathf.Max(en, (yuk[z * w + x] - h0) / (a * Hucre)); } kapali += en / Mathf.Sqrt(1f + en * en); }
                aoH[j * w + i] = Mathf.Clamp(1f - kapali / 8f * .85f, .25f, 1f);
            }
        });
    }
    // Tek noktalık sivrilikleri törpüler; geniş sırtlar ve yamaçlar değişmez
    void SivriTorpule()
    {
        int w = N + 1; for (int t = 0; t < 2; t++) { var o = (float[])yuk.Clone(); System.Threading.Tasks.Parallel.For(1, w - 1, j => { for (int i = 1; i < w - 1; i++) { int k = j * w + i; float ort = (o[k - 1] + o[k + 1] + o[k - w] + o[k + w]) * .25f, f = o[k] - ort, sinir = Hucre * .30f; if (Mathf.Abs(f) > sinir) yuk[k] = ort + Mathf.Sign(f) * (sinir + (Mathf.Abs(f) - sinir) * .3f); } }); }
    }
    // Ormanın sıklığı (0..1): ağaçlar da zeminin koyuluğu da aynı haritadan gelir
    float OrmanOrani(int bolum, float x, float z, float h)
    {
        if (h < (suVar ? 9f : 0f) || h > (bolum == 4 ? 380f : 270f)) return 0f; float e = Egim(new Vector3(x, 0f, z)); if (e > .62f) return 0f;
        float n = P(x / 230f, z / 230f) * .7f + P(x / 61f + 7f, z / 61f) * .3f; return Yumusak(.44f, .60f, n + Mathf.Clamp01(e * 1.4f) * .07f) * Yumusak(.62f, .45f, e) * Yumusak(bolum == 4 ? 380f : 270f, bolum == 4 ? 300f : 200f, h);
    }

    static Color L(float r, float g, float b) { return new Color(r, g, b).gamma; }   // doğrusal değerden
    public float GokSiddeti { get; private set; }

    void GokKur(int bolum)
    {
        // Bölümün günün saati: gökyüzü, güneş yönü, sis ve ortam ışığı birlikte seçilir.
        // Pozlama, HDR görüntünün ölçülen ufuk parlaklığına göre: gündüzler aynı parlaklıkta okunur.
        string gok; Vector3 aci; Color isik; float siddet, sis, goksiddet; Color sisRengi, ust, orta, alt;
        switch (bolum)
        {
            case 3: gok = "gece"; aci = new Vector3(38f, 205f, 0f); isik = new Color(.62f, .74f, 1f); siddet = 1.15f; sis = .00016f; sisRengi = L(.040f, .054f, .086f);
                ust = L(.070f, .095f, .160f); orta = L(.050f, .066f, .104f); alt = L(.022f, .026f, .034f); goksiddet = .135f; break;
            case 2: gok = "aksam"; aci = new Vector3(24f, 306f, 0f); isik = new Color(1f, .87f, .70f); siddet = 3.6f; sis = .00016f; sisRengi = L(.44f, .48f, .56f);
                ust = L(.25f, .32f, .46f); orta = L(.26f, .28f, .31f); alt = L(.13f, .12f, .10f); goksiddet = .95f; break;
            case 4: gok = "gunduz"; aci = new Vector3(46f, 304f, 0f); isik = new Color(1f, .95f, .87f); siddet = 3.4f; sis = .00027f; sisRengi = L(.36f, .44f, .56f);
                ust = L(.27f, .35f, .50f); orta = L(.25f, .29f, .35f); alt = L(.13f, .125f, .11f); goksiddet = 1.05f; break;
            case 5: gok = "aksam"; aci = new Vector3(19f, 306f, 0f); isik = new Color(1f, .80f, .57f); siddet = 3.9f; sis = .00026f; sisRengi = L(.50f, .47f, .49f);
                ust = L(.25f, .31f, .44f); orta = L(.27f, .28f, .30f); alt = L(.14f, .12f, .10f); goksiddet = .95f; break;
            default: gok = "gunduz"; aci = new Vector3(bolum == 0 ? 34f : 44f, 304f, 0f); isik = new Color(1f, .94f, .84f); siddet = 3.3f; sis = .00014f; sisRengi = L(.38f, .42f, .50f);
                ust = L(.27f, .34f, .48f); orta = L(.25f, .29f, .33f); alt = L(.13f, .125f, .10f); goksiddet = 1.05f; break;
        }
        if (bolum != 3) { float kat = bolum == 5 ? 1.75f : bolum == 2 ? 1.5f : 1.45f; ust *= kat; orta *= kat; alt *= kat; }     // vadinin gölgesinde de ayrıntı okunur
        var kup = Resources.Load<Cubemap>("Gok/" + gok);
        gokMalzemesi = new Material(Resources.Load<Material>("Malzeme/Gok"));
        gokMalzemesi.SetTexture("_Tex", kup);
        gokMalzemesi.SetFloat("_Exposure", goksiddet); gokMalzemesi.SetFloat("_Rotation", bolum == 3 ? 0f : 288f);     // görüntüdeki güneş, ışığın geldiği yöne
        RenderSettings.skybox = gokMalzemesi;
        RenderSettings.ambientMode = AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = ust; RenderSettings.ambientEquatorColor = orta; RenderSettings.ambientGroundColor = alt;
        RenderSettings.defaultReflectionMode = DefaultReflectionMode.Custom;
        RenderSettings.customReflectionTexture = kup;
        RenderSettings.reflectionIntensity = Mathf.Min(1f, goksiddet); GokSiddeti = goksiddet;
        RenderSettings.fog = true; RenderSettings.fogMode = FogMode.ExponentialSquared; RenderSettings.fogDensity = sis; RenderSettings.fogColor = sisRengi;

        var g = new GameObject("Gunes");
        g.transform.SetParent(transform);
        g.transform.rotation = Quaternion.Euler(aci);
        Gunes = g.AddComponent<Light>();
        Gunes.type = LightType.Directional; Gunes.color = isik; Gunes.intensity = siddet; Gunes.shadows = LightShadows.Soft; Gunes.shadowStrength = .92f;
        RenderSettings.sun = Gunes;

        // Son işleme: film tonu, parlama, kenar karartma, çok hafif gren
        var vo = new GameObject("SonIsleme").AddComponent<Volume>();
        vo.transform.SetParent(transform); vo.isGlobal = true; vo.priority = 10f;
        var p = ScriptableObject.CreateInstance<VolumeProfile>();
        var ton = p.Add<Tonemapping>(true); ton.mode.Override(TonemappingMode.ACES);
        var pr = p.Add<Bloom>(true); pr.threshold.Override(1.1f); pr.intensity.Override(bolum == 3 ? .85f : .35f); pr.scatter.Override(.65f); pr.clamp.Override(9f); pr.highQualityFiltering.Override(true);
        var ve = p.Add<Vignette>(true); ve.intensity.Override(bolum == 3 ? .34f : .23f); ve.smoothness.Override(.5f);
        var r = p.Add<ColorAdjustments>(true); r.postExposure.Override(bolum == 3 ? .30f : 0f); r.contrast.Override(10f); r.saturation.Override(bolum == 3 ? -12f : -4f);
        var sm = p.Add<ShadowsMidtonesHighlights>(true); sm.shadows.Override(bolum == 3 ? new Vector4(.95f, 1f, 1.08f, 0f) : new Vector4(.97f, 1f, 1.05f, .035f)); sm.highlights.Override(new Vector4(1.03f, 1f, .97f, 0f)); var gr = p.Add<FilmGrain>(true); gr.type.Override(FilmGrainLookup.Thin1); gr.intensity.Override(.16f);
        vo.sharedProfile = p;
        GokRengi = sisRengi;
    }
    public Color GokRengi { get; private set; }
    public Material Gok { get { return gokMalzemesi; } }
    public Material Su { get { return suMalzemesi; } }

    // İçinden geçilebilen bulutlar: zirvelerin çevresinde kümeler, vadide sabah pusu
    void BulutlarKur(int bolum)
    {
        var r = new System.Random(40 + bolum); Func<float, float, float> R = (a, b) => a + (float)r.NextDouble() * (b - a); var o = new GameObject("Bulutlar"); o.transform.SetParent(transform); var p = o.AddComponent<ParticleSystem>(); p.Stop(); var mn = p.main; mn.loop = false; mn.playOnAwake = false; mn.maxParticles = 1200; mn.simulationSpace = ParticleSystemSimulationSpace.World;
        var ta = p.textureSheetAnimation; ta.enabled = true; ta.numTilesX = 2; ta.numTilesY = 2; ta.frameOverTime = new ParticleSystem.MinMaxCurve(0f); ta.startFrame = new ParticleSystem.MinMaxCurve(0f, .999f); var e = p.emission; e.enabled = false; var rd = o.GetComponent<ParticleSystemRenderer>(); rd.sharedMaterial = new Material(Resources.Load<Material>("Malzeme/P_Bulut")); if (bolum != 3) rd.sharedMaterial.SetColor("_BaseColor", rd.sharedMaterial.GetColor("_BaseColor") * new Color(1.55f, 1.55f, 1.55f, 1f)); rd.maxParticleSize = 5f; rd.sortMode = ParticleSystemSortMode.Distance; rd.shadowCastingMode = ShadowCastingMode.Off;
        Color aydin = bolum == 2 || bolum == 5 ? new Color(1f, .90f, .80f) : new Color(.93f, .95f, .98f), golge = bolum == 2 || bolum == 5 ? new Color(.70f, .68f, .73f) : new Color(.60f, .65f, .73f); Vector2 ruz = new Vector2(3.2f, 1.1f);
        int kume = bolum == 4 ? 26 : bolum == 5 ? 22 : bolum <= 1 ? 0 : 9;
        for (int q = 0; q < kume; q++)
        {
            float x = R(-2900f, 2900f), z = R(-2900f, 2900f), h = AraziYuksekligi(x, z), y = bolum >= 4 ? Mathf.Max(h + R(20f, 90f), R(330f, 560f)) : R(330f, 520f), b = R(90f, 210f); int n = (int)R(14f, 24f);
            for (int i = 0; i < n; i++) { Vector3 d = new Vector3(R(-1f, 1f), R(-.24f, .34f), R(-1f, 1f)); float isik = Mathf.Clamp01(.55f + d.y * 1.5f); Color c = Color.Lerp(golge, aydin, isik); c.a = R(.16f, .34f); p.Emit(new ParticleSystem.EmitParams { position = new Vector3(x, y, z) + Vector3.Scale(d, new Vector3(b, b * .55f, b)), velocity = new Vector3(ruz.x, 0f, ruz.y), startSize = R(80f, 170f), startLifetime = 9999f, startColor = c, rotation = R(0f, 360f) }, 1); }
        }
        if (bolum < 4) return;
        for (int i = 0; i < 190; i++)
        {   // vadi tabanına oturan ince pus
            float x = R(-2600f, 2600f), z = R(-2600f, 2600f), h = AraziYuksekligi(x, z); if (h > 170f || h < 1f) continue; Color c = aydin; c.a = R(.035f, .085f); p.Emit(new ParticleSystem.EmitParams { position = new Vector3(x, h + R(12f, 44f), z), velocity = new Vector3(1.4f, 0f, .5f), startSize = R(120f, 260f), startLifetime = 9999f, startColor = c, rotation = R(0f, 360f) }, 1);
        }
    }

    void SuKur(int bolum)
    {
        suMalzemesi = new Material(Resources.Load<Material>("Malzeme/Su"));
        suMalzemesi.SetTexture("_Gok", RenderSettings.customReflectionTexture);
        suMalzemesi.SetFloat("_GokSiddet", GokSiddeti);
        suMalzemesi.SetFloat("_GokDonus", bolum == 3 ? 0f : -288f); suMalzemesi.SetFloat("_Dalga", bolum == 3 ? .55f : 1f);
        var ag = new Mesh { name = "Su" };
        float b = 15000f;
        ag.vertices = new[] { new Vector3(-b, 0, -b), new Vector3(-b, 0, b), new Vector3(b, 0, b), new Vector3(b, 0, -b) };
        ag.normals = new[] { Vector3.up, Vector3.up, Vector3.up, Vector3.up };
        ag.triangles = new[] { 0, 1, 2, 0, 2, 3 }; ag.RecalculateBounds();
        var o = new GameObject("Su") { layer = 4 };
        o.transform.SetParent(transform);
        o.AddComponent<MeshFilter>().sharedMesh = ag;
        o.AddComponent<MeshRenderer>().sharedMaterial = suMalzemesi;
    }

    // --------------------------------------------------------------- bitki ve kaya
    class Orman
    {
        public Mesh ag; public Material[] m; public float uzak;
        public readonly Dictionary<int, List<Matrix4x4>> hucreler = new Dictionary<int, List<Matrix4x4>>();
        public readonly List<KeyValuePair<Bounds, Matrix4x4[]>> kume = new List<KeyValuePair<Bounds, Matrix4x4[]>>();
     public Mesh uzakAg; public Material uzakM; }

    Orman Tur(int k)
    {   // kaya: 230 m'ye kadar 2400, ötesinde 260 üçgen
        string y = "Kaya/kaya" + k + "/kaya" + k; var f = Resources.Load<GameObject>(y + "_orta").GetComponentInChildren<MeshFilter>(); var o = new Orman { ag = f.sharedMesh, m = new[] { Resources.Load<Material>("Malzeme/kaya" + k) }, uzak = 1900f, uzakAg = Resources.Load<GameObject>(y + "_uzak").GetComponentInChildren<MeshFilter>().sharedMesh };
        ormanlar.Add(o);
        return o;
    }

    // Taranmış çam: 110 m içinde iğneli gerçek ağ, ötesinde yönüne göre seçilen tek karelik görüntüsü
    const float YakinAgac = 116f;      // gölgelendirici 110 m'de görüntüye geçer; pay, geçişte boşluk bırakmaz
    Orman Cam(int k)
    {
        var o = new Orman { ag = Resources.Load<Mesh>("Agac/agac" + k), m = new[] { Resources.Load<Material>("Malzeme/AgacKabuk" + k), Resources.Load<Material>("Malzeme/AgacIgne" + k) }, uzak = 4600f, uzakM = Resources.Load<Material>("Malzeme/AgacUzak" + k) }; ormanlar.Add(o); return o;
    }
    static void Ek(Orman o, Vector3 p, float olcek, float yaw, float egik = 0f)
    {
        int h = Mathf.FloorToInt((p.x + Boy) / 400f) * 1000 + Mathf.FloorToInt((p.z + Boy) / 400f);
        List<Matrix4x4> l;
        if (!o.hucreler.TryGetValue(h, out l)) o.hucreler[h] = l = new List<Matrix4x4>();
        l.Add(Matrix4x4.TRS(p, Quaternion.Euler(egik, yaw, egik * .6f), Vector3.one * olcek));
    }

    void BitkiKur(int bolum)
    {
        var r = new System.Random(100 + bolum);
        Func<float, float, float> R = (a, b) => a + (float)r.NextDouble() * (b - a);
        Orman[] cam = { Cam(0), Cam(1), Cam(2) };
        Orman[] kaya = { Tur(1), Tur(2), Tur(3) };
        float[] kb = new float[3];
        for (int i = 0; i < 3; i++) kb[i] = 1f / Mathf.Max(.01f, kaya[i].ag.bounds.size.magnitude);
        for (int i = 0; i < 270000; i++)
        {
            float x = R(-3300f, 3300f), z = R(-3300f, 3300f);
            float h = Oku(x, z), o = OrmanOrani(bolum, x, z, h);
            if (o <= 0f || r.NextDouble() > o * .55f + .004f || YolMaskesi(bolum, x, z) > 0f || AcikAlan(bolum, x, z)) continue;      // ağaçlar kümeler hâlinde
            { double q = r.NextDouble(); int k = q < .46 ? 0 : q < .84 ? 1 : 2; float olc = R(.62f, 1.18f) * (o > .5f ? 1f : .85f); Ek(cam[k], new Vector3(x, h - (k == 0 ? R(1.2f, 4.2f) : R(.6f, 2.6f)) * olc, z), olc, R(0f, 360f)); }
        }
        for (int i = 0; i < 2600; i++)
        {
            float x = R(-3000f, 3000f), z = R(-3000f, 3000f), h = Oku(x, z), e = Egim(new Vector3(x, 0f, z));
            if (h < -3f || e < .16f && r.NextDouble() < .75 || YolMaskesi(bolum, x, z) > 0f || AcikAlan(bolum, x, z)) continue;
            int k = r.Next(3); float boy = R(2f, 9f) * (r.NextDouble() < .08 ? 2.4f : 1f);
            Ek(kaya[k], new Vector3(x, h - boy * .12f, z), boy * kb[k], R(0f, 360f), R(-15f, 15f));
        }
        UzakOrmanKur();
        foreach (var o in ormanlar)
            foreach (var l in o.hucreler.Values)
                for (int i = 0; i < l.Count; i += 500)
                {
                    var dizi = l.GetRange(i, Mathf.Min(500, l.Count - i)).ToArray();
                    var b = new Bounds(dizi[0].GetColumn(3), Vector3.zero);
                    foreach (var m in dizi) b.Encapsulate(m.GetColumn(3));
                    b.Expand(30f);
                    o.kume.Add(new KeyValuePair<Bounds, Matrix4x4[]>(b, dizi));
                }
    }

    // Uzak ağaçlar: 1 km'lik bölgelerde tek ağ. Kamerayla ilgili bütün iş gölgelendiricide, işlemciye yük yok.
    readonly List<MeshRenderer> uzakOrman = new List<MeshRenderer>();
    void UzakOrmanKur()
    {
        var kok = new GameObject("UzakOrman").transform; kok.SetParent(transform);
        foreach (var o in ormanlar)
        {
            if (o.uzakM == null) continue; var bolge = new Dictionary<int, List<Matrix4x4>>();
            foreach (var l in o.hucreler.Values) foreach (var m in l) { int h = Mathf.FloorToInt((m.m03 + Boy) / 1000f) * 100 + Mathf.FloorToInt((m.m23 + Boy) / 1000f); List<Matrix4x4> q; if (!bolge.TryGetValue(h, out q)) bolge[h] = q = new List<Matrix4x4>(); q.Add(m); }
            foreach (var l in bolge.Values)
            {
                int n = l.Count; var v = new Vector3[n * 4]; var no = new Vector3[n * 4]; var u = new Vector2[n * 4]; var t = new int[n * 6]; var b = new Bounds(l[0].GetColumn(3), Vector3.zero);
                for (int i = 0; i < n; i++)
                {
                    Matrix4x4 m = l[i]; Vector3 p = m.GetColumn(3); float olc = ((Vector3)m.GetColumn(1)).magnitude; Vector3 yon = new Vector3(m.m00 / olc, m.m02 / olc, olc); b.Encapsulate(p);
                    for (int c = 0; c < 4; c++) { v[i * 4 + c] = p; no[i * 4 + c] = yon; u[i * 4 + c] = new Vector2(c < 2 ? -1f : 1f, c == 0 || c == 3 ? -1f : 1f); }
                    t[i * 6] = i * 4; t[i * 6 + 1] = i * 4 + 1; t[i * 6 + 2] = i * 4 + 2; t[i * 6 + 3] = i * 4; t[i * 6 + 4] = i * 4 + 2; t[i * 6 + 5] = i * 4 + 3;
                }
                b.Expand(48f); var ag = new Mesh { name = "UzakOrman", indexFormat = n > 16000 ? IndexFormat.UInt32 : IndexFormat.UInt16 }; ag.vertices = v; ag.normals = no; ag.uv = u; ag.uv2 = new Vector2[n * 4]; ag.triangles = t; ag.bounds = b; ag.UploadMeshData(true);
                var g = new GameObject("Orman") { layer = 2 }; g.transform.SetParent(kok); g.AddComponent<MeshFilter>().sharedMesh = ag; var mr = g.AddComponent<MeshRenderer>(); mr.sharedMaterial = o.uzakM; mr.shadowCastingMode = ShadowCastingMode.On; uzakOrman.Add(mr);
            }
        }
    }

    static bool AcikAlan(int b, float x, float z)
    {
        if (b <= 1) return Mathf.Abs(x) < 110f && z > -520f && z < 420f || Mathf.Abs(x - 520f) < 40f && Mathf.Abs(z - 820f) < 40f || Mathf.Abs(x + 600f) < 70f && Mathf.Abs(z - 550f) < 70f;
        if (b == 2) { if (Mathf.Abs(x) < 120f && z < -1000f && z > -2050f) return true; foreach (var m in Mevziler2) if ((m - new Vector2(x, z)).sqrMagnitude < 90f * 90f) return true; return YolaUzaklik(x, z) < 22f; }
        if (b == 3) return Mathf.Abs(x + 620f) < 120f && z < -420f && z > -1500f || Mathf.Abs(z - 300f) < 60f && Mathf.Abs(x) < 480f;
        if (b == 4) return Mathf.Abs(x - RayX(z)) < 26f || Mathf.Abs(x - RayX(-2050f) - 210f) < 110f && z < -1500f && z > -2600f;
        return z > -120f && Mathf.Abs(x) < 900f;
    }

    readonly Matrix4x4[] yakinD = new Matrix4x4[500];
    static readonly Plane[] duzlem = new Plane[6];
    void Update()
    {
        var kam = Camera.main;
        if (kam == null) return;
        GeometryUtility.CalculateFrustumPlanes(kam, duzlem);
        Vector3 k = kam.transform.position; AraziDuzey(k);
        foreach (var o in ormanlar)
            foreach (var c in o.kume)
            {
                float d = Mathf.Sqrt(c.Key.SqrDistance(k));
                if (d > (o.uzakM != null ? YakinAgac : o.uzak) || !GeometryUtility.TestPlanesAABB(duzlem, c.Key) && d > 160f) continue;
                if (o.uzakM != null)
                {
                    int ny = 0; foreach (var m in c.Value) { float dx = m.m03 - k.x, dy = m.m13 + 8f - k.y, dz = m.m23 - k.z; if (dx * dx + dy * dy + dz * dz < YakinAgac * YakinAgac) yakinD[ny++] = m; }
                    if (ny > 0) for (int s = 0; s < 2; s++) Graphics.RenderMeshInstanced(new RenderParams(o.m[s]) { worldBounds = c.Key, shadowCastingMode = ShadowCastingMode.Off, receiveShadows = true }, o.ag, s, yakinD, ny);
                    continue;
                }
                if (d > 230f) { Graphics.RenderMeshInstanced(new RenderParams(o.m[0]) { worldBounds = c.Key, shadowCastingMode = d < 420f ? ShadowCastingMode.On : ShadowCastingMode.Off, receiveShadows = true }, o.uzakAg, 0, c.Value); continue; }
                for (int s = 0; s < o.ag.subMeshCount; s++)
                {
                    var rp = new RenderParams(o.m[Mathf.Min(s, o.m.Length - 1)])
                    { worldBounds = c.Key, shadowCastingMode = d < 450f ? ShadowCastingMode.On : ShadowCastingMode.Off, receiveShadows = true };
                    Graphics.RenderMeshInstanced(rp, o.ag, s, c.Value);
                }
            }
    }

    void OnDestroy() { if (Ben == this) Ben = null; }

    // Model yerleştirir; çarpışma istenirse her ağ kendi biçimiyle çarpışır.
    public static GameObject Koy(string model, Vector3 konum, float yaw, int katman = Katman.Yapi, bool carpisma = true, float olcek = 1f)
    {
        var o = Instantiate(Resources.Load<GameObject>("Modeller/" + model), konum, Quaternion.Euler(0f, yaw, 0f));
        o.name = model; o.transform.localScale = Vector3.one * olcek;
        foreach (var f in o.GetComponentsInChildren<MeshFilter>())
        {
            f.gameObject.layer = katman;
            if (carpisma) f.gameObject.AddComponent<MeshCollider>();
        }
        return o;
    }
}
