// Reference study: https://zhuanlan.zhihu.com/p/2010357453523530486
// Original implementation and procedural assets, not extracted game content.
Shader "ShaderToy/EndfieldStudy/Character"
{
    Properties
    {
        _BaseColor("Base Color", Color) = (1,1,1,1)
        _BaseMap("Base Map", 2D) = "white" {}
        _Ramp("Lighting Ramp", 2D) = "white" {}
        _FaceSDF("Face SDF", 2D) = "white" {}
        _ShadowColor("Shadow Tint", Color) = (0.48,0.38,0.5,1)
        _Emission("Emission", Color) = (0,0,0,1)
        [Enum(Cloth,0,Face,1,Hair,2,Metal,3,Skin,4,Eye,5)] _Surface("Surface", Float) = 0
        _Roughness("Roughness", Range(0.08,1)) = 0.5
        _Metallic("Metallic", Range(0,1)) = 0
        _Rim("Rim", Range(0,1)) = 0.18
        _Specular("Specular", Range(0,2)) = 0.4
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry" }
        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
        CBUFFER_START(UnityPerMaterial)
        float4 _BaseColor, _BaseMap_ST, _ShadowColor, _Emission;
        float _Surface, _Roughness, _Metallic, _Rim, _Specular;
        CBUFFER_END
        TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
        TEXTURE2D(_Ramp); SAMPLER(sampler_Ramp);
        TEXTURE2D(_FaceSDF); SAMPLER(sampler_FaceSDF);
        float4 _StudyForward, _StudyRight;
        float _StudyDebug;
        struct Attributes { float4 positionOS:POSITION; float3 normalOS:NORMAL; float4 tangentOS:TANGENT; float2 uv:TEXCOORD0; };
        struct Varyings { float4 positionCS:SV_POSITION; float3 positionWS:TEXCOORD0; float3 normalWS:TEXCOORD1; float2 uv:TEXCOORD2; float3 tangentWS:TEXCOORD3; };
        Varyings Vert(Attributes v)
        {
            Varyings o;
            o.positionWS=TransformObjectToWorld(v.positionOS.xyz);
            o.positionCS=TransformWorldToHClip(o.positionWS);
            o.normalWS=TransformObjectToWorldNormal(v.normalOS);
            o.tangentWS=TransformObjectToWorldDir(v.tangentOS.xyz);
            o.uv=v.uv;
            return o;
        }
        ENDHLSL
        Pass
        {
            Name "CharacterForward"
            Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHTS
            half4 Frag(Varyings i):SV_Target
            {
                float3 n=normalize(i.normalWS);
                float3 v=SafeNormalize(GetWorldSpaceViewDir(i.positionWS));
                Light light=GetMainLight(TransformWorldToShadowCoord(i.positionWS));
                float3 l=light.direction;
                float3 h=SafeNormalize(l+v);
                float3 base=SAMPLE_TEXTURE2D(_BaseMap,sampler_BaseMap,i.uv).rgb*_BaseColor.rgb;
                float ndl=dot(n,l);
                float shade=smoothstep(-0.08,0.12,ndl);
                if (_Surface>0.5 && _Surface<1.5)
                {
                    float3 flatL=SafeNormalize(float3(l.x,0,l.z));
                    float facing=dot(flatL,_StudyForward.xyz);
                    float side=dot(flatL,_StudyRight.xyz);
                    float2 faceUV=float2(side<0 ? 1-i.uv.x:i.uv.x,i.uv.y);
                    float sdf=SAMPLE_TEXTURE2D(_FaceSDF,sampler_FaceSDF,faceUV).r;
                    shade=smoothstep(1-facing-0.08,1-facing+0.08,sdf);
                }
                // Face shadows use the authored threshold field; small facial geometry
                // must not imprint shadow-map artifacts over the designed boundary.
                if (_Surface<0.5 || _Surface>1.5) shade*=lerp(0.25,1,light.shadowAttenuation);
                float3 ramp=SAMPLE_TEXTURE2D(_Ramp,sampler_Ramp,float2(saturate(shade),0.5)).rgb;
                float3 diffuse=base*lerp(_ShadowColor.rgb,1,ramp)*(1-_Metallic*0.75);
                float rough=max(_Roughness,0.08);
                float nh=saturate(dot(n,h));
                float a2=rough*rough*rough*rough;
                float d=a2/max(0.001,PI*pow(nh*nh*(a2-1)+1,2));
                float spec=smoothstep(0.25,0.8,d*0.08)*shade*_Specular;
                if (_Surface>1.5 && _Surface<2.5)
                {
                    // A strand-oriented band, modulated by longitudinal UV grain.
                    float3 t=SafeNormalize(cross(i.tangentWS,n));
                    float th=dot(t,h);
                    float band=pow(sqrt(saturate(1-th*th)),48);
                    float grain=0.97+0.03*sin(i.uv.x*420);
                    spec=smoothstep(0.1,0.9,band)*grain*shade*_Specular*0.6;
                }
                float ao=1;
                #if defined(_SCREEN_SPACE_OCCLUSION)
                    ao=GetScreenSpaceAmbientOcclusion(GetNormalizedScreenSpaceUV(i.positionCS)).indirectAmbientOcclusion;
                #endif
                float3 ambient=SampleSH(n)*base*0.32*ao;
                float3 env=GlossyEnvironmentReflection(reflect(-v,n),rough,1)*lerp(0.035,base,_Metallic)*ao;
                float rim=pow(1-saturate(dot(n,v)),3.5)*_Rim*smoothstep(-0.5,0.8,dot(n,l));
                float3 color=diffuse*light.color*0.72+ambient+env+spec*0.4*lerp(1,base,_Metallic)+rim*float3(0.65,0.9,1)+_Emission.rgb;
                if (_Surface>4.5) color=base*lerp(0.86,1,saturate(ndl))*light.color;
                if (_StudyDebug>0.5 && _StudyDebug<1.5) color=base;
                else if (_StudyDebug>1.5 && _StudyDebug<2.5) color=shade.xxx;
                else if (_StudyDebug>2.5 && _StudyDebug<3.5) color=n*0.5+0.5;
                else if (_StudyDebug>3.5) color=(spec+rim).xxx;
                return half4(color,1);
            }
            ENDHLSL
        }
        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode"="ShadowCaster" }
            ZWrite On ColorMask 0
            HLSLPROGRAM
            #pragma vertex ShadowVert
            #pragma fragment EmptyFrag
            float3 _LightDirection;
            float4 ShadowVert(Attributes i):SV_POSITION
            {
                float3 p=TransformObjectToWorld(i.positionOS.xyz);
                float3 n=TransformObjectToWorldNormal(i.normalOS);
                float4 c=TransformWorldToHClip(ApplyShadowBias(p,n,_LightDirection));
                #if UNITY_REVERSED_Z
                    c.z=min(c.z,UNITY_NEAR_CLIP_VALUE*c.w);
                #else
                    c.z=max(c.z,UNITY_NEAR_CLIP_VALUE*c.w);
                #endif
                return c;
            }
            half4 EmptyFrag():SV_Target { return 0; }
            ENDHLSL
        }
        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode"="DepthOnly" }
            ColorMask R
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment DepthFrag
            half4 DepthFrag(Varyings i):SV_Target { return i.positionCS.z; }
            ENDHLSL
        }
        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode"="DepthNormals" }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment NormalFrag
            half4 NormalFrag(Varyings i):SV_Target { return half4(normalize(i.normalWS),0); }
            ENDHLSL
        }
    }
}
