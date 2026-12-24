using System;
using System.Collections.Generic;
using UnityEngine;

// Uçağı parçalar: seçilen üçgenler gövdeden koparılıp ayrı bir parçaya dönüşür.
public static class Enkaz
{
    // sec: model uzayındaki nokta ayrılacak mı? sil: parça üretme, yalnız sök
    public static GameObject Ayir(Transform model, Func<Vector3, bool> sec, string ad, bool sil = false, bool kose = true)
    {
        GameObject kok = null; if (!sil) { kok = new GameObject(ad) { layer = 2 }; kok.transform.SetPositionAndRotation(model.position, model.rotation); }
        foreach (var f in model.GetComponentsInChildren<MeshFilter>())
        {
            var r = f.GetComponent<Renderer>(); if (f.name == "PervaneDiski" || r == null || f.sharedMesh == null || !f.sharedMesh.isReadable || f.GetComponentInParent<Kokpit>() != null && f.name.StartsWith("yuz")) continue;
            Matrix4x4 d = model.worldToLocalMatrix * f.transform.localToWorldMatrix; var ag = kose ? f.sharedMesh : Bol(f.sharedMesh, d, sec); var b = ag.vertices; if (b.Length == 0) continue; var ic = new bool[b.Length]; int say = 0; for (int i = 0; i < b.Length; i++) if (ic[i] = sec(d.MultiplyPoint3x4(b[i]))) say++; if (say == 0) continue;
            var kalan = new List<int[]>(); var giden = new List<int[]>(); bool var_ = false;
            for (int s = 0; s < ag.subMeshCount; s++) { var t = ag.GetTriangles(s); var k = new List<int>(t.Length); var g = new List<int>(); for (int i = 0; i < t.Length; i += 3) { int n = (ic[t[i]] ? 1 : 0) + (ic[t[i + 1]] ? 1 : 0) + (ic[t[i + 2]] ? 1 : 0); var l = n >= (kose ? 3 : 2) ? g : k; l.Add(t[i]); l.Add(t[i + 1]); l.Add(t[i + 2]); } kalan.Add(k.ToArray()); giden.Add(g.ToArray()); var_ |= g.Count > 0; }
            if (!var_) continue; var yeni = UnityEngine.Object.Instantiate(ag); for (int s = 0; s < kalan.Count; s++) yeni.SetTriangles(kalan[s], s); f.sharedMesh = yeni; if (sil) continue;
            // koparılan üçgenleri sıkıştırılmış köşelerle yeni ağa taşı
            var uv = ag.uv; var no = ag.normals; var ta = ag.tangents; var es = new Dictionary<int, int>(); var v2 = new List<Vector3>(); var u2 = new List<Vector2>(); var n2 = new List<Vector3>(); var t2 = new List<Vector4>(); var p = new Mesh { name = ad, indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 }; var altlar = new List<int[]>();
            foreach (var g in giden) { var y = new int[g.Length]; for (int i = 0; i < g.Length; i++) { int e; if (!es.TryGetValue(g[i], out e)) { e = es[g[i]] = v2.Count; v2.Add(b[g[i]]); if (uv.Length > 0) u2.Add(uv[g[i]]); if (no.Length > 0) n2.Add(no[g[i]]); if (ta.Length > 0) t2.Add(ta[g[i]]); } y[i] = e; } altlar.Add(y); }
            p.SetVertices(v2); if (u2.Count > 0) p.SetUVs(0, u2); if (n2.Count > 0) p.SetNormals(n2); if (t2.Count > 0) p.SetTangents(t2); p.subMeshCount = altlar.Count; for (int s = 0; s < altlar.Count; s++) p.SetTriangles(altlar[s], s); p.RecalculateBounds();
            var o = new GameObject(f.name) { layer = 2 }; o.transform.SetPositionAndRotation(f.transform.position, f.transform.rotation); o.transform.localScale = f.transform.lossyScale; o.transform.SetParent(kok.transform, true); o.AddComponent<MeshFilter>().sharedMesh = p; o.AddComponent<MeshRenderer>().sharedMaterials = r.sharedMaterials;
        }
        if (kok != null && kok.transform.childCount == 0) { UnityEngine.Object.Destroy(kok); return null; } return kok;
    }

