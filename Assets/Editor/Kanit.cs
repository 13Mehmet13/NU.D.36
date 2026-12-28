using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Belge görüntüleri için: Hafta 2'nin Gizmos çizgileri ve Bölüm 5'in profilleyici penceresi.
// Unity penceresi açıkken çalışır: -executeMethod Kanit.Gizmos | Kanit.Profil -kayit <dosya.raw>
[InitializeOnLoad]
public static class Kanit
{
    static Kanit() { EditorApplication.update += Adim; }
    static string Arg(string a) { var l = System.Environment.GetCommandLineArgs(); int i = System.Array.IndexOf(l, a); return i > 0 && i + 1 < l.Length ? l[i + 1] : null; }
    public static void Gizmos()
    {
        EditorSceneManager.OpenScene("Assets/Scenes/Hafta2.unity"); SessionState.SetInt("kanit", 1); EditorApplication.isPlaying = true;
    }
    /// Karenin en pahalı işleri; pencereyi de ağaç görünümüne alır (iç üye olduğu için yansıma ile).
    static string Hiyerarsi(ProfilerWindow w, int kare)
    {
        var o = new System.Text.StringBuilder();
        const System.Reflection.BindingFlags B = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic;
        try
        {
            object m = null; foreach (var f in typeof(ProfilerWindow).GetFields(B)) if (f.GetValue(w) is System.Collections.IEnumerable l && !(l is string)) foreach (var x in l) if (x != null && x.GetType().Name == "CPUProfilerModule") m = x;
            for (var t = m == null ? null : m.GetType(); t != null; t = t.BaseType) { var v = t.GetField("m_ViewType", B); if (v != null) { v.SetValue(m, System.Enum.Parse(v.FieldType, "Hierarchy")); o.Append("\ngorunum tamam"); break; } }
        }
        catch (System.Exception e) { o.Append("\ngorunum " + e.Message); }
        // ağacı açmak için en pahalı işi seçer
        try
        {
            int ham = -1; string ad = "WaitForLastPresentation"; ulong is_ = 0; string grup = "", dizi = "";
            using (var r = UnityEditorInternal.ProfilerDriver.GetRawFrameDataView(kare, 0)) { is_ = r.threadId; grup = r.threadGroupName; dizi = r.threadName; for (int n = 0; n < r.sampleCount && ham < 0; n++) if (r.GetSampleName(n) == ad) ham = n; }
            var c = w.GetFrameTimeViewSampleSelectionController(ProfilerWindow.cpuModuleIdentifier); o.Append("\nsecim " + c.SetSelection(new UnityEditor.Profiling.ProfilerTimeSampleSelection(kare, grup, dizi, is_, ham, ad)));
        }
        catch (System.Exception e) { o.Append("\nsecim " + e.Message); }
        using (var v = UnityEditorInternal.ProfilerDriver.GetHierarchyFrameDataView(kare, 0, UnityEditor.Profiling.HierarchyFrameDataView.ViewModes.MergeSamplesWithTheSameName, UnityEditor.Profiling.HierarchyFrameDataView.columnTotalTime, false))
        {
            var c = new System.Collections.Generic.List<int>(); var kuyruk = new System.Collections.Generic.List<int> { v.GetRootItemID() };
            for (int n = 0; n < kuyruk.Count && n < 400; n++)
            {
                v.GetItemChildren(kuyruk[n], c);
                foreach (int k in c) { float ms = v.GetItemColumnDataAsFloat(k, UnityEditor.Profiling.HierarchyFrameDataView.columnTotalTime); if (ms < .3f) continue; kuyruk.Add(k); o.Append("\n" + v.GetItemDepth(k) + " " + v.GetItemName(k) + " " + ms.ToString("0.00") + " / " + v.GetItemColumnDataAsFloat(k, UnityEditor.Profiling.HierarchyFrameDataView.columnSelfTime).ToString("0.00")); }
            }
        }
        return o.ToString();
    }
    public static void Profil()
    {
        var w = EditorWindow.GetWindow<ProfilerWindow>(); w.position = new Rect(60f, 60f, 1060f, 700f);
        UnityEditorInternal.ProfilerDriver.LoadProfile(Arg("-kayit"), false); SessionState.SetInt("kanit", 2); bas = EditorApplication.timeSinceStartup;
    }
    // Gri kutu sahnesini yukarıdan çeker: -executeMethod Kanit.GriKutu -cikti <dosya.png>
    public static void GriKutu()
    {
        EditorSceneManager.OpenScene("Assets/Scenes/Bolum3_GriKutu.unity"); var c = Camera.main;
        var b = (UnityEngine.Rendering.Universal.UniversalRenderPipelineAsset)UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline; float eski = b.renderScale; b.renderScale = 1f; var t = new RenderTexture(1920, 1080, 24); c.targetTexture = t; c.Render(); c.Render(); RenderTexture.active = t; var r = new Texture2D(1920, 1080, TextureFormat.RGB24, false); r.ReadPixels(new Rect(0, 0, 1920, 1080), 0, 0); r.Apply(); File.WriteAllBytes(Arg("-cikti"), r.EncodeToPNG()); b.renderScale = eski;
    }
    static double bas;
    static void Adim()
    {
        int k = SessionState.GetInt("kanit", 0); if (k == 0) return;
        if (k == 1 && EditorApplication.isPlaying && Time.timeSinceLevelLoad > 2f)
        {
            var r = Object.FindFirstObjectByType<Radar>(); var h = Object.FindFirstObjectByType<HedefeGit>(); if (r == null || h == null) return;
            var sv = SceneView.lastActiveSceneView ?? EditorWindow.GetWindow<SceneView>(); sv.drawGizmos = true; sv.sceneLighting = true; sv.Focus();
            Vector3 o = (r.transform.position + h.transform.position) * .5f; sv.LookAtDirect(o, Quaternion.Euler(34f, 24f, 0f), 125f); sv.Repaint();
            string s = r.Goruyor ? "yesil" : r.EngelVar ? "sari" : "kirmizi"; File.WriteAllText(Arg("-durum"), s + " " + Time.timeSinceLevelLoad.ToString("0.0"));
        }
        if (k == 2 && EditorApplication.timeSinceStartup - bas > 5f)
        {
            int en = UnityEditorInternal.ProfilerDriver.firstFrameIndex + 10;   // ilk kareler profilleyicinin kendi açılışı
            float enUzun = 0f; double top = 0; int say = 0;
            for (int f = en; f <= UnityEditorInternal.ProfilerDriver.lastFrameIndex; f++) using (var v = UnityEditorInternal.ProfilerDriver.GetRawFrameDataView(f, 0)) { if (!v.valid) continue; top += v.frameTimeMs; say++; if (v.frameTimeMs > enUzun) { enUzun = v.frameTimeMs; en = f; } }
            var w = EditorWindow.GetWindow<ProfilerWindow>(); w.selectedFrameIndex = en; string is_ = Hiyerarsi(w, en); w.Repaint(); SessionState.SetInt("kanit", 3);
            File.WriteAllText(Arg("-durum"), "kare " + say + " ort " + (top / System.Math.Max(1, say)).ToString("0.00") + " en_uzun " + enUzun.ToString("0.00") + is_);
        }
    }
}
