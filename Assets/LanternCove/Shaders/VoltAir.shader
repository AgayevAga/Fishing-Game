// Soft see-through air for Thunder Isle (VoltStage), three things from one shader: rain hanging under the storm (_Streaks 1),
// a low wall of light that runs over the island (_Streaks 0) and the round glow of a lamp (_Disc 1). uv.y is 0 at the top.
Shader "LanternCove/VoltAir"
{
    Properties
    {
        [HDR] _Color ("Colour", Color) = (0.1, 0.07, 0.25, 0.5)
        _Streaks ("Streaks", Range(0, 1)) = 1
        _Disc ("Round glow", Range(0, 1)) = 0
        [Enum(UnityEngine.Rendering.BlendMode)] _Dst ("Blend with", Float) = 10
    }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent+5" }
        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            Blend SrcAlpha [_Dst] ZWrite Off Cull Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half4 _Color; half _Streaks, _Disc, _Dst;
            CBUFFER_END
            struct A { float4 p : POSITION; float2 uv : TEXCOORD0; };
            struct V { float4 cs : SV_POSITION; float2 uv : TEXCOORD0; };
            V vert(A v) { V o; o.cs = TransformObjectToHClip(v.p.xyz); o.uv = v.uv; return o; }
            float Hash(float2 p) { p = frac(p * float2(123.34, 456.21)); p += dot(p, p + 45.32); return frac(p.x * p.y); }
            float Noise(float2 p, float wide) { float2 i = floor(p), f = frac(p); f = f * f * (3 - 2 * f); float x1 = fmod(i.x + 1, wide), x0 = fmod(i.x, wide); return lerp(lerp(Hash(float2(x0, i.y)), Hash(float2(x1, i.y)), f.x), lerp(Hash(float2(x0, i.y + 1)), Hash(float2(x1, i.y + 1)), f.x), f.y); }
            half4 frag(V i) : SV_Target
            {
                half a; float u = i.uv.x, v = i.uv.y;
                if (_Disc > 0.5) { half r = saturate(1 - 2 * length(i.uv - 0.5)); a = r * r * r; }
                else
                {
                    float fall = v * 2.2 - _Time.y * 0.9;                 // two sheets, a broad one and a fine one, falling at their own pace; whole numbers round the ring, so there is no seam
                    half streak = smoothstep(0.3, 0.8, 0.6 * Noise(float2(u * 90, fall), 90) + 0.4 * Noise(float2(u * 260, fall * 1.7 + 7), 260));
                    half rain = streak * smoothstep(0, 0.06, v) * (1 - 0.55 * v) * smoothstep(1, 0.9, v), wall = v * v * smoothstep(1, 0.96, v);
                    a = lerp(wall, rain, _Streaks);
                }
                return half4(_Color.rgb, saturate(a * _Color.a));
            }
            ENDHLSL
        }
    }
}
