using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

// Görüntü kalitesi. Seçilen piksel bütçesine göre çizim ölçeğini kurar; kare uzarsa ölçeği basamak basamak düşürür.
public class Goruntu : MonoBehaviour
{
    public static readonly string[] Adlar = { "akıcı", "dengeli", "en yüksek" };
    static readonly float[] butce = { 1.15e6f, 2.0e6f, 4.4e6f };
    static UniversalRenderPipelineAsset boru; static Goruntu ben; float toplam, bekle; int sayi, uygulanan = -1; Vector2Int boyut;
    public static float Olcek { get { return boru ? boru.renderScale : 1f; } }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Baslat()
    {
        var a = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset; if (a == null || ben != null) return;
        boru = Instantiate(a); QualitySettings.renderPipeline = boru; ben = new GameObject("Goruntu").AddComponent<Goruntu>(); DontDestroyOnLoad(ben.gameObject); ben.Uygula();     // projedeki ayar dosyası değişmez
    }
    static int Secili { get { string a = Oyun.Arguman("-kalite"); int k; return a != null && int.TryParse(a, out k) ? Mathf.Clamp(k, 0, 2) : Mathf.Clamp(Kayit.Veri.kalite, 0, 2); } }
    void Uygula()
    {
        uygulanan = Secili; boyut = new Vector2Int(Screen.width, Screen.height); boru.upscalingFilter = UpscalingFilterSelection.FSR; boru.renderScale = Mathf.Clamp(Mathf.Sqrt(butce[uygulanan] / Mathf.Max(1f, boyut.x * (float)boyut.y)), .5f, 1f);
        boru.msaaSampleCount = uygulanan == 2 ? 4 : 2; boru.shadowDistance = uygulanan == 0 ? 240f : uygulanan == 1 ? 330f : 420f; toplam = 0f; sayi = 0; bekle = 4f;
    }
    bool denendi;
    void Update()
    {
        if (!denendi && Oyun.Arguman("-kapat") != null && Time.timeSinceLevelLoad > 2f)
        {   // yalnız hız ölçümü: verilen kalemi kapatıp farkına bakılır
            denendi = true; string q = Oyun.Arguman("-kapat"); if (q.Contains("golge")) boru.shadowDistance = 0f; if (q.Contains("msaa")) boru.msaaSampleCount = 1; if (q.Contains("arazi")) foreach (var r in FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None)) if (r.gameObject.layer == Katman.Arazi) r.enabled = false; if (q.Contains("agac")) { Dunya.Ben.enabled = false; GameObject.Find("UzakOrman").SetActive(false); } if (q.Contains("arayuz")) FindFirstObjectByType<UcusHUD>().enabled = false; if (q.Contains("son")) Camera.main.GetUniversalAdditionalCameraData().renderPostProcessing = false;
        }
        if (uygulanan != Secili || boyut.x != Screen.width || boyut.y != Screen.height) Uygula();
        if (uygulanan == 2) return; if (Time.timeSinceLevelLoad < 3f || !Application.isFocused && !Oyun.TestModu) { toplam = 0f; sayi = 0; return; }
        toplam += Time.unscaledDeltaTime; sayi++; if (toplam < 1.5f) return;
        float ms = toplam / sayi * 1000f; toplam = 0f; sayi = 0; if (Oyun.Arguman("-video") == null && ms > 17.4f && boru.renderScale > .52f) boru.renderScale = Mathf.Max(.5f, boru.renderScale - .08f);
    }
}
