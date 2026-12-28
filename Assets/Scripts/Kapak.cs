using System.Collections.Generic;
using System.IO;
using UnityEngine;

// Kapak: canlı hava alanı, bölüm kartları, hangar, uçuş kaydı, künye, ayarlar ve çıkış.
public class Kapak : MonoBehaviour
{
    enum Sayfa { Ana, Hangar, Kayit, Kunye, Ayarlar, Atolye } Sayfa sayfa; Transform kam; GameObject ucak; int haritaBolum = 1; Texture2D harita; List<OlayKaydi.Satir> olaylar; int oturum; string kunye; float kaydir; int gosterilen = -1; float testZaman; int testAdim;
    static bool gecildi;
    void Start()
    {
        int tb; if (!gecildi && int.TryParse(Oyun.Arguman("-test"), out tb) && tb > 0) { gecildi = true; Oyun.Ac(tb); return; }
        Oyun.Yonetici = null; Oyun.Ucak = null; Oyun.Durdu = false; Time.timeScale = 1f; AudioListener.pause = false;
        Dunya.Kur(0); Dunya.Koy("Hangar", Dunya.Yere(30f, -40f), -90f); Dunya.Koy("Hangar", Dunya.Yere(30f, -68f), -90f); Dunya.Koy("Ev", Dunya.Yere(62f, 24f), 70f);
        var c = new GameObject("Main Camera") { tag = "MainCamera" }; var k = c.AddComponent<Camera>(); c.AddComponent<AudioListener>(); k.fieldOfView = 34f; k.farClipPlane = 14000f; k.nearClipPlane = .1f; var e = UnityEngine.Rendering.Universal.CameraExtensions.GetUniversalAdditionalCameraData(k); e.renderPostProcessing = true; e.antialiasing = UnityEngine.Rendering.Universal.AntialiasingMode.SubpixelMorphologicalAntiAliasing; kam = c.transform;
        UcakGoster(global::Kayit.Acik(global::Kayit.Veri.seciliUcak) ? global::Kayit.Veri.seciliUcak : 0); Ses.Muzik("muzik_kapak"); kunye = Resources.Load<TextAsset>("Kunye").text; Arayuz.Sec(0);
    }
    void UcakGoster(int i)
    {
        if (gosterilen == i) return; gosterilen = i; if (ucak) Destroy(ucak); var v = global::Kayit.Defter(i); ucak = Dunya.Koy(v.model, Vector3.zero, 0f, Katman.Ucak, false); Kokpit.Tak(ucak.transform, v);
        ucak.transform.SetPositionAndRotation(Dunya.Yere(0f, -20f), Quaternion.Euler(-v.kuyrukAcisi, 215f, 0f)); ucak.transform.position += Vector3.up * v.yerPayi; var p = ucak.transform.Find("Pervane"); if (p) p.localRotation *= Quaternion.Euler(0f, 0f, 24f);
    }
    void LateUpdate()
    {
        if (ucak == null) return;
        float a = 252f + Mathf.Sin(Time.time * .06f) * 20f; Vector3 m = ucak.transform.position + Vector3.up * 1.5f; Vector3 y = Quaternion.Euler(4f + Mathf.Sin(Time.time * .05f) * 2f, a - 180f, 0f) * Vector3.back; Vector3 p = m + y * 13.5f; p.y = Mathf.Max(p.y, Dunya.AraziYuksekligi(p.x, p.z) + .8f);
        kam.position = p; Quaternion q = Quaternion.LookRotation(m - p); kam.rotation = q * Quaternion.Euler(0f, sayfa == Sayfa.Ana || sayfa == Sayfa.Hangar ? -7.5f : 9f, 0f);
        if (sayfa != Sayfa.Ana && Girdi.Basildi("Duraklat")) Git(Sayfa.Ana);
        if (Oyun.TestModu) Test();
    }
    // -test 0: her sayfanın görüntüsünü alır
    void Test()
    {
        string d = Oyun.Arguman("-ekran"); if (Time.timeSinceLevelLoad < 3f + testAdim * 1.6f || Time.time < testZaman) return; string[] ad = { "kapak", "hangar", "kayit", "kunye", "ayarlar", "atolye", "kontroller" };
        if (testAdim % 2 == 0 && testAdim / 2 < 7) { Git(testAdim == 12 ? Sayfa.Ayarlar : (Sayfa)(testAdim / 2)); if (testAdim == 12) Arayuz.KontrollerAcik = true; if (testAdim == 4) { haritaBolum = 5; Harita(); } } else if (testAdim / 2 < 7 && d != null) { Directory.CreateDirectory(d); ScreenCapture.CaptureScreenshot(Path.Combine(d, ad[testAdim / 2] + ".png")); } else Application.Quit(); testAdim++;
    }
    void Git(Sayfa s) { sayfa = s; kaydir = 0f; Arayuz.Sec(0); if (s == Sayfa.Kayit) Harita(); if (s == Sayfa.Ana) UcakGoster(global::Kayit.Veri.seciliUcak); }

