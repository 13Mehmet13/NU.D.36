using System.Collections.Generic;
using UnityEngine;

public class MuhimmatMevzii : MonoBehaviour
{
    public Saglik Can;
    public static MuhimmatMevzii Kur(Vector3 yer)
    {
        var g = new GameObject("MuhimmatMevzii") { layer = Katman.Hedef }; g.transform.position = yer; var m = g.AddComponent<MuhimmatMevzii>(); m.Can = g.AddComponent<Saglik>(); m.Can.Ayarla(110f, 0f);
        Material s = Resources.Load<Material>("Malzeme/kamuflaj2"), v = Resources.Load<Material>("Malzeme/pas"); var r = new System.Random((int)yer.x);
        for (int i = 0; i < 26; i++)
        {
            bool varil = i % 3 == 0; var k = GameObject.CreatePrimitive(varil ? PrimitiveType.Cylinder : PrimitiveType.Cube); k.layer = Katman.Hedef; k.transform.SetParent(g.transform, false);
            float x = (i % 6 - 2.5f) * 3.1f, z = (i / 6 - 1.8f) * 3.4f; k.transform.localPosition = new Vector3(x, varil ? 1.2f : 1f + (i % 4 == 0 ? 2f : 0f), z); k.transform.localScale = varil ? new Vector3(1.5f, 1.2f, 1.5f) : new Vector3(2.6f, 2f, 2f);
            k.transform.localRotation = Quaternion.Euler(0f, r.Next(-12, 12), 0f); k.GetComponent<Renderer>().sharedMaterial = varil ? v : s;
        }
        for (int i = 0; i < 40; i++)
        {
            float a = i * Mathf.PI / 20f; if (i > 17 && i < 22) continue; var t = GameObject.CreatePrimitive(PrimitiveType.Capsule); t.layer = Katman.Hedef; t.transform.SetParent(g.transform, false);
            t.transform.localPosition = new Vector3(Mathf.Cos(a) * 16f, .7f, Mathf.Sin(a) * 16f); t.transform.localRotation = Quaternion.Euler(0f, -a * Mathf.Rad2Deg, 0f) * Quaternion.Euler(90f, 0f, 0f); t.transform.localScale = new Vector3(1.6f, 1.45f, 1.5f); t.GetComponent<Renderer>().sharedMaterial = Resources.Load<Material>("Malzeme/siva");
        }
        m.Can.Oldu += m.Patla; return m;
    }
    void Patla()
    {
        Patlama.Yarat(transform.position + Vector3.up * 2f, 46f, 0f, 0); TakipKamerasi.Sars(.5f);
        foreach (Transform c in transform)
        {
            if (Random.value < .45f) { c.gameObject.SetActive(false); continue; }        // kalanlar savrulur: dinamik gövde
            var rb = c.gameObject.AddComponent<Rigidbody>(); rb.mass = 40f; rb.AddExplosionForce(1500f, transform.position, 30f, 3f, ForceMode.Impulse); Destroy(c.gameObject, 14f);
        }
        InvokeRepeating("Tut", 0f, .28f);
    }
    void Tut() { Efekt.Duman(transform.position + Vector3.up * 2f, new Vector3(2f, 8f, 0f), 7f, 8f, 1f, .6f); }
}
