// Eklemeli ışıldak hüzmesi: UV.v lambada 0, menzilin ucunda 1; ışık boyca söner.
Shader "NUD36/Huzme"
{
    Properties { [HDR]_Renk("Renk", Color) = (1,0.95,0.8,1) }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "RenderType"="Transparent" }
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            Blend One One ZWrite Off Cull Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
            float4 _Renk;
            CBUFFER_END
            struct A { float4 p:POSITION; float3 n:NORMAL; float2 uv:TEXCOORD0; };
            struct V { float4 cs:SV_POSITION; float3 ws:TEXCOORD0; float3 n:TEXCOORD1; float2 uv:TEXCOORD2; };
            V vert(A i) { V o; o.ws = TransformObjectToWorld(i.p.xyz); o.cs = TransformWorldToHClip(o.ws); o.n = TransformObjectToWorldNormal(i.n); o.uv = i.uv; return o; }
            half4 frag(V i):SV_Target
            {
                float3 b = normalize(GetWorldSpaceViewDir(i.ws));
                float kenar = pow(abs(dot(normalize(i.n), b)), 1.6);
                float toz = .82 + .18 * sin(i.uv.y * 60 - _Time.y * .8 + sin(i.uv.x * 12));
                float boy = pow(saturate(1 - i.uv.y), 1.7) + .10 * saturate(1 - i.uv.y);
                float yakin = smoothstep(20, 420, distance(i.ws, _WorldSpaceCameraPos));   // hüzmenin içindeyken ekran beyazlamasın
                return half4(_Renk.rgb * kenar * boy * toz * lerp(.10, 1, yakin), 1);
            }
            ENDHLSL
        }
    }
}
