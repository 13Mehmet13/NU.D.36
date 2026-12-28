using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;

// İçerik boru hattı: içe aktarma ayarları, malzemeler, ön yapımlar, uçak defterleri, sahneler ve derleme.
// Menü: NU.D.36 > Hepsini Kur / Derle. Komut satırı: -executeMethod Kurulum.Hepsi | Kurulum.Derle
public static class Kurulum
{
    const string R = "Assets/Resources/", R4 = "Assets/Bolum4/Resources/", M = R + "Malzeme/";
    // Bölüm 4'ün varlıkları (tren, tank, uçaksavar, avcı) Assets/Bolum4 altındadır; ikisi de Resources sayılır
    static string Yol(string y) { return File.Exists(R4 + y) ? R4 + y : R + y; }
    static string[] Hepsinde(string kalip) { return Directory.GetFiles(R, kalip, SearchOption.AllDirectories).Concat(Directory.Exists(R4) ? Directory.GetFiles(R4, kalip, SearchOption.AllDirectories) : new string[0]).ToArray(); }

    [MenuItem("NU.D.36/Hepsini Kur")]
    public static void Hepsi()
    {
        AssetDatabase.Refresh(); Directory.CreateDirectory(M); Directory.CreateDirectory(R + "Prefab"); Directory.CreateDirectory(R + "Ucaklar");
        Dokular(); Malzemeler(); Modeller(); DonemArayuzu(); OnYapimlar(); Defterler(); Sahneler(); Ayarlar(); AssetDatabase.SaveAssets(); Debug.Log("KURULUM TAMAM");
    }

    static void Dokular()
    {
        foreach (string y in Hepsinde("*.*").Where(f => f.EndsWith(".jpg") || f.EndsWith(".png") || f.EndsWith(".exr") || f.EndsWith(".hdr")))
        {
            var t = AssetImporter.GetAtPath(y.Replace('\\', '/')) as TextureImporter; if (t == null) continue; string ad = Path.GetFileNameWithoutExtension(y); string e = EditorJsonUtility.ToJson(t);
            if (y.EndsWith(".hdr")) { t.textureShape = TextureImporterShape.TextureCube; t.generateCubemap = TextureImporterGenerateCubemap.AutoCubemap; var s = new TextureImporterSettings(); t.ReadTextureSettings(s); s.cubemapConvolution = TextureImporterCubemapConvolution.Specular; s.seamlessCubemap = true; t.SetTextureSettings(s); t.mipmapEnabled = true; t.maxTextureSize = 2048; }
            else if (ad.Contains("normal") || ad.Contains("_nor_")) { t.textureType = TextureImporterType.NormalMap; t.maxTextureSize = 4096; t.anisoLevel = 8; }
            else if (y.Contains("HUD")) { t.mipmapEnabled = true; t.alphaIsTransparency = true; t.wrapMode = ad.Contains("pusula") ? TextureWrapMode.Repeat : TextureWrapMode.Clamp; t.npotScale = TextureImporterNPOTScale.None; }
            else if (y.Contains("Efekt")) { t.alphaIsTransparency = true; t.wrapMode = TextureWrapMode.Clamp; }
            else { t.sRGBTexture = !ad.Contains("maske") && !ad.Contains("rough"); t.anisoLevel = 8; t.maxTextureSize = 4096; if (ad.Contains("dal")) { t.alphaIsTransparency = true; t.mipMapsPreserveCoverage = true; t.alphaTestReferenceValue = .4f; t.wrapMode = TextureWrapMode.Clamp; } }
            if (EditorJsonUtility.ToJson(t) != e) t.SaveAndReimport();
        }
    }

