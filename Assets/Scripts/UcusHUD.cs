using System.Collections.Generic;
using System.Text;
using Unity.Profiling;
using UnityEngine;

// Dalış göstergesi: bomba bırakma penceresi (45-70 derece dalış, 120-260 m irtifa).
public static class DalisGostergesi
{
    public const float EnAzAci = 45f, EnCokAci = 70f, EnAzIrtifa = 120f, EnCokIrtifa = 260f;
    static bool Tapa { get { return Oyun.Yonetici != null && Oyun.Yonetici.Silah.TapaGecikmeli; } }
    // Dalıştan çıkarken kaybedilen irtifa: r = v² / (4g), Δh = r (1 - cos θ)
    public static float Toparlanma(UcusKontrol u) { return u.Hiz * u.Hiz / (4f * 9.81f) * (1f - Mathf.Cos(Mathf.Max(0f, u.DalisDerece) * Mathf.Deg2Rad)); }
    // Gecikmeli tapada parça tesiri sınırı kalkar: alt sınırı yalnız toparlanma belirler
    public static float AltSinir(UcusKontrol u) { return Tapa ? Mathf.Max(35f, Toparlanma(u) + 20f) : EnAzIrtifa; }
    public static bool AciUygun(UcusKontrol u) { return u.DalisDerece >= (Tapa ? 5f : EnAzAci) && u.DalisDerece <= EnCokAci; }
    public static bool Pencere(UcusKontrol u) { return AciUygun(u) && u.Yukseklik >= AltSinir(u) && u.Yukseklik <= EnCokIrtifa; }
}

// Uçuş arayüzü: bilgiler köşelerde, ortada yalnız nişangâh.
// Dost bakır üçgen, düşman gri altıgen: renk ayırt edemeyen oyuncu şekilden anlar.
public class UcusHUD : MonoBehaviour
{
    BolumYoneticisi y; SilahPaneli panel; Texture2D pusula; Camera kam; bool olcum; float tamYazi = -9f; int tamMiktar;
    readonly StringBuilder sb = new StringBuilder(); float ms, enKotu, olcumSayac; ProfilerRecorder ana, cizim, ucgen, bellek; static readonly string[] isler = { "BehaviourUpdate", "FixedBehaviourUpdate", "Physics.Processing", "Inl_UniversalRenderPipeline.RenderSingleCameraInternal: Main Camera", "GUI.Repaint", "ParticleSystem.Update" };
    static readonly string[] isAdi = { "Betik Update", "Betik FixedUpdate", "Fizik", "URP kamera", "Arayüz", "Parçacık" }; readonly List<ProfilerRecorder> kayitci = new List<ProfilerRecorder>(); string olcumYazisi = ""; readonly FrameTiming[] zaman = new FrameTiming[1];

    public void Kur(BolumYoneticisi b)
    {
        y = b; panel = new SilahPaneli(); pusula = Resources.Load<Texture2D>("HUD/pusula-serit");
        y.Cuzdan.PuanEklendi += m => { tamMiktar = m; tamYazi = Time.time; }; olcum = Oyun.Arguman("-olcum") != null;
        ana = ProfilerRecorder.StartNew(ProfilerCategory.Internal, "Main Thread", 30); cizim = ProfilerRecorder.StartNew(ProfilerCategory.Render, "SetPass Calls Count"); ucgen = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Triangles Count"); bellek = ProfilerRecorder.StartNew(ProfilerCategory.Memory, "GC Allocated In Frame");
        foreach (var i in isler) kayitci.Add(ProfilerRecorder.StartNew(new ProfilerMarker(i), 30));
    }
    void OnDestroy() { ana.Dispose(); cizim.Dispose(); ucgen.Dispose(); bellek.Dispose(); foreach (var k in kayitci) k.Dispose(); }

