using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

// Fizik katmanları (Project Settings > Tags and Layers ile aynı).
public static class Katman
{
    public const int Ucak = 6, Arazi = 7, Yapi = 8, Hedef = 9, Mermi = 10;
    public const int Engel = (1 << Arazi) | (1 << Yapi);                 // görüşü kesenler
    public const int BizimMermi = Engel | (1 << Hedef);
    public const int DusmanMermi = Engel | (1 << Ucak);
}

// Oyunun genel durumu: sürüm, etkin bölüm, sahne geçişi.
public static class Oyun
{
    public const string Surum = "1.0.0";
    public static readonly string[] BolumAdlari = { "Kapak", "Çakıl Burnu", "Sınır Hattı", "Üç Gözlü Köprü", "Kurşun Dağları", "Kartal Geçidi" };
    public static readonly string[] BolumOzeti = { "",
        "Kıyıyı fotoğrafla, üsse dön.", "Dört mühimmat mevziini bombala.",
        "Işıldaklardan kaç, köprüyü yık.", "İkmal trenini dağlardan geçir.", "Çıkarma gemilerini durdur." };

    public static BolumYoneticisi Yonetici;
    public static UcusKontrol Ucak;
    public static bool Durdu;

    public static void Ac(int bolum)
    {
        Durdu = false;
        Time.timeScale = 1f;
        SceneManager.LoadScene(bolum == 0 ? "Kapak" : bolum > 100 ? "Hafta" + (bolum - 100) : "Bolum" + bolum);
    }

    // Komut satırı: -test N [-ekran klasör] -> derlemeyi otomatik pilotla sınar (Otopilot.cs).
    public static string Arguman(string ad)
    {
        string[] a = Environment.GetCommandLineArgs();
        for (int i = 0; i < a.Length; i++)
            if (a[i] == ad) return i + 1 < a.Length ? a[i + 1] : "";
        return null;
    }
    public static bool TestModu { get { return Arguman("-test") != null; } }
}

// Girdi eşleme tablosu: kodda hiçbir tuş adı geçmez, hepsi Resources/Ucus.inputactions içindedir.
// Oyuncu tuşları Ayarlar > Kontroller'den değiştirir; seçimi kayıt dosyasında durur.
public static class Girdi
{
    public const float OluBolge = 0.15f;                         // oyun kolunun merkez kaçıklığı sıfır sayılır
    static InputActionMap harita; static InputActionAsset varlik;
    static InputActionRebindingExtensions.RebindingOperation islem; static int bitisKare = -9;
    static InputActionMap Harita
    {
        get
        {
            if (harita == null)
            {
                varlik = UnityEngine.Object.Instantiate(Resources.Load<InputActionAsset>("Ucus")); varlik.hideFlags = HideFlags.DontSave; UnityEngine.Object.DontDestroyOnLoad(varlik);
                if (!string.IsNullOrEmpty(Kayit.Veri.tuslar)) try { varlik.LoadBindingOverridesFromJson(Kayit.Veri.tuslar); } catch (Exception e) { Debug.LogWarning("Tuş ayarı okunamadı: " + e.Message); }
                harita = varlik.FindActionMap("Ucus", true); harita.Enable();
            }
            return harita;
        }
    }
    public static string TusKaydi { get { var h = Harita; return varlik.SaveBindingOverridesAsJson(); } }
    public static float Suz(float v) { return Mathf.Abs(v) < OluBolge ? 0f : v; }
    public static float Eksen(string ad) { return Bekliyor ? 0f : Suz(Harita.FindAction(ad, true).ReadValue<float>()); }
    public static Vector2 Yon(string ad) { Vector2 v = Harita.FindAction(ad, true).ReadValue<Vector2>(); return new Vector2(Suz(v.x), Suz(v.y)); }
    public static bool Basili(string ad) { return !Bekliyor && Harita.FindAction(ad, true).IsPressed(); }
    public static bool Basildi(string ad) { return !Bekliyor && Harita.FindAction(ad, true).WasPressedThisFrame(); }

