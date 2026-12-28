using UnityEngine;

// 4. haftanın on arayüz görselinin adresi. Görseller Assets/UI klasöründe durur, bu dosya onları oyuna bağlar.
public class DonemGorselleri : ScriptableObject
{
    public Texture2D cerceve, hiz, yukseklik, ibre, yuva, topuz, pusula, isaretler, dugmeler, tablo, arkaplan;
    static DonemGorselleri ben;
    public static DonemGorselleri Al { get { if (ben == null) ben = Resources.Load<DonemGorselleri>("DonemGorselleri"); return ben; } }
}