    void Update()
    {
        if (y == null) return; if (Girdi.Basildi("Olcum")) olcum = !olcum; if (Girdi.Basildi("Arayuz") && !Oyun.Durdu) { DonemHUD.Acik = !DonemHUD.Acik; if (DonemHUD.Acik) TakipKamerasi.KokpitSec(false); }
        ms = Mathf.Lerp(ms, Time.unscaledDeltaTime * 1000f, .05f); enKotu = Mathf.Max(enKotu, Time.unscaledDeltaTime * 1000f);
        if ((olcumSayac -= Time.unscaledDeltaTime) < 0f)
        {
            olcumSayac = .5f; if (!olcum) { enKotu = 0f; return; } sb.Clear();
            sb.Append("Kare  ").Append(ms.ToString("0.0")).Append(" ms   en uzun ").Append(enKotu.ToString("0.0")).Append(" ms   (hedef 16,6)\n");
            if (ana.Valid) sb.Append("Ana iş parçacığı  ").Append((Ort(ana)).ToString("0.00")).Append(" ms\n");
            FrameTimingManager.CaptureFrameTimings(); if (FrameTimingManager.GetLatestTimings(1, zaman) > 0) sb.Append("CPU ana  ").Append(zaman[0].cpuMainThreadFrameTime.ToString("0.0")).Append("   CPU çizim  ").Append(zaman[0].cpuRenderThreadFrameTime.ToString("0.0")).Append("   GPU  ").Append(zaman[0].gpuFrameTime.ToString("0.0")).Append(" ms\n"); sb.Append("Çizim ").Append(Screen.width).Append("x").Append(Screen.height).Append("  ölçek ").Append(Goruntu.Olcek.ToString("0.00")).Append("\n");
            for (int i = 0; i < isler.Length; i++) if (kayitci[i].Valid && kayitci[i].Count > 0) sb.Append(isAdi[i]).Append("  ").Append(Ort(kayitci[i]).ToString("0.00")).Append(" ms\n");
            if (ucgen.LastValue > 0) sb.Append("SetPass ").Append(cizim.LastValue).Append("   üçgen ").Append((ucgen.LastValue / 1000).ToString()).Append(" bin   çöp ").Append(bellek.LastValue).Append(" B\n");
            sb.Append("Mermi havuzu  ").Append(Mermi.Etkin).Append(" etkin / ").Append(Mermi.Uretilen).Append(" nesne"); olcumYazisi = sb.ToString(); enKotu = 0f;
        }
    }
    static float Ort(ProfilerRecorder r) { double t = 0; int n = r.Count; for (int i = 0; i < n; i++) t += r.GetSample(i).Value; return n == 0 ? 0f : (float)(t / n * 1e-6); }

    void OnGUI()
    {
        if (Event.current.type != EventType.Repaint || y == null || Oyun.Ucak == null) return;
        GUI.depth = 10; Arayuz.Basla(); if (kam == null) kam = Camera.main;
        if (!y.Bitti && !Oyun.Durdu) { if (Oyun.Ucak.Carpti) { Bilgi(); } else if (DonemHUD.Acik) { DonemHUD.Ciz(y, kam); Nisan(); Uyarilar(); } else { Isaretler(); Nisan(); Kadranlar(); if (!TakipKamerasi.Icerde) Pusula(); Bilgi(); Uyarilar(); } }
        if (Time.time - GorevYoneticisi.SonFoto < .28f) Arayuz.Dolgu(new Rect(0, 0, Arayuz.W, Arayuz.H), new Color(1f, 1f, 1f, .75f * (1f - (Time.time - GorevYoneticisi.SonFoto) / .28f)));
        if (olcum) { Rect r = new Rect(Arayuz.W - 560f, 330f, 520f, 300f); Arayuz.Panel(r); Arayuz.Yazi(new Rect(r.x + 18f, r.y + 14f, r.width - 30f, r.height - 20f), olcumYazisi, 23, Arayuz.Kagit, TextAnchor.UpperLeft, false); }
        Arayuz.Bitir();
    }


