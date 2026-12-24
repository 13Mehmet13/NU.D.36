using System.Collections.Generic;
using UnityEngine;

// Prosedürel ışıldak: tarar, sesi duyunca öncü noktaya döner, yakalarsa izler.
public class Isildak : MonoBehaviour
{
    public const float Menzil = 1200f;                 // 6 kare
    const float YariAci = 3.2f;
    static readonly List<Isildak> hepsi = new List<Isildak>();
    public static bool UcakIsikta { get { foreach (var i in hepsi) if (i.Yakaladi) return true; return false; } }

    public SesDinleyici Kulak;
    public bool Yakaladi { get; private set; }
    public float TabanYon;
    private Transform kafa; private Light isik; private Renderer huzme; private Saglik saglik; private float tut, faz;

    private void OnEnable() { hepsi.Add(this); }
    private void OnDisable() { hepsi.Remove(this); }

    public void Kur(float yon, SesDinleyici kulak)
    {
        TabanYon = yon; Kulak = kulak; faz = yon;
        kafa = transform.Find("Kafa"); saglik = GetComponent<Saglik>();
        var g = new GameObject("Huzme"); g.transform.SetParent(kafa, false);
        g.AddComponent<MeshFilter>().sharedMesh = KoniAgi();
        huzme = g.AddComponent<MeshRenderer>(); huzme.sharedMaterial = Resources.Load<Material>("Malzeme/Huzme");
        huzme.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        isik = g.AddComponent<Light>(); isik.type = LightType.Spot; isik.range = Menzil; isik.spotAngle = YariAci * 2.4f; isik.innerSpotAngle = YariAci * 1.6f;
        isik.color = new Color(1f, .96f, .84f); isik.intensity = 260000f; isik.shadows = LightShadows.None;
        if (saglik) saglik.Oldu += () => { huzme.enabled = isik.enabled = false; Yakaladi = false; Patlama.Yarat(transform.position + Vector3.up * 2f, 9f, 0f, 0); Oyun.Yonetici.DusmanSustu(gameObject, "isildak"); };
        kafa.rotation = Quaternion.Euler(-28f, yon, 0f);
    }

    // 66 köşe, 64 üçgen: V değeri lambada 0, menzilin ucunda 1
    static Mesh koni;
    static Mesh KoniAgi()
    {
        if (koni != null) return koni;
        const int n = 32; var v = new Vector3[66]; var u = new Vector2[66]; var nr = new Vector3[66]; var t = new int[64 * 3];
        float r1 = Menzil * Mathf.Tan(YariAci * Mathf.Deg2Rad);
        for (int i = 0; i <= n; i++)
        {
            float a = i * Mathf.PI * 2f / n; Vector3 d = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f);
            v[i] = d * .95f + Vector3.forward * .6f; v[i + 33] = d * r1 + Vector3.forward * Menzil; nr[i] = nr[i + 33] = d;
            u[i] = new Vector2((float)i / n, 0f); u[i + 33] = new Vector2((float)i / n, 1f);
            if (i == n) break;
            int k = i * 6; t[k] = i; t[k + 1] = i + 33; t[k + 2] = i + 1; t[k + 3] = i + 1; t[k + 4] = i + 33; t[k + 5] = i + 34;
        }
        koni = new Mesh { name = "IsikKonisi", vertices = v, uv = u, normals = nr, triangles = t }; koni.RecalculateBounds();
        return koni;
    }

    public void Kapat() { if (huzme) huzme.enabled = isik.enabled = false; Yakaladi = false; enabled = false; }

    private void Update()
    {
        var u = Oyun.Ucak;
        if (saglik != null && saglik.Olu || u == null || u.Carpti) { Yakaladi = false; return; }
        Vector3 fark = u.transform.position - kafa.position; float uz = fark.magnitude;
        bool gorur = uz < Menzil && u.Durum == UcusKontrol.Faz.Havada && !Oyun.Yonetici.Gizli(u.transform.position)
                     && Vector3.Angle(kafa.forward, fark) < YariAci && !Physics.Raycast(kafa.position + kafa.forward * 3f, fark / uz, uz - 5f, Katman.Engel, QueryTriggerInteraction.Ignore);
        tut = gorur ? .7f : tut - Time.deltaTime;
        if (gorur && !Yakaladi) { Ses.Cal("tik", .9f, kafa.position); OlayKaydi.Yaz("isildak_yakaladi"); }
        Yakaladi = tut > 0f && !Oyun.Yonetici.Gizli(u.transform.position);

        Quaternion hedef; float hiz;
        if (Yakaladi) { hedef = Quaternion.LookRotation(fark + u.HizVektoru * .1f); hiz = 24f; }
        else if (Kulak != null && Kulak.Duyuyor && Vector3.Distance(kafa.position, Kulak.DuyulanKonum) < Menzil)
        {
            // Kulak geçmişi duyar: ışık, tahmini öncü noktanın çevresinde arar
            Vector3 n = Kulak.DuyulanKonum + u.HizVektoru * Kulak.Gecikme * .7f;
            n += new Vector3(Mathf.Sin(Time.time * 1.3f + faz), Mathf.Cos(Time.time * 1.7f + faz) * .6f, Mathf.Cos(Time.time * 1.1f + faz)) * 55f;
            hedef = Quaternion.LookRotation(n - kafa.position); hiz = 13f;
        }
        else { hedef = Quaternion.Euler(-24f - 9f * Mathf.Sin(Time.time * .31f + faz), TabanYon + 62f * Mathf.Sin(Time.time * .17f + faz), 0f); hiz = 16f; }
        kafa.rotation = Quaternion.RotateTowards(kafa.rotation, hedef, hiz * Time.deltaTime);
    }
}
