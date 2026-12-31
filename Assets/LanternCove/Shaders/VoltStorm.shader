// The big storm over the far rock (VoltStage): dark heaps of cloud that boil slowly and are lit from inside by four lamps.
// The light comes through where the cloud is thin: in the folds between the heaps. Colours are the mesh's own.
Shader "LanternCove/VoltStorm"
{
    Properties
    {
        [HDR] _Inside ("Light inside", Color) = (0.36, 0.17, 1, 1)
        [HDR] _Heart ("Its heart", Color) = (1, 0.7, 0.58, 1)
        _Edge ("Edge", Color) = (0.27, 0.2, 0.55, 1)
        _Boil ("How much it boils (m)", Float) = 1.1
        _Fog ("How much fog it takes", Range(0, 1)) = 0.6
        _Gone ("Gone", Range(0, 1)) = 0
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }
        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half4 _Inside, _Heart, _Edge; float _Boil; half _Fog, _Gone; float4 _L0, _L1, _L2, _L3; half4 _Glow;      // _L: place in the world and reach; _Glow: how bright each one is
            CBUFFER_END
            struct A { float4 p : POSITION; float3 n : NORMAL; half4 c : COLOR; };
            struct V { float4 cs : SV_POSITION; float3 ws : TEXCOORD0; half3 n : TEXCOORD1; half3 c : TEXCOORD2; float fog : TEXCOORD3; };
            V vert(A v)
            {
                V o; float3 p = v.p.xyz; float t = _Time.y;
                p += v.n * _Boil * (sin(dot(p, float3(0.11, 0.09, 0.07)) + t * 0.31) + sin(dot(p, float3(-0.06, 0.13, 0.12)) - t * 0.23));
                o.ws = TransformObjectToWorld(p); o.n = TransformObjectToWorldNormal(v.n); o.cs = TransformWorldToHClip(o.ws);
                #if defined(UNITY_COLORSPACE_GAMMA)
                o.c = v.c.rgb;
                #else
                o.c = SRGBToLinear(v.c.rgb);
                #endif
                o.fog = ComputeFogFactor(o.cs.z) * _Fog; return o;
            }
            half Lamp(float3 ws, half3 n, float4 l, half k) { float3 d = ws - l.xyz; float q = length(d); half thin = 1 - saturate(dot(n, d / max(q, 0.01))); q /= max(l.w, 0.01); return k * exp(-q * q) * (0.25 + 1.5 * thin); }
            half4 frag(V i) : SV_Target
            {
                if (_Gone > 0) { float2 s = floor(i.cs.xy); clip(frac(52.9829189 * frac(dot(s, float2(0.06711056, 0.00583715)))) - _Gone); }      // thins out in fine dots at the very end
                half3 n = normalize(i.n); half day = saturate(dot(_MainLightColor.rgb, half3(0.3, 0.5, 0.2)) * 0.7 + 0.35);
                half3 c = i.c * (0.45 + 0.75 * smoothstep(0.35, 0.85, 0.5 + 0.5 * n.y)) * day;
                half g = Lamp(i.ws, n, _L0, _Glow.x) + Lamp(i.ws, n, _L1, _Glow.y) + Lamp(i.ws, n, _L2, _Glow.z) + Lamp(i.ws, n, _L3, _Glow.w);
                half rim = pow(1 - saturate(dot(n, normalize(GetCameraPositionWS() - i.ws))), 3);
                c += _Inside.rgb * min(g, 1.6) * 0.75 + _Heart.rgb * min(max(0, g - 0.6), 0.7) * 0.8 + _Edge.rgb * rim * 0.3 * day;      // capped: never white
                return half4(MixFog(c, i.fog), 1);
            }
            ENDHLSL
        }
    }
}
