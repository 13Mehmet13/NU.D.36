using System;
using System.Collections.Generic;
using UnityEngine;

// Uçağın kendi kokpiti: panel ve kumandalar Blender'dan gelir, saatlerin yüzü ve ibresi burada kurulur.
// İbreler gerçek uçuş değerlerini izler ve yaylıdır: ani değişimde aşar, motorla titrer.
public class Kokpit : MonoBehaviour
{
    [Serializable] public class KadranYeri { public string tip; public float x, y, z, r, egim; }
    [Serializable] public class Plan { public Vector3 goz; public KadranYeri[] kadranlar; }

    // Yayla sönümlü ibre: gerçek bir göstergenin ataleti
    public struct Ibre
    {
        public float Aci, hiz; bool basladi;
        public float Izle(float hedef, float dt, float sertlik = 60f, float sonum = 9f)
        {
            if (!basladi) { basladi = true; Aci = hedef; } dt = Mathf.Min(dt, .033f);
            hiz += ((hedef - Aci) * sertlik - hiz * sonum) * dt; return Aci += hiz * dt;
        }
    }
    class Saat { public string tip; public Transform kol, kol2; public Ibre i, i2; public Mesh kart; public Transform top; }

    readonly List<Saat> saatler = new List<Saat>(); readonly List<Renderer> gosterge = new List<Renderer>();
    static readonly Dictionary<string, Material> malzemeler = new Dictionary<string, Material>(); static Mesh disk, ibreAg, kisaIbre, kare;
    Light lamba; Material disCam, icCam; readonly List<Renderer> camlar = new List<Renderer>(); bool icerde;
    Transform lovye, gaz, trim, pedSag, pedSol; Quaternion lov0, gaz0, trim0; Vector3 ps0, pl0; UcakVerisi veri; UcusKontrol u; Saglik can; Transform model;
    float yagIsi = 38f, suIsi = 70f, yakit = 3.6f, fren = 165f, trimAci, oncekiYaw, donusHizi, kayma;
    public Vector3 Goz { get; private set; } public float Devir { get; private set; }

    // Modelin eski sade iç döşemesini söker, uçağın kendi kokpitini takar
    public static Kokpit Tak(Transform model, UcakVerisi v)
    {
        var onek = Resources.Load<GameObject>("Modeller/Kokpit_" + v.kokpit); if (onek == null) return null;
        Vector3 a = v.icEnAz, b = v.icEnCok; Enkaz.Ayir(model, p => p.x > a.x && p.x < b.x && p.y > a.y && p.y < b.y && p.z > a.z && p.z < b.z, null, true);
        var g = Instantiate(onek, model, false); g.name = "Kokpit"; foreach (var f in g.GetComponentsInChildren<MeshFilter>()) f.gameObject.layer = Katman.Ucak;
        var k = g.AddComponent<Kokpit>(); k.Kur(model, v); return k;
    }

    void Kur(Transform m, UcakVerisi v)
    {
        model = m; veri = v; var p = JsonUtility.FromJson<Plan>(Resources.Load<TextAsset>("Kokpit/" + v.kokpit).text); Goz = p.goz;
        lovye = transform.Find("Lovye"); gaz = transform.Find("Gaz"); trim = transform.Find("Trim"); pedSag = transform.Find("Pedal_Sag"); pedSol = transform.Find("Pedal_Sol");
        lov0 = lovye.localRotation; gaz0 = gaz.localRotation; trim0 = trim.localRotation; ps0 = pedSag.localPosition; pl0 = pedSol.localPosition;
        if (disk == null) { disk = Disk(48); ibreAg = IbreAg(.80f, .040f, .24f); kisaIbre = IbreAg(.52f, .060f, .18f); kare = Yuvarlak(); }
        foreach (var k in p.kadranlar) SaatKur(k);
        // Panel lambası: gölgede kalan saatler okunur kalsın
        lamba = new GameObject("PanelLambasi").AddComponent<Light>(); lamba.transform.SetParent(transform, false); lamba.transform.localPosition = Goz + new Vector3(0f, -.06f, .12f); lamba.type = LightType.Point; lamba.range = 1.5f; lamba.intensity = v.kadranStili == "fosfor" ? .30f : .36f; lamba.color = new Color(1f, .93f, .82f); lamba.shadows = LightShadows.None; lamba.enabled = false;
        foreach (var r in m.GetComponentsInChildren<Renderer>()) { var ms = r.sharedMaterials; for (int i = 0; i < ms.Length; i++) if (ms[i] != null && ms[i].name == "cam") { camlar.Add(r); break; } } disCam = Resources.Load<Material>("Malzeme/cam"); icCam = Resources.Load<Material>("Malzeme/camIc");
    }
    public void Bagla(UcusKontrol ucus) { u = ucus; can = ucus.GetComponent<Saglik>(); oncekiYaw = ucus.transform.eulerAngles.y; }