    static Material Al(string ad, string golge)
    {
        var m = AssetDatabase.LoadAssetAtPath<Material>(M + ad + ".mat"); var s = Shader.Find(golge); if (s == null) throw new System.Exception("Shader yok: " + golge);
        if (m == null) { m = new Material(s); AssetDatabase.CreateAsset(m, M + ad + ".mat"); } else if (m.shader != s) m.shader = s; EditorUtility.SetDirty(m); return m;
    }
    // Yedi zemin katmanını tek doku dizisinde toplar: 2K, BC7 sıkıştırma, mip zinciri
    static Texture2DArray Dizi(string tur, bool srgb)
    {
        const string K = "Assets/Editor/AraziKaynak/"; string y = R + "Doku/Arazi_" + tur + ".asset"; Texture2DArray z = null;
        var eski = AssetDatabase.LoadAssetAtPath<Texture2DArray>(y); if (eski != null && File.GetLastWriteTime(y) > File.GetLastWriteTime(K + "0_" + tur + ".jpg")) return eski;
        for (int k = 0; k < 7; k++)
        {
            string p = K + k + "_" + tur + ".jpg"; var i = (TextureImporter)AssetImporter.GetAtPath(p); i.sRGBTexture = srgb; i.isReadable = true; i.mipmapEnabled = true; i.maxTextureSize = 2048; i.SetPlatformTextureSettings(new TextureImporterPlatformSettings { name = "Standalone", overridden = true, maxTextureSize = 2048, format = TextureImporterFormat.BC7 }); i.SaveAndReimport();
            var t = AssetDatabase.LoadAssetAtPath<Texture2D>(p); if (z == null) z = new Texture2DArray(t.width, t.height, 7, t.format, t.mipmapCount > 1, !srgb) { anisoLevel = 8, wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Trilinear, name = "Arazi_" + tur };
            for (int m = 0; m < t.mipmapCount; m++) z.SetPixelData(t.GetPixelData<byte>(m), m, k);
        }
        z.Apply(false, false); AssetDatabase.DeleteAsset(y); AssetDatabase.CreateAsset(z, y); return z;
    }
    // Taranmış çamların oyun ağı ve malzemeleri (Kaynak/agac.py çıktısı)
    static void Agaclar()
    {
        string K = R + "Agac/"; System.Action<string, bool, bool> doku = (ad, srgb, alfa) => { var i = (TextureImporter)AssetImporter.GetAtPath(K + ad + ".png"); i.textureType = TextureImporterType.Default; i.sRGBTexture = srgb; i.alphaIsTransparency = false; i.mipmapEnabled = true; i.mipMapsPreserveCoverage = alfa; i.alphaTestReferenceValue = .42f; i.anisoLevel = 4; i.maxTextureSize = 2048; i.wrapMode = ad.StartsWith("uzak") ? TextureWrapMode.Clamp : TextureWrapMode.Repeat; i.filterMode = FilterMode.Trilinear; i.textureCompression = TextureImporterCompression.CompressedHQ; i.SaveAndReimport(); };
        doku("igne", true, true); doku("kabuk", true, false);
        for (int k = 0; k < 3; k++)
        {
            doku("uzak" + k, true, true); doku("uzak" + k + "_yon", false, false); Mesh ag = new Mesh { name = "agac" + k }; float boy;
            using (var b = new BinaryReader(File.OpenRead("Assets/Editor/AgacKaynak/agac" + k + ".bytes")))
            {
                int n = b.ReadInt32(), t0 = b.ReadInt32(), t1 = b.ReadInt32(); boy = b.ReadSingle(); var v = new Vector3[n]; var no = new Vector3[n]; var u = new Vector2[n]; var c = new Vector2[n];
                for (int i = 0; i < n; i++) v[i] = new Vector3(b.ReadSingle(), b.ReadSingle(), b.ReadSingle()); for (int i = 0; i < n; i++) no[i] = new Vector3(b.ReadSingle(), b.ReadSingle(), b.ReadSingle()); for (int i = 0; i < n; i++) u[i] = new Vector2(b.ReadSingle(), b.ReadSingle()); for (int i = 0; i < n; i++) c[i] = new Vector2(b.ReadSingle(), b.ReadSingle());
                int[] a0 = new int[t0], a1 = new int[t1]; for (int i = 0; i < t0; i++) a0[i] = b.ReadInt32(); for (int i = 0; i < t1; i++) a1[i] = b.ReadInt32();
                ag.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32; ag.vertices = v; ag.normals = no; ag.uv = u; ag.uv2 = c; ag.subMeshCount = 2; ag.SetTriangles(a0, 0); ag.SetTriangles(a1, 1); ag.RecalculateBounds(); MeshUtility.Optimize(ag); MeshUtility.SetMeshCompression(ag, ModelImporterMeshCompression.Low);
            }
            AssetDatabase.DeleteAsset(K + "agac" + k + ".asset"); AssetDatabase.CreateAsset(ag, K + "agac" + k + ".asset"); Debug.Log("AGAC " + k + " " + ag.bounds + " boy " + boy);
            foreach (string tur in new[] { "Kabuk", "Igne", "Uzak" }) { var m = Al("Agac" + tur + k, "NUD36/Agac"); m.enableInstancing = true; m.SetFloat("_Boy", boy); m.SetFloat("_Uzak", tur == "Uzak" ? 1f : 0f); m.SetFloat("_Igne", tur == "Igne" ? 1f : 0f); m.SetTexture("_Renk", D("Agac/" + (tur == "Uzak" ? "uzak" + k : tur == "Igne" ? "igne" : "kabuk") + ".png")); if (tur == "Uzak") m.SetTexture("_Norm", D("Agac/uzak" + k + "_yon.png")); m.renderQueue = tur == "Kabuk" ? 2000 : 2450; }
        }
    }
    static Texture2D D(string y) { return AssetDatabase.LoadAssetAtPath<Texture2D>(Yol(y)); }
    static Material Lit(string ad, Color c, float metal, float puruz, string doku = null, float kare = 1f)
    {
        var m = Al(ad, "Universal Render Pipeline/Lit"); m.SetColor("_BaseColor", c.gamma); m.SetFloat("_Metallic", metal); m.SetFloat("_Smoothness", 1f - puruz); m.enableInstancing = true;
        if (doku != null) { m.SetTexture("_BaseMap", D("Doku/" + doku + "_renk.jpg")); m.SetTexture("_BumpMap", D("Doku/" + doku + "_normal.jpg")); m.EnableKeyword("_NORMALMAP"); m.SetTextureScale("_BaseMap", Vector2.one / kare); }
        return m;
    }
    static void Saydam(Material m, bool ekle)
    {
        m.SetFloat("_Surface", 1f); m.SetFloat("_Blend", ekle ? 2f : 0f); m.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha); m.SetFloat("_DstBlend", (float)(ekle ? UnityEngine.Rendering.BlendMode.One : UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha));
        m.SetFloat("_SrcBlendAlpha", 1f); m.SetFloat("_DstBlendAlpha", (float)(ekle ? UnityEngine.Rendering.BlendMode.One : UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha)); m.SetFloat("_ZWrite", 0f); m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT"); m.SetOverrideTag("RenderType", "Transparent"); m.renderQueue = 3000; m.SetShaderPassEnabled("DepthOnly", false); m.SetShaderPassEnabled("ShadowCaster", false);
    }

    static void Malzemeler()
    {
        Color b = Color.white; Lit("govde_kirmizi", new Color(.34f, .03f, .022f), 0f, .4f); Lit("kanat_krem", new Color(.72f, .66f, .5f), 0f, .55f); Lit("motor_metal", new Color(.23f, .23f, .24f), .9f, .42f); Lit("celik", new Color(.45f, .46f, .48f), .95f, .35f); Lit("pirinc", new Color(.55f, .38f, .14f), 1f, .35f); Lit("lastik", new Color(.012f, .012f, .012f), 0f, .85f); Lit("deri", new Color(.1f, .045f, .02f), 0f, .6f);
        Lit("koyu", new Color(.02f, .02f, .022f), .2f, .6f); Lit("kadran", new Color(.86f, .83f, .72f), 0f, .5f); Lit("kamuflaj", new Color(.12f, .15f, .07f), 0f, .7f); Lit("kamuflaj2", new Color(.42f, .33f, .22f), 0f, .8f, "ahsap", 1.6f); Lit("gri", new Color(.20f, .23f, .25f), .1f, .55f); Lit("gri_koyu", new Color(.08f, .10f, .11f), .2f, .6f); Lit("alt_mavi", new Color(.35f, .48f, .55f), 0f, .55f);
        Lit("pas", new Color(.62f, .5f, .45f), .35f, .75f, "pas", 1.5f); Lit("tas", new Color(.80f, .74f, .66f), 0f, .9f, "tas", 7f); Lit("siva", new Color(.72f, .66f, .54f), 0f, .92f, "kum", 2.2f); Lit("kiremit", new Color(.30f, .07f, .035f), 0f, .8f); Lit("ahsap", new Color(.62f, .5f, .4f), 0f, .7f, "ahsap", 2f); Lit("balast", new Color(.62f, .6f, .57f), 0f, .95f, "cakil", 2.4f);
        var at = Lit("Atki", new Color(.90f, .87f, .79f), 0f, .62f); at.SetFloat("_Cull", 2f); at.doubleSidedGI = false; at.SetTexture("_BumpMap", D("Doku/kum_normal.jpg")); at.EnableKeyword("_NORMALMAP"); at.SetFloat("_BumpScale", .35f);
        var vm = Lit("VektorMermi", new Color(1f, .45f, .10f), 0f, .4f); vm.EnableKeyword("_EMISSION"); vm.SetColor("_EmissionColor", new Color(5f, 1.6f, .3f)); vm.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
        var i = Lit("isik", new Color(1f, .92f, .65f), 0f, .3f); i.EnableKeyword("_EMISSION"); i.SetColor("_EmissionColor", new Color(4f, 3.1f, 1.7f)); i.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
        var cam = Lit("cam", new Color(.55f, .66f, .70f, .16f), 0f, .04f); Saydam(cam, false); cam.SetColor("_BaseColor", new Color(.62f, .72f, .75f, .05f)); cam.SetFloat("_Cull", 0f); cam.SetFloat("_BlendModePreserveSpecular", 1f); cam.SetFloat("_SrcBlend", 1f); cam.EnableKeyword("_ALPHAPREMULTIPLY_ON");
        var kd = Lit("Kadran", Color.white, 0f, .55f); kd.EnableKeyword("_EMISSION"); kd.SetFloat("_Cull", 0f); kd.SetColor("_EmissionColor", Color.white * .1f); kd.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
        var kc = Lit("KadranCam", new Color(.7f, .8f, .85f, .04f), 0f, .03f); Saydam(kc, false); kc.SetColor("_BaseColor", new Color(.7f, .8f, .85f, .025f)); kc.SetFloat("_Cull", 0f); kc.SetFloat("_BlendModePreserveSpecular", 1f); kc.SetFloat("_SrcBlend", 1f); kc.EnableKeyword("_ALPHAPREMULTIPLY_ON");
        var a1 = Al("Arazi", "NUD36/Arazi"); a1.SetTexture("_Renkler", Dizi("renk", true)); a1.SetTexture("_Normaller", Dizi("normal", false)); a1.SetTexture("_Maskeler", Dizi("maske", false));
        Agaclar(); Al("Su", "NUD36/Su"); Al("Gok", "NUD36/Gok").SetColor("_Tint", new Color(.5f, .5f, .5f, .5f)); Al("Huzme", "NUD36/Huzme").SetColor("_Renk", new Color(.36f, .35f, .30f));
        var ci = Lit("camIc", new Color(.62f, .72f, .75f, .02f), 0f, .10f); Saydam(ci, false); ci.SetColor("_BaseColor", new Color(.70f, .78f, .80f, .022f)); ci.SetFloat("_Cull", 0f); ci.SetFloat("_EnvironmentReflections", 0f); ci.EnableKeyword("_ENVIRONMENTREFLECTIONS_OFF");
        var bl = Al("P_Bulut", "Universal Render Pipeline/Particles/Unlit"); Saydam(bl, false); bl.SetTexture("_BaseMap", D("Efekt/bulut.png")); bl.SetColor("_BaseColor", b); bl.SetFloat("_Cull", 0f); bl.SetFloat("_SoftParticlesEnabled", 1f); bl.EnableKeyword("_SOFTPARTICLES_ON"); bl.SetVector("_SoftParticleFadeParams", new Vector4(0f, .03f, 0f, 0f)); bl.SetFloat("_CameraFadingEnabled", 1f); bl.EnableKeyword("_FADING_ON"); bl.SetFloat("_CameraNearFadeDistance", 4f); bl.SetFloat("_CameraFarFadeDistance", 70f); bl.SetVector("_CameraFadeParams", new Vector4(4f, 1f / 66f, 0f, 0f));
        foreach (string ad in new[] { "P_Duman", "P_Ates" })
        {
            var p = Al(ad, "Universal Render Pipeline/Particles/Unlit"); Saydam(p, ad == "P_Ates"); p.SetTexture("_BaseMap", D(ad == "P_Ates" ? "Efekt/ates.png" : "Efekt/duman.png")); p.SetColor("_BaseColor", ad == "P_Ates" ? new Color(2.6f, 2.2f, 1.9f, 1f) : b); p.SetFloat("_Cull", 0f);
            p.SetFloat("_SoftParticlesEnabled", 1f); p.EnableKeyword("_SOFTPARTICLES_ON"); p.SetVector("_SoftParticleFadeParams", new Vector4(0f, ad == "P_Ates" ? .8f : .35f, 0f, 0f));
        }
        foreach (string ad in new[] { "IzBiz", "IzDusman", "PervaneDiski", "Cizgi" })
        {
            var p = Al(ad, ad == "Cizgi" ? "Universal Render Pipeline/Particles/Unlit" : "Universal Render Pipeline/Unlit"); Saydam(p, ad.StartsWith("Iz")); p.SetFloat("_Cull", 0f); p.SetColor("_BaseColor", ad == "IzBiz" ? new Color(6f, 4.2f, 1.6f, 1f) : ad == "IzDusman" ? new Color(6f, 1.7f, .8f, 1f) : ad == "Cizgi" ? b : new Color(1f, 1f, 1f, .55f)); if (ad == "PervaneDiski") p.SetTexture("_BaseMap", D("Efekt/pervane_disk.png"));
        }
        // Pişirilmiş PBR dokulu modeller: Doku/Model/<ad>_{renk,maske,normal}.png
        foreach (string y in Hepsinde("*_renk.png").Where(f => f.Replace('\\', '/').Contains("Doku/Model/")))
        {
            string ad = Path.GetFileNameWithoutExtension(y).Replace("_renk", ""); var m = Al("pb_" + ad, "Universal Render Pipeline/Lit"); m.enableInstancing = true; if (ad == "Hangar") { m.SetFloat("_Cull", 0f); m.doubleSidedGI = true; } m.SetTexture("_BaseMap", D("Doku/Model/" + ad + "_renk.png")); m.SetColor("_BaseColor", b); m.SetTexture("_MetallicGlossMap", D("Doku/Model/" + ad + "_maske.png")); m.EnableKeyword("_METALLICSPECGLOSSMAP"); m.SetFloat("_Smoothness", 1f); m.SetTexture("_BumpMap", D("Doku/Model/" + ad + "_normal.png")); m.EnableKeyword("_NORMALMAP");
        }
        for (int k = 1; k <= 3; k++)
        {
            string kl = R + "Kaya/kaya" + k + "/textures/"; var m = Al("kaya" + k, "Universal Render Pipeline/Lit"); m.enableInstancing = true; m.SetFloat("_Smoothness", .12f); m.SetColor("_BaseColor", new Color(.85f, .82f, .78f));
            foreach (string y in Directory.GetFiles(kl).Where(f => !f.EndsWith(".meta"))) { if (y.Contains("_diff_")) m.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(y)); if (y.Contains("_nor_")) { m.SetTexture("_BumpMap", AssetDatabase.LoadAssetAtPath<Texture2D>(y)); m.EnableKeyword("_NORMALMAP"); } }
        }
    }

    static void Modeller()
    {
        foreach (string y0 in Hepsinde("*.fbx"))
        {
            string y = y0.Replace('\\', '/'); var i = (ModelImporter)AssetImporter.GetAtPath(y); bool kaya = y.Contains("/Kaya/"); i.isReadable = true; i.importCameras = i.importLights = i.importAnimation = false; i.animationType = ModelImporterAnimationType.None; i.materialImportMode = ModelImporterMaterialImportMode.ImportStandard; i.importNormals = ModelImporterNormals.Import; i.importTangents = ModelImporterTangents.CalculateMikk; if (kaya) i.bakeAxisConversion = true;
            foreach (var k in i.GetExternalObjectMap().Keys.ToList()) i.RemoveRemap(k); i.SaveAndReimport();
            foreach (var m in AssetDatabase.LoadAllAssetsAtPath(y).OfType<Material>().ToList())
            {
                var h = AssetDatabase.LoadAssetAtPath<Material>(M + (kaya ? Path.GetFileNameWithoutExtension(y) : m.name) + ".mat"); if (h == null) { Debug.LogError("Malzeme yok: " + y + " → " + m.name); continue; } i.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), m.name), h);
            }
            i.SaveAndReimport();
        }
    }

    // 4. haftanın görselleri: Assets/UI. Pusula şeridi döşenir (Repeat), diğerleri kenarda durur (Clamp)
    static void DonemArayuzu()
    {
        Texture2D T(string ad) { string y = "Assets/UI/" + ad + ".png"; var i = (TextureImporter)AssetImporter.GetAtPath(y); i.textureType = TextureImporterType.Default; i.sRGBTexture = true; i.alphaIsTransparency = true; i.mipmapEnabled = true; i.npotScale = TextureImporterNPOTScale.None; i.maxTextureSize = 2048; i.wrapMode = ad == "pusula-serit" ? TextureWrapMode.Repeat : TextureWrapMode.Clamp; i.textureCompression = TextureImporterCompression.CompressedHQ; i.SaveAndReimport(); return AssetDatabase.LoadAssetAtPath<Texture2D>(y); }
        const string Y = R + "DonemGorselleri.asset"; var d = AssetDatabase.LoadAssetAtPath<DonemGorselleri>(Y); if (d == null) { d = ScriptableObject.CreateInstance<DonemGorselleri>(); AssetDatabase.CreateAsset(d, Y); }
        d.cerceve = T("hud-cerceve"); d.hiz = T("gosterge-hiz"); d.yukseklik = T("gosterge-yukseklik"); d.ibre = T("gosterge-ibre"); d.yuva = T("gaz-kolu-yuva"); d.topuz = T("gaz-kolu-topuz"); d.pusula = T("pusula-serit"); d.isaretler = T("hedef-isaretleri"); d.dugmeler = T("dugme-seti"); d.tablo = T("puan-tablosu"); d.arkaplan = T("menu-arkaplan"); EditorUtility.SetDirty(d);
    }

    static void Deger(Component c, string alan, float v) { var s = new SerializedObject(c); s.FindProperty(alan).floatValue = v; s.ApplyModifiedPropertiesWithoutUndo(); }
    static void OnYapim(string ad, System.Action<GameObject> kur, bool sar = false)
    {
        var g = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(Yol("Modeller/" + ad + ".fbx"))); PrefabUtility.UnpackPrefabInstance(g, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction); if (sar) { var k = new GameObject(ad); g.transform.SetParent(k.transform, false); g.name = "Model"; g.transform.localPosition = new Vector3(0f, -1.6f, -.5f); g = k; }
        kur(g); foreach (var t in g.GetComponentsInChildren<Transform>()) t.gameObject.layer = Katman.Hedef; PrefabUtility.SaveAsPrefabAsset(g, Yol("Prefab/" + ad + ".prefab")); Object.DestroyImmediate(g);
    }
    static void Kutu(GameObject g, Vector3 m, Vector3 b) { var k = g.AddComponent<BoxCollider>(); k.center = m; k.size = b; }
    static void Can(GameObject g, float can, float mermi) { var s = g.AddComponent<Saglik>(); Deger(s, "enCokCan", can); Deger(s, "mermiOrani", mermi); }
    static void OnYapimlar()
    {
        OnYapim("DusmanAvci", g => { Kutu(g, new Vector3(0f, .2f, -.2f), new Vector3(1.6f, 2f, 8.6f)); Kutu(g, new Vector3(0f, -.2f, .4f), new Vector3(9.6f, .9f, 2.4f)); Can(g, 44f, 1f); g.AddComponent<Radar>(); g.AddComponent<DusmanAvci>(); }, true);
        OnYapim("Ucaksavar", g => { Kutu(g, new Vector3(0f, 1.2f, 0f), new Vector3(5f, 2.6f, 5f)); Can(g, 60f, 1f); g.AddComponent<Radar>(); g.AddComponent<UcaksavarMevzii>(); });
        OnYapim("Tank", g => { Kutu(g, new Vector3(0f, 1.15f, 0f), new Vector3(3.1f, 2.3f, 5.6f)); Can(g, 100f, 0f); g.AddComponent<Tank>(); });
        OnYapim("Yari_Paletli", g => { Kutu(g, new Vector3(0f, 1.3f, .2f), new Vector3(2.5f, 2.6f, 5.6f)); Can(g, 60f, 1f); g.AddComponent<Radar>(); var m = g.AddComponent<UcaksavarMevzii>(); Deger(m, "namluYuksekligi", 2.5f); g.AddComponent<HareketliMevzi>(); });
        OnYapim("Gemi", g => { Kutu(g, new Vector3(0f, 1.4f, 0f), new Vector3(7.2f, 4.6f, 18.4f)); Can(g, 100f, 2.5f); g.AddComponent<CikarmaGemisi>(); });
    }

    static UcakVerisi Defter(string dosya) { string y = R + "Ucaklar/" + dosya + ".asset"; var v = AssetDatabase.LoadAssetAtPath<UcakVerisi>(y); if (v == null) { v = ScriptableObject.CreateInstance<UcakVerisi>(); AssetDatabase.CreateAsset(v, y); } EditorUtility.SetDirty(v); return v; }
    static void Defterler()
    {
        var n = Defter("NuD36"); n.ad = "Nu.D.36"; n.model = "Nu_D36"; n.motorSesi = "motor_yildiz"; n.acilisItibari = 0; n.yerPayi = -.10f;
        for (int k = 0; k < 2; k++)
        {
            var h = Defter(k == 0 ? "Hurricane" : "HurricaneIIC"); h.kokpit = k == 0 ? "Hurricane" : "HurricaneIIC"; h.kadranStili = k == 0 ? "siyah" : "fosfor"; h.kapaliKokpit = true; h.hizOlcegi = 500f; h.icEnAz = new Vector3(-.262f, 1.40f, -.30f); h.icEnCok = new Vector3(.262f, 2.555f, .79f); h.ad = k == 0 ? "Hurricane Mk.IIB" : "Hurricane Mk.IIC"; h.model = "Hurricane"; h.motorSesi = "motor_v12"; h.acilisItibari = k == 0 ? 400 : 1200; h.enCokHiz = k == 0 ? 80f : 88f; h.kalkisHizi = 36f; h.itki = k == 0 ? 7.6f : 8.4f; h.yunuslamaHizi = 48f; h.yatisHizi = 100f; h.sapmaHizi = 18f; h.tutunma = 3.2f;
            h.can = k == 0 ? 100 : 130; h.merkezYuksekligi = 1.6f; h.merkezOne = .9f; h.kuyrukAcisi = 8f; h.pervaneCapi = 3.2f; h.kokpitGozu = new Vector3(0f, 2.62f, .28f); h.mermi = k == 0 ? 1200 : 1500; h.bomba = k == 0 ? 2 : 3; h.roket = k == 0 ? 6 : 8; h.namlular = new[] { new Vector3(-1.7f, 1.27f, 2.1f), new Vector3(2.1f, 1.3f, 2.1f), new Vector3(1.7f, 1.27f, 2.1f), new Vector3(-2.1f, 1.3f, 2.1f) };
        }
    }

    static void Sahneler()
    {
        var l = new List<EditorBuildSettingsScene>();
        void Yap(string ad, System.Action<GameObject> kur) { var s = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single); var g = new GameObject("Yonetici"); kur(g); string y = "Assets/Scenes/" + ad + ".unity"; EditorSceneManager.SaveScene(s, y); l.Add(new EditorBuildSettingsScene(y, true)); }
        Yap("Kapak", g => g.AddComponent<Kapak>()); Yap("Bolum1", g => g.AddComponent<GorevYoneticisi>().No = 1); Yap("Bolum2", g => g.AddComponent<SeviyeYoneticisi>().No = 2); Yap("Bolum3", g => g.AddComponent<GeceYoneticisi>().No = 3); Yap("Bolum4", g => g.AddComponent<TrenGorevi>().No = 4); Yap("Bolum5", g => g.AddComponent<Bolum5>().No = 5); Yap("Hafta1", g => g.AddComponent<Atolye>().Hafta = 1); Yap("Hafta2", g => g.AddComponent<Atolye>().Hafta = 2); Yap("Hafta3", g => g.AddComponent<PilotKoltugu>());
        EditorBuildSettings.scenes = l.ToArray(); GriKutu();
    }

    // 6. hafta: Bölüm 3'ün gri kutusu. Kâğıt haritayla aynı ölçek: 1 kare = 200 m, zemin 2400 x 1800 m
    public static void GriKutu()
    {
        var s = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single); var kok = new GameObject("GriKutu").transform;
        Material Renk(string ad, Color c, bool saydam) { var m = Al("gri_" + ad, "Universal Render Pipeline/Lit"); m.SetColor("_BaseColor", c); m.SetFloat("_Smoothness", .1f); if (saydam) { m.SetFloat("_Surface", 1f); m.SetFloat("_ZWrite", 0f); m.SetFloat("_SrcBlend", 5f); m.SetFloat("_DstBlend", 10f); m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT"); m.SetOverrideTag("RenderType", "Transparent"); m.renderQueue = 3000; } return m; }
        GameObject K(string ad, PrimitiveType t, Vector3 yer, Vector3 boy, Material m, float y = 0f) { var g = GameObject.CreatePrimitive(t); g.name = ad; g.transform.SetParent(kok, false); g.transform.localPosition = yer; g.transform.localScale = boy; g.transform.localRotation = Quaternion.Euler(0f, y, 0f); g.GetComponent<Renderer>().sharedMaterial = m; return g; }
        Material gri = Renk("zemin", new Color(.55f, .56f, .54f), false), tepe = Renk("tepe", new Color(.38f, .38f, .38f), false), su = Renk("nehir", new Color(.20f, .42f, .75f), false), sari = Renk("kopru", new Color(.95f, .78f, .20f), false), beyaz = Renk("isildak", Color.white, false), isin = Renk("isin", new Color(1f, 1f, .8f, .28f), true), kirmizi = Renk("ucaksavar", new Color(.80f, .16f, .12f), false), menzil = Renk("menzil", new Color(.9f, .1f, .1f, .16f), true), mor = Renk("dinleyici", new Color(.55f, .25f, .75f), false), halka = Renk("halka", new Color(.6f, .3f, .9f, .12f), true), pist = Renk("pist", new Color(.25f, .50f, .85f), false);
        K("Zemin", PrimitiveType.Plane, Vector3.zero, new Vector3(240f, 1f, 180f), gri).layer = Katman.Arazi;
        for (int k = 0; k < 9; k++) K("Nehir" + k, PrimitiveType.Cube, new Vector3(0f, 0f, -800f + k * 200f), new Vector3(200f, 2f, 200f), su);
        for (int k = -1; k <= 1; k++) K("Kopru" + (k + 2), PrimitiveType.Cube, new Vector3(k * 200f, 25f, 300f), new Vector3(200f, 20f, 60f), sari).layer = Katman.Arazi;
        foreach (var t in new[] { new Vector2(-1000f, 0f), new Vector2(800f, -200f), new Vector2(600f, 700f), new Vector2(-900f, 700f) }) K("Tepe", PrimitiveType.Cube, new Vector3(t.x, 60f, t.y), new Vector3(200f, 120f, 200f), tepe).layer = Katman.Arazi;
        foreach (var t in new[] { new Vector3(-400f, 150f, 180f), new Vector3(430f, 215f, 210f), new Vector3(390f, 200f, 620f) }) { K("Isildak", PrimitiveType.Cylinder, new Vector3(t.x, 8f, t.z), new Vector3(16f, 8f, 16f), beyaz); K("Isin_1200m", PrimitiveType.Cube, new Vector3(t.x, 16f, t.z) + Quaternion.Euler(0f, t.y, 0f) * Vector3.forward * 600f, new Vector3(8f, 8f, 1200f), isin, t.y); }
        foreach (var t in new[] { new Vector2(-440f, 330f), new Vector2(470f, 380f), new Vector2(-400f, -60f) }) { K("Ucaksavar", PrimitiveType.Cylinder, new Vector3(t.x, 6f, t.y), new Vector3(14f, 6f, 14f), kirmizi); Object.DestroyImmediate(K("Menzil_800m", PrimitiveType.Cylinder, new Vector3(t.x, 1.4f, t.y), new Vector3(1600f, .1f, 1600f), menzil).GetComponent<Collider>()); }
        K("SesDinleyici", PrimitiveType.Cylinder, new Vector3(-360f, 6f, 470f), new Vector3(12f, 6f, 12f), mor); Object.DestroyImmediate(K("Duyma_1000m", PrimitiveType.Cylinder, new Vector3(-360f, 1.2f, 470f), new Vector3(2000f, .1f, 2000f), halka).GetComponent<Collider>());
        K("Pist", PrimitiveType.Cube, new Vector3(-620f, 1f, -600f), new Vector3(60f, 2f, 600f), pist);
        foreach (var b in new[] { new Vector3(-330f, 190f, -230f), new Vector3(330f, 210f, 60f), new Vector3(-120f, 200f, 640f) }) Object.DestroyImmediate(K("Bulut_135m", PrimitiveType.Sphere, b, new Vector3(270f, 120f, 270f), isin).GetComponent<Collider>());   // tek kural: buluttaki uçağı ışık yakalamaz
        kok.position = new Vector3(3000f, 0f, 0f); var kam = Camera.main.transform; kam.position = new Vector3(3000f, 1350f, -1750f); kam.LookAt(new Vector3(3000f, 0f, -80f)); Camera.main.farClipPlane = 6000f; EditorSceneManager.SaveScene(s, "Assets/Scenes/Bolum3_GriKutu.unity");
        EditorSceneManager.OpenScene("Assets/Scenes/Kapak.unity");
    }

    static void Ayarlar()
    {
        PlayerSettings.companyName = "MehmetAltiok"; PlayerSettings.productName = "NU.D.36"; PlayerSettings.bundleVersion = Oyun.Surum; PlayerSettings.SetApplicationIdentifier(UnityEditor.Build.NamedBuildTarget.Standalone, "com.mehmetaltiok.nud36"); PlayerSettings.runInBackground = true; PlayerSettings.colorSpace = ColorSpace.Linear; PlayerSettings.fullScreenMode = FullScreenMode.FullScreenWindow; PlayerSettings.resizableWindow = true; PlayerSettings.gcIncremental = true;
        var u = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>("Assets/Settings/PC_RPAsset.asset"); var s = new SerializedObject(u); void F(string a, float v) { var p = s.FindProperty(a); if (p == null) { Debug.LogWarning("URP alanı yok " + a); return; } if (p.propertyType == SerializedPropertyType.Float) p.floatValue = v; else if (p.propertyType == SerializedPropertyType.Boolean) p.boolValue = v > 0f; else p.intValue = (int)v; }
        F("m_ShadowDistance", 420f); F("m_ShadowCascadeCount", 4); F("m_MainLightShadowmapResolution", 4096); F("m_SoftShadowsSupported", 1); F("m_MSAA", 4); F("m_RequireDepthTexture", 1); F("m_SupportsHDR", 1); F("m_AdditionalLightsRenderingMode", 1); F("m_AdditionalLightsPerObjectLimit", 8); F("m_ShadowDepthBias", .8f); F("m_ShadowNormalBias", .6f); s.FindProperty("m_Cascade4Split").vector3Value = new Vector3(.045f, .15f, .42f); s.ApplyModifiedPropertiesWithoutUndo();
        foreach (var o in AssetDatabase.LoadAllAssetsAtPath("Assets/Settings/PC_Renderer.asset")) if (o != null && o.name == "ScreenSpaceAmbientOcclusion") { var ss = new SerializedObject(o); ss.FindProperty("m_Settings.Intensity").floatValue = 1.15f; ss.FindProperty("m_Settings.Radius").floatValue = .55f; ss.FindProperty("m_Settings.DirectLightingStrength").floatValue = .30f; ss.FindProperty("m_Settings.Downsample").boolValue = true; ss.ApplyModifiedPropertiesWithoutUndo(); EditorUtility.SetDirty(o); }
        PlayerSettings.enableFrameTimingStats = true; Physics.IgnoreLayerCollision(Katman.Mermi, Katman.Mermi); Physics.IgnoreLayerCollision(Katman.Arazi, Katman.Arazi); Physics.IgnoreLayerCollision(Katman.Yapi, Katman.Yapi); Physics.IgnoreLayerCollision(Katman.Arazi, Katman.Yapi); Physics.IgnoreLayerCollision(Katman.Mermi, Katman.Arazi);
    }

    [MenuItem("NU.D.36/Derle (macOS)")]
    public static void Derle() { Yap(false); }
    public static void DerleGelistirme() { Yap(true); }
    static void Yap(bool gelistirme)
    {
        string[] arg = System.Environment.GetCommandLineArgs(); int ci = System.Array.IndexOf(arg, "-cikti"); string y = ci > 0 ? arg[ci + 1] : gelistirme ? "../Derleme-Gelistirme/NUD36.app" : "../Derleme/NUD36.app"; Directory.CreateDirectory(Path.GetDirectoryName(y));
        var r = BuildPipeline.BuildPlayer(new BuildPlayerOptions { scenes = EditorBuildSettings.scenes.Select(s => s.path).ToArray(), locationPathName = y, target = BuildTarget.StandaloneOSX, options = gelistirme ? BuildOptions.Development : BuildOptions.None });
        Debug.Log("DERLEME " + r.summary.result + " " + r.summary.totalSize / 1048576 + " MB"); if (r.summary.result != BuildResult.Succeeded) EditorApplication.Exit(3);
    }
}
