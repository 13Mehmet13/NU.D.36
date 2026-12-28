using UnityEngine;

// 4. hafta föyünün dönem arayüzü: Assets/UI içindeki on görsel ekrana bağlanır. Uçuşta H ile açılıp kapanır.
// Kadran ibresi döner, gaz topuzu kayar, pusula şeridi UV ile akar, işaretler tek görselden kesilir.
public static class DonemHUD
{
    public static bool Acik;
    const float YukseklikOlcegi = 400f;
    // Nu.D.36'da kadran 42 m/s'ye kadardır ve kırmızı çizgi kalkış eşiği 26 m/s'ye denk gelir; hızlı uçakta ölçek büyür
    static float HizOlcegi { get { return Oyun.Ucak.EnCokHiz < 45f ? 42f : 96f; } } static float KalkisEsigi { get { return Oyun.Ucak.KalkisHizi; } }
    static readonly Color Murekkep = new Color(.016f, .014f, .012f), Kirmizi = new Color(.42f, .02f, .012f), Soluk = new Color(.96f, .93f, .84f);
    // hedef-isaretleri.png içindeki parçalar (piksel, sol üst köşeden)
    static readonly Rect Ana = Rect.MinMaxRect(36, 36, 344, 344), Yan = Rect.MinMaxRect(446, 66, 654, 274), Ok = Rect.MinMaxRect(750, 88, 934, 272), Foto = Rect.MinMaxRect(58, 438, 304, 624), Not = Rect.MinMaxRect(394, 372, 978, 966);
    static float gosterilenHiz, gosterilenYuk;

    // Atlastan parça kesmek: piksel dikdörtgeni 0..1 arası UV'ye çevrilir; UV'nin sıfırı alttadır
    static void Parca(Rect yer, Texture2D t, Rect p) { GUI.DrawTextureWithTexCoords(yer, t, new Rect(p.x / t.width, 1f - p.yMax / t.height, p.width / t.width, p.height / t.height)); }
    static void Dondur(Rect yer, Texture2D t, float derece, Rect? p = null)
    {
        Matrix4x4 m = GUI.matrix; Vector3 c = yer.center; GUI.matrix = m * Matrix4x4.Translate(c) * Matrix4x4.Rotate(Quaternion.Euler(0f, 0f, derece)) * Matrix4x4.Translate(-c);
        if (p.HasValue) Parca(yer, t, p.Value); else GUI.DrawTexture(yer, t); GUI.matrix = m;
    }

    public static void Ciz(BolumYoneticisi y, Camera kam)
    {
        var g = DonemGorselleri.Al; var u = Oyun.Ucak; if (g == null || kam == null) return; float W = Arayuz.W, H = Arayuz.H, sx = W / 1920f, sy = H / 1080f;
        Isaretler(g, y, kam, W, H);
        GUI.DrawTexture(new Rect(0f, 0f, W, H), g.cerceve);
        gosterilenHiz = Mathf.Lerp(gosterilenHiz, u.Hiz, Time.deltaTime * 6f); gosterilenYuk = Mathf.Lerp(gosterilenYuk, u.Yukseklik, Time.deltaTime * 6f);
        Kadran(new Vector2(214f * sx, 862f * sy), 300f * sy, g.hiz, gosterilenHiz / HizOlcegi, Mathf.RoundToInt(u.Hiz).ToString(), "m/s", .731f);
        Kadran(new Vector2(1714f * sx, 908f * sy), 276f * sy, g.yukseklik, gosterilenYuk / YukseklikOlcegi, Mathf.RoundToInt(u.Yukseklik).ToString(), "m", .731f);
        Gaz(g, new Rect(960f * sx - 45f * sy, 640f * sy, 90f * sy, 360f * sy), u);
        Pusula(g, u.transform.eulerAngles.y, W);
        Notlar(g, y, u, W);
    }

    // Kadran -140° ile +140° arasında çalışır
    static void Kadran(Vector2 m, float cap, Texture2D yuz, float oran, string sayi, string birim, float pencere)
    {
        Rect r = new Rect(m.x - cap / 2f, m.y - cap / 2f, cap, cap); GUI.DrawTexture(r, yuz); Dondur(r, DonemGorselleri.Al.ibre, Mathf.Lerp(-140f, 140f, Mathf.Clamp01(oran)));
        Arayuz.Yazi(new Rect(r.x, r.y + cap * pencere - 17f, cap, 34f), sayi + " " + birim, 24, Soluk, TextAnchor.MiddleCenter, false);
    }

