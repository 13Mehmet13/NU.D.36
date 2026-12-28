using UnityEngine;

// Uçağı uçurur. Gövde kinematiktir (konumu biz yazarız) ama hareketi gerçek uçuş dengesine dayanır:
// itki, sürükleme, yerçekimi, yatışla dönüş, dalışta hızlanma, tırmanışta yavaşlama, perdövites.
public class UcusKontrol : MonoBehaviour
{
    public enum Faz { Yerde, Havada }

    [SerializeField] private UcakVerisi veri;
    [SerializeField] private float yumusatma = 6f;
    [SerializeField] private float gazDegisimi = 0.5f;       // gaz oranı / saniye
    [SerializeField] private float govdeYaricapi = 2.4f;
    [Tooltip("İniş/çakılma sınırı (derece)")]
    [SerializeField] private float inisAcisi = 18f;

    private float yunuslama, yatis, sapma, gazGirdisi, gaz;
    private float hYunuslama, hYatis, hSapma;                // yumuşatılmış hâlleri
    private Vector3 hizYonu;                                 // uçağın gerçekte gittiği yön (burundan biraz geri kalır)
    private Transform kanatSag, kanatSol, irtifaDumeni, dumen;
    private Transform takimSag, takimSol; private float takim = 1f;   // açılır kapanır iniş takımı: 1 dışarıda
    private Quaternion kSag0, kSol0, irt0, dum0;
    private float yerZamani;

    public UcakVerisi Veri { get { return veri; } }
    public Faz Durum { get; private set; } = Faz.Yerde;
    public float Hiz { get; private set; }
    public Vector3 HizVektoru { get { return hizYonu * Hiz; } }
    public float GazOrani { get { return Yakit > 0f ? gaz : 0f; } }
    public float KalkisHizi { get { return veri.kalkisHizi; } }
    public float EnCokHiz { get { return veri.enCokHiz; } }
    public float Zemin { get; private set; }                 // altımızdaki arazi/su yüksekliği
    public float Yukseklik { get { return Mathf.Max(0f, transform.position.y - veri.merkezYuksekligi - Zemin); } }
    public float YatisDerece { get { return Mathf.DeltaAngle(0f, transform.eulerAngles.z); } }
    public float DalisDerece { get { return Mathf.Asin(Mathf.Clamp(-transform.forward.y, -1f, 1f)) * Mathf.Rad2Deg; } }
    public bool Perdovites { get; private set; }
    public float YukKatsayisi { get; private set; } = 1f;    // g
    public bool Carpti { get; private set; }
    public string CarpmaNedeni { get; private set; } = "";
    public bool Dusuyor { get; private set; }                // vuruldu, yere iniyor
    public Vector3 Kumanda { get { return new Vector3(hYunuslama, hYatis, hSapma); } }
    public float DikeyHiz { get { return Durum == Faz.Yerde ? 0f : hizYonu.y * Hiz + havaAkimi.y; } }
    private Vector3 havaAkimi; private Transform model;
    public bool KumandaKapali { get; set; }
    // 4. hafta bonusu: yakıt. Bölüm 1'de tam gazda 8 dakika yeter; üssün üstünden geçince dolar.
    [SerializeField] private float yakitSuresi = 480f;
    public float Yakit { get; private set; } = 1f;
    public bool YakitBitti { get { return Yakit <= 0f; } }
    public void YakitDoldur() { Yakit = 1f; }
    public void YakitSuresiVer(float s) { yakitSuresi = s; }
    public float AdimSuresi { get; set; } = -1f;             // komut kaydı oynatılırken kaydedilen adım
    public bool DurgunHava { get; set; }                     // atölyede türbülans kapalı: kayıt birebir tekrarlanır
    public Vector3 SonGirdi { get; private set; } public float SonGazGirdisi { get; private set; }      // bu karede gerçekten kullanılan girdi
    public struct Hal { public Vector3 konum, yon, yumusak; public Quaternion donus; public float hiz, gaz, yuk, takim; public Faz faz; }
    public Hal HalAl() { return new Hal { konum = transform.position, donus = transform.rotation, yon = hizYonu, yumusak = new Vector3(hYunuslama, hYatis, hSapma), hiz = Hiz, gaz = gaz, yuk = YukKatsayisi, takim = takim, faz = Durum }; }
    public void HalVer(Hal h) { transform.SetPositionAndRotation(h.konum, h.donus); hizYonu = h.yon; hYunuslama = h.yumusak.x; hYatis = h.yumusak.y; hSapma = h.yumusak.z; Hiz = h.hiz; gaz = h.gaz; YukKatsayisi = h.yuk; takim = h.takim; Durum = h.faz; havaAkimi = Vector3.zero; }
    public bool Bot { get; set; }                            // otopilot kumandada
    public static event System.Action<string> Carpisti;