    void SaatKur(KadranYeri k)
    {
        var o = new GameObject("Saat_" + k.tip).transform; o.SetParent(transform, false); o.localPosition = new Vector3(k.x, k.y, k.z); o.localRotation = Quaternion.Euler(k.egim, 0f, 0f); o.localScale = Vector3.one * k.r; o.gameObject.layer = Katman.Ucak;
        var s = new Saat { tip = k.tip }; string stil = veri.kadranStili;
        Material yuz = k.tip == "ufuk" ? Yuz("ufuk", .10f) : Yuz((k.tip == "yon" ? "pusula" : k.tip) + "_" + stil, stil == "fosfor" ? .5f : .16f);
        Mesh ag = disk; if (k.tip == "ufuk" || k.tip == "yon" || k.tip == "pusula") { ag = Instantiate(disk); s.kart = ag; }
        Parca(o, "yuz", ag, yuz, 0f); Material im = Renk(stil == "krem" ? new Color(.02f, .02f, .02f) : stil == "fosfor" ? new Color(.62f, .80f, .48f) : new Color(.86f, .87f, .78f), stil == "krem" ? 0f : stil == "fosfor" ? .55f : .14f);
        if (k.tip == "ufuk")
        {   // sabit uçak işareti
            Material t = Renk(new Color(.95f, .72f, .20f), .35f); foreach (int y in new[] { -1, 1 }) { var q = Parca(o, "kanat", kare, t, -.05f); q.localPosition = new Vector3(y * .38f, 0f, -.05f); q.localScale = new Vector3(.36f, .045f, 1f); } var n = Parca(o, "nokta", kare, t, -.05f); n.localScale = Vector3.one * .07f;
        }
        else if (k.tip == "pusula" || k.tip == "yon") { var q = Parca(o, "cizgi", kare, Renk(new Color(.85f, .16f, .08f), .3f), -.05f); q.localPosition = new Vector3(0f, .80f, -.05f); q.localScale = new Vector3(.035f, .34f, 1f); }
        else
        {
            s.kol = Parca(o, "ibre", ibreAg, im, -.06f); if (k.tip == "irtifa" || k.tip == "saat") s.kol2 = Parca(o, "ibre2", kisaIbre, im, -.04f);
            if (k.tip == "donus") { s.top = Parca(o, "top", disk, Renk(new Color(.03f, .03f, .03f), 0f), -.03f); s.top.localScale = Vector3.one * .085f; }
            var g = Parca(o, "gobek", disk, Renk(new Color(.05f, .05f, .05f), 0f), -.08f); g.localScale = Vector3.one * .085f;
        }
        var c = Parca(o, "cam", disk, Resources.Load<Material>("Malzeme/KadranCam"), -.13f); c.localScale = Vector3.one * .99f; saatler.Add(s);
    }
    Transform Parca(Transform ust, string ad, Mesh ag, Material m, float z)
    {
        var g = new GameObject(ad) { layer = Katman.Ucak }; g.transform.SetParent(ust, false); g.transform.localPosition = new Vector3(0f, 0f, z); g.AddComponent<MeshFilter>().sharedMesh = ag; var r = g.AddComponent<MeshRenderer>(); r.sharedMaterial = m; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; gosterge.Add(r); return g.transform;
    }
    public static Material Yuz(string ad, float isima)
    {
        Material m; if (malzemeler.TryGetValue(ad, out m) && m != null) return m; m = new Material(Resources.Load<Material>("Malzeme/Kadran")); var t = Resources.Load<Texture2D>("Kokpit/" + ad); m.SetTexture("_BaseMap", t); m.SetTexture("_EmissionMap", t); m.SetColor("_EmissionColor", Color.white * isima); return malzemeler[ad] = m;
    }
    static Material Renk(Color c, float isima)
    {
        string ad = "renk" + c + isima; Material m; if (malzemeler.TryGetValue(ad, out m) && m != null) return m; m = new Material(Resources.Load<Material>("Malzeme/Kadran")); m.SetColor("_BaseColor", c); m.SetColor("_EmissionColor", c * isima); return malzemeler[ad] = m;
    }
    static Mesh Disk(int n)
    {
        var v = new Vector3[n + 1]; var uv = new Vector2[n + 1]; var no = new Vector3[n + 1]; var t = new int[n * 3]; uv[0] = Vector2.one * .5f; no[0] = Vector3.back;
        for (int i = 0; i < n; i++) { float a = i * Mathf.PI * 2f / n; v[i + 1] = new Vector3(Mathf.Sin(a), Mathf.Cos(a), 0f); uv[i + 1] = new Vector2(.5f + v[i + 1].x * .5f, .5f + v[i + 1].y * .5f); no[i + 1] = Vector3.back; t[i * 3] = 0; t[i * 3 + 1] = i + 1; t[i * 3 + 2] = i == n - 1 ? 1 : i + 2; }
        var m = new Mesh { name = "Disk", vertices = v, uv = uv, normals = no, triangles = t }; m.RecalculateTangents(); m.RecalculateBounds(); return m;
    }
    static Mesh IbreAg(float boy, float en, float kuyruk)
    {
        var m = new Mesh { name = "Ibre", vertices = new[] { new Vector3(-en * .7f, -kuyruk, 0f), new Vector3(en * .7f, -kuyruk, 0f), new Vector3(-en, boy * .72f, 0f), new Vector3(en, boy * .72f, 0f), new Vector3(0f, boy, 0f) }, uv = new Vector2[5], normals = new[] { Vector3.back, Vector3.back, Vector3.back, Vector3.back, Vector3.back }, triangles = new[] { 0, 2, 1, 1, 2, 3, 2, 4, 3 } }; m.RecalculateTangents(); m.RecalculateBounds(); return m;
    }
    static Mesh Yuvarlak()
    {
        var m = new Mesh { name = "Kare", vertices = new[] { new Vector3(-.5f, -.5f, 0f), new Vector3(.5f, -.5f, 0f), new Vector3(-.5f, .5f, 0f), new Vector3(.5f, .5f, 0f) }, uv = new Vector2[4], normals = new[] { Vector3.back, Vector3.back, Vector3.back, Vector3.back }, triangles = new[] { 0, 2, 1, 1, 2, 3 } }; m.RecalculateTangents(); m.RecalculateBounds(); return m;
    }
    void KartCevir(Mesh m, float aci, float kayma)
    {   // yuvarlak pencerenin ardında dönen kart / kayan ufuk
        var uv = m.uv; float c = Mathf.Cos(aci * Mathf.Deg2Rad), s = Mathf.Sin(aci * Mathf.Deg2Rad), o = kayma == 999f ? .5f : .34f; if (kayma == 999f) kayma = 0f;
        for (int i = 1; i < uv.Length; i++) { float a = (i - 1) * Mathf.PI * 2f / (uv.Length - 1), x = Mathf.Sin(a) * o, y = Mathf.Cos(a) * o; uv[i] = new Vector2(.5f + x * c - y * s, Mathf.Clamp(.5f + x * s + y * c + kayma, .01f, .99f)); }
        uv[0] = new Vector2(.5f, .5f + kayma); m.uv = uv;
    }

