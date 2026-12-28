using UnityEngine;
using UnityEngine.InputSystem;

// Takip ve kokpit kamerası. LateUpdate'te çalışır: önce uçak hareketini bitirsin.
[RequireComponent(typeof(Camera))]
public class TakipKamerasi : MonoBehaviour
{
    [SerializeField] private Vector3 uzaklik = new Vector3(0f, 3.0f, -13.5f);
    [SerializeField] private float yumusatma = 5.2f;
    [SerializeField] private float enAzGorus = 55f, enCokGorus = 70f;
    public static bool Kokpit { get; private set; } = true;             // oyun kokpitte başlar, C ile dışarı çıkılır
    public static void KokpitSec(bool k) { Kokpit = k; }
    public static bool Icerde { get; private set; }                      // şu an pilotun gözünden mi bakılıyor
    public static Vector2 Bak;                                           // başın çevrilmesi: yana, yukarı (derece)
    private static float sarsinti; private static Vector3 carpmaYeri; private static float carpmaZamani = -1f;
    private Camera kam; private Quaternion donus; private Transform model; private UcusKontrol u; private Kokpit kokpit;
    private Vector3 bas, basHiz, oncekiHiz, ivme; private float bakBekle, bakYumusakX, bakYumusakY, yatikBas, yakinlas;

    public static void Sars(float guc) { sarsinti = Mathf.Min(1.4f, sarsinti + guc); }
    private static float tepme; public static void Tepme(float g) { tepme += g; }      // silahın geri tepmesi başı geriye iter
    public static void Carpma(Vector3 yer) { carpmaYeri = yer; carpmaZamani = Time.time; Bak = Vector2.zero; }
    public static float Sarsinti { get { return sarsinti * Kayit.Veri.sarsinti; } }

    public void Kur(UcusKontrol ucak, Transform m)
    {
        u = ucak; model = m; kam = GetComponent<Camera>(); donus = ucak.transform.rotation; sarsinti = 0f; carpmaZamani = -1f; Icerde = false; Bak = Vector2.zero; Yapistir();
    }
    public void ModelDegisti(Transform m, Kokpit k) { model = m; kokpit = k; carpmaZamani = -1f; }
    public void Yapistir() { donus = u.transform.rotation; transform.SetPositionAndRotation(u.transform.position + donus * uzaklik, donus); oncekiHiz = u.HizVektoru; }

