using System.Collections;
using System.IO;
using Unity.Collections;
using UnityEngine;

/// <summary>Oynanış videosu: sabit 30 karede her kareyi JPG, oyunun ses çıkışını WAV olarak yazar.
/// Kare hızı sabitlendiği için ses ile görüntü kaymaz. Yalnız "-video klasör" ile çalışır.</summary>
public class VideoKaydi : MonoBehaviour
{
    const int KareHizi = 30;
    string klasor; int kare; BinaryWriter ses; int ornek;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Kur()
    {
        string k = Oyun.Arguman("-video"); if (k == null) return;
        var g = new GameObject("VideoKaydi"); DontDestroyOnLoad(g); g.AddComponent<VideoKaydi>().klasor = k;
    }

    IEnumerator Start()
    {
        Directory.CreateDirectory(klasor); Time.captureFramerate = KareHizi;
        ses = new BinaryWriter(File.Create(Path.Combine(klasor, "ses.wav"))); Baslik(0); AudioRenderer.Start();
        var son = new WaitForEndOfFrame();
        while (true)
        {
            yield return son;
            var t = ScreenCapture.CaptureScreenshotAsTexture();
            File.WriteAllBytes(Path.Combine(klasor, kare++.ToString("00000") + ".jpg"), t.EncodeToJPG(92)); Destroy(t);
            int n = AudioRenderer.GetSampleCountForCaptureFrame(); if (n <= 0) continue;
            int kanal = AudioSettings.speakerMode == AudioSpeakerMode.Mono ? 1 : 2;
            using (var d = new NativeArray<float>(n * kanal, Allocator.Temp))
                if (AudioRenderer.Render(d)) for (int i = 0; i < d.Length; i++) { ses.Write((short)(Mathf.Clamp(d[i], -1f, 1f) * 32767f)); ornek++; }
        }
    }

    void Baslik(int veri)
    {
        int kanal = AudioSettings.speakerMode == AudioSpeakerMode.Mono ? 1 : 2, hz = AudioSettings.outputSampleRate;
        ses.Seek(0, SeekOrigin.Begin); ses.Write(new[] { 'R', 'I', 'F', 'F' }); ses.Write(36 + veri); ses.Write(new[] { 'W', 'A', 'V', 'E', 'f', 'm', 't', ' ' });
        ses.Write(16); ses.Write((short)1); ses.Write((short)kanal); ses.Write(hz); ses.Write(hz * kanal * 2); ses.Write((short)(kanal * 2)); ses.Write((short)16); ses.Write(new[] { 'd', 'a', 't', 'a' }); ses.Write(veri);
    }

    void OnDestroy() { if (ses == null) return; AudioRenderer.Stop(); ses.Flush(); Baslik(ornek * 2); ses.Dispose(); ses = null; }
}
