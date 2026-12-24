using UnityEngine;

// Hafta 1 ve Hafta 2 föylerinin sahneleri. Kapak > Atölye'den açılır.
public class Atolye : MonoBehaviour
{
    public int Hafta = 1; Transform kam, ucak, top; PervaneDondur pervane; HedefeGit git; Radar radar; LineRenderer koni, isin; bool donuyor = true; float aci = 40f; UcakVerisi veri;
    void Start()
    {
        Oyun.Yonetici = null; Oyun.Ucak = null; Dunya.Kur(0); Ses.Muzik("muzik_kapak"); veri = Kayit.Defter(0); Efekt.Kur();
        var c = new GameObject("Main Camera") { tag = "MainCamera" }; var k = c.AddComponent<Camera>(); c.AddComponent<AudioListener>(); k.farClipPlane = 14000f; k.nearClipPlane = .1f; k.fieldOfView = Hafta == 1 ? 40f : 52f; UnityEngine.Rendering.Universal.CameraExtensions.GetUniversalAdditionalCameraData(k).renderPostProcessing = true; kam = c.transform;
        ucak = Dunya.Koy(veri.model, Vector3.zero, 0f, Katman.Ucak, false).transform; Kokpit.Tak(ucak, veri); var p = ucak.Find("Pervane"); pervane = PervaneDondur.Bagla(ucak, p.localPosition.y, p.localPosition.z + .02f, veri.pervaneCapi);
        if (Hafta == 1) { ucak.SetPositionAndRotation(Dunya.Yere(0f, -40f, veri.yerPayi), Quaternion.Euler(-veri.kuyrukAcisi, 0f, 0f)); Dunya.Koy("Hangar", Dunya.Yere(0f, -68f), 180f); return; }
        git = ucak.gameObject.AddComponent<HedefeGit>(); git.Noktalar = new Transform[4]; Vector3[] n = { new Vector3(170f, 62f, 120f), new Vector3(60f, 78f, 300f), new Vector3(-190f, 58f, 200f), new Vector3(-120f, 70f, -40f) };
        for (int i = 0; i < 4; i++) { var o = GameObject.CreatePrimitive(PrimitiveType.Sphere); Destroy(o.GetComponent<Collider>()); o.name = "Nokta" + (i + 1); o.transform.position = n[i]; o.transform.localScale = Vector3.one * 4f; o.transform.localScale = new Vector3(5f, 6f, 5f); var sepet = GameObject.CreatePrimitive(PrimitiveType.Cube); Destroy(sepet.GetComponent<Collider>()); sepet.transform.SetParent(o.transform, false); sepet.transform.localPosition = new Vector3(0f, -.72f, 0f); sepet.transform.localScale = new Vector3(.2f, .14f, .2f); sepet.GetComponent<Renderer>().sharedMaterial = Resources.Load<Material>("Malzeme/ahsap"); o.GetComponent<Renderer>().sharedMaterial = Resources.Load<Material>("Malzeme/govde_kirmizi"); git.Noktalar[i] = o.transform; }
        ucak.position = new Vector3(0f, 60f, -60f);
        top = Dunya.Koy("Ucaksavar", Dunya.Yere(0f, 130f), 0f, Katman.Hedef, false).transform; radar = top.gameObject.AddComponent<Radar>(); radar.Ayarla(35f, 220f, 2f); radar.Hedef = ucak; koni = Cizgi(.5f); isin = Cizgi(.35f);
    }
    static LineRenderer Cizgi(float k) { var l = new GameObject("Cizgi").AddComponent<LineRenderer>(); l.sharedMaterial = Resources.Load<Material>("Malzeme/Cizgi"); l.widthMultiplier = k; l.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; return l; }
    void Update()
    {
        if (Girdi.Basildi("Duraklat")) { Oyun.Ac(0); return; } if (Oyun.TestModu) Test();
        if (Hafta == 1) { if (Girdi.Basildi("Ates")) donuyor = !donuyor; pervane.Hedef = donuyor ? 1f : 0f; aci += (12f + Girdi.Eksen("Yatis") * 60f) * Time.deltaTime; Vector3 m = ucak.position + Vector3.up * 1.4f; kam.position = m + Quaternion.Euler(10f, aci, 0f) * Vector3.back * 13f; kam.LookAt(m); return; }
        // Görüş konisi: uçaksavar kendi ekseninde döner; koni yeşilse görüyor, kırmızıysa görmüyor
        top.Rotate(0f, 14f * Time.deltaTime, 0f); Vector3 g = top.position + Vector3.up * 2f, b = (Quaternion.Euler(-14f, 0f, 0f) * Vector3.forward); Quaternion q = top.rotation; Color c = radar.Goruyor ? Arayuz.Iyi : radar.EngelVar ? Color.yellow : Arayuz.Tehlike; koni.startColor = koni.endColor = isin.startColor = isin.endColor = c;
        const int n = 24; koni.positionCount = n * 3; for (int i = 0; i < n; i++) { float a = i * Mathf.PI * 2f / n, a2 = (i + 1) * Mathf.PI * 2f / n; System.Func<float, Vector3> uc = t => g + q * (Quaternion.Euler(Mathf.Sin(t) * 35f, Mathf.Cos(t) * 35f, 0f) * Vector3.forward) * 90f; koni.SetPosition(i * 3, i % 6 == 0 ? g : uc(a)); koni.SetPosition(i * 3 + 1, uc(a)); koni.SetPosition(i * 3 + 2, uc(a2)); }
        isin.enabled = radar.Goruyor; isin.positionCount = 2; isin.SetPosition(0, g); isin.SetPosition(1, ucak.position + Vector3.up);
    }
    void LateUpdate() { if (Hafta != 2) return; kam.position = Vector3.Lerp(kam.position, ucak.position - ucak.forward * 20f + Vector3.up * 7f, 1f - Mathf.Exp(-3f * Time.deltaTime)); kam.LookAt(ucak.position + ucak.forward * 14f); }
    int adim; void Test() { string d = Oyun.Arguman("-ekran"); float t = Time.timeSinceLevelLoad; if (t > 5f + adim * 3f && adim < 4) { System.IO.Directory.CreateDirectory(d); ScreenCapture.CaptureScreenshot(System.IO.Path.Combine(d, "hafta" + Hafta + "_" + adim++ + ".png")); } if (t > 19f) Application.Quit(); }
    void OnGUI()
    {
        if (Event.current.type != EventType.Repaint) return; Arayuz.Basla(); Rect r = new Rect(40f, 40f, 560f, 300f); Arayuz.Panel(r); string b = Hafta == 1 ? "Hangar 01" : "Rota 02";
        string s = Hafta == 1 ? veri.ad + "\nKanat açıklığı 9,74 m · boy 7,30 m · yükseklik 2,44 m\nBurun +Z yönünde, 1 birim = 1 metre\nPervane 1200 °/s, Time.deltaTime ile döner\n\nBoşluk: motoru aç/kapat   A/D: çevresinde dön" : "Sıradaki nokta  " + (git.Sira + 1) + " / 4\nDış çarpım  " + git.YanTaraf.ToString("0.00") + (git.YanTaraf > 0f ? "  (hedef sağda)" : "  (hedef solda)") + "\nKanat yatışı  " + Mathf.RoundToInt(-git.Yatis) + "°\nRadar: 35° yarım açı, 220 m → " + (radar.Goruyor ? "GÖRÜYOR" : radar.EngelVar ? "arada engel var" : "görmüyor");
        Arayuz.Yazi(new Rect(66f, 52f, 500f, 60f), b, 44, Arayuz.Kagit, TextAnchor.MiddleLeft); Arayuz.Yazi(new Rect(66f, 118f, 510f, 210f), s, 25, Arayuz.Kagit, TextAnchor.UpperLeft, false); if (Arayuz.Dugme(new Rect(40f, Arayuz.H - 100f, 220f, 58f), "Kapağa dön", 27)) Oyun.Ac(0); Arayuz.Bitir();
    }
}
