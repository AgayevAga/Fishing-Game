// Cozy toon shader for the whole frame: soft two-band light, lavender-tinted shadows, sky ambient,
// rim light, optional toon specular, vertex colors and wind sway. URP Forward / Forward+.
Shader "LanternCove/CozyToon"
{
    Properties
    {
        _BaseColor ("Base Color", Color) = (1, 1, 1, 1)
        _ShadowTint ("Shadow Tint", Color) = (0.62, 0.58, 0.86, 1)
        _RampThreshold ("Ramp Threshold", Range(-1, 1)) = 0.05
        _RampSmooth ("Ramp Softness", Range(0.001, 1)) = 0.12
        _AmbientStrength ("Ambient Strength", Range(0, 1.5)) = 0.4
        _RimColor ("Rim Color", Color) = (1, 0.96, 0.88, 1)
        _RimStrength ("Rim Strength", Range(0, 1)) = 0.22
        _RimPower ("Rim Power", Range(0.5, 8)) = 3
        _SpecStrength ("Toon Specular", Range(0, 1)) = 0
        _SpecSize ("Specular Size", Range(0.8, 1)) = 0.965
        [HDR] _EmissionColor ("Emission", Color) = (0, 0, 0, 1)
        _VertexColorAmount ("Vertex Color Amount", Range(0, 1)) = 0
        _FormShade ("Form Shading (lit side)", Range(0, 0.5)) = 0.16
        _Variation ("Colour Variation", Range(0, 0.2)) = 0.05
        _WindStrength ("Wind Strength", Range(0, 2)) = 0
        _WindSpeed ("Wind Speed", Float) = 1.6
        [NoScaleOffset] _Detail ("Painted Detail (12 layers)", 2DArray) = "" {}
        _DetailStrength ("Detail Strength", Range(0, 1)) = 0
        _DetailMode ("Detail: 0 one layer, 1 ground, 2 by colour, 3 people", Float) = 0
        _DetailLayer ("Detail Layer", Float) = 0
        _DetailScale ("Detail Size (1 = as painted)", Float) = 1
        _DetailLocal ("Detail Ignores Object Scale", Range(0, 1)) = 0
        [Enum(UnityEngine.Rendering.CullMode)] _Cull ("Cull", Float) = 2
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

        CBUFFER_START(UnityPerMaterial)
            half4 _BaseColor, _ShadowTint, _RimColor, _EmissionColor;
            half _RampThreshold, _RampSmooth, _AmbientStrength, _RimStrength, _RimPower;
            half _SpecStrength, _SpecSize, _VertexColorAmount, _WindStrength, _WindSpeed, _Cull;
            half _FormShade, _Variation;
            half _DetailStrength, _DetailMode, _DetailLayer, _DetailLocal;
            float _DetailScale;
        CBUFFER_END

        // Sway is weighted by vertex alpha on vertex-colored meshes (grass, tree canopies),
        // otherwise by object-space height.
        float _LC_WindBoost;
        float4 _LC_WindDir;   // global, set by Weather (0 when calm)

        float3 ApplyWind(float3 positionWS, float3 positionOS, half4 color)
        {
            if (_WindStrength <= 0) return positionWS;
            half weight = lerp(saturate(positionOS.y + 0.5), color.a, _VertexColorAmount);
            float t = _Time.y * _WindSpeed;
            float2 off = float2(sin(t + positionWS.x * 0.35 + positionWS.z * 0.21),
                                cos(t * 0.83 + positionWS.z * 0.33 + positionWS.x * 0.1));
            positionWS.xz += off * (_WindStrength * weight * 0.12 * (1.0 + _LC_WindBoost));
            // Rolling gusts: a lean along the wind that travels across the island in waves.
            float2 wd = _LC_WindDir.xy;
            float roll = sin(dot(positionWS.xz, wd) * 0.11 - _Time.y * 2.4) * 0.5 + 0.5;
            roll = roll * roll * (0.35 + 0.65 * sin(dot(positionWS.xz, float2(-wd.y, wd.x)) * 0.05 + _Time.y * 0.3) * 0.5 + 0.5);
            positionWS.xz += wd * (_WindStrength * weight * (0.06 + 0.22 * _LC_WindBoost) * roll);
            return positionWS;
        }
        ENDHLSL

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
            #pragma multi_compile_instancing

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            // Hand-painted grey tiles (ArtSource/textures.py), 0.5 = leave the colour alone. Nothing has UVs:
            // the ground is projected from above, everything else from its own three sides, in metres.
            TEXTURE2D_ARRAY(_Detail); SAMPLER(sampler_Detail);
            // metres per tile: grass, sand, rock, snow, path, wood, leaf, knit, fur, plaster, scales, soap
            static const float LC_Tile[12] = { 2.6, 3.6, 2.8, 5.0, 2.6, 1.2, 1.5, 0.42, 0.55, 1.7, 1.0, 4.2 };

            half DetailTap(float2 uv, float2 dx, float2 dy, int layer) { return SAMPLE_TEXTURE2D_ARRAY_GRAD(_Detail, sampler_Detail, uv, layer, dx, dy).r - 0.5; }

            half DetailFlat(float2 p, float2 dx, float2 dy, int layer) { float k = 1.0 / (LC_Tile[layer] * _DetailScale); return DetailTap(p * k, dx * k, dy * k, layer); }

            half DetailSides(float3 p, float3 dx, float3 dy, float3 n, int layer)
            {
                float k = 1.0 / (LC_Tile[layer] * _DetailScale); p *= k; dx *= k; dy *= k;
                half3 w = pow(abs(n), 6.0); w /= w.x + w.y + w.z; half d = 0;
                if (layer == 10) { if (w.x > 0.02) d += w.x * DetailTap(p.yz, dx.yz, dy.yz, layer); if (w.y > 0.02) d += w.y * DetailTap(p.xz, dx.xz, dy.xz, layer); }
                else { if (w.x > 0.02) d += w.x * DetailTap(p.zy, dx.zy, dy.zy, layer); if (w.y > 0.02) d += w.y * DetailTap(p.xz, dx.xz, dy.xz, layer); }
                if (w.z > 0.02) d += w.z * DetailTap(p.xy, dx.xy, dy.xy, layer);
                return d;
            }

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                half4 color : COLOR;
                float4 kindA : TEXCOORD0;
                float4 kindB : TEXCOORD1;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float3 detailPos : TEXCOORD4;
                float3 detailNormal : TEXCOORD5;
                half4 kindA : TEXCOORD6;
                half2 kindB : TEXCOORD7;
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
                half4 color : TEXCOORD2;
                half fogFactor : TEXCOORD3;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            Varyings vert(Attributes v)
            {
                Varyings o = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_TRANSFER_INSTANCE_ID(v, o);
                float3 positionWS = TransformObjectToWorld(v.positionOS.xyz);
                positionWS = ApplyWind(positionWS, v.positionOS.xyz, v.color);
                o.positionWS = positionWS;
                o.normalWS = TransformObjectToWorldNormal(v.normalOS);
                o.positionCS = TransformWorldToHClip(positionWS);
                o.color = v.color;
                #if !defined(UNITY_COLORSPACE_GAMMA)
                o.color.rgb = SRGBToLinear(v.color.rgb);
                #endif
                o.fogFactor = ComputeFogFactor(o.positionCS.z);
                if (_DetailStrength > 0)
                {
                    float3x3 m = (float3x3)GetObjectToWorldMatrix();
                    float3 s = float3(length(m._m00_m10_m20), length(m._m01_m11_m21), length(m._m02_m12_m22));
                    float3 p = v.positionOS.xyz * lerp(s, float3(1, 1, 1), _DetailLocal), n = normalize(v.normalOS / s);
                    if (_DetailMode < 0.5 && _DetailLayer == 5)          // a plank: the grain runs along it
                    {
                        if (s.x > 1.3 * max(s.y, s.z)) { p = p.yxz; n = n.yxz; } else if (s.z > 1.3 * max(s.x, s.y)) { p = p.xzy; n = n.xzy; }
                    }
                    o.detailPos = p; o.detailNormal = n; o.kindA = v.kindA; o.kindB = v.kindB.xy;
                }
                return o;
            }

            // How strongly the tiles darken or lighten this spot, about -0.5 .. 0.5.
            half Detail(Varyings i)
            {
                half d = 0;
                if (_DetailMode > 0.5 && _DetailMode < 1.5)
                {
                    float3 p = i.positionWS, dx = ddx(p), dy = ddy(p);
                    if (i.kindA.x > 0.02) d += i.kindA.x * DetailFlat(p.xz, dx.xz, dy.xz, 0);
                    if (i.kindA.y > 0.02) d += i.kindA.y * DetailFlat(p.xz, dx.xz, dy.xz, 1);
                    if (i.kindA.z > 0.02) d += i.kindA.z * DetailSides(p, dx, dy, i.normalWS, 2);
                    if (i.kindA.w > 0.02) d += i.kindA.w * DetailFlat(p.xz, dx.xz, dy.xz, 3);
                    if (i.kindB.x > 0.02) d += i.kindB.x * DetailFlat(p.xz, dx.xz, dy.xz, 4);
                    if (i.kindB.y > 0.02) d += i.kindB.y * 1.4 * DetailFlat(p.xz, dx.xz, dy.xz, 11);
                    return d;
                }
                float3 p = i.detailPos, dx = ddx(p), dy = ddy(p), n = normalize(i.detailNormal);
                if (_DetailMode < 0.5) return DetailSides(p, dx, dy, n, (int)_DetailLayer);
                // what is it made of? The painted colour says.
                half3 c = sqrt(max(i.color.rgb, 0)); half hi = max(c.r, max(c.g, c.b)), lo = min(c.r, min(c.g, c.b)), sat = (hi - lo) / max(hi, 0.01);
                half brown = smoothstep(0.02, 0.08, c.r - c.g) * smoothstep(0.02, 0.08, c.g - c.b) * smoothstep(0.92, 0.8, c.r) * smoothstep(0.2, 0.3, sat);
                if (_DetailMode > 2.5)
                {
                    half yellow = smoothstep(0.55, 0.62, c.g) * smoothstep(0.55, 0.45, c.b) * smoothstep(0.78, 0.86, c.r);
                    half knit = smoothstep(0.42, 0.54, sat) * (1 - brown) * (1 - yellow);
                    if (knit > 0.02) d += knit * 0.8 * DetailSides(p, dx, dy, n, 7);
                    if (knit < 0.98) d += (1 - knit) * (1 - yellow) * DetailSides(p, dx, dy, n, (int)_DetailLayer);
                    return d;
                }
                half green = smoothstep(0.02, 0.07, c.g - c.r) * smoothstep(0.02, 0.07, c.g - c.b) * smoothstep(0.12, 0.2, sat);
                half grey = smoothstep(0.24, 0.16, sat) * smoothstep(0.82, 0.74, hi) * (1 - green) * (1 - brown);
                half rest = saturate(1 - green - grey - brown);
                if (brown > 0.02) d += brown * DetailSides(p, dx, dy, n, 5);
                if (green > 0.02) d += green * 1.1 * DetailSides(p, dx, dy, n, 6);
                if (grey > 0.02) d += grey * 0.9 * DetailSides(p, dx, dy, n, 2);
                if (rest > 0.02) d += rest * 0.7 * DetailSides(p, dx, dy, n, 9);
                return d;
            }

            half4 frag(Varyings i, FRONT_FACE_TYPE face : FRONT_FACE_SEMANTIC) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(i);
                float3 n = normalize(i.normalWS) * IS_FRONT_VFACE(face, 1.0, -1.0);
                half3 albedo = _BaseColor.rgb * lerp(half3(1, 1, 1), i.color.rgb, _VertexColorAmount);
                // Slow, large patches of lighter and darker colour so big flat areas don't read as plastic.
                float3 q = i.positionWS * 0.45;
                half patch = sin(q.x * 1.7 + sin(q.z * 1.3)) * sin(q.z * 1.9 + sin(q.y * 2.1 + q.x * 0.6));
                albedo *= 1.0 + patch * _Variation;
                if (_DetailStrength > 0)
                {
                    half d = Detail(i) * _DetailStrength * 2.0;
                    albedo *= max(0.2, 1.0 + d) * (1.0 + d * half3(0.10, 0.02, -0.16));      // the dark strokes a little cooler, the light ones warmer
                }

                float4 shadowCoord = TransformWorldToShadowCoord(i.positionWS);
                Light mainLight = GetMainLight(shadowCoord);

                half ndl = dot(n, mainLight.direction);
                half lit = smoothstep(_RampThreshold - _RampSmooth, _RampThreshold + _RampSmooth, ndl);
                lit *= smoothstep(0.25, 0.75, mainLight.shadowAttenuation);

                half3 shade = lerp(_ShadowTint.rgb, half3(1, 1, 1), lit);
                // Keep the two-tone toon split, but let the lit side roll off toward the terminator,
                // so round things read as round.
                shade *= lerp(1.0, lerp(1.0 - _FormShade, 1.0, saturate(ndl * 1.6)), lit);
                half3 color = albedo * shade * mainLight.color;

                // Sky ambient keeps the shadow side alive.
                color += SampleSH(n) * albedo * _AmbientStrength;

                #if defined(_SCREEN_SPACE_OCCLUSION)
                    AmbientOcclusionFactor ao = GetScreenSpaceAmbientOcclusion(GetNormalizedScreenSpaceUV(i.positionCS));
                    color *= lerp(1.0, ao.indirectAmbientOcclusion, 0.5);
                #endif

                #if defined(_ADDITIONAL_LIGHTS)
                    InputData inputData = (InputData)0;
                    inputData.positionWS = i.positionWS;
                    inputData.normalWS = n;
                    inputData.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(i.positionCS);
                    uint lightCount = GetAdditionalLightsCount();
                    half3 lamps = 0;
                    LIGHT_LOOP_BEGIN(lightCount)
                        Light l = GetAdditionalLight(lightIndex, i.positionWS, half4(1, 1, 1, 1));
                        half wrap = saturate(dot(n, l.direction) * 0.5 + 0.5);
                        lamps += l.color * (l.distanceAttenuation * l.shadowAttenuation * smoothstep(0.35, 0.65, wrap));
                    LIGHT_LOOP_END
                    // close to a lantern a pale thing would burn out to pure white: keep the lamp's colour instead
                    color += albedo * lamps * min(1.0, 1.1 / max(0.001, max(lamps.r, max(lamps.g, lamps.b))));
                #endif

                float3 viewDir = GetWorldSpaceNormalizeViewDir(i.positionWS);
                half rim = pow(1.0 - saturate(dot(n, viewDir)), _RimPower) * _RimStrength;
                color += _RimColor.rgb * rim * (0.35 + 0.65 * lit);

                half3 h = normalize(mainLight.direction + viewDir);
                half spec = smoothstep(_SpecSize - 0.006, _SpecSize + 0.006, dot(n, h)) * _SpecStrength * lit;
                color += mainLight.color * spec;

                color += _EmissionColor.rgb;
                color = MixFog(color, i.fogFactor);
                return half4(color, 1);
            }
            ENDHLSL
        }

        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode" = "ShadowCaster" }
            ZWrite On
            ZTest LEqual
            ColorMask 0
            Cull [_Cull]

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
            #pragma multi_compile_instancing

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            float3 _LightDirection;
            float3 _LightPosition;

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                half4 color : COLOR;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            float4 vert(Attributes v) : SV_POSITION
            {
                UNITY_SETUP_INSTANCE_ID(v);
                float3 positionWS = ApplyWind(TransformObjectToWorld(v.positionOS.xyz), v.positionOS.xyz, v.color);
                float3 normalWS = TransformObjectToWorldNormal(v.normalOS);
                #if _CASTING_PUNCTUAL_LIGHT_SHADOW
                    float3 lightDir = normalize(_LightPosition - positionWS);
                #else
                    float3 lightDir = _LightDirection;
                #endif
                float4 positionCS = TransformWorldToHClip(ApplyShadowBias(positionWS, normalWS, lightDir));
                #if UNITY_REVERSED_Z
                    positionCS.z = min(positionCS.z, UNITY_NEAR_CLIP_VALUE);
                #else
                    positionCS.z = max(positionCS.z, UNITY_NEAR_CLIP_VALUE);
                #endif
                return positionCS;
            }

            half4 frag() : SV_Target { return 0; }
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }
            ZWrite On
            ColorMask R
            Cull [_Cull]

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing

            struct Attributes
            {
                float4 positionOS : POSITION;
                half4 color : COLOR;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            float4 vert(Attributes v) : SV_POSITION
            {
                UNITY_SETUP_INSTANCE_ID(v);
                float3 positionWS = ApplyWind(TransformObjectToWorld(v.positionOS.xyz), v.positionOS.xyz, v.color);
                return TransformWorldToHClip(positionWS);
            }

            half frag() : SV_Target { return 0; }
            ENDHLSL
        }

        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode" = "DepthNormals" }
            ZWrite On
            Cull [_Cull]

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                half4 color : COLOR;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 normalWS : TEXCOORD0;
            };

            Varyings vert(Attributes v)
            {
                Varyings o;
                UNITY_SETUP_INSTANCE_ID(v);
                float3 positionWS = ApplyWind(TransformObjectToWorld(v.positionOS.xyz), v.positionOS.xyz, v.color);
                o.positionCS = TransformWorldToHClip(positionWS);
                o.normalWS = TransformObjectToWorldNormal(v.normalOS);
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                return half4(NormalizeNormalPerPixel(i.normalWS), 0.0);
            }
            ENDHLSL
        }
    }
}
