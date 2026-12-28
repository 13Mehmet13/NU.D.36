using System.Collections.Generic;
using UnityEngine;

// Bölüm 5 · Kartal Geçidi
public class Bolum5 : BolumYoneticisi
{
    public const int ToplamGemi = 12, TankSiniri = 12;
    public int Tohum { get; private set; } public int KaradakiTank { get; private set; } public int Durdurulan { get; private set; } int gelen, giden, nokta, can = 3; bool koyda; System.Random r; readonly List<float> yerler = new List<float>(); readonly List<float> gecikmeler = new List<float>();
    readonly CikarmaGemisi[] rihtim = new CikarmaGemisi[4]; readonly float[] bosalma = new float[4]; YolIzgarasi izgara; static readonly Vector3 Toplanma = new Vector3(-430f, 0f, 90f); readonly List<Tank> tanklar = new List<Tank>(); Vector3 iskele; float ikmalBekle; readonly List<DusmanAvci> koruma = new List<DusmanAvci>();
    static readonly string[] NoktaAdi = { "Geçidin ağzı", "Göl", "Koyun girişi" }; static readonly float[] NoktaZ = { -2900f, -1560f, -330f };
    public override bool YenidenDogabilir { get { return can > 1; } }
    protected override void Kur()
    {
        string a = Oyun.Arguman("-tohum"); int t; Tohum = a != null && int.TryParse(a, out t) ? t : Random.Range(1000, 10000); r = new System.Random(Tohum);
        // Aynı tohum aynı düzeni kurar: geliş aralıkları ve yanaşma yerleri
        for (int i = 0; i < ToplamGemi; i++) { yerler.Add((float)r.NextDouble() * 70f - 35f); gecikmeler.Add(5f + (float)r.NextDouble() * 10f); }
        OyuncuKur("Hurricane"); us = Vector3.zero; Basla(0);
        izgara = new YolIzgarasi(-900f, -100f, 900f, 760f);
        for (int i = 0; i < 9; i++) { float x = -560f + (float)r.NextDouble() * 1100f, z = 230f + (float)r.NextDouble() * 210f; if (i % 3 == 0) Dunya.Koy("Enkaz", Dunya.Yere(x, z, -.4f), i * 40f); else Kaya(x, z, i); izgara.EngelKoy(new Vector3(x, 0f, z), 17f); }
        for (int i = 0; i < 14; i++) { var v = GameObject.CreatePrimitive(PrimitiveType.Cylinder); v.transform.position = Dunya.Yere(-430f + (i % 5) * 2.6f + i, 120f + i / 5 * 3f, .7f); v.transform.localScale = new Vector3(1.1f, .8f, 1.1f); if (i % 4 == 0) v.transform.rotation = Quaternion.Euler(90f, i * 30f, 0f); v.layer = Katman.Yapi; v.GetComponent<Renderer>().sharedMaterial = Resources.Load<Material>("Malzeme/pas"); }
        MevziKur(Dunya.GecitX(-820f) * .8f + 45f, -820f); MevziKur(-40f, -640f);
        iskele = Dunya.Yere(0f, -1450f); iskele.y = 0f; Iskele();
        for (int i = 0; i < 3; i++) { Vector3 m = new Vector3((i - 1) * 260f, 0f, 760f); koruma.Add(AvciKur(m + new Vector3(0f, 240f + i * 30f, 300f), m, 180f)); }
        Gorev = "Geçidi izle: Kartal Koyu'na ulaş"; Duyur("Kartal Kayası geçidin ağzını gösteriyor");
        Isaretler.Add(new Isaret { tur = Isaret.Tur.Dost, yer = () => iskele + Vector3.up * 12f, gecerli = () => true, yazi = () => "İKMAL", menzil = 4000f });
        Isaretler.Add(new Isaret { tur = Isaret.Tur.Hedef, yer = () => new Vector3(0f, 70f, 250f), gecerli = () => !koyda, yazi = () => "Kartal Koyu" });
    }
    void Kaya(float x, float z, int i) { var k = Instantiate(Resources.Load<GameObject>("Kaya/kaya" + (1 + i % 3) + "/kaya" + (1 + i % 3) + "_orta"), Dunya.Yere(x, z, -1f), Quaternion.Euler(0f, i * 53f, 0f)); float b = k.GetComponentInChildren<Renderer>().bounds.size.magnitude; k.transform.localScale *= 17f / b; foreach (var f in k.GetComponentsInChildren<MeshFilter>()) { f.GetComponent<MeshRenderer>().sharedMaterial = Resources.Load<Material>("Malzeme/kaya" + (1 + i % 3)); f.gameObject.layer = Katman.Yapi; f.gameObject.AddComponent<MeshCollider>(); } }
    void Iskele()
    {
        Material ah = Resources.Load<Material>("Malzeme/ahsap"); for (int i = 0; i < 12; i++) { var k = GameObject.CreatePrimitive(PrimitiveType.Cube); k.layer = Katman.Yapi; k.transform.position = iskele + new Vector3(0f, 1.3f, i * 5f - 28f); k.transform.localScale = new Vector3(9f, .5f, 4.7f); k.GetComponent<Renderer>().sharedMaterial = ah; }
        Dunya.Koy("Ev", iskele + new Vector3(0f, 1.4f, 30f), 0f, Katman.Yapi, true, .8f);
    }
    void Basla(int n)
    {
        float z = NoktaZ[n], x = n == 2 ? 0f : Dunya.GecitX(z); Vector3 p = new Vector3(x, Dunya.ZeminYuksekligi(new Vector3(x, 0f, z)) + 115f, z); float s = z + 160f; Vector3 y = new Vector3(n == 2 ? 0f : Dunya.GecitX(s), p.y, s) - p; ucak.HavayaKoy(p, Quaternion.LookRotation(y)); KamerayiYapistir();
    }
    protected override void Dogur() { if (Bitti) return; can--; Canlandir(); Silah.Ikmal(); Basla(nokta); Duyur("Kayıt noktası: " + NoktaAdi[nokta] + " · kalan hak " + can); OlayKaydi.Yaz("yeniden_dogus", NoktaAdi[nokta]); }