    Kokpit.Ibre iHiz, iYuk, iKm;
    // Dış görünüşün saatleri uçağın kendi kokpitindekilerle aynı yüzü ve aynı yaylı ibreyi kullanır
    void Kadran(Rect r, string tip, float a, float b, bool ikinci, string deger)
    {
        string stil = Oyun.Ucak.Veri.kadranStili; Vector2 m = r.center; Arayuz.Dolgu(new Rect(0f, 0f, 0f, 0f), Color.clear); Color e = GUI.color; GUI.color = new Color(1f, 1f, 1f, .94f); GUI.DrawTexture(r, Kokpit.Yuz(tip + "_" + stil, 0f).GetTexture("_BaseMap"), ScaleMode.ScaleToFit); GUI.color = e;
        Arayuz.Cember(m, r.width * .497f, 5f, new Color(.09f, .09f, .10f), 48); Color c = stil == "krem" ? new Color(.10f, .09f, .08f) : new Color(.90f, .92f, .82f); if (ikinci) IbreCiz(m, r.width * .25f, b, 9f, c); IbreCiz(m, r.width * .39f, a, 5f, c); Arayuz.Cember(m, 5f, 10f, c, 12);
        Arayuz.Yazi(new Rect(r.x, r.yMax + 2f, r.width, 28f), deger, 21, Arayuz.Kagit);
    }
    static void IbreCiz(Vector2 m, float boy, float aci, float kalin, Color c) { float q = aci * Mathf.Deg2Rad; Vector2 v = new Vector2(Mathf.Sin(q), -Mathf.Cos(q)); Arayuz.Cizgi(m - v * boy * .22f, m + v * boy, kalin, c); }

    void Kadranlar()
    {
        var u = Oyun.Ucak; float W = Arayuz.W, H = Arayuz.H;
        // Sol alt: hız, gaz, uçağın canı
        bool ic = TakipKamerasi.Icerde; float dt = Time.deltaTime, yk = Mathf.Max(0f, u.transform.position.y - u.Veri.merkezYuksekligi), titre = (Mathf.PerlinNoise(Time.time * 29f, 1f) - .5f) * (1f + 2f * u.GazOrani);
        float aH = iHiz.Izle(Mathf.Lerp(-150f, 150f, Mathf.Clamp01(u.Hiz * 3.6f / u.Veri.hizOlcegi)), dt) + titre, aY = iYuk.Izle(yk * .36f, dt), aK = iKm.Izle(yk * .036f, dt);
        // Kokpitte saatler panelin üstündedir; ekranda yalnız küçük bir yazı kalır
        if (ic) Arayuz.Yazi(new Rect(332f, H - 64f, 262f, 28f), Mathf.RoundToInt(u.Hiz * 3.6f) + " km/sa   " + Mathf.RoundToInt(u.Yukseklik) + " m", 22, Arayuz.Kagit, TextAnchor.MiddleLeft);
        else Kadran(new Rect(28f, H - 276f, 220f, 220f), "hiz", aH, 0f, false, Mathf.RoundToInt(u.Hiz * 3.6f) + " km/sa");
        panel.Sol(y, ic ? 28f : 262f, H - 28f);
        // Sağ alt: yükseklik, cephane, dalış
        if (!ic) Kadran(new Rect(W - 248f, H - 276f, 220f, 220f), "irtifa", aY, aK, true, Mathf.RoundToInt(u.Yukseklik) + " m");
        var s = y.Silah; Rect sr = panel.Sag(y, ic ? W - 28f : W - 262f, H - 28f);
        if (s.BombaKapasite > 0 && u.DalisDerece > (s.TapaGecikmeli ? 5f : 12f) && s.Bombalar > 0) { float alt = DalisGostergesi.AltSinir(u); bool p = DalisGostergesi.Pencere(u); Arayuz.Yazi(new Rect(sr.xMax - 396f, sr.y - 42f, 396f, 32f), (p ? "BIRAK  " : u.Yukseklik < alt ? "ÇOK ALÇAK  " : "DALIŞ  ") + Mathf.RoundToInt(u.DalisDerece) + "°  " + Mathf.RoundToInt(u.Yukseklik) + " m", 25, p ? Arayuz.Iyi : u.Yukseklik < alt ? Arayuz.Tehlike : Arayuz.Kagit, TextAnchor.MiddleRight); }
    }

