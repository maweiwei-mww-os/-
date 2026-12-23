Shader "ShaderLabCourse/Showcase/WakeGrove"
{
    SubShader
    {
        Cull Off ZTest Always ZWrite Off
        HLSLINCLUDE
        #include "UnityCG.cginc"
        float4 _Frame;  // resolution, time
        float4 _Seed;   // live light position in viewport UV, follow amount
        float4 _Look;   // x,y head motion, zoom, moon strength
        float4 _Pulse;  // last point of contact, elapsed seconds (-1 if none)
        Texture2D<float4> _DistanceTex, _BankTex, _FrondsTex;
        Texture2D<float4> _WorldTex, _WaterTex, _GlowTex, _SoftTex;
        SamplerState sampler_DistanceTex, sampler_BankTex, sampler_FrondsTex;
        SamplerState sampler_WorldTex, sampler_WaterTex, sampler_GlowTex, sampler_SoftTex;
        static const float2 AR=float2(1.77777778,1.);
        static const float PI2=6.2831853;
        struct Screen { float4 clipPos:SV_POSITION; float2 uv:TEXCOORD0; };
        Screen GroveVertex(uint id:SV_VertexID)
        {
            Screen o;
            o.uv=float2((id<<1)&2,id&2);
            float2 q=o.uv*2.-1.;
            #if UNITY_UV_STARTS_AT_TOP
                q.y=-q.y;
            #endif
            o.clipPos=float4(q,.5,1.);
            return o;
        }
        float sq(float a){return a*a;}
        float norm2(float2 v){return dot(v,v);}
        float g(float x){return exp2(-x*x);}
        float2 circleAt(float a){float s,c; sincos(a,s,c); return float2(c,s);}
        float2 rot(float2 p,float a){float2 r=circleAt(a); return p*r.x+float2(-p.y,p.x)*r.y;}
        float3 paint(float3 rgb)
        {
            #if defined(UNITY_COLORSPACE_GAMMA)
                rgb=GammaToLinearSpace(rgb);
            #endif
            return max(0.,rgb);
        }
        float rnd(float2 p)
        {
            float3 a=frac(p.xyx*float3(.1031,.11369,.13787));
            a+=dot(a,a.yzx+19.19);
            return frac((a.x+a.y)*a.z);
        }
        float waveNoise(float2 p)
        {
            float2 a=floor(p), u=frac(p);
            u=u*u*(3.-2.*u);
            return lerp(lerp(rnd(a),rnd(a+float2(1,0)),u.x),
                        lerp(rnd(a+float2(0,1)),rnd(a+1.),u.x),u.y);
        }
        float turbulence(float2 p)
        {
            float2 q=float2(1.68*p.x-1.29*p.y,1.68*p.y+1.29*p.x)+34.;
            return .6*waveNoise(p)+.28*waveNoise(q)+.12*waveNoise(p*4.53);
        }
        float awakening(){return smoothstep(.55,4.9,_Frame.z);}
        float2 viewShift()
        {
            float t=_Frame.z;
            return _Look.xy+float2(.17*sin(t*.29),.10*sin(.44*t));
        }
        // Each painted plane has independent depth and a small overscan for panning.
        float2 farUV(float2 uv) {return (uv-.5)*.965/_Look.z+.5+viewShift()*float2(.01,.009);}
        float2 bankOffset(){return float2(.009,-.021)+viewShift()*float2(.028,.019);}
        float2 bankUV(float2 uv) {return (uv-.5)*.929/_Look.z+.5+bankOffset();}
        float2 bankScreen(float2 p) {return (p-.5-bankOffset())*(_Look.z/.929)+.5;}
        float2 frondUV(float2 uv) {return (uv-.5)*.845/_Look.z+.5+viewShift()*float2(.061,.046);}
        float waterLevel(){return (.175-.5-.009*viewShift().y)*(_Look.z/.965)+.5;}
        float2 seedAt(float t)
        {
            float lift=smoothstep(.4,4.45,t);
            float2 tip=float2(.463,.348);
            float2 autoPos=tip+float2(.017*sin(t*1.19)+.019*sin(.47*t),.139+.021*sin(t*1.48))*lift;
            return lerp(bankScreen(autoPos),_Seed.xy,smoothstep(0.,1.,_Seed.z));
        }
        float pulseAt(float d)
        {
            float t=_Pulse.z;
            return t<0.?0.:g((d-.43*t)*22.)*exp2(-1.75*t);
        }
        ENDHLSL

        Pass
        {
            Name "The clearing"
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex GroveVertex
            #pragma fragment GroveWorld
            #include "Clearing.hlsl"
            ENDHLSL
        }

        Pass
        {
            Name "Stillwater"
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex GroveVertex
            #pragma fragment GrovePond
            #include "Pond.hlsl"
            ENDHLSL
        }

        Pass
        {
            Name "Luminance"
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex GroveVertex
            #pragma fragment GroveExtract
            #include "Pond.hlsl"
            ENDHLSL
        }

        Pass
        {
            Name "Bloom"
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex GroveVertex
            #pragma fragment GroveSoft
            #include "Pond.hlsl"
            ENDHLSL
        }

        Pass
        {
            Name "Near leaves and film"
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex GroveVertex
            #pragma fragment GroveGrade
            #include "Pond.hlsl"
            ENDHLSL
        }
    }
    Fallback Off
}
