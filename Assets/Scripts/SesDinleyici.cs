using System.Collections.Generic;
using UnityEngine;

// Dört hunili ses dinleyici: uçağın bulunduğu yeri değil, sesin yola çıktığı andaki yerini duyar.
public class SesDinleyici : MonoBehaviour
{
    private struct Kayitli { public float t; public Vector3 k; }

    [SerializeField] private float sesHizi = 343f;               // m/s
    [SerializeField] private float duymaMenzili = 1000f;
    [SerializeField] private float sessizlikEsigi = 0.12f;       // gazı kesen uçak duyulmaz
    private readonly Queue<Kayitli> gecmis = new Queue<Kayitli>();
    private Saglik saglik;

    public bool Duyuyor { get; private set; }
    public float Gecikme { get; private set; }
    public float Sapma { get; private set; }
    public Vector3 DuyulanKonum { get; private set; }

    private void Start() { saglik = GetComponent<Saglik>(); }

    private void Update()
    {
        var u = Oyun.Ucak;
        if (u == null || saglik != null && saglik.Olu) { Duyuyor = false; return; }
        Vector3 simdi = u.transform.position;
        gecmis.Enqueue(new Kayitli { t = Time.time, k = simdi });
        float uzaklik = Vector3.Distance(transform.position, simdi);
        Gecikme = uzaklik / sesHizi;
        while (gecmis.Count > 1 && gecmis.Peek().t < Time.time - Gecikme) DuyulanKonum = gecmis.Dequeue().k;
        Sapma = Vector3.Distance(DuyulanKonum, simdi);
        Duyuyor = u.GazOrani >= sessizlikEsigi && uzaklik < duymaMenzili;
        if (Duyuyor)
        {
            Vector3 y = DuyulanKonum - transform.position; y.y = 0f;
            transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(y), 40f * Time.deltaTime);
        }
    }

    private void OnDrawGizmos()
    {
        if (!Duyuyor || Oyun.Ucak == null) return;
        Gizmos.color = Color.blue; Gizmos.DrawLine(transform.position, DuyulanKonum);
        Gizmos.color = Color.red; Gizmos.DrawLine(transform.position, Oyun.Ucak.transform.position);
    }
}