    // Sınırın geçtiği üçgenleri tam sınırda böler: kopan kanadın ucu uzun üçgenler hâlinde tarak gibi kalmaz
    static Mesh Bol(Mesh ag, Matrix4x4 d, Func<Vector3, bool> sec)
    {
        var b = new List<Vector3>(ag.vertices); var uv = new List<Vector2>(ag.uv); var no = new List<Vector3>(ag.normals); var ta = new List<Vector4>(ag.tangents); var ic = new List<bool>(b.Count); bool biri = false, disi = false;
        foreach (var v in b) { bool x = sec(d.MultiplyPoint3x4(v)); ic.Add(x); if (x) biri = true; else disi = true; } if (!biri || !disi) return ag;
        bool uvVar = uv.Count == b.Count, noVar = no.Count == b.Count, taVar = ta.Count == b.Count;
        int Kes(int i, int j, bool taraf)
        {   // i ile j arasındaki sınır noktasını ikiye bölerek bul
            float a = 0f, c = 1f; Vector3 p = b[i], q = b[j]; for (int k = 0; k < 9; k++) { float o = (a + c) * .5f; if (sec(d.MultiplyPoint3x4(Vector3.Lerp(p, q, o))) == ic[i]) a = o; else c = o; } float t = (a + c) * .5f;
            b.Add(Vector3.Lerp(p, q, t)); if (uvVar) uv.Add(Vector2.Lerp(uv[i], uv[j], t)); if (noVar) no.Add(Vector3.Lerp(no[i], no[j], t).normalized); if (taVar) { Vector4 e = Vector4.Lerp(ta[i], ta[j], t); e.w = ta[i].w; ta.Add(e); } ic.Add(taraf); return b.Count - 1;
        }
        var hepsi = new List<List<int>>();
        for (int s = 0; s < ag.subMeshCount; s++)
        {
            var t = ag.GetTriangles(s); var y = new List<int>(t.Length + 64); hepsi.Add(y);
            for (int i = 0; i < t.Length; i += 3)
            {
                int A = t[i], B = t[i + 1], C = t[i + 2]; if (ic[A] == ic[B] && ic[B] == ic[C]) { y.Add(A); y.Add(B); y.Add(C); continue; }
                if (ic[A] == ic[B]) { int g = C; C = B; B = A; A = g; } else if (ic[A] == ic[C]) { int g = B; B = C; C = A; A = g; }     // A tek başına kalan köşe, sarım yönü korunur
                bool u = ic[A]; int ab = Kes(A, B, u), ac = Kes(A, C, u), ab2 = Kes(A, B, !u), ac2 = Kes(A, C, !u);
                y.Add(A); y.Add(ab); y.Add(ac); y.Add(ab2); y.Add(B); y.Add(C); y.Add(ab2); y.Add(C); y.Add(ac2);
            }
        }
        var m = new Mesh { name = ag.name, indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 }; m.SetVertices(b); if (uvVar) m.SetUVs(0, uv); if (noVar) m.SetNormals(no); if (taVar) m.SetTangents(ta); m.subMeshCount = hepsi.Count; for (int s = 0; s < hepsi.Count; s++) m.SetTriangles(hepsi[s], s); m.RecalculateBounds(); return m;
    }

    // Parçayı fiziğe bırakır: savrulur, seker, yanar, sonra söner
    public static void Firlat(GameObject g, Vector3 hiz, Vector3 donus, float omur, bool yanik)
    {
        if (g == null) return; var rs = g.GetComponentsInChildren<Renderer>(); if (rs.Length == 0) return; var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds);
        var kok = new GameObject("Parca") { layer = 2 }; kok.transform.position = b.center; g.transform.SetParent(kok.transform, true);
        foreach (var r in rs) { var ag = r.GetComponent<MeshFilter>().sharedMesh.bounds; var k = r.gameObject.AddComponent<BoxCollider>(); k.center = ag.center; k.size = Vector3.Max(ag.size * .8f, Vector3.one * .1f); }
        var rb = kok.AddComponent<Rigidbody>(); rb.mass = 90f; rb.linearDamping = .22f; rb.angularDamping = .3f; rb.interpolation = RigidbodyInterpolation.Interpolate; rb.linearVelocity = hiz; rb.maxAngularVelocity = 14f; rb.angularVelocity = donus; if (yanik) Karart(kok, .30f);
        kok.AddComponent<YananParca>().Kur(omur, yanik);
    }
    public static void Karart(GameObject g, float k) { var p = new MaterialPropertyBlock(); p.SetColor("_BaseColor", new Color(k, k * .94f, k * .88f)); foreach (var r in g.GetComponentsInChildren<Renderer>()) if (r.name != "PervaneDiski") for (int i = 0; i < r.sharedMaterials.Length; i++) if (r.sharedMaterials[i] != null && r.sharedMaterials[i].name.StartsWith("pb_")) r.SetPropertyBlock(p, i); }
}
