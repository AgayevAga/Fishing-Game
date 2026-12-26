// The piece of sea the Landlord drags along when he breaks into the air of Under (SeaSleeve.cs). Colour alpha = how much of it is there, uv.y = metres along it.
Shader "LanternCove/SeaSleeve"
{
    Properties { _Color ("Water", Color) = (0.2, 0.55, 0.78, 0.34) _Foam ("Foam", Color) = (0.9, 0.99, 1, 0.9) }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent+5" }
        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha ZWrite Off Cull Back
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half4 _Color, _Foam;
            CBUFFER_END
            struct A { float4 p : POSITION; float3 n : NORMAL; float2 uv : TEXCOORD0; half4 c : COLOR; };
            struct V { float4 cs : SV_POSITION; float3 ws : TEXCOORD0; float3 n : TEXCOORD1; float2 uv : TEXCOORD2; half a : TEXCOORD3; half fog : TEXCOORD4; };
            V vert(A v) { V o; o.ws = TransformObjectToWorld(v.p.xyz); o.n = TransformObjectToWorldNormal(v.n); o.uv = v.uv; o.a = v.c.a; o.cs = TransformWorldToHClip(o.ws); o.fog = ComputeFogFactor(o.cs.z); return o; }
            half4 frag(V i) : SV_Target
            {
                float t = _Time.y, turn = i.uv.x * 6.2832; float rim = 1.0 - saturate(abs(dot(normalize(i.n), normalize(_WorldSpaceCameraPos - i.ws))));
                float w = sin(turn * 4.0 + sin(i.uv.y * 0.55 + t * 1.3) * 1.6) * 0.5 + sin(turn * 7.0 - i.uv.y * 0.35 + t * 2.1) * 0.5;      // long streaks that run along with him
                half foam = saturate(smoothstep(0.62, 0.86, rim) + 0.55 * smoothstep(0.74, 0.82, w)); half4 c = lerp(_Color, _Foam, foam); c.a *= i.a; c.rgb = MixFog(c.rgb, i.fog); return c;
            }
            ENDHLSL
        }
    }
}
