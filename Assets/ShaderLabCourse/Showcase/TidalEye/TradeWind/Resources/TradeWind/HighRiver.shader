Shader "Hidden/TradeWind/HighRiver"
{
    SubShader
    {
        Cull Off
        HLSLINCLUDE
        #pragma target 4.0
        #include "../../HighRiver.hlsl"
        ENDHLSL

        Pass
        {
            Name "Relief"
            ZWrite On ZTest LEqual
            HLSLPROGRAM
            #pragma vertex shadowVertex
            #pragma fragment castDepth
            ENDHLSL
        }
        Pass
        {
            Name "High cirrus and cumulus"
            ZWrite Off ZTest Always
            HLSLPROGRAM
            #pragma vertex screenVertex
            #pragma fragment atmosphere
            ENDHLSL
        }
        Pass
        {
            Name "Sky"
            ZWrite Off ZTest Always
            HLSLPROGRAM
            #pragma vertex screenVertex
            #pragma fragment skyCopy
            ENDHLSL
        }
        Pass
        {
            Name "Stone and timber"
            ZWrite On ZTest LEqual
            HLSLPROGRAM
            #pragma vertex worldVertex
            #pragma fragment surface
            ENDHLSL
        }
        Pass
        {
            Name "River, optical haze and film response"
            ZWrite Off ZTest Always
            HLSLPROGRAM
            #pragma vertex screenVertex
            #pragma fragment riverPrint
            ENDHLSL
        }
        Pass
        {
            Name "Oar spray"
            ZWrite Off ZTest Always
            Blend SrcAlpha OneMinusSrcAlpha
            ColorMask RGB
            HLSLPROGRAM
            #pragma vertex splashVertex
            #pragma fragment splashColour
            ENDHLSL
        }
        Pass
        {
            Name "Runoff from wheel paddles"
            ZWrite Off ZTest Always
            Blend SrcAlpha OneMinusSrcAlpha
            ColorMask RGB
            HLSLPROGRAM
            #pragma vertex paddleDrip
            #pragma fragment splashColour
            ENDHLSL
        }
    }
    Fallback Off
}
