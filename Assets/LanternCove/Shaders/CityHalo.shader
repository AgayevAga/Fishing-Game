// The soft shine round every street lamp of Fathom and the two slow beams of the great lamp: one mesh, one draw call (CityLights).
// Every corner sits in the middle of its lamp; uv0 says which corner, uv1.x how wide, uv1.y 0 a shine, 1 a beam (uv0.y along it, alpha which one).
Shader "LanternCove/CityHalo"
{
    Properties { _Gain ("Brightness", Range(0, 2)) = 0.42 }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent+20" }
        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            Blend One One ZWrite Off Cull Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Color.hlsl"
            #include "CityPower.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half _Gain;
            CBUFFER_END
            struct A { float4 p : POSITION; half4 c : COLOR; float2 uv : TEXCOORD0; float2 k : TEXCOORD1; };
            struct V { float4 cs : SV_POSITION; float2 uv : TEXCOORD0; half4 c : TEXCOORD1; };
            V vert(A v)
            {
                V o; float3 at = TransformObjectToWorld(v.p.xyz), mid = at, eye = _WorldSpaceCameraPos - at; float d = length(eye); half on; o.uv = v.uv;
                if (v.k.y < 0.5)
                {
                    at += (UNITY_MATRIX_V[0].xyz * v.uv.x + UNITY_MATRIX_V[1].xyz * v.uv.y) * v.k.x + eye / max(d, 0.1) * 0.35;
                    on = v.k.x > 5.0 ? _CityLamp : CityOn(mid, 0.5); on *= smoothstep(0.6, 3.0, d);
                }
                else
                {
                    // a beam: a long thin wedge from the lamp, turning, always showing you its flat side
                    float a = _Time.y * 0.22 + v.c.a * 6.2832; float3 way = normalize(float3(cos(a), 0.13, sin(a))), side = normalize(cross(way, eye)); at += way * (v.uv.y * 88.0 + 3.0) + side * v.uv.x * (2.0 + v.uv.y * v.k.x); on = _CityLamp * 0.5;
                }
                o.cs = TransformWorldToHClip(at); half3 c = v.c.rgb;
                #if !defined(UNITY_COLORSPACE_GAMMA)
                c = SRGBToLinear(c);
                #endif
                o.c = half4(c * (on * _Gain * exp(-d * 0.006)), v.k.y); return o;
            }
            half4 frag(V i) : SV_Target
            {
                half k = saturate(1.0 - length(i.uv)); k = k * k * (0.35 + 0.65 * k); if (i.c.a > 0.5) k = saturate(1.0 - i.uv.x * i.uv.x) * (1.0 - i.uv.y) * (1.0 - i.uv.y) * 0.6;
                return half4(i.c.rgb * k, 0);
            }
            ENDHLSL
        }
    }
}
