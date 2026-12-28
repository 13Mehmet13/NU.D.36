using System;
using System.Collections.Generic;
using UnityEngine;

// Ekrandaki işaretler: dost bakır üçgen, düşman gri altıgen, hedef köşeli nişan.
public class Isaret
{
    public enum Tur { Dost, Dusman, Hedef, YanHedef }
    public Tur tur; public Func<Vector3> yer; public Func<bool> gecerli; public Func<string> yazi; public float menzil = 99999f;
}

// Puanı tutar ve değiştiğinde duyurur. Puanın nereden geldiğini bilmez.
public class PuanCuzdani
{
    public int Puan { get; private set; }
    public readonly List<KeyValuePair<string, int>> Dokum = new List<KeyValuePair<string, int>>();
    public event Action<int> PuanEklendi;                // kazancın kendisi: "+100" yazısı için
    public void Ekle(string neden, int miktar)
    {
        if (miktar == 0) return;
        Puan += miktar; int i = Dokum.FindIndex(d => d.Key == neden);
        if (i >= 0) Dokum[i] = new KeyValuePair<string, int>(neden, Dokum[i].Value + miktar); else Dokum.Add(new KeyValuePair<string, int>(neden, miktar));
        if (PuanEklendi != null) PuanEklendi(miktar);
    }
}

// Bütün bölümlerin ortak iskeleti: oyuncuyu kurar, süreyi sayar, kazanmayı ve kaybetmeyi duyurur.
public abstract class BolumYoneticisi : MonoBehaviour
{
    public enum Hal { Suruyor, Kazandi, Kaybetti }
    public int No; public Hal Sonuc { get; private set; } = Hal.Suruyor;
    public bool Bitti { get { return Sonuc != Hal.Suruyor; } }
    public string SonucBasligi { get; private set; } public string SonucNedeni { get; private set; } public float SonucZamani { get; private set; }
    public string Gorev = ""; public float KalanSure; public bool SureVar; public string SureAdi = "SÜRE";
    public readonly PuanCuzdani Cuzdan = new PuanCuzdani();
    public readonly List<Isaret> Isaretler = new List<Isaret>();
    public Saglik Can { get; protected set; } public Silahlar Silah { get; protected set; } public Tren Tren { get; protected set; }
    public float Saldirganlik { get; private set; } = 1f; public float DumanIsigi = 1f;
    public string Duyuru { get; private set; } = ""; public float DuyuruZamani { get; private set; } = -99f;
    public virtual IEnumerable<string> EkBilgi() { yield break; }
    public virtual bool Gizli(Vector3 p) { return false; }
    public virtual bool YenidenDogabilir { get { return false; } }
    public bool Arkada { get; private set; } public int Susan { get; private set; }
    public BotKomutu Bot = new BotKomutu();
    protected UcusKontrol ucak; protected float hasarToplam; protected Vector3 us; private float arkadaSes, sinirSuresi, vurulmaSesi; private TakipKamerasi kamera;
    private Ses.Dongu motor, ruzgar; private PervaneDondur pervane; private float duman; private static readonly List<DusmanAvci> avcilar = new List<DusmanAvci>();
    private bool vuruldu, yakitUyarisi;
    public float DisariSuresi { get { return sinirSuresi; } }

    protected abstract void Kur();
    protected virtual void Guncelle() { }
    public abstract void BotGuncelle();