    void Pusula()
    {
        const float en = 460f, gor = 100f; float rota = Oyun.Ucak.transform.eulerAngles.y, x0 = Arayuz.W / 2f - en / 2f, gorus = gor / 180f; float boy = 34f; Color e = GUI.color; GUI.color = new Color(1f, 1f, 1f, .92f);
        GUI.DrawTextureWithTexCoords(new Rect(x0, 26f, en, boy), pusula, new Rect(.5f + rota / 180f - gorus / 2f, 1f - .9688f, gorus, .5547f)); GUI.color = e;
        string[] ad = { "K", "KD", "D", "GD", "G", "GB", "B", "KB" };
        for (int i = 0; i < 8; i++) { float f = Mathf.DeltaAngle(rota, i * 45f); if (Mathf.Abs(f) < 45f) Arayuz.Yazi(new Rect(Arayuz.W / 2f + f / gor * en - 24f, 32f, 48f, 24f), ad[i], 19, new Color(.08f, .07f, .06f), TextAnchor.MiddleCenter, false); }
        Arayuz.Dolgu(new Rect(Arayuz.W / 2f - 1.5f, 16f, 3f, 14f), Arayuz.Tehlike); Arayuz.Yazi(new Rect(Arayuz.W / 2f - 50f, 60f, 100f, 28f), (Mathf.RoundToInt(rota) % 360).ToString("000") + "°", 21, Arayuz.Kagit);
    }

    void Bilgi()
    {
        // Sol üst: görev ve bölümün sayaçları. Sağ üst: süre ve puan.
        int n = 1; foreach (var s in y.EkBilgi()) n++; float gy = Arayuz.Yukseklik(y.Gorev, 27, 400f); Rect r = new Rect(28f, 26f, 440f, 58f + gy + n * 29f); Arayuz.Panel(r);
        Arayuz.Yazi(new Rect(48f, 34f, 400f, 28f), "Bölüm " + y.No + " · " + Oyun.BolumAdlari[y.No], 21, Arayuz.Pirinc, TextAnchor.MiddleLeft, false); Arayuz.Yazi(new Rect(48f, 64f, 400f, gy + 4f), y.Gorev, 27, Arayuz.Kagit, TextAnchor.UpperLeft, false);
        float k = 72f + gy; float yk = Oyun.Ucak.Yakit; Arayuz.Yazi(new Rect(48f, k, 410f, 28f), (yk < .2f ? "YAKIT AZ  %" : "Yakıt  %") + Mathf.CeilToInt(yk * 100f) + (y.Silah.BombaKapasite > 0 ? "   ·   Tapa  " + (y.Silah.TapaGecikmeli ? "2 sn" : "anında") : ""), 22, yk < .2f ? Arayuz.Tehlike : new Color(.93f, .91f, .85f, .85f), TextAnchor.MiddleLeft, false); k += 29f; foreach (var s in y.EkBilgi()) { Arayuz.Yazi(new Rect(48f, k, 410f, 28f), s, 22, s == "IŞIKTASIN" ? Arayuz.Tehlike : new Color(.93f, .91f, .85f, .85f), TextAnchor.MiddleLeft, false); k += 29f; }
        bool sure = y.SureVar || y is TrenGorevi && ((TrenGorevi)y).SureGoster; float x = Arayuz.W - 268f; r = new Rect(x, 26f, 240f, sure ? 128f : 62f); Arayuz.Panel(r); float py = 34f;
        if (sure) { int t = Mathf.CeilToInt(y.KalanSure); bool son = t <= 10 && !(y is TrenGorevi); Arayuz.Yazi(new Rect(x + 18f, 34f, 210f, 24f), y.SureAdi, 18, Arayuz.Pirinc, TextAnchor.MiddleLeft, false); Arayuz.Yazi(new Rect(x + 18f, 52f, 204f, 52f), (t / 60) + ":" + (t % 60).ToString("00"), son ? 50 : 44, son ? Arayuz.Tehlike : Arayuz.Kagit, TextAnchor.MiddleLeft, false); py = 104f; }
        Arayuz.Yazi(new Rect(x + 18f, py, 204f, 40f), "Puan  " + y.Cuzdan.Puan, 27, Arayuz.Kagit, TextAnchor.MiddleLeft, false);
        float a = Time.time - tamYazi; if (a < 1.6f) Arayuz.Yazi(new Rect(x - 130f, 60f - a * 22f, 120f, 50f), "+" + tamMiktar, 40, new Color(.98f, .82f, .45f, 1f - a / 1.6f), TextAnchor.MiddleRight);
    }

