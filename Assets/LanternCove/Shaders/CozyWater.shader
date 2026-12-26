// Cozy stylized water, alive with wind:
//  - Gerstner waves that roll with the wind (same model as Waves.cs, so floating things ride them)
//  - toon-banded light on the wave faces, lighter crests, darker troughs
//  - drifting ripple contour lines and sun sparkles from a scrolling detail normal
//  - whitecaps on crests when it's windy, foam bands that wash in toward the shore
//  - depth tint, caustics in the shallows, foam where things stand in the water
Shader "LanternCove/CozyWater"
{
    Properties
    {
        _ShallowColor ("Shallow", Color) = (0.38, 0.88, 0.82, 1)
        _DeepColor ("Deep", Color) = (0.17, 0.53, 0.83, 1)
        _HorizonColor ("Horizon Tint", Color) = (1, 0.95, 0.84, 1)
        _FoamColor ("Foam", Color) = (1, 1, 1, 1)
        _DepthRange ("Depth Range", Float) = 3.5
        _FoamDistance ("Foam Distance", Float) = 0.55
        _WaveHeight ("Wave Height (fallback)", Float) = 0.22
        _CausticStrength ("Caustics", Range(0, 1)) = 0.35
        _SparkleStrength ("Sparkles", Range(0, 2)) = 1
        _RippleLines ("Ripple Lines", Range(0, 1)) = 0.5
        _ShoreWaves ("Shore Waves", Range(0, 1)) = 0.8
        _Opacity ("Opacity", Range(0, 1)) = 0.86
        // a sea of its own, away from the world and its weather (the fire dream, DreamSet.cs)
        _OwnWaves ("Own Wave Height (0 = the weather's)", Float) = 0
        _Glint ("Firelight Glints", Color) = (0, 0, 0, 0)
        _Hull ("Rowboat: x, z, scale x, scale z (0 = none)", Vector) = (0, 0, 0, 0)
    }

    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent-10" "RenderPipeline" = "UniversalPipeline" }

        HLSLINCLUDE
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _ShallowColor, _DeepColor, _HorizonColor, _FoamColor;
                float _DepthRange, _FoamDistance, _WaveHeight, _CausticStrength, _SparkleStrength, _RippleLines, _ShoreWaves, _Opacity;
                half4 _Glint; float4 _Hull; float _OwnWaves;
            CBUFFER_END

            // Globals from Weather / DayCycle (Waves.cs).
            float4 _LC_WindDir;
            float _LC_WaveAmp;
            float4 _LC_Swell;      // xy direction, z metres: the giant waves of the Stormy Seas
            float4 _LC_Lands[12];   // xy centre, z radius: the sea is calmer in the lee of the land (Waves.Shelter)
            float _LC_Whitecaps;
            float _LC_Time;        // the game's clock, so floating things ride the very same waves
            float4x4 _LC_BoatInv;  // the player's boat (Boat.cs): world to boat
            float4 _LC_BoatSize;   // half length, half width, rail height, 1 = there is one

            // No water inside the boat: cuts the surface away within the hull (the shape in ArtSource/boats.py).
            void CutBoat(float3 ws)
            {
                if (_LC_BoatSize.w < 0.5) return;
                float3 l = mul(_LC_BoatInv, float4(ws, 1)).xyz;
                float t = l.z / _LC_BoatSize.x, a = abs(t);
                if (a >= 1.0 || abs(l.x) > _LC_BoatSize.y) return;
                float e = pow(a, 2.4), top = _LC_BoatSize.z + (t > 0 ? 0.36 : 0.12) * e, keel = -0.38 + 0.14 * e;
                float w = _LC_BoatSize.y * pow(saturate(1.0 - (t > 0 ? pow(a, 2.8) : 0.62 * a * a * a * a)), 0.8) + 0.02;
                w *= pow(saturate((l.y - keel) / (top - keel)), 0.375);
                if (abs(l.x) < w && l.y < top + 1.6) discard;
            }

            // The same for the dream's rowboat (Rowboat in ArtSource/village.py, never turned).
            void CutRowboat(float3 ws)
            {
                if (_Hull.w <= 0.0) return;
                float2 l = (ws.xz - _Hull.xy) / _Hull.zw; float a = abs(l.y) / 1.65;
                if (a >= 1.0) return;
                float w = 0.72 * pow(1.0 - pow(a, 2.6), 0.75) * pow(saturate((0.3 - 0.2 * pow(a, 2.5)) / 0.58), 0.4235);
                if (abs(l.x) < w) discard;
            }

            struct Attributes { float4 positionOS : POSITION; };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float4 screenPos : TEXCOORD1;
                float3 normalWS : TEXCOORD2;
                half fogFactor : TEXCOORD3;
                float crest : TEXCOORD4;     // -1 trough .. 1 crest
                float restY : TEXCOORD5;
            };

            // same as Waves.Shelter: 0 at the shore, 1 out at sea
            float Shelter(float2 p)
            {
                float s = 1.0;
                [unroll] for (int i = 0; i < 12; i++) if (_LC_Lands[i].z > 0.0) s = min(s, smoothstep(0.0, 1.0, saturate((distance(p, _LC_Lands[i].xy) - _LC_Lands[i].z - 6.0) / 60.0)));
                return s;
            }

            float Hash21(float2 p)
            {
                p = p - 289.0 * floor(p / 289.0);      // small numbers: the hash runs out of digits a kilometre out
                p = frac(p * float2(123.34, 456.21));
                p += dot(p, p + 45.32);
                return frac(p.x * p.y);
            }

            float ValueNoise(float2 p)
            {
                float2 i = floor(p);
                float2 f = frac(p);
                float a = Hash21(i);
                float b = Hash21(i + float2(1, 0));
                float c = Hash21(i + float2(0, 1));
                float d = Hash21(i + float2(1, 1));
                float2 u = f * f * (3.0 - 2.0 * f);
                return lerp(lerp(a, b, u.x), lerp(c, d, u.x), u.y);
            }

            float Voronoi(float2 p, float t)
            {
                float2 i = floor(p);
                float2 f = frac(p);
                float md = 8.0;
                [unroll] for (int y = -1; y <= 1; y++)
                [unroll] for (int x = -1; x <= 1; x++)
                {
                    float2 g = float2(x, y);
                    float2 o = float2(Hash21(i + g), Hash21(i + g + 17.13));
                    o = 0.5 + 0.5 * sin(t + 6.2831 * o);
                    float2 r = g + o - f;
                    md = min(md, dot(r, r));
                }
                return sqrt(md);
            }

            float2 Rot(float2 v, float deg)
            {
                float r = radians(deg), c = cos(r), s = sin(r);
                return float2(v.x * c - v.y * s, v.x * s + v.y * c);
            }

            // One Gerstner wave: accumulates displacement and the surface tangent frame.
            void Gerstner(float2 p, float2 d, float wl, float amp, float speed, float q, float t,
                          inout float3 disp, inout float3 tangent, inout float3 binormal)
            {
                float k = 6.28318 / wl;
                float c = sqrt(9.8 / k) * 0.55 * speed;
                float f = k * (dot(d, p) - c * t);
                float s = sin(f), co = cos(f);
                float qa = q * amp;
                disp += float3(d.x * qa * co, amp * s, d.y * qa * co);
                tangent += float3(-d.x * d.x * qa * k * s, d.x * amp * k * co, -d.x * d.y * qa * k * s);
                binormal += float3(-d.x * d.y * qa * k * s, d.y * amp * k * co, -d.y * d.y * qa * k * s);
            }

            Varyings vert(Attributes v)
            {
                Varyings o;
                float3 positionWS = TransformObjectToWorld(v.positionOS.xyz);
                float t = _LC_Time > 0 ? _LC_Time : _Time.y;

                float amp = _LC_WaveAmp > 0.0 ? _LC_WaveAmp : _WaveHeight;
                if (amp > 0.26) amp = lerp(0.26, amp, Shelter(positionWS.xz));
                if (positionWS.y > 1.0) amp *= 0.18;                       // raised pond / crater lake: calm
                if (_OwnWaves > 0.0) amp = _OwnWaves;
                float dist = length(positionWS.xz - _WorldSpaceCameraPos.xz);
                amp *= saturate(1.0 - (dist - 110.0) / 60.0);               // fade before the coarse far ring

                float2 wind = dot(_LC_WindDir.xy, _LC_WindDir.xy) > 1e-4 ? normalize(_LC_WindDir.xy) : float2(0.8, 0.6);
                float3 disp = 0, tangent = float3(1, 0, 0), binormal = float3(0, 0, 1);
                float2 p = positionWS.xz;
                Gerstner(p, Rot(wind, 0),   24.0, amp * 1.00, 1.00, 0.35, t, disp, tangent, binormal);
                Gerstner(p, Rot(wind, 28),  15.0, amp * 0.55, 1.10, 0.35, t, disp, tangent, binormal);
                Gerstner(p, Rot(wind, -34), 10.0, amp * 0.35, 1.25, 0.35, t, disp, tangent, binormal);
                Gerstner(p, Rot(wind, 62),   7.5, amp * 0.20, 1.40, 0.35, t, disp, tangent, binormal);
                float swell = positionWS.y > 1.0 ? 0.0 : _LC_Swell.z * saturate(1.0 - (dist - 110.0) / 60.0);
                if (swell > 0.001) Gerstner(p, _LC_Swell.xy, 46.0, swell, 1.25, 0.0, t, disp, tangent, binormal);

                o.restY = positionWS.y;
                positionWS += disp;
                o.crest = amp > 1e-4 ? disp.y / (amp * 1.6 + swell * 0.8) : 0.0;
                o.normalWS = normalize(cross(binormal, tangent));
                o.positionWS = positionWS;
                o.positionCS = TransformWorldToHClip(positionWS);
                o.screenPos = ComputeScreenPos(o.positionCS);
                o.fogFactor = ComputeFogFactor(o.positionCS.z);
                return o;
            }

        ENDHLSL

        // In the giant swell near waves must hide the ones behind them. Collapses to nothing on calm water,
        // so things drawn just under the surface still show through there.
        Pass
        {
            Name "SwellDepth"
            Tags { "LightMode" = "SRPDefaultUnlit" }
            ZWrite On
            ColorMask 0
            Cull Back
            Offset 1, 1

            HLSLPROGRAM
            #pragma vertex vertDepth
            #pragma fragment fragDepth
            Varyings vertDepth(Attributes v)
            {
                Varyings o = vert(v);
                if (_LC_Swell.z < 0.15) o.positionCS = float4(2, 2, 2, 1);
                return o;
            }
            half4 fragDepth(Varyings i) : SV_Target { CutBoat(i.positionWS); return 0; }
            ENDHLSL
        }

        Pass
        {
            Name "ForwardWater"
            Tags { "LightMode" = "UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Back

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fog

            half4 frag(Varyings i) : SV_Target
            {
                CutBoat(i.positionWS); CutRowboat(i.positionWS);
                float t = _LC_Time > 0 ? _LC_Time : _Time.y;
                float2 uv = i.screenPos.xy / i.screenPos.w;
                float sceneDepth = LinearEyeDepth(SampleSceneDepth(uv), _ZBufferParams);
                float waterDepth = i.screenPos.w;
                float depthDiff = max(0.0, sceneDepth - waterDepth);
                float depth01 = saturate(depthDiff / _DepthRange);
                float camDist = length(i.positionWS - _WorldSpaceCameraPos);
                float nearFade = saturate(1.0 - camDist / 140.0);

                float2 wind = dot(_LC_WindDir.xy, _LC_WindDir.xy) > 1e-4 ? normalize(_LC_WindDir.xy) : float2(0.8, 0.6);
                float2 p = i.positionWS.xz;
                float calm = i.restY > 1.0 && _OwnWaves <= 0.0 ? 0.4 : 1.0;

                half3 color = lerp(_ShallowColor.rgb, _DeepColor.rgb, smoothstep(0.0, 1.0, depth01));

                // Detail normal: two noise layers scrolling with the wind.
                float2 q1 = p * 0.55 + wind * t * 0.45;
                float2 q2 = p * 1.3 - Rot(wind, 40) * t * 0.6;
                float e = 0.15;
                float n0 = ValueNoise(q1) + 0.5 * ValueNoise(q2);
                float nx = ValueNoise(q1 + float2(e, 0)) + 0.5 * ValueNoise(q2 + float2(e, 0));
                float nz = ValueNoise(q1 + float2(0, e)) + 0.5 * ValueNoise(q2 + float2(0, e));
                float3 detail = float3(-(nx - n0) / e, 0, -(nz - n0) / e) * 0.12 * calm;
                float3 n = normalize(i.normalWS + detail);

                Light mainLight = GetMainLight(TransformWorldToShadowCoord(i.positionWS));
                half shadow = lerp(0.72, 1.0, mainLight.shadowAttenuation);

                // Toon bands on the wave faces: lit side a step lighter, crests lighter still, troughs deeper.
                half ndl = dot(n, mainLight.direction);
                half band = smoothstep(0.45, 0.5, ndl) * 0.08;
                half crest = saturate(i.crest);
                half trough = saturate(-i.crest);
                color = lerp(color, color * 0.82, smoothstep(0.2, 0.8, trough) * 0.6);
                color += band + smoothstep(0.35, 0.85, crest) * 0.09 * half3(0.9, 1, 1);

                // Caustic shimmer, strongest in the shallows.
                float c = Voronoi(p * 0.7 + wind * t * 0.2, t * 0.9);
                color += smoothstep(0.55, 0.95, c) * _CausticStrength * (1.0 - depth01);

                // Drifting ripple contour lines (fade with distance).
                float s = ValueNoise(p * 0.09 + wind * t * 0.035) * 5.0 + ValueNoise(p * 0.35 - Rot(wind, 70) * t * 0.08) * 1.2;
                float fs = frac(s);
                float ripple = 1.0 - smoothstep(0.025, 0.06, min(fs, 1.0 - fs));
                color = lerp(color, color + 0.16, ripple * _RippleLines * nearFade * smoothstep(0.15, 0.6, depth01) * calm);

                color *= lerp(half3(1, 1, 1), mainLight.color, 0.6) * shadow;

                // Fresnel toward the warm horizon at grazing angles.
                float3 viewDir = GetWorldSpaceNormalizeViewDir(i.positionWS);
                half fresnel = pow(1.0 - saturate(dot(i.normalWS, viewDir)), 5.0);
                color = lerp(color, _HorizonColor.rgb * mainLight.color, fresnel * 0.55);

                // Toon sun sparkles.
                half3 h = normalize(mainLight.direction + viewDir);
                half sparkle = smoothstep(0.986, 0.99, dot(n, h)) * _SparkleStrength * mainLight.shadowAttenuation;
                color += sparkle * mainLight.color;

                // Firelight broken up on the ripples.
                if (_Glint.a > 0.0)
                {
                    float g = ValueNoise(p * float2(0.55, 2.4) + float2(t * 0.25, -t * 0.7)) * 0.6 + ValueNoise(p * float2(1.3, 5.0) - float2(t * 0.4, t * 0.9)) * 0.4;
                    color += _Glint.rgb * (smoothstep(0.66, 0.72, g + crest * 0.06) * _Glint.a * saturate(1.0 - camDist / 60.0) + 0.05 * crest);
                }

                // Whitecaps on the highest crests when it's windy.
                float capNoise = ValueNoise(p * 2.6 + wind * t * 1.2) * 0.65 + ValueNoise(p * 0.5 - wind * t * 0.3) * 0.35;
                float caps = step(1.3 - _LC_Whitecaps * 0.22, crest * 0.85 + capNoise * 0.6) * step(0.01, _LC_Whitecaps) * smoothstep(0.3, 0.7, depth01) * (i.restY > 1.0 ? 0.0 : 1.0);

                // Shore foam: a solid edge band, a broken outer ring, and bands that wash in toward the beach.
                float foamNoise = ValueNoise(p * 2.2 + t * 0.4);
                float edge = 1.0 - saturate(depthDiff / _FoamDistance);
                float ring = 1.0 - saturate(depthDiff / (_FoamDistance * 2.6));
                float foam = step(0.45 + foamNoise * 0.35, edge);
                foam = max(foam, step(0.72, ring + foamNoise * 0.45) * step(ring, 0.98) * 0.85);
                float wash = frac(depthDiff * 0.55 + t * 0.32 + ValueNoise(p * 0.25) * 0.6);
                float washBand = step(0.9, wash) * (1.0 - smoothstep(0.6, 2.6, depthDiff)) * step(0.35, ValueNoise(p * 0.7 + t * 0.2));
                foam = max(foam, washBand * _ShoreWaves * calm);
                foam = max(foam, caps * 0.9);
                color = lerp(color, _FoamColor.rgb * lerp(0.85, 1.0, mainLight.shadowAttenuation) * lerp(half3(1, 1, 1), mainLight.color, 0.4), foam);

                half alpha = lerp(_Opacity * 0.55, _Opacity, depth01);
                alpha = max(alpha, foam);
                color = MixFog(color, i.fogFactor);
                return half4(color, alpha);
            }
            ENDHLSL
        }
    }
}
