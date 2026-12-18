Shader "ShaderLabCourse/Showcase/Night Ferry"
{
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Background" }
        Cull Off
        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "FerryInk.hlsl"
        #include "FerryEffects.hlsl"
        ENDHLSL
        Pass
        {
            Name "Finish"
            Tags { "LightMode"="SRPDefaultUnlit" }
            ZTest Always ZWrite Off
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex FinalVS
            #pragma fragment FinishPS
            ENDHLSL
        }
        Pass
        {
            Name "Moon shadow"
            Tags { "LightMode"="NightFerryInternal" }
            ZTest LEqual ZWrite On
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex ShadowVS
            #pragma fragment ShadowPS
            ENDHLSL
        }
        Pass
        {
            Name "Valley"
            Tags { "LightMode"="NightFerryInternal" }
            ZTest Always ZWrite Off
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex ScreenVS
            #pragma fragment SkyPS
            ENDHLSL
        }
        Pass
        {
            Name "Ink"
            Tags { "LightMode"="NightFerryInternal" }
            ZTest LEqual ZWrite On
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex WorldVS
            #pragma fragment WorldPS
            ENDHLSL
        }
        Pass
        {
            Name "Sword arcs"
            Tags { "LightMode"="NightFerryInternal" }
            ZTest LEqual ZWrite Off
            ColorMask RGB Blend SrcAlpha One
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex ArcVS
            #pragma fragment ArcPS
            ENDHLSL
        }
        Pass
        {
            Name "Wind"
            Tags { "LightMode"="NightFerryInternal" }
            ZTest LEqual ZWrite Off
            ColorMask RGB Blend SrcAlpha OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex AirVS
            #pragma fragment AirPS
            ENDHLSL
        }
        Pass
        {
            Name "Highlights"
            Tags { "LightMode"="NightFerryInternal" }
            ZTest Always ZWrite Off
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex ScreenVS
            #pragma fragment BrightPS
            ENDHLSL
        }
        Pass
        {
            Name "Horizontal"
            Tags { "LightMode"="NightFerryInternal" }
            ZTest Always ZWrite Off
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex ScreenVS
            #pragma fragment BlurX
            ENDHLSL
        }
        Pass
        {
            Name "Vertical"
            Tags { "LightMode"="NightFerryInternal" }
            ZTest Always ZWrite Off
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex ScreenVS
            #pragma fragment BlurY
            ENDHLSL
        }
    }
    Fallback Off
}
