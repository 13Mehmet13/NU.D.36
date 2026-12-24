using UnityEngine;

// Üstünden geçilince bir kez fotoğraflanır. Yere dik sütun: hangi irtifadan geçersen geç çalışır.
public class KesifHedefi : MonoBehaviour
{
    public int Puan = 100; public bool YanHedef; public bool Alindi { get; private set; }
    public static event System.Action<KesifHedefi> Fotograflandi;
    public static KesifHedefi Kur(Vector3 yer, bool yan)
    {
        var g = new GameObject(yan ? "HedefYan" : "Hedef") { layer = Katman.Mermi }; g.transform.position = yer;
        var k = g.AddComponent<BoxCollider>(); k.isTrigger = true; k.size = new Vector3(yan ? 44f : 60f, 180f, yan ? 44f : 60f); k.center = Vector3.up * 90f;
        var h = g.AddComponent<KesifHedefi>(); h.YanHedef = yan; h.Puan = yan ? 25 : 100; return h;
    }
    private void OnTriggerEnter(Collider other)
    {
        if (Alindi || other.GetComponentInParent<UcusKontrol>() == null) return;        // yalnızca oyuncu
        Alindi = true; Ses.Cal("deklansor", 1f); if (Fotograflandi != null) Fotograflandi(this);
    }
}
