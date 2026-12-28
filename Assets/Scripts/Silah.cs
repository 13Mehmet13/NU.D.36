using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Pool;

// Mermi nesne havuzundan gelir ve havuza döner. Yolunu ışınla süpürür: hızlı mermi hedefin içinden geçip gidemez.
public class Mermi : MonoBehaviour
{
    static ObjectPool<Mermi> havuz;
    static Mesh ag; static Material biz, dusman;
    public static int Etkin { get { return havuz == null ? 0 : havuz.CountActive; } }
    public static int Uretilen { get { return havuz == null ? 0 : havuz.CountAll; } }

    Vector3 konum, hiz; float omur, hasar; int maske; MeshRenderer cizer; bool bizim;

    public static void HavuzKur()
    {
        ag = IzAgi();
        biz = Resources.Load<Material>("Malzeme/IzBiz"); dusman = Resources.Load<Material>("Malzeme/IzDusman");
        havuz = new ObjectPool<Mermi>(() =>
        {
            var g = new GameObject("Mermi") { layer = Katman.Mermi };
            g.AddComponent<MeshFilter>().sharedMesh = ag;
            var m = g.AddComponent<Mermi>(); m.cizer = g.AddComponent<MeshRenderer>();
            m.cizer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return m;
        }, m => m.gameObject.SetActive(true), m => m.gameObject.SetActive(false), m => { if (m) Destroy(m.gameObject); }, false, 256, 1024);
        var on = new List<Mermi>();
        for (int i = 0; i < 160; i++) on.Add(havuz.Get());
        foreach (var m in on) havuz.Release(m);
    }

    // İki çapraz şerit: iz mermisi her açıdan ince bir çizgi görünür
    static Mesh IzAgi()
    {
        float g = .045f, b = 4.5f;
        return new Mesh
        {
            vertices = new[] { new Vector3(-g, 0, -b), new Vector3(g, 0, -b), new Vector3(0, 0, 0), new Vector3(0, -g, -b), new Vector3(0, g, -b), new Vector3(0, 0, 0) },
            triangles = new[] { 0, 2, 1, 0, 1, 2, 3, 5, 4, 3, 4, 5 }, bounds = new Bounds(Vector3.back * 3f, Vector3.one * 12f)
        };
    }

    public static void At(Vector3 nereden, Vector3 hizVektoru, float hasar, bool bizim, float omur = 3f, float kalinlik = 1f)
    {
        var m = havuz.Get();
        m.konum = nereden; m.hiz = hizVektoru; m.hasar = hasar; m.omur = omur; m.bizim = bizim;
        m.maske = bizim ? Katman.BizimMermi : Katman.DusmanMermi;
        m.cizer.sharedMaterial = bizim ? biz : dusman;
        m.kalin = kalinlik; m.transform.localScale = new Vector3(kalinlik * .12f, kalinlik * .12f, 1f);
        m.transform.SetPositionAndRotation(nereden, Quaternion.LookRotation(hizVektoru));
    }

    void FixedUpdate()                              // adım fizik saatine bağlı: zorluk kare hızıyla değişmez
    {
        float dt = Time.fixedDeltaTime;
        omur -= dt;
        Vector3 adim = hiz * dt;
        RaycastHit v;
        if (Physics.Raycast(konum, adim.normalized, out v, adim.magnitude, maske, QueryTriggerInteraction.Ignore))
        {
            var s = v.collider.GetComponentInParent<Saglik>();
            if (s != null) { s.Vur(hasar, true); Efekt.Kivilcim(v.point, v.normal, 4); if (bizim && !s.Olu) Ses.Cal("isabet", .35f, v.point, UnityEngine.Random.Range(.9f, 1.15f)); }
            else Efekt.Toz(v.point, .8f, 2);
            havuz.Release(this); return;
        }
        konum += adim; hiz += Physics.gravity * dt * .4f;
        if (Dunya.SuVar && konum.y < 0f) { Efekt.Su(konum, .8f, 2); havuz.Release(this); return; }
        if (omur <= 0f) havuz.Release(this);
    }
    void Update()
    {
        Vector3 p = konum + hiz * (Time.time - Time.fixedTime); transform.position = p;
        // Kameranın dibinden geçen iz incelir: ekranı kaplayan bir ışın gibi görünmesin
        var k = Camera.main; if (k == null) return; float d = Mathf.Clamp((k.transform.position - p).magnitude / 45f, .12f, 2.2f); transform.localScale = new Vector3(kalin * d, kalin * d, 1f);
    }
    float kalin = 1f;   // adımlar arasında akıcı çizim
}

