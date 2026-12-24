using System.Collections.Generic;
using UnityEngine;

// Bomba bölümlerinde ortak: ikmal ve bırakma penceresi
public abstract class BombaBolumu : BolumYoneticisi
{
    public int IkmalSayisi { get; protected set; } float ikmalBekle;
    protected bool IkmalDene(float ekSure)
    {
        ikmalBekle -= Time.deltaTime;
        if (ikmalBekle > 0f || Silah.Bombalar >= Silah.BombaKapasite || !UsBolgesinde() || ucak.Yukseklik > 180f) return false;   // yük doluysa ikmal yok
        Silah.Ikmal(); KalanSure += ekSure; IkmalSayisi++; ikmalBekle = 5f; Ses.Cal("tik", 1f); Duyur("İkmal: 2 bomba" + (ekSure > 0f ? ", +" + ekSure + " saniye" : "")); OlayKaydi.Yaz("ikmal"); return true;
    }
}