    // Topuz gaz kolunun yuvasında kayar; yandaki şerit hızı gösterir, kırmızı çizgi kalkış eşiğidir
    static void Gaz(DonemGorselleri g, Rect r, UcusKontrol u)
    {
        GUI.DrawTexture(r, g.yuva); float k = r.height / 1024f, ust = r.y + 64f * k, alt = r.y + 959f * k;
        float seviye = Mathf.Lerp(alt, ust, Mathf.Clamp01(u.Hiz / HizOlcegi)); Arayuz.Dolgu(Rect.MinMaxRect(r.x + 146f * k, ust, r.x + 214f * k, seviye), new Color(.007f, .007f, .006f, .85f));
        Arayuz.Dolgu(new Rect(r.x + 140f * k, Mathf.Lerp(alt, ust, KalkisEsigi / HizOlcegi) - 1.5f, 82f * k, 3f), new Color(.60f, .04f, .02f));
        float ty = Mathf.Lerp(alt - 40f * k, ust + 90f * k, u.GazOrani), b = 330f * k; GUI.DrawTexture(new Rect(r.x + 68f * k - b / 2f, ty - b * .42f, b, b), g.topuz);
    }

    // Döşenebilir şerit: görsel yatayda 360 dereceyi kaplar, UV kaydıkça başa sarar (Wrap Mode: Repeat)
    static void Pusula(DonemGorselleri g, float rota, float W)
    {
        const float en = 640f, boy = 44f, gorus = .36f; float x = W / 2f - en / 2f, y = 38f, t = g.pusula.height;
        GUI.DrawTextureWithTexCoords(new Rect(x, y, en, boy), g.pusula, new Rect(rota / 360f - gorus / 2f, 1f - 123f / t, gorus, 68f / t));
        string[] ad = { "K", "KD", "D", "GD", "G", "GB", "B", "KB" };
        for (int i = 0; i < 8; i++) { float f = Mathf.DeltaAngle(rota, i * 45f) / 360f / gorus; if (Mathf.Abs(f) < .47f) Arayuz.Yazi(new Rect(W / 2f + f * en - 24f, y + 1f, 48f, 28f), ad[i], i % 2 == 0 ? 22 : 18, Murekkep, TextAnchor.MiddleCenter, false); }
        Parca(new Rect(W / 2f - 14f, y - 24f, 28f, 24f), g.pusula, Rect.MinMaxRect(744, 8, 792, 50));
        Arayuz.Yazi(new Rect(W / 2f - 50f, y + boy + 2f, 100f, 28f), (Mathf.RoundToInt(rota) % 360).ToString("000") + "°", 22, Arayuz.Kagit);
    }

    static void Notlar(DonemGorselleri g, BolumYoneticisi y, UcusKontrol u, float W)
    {
        Rect r = new Rect(24f, 14f, 400f, 407f); Parca(r, g.isaretler, Not); float x = r.x + 38f, w = r.width - 92f;
        Arayuz.Yazi(new Rect(x, r.y + 66f, w, 108f), y.Gorev, 24, Murekkep, TextAnchor.LowerLeft, false);
        string ek = ""; foreach (var s in y.EkBilgi()) ek += (ek == "" ? "" : "   ") + s; var sl = y.Silah;
        Arayuz.Yazi(new Rect(x, r.y + 182f, w, 78f), sl.MermiKapasite > 0 ? "Bomba " + sl.Bombalar + "   Roket " + sl.Roketler + "\nMermi " + sl.Mermi : ek, 23, Murekkep, TextAnchor.LowerLeft, false);
        Arayuz.Yazi(new Rect(x, r.y + 268f, w, 74f), "Can %" + Mathf.CeilToInt(y.Can.Oran * 100f) + "   Yakıt %" + Mathf.CeilToInt(u.Yakit * 100f) + "\nPuan " + y.Cuzdan.Puan + (y.SureVar ? "   Süre " + Mathf.CeilToInt(y.KalanSure) / 60 + ":" + (Mathf.CeilToInt(y.KalanSure) % 60).ToString("00") : ""), 23, u.Yakit < .2f || y.Can.Oran < .3f ? Kirmizi : Murekkep, TextAnchor.LowerLeft, false);
        float a = Time.time - GorevYoneticisi.SonFoto; if (y.No == 1) { Color e = GUI.color; GUI.color = new Color(1f, 1f, 1f, a < 1.2f ? 1f : .75f); Parca(new Rect(W - 150f, 24f, 112f, 85f), g.isaretler, Foto); GUI.color = e; }
    }

