using UnityEngine;

// 5. hafta bonusu: yarı paletli araç yol boyunca gezer. Uçağı görünce ya da duyunca durur, ateş eder, sonra yoluna devam eder.
[RequireComponent(typeof(UcaksavarMevzii), typeof(Saglik))]
[DefaultExecutionOrder(200)]
public class HareketliMevzi : MonoBehaviour
{
    public Vector2[] Yol;
    [SerializeField] private float hiz = 5.5f, ivme = 2.2f, donus = 26f, beklemeSuresi = 3.5f;
    private UcaksavarMevzii mevzi; private Saglik saglik; private int hedef = 1, yon = 1; private float v, bekle, toz, rota;
    public float Hiz { get { return v; } }

    private void Start()
    {
        mevzi = GetComponent<UcaksavarMevzii>(); saglik = GetComponent<Saglik>();
        if (Yol != null && Yol.Length > 1) { Vector2 d = Yol[1] - Yol[0]; rota = Mathf.Atan2(d.x, d.y) * Mathf.Rad2Deg; } Otur();
    }
    private void Update()
    {
        if (saglik.Olu || Yol == null || Yol.Length < 2 || Oyun.Durdu) return;
        float dt = Time.deltaTime; if (mevzi.Tehdit) bekle = beklemeSuresi; else bekle -= dt;
        Vector2 p = new Vector2(transform.position.x, transform.position.z), fark = Yol[hedef] - p;
        if (fark.magnitude < 5f) { if (hedef + yon < 0 || hedef + yon >= Yol.Length) yon = -yon; hedef += yon; return; }
        float istenen = Mathf.Atan2(fark.x, fark.y) * Mathf.Rad2Deg, sapma = Mathf.Abs(Mathf.DeltaAngle(rota, istenen));
        v = Mathf.MoveTowards(v, bekle > 0f ? 0f : hiz * Mathf.Lerp(1f, .3f, sapma / 60f), ivme * dt);
        if (v < .02f) return;
        rota = Mathf.MoveTowardsAngle(rota, istenen, donus * Mathf.Clamp01(v / 2f) * dt); float a = rota * Mathf.Deg2Rad;
        transform.position += new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a)) * v * dt; Otur();
        if ((toz -= dt * v) < 0f) { toz = 3.4f; Efekt.Toz(transform.position - transform.forward * 2.6f, .9f, 3); }
    }
    // Aracı zemine oturtur: dingil ve iz genişliğindeki yüksekliklerden gövdenin eğimi çıkar
    private void Otur()
    {
        Vector3 p = transform.position; Quaternion q = Quaternion.Euler(0f, rota, 0f); Vector3 i = q * Vector3.forward * 2.1f, s = q * Vector3.right * .9f;
        float o = Y(p + i), k = Y(p - i), l = Y(p - s), r = Y(p + s); p.y = (o + k + l + r) * .25f - .02f; Vector3 ileri = i * 2f + Vector3.up * (o - k), sag = s * 2f + Vector3.up * (r - l);
        transform.SetPositionAndRotation(p, Quaternion.LookRotation(ileri, Vector3.Cross(ileri, sag)));
    }
    // Belge görüntüsü: "-mevzicek" ile kamera aracın yanında durur
    private bool cek; private void Awake() { cek = Oyun.Arguman("-mevzicek") != null; }
    private void LateUpdate() { if (!cek || Camera.main == null) return; var k = Camera.main; Vector3 p = transform.position + Quaternion.Euler(0f, rota + 145f, 0f) * Vector3.back * 9f; p.y = Y(p) + 2.6f; k.transform.position = p; k.transform.LookAt(transform.position + Vector3.up * 1.4f); k.fieldOfView = 45f; k.nearClipPlane = .2f; }
    private static float Y(Vector3 p) { return Dunya.AraziYuksekligi(p.x, p.z); }
}
