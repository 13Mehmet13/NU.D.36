using System.Collections;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Text;
using UnityEngine;
using Debug = UnityEngine.Debug;

// Hafta 3 ve Hafta 5 föylerindeki deneyleri oyunun kendi bileşenleriyle ölçer.
// Yalnız "-test 2 -deney <dosya.md>" ile açılır; "-yalniz bolum" eklenirse hiç karışmadan bir tam bölümü ölçer; oyuncunun oyununda hiç çalışmaz.
public class Deney : MonoBehaviour
{
    string dosya; readonly StringBuilder y = new StringBuilder();
    float enAzSure = 1e9f; bool yaz;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Kur()
    {
        string d = Oyun.Arguman("-deney"); if (d == null || !Oyun.TestModu) return;
        var g = new GameObject("Deney"); DontDestroyOnLoad(g); g.AddComponent<Deney>().dosya = d;
    }
    // Hafta 13: "-profil <dosya.raw> -profilbas <sn>" geliştirme derlemesinde o andan sonraki 4 saniyeyi Unity Profiler'a kaydeder
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void ProfilKur() { if (Oyun.TestModu && Debug.isDebugBuild && Oyun.Arguman("-profil") != null) { var g = new GameObject("ProfilKaydi"); DontDestroyOnLoad(g); g.AddComponent<ProfilKaydi>(); } }
    static string F(string b, params object[] a) { return string.Format(CultureInfo.GetCultureInfo("tr-TR"), b, a); }
    void S(string b, params object[] a) { y.AppendLine(a.Length == 0 ? b : F(b, a)); }

