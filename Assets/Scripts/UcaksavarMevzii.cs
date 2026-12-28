using UnityEngine;

// Hafif uçaksavar: gözü varsa gerçek konuma, yoksa kulağın geç duyduğu konuma nişan alır.
[RequireComponent(typeof(Radar), typeof(Saglik))]
public class UcaksavarMevzii : MonoBehaviour
{
    [SerializeField] private float mermiHizi = 260f;
    [SerializeField] private float hasar = 5f;
    [SerializeField] private float atisAraligi = 0.24f;
    [SerializeField] private float cokAlcak = 15f, etkiliTavan = 460f;   // m: ölüm bandı ikisinin arası
    [SerializeField] private float bandDisiSacilma = 0.10f, taban = 0.017f;

    [SerializeField] private float namluYuksekligi = 2.2f;
    public Transform Kundak { get { return taret; } }
    public bool Tehdit { get; private set; }                          // hedefi görüyor ya da duyuyor
    public SesDinleyici Kulak;
    public bool IsikGerekli;                    // gece: yalnız ışıldak yakaladığında ateş eder
    public bool Etkin = true;
    public bool AtesEdiyor { get; private set; }
    private Radar radar; private Saglik saglik; private Transform taret;
    private float sayac, seri; private int atilan; private float dumanSayaci;

    private void Awake()
    {
        radar = GetComponent<Radar>(); saglik = GetComponent<Saglik>(); taret = transform.Find("Taret");
        seri = Random.Range(0f, 2f);
        saglik.Oldu += () => { Patlama.Yarat(transform.position + Vector3.up * 2f, 9f, 0f, 0); Oyun.Yonetici.DusmanSustu(gameObject, "ucaksavar"); };
    }
    private void Start() { radar.Ayarla(180f, 780f, 4f); radar.Hedef = Oyun.Ucak.transform; }

    private float Sacilma(float irtifa)
    {
        if (irtifa < cokAlcak) return bandDisiSacilma;           // 15 m altı: top bu kadar alçağa dönemez
        if (irtifa > etkiliTavan) return bandDisiSacilma * 0.7f;
        return taban;                                            // ölüm bandı
    }

    private void Update()
    {
        AtesEdiyor = Tehdit = false;
        if (saglik.Olu)
        {
            if (taret) taret.localRotation = Quaternion.RotateTowards(taret.localRotation, Quaternion.Euler(24f, taret.localEulerAngles.y, 0f), 30f * Time.deltaTime);
            if ((dumanSayaci -= Time.deltaTime) < 0f) { dumanSayaci = .35f; Efekt.Duman(transform.position + Vector3.up * 1.5f, Vector3.up * 4f + Vector3.right * 1.5f, 3.2f, 5f, .9f, .5f); }
            return;
        }
        var u = Oyun.Ucak;
        if (!Etkin || u == null || u.Carpti || u.Durum == UcusKontrol.Faz.Yerde || Oyun.Yonetici.Bitti) return;
        bool goz = radar.Goruyor && (!IsikGerekli || Isildak.UcakIsikta);
        bool kulak = !goz && Kulak != null && Kulak.Duyuyor && Vector3.Distance(transform.position, Kulak.DuyulanKonum) < radar.Menzil;
        if (!goz && !kulak) return;
        Tehdit = true;

        Vector3 nisan = goz ? u.transform.position : Kulak.DuyulanKonum;
        Vector3 namlu = transform.position + transform.up * namluYuksekligi;
        if (goz) nisan += u.HizVektoru * (Vector3.Distance(namlu, nisan) / mermiHizi) * 0.94f;      // öncü atış
        Vector3 yon = (nisan - namlu).normalized;
        Quaternion hedef = Quaternion.LookRotation(yon) * Quaternion.Euler(20f, 0f, 0f);            // model namlusu 20° yukarı bakar
        taret.rotation = Quaternion.RotateTowards(taret.rotation, hedef, 75f * Time.deltaTime);
        if (Quaternion.Angle(taret.rotation, hedef) > 12f) return;

        seri -= Time.deltaTime; AtesEdiyor = true;
        if (seri > 0f) return;                                   // seriler arası nefes
        if ((sayac -= Time.deltaTime) > 0f) return;
        sayac = atisAraligi;
        if (++atilan % 7 == 0) seri = Random.Range(1.3f, 2.4f) / Oyun.Yonetici.Saldirganlik;
        float s = Sacilma(u.Yukseklik) / Mathf.Clamp(Oyun.Yonetici.Saldirganlik, .6f, 1.3f) * (goz ? 1f : 1.6f);
        Mermi.At(namlu + yon * 2f, (yon + Random.insideUnitSphere * s).normalized * mermiHizi, hasar, false, 3.4f, 2.2f);
        Efekt.Namlu(namlu + yon * 2.4f, Vector3.zero);
        Ses.Cal("top", .6f, namlu, Random.Range(.95f, 1.1f));
        if (atilan % 5 == 0) Efekt.Flak(u.transform.position + u.HizVektoru * .5f + Random.onUnitSphere * Random.Range(35f, 75f));
    }
}
