using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

// Hafta 3 föyünün sahnesi: girdi eşleme (PlayerInput), uçuş, sağlık olayı, takip kamerası.
// Bonuslar: komut kaydı (R / Y) ve kendi kameramızın Cinemachine ile karşılaştırılması (H).
public class PilotKoltugu : MonoBehaviour
{
    UcusKontrol ucus; Saglik can; CanYazisi yazi; KomutKaydi komut; PilotGirdisi pilot; PervaneDondur pervane; TakipKamerasi takip; CinemachineBrain beyin; CinemachineCamera sanal; UcakVerisi veri; Transform model; Ses.Dongu motor, motorAlcak; float devir, carpisma = -1f; bool hazir;
    static readonly Vector3 Baslangic = new Vector3(0f, 0f, -330f);

    void Start()
    {
        Oyun.Yonetici = null; Oyun.Durdu = false; Dunya.Kur(0); Ses.Muzik("muzik_kapak"); Efekt.Kur(); Patlama.HavuzKur(); veri = Kayit.Defter(0); TakipKamerasi.KokpitSec(false);
        var g = new GameObject("Ucak") { layer = Katman.Ucak }; var rb = g.AddComponent<Rigidbody>(); rb.isKinematic = true; rb.useGravity = false; g.AddComponent<SphereCollider>().radius = 2.4f;
        can = g.AddComponent<Saglik>(); can.Ayarla(veri.can); yazi = g.AddComponent<CanYazisi>(); ucus = g.AddComponent<UcusKontrol>(); Oyun.Ucak = ucus; ucus.DurgunHava = true;
        model = Dunya.Koy(veri.model, Vector3.zero, 0f, Katman.Ucak, false).transform; model.SetParent(g.transform, false); model.localPosition = new Vector3(0f, -veri.merkezYuksekligi, -veri.merkezOne); ucus.Kur(veri, model);
        var pv = model.Find("Pervane"); pervane = PervaneDondur.Bagla(model, pv.localPosition.y, pv.localPosition.z + .02f, veri.pervaneCapi); var kok = Kokpit.Tak(model, veri); if (kok) kok.Bagla(ucus);
        if (Oyun.TestModu) { sanalKol = InputSystem.AddDevice<Gamepad>("SanalKol"); sanalTus = InputSystem.AddDevice<Keyboard>("SanalKlavye"); }
        pilot = PilotGirdisi.Ekle(g); komut = g.AddComponent<KomutKaydi>(); ucus.PisteKoy(Dunya.Yere(Baslangic.x, Baslangic.z), 0f);
        var sm = new GameObject("MotorSesi"); sm.transform.SetParent(g.transform, false); motorAlcak = Ses.DonguBaslat(sm, veri.motorSesi + "_alcak", 0f, 0f); motor = Ses.DonguBaslat(sm, veri.motorSesi, 0f, 0f);
        var c = new GameObject("Main Camera") { tag = "MainCamera" }; var k = c.AddComponent<Camera>(); c.AddComponent<AudioListener>(); k.farClipPlane = 14000f; k.nearClipPlane = .4f; k.allowHDR = true; UnityEngine.Rendering.Universal.CameraExtensions.GetUniversalAdditionalCameraData(k).renderPostProcessing = true;
        takip = c.AddComponent<TakipKamerasi>(); takip.Kur(ucus, model); takip.ModelDegisti(model, kok);
        // Cinemachine: hazır takip kamerası aynı uçağı aynı uzaklıktan izler
        beyin = c.AddComponent<CinemachineBrain>(); beyin.enabled = false; var s = new GameObject("CinemachineCamera"); sanal = s.AddComponent<CinemachineCamera>(); sanal.Follow = sanal.LookAt = g.transform; var ls = sanal.Lens; ls.FieldOfView = 58f; ls.NearClipPlane = .4f; ls.FarClipPlane = 14000f; sanal.Lens = ls;
        var f = s.AddComponent<CinemachineFollow>(); f.FollowOffset = new Vector3(0f, 3f, -13.5f); var ts = f.TrackerSettings; ts.BindingMode = Unity.Cinemachine.TargetTracking.BindingMode.LockToTargetWithWorldUp; ts.PositionDamping = new Vector3(.4f, .4f, .15f); f.TrackerSettings = ts;
        var r = s.AddComponent<CinemachineRotationComposer>(); r.TargetOffset = new Vector3(0f, 1.6f, 0f); r.Damping = new Vector2(.4f, .4f); sanal.gameObject.SetActive(false); hazir = true;
        can.Oldu += () => ucus.Cakil("Can bitti");
    }

