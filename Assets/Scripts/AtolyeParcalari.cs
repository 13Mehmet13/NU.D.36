using UnityEngine;

// 1. ve 2. haftanın bonus görevlerinin küçük parçaları.

// 1. hafta: uçağı ileri götürür. Vector3.forward yerel eksendir; Time.deltaTime hızı kare hızından ayırır.
public class Ilerle : MonoBehaviour
{
    [SerializeField] private float hiz = 9f; public float Gidilen { get; private set; }
    private void Update() { transform.Translate(Vector3.forward * hiz * Time.deltaTime); Gidilen += hiz * Time.deltaTime; }
}

// 1. hafta: pilotun atkısı. Parçalar yayla bağlıdır; pervane rüzgârı geriye savurur.
public class Atki : MonoBehaviour
{
    const int N = 22, K = 9; const float Boy = .030f;                                          // boyuna 22 halka, enine 9 nokta: kumaş enine de kıvrılır
    readonly Vector3[] p = new Vector3[N], v = new Vector3[N]; Mesh ag; Vector3[] kose; public float Ruzgar; public float Evre; GameObject cizim; Vector3 sonEn;
    public static Atki Kur(Transform ebeveyn, Vector3 yer, float evre)
    {
        var g = new GameObject("Atki"); g.transform.SetParent(ebeveyn, false); g.transform.localPosition = yer; var a = g.AddComponent<Atki>(); a.Evre = evre; return a;
    }
    void Start()
    {
        for (int i = 0; i < N; i++) p[i] = transform.position - transform.forward * i * Boy;
        ag = new Mesh { name = "Atki" }; ag.MarkDynamic(); int Y = N * K; kose = new Vector3[Y * 2]; var uv = new Vector2[Y * 2]; var t = new int[(N - 1) * (K - 1) * 12]; int n = 0;      // iki yüz ayrı köşelerle: arka yüz de doğru ışık alır
        for (int i = 0; i < N; i++) for (int k = 0; k < K; k++)
        {
            int q = i * K + k; uv[q] = uv[Y + q] = new Vector2(k * .05f, i * .10f); if (i == N - 1 || k == K - 1) continue;
            t[n++] = q; t[n++] = q + K; t[n++] = q + 1; t[n++] = q + 1; t[n++] = q + K; t[n++] = q + K + 1;
            int r = Y + q; t[n++] = r; t[n++] = r + 1; t[n++] = r + K; t[n++] = r + 1; t[n++] = r + K + 1; t[n++] = r + K;
        }
        ag.vertices = kose; ag.uv = uv; ag.triangles = t; cizim = new GameObject("AtkiAgi"); cizim.AddComponent<MeshFilter>().sharedMesh = ag; cizim.AddComponent<MeshRenderer>().sharedMaterial = Resources.Load<Material>("Malzeme/Atki");
    }
    void LateUpdate()
    {
        float dt = Mathf.Min(Time.deltaTime, .033f), n = Time.time; if (dt <= 0f) return; p[0] = transform.position; Vector3 geri = -transform.forward;
        for (int i = 1; i < N; i++)
        {
            float s = (float)i / N; Vector3 dalga = transform.up * (Mathf.PerlinNoise(n * 3.4f + Evre, s * 2.2f - n * 2.6f) - .42f) * 30f + transform.right * (Mathf.PerlinNoise(s * 2f - n * 2.2f, n * 1.9f + Evre) - .5f) * 28f;
            v[i] += (Vector3.down * 9.81f + (geri * 62f + transform.up * 9f + dalga) * Ruzgar) * dt; v[i] *= Mathf.Exp(-3.2f * dt); Vector3 once = p[i]; p[i] += v[i] * dt; Vector3 d = p[i] - p[i - 1]; p[i] = p[i - 1] + d.normalized * Boy;
            Vector3 y = transform.parent.InverseTransformPoint(p[i]); if (y.y < -.165f) { y.y = -.165f; if (y.z > -.12f) y.z = -.12f; p[i] = transform.parent.TransformPoint(y); }          // gövdenin sırtına yatar, içine girmez
            v[i] = (p[i] - once) / dt;
        }
        if (sonEn == Vector3.zero) sonEn = transform.right;
        for (int i = 0; i < N; i++)
        {
            Vector3 d = (p[Mathf.Min(N - 1, i + 1)] - p[Mathf.Max(0, i - 1)]).normalized, en = Vector3.ProjectOnPlane(transform.right, d); en = en.sqrMagnitude < .01f ? sonEn : en.normalized; sonEn = en;
            float s = i / (N - 1f); en = Quaternion.AngleAxis((12f + Mathf.Sin(n * 4f + i * .35f + Evre) * 24f * s) * Mathf.Clamp01(Ruzgar * 2f), d) * en; Vector3 dik = Vector3.Cross(d, en);
            float gen = Mathf.Lerp(.026f, .070f, Mathf.Sqrt(s)), kat = Mathf.Lerp(.013f, .007f, s);                    // boyunda büzülü, uçta açık
            for (int k = 0; k < K; k++) { float u = k / (K - 1f) * 2f - 1f; kose[i * K + k] = kose[N * K + i * K + k] = p[i] + en * u * gen + dik * kat * (Mathf.Sin(u * 5.2f + Evre + s * 2.5f + n * 1.7f * Ruzgar) + .4f * Mathf.Sin(u * 11f + s * 6f + Evre * 2f)); }
        }
        ag.vertices = kose; ag.RecalculateNormals(); ag.RecalculateBounds();
    }
    void OnDestroy() { if (cizim) Destroy(cizim); if (ag) Destroy(ag); }
}

