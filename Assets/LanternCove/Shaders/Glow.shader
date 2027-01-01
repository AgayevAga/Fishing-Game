// A soft round light, added on top of whatever is behind it: the lamps of Under seen from above at night.
Shader "LanternCove/Glow"
{
    Properties { _Color ("Color", Color) = (1, 0.78, 0.42, 1) _Power ("Power", Range(0, 2)) = 1 _Cover ("Cover what is behind", Range(0, 1)) = 0 }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent+10" }
        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            Blend One OneMinusSrcAlpha ZWrite Off Cull Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half4 _Color; half _Power; half _Cover;
            CBUFFER_END
            struct A { float4 p : POSITION; float2 uv : TEXCOORD0; };
            struct V { float4 cs : SV_POSITION; float2 uv : TEXCOORD0; float3 ws : TEXCOORD1; };
            V vert(A v) { V o; o.ws = TransformObjectToWorld(v.p.xyz); o.cs = TransformWorldToHClip(o.ws); o.uv = v.uv * 2.0 - 1.0; return o; }
            half4 frag(V i) : SV_Target
            {
                float2 q = i.uv + 0.07 * float2(sin(i.ws.z * 1.3 + _Time.y * 1.1), sin(i.ws.x * 1.1 + _Time.y * 0.9));
                half k = saturate(1.0 - length(q)); k = k * k * (0.55 + 0.9 * k);
                half a = saturate(k * _Power * 0.9); return half4(_Color.rgb * k * _Power * 0.9, a * _Cover);      // 0: only adds light. 1: also shows against a bright sky
            }
            ENDHLSL
        }
    }
}