    // Ekrandaki hedefe nişan köşeleri, ekran dışındakine kenarda yön oku
    static void Isaretler(DonemGorselleri g, BolumYoneticisi y, Camera kam, float W, float H)
    {
        foreach (var i in y.Isaretler)
        {
            if (!i.gecerli()) continue; Vector3 yer = i.yer(); float uzak = Vector3.Distance(yer, Oyun.Ucak.transform.position); if (uzak > i.menzil) continue;
            bool ana = i.tur != Isaret.Tur.YanHedef; Vector3 p = kam.WorldToScreenPoint(yer); Vector2 e = Arayuz.Ekrana(p); string s = i.yazi != null ? i.yazi() : "";
            bool icinde = p.z > 0f && e.x > 60f && e.x < W - 60f && e.y > 100f && e.y < H * .70f;
            if (icinde) { float b = Mathf.Lerp(92f, 48f, Mathf.InverseLerp(150f, 1500f, uzak)) * (ana ? 1f : .72f); Parca(new Rect(e.x - b / 2f, e.y - b / 2f, b, b), g.isaretler, ana ? Ana : Yan); Arayuz.Yazi(new Rect(e.x - 140f, e.y + b / 2f + 2f, 280f, 26f), s + "  " + Mathf.RoundToInt(uzak) + " m", 20, Soluk); }
            else if (ana)
            {   // Ok görseli sağ üste (45°) bakar: istenen açıdan 45 çıkarılır
                Vector2 m = new Vector2(W / 2f, H * .42f); Vector3 yerel = kam.transform.InverseTransformPoint(yer); Vector2 d = new Vector2(yerel.x, -yerel.y); if (d.sqrMagnitude < .01f) d = Vector2.right; d.Normalize();
                float k = Mathf.Min((W * .5f - 90f) / Mathf.Max(.01f, Mathf.Abs(d.x)), H * .25f / Mathf.Max(.01f, Mathf.Abs(d.y))); Vector2 q = m + d * k; if (q.x < 440f) q.y = Mathf.Max(q.y, 470f);
                Dondur(new Rect(q.x - 26f, q.y - 26f, 52f, 52f), g.isaretler, Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg + 45f, Ok); Arayuz.Yazi(new Rect(q.x - 60f, q.y + 28f, 120f, 26f), Mathf.RoundToInt(uzak) + " m", 20, Soluk);
            }
        }
    }

    static bool Dugme(Rect r, string s)
    {
        var g = DonemGorselleri.Al; bool bas = Arayuz.Dugme(r, ""); bool sec = Arayuz.SonSecili; int hal = sec ? UnityEngine.InputSystem.Mouse.current != null && UnityEngine.InputSystem.Mouse.current.leftButton.isPressed ? 2 : 1 : 0;
        Parca(r, g.dugmeler, new Rect(104f, 40f + hal * 150f, 562f, 122f)); Arayuz.Yazi(r, s, 27, Murekkep, TextAnchor.MiddleCenter, false); return bas;
    }

    // Bölüm sonu: puan-tablosu görselinin altı satırı doldurulur
    public static void Sonuc(BolumYoneticisi y, float W, float H)
    {
        var g = DonemGorselleri.Al; Arayuz.Dolgu(new Rect(0f, 0f, W, H), new Color(0f, 0f, 0f, .45f)); float b = 940f, k = b / 1280f, x0 = W / 2f - 1024f * k / 2f, y0 = 10f; GUI.DrawTexture(new Rect(x0, y0, 1024f * k, b), g.tablo);
        bool kz = y.Sonuc == BolumYoneticisi.Hal.Kazandi; Arayuz.Yazi(new Rect(x0 + 190f * k, y0 + 178f * k, 540f * k, 62f * k), y.SonucBasligi, 34, kz ? Murekkep : Kirmizi, TextAnchor.MiddleLeft, false);
        Arayuz.Yazi(new Rect(x0 + 190f * k, y0 + 256f * k, 540f * k, 72f * k), y.SonucNedeni != "" ? y.SonucNedeni : "Bölüm " + y.No + " · " + Oyun.BolumAdlari[y.No], 21, Murekkep, TextAnchor.MiddleLeft, false);
        int[] cizgi = { 331, 463, 597, 730, 863, 996, 1128 }; int n = y.Cuzdan.Dokum.Count;
        for (int i = 0; i < 6; i++)
        {
            string ad = "", de = ""; if (i == 5) { ad = "Toplam"; de = y.Cuzdan.Puan.ToString(); } else if (i < n) { ad = y.Cuzdan.Dokum[i].Key; de = "+" + y.Cuzdan.Dokum[i].Value; } else if (i == 4) { ad = "İtibar"; de = Kayit.Veri.itibar.ToString(); }
            if (i == 4 && n > 5) { int top = 0; for (int j = 4; j < n; j++) top += y.Cuzdan.Dokum[j].Value; ad = "Diğerleri"; de = "+" + top; }
            float a = y0 + cizgi[i] * k, h = (cizgi[i + 1] - cizgi[i]) * k; Arayuz.Yazi(new Rect(x0 + 208f * k, a, 415f * k, h), ad, i == 5 ? 32 : 26, Murekkep, TextAnchor.MiddleLeft, false); Arayuz.Yazi(new Rect(x0 + 650f * k, a, 240f * k, h), de, i == 5 ? 36 : 28, Murekkep, TextAnchor.MiddleRight, false);
        }
        float dy = H - 112f, m = W / 2f; if (kz && y.No < 5 && Dugme(new Rect(m - 446f, dy, 288f, 64f), "Sonraki bölüm")) Oyun.Ac(y.No + 1);
        if (Dugme(new Rect(m - 144f, dy, 288f, 64f), "Yeniden başlat")) Oyun.Ac(y.No); if (Dugme(new Rect(m + 158f, dy, 288f, 64f), "Kapak")) Oyun.Ac(0);
    }
}
