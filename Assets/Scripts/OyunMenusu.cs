using UnityEngine;

// Bölüm içi ekranlar: brifing, duraklatma, ayarlar ve bölüm sonu.
public class OyunMenusu : MonoBehaviour
{
    public static bool Brifing { get; private set; }
    static readonly string[] gorev = { "",
        "Üç ana hedefi üstünden geçerek fotoğrafla. İki yan hedef ek puan verir. Sonra üsse dön.\n\nKazanma: üç ana hedef alınır ve üsse dönülür.\nKaybetme: süre dolar ya da uçak çakılır.",
        "Dört mühimmat mevziini dalıp bombala. Bomban bitince üssün üstünden alçak geç: iki bomba ve 90 saniye alırsın.\n\nKazanma: dört mevzi susar ve üsse dönülür.\nKaybetme: süre dolar ya da uçak vurulur.",
        "Karanlıkta köprüye ulaş ve iki kez bombala. Işıldak seni yakalarsa toplar ateş açar; bulutun içinde görünmezsin.\n\nKazanma: köprü yıkılır ve pistine inersin.\nKaybetme: şafak söker ya da uçak vurulur.",
        "İkmal treni beş dakikada güvenli bölgeye varacak. Yolda üç ateş bölgesi var. Tankı yalnız bomba susturur; uçaksavar ve avcıya makineli yeter.\n\nKazanma: tren varır ve üsse dönersin.\nKaybetme: tren durur ya da uçak vurulur.",
        "Geçidi izleyip Kartal Koyu'na ulaş. Çıkarma gemileri kıyıya yanaşıp üçer tank indirir; onları karaya varmadan durdur.\n\nKazanma: on iki gemi gelir ve kıyı düşmez.\nKaybetme: karaya on iki tank çıkar." };
    enum Ekran { Yok, Duraklat, Ayarlar } Ekran ekran; BolumYoneticisi y; float zaman; int kareler;

    public void Kur(BolumYoneticisi b) { y = b; Brifing = true; Dur(true); zaman = -1f; Arayuz.Sec(0); }
    public void TestDuraklat(bool d) { ekran = d ? Ekran.Duraklat : Ekran.Yok; Arayuz.Sec(0); Dur(d); }   // yalnız test pilotu
    static void Dur(bool d) { Oyun.Durdu = d; Time.timeScale = d ? 0f : Otopilot.Hizlandirma; AudioListener.pause = d; }
    void OnDestroy() { AudioListener.pause = false; Brifing = false; }

    void Update()
    {
        if (y == null) return;
        if (Brifing && zaman < 0f && ++kareler > 3) zaman = Time.unscaledTime;   // yükleme duraklaması sayılmasın
        if (Oyun.TestModu && Brifing && zaman >= 0f && Time.unscaledTime - zaman > 6f) { Brifing = false; Dur(false); }
        if (Brifing || y.Bitti || Oyun.TestModu || !Girdi.Basildi("Duraklat")) return;
        if (ekran == Ekran.Yok) { ekran = Ekran.Duraklat; Arayuz.Sec(0); Dur(true); } else if (ekran == Ekran.Ayarlar) { if (Arayuz.KontrollerAcik) { Arayuz.KontrollerAcik = false; return; } Kayit.Yaz(); ekran = Ekran.Duraklat; } else Oyun.Ac(0);     // ikinci Esc: kapak
    }

    void OnGUI()
    {
        if (Event.current.type != EventType.Repaint || y == null) return; GUI.depth = 0; Arayuz.Basla(); float W = Arayuz.W, H = Arayuz.H;
        if (Brifing) BrifingCiz(W, H);
        else if (y.Bitti) { if (Time.time - y.SonucZamani > (Oyun.Ucak != null && Oyun.Ucak.Carpti ? 3.4f : 1.8f)) SonucCiz(W, H); }
        else if (ekran == Ekran.Duraklat)
        {
            Arayuz.Dolgu(new Rect(0, 0, W, H), new Color(0f, 0f, 0f, .45f)); Rect r = new Rect(W / 2f - 260f, H / 2f - 240f, 520f, 480f); Arayuz.Panel(r); Arayuz.Yazi(new Rect(r.x + 50f, r.y + 28f, 420f, 60f), "Duraklatıldı", 46, Arayuz.Kagit, TextAnchor.MiddleLeft);
            float k = r.y + 116f; if (D(r, ref k, "Devam et")) { ekran = Ekran.Yok; Dur(false); } if (D(r, ref k, "Yeniden başlat")) Oyun.Ac(y.No); if (D(r, ref k, "Ayarlar")) { ekran = Ekran.Ayarlar; Arayuz.Sec(0); } if (D(r, ref k, "Kapağa dön")) Oyun.Ac(0);
        }
        else if (ekran == Ekran.Ayarlar) { Arayuz.Dolgu(new Rect(0, 0, W, H), new Color(0f, 0f, 0f, .45f)); if (Arayuz.Ayarlar(new Rect(W / 2f - 380f, H / 2f - 350f, 760f, 706f))) { ekran = Ekran.Duraklat; Arayuz.Sec(0); } }
        Arayuz.Bitir();
    }
    static bool D(Rect r, ref float k, string s) { bool b = Arayuz.Dugme(new Rect(r.x + 50f, k, r.width - 100f, 60f), s, 30, true, TextAnchor.MiddleLeft); k += 76f; return b; }