// Bomba uçağın hız vektörünü alır ve serbest düşer: itki yok, güdüm yok.
public class Bomba : MonoBehaviour
{
    public const float PatlamaYaricapi = 38f, Hasar = 260f, ParcaTesiri = 120f;
    static ObjectPool<Bomba> havuz;
    Vector3 hiz; float gecikme, sayac; bool saplandi; Vector3 saplanma;
    public const float TapaSuresi = 2f;                                      // 5. hafta bonusu: alçak bombardımanın çözümü
    public static event Action<Vector3> Patladi;

    public static void HavuzKur()
    {
        Patladi = null;
        havuz = new ObjectPool<Bomba>(() => Dunya.Koy("Bomba", Vector3.zero, 0f, Katman.Mermi, false, 1.5f).AddComponent<Bomba>(),
            b => b.gameObject.SetActive(true), b => b.gameObject.SetActive(false), b => { if (b) Destroy(b.gameObject); }, false, 4, 16);
    }

    public static void Birak(Vector3 konum, Vector3 hizVektoru, bool gecikmeli = false)
    {
        var b = havuz.Get(); b.gecikme = gecikmeli ? TapaSuresi : 0f; b.saplandi = false;
        b.transform.SetPositionAndRotation(konum, Quaternion.LookRotation(hizVektoru)); b.hiz = hizVektoru;
        Ses.Cal("bomba_birak", .6f);
        OlayKaydi.Yaz("bomba");
    }

    void FixedUpdate()
    {
        float dt = Time.fixedDeltaTime;
        if (saplandi) { if ((sayac -= dt) <= 0f) Patlat(saplanma); return; }
        hiz += Physics.gravity * dt;                 // yarı örtük Euler: ÖNCE hız, SONRA konum
        Vector3 adim = hiz * dt; RaycastHit v;
        bool deg = Physics.Raycast(transform.position, adim.normalized, out v, adim.magnitude, Katman.BizimMermi, QueryTriggerInteraction.Ignore);
        Vector3 yer = deg ? v.point : transform.position + adim;
        bool su = !deg && Dunya.SuVar && yer.y <= 0f;
        if (!deg && !su) { transform.position = yer; transform.forward = adim.normalized; return; }
        if (su) { yer.y = 0f; Efekt.Su(yer, 7f, 40); Ses.Cal("su", .9f, yer); }
        if (gecikme > 0f)
        {   // gecikmeli tapa: bomba saplanır, uçak parça tesirinden uzaklaşınca patlar
            saplandi = true; sayac = gecikme; saplanma = yer; transform.position = yer; if (!su) { Efekt.Toz(yer, 2.4f, 12); Ses.Cal("isabet", .7f, yer, .6f); } return;
        }
        Patlat(yer);
    }
    void Patlat(Vector3 yer)
    {
        Patlama.Yarat(yer, PatlamaYaricapi, Hasar, 1 << Katman.Hedef);
        if (Oyun.Ucak != null)
        {
            float d = Vector3.Distance(Oyun.Ucak.transform.position, yer);
            TakipKamerasi.Sars(Mathf.Clamp01(1.3f - d / 900f));
            if (d < ParcaTesiri) Oyun.Ucak.GetComponent<Saglik>().Vur(45f * (1f - d / ParcaTesiri));   // çok alçaktan bırakmanın bedeli
        }
        if (Patladi != null) Patladi(yer);
        havuz.Release(this);
    }

    // Aynı integrasyonu ileri sararak düşüş noktasını önceden bulur (HUD'daki halka).
    public static bool DususNoktasi(Vector3 konum, Vector3 hiz, out Vector3 yer, out float sure)
    {
        const float dt = .06f; sure = 0f; yer = konum;
        for (int i = 0; i < 260; i++)
        {
            hiz += Physics.gravity * dt; konum += hiz * dt; sure += dt;
            float z = Dunya.ZeminYuksekligi(konum);
            if (konum.y <= z) { yer = new Vector3(konum.x, z, konum.z); return true; }
        }
        return false;
    }
}

