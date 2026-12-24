using System;
using UnityEngine;

// Yalnızca canı tutar ve değiştiğinde haber verir. Kimin dinlediğini bilmez.
public class Saglik : MonoBehaviour
{
    [SerializeField] private float enCokCan = 100f;
    [Tooltip("Zırh: mermi hasarının geçen oranı (tankta 0: yalnız bombayla susar)")]
    [SerializeField] private float mermiOrani = 1f;
    public float Can { get; private set; }
    public float EnCok { get { return enCokCan; } }
    public float Oran { get { return Can / enCokCan; } }
    public bool Olu { get { return Can <= 0f; } }
    public event Action<float> CanDegisti;          // kaybedilen miktar
    public event Action Oldu;

    void Awake() { Can = enCokCan; }
    public void Ayarla(float can, float mermi = 1f) { enCokCan = Can = can; mermiOrani = mermi; }
    public void Doldur() { Can = enCokCan; }
    public void Vur(float miktar, bool mermiyle = false)
    {
        if (Can <= 0f || !enabled) return;
        if (mermiyle) miktar *= mermiOrani;
        if (miktar <= 0f) return;
        Can = Mathf.Max(0f, Can - miktar);
        if (CanDegisti != null) CanDegisti(miktar);
        if (Can <= 0f && Oldu != null) Oldu();
    }
}
