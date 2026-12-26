// Fathom (CityBlocks): the toon look of CozyToon with the light of the town on it, and the great blackout. The street lamps are not real lights:
// their glow is painted on whatever stands low, warm in the lower town, cool in the upper, and goes out street by street (CityLights).
// Same properties as CozyToon, so the shadow and depth passes are borrowed from it. _DetailMode 0: things (uv0.x metres above the street,
// uv0.y 1 in the upper town). 4: the ground (uv0 metres along the stones, 0 where nothing is paved, vertex alpha lamp light).
Shader "LanternCove/CityToon"
{
    Properties
    {
        _BaseColor ("Base Color", Color) = (1, 1, 1, 1)
        _ShadowTint ("Shadow Tint", Color) = (0.62, 0.58, 0.86, 1)
        _RampThreshold ("Ramp Threshold", Range(-1, 1)) = 0.05
        _RampSmooth ("Ramp Softness", Range(0.001, 1)) = 0.12
        _AmbientStrength ("Ambient Strength", Range(0, 1.5)) = 0.7
        _RimColor ("Rim Color", Color) = (0.6, 0.8, 1, 1)
        _RimStrength ("Rim Strength", Range(0, 1)) = 0.12
        _RimPower ("Rim Power", Range(0.5, 8)) = 3
        _SpecStrength ("Toon Specular", Range(0, 1)) = 0
        _SpecSize ("Specular Size", Range(0.8, 1)) = 0.965
        [HDR] _EmissionColor ("Emission", Color) = (0, 0, 0, 1)
        _VertexColorAmount ("Vertex Color Amount", Range(0, 1)) = 1
        _FormShade ("Form Shading (lit side)", Range(0, 0.5)) = 0.16
        _Variation ("Colour Variation", Range(0, 0.2)) = 0.05
        _WindStrength ("Wind Strength", Range(0, 2)) = 0
        _WindSpeed ("Wind Speed", Float) = 1.6
        [NoScaleOffset] _Detail ("Painted Detail (12 layers)", 2DArray) = "" {}
        _DetailStrength ("Detail Strength", Range(0, 1)) = 0
        _DetailMode ("0 things, 4 the ground", Float) = 0
        _DetailLayer ("Detail Layer", Float) = 9
        _DetailScale ("Detail Size (1 = as painted)", Float) = 1
        _DetailLocal ("Detail Ignores Object Scale", Range(0, 1)) = 0
        [Enum(UnityEngine.Rendering.CullMode)] _Cull ("Cull", Float) = 2
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }
        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }
            Cull [_Cull]
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "CityPower.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor, _ShadowTint, _RimColor, _EmissionColor;
                half _RampThreshold, _RampSmooth, _AmbientStrength, _RimStrength, _RimPower;
                half _SpecStrength, _SpecSize, _VertexColorAmount, _WindStrength, _WindSpeed, _Cull;
                half _FormShade, _Variation;
                half _DetailStrength, _DetailMode, _DetailLayer, _DetailLocal;
                float _DetailScale;
            CBUFFER_END
            TEXTURE2D_ARRAY(_Detail); SAMPLER(sampler_Detail);

            struct A { float4 p : POSITION; float3 n : NORMAL; half4 c : COLOR; float2 uv : TEXCOORD0; };
            struct V { float4 cs : SV_POSITION; float3 ws : TEXCOORD0; float3 n : TEXCOORD1; half4 c : TEXCOORD2; float3 uvf : TEXCOORD3; };
            V vert(A v)
            {
                V o; o.ws = TransformObjectToWorld(v.p.xyz); o.n = TransformObjectToWorldNormal(v.n); o.cs = TransformWorldToHClip(o.ws); o.c = v.c;
                #if !defined(UNITY_COLORSPACE_GAMMA)
                o.c.rgb = SRGBToLinear(v.c.rgb);
                #endif
                o.uvf = float3(v.uv, ComputeFogFactor(o.cs.z)); return o;
            }
            half Tap(float2 p, float tile, int layer) { return SAMPLE_TEXTURE2D_ARRAY(_Detail, sampler_Detail, p / (tile * _DetailScale), layer).r - 0.5; }

            half4 frag(V i, FRONT_FACE_TYPE face : FRONT_FACE_SEMANTIC) : SV_Target
            {
                float3 n = normalize(i.n) * IS_FRONT_VFACE(face, 1.0, -1.0), q = i.ws * 0.45, view = GetWorldSpaceNormalizeViewDir(i.ws); bool ground = _DetailMode > 3.5;
                half3 albedo = _BaseColor.rgb * i.c.rgb * (1.0 + sin(q.x * 1.7 + sin(q.z * 1.3)) * sin(q.z * 1.9 + sin(q.y * 2.1 + q.x * 0.6)) * _Variation);
                // derivatives and the painted tile are taken outside the branches (WebGL wants that)
                float2 s = i.uvf.xy * float2(1.9, 2.3), w = fwidth(s); float3 a = abs(n); float2 flatUv = a.y > 0.6 ? i.ws.xz : a.x > a.z ? i.ws.zy : i.ws.xy;
                half d = Tap(flatUv, 1.7, ground ? 2 : 9);
                if (ground && i.uvf.x > 0.5)
                {
                    // small stones inside the big coloured ones: rows of setts, every other row moved by half
                    s.x += 0.5 * frac(floor(s.y) * 0.5) * 2.0; float2 e = min(frac(s), 1.0 - frac(s)); half near = saturate(1.6 - max(w.x, w.y) * 4.0);
                    half joint = min(smoothstep(0.02, 0.07 + w.x, e.x), smoothstep(0.02, 0.07 + w.y, e.y)); half tone = frac(sin(dot(floor(s), float2(12.99, 78.23))) * 43758.5) - 0.5;
                    albedo *= lerp(1.0, (0.62 + 0.38 * joint) * (1.0 + tone * 0.13), near);
                }
                else albedo *= max(0.2, 1.0 + d * 2.0 * _DetailStrength);
                Light sun = GetMainLight(TransformWorldToShadowCoord(i.ws)); half ndl = dot(n, sun.direction);
                half lit = smoothstep(_RampThreshold - _RampSmooth, _RampThreshold + _RampSmooth, ndl) * smoothstep(0.25, 0.75, sun.shadowAttenuation);
                half3 color = albedo * lerp(_ShadowTint.rgb, half3(1, 1, 1), lit) * lerp(1.0, lerp(1.0 - _FormShade, 1.0, saturate(ndl * 1.6)), lit) * sun.color;
                color += SampleSH(n) * albedo * _AmbientStrength;
                #if defined(_SCREEN_SPACE_OCCLUSION)
                    AmbientOcclusionFactor ao = GetScreenSpaceAmbientOcclusion(GetNormalizedScreenSpaceUV(i.cs)); color *= lerp(1.0, ao.indirectAmbientOcclusion, 0.5);
                #endif
                // the town's own light
                half on = CityOn(i.ws, 0.5), up = ground ? CityUpper(i.ws) : saturate(i.uvf.y);
                half glow = ground ? 0.12 + i.c.a * 0.95 : 0.1 + 0.62 * exp(-max(0.0, i.uvf.x) * 0.24);
                color += albedo * lerp(half3(1.0, 0.66, 0.38), half3(0.66, 0.74, 1.0), up) * (glow * on);
                #if defined(_ADDITIONAL_LIGHTS)
                    InputData inputData = (InputData)0; inputData.positionWS = i.ws; inputData.normalWS = n; inputData.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(i.cs);
                    uint lightCount = GetAdditionalLightsCount(); half3 lamps = 0;
                    LIGHT_LOOP_BEGIN(lightCount)
                        Light l = GetAdditionalLight(lightIndex, i.ws, half4(1, 1, 1, 1));
                        lamps += l.color * (l.distanceAttenuation * l.shadowAttenuation * smoothstep(0.35, 0.65, saturate(dot(n, l.direction) * 0.5 + 0.5)));
                    LIGHT_LOOP_END
                    color += albedo * lamps * min(1.0, 1.0 / max(0.001, max(lamps.r, max(lamps.g, lamps.b))));
                #endif
                color += _RimColor.rgb * pow(1.0 - saturate(dot(n, view)), _RimPower) * _RimStrength * (0.25 + 0.75 * on) * (ground ? 0.0 : 1.0);
                return half4(MixFog(color + _EmissionColor.rgb, i.uvf.z), 1);
            }
            ENDHLSL
        }
        UsePass "LanternCove/CozyToon/SHADOWCASTER"
        UsePass "LanternCove/CozyToon/DEPTHONLY"
        UsePass "LanternCove/CozyToon/DEPTHNORMALS"
    }
}