// Patlama: ışık, ses, parçacık ve alan hasarı. Nesneleri havuzdan gelir.
public class Patlama : MonoBehaviour
{
    static ObjectPool<Patlama> havuz; static readonly Collider[] tampon = new Collider[64];
    static readonly HashSet<Saglik> vurulan = new HashSet<Saglik>();
    Light isik; float omur, guc;

    public static void HavuzKur()
    {
        havuz = new ObjectPool<Patlama>(() =>
        {
            var p = new GameObject("Patlama").AddComponent<Patlama>();
            p.isik = p.gameObject.AddComponent<Light>(); p.isik.color = new Color(1f, .62f, .28f); p.isik.type = LightType.Point;
            return p;
        }, p => p.gameObject.SetActive(true), p => p.gameObject.SetActive(false), p => { if (p) Destroy(p.gameObject); }, false, 8, 32);
    }

    public static void Yarat(Vector3 yer, float yaricap, float hasar, int maske, bool hafif = false)
    {
        var p = havuz.Get();
        p.transform.position = yer + Vector3.up * 3f; p.omur = .45f; p.guc = yaricap * 260f; p.isik.range = yaricap * 7f; p.isik.intensity = p.guc;
        float b = yaricap / 38f;
        Efekt.Ates(yer, 11f * b + 3f, (int)(26 * b) + 8); Efekt.KaraDuman(yer, 13f * b + 3f, (int)(20 * b) + 5);
        Efekt.Toz(yer, 9f * b + 1.5f, (int)(26 * b) + 5); Efekt.Kivilcim(yer, Vector3.up, (int)(30 * b) + 6, 34f);
        float mesafe = Camera.main != null ? Vector3.Distance(Camera.main.transform.position, yer) : 0f; Ses.CalGecikmeli(mesafe > 700f ? "patlama_uzak" : "patlama", 1f, yer, UnityEngine.Random.Range(.9f, 1.1f) * Mathf.Lerp(1.08f, .84f, yaricap / 38f), Mathf.Min(mesafe / 340f, 2.6f));   // ses ışıktan sonra gelir
        if (hasar <= 0f) return;
        int n = Physics.OverlapSphereNonAlloc(yer, yaricap, tampon, maske, QueryTriggerInteraction.Ignore);
        vurulan.Clear();
        for (int i = 0; i < n; i++)
        {
            var s = tampon[i].GetComponentInParent<Saglik>();
            if (s == null || !vurulan.Add(s)) continue;
            float d = Vector3.Distance(yer, tampon[i].ClosestPointOnBounds(yer));
            s.Vur(hasar * Mathf.Lerp(1f, .45f, d / yaricap), hafif);     // hafif: zırha ve köprüye mermi gibi işlemez
        }
    }
    void Update()
    {
        omur -= Time.deltaTime; isik.intensity = guc * Mathf.Max(0f, omur / .45f);
        if (omur <= 0f) havuz.Release(this);
    }
}