    private void Start()
    {
        Oyun.Yonetici = this;
        avcilar.Clear();
        global::Mermi.HavuzKur(); global::Bomba.HavuzKur(); Patlama.HavuzKur(); Efekt.Kur();
        // Uyarlanan zorluk: üst üste kaybeden oyuncuya düşman biraz yumuşar, kazanana sertleşir
        int k = Kayit.Veri.ustUsteKayip[No];
        Saldirganlik = k > 0 ? Mathf.Max(.70f, 1f - .08f * k) : Kayit.Veri.bitti[No] ? 1.10f : 1f;
        Dunya.Kur(No == 0 ? 1 : No);
        Kur();
        UcusKontrol.Carpisti += Carpti;
        gameObject.AddComponent<UcusHUD>().Kur(this);
        gameObject.AddComponent<OyunMenusu>().Kur(this);
        Ses.Muzik("muzik_ucus");
        OlayKaydi.Yaz("bolum_basladi", "saldirganlik " + Saldirganlik.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture));
    }
    private void OnDestroy() { UcusKontrol.Carpisti -= Carpti; if (Oyun.Yonetici == this) Oyun.Yonetici = null; }

    // Bölüm 1'de her açık uçak seçilebilir; sonraki bölümler silahlı uçak ister.
    protected void OyuncuKur(string defter)
    {
        int sec = Kayit.Veri.seciliUcak;
        if (Kayit.Acik(sec) && (defter == "NuD36" || sec > 0)) defter = Kayit.Ucaklar[sec];
        var v = Resources.Load<UcakVerisi>("Ucaklar/" + defter);
        var g = new GameObject("Ucak") { layer = Katman.Ucak };
        var rb = g.AddComponent<Rigidbody>(); rb.isKinematic = true; rb.useGravity = false;      // tetikleyiciler için gerekli
        var k = g.AddComponent<SphereCollider>(); k.radius = 2.4f;
        Can = g.AddComponent<Saglik>(); Can.Ayarla(v.can);
        g.AddComponent<CanYazisi>(); ucak = g.AddComponent<UcusKontrol>(); Oyun.Ucak = ucak; ucak.YakitSuresiVer(No >= 4 ? 1500f : No > 1 ? 720f : 480f);   // uzun görevlere ek depoyla çıkılır
        Silah = g.AddComponent<Silahlar>(); veri = v; var m = ModelKur();
        // Gerçek motor kaydı iki katmanlıdır: rölanti ve tam gaz. Kokpitte kaporta sesi boğar.
        var sm = new GameObject("MotorSesi"); sm.transform.SetParent(g.transform, false); motorAlcak = Ses.DonguBaslat(sm, v.motorSesi + "_alcak", 0f, 0f); motor = Ses.DonguBaslat(sm, v.motorSesi, 0f, 0f); bogma = sm.AddComponent<AudioLowPassFilter>();
        ruzgar = Ses.DonguBaslat(g, "ruzgar", 0f, 0f); Ses.Cal("motor_calis", .7f);
        Can.CanDegisti += h => { hasarToplam += h; TakipKamerasi.Sars(.35f + h * .02f); if (Time.time > vurulmaSesi) { vurulmaSesi = Time.time + .08f; Ses.Cal("isabet", .9f, null, .8f); OlayKaydi.Yaz("vuruldu", h.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture)); } };
        Can.Oldu += () => { vuruldu = true; ucak.Cakil("Vuruldun"); };
        var c = new GameObject("Main Camera") { tag = "MainCamera" }; var cam = c.AddComponent<Camera>(); c.AddComponent<AudioListener>();
        cam.farClipPlane = 14000f; cam.nearClipPlane = .4f; cam.allowHDR = true;
        var ek = UnityEngine.Rendering.Universal.CameraExtensions.GetUniversalAdditionalCameraData(cam); ek.renderPostProcessing = true; ek.antialiasing = UnityEngine.Rendering.Universal.AntialiasingMode.SubpixelMorphologicalAntiAliasing;
        kamera = c.AddComponent<TakipKamerasi>(); kamera.Kur(ucak, m); kamera.ModelDegisti(m, m.GetComponentInChildren<Kokpit>());
        ucak.gameObject.AddComponent<Otopilot>(); if (Oyun.TestModu) { DonemHUD.Acik = Oyun.Arguman("-donem") != null; Silah.TapaGecikmeli = Oyun.Arguman("-tapa") != null; }
    }
    private UcakVerisi veri; private Ses.Dongu motorAlcak; private AudioLowPassFilter bogma; private Transform govde; private float devir = .1f;
    // Görünen uçak: her canlanmada sağlam hâliyle yeniden kurulur
    private Transform ModelKur()
    {
        if (govde) Destroy(govde.gameObject); var m = govde = Dunya.Koy(veri.model, Vector3.zero, 0f, Katman.Ucak, false).transform; m.SetParent(ucak.transform, false); m.localPosition = new Vector3(0f, -veri.merkezYuksekligi, -veri.merkezOne); m.localRotation = Quaternion.identity;
        ucak.Kur(veri, m); Silah.Kur(ucak, m); var pv = m.Find("Pervane"); pervane = PervaneDondur.Bagla(m, pv.localPosition.y, pv.localPosition.z + .02f, veri.pervaneCapi);
        var k = Kokpit.Tak(m, veri); if (k) k.Bagla(ucak); if (kamera) kamera.ModelDegisti(m, k); return m;
    }
    protected void KamerayiYapistir() { kamera.Yapistir(); }

    // Üs: pist, hangarlar, rüzgâr hortumu, pist lambaları
    protected void UsKur(Vector3 yer, bool isikli = false)
    {
        us = yer;
        Dunya.Koy("Hangar", Dunya.Yere(yer.x + 62f, yer.z - 40f), -90f); Dunya.Koy("Hangar", Dunya.Yere(yer.x + 62f, yer.z - 72f), -90f);
        Dunya.Koy("Ev", Dunya.Yere(yer.x + 60f, yer.z + 6f), 90f); Dunya.Koy("Ev", Dunya.Yere(yer.x + 66f, yer.z + 32f), 74f);
        Material isik = Resources.Load<Material>("Malzeme/isik");
        for (int i = -10; i <= 10; i++)
            foreach (float x in new[] { -22f, 22f })
            {
                var l = GameObject.CreatePrimitive(PrimitiveType.Sphere); Destroy(l.GetComponent<Collider>()); l.name = "PistLambasi";
                l.transform.position = Dunya.Yere(yer.x + x, yer.z + i * 30f, .35f); l.transform.localScale = Vector3.one * (isikli ? .8f : .45f); l.GetComponent<Renderer>().sharedMaterial = isik;
            }
        Isaretler.Add(new Isaret { tur = Isaret.Tur.Dost, yer = () => us + Vector3.up * 14f, gecerli = () => Vector3.Distance(ucak.transform.position, us) > 260f, yazi = () => "ÜS" });
    }
    protected bool UsBolgesinde(float r = 130f) { Vector3 f = ucak.transform.position - us; return Mathf.Abs(f.x) < r * .6f && Mathf.Abs(f.z) < r * 2.4f; }
    protected bool PisteIndi { get { return ucak.Durum == UcusKontrol.Faz.Yerde && UsBolgesinde() && ucak.Hiz < 14f; } }

    public static GameObject Dusman(string prefab, Vector3 yer, float yaw) { var g = Instantiate(Resources.Load<GameObject>("Prefab/" + prefab), yer, Quaternion.Euler(0f, yaw, 0f)); return g; }
    protected DusmanAvci AvciKur(Vector3 yer, Vector3 merkez, float yaw)
    {
        var a = Dusman("DusmanAvci", yer, yaw).GetComponent<DusmanAvci>(); a.Merkez = merkez; avcilar.Add(a);
        Isaretler.Add(new Isaret { tur = Isaret.Tur.Dusman, yer = () => a.transform.position, gecerli = () => a != null && !a.Ayrildi, yazi = () => HalAdi(a.Durum), menzil = 1500f });
        return a;
    }
    public static string HalAdi(DusmanAvci.Hal h) { switch (h) { case DusmanAvci.Hal.Devriye: return "Devriye"; case DusmanAvci.Hal.Tespit: return "Tespit"; case DusmanAvci.Hal.Takip: return "Takip"; case DusmanAvci.Hal.Ates: return "Ateş"; default: return "Geri çekil"; } }
    protected UcaksavarMevzii MevziKur(float x, float z, SesDinleyici kulak = null)
    {
        var m = Dusman("Ucaksavar", Dunya.Yere(x, z), 0f).GetComponent<UcaksavarMevzii>(); m.Kulak = kulak; var s = m.GetComponent<Saglik>();
        Isaretler.Add(new Isaret { tur = Isaret.Tur.Dusman, yer = () => m.transform.position + Vector3.up * 3f, gecerli = () => !s.Olu && m.Etkin, yazi = () => "", menzil = 1100f });
        return m;
    }
    // 5. hafta bonusu: yarı paletli araçtaki mevzi yol boyunca gezer, uçağı görünce durup ateş eder
    protected UcaksavarMevzii HareketliMevziKur(Vector2[] yol, SesDinleyici kulak)
    {
        var g = Dusman("Yari_Paletli", Dunya.Yere(yol[0].x, yol[0].y), 0f); var m = g.GetComponent<UcaksavarMevzii>(); m.Kulak = kulak; g.GetComponent<HareketliMevzi>().Yol = yol; var s = g.GetComponent<Saglik>();
        Isaretler.Add(new Isaret { tur = Isaret.Tur.Dusman, yer = () => m.transform.position + Vector3.up * 3.6f, gecerli = () => !s.Olu, yazi = () => "Hareketli mevzi", menzil = 1100f }); return m;
    }
    protected SesDinleyici KulakKur(float x, float z)
    {
        var g = Dunya.Koy("Dinleyici", Dunya.Yere(x, z), 0f, Katman.Hedef); var s = g.AddComponent<Saglik>(); s.Ayarla(60f); var d = g.AddComponent<SesDinleyici>();
        s.Oldu += () => { Patlama.Yarat(g.transform.position, 9f, 0f, 0); Duyur("Ses dinleyici sustu: mevziler artık seni duyamıyor"); DusmanSustu(g, "dinleyici"); };
        Isaretler.Add(new Isaret { tur = Isaret.Tur.Dusman, yer = () => g.transform.position + Vector3.up * 4f, gecerli = () => !s.Olu, yazi = () => "Dinleyici", menzil = 1300f });
        return d;
    }

    public virtual void DusmanSustu(GameObject g, string tur) { Susan++; int p = tur == "ucaksavar" ? 25 : tur == "avci" ? 40 : tur == "tank" ? 35 : 20; Cuzdan.Ekle("Susturulan düşman", p); OlayKaydi.Yaz("sustu", tur); }
    public void Duyur(string s) { Duyuru = s; DuyuruZamani = Time.time; }

    private void Update()
    {
        if (ucak == null || Oyun.Durdu) return;
        float hiz = ucak.Hiz / ucak.EnCokHiz;
        MotorSesi(hiz);
        if (pervane) pervane.Hedef = ucak.Dusuyor ? .22f : ucak.Carpti ? 0f : Mathf.Lerp(.55f, 1f, ucak.GazOrani);
        // Egzoz: motorun arkasından ince, yarı saydam siyah iz; hasarla koyulaşır
        if (!ucak.Carpti && (duman -= Time.deltaTime) < 0f)
        {
            float yara = 1f - Can.Oran; duman = Mathf.Lerp(.05f, .022f, yara); Transform t = ucak.transform;
            Efekt.Duman(t.position + t.forward * .6f - t.up * .35f, ucak.HizVektoru * .86f, Mathf.Lerp(.35f, 1.3f, yara), Mathf.Lerp(.7f, 2.6f, yara), Mathf.Lerp(.85f, 1f, yara), Mathf.Lerp(.10f + .10f * ucak.GazOrani, .6f, yara));
        }
        if (Bitti || ucak.Carpti) return;

        Arkada = false; avcilar.RemoveAll(a => a == null);
        foreach (var a in avcilar) if (a.Arkasinda(ucak)) Arkada = true;
        if (Arkada && ucak.Durum == UcusKontrol.Faz.Havada) { if ((arkadaSes -= Time.deltaTime) < 0f) { arkadaSes = 2.2f; Ses.Cal("uyari", .7f); } } else arkadaSes = 0f;

        float d = new Vector2(ucak.transform.position.x, ucak.transform.position.z).magnitude;
        sinirSuresi = d > 3500f || ucak.transform.position.y > 1500f ? sinirSuresi + Time.deltaTime : 0f;
        if (sinirSuresi > 14f) { Kaybet("Görev bölgesinden ayrıldın"); return; }
        if (ucak.Durum == UcusKontrol.Faz.Havada && ucak.Yakit < .92f && us != Vector3.zero && UsBolgesinde() && ucak.Yukseklik < 180f) { ucak.YakitDoldur(); Ses.Cal("tik", 1f); Duyur("Yakıt dolduruldu"); OlayKaydi.Yaz("yakit"); }
        if (ucak.YakitBitti && !yakitUyarisi) { yakitUyarisi = true; Duyur("Yakıt bitti: motor sustu, süzülerek inecek yer ara"); } else if (!ucak.YakitBitti) yakitUyarisi = false;
        if (SureVar && (KalanSure -= Time.deltaTime) <= 0f) { KalanSure = 0f; SureBitti(); if (Bitti) return; }
        Guncelle();
    }
    private void MotorSesi(float hiz)
    {
        float dt = Time.deltaTime, yara = 1f - Can.Oran; devir = Mathf.Lerp(devir, ucak.Dusuyor ? .12f : Mathf.Lerp(.10f, .84f, ucak.GazOrani) + hiz * .16f, dt * 2.2f);
        // Ağır hasarda motor tekler; düşerken boğulur
        float tekleme = yara > .55f || ucak.Dusuyor ? (Mathf.PerlinNoise(Time.time * 9f, 2f) > .62f ? .35f : 1f) : 1f, dalis = Mathf.Max(0f, ucak.DalisDerece) * .0016f, gurultu = (Mathf.PerlinNoise(Time.time * 3f, 8f) - .5f) * .02f;
        float ust = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.22f, .62f, devir)); bool sus = ucak.Carpti && !ucak.Dusuyor; bool ic = TakipKamerasi.Icerde;
        motorAlcak.kaynak.pitch = Mathf.Lerp(.72f, 1.35f, Mathf.InverseLerp(.05f, .6f, devir)) + gurultu; motor.kaynak.pitch = Mathf.Lerp(.74f, 1.10f, Mathf.InverseLerp(.25f, 1f, devir)) + dalis + gurultu;
        float ses = sus ? 0f : tekleme * (ic ? .74f : .60f); motorAlcak.siddet = ses * Mathf.Cos(ust * Mathf.PI * .5f) * .72f; motor.siddet = ses * Mathf.Sin(ust * Mathf.PI * .5f) * Mathf.Lerp(.6f, 1f, devir);
        bogma.cutoffFrequency = Mathf.Lerp(bogma.cutoffFrequency, ic ? veri.kapaliKokpit ? 1900f : 5200f : 16000f, dt * 6f);
        float r = Mathf.Clamp01(ucak.Hiz / ucak.EnCokHiz); ruzgar.siddet = sus ? 0f : Mathf.Clamp01(r * r * (ic && !veri.kapaliKokpit ? .75f : .42f) + Hava.Calkanti * .25f * r + (ucak.Dusuyor ? .3f : 0f)); ruzgar.kaynak.pitch = .7f + r * .6f + (Mathf.PerlinNoise(Time.time * .8f, 6f) - .5f) * .3f * Hava.Calkanti;
    }
    protected virtual void SureBitti() { Kaybet("Süre doldu"); }

    private void Carpti(string neden) { if (Bitti) return; if (YenidenDogabilir) { Invoke("Dogur", 3.4f); return; } Kaybet(neden); }
    protected virtual void Dogur() { }
    protected void Canlandir() { vuruldu = false; Can.Doldur(); ucak.YakitDoldur(); ModelKur(); }
    public string AcilanUcak { get; private set; } = "";
    public bool Vuruldu { get { return vuruldu; } }

    protected void Kazan(string baslik = "Görev tamam", string neden = "")
    {
        if (Bitti) return;
        if (hasarToplam <= 0f) Cuzdan.Ekle("Hasarsız dönüş", 40);
        Bitir(Hal.Kazandi, baslik, neden); Ses.Cal("vurgu_gorev", .9f);
        var v = Kayit.Veri; bool[] once = { Kayit.Acik(0), Kayit.Acik(1), Kayit.Acik(2) }; v.bitti[No] = true; v.ustUsteKayip[No] = 0; v.enIyi[No] = Mathf.Max(v.enIyi[No], Cuzdan.Puan); v.itibar += Cuzdan.Puan;
        for (int i = 0; i < 3; i++) if (!once[i] && Kayit.Acik(i)) { AcilanUcak = Kayit.Defter(i).ad; v.seciliUcak = i; }
        Kayit.Yaz();
    }
    protected void Kaybet(string neden, string baslik = null)
    {
        if (Bitti) return;
        Bitir(Hal.Kaybetti, baslik ?? neden, baslik == null ? "" : neden); Ses.Cal("vurgu_kayip", .8f);
        Kayit.Veri.ustUsteKayip[No]++; Kayit.Yaz();
    }
    private void Bitir(Hal h, string b, string n)
    { Sonuc = h; SonucBasligi = b; SonucNedeni = n; SonucZamani = Time.time; OlayKaydi.Yaz("bolum_sonu", (h == Hal.Kazandi ? "kazandi: " : "kaybetti: ") + b + " puan " + Cuzdan.Puan); if (h == Hal.Kaybetti && !ucak.Carpti) ucak.KumandaKapali = true; }
}
