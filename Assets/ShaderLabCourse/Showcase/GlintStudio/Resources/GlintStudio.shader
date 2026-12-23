Shader "ShaderLabCourse/Showcase/GlintStudio"
{
    SubShader
    {
        ZTest Always ZWrite Off Cull Off
        HLSLINCLUDE
        #include "UnityCG.cginc"
        float4 _Frame;   // full resolution, seconds, material index
        float4 _Pointer; // normalized mouse (y up), stir, key light azimuth
        float4 _Lens;    // focal strip, aperture, zoom, time scale

        Texture2D<float4> _SceneTex, _BlurTex, _RefineTex;
        SamplerState sampler_SceneTex, sampler_BlurTex, sampler_RefineTex;

        struct Screen { float4 clipPos:SV_POSITION; float2 uv:TEXCOORD0; };
        float4 clipUV(float2 uv)
        {
            float2 q=uv*2.-1.;
            #if UNITY_UV_STARTS_AT_TOP
                q.y=-q.y;
            #endif
            return float4(q,.5,1.);
        }
        Screen ScreenVS(uint id:SV_VertexID)
        {
            Screen o;
            o.uv=float2((id<<1)&2,id&2);
            o.clipPos=clipUV(o.uv);
            return o;
        }
        float2 polar(float theta)
        {
            float s,c; sincos(theta,s,c); return float2(c,s);
        }
        float2 spin(float2 q,float angle)
        {
            float2 r=polar(angle);
            return float2(r.x*q.x-r.y*q.y,r.y*q.x+r.x*q.y);
        }
        float peak(float3 rgb){return max(rgb.r,max(rgb.g,rgb.b));}
        float h12(float2 p)
        {
            float3 a=frac(float3(p.xyx)*float3(.1031,.11369,.13787));
            a+=dot(a,a.yzx+19.19);
            return frac((a.x+a.y)*a.z);
        }
        ENDHLSL

        Pass
        {
            Name "Mineral bed"
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex ScreenVS
            #pragma fragment BedPS
            #include "Mineral.hlsl"
            ENDHLSL
        }
        Pass
        {
            Name "Aperture gather"
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex ScreenVS
            #pragma fragment GatherPS
            #include "Lens.hlsl"
            ENDHLSL
        }
        Pass
        {
            Name "Depth resolve"
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex ScreenVS
            #pragma fragment RefinePS
            #include "Lens.hlsl"
            ENDHLSL
        }
        Pass
        {
            Name "Film"
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex ScreenVS
            #pragma fragment GradePS
            #include "Lens.hlsl"
            ENDHLSL
        }
        Pass
        {
            Name "Specular discs"
            Blend One One
            ColorMask RGB
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex ApertureVS
            #pragma fragment AperturePS
            #include "Lens.hlsl"
            ENDHLSL
        }
    }
    Fallback Off
}
