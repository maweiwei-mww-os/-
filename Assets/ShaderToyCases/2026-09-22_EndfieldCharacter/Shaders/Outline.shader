Shader "ShaderToy/EndfieldStudy/Outline"
{
    Properties { _Color("Color",Color)=(0.065,0.055,0.085,1) _Width("Width",Range(0,0.01))=0.0015 }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry-1" }
        Pass
        {
            Tags { "LightMode"="SRPDefaultUnlit" }
            Cull Front ZWrite On
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
            float4 _Color; float _Width;
            CBUFFER_END
            float4 Vert(float4 p:POSITION,float3 n:NORMAL):SV_POSITION
            {
                float3 world=TransformObjectToWorld(p.xyz)+TransformObjectToWorldNormal(n)*_Width;
                return TransformWorldToHClip(world);
            }
            half4 Frag():SV_Target { return _Color; }
            ENDHLSL
        }
    }
}