// Bütün parçacıklar altı ortak sistemden çıkar: yeni nesne yaratılmaz.
public class Efekt : MonoBehaviour
{
    static ParticleSystem duman, ates, kivilcim, toz, su;
    public static void Kur()
    {
        var kok = new GameObject("Efektler").transform;
        duman = Yap(kok, "Duman", "P_Duman", 2600, 3.2f, -.02f); ates = Yap(kok, "Ates", "P_Ates", 700, 1.7f, -.05f);
        kivilcim = Yap(kok, "Kivilcim", "P_Ates", 900, .2f, .8f); toz = Yap(kok, "Toz", "P_Duman", 1100, 2.4f, .05f); su = Yap(kok, "Su", "P_Duman", 900, 1.6f, .9f);
        var r = kivilcim.GetComponent<ParticleSystemRenderer>(); r.renderMode = ParticleSystemRenderMode.Stretch; r.velocityScale = .06f; r.lengthScale = 1.5f;
    }
    static ParticleSystem Yap(Transform kok, string ad, string malzeme, int enCok, float buyume, float agirlik)
    {
        var g = new GameObject(ad); g.transform.SetParent(kok);
        var p = g.AddComponent<ParticleSystem>(); p.Stop();
        var m = p.main; m.loop = false; m.playOnAwake = false; m.maxParticles = enCok; m.simulationSpace = ParticleSystemSimulationSpace.World; m.gravityModifier = agirlik;
        var e = p.emission; e.enabled = false; var s = p.shape; s.enabled = false;
        var b = p.sizeOverLifetime; b.enabled = true; b.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, .35f, 0f, 3f), new Keyframe(1f, 1f)));
        b.sizeMultiplier = buyume; if (malzeme != "P_Bulut") { var ta = p.textureSheetAnimation; ta.enabled = true; ta.numTilesX = 2; ta.numTilesY = 2; ta.frameOverTime = new ParticleSystem.MinMaxCurve(0f); ta.startFrame = new ParticleSystem.MinMaxCurve(0f, .999f); }
        var c = p.colorOverLifetime; c.enabled = true;
        var gr = new Gradient(); gr.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
            new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, .06f), new GradientAlphaKey(.55f, .45f), new GradientAlphaKey(0f, 1f) });
        c.color = gr;
        var l = p.limitVelocityOverLifetime; l.enabled = agirlik < .5f; l.drag = 1.1f; l.dampen = 0f; l.limit = 999f;
        var rd = p.GetComponent<ParticleSystemRenderer>(); rd.sharedMaterial = Resources.Load<Material>("Malzeme/" + malzeme); rd.maxParticleSize = 3f;
        rd.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; rd.sortMode = ParticleSystemSortMode.Distance;
        return p;
    }
    static float R(float a, float b) { return UnityEngine.Random.Range(a, b); }
    static void At(ParticleSystem p, Vector3 k, Vector3 h, float boy, float omur, Color c)
    {
        var e = new ParticleSystem.EmitParams { position = k, velocity = h, startSize = boy, startLifetime = omur, startColor = c, rotation = R(0f, 360f), angularVelocity = R(-18f, 18f), applyShapeToPosition = false };
        p.Emit(e, 1);
    }
    static Color Gece(Color c) { float g = Oyun.Yonetici != null ? Oyun.Yonetici.DumanIsigi : 1f; return new Color(c.r * g, c.g * g, c.b * g, c.a); }
    public static void Duman(Vector3 k, Vector3 hiz, float boy, float omur, float koyuluk, float alfa)
    { float r = Mathf.Lerp(.75f, .035f, koyuluk); At(duman, k, hiz + UnityEngine.Random.insideUnitSphere * boy * .3f, boy, omur * R(.8f, 1.2f), Gece(new Color(r, r, r * 1.02f, alfa))); }
    public static void KaraDuman(Vector3 k, float boy, int n)
    { for (int i = 0; i < n; i++) { float g = R(.06f, .24f); At(duman, k + UnityEngine.Random.insideUnitSphere * boy * .6f, UnityEngine.Random.insideUnitSphere * boy * .45f + Vector3.up * boy * R(.3f, 1.5f), boy * R(.28f, .7f), R(2.5f, 7f), Gece(new Color(g, g * .95f, g * .9f, R(.28f, .58f)))); } }
    public static void Ates(Vector3 k, float boy, int n)
    { for (int i = 0; i < n; i++) At(ates, k + UnityEngine.Random.insideUnitSphere * boy * .4f, UnityEngine.Random.insideUnitSphere * boy * 1.3f + Vector3.up * boy * .5f, boy * R(.4f, .95f), R(.25f, .8f), new Color(1f, R(.30f, .6f), .10f, .9f)); }
    // Uçağa yapışık alev dili: gövdeyle birlikte gider, kısa sürede söner
    public static void Alev(Vector3 k, Vector3 hiz, float boy)
    { At(ates, k + UnityEngine.Random.insideUnitSphere * boy * .22f, hiz + UnityEngine.Random.insideUnitSphere * boy, boy * R(.5f, .9f), R(.16f, .42f), new Color(1f, R(.42f, .66f), .16f, .55f)); }
    public static void Namlu(Vector3 k, Vector3 hiz) { At(ates, k, hiz, R(.7f, 1.2f), .06f, new Color(1f, .75f, .35f, 1f)); }
    public static void Kivilcim(Vector3 k, Vector3 n, int adet, float hiz = 14f)
    { for (int i = 0; i < adet; i++) At(kivilcim, k, (n + UnityEngine.Random.insideUnitSphere * 1.1f) * R(.4f, 1f) * hiz, R(.3f, .7f), R(.25f, .9f), new Color(1f, .7f, .3f, 1f)); }
    public static void Toz(Vector3 k, float boy, int n)
    { for (int i = 0; i < n; i++) { Vector2 d = UnityEngine.Random.insideUnitCircle; At(toz, k + new Vector3(d.x, .2f, d.y) * boy * .4f, new Vector3(d.x, R(.3f, 1.6f), d.y) * boy, boy * R(.5f, 1f), R(1f, 3.4f), Gece(new Color(.42f, .35f, .26f, .55f))); } }
    public static void Su(Vector3 k, float boy, int n)
    { n += n / 2; for (int i = 0; i < n; i++) { Vector2 d = UnityEngine.Random.insideUnitCircle * .5f; float h = R(.5f, 2.3f), u = R(.16f, .62f); At(su, k + new Vector3(d.x, h * .12f, d.y) * boy * .6f, new Vector3(d.x, h, d.y) * boy * 1.7f + Vector3.up * 3f, boy * u, R(.8f, 2.3f), Gece(new Color(.86f, .91f, .95f, Mathf.Lerp(.5f, .20f, (u - .16f) * 2.2f)))); } }     // iri damla bulutu seyrek, ince serpinti yoğun
    public static void Flak(Vector3 k)
    { for (int i = 0; i < 7; i++) At(duman, k + UnityEngine.Random.insideUnitSphere * 2f, UnityEngine.Random.insideUnitSphere * 4f, R(3f, 6f), R(2f, 4.5f), Gece(new Color(.05f, .05f, .05f, .8f))); At(ates, k, Vector3.zero, 7f, .10f, new Color(1f, .6f, .2f, 1f)); Ses.Cal("flak", .7f, k, R(.85f, 1.15f)); }
}

