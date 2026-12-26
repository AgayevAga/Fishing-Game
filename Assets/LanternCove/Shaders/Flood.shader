// The sea on the floor of Under: a thin sheet that follows the ground, with foam where it ends. uv.x = height of the ground, uv.y = a little noise.
Shader "LanternCove/Flood"
{
    Properties { _Level ("Level (world y)", Float) = -9 _Color ("Water", Color) = (0.3, 0.66, 0.82, 0.72) _Foam ("Foam", Color) = (0.92, 0.99, 1, 0.95) }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent-20" }
        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha ZWrite Off Cull Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float _Level; half4 _Color, _Foam;
            CBUFFER_END
            float _LC_DeepLit;
            struct A { float4 p : POSITION; float2 uv : TEXCOORD0; };
            struct V { float4 cs : SV_POSITION; float3 ws : TEXCOORD0; float d : TEXCOORD1; half fog : TEXCOORD2; };
            V vert(A v)
            {
                V o; o.d = _Level - v.uv.x - v.uv.y; o.ws = TransformObjectToWorld(v.p.xyz); o.ws.y = v.uv.x + 0.04 + clamp(_Level - v.uv.x, 0.0, 0.5);
                o.ws.y += sin(o.ws.x * 1.3 + _Time.y * 2.0) * sin(o.ws.z * 1.1 - _Time.y * 1.6) * 0.02; o.cs = TransformWorldToHClip(o.ws); o.fog = ComputeFogFactor(o.cs.z); return o;
            }
            half4 frag(V i) : SV_Target
            {
                float t = _Time.y; float w = sin(i.ws.x * 2.1 + t * 0.9 + sin(i.ws.z * 1.7 - t * 0.6)) * 0.5 + sin(i.ws.z * 2.6 - t * 0.7 + sin(i.ws.x * 1.3)) * 0.5;
                float d = i.d + w * 0.006; clip(d);
                half foam = smoothstep(0.03, 0.022, d) + 0.45 * smoothstep(0.80, 0.86, w); half4 c = lerp(_Color, _Foam, saturate(foam)); c.rgb *= lerp(0.55, 1.0, saturate(_LC_DeepLit));
                c.rgb = MixFog(c.rgb, i.fog); return c;
            }
            ENDHLSL
        }
    }
}