    public void Kur(UcakVerisi v, Transform model)
    {
        veri = v; this.model = model;
        kanatSag = model.Find("Kanatcik_Sag"); kanatSol = model.Find("Kanatcik_Sol");
        irtifaDumeni = model.Find("Irtifa_Dumeni"); dumen = model.Find("Dumen");
        takimSag = model.Find("Takim_Sag"); takimSol = model.Find("Takim_Sol");
        if (kanatSag) { kSag0 = kanatSag.localRotation; kSol0 = kanatSol.localRotation; }
        if (irtifaDumeni) { irt0 = irtifaDumeni.localRotation; dum0 = dumen.localRotation; }
        hizYonu = transform.forward;
    }

    public void PisteKoy(Vector3 konum, float yon)
    {
        Zemin = konum.y;
        transform.SetPositionAndRotation(konum + Vector3.up * veri.merkezYuksekligi, Quaternion.Euler(0f, yon, 0f));
        hizYonu = transform.forward; Hiz = 0f; gaz = 0f; Durum = Faz.Yerde; Sifirla();
    }

    public void HavayaKoy(Vector3 konum, Quaternion donus)
    {
        transform.SetPositionAndRotation(konum, donus);
        hizYonu = transform.forward; gaz = 0.8f; Hiz = veri.enCokHiz * 0.85f; Durum = Faz.Havada; Sifirla();
    }

    private void Sifirla() { Carpti = Dusuyor = false; havaAkimi = Vector3.zero; hYunuslama = hYatis = hSapma = 0f; }

    // Otopilot için: klavye olmadan aynı kumanda girdileri (-1..1)
    public void GirdiVer(float yunuslamaG, float yatisG, float sapmaG, float gazG)
    {
        yunuslama = Mathf.Clamp(yunuslamaG, -1f, 1f); yatis = Mathf.Clamp(yatisG, -1f, 1f);
        sapma = Mathf.Clamp(sapmaG, -1f, 1f); gazGirdisi = Mathf.Clamp(gazG, -1f, 1f);
    }

    private void Update()
    {
        if (Carpti || Oyun.Durdu || veri == null) return;
        float dt = AdimSuresi > 0f ? AdimSuresi : Time.deltaTime;
        if (!Bot)
        {
            if (KumandaKapali) GirdiVer(0f, 0f, 0f, 0f);
            else GirdiVer(Girdi.Eksen("Yunuslama"), Girdi.Eksen("Yatis"), Girdi.Eksen("Sapma"), Girdi.Eksen("Gaz"));
        }
        SonGirdi = new Vector3(yunuslama, yatis, sapma); SonGazGirdisi = gazGirdisi;
        gaz = Mathf.Clamp01(gaz + gazGirdisi * gazDegisimi * dt);
        Yakit = Mathf.Max(0f, Yakit - (.35f + .65f * gaz) * dt / yakitSuresi);

        float k = 1f - Mathf.Exp(-yumusatma * dt);           // ani sıçrama yerine kademeli yaklaşma
        hYunuslama = Mathf.Lerp(hYunuslama, yunuslama, k);
        hYatis = Mathf.Lerp(hYatis, yatis, k);
        hSapma = Mathf.Lerp(hSapma, sapma, k);

        Zemin = Dunya.ZeminYuksekligi(transform.position);
        if (Durum == Faz.Yerde) YerdeGuncelle(dt); else HavadaGuncelle(dt);
        KumandaYuzeyleri();
    }

    // Uzunlamasına denge: itki - sürükleme - yerçekiminin uçuş yönündeki payı
    private void HiziGuncelle(float dt, float ekSurukleme)
    {
        float itki = veri.itki * GazOrani;
        float surukleme = veri.itki * Hiz * Hiz / (veri.enCokHiz * veri.enCokHiz);
        float ivme = itki - surukleme - ekSurukleme - 9.81f * hizYonu.y * 0.85f;
        Hiz = Mathf.Clamp(Hiz + ivme * dt, 0f, veri.enCokHiz * 1.45f);
    }

