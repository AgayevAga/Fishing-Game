// A soap bubble for the toon world: clear in the middle, rainbow film toward the edge, an ink line round it and
// two painted highlights. Seen from inside it is only a shimmer.
Shader "LanternCove/Bubble"
{
    Properties
    {
        _Tint ("Tint", Color) = (0.86, 0.95, 1, 1)
        _Ink ("Ink", Color) = (0.3, 0.22, 0.4, 1)
        _Clear ("Middle opacity", Range(0, 1)) = 0.1
        _Film ("Film opacity", Range(0, 1)) = 0.62
    }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent+20" }
        Pass
        {
            Name "Bubble"
            Tags { "LightMode" = "UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Back

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _Tint, _Ink;
                half _Clear, _Film;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Varyings { float4 positionCS : SV_POSITION; float3 positionWS : TEXCOORD0; float3 normalWS : TEXCOORD1; half fog : TEXCOORD2; };

            Varyings vert(Attributes v)
            {
                Varyings o; UNITY_SETUP_INSTANCE_ID(v);
                o.positionWS = TransformObjectToWorld(v.positionOS.xyz); o.normalWS = TransformObjectToWorldNormal(v.normalOS);
                o.positionWS += o.normalWS * sin(_Time.y * 2.3 + dot(o.positionWS, float3(2.1, 3.3, 1.7))) * 0.012;
                o.positionCS = TransformWorldToHClip(o.positionWS); o.fog = ComputeFogFactor(o.positionCS.z); return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                float3 n = normalize(i.normalWS), v = GetWorldSpaceNormalizeViewDir(i.positionWS);
                half f = 1.0 - saturate(dot(n, v));
                float t = f * 1.5 + n.y * 0.35 + sin(i.positionWS.x * 1.3 + n.x * 3.0 + _Time.y * 0.5) * 0.14 + _Time.y * 0.05;
                half3 film = lerp(_Tint.rgb, 0.62 + 0.42 * cos(6.2832 * (t + float3(0.0, 0.33, 0.67))), 0.6);
                half a = _Clear + _Film * smoothstep(0.25, 0.95, f);
                half ink = smoothstep(0.80, 0.90, f);
                half3 c = lerp(film, _Ink.rgb, ink * 0.8); a = max(a, ink * 0.85);
                // painted highlights, fixed to the way you look at it
                float3 r = normalize(cross(float3(0, 1, 0), v)), u = cross(v, r); float2 s = float2(dot(n, r), dot(n, u));
                half shine = smoothstep(0.03, 0.0, length((s - float2(-0.42, 0.46)) * float2(1.0, 0.72)) - 0.13) + 0.7 * smoothstep(0.03, 0.0, length(s - float2(0.46, -0.5)) - 0.05);
                Light l = GetMainLight(); half day = saturate(dot(l.color, half3(0.3, 0.59, 0.11)) * 0.75 + dot(SampleSH(n), half3(0.3, 0.59, 0.11)) * 0.7 + 0.12);
                c = lerp(c, half3(1, 1, 1), saturate(shine)) * day; a = max(a, saturate(shine) * 0.95);
                return half4(MixFog(c, i.fog), a);
            }
            ENDHLSL
        }
    }
}
