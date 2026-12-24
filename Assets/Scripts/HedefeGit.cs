using UnityEngine;

// Hafta 2: uçak sıradaki noktaya yönelir. Dış çarpım dönüş yanını, yatış da dönüşün sertliğini gösterir.
public class HedefeGit : MonoBehaviour
{
    public Transform[] Noktalar;
    [SerializeField] private float hiz = 26f, donusHizi = 34f, varisMesafesi = 18f, enCokYatis = 48f;
    public int Sira { get; private set; } public float Yatis { get; private set; } public float YanTaraf { get; private set; }

    private void Update()
    {
        if (Noktalar == null || Noktalar.Length == 0) return;
        Vector3 fark = Noktalar[Sira].position - transform.position;
        if (fark.magnitude < varisMesafesi) { Sira = (Sira + 1) % Noktalar.Length; return; }
        Vector3 yon = fark.normalized; YanTaraf = Vector3.Cross(transform.forward, yon).y;             // artı: hedef sağda
        Vector3 ileri = Vector3.RotateTowards(transform.forward, yon, donusHizi * Mathf.Deg2Rad * Time.deltaTime, 0f);
        Yatis = Mathf.Lerp(Yatis, -Mathf.Clamp(YanTaraf * 1.6f, -1f, 1f) * enCokYatis, Time.deltaTime * 2.5f);
        transform.rotation = Quaternion.LookRotation(ileri) * Quaternion.Euler(0f, 0f, Yatis);
        transform.position += transform.forward * hiz * Time.deltaTime;
    }
    private void OnDrawGizmos()
    {
        Gizmos.color = Color.cyan; Gizmos.DrawRay(transform.position, transform.forward * 30f);
        if (Noktalar == null || Noktalar.Length == 0) return; Gizmos.color = Color.yellow; Gizmos.DrawLine(transform.position, Noktalar[Sira].position);
        for (int i = 0; i < Noktalar.Length; i++) { Gizmos.DrawWireSphere(Noktalar[i].position, varisMesafesi); Gizmos.DrawLine(Noktalar[i].position, Noktalar[(i + 1) % Noktalar.Length].position); }
    }
}