    IEnumerator Start()
    {
        while (Oyun.Yonetici == null || Oyun.Ucak == null || OyunMenusu.Brifing) yield return null;
        var u = Oyun.Ucak; var o = u.GetComponent<Otopilot>(); var yon = Oyun.Yonetici; var kulak = FindFirstObjectByType<SesDinleyici>();
        if (Oyun.Arguman("-yalniz") == "bolum") { yield return Bolum(yon); yield break; }
        while (u.Durum == UcusKontrol.Faz.Yerde) yield return null;

        // 1) Sesin gecikmesi: dinleyicinin ölçtüğü sapma ile v·d/c
        S("### Ses gecikmesi\n\n| Uzaklık | Uçağın hızı | Gecikme | Ölçülen sapma | Hesap: v·d/343 |\n|---|---|---|---|---|");
        int n = 0; float son = 0f;
        while (n < 6 && !yon.Bitti)
        {
            if (kulak.Duyuyor && Time.time - son > 2.5f)
            {
                son = Time.time; n++; float d = Vector3.Distance(kulak.transform.position, u.transform.position), v = u.HizVektoru.magnitude;
                S("| {0:0} m | {1:0.0} m/s | {2:0.00} s | {3:0.0} m | {4:0.0} m |", d, v, kulak.Gecikme, kulak.Sapma, v * d / 343f);
            }
            yield return null;
        }
        // 2) Gazı kesen uçak duyulmaz
        while (!kulak.Duyuyor && !yon.Bitti) yield return null;
        bool once = kulak.Duyuyor; float g0 = u.GazOrani; o.enabled = false; float t0 = Time.time;
        while (kulak.Duyuyor && Time.time - t0 < 4f) { u.GirdiVer(0f, 0f, 0f, -1f); yield return null; }
        S("\nGaz {0:0.00} iken Duyuyor = {1}; gaz {2:0.00} olunca Duyuyor = {3} (uzaklık {4:0} m, menzil 1000 m).", g0, once ? "evet" : "hayır", u.GazOrani, kulak.Duyuyor ? "evet" : "hayır", Vector3.Distance(kulak.transform.position, u.transform.position));
        o.enabled = true;

        // 3) Tünelleme: 0,5 m'lik duvara 200 atış; adımda yoklama ile yol süpürme
        var duvar = GameObject.CreatePrimitive(PrimitiveType.Cube); duvar.layer = Katman.Hedef; duvar.transform.position = new Vector3(0f, 1300f, 60f); duvar.transform.localScale = new Vector3(30f, 30f, .5f);
        var can = duvar.AddComponent<Saglik>(); can.Ayarla(100000f); int isabet = 0; can.CanDegisti += m => isabet++; Physics.SyncTransforms();
        int yoklama = 0; const int atis = 200; const float hiz = 260f; float adim = hiz * Time.fixedDeltaTime;
        for (int i = 0; i < atis; i++)
        {
            Vector3 p = new Vector3(0f, 1300f, i * adim / atis); Mermi.At(p, Vector3.forward * hiz, 1f, true, 1f);
            for (Vector3 q = p; q.z < 80f; q.z += adim) if (Physics.CheckSphere(q, .01f, 1 << Katman.Hedef)) { yoklama++; break; }
            if (i % 40 == 39) yield return null;
        }
        yield return new WaitForSeconds(1.2f); Destroy(duvar);
        S("\n### Tünelleme\n\nadım = hız × fixedDeltaTime = 260 × {0:0.000} = {1:0.0} m; duvar 0,5 m kalın; {2} atış.\n\n| Yöntem | İsabet |\n|---|---|\n| Her adımda yalnız bulunduğu noktaya bakan mermi | {3} / {2} |\n| Oyundaki mermi: iki konum arasını ışınla süpürür | {4} / {2} |", Time.fixedDeltaTime, adim, atis, yoklama, isabet);

        // 4) Bomba: oyundaki bomba üç dalış açısıyla bırakılır, düştüğü yer ölçülür
        S("\n### Bomba bırakma\n\nHız 85 m/s, yerden 150 m yükseklikte, pistin üstünde.\n\n| Dalış açısı | Ölçülen ileri menzil | Formül | Dalıştan çıkış kaybı (4 g) | Bırakma penceresi (45–70°) |\n|---|---|---|---|---|");
        foreach (float a in new[] { 30f, 50f, 80f })
        {
            Vector3 yer = Dunya.Yere(0f, -1650f, 150f), v = Quaternion.Euler(a, 0f, 0f) * Vector3.forward * 85f; bool dustu = false; Vector3 nokta = Vector3.zero;
            System.Action<Vector3> al = p => { if (Vector2.Distance(new Vector2(p.x, p.z), new Vector2(yer.x, yer.z)) < 400f) { dustu = true; nokta = p; } };
            Bomba.Patladi += al; Bomba.Birak(yer, v); float bas = Time.time; while (!dustu && Time.time - bas < 9f) yield return null; Bomba.Patladi -= al;
            float r = a * Mathf.Deg2Rad, h = yer.y - nokta.y, vd = 85f * Mathf.Sin(r), t = (-vd + Mathf.Sqrt(vd * vd + 2f * 9.81f * h)) / 9.81f;
            S("| {0:0}° | {1:0} m | {2:0} m | {3:0} m | {4} |", a, new Vector2(nokta.x - yer.x, nokta.z - yer.z).magnitude, 85f * Mathf.Cos(r) * t, 85f * 85f / (9.81f * 4f) * (1f - Mathf.Cos(r)), a >= 45f && a <= 70f ? "içinde" : "dışında");
        }

        // 5) Görüş ışınının bedeli
        var radarlar = FindObjectsByType<Radar>(FindObjectsSortMode.None); var k = Stopwatch.StartNew(); const int tur = 3000;
        for (int i = 0; i < tur; i++) radarlar[i % radarlar.Length].Bak(radarlar[i % radarlar.Length].transform.forward);
        double us = k.Elapsed.TotalMilliseconds * 1000.0 / tur;
        S("\n### Görüş ışınının bedeli\n\nBir görüş denetimi ortalama {0:0.00} mikrosaniye ({1} denetimin ortalaması). Saniyelik toplam buradan hesaplandı.\n\n| Mevzi | Her karede (60/s) | Saniyede 10 kez (oyundaki) |\n|---|---|---|\n| 3 | {2:0.000} ms/s | {3:0.000} ms/s |\n| 8 | {4:0.000} ms/s | {5:0.000} ms/s |", us, tur, us * 180 / 1000, us * 30 / 1000, us * 480 / 1000, us * 80 / 1000);

        // 6) Hafta 3: deltaTime. Aynı 3 oyun saniyesi, üç kare hızı
        S("\n### deltaTime\n\n| Kare hızı | 3 saniyede kare | deltaTime yok (0,2 birim/kare) | deltaTime var (12 birim/s) |\n|---|---|---|---|");
        foreach (int fps in new[] { 30, 60, 144 })
        {
            Time.captureDeltaTime = 1f / fps; yield return null; float gecen = 0f, siz = 0f, li = 0f; int kare = 0;
            while (gecen < 3f - .5f / fps) { gecen += Time.deltaTime; siz += .2f; li += 12f * Time.deltaTime; kare++; yield return null; }
            S("| {0} | {1} | {2:0.0} | {3:0.0} |", fps, kare, siz, li);
        }
        Time.captureDeltaTime = 0f;
        // 7) Hafta 3: girdi yumuşatma
        S("\n### Girdi yumuşatma\n\n| yumusatma | Kumandanın %90'ına ulaşma süresi |\n|---|---|");
        foreach (float ym in new[] { 1f, 6f, 20f }) { float h = 0f, t = 0f; while (h < .9f) { h = Mathf.Lerp(h, 1f, 1f - Mathf.Exp(-ym / 120f)); t += 1f / 120f; } S("| {0:0} | {1:0.00} s |", ym, t); }
        yaz = true; Kaydet();
    }

