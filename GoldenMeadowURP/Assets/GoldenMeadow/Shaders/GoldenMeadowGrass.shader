Shader "Golden Meadow/Wind Grass"
{
    Properties
    {
        _RootColor ("Olive Roots", Color) = (0.36, 0.37, 0.19, 1)
        _BladeColor ("Wheat Gold", Color) = (0.74, 0.55, 0.24, 1)
        _TipColor ("Sunlit Tips", Color) = (0.98, 0.79, 0.45, 1)
        _WindDirection ("Wind Direction XZ", Vector) = (0.52, 0.85, 0, 0)
        _WindStrength ("Wind Strength", Range(0, 0.7)) = 0.35
        _WindSpeed ("Wind Speed", Range(0, 5)) = 2.15
        _WindFrequency ("Wind Frequency", Range(0, 3)) = 0.76
    }

    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Opaque" "Queue" = "Geometry" }
        Cull Off

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

        CBUFFER_START(UnityPerMaterial)
            float4 _RootColor;
            float4 _BladeColor;
            float4 _TipColor;
            float4 _WindDirection;
            float _WindStrength;
            float _WindSpeed;
            float _WindFrequency;
        CBUFFER_END

        float2 _GoldenMeadowPreviewClock;

        struct Attributes
        {
            float3 positionOS : POSITION;
            float3 normalOS : NORMAL;
            float2 blade : TEXCOORD0;
            float2 anchorXZ : TEXCOORD1;
            half4 color : COLOR;
        };

        float3 BendWithWind(Attributes input, out float gust)
        {
            float3 positionWS = TransformObjectToWorld(input.positionOS);
            float2 anchorWS = TransformObjectToWorld(float3(input.anchorXZ.x, 0, input.anchorXZ.y)).xz;
            float2 direction = _WindDirection.xy * rsqrt(max(dot(_WindDirection.xy, _WindDirection.xy), 0.0001));
            float time = lerp(_Time.y, _GoldenMeadowPreviewClock.x, _GoldenMeadowPreviewClock.y);

            // The same world-space wave traverses every tuft in order.
            float phase = dot(anchorWS, direction) * _WindFrequency - time * _WindSpeed;
            float broadWave = smoothstep(-0.38, 0.92, sin(phase));
            float flutter = sin(time * _WindSpeed * 2.32 - phase * 1.14 + input.blade.y * 6.283);
            gust = 0.09 + broadWave * 0.91 + flutter * 0.12;

            // The roots have height zero, so only the upper blade bends.
            float height = input.blade.x;
            float bend = _WindStrength * gust * height * height;
            positionWS.xz += direction * bend;
            positionWS.y -= abs(bend) * 0.18;
            return positionWS;
        }
        ENDHLSL

        Pass
        {
            Name "Grass Forward"
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                half3 normalWS : TEXCOORD0;
                half2 heightAndGust : TEXCOORD1;
                half3 palette : TEXCOORD2;
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                float gust;
                float3 positionWS = BendWithWind(input, gust);
                output.positionCS = TransformWorldToHClip(positionWS);
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                output.heightAndGust = half2(input.blade.x, gust);
                output.palette = input.color.rgb;
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                half height = input.heightAndGust.x;
                half goldBand = smoothstep(0.11h, 0.76h, height);
                half tipBand = smoothstep(0.55h, 1.0h, height);
                half3 middle = lerp(_BladeColor.rgb * 0.63h, _BladeColor.rgb * 1.10h, input.palette.r);
                half3 color = lerp(_RootColor.rgb * lerp(0.72h, 1.10h, input.palette.g), middle, goldBand);
                half tipAmount = saturate(tipBand * (0.57h + input.palette.g * 0.27h + input.palette.b * 0.24h));
                color = lerp(color, _TipColor.rgb, tipAmount);

                half facing = saturate(dot(input.normalWS, GetMainLight().direction));
                half sunBand = smoothstep(0.25h, 0.79h, facing);
                half shade = lerp(0.76h, 1.07h, sunBand);
                // A coherent wash of light makes the traveling wave readable from a high camera.
                half waveLight = 1.0h + 0.14h * saturate(input.heightAndGust.y) * goldBand;
                return half4(color * shade * waveLight, 1);
            }
            ENDHLSL
        }

        Pass
        {
            Name "Grass Shadow Caster"
            Tags { "LightMode" = "ShadowCaster" }
            ZWrite On
            ColorMask 0

            HLSLPROGRAM
            #pragma vertex ShadowVert
            #pragma fragment ShadowFrag
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW

            float3 _LightDirection;
            float3 _LightPosition;

            float4 ShadowVert(Attributes input) : SV_POSITION
            {
                float gust;
                float3 positionWS = BendWithWind(input, gust);
                float3 normalWS = TransformObjectToWorldNormal(input.normalOS);
            #if defined(_CASTING_PUNCTUAL_LIGHT_SHADOW)
                float3 lightDirection = normalize(_LightPosition - positionWS);
            #else
                float3 lightDirection = _LightDirection;
            #endif
                float4 positionCS = TransformWorldToHClip(ApplyShadowBias(positionWS, normalWS, lightDirection));
            #if UNITY_REVERSED_Z
                positionCS.z = min(positionCS.z, UNITY_NEAR_CLIP_VALUE);
            #else
                positionCS.z = max(positionCS.z, UNITY_NEAR_CLIP_VALUE);
            #endif
                return positionCS;
            }

            half4 ShadowFrag() : SV_Target
            {
                return 0;
            }
            ENDHLSL
        }
    }
}
