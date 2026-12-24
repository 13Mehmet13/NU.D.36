using UnityEngine;

// Kanat altı roketi: güdümsüzdür. Motoru 1,1 saniye yanar, sonra atılmış taş gibi gider. Nişan almak pilotun işi.
// Tankın zırhını ve köprüyü delmez: tank yalnız bombayla susar (föy 8, adım 06).
public class Roket : MonoBehaviour
{
    public const float Yaricap = 20f, Hasar = 150f; const float Yanma = 1.1f, Ivme = 330f;
    Vector3 hiz, yon; float sure, duman, donme; Light isik; AudioSource ses;

    public static void At(Vector3 yer, Vector3 yon, Vector3 ucakHizi)
    {
        var g = Dunya.Koy("Roket", yer, 0f, Katman.Mermi, false); var r = g.AddComponent<Roket>(); r.yon = (yon + Random.insideUnitSphere * .0045f).normalized; r.hiz = ucakHizi + r.yon * 22f; g.transform.rotation = Quaternion.LookRotation(r.yon); r.donme = Random.Range(180f, 320f);
        r.isik = g.AddComponent<Light>(); r.isik.type = LightType.Point; r.isik.color = new Color(1f, .66f, .30f); r.isik.range = 26f; r.isik.intensity = 90f; Ses.Cal("roket", 1f, null, Random.Range(.94f, 1.06f)); OlayKaydi.Yaz("roket");
        for (int i = 0; i < 6; i++) Efekt.Duman(yer - r.yon * i * .5f, ucakHizi * .8f - r.yon * 16f, 1.3f, 1.6f, .15f, .5f);
    }
    void FixedUpdate()
    {
        float dt = Time.fixedDeltaTime; sure += dt; bool yan = sure < Yanma; if (yan) hiz += yon * Ivme * dt; else hiz *= Mathf.Exp(-.12f * dt); hiz += Physics.gravity * dt * (yan ? .3f : 1f);
        Vector3 once = transform.position, adim = hiz * dt; RaycastHit v; int maske = Katman.BizimMermi;
        bool deg = Physics.Raycast(once, adim.normalized, out v, adim.magnitude, maske, QueryTriggerInteraction.Ignore) || Physics.SphereCast(once, 1.6f, adim.normalized, out v, adim.magnitude, 1 << Katman.Hedef, QueryTriggerInteraction.Ignore);
        Vector3 yer = deg ? (v.distance > 0f ? v.point : once) : once + adim; bool su = !deg && Dunya.SuVar && yer.y <= 0f;
        if (deg || su || sure > 7f)
        {
            if (su) { yer.y = 0f; Efekt.Su(yer, 5f, 30); Ses.Cal("su", .8f, yer); } Patlama.Yarat(yer, Yaricap, Hasar, 1 << Katman.Hedef, true); if (Oyun.Ucak != null) TakipKamerasi.Sars(Mathf.Clamp01(.9f - Vector3.Distance(Oyun.Ucak.transform.position, yer) / 600f)); Destroy(gameObject); return;
        }
        transform.position = yer; transform.rotation = Quaternion.LookRotation(hiz) * Quaternion.Euler(0f, 0f, sure * donme);
        // Yanarken parlak alev ve yoğun beyaz iz, yakıt bitince ince duman
        int n = yan ? 5 : 1; for (int i = 0; i < n; i++) { Vector3 p = Vector3.Lerp(once, yer, (i + Random.value) / n) - transform.forward * 1.1f; Efekt.Duman(p, -hiz * .04f + Random.insideUnitSphere * .8f, yan ? .85f : .5f, yan ? 3.2f : 1.4f, yan ? .06f : .3f, yan ? .55f : .22f); }
        if (yan) { Efekt.Namlu(transform.position - transform.forward * 1.0f, hiz * .92f); Efekt.Namlu(transform.position - transform.forward * 1.6f, hiz * .86f); isik.intensity = Random.Range(60f, 120f); } else isik.enabled = false;
    }
}
