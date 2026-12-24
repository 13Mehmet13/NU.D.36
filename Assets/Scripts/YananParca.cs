using UnityEngine;

// Kopan parça ya da yerdeki enkaz: duman ve alev çıkarır, suya düşerse batar.
public class YananParca : MonoBehaviour
{
    float omur, ates, sayac; bool yanik; Rigidbody rb; bool batti, ilk = true; Vector3 once; public float Boy = 1f;
    public void Kur(float sure, bool y) { omur = sure; yanik = y; ates = y ? sure * .7f : 0f; rb = GetComponent<Rigidbody>(); }
    void Update()
    {
        if (Oyun.Durdu) return; float dt = Time.deltaTime; if ((omur -= dt) < 0f) { Destroy(gameObject); return; } Vector3 p = transform.position; if (p.y < -30f) { Destroy(gameObject); return; }
        if (!batti && Dunya.SuVar && p.y < .3f && Dunya.AraziYuksekligi(p.x, p.z) < -.5f) { batti = true; ates = 0f; Efekt.Su(new Vector3(p.x, .2f, p.z), 3.4f * Boy, 14); if (rb) { rb.linearDamping = 2.6f; rb.angularDamping = 3f; } omur = Mathf.Min(omur, 7f); }
        if ((ates -= dt) > 0f && (sayac -= dt) < 0f) { bool hizli = rb != null && rb.linearVelocity.sqrMagnitude > 20f; sayac = hizli ? .016f : .10f; if (hizli && !ilk && ates > 2f) for (float g = 0f; g < 1f; g += .34f) Efekt.Alev(Vector3.Lerp(p, once, g), rb.linearVelocity * .7f, .8f * Boy); once = p; ilk = false; Vector3 h = rb ? rb.linearVelocity * .25f : Vector3.zero; Efekt.Duman(p + Vector3.up * .4f * Boy, h + Vector3.up * 2.6f, 1.5f * Boy, 3.4f, .95f, .55f); if (ates > 2f && !hizli) Efekt.Ates(p, .9f * Boy, 1); }
    }
}
