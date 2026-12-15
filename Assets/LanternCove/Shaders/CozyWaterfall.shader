// Cartoon falling water / stream ribbon.
// UV.x runs across the ribbon (0..1), UV.y runs along it (metres / 3).
// Vertex alpha = how far down a falling sheet the point is (0 at the lip, 1 at the landing; 0 for flat streams).
Shader "LanternCove/CozyWaterfall"
{
    Properties
    {
        _Color ("Water", Color) = (0.55, 0.84, 0.95, 1)
        _DeepColor ("Inner lanes", Color) = (0.30, 0.62, 0.86, 1)
        _StreakColor ("Streaks", Color) = (0.95, 0.99, 1, 1)
        _FoamColor ("Foam", Color) = (1, 1, 1, 1)
        _InkColor ("Ink rim", Color) = (0.29, 0.2, 0.25, 1)
        _Speed ("Speed", Float) = 1.4
        _Density ("Streak density", Float) = 1.6
        _EdgeFoam ("Edge foam width", Range(0, 0.3)) = 0.14
        _Ink ("Ink rim width", Range(0, 0.1)) = 0.035
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry" "RenderPipeline" = "UniversalPipeline" }
        Pass
        {
            Name "Forward"
            Tags { "LightMode" = "UniversalForward" }
            Cull Off

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            struct Attributes { float4 positionOS : POSITION; float2 uv : TEXCOORD0; half4 color : COLOR; };
            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; half fog : TEXCOORD1; half fall : TEXCOORD2; };

            CBUFFER_START(UnityPerMaterial)
                half4 _Color, _DeepColor, _StreakColor, _FoamColor, _InkColor;
                float _Speed, _Density, _EdgeFoam, _Ink;
            CBUFFER_END

            Varyings vert(Attributes v)
            {
                Varyings o;
                float3 ws = TransformObjectToWorld(v.positionOS.xyz);
                float f = v.color.a;
                // Gentle shimmer, stronger and wobblier lower down a falling sheet.
                ws.xz += sin(_Time.y * 3.0 + v.uv.y * 6.0 + v.uv.x * 3.0) * (0.04 + 0.18 * f);
                ws.y += sin(_Time.y * 4.0 + v.uv.x * 9.0) * 0.03 * (1 - f);
                o.positionCS = TransformWorldToHClip(ws);
                o.uv = v.uv;
                o.fall = f;
                o.fog = ComputeFogFactor(o.positionCS.z);
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                float x = i.uv.x, f = i.fall;
                float lane = 0.5 + 0.5 * sin(x * 19.0 + 0.6);
                // Streaks scroll faster and stretch as the water speeds up; smooth per-lane phase, no blocky tiles.
                float v = i.uv.y * _Density / (1.0 + 0.8 * f) - _Time.y * _Speed * (1.0 + 1.2 * f);
                float wob = sin(x * 11.0) * 0.22 + sin(x * 27.0 + 1.7) * 0.09 + sin(x * 5.3 + 0.4) * 0.3;
                float n = frac(v + wob);
                float streak = smoothstep(0.48, 0.54, n) * (1.0 - smoothstep(0.76, 0.84, n));

                half3 body = lerp(_DeepColor.rgb, _Color.rgb, 0.45 + 0.55 * abs(x - 0.5) * 2.0);
                half3 col = lerp(body, _StreakColor.rgb, streak * (0.55 + 0.45 * lane));

                // White curl right at the lip.
                float curl = (1.0 - smoothstep(0.0, 0.07, f)) * step(0.001, f);
                col = lerp(col, _FoamColor.rgb, curl * 0.85);

                // Churning foam toward the landing, broken into blobs.
                float blobs = 0.5 + 0.5 * sin(x * 23.0 + i.uv.y * 9.0 - _Time.y * 7.0) * sin(x * 13.0 - _Time.y * 3.0);
                float foam = smoothstep(0.62, 0.95, f + blobs * 0.25);
                col = lerp(col, _FoamColor.rgb, foam);

                // Foamy edges, then a thin ink rim to match the outlined art.
                float ew = _EdgeFoam * (1.0 + f);
                float edge = smoothstep(0.0, ew, x) * smoothstep(1.0, 1.0 - ew, x);
                col = lerp(_FoamColor.rgb, col, edge);
                float ink = 1.0 - step(_Ink, x) * step(x, 1.0 - _Ink);
                col = lerp(col, _InkColor.rgb, ink);

                Light l = GetMainLight();
                half3 lit = col * (l.color * 0.55 + SampleSH(half3(0, 1, 0)) * 0.9);
                lit = MixFog(lit, i.fog);
                return half4(lit, 1);
            }
            ENDHLSL
        }
    }
}