    // 8) Bir tam bölüm: dört sayı
    IEnumerator Bolum(BolumYoneticisi yon)
    {
        float bas = Time.time; var b = (BombaBolumu)yon; int ikmal = 0;
        string ks = Oyun.Arguman("-sureden"); if (ks != null) yon.KalanSure -= float.Parse(ks, CultureInfo.InvariantCulture);   // föy: 180 → 150 s
        while (!yon.Bitti) { if (b.IkmalSayisi == 0) enAzSure = Mathf.Min(enAzSure, yon.KalanSure); ikmal = b.IkmalSayisi; yield return null; }
        S("\n### Bir tam bölüm (otopilot)\n\n| Süre | İkmal | Kalan can | Puan | Sonuç | İlk ikmalde kalan süre |\n|---|---|---|---|---|---|\n| {0:0} s | {1} | {2:0} | {3} | {4} | {5:0} s |", Time.time - bas, ikmal, yon.Can.Can, yon.Cuzdan.Puan, yon.Sonuc, enAzSure);
        Kaydet();
    }
    void Kaydet() { File.WriteAllText(dosya, y.ToString()); Debug.Log("DENEY " + (yaz ? "tamam" : "ara") + " " + dosya); }
}

public class ProfilKaydi : MonoBehaviour
{
    IEnumerator Start()
    {
        yield return new WaitForSeconds(float.Parse(Oyun.Arguman("-profilbas"), CultureInfo.InvariantCulture));
        UnityEngine.Profiling.Profiler.logFile = Oyun.Arguman("-profil"); UnityEngine.Profiling.Profiler.enableBinaryLog = true; UnityEngine.Profiling.Profiler.enabled = true;
        yield return new WaitForSeconds(4f);
        UnityEngine.Profiling.Profiler.enabled = false; UnityEngine.Profiling.Profiler.enableBinaryLog = false; UnityEngine.Profiling.Profiler.logFile = ""; Debug.Log("PROFIL tamam"); Application.Quit();
    }
}
