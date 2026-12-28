using System.IO;
using UnityEngine;

public class BotKomutu
{
    public enum Kip { Gec, Bombala, Vur, In }
    public Kip kip; public Vector3 yer, hiz; public float yon;
    public void Gec(Vector3 p) { kip = Kip.Gec; yer = p; } public void Bombala(Vector3 p, Vector3 v) { kip = Kip.Bombala; yer = p; hiz = v; }
    public void Vur(Vector3 p, Vector3 v) { kip = Kip.Vur; yer = p; hiz = v; } public void In(Vector3 p, float y) { kip = Kip.In; yer = p; yon = y; }
}

// Otomatik test pilotu. Yalnız "-test N" ile açılır: derlemede bölümü baştan sona, oyuncuyla aynı
// kumandaları kullanarak oynar; kare sürelerini ve ekran görüntülerini kaydeder.
public class Otopilot : MonoBehaviour
{
    public static float Hizlandirma { get { string h = Oyun.TestModu ? Oyun.Arguman("-hizli") : null; return h == null ? 1f : float.Parse(h, System.Globalization.CultureInfo.InvariantCulture); } }
    UcusKontrol u; Silahlar s; bool cikis; float cikisSure; int asama; float sonBomba; string ekran; float sonrakiKare; int kare; float enKotu, toplam; int sayi, asan; float bitis = -1f; float kareAraligi = 6f; bool kaybet; float dogus;
    void Start()
    {
        if (!Oyun.TestModu) { enabled = false; return; }
        u = GetComponent<UcusKontrol>(); s = GetComponent<Silahlar>(); u.Bot = true; TakipKamerasi.KokpitSec(Oyun.Arguman("-kokpit") != null); kaybet = Oyun.Arguman("-kaybet") != null; ekran = Oyun.Arguman("-ekran"); string a = Oyun.Arguman("-aralik"); if (a != null) kareAraligi = float.Parse(a, System.Globalization.CultureInfo.InvariantCulture);
        if (ekran != null) Directory.CreateDirectory(ekran); if (Hizlandirma > 1f) Time.maximumDeltaTime = .05f * Hizlandirma;
    }