    private void YerdeGuncelle(float dt)
    {
        float fren = gaz < 0.05f ? 5f : 0.35f;               // gaz kapalıyken tekerlek freni
        HiziGuncelle(dt, Hiz > 0.2f ? fren : 0f);
        if (gaz < 0.03f && Hiz < 0.3f) Hiz = 0f;
        yerZamani += dt;

        float yaw = transform.eulerAngles.y + (hSapma + 0.6f * hYatis) * Mathf.Clamp01(Hiz / 8f) * 32f * dt;
        // Kuyruk tekeri yerde: hız arttıkça kuyruk kalkar, gövde yatay olur
        float burun = Mathf.Lerp(-veri.kuyrukAcisi, 0f, Mathf.InverseLerp(veri.kalkisHizi * 0.35f, veri.kalkisHizi * 0.75f, Hiz));
        transform.rotation = Quaternion.Euler(burun, yaw, 0f);
        Vector3 ileri = Quaternion.Euler(0f, yaw, 0f) * Vector3.forward;
        hizYonu = ileri;
        Vector3 p = transform.position + ileri * Hiz * dt;
        float y = Dunya.ZeminYuksekligi(p);
        if (y < 0.2f && Dunya.SuVar) { Cakil("Denize düştün"); return; }
        if (Mathf.Abs(y - Zemin) > 1.2f && Hiz > 6f) { Cakil("Engebeye çarptın"); return; }
        p.y = y + veri.merkezYuksekligi;
        transform.position = p;
        if (Hiz > 8f && EngeleCarptiMi(p - ileri * Hiz * dt)) return;

        // Burnu kaldırmak için yeterli hız şart: kolu çek (yunuslama < 0)
        if (Hiz >= veri.kalkisHizi && hYunuslama < -0.25f)
        {
            Durum = Faz.Havada; yerZamani = 0f;
            transform.position += Vector3.up * 0.3f;
            OlayKaydi.Yaz("kalkis");
        }
    }