    // ---- Çalışma anında tuş değiştirme
    public static bool Bekliyor { get { return islem != null || Time.frameCount <= bitisKare + 1; } }
    public static string BeklenenAd { get; private set; }
    // Eylemin klavye bağı: tek tuşlarda parca boş, eksenlerde "negative" ya da "positive"
    static int Bag(InputAction e, string parca)
    {
        for (int i = 0; i < e.bindings.Count; i++) { var b = e.bindings[i]; if (b.isComposite || !b.path.StartsWith("<Keyboard>")) continue; if (parca == "" ? !b.isPartOfComposite : b.name == parca) return i; }
        return -1;
    }
    static string YolAdi(string yol)
    {
        switch (yol) { case "<Keyboard>/upArrow": return "↑"; case "<Keyboard>/downArrow": return "↓"; case "<Keyboard>/leftArrow": return "←"; case "<Keyboard>/rightArrow": return "→"; case "<Keyboard>/space": return "Boşluk"; case "<Keyboard>/escape": return "Esc"; case "<Keyboard>/leftShift": return "Sol Shift"; case "<Keyboard>/rightShift": return "Sağ Shift"; case "<Keyboard>/leftCtrl": return "Sol Ctrl"; case "<Keyboard>/enter": return "Enter"; case "<Keyboard>/tab": return "Tab"; case "<Keyboard>/backspace": return "Sil"; }
        string s = InputControlPath.ToHumanReadableString(yol, InputControlPath.HumanReadableStringOptions.OmitDevice); return s.Length == 1 ? s.ToUpperInvariant() : s;
    }
    public static string Tus(string ad, string parca = "") { var e = Harita.FindAction(ad, true); int i = Bag(e, parca); return i < 0 ? "-" : YolAdi(e.bindings[i].effectivePath); }
    public static string Cift(string ad) { return Tus(ad, "negative") + "/" + Tus(ad, "positive"); }
    public static void Degistir(string ad, string parca, string gorunen)
    {
        if (Bekliyor) return; var e = Harita.FindAction(ad, true); int i = Bag(e, parca); if (i < 0) return; string eski = e.bindings[i].effectivePath; BeklenenAd = gorunen; Harita.Disable();
        islem = e.PerformInteractiveRebinding(i).WithControlsHavingToMatchPath("<Keyboard>").WithControlsExcluding("<Keyboard>/anyKey").WithCancelingThrough("<Keyboard>/escape").OnMatchWaitForAnother(.08f)
            .OnCancel(o => Bitir(o, false)).OnComplete(o => { Takas(e, i, eski); Bitir(o, true); }).Start();
    }
    static void Bitir(InputActionRebindingExtensions.RebindingOperation o, bool yaz)
    {
        o.Dispose(); islem = null; BeklenenAd = null; bitisKare = Time.frameCount; Harita.Enable(); if (yaz) { Kayit.Veri.tuslar = varlik.SaveBindingOverridesAsJson(); Kayit.Yaz(); Ses.Cal("tik", .8f); }
    }
    // Yeni tuş başka bir uçuş eyleminde kullanılıyorsa iki eylem tuşlarını değiş tokuş eder
    static readonly string[] Menu = { "Yukari", "Asagi", "Onayla", "KomutKayit", "KomutOynat" };
    static void Takas(InputAction e, int no, string eski)
    {
        string yeni = e.bindings[no].effectivePath; foreach (var d in Harita.actions) { if (Array.IndexOf(Menu, d.name) >= 0) continue; for (int i = 0; i < d.bindings.Count; i++) if (!(d == e && i == no) && !d.bindings[i].isComposite && d.bindings[i].effectivePath == yeni) d.ApplyBindingOverride(i, eski); }
    }
    public static void Varsayilan() { Harita.Disable(); varlik.RemoveAllBindingOverrides(); Harita.Enable(); Kayit.Veri.tuslar = ""; Kayit.Yaz(); }
}

// Sürüm numaralı kayıt dosyası: ilerleme, itibar ve ayarlar.
[Serializable]
public class KayitVerisi
{
    public int surum = Kayit.GuncelSurum;
    public int itibar;
    public int seciliUcak;                                       // hangarda seçilen uçağın sırası
    public bool[] bitti = new bool[6];
    public int[] enIyi = new int[6];
    public int[] ustUsteKayip = new int[6];
    public float muzik = 0.55f, efekt = 0.85f, sarsinti = 1f;
    public int kalite = 1;                                       // görüntü: 0 akıcı, 1 dengeli, 2 en yüksek
    public bool kayitIzni, kayitSoruldu;
    public string tuslar = "";                                  // oyuncunun değiştirdiği tuşlar (sürüm 3)
}

