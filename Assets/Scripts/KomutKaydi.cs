using System.Collections.Generic;
using UnityEngine;

// 3. hafta bonusu: her karenin girdisini listeye yazar, sonra aynı başlangıçtan listeyi oynatıp uçağı kendi kendine uçurur.
[RequireComponent(typeof(UcusKontrol))]
[DefaultExecutionOrder(-50)]
public class KomutKaydi : MonoBehaviour
{
    struct Komut { public float yunuslama, yatis, sapma, gaz, dt; }
    public enum Hal { Bos, Kayit, Oynat } public Hal Durum { get; private set; }
    public int Kare { get { return liste.Count; } } public float Sure { get; private set; } public float SonSapma { get; private set; } = -1f;
    readonly List<Komut> liste = new List<Komut>(7200); UcusKontrol u; PilotGirdisi pilot; UcusKontrol.Hal bas; Vector3 son; int sira; bool basla;
    const int EnCok = 7200;                                                                // 60 karede iki dakika

    void Awake() { u = GetComponent<UcusKontrol>(); pilot = GetComponent<PilotGirdisi>(); }
    public void KayitTusu() { if (Durum == Hal.Oynat) return; if (Durum == Hal.Kayit) { Durum = Hal.Bos; return; } liste.Clear(); Sure = 0f; SonSapma = -1f; basla = true; Durum = Hal.Kayit; }
    public void OynatTusu() { if (Durum == Hal.Oynat) { Bitir(); return; } if (Durum == Hal.Kayit) KayitTusu(); if (liste.Count == 0) return; sira = 0; Durum = Hal.Oynat; if (pilot) pilot.Kapali = true; }
    void Bitir() { Durum = Hal.Bos; u.AdimSuresi = -1f; if (pilot) pilot.Kapali = false; }

    void Update()
    {
        if (Durum != Hal.Oynat || Oyun.Durdu) return;
        if (sira >= liste.Count) { SonSapma = Vector3.Distance(transform.position, son); Debug.Log("[KOMUT] kare " + liste.Count + " sapma " + SonSapma.ToString("0.0000") + " m"); Bitir(); return; }
        if (sira == 0) u.HalVer(bas);                                                      // ilk komutla aynı karede: arada fazladan adım kalmaz
        var k = liste[sira++]; u.AdimSuresi = k.dt; u.GirdiVer(k.yunuslama, k.yatis, k.sapma, k.gaz);
    }
    void LateUpdate()
    {
        if (Durum != Hal.Kayit || Oyun.Durdu) return; if (basla) { basla = false; bas = u.HalAl(); son = transform.position; return; }      // başlangıç hâli karenin sonunda alınır, ilk komut sonraki karenindir
        son = transform.position; Vector3 g = u.SonGirdi; liste.Add(new Komut { yunuslama = g.x, yatis = g.y, sapma = g.z, gaz = u.SonGazGirdisi, dt = Time.deltaTime }); Sure += Time.deltaTime;
        if (liste.Count >= EnCok || u.Carpti) KayitTusu();
    }
}
