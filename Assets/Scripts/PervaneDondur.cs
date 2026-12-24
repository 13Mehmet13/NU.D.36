using UnityEngine;

// Pervaneyi kendi ekseninde döndürür. Hızlanınca palalar yerine yarı saydam disk görünür (hareket bulanıklığı).
public class PervaneDondur : MonoBehaviour
{
    [SerializeField] private float donusHizi = 1200f;                     // derece / saniye
    [SerializeField] private Vector3 donusEkseni = Vector3.forward;
    public float Hedef = 1f;                                              // 0..1 devir
    private float devir; private Renderer pala; private Renderer disk; private MaterialPropertyBlock blok;

    public static PervaneDondur Bagla(Transform model, float y, float z, float cap)
    {
        var p = model.Find("Pervane"); if (p == null) return null;
        var b = p.gameObject.AddComponent<PervaneDondur>(); b.pala = p.GetComponent<Renderer>();
        var d = GameObject.CreatePrimitive(PrimitiveType.Quad); Destroy(d.GetComponent<Collider>()); d.name = "PervaneDiski";
        d.transform.SetParent(model, false); d.transform.localPosition = new Vector3(0f, y, z); d.transform.localScale = Vector3.one * cap * 1.04f;
        b.disk = d.GetComponent<Renderer>(); b.disk.sharedMaterial = Resources.Load<Material>("Malzeme/PervaneDiski"); b.disk.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        return b;
    }
    private void Update()
    {
        devir = Mathf.MoveTowards(devir, Hedef, Time.deltaTime * .45f);
        // Time.deltaTime ile dönüş kare hızından bağımsız olur
        transform.Rotate(donusEkseni, donusHizi * devir * Time.deltaTime, Space.Self);
        if (disk == null) return;
        bool hizli = devir > .32f; disk.enabled = hizli; pala.enabled = !hizli || Time.frameCount % 3 == 0 && devir < .5f;
        if (hizli) disk.transform.Rotate(0f, 0f, 97f * Time.deltaTime, Space.Self);
    }
}
