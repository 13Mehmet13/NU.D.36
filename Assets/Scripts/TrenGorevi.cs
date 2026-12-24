using System.Collections.Generic;
using UnityEngine;

// Bölüm 4 · Kurşun Dağları
public class TrenGorevi : BolumYoneticisi
{
    class Bolge { public float yol; public bool acildi; public string ad; public System.Action ac; }
    readonly List<Bolge> bolgeler = new List<Bolge>(); readonly List<GameObject> atesKaynaklari = new List<GameObject>(); bool vardi; int bolgeNo;
    protected override void Kur()
    {
        OyuncuKur("Hurricane"); Tren = Tren.Kur(); Vector3 u = Dunya.Yere(Dunya.RayX(-2050f) + 210f, -2050f); UsKur(u);
        Vector3 b = Tren.Bas; ucak.HavayaKoy(b + new Vector3(0f, 190f, -260f), Quaternion.LookRotation(Tren.Konum(300f) - Tren.Konum(60f)));
        KamerayiYapistir(); Istasyon(-2150f); Istasyon(2130f);
        var r = new System.Random();                                             // tankların yeri her başlatmada değişir
        System.Func<float, float, float> R = (a, c) => a + (float)r.NextDouble() * (c - a);
        float m1 = R(.27f, .33f), m2 = R(.52f, .56f), m3 = R(.80f, .86f);
        Ekle("Birinci ateş bölgesi: iki tank, iki uçaksavar", m1, () => { TankCifti(m1, r.Next(2) == 0 ? 1 : -1); Top(m1 - .02f, 1, 120f); Top(m1 + .045f, -1, 105f); });
        Ekle("İkinci ateş bölgesi: düşman uçakları ve bir uçaksavar", m2, () => { Dalga(m2); Top(m2 + .02f, 1, 110f); });
        Ekle("Üçüncü ateş bölgesi: iki tank, bir uçaksavar, ikinci dalga", m3, () => { TankCifti(m3, r.Next(2) == 0 ? 1 : -1); Top(m3 + .03f, -1, 115f); Dalga(m3); });
        SureAdi = "GÜVENLİ BÖLGE"; Isaretler.Add(new Isaret { tur = Isaret.Tur.Dost, yer = () => Tren.Bas + Vector3.up * 9f, gecerli = () => !Tren.Durdu, yazi = () => "TREN" });
        Gorev = "Treni koru: 5 dakika"; Tren.Can.Oldu += () => Kaybet("Tren durdu"); Duyur("Tren kalktı. İlk ateş bölgesine kadar yol sakin.");
    }
    void Ekle(string ad, float oran, System.Action ac) { bolgeler.Add(new Bolge { yol = Tren.Uzunluk * oran - 640f, ad = ad, ac = ac }); }
    Vector3 Yamac(float oran, int yan, float uzak)
    {
        Vector3 p = Tren.Konum(Tren.Uzunluk * oran), i = Tren.Konum(Tren.Uzunluk * oran + 8f) - p; Vector3 s = Vector3.Cross(Vector3.up, i).normalized * yan;
        for (float u = uzak; u > 45f; u -= 8f) { Vector3 q = p + s * u; if (Dunya.Egim(q) < .3f) return Dunya.Yere(q.x, q.z); }
        return Dunya.Yere(p.x + s.x * 45f, p.z + s.z * 45f);
    }
    void TankCifti(float o, int yan)
    {
        Vector3 k = Yamac(o, yan, 105f), ray = Tren.Konum(Tren.Uzunluk * o); float yaw = Quaternion.LookRotation(ray - k).eulerAngles.y;
        foreach (float d in new[] { -9f, 9f })
        {
            Vector3 p = k + Quaternion.Euler(0f, yaw, 0f) * Vector3.right * d; var t = Dusman("Tank", Dunya.Yere(p.x, p.z), yaw).GetComponent<Tank>(); t.Hedef = Tren; var s = t.GetComponent<Saglik>(); atesKaynaklari.Add(t.gameObject);
            Isaretler.Add(new Isaret { tur = Isaret.Tur.Dusman, yer = () => t.transform.position + Vector3.up * 3f, gecerli = () => !s.Olu, yazi = () => "Tank · bomba" });
        }
    }
    void Top(float o, int yan, float uzak) { Vector3 k = Yamac(o, yan, uzak); atesKaynaklari.Add(MevziKur(k.x, k.z).gameObject); }
    void Dalga(float o)
    {
        for (int i = 0; i < 2; i++)
        {
            Vector3 m = Tren.Konum(Tren.Uzunluk * o) + Vector3.up * 40f; Vector3 p = m + new Vector3(i == 0 ? -500f : 500f, 420f, 1100f); var a = AvciKur(p, m, 180f); a.TrenHedefi = i == 0 ? Tren.transform.GetChild(0) : null; atesKaynaklari.Add(a.gameObject);
        }
    }
    void Istasyon(float z) { float x = Dunya.RayX(z); Dunya.Koy("Ev", Dunya.Yere(x - 17f, z, -.2f), 90f); Dunya.Koy("Hangar", Dunya.Yere(x + 26f, z + 24f, -.2f), 90f); Dunya.Koy("Ev", Dunya.Yere(x - 20f, z + 28f, -.2f), 80f); }
    public override IEnumerable<string> EkBilgi() { yield return "Susturulan  " + Susan + " / 12"; }
    protected override void Guncelle()
    {
        KalanSure = Mathf.Max(0f, Tren.KalanSure); SureVar = false; SureGoster = !vardi;
        foreach (var b in bolgeler) if (!b.acildi && Tren.Yol > b.yol) { b.acildi = true; bolgeNo++; b.ac(); Duyur(b.ad); OlayKaydi.Yaz("ates_bolgesi", bolgeNo.ToString()); }
        if (!vardi && Tren.Vardi) { vardi = true; Cuzdan.Ekle("Tren güvende", 200); Cuzdan.Ekle("Trenin canı", Mathf.RoundToInt(Tren.Can.Can)); Gorev = "Üsse dön"; Duyur("Tren güvenli bölgede. Üsse dön."); foreach (var a in FindObjectsByType<DusmanAvci>(FindObjectsSortMode.None)) if (!a.Ayrildi) a.GetComponent<Saglik>().Vur(999f); }
        if (vardi && UsBolgesinde(150f) && ucak.Yukseklik < 260f) { Cuzdan.Ekle("Üsse dönüş", 30); Kazan("Görev tamam", "Trenin canı " + Mathf.RoundToInt(Tren.Can.Can) + " · susturulan " + Susan + " · mermi " + Silah.Mermi + " · bomba " + Silah.Bombalar); }
    }
    public bool SureGoster { get; private set; } = true;
    public override void BotGuncelle()
    {
        if (vardi) { Bot.Gec(us + Vector3.up * 120f); return; }
        GameObject en = null; float d = 3000f;
        foreach (var g in atesKaynaklari)
        {
            if (g == null || g.GetComponent<Saglik>().Olu) continue; bool tank = g.GetComponent<Tank>(); if (tank && Silah.Bombalar == 0) continue; float u = Vector3.Distance(g.transform.position, ucak.transform.position) - (tank ? 900f : 0f); if (g.GetComponent<DusmanAvci>() && (g.transform.position - ucak.transform.position).y > 260f) u += 700f; if (u < d) { d = u; en = g; }
        }
        if (en == null) { Vector3 t = Tren.Konum(Tren.Yol - 260f); float a = Time.time * .22f; Bot.Gec(t + new Vector3(Mathf.Cos(a) * 170f, 230f, Mathf.Sin(a) * 260f)); }
        else if (en.GetComponent<Tank>())
        {   // çift duran tankların ortası: tek bomba ikisini susturur
            Vector3 o = Vector3.zero; int n = 0; foreach (var g in atesKaynaklari) if (g && g.GetComponent<Tank>() && !g.GetComponent<Saglik>().Olu && Vector3.Distance(g.transform.position, en.transform.position) < 60f) { o += g.transform.position; n++; }
            Bot.Bombala(o / n, Vector3.zero);
        }
        else Bot.Vur(en.transform.position + (en.GetComponent<DusmanAvci>() ? en.transform.forward * 0f : Vector3.up * 1.5f), en.GetComponent<DusmanAvci>() ? en.transform.forward * 66f : Vector3.zero);
    }
}
