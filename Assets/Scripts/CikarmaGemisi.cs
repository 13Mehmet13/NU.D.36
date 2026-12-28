using UnityEngine;

// Çıkarma gemisi: Açıkta -> Yanaş -> İndir -> Çekil; vurulunca her durumdan Battı.
[RequireComponent(typeof(Saglik))]
public class CikarmaGemisi : MonoBehaviour
{
    public enum Hal { Acikta, Yanas, Indir, Cekil, Batti }
    [SerializeField] private float hiz = 13f, indirmeAraligi = 160f;
    public void Oyala(float s) { if (Durum == Hal.Indir) sayac += s; }          // kıyı topçusu: sıradaki tank gecikir
    public Hal Durum { get; private set; } = Hal.Acikta;
    public int Sira, Indirilen; public float BeklemeSuresi, KiyiZ; public Bolum5 Bolum;
    private Saglik saglik; private Transform rampa; private float sayac, rampaAci, batma, iz; private Vector3 bas;
    public static readonly string[] Adlar = { "Açıkta", "Yanaş", "İndir", "Çekil", "Battı" };

    private void Awake()
    {
        saglik = GetComponent<Saglik>(); rampa = transform.Find("Rampa");
        saglik.Oldu += () => { Durum = Hal.Batti; Patlama.Yarat(transform.position + Vector3.up * 2f, 26f, 0f, 0); Ses.Cal("vurgu_gemi", .6f); OlayKaydi.Yaz("gemi_durdu", "gemi " + Sira); Bolum.GemiBitti(this, true); };
    }
    private void Start() { bas = transform.position; }

    private void Update()
    {
        float dt = Time.deltaTime, sallanti = Mathf.Sin(Time.time * .9f + Sira) * 1.6f; Vector3 p = transform.position; float ileri = 0f;
        switch (Durum)
        {
            case Hal.Acikta: ileri = hiz * .25f; if ((BeklemeSuresi -= dt) <= 0f) Durum = Hal.Yanas; break;
            case Hal.Yanas:
                ileri = Mathf.Min(hiz, 2f + Mathf.Abs(p.z - KiyiZ) * .12f);
                if (p.z - KiyiZ < 1f) { Durum = Hal.Indir; sayac = 90f; }
                break;
            case Hal.Indir:
                rampaAci = Mathf.MoveTowards(rampaAci, 82f, 30f * dt); sallanti *= .25f;
                if ((sayac -= dt) <= 0f && Indirilen < 3) { Indirilen++; sayac = indirmeAraligi; Bolum.TankCikti(this); }
                if (Indirilen >= 3 && sayac < indirmeAraligi - 5f) Durum = Hal.Cekil;
                break;
            case Hal.Cekil:
                rampaAci = Mathf.MoveTowards(rampaAci, 0f, 30f * dt); ileri = -hiz * .8f;
                if (p.z > bas.z + 500f) { Bolum.GemiBitti(this, false); Destroy(gameObject); return; }
                break;
            default:                                     // Battı: durur, yatar, suya gömülür
                batma += dt; sallanti = Mathf.Min(batma * 1.7f, 24f);
                if ((iz -= dt) < 0f) { iz = .16f; Efekt.Duman(p + Vector3.up * 3f, new Vector3(3f, 9f, 0f), 6f, 7f, 1f, .65f); if (batma < 9f) Efekt.Ates(p + Vector3.up * 2.5f, 4f, 2); }
                p.y = -Mathf.Pow(Mathf.Max(0f, batma - 5f), 1.35f) * .16f;
                if (batma > 32f) { Destroy(gameObject); return; }
                break;
        }
        p += transform.forward * ileri * dt;
        if (Durum != Hal.Batti) p.y = Mathf.Sin(Time.time * .7f + Sira * 2f) * .25f;
        transform.SetPositionAndRotation(p, Quaternion.Euler(Durum == Hal.Batti ? -batma * .5f : sallanti * .3f, 180f, sallanti));
        if (rampa) rampa.localRotation = Quaternion.Euler(rampaAci, 0f, 0f);
        if (Mathf.Abs(ileri) > 2f && (iz -= dt) < 0f && Durum != Hal.Batti)
        { iz = .12f; Vector3 yan = transform.right * 3.6f; Vector3 uc = p + transform.forward * 7f * Mathf.Sign(ileri); uc.y = .2f; Efekt.Su(uc + yan, .9f, 1); Efekt.Su(uc - yan, .9f, 1); Efekt.Su(p - transform.forward * 9f, 1.1f, 1); }
    }
}