    void Update()
    {
        if (u == null || Oyun.Durdu) return; float dt = Time.deltaTime; Transform t = u.transform; Vector3 kol = u.Kumanda;
        // Kumandalar pilotun eliyle oynar
        lovye.localRotation = lov0 * Quaternion.Euler(kol.x * 11f, 0f, -kol.y * 13f); gaz.localRotation = gaz0 * Quaternion.Euler(Mathf.Lerp(-24f, 26f, u.GazOrani), 0f, 0f); pedSag.localPosition = ps0 + Vector3.forward * kol.z * .045f; pedSol.localPosition = pl0 - Vector3.forward * kol.z * .045f;
        trimAci = Mathf.Lerp(trimAci, (u.Hiz / u.EnCokHiz - .6f) * 160f, dt * .5f); trim.localRotation = trim0 * Quaternion.Euler(trimAci, 0f, 0f);
        // Motorun iç durumu: ısılar ağır ağır yükselir, hasar yağ basıncını düşürür
        float saglam = can != null ? can.Oran : 1f; bool durdu = u.Carpti; float hiz01 = u.Hiz / u.EnCokHiz; Devir = Mathf.Lerp(Devir, durdu ? .06f : Mathf.Lerp(.24f, .80f, u.GazOrani) + hiz01 * .16f, dt * 1.8f);
        yagIsi = Mathf.Lerp(yagIsi, 48f + 34f * u.GazOrani + (1f - saglam) * 34f, dt * .03f); suIsi = Mathf.Lerp(suIsi, 78f + 24f * u.GazOrani - hiz01 * 8f + (1f - saglam) * 34f, dt * .05f); yakit = Mathf.Max(.2f, yakit - dt * (.0006f + .0016f * u.GazOrani) - (saglam < .4f ? dt * .004f : 0f)); if (u.Durum == UcusKontrol.Faz.Yerde && u.GazOrani < .05f && u.Hiz > 2f) fren = Mathf.Max(70f, fren - dt * 6f); else fren = Mathf.MoveTowards(fren, 170f, dt * 2f);
        float yaw = t.eulerAngles.y; donusHizi = Mathf.Lerp(donusHizi, Mathf.DeltaAngle(oncekiYaw, yaw) / Mathf.Max(dt, .001f), dt * 4f); oncekiYaw = yaw; kayma = Mathf.Lerp(kayma, Mathf.Clamp(-kol.z * .8f + Mathf.Clamp(donusHizi / 40f, -.4f, .4f) * (1f - Mathf.Clamp01(hiz01)), -1f, 1f), dt * 3f);
        if (icerde != TakipKamerasi.Icerde)
        {   // içeriden bakınca cam saydam, dışarıdan bakınca yansımalı
            icerde = TakipKamerasi.Icerde; lamba.enabled = icerde; foreach (var r in camlar) if (r) { var ms = r.sharedMaterials; for (int i = 0; i < ms.Length; i++) if (ms[i] == disCam || ms[i] == icCam) ms[i] = icerde ? icCam : disCam; r.sharedMaterials = ms; }
        }
        if (!TakipKamerasi.Icerde) { if (gosterge.Count > 0 && gosterge[0].enabled) foreach (var r in gosterge) r.enabled = false; return; } if (!gosterge[0].enabled) foreach (var r in gosterge) r.enabled = true;
        float titre = (Mathf.PerlinNoise(Time.time * 31f, 3f) - .5f) * (1f + 2.4f * Devir + (1f - saglam) * 6f), irtifa = Mathf.Max(0f, t.position.y - veri.merkezYuksekligi); var saat = DateTime.Now;
        foreach (var s in saatler)
        {
            float a;
            switch (s.tip)
            {
                case "hiz": a = Oranla(u.Hiz * 3.6f / veri.hizOlcegi, 150f); break;
                case "irtifa": a = irtifa / 1000f * 360f; s.kol2.localRotation = Quaternion.Euler(0f, 0f, -s.i2.Izle(irtifa / 10000f * 360f, dt, 40f, 11f)); break;
                case "devir": a = Oranla(Devir, 140f); break;
                case "saat": a = saat.Minute * 6f + saat.Second * .1f; s.kol2.localRotation = Quaternion.Euler(0f, 0f, -(saat.Hour % 12 * 30f + saat.Minute * .5f)); s.kol.localRotation = Quaternion.Euler(0f, 0f, -a); continue;
                case "yag_isi": a = Oranla(yagIsi / 120f, 130f); break;
                case "su_isi": a = Oranla((suIsi - 40f) / 100f, 130f); break;
                case "yag_basinc": a = Oranla(durdu ? 0f : (3.4f + 2.4f * Devir) * Mathf.Lerp(.35f, 1f, saglam) / 10f, 130f); break;
                case "yakit": a = Oranla(yakit / 4f, 110f) + Mathf.DeltaAngle(0f, t.eulerAngles.z) * .06f; break;
                case "fren": a = Oranla(fren / 200f, 130f); break;
                case "emme": a = Oranla((Mathf.Lerp(-3.4f, 7.2f, u.GazOrani) + 4f) / 16f, 140f); break;
                case "varyo": a = -90f + Mathf.Clamp(u.DikeyHiz, -20f, 20f) * 7f; break;
                case "donus": a = Mathf.Clamp(donusHizi * 2.4f, -42f, 42f); { float x = s.i2.Izle(kayma * .22f, dt, 30f, 6f); s.top.localPosition = new Vector3(Mathf.Clamp(x, -.21f, .21f), -.396f + x * x * .5f, -.03f); } break;
                case "ufuk": KartCevir(s.kart, s.i2.Izle(Mathf.DeltaAngle(0f, t.eulerAngles.z), dt, 160f, 22f), Mathf.Clamp(-u.DalisDerece, -26f, 26f) / 146f); continue;
                default: { float h = s.i.Aci + Mathf.DeltaAngle(s.i.Aci, yaw); KartCevir(s.kart, s.i.Izle(h, dt, s.tip == "yon" ? 220f : 14f, s.tip == "yon" ? 30f : 3.2f), 999f); continue; }
            }
            s.kol.localRotation = Quaternion.Euler(0f, 0f, -s.i.Izle(a, dt) - titre);
        }
    }
    static float Oranla(float o, float yay) { return Mathf.Lerp(-yay, yay, Mathf.Clamp01(o)); }
}