// Oyuncunun silahları: makineli ve bomba. Sayı bitince ateş etmez.
public class Silahlar : MonoBehaviour
{
    public int Mermi { get; private set; }
    public int Bombalar { get; private set; }
    public int Roketler { get; private set; } public int RoketKapasite { get { return ucus.Veri.roket; } } public bool BotRoket; float roketBekle; readonly List<Transform> takili = new List<Transform>(); Ses.Dongu atisSesi; bool atiyor; Light namluIsigi; float isikSure;
    public int MermiKapasite { get { return ucus.Veri.mermi; } }
    public int BombaKapasite { get { return ucus.Veri.bomba; } }
    public static event Action<Vector3> AtesEdildi;     // yakındaki avcılar sesi duyar
    public bool TapaGecikmeli { get; set; }
    public bool BotAtes, BotBomba;
    UcusKontrol ucus; Transform model; float bekle, haberBekle; int namlu;

    public void Kur(UcusKontrol u, Transform m) {
        ucus = u; model = m; if (atisSesi == null) { var o = new GameObject("AtisSesi"); o.transform.SetParent(transform, false); atisSesi = Ses.DonguBaslat(o, "makineli_dongu", 0f, 0f); namluIsigi = new GameObject("NamluIsigi").AddComponent<Light>(); namluIsigi.transform.SetParent(transform, false); namluIsigi.transform.localPosition = new Vector3(0f, .6f, 2.6f); namluIsigi.type = LightType.Point; namluIsigi.range = 9f; namluIsigi.color = new Color(1f, .72f, .36f); namluIsigi.enabled = false; }
        Ikmal();
    }
    static Vector3 RoketYeri(int i) { return new Vector3((i % 2 == 0 ? -1f : 1f) * (2.75f + i / 2 * .34f), 1.02f + i / 2 * .02f, .95f); }     // model uzayı, kanadın altı
    public void Ikmal() { Mermi = MermiKapasite; Bombalar = BombaKapasite; Roketler = RoketKapasite; foreach (var t in takili) if (t) Destroy(t.gameObject); takili.Clear();
        for (int i = 0; i < Roketler; i++) { var r = Dunya.Koy("Roket", Vector3.zero, 0f, Katman.Ucak, false).transform; r.SetParent(model, false); r.localPosition = RoketYeri(i); r.localRotation = Quaternion.identity; takili.Add(r); } }
    void OnDestroy() { AtesEdildi = null; }

