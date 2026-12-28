using UnityEditor;
using UnityEngine;

// IMGUI doğrusal renk uzayında renkleri bir kez fazladan açar. Assets/UI görselleri içe aktarılırken
// ters eğriden geçer; böylece ekranda dosyadaki renkleriyle görünürler. Özgün PNG dosyaları değişmez.
public class DonemRenk : AssetPostprocessor
{
    public override uint GetVersion() { return 2; }
    void OnPostprocessTexture(Texture2D t)
    {
        if (!assetPath.StartsWith("Assets/UI/")) return;
        for (int m = 0; m < t.mipmapCount; m++) { var p = t.GetPixels(m); for (int i = 0; i < p.Length; i++) { Color c = p[i]; p[i] = new Color(Mathf.GammaToLinearSpace(c.r), Mathf.GammaToLinearSpace(c.g), Mathf.GammaToLinearSpace(c.b), c.a); } t.SetPixels(p, m); }
    }
}