    bool brifingAlindi, sonucAlindi; int brifKare;
    void Al(string ad) { if (ekran != null) ScreenCapture.CaptureScreenshot(Path.Combine(ekran, ad)); }
    // -ozel: kokpit görünüşünün ve duraklatma ekranının görüntüsünü de alır
    float sureSiniri = -1f; int ozel; float roketZamani,  dusur = -1f;
    void Ozel(float t)
    {
        if (ozel == 0 && t > 24f) { TakipKamerasi.KokpitSec(true); ozel = 1; } else if (ozel == 1 && t > 26f) { Al("kokpit.png"); TakipKamerasi.Bak = new Vector2(26f, -26f); ozel = 10; } else if (ozel == 10 && t > 27.4f) { Al("kokpit_asagi.png"); TakipKamerasi.Bak = new Vector2(-72f, -4f); ozel = 11; } else if (ozel == 11 && t > 28.6f) { Al("kokpit_yan.png"); TakipKamerasi.Bak = Vector2.zero; ozel = 2; }
        else if (ozel == 2 && t > 29.4f) { TakipKamerasi.KokpitSec(false); Oyun.Yonetici.GetComponent<OyunMenusu>().TestDuraklat(true); ozel = 3; StartCoroutine(DuraklatCek()); }
    }
    System.Collections.IEnumerator DuraklatCek() { yield return new WaitForSecondsRealtime(1f); Al("duraklat.png"); yield return new WaitForSecondsRealtime(.5f); Oyun.Yonetici.GetComponent<OyunMenusu>().TestDuraklat(false); ozel = 4; }
    void Update()
    {
        var y = Oyun.Yonetici; if (y != null && OyunMenusu.Brifing) { if (dogus == 0f || ++brifKare < 5) dogus = Time.unscaledTime; if (!brifingAlindi && Time.unscaledTime - dogus > 2f) { brifingAlindi = true; Al("brifing.png"); } return; } if (y == null) return;
        if (Time.timeSinceLevelLoad > 2f) { float ms = Time.unscaledDeltaTime * 1000f; toplam += ms; sayi++; enKotu = Mathf.Max(enKotu, ms); if (ms > 16.7f) asan++; }
        if (ekran != null) { if (Time.timeSinceLevelLoad > sonrakiKare) { sonrakiKare = Time.timeSinceLevelLoad + kareAraligi; ScreenCapture.CaptureScreenshot(Path.Combine(ekran, "b" + y.No + "_" + (kare++).ToString("000") + ".png")); } }
        if (dusur < 0f) { string ds = Oyun.Arguman("-dusur"); dusur = ds == null ? 9999f : float.Parse(ds, System.Globalization.CultureInfo.InvariantCulture); } if (Time.unscaledTime - dogus > dusur && u.Durum == UcusKontrol.Faz.Havada && u.Yukseklik > 60f) { dusur = 9999f; Oyun.Yonetici.Can.Vur(9999f); }
        if (ozel != 4 && ekran != null && Oyun.Arguman("-ozel") != null) Ozel(Time.unscaledTime - dogus);
        if (u.Carpti && !y.Bitti) return;
        if (y.Bitti)
        {
            if (bitis < 0f) { bitis = Time.unscaledTime; Debug.Log(string.Format(System.Globalization.CultureInfo.InvariantCulture, "TEST bolum={0} sonuc={1} baslik={2} neden={3} sure={4:0} puan={5} can={6:0} ort_ms={7:0.00} en_kotu_ms={8:0.0} asan16={9:0.00}% mermiHavuz={10}", y.No, y.Sonuc, y.SonucBasligi, y.SonucNedeni, Time.timeSinceLevelLoad, y.Cuzdan.Puan, y.Can.Can, toplam / Mathf.Max(1, sayi), enKotu, 100f * asan / Mathf.Max(1, sayi), Mermi.Uretilen)); }
            u.GirdiVer(-.1f, 0f, 0f, 0f); s.BotAtes = false; if (!sonucAlindi && Time.unscaledTime - bitis > 4f) { sonucAlindi = true; Al("sonuc.png"); } if (Time.unscaledTime - bitis > 6f) Application.Quit(); return;
        }
        if (sureSiniri < 0f) { string q = Oyun.Arguman("-sure"); sureSiniri = q == null ? 9999f : float.Parse(q, System.Globalization.CultureInfo.InvariantCulture); } if (Time.unscaledTime - dogus > sureSiniri) { Debug.Log(string.Format(System.Globalization.CultureInfo.InvariantCulture, "OLCUM bolum={0} ort_ms={1:0.00} en_kotu={2:0.0} asan={3:0.0}% olcek={4:0.00} {5}x{6}", y.No, toplam / Mathf.Max(1, sayi), enKotu, 100f * asan / Mathf.Max(1, sayi), Goruntu.Olcek, Screen.width, Screen.height)); Application.Quit(); return; }
        if (Time.timeSinceLevelLoad > 900f) { Debug.Log("TEST bolum=" + y.No + " sonuc=ZAMAN_ASIMI gorev=" + y.Gorev); Application.Quit(); return; }
        s.BotAtes = false; if (Oyun.Durdu) return;
        // -kaybet: bölümün kayıp koşulu kendiliğinden gerçekleşsin diye yüksekte bekler
        if (kaybet) { float a = Time.time * .12f; Vector3 m = y.Tren != null ? y.Tren.Bas : new Vector3(0f, 0f, y.No == 5 ? (transform.position.z < -300f ? transform.position.z + 900f : 300f) : 0f); y.Bot.Gec(m + new Vector3(Mathf.Cos(a) * 350f, 620f, Mathf.Sin(a) * 350f)); }
        else y.BotGuncelle();
        Uc(y.Bot);
    }

