// Ağaç: yakında iğne kartlı gerçek ağ (_Uzak 0), uzakta 16x4 açıdan çekilmiş görüntüsü (_Uzak 1). İkisi de aynı ışığı görür.
Shader "NUD36/Agac"
{
    Properties
    {
        _Renk("Renk", 2D) = "white" {}  [Normal] _Norm("Normal", 2D) = "bump" {}
        _Uzak("Uzak görüntü", Float) = 0  _Igne("İğne kartı", Float) = 0  _Boy("Ağaç boyu", Float) = 18
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="AlphaTest" "RenderType"="TransparentCutout" }
        Cull Off
        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
        TEXTURE2D(_Renk); SAMPLER(sampler_Renk); TEXTURE2D(_Norm); SAMPLER(sampler_Norm); TEXTURE2D(_AraziGolge); SAMPLER(sampler_AraziGolge);
        float4 _AraziGolgeOlcek; float3 _AgacRenk;
        CBUFFER_START(UnityPerMaterial)
        float4 _Renk_TexelSize; float _Uzak, _Igne, _Boy;
        CBUFFER_END
        struct A { float4 p:POSITION; float3 n:NORMAL; float2 uv:TEXCOORD0; float2 k:TEXCOORD1; UNITY_VERTEX_INPUT_INSTANCE_ID };
        struct V { float4 cs:SV_POSITION; float2 uv:TEXCOORD0; float3 ws:TEXCOORD1; float3 n:TEXCOORD2; float4 k:TEXCOORD3; UNITY_VERTEX_INPUT_INSTANCE_ID };
        // Uzak ağaçlar bölge bölge tek ağda durur: köşe = ağacın dibi, normal = (cos, sin, ölçek), uv = kare köşesi
        // golge: güneş yönünden çizilir; değilse kameradan ve yalnız gerçek ağın bittiği yerden sonra
        void yer(A i, bool golge, float3 gunes, out float3 ws, out float2 uv, out float ka)
        {
            uv = i.uv; ka = i.k.x;
            if (_Uzak > .5)
            {
                float3 dip = i.p.xyz; float c = i.n.x, s = i.n.y, o = i.n.z; float3 orta = dip + float3(0, _Boy * .5 * o, 0), b0 = golge ? gunes : normalize(_WorldSpaceCameraPos - orta);
                float3 d = float3(b0.x * c - b0.z * s, b0.y, b0.x * s + b0.z * c); float az = atan2(d.z, d.x), el = asin(clamp(d.y, -1, 1));
                float a = round(az / 6.2831853 * 16), e = clamp(round(el / .436332), 0, 3); float t = a / 16 * 6.2831853, b = e * .436332;
                float3 r = float3(-sin(t), 0, cos(t)), u = float3(-sin(b) * cos(t), cos(b), -sin(b) * sin(t)); float H = _Boy * .52 * o;
                if (!golge && distance(dip + float3(0, 8, 0), _WorldSpaceCameraPos) < 110) H = 0;
                float3 y = r * i.uv.x * H * .5 + u * i.uv.y * H; ws = orta + float3(y.x * c + y.z * s, y.y, -y.x * s + y.z * c);
                uv = float2((fmod(a + 32, 16) + i.uv.x * .5 + .5) / 16, (e + i.uv.y * .5 + .5) / 4); ka = 1;
            }
            else
            {   // rüzgâr: gövde ağır ağır, dal uçları titreyerek
                ws = TransformObjectToWorld(i.p.xyz); float3 kok = float3(UNITY_MATRIX_M._m03, 0, UNITY_MATRIX_M._m23); float f = dot(kok, .13); float t = _Time.y;
                ws.xz += (sin(t * .9 + f) + .4 * sin(t * 2.3 + f * 2)) * .16 * i.k.y * float2(1, .4); ws.y += sin(t * 3.6 + dot(ws.xz, .9)) * .05 * i.k.y * _Igne;
            }
        }
        float3 uzakN(V i) { float3 l = SAMPLE_TEXTURE2D(_Norm, sampler_Norm, i.uv).rgb * 2 - 1; return normalize(float3(l.x * i.n.x + l.z * i.n.y, l.y, -l.x * i.n.y + l.z * i.n.x)); }
        void kes(V i, float a)
        {
            if (_Uzak + _Igne < .5) return; float2 tx = i.uv * _Renk_TexelSize.zw; float mip = max(0, .5 * log2(max(dot(ddx(tx), ddx(tx)), dot(ddy(tx), ddy(tx))))); clip(a * (1 + mip * .28) - .42);
        }
        ENDHLSL
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile_fog
            V vert(A i)
            {
                V o; UNITY_SETUP_INSTANCE_ID(i); UNITY_TRANSFER_INSTANCE_ID(i, o); float ka; yer(i, false, 0, o.ws, o.uv, ka);
                o.cs = TransformWorldToHClip(o.ws); o.n = _Uzak > .5 ? i.n : TransformObjectToWorldNormal(i.n); float3 kok = _Uzak > .5 ? i.p.xyz : float3(UNITY_MATRIX_M._m03, 0, UNITY_MATRIX_M._m23);
                float2 g = SAMPLE_TEXTURE2D_LOD(_AraziGolge, sampler_AraziGolge, kok.xz * _AraziGolgeOlcek.x + .5, 0).rg; o.k = float4(ka, g, frac(sin(dot(kok.xz, float2(12.9898, 78.233))) * 43758.5)); return o;
            }
            half4 frag(V i, bool on:SV_IsFrontFace) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(i); float4 t = SAMPLE_TEXTURE2D(_Renk, sampler_Renk, i.uv); kes(i, t.a);
                float3 n; if (_Uzak > .5) n = uzakN(i); else n = normalize(i.n);
                float yaprak = _Uzak > .5 ? smoothstep(.0, .02, t.g - t.r) : _Igne; float3 r = t.rgb * (_Uzak > .5 ? 1 : i.k.x); r *= lerp(1, lerp(float3(.62,.74,.70), float3(1.02,.92,.62), i.k.w) * _AgacRenk, yaprak);
                Light L = GetMainLight(TransformWorldToShadowCoord(i.ws)); float3 bak = normalize(_WorldSpaceCameraPos - i.ws); float g = min(L.shadowAttenuation, i.k.y);
                float nl = dot(n, L.direction), sar = saturate(nl * .75 + .25) * saturate(nl * 2 + 1); float arka = pow(saturate(dot(-bak, L.direction)), 4) * .55 * yaprak;     // güneşe karşı iğneler ışır
                float3 renk = r * (L.color * g * (lerp(saturate(nl), sar, yaprak) + arka) + SampleSH(n) * i.k.z);
                float uz = distance(i.ws, _WorldSpaceCameraPos), alcak = exp(-max(0, (i.ws.y + _WorldSpaceCameraPos.y) * .5) / 420.0), pus = 1 - exp(-uz * uz * unity_FogParams.x * unity_FogParams.x * 1.443 * (.55 + .75 * alcak)), gunes = pow(saturate(dot(-bak, L.direction)), 5);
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
            #pragma multi_compile_instancing
            float3 _LightDirection;
            V vert(A i) { V o = (V)0; UNITY_SETUP_INSTANCE_ID(i); UNITY_TRANSFER_INSTANCE_ID(i, o); float ka; yer(i, true, _LightDirection, o.ws, o.uv, ka); o.cs = TransformWorldToHClip(ApplyShadowBias(o.ws, _LightDirection, _LightDirection));
                #if UNITY_REVERSED_Z
                o.cs.z = min(o.cs.z, UNITY_NEAR_CLIP_VALUE);
                #else
                o.cs.z = max(o.cs.z, UNITY_NEAR_CLIP_VALUE);
                #endif
                return o; }
            half4 frag(V i) : SV_Target { kes(i, SAMPLE_TEXTURE2D(_Renk, sampler_Renk, i.uv).a); return 0; }
            ENDHLSL
        }
        Pass
        {
            Tags { "LightMode"="DepthNormals" }
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            V vert(A i) { V o = (V)0; UNITY_SETUP_INSTANCE_ID(i); UNITY_TRANSFER_INSTANCE_ID(i, o); float ka; yer(i, false, 0, o.ws, o.uv, ka); o.cs = TransformWorldToHClip(o.ws); o.n = _Uzak > .5 ? i.n : TransformObjectToWorldNormal(i.n); return o; }
            half4 frag(V i) : SV_Target { UNITY_SETUP_INSTANCE_ID(i); kes(i, SAMPLE_TEXTURE2D(_Renk, sampler_Renk, i.uv).a); float3 n = _Uzak > .5 ? uzakN(i) : normalize(i.n); return half4(n, 0); }
            ENDHLSL
        }
        Pass
        {
            Tags { "LightMode"="DepthOnly" } ColorMask R
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            V vert(A i) { V o = (V)0; UNITY_SETUP_INSTANCE_ID(i); float ka; yer(i, false, 0, o.ws, o.uv, ka); o.cs = TransformWorldToHClip(o.ws); return o; }
            half4 frag(V i) : SV_Target { kes(i, SAMPLE_TEXTURE2D(_Renk, sampler_Renk, i.uv).a); return i.cs.z; }
            ENDHLSL
        }
    }
}
