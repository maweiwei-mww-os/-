Shader "ShaderLabCourse/Showcase/KobeForm"
{
    SubShader
    {
        Cull Off
        HLSLINCLUDE
        #include "UnityCG.cginc"
        #include "Outsole.hlsl"
        float _Paper;
        float4x4 _Pose, _Studio;
        float4 _Window; // aspect ratio, magnification, shoe number, frame height
        float3 pivot() {return float3(.5,.244,0);}
        float4 clipPoint(float3 p)
        {
            float z=.5+p.z*.65;
            #if UNITY_REVERSED_Z
            z=1-z;
            #elif defined(SHADER_API_GLCORE) || defined(SHADER_API_GLES3)
            z=z*2-1;
            #endif
            return float4(p.xy,z,1);
        }
        struct App {float4 p:POSITION; float3 n:NORMAL; float3 uv:TEXCOORD0; float4 dye:COLOR; float2 station:TEXCOORD1;};
        struct Lit {float4 pos:SV_POSITION; float3 p:TEXCOORD0; float3 n:TEXCOORD1; float3 uv:TEXCOORD2; float3 color:TEXCOORD3; float2 station:TEXCOORD4;};
        struct Flat {float4 pos:SV_POSITION;float2 q:TEXCOORD0;};
        float4 finish(float3 c)
        {
            #ifndef UNITY_COLORSPACE_GAMMA
            c=GammaToLinearSpace(saturate(c));
            #endif
            return float4(saturate(c),1);
        }
        ENDHLSL
        Pass
        {
            Name "Depth from softbox"
            ZWrite On ZTest LEqual
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex depthVS
            #pragma fragment depthPS
            float4 depthVS(App i,out float d:TEXCOORD0):SV_POSITION
            {
                float3 q=mul((float3x3)_Studio,TreadDeform(i.p.xyz,i.uv)-pivot());
                d=q.z+.5;
                q.xy*=1.64;
                return clipPoint(q);
            }
            float depthPS(float d:TEXCOORD0):SV_Target{return d;}
            ENDHLSL
        }
        Pass
        {
            Name "Seamless paper"
            ZTest Always ZWrite Off
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex backdrop
            #pragma fragment photo
            Flat backdrop(uint id:SV_VertexID)
            {
                Flat o;
                o.q=float2((id<<1)&2,id&2)*2-1;
                o.pos=float4(o.q,.5,1);
                #if UNITY_UV_STARTS_AT_TOP
                o.pos.y=-o.pos.y;
                #endif
                return o;
            }
            float4 photo(Flat i):SV_Target
            {
                float2 q=i.q*float2(_Window.x,1)/_Window.y;
                float3 ray=_Pose[2].xyz;
                float intensity=.097+.244*exp(-2.33*q.x*q.x-6.6*(q.y+.167)*(q.y+.167));
                float spread=abs(ray.x);
                float h=q.y+.244;
                float contact=saturate((ray.y+.012)*10.0);
                float span=lerp(.445,.14,spread*spread);
                float3 c=intensity*float3(1.045,1.012,1.);
                float floorArea=smoothstep(.076,-.06,h);
                float2 grit=i.pos.xy;
                float grain=frac(52.982*frac(dot(grit,float2(.06711056,.00583715))))-.5;
                float streak=frac(52.982*frac(dot(floor(grit*float2(.29,.91)),float2(.06711,.005837))))-.5;
                c+=.062*floorArea+(grain+.62*streak)*(.008+.101*floorArea);
                float fall=q.y+.244*_Pose[1].y;
                float shade=exp(-pow(abs(q.x/(span*1.25)),4.)-pow(abs(fall)/(.062+abs(ray.y)*.13),2.));
                float close=exp(-pow(abs((q.x-.021)/(.91*span)),6.)-pow(abs(fall+.002)/(.008+abs(ray.y)*.145),2.));
                // Project the footprint onto the table with the same view rotation as the model.
                float3 plane=mul(float3(q,0.),(float3x3)_Pose);
                plane+=ray*(.244+plane.y)/max(.055,-ray.y);
                float lateral=abs(plane.z)/(.156+max(0.,-ray.y)*.033);
                float s=pow(abs(plane.x)/.478,4.)+lateral*lateral;
                float floorShadow=(.6*exp(-s*1.14)+.47*exp(-s*.84))*(1.-.73*smoothstep(.27,.96,-ray.y));
                float shadow=min(.925,lerp(.55*shade+.37*close,floorShadow,smoothstep(.086,.26,-ray.y)))*(1.-contact);
                float3 paper=float3(.969,.969,.968)-.041*dot(q,q)+.003*grain;
                c=lerp(c*(1.-shadow),paper*(1.-shadow*.765),_Paper);
                return finish(c);
            }
            ENDHLSL
        }
        Pass
        {
            Name "Material study"
            ZWrite On ZTest LEqual
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex formVS
            #pragma fragment formPS
            Lit formVS(App i)
            {
                Lit o;
                float3 q=mul((float3x3)_Pose,TreadDeform(i.p.xyz,i.uv)-pivot());
                q.xy*=_Window.y/float2(_Window.x,1);
                o.pos=clipPoint(q);
                #if UNITY_UV_STARTS_AT_TOP
                o.pos.y=-o.pos.y;
                #endif
                o.station=i.station;o.uv=i.uv;o.p=TreadDeform(i.p.xyz,i.uv);o.n=i.n;o.color=i.dye.rgb;
                return o;
            }
            #include "Surface.hlsl"
            ENDHLSL
        }
        Pass
        {
            Name "Depth for ambient contact"
            ZWrite On ZTest LEqual
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex contactVS
            #pragma fragment contactPS
            float4 contactVS(App i,out float d:TEXCOORD0):SV_POSITION
            {
                float3 q=mul((float3x3)_Pose,TreadDeform(i.p.xyz,i.uv)-pivot());
                d=q.z+.5;
                q.xy*=1.64;
                return clipPoint(q);
            }
            float contactPS(float d:TEXCOORD0):SV_Target{return d;}
            ENDHLSL
        }
    }
}
