using UnityEngine;
using UnityEngine.InputSystem;

// 3. hafta: PlayerInput bileşeninin "Send Messages" mesajlarını uçuş kumandasına çevirir.
// Actions: Ucus, Default Map: Ucus. Mesaj adı eylem adından gelir: Yunuslama -> OnYunuslama.
[RequireComponent(typeof(UcusKontrol))]
[DefaultExecutionOrder(-60)]
public class PilotGirdisi : MonoBehaviour
{
    private UcusKontrol ucus; private float yunuslama, yatis, sapma, gaz; public bool Kapali; public int MesajSayisi { get; private set; }

    // PlayerInput etkinleşmeden önce eylem dosyası bağlanmalıdır; bu yüzden nesne kapalıyken eklenir
    public static PilotGirdisi Ekle(GameObject g)
    {
        bool acik = g.activeSelf; g.SetActive(false); var p = g.AddComponent<PlayerInput>(); var a = Instantiate(Resources.Load<InputActionAsset>("Ucus")); string t = Girdi.TusKaydi; if (!string.IsNullOrEmpty(t)) a.LoadBindingOverridesFromJson(t);
        p.actions = a; p.defaultActionMap = "Ucus"; p.notificationBehavior = PlayerNotifications.SendMessages; var k = g.AddComponent<PilotGirdisi>(); g.SetActive(acik); return k;
    }
    private void Awake() { ucus = GetComponent<UcusKontrol>(); ucus.Bot = true; }            // kumandayı bu bileşen verir
    private void OnYunuslama(InputValue v) { yunuslama = Girdi.Suz(v.Get<float>()); MesajSayisi++; }
    private void OnYatis(InputValue v) { yatis = Girdi.Suz(v.Get<float>()); MesajSayisi++; }
    private void OnSapma(InputValue v) { sapma = Girdi.Suz(v.Get<float>()); MesajSayisi++; }
    private void OnGaz(InputValue v) { gaz = Girdi.Suz(v.Get<float>()); MesajSayisi++; }
    private void Update() { if (!Kapali) ucus.GirdiVer(yunuslama, yatis, sapma, gaz); }
}
