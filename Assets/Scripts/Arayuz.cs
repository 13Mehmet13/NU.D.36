using UnityEngine;
using UnityEngine.InputSystem;

// Ortak arayüz çizimi: renkler, yazı, düğme ve kaydırıcı. 1920x1080'lik sanal tuvalde çizer.
// Düğmeler fareyle ya da yukarı/aşağı + onay tuşlarıyla seçilir.
public static class Arayuz
{
    public static readonly Color Kagit = new Color(.93f, .91f, .85f), Pirinc = new Color(.80f, .65f, .40f), Koyu = new Color(.045f, .05f, .055f, .78f),
        Dost = new Color(.95f, .62f, .33f), Dusman = new Color(.80f, .83f, .87f), Tehlike = new Color(.95f, .30f, .22f), Iyi = new Color(.55f, .82f, .45f);
    static GUIStyle stil; static Font yazi; static float olcek = 1f; static int secili, sayac, tus, sonKare = -1; static bool fareOynadi;
    public static float W { get; private set; } public static float H { get; private set; }
    static Matrix4x4 eski;

    public static void Basla()
    {
        if (yazi == null) yazi = Resources.Load<Font>("Yazi/EBGaramond");
        if (stil == null) stil = new GUIStyle { font = yazi, wordWrap = true, richText = false };
        olcek = Mathf.Min(Screen.height / 1080f, Screen.width / 1600f); W = Screen.width / olcek; H = Screen.height / olcek;
        eski = GUI.matrix; GUI.matrix = Matrix4x4.Scale(new Vector3(olcek, olcek, 1f));
        if (sonKare != Time.frameCount)
        {
            if (tus > 0 && sayac > 0) secili = Mathf.Clamp(secili, 0, tus - 1);
            sonKare = Time.frameCount; tus = sayac; sayac = 0; fareOynadi = Mouse.current != null && Mouse.current.delta.ReadValue().sqrMagnitude > .5f;
            if (tus > 0) { if (Girdi.Basildi("Asagi")) secili = (secili + 1) % tus; if (Girdi.Basildi("Yukari")) secili = (secili + tus - 1) % tus; }
        }
    }
    public static void Bitir() { GUI.matrix = eski; GUI.color = Color.white; }
    public static Vector2 Ekrana(Vector3 s) { return new Vector2(s.x / olcek, (Screen.height - s.y) / olcek); }
    static Vector2 Fare { get { return Mouse.current == null ? -Vector2.one : Ekrana(Mouse.current.position.ReadValue()); } }

    public static void Dolgu(Rect r, Color c) { Color e = GUI.color; GUI.color = c; GUI.DrawTexture(r, Texture2D.whiteTexture); GUI.color = e; }
    public static void Cizgi(Vector2 a, Vector2 b, float k, Color c)
    {
        Matrix4x4 m = GUI.matrix; Vector2 d = b - a;
        GUI.matrix = m * Matrix4x4.TRS(a, Quaternion.Euler(0f, 0f, Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg), Vector3.one); Dolgu(new Rect(0f, -k / 2f, d.magnitude, k), c); GUI.matrix = m;
    }
    public static void Cember(Vector2 m, float r, float k, Color c, int n = 40) { for (int i = 0; i < n; i++) { float a = i * Mathf.PI * 2f / n, b = (i + 1) * Mathf.PI * 2f / n; Cizgi(m + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r, m + new Vector2(Mathf.Cos(b), Mathf.Sin(b)) * r, k, c); } }
    static readonly Vector2[] Cevre = { new Vector2(-1.5f, 0f), new Vector2(1.5f, 0f), new Vector2(0f, -1.5f), new Vector2(0f, 2f), new Vector2(1.5f, 2.5f) };
    static Texture2D rampa;
    /// <summary>Soldan sağa sönen koyu perde: menü yazıları her manzarada okunur.</summary>
    public static void Perde(Rect r, float koyuluk)
    {
        if (rampa == null) { rampa = new Texture2D(64, 1, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp }; for (int i = 0; i < 64; i++) rampa.SetPixel(i, 0, new Color(1f, 1f, 1f, Mathf.SmoothStep(1f, 0f, i / 63f))); rampa.Apply(); }
        GUI.color = new Color(.035f, .045f, .055f, koyuluk); GUI.DrawTexture(r, rampa); GUI.color = Color.white;
    }
    public static void Yazi(Rect r, string s, int boy, Color c, TextAnchor yer = TextAnchor.MiddleCenter, bool golge = true)
    {
        stil.fontSize = boy; stil.alignment = yer;
        if (golge)
        {   // parlak gökte de okunsun: ince koyu çerçeve + gölge
            stil.normal.textColor = new Color(.03f, .04f, .05f, .62f * c.a); foreach (var k in Cevre) GUI.Label(new Rect(r.x + k.x, r.y + k.y, r.width, r.height), s, stil);
        }
        stil.normal.textColor = c; GUI.Label(r, s, stil);
    }
    public static float Yukseklik(string s, int boy, float en) { stil.fontSize = boy; return stil.CalcHeight(new GUIContent(s), en); }
    public static void Panel(Rect r) { Dolgu(r, Koyu); Dolgu(new Rect(r.x, r.y, r.width, 2f), Pirinc); }

