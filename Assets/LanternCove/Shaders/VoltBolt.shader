// A toon lightning bolt (VoltSky): ribbons that always face the lens. A hard white core, a hard violet rim, a soft glow.
// NORMAL = along the bolt, uv = (side -1..1, half width of the core in metres), colour alpha = how strong this piece is.
Shader "LanternCove/VoltBolt"
{
    Properties
    {
        _CoreColor ("Core", Color) = (1, 0.98, 1, 1)
        _RimColor ("Rim", Color) = (0.62, 0.42, 1, 1)
        _HaloColor ("Glow", Color) = (0.5, 0.34, 1, 1)
        _Core ("Core strength", Range(0, 1)) = 1
        _Halo ("Glow strength", Range(0, 1)) = 1
        _Wide ("Glow width in cores", Float) = 9
    }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent+20" }
        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            Blend One OneMinusSrcAlpha ZWrite Off Cull Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half4 _CoreColor, _RimColor, _HaloColor; half _Core, _Halo; float _Wide;
            CBUFFER_END
            struct A { float4 p : POSITION; float3 n : NORMAL; float2 uv : TEXCOORD0; half4 c : COLOR; };
            struct V { float4 cs : SV_POSITION; half2 k : TEXCOORD0; };
            V vert(A v)
            {
                V o; float3 ws = TransformObjectToWorld(v.p.xyz), see = ws - GetCameraPositionWS(); float far = length(see);
                float w = max(v.uv.y, far * 0.0011 * step(0.0001, v.uv.y));      // never thinner than a pixel or so
                ws += normalize(cross(TransformObjectToWorldDir(v.n), see / max(far, 0.01)) + 1e-5) * v.uv.x * w * _Wide;
                o.cs = TransformWorldToHClip(ws); o.k = half2(v.uv.x, v.c.a); return o;
            }
            half4 frag(V i) : SV_Target
            {
                float x = abs(i.k.x) * _Wide, soft = max(fwidth(x), 0.05);
                half core = (1 - smoothstep(1 - soft, 1 + soft, x)) * _Core * i.k.y, rim = (1 - smoothstep(1.7 - soft, 1.7 + soft, x)) * max(_Core, _Halo * 0.5) * i.k.y;
                half halo = saturate(1 - abs(i.k.x)); halo = halo * halo * halo * 0.55 * _Halo * i.k.y;
                half3 c = lerp(_RimColor.rgb * rim, _CoreColor.rgb, core) + _HaloColor.rgb * halo;
                return half4(c, saturate(max(core, rim * 0.9)));
            }
            ENDHLSL
        }
    }
}
