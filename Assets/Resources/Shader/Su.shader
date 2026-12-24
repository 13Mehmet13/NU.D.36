// Deniz ve nehir: dalga normali, fresnel ile gökyüzü yansıması, güneş/ay parıltısı, kıyı köpüğü.
Shader "NUD36/Su"
{
    Properties
    {
        _Derin("Derin renk", Color) = (0.012,0.060,0.078,1)
        _Sig("Sığ renk", Color) = (0.06,0.21,0.20,1)
        _Gok("Gökyüzü", CUBE) = "" {}
        _GokSiddet("Yansıma şiddeti", Float) = 1
        _GokDonus("Gökyüzü dönüşü", Float) = 0
        _Dalga("Dalga", Float) = 1
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent-100" "RenderType"="Transparent" }
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha ZWrite On
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareOpaqueTexture.hlsl"
            TEXTURECUBE(_Gok); SAMPLER(sampler_Gok);
            CBUFFER_START(UnityPerMaterial)
            float4 _Derin, _Sig; float _GokSiddet, _GokDonus, _Dalga;
            CBUFFER_END
            struct V { float4 cs:SV_POSITION; float3 ws:TEXCOORD0; float f:TEXCOORD1; };
            V vert(float4 p:POSITION) { V o; o.ws = TransformObjectToWorld(p.xyz); o.cs = TransformWorldToHClip(o.ws); o.f = ComputeFogFactor(o.cs.z); return o; }
            float hash(float2 p) { return frac(sin(dot(p, float2(127.1, 311.7))) * 43758.5453); }
            float gur(float2 p) { float2 i=floor(p),f=frac(p); f=f*f*(3-2*f); return lerp(lerp(hash(i),hash(i+float2(1,0)),f.x),lerp(hash(i+float2(0,1)),hash(i+1),f.x),f.y); }
            float yuk(float2 p, float uzak)
            {
                float t = _Time.y, h = 0;
                h += gur(p * 0.045 + t * float2(.22,.13)) * 2.2;
                h += gur(p * 0.13 - t * float2(.25,.38)) * 0.95;
                h += gur(p * 0.41 + t * float2(.7,-.4)) * 0.34 * uzak;
                h += gur(p * 1.3 - t * float2(.9,.8)) * 0.10 * uzak * uzak;
                return h;
            }
            half4 frag(V i):SV_Target
            {
                float3 bak = GetWorldSpaceViewDir(i.ws); float d = length(bak); bak /= d;
                float uzak = saturate(1 - d / 1500), yakin = saturate(1 - d / 260); float t = _Time.y; float2 xz = i.ws.xz;
                float e = lerp(3.5, 0.6, uzak);
                float h0 = yuk(xz, uzak), hx = yuk(xz + float2(e,0), uzak), hz = yuk(xz + float2(0,e), uzak);
                float2 eg = float2(h0-hx, h0-hz) / e * _Dalga * lerp(.30,1,uzak);
                // rüzgârın çizdiği ince kırışıklar yalnız yakında; meltem lekeleri yüzeyi yer yer durgunlaştırır
                float meltem = lerp(.45, 1.25, gur(xz * .0065 + t * .02)); eg *= meltem;
                eg += (float2(gur(xz * 3.1 + t * 1.6), gur(xz * 3.1 + 40 - t * 1.4)) - .5) * .42 * yakin * _Dalga;
                float3 n = normalize(float3(eg.x, 1.4, eg.y));
                float fr = 0.02 + 0.98 * pow(1 - saturate(dot(n, bak)), 5); fr *= lerp(.72, 1, uzak);
                float3 r = reflect(-bak, n); r.y = abs(r.y);
                float a = _GokDonus * 0.0174533; float3 rr = float3(r.x*cos(a) - r.z*sin(a), r.y, r.x*sin(a) + r.z*cos(a));
                float3 gok = SAMPLE_TEXTURECUBE_LOD(_Gok, sampler_Gok, rr, lerp(3.2, 1.4, uzak)).rgb; gok = min(gok, 6) * _GokSiddet;
                Light L = GetMainLight(TransformWorldToShadowCoord(i.ws)); float3 amb = SampleSH(float3(0,1,0));
                float2 ek = i.cs.xy / _ScaledScreenParams.xy; float zs = LinearEyeDepth(SampleSceneDepth(ek), _ZBufferParams);
                float derinlik = max(0, zs - i.cs.w);
                // Dibin kırılması: sığda dip görünür, kırmızı ışık önce soğurulur
                float2 kir = ek + n.xz * .035 * saturate(derinlik * .3) / max(1, d * .02); float zk = LinearEyeDepth(SampleSceneDepth(kir), _ZBufferParams); if (zk < i.cs.w) { kir = ek; zk = zs; }
                float dk = max(0, zk - i.cs.w); float3 gec = exp(-dk * float3(.50,.21,.18));
                float3 isikli = L.color * saturate(L.direction.y + .15) * .9 + amb;
                float3 govde = lerp(_Derin.rgb, _Sig.rgb, exp(-dk * .17)) * isikli * (1 + saturate(h0 - 2.2) * .35 * uzak);
                govde = lerp(govde, SampleSceneColor(kir), gec);
                float3 yari = normalize(L.direction + bak); float ns = saturate(dot(n, yari));
                float parilti = (pow(ns, 700) * 6 + pow(ns, 90) * .16) * L.shadowAttenuation;
                // Köpük: kıyıda ilerleyip çekilen çizgi, açıkta yalnız dalga sırtında kırılan beyazlık
                float dan = gur(xz * .9 + t * .25) * .55 + gur(xz * 2.7 - t * .4) * .45;
                float kiyi = saturate(1 - derinlik / (2.2 + 1.2 * sin(t * .55 + gur(xz * .03) * 6))) * smoothstep(.36, .70, dan + saturate(1 - derinlik) * .25);
                float sirt = smoothstep(2.95, 3.35, h0 + (dan - .5) * .9) * smoothstep(.45, .75, dan) * .55 * uzak * _Dalga; float kopuk = saturate(kiyi + sirt);
                float gl = dot(L.color, float3(.3,.6,.1)); float3 kopukR = lerp(L.color, gl.xxx, .65) * .42 * saturate(L.direction.y + .25) * lerp(.5, 1, L.shadowAttenuation) + amb * .75;
                float3 renk = lerp(govde, gok, fr) + min(L.color * parilti, 9); renk = lerp(renk, kopukR, kopuk);
                // Araziyle aynı hava perspektifi: kıyı ile deniz arasında renk basamağı kalmaz
                float alcak = exp(-max(0, _WorldSpaceCameraPos.y * .5) / 420.0), pus = 1 - exp(-d * d * unity_FogParams.x * unity_FogParams.x * 1.443 * (.55 + .75 * alcak)); float gunes = pow(saturate(dot(-bak, L.direction)), 5);
                return half4(lerp(renk, unity_FogColor.rgb + L.color * gunes * .10, saturate(pus)), saturate(derinlik * 2.5 + kopuk));
            }
            ENDHLSL
        }
    }
}
