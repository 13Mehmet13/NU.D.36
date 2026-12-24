using System.Collections.Generic;
using UnityEngine;

// Tank: Bölüm 4'te yerinden trene ateş eder; Bölüm 5'te kıyıdan toplanma noktasına kendi yolunu bulur.
[RequireComponent(typeof(Saglik))]
public class Tank : MonoBehaviour
{
    [SerializeField] private float hiz = 6.5f;
    [SerializeField] private float hasar = 1.7f, atisSuresi = 3.6f, menzil = 420f;
    public Tren Hedef;                       // Bölüm 4
    public YolIzgarasi Izgara; public Vector3 Toplanma;   // Bölüm 5
    public bool Vardi { get; private set; }
    public List<Vector3> Yol { get; private set; }
    private Saglik saglik; private Transform kule; private float sayac, duman; private int adim, surum = -1;

    private void Awake()
    {
        saglik = GetComponent<Saglik>(); kule = transform.Find("Kule"); sayac = Random.Range(1f, 3f);
        saglik.Oldu += () =>
        {
            Patlama.Yarat(transform.position + Vector3.up, 12f, 0f, 0);
            if (Izgara != null) Izgara.EngelKoy(transform.position, 13f);       // enkaz yolu kapatır: ötekiler yeniden yol arar
            Oyun.Yonetici.DusmanSustu(gameObject, "tank");
        };
    }

    private void Update()
    {
        if (saglik.Olu)
        {
            if ((duman -= Time.deltaTime) < 0f) { duman = .3f; Efekt.Duman(transform.position + Vector3.up * 2f, new Vector3(2f, 5f, 0f), 3.6f, 6f, 1f, .6f); }
            return;
        }
        if (Izgara != null) { Ilerle(); return; }
        if (Hedef == null || Hedef.Durdu || Hedef.Vardi || Oyun.Yonetici.Bitti) return;
        Vector3 y = Hedef.EnYakinVagon(transform.position) + Vector3.up * 2.4f - kule.position;
        if (y.magnitude > menzil) return;
        Quaternion h = Quaternion.LookRotation(y);
        kule.rotation = Quaternion.RotateTowards(kule.rotation, h, 28f * Time.deltaTime);
        if ((sayac -= Time.deltaTime) > 0f || Quaternion.Angle(kule.rotation, h) > 4f) return;
        sayac = atisSuresi * Random.Range(.85f, 1.2f);
        Vector3 agiz = kule.position + kule.forward * 3.8f + kule.up * .33f;
        Mermi.At(agiz, y.normalized * 300f + Vector3.up * 1.2f, 0f, false, 2f, 4f);
        Efekt.Ates(agiz, 2.2f, 5); Efekt.Duman(agiz, kule.forward * 9f, 2.6f, 2f, .3f, .5f); Efekt.Toz(transform.position, 2.5f, 5);
        Ses.Cal("top", 1f, agiz, .7f);
        Hedef.Vur(hasar * Oyun.Yonetici.Saldirganlik, y.magnitude / 300f);
    }

    private void Ilerle()
    {
        if (Vardi) return;
        if (surum != Izgara.Surum) { surum = Izgara.Surum; Yol = Izgara.Bul(transform.position, Toplanma); adim = 0; }
        if (Yol == null || adim >= Yol.Count) { Vardi = Yol != null; return; }
        Vector3 f = Yol[adim] - transform.position; f.y = 0f;
        if (f.magnitude < 5f) { adim++; return; }
        Vector3 p = transform.position;
        Quaternion yon = Quaternion.LookRotation(f);
        float duz = Quaternion.Angle(Quaternion.Euler(0f, transform.eulerAngles.y, 0f), yon);
        float yaw = Mathf.MoveTowardsAngle(transform.eulerAngles.y, yon.eulerAngles.y, 55f * Time.deltaTime);
        Vector3 ileri = Quaternion.Euler(0f, yaw, 0f) * Vector3.forward;
        p += ileri * hiz * Mathf.Clamp01(1.2f - duz / 60f) * Time.deltaTime;
        float zemin = Dunya.AraziYuksekligi(p.x, p.z);
        p.y = Mathf.MoveTowards(transform.position.y, zemin, 6f * Time.deltaTime);
        Vector3 n = new Vector3(Dunya.AraziYuksekligi(p.x - 2.5f, p.z) - Dunya.AraziYuksekligi(p.x + 2.5f, p.z), 5f, Dunya.AraziYuksekligi(p.x, p.z - 2.5f) - Dunya.AraziYuksekligi(p.x, p.z + 2.5f)).normalized;
        transform.SetPositionAndRotation(p, Quaternion.LookRotation(Vector3.ProjectOnPlane(ileri, n), n));
        if ((duman -= Time.deltaTime) < 0f) { duman = .35f; Efekt.Toz(p - ileri * 3f, 1.3f, 1); }
    }
}
