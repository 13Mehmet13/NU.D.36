using UnityEngine;

// Ekranın alt köşelerindeki iki metal panel: solda hasar ve gaz, sağda cephane.
// Simgeler oyunun kendi modellerinden çizilir (Kaynak/simge.py); mermi sayısı dönen tamburlu bir sayaçtır.
public class SilahPaneli
{
    readonly GUIStyle sac = new GUIStyle(), goz = new GUIStyle();
    readonly Texture2D bomba = T("simge_bomba"), roket = T("simge_roket"), loko = T("simge_lokomotif"), vagon = T("simge_vagon"), tambur = T("tambur"), tamburAz = T("tambur_az"), golge = T("tambur_golge"), delik = T("delik"), topuz = T("topuz");
    Texture2D ucak; string ucakAdi; float sayac = -1f, gorunenCan = 1f, sarsinti; readonly float[] roketAn = new float[16], bombaAn = new float[8]; int sonRoket = -1, sonBomba = -1;
    static readonly Vector2[] delikler = { new Vector2(.30f, .36f), new Vector2(.62f, .44f), new Vector2(.50f, .62f), new Vector2(.18f, .40f), new Vector2(.74f, .37f), new Vector2(.47f, .30f), new Vector2(.38f, .47f), new Vector2(.84f, .42f), new Vector2(.53f, .78f), new Vector2(.24f, .33f), new Vector2(.67f, .34f), new Vector2(.42f, .88f) };
    static Texture2D T(string ad) { return Resources.Load<Texture2D>("HUD/" + ad); }

    public SilahPaneli()
    {
        sac.normal.background = T("panel"); sac.border = new RectOffset(36, 36, 36, 36); goz.normal.background = T("yuva"); goz.border = new RectOffset(14, 14, 14, 14);
    }
    void Sac(Rect r) { sac.Draw(r, GUIContent.none, false, false, false, false); }
    void Goz(Rect r) { goz.Draw(r, GUIContent.none, false, false, false, false); }
    static void Resim(Rect r, Texture t, Color c) { Color e = GUI.color; GUI.color = c; GUI.DrawTexture(r, t, ScaleMode.ScaleToFit); GUI.color = e; }
    static void Etiket(Rect r, string s, Color c, TextAnchor y = TextAnchor.MiddleCenter) { Arayuz.Yazi(r, s, 17, c, y, false); }
    static readonly Color Yazi = new Color(.80f, .77f, .68f), Bos = new Color(.16f, .16f, .17f, .85f);
    // Sağlam kemik rengi, orta kehribar, ağır kırmızı: renk yanında delik ve sayı da değişir
    static Color HasarRengi(float o) { Color iyi = new Color(1f, .98f, .90f), orta = new Color(1f, .66f, .22f), kotu = new Color(1f, .22f, .14f); return o > .5f ? Color.Lerp(orta, iyi, (o - .5f) * 2f) : Color.Lerp(kotu, orta, o * 2f); }

    public float Sol(BolumYoneticisi y, float x, float alt)
    {
        var u = Oyun.Ucak; float can = y.Can.Oran, dt = Time.deltaTime; if (can < gorunenCan - .001f) sarsinti = Mathf.Min(1f, sarsinti + (gorunenCan - can) * 6f); gorunenCan = can; sarsinti = Mathf.MoveTowards(sarsinti, 0f, dt * 2.5f);
        string m = u.Veri.model; if (ucakAdi != m) { ucakAdi = m; ucak = T("ucak_" + m) ?? T("ucak_Hurricane"); }
        float en = 292f, boy = 206f; Rect r = new Rect(x + Mathf.Sin(Time.time * 71f) * sarsinti * 5f, alt - boy + Mathf.Cos(Time.time * 83f) * sarsinti * 4f, en, boy); Sac(r);
        // Gaz kolu: yarık ve kırmızı topuz
        Rect g = new Rect(r.x + 32f, r.y + 34f, 16f, 122f); Goz(g); for (int i = 0; i <= 4; i++) Arayuz.Dolgu(new Rect(g.xMax + 5f, g.y + 8f + i * 26.5f, i % 2 == 0 ? 9f : 5f, 2f), Yazi * .8f);
        float gy = g.yMax - 8f - 106f * u.GazOrani; Arayuz.Dolgu(new Rect(g.x + 5f, gy, 6f, g.yMax - 6f - gy), new Color(.42f, .42f, .40f)); Resim(new Rect(g.center.x - 17f, gy - 17f, 34f, 34f), topuz, Color.white); Etiket(new Rect(r.x + 14f, r.yMax - 46f, 54f, 24f), "GAZ", Yazi);
        // Hasar: uçağın kendi planı
        Rect h = new Rect(r.x + 76f, r.y + 18f, 196f, 170f); Goz(h); Rect a = new Rect(h.x + 10f, h.y + 6f, 176f, 132f); Color c = HasarRengi(can); if (can < .25f && Time.time % .6f < .25f) c = Color.Lerp(c, Color.black, .45f); Resim(a, ucak, c);
        int n = Mathf.Min(delikler.Length, Mathf.CeilToInt((1f - can) * delikler.Length)); for (int i = 0; i < n; i++) { float b = 15f + i % 3 * 4f; Vector2 q = new Vector2(a.x + a.width * delikler[i].x, a.y + a.height * delikler[i].y); Resim(new Rect(q.x - b / 2f, q.y - b / 2f, b, b), delik, Color.white); }
        Etiket(new Rect(h.x + 14f, h.yMax - 32f, 90f, 26f), "GÖVDE", Yazi, TextAnchor.MiddleLeft); Arayuz.Yazi(new Rect(h.xMax - 104f, h.yMax - 35f, 92f, 30f), "%" + Mathf.CeilToInt(can * 100f), 25, c, TextAnchor.MiddleRight, false);
        if (y.Tren != null)
        {   // Tren: lokomotif ve üç vagon; can azaldıkça sondan başlayarak kararır
            float t = y.Tren.Can.Oran; Rect k = new Rect(x, alt - boy - 92f, en, 86f); Sac(k); Rect z = new Rect(k.x + 14f, k.y + 12f, en - 28f, 62f); Goz(z); Color d = t > .3f ? Arayuz.Dost : Time.time % .6f < .3f ? Arayuz.Tehlike : new Color(.6f, .15f, .1f);
            for (int i = 0; i < 4; i++) { float w = i == 0 ? 74f : 42f; Resim(new Rect(z.x + 8f + (i == 0 ? 0f : 74f + (i - 1) * 40f), z.y + 14f, w, 34f), i == 0 ? loko : vagon, Color.Lerp(Bos, d, i == 0 ? Mathf.Clamp01(t * 4f) : Mathf.Clamp01(t * 4f - i))); }
            Arayuz.Yazi(new Rect(z.xMax - 74f, z.y + 4f, 66f, 30f), "%" + Mathf.CeilToInt(t * 100f), 23, d, TextAnchor.MiddleRight, false); Etiket(new Rect(z.xMax - 74f, z.y + 32f, 66f, 22f), "TREN", Yazi, TextAnchor.MiddleRight);
        }
        return en;
    }

