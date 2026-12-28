using System.Collections.Generic;
using UnityEngine;

// Bölüm 2 · Sınır Hattı
public class SeviyeYoneticisi : BombaBolumu
{
    readonly List<MuhimmatMevzii> mevziler = new List<MuhimmatMevzii>(); int kalan = 4;
    protected override void Kur()
    {
        OyuncuKur("Hurricane"); UsKur(new Vector3(0f, 26f, -1500f)); ucak.PisteKoy(Dunya.Yere(0f, -1790f), 0f); KamerayiYapistir();
        var kulak = KulakKur(-60f, 120f); MevziKur(-500f, 190f, kulak); MevziKur(470f, 560f, kulak); HareketliMevziKur(Dunya.AracYolu, kulak);
        foreach (var m in Dunya.Mevziler2)
        {
            var h = MuhimmatMevzii.Kur(Dunya.Yere(m.x, m.y)); mevziler.Add(h);
            h.Can.Oldu += () => { kalan--; Cuzdan.Ekle("Mühimmat mevzii", 100); OlayKaydi.Yaz("hedef", "mevzi"); Yaz(); if (kalan > 0) Duyur("Mevzi devre dışı: " + kalan + " kaldı"); else { Cuzdan.Ekle("Kalan süre", Mathf.RoundToInt(KalanSure / 2f)); KalanSure += 60f; Duyur("Bütün mevziler sustu: üsse dön (+60 saniye)"); } };
            Isaretler.Add(new Isaret { tur = Isaret.Tur.Hedef, yer = () => h.transform.position + Vector3.up * 5f, gecerli = () => !h.Can.Olu, yazi = () => "Mühimmat" });
        }
        SureVar = true; KalanSure = 180f; Yaz();
    }
    void Yaz() { Gorev = kalan == 0 ? "Üsse dön" : Silah != null && Silah.Bombalar == 0 ? "Bomban bitti: ikmal için üssün üstünden alçak geç" : "Mühimmat mevzilerini bombala: " + (4 - kalan) + " / 4"; }
    public override IEnumerable<string> EkBilgi() { yield return "Mevzi  " + (4 - kalan) + " / 4"; yield return "İkmal  " + IkmalSayisi; }
    protected override void Guncelle()
    {
        Yaz();
        if (kalan > 0) { IkmalDene(90f); return; }
        if (UsBolgesinde() && ucak.Yukseklik < 220f) { Cuzdan.Ekle("Üsse dönüş", 30); Kazan(); }
    }
    public override void BotGuncelle()
    {
        if (Silah.Bombalar == 0 || kalan == 0) { Bot.Gec(us + Vector3.up * 70f); return; }
        MuhimmatMevzii en = null; float d = 1e9f; foreach (var m in mevziler) { float u = Vector3.Distance(m.transform.position, ucak.transform.position); if (!m.Can.Olu && u < d) { d = u; en = m; } }
        if (en != null) Bot.Bombala(en.transform.position, Vector3.zero);
    }
}
