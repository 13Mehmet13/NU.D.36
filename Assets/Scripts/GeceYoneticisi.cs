using System.Collections.Generic;
using UnityEngine;

// Bölüm 3 · Gece Köprüsü
public class GeceYoneticisi : BombaBolumu
{
    Saglik kopru; int isabet; float safak = -1f; bool dondu; Transform fenerIsik; readonly List<Isildak> isildaklar = new List<Isildak>(); readonly List<UcaksavarMevzii> toplar = new List<UcaksavarMevzii>();
    Color isik0, sis0, ust0, orta0; Quaternion yon0; float siddet0, tint; Light fenerSpot;
    static readonly Vector3[] bulutlar = { new Vector3(-330f, 190f, -230f), new Vector3(330f, 210f, 60f), new Vector3(-120f, 200f, 640f) };
    const float BulutR = 135f;
    protected override void Kur()
    {
        DumanIsigi = .22f; OyuncuKur("Hurricane"); UsKur(new Vector3(-620f, 24f, -900f), true); ucak.PisteKoy(Dunya.Yere(-620f, -1190f), 0f); KamerayiYapistir();
        var k = Dunya.Koy("Kopru", new Vector3(0f, 0f, 300f), 0f, Katman.Hedef); kopru = k.AddComponent<Saglik>(); kopru.Ayarla(400f, 0f);
        kopru.CanDegisti += h => { isabet++; OlayKaydi.Yaz("hedef", "kopru"); Cuzdan.Ekle("Köprü isabeti", 100); if (!kopru.Olu) Duyur("Köprü çatladı: bir isabet daha"); }; kopru.Oldu += () => StartCoroutine(Coktur(k.transform));
        Isaretler.Add(new Isaret { tur = Isaret.Tur.Hedef, yer = () => new Vector3(0f, 34f, 300f), gecerli = () => !kopru.Olu, yazi = () => "Köprü" });
        var kulak = KulakKur(-360f, 470f);
        IsildakKur(-400f, 180f, 150f, kulak); IsildakKur(430f, 210f, 215f, kulak); IsildakKur(390f, 620f, 200f, kulak);
        foreach (var p in new[] { new Vector2(-440f, 330f), new Vector2(470f, 380f), new Vector2(-400f, -60f) }) { var m = MevziKur(p.x, p.y, null); m.IsikGerekli = true; toplar.Add(m); }
        var f = Dunya.Koy("Fener", Dunya.Yere(-760f, -520f, -.3f), 0f); fenerIsik = new GameObject("FenerIsigi").transform; fenerIsik.position = f.transform.position + Vector3.up * 29.4f;
        fenerSpot = fenerIsik.gameObject.AddComponent<Light>(); fenerSpot.type = LightType.Spot; fenerSpot.range = 900f; fenerSpot.spotAngle = 9f; fenerSpot.intensity = 0f; fenerSpot.color = new Color(1f, .9f, .7f);
        foreach (var b in bulutlar) BulutKur(b);
        var g = Dunya.Ben.Gunes; isik0 = g.color; siddet0 = g.intensity; yon0 = g.transform.rotation; sis0 = RenderSettings.fogColor; ust0 = RenderSettings.ambientSkyColor; orta0 = RenderSettings.ambientEquatorColor;
        SureVar = true; KalanSure = 240f; SureAdi = "ŞAFAĞA"; Gorev = "Karanlıkta köprüye ulaş";
    }
    void IsildakKur(float x, float z, float yon, SesDinleyici kulak)
    {
        var g = Dunya.Koy("Isildak", Dunya.Yere(x, z), 0f, Katman.Hedef); g.AddComponent<Saglik>().Ayarla(50f); var i = g.AddComponent<Isildak>(); i.Kur(yon, kulak); isildaklar.Add(i); var s = g.GetComponent<Saglik>();
        Isaretler.Add(new Isaret { tur = Isaret.Tur.Dusman, yer = () => g.transform.position + Vector3.up * 4f, gecerli = () => !s.Olu && safak < 0f, yazi = () => "Işıldak", menzil = 1400f });
    }
    void BulutKur(Vector3 m)
    {
        var o = new GameObject("Bulut"); o.transform.position = m; var p = o.AddComponent<ParticleSystem>(); p.Stop(); var mn = p.main; mn.loop = false; mn.playOnAwake = false; mn.maxParticles = 90; mn.simulationSpace = ParticleSystemSimulationSpace.World;
        var ta = p.textureSheetAnimation; ta.enabled = true; ta.numTilesX = 2; ta.numTilesY = 2; ta.frameOverTime = new ParticleSystem.MinMaxCurve(0f); ta.startFrame = new ParticleSystem.MinMaxCurve(0f, .999f); var e = p.emission; e.enabled = false; var r = o.GetComponent<ParticleSystemRenderer>(); r.sharedMaterial = Resources.Load<Material>("Malzeme/P_Bulut"); r.maxParticleSize = 6f;
        for (int i = 0; i < 70; i++) { Vector3 d = Random.insideUnitSphere; d.y *= .38f; p.Emit(new ParticleSystem.EmitParams { position = m + d * BulutR, velocity = Vector3.zero, startSize = Random.Range(60f, 120f), startLifetime = 9999f, startColor = Color.Lerp(new Color(.15f, .18f, .25f, .26f), new Color(.40f, .47f, .60f, .30f), Mathf.Clamp01(.45f + d.y * 1.6f)), rotation = Random.Range(0f, 360f) }, 1); }
    }
    // Bu bölümün tek kuralı: bulutun içindeki uçağı ışık yakalamaz
    public override bool Gizli(Vector3 p) { foreach (var b in bulutlar) { Vector3 f = p - b; f.y *= 2.2f; if (f.sqrMagnitude < BulutR * BulutR) return true; } return false; }
    public override IEnumerable<string> EkBilgi() { yield return "Köprü isabeti  " + Mathf.Min(isabet, 2) + " / 2"; if (safak < 0f) yield return Gizli(ucak.transform.position) ? "Bulut içindesin: ışık göremez" : Isildak.UcakIsikta ? "IŞIKTASIN" : "Karanlıktasın"; }