    public Rect Sag(BolumYoneticisi y, float sag, float alt)
    {
        var s = y.Silah; if (s.MermiKapasite == 0 && s.BombaKapasite == 0 && s.RoketKapasite == 0) return new Rect(sag, alt, 0f, 0f);
        if (sonRoket != s.Roketler) { if (sonRoket > s.Roketler) for (int i = s.Roketler; i < sonRoket; i++) roketAn[i] = Time.time; sonRoket = s.Roketler; }
        if (sonBomba != s.Bombalar) { if (sonBomba > s.Bombalar) for (int i = s.Bombalar; i < sonBomba; i++) bombaAn[i] = Time.time; sonBomba = s.Bombalar; }
        float bb = s.BombaKapasite * 38f + 16f, rb = s.RoketKapasite > 0 ? s.RoketKapasite * 22f + 16f : 0f, en = Mathf.Max(292f, bb + rb + 44f), boy = 206f; Rect r = new Rect(sag - en, alt - boy, en, boy); Sac(r);
        float x = r.x + 18f, bos = en - 36f - bb - rb - (rb > 0f ? 8f : 0f); if (rb > 0f) rb += bos; else bb += bos;
        Rect b = new Rect(x, r.y + 18f, bb, 104f); Goz(b); for (int i = 0; i < s.BombaKapasite; i++) Muhimmat(new Rect(b.center.x + (i - s.BombaKapasite / 2f) * 38f, b.y + 5f, 38f, 76f), bomba, i < s.Bombalar, Time.time - bombaAn[i]);
        Etiket(new Rect(b.x, b.yMax - 24f, b.width, 22f), "BOMBA", s.Bombalar == 0 ? Arayuz.Tehlike : Yazi);
        if (rb > 0f) { Rect k = new Rect(b.xMax + 8f, b.y, rb, 104f); Goz(k); for (int i = 0; i < s.RoketKapasite; i++) Muhimmat(new Rect(k.center.x + (i - s.RoketKapasite / 2f) * 22f, k.y + 5f, 22f, 76f), roket, i < s.Roketler, Time.time - roketAn[i]); Etiket(new Rect(k.x, k.yMax - 24f, k.width, 22f), "ROKET", s.Roketler == 0 ? Arayuz.Tehlike : Yazi); }
        // Mermi sayacı: dört tambur, birler hanesi kayarak döner
        if (sayac < 0f || s.Mermi > sayac) sayac = s.Mermi; else sayac = Mathf.MoveTowards(sayac, s.Mermi, Mathf.Max(30f, (sayac - s.Mermi) * 14f) * Time.deltaTime); bool az = s.Mermi < s.MermiKapasite * .15f;
        Rect m = new Rect(r.x + 18f, r.y + 130f, en - 36f, 58f); Goz(m); float tx = m.xMax - 4 * 37f - 8f; float deger = sayac;
        for (int i = 3; i >= 0; i--)
        {   // bir hane ancak sağındaki 9'dan 0'a dönerken kayar
            float bol = Mathf.Pow(10f, i), v = deger / bol, tam = Mathf.Floor(v), kes = i == 0 ? v - tam : Mathf.Clamp01((v - tam) * bol - (bol - 1f)); Rect q = new Rect(tx + (3 - i) * 37f, m.y + 7f, 34f, 44f); float uv = 1f / 11f, hane = tam % 10f + kes;
            GUI.DrawTextureWithTexCoords(q, az ? tamburAz : tambur, new Rect(0f, hane * uv + uv * .06f, 1f, uv * .88f)); GUI.DrawTexture(q, golge, ScaleMode.StretchToFill);
        }
        Etiket(new Rect(m.x + 14f, m.y, tx - m.x - 16f, 58f), "MERMİ", az ? Arayuz.Tehlike : Yazi, TextAnchor.MiddleLeft);
        return r;
    }
    // Atılan mühimmat yuvasından yukarı kayıp gider, yerinde karanlık izi kalır
    static void Muhimmat(Rect r, Texture t, bool dolu, float gecen)
    {
        Resim(r, t, dolu ? Color.white : Bos); if (dolu || gecen > .45f) return; float k = gecen / .45f; Resim(new Rect(r.x, r.y - k * k * 110f, r.width, r.height), t, new Color(1f, .9f, .7f, 1f - k));
    }
}
