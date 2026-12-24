using UnityEngine;

// Denize düşen gövde önce sallanır, sonra burnu üstünde batar.
public class Batan : MonoBehaviour
{
    float t, kopuk;
    void Update()
    {
        if (Oyun.Durdu) return; t += Time.deltaTime; transform.position += Vector3.down * Time.deltaTime * Mathf.Lerp(0f, 1.1f, Mathf.InverseLerp(.8f, 5f, t)); transform.Rotate(5f * Time.deltaTime, 0f, 3f * Time.deltaTime, Space.Self);
        if (t < 7f && (kopuk -= Time.deltaTime) < 0f) { kopuk = .12f; Vector3 p = transform.position; p.y = .2f; Efekt.Su(p + Random.insideUnitSphere * 1.5f, 1.5f, 2); }
    }
}
