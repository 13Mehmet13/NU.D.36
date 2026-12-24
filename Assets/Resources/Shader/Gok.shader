// Gökyüzü: küp haritayı hep en keskin düzeyden okur. Unity'nin hazır gökyüzü gölgelendiricisi
// bazı yüzlerde bulanık düzeye geçip bulutların arasında keskin kenarlı bir leke bırakıyordu.
Shader "NUD36/Gok"
{
    Properties
    {
        _Tint("Ton", Color) = (.5,.5,.5,.5)
        _Exposure("Pozlama", Float) = 1
        _Rotation("Dönüş", Range(0,360)) = 0
        [NoScaleOffset] _Tex("Küp harita", Cube) = "grey" {}
    }
    SubShader
    {
        Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" }
        Cull Off ZWrite Off
        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            samplerCUBE _Tex; half4 _Tex_HDR; half4 _Tint; half _Exposure; float _Rotation;
            struct V { float4 cs:SV_POSITION; float3 y:TEXCOORD0; };
            V vert(float4 p:POSITION)
            {
                V o; float a = _Rotation * UNITY_PI / 180.0, s, c; sincos(a, s, c);
                float3 d = float3(mul(float2x2(c, -s, s, c), p.xz), p.y).xzy;
                o.cs = UnityObjectToClipPos(d); o.y = p.xyz; return o;
            }
            half4 frag(V i):SV_Target
            {
                half3 r = DecodeHDR(texCUBElod(_Tex, float4(i.y, 0)), _Tex_HDR);
                return half4(r * _Tint.rgb * unity_ColorSpaceDouble.rgb * _Exposure, 1);
            }
            ENDHLSL
        }
    }
}
