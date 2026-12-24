using System.Collections.Generic;
using UnityEngine;

// İkmal treni: rayı yay uzunluğuyla izler, virajda raydan çıkmaz. Güvenli bölgeye 300 saniyede varır.
public class Tren : MonoBehaviour
{
    public const float BasZ = -2150f, SonZ = 2150f, Sure = 300f;
    static readonly float[] dizilis = { 0f, 13.6f, 23.8f, 34f, 44.2f };   // lokomotif + 4 vagon (m)
    private readonly List<Transform> araclar = new List<Transform>(); private float[] yay; private float duman, gecikme = -1f, birikenHasar;
    public float Yol { get; private set; } public float Uzunluk { get; private set; }
    public float KalanSure { get { return (Uzunluk - Yol) / (Uzunluk / Sure); } }
    public Saglik Can { get; private set; } public bool Vardi { get; private set; } public bool Durdu { get { return Can.Olu; } }
    private Ses.Dongu ses; private float kalkis;

    public static Tren Kur()
    {
        var t = new GameObject("Tren").AddComponent<Tren>();
        t.Can = t.gameObject.AddComponent<Saglik>(); t.Can.Ayarla(100f);
        t.yay = new float[1200]; Vector3 once = Nokta(BasZ);
        for (int i = 1; i < t.yay.Length; i++) { Vector3 p = Nokta(Mathf.Lerp(BasZ, SonZ, i / 1199f)); t.yay[i] = t.yay[i - 1] + Vector3.Distance(p, once); once = p; }
        t.Uzunluk = t.yay[1199];
        for (int i = 0; i < dizilis.Length; i++)
        {
            var a = Dunya.Koy(i == 0 ? "Lokomotif" : "Vagon", Vector3.zero, 0f, Katman.Yapi, false).transform;
            a.SetParent(t.transform); t.araclar.Add(a);
            var k = a.gameObject.AddComponent<BoxCollider>(); k.center = new Vector3(0f, 2.4f, 0f); k.size = new Vector3(3f, 4.6f, i == 0 ? 14.5f : 9.4f);
        }
        t.ses = Ses.DonguBaslat(t.araclar[0].gameObject, "tren", 1f, 1f, 45f);
        t.Yol = 46f; t.Diz(); RayAgi();
        return t;
    }
    static Vector3 Nokta(float z) { return new Vector3(Dunya.RayX(z), Dunya.RayY(z) + .55f, z); }
    float ZBul(float s)
    {
        s = Mathf.Clamp(s, 0f, Uzunluk); int a = 0, b = yay.Length - 1;
        while (b - a > 1) { int m = (a + b) / 2; if (yay[m] <= s) a = m; else b = m; }
        return Mathf.Lerp(BasZ, SonZ, (a + Mathf.InverseLerp(yay[a], yay[b], s)) / 1199f);
    }
    public Vector3 Konum(float s) { return Nokta(ZBul(s)); }
    public Vector3 Bas { get { return araclar[0].position; } }
    public Vector3 EnYakinVagon(Vector3 p) { Vector3 en = Bas; foreach (var a in araclar) if ((a.position - p).sqrMagnitude < (en - p).sqrMagnitude) en = a.position; return en; }

    void Diz()
    {
        for (int i = 0; i < araclar.Count; i++)
        {
            float s = Yol - dizilis[i]; float yari = i == 0 ? 5f : 3f;       // iki bojinin arası: araç kirişi izler
            Vector3 on = Konum(s + yari), arka = Konum(s - yari);
            araclar[i].SetPositionAndRotation((on + arka) * .5f, Quaternion.LookRotation(on - arka));
        }
    }

    public void Vur(float h, float sonra) { birikenHasar += h; gecikme = Mathf.Max(gecikme, sonra); }