    public void TankCikti(CikarmaGemisi g)
    {
        KaradakiTank++; OlayKaydi.Yaz("tank_cikti", KaradakiTank.ToString()); Vector3 p = g.transform.position + g.transform.forward * 13f; p.y = Mathf.Max(.4f, Dunya.AraziYuksekligi(p.x, p.z));
        var t = Dusman("Tank", p, 180f).GetComponent<Tank>(); t.Izgara = izgara; t.Toplanma = Toplanma + new Vector3((KaradakiTank % 4) * 18f, 0f, (KaradakiTank / 4) * 18f); tanklar.Add(t); var s = t.GetComponent<Saglik>();
        Isaretler.Add(new Isaret { tur = Isaret.Tur.Dusman, yer = () => t.transform.position + Vector3.up * 3f, gecerli = () => !s.Olu, yazi = () => "Tank", menzil = 900f });
        if (KaradakiTank >= TankSiniri) Kaybet("Karaya " + TankSiniri + " tank çıktı", "Kıyı düştü"); else Duyur("Karaya tank çıktı: " + KaradakiTank + " / " + TankSiniri);
    }
    public void GemiBitti(CikarmaGemisi g, bool battı)
    {
        giden++; if (battı) { Durdurulan++; Cuzdan.Ekle("Durdurulan gemi", 60); Duyur("Gemi durduruldu: " + Durdurulan); } for (int i = 0; i < 4; i++) if (rihtim[i] == g) { rihtim[i] = null; bosalma[i] = Time.time; }
        if (giden >= ToplamGemi && KaradakiTank < TankSiniri) { Cuzdan.Ekle("Kıyı savunuldu", 200); Kazan("Görev tamam", "Kıyı düşmedi: karadaki tank " + KaradakiTank + ", durdurulan gemi " + Durdurulan); }
    }
    void GemiCagir(int i)
    {
        float x = (i - 1.5f) * 230f + yerler[gelen], kz = 600f; while (kz < 1200f && Dunya.AraziYuksekligi(x, kz) > -1.6f) kz += 4f;        // su derinliği: rampanın kuma değdiği yer
        var g = Dusman("Gemi", new Vector3(x, 0f, kz + 620f + (gelen < 4 ? gelen * 70f : 0f)), 180f).GetComponent<CikarmaGemisi>(); g.Sira = ++gelen; g.KiyiZ = kz + 6f; g.BeklemeSuresi = gecikmeler[gelen - 1] + (gelen <= 4 ? (gelen - 1) * 16f : 0f); g.Bolum = this; rihtim[i] = g;
        var s = g.GetComponent<Saglik>(); Isaretler.Add(new Isaret { tur = Isaret.Tur.Hedef, yer = () => g.transform.position + Vector3.up * 8f, gecerli = () => g != null && !s.Olu, yazi = () => "Gemi " + g.Sira + " · " + CikarmaGemisi.Adlar[(int)g.Durum], menzil = 2600f });
    }
    public override IEnumerable<string> EkBilgi()
    {
        yield return "Karaya çıkan tank  " + KaradakiTank + " / " + TankSiniri; yield return "Gemi  " + gelen + " / " + ToplamGemi + "   durdurulan " + Durdurulan; yield return "Hak  " + can + "   kayıt: " + NoktaAdi[nokta]; yield return "Tohum  " + Tohum;
    }
    protected override void Guncelle()
    {
        if (ucak.Carpti) return; Vector3 p = ucak.transform.position; for (int i = nokta + 1; i < 3; i++) if (p.z > NoktaZ[i]) { nokta = i; Duyur("Kayıt noktası: " + NoktaAdi[i]); OlayKaydi.Yaz("kayit_noktasi", NoktaAdi[i]); }
        if (!koyda && p.z > -250f) { koyda = true; Duyur("Kartal Koyu: gemileri çıkarma yapamadan durdur"); for (int i = 0; i < 4; i++) GemiCagir(i); }
        if (koyda) { Gorev = Silah.Bombalar == 0 ? "Gemileri makineliyle vur ya da göldeki iskelenin üstünden ikmal al" : "Çıkarma gemilerini durdur"; for (int i = 0; i < 4; i++) if (rihtim[i] == null && gelen < ToplamGemi && Time.time - bosalma[i] > 50f) GemiCagir(i); }
        ikmalBekle -= Time.deltaTime; Vector3 f = p - iskele; if (ikmalBekle < 0f && Mathf.Abs(f.x) < 170f && Mathf.Abs(f.z) < 190f && ucak.Yukseklik < 170f && (Silah.Bombalar < Silah.BombaKapasite || Silah.Mermi < Silah.MermiKapasite - 200 || ucak.Yakit < .7f)) { ikmalBekle = 6f; Silah.Ikmal(); ucak.YakitDoldur(); Ses.Cal("tik", 1f); foreach (var g in rihtim) if (g != null) g.Oyala(45f); Duyur(koyda ? "İkmal tamam: kıyı topçusu çıkarmayı 45 saniye durdurdu" : "İkmal: mermi, bomba ve yakıt dolu"); OlayKaydi.Yaz("ikmal"); }
    }
    CikarmaGemisi hedefGemi; bool botIkmal; float botBos; int botCephane;
    public override void BotGuncelle()
    {
        Vector3 p = ucak.transform.position;
        if (!koyda) { float z = p.z + 170f; Bot.Gec(new Vector3(z < -600f ? Dunya.GecitX(z) * (z < -900f ? 1f : (z + 600f) / -300f) : 0f, Dunya.ZeminYuksekligi(new Vector3(Dunya.GecitX(z), 0f, z)) + 110f, z)); return; }
        CikarmaGemisi en = hedefGemi != null && hedefGemi.Durum != CikarmaGemisi.Hal.Batti && hedefGemi.Durum != CikarmaGemisi.Hal.Cekil ? hedefGemi : null; float d = 1e9f; if (en == null) foreach (var g in rihtim) if (g != null) { float u = Vector3.Distance(g.transform.position, p) + (g.Durum == CikarmaGemisi.Hal.Indir ? -700f : g.Durum == CikarmaGemisi.Hal.Cekil ? 900f : g.Durum == CikarmaGemisi.Hal.Yanas ? -300f : 0f); if (u < d) { d = u; en = g; } }
        hedefGemi = en; if (en == null) { Bot.Gec(new Vector3(0f, 200f, 700f)); return; }
        int cephane = Silah.Mermi + Silah.Roketler * 1000; if (Silah.Bombalar > 0) { botIkmal = false; botBos = 0f; } else { botBos = cephane != botCephane ? 0f : botBos + Time.deltaTime; if (botBos > 40f || Silah.Mermi < 60 && Silah.Roketler == 0) botIkmal = true; } botCephane = cephane;      // bomba bitince roket ve makineli; 40 saniye atış fırsatı çıkmazsa iskeleye
        if (botIkmal) Bot.Gec(iskele + Vector3.up * 90f); else if (Silah.Bombalar > 0) Bot.Bombala(en.transform.position + Vector3.up, en.Durum == CikarmaGemisi.Hal.Yanas ? en.transform.forward * 11f : Vector3.zero); else if (Silah.Mermi > 0) Bot.Vur(en.transform.position + Vector3.up * 1.4f + (en.Durum == CikarmaGemisi.Hal.Yanas ? en.transform.forward * 8f : Vector3.zero), Vector3.zero); else Bot.Gec(iskele + Vector3.up * 90f);
    }
}