    void Uyarilar()
    {
        var u = Oyun.Ucak; float m = Arayuz.W / 2f; float yy = 98f;
        if (y.Arkada && u.Durum == UcusKontrol.Faz.Havada) { Rect r = new Rect(m - 160f, yy, 320f, 46f); Arayuz.Dolgu(r, new Color(.75f, .12f, .08f, Time.time % .7f < .45f ? .9f : .55f)); Arayuz.Yazi(r, "ARKANDA AVCI", 30, Color.white); yy += 56f; }
        string s = u.Perdovites && u.Durum == UcusKontrol.Faz.Havada ? "PERDÖVİTES: burnu indir, gaz ver" : y.DisariSuresi > 0f ? "Görev bölgesinden çıkıyorsun: geri dön (" + Mathf.CeilToInt(14f - y.DisariSuresi) + ")" : null;
        if (s != null) { Arayuz.Yazi(new Rect(m - 400f, yy, 800f, 42f), s, 31, Arayuz.Tehlike); yy += 46f; }
        float a = Time.time - y.DuyuruZamani; if (a < 5f) Arayuz.Yazi(new Rect(m - 460f, yy, 920f, 44f), y.Duyuru, 30, new Color(.96f, .92f, .82f, Mathf.Clamp01((5f - a) * 1.5f)));
        if (u.Durum == UcusKontrol.Faz.Yerde && !u.Carpti && !u.KumandaKapali)
        {
            string t = u.Hiz >= u.KalkisHizi ? Girdi.Tus("Yunuslama", "negative") + " ile burnu kaldır" : u.GazOrani < .9f && u.Hiz < 5f ? Girdi.Tus("Gaz", "positive") + " ile gaz ver" : "Hızlan: " + Mathf.RoundToInt(u.Hiz * 3.6f) + " / " + Mathf.RoundToInt(u.KalkisHizi * 3.6f) + " km/sa";
            Arayuz.Yazi(new Rect(m - 400f, Arayuz.H - 120f, 800f, 48f), t, 34, u.Hiz >= u.KalkisHizi ? Arayuz.Iyi : Arayuz.Kagit);
        }
    }

    // Ortada yalnız nişangâh: makinelinin kesiştiği nokta; dalışta bombanın düşeceği yer.
    void Nisan()
    {
        var u = Oyun.Ucak; if (u.Carpti || y.Silah.MermiKapasite == 0 && y.Silah.BombaKapasite == 0 || u.Durum == UcusKontrol.Faz.Yerde) return;
        Vector3 p = kam.WorldToScreenPoint(u.transform.position + u.transform.forward * 320f); if (p.z > 0f) { Vector2 e = Arayuz.Ekrana(p); Color c = new Color(1f, .93f, .75f, .9f); Arayuz.Cember(e, 19f, 2f, c, 28); Arayuz.Dolgu(new Rect(e.x - 1.5f, e.y - 1.5f, 3f, 3f), c); }
        if (y.Silah.Bombalar == 0 || u.DalisDerece < 8f) return; Vector3 yer; float t; if (!Bomba.DususNoktasi(u.transform.position - u.transform.up * 1.6f, u.HizVektoru, out yer, out t)) return;
        p = kam.WorldToScreenPoint(yer); if (p.z <= 0f) return; bool pen = DalisGostergesi.Pencere(u); Color b = pen ? Arayuz.Iyi : new Color(.98f, .75f, .35f, .9f); Vector2 q = Arayuz.Ekrana(p); Arayuz.Cember(q, 30f, 2.5f, b); Arayuz.Cizgi(q - Vector2.right * 40f, q - Vector2.right * 22f, 2.5f, b); Arayuz.Cizgi(q + Vector2.right * 22f, q + Vector2.right * 40f, 2.5f, b);
    }

