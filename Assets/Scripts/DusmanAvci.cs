using UnityEngine;

// Düşman avcısı: beş durumlu makine. Devriye -> Tespit -> Takip -> Ateş -> Geri çekil.
[RequireComponent(typeof(Radar), typeof(Saglik))]
public class DusmanAvci : MonoBehaviour
{
    public enum Hal { Devriye, Tespit, Takip, Ates, GeriCekil }

    [SerializeField] private float hiz = 66f, donusHizi = 42f;       // m/s, derece/s
    [SerializeField] private float atesMenzili = 380f, hasar = 1.1f;
    [SerializeField] private float cekilmeOrani = 0.35f;

    public Hal Durum { get; private set; } = Hal.Devriye;
    public Vector3 Merkez;                       // korunan yer (gemilerin üstü)
    public float DevriyeYaricapi = 380f, DevriyeIrtifasi = 230f;
    public Transform TrenHedefi;                 // Bölüm 4: treni de vurur
    public bool Ayrildi { get; private set; }
    public float SonGorme { get; private set; }
    private Radar radar; private Saglik saglik; private Vector3 sonYer; private float sayac, atis, kacis, sure, faz, yatis, duman, gecis; private Vector3 kacisYonu; private Ses.Dongu motor;

    static float nefes; float atesSuresi;       // bir hücum bitince sıradaki avcı 6 saniye bekler
    static DusmanAvci siradaki;                 // aynı anda tek avcı oyuncuya ateş eder: adil ve okunur saldırı

    private void Awake()
    {
        radar = GetComponent<Radar>(); saglik = GetComponent<Saglik>(); faz = Random.value * 6.28f;
        saglik.Oldu += () => { Ayrildi = true; Oyun.Yonetici.DusmanSustu(gameObject, "avci"); Gec(Hal.GeriCekil); Efekt.Ates(transform.position, 3f, 5); Efekt.Kivilcim(transform.position, Vector3.up, 24); Ses.Cal("patlama", .45f, transform.position, 1.35f); };   // düşmez: motoru yanarak çekilir (föy 8, adım 04)
        motor = Ses.DonguBaslat(gameObject, "motor_dusman", .9f, 1f, 30f);
        Silahlar.AtesEdildi += SesDuydu;
    }
    private void OnDestroy() { Silahlar.AtesEdildi -= SesDuydu; }
    private void Start()
    {
        radar.Ayarla(55f, 950f, 0f); radar.Hedef = Oyun.Ucak.transform;
        PervaneDondur.Bagla(transform.GetChild(0), 1.6f, 3.78f, 3.2f);
    }

    // Oyuncu ateş edince yakındaki avcı sesin geldiği yöne döner
    private void SesDuydu(Vector3 yer)
    {
        if (Durum != Hal.Devriye || Vector3.Distance(yer, transform.position) > 850f) return;
        sonYer = yer; Gec(Hal.Tespit);
    }

    private void Gec(Hal yeni) { if (Durum == yeni) return; Durum = yeni; sure = 0f; }