    void OnGUI()
    {
        if (Event.current.type != EventType.Repaint || ucak == null) return; Arayuz.Basla(); float W = Arayuz.W, H = Arayuz.H; var v = global::Kayit.Veri;
        Arayuz.Perde(new Rect(0f, 0f, W * .62f, H), .82f); if (sayfa == Sayfa.Ana) Arayuz.Dolgu(new Rect(0f, H - 300f, W, 300f), new Color(.035f, .045f, .055f, .38f));
        if (!v.kayitSoruldu && !Oyun.TestModu) Izin(W, H);
        else if (sayfa == Sayfa.Ana) Ana(W, H); else if (sayfa == Sayfa.Hangar) Hangar(W, H); else if (sayfa == Sayfa.Kayit) KayitSayfasi(W, H); else if (sayfa == Sayfa.Kunye) Kunye(W, H); else if (sayfa == Sayfa.Atolye) Atolye(W, H);
        else if (Arayuz.Ayarlar(new Rect(90f, H / 2f - 350f, 760f, 706f))) Git(Sayfa.Ana);
        Arayuz.Bitir();
    }
    void Izin(float W, float H)
    {
        Rect r = new Rect(W / 2f - 380f, H / 2f - 210f, 760f, 420f); Arayuz.Panel(r); Arayuz.Yazi(new Rect(r.x + 50f, r.y + 28f, 660f, 60f), "Uçuş kaydı tutulsun mu?", 44, Arayuz.Kagit, TextAnchor.MiddleLeft);
        Arayuz.Yazi(new Rect(r.x + 50f, r.y + 100f, 660f, 180f), "Oyun dengesini ayarlamak için kalkış, vurulma, bomba ve bölüm sonu olayları zaman ve konumla yazılır. Kayıt yalnız bu bilgisayarda durur; adın ya da cihaz bilgin yazılmaz. İstediğin an Ayarlar'dan kapatabilirsin.", 26, Arayuz.Kagit, TextAnchor.UpperLeft, false);
        bool e = Arayuz.Dugme(new Rect(r.x + 50f, r.yMax - 92f, 300f, 60f), "Kayda izin ver", 28), h = Arayuz.Dugme(new Rect(r.x + 370f, r.yMax - 92f, 300f, 60f), "İzin verme", 28); if (e || h) { global::Kayit.Veri.kayitIzni = e; global::Kayit.Veri.kayitSoruldu = true; global::Kayit.Yaz(); Arayuz.Sec(0); }
    }
    void Ana(float W, float H)
    {
        var v = global::Kayit.Veri; Arayuz.Yazi(new Rect(90f, 70f, 900f, 150f), "NU.D.36", 132, Arayuz.Kagit, TextAnchor.MiddleLeft); Arayuz.Yazi(new Rect(96f, 214f, 800f, 40f), "Beş bölümlük uçuş oyunu", 32, Arayuz.Kagit, TextAnchor.MiddleLeft);
        float bw = Mathf.Min(330f, (W - 180f - 4f * 16f) / 5f), by = H - 268f;
        for (int i = 1; i <= 5; i++)
        {
            Rect r = new Rect(90f + (i - 1) * (bw + 16f), by, bw, 178f); if (Arayuz.Dugme(r, "", 20)) Oyun.Ac(i); Color c = Arayuz.Kagit; Rect ic = new Rect(r.x + 20f, r.y, r.width - 34f, r.height); Arayuz.Dolgu(new Rect(r.x + 2f, r.y + 2f, r.width - 4f, r.height - 5f), new Color(.045f, .05f, .055f, .88f));
            Arayuz.Yazi(new Rect(ic.x, r.y + 12f, ic.width, 26f), "Bölüm " + i, 21, Arayuz.Pirinc, TextAnchor.MiddleLeft, false); Arayuz.Yazi(new Rect(ic.x, r.y + 36f, ic.width, 42f), Oyun.BolumAdlari[i], 31, c, TextAnchor.MiddleLeft, false); Arayuz.Yazi(new Rect(ic.x, r.y + 80f, ic.width, 60f), Oyun.BolumOzeti[i], 21, new Color(c.r, c.g, c.b, .8f), TextAnchor.UpperLeft, false);
            Arayuz.Yazi(new Rect(ic.x, r.yMax - 38f, ic.width, 28f), v.bitti[i] ? "Tamamlandı · en iyi " + v.enIyi[i] : "Henüz uçulmadı", 20, v.bitti[i] ? Arayuz.Iyi : new Color(1f, 1f, 1f, .55f), TextAnchor.MiddleLeft, false);
        }
        string[] m = { "Hangar", "Uçuş kaydı", "Atölye", "Ayarlar", "Künye", "Çıkış" }; Sayfa[] s = { Sayfa.Hangar, Sayfa.Kayit, Sayfa.Atolye, Sayfa.Ayarlar, Sayfa.Kunye }; for (int i = 0; i < 6; i++) if (Arayuz.Dugme(new Rect(90f, 290f + i * 62f, 270f, 52f), m[i], 28, true, TextAnchor.MiddleLeft)) { if (i == 5) Application.Quit(); else Git(s[i]); }
        Arayuz.Yazi(new Rect(90f, H - 66f, 900f, 34f), "İtibar " + v.itibar + (Sonraki() != null ? "   ·   sıradaki uçak: " + Sonraki().ad + " (" + Sonraki().acilisItibari + " itibar)" : "   ·   bütün uçaklar açık"), 24, Arayuz.Kagit, TextAnchor.MiddleLeft); Arayuz.Yazi(new Rect(W - 590f, H - 66f, 500f, 34f), "Sürüm " + Oyun.Surum, 24, Arayuz.Kagit, TextAnchor.MiddleRight);
    }
    static UcakVerisi Sonraki() { for (int i = 0; i < 3; i++) if (!global::Kayit.Acik(i)) return global::Kayit.Defter(i); return null; }
    void Baslik(string s) { Arayuz.Yazi(new Rect(90f, 60f, 900f, 90f), s, 70, Arayuz.Kagit, TextAnchor.MiddleLeft); }
    bool Geri(float H) { return Arayuz.Dugme(new Rect(90f, H - 100f, 220f, 58f), "Geri", 28); }
    void Hangar(float W, float H)
    {
        Baslik("Hangar"); Arayuz.Yazi(new Rect(94f, 146f, 700f, 36f), "İtibar " + global::Kayit.Veri.itibar + ". Uçaklar itibarla açılır.", 26, Arayuz.Kagit, TextAnchor.MiddleLeft);
        for (int i = 0; i < 3; i++)
        {
            var v = global::Kayit.Defter(i); bool a = global::Kayit.Acik(i), s = global::Kayit.Veri.seciliUcak == i; Rect r = new Rect(90f, 214f + i * 186f, 620f, 168f); Arayuz.Panel(r); Color c = a ? Arayuz.Kagit : new Color(.93f, .91f, .85f, .55f);
            Arayuz.Yazi(new Rect(r.x + 24f, r.y + 14f, 420f, 44f), v.ad, 36, c, TextAnchor.MiddleLeft, false); Arayuz.Yazi(new Rect(r.x + 24f, r.y + 60f, 560f, 60f), "Hız " + Mathf.RoundToInt(v.enCokHiz * 3.6f) + " km/sa · can " + v.can + (v.mermi > 0 ? " · mermi " + v.mermi + " · bomba " + v.bomba : " · silahsız keşif ve eğitim uçağı"), 23, c, TextAnchor.UpperLeft, false);
            Arayuz.Yazi(new Rect(r.x + 24f, r.yMax - 48f, 380f, 34f), a ? s ? "Seçili" : "Açık" : "Kilitli: " + v.acilisItibari + " itibar gerekir", 23, a ? Arayuz.Iyi : Arayuz.Pirinc, TextAnchor.MiddleLeft, false);
            if (Arayuz.Dugme(new Rect(r.xMax - 216f, r.yMax - 66f, 192f, 50f), a ? "Seç" : "İncele", 25)) { UcakGoster(i); if (a) { global::Kayit.Veri.seciliUcak = i; global::Kayit.Yaz(); } }
        }
        Arayuz.Yazi(new Rect(90f, 782f, 640f, 66f), "Bölüm 2–5 silahlı uçak ister; Hurricane açılmadıysa görev için ödünç verilir.", 23, Arayuz.Kagit, TextAnchor.UpperLeft); if (Geri(H)) Git(Sayfa.Ana);
    }

