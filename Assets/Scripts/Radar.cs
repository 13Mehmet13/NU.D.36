using UnityEngine;

// Hedef görüş konisinin içinde mi, arada dağ ya da kaya var mı?
public class Radar : MonoBehaviour
{
    [SerializeField] private float yarimAci = 35f;       // koninin yarı açısı, derece
    [SerializeField] private float menzil = 900f;
    [Tooltip("Görüşü KESEN katmanlar: Arazi ve Yapi. Hedefin katmanını KOYMA.")]
    [SerializeField] private LayerMask engelKatmani = Katman.Engel;
    [SerializeField] private float gozYuksekligi = 3f;

    public Transform Hedef;
    public bool Goruyor { get; private set; }
    public bool EngelVar { get; private set; }
    public float YanTaraf { get; private set; }          // artı: hedef sağda
    public float Menzil { get { return menzil; } }
    private float sayac;

    public void Ayarla(float aci, float uzak, float goz) { yarimAci = aci; menzil = uzak; gozYuksekligi = goz; }

    private void Update()
    {
        // Görüş denetimi saniyede 10 kez: oyuncu farkı görmez, ışın sayısı altıda bire iner
        if ((sayac -= Time.deltaTime) > 0f) return;
        sayac = 0.1f;
        Bak(transform.forward);
    }

    public void Bak(Vector3 ileri)
    {
        Goruyor = EngelVar = false;
        if (Hedef == null) return;
        Vector3 goz = transform.position + Vector3.up * gozYuksekligi;
        Vector3 fark = Hedef.position - goz;
        float uzaklik = fark.magnitude;
        Vector3 yon = fark / Mathf.Max(uzaklik, 0.01f);
        // İç çarpım: 1 tam önümde, 0 yanımda, negatif arkamda. Dış çarpım: hangi yanda?
        Goruyor = Vector3.Dot(ileri, yon) > Mathf.Cos(yarimAci * Mathf.Deg2Rad) && uzaklik < menzil;
        YanTaraf = Vector3.Cross(ileri, yon).y;
        if (!Goruyor) return;
        EngelVar = Physics.Raycast(goz, yon, uzaklik, engelKatmani, QueryTriggerInteraction.Ignore);
        if (EngelVar) Goruyor = false;
    }

    private void OnDrawGizmos()
    {
        Vector3 goz = transform.position + Vector3.up * gozYuksekligi;
        Gizmos.color = Color.cyan;
        Gizmos.DrawRay(goz, transform.forward * 30f);
        // Görüş konisinin iki kenarı: ileri yönü yarı açı kadar iki yana döndür (2. hafta bonusu)
        if (yarimAci < 90f) foreach (int y in new[] { -1, 1 }) { Vector3 kenar = Quaternion.AngleAxis(yarimAci * y, transform.up) * transform.forward * menzil; Gizmos.DrawRay(goz, kenar); }
        if (Hedef == null) return;
        // yeşil: görüyor · sarı: koni içinde ama ENGEL var · kırmızı: koni dışında
        Gizmos.color = Goruyor ? Color.green : EngelVar ? Color.yellow : Color.red;
        Gizmos.DrawLine(goz, Hedef.position);
    }
}
