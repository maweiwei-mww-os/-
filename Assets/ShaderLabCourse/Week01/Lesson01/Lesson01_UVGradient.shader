Shader "ShaderLabCourse/01_UVGradient"
{
    Properties
    {
        _ColorA ("Color A (U = 0)", Color) = (0, 0, 0, 1)
        _ColorB ("Color B (U = 1)", Color) = (1, 0, 0, 1)
    }

    HLSLINCLUDE
    #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

    CBUFFER_START(UnityPerMaterial)
        float4 _ColorA;
        float4 _ColorB;
    CBUFFER_END

    struct Attributes
    {
        float3 positionOS : POSITION;
        float2 uv : TEXCOORD0;
    };

    struct Varyings
    {
        float4 positionCS : SV_POSITION;
        float2 uv : TEXCOORD0;
    };

    Varyings vert(Attributes IN)
    {
        Varyings OUT;
        OUT.positionCS = TransformObjectToHClip(IN.positionOS);
        OUT.uv = IN.uv;  // 把顶点的 UV 交给光栅化阶段插值。
        return OUT;
    }

    // 第一课只改这里。每次实验只保留一个 return。
    float4 frag(Varyings IN) : SV_Target
    {
        // 实验 1  return float4(1, 0, 0, 1);
        // 实验 2  return float4(IN.uv.x, 0, 0, 1);
        // 课堂题  return float4(0, IN.uv.x, 0, 1);

        float t = IN.uv.x;  // 换成 IN.uv.y 试试看。
        return lerp(_ColorA, _ColorB, t);
    }
    ENDHLSL

    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Opaque" }
        Pass
        {
            Name "UVGradient"
            Tags { "LightMode" = "SRPDefaultUnlit" }
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            ENDHLSL
        }
    }

    // 原书的内置管线也能在编辑模式预览。两个 Pass 共用上面的 frag。
    SubShader
    {
        Tags { "RenderType" = "Opaque" }
        Pass
        {
            Name "BookPreview"
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            ENDHLSL
        }
    }
}
