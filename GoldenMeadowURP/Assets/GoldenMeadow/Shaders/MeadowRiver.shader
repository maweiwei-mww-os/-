Shader "Golden Meadow/Painted River"
{
    Properties
    {
        _DeepColor ("Deep Water", Color) = (0.15, 0.56, 0.65, 1)
        _ShallowColor ("Shallow Water", Color) = (0.44, 0.74, 0.68, 1)
        _GlintColor ("Glints", Color) = (0.82, 0.96, 0.86, 1)
        _FlowSpeed ("Flow Speed", Range(0, 2)) = 0.42
    }

    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry" }
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _DeepColor;
                half4 _ShallowColor;
                half4 _GlintColor;
                float _FlowSpeed;
            CBUFFER_END

            float2 _GoldenMeadowPreviewClock;

            struct Attributes
            {
                float3 positionOS : POSITION;
                float2 riverUV : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 riverUV : TEXCOORD0;
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(input.positionOS);
                output.riverUV = input.riverUV;
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float time = lerp(_Time.y, _GoldenMeadowPreviewClock.x, _GoldenMeadowPreviewClock.y);
                float across = input.riverUV.x;
                float downstream = input.riverUV.y + time * _FlowSpeed;
                float shore = abs(across);
                half depth = 1.0h - smoothstep(0.28h, 0.93h, shore);
                half3 color = lerp(_ShallowColor.rgb, _DeepColor.rgb, depth);

                // Break overlapping traveling waves into short, painted strokes.
                float phase = downstream * 3.2 + across * 11.1 + 0.69 * sin(across * 8.6 - downstream * 0.91);
                float wave = sin(phase);
                float strokes = smoothstep(0.72, 0.94 + fwidth(wave), wave);
                float breakupPhase = downstream * 1.47 + across * 16.8 + 1.18 * sin(downstream * 0.58);
                float breakup = smoothstep(0.12, 0.88, sin(breakupPhase) * 0.5 + 0.5);
                half sparkle = strokes * breakup * lerp(0.22h, 0.08h, depth);
                float bankLine = (1.0 - smoothstep(0.015, 0.085, abs(shore - 0.81))) * (0.66 + 0.34 * sin(downstream * 1.1));
                color = lerp(color, _GlintColor.rgb, saturate(sparkle + 0.15h * bankLine));
                return half4(color, 1.0h);
            }
            ENDHLSL
        }
    }
}