    void Update()
    {
        if (gecikme > 0f && (gecikme -= Time.deltaTime) <= 0f)
        {
            Vector3 k = araclar[Random.Range(0, araclar.Count)].position + Vector3.up * 2f;
            Efekt.Ates(k, 4f, 8); Efekt.KaraDuman(k, 4f, 4); Efekt.Kivilcim(k, Vector3.up, 12); Ses.Cal("patlama", .7f, k, 1.3f);
            Can.Vur(birikenHasar); birikenHasar = 0f;
        }
        if (Durdu) { ses.siddet = 0f; if ((duman -= Time.deltaTime) < 0f) { duman = .1f; Efekt.Duman(araclar[0].position + Vector3.up * 3f, Vector3.up * 8f, 5f, 7f, 1f, .6f); } return; }
        if (Vardi) { ses.siddet = Mathf.MoveTowards(ses.siddet, 0f, Time.deltaTime * .3f); return; }
        Yol += Uzunluk / Sure * Time.deltaTime;
        if (Yol >= Uzunluk) { Yol = Uzunluk; Vardi = true; Ses.Cal("duduk", 1f, Bas); }
        Diz();
        if ((duman -= Time.deltaTime) < 0f)
        { duman = .09f; Transform l = araclar[0]; Efekt.Duman(l.TransformPoint(0f, 5f, 5.8f), Vector3.up * 7f + l.forward * 5f, 2.6f, 6f, .55f, .5f); }
    }

    // Ray, travers ve balast tek ağda: kalkıştan güvenli bölgeye kesintisiz
    static void RayAgi()
    {
        var kok = new GameObject("Ray").transform; Material celik = Resources.Load<Material>("Malzeme/celik"), ahsap = Resources.Load<Material>("Malzeme/ahsap"), cakil = Resources.Load<Material>("Malzeme/balast");
        for (float z = BasZ - 120f; z < SonZ + 160f; z += 120f)
        {
            var v = new List<Vector3>(); var n = new List<Vector3>(); var u = new List<Vector2>(); var t = new[] { new List<int>(), new List<int>(), new List<int>() };
            System.Action<int, Vector3, Vector3, Vector3, float, float> kutu = (m, a, b, sag, g, y) =>
            {
                int k = v.Count; Vector3 yy = Vector3.up * y;
                Vector3[] q = { a - sag * g, a - sag * g + yy, a + sag * g + yy, a + sag * g, b - sag * g, b - sag * g + yy, b + sag * g + yy, b + sag * g };
                int[,] f = { { 1, 5, 6, 2 }, { 0, 4, 5, 1 }, { 2, 6, 7, 3 }, { 0, 1, 2, 3 }, { 4, 7, 6, 5 } }; Vector3[] nn = { Vector3.up, -sag, sag, (a - b).normalized, (b - a).normalized };
                for (int i = 0; i < 5; i++) { int o = v.Count; for (int j = 0; j < 4; j++) { v.Add(q[f[i, j]]); n.Add(nn[i]); u.Add(new Vector2(j % 3 == 0 ? 0f : 1f, j < 2 ? 0f : 1f)); } t[m].AddRange(new[] { o, o + 1, o + 2, o, o + 2, o + 3 }); }
            };
            for (float s = z; s < z + 120f; s += 6f)
            {
                Vector3 a = Nokta(s), b = Nokta(s + 6f), y = (b - a).normalized, sag = Vector3.Cross(Vector3.up, y);
                kutu(2, a + Vector3.down * .95f, b + Vector3.down * .95f, sag, 2.1f, .62f);
                foreach (float r in new[] { -.85f, .85f }) kutu(0, a + sag * r + Vector3.down * .20f, b + sag * r + Vector3.down * .20f, sag, .06f, .2f);
                for (int i = 0; i < 6; i++) { Vector3 m = Vector3.Lerp(a, b, (i + .5f) / 6f) + Vector3.down * .36f; kutu(1, m - y * .13f, m + y * .13f, sag, 1.35f, .17f); }
            }
            var ag = new Mesh(); ag.SetVertices(v); ag.SetNormals(n); ag.SetUVs(0, u); ag.subMeshCount = 3; for (int i = 0; i < 3; i++) ag.SetTriangles(t[i], i); ag.RecalculateBounds();
            var o2 = new GameObject("RayParcasi"); o2.transform.SetParent(kok); o2.AddComponent<MeshFilter>().sharedMesh = ag; o2.AddComponent<MeshRenderer>().sharedMaterials = new[] { celik, ahsap, cakil };
        }
    }
}
