// Inverted-hull outline in screen-space pixels, used as a second material on characters, props and foliage.
// Bold up close, thinner with distance so far scenery doesn't turn into black noise.
// Wind matches LanternCove/CozyToon so outlines stay glued to swaying canopies.
Shader "LanternCove/CozyOutline"
{
    Properties
    {
        _OutlineColor ("Outline Color", Color) = (0.16, 0.11, 0.14, 1)
        _OutlineWidth ("Width (pixels, near)", Float) = 4
        _FarWidthScale ("Width scale far away", Range(0, 1)) = 0.35
        _FarDistance ("Distance where it is thinnest", Float) = 70
        _VertexColorAmount ("Wind weight from vertex alpha", Range(0, 1)) = 0
        _WindStrength ("Wind Strength", Range(0, 2)) = 0
        _WindSpeed ("Wind Speed", Range(0, 5)) = 1.6
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }

        Pass
        {
            Name "Outline"
            Tags { "LightMode" = "SRPDefaultUnlit" }
            Cull Front

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _OutlineColor;
                float _OutlineWidth, _FarWidthScale, _FarDistance;
                half _VertexColorAmount, _WindStrength, _WindSpeed;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                half4 color : COLOR;
                float2 fade : TEXCOORD3;      // x 1: no outline here (sleeves where they run into the body, Paws.cs)
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                half fogFactor : TEXCOORD0;
            };

            float _LC_WindBoost;
            float4 _LC_WindDir;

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

            Varyings vert(Attributes v)
            {
                Varyings o;
                UNITY_SETUP_INSTANCE_ID(v);
                float3 positionWS = ApplyWind(TransformObjectToWorld(v.positionOS.xyz), v.positionOS.xyz, v.color);
                float4 positionCS = TransformWorldToHClip(positionWS);
                float3 normalWS = TransformObjectToWorldNormal(v.normalOS);
                float2 normalCS = mul((float3x3)UNITY_MATRIX_VP, normalWS).xy;
                float len = max(length(normalCS), 1e-4);
                float width = (1.0 - saturate(v.fade.x)) * _OutlineWidth * lerp(1.0, _FarWidthScale, saturate((positionCS.w - 6.0) / max(_FarDistance, 1.0)));
                positionCS.xy += (normalCS / len) * (width * 2.0 / _ScreenParams.xy) * positionCS.w;
                o.positionCS = positionCS;
                o.fogFactor = ComputeFogFactor(positionCS.z);
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                return half4(MixFog(_OutlineColor.rgb, i.fogFactor), 1);
            }
            ENDHLSL
        }
    }
}
