// Arazi: eğim ve yüksekliğe göre çimen, toprak, kum ve kaya karışımı (URP).
Shader "NUD36/Arazi"
{
    Properties
    {
        _Renkler("Renkler", 2DArray) = "" {}  _Normaller("Normaller", 2DArray) = "" {}  _Maskeler("AO, pürüz, yükseklik", 2DArray) = "" {}
        _KumUst("Kum üst sınırı", Float) = 6
        _KarAlt("Kar alt sınırı", Float) = 9999
        _Ton("Genel ton", Color) = (1,1,1,1)
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry" }
        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
        CBUFFER_START(UnityPerMaterial)
        float _KumUst, _KarAlt; float4 _Ton;
        CBUFFER_END
        ENDHLSL
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile _ _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile _ _FORWARD_PLUS _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            #pragma multi_compile_fog
            TEXTURE2D_ARRAY(_Renkler); SAMPLER(sampler_Renkler); TEXTURE2D_ARRAY(_Normaller); TEXTURE2D_ARRAY(_Maskeler);
            struct A { float4 p:POSITION; float3 n:NORMAL; float4 c:COLOR; };
            struct V { float4 cs:SV_POSITION; float3 ws:TEXCOORD0; float3 n:TEXCOORD1; float4 c:TEXCOORD2; float f:TEXCOORD3; };
            V vert(A i)
            {
                V o; o.ws = TransformObjectToWorld(i.p.xyz); o.cs = TransformWorldToHClip(o.ws);
                o.n = TransformObjectToWorldNormal(i.n); o.c = i.c; o.f = ComputeFogFactor(o.cs.z); return o;
            }
            float hash(float2 p) { return frac(sin(dot(p, float2(127.1, 311.7))) * 43758.5453); }
            float gur(float2 p)
            {
                float2 i = floor(p), f = frac(p); f = f * f * (3 - 2 * f);
                return lerp(lerp(hash(i), hash(i + float2(1,0)), f.x), lerp(hash(i + float2(0,1)), hash(i + 1), f.x), f.y);
            }
            // Katmanlar: 0 çimen, 1 toprak, 2 orman altı, 3 kum, 4 kaya, 5 katmanlı uçurum, 6 kar. Maske: R ortam gölgesi, G pürüz, B yükseklik
            static const float3 ORT[7] = { float3(.316,.232,.103), float3(.170,.122,.026), float3(.288,.245,.116), float3(.283,.238,.196), float3(.231,.145,.083), float3(.212,.091,.034), float3(.379,.379,.389) };
            static const float3 W = float3(.3, .6, .1);
            static float3 DX, DY;      // dünya konumunun ekran türevi: dallanma içinde de doğru mip seçilsin
            #define ORNEK(T, uv, k, dx, dy) SAMPLE_TEXTURE2D_ARRAY_GRAD(T, sampler_Renkler, uv, k, dx, dy).rgb
            struct Y { float3 r; float3 n; float3 m; };
            Y oku(int k, float2 uv, float2 dx, float2 dy, float3 hedef, float cekim)
            {
                Y y; float3 t = ORNEK(_Renkler, uv, k, dx, dy); y.m = ORNEK(_Maskeler, uv, k, dx, dy); y.n = ORNEK(_Normaller, uv, k, dx, dy) * 2 - 1;
                // Fotoğrafın ayrıntısı korunur, ortalama renk coğrafyanın rengine çekilir
                float pl = dot(t, W) / dot(ORT[k], W); float3 sapma = (t - ORT[k] * pl) / dot(ORT[k], W); y.r = max(0, hedef * pl + sapma * dot(hedef, W) * (1 - cekim)); return y;
            }
            // Dik yüzeyde üç eksenden örtme; normal dünya uzayında döner
            Y oku3(int k, float3 p, float3 dx, float3 dy, float3 n, float3 b, float3 hedef, float cekim)
            {
                Y s = (Y)0; UNITY_BRANCH if (b.x > .02) { Y a = oku(k, p.zy, dx.zy, dy.zy, hedef, cekim); s.r += a.r * b.x; s.m += a.m * b.x; s.n += float3(0, a.n.y, a.n.x) * b.x; }
                UNITY_BRANCH if (b.z > .02) { Y a = oku(k, p.xy, dx.xy, dy.xy, hedef, cekim); s.r += a.r * b.z; s.m += a.m * b.z; s.n += float3(a.n.x, a.n.y, 0) * b.z; }
                UNITY_BRANCH if (b.y > .02) { Y a = oku(k, p.xz, dx.xz, dy.xz, hedef, cekim); s.r += a.r * b.y; s.m += a.m * b.y; s.n += float3(a.n.x, 0, a.n.y) * b.y; } return s;
            }
            float ggx(float nh, float r) { float a = r * r, a2 = a * a, d = nh * nh * (a2 - 1) + 1; return a2 / (3.14159 * d * d + 1e-5); }
            half4 frag(V i) : SV_Target
            {
                DX = ddx(i.ws); DY = ddy(i.ws); float3 n = normalize(i.n); float2 xz = i.ws.xz; float uz = distance(i.ws, _WorldSpaceCameraPos);
                float g1 = gur(xz * 0.012), g2 = gur(xz * 0.07), g3 = gur(xz * 0.0031), g4 = gur(mul(float2x2(.8,-.6,.6,.8), xz) * 0.031) * .6 + gur(xz * 0.11 + 7) * .4;
                float yakin = 1 - smoothstep(25, 140, uz), uzak = smoothstep(60, 700, uz); float egim = 1 - n.y; float2 uv = xz / 9.0, ub = mul(float2x2(.8,-.6,.6,.8), xz) / 47.0, bx = mul(float2x2(.8,-.6,.6,.8), DX.xz) / 47.0, by = mul(float2x2(.8,-.6,.6,.8), DY.xz) / 47.0;
                float3 b = pow(abs(n), 5); b /= dot(b, 1);
                // Örtü ağırlıkları: eğim, yükseklik, nem gürültüsü ve boyanmış maskeler
                float wKaya = smoothstep(.17, .36, egim + (g2 - .5) * .12 + (g4 - .5) * .06) * (1 - i.c.r);
                float wToprak = saturate(smoothstep(.09, .22, egim + (g2 - .5) * .1) + smoothstep(.60, .85, g1 * .7 + g2 * .4) * .75); wToprak = max(wToprak, i.c.r);
                float wKum = _KumUst > 0 ? 1 - smoothstep(_KumUst * .5, _KumUst, i.ws.y + (g2 - .5) * 3) : 0;
                float wOrman = i.c.g * (1 - wKum) * .85;
                float kar = smoothstep(_KarAlt, _KarAlt + 110, i.ws.y + (g2 - .5) * 70 + (g4 - .5) * 50) * smoothstep(.60, .30, egim + (g4 - .5) * .14 + (g2 - .5) * .06);
                float3 cimenR = lerp(float3(.062,.088,.026), float3(.145,.130,.052), saturate(g3 * .8 + g1 * .45 - .12)) * lerp(.82, 1.18, g4);
                float3 topR = lerp(float3(.150,.118,.078), float3(.205,.175,.128), g4);
                float w[4] = { 1, wToprak, wOrman, wKum }; float3 hedef[4] = { cimenR, topR, float3(.046,.050,.022) * lerp(.7, 1.4, g2), float3(.33,.285,.215) };
                // Sıralı yükseklik harmanı: taş çimenin, yaprak toprağın arasından çıkar
                float3 r = 0, dn = 0, m = float3(1, .9, .5);
                UNITY_LOOP for (int k = 0; k < 4; k++)
                {
                    UNITY_BRANCH if (w[k] < .01) continue; Y y = oku(k, uv, DX.xz / 9.0, DY.xz / 9.0, hedef[k], .55); float3 bu = ORNEK(_Renkler, ub, k, bx, by); float lb = dot(bu, W) / dot(ORT[k], W);
                    y.r *= lerp(1, lb, .55); y.r = lerp(y.r, hedef[k] * lerp(1, lb, .45) * lerp(.86, 1.14, g2), smoothstep(45, 420, uz) * .85); float a = k == 0 ? 1 : smoothstep(0, .30, w[k] * 1.30 - (1 - w[k]) * m.b * .5 - (1 - y.m.b) * .30 * (1 - uzak)); r = lerp(r, y.r, a); dn = lerp(dn, float3(y.n.x, 0, y.n.y), a); m = lerp(m, y.m, a);
                }
                UNITY_BRANCH if (wKaya > .01)
                {   // Kaya: 11 m ayrıntı, 75 m katman; dik yüzde yatay tabakalar görünür
                    float dik = smoothstep(.30, .62, egim + (g1 - .5) * .22); float bant = gur(float2(i.ws.y * .045 + g1 * 2.4, g3 * 5)); float3 kr = lerp(float3(.128,.122,.114), float3(.235,.212,.180), saturate(g3 * .55 + bant * .65 - .1)) * lerp(.80, 1.18, g4);
                    Y a = oku3(4, i.ws / 11.0, DX / 11.0, DY / 11.0, n, b, kr, .82), u = oku3(5, i.ws / float3(75, 58, 75) + float3(0, g3 * 1.3 + g1 * .12, 0), DX / float3(75, 58, 75), DY / float3(75, 58, 75), n, b, kr, .88);
                    // ikinci, daha iri ve eğik katman: aynı desen uçurum boyunca tekrar etmez
                    float3 iri = float3(i.ws.x, i.ws.y + (i.ws.x - i.ws.z) * .16, i.ws.z) / 197.0 + .37; Y u2 = oku3(5, iri, DX / 197.0, DY / 197.0, n, b, kr, .88); float kr2 = lerp(smoothstep(.35, .65, gur(xz * .0041 + i.ws.y * .006)) * .8 + .1, .94, smoothstep(200, 800, uz)); u.r = lerp(u.r, u2.r, kr2); u.n = lerp(u.n, u2.n, kr2); u.m = lerp(u.m, u2.m, kr2);     // uzakta küçük karo sıralanıp tuğla gibi görünmesin
                    Y c = a; float lu = dot(u.r, W) / dot(kr, W); c.r = a.r * lerp(1, lu, lerp(.45, .85, dik)); c.r = lerp(c.r, kr * lerp(1, lu, .95), uzak * .65); c.n = a.n * lerp(1, .35, uzak) + u.n * lerp(.55, 1.25, dik); c.m.r = a.m.r * lerp(1, u.m.r, .9);
                    // yosun ve toz yalnız üst yüzlere tutunur
                    float yosun = smoothstep(.55, .85, n.y + c.n.y * .3) * smoothstep(.45, .7, g2 * .5 + g1 * .5) * (1 - kar); c.r = lerp(c.r, cimenR * 1.1, yosun * .55);
                    float al = smoothstep(.0, .35, wKaya * 1.35 - (1 - a.m.b) * .35); r = lerp(r, c.r, al); dn = lerp(dn, c.n, al); m = lerp(m, c.m, al);
                }
                UNITY_BRANCH if (kar > .01)
                {
                    Y a = oku(6, uv * 1.4, DX.xz / 6.4, DY.xz / 6.4, float3(.70,.73,.78), .8); float al = smoothstep(.05, .45, kar * 1.45 - m.b * .45); float ks = smoothstep(12, 110, uz); a.m = lerp(a.m, float3(1, .6, .5), ks); float ruz = saturate(g2 * .55 + g4 * .30 + gur(float2(xz.x * .021 + i.ws.y * .05, xz.y * .006)) * .35 - .1); a.r = lerp(a.r, float3(.70,.73,.78), ks * .95) * lerp(float3(.74,.80,.88), float3(1.05,1.04,1.02), ruz); r = lerp(r, a.r, al); dn = lerp(dn, float3(a.n.x, 0, a.n.y) * .45 * (1 - ks * .95) + dn * .22, al); m = lerp(m, float3(lerp(a.m.r, 1, .4), .55, a.m.b), al);     // rüzgârın savurduğu kar: iri dalga, uzakta karo izi yok
                }
                float islak = _KumUst > 0 ? 1 - smoothstep(.2, 2.2, i.ws.y + (g2 - .5)) : 0; r *= lerp(1, .52, islak); float pur = lerp(m.g, .28, islak);          // dalganın ıslattığı kum
                r *= _Ton.rgb; float3 N = normalize(n + dn * lerp(1.0, .75, uzak) * (1 - i.c.r * .45));
                float2 ek = GetNormalizedScreenSpaceUV(i.cs); float3 bak = (_WorldSpaceCameraPos - i.ws) / uz;
                Light L = GetMainLight(TransformWorldToShadowCoord(i.ws)); float golge = min(L.shadowAttenuation, i.c.b); float dogrudanAO = 1, ao = min(m.r, i.c.a);
                #if defined(_SCREEN_SPACE_OCCLUSION)
                AmbientOcclusionFactor sao = GetScreenSpaceAmbientOcclusion(ek); ao = min(ao, sao.indirectAmbientOcclusion); dogrudanAO = sao.directAmbientOcclusion;
                #endif
                float nl = saturate(dot(N, L.direction)); float3 H = normalize(L.direction + bak); float ps = max(.18, pur); float fr = .04 + .96 * pow(1 - saturate(dot(bak, H)), 5);
                float3 gun = L.color * golge * dogrudanAO; float3 isik = gun * nl + SampleSH(N) * ao;
                // Yamaçtan seken ışık: gölgedeki vadi zifiri kalmaz
                isik += L.color * .045 * saturate(.6 - N.y * .35) * ao * float3(1, .93, .82);
                float3 renk = r * isik + gun * nl * min(ggx(saturate(dot(N, H)), ps) * fr * .25 / max(.15, saturate(dot(N, bak)) * .7 + .3), 6);
                #if defined(_ADDITIONAL_LIGHTS)
                InputData inputData = (InputData)0; inputData.positionWS = i.ws; inputData.normalizedScreenSpaceUV = ek;
                uint adet = GetAdditionalLightsCount();
                LIGHT_LOOP_BEGIN(adet)
                    Light e = GetAdditionalLight(lightIndex, i.ws);
                    renk += r * e.color * e.distanceAttenuation * saturate(dot(N, e.direction));
                LIGHT_LOOP_END
                #endif
                // Hava perspektifi: uzaklaştıkça mavi, güneşe bakarken sıcak; alçakta yoğun, zirvede ince
                float3 yon = -bak; float alcak = exp(-max(0, (i.ws.y + _WorldSpaceCameraPos.y) * .5) / 420.0);
                float pus = 1 - exp(-uz * uz * unity_FogParams.x * unity_FogParams.x * 1.443 * (.55 + .75 * alcak)); float gunes = pow(saturate(dot(yon, L.direction)), 5);
                return half4(lerp(renk, unity_FogColor.rgb + L.color * gunes * .10, saturate(pus)), 1);
            }
            ENDHLSL
        }
        Pass
        {
            Tags { "LightMode"="ShadowCaster" } ColorMask 0
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"
            float3 _LightDirection;
            struct A { float4 p:POSITION; float3 n:NORMAL; };
            float4 vert(A i):SV_POSITION { float4 c = TransformWorldToHClip(ApplyShadowBias(TransformObjectToWorld(i.p.xyz), TransformObjectToWorldNormal(i.n), _LightDirection)); return ApplyShadowClamping(c); }
            half4 frag():SV_Target { return 0; }
            ENDHLSL
        }
        Pass
        {
            Tags { "LightMode"="DepthOnly" } ColorMask R
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            float4 vert(float4 p:POSITION):SV_POSITION { return TransformObjectToHClip(p.xyz); }
            half4 frag():SV_Target { return 0; }
            ENDHLSL
        }
        Pass
        {   // Ortam gölgesi (SSAO) araziyi de görsün
            Tags { "LightMode"="DepthNormals" }
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            struct A { float4 p:POSITION; float3 n:NORMAL; }; struct V { float4 cs:SV_POSITION; float3 n:TEXCOORD0; };
            V vert(A i) { V o; o.cs = TransformObjectToHClip(i.p.xyz); o.n = TransformObjectToWorldNormal(i.n); return o; }
            half4 frag(V i):SV_Target { return half4(NormalizeNormalPerPixel(i.n), 0); }
            ENDHLSL
        }
    }
}