    public static bool Dugme(Rect r, string s, int boy = 28, bool acik = true, TextAnchor yer = TextAnchor.MiddleCenter)
    {
        int no = sayac++; bool ustunde = r.Contains(Fare); if (ustunde && fareOynadi) secili = no; bool sec = secili == no;
        Dolgu(r, sec ? new Color(.80f, .65f, .40f, acik ? .92f : .35f) : new Color(.06f, .065f, .07f, .80f));
        if (!sec) Dolgu(new Rect(r.x, r.yMax - 1.5f, r.width, 1.5f), new Color(.80f, .65f, .40f, .55f));
        Color c = sec ? new Color(.07f, .06f, .05f) : Kagit; if (!acik) c.a = .45f;
        Yazi(yer == TextAnchor.MiddleCenter ? r : new Rect(r.x + 22f, r.y, r.width - 30f, r.height), s, boy, c, yer, !sec);
        bool bas = !Girdi.Bekliyor && ustunde && Mouse.current.leftButton.wasPressedThisFrame || sec && Girdi.Basildi("Onayla");
        if (bas) Ses.Cal("tik", .6f); return bas && acik;
    }
    public static void Sec(int i) { secili = i; }
    public static bool SonSecili { get { return secili == sayac - 1; } }       // en son çizilen düğme seçili mi

    public static float Kaydirici(Rect r, string ad, float v)
    {
        int no = sayac++; bool ustunde = r.Contains(Fare); if (ustunde && fareOynadi) secili = no; bool sec = secili == no;
        Yazi(new Rect(r.x, r.y, r.width * .44f, r.height), ad, 27, sec ? Pirinc : Kagit, TextAnchor.MiddleLeft);
        Rect c = new Rect(r.x + r.width * .46f, r.center.y - 4f, r.width * .40f, 8f); Dolgu(c, new Color(1f, 1f, 1f, .22f)); Dolgu(new Rect(c.x, c.y, c.width * v, c.height), Pirinc); Dolgu(new Rect(c.x + c.width * v - 7f, c.center.y - 14f, 14f, 28f), sec ? Pirinc : Kagit);
        Yazi(new Rect(c.xMax + 14f, r.y, 90f, r.height), "%" + Mathf.RoundToInt(v * 100f), 26, Kagit, TextAnchor.MiddleLeft);
        if (ustunde && Mouse.current.leftButton.isPressed) v = Mathf.Clamp01((Fare.x - c.x) / c.width);
        if (sec) v = Mathf.Clamp01(v + Girdi.Eksen("Yatis") * Time.unscaledDeltaTime * .6f);
        return v;
    }

