Shader "ShaderToy/2026-07-30/AbyssalTuringGarden"
{
    // Reference recreation of ShaderToy 7fK3WD, "Abyssal Turing Garden":
    // https://www.shadertoy.com/view/7fK3WD
    Properties
    {
        _TimeScale ("Time Scale", Range(0, 3)) = 0.55
        _PatternScale ("Pattern Scale", Range(2, 18)) = 8.5
        _ReactionSharpness ("Reaction Sharpness", Range(0.2, 4)) = 1.55
        _GlowIntensity ("Glow Intensity", Range(0, 5)) = 1.55
        _BranchDensity ("Branch Density", Range(0, 2)) = 1.0
        _SporeAmount ("Spore Amount", Range(0, 2)) = 0.85
        _DeepColor ("Deep Color", Color) = (0.005, 0.015, 0.045, 1)
        _AbyssColor ("Abyss Color", Color) = (0.02, 0.11, 0.18, 1)
        _GlowColor ("Glow Color", Color) = (0.05, 0.88, 0.95, 1)
        _AccentColor ("Accent Color", Color) = (0.78, 0.20, 0.98, 1)
        _BranchColor ("Branch Color", Color) = (0.16, 0.95, 0.66, 1)
    }

    SubShader
    {
        Tags
        {
            "RenderType" = "Opaque"
            "Queue" = "Geometry"
            "RenderPipeline" = "UniversalPipeline"
            "IgnoreProjector" = "True"
        }
        LOD 100

        Pass
        {
            Name "AbyssalTuringGarden"
            Tags { "LightMode" = "UniversalForward" }

            Cull Off
            ZWrite Off
            ZTest Always

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
            float _TimeScale;
            float _PatternScale;
            float _ReactionSharpness;
            float _GlowIntensity;
            float _BranchDensity;
            float _SporeAmount;
            float4 _DeepColor;
            float4 _AbyssColor;
            float4 _GlowColor;
            float4 _AccentColor;
            float4 _BranchColor;
            CBUFFER_END

            struct Attributes
            {
                float3 positionOS : POSITION;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionHCS : SV_POSITION;
                float2 uv : TEXCOORD0;
            };

            Varyings vert(Attributes input)
            {
                Varyings o;
                o.positionHCS = TransformObjectToHClip(input.positionOS);
                o.uv = input.uv;
                return o;
            }

            float Hash21(float2 p)
            {
                p = frac(p * float2(234.34, 435.21));
                p += dot(p, p + 34.23);
                return frac(p.x * p.y);
            }

            float Noise(float2 p)
            {
                float2 i = floor(p);
                float2 f = frac(p);
                float2 u = f * f * (3.0 - 2.0 * f);
                float a = Hash21(i);
                float b = Hash21(i + float2(1.0, 0.0));
                float c = Hash21(i + float2(0.0, 1.0));
                float d = Hash21(i + float2(1.0, 1.0));
                return lerp(lerp(a, b, u.x), lerp(c, d, u.x), u.y);
            }

            float Fbm(float2 p)
            {
                float v = 0.0;
                float a = 0.5;
                [unroll]
                for (int i = 0; i < 5; i++)
                {
                    v += Noise(p) * a;
                    p = float2(p.x * 1.72 - p.y * 0.64, p.x * 0.64 + p.y * 1.72) + 8.37;
                    a *= 0.5;
                }
                return v;
            }

            float SdCapsule(float2 p, float2 a, float2 b, float r)
            {
                float2 pa = p - a;
                float2 ba = b - a;
                float h = saturate(dot(pa, ba) / max(dot(ba, ba), 0.0001));
                return length(pa - ba * h) - r;
            }

            float TuringField(float2 p, float t)
            {
                float2 warp = float2(
                    Fbm(p * 0.75 + float2(t * 0.06, -t * 0.04)),
                    Fbm(p * 0.75 + float2(9.2 - t * 0.03, 3.4 + t * 0.05))
                ) - 0.5;

                p += warp * 1.4;
                float small = Fbm(p * _PatternScale + t * 0.14);
                float mid = Fbm(p * (_PatternScale * 0.53) - t * 0.08);
                float large = Fbm(p * 1.25 + warp * 2.0);
                float reaction = abs(small - mid) * 2.25 + large * 0.32;
                return saturate(pow(reaction, _ReactionSharpness));
            }

            float GardenBranch(float2 p, float t)
            {
                float trunk = smoothstep(0.035, 0.0, SdCapsule(p, float2(0.0, -0.72), float2(0.0, 0.38), 0.035));
                float branches = 0.0;

                [unroll]
                for (int i = 0; i < 14; i++)
                {
                    float fi = (float)i;
                    float side = (i % 2) == 0 ? -1.0 : 1.0;
                    float y = -0.55 + fi * 0.07;
                    float sway = sin(t * 0.65 + fi * 1.37) * 0.04;
                    float len = 0.17 + Hash21(float2(fi, 4.1)) * 0.24;
                    float2 a = float2(0.0, y);
                    float2 b = float2(side * len, y + 0.10 + sway);
                    float thickness = 0.014 + Hash21(float2(fi, 8.3)) * 0.009;
                    branches += smoothstep(thickness * 1.6, 0.0, SdCapsule(p, a, b, thickness));
                    branches += smoothstep(thickness * 1.2, 0.0, SdCapsule(p, b, b + float2(side * 0.10, 0.08 - sway), thickness * 0.55));
                }

                float crown = 0.0;
                float angle = atan2(p.y - 0.20, p.x);
                float radius = length(p - float2(0.0, 0.20));
                float petals = 0.50 + 0.50 * sin(angle * 9.0 + t * 0.9 + Fbm(p * 4.0) * 3.0);
                crown += smoothstep(0.22 + petals * 0.07, 0.15, radius);
                crown *= smoothstep(0.03, 0.16, radius);

                return saturate((trunk + branches * _BranchDensity) * 0.9 + crown * 0.75);
            }

            float SporeField(float2 uv, float aspect, float t)
            {
                float2 p = uv;
                p.x *= aspect;
                float spores = 0.0;

                [unroll]
                for (int i = 0; i < 30; i++)
                {
                    float fi = (float)i;
                    float seed = Hash21(float2(fi, fi * 2.31));
                    float2 pos = float2(Hash21(float2(fi, 3.1)), Hash21(float2(fi, 8.7)));
                    pos.y = frac(pos.y + t * (0.025 + seed * 0.035));
                    pos.x += sin(t * (0.3 + seed) + fi) * 0.035;
                    float2 q = p - float2(pos.x * aspect, pos.y);
                    float d = length(q);
                    spores += smoothstep(0.012 + seed * 0.010, 0.0, d) * (0.45 + seed);
                }

                return saturate(spores * _SporeAmount);
            }

            float4 frag(Varyings input) : SV_Target
            {
                float2 uv = input.uv;
                float aspect = _ScreenParams.x / max(_ScreenParams.y, 1.0);
                float t = _Time.y * _TimeScale;

                float2 p = uv - 0.5;
                p.x *= aspect;
                p *= 2.1;

                float depth = smoothstep(1.0, 0.0, uv.y);
                float vignette = smoothstep(1.35, 0.18, length(p));
                float3 col = lerp(_AbyssColor.rgb, _DeepColor.rgb, depth);
                col *= lerp(0.46, 1.0, vignette);

                float caustic = sin((uv.y * 26.0 + Fbm(float2(uv.x * 3.0, uv.y * 5.0 + t * 0.12)) * 6.0) + t * 0.7);
                caustic = smoothstep(0.58, 1.0, caustic * 0.5 + 0.5) * smoothstep(0.08, 0.85, uv.y);
                col += _GlowColor.rgb * caustic * 0.075;

                float field = TuringField(p, t);
                float stripes = smoothstep(0.47, 0.58, field) - smoothstep(0.74, 0.92, field);
                float veins = smoothstep(0.68, 0.92, field);
                float garden = GardenBranch(p + float2(sin(t * 0.2) * 0.035, 0.0), t);
                float spores = SporeField(uv, aspect, t);

                float glow = saturate(stripes * 0.75 + veins * 0.65 + garden + spores);
                float3 livingColor = lerp(_GlowColor.rgb, _AccentColor.rgb, field);
                col = lerp(col, livingColor * 0.42, stripes * 0.62);
                col += _BranchColor.rgb * garden * 0.95;
                col += livingColor * veins * 0.36;
                col += _GlowColor.rgb * spores * 0.95;

                float centralBloom = exp(-length(p - float2(0.0, 0.1)) * 2.4) * garden;
                col += lerp(_BranchColor.rgb, _AccentColor.rgb, 0.45) * centralBloom * _GlowIntensity * 0.72;
                col += livingColor * glow * _GlowIntensity * 0.22;

                float abyssDust = Fbm(uv * float2(95.0, 60.0) + t) * 0.035;
                col += abyssDust * _GlowColor.rgb;
                col = pow(saturate(col), 1.0 / 2.2);
                return float4(col, 1.0);
            }
            ENDHLSL
        }
    }

    FallBack Off
}
