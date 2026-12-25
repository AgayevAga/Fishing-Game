// The sea round the village on the sea floor, painted on the inside of a big ball: dark blue below, light coming down
// from far above in slow slanting beams. It hides the sky and the clouds, and the fog runs into it (DayCycle).
Shader "LanternCove/DeepSea"
{
    Properties { _Beams ("Beams", Range(0, 1)) = 0.55 }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry+400" }
        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            Cull Front ZWrite On
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half _Beams;
            CBUFFER_END
            half4 _LC_DeepFog; float _LC_DeepLit;
            struct A { float4 p : POSITION; };
            struct V { float4 cs : SV_POSITION; float3 os : TEXCOORD0; };
            V vert(A v) { V o; o.os = v.p.xyz; o.cs = TransformObjectToHClip(v.p.xyz); return o; }
            half4 frag(V i) : SV_Target
            {
                float3 d = normalize(i.os); float t = _Time.y;
                half3 c = lerp(_LC_DeepFog.rgb * 0.62, _LC_DeepFog.rgb, smoothstep(-0.25, 0.06, d.y));
                c = lerp(c, half3(0.26, 0.66, 0.78) * _LC_DeepLit, smoothstep(0.12, 0.95, d.y) * 0.85);
                // beams: stripes round a point high up, fading towards the floor
                float2 q = d.xz / max(0.18, d.y + 0.28); float a = atan2(q.y + 0.7, q.x - 0.5);
                float b = sin(a * 17.0 + t * 0.11) * sin(a * 29.0 - t * 0.17 + 1.7) * 0.5 + 0.5;
                c += half3(0.3, 0.5, 0.5) * _LC_DeepLit * _Beams * smoothstep(0.62, 1.0, b) * smoothstep(0.02, 0.5, d.y) * smoothstep(1.0, 0.75, d.y);
                // the surface, a long way up: ripples of light
                float2 s = d.xz / max(0.25, d.y) * 7.0; float r = sin(s.x * 2.1 + t * 0.7 + sin(s.y * 1.7 + t * 0.4) * 1.6) * sin(s.y * 2.6 - t * 0.6 + sin(s.x * 1.3) * 1.4);
                c += half3(0.5, 0.75, 0.75) * _LC_DeepLit * smoothstep(0.55, 0.95, r) * smoothstep(0.72, 0.97, d.y) * 0.55;
                return half4(c, 1);
            }
            ENDHLSL
        }
    }
}