public static class Kayit
{
    // Açılan uçaklar ayrıca saklanmaz: itibardan her zaman yeniden hesaplanır.
    public static readonly string[] Ucaklar = { "NuD36", "Hurricane", "HurricaneIIC" };
    public static UcakVerisi Defter(int i) { return Resources.Load<UcakVerisi>("Ucaklar/" + Ucaklar[i]); }
    public static bool Acik(int i) { return Veri.itibar >= Defter(i).acilisItibari; }
    public const int GuncelSurum = 3;
    static KayitVerisi veri;
    static string Yol
    {
        get { return Path.Combine(Application.persistentDataPath, Oyun.TestModu ? "nud36_test_" + Oyun.Arguman("-test") + ".json" : "nud36_kayit.json"); }
    }

    public static KayitVerisi Veri { get { return veri ?? (veri = Oku()); } }

    static KayitVerisi Oku()
    {
        try
        {
            if (File.Exists(Yol)) return Coz(File.ReadAllText(Yol));
        }
        catch (Exception e) { Debug.LogWarning("Kayıt okunamadı, baştan başlanıyor: " + e.Message); }
        return new KayitVerisi();
    }

    // Eski sürüm dosyası da açılır: eksik alanlar varsayılan değerle kalır, diziler tamamlanır.
    public static KayitVerisi Coz(string json)
    {
        var v = new KayitVerisi();
        JsonUtility.FromJsonOverwrite(json, v);
        if (v.bitti == null || v.bitti.Length != 6) Array.Resize(ref v.bitti, 6);
        if (v.enIyi == null || v.enIyi.Length != 6) Array.Resize(ref v.enIyi, 6);
        if (v.ustUsteKayip == null || v.ustUsteKayip.Length != 6) Array.Resize(ref v.ustUsteKayip, 6);
        v.surum = GuncelSurum;
        return v;
    }

    public static void Yaz()
    {
        try
        {
            string gecici = Yol + ".gecici";                     // yarım kalan yazım eski kaydı bozmasın
            File.WriteAllText(gecici, JsonUtility.ToJson(Veri, true));
            if (File.Exists(Yol)) File.Delete(Yol);
            File.Move(gecici, Yol);
        }
        catch (Exception e) { Debug.LogWarning("Kayıt yazılamadı: " + e.Message); }
    }
}

// Telemetri: her satır bir olay (JSON Lines). Ad, e-posta ya da cihaz adı yazılmaz;
// oturum rastgele bir kimlikle anılır. Oyuncu izin vermediyse hiçbir şey yazılmaz.
public static class OlayKaydi
{
    [Serializable]
    public class Satir
    {
        public string oturum, olay, ayrinti;
        public int bolum;
        public float t, x, y, z, ms;
    }

    static readonly string oturum = Guid.NewGuid().ToString("N").Substring(0, 8);
    static string yol;
    public static string Klasor { get { return Path.Combine(Application.persistentDataPath, Oyun.TestModu ? "kayitlar_otopilot" : "kayitlar"); } }

    public static void Yaz(string olay, string ayrinti = "")
    {
        if (!Kayit.Veri.kayitIzni && !Oyun.TestModu) return;
        Vector3 k = Oyun.Ucak != null ? Oyun.Ucak.transform.position : Vector3.zero;
        var s = new Satir
        {
            oturum = oturum, olay = olay, ayrinti = ayrinti,
            bolum = Oyun.Yonetici != null ? Oyun.Yonetici.No : 0,
            t = Yuvarla(Time.timeSinceLevelLoad), x = Yuvarla(k.x), y = Yuvarla(k.y), z = Yuvarla(k.z),
            ms = Yuvarla(Time.smoothDeltaTime * 1000f)
        };
        try
        {
            if (yol == null)
            {
                Directory.CreateDirectory(Klasor);
                yol = Path.Combine(Klasor, "ucus_" + DateTime.Now.ToString("yyyyMMdd_HHmmss") + "_" + oturum + ".jsonl");
            }
            File.AppendAllText(yol, JsonUtility.ToJson(s) + "\n");
        }
        catch (Exception e) { Debug.LogWarning("Olay yazılamadı: " + e.Message); }
    }

    static float Yuvarla(float v) { return Mathf.Round(v * 10f) / 10f; }

    public static List<Satir> Oku(int bolum, out int oturumSayisi)
    {
        var liste = new List<Satir>();
        var oturumlar = new HashSet<string>();
        if (Directory.Exists(Klasor))
            foreach (string dosya in Directory.GetFiles(Klasor, "*.jsonl"))
                foreach (string satir in File.ReadAllLines(dosya))
                {
                    if (satir.Length < 5) continue;
                    try
                    {
                        var s = JsonUtility.FromJson<Satir>(satir);
                        if (s.bolum != bolum) continue;
                        liste.Add(s);
                        oturumlar.Add(s.oturum);
                    }
                    catch (ArgumentException) { }                // yarım yazılmış satır: atla
                }
        oturumSayisi = oturumlar.Count;
        return liste;
    }
}