    private void HavadaGuncelle(float dt)
    {
        // Kumandaların etkisi hava akışına bağlıdır: yavaşken kollar gevşer
        float etki = Mathf.Clamp(Hiz / veri.kalkisHizi, 0.2f, 1.25f);
        float yatisAcisi = YatisDerece;

        transform.Rotate(Vector3.right, hYunuslama * veri.yunuslamaHizi * etki * dt, Space.Self);
        transform.Rotate(Vector3.forward, -hYatis * veri.yatisHizi * etki * dt, Space.Self);
        transform.Rotate(Vector3.up, hSapma * veri.sapmaHizi * etki * dt, Space.World);

        // Kendiliğinden toparlanma: kol bırakılınca kanatlar yavaşça düzelir (dihedral)
        if (Mathf.Abs(yatis) < 0.05f && Mathf.Abs(yatisAcisi) < 75f)
            transform.Rotate(Vector3.forward, -yatisAcisi * 0.55f * dt, Space.Self);

        // Yatışla dönüş: kaldırma kuvveti yana yatar, uçağı o yana çeker
        float yatikRad = -yatisAcisi * Mathf.Deg2Rad;
        if (Mathf.Abs(yatisAcisi) < 100f)
        {
            float donus = 9.81f * Mathf.Tan(Mathf.Clamp(yatikRad, -1.25f, 1.25f)) / Mathf.Max(Hiz, 14f);
            transform.Rotate(Vector3.up, Mathf.Clamp(donus, -1.1f, 1.1f) * Mathf.Rad2Deg * dt, Space.World);
        }
        float cekis = Mathf.Max(0f, -hYunuslama) * etki;
        YukKatsayisi = Mathf.Lerp(YukKatsayisi, Mathf.Cos(yatikRad) + cekis * Hiz * veri.yunuslamaHizi * Mathf.Deg2Rad / 9.81f, dt * 6f);

        // Perdövites: hız düşünce kanat taşımaz; burun düşer, uçak çöker
        float perdoviteHizi = veri.kalkisHizi * 0.62f;
        Perdovites = Hiz < perdoviteHizi;
        Vector3 cokme = Vector3.zero;
        if (Hiz < veri.kalkisHizi * 0.85f)
        {
            float eksik = 1f - Mathf.Clamp01(Hiz / (veri.kalkisHizi * 0.85f));
            cokme = Vector3.down * eksik * 9f;
            if (Perdovites)
            {
                Quaternion asagi = Quaternion.LookRotation(Vector3.Slerp(transform.forward, Vector3.down, 0.5f), transform.up);
                transform.rotation = Quaternion.RotateTowards(transform.rotation, asagi, 38f * Mathf.Clamp01((Yukseklik - 2f) / 10f) * dt);   // yer etkisi: tekerlek değmek üzereyken burun birden düşmez
            }
        }
        HiziGuncelle(dt, veri.itki * 0.35f * cekis * cekis);

        // Uçak burnunun gösterdiği yere hemen değil, biraz savrularak gider: ağırlık hissi
        hizYonu = Vector3.Slerp(hizYonu, transform.forward, 1f - Mathf.Exp(-veri.tutunma * etki * dt)).normalized;
        // Türbülans: çok hafif, hıza bağlı titreşim
        float t = Time.time;
        havaAkimi = DurgunHava ? Vector3.zero : Hava.Akim(transform.position, Oyun.Yonetici != null ? Oyun.Yonetici.No : 0, dt);
        if (Hava.Calkanti > .3f) TakipKamerasi.Sars((Hava.Calkanti - .3f) * dt * 1.6f * Mathf.PerlinNoise(t * 2.1f, 5f));
        Vector3 tur = new Vector3(Mathf.PerlinNoise(t * .7f, 0f) - .5f, Mathf.PerlinNoise(0f, t * .8f) - .5f, Mathf.PerlinNoise(t * .6f, 9f) - .5f);
        if (!DurgunHava) transform.Rotate(new Vector3(tur.x, tur.y * .6f, tur.z * 2.2f) * (2.2f + 16f * Hava.Calkanti) * dt, Space.Self);

        Vector3 once = transform.position;
        transform.position += (hizYonu * Hiz + cokme + havaAkimi) * dt;

        float taban = Dunya.ZeminYuksekligi(transform.position) + veri.merkezYuksekligi;
        if (transform.position.y <= taban)
        {
            if (Dunya.SuVar && taban - veri.merkezYuksekligi < 0.2f) { Cakil("Denize düştün"); return; }
            // İyi iniş: yavaş, kanadı düz, zemini düz ve yumuşak. Yumuşaklık çöküş hızıyla ölçülür; burun açısı yalnız aşırıysa sayılır.
            float burun = Mathf.Abs(Mathf.DeltaAngle(0f, transform.eulerAngles.x)), cokus = -(hizYonu * Hiz + cokme).y;
            bool yavas = Hiz < veri.kalkisHizi * 1.40f, kanatDuz = Mathf.Abs(YatisDerece) < inisAcisi * 1.5f, yumusak = cokus < 6.5f && burun < inisAcisi * 1.7f;
            if (!yavas || !kanatDuz || !yumusak || Dunya.Egim(transform.position) >= 0.12f)
            {
                Debug.Log("INIS hiz=" + Hiz.ToString("0.0") + " burun=" + burun.ToString("0") + " yatis=" + YatisDerece.ToString("0") + " cokus=" + cokus.ToString("0.0") + " egim=" + Dunya.Egim(transform.position).ToString("0.00"));
                Cakil(kanatDuz && burun < inisAcisi * 1.7f && !yavas ? "Çok hızlı indin" : kanatDuz && yavas && cokus >= 6.5f ? "Çok sert indin" : "Zemine çarptın"); return;
            }
            Durum = Faz.Yerde;
            Vector3 p = transform.position; p.y = taban; transform.position = p;
            TakipKamerasi.Sars(0.35f);
            Efekt.Toz(p - Vector3.up * veri.merkezYuksekligi, 1.5f, 10);
            OlayKaydi.Yaz("inis");
            return;
        }
        EngeleCarptiMi(once);
    }