    private void Update()
    {
        var u = Oyun.Ucak; if (u == null) return;
        float dt = Time.deltaTime; sure += dt;
        // Yakından geçerken pervane uğultusu kulağın dibinden geçer
        if ((gecis -= dt) < 0f && (transform.position - u.transform.position).sqrMagnitude < 95f * 95f) { gecis = 5f; Ses.Cal("avci_gecis", .9f, transform.position, Random.Range(.92f, 1.06f)); if (TakipKamerasi.Icerde) TakipKamerasi.Sars(.25f); }
        bool gor = radar.Goruyor && !u.Carpti && u.Durum == UcusKontrol.Faz.Havada && !Oyun.Yonetici.Bitti;
        if (gor) { SonGorme = Time.time; sonYer = u.transform.position; }
        Vector3 hedefHiz = u.HizVektoru; Vector3 hedef = sonYer; bool tren = TrenHedefi != null && !gor;
        if (tren) { hedef = TrenHedefi.position + Vector3.up * 3f; hedefHiz = Vector3.zero; }
        if (!Ayrildi && saglik.Oran < cekilmeOrani && Durum != Hal.GeriCekil) Gec(Hal.GeriCekil);

        Vector3 git; float istenen = hiz;
        switch (Durum)
        {
            case Hal.Devriye:
                float a = Time.time * hiz / DevriyeYaricapi * .8f + faz;
                git = Merkez + new Vector3(Mathf.Cos(a) * DevriyeYaricapi, DevriyeIrtifasi + 25f * Mathf.Sin(a * .7f), Mathf.Sin(a) * DevriyeYaricapi);
                istenen = hiz * .82f;
                if (gor || tren) Gec(Hal.Tespit);
                break;
            case Hal.Tespit:                         // emin olana kadar o yöne döner
                git = hedef;
                if ((gor || tren) && sure > .9f) Gec(Hal.Takip); else if (sure > 5f) Gec(Hal.Devriye);
                break;
            case Hal.Takip:
            case Hal.Ates:
                float uz = Vector3.Distance(transform.position, hedef);
                git = hedef + hedefHiz * Mathf.Min(uz / 420f, 1.6f);
                if (kacis > 0f) { kacis -= dt; git = transform.position + kacisYonu * 400f; }   // hücumdan sonra ayrılır: oyuncuya nefes
                else if (uz < 110f || atesSuresi > 3.5f) { atesSuresi = 0f; if (siradaki == this) nefes = Time.time + 6f / Oyun.Yonetici.Saldirganlik; kacis = Random.Range(4f, 6f) / Oyun.Yonetici.Saldirganlik; kacisYonu = (Quaternion.Euler(0f, Random.Range(-60f, 60f), 0f) * transform.forward + Vector3.up * .35f).normalized; }
                if (!tren && Time.time > nefes && (siradaki == null || siradaki.Ayrildi || siradaki.kacis > 0f || siradaki.Durum == Hal.Devriye || siradaki.Durum == Hal.GeriCekil)) siradaki = this;
                bool nisanda = (tren || siradaki == this) && uz < atesMenzili && kacis <= 0f && (tren || Time.time > nefes) && Vector3.Angle(transform.forward, git - transform.position) < 5f;
                Gec(nisanda ? Hal.Ates : Hal.Takip);
                if (nisanda) { atesSuresi += dt; AtesEt(git); }
                istenen = Mathf.Lerp(hiz * .9f, hiz * 1.28f, Mathf.InverseLerp(120f, 600f, uz));
                if (!gor && !tren && Time.time - SonGorme > 4.5f) Gec(Hal.Devriye);
                break;
            default:                                 // Geri çekil: gemilerin üstüne; vurulduysa bölgeden çıkar
                git = Ayrildi ? transform.position + (transform.position - u.transform.position).normalized * 500f + Vector3.up * 160f : Merkez + Vector3.up * (DevriyeIrtifasi + 90f);
                istenen = hiz * 1.2f;
                if (Ayrildi && sure > 22f) { Destroy(gameObject); return; }
                if (!Ayrildi && sure > 16f) { saglik.Doldur(); saglik.Vur(saglik.EnCok * .4f); Gec(Hal.Devriye); }
                break;
        }

        // Dağdan sakın: önündeki zemin yakınsa tırman
        Vector3 on = transform.position + transform.forward * 260f;
        float pay = Mathf.Min(transform.position.y - Dunya.ZeminYuksekligi(transform.position), on.y - Dunya.ZeminYuksekligi(on));
        if (pay < 65f) git = new Vector3(on.x, Mathf.Max(Dunya.ZeminYuksekligi(on), Dunya.ZeminYuksekligi(transform.position)) + 170f, on.z);

        Vector3 yon = (git - transform.position).normalized;
        float yan = Vector3.Cross(transform.forward, yon).y;                 // artı: hedef sağda
        yatis = Mathf.Lerp(yatis, Mathf.Clamp(-yan * 150f, -72f, 72f), dt * 2.4f);
        Vector3 ileri = Vector3.RotateTowards(transform.forward, yon, donusHizi * Mathf.Deg2Rad * dt, 0f);
        ileri.y = Mathf.Clamp(ileri.y, -.75f, .75f);
        transform.rotation = Quaternion.LookRotation(ileri.normalized) * Quaternion.Euler(0f, 0f, yatis);
        transform.position += transform.forward * istenen * dt;
        motor.kaynak.pitch = .85f + istenen / hiz * .2f;
        if (saglik.Oran < .6f && (duman -= dt) < 0f) { duman = .05f; Efekt.Duman(transform.position - transform.forward * 3f, transform.forward * 12f, Ayrildi ? 2.6f : 1.6f, Ayrildi ? 5f : 2.6f, 1f - saglik.Oran * .5f, Ayrildi ? .8f : .55f); if (Ayrildi && sure < 9f) Efekt.Ates(transform.position + transform.forward * 1.2f, .9f, 1); }
    }

    private void AtesEt(Vector3 nisan)
    {
        if ((atis -= Time.deltaTime) > 0f) return;
        atis = .16f / Oyun.Yonetici.Saldirganlik;
        float yan = (++sayac % 2 == 0) ? 1.7f : -1.7f;
        Vector3 k = transform.TransformPoint(new Vector3(yan, -.3f, 2.2f));
        Vector3 yon = (nisan - k).normalized + Random.insideUnitSphere * .017f / Oyun.Yonetici.Saldirganlik;
        Mermi.At(k, yon.normalized * 430f, hasar, false, 1.4f);
        Efekt.Namlu(k, transform.forward * hiz);
        if (sayac % 2 == 0) Ses.Cal("makineli", .7f, k, .85f);
    }

    // Avcı oyuncunun kuyruğunda mı? (HUD ve ses uyarısı)
    public bool Arkasinda(UcusKontrol u)
    {
        if (Ayrildi) return false;
        Vector3 f = transform.position - u.transform.position;
        return f.magnitude < 520f && Vector3.Dot(u.transform.forward, f.normalized) < -.45f && Vector3.Dot(transform.forward, -f.normalized) > .72f;
    }
}