// 2. hafta: ebeveyni dönünce uçağın çevresinde dolanan küçük küre (yerel uzay örneği).
public class Uydu : MonoBehaviour
{
    [SerializeField] private float hiz = 70f; Transform kure;
    public static Uydu Kur(Transform ucak, float yaricap)
    {
        var g = new GameObject("UyduEkseni"); g.transform.SetParent(ucak, false); g.transform.localPosition = new Vector3(0f, 1f, 0f); var u = g.AddComponent<Uydu>(); var k = GameObject.CreatePrimitive(PrimitiveType.Sphere); Destroy(k.GetComponent<Collider>()); k.name = "Uydu"; k.transform.SetParent(g.transform, false); k.transform.localPosition = new Vector3(yaricap, 0f, 0f); k.transform.localScale = Vector3.one * .7f; k.GetComponent<Renderer>().sharedMaterial = Resources.Load<Material>("Malzeme/pirinc"); u.kure = k.transform; return u;
    }
    public Vector3 Yerel { get { return transform.parent.InverseTransformPoint(kure.position); } } public Vector3 Dunyada { get { return kure.position; } }
    void Update() { transform.Rotate(0f, hiz * Time.deltaTime, 0f, Space.Self); }
}

// 2. hafta: uçaksavarın yalnız vektörle uçan mermisi. Hedef konideyken yön = (hedefin varacağı yer - namlu).normalized.
public class TopcuAtes : MonoBehaviour
{
    [SerializeField] private float aralik = .9f, mermiHizi = 120f; public Radar Radar; public Transform Hedef; public int Atilan { get; private set; } public int Isabet { get; private set; } float sayac; Vector3 onceki, hedefHizi;
    class Kure { public Transform t; public Vector3 yon; public float yol; } readonly Kure[] havuz = new Kure[10];
    void Start()
    {
        for (int i = 0; i < havuz.Length; i++) { var g = GameObject.CreatePrimitive(PrimitiveType.Sphere); Destroy(g.GetComponent<Collider>()); g.name = "VektorMermi"; g.transform.localScale = Vector3.one * .9f; g.GetComponent<Renderer>().sharedMaterial = Resources.Load<Material>("Malzeme/VektorMermi"); g.SetActive(false); havuz[i] = new Kure { t = g.transform }; }
    }
    void Update()
    {
        Vector3 namlu = transform.position + Vector3.up * 3f; sayac -= Time.deltaTime;
        if (Time.deltaTime > 0f) { if (onceki != Vector3.zero) hedefHizi = Vector3.Lerp(hedefHizi, (Hedef.position - onceki) / Time.deltaTime, Time.deltaTime * 6f); onceki = Hedef.position; }
        Vector3 varis = Hedef.position + hedefHizi * (Vector3.Distance(Hedef.position, namlu) / mermiHizi);      // mermi varana kadar hedefin alacağı yol
        if (Radar.Goruyor && sayac <= 0f) foreach (var k in havuz) if (!k.t.gameObject.activeSelf) { sayac = aralik; Atilan++; k.t.position = namlu; k.yon = (varis - namlu).normalized; k.yol = 0f; k.t.gameObject.SetActive(true); Efekt.Namlu(namlu + k.yon * 2f, Vector3.zero); Ses.Cal("top", .5f, namlu); break; }
        foreach (var k in havuz)
        {
            if (!k.t.gameObject.activeSelf) continue; float adim = mermiHizi * Time.deltaTime; k.t.position += k.yon * adim; k.yol += adim;
            bool degdi = (Hedef.position - k.t.position).sqrMagnitude < 9f; if (degdi) { Isabet++; Efekt.Kivilcim(k.t.position, -k.yon, 18, 16f); Ses.Cal("isabet", .7f, k.t.position); } if (degdi || k.yol > 320f) k.t.gameObject.SetActive(false);
        }
    }
}
