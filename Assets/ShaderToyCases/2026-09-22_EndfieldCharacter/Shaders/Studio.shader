Shader "ShaderToy/EndfieldStudy/Studio"
{
    Properties { _BaseColor("Color",Color)=(0.89,0.905,0.92,1) }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" }
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            CBUFFER_START(UnityPerMaterial)
            float4 _BaseColor;
            CBUFFER_END
            struct V { float4 positionCS:SV_POSITION; float3 world:TEXCOORD0; };
            V Vert(float4 p:POSITION) { V o; o.world=TransformObjectToWorld(p.xyz); o.positionCS=TransformWorldToHClip(o.world); return o; }
            half4 Frag(V i):SV_Target
            {
                float shadow=GetMainLight(TransformWorldToShadowCoord(i.world)).shadowAttenuation;
                float contact=exp(-dot(i.world.xz,i.world.xz)*5);
                return half4(_BaseColor.rgb*(1-0.05*contact)*lerp(0.88,1,shadow),1);
            }
            ENDHLSL
        }
    }
}
