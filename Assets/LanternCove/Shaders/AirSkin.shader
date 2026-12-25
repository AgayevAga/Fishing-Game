// The skin of the great air bubble over the village on the sea floor, seen from inside and outside: nearly nothing in the
// middle, a slow shimmer towards the edge and where it meets the ground.
Shader "LanternCove/AirSkin"
{
    Properties { _Film ("Film", Range(0, 1)) = 0.4 }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent+30" }
        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha ZWrite Off Cull Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half _Film;
            CBUFFER_END
            float _LC_DeepLit;
            struct A { float4 p : POSITION; float3 n : NORMAL; };
            struct V { float4 cs : SV_POSITION; float3 ws : TEXCOORD0; float3 n : TEXCOORD1; float y : TEXCOORD2; };
            V vert(A v) { V o; o.ws = TransformObjectToWorld(v.p.xyz); o.n = TransformObjectToWorldNormal(v.n); o.y = v.p.y; o.cs = TransformWorldToHClip(o.ws); return o; }
            half4 frag(V i) : SV_Target
            {
                float3 v = GetWorldSpaceNormalizeViewDir(i.ws), n = normalize(i.n); half f = 1.0 - abs(dot(n, v)); float t = _Time.y;
                float w = n.y * 5.0 + sin(n.x * 6.0 + t * 0.21) * 0.6 + sin(n.z * 7.0 - t * 0.17 + n.y * 4.0) * 0.6;
                half3 film = 0.6 + 0.4 * cos(6.2832 * (w * 0.32 + t * 0.02 + float3(0.0, 0.33, 0.67)));
                half swirl = smoothstep(0.35, 1.0, sin(w * 3.1 + t * 0.3) * 0.5 + 0.5);
                half a = _Film * (0.10 + 0.22 * swirl + 0.7 * smoothstep(0.55, 1.0, f));
                a = max(a, 0.4 * smoothstep(0.035, 0.0, abs(i.y) / max(0.001, length(i.n)) * 0.5));
                return half4(lerp(film, half3(0.8, 0.96, 1.0), 0.45) * _LC_DeepLit, a);
            }
            ENDHLSL
        }
    }
}