    private void LateUpdate()
    {
        if (u == null || Oyun.Durdu) return;
        if (!u.Bot && Girdi.Basildi("Kamera")) { Kokpit = !Kokpit; Bak = Vector2.zero; }
        float dt = Time.deltaTime; Transform t = u.transform;
        float hizOrani = Mathf.Clamp01(u.Hiz / u.EnCokHiz);
        Icerde = Kokpit && kokpit != null && (!u.Carpti || u.Dusuyor);
        if (Icerde) Iceriden(t, dt, hizOrani);
        else tepme = 0f;
        if (Icerde) { }
        else if (u.Carpti && !u.Dusuyor && carpmaZamani > 0f)
        {   // enkazın çevresinde ağır bir tur
            float s0 = Time.time - carpmaZamani, a = donus.eulerAngles.y + 160f + s0 * 5f; Vector3 p = carpmaYeri + Quaternion.Euler(0f, a, 0f) * Vector3.forward * (30f + s0 * 1.2f) + Vector3.up * (11f + s0 * .5f); p.y = Mathf.Max(p.y, Dunya.ZeminYuksekligi(p) + 4f);
            transform.position = Vector3.Lerp(transform.position, p, s0 < .1f ? 1f : dt * 1.6f); transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(carpmaYeri + Vector3.up * 2.5f - transform.position), s0 < .1f ? 1f : dt * 5f); kam.nearClipPlane = .4f; kam.fieldOfView = Mathf.Lerp(kam.fieldOfView, 52f, dt * 3f);
        }
        else if (u.Dusuyor)
        {   // düşen uçağı arkadan ve yandan izle; dönüşünü paylaşma
            Vector3 y = Vector3.ProjectOnPlane(u.HizVektoru, Vector3.up); if (y.sqrMagnitude < 4f) y = donus * Vector3.forward; donus = Quaternion.Slerp(donus, Quaternion.LookRotation(y.normalized), dt * 2f);
            Vector3 p = t.position + donus * new Vector3(9f, 6f, -21f); p.y = Mathf.Max(p.y, Dunya.ZeminYuksekligi(p) + 3f); transform.position = Vector3.Lerp(transform.position + u.HizVektoru * dt, p, dt * 2.4f); transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(t.position - transform.position), dt * 7f); kam.nearClipPlane = .4f; kam.fieldOfView = Mathf.Lerp(kam.fieldOfView, 58f, dt * 2f);
        }
        else
        {
            kam.nearClipPlane = .4f;
            // Kamera uçağın gittiği yöne bakar, yatışın bir kısmını paylaşır
            Quaternion istenen = Quaternion.LookRotation(Vector3.Slerp(t.forward, u.Hiz > 5f ? u.HizVektoru.normalized : t.forward, .4f), Vector3.Slerp(Vector3.up, t.up, .55f));
            donus = Quaternion.Slerp(donus, istenen, 1f - Mathf.Exp(-yumusatma * dt));
            Vector3 p = t.position + donus * (uzaklik * Mathf.Lerp(.92f, 1.14f, hizOrani));
            p.y = Mathf.Max(p.y, Dunya.ZeminYuksekligi(p) + 1.2f);
            transform.SetPositionAndRotation(p, Quaternion.LookRotation(t.position + donus * new Vector3(0f, 1.6f, 14f) - p, donus * Vector3.up));
            kam.fieldOfView = Mathf.Lerp(kam.fieldOfView, Mathf.Lerp(enAzGorus, enCokGorus, hizOrani), dt * 3f);
        }
        if (DonemHUD.Acik && !Icerde && !u.Carpti) transform.rotation *= Quaternion.Euler(9.5f, 0f, 0f);      // dönem arayüzünün çerçevesi alt üçte biri kaplar: uçak yukarı kayar
        float s = Sarsinti; sarsinti = Mathf.MoveTowards(sarsinti, 0f, dt * 1.9f);
        if (u.Perdovites && u.Durum == UcusKontrol.Faz.Havada && !u.Carpti) s += .18f * Kayit.Veri.sarsinti;
        if (s > .001f)
        {
            float z = Time.time * 26f; s *= s < 1f ? s * .6f + .4f : 1f; if (Icerde) s *= .6f;
            transform.rotation *= Quaternion.Euler((Mathf.PerlinNoise(z, 1f) - .5f) * 5f * s, (Mathf.PerlinNoise(2f, z) - .5f) * 5f * s, (Mathf.PerlinNoise(z, 7f) - .5f) * 6f * s);
        }
    }

    // Pilotun başı: ivmeyle yaylanır, dönüşe doğru bakar, fareyle çevrilir, motorla titrer
    private void Iceriden(Transform t, float dt, float hizOrani)
    {
        if (!u.Bot)
        {
            Vector2 f = (Mouse.current != null ? Mouse.current.delta.ReadValue() : Vector2.zero) + Girdi.Yon("Bak") * 1400f * dt; if (f.sqrMagnitude > .5f) { Bak += new Vector2(f.x, f.y) * .09f; bakBekle = 2.2f; } if ((bakBekle -= dt) < 0f) Bak = Vector2.Lerp(Bak, Vector2.zero, dt * 2.4f);
        }
        Bak.x = Mathf.Clamp(Bak.x, -125f, 125f); Bak.y = Mathf.Clamp(Bak.y, -48f, 62f); float k = 1f - Mathf.Exp(-9f * dt); bakYumusakX = Mathf.Lerp(bakYumusakX, Bak.x, k); bakYumusakY = Mathf.Lerp(bakYumusakY, Bak.y, k);
        // Gövdedeki ivme başı ters yöne iter (yay-sönüm); 4 g'de baş omuzlara çöker
        Vector3 v = u.HizVektoru; if (dt > .0001f) ivme = Vector3.Lerp(ivme, Vector3.ClampMagnitude((v - oncekiHiz) / dt, 45f), dt * 7f); oncekiHiz = v; Vector3 yerel = t.InverseTransformDirection(ivme); float g = Mathf.Clamp(u.YukKatsayisi - 1f, -1.4f, 4.5f);
        Vector3 hedef = new Vector3(Mathf.Clamp(-yerel.x * .0022f, -.045f, .045f), Mathf.Clamp(-g * .012f, -.05f, .02f), Mathf.Clamp(-yerel.z * .004f, -.05f, .05f)); basHiz += new Vector3(Random.Range(-.05f, .05f), Random.Range(-.03f, .09f), -.22f) * tepme * Kayit.Veri.sarsinti; tepme = 0f; basHiz += ((hedef - bas) * 70f - basHiz * 11f) * Mathf.Min(dt, .033f); bas += basHiz * Mathf.Min(dt, .033f);
        float sars = Kayit.Veri.sarsinti, dev = kokpit.Devir, yer = u.Durum == UcusKontrol.Faz.Yerde ? Mathf.Clamp01(u.Hiz / 14f) * 1.8f : 0f; float n = Time.time;
        Vector3 titre = new Vector3(Mathf.PerlinNoise(n * 23f, 0f) - .5f, Mathf.PerlinNoise(0f, n * 27f) - .5f, 0f) * .0042f * (.35f + dev + yer + Hava.Calkanti * 1.6f) * sars;
        // Yana bakınca baş o yana uzanır: kanopi çerçevesinin arkasını görürsün
        Vector3 uzan = new Vector3(Mathf.Sin(bakYumusakX * Mathf.Deg2Rad) * .075f, 0f, -Mathf.Abs(Mathf.Sin(bakYumusakX * .5f * Mathf.Deg2Rad)) * .03f);
        yatikBas = Mathf.Lerp(yatikBas, Mathf.Clamp(u.YatisDerece, -70f, 70f), dt * 3f); float donusBak = -yatikBas * .13f;
        transform.SetPositionAndRotation(model.TransformPoint(kokpit.Goz + bas + titre + uzan), t.rotation * Quaternion.Euler(0f, 0f, -yatikBas * .07f) * Quaternion.Euler(0f, bakYumusakX + donusBak, 0f) * Quaternion.Euler(8.5f - bakYumusakY - Mathf.Clamp(g, 0f, 4f) * -1.1f, 0f, 0f));
        bool yakin = !u.Bot && Girdi.Basili("Yakinlas"); yakinlas = Mathf.Lerp(yakinlas, yakin ? 1f : 0f, dt * 7f);   // Z: gözünü kısıp saate ya da ufka odaklan
        kam.fieldOfView = Mathf.Lerp(Mathf.Lerp(66f, 71f, hizOrani), 30f, yakinlas); kam.nearClipPlane = .05f;
    }
}
