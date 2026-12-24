using System.Collections.Generic;
using UnityEngine;

// Bölüm 1 · Çakıl Burnu
public class GorevYoneticisi : BolumYoneticisi
{
    readonly List<KesifHedefi> hedefler = new List<KesifHedefi>(); int kalan, yanKalan; public static float SonFoto = -9f;
    protected override void Kur()
    {
        OyuncuKur("NuD36"); UsKur(new Vector3(0f, 12f, -60f)); ucak.PisteKoy(Dunya.Yere(0f, -330f), 0f); KamerayiYapistir();
        Dunya.Koy("Fener", Dunya.Yere(520f, 820f, -.3f), 0f);
        for (int i = 0; i < 4; i++) Dunya.Koy(i < 2 ? "Hangar" : "Ev", Dunya.Yere(-622f + (i % 2) * 38f, 540f + (i / 2) * 26f, -.2f), i * 90f);
        Dunya.Koy("Dinleyici", Dunya.Yere(-150f, 1150f, -.1f), 0f); Dunya.Koy("Ev", Dunya.Yere(-138f, 1164f, -.2f), 30f);
        Hedef(520f, 820f, false, "Deniz feneri"); Hedef(-150f, 1150f, false, "Ada istasyonu"); Hedef(-600f, 550f, false, "Kıyı deposu");
        Hedef(290f, 420f, true, "Koy ağzı"); Hedef(-300f, 240f, true, "Patika");
        SureVar = true; KalanSure = 150f; Yaz(); KesifHedefi.Fotograflandi += Alindi;
    }
    void Hedef(float x, float z, bool yan, string ad)
    {
        var h = KesifHedefi.Kur(Dunya.Yere(x, z), yan); hedefler.Add(h); if (yan) yanKalan++; else kalan++;
        float ust = yan ? 12f : 36f; Isaretler.Add(new Isaret { tur = yan ? Isaret.Tur.YanHedef : Isaret.Tur.Hedef, yer = () => h.transform.position + Vector3.up * ust, gecerli = () => !h.Alindi, yazi = () => ad });
    }
    void OnDisable() { KesifHedefi.Fotograflandi -= Alindi; }
    void Alindi(KesifHedefi h)
    {
        if (h.YanHedef) yanKalan--; else kalan--; SonFoto = Time.time; Cuzdan.Ekle(h.YanHedef ? "Yan hedef" : "Ana hedef", h.Puan); OlayKaydi.Yaz("hedef", h.YanHedef ? "yan" : "ana"); Yaz();
        if (kalan == 0 && !h.YanHedef) Duyur("Bütün ana hedefler alındı: üsse dön");
    }
    void Yaz() { Gorev = ucak.Durum == UcusKontrol.Faz.Yerde && kalan == 3 ? "Kalkış yap ve hedefleri fotoğrafla" : kalan > 0 ? "Ana hedefleri fotoğrafla: " + (3 - kalan) + " / 3" : "Üsse dön"; }
    public override IEnumerable<string> EkBilgi() { yield return "Ana hedef  " + (3 - kalan) + " / 3"; yield return "Yan hedef  " + (2 - yanKalan) + " / 2"; }
    protected override void Guncelle() { Yaz(); if (kalan <= 0 && UsBolgesinde(110f) && ucak.Yukseklik < 220f) { Cuzdan.Ekle("Üsse dönüş", 30); Kazan(); } }
    public override void BotGuncelle()
    {
        KesifHedefi en = null; foreach (int i in new[] { 3, 0, 1, 2, 4 }) if (!hedefler[i].Alindi) { en = hedefler[i]; break; }
        Bot.Gec(en != null ? en.transform.position + Vector3.up * 75f : us + Vector3.up * 70f);
    }
}