// Ses: tek atışlar havuzdan çalınır, müzik ve efekt düzeyi ayrı ayrı ayarlanır.
public class Ses : MonoBehaviour
{
    static Ses ben;
    static readonly Dictionary<string, AudioClip> klipler = new Dictionary<string, AudioClip>();
    readonly List<AudioSource> havuz = new List<AudioSource>();
    readonly List<Dongu> donguler = new List<Dongu>();
    AudioSource muzik;
    int sira;

    public class Dongu { public AudioSource kaynak; public float siddet; }

    static Ses Ben
    {
        get
        {
            if (ben == null)
            {
                var g = new GameObject("Ses");
                DontDestroyOnLoad(g);
                ben = g.AddComponent<Ses>();
                for (int i = 0; i < 28; i++)
                {
                    var c = new GameObject("k" + i);
                    c.transform.SetParent(g.transform);
                    var a = c.AddComponent<AudioSource>();
                    a.playOnAwake = false; a.minDistance = 30f; a.maxDistance = 3500f; a.dopplerLevel = 0f;
                    ben.havuz.Add(a);
                }
                ben.muzik = g.AddComponent<AudioSource>();
                ben.muzik.loop = true; ben.muzik.priority = 0; ben.muzik.ignoreListenerPause = true;
            }
            return ben;
        }
    }

    public static AudioClip Klip(string ad)
    {
        AudioClip k;
        if (!klipler.TryGetValue(ad, out k)) klipler[ad] = k = Resources.Load<AudioClip>("Ses/" + ad);
        return k;
    }

    // konum verilmezse ses 2B çalar (arayüz, uyarı, kendi silahımız)
    public static void Cal(string ad, float siddet = 1f, Vector3? konum = null, float perde = 1f)
    {
        var a = Ben.havuz[Ben.sira = (Ben.sira + 1) % Ben.havuz.Count];
        a.Stop();
        a.clip = Klip(ad); a.pitch = perde; a.volume = siddet * Kayit.Veri.efekt;
        a.spatialBlend = konum.HasValue ? 1f : 0f;
        a.ignoreListenerPause = !konum.HasValue;
        if (konum.HasValue) a.transform.position = konum.Value;
        a.Play();
    }

    // Uzak patlamanın sesi mesafe / ses hızı kadar geç duyulur
    public static void CalGecikmeli(string ad, float siddet, Vector3 konum, float perde, float gecikme) { if (gecikme < .05f) Cal(ad, siddet, konum, perde); else Ben.StartCoroutine(Ben.Bekle(ad, siddet, konum, perde, gecikme)); }
    System.Collections.IEnumerator Bekle(string ad, float s, Vector3 k, float p, float g) { yield return new WaitForSeconds(g); Cal(ad, s, k, p); }

    public static Dongu DonguBaslat(GameObject nesne, string ad, float siddet, float uc = 1f, float enAz = 25f)
    {
        var a = nesne.AddComponent<AudioSource>();
        a.clip = Klip(ad); a.loop = true; a.spatialBlend = uc; a.minDistance = enAz; a.maxDistance = 2500f; a.dopplerLevel = uc > 0f ? 0.6f : 0f;
        a.volume = 0f; a.time = UnityEngine.Random.value * a.clip.length * 0.9f;
        a.Play();
        var d = new Dongu { kaynak = a, siddet = siddet };
        Ben.donguler.Add(d);
        return d;
    }

    public static void Muzik(string ad)
    {
        var m = Ben.muzik;
        if (m.clip != null && m.clip.name == ad && m.isPlaying) return;
        m.clip = Klip(ad); m.volume = 0f; m.Play();
    }

    void Update()
    {
        muzik.volume = Mathf.MoveTowards(muzik.volume, Kayit.Veri.muzik * 0.55f, Time.unscaledDeltaTime * 0.4f);
        for (int i = donguler.Count - 1; i >= 0; i--)
        {
            if (donguler[i].kaynak == null) { donguler.RemoveAt(i); continue; }
            donguler[i].kaynak.volume = donguler[i].siddet * Kayit.Veri.efekt;
        }
    }
}