    void Update()
    {
        if ((isikSure -= Time.deltaTime) < 0f && namluIsigi.enabled) namluIsigi.enabled = false;
        if (Oyun.Durdu || ucus.Carpti || ucus.Durum == UcusKontrol.Faz.Yerde) { AtisSesi(false); return; }
        bool insan = !ucus.Bot && !ucus.KumandaKapali;
        bekle -= Time.deltaTime; haberBekle -= Time.deltaTime;
        bool ates = insan ? Girdi.Basili("Ates") : BotAtes;
        if (insan && BombaKapasite > 0 && Girdi.Basildi("Tapa")) { TapaGecikmeli = !TapaGecikmeli; Ses.Cal("tik", .9f); if (Oyun.Yonetici != null) Oyun.Yonetici.Duyur(TapaGecikmeli ? "Tapa: 2 saniye gecikmeli (alçaktan bırakabilirsin)" : "Tapa: çarpınca patlar"); }
        AtisSesi(ates && Mermi > 0);
        while (ates && Mermi > 0 && bekle <= 0f) { bekle += .05f; if (bekle < -.1f) bekle = 0f; Atis(); }
        if (bekle < 0f) bekle = 0f;
        if ((insan && Girdi.Basildi("Ates") && MermiKapasite > 0 && Mermi == 0) || (insan && Girdi.Basildi("Bomba") && BombaKapasite > 0 && Bombalar == 0)) Ses.Cal("tik", .8f);
        if ((insan ? Girdi.Basildi("Bomba") : BotBomba) && Bombalar > 0)
        {
            BotBomba = false; Bombalar--;
            global::Bomba.Birak(transform.position - transform.up * 1.6f, ucus.HizVektoru, TapaGecikmeli); TakipKamerasi.Tepme(-.8f);   // yük düşünce uçak hafifler
        }
        roketBekle -= Time.deltaTime; bool rk = insan ? Girdi.Basildi("Roket") : BotRoket; BotRoket = false;
        if (rk && Roketler > 0 && roketBekle <= 0f) { roketBekle = .22f; RoketAt(); } else if (insan && rk && RoketKapasite > 0 && Roketler == 0) Ses.Cal("tik", .8f);
    }

    void AtisSesi(bool a) { if (a == atiyor) return; atiyor = a; atisSesi.siddet = a ? .85f : 0f; if (!a && !Oyun.Durdu) Ses.Cal("makineli_son", .7f); }
    void RoketAt()
    {
        Roketler--; int i = Roketler; var t = takili[i]; Vector3 k = t.position; Destroy(t.gameObject); takili.RemoveAt(i);
        Vector3 nisan = transform.position + transform.forward * 520f; global::Roket.At(k, (nisan - k).normalized, ucus.HizVektoru);
        TakipKamerasi.Tepme(1.4f); TakipKamerasi.Sars(.30f); if (AtesEdildi != null) AtesEdildi(transform.position);
    }

    void Atis()
    {
        Mermi--;
        var n = ucus.Veri.namlular;
        Vector3 k = model.TransformPoint(n[namlu = (namlu + 1) % n.Length]);
        Vector3 nisan = transform.position + transform.forward * 320f;                  // namlular 320 m'de kesişir
        Vector3 yon = (nisan - k).normalized + UnityEngine.Random.insideUnitSphere * .0035f;
        global::Mermi.At(k, yon.normalized * 620f + ucus.HizVektoru, 4f, true, 1.6f);
        Efekt.Namlu(k + transform.forward * .8f, ucus.HizVektoru);
        TakipKamerasi.Tepme(.16f); isikSure = .025f; namluIsigi.enabled = Mermi % 2 == 0; namluIsigi.intensity = UnityEngine.Random.Range(3f, 7f);
        if (haberBekle <= 0f && AtesEdildi != null) { haberBekle = .4f; AtesEdildi(transform.position); }
    }
}
