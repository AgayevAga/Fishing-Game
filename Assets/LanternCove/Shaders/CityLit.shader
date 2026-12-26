// Everything in Fathom that shines by itself, in one material: lamp bulbs, windows with somebody behind them, shop windows, neon, the great lamp.
// uv0.y: 0 lamp, 1 window, 2 round window, 3 shop window, 4 neon, 5 the great lamp, 6 a crack in the glass (never goes out). uv0.x: which one (whole part), across (rest).
Shader "LanternCove/CityLit"
{
    Properties { _Gain ("Brightness", Range(0, 3)) = 1.25 }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }
        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Color.hlsl"
        CBUFFER_START(UnityPerMaterial)
            half _Gain;
        CBUFFER_END
        ENDHLSL
        Pass
        {
            Name "Lit"
            Tags { "LightMode" = "UniversalForward" }
            Cull Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #include "CityPower.hlsl"
            struct A { float4 p : POSITION; float3 n : NORMAL; half4 c : COLOR; float2 uv : TEXCOORD0; };
            struct V { float4 cs : SV_POSITION; float3 ws : TEXCOORD0; float3 n : TEXCOORD1; half3 c : TEXCOORD2; float3 uvf : TEXCOORD3; };
            V vert(A v)
            {
                V o; o.ws = TransformObjectToWorld(v.p.xyz); o.n = TransformObjectToWorldNormal(v.n); o.cs = TransformWorldToHClip(o.ws); o.c = v.c.rgb;
                #if !defined(UNITY_COLORSPACE_GAMMA)
                o.c = SRGBToLinear(o.c);
                #endif
                o.uvf = float3(v.uv, ComputeFogFactor(o.cs.z)); return o;
            }
            float H(float n) { return frac(sin(n * 127.1 + 3.7) * 43758.5453); }
            half4 frag(V i) : SV_Target
            {
                int kind = (int)floor(i.uvf.y); float id = floor(i.uvf.x), seed = H(id + kind * 7.0), t = _Time.y; float2 p = float2(i.uvf.x - id, i.uvf.y - kind);
                half on = CityOn(i.ws, seed); half3 dark = i.c * 0.05 + half3(0.012, 0.03, 0.065), c = i.c * _Gain; float2 w = fwidth(i.uvf.xy);
                float face = saturate(dot(normalize(i.n), GetWorldSpaceNormalizeViewDir(i.ws)));
                if (kind == 0) c *= 0.75 + 0.45 * face;
                else if (kind == 5) { c *= (0.8 + 0.7 * face) * (0.92 + 0.08 * sin(t * 2.3)); on = _CityLamp; }
                else if (kind == 4) c *= 1.25 + 0.12 * sin(t * 31.0 + id) * step(0.9, H(floor(t * 5.0) + id));
                else if (kind == 6) { c = i.c * (0.7 + 0.3 * sin(t * 1.7 + id)); on = 1; }
                else if (kind == 3)
                {
                    // a shop: a bright back wall, two shelves with things on them, somebody walking about behind
                    float2 s = float2(p.x * 9.0 + seed * 5.0, p.y); float k = floor(s.x), top = 0.42 + 0.17 * H(k + id); half shelf = step(abs(p.y - 0.36), 0.018) + step(abs(p.y - 0.7), 0.014);
                    half ware = step(0.37, p.y) * step(p.y, top) * step(abs(frac(s.x) - 0.5), 0.3) + step(0.71, p.y) * step(p.y, 0.76 + 0.12 * H(k * 3.0 + id)) * step(abs(frac(s.x) - 0.5), 0.26);
                    c *= 0.72 + 0.5 * p.y; c = lerp(c, c * (0.35 + 0.6 * half3(H(k), H(k + 9.0), H(k + 17.0))), saturate(ware)); c = lerp(c, c * 0.28, saturate(shelf));
                    float x = 0.5 + 0.42 * sin(t * 0.21 + id); half man = max(step(abs(p.x - x) * 1.6, 0.17) * step(p.y, 0.5), step(length((p - float2(x, 0.58)) * float2(1.5, 1.0)), 0.13)); c *= 1.0 - 0.55 * man;
                }
                else
                {
                    // a flat: one in four is dark, some have curtains, in some somebody goes to and fro
                    half home = step(0.26, seed); float r = H(id * 3.1 + 1.0), x = 0.5 + 0.36 * sin(t * (0.12 + 0.2 * r) + id * 2.0);
                    c *= (0.62 + 0.55 * p.y) * (0.75 + 0.45 * H(id * 1.7)); c = lerp(c, c * half3(1.0, 0.72, 0.55), step(0.8, r));
                    half man = max(smoothstep(0.17, 0.15, abs(p.x - x)) * step(p.y, 0.36), smoothstep(0.15, 0.13, length((p - float2(x, 0.45)) * float2(1.0, 1.15)))); c *= 1.0 - 0.6 * man * step(r, 0.3);
                    c *= 1.0 - 0.32 * step(0.45, r) * step(r, 0.7) * smoothstep(0.24, 0.3, abs(p.x - 0.5) + 0.05 * sin(p.y * 9.0));
                    half bar = max(smoothstep(0.04 + w.x, 0.03, abs(p.x - 0.5)), smoothstep(0.035 + w.y, 0.025, abs(p.y - (kind == 2 ? 0.5 : 0.56)))); c *= 1.0 - 0.72 * bar; on *= home;
                    dark += half3(0.02, 0.05, 0.09) * smoothstep(0.1, 0.0, abs(frac(p.x + p.y * 0.6) - 0.4));
                }
                return half4(MixFog(lerp(dark, c, on), i.uvf.z), 1);
            }
            ENDHLSL
        }
        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }
            ColorMask R Cull Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            float4 vert(float4 p : POSITION) : SV_POSITION { return TransformObjectToHClip(p.xyz); }
            half4 frag() : SV_Target { return 0; }
            ENDHLSL
        }
    }
}