    void Sekil(Isaret.Tur t, Vector2 e, float b)
    {
        if (t == Isaret.Tur.Dost) { Vector2 a = e + new Vector2(0f, -b), c = e + new Vector2(b * .9f, b * .6f), d = e + new Vector2(-b * .9f, b * .6f); Arayuz.Cizgi(a, c, 3f, Arayuz.Dost); Arayuz.Cizgi(c, d, 3f, Arayuz.Dost); Arayuz.Cizgi(d, a, 3f, Arayuz.Dost); }
        else if (t == Isaret.Tur.Dusman) Arayuz.Cember(e, b * .85f, 2.5f, Arayuz.Dusman, 6);
        else { Color c = t == Isaret.Tur.Hedef ? new Color(.98f, .82f, .45f) : new Color(.93f, .91f, .85f, .75f); float k = b * .45f; foreach (int i in new[] { -1, 1 }) foreach (int j in new[] { -1, 1 }) { Vector2 q = e + new Vector2(i * b, j * b); Arayuz.Cizgi(q, q - new Vector2(i * k, 0f), 2.5f, c); Arayuz.Cizgi(q, q - new Vector2(0f, j * k), 2.5f, c); } }
    }
    // Köşelerdeki panellerin üstüne işaret ve ok düşmesin: noktayı panelin en yakın iç kenarına iter
    static Vector2 Kacir(Vector2 q, float W, float H)
    {
        bool sol = q.x < W / 2f, ust = q.y < H / 2f; float en = ust ? (sol ? 500f : 310f) : 585f, boy = ust ? (sol ? 324f : 175f) : sol && Oyun.Yonetici.No == 4 ? 375f : 300f; float ix = sol ? en - q.x : q.x - (W - en), iy = ust ? boy - q.y : q.y - (H - boy);
        if (ix <= 0f || iy <= 0f) return q; if (ix < iy) q.x += sol ? ix : -ix; else q.y += ust ? iy : -iy; return q;
    }
    void Isaretler()
    {
        float W = Arayuz.W, H = Arayuz.H; Vector2 m = new Vector2(W / 2f, H / 2f); float a = W / 2f - 110f, b = H / 2f - 190f; Vector3 ben = Oyun.Ucak.transform.position; int ok = 0;
        foreach (var i in y.Isaretler)
        {
            if (!i.gecerli()) continue; Vector3 d = i.yer(); float uz = Vector3.Distance(ben, d); if (uz > i.menzil) continue;
            Vector3 s = kam.WorldToScreenPoint(d); bool on = s.z > 0f; if (!on) { s.x = Screen.width - s.x; s.y = Screen.height - s.y; } Vector2 e = Arayuz.Ekrana(s); Color c = i.tur == Isaret.Tur.Dost ? Arayuz.Dost : i.tur == Isaret.Tur.Dusman ? Arayuz.Dusman : new Color(.98f, .86f, .58f);
            string mes = uz >= 1000f ? (uz / 1000f).ToString("0.0") + " km" : Mathf.RoundToInt(uz) + " m";
            if (on && e.x > 40f && e.x < W - 40f && e.y > 100f && e.y < H - 60f && Kacir(e, W, H) == e) { Sekil(i.tur, e, i.tur == Isaret.Tur.YanHedef ? 13f : i.tur == Isaret.Tur.Dusman ? 13f : 17f); string t = i.yazi(); if (t != "" && (uz < 2600f || i.tur != Isaret.Tur.Dusman)) Arayuz.Yazi(new Rect(e.x - 120f, e.y + 19f, 240f, 24f), t, 18, c); Arayuz.Yazi(new Rect(e.x - 60f, e.y + (t == "" ? 18f : 38f), 120f, 24f), mes, 18, c); }
            else if (i.tur != Isaret.Tur.Dusman || uz < 700f)
            {   // ekran dışı: kenarda yön oku
                if (++ok > (TakipKamerasi.Icerde ? 2 : 7) || TakipKamerasi.Icerde && i.tur == Isaret.Tur.YanHedef) continue; Vector2 v = e - m; if (v.sqrMagnitude < 1f) v = Vector2.up; v *= Mathf.Min(a / Mathf.Max(.01f, Mathf.Abs(v.x)), b / Mathf.Max(.01f, Mathf.Abs(v.y))); if (TakipKamerasi.Icerde) v = new Vector2(v.x < 0f ? -(W / 2f - 70f) : W / 2f - 70f, Mathf.Clamp(v.y, 160f - m.y, H * .46f - m.y)); Vector2 q = m + v, n = v.normalized, t = new Vector2(-n.y, n.x); q = Kacir(q, W, H);
                Arayuz.Cizgi(q + n * 16f, q - n * 8f + t * 13f, 3.5f, c); Arayuz.Cizgi(q + n * 16f, q - n * 8f - t * 13f, 3.5f, c); Arayuz.Yazi(new Rect(q.x - n.x * 34f - 60f, q.y - n.y * 34f - 12f, 120f, 24f), mes, 18, c);
            }
        }
    }
}
