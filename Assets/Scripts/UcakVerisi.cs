using UnityEngine;

// Uçaklar kodun içinde değil, bir defterde durur (8. hafta): Resources/Ucaklar/*.asset
[CreateAssetMenu(menuName = "NU.D.36/Uçak Verisi")]
public class UcakVerisi : ScriptableObject
{
    public string ad = "Nu.D.36";
    public string model = "Nu_D36";
    public string motorSesi = "motor_yildiz";
    [Tooltip("Bu uçağın duyurulduğu itibar eşiği")]
    public int acilisItibari;
    [Header("Uçuş")]
    public float enCokHiz = 42f;          // m/s, düz uçuşta tam gaz
    public float kalkisHizi = 26f;
    public float itki = 5.5f;             // m/s²
    public float yunuslamaHizi = 55f;     // derece / s
    public float yatisHizi = 90f;
    public float sapmaHizi = 22f;
    [Tooltip("Hız yönünün burna yetişme oranı (1/s): küçükse uçak daha çok savrulur")]
    public float tutunma = 3f;
    [Header("Gövde")]
    public int can = 100;
    public float merkezYuksekligi = 1.2f; // ağırlık merkezinin tekerleğe göre yüksekliği
    public float merkezOne = 1.2f;        // ağırlık merkezinin model orijinine göre ileri payı
    public float kuyrukAcisi = 9f;
    public float yerPayi = 0f;            // kuyruk yerdeyken tekerin zemine oturması için
    public float pervaneCapi = 2.3f;
    public Vector3 kokpitGozu = new Vector3(0f, 2.05f, -0.8f);   // model uzayında
    [Header("Kokpit")]
    public string kokpit = "Nu_D36";                             // Modeller/Kokpit_<ad> ve Kokpit/<ad>.json
    public bool kapaliKokpit;                                    // kapalı kanopi motor sesini boğar
    public string kadranStili = "krem";
    public float hizOlcegi = 240f;                               // hız saatinin son değeri, km/sa
    public Vector3 icEnAz = new Vector3(-.262f, .98f, -.95f), icEnCok = new Vector3(.262f, 1.795f, -.215f);   // sökülen eski iç döşeme
    [Header("Silah")]
    public int mermi;
    public int bomba;
    public int roket;                                            // kanat altı güdümsüz roket
    public Vector3[] namlular = new Vector3[0];                  // model uzayında
}
