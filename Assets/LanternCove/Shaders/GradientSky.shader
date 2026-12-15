// Palette-driven sky: three-stop vertical gradient, a soft sun disc with halo, and a subtle warm glow
// along the horizon toward the sun. Colors are set by DayCycle.
Shader "LanternCove/GradientSky"
{
    Properties
    {
        _TopColor ("Top", Color) = (0.38, 0.76, 0.94, 1)
        _MidColor ("Mid sky", Color) = (0.6, 0.85, 0.96, 1)
        _HorizonColor ("Horizon", Color) = (1, 0.95, 0.84, 1)
        _BottomColor ("Below horizon", Color) = (0.17, 0.53, 0.83, 1)
        _SunColor ("Sun", Color) = (1, 0.95, 0.86, 1)
        _SunDir ("Direction toward the sun", Vector) = (0.5, 0.5, 0.7, 0)
        _SunSize ("Sun size", Range(0.001, 0.2)) = 0.03
        _HorizonSharpness ("Horizon sharpness", Range(0.5, 8)) = 2.2
        _StarAmount ("Stars", Range(0, 1)) = 0
    }
    SubShader
    {
        Tags { "Queue" = "Background" "RenderType" = "Background" "PreviewType" = "Skybox" }
        Cull Off ZWrite Off

        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _TopColor, _MidColor, _HorizonColor, _BottomColor, _SunColor;
                float4 _SunDir;
                float _SunSize, _HorizonSharpness, _StarAmount;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; };
            struct Varyings { float4 positionCS : SV_POSITION; float3 dir : TEXCOORD0; };

            Varyings vert(Attributes v)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(v.positionOS.xyz);
                o.dir = v.positionOS.xyz;
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                float3 d = normalize(i.dir);
                float up = saturate(d.y);
                float down = saturate(-d.y);
                half3 sky = lerp(_HorizonColor.rgb, _MidColor.rgb, smoothstep(0.0, 0.07 * _HorizonSharpness, up));
                sky = lerp(sky, _TopColor.rgb, smoothstep(0.04, 0.5, up));
                sky = lerp(sky, _BottomColor.rgb, saturate(down * 6.0));
                float3 s = normalize(_SunDir.xyz);
                float cosA = dot(d, s);
                float disc = smoothstep(1.0 - _SunSize, 1.0 - _SunSize * 0.6, cosA);
                float halo = pow(saturate(cosA), 48.0) * 0.45 + pow(saturate(cosA), 6.0) * 0.18;
                float horizonGlow = pow(saturate(dot(normalize(float3(d.x, 0, d.z)), normalize(float3(s.x, 0, s.z)))), 4.0)
                                  * (1.0 - smoothstep(0.0, 0.35, up)) * 0.25;
                sky += _SunColor.rgb * (disc * 1.6 + halo + horizonGlow);
                if (_StarAmount > 0.001)
                {
                    float3 cell = floor(d * 160.0);
                    float hsh = frac(sin(dot(cell, float3(12.9898, 78.233, 37.719))) * 43758.5453);
                    float3 local = frac(d * 160.0) - 0.5;
                    float star = step(0.9955, hsh) * saturate(1.0 - length(local) * 2.6);
                    float twinkle = 0.55 + 0.45 * sin(_Time.y * (2.0 + hsh * 3.0) + hsh * 60.0);
                    sky += star * twinkle * saturate(up * 5.0) * _StarAmount * float3(1.0, 0.97, 0.88) * 1.6;
                }
                return half4(sky, 1);
            }
            ENDHLSL
        }
    }
}
