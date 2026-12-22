Shader "ShaderLabCourse/Medusa"
{
    SubShader
    {
        Pass
        {
            Name "Pelagic"
            ZTest Always ZWrite Off Cull Off
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex VS
            #pragma fragment PS
            #include "UnityCG.cginc"
            #define MEDUSA_UNITY 1
            #include "Medusa.hlsl"

            float4 VS(uint vertex : SV_VertexID) : SV_POSITION
            {
                return float4(float2((vertex << 1) & 2, vertex & 2) * 2 - 1, .5, 1);
            }
            ENDHLSL
        }
    }
}
