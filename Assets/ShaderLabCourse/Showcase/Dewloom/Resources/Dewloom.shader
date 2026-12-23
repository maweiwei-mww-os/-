Shader "ShaderLabCourse/Showcase/Dewloom"
{
    SubShader
    {
        Pass
        {
            Name "First Light"
            ZTest Always ZWrite Off Cull Off
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex VS
            #pragma fragment PS
            #include "UnityCG.cginc"
            #define DEW_UNITY 1
            #include "Dewloom.hlsl"

            float4 VS(uint id : SV_VertexID) : SV_POSITION
            {
                float2 corner=float2((id<<1)&2,id&2);
                return float4(2*corner-1,.5,1);
            }
            ENDHLSL
        }
    }
}
