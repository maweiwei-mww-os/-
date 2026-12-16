Shader "Hidden/ShaderLabCourse/TidalEye/Firmament"
{
    SubShader
    {
        Cull Off
        HLSLINCLUDE
        #pragma target 4.0
        #include "TradeWind/Illustration.hlsl"
        #include "TradeWind/Breakers.hlsl"
        ENDHLSL
        Pass
        {
            Name "Sun plate"
            ZTest LEqual ZWrite On
            HLSLPROGRAM
            #pragma vertex sunVert
            #pragma fragment sunFrag
            ENDHLSL
        }
        Pass
        {
            Name "Reflected pigment"
            ZTest LEqual ZWrite On
            HLSLPROGRAM
            #pragma vertex mirrorVert
            #pragma fragment glass
            ENDHLSL
        }
        Pass
        {
            Name "Cumulus"
            ZTest Always ZWrite Off
            HLSLPROGRAM
            #pragma vertex skyVert
            #pragma fragment firmament
            ENDHLSL
        }
        Pass
        {
            Name "Pigment"
            ZTest LEqual ZWrite On
            HLSLPROGRAM
            #pragma vertex inkVert
            #pragma fragment pigment
            ENDHLSL
        }
        Pass
        {
            Name "Wind sea"
            ZTest LEqual ZWrite On
            HLSLPROGRAM
            #pragma vertex waveVert
            #pragma fragment breakers
            ENDHLSL
        }
    }
    Fallback Off
}