    void KameraDegistir() { bool c = !beyin.enabled; sanal.gameObject.SetActive(c); beyin.enabled = c; takip.enabled = !c; if (!c) takip.Yapistir(); else TakipKamerasi.KokpitSec(false); }
    void Vur() { can.Vur(10f); TakipKamerasi.Sars(.5f); Ses.Cal("isabet", .9f, null, .8f); }

    void Update()
    {
        if (!hazir) return; if (Girdi.Basildi("Duraklat")) { Oyun.Ac(0); return; }
        if (Girdi.Basildi("Tapa")) Vur(); if (Girdi.Basildi("Arayuz")) KameraDegistir(); if (Girdi.Basildi("KomutKayit")) komut.KayitTusu(); if (Girdi.Basildi("KomutOynat")) komut.OynatTusu(); if (Girdi.Basildi("Kamera") && takip.enabled) TakipKamerasi.KokpitSec(!TakipKamerasi.Kokpit);
        if (ucus.Yakit < .5f) ucus.YakitDoldur(); float h = ucus.Carpti ? 0f : .22f + .78f * ucus.GazOrani; devir = Mathf.MoveTowards(devir, h, Time.deltaTime * .7f); pervane.Hedef = ucus.Carpti ? 0f : 1f; float si = TakipKamerasi.Icerde ? .74f : .60f, ust = Mathf.InverseLerp(.25f, .75f, devir); motorAlcak.kaynak.pitch = Mathf.Lerp(.72f, 1.35f, Mathf.InverseLerp(.05f, .6f, devir)); motor.kaynak.pitch = Mathf.Lerp(.74f, 1.10f, Mathf.InverseLerp(.25f, 1f, devir)); motorAlcak.siddet = ucus.Carpti ? 0f : si * Mathf.Cos(ust * Mathf.PI * .5f) * .72f; motor.siddet = ucus.Carpti ? 0f : si * Mathf.Sin(ust * Mathf.PI * .5f) * Mathf.Lerp(.6f, 1f, devir);
        if (ucus.Carpti && !ucus.Dusuyor) { if (carpisma < 0f) carpisma = Time.time; else if (Time.time - carpisma > 4f) Oyun.Ac(103); }
        if (Oyun.TestModu) Test();
    }