    // Uçak Transform ile hareket ettiği için OnCollisionEnter güvenilmez: her kare küre taraması.
    private static readonly RaycastHit[] tampon = new RaycastHit[16];
    private bool EngeleCarptiMi(Vector3 once)
    {
        Vector3 yon = transform.position - once;
        float mesafe = yon.magnitude;
        if (mesafe < 0.001f) return false;
        int maske = (1 << Katman.Yapi) | (1 << Katman.Hedef);
        int n = Physics.SphereCastNonAlloc(once, govdeYaricapi * 0.7f, yon / mesafe, tampon, mesafe, maske, QueryTriggerInteraction.Ignore);
        if (n == 0) return false;
        RaycastHit v = tampon[0]; for (int i = 1; i < n; i++) if (tampon[i].distance < v.distance) v = tampon[i];
        if (Durum == Faz.Havada && v.distance > 0f && v.collider.gameObject.layer == Katman.Yapi && Kay(v, once, yon / mesafe)) return false;
        Cakil("Engele çarptın"); return true;
    }
    // 5. hafta bonusu: yapıya sıyırarak değen uçak çakılmaz, yüzey boyunca kayar. 25 dereceden dik çarpma yine çakılmadır.
    private float kaymaBekle;
    private bool Kay(RaycastHit v, Vector3 once, Vector3 gidis)
    {
        Vector3 n = v.normal; if (Vector3.Dot(gidis, n) < -.42f) return false;
        Vector3 hiz = hizYonu * Hiz; hiz -= Vector3.Project(hiz, n);                    // normale dik kalan bileşen: v -= Project(v, n)
        transform.position = once + gidis * Mathf.Max(0f, v.distance - .05f) + n * .12f; Hiz = hiz.magnitude * .985f; hizYonu = hiz.normalized;
        transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(hizYonu, transform.up), .35f);
        if (Time.time > kaymaBekle) { kaymaBekle = Time.time + .35f; Efekt.Kivilcim(v.point, n, 26, 22f); Ses.Cal("isabet", .9f, v.point, .7f); TakipKamerasi.Sars(.45f); var c = GetComponent<Saglik>(); if (c != null) c.Vur(7f); OlayKaydi.Yaz("sivirma"); }
        return true;
    }

    public void Cakil(string neden)
    {
        if (Carpti) return;
        Vector3 h = HizVektoru; Carpti = true; CarpmaNedeni = neden;
        OlayKaydi.Yaz("cakilma", neden);
        if (Durum == Faz.Havada && Yukseklik > 4f)
        {   // havada vuruldu: uçak asılı kalmaz, ivmesiyle döne döne düşer
            Dusuyor = true;
            Dusus.Baslat(gameObject, model, h, su => Bitir(neden), v => { Hiz = v.magnitude; hizYonu = v.normalized; });
            return;
        }
        bool deniz = Dunya.SuVar && Dunya.AraziYuksekligi(transform.position.x, transform.position.z) < .2f;
        Vector3 yer = transform.position; yer.y = Dunya.ZeminYuksekligi(yer); Dusus.YereVur(gameObject, model, yer, h, deniz);
        Bitir(neden);
    }

    private void Bitir(string neden)
    {
        Dusuyor = false; Hiz = 0f; TakipKamerasi.Carpma(transform.position);
        if (Carpisti != null) Carpisti(neden);
    }

    private void KumandaYuzeyleri()
    {
        if (takimSag)
        {   // kalkıştan sonra toplanır; alçak ve yavaş uçarken (iniş) kendiliğinden açılır
            bool acik = Durum == Faz.Yerde || Hiz < veri.kalkisHizi * 1.45f && Yukseklik < 90f && DalisDerece > -4f;
            takim = Mathf.MoveTowards(takim, acik ? 1f : 0f, Time.deltaTime * 0.45f);
            float a = Mathf.SmoothStep(86f, 0f, takim);
            takimSag.localRotation = Quaternion.Euler(0f, 0f, -a); takimSol.localRotation = Quaternion.Euler(0f, 0f, a);
        }
        if (kanatSag)
        {
            kanatSag.localRotation = kSag0 * Quaternion.Euler(-hYatis * 22f, 0f, 0f);
            kanatSol.localRotation = kSol0 * Quaternion.Euler(hYatis * 22f, 0f, 0f);
        }
        if (irtifaDumeni)
        {
            irtifaDumeni.localRotation = irt0 * Quaternion.Euler(hYunuslama * 24f, 0f, 0f);
            dumen.localRotation = dum0 * Quaternion.Euler(0f, -hSapma * 26f, 0f);
        }
    }
}