    // Ayarlar: duraklatmada ve kapakta aynı ekran. Geri'ye basılınca true döner.
    public static bool Ayarlar(Rect r)
    {
        if (kontroller) { if (Kontroller(r)) { kontroller = false; Sec(0); } return false; }
        var k = Kayit.Veri; Panel(r); float x = r.x + 50f, w = r.width - 100f, y = r.y + 26f;
        Yazi(new Rect(x, y, w, 60f), "Ayarlar", 46, Kagit, TextAnchor.MiddleLeft); y += 78f;
        k.muzik = Kaydirici(new Rect(x, y, w, 50f), "Müzik", k.muzik); y += 60f;
        k.efekt = Kaydirici(new Rect(x, y, w, 50f), "Efekt sesi", k.efekt); y += 60f;
        k.sarsinti = Kaydirici(new Rect(x, y, w, 50f), "Ekran sarsıntısı", k.sarsinti); y += 50f;
        Yazi(new Rect(x, y, w, 34f), "%0 sarsıntıyı tümüyle kapatır. A ve D tuşları da değeri değiştirir.", 21, new Color(.93f, .91f, .85f, .75f), TextAnchor.MiddleLeft); y += 46f;
        if (Dugme(new Rect(x, y, w, 54f), "Kontroller: tuşları gör ve değiştir", 26)) { kontroller = true; Sec(0); } y += 64f;
        if (Dugme(new Rect(x, y, w, 54f), "Görüntü kalitesi: " + Goruntu.Adlar[Mathf.Clamp(k.kalite, 0, 2)], 26)) k.kalite = (k.kalite + 1) % 3; y += 64f;
        if (Dugme(new Rect(x, y, w, 54f), "Uçuş kaydı: " + (k.kayitIzni ? "açık" : "kapalı"), 26)) { k.kayitIzni = !k.kayitIzni; k.kayitSoruldu = true; } y += 60f;
        Yazi(new Rect(x, y, w, 60f), "Kayıt yalnız bu bilgisayarda durur; ad ya da cihaz bilgisi yazılmaz.", 21, new Color(.93f, .91f, .85f, .75f), TextAnchor.UpperLeft);
        if (Dugme(new Rect(x, r.yMax - 84f, 220f, 54f), "Geri", 28)) { Kayit.Yaz(); return true; }
        return false;
    }
    static bool kontroller; public static bool KontrollerAcik { get { return kontroller; } set { kontroller = value; Sec(0); } }
    static readonly string[,] eylemler = { { "Burnu indir", "Yunuslama", "positive" }, { "Burnu kaldır", "Yunuslama", "negative" }, { "Sola yat", "Yatis", "negative" }, { "Sağa yat", "Yatis", "positive" }, { "Dümen sola", "Sapma", "negative" }, { "Dümen sağa", "Sapma", "positive" }, { "Gaz aç", "Gaz", "positive" }, { "Gaz kıs", "Gaz", "negative" },
        { "Makineli", "Ates", "" }, { "Roket", "Roket", "" }, { "Bomba", "Bomba", "" }, { "Bomba tapası", "Tapa", "" }, { "Kokpit / dış", "Kamera", "" }, { "Yakınlaş", "Yakinlas", "" }, { "Dönem arayüzü", "Arayuz", "" }, { "Ölçüm paneli", "Olcum", "" } };
    // Tuşlar: satıra bas, yeni tuşa bas. Başka eylemin tuşu seçilirse ikisi yer değiştirir.
    static bool Kontroller(Rect r)
    {
        Panel(r); float x = r.x + 40f, w = (r.width - 100f) / 2f, y = r.y + 26f; Yazi(new Rect(x, y, 600f, 60f), "Kontroller", 46, Kagit, TextAnchor.MiddleLeft); y += 66f;
        bool bek = Girdi.BeklenenAd != null; Yazi(new Rect(x, y, r.width - 80f, 34f), bek ? Girdi.BeklenenAd + " için yeni tuşa bas (Esc: vazgeç)" : "Değiştirmek istediğin satırı seç.", 24, bek ? Pirinc : new Color(.93f, .91f, .85f, .85f), TextAnchor.MiddleLeft); y += 46f;
        for (int i = 0; i < 16; i++)
        {
            Rect s = new Rect(x + i % 2 * (w + 20f), y + i / 2 * 51f, w, 45f); if (Dugme(s, "", 23)) Girdi.Degistir(eylemler[i, 1], eylemler[i, 2], eylemler[i, 0]); bool sec = secili == sayac - 1; Color c = sec ? new Color(.07f, .06f, .05f) : Kagit;
            Yazi(new Rect(s.x + 16f, s.y, s.width - 32f, s.height), eylemler[i, 0], 23, c, TextAnchor.MiddleLeft, false); Yazi(new Rect(s.x + 16f, s.y, s.width - 32f, s.height), bek && Girdi.BeklenenAd == eylemler[i, 0] ? "..." : Girdi.Tus(eylemler[i, 1], eylemler[i, 2]), 24, sec ? c : Pirinc, TextAnchor.MiddleRight, false);
        }
        Yazi(new Rect(x, y + 408f, r.width - 80f, 56f), "Oyun kolu: sol çubuk uçuş, tetikler gaz, omuz tuşları dümen, sağ çubuk bakış, A makineli, X roket, B bomba, Y kamera.", 20, new Color(.93f, .91f, .85f, .75f), TextAnchor.UpperLeft, false);
        if (Dugme(new Rect(x, r.yMax - 72f, 200f, 50f), "Geri", 27)) return true; if (Dugme(new Rect(x + 216f, r.yMax - 72f, 300f, 50f), "Varsayılan tuşlar", 25)) Girdi.Varsayilan(); return false;
    }
}