    // ---- Isı haritası: vurulma, çakılma, bomba ve susturma yerleri
    static Color Ton(float h, bool su) { return su && h < 0f ? Color.Lerp(new Color(.20f, .33f, .38f), new Color(.10f, .19f, .25f), -h / 30f) : h < 60f ? Color.Lerp(new Color(.55f, .55f, .38f), new Color(.66f, .60f, .42f), h / 60f) : Color.Lerp(new Color(.66f, .60f, .42f), new Color(.86f, .84f, .80f), (h - 60f) / 450f); }
    void Harita()
    {
        const int n = 300; const float yari = 2600f; if (harita == null) harita = new Texture2D(n, n, TextureFormat.RGB24, false); var px = new Color[n * n]; var y = new float[n * n]; int b = haritaBolum; System.Threading.Tasks.Parallel.For(0, n, j => { for (int i = 0; i < n; i++) y[j * n + i] = Dunya.Harita(b, (i / (n - 1f) * 2f - 1f) * yari, (j / (n - 1f) * 2f - 1f) * yari); });
        for (int j = 0; j < n; j++) for (int i = 0; i < n; i++) { float h = y[j * n + i], g = i > 0 && j > 0 ? Mathf.Clamp((h - y[j * n + i - 1]) * .03f + (h - y[(j - 1) * n + i]) * -.03f, -.35f, .35f) : 0f; px[j * n + i] = Ton(h, b != 2 && b != 4) * (1f + (h < 0f ? 0f : g)); }
        olaylar = OlayKaydi.Oku(b, out oturum); var isi = new float[n * n]; float enCok = 0f;
        foreach (var o in olaylar) { if (o.olay != "vuruldu" && o.olay != "cakilma") continue; int ci = Mathf.RoundToInt((o.x / yari + 1f) / 2f * (n - 1)), cj = Mathf.RoundToInt((o.z / yari + 1f) / 2f * (n - 1)); for (int dj = -11; dj <= 11; dj++) for (int di = -11; di <= 11; di++) { int i = ci + di, j = cj + dj; if (i < 0 || j < 0 || i >= n || j >= n) continue; isi[j * n + i] += Mathf.Exp(-(di * di + dj * dj) / 22f) * (o.olay == "cakilma" ? 3f : 1f); enCok = Mathf.Max(enCok, isi[j * n + i]); } }
        if (enCok > 0f) for (int k = 0; k < px.Length; k++) { float t = Mathf.Pow(isi[k] / enCok, .6f); if (t > .06f) px[k] = Color.Lerp(px[k], Color.Lerp(new Color(.95f, .70f, .15f), new Color(.80f, .06f, .04f), t), Mathf.Min(.88f, t * 1.3f)); } harita.SetPixels(px); harita.Apply();
    }
    void KayitSayfasi(float W, float H)
    {
        Baslik("Uçuş kaydı"); for (int i = 1; i <= 5; i++) if (Arayuz.Dugme(new Rect(90f + (i - 1) * 126f, 164f, 116f, 50f), (i == haritaBolum ? "● " : "") + "B" + i, 26)) { haritaBolum = i; Harita(); }
        float b = H - 350f; Rect r = new Rect(90f, 232f, b, b); GUI.DrawTexture(r, harita); int vur = 0, cak = 0, bom = 0, sus = 0, kaz = 0, kay = 0; float sure = 0f; int bit = 0;
        foreach (var o in olaylar) { Vector2 p = new Vector2(r.x + (o.x / 2600f + 1f) / 2f * b, r.yMax - (o.z / 2600f + 1f) / 2f * b); bool ic = r.Contains(p); switch (o.olay) { case "vuruldu": vur++; break; case "cakilma": cak++; if (ic) { Arayuz.Cizgi(p - Vector2.one * 9f, p + Vector2.one * 9f, 3f, Color.black); Arayuz.Cizgi(p + new Vector2(-9f, 9f), p + new Vector2(9f, -9f), 3f, Color.black); } break; case "bomba": bom++; if (ic) Arayuz.Dolgu(new Rect(p.x - 2.5f, p.y - 2.5f, 5f, 5f), new Color(.1f, .2f, .5f)); break; case "sustu": sus++; if (ic) Arayuz.Cember(p, 6f, 2f, new Color(.05f, .05f, .05f), 6); break; case "bolum_sonu": bit++; sure += o.t; if (o.ayrinti.StartsWith("kazandi")) kaz++; else kay++; break; } }
        float x = r.xMax + 36f; Arayuz.Panel(new Rect(x, 232f, 440f, 470f)); string s = Oyun.BolumAdlari[haritaBolum] + "\n\nOturum  " + oturum + (Oyun.TestModu ? " (otopilot)" : "") + "\nBiten uçuş  " + bit + "  (kazanılan " + kaz + ", kaybedilen " + kay + ")\nOrtalama süre  " + (bit > 0 ? Mathf.RoundToInt(sure / bit) : 0) + " sn\nVurulma  " + vur + "\nÇakılma  " + cak + "\nBomba  " + bom + "\nSusturulan  " + sus;
        Arayuz.Yazi(new Rect(x + 26f, 254f, 400f, 330f), s, 26, Arayuz.Kagit, TextAnchor.UpperLeft, false); Arayuz.Yazi(new Rect(x + 26f, 590f, 390f, 100f), "Kırmızı: vurulma yoğunluğu   ×: çakılma\nMavi nokta: bomba   Altıgen: susan düşman", 21, Arayuz.Kagit, TextAnchor.UpperLeft, false); if (Geri(H)) Git(Sayfa.Ana);
    }
    void Kunye(float W, float H)
    {
        Baslik("Künye"); Rect r = new Rect(90f, 164f, Mathf.Min(1180f, W - 180f), H - 290f); Arayuz.Panel(r); float en = r.width - 80f, boy = Arayuz.Yukseklik(kunye, 23, en); float cok = Mathf.Max(0f, boy - r.height + 50f); kaydir = Mathf.Clamp(kaydir - Girdi.Eksen("Yunuslama") * 600f * Time.unscaledDeltaTime - (UnityEngine.InputSystem.Mouse.current != null ? UnityEngine.InputSystem.Mouse.current.scroll.ReadValue().y * 40f : 0f), 0f, cok);
        GUI.BeginGroup(new Rect(r.x, r.y + 8f, r.width, r.height - 16f)); Arayuz.Yazi(new Rect(40f, 16f - kaydir, en, boy + 20f), kunye, 23, Arayuz.Kagit, TextAnchor.UpperLeft, false); GUI.EndGroup();
        if (cok > 0f) Arayuz.Yazi(new Rect(330f, H - 100f, 600f, 58f), "Kaydır: fare tekeri ya da W/S", 23, Arayuz.Kagit, TextAnchor.MiddleLeft); if (Geri(H)) Git(Sayfa.Ana);
    }
    void Atolye(float W, float H)
    {
        var dg = DonemGorselleri.Al; if (dg != null) GUI.DrawTexture(new Rect(0f, 0f, W, H), dg.arkaplan, ScaleMode.ScaleAndCrop); Arayuz.Dolgu(new Rect(60f, 40f, 780f, 480f), new Color(.05f, .05f, .05f, .80f));
        Baslik("Atölye"); Arayuz.Yazi(new Rect(94f, 148f, 760f, 70f), "İlk üç haftanın föyleri kendi sahnelerinde durur.", 26, Arayuz.Kagit, TextAnchor.UpperLeft);
        if (Arayuz.Dugme(new Rect(90f, 230f, 700f, 74f), "Hafta 1 · Hangar 01: model, ölçü ve pervane", 28, true, TextAnchor.MiddleLeft)) Oyun.Ac(101); if (Arayuz.Dugme(new Rect(90f, 318f, 700f, 74f), "Hafta 2 · Rota 02: hedefe yönelme, görüş konisi, yatış", 28, true, TextAnchor.MiddleLeft)) Oyun.Ac(102);
        if (Arayuz.Dugme(new Rect(90f, 406f, 700f, 74f), "Hafta 3 · Pilot Koltuğu: girdi, uçuş, can olayı, kamera", 28, true, TextAnchor.MiddleLeft)) Oyun.Ac(103); if (Geri(H)) Git(Sayfa.Ana);
    }
}