    void Uc(BotKomutu k)
    {
        Vector3 p = transform.position; float v = Mathf.Max(u.Hiz, 10f);
        if (u.Durum == UcusKontrol.Faz.Yerde && k.kip != BotKomutu.Kip.In) { u.GirdiVer(u.Hiz > u.KalkisHizi * 1.08f ? -.6f : 0f, 0f, 0f, 1f); return; }
        if (u.Durum == UcusKontrol.Faz.Yerde) { u.GirdiVer(0f, 0f, 0f, -1f); return; }
        Vector3 hedef = k.yer; float gaz = 1f; Vector3 duz = hedef - p; duz.y = 0f; float yatay = duz.magnitude, irt = p.y - k.yer.y; bool dalis = false;
        switch (k.kip)
        {
            case BotKomutu.Kip.Bombala:
                // Düz bombalama turu: sabit irtifada hedefin üstüne gelir, hesaplanan düşüş noktası hedefe değince bırakır
                Vector3 dus; float t; bool var_ = Bomba.DususNoktasi(p - transform.up * 1.6f, u.HizVektoru, out dus, out t); float dusus = k.yer.y - dus.y; if (dusus > 5f) { float vy = Mathf.Sqrt(Mathf.Max(1f, 19.62f * (p.y - dus.y))); Vector3 yh = u.HizVektoru; yh.y = 0f; dus -= yh * (dusus / vy); }   // köprü gibi yüksek hedef
                Vector3 beklenen = k.yer + k.hiz * t; Vector3 burun = Yatay(), kala = beklenen - p; kala.y = 0f;
                if (cikis) { cikisSure -= Time.deltaTime; if (cikisSure < 0f || kala.magnitude > 1250f) cikis = false; hedef = p + burun * 400f; hedef.y = k.yer.y + 150f; break; }
                hedef = beklenen; hedef.y = k.yer.y + 150f; float sapma = Vector3.Angle(burun, kala);
                if (sapma > 32f && kala.magnitude < 700f) { cikis = true; cikisSure = 12f; break; }        // dönüş yarıçapına sığmıyor: uzaklaşıp yeniden gir
                if (var_) { Vector3 h = dus - beklenen; h.y = 0f; float boyuna = Vector3.Dot(h, burun); if (h.magnitude < 15f && Time.time - sonBomba > 1.5f) { s.BotBomba = true; sonBomba = Time.time; cikis = true; cikisSure = 3f; } else if (boyuna > 45f && kala.magnitude < 700f) { cikis = true; cikisSure = 12f; } }
                break;
            case BotKomutu.Kip.Vur:
                float uz = Vector3.Distance(p, k.yer); bool sabit = k.hiz == Vector3.zero;
                if (cikis) { cikisSure -= Time.deltaTime; if (cikisSure < 0f || sabit && uz > 1150f) cikis = false; hedef = p + Yatay() * 400f; hedef.y = Mathf.Max(k.yer.y, Dunya.ZeminYuksekligi(p)) + 130f; if (Oyun.Yonetici.No == 5) { hedef = k.yer + new Vector3(Mathf.Sign(p.x - k.yer.x) * 1300f, 125f, 60f); if (uz > 930f) cikis = false; } break; }
                if (sabit && uz < 620f && Vector3.Angle(Yatay(), Vector3.ProjectOnPlane(k.yer - p, Vector3.up)) > 30f) { cikis = true; cikisSure = 16f; break; } hedef = k.yer + k.hiz * (uz / 620f);
                if (uz < (k.hiz == Vector3.zero ? Oyun.Yonetici.No == 5 ? 150f : 210f : 90f)) { cikis = true; cikisSure = Oyun.Yonetici.No == 5 ? 16f : sabit ? 13f : 4f; } if (uz < 700f && Vector3.Angle(transform.forward, hedef - p) < 3.4f) s.BotAtes = true; if (uz < 480f && uz > 160f && Vector3.Angle(transform.forward, hedef - p) < 2.2f && Time.time > roketZamani) { roketZamani = Time.time + 1.1f; s.BotRoket = true; } dalis = k.hiz == Vector3.zero && uz < 800f; break;
            case BotKomutu.Kip.In:
                // Geniş tur, uzun son yaklaşma, 5 derecelik süzülüş, palye
                if (asama == 0) { asama = 1; inisYonu = YolDikligi(k.yer, k.yon) <= YolDikligi(k.yer, k.yon + 180f) ? k.yon : k.yon + 180f; }
                Vector3 yl = Quaternion.Euler(0f, inisYonu, 0f) * Vector3.forward, ba = k.yer - yl * 260f; Vector3 ay = p - ba; float boy = -Vector3.Dot(ay, yl), yan = Vector3.Dot(ay, Vector3.Cross(Vector3.up, yl)); float yk = u.Yukseklik;
                if (asama < 10) { hedef = ba - yl * 1050f + Vector3.up * 130f; if ((hedef - p).magnitude < 360f) asama = 10; gaz = .8f; }
                else if (boy > 0f || yk > 1f)
                { float ileriPay = Mathf.Max(120f, v * 3.2f); hedef = ba + yl * (-boy + ileriPay) - Vector3.Cross(Vector3.up, yl) * yan * .0f; hedef.y = k.yer.y + 2f + Mathf.Max(0f, (boy - ileriPay)) * .085f; float ist = u.KalkisHizi * (boy < 260f ? .90f : 1.18f); gaz = u.Hiz > ist ? 0f : .55f; if (yk < 9f) { hedef.y = p.y - 1.6f; gaz = 0f; } dalis = true; if (boy < -480f) asama = 0; }
                break;
        }
        // Dağdan ve yerden sakın
        if (!dalis) for (float t2 = 1f; t2 < 5f; t2 += 1f) { Vector3 q = p + u.HizVektoru * t2; float z = Dunya.ZeminYuksekligi(q); if (q.y < z + 55f) hedef = new Vector3(q.x, Mathf.Max(hedef.y, z + 200f), q.z); }
        if (k.kip != BotKomutu.Kip.In || asama < 10)
        {
            if (dalis) for (float t2 = .5f; t2 < (Oyun.Yonetici.No == 5 && k.kip == BotKomutu.Kip.Vur ? 1.7f : 2.8f); t2 += .5f) { Vector3 q = p + u.HizVektoru * t2; if (q.y < Dunya.ZeminYuksekligi(q) + 28f) { cikis = true; cikisSure = 3f; dalis = false; hedef = p + Yatay() * 300f + Vector3.up * 190f; break; } }
            // Önü tırmanamayacağı kadar dikse en alçak yöne kırar
            if (Engel(p, Yatay(), v) > p.y + 40f)
            {
                Vector3 h = hedef - p; h.y = 0f; float en = 1e9f; Vector3 sec = Yatay();
                foreach (float ac in new[] { 0f, 30f, -30f, 60f, -60f, 95f, -95f, 140f, -140f }) { Vector3 yo = Quaternion.Euler(0f, ac, 0f) * Yatay(); float e = Engel(p, yo, v) + Vector3.Angle(yo, h) * .8f + Mathf.Abs(ac) * .3f; if (e < en) { en = e; sec = yo; } }
                hedef = p + sec * 350f + Vector3.up * 170f; dalis = false;
            }
        }
        Vector3 yerel = transform.InverseTransformDirection((hedef - p).normalized); float yatisIst, on = Mathf.Atan2(yerel.x, yerel.z) * Mathf.Rad2Deg;
        Vector3 dy = hedef - p; dy.y = 0f; float yawHata = Vector3.SignedAngle(Yatay(), dy, Vector3.up); if (dalis && k.kip != BotKomutu.Kip.In) yawHata = Mathf.Clamp(yawHata, -25f, 25f);
        yatisIst = Mathf.Clamp(yawHata * 1.9f, -66f, 66f); if (Oyun.Yonetici.Arkada && k.kip == BotKomutu.Kip.Gec && !(k.kip == BotKomutu.Kip.Bombala && !cikis && Mathf.Abs(yawHata) < 12f)) yatisIst = Mathf.Clamp(yatisIst + Mathf.Sin(Time.time * 1.5f) * 48f, -72f, 72f); if (k.kip == BotKomutu.Kip.In && u.Yukseklik < 25f) yatisIst = Mathf.Clamp(yatisIst, -10f, 10f);
        float yatis = -u.YatisDerece, dYatis = Mathf.Clamp((yatisIst - yatis) / 28f, -1f, 1f); float dik = Mathf.Asin(Mathf.Clamp((hedef - p).normalized.y, -1f, 1f)) * Mathf.Rad2Deg; float hata = dik + u.DalisDerece + (Mathf.Abs(yatis) > 20f ? Mathf.Abs(yatis) * .10f : 0f);
        if (u.Hiz < u.KalkisHizi * 1.02f && k.kip != BotKomutu.Kip.In) hata = Mathf.Min(hata, -4f - u.DalisDerece * -1f);
        u.GirdiVer(Mathf.Clamp(-hata / 9f, -1f, 1f), dYatis, Mathf.Clamp(on / 14f, -1f, 1f) * (Mathf.Abs(yawHata) < 14f ? 1f : 0f), Mathf.Clamp((gaz - u.GazOrani) * 8f, -1f, 1f));
    }
    float inisYonu;
    // Süzülüş hattının üstüne en çok ne kadar arazi çıkıyor: iniş için temiz yön seçilir
    static float YolDikligi(Vector3 yer, float yon) { Vector3 yl = Quaternion.Euler(0f, yon, 0f) * Vector3.forward; float e = -1e9f; for (float m = 300f; m < 1500f; m += 50f) e = Mathf.Max(e, Dunya.ZeminYuksekligi(yer - yl * m) - yer.y - Mathf.Max(0f, m - 260f) * .085f); return e; }
    static float Engel(Vector3 p, Vector3 yon, float v) { float e = -1e9f; for (float m = 150f; m <= 750f; m += 75f) e = Mathf.Max(e, Dunya.ZeminYuksekligi(p + yon * m) - m * .22f); return e + 45f; }
    Vector3 Yatay() { Vector3 f = transform.forward; f.y = 0f; return f.sqrMagnitude < .01f ? transform.up : f.normalized; }
}
