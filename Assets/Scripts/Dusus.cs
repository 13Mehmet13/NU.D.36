using System;
using UnityEngine;

// Vurulan uçağın düşüşü: ivmesini korur, kanadı kopar, dönerek ve yanarak iner; yere ya da suya çarpınca parçalanır.
public class Dusus : MonoBehaviour
{
    Transform model; Vector3 hiz; Vector3 donme; float sure, duman, kirilma; Action<bool> carpti; Action<Vector3> bildir; int yan; Vector3 kopuk; bool koptu; AudioSource ses;

    public static Dusus Baslat(GameObject g, Transform model, Vector3 hiz, Action<bool> carpinca, Action<Vector3> bildir = null)
    {
        var d = g.AddComponent<Dusus>(); d.model = model; d.hiz = hiz; d.carpti = carpinca; d.bildir = bildir; d.yan = UnityEngine.Random.value < .5f ? -1 : 1;
        d.donme = new Vector3(UnityEngine.Random.Range(6f, 16f), d.yan * UnityEngine.Random.Range(10f, 22f), -d.yan * UnityEngine.Random.Range(120f, 190f)); d.kirilma = UnityEngine.Random.Range(.35f, .8f);
        Patlama.Yarat(g.transform.position, 13f, 0f, 0); Efekt.Kivilcim(g.transform.position, -hiz.normalized, 24, 26f); return d;
    }
    void Update()
    {
        if (Oyun.Durdu || model == null) return; float dt = Time.deltaTime; sure += dt; Transform t = transform;
        if (!koptu && sure > kirilma)
        {   // dönüşün iç tarafındaki dış kanat ve kuyruk yüzeyi kopar
            koptu = true; int y = yan; var k = Enkaz.Ayir(model, p => p.x * y > 2.3f + .11f * Mathf.Sin(p.z * 9f) + .06f * Mathf.Sin(p.z * 23f + 1f), "Kanat", false, false); Enkaz.Firlat(k, hiz * .82f + t.up * 7f + t.right * y * 6f, UnityEngine.Random.insideUnitSphere * 7f, 16f, false);
            Patlama.Yarat(t.TransformPoint(new Vector3(y * 2f, 0f, 0f)), 6f, 0f, 0); TakipKamerasi.Sars(.6f);
        }
        hiz += Vector3.down * 9.81f * dt; hiz *= Mathf.Exp(-.045f * dt); donme.z = Mathf.MoveTowards(donme.z, -yan * 260f, 40f * dt);
        // Burun, gidişe doğru ağır ağır düşer; gövde kendi ekseninde savrulur
        Vector3 yon = Vector3.Slerp(t.forward, hiz.normalized, 1f - Mathf.Exp(-1.5f * dt)); t.rotation = Quaternion.FromToRotation(t.forward, yon) * t.rotation; t.Rotate(donme.x * dt * .4f, donme.y * dt, donme.z * dt * Mathf.Clamp01(.35f + sure * .4f), Space.Self);
        Vector3 once = t.position; t.position += hiz * dt; if (bildir != null) bildir(hiz);
        // Alev ve duman, karede alınan yol boyunca eşit aralıkla bırakılır: hızda kopuk kopuk görünmez
        for (duman -= dt; duman < 0f; duman += .011f)
        {
            float g = Mathf.Clamp01(-duman / Mathf.Max(dt, .001f)); Vector3 yol = Vector3.Lerp(t.position, once, g), a = yol + t.forward * 1.1f;
            Efekt.Duman(a - t.forward * 2.5f, hiz * .18f, 2.6f, 6f, .96f, .62f); Efekt.Alev(a, hiz * .72f, 1.9f); if (koptu) { Vector3 uc = yol + t.rotation * new Vector3(yan * 2.3f, 0f, 0f); Efekt.Alev(uc, hiz * .75f, 1f); Efekt.Duman(uc, hiz * .2f, 1.2f, 3f, .9f, .4f); }
        }
        Vector3 q = t.position; float zemin = Dunya.ZeminYuksekligi(q); RaycastHit h; bool yapi = Physics.Linecast(once, q, out h, 1 << Katman.Yapi, QueryTriggerInteraction.Ignore);
        if (q.y <= zemin + .8f || yapi || sure > 24f) { bool su = !yapi && Dunya.SuVar && zemin < .2f; if (!yapi) q.y = zemin; else q = h.point; YereVur(gameObject, model, q, hiz, su); var c = carpti; enabled = false; Destroy(this); if (c != null) c(su); }
    }

    // Çarpma anı: ağır patlama ya da su sütunu, kopan kanatlar ve kuyruk, yanan gövde
    public static void YereVur(GameObject g, Transform model, Vector3 yer, Vector3 hiz, bool su)
    {
        Transform t = g.transform; float v = Mathf.Clamp(hiz.magnitude, 12f, 90f); Vector3 n = su ? Vector3.up : Normal(yer), sek = Vector3.Reflect(hiz, n) * .30f + n * v * .16f; TakipKamerasi.Sars(1.2f);
        if (su) { Efekt.Su(yer, 11f, 90); Efekt.Su(yer, 5f, 50); Efekt.Duman(yer, Vector3.up * 5f, 7f, 6f, .15f, .5f); Ses.Cal("su", 1f, yer, .8f); Ses.Cal("patlama", .5f, yer, .7f); }
        else { Patlama.Yarat(yer, 34f, 0f, 0); Efekt.Toz(yer, 8f, 20); Efekt.KaraDuman(yer + n * 4f, 12f, 16); Efekt.Kivilcim(yer, n, 50, 38f); Ses.Cal("patlama", 1f, yer, .72f); }
        var d = model.Find("PervaneDiski"); if (d) d.gameObject.SetActive(false); bool yan = !su;
        Func<Vector3, bool>[] kes = { p => p.x > 1.05f, p => p.x < -1.05f, p => p.z < -2.1f, p => p.z > 2.55f };
        foreach (var k in kes) { var o = Enkaz.Ayir(model, k, "Parca", false, false); Enkaz.Firlat(o, sek * UnityEngine.Random.Range(.6f, 1.25f) + UnityEngine.Random.insideUnitSphere * v * .16f, UnityEngine.Random.insideUnitSphere * 10f, UnityEngine.Random.Range(18f, 26f), yan); }
        // Gövde yamaca saplanır
        Vector3 on = Vector3.ProjectOnPlane(hiz, n); if (on.sqrMagnitude < 1f) on = Vector3.ProjectOnPlane(t.forward, n); t.SetPositionAndRotation(yer + n * (su ? .1f : .5f), Quaternion.LookRotation(on.normalized, n) * Quaternion.Euler(su ? 38f : 17f, 0f, UnityEngine.Random.Range(-28f, 28f)));
        if (!su) { Enkaz.Karart(model.gameObject, .22f); var a = new GameObject("EnkazAtesi"); a.transform.position = yer + n; var y = a.AddComponent<YananParca>(); y.Boy = 2.6f; y.Kur(40f, true); }
        else model.gameObject.AddComponent<Batan>();
    }
    static Vector3 Normal(Vector3 p) { const float e = 6f; float x = Dunya.AraziYuksekligi(p.x - e, p.z) - Dunya.AraziYuksekligi(p.x + e, p.z), z = Dunya.AraziYuksekligi(p.x, p.z - e) - Dunya.AraziYuksekligi(p.x, p.z + e); return new Vector3(x, 2f * e, z).normalized; }
}