    // Derleme testi: aynı girdileri PlayerInput olmadan verir, kaydeder, oynatır ve sapmayı ölçer
    Gamepad sanalKol; Keyboard sanalTus; float zaman; string kolSonuc = "", tusSonuc = "", kayma = ""; GameObject duvar;
    int adim, asama; void Cek(string ad) { string d = Oyun.Arguman("-ekran"); System.IO.Directory.CreateDirectory(d); ScreenCapture.CaptureScreenshot(System.IO.Path.Combine(d, "hafta3_" + ad + ".png")); }
    void Test()
    {
        float t = Time.timeSinceLevelLoad; if (asama < 80 && komut.Durum != KomutKaydi.Hal.Oynat) { pilot.Kapali = true; float p = ucus.Durum == UcusKontrol.Faz.Yerde ? ucus.Hiz > ucus.KalkisHizi * 1.08f ? -.6f : 0f : Mathf.Clamp((ucus.DalisDerece + 7f) * -.06f, -.5f, .5f), y = ucus.Durum == UcusKontrol.Faz.Havada && t > 24f ? Mathf.Clamp((ucus.YatisDerece + 25f) * .03f, -.6f, .6f) : 0f; ucus.GirdiVer(p, y, 0f, 1f); }
        switch (asama)
        {
            case 0: if (t > 6f) { Cek("pist"); asama++; } break;
            case 1: if (t > 22f) { komut.KayitTusu(); asama++; } break;
            case 2: if (t > 27f) { Cek("ucus"); Vur(); asama++; } break;
            case 3: if (t > 32f) { komut.KayitTusu(); asama++; } break;
            case 4: if (t > 33f) { komut.OynatTusu(); takip.Yapistir(); asama++; } break;
            case 5: if (t > 38f) { Cek("oynat"); asama++; } break;
            case 6: if (komut.Durum == KomutKaydi.Hal.Bos) { KameraDegistir(); asama++; zaman = t; } break;
            case 7: if (t - zaman > 3f) { Cek("cinemachine"); asama = 70; } break;
            case 70: KameraDegistir(); TakipKamerasi.KokpitSec(true); asama = 8; zaman = t; break;
            case 8: if (t - zaman > 1.5f) { Cek("kokpit"); asama = 80; zaman = t; } break;
            // Oyun kolu: gerçek kol yerine sanal aygıt. Aynı eylemler, uçuş kodunda tek satır değişmeden çalışmalı
            case 80: pilot.Kapali = false; InputSystem.QueueStateEvent(sanalKol, new GamepadState { leftStick = new Vector2(.5f, -.6f), rightTrigger = 1f }); asama = 81; zaman = t; break;
            case 81: if (t - zaman > .3f) { kolSonuc = "yatis " + Girdi.Eksen("Yatis").ToString("0.00") + " yunuslama " + Girdi.Eksen("Yunuslama").ToString("0.00") + " gaz " + Girdi.Eksen("Gaz").ToString("0.00") + " mesaj " + pilot.MesajSayisi; InputSystem.QueueStateEvent(sanalKol, new GamepadState { leftStick = new Vector2(.14f, 0f) }); asama = 82; zaman = t; } break;
            case 82: if (t - zaman > .3f) { kolSonuc += " oluBolge " + Girdi.Eksen("Yatis").ToString("0.00"); InputSystem.QueueStateEvent(sanalKol, new GamepadState()); Girdi.Degistir("Roket", "", "Roket"); asama = 83; zaman = t; } break;
            case 83: if (t - zaman > .3f) { InputSystem.QueueStateEvent(sanalTus, new KeyboardState(Key.G)); asama = 84; zaman = t; } break;
            case 84: if (t - zaman > .5f) { InputSystem.QueueStateEvent(sanalTus, new KeyboardState()); tusSonuc = "Roket=" + Girdi.Tus("Roket") + " kayitli=" + Kayit.Veri.tuslar.Contains("/g"); Girdi.Varsayilan(); tusSonuc += " varsayilan=" + Girdi.Tus("Roket"); asama = 9; zaman = t; } break;
            // Duvardan kayma: 15 derecelik sıyırma kaymalı, 60 derecelik çarpma çakılmalı
            case 9: TakipKamerasi.KokpitSec(false); duvar = GameObject.CreatePrimitive(PrimitiveType.Cube); duvar.layer = Katman.Yapi; duvar.transform.position = new Vector3(20f, 160f, 0f); duvar.transform.localScale = new Vector3(4f, 120f, 600f); ucus.HavayaKoy(new Vector3(6f, 160f, -120f), Quaternion.Euler(0f, 15f, 0f)); takip.Yapistir(); pilot.Kapali = true; asama = 90; zaman = t; break;
            case 90: if (t - zaman > 1.6f) { Cek("kayma"); kayma = "sivirma carpti=" + ucus.Carpti + " can=" + can.Can.ToString("0") + " x=" + ucus.transform.position.x.ToString("0.0"); can.Doldur(); ucus.HavayaKoy(new Vector3(-30f, 160f, -120f), Quaternion.Euler(0f, 60f, 0f)); takip.Yapistir(); asama = 91; zaman = t; } break;
            case 91: if (t - zaman > 2.5f) { kayma += " | dik carpti=" + ucus.Carpti; asama = 92; zaman = t; } break;
            case 92: if (t - zaman > .5f) { Debug.Log("TEST kayma: " + kayma); Debug.Log("TEST kol: " + kolSonuc + " | tus: " + tusSonuc); Debug.Log("TEST hafta=3 kare=" + komut.Kare + " sapma=" + komut.SonSapma.ToString("0.0000", System.Globalization.CultureInfo.InvariantCulture) + " can=" + can.Can + " dinleyici=" + yazi.SonYazi + " carpti=" + ucus.Carpti); Application.Quit(); asama++; } break;
        }
    }