    void BrifingCiz(float W, float H)
    {
        Arayuz.Dolgu(new Rect(0, 0, W, H), new Color(0f, 0f, 0f, .30f)); Rect r = new Rect(90f, H / 2f - 360f, 760f, 720f); Arayuz.Panel(r); float x = r.x + 52f, w = r.width - 104f;
        Arayuz.Yazi(new Rect(x, r.y + 34f, w, 34f), "Bölüm " + y.No, 28, Arayuz.Pirinc, TextAnchor.MiddleLeft, false); Arayuz.Yazi(new Rect(x, r.y + 66f, w, 76f), Oyun.BolumAdlari[y.No], 62, Arayuz.Kagit, TextAnchor.MiddleLeft);
        Arayuz.Yazi(new Rect(x, r.y + 160f, w, 300f), gorev[y.No], 27, Arayuz.Kagit, TextAnchor.UpperLeft, false);
        Arayuz.Yazi(new Rect(x, r.y + 470f, w, 130f), Girdi.Tus("Yunuslama", "positive") + "/" + Girdi.Tus("Yunuslama", "negative") + " burun   " + Girdi.Cift("Yatis") + " yatış   " + Girdi.Cift("Sapma") + " dümen   " + Girdi.Tus("Gaz", "positive") + "/" + Girdi.Tus("Gaz", "negative") + " gaz\n" + (y.No > 1 ? Girdi.Tus("Ates") + " makineli   " + Girdi.Tus("Roket") + " roket   " + Girdi.Tus("Bomba") + " bomba   " + Girdi.Tus("Tapa") + " tapa\n" : "") + Girdi.Tus("Kamera") + " kokpit/dış   fare: bak   " + Girdi.Tus("Yakinlas") + " yaklaş   " + Girdi.Tus("Arayuz") + " dönem arayüzü   Esc\nUçak: " + Oyun.Ucak.Veri.ad, 24, new Color(.93f, .91f, .85f, .8f), TextAnchor.UpperLeft, false);
        if (Arayuz.Dugme(new Rect(x, r.yMax - 98f, 300f, 62f), "Uçuşa başla", 31)) { Brifing = false; Dur(false); } if (Arayuz.Dugme(new Rect(x + 324f, r.yMax - 98f, 220f, 62f), "Kapak", 28)) Oyun.Ac(0);
    }

    void SonucCiz(float W, float H)
    {
        if (DonemHUD.Acik) { DonemHUD.Sonuc(y, W, H); return; }
        bool k = y.Sonuc == BolumYoneticisi.Hal.Kazandi; Arayuz.Dolgu(new Rect(0, 0, W, H), new Color(0f, 0f, 0f, .42f)); Rect r = new Rect(W / 2f - 400f, H / 2f - 390f, 800f, 780f); Arayuz.Panel(r); float x = r.x + 56f, w = r.width - 112f, yy = r.y + 32f;
        Arayuz.Yazi(new Rect(x, yy, w, 34f), "Bölüm " + y.No + " · " + Oyun.BolumAdlari[y.No], 26, Arayuz.Pirinc, TextAnchor.MiddleLeft, false); yy += 34f; Arayuz.Yazi(new Rect(x, yy, w, 78f), y.SonucBasligi, 60, k ? Arayuz.Kagit : Arayuz.Tehlike, TextAnchor.MiddleLeft); yy += 82f;
        if (y.SonucNedeni != "") { float b = Arayuz.Yukseklik(y.SonucNedeni, 26, w); Arayuz.Yazi(new Rect(x, yy, w, b + 6f), y.SonucNedeni, 26, Arayuz.Kagit, TextAnchor.UpperLeft, false); yy += b + 12f; } yy += 10f;
        foreach (var d in y.Cuzdan.Dokum) { Arayuz.Yazi(new Rect(x, yy, w, 36f), d.Key, 27, Arayuz.Kagit, TextAnchor.MiddleLeft, false); Arayuz.Yazi(new Rect(x, yy, w, 36f), "+" + d.Value, 27, Arayuz.Kagit, TextAnchor.MiddleRight, false); yy += 40f; Arayuz.Dolgu(new Rect(x, yy - 2f, w, 1f), new Color(1f, 1f, 1f, .14f)); }
        yy += 6f; Arayuz.Yazi(new Rect(x, yy, w, 46f), "Toplam", 34, Arayuz.Pirinc, TextAnchor.MiddleLeft, false); Arayuz.Yazi(new Rect(x, yy, w, 46f), y.Cuzdan.Puan.ToString(), 38, Arayuz.Pirinc, TextAnchor.MiddleRight, false); yy += 54f;
        Arayuz.Yazi(new Rect(x, yy, w, 34f), k ? "İtibar: " + Kayit.Veri.itibar + (y.AcilanUcak != "" ? "   ·   Yeni uçak açıldı: " + y.AcilanUcak : "") : "İtibar kazanılan görevle artar: " + Kayit.Veri.itibar, 25, y.AcilanUcak != "" ? Arayuz.Iyi : Arayuz.Kagit, TextAnchor.MiddleLeft, false);
        float dy = r.yMax - 98f; if (k && y.No < 5) { if (Arayuz.Dugme(new Rect(x, dy, 236f, 60f), "Sonraki bölüm", 27)) Oyun.Ac(y.No + 1); if (Arayuz.Dugme(new Rect(x + 252f, dy, 236f, 60f), "Yeniden başlat", 27)) Oyun.Ac(y.No); if (Arayuz.Dugme(new Rect(x + 504f, dy, 184f, 60f), "Kapak", 27)) Oyun.Ac(0); }
        else { if (Arayuz.Dugme(new Rect(x, dy, 300f, 60f), "Yeniden başlat", 28)) Oyun.Ac(y.No); if (Arayuz.Dugme(new Rect(x + 320f, dy, 240f, 60f), "Kapak", 28)) Oyun.Ac(0); }
    }
}
