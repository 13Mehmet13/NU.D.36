using UnityEngine;

// 3. hafta: sağlık olayının bağımsız dinleyicisi. Saglik bu sınıfı tanımaz; yalnız haber verir.
[RequireComponent(typeof(Saglik))]
public class CanYazisi : MonoBehaviour
{
    private Saglik saglik; public string SonYazi { get; private set; } = "Henüz hasar yok";
    private void OnEnable() { saglik = GetComponent<Saglik>(); saglik.CanDegisti += Degisti; saglik.Oldu += Bitti; }
    private void OnDisable() { saglik.CanDegisti -= Degisti; saglik.Oldu -= Bitti; }        // abonelik bırakılmazsa silinen nesne çağrılır
    private void Degisti(float hasar) { SonYazi = "-" + Mathf.RoundToInt(hasar) + "  kalan " + Mathf.RoundToInt(saglik.Can); Debug.Log("[CAN] " + SonYazi); }
    private void Bitti() { SonYazi = "Can bitti"; Debug.Log("[CAN] bitti"); }
}