    void OnGUI()
    {
        if (!hazir || Event.current.type != EventType.Repaint) return; Arayuz.Basla(); Rect r = new Rect(40f, 40f, 600f, 470f); Arayuz.Panel(r); Arayuz.Yazi(new Rect(66f, 52f, 540f, 60f), "Pilot Koltuğu", 44, Arayuz.Kagit, TextAnchor.MiddleLeft);
        string k = komut.Durum == KomutKaydi.Hal.Kayit ? "kaydediyor, " + komut.Sure.ToString("0.0") + " s" : komut.Durum == KomutKaydi.Hal.Oynat ? "kayıt oynuyor" : komut.Kare == 0 ? "boş" : komut.Kare + " kare" + (komut.SonSapma >= 0f ? ", sapma " + komut.SonSapma.ToString("0.00") + " m" : "");
        string s = "Hız " + Mathf.RoundToInt(ucus.Hiz * 3.6f) + " km/sa   yükseklik " + Mathf.RoundToInt(ucus.Yukseklik) + " m   gaz %" + Mathf.RoundToInt(ucus.GazOrani * 100f) + "\nPlayerInput mesajı: " + pilot.MesajSayisi + "\nCan " + Mathf.CeilToInt(can.Can) + " / " + Mathf.RoundToInt(can.EnCok) + "   dinleyici: " + yazi.SonYazi + "\nKamera: " + (beyin.enabled ? "Cinemachine" : TakipKamerasi.Kokpit ? "kokpit" : "kendi takip kameramız") + "\nKomut kaydı: " + k
            + "\n\n" + Girdi.Tus("Yunuslama", "positive") + "/" + Girdi.Tus("Yunuslama", "negative") + " burun   " + Girdi.Cift("Yatis") + " yatış   " + Girdi.Cift("Sapma") + " dümen   " + Girdi.Tus("Gaz", "positive") + "/" + Girdi.Tus("Gaz", "negative") + " gaz\n" + Girdi.Tus("Tapa") + ": 10 hasar ver   " + Girdi.Tus("Kamera") + ": kokpit / dış\n" + Girdi.Tus("KomutKayit") + ": kaydı başlat / bitir   " + Girdi.Tus("KomutOynat") + ": kaydı oynat\n" + Girdi.Tus("Arayuz") + ": Cinemachine ile karşılaştır";
        Arayuz.Yazi(new Rect(66f, 116f, 556f, 390f), s, 24, Arayuz.Kagit, TextAnchor.UpperLeft, false); Arayuz.Dolgu(new Rect(66f, 496f, 548f, 6f), new Color(1f, 1f, 1f, .15f)); Arayuz.Dolgu(new Rect(66f, 496f, 548f * can.Oran, 6f), can.Oran < .35f ? Arayuz.Tehlike : Arayuz.Iyi);
        if (Arayuz.Dugme(new Rect(40f, Arayuz.H - 100f, 220f, 58f), "Kapağa dön", 27)) Oyun.Ac(0); Arayuz.Bitir();
    }
}