    System.Collections.IEnumerator Coktur(Transform k)
    {
        // İkinci isabetten sonra gözler sırayla çöker
        Duyur("Köprü çöküyor!"); SureVar = false; Gorev = "Köprü yıkıldı: üsse dön ve pistine in"; TakipKamerasi.Sars(1f);
        foreach (var c in k.GetComponentsInChildren<Collider>()) c.enabled = false;
        foreach (string ad in new[] { "Goz2", "Goz1", "Goz3" })
        { Transform g = k.Find(ad); if (g) StartCoroutine(Dusur(g)); yield return new WaitForSeconds(1.1f); }
        safak = 0f; foreach (var m in toplar) m.Etkin = false; foreach (var i in isildaklar) i.Kapat();
    }
    System.Collections.IEnumerator Dusur(Transform g)
    {
        Vector3 p0 = g.position, m = g.GetComponent<Renderer>().bounds.center; float v = 0f, y = 0f, t = 0f; float egim = Random.Range(-1f, 1f) < 0f ? -1f : 1f; bool su = false; Ses.Cal("patlama", 1f, m, .7f);
        for (int i = 0; i < 26; i++) Efekt.Toz(new Vector3(m.x + Random.Range(-95f, 95f), 24f, m.z + Random.Range(-28f, 28f)), 11f, 3);
        while (t < 7f)
        {
            float dt = Time.deltaTime; t += dt; v += 9.81f * dt; y = Mathf.Min(y + v * dt, 47f); float o = Mathf.Clamp01(y / 47f);
            g.position = p0 + Vector3.down * y; g.rotation = Quaternion.Euler(4f * o, 0f, egim * 9f * o);
            if (!su && y > 18f) { su = true; Ses.Cal("su", 1f, m); TakipKamerasi.Sars(.5f); for (int i = 0; i < 20; i++) Efekt.Su(new Vector3(m.x + Random.Range(-95f, 95f), .5f, m.z + Random.Range(-34f, 34f)), 11f, 4); }
            yield return null;
        }
    }
    protected override void SureBitti() { Kaybet("Gün ağardı, köprü ayakta", "Şafak söktü"); }
    protected override void Guncelle()
    {
        if (!kopru.Olu) { IkmalDene(0f); Gorev = Silah.Bombalar == 0 ? "Bomban bitti: ikmal için üssün üstünden alçak geç" : ucak.Durum == UcusKontrol.Faz.Yerde ? "Kalkış yap, köprüye ulaş" : "Köprüyü bombala: ışıktan kaç, bulutları kullan"; return; }
        if (safak >= 0f) Safak();
        if (!dondu && PisteIndi) { dondu = true; Cuzdan.Ekle("Üsse iniş", 60); Kazan("Görev tamam", "Köprü yıkıldı, uçak pistte"); }
    }
    // Şafak: t önce SmoothStep'ten geçer; renkler Color.Lerp, güneşin yönü Quaternion.Slerp ile karışır
    void Safak()
    {
        safak = Mathf.Min(1f, safak + Time.deltaTime / 34f); float t = Mathf.SmoothStep(0f, 1f, safak); var g = Dunya.Ben.Gunes;
        g.color = Color.Lerp(isik0, new Color(1f, .72f, .48f), t); g.intensity = Mathf.Lerp(siddet0, 2.9f, t); g.transform.rotation = Quaternion.Slerp(yon0, Quaternion.Euler(13f, 235f, 0f), t);
        RenderSettings.fogColor = Color.Lerp(sis0, new Color(.70f, .61f, .58f), t); RenderSettings.ambientSkyColor = Color.Lerp(ust0, new Color(.47f, .52f, .63f), t); RenderSettings.ambientEquatorColor = Color.Lerp(orta0, new Color(.52f, .47f, .46f), t);
        if (t > .30f && tint == 0f) { tint = 1f; var k = Resources.Load<Cubemap>("Gok/safak"); Dunya.Ben.Gok.SetTexture("_Tex", k); Dunya.Ben.Su.SetTexture("_Gok", k); RenderSettings.customReflectionTexture = k; }
        float e = tint > 0f ? Mathf.Lerp(.06f, .30f, Mathf.InverseLerp(.30f, 1f, t)) : Mathf.Lerp(.135f, .15f, t / .30f); Dunya.Ben.Gok.SetFloat("_Exposure", e); Dunya.Ben.Su.SetFloat("_GokSiddet", e); DumanIsigi = Mathf.Lerp(.22f, .9f, t);
    }
    void LateUpdate()
    {   // Fener: karartma -> dönüyor (köprü düşünce kıyı yeniden aydınlanır)
        if (fenerSpot == null) return; bool yandi = kopru.Olu; fenerSpot.intensity = Mathf.MoveTowards(fenerSpot.intensity, yandi ? 90000f : 0f, 40000f * Time.deltaTime);
        if (yandi) fenerIsik.rotation = Quaternion.Euler(4f, Time.time * 38f, 0f);
    }
    public override void BotGuncelle()
    {
        if (kopru.Olu) { Bot.In(us, 0f); return; }
        if (Silah.Bombalar == 0) Bot.Gec(us + Vector3.up * 80f); else Bot.Bombala(new Vector3(0f, 29f, 300f), Vector3.zero);
    }
}
