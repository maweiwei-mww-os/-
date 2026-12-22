Shader "ShaderLabCourse/FuelTank/SPH"
{
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        Cull Off ZWrite Off ZTest Always
        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

        float3 _Eye, _AxisX, _AxisY, _AxisZ;
        float4 _Lens;    // projection scales and off-axis centre, in NDC
        float4 _SizePx;  // target dimensions, reference height, particle view flag
        Texture3D<float> _Field;
        SamplerState sampler_Field;
        Texture2D<float4> _Scene, _Upper, _Lower, _Image;
        SamplerState sampler_linear_clamp;
        StructuredBuffer<float4> _Points;
        float _Mode;
        struct Varying { float4 pos:SV_POSITION; float2 uv:TEXCOORD0; };

        float4 raster(float2 ndc)
        {
            #if UNITY_UV_STARTS_AT_TOP
                ndc.y = -ndc.y;
            #endif
            return float4(ndc, .5, 1);
        }
        Varying full(uint id:SV_VertexID)
        {
            Varying o;
            o.uv = float2((id<<1)&2,id&2);
            o.pos = raster(o.uv*2-1);
            return o;
        }
        float3 project(float3 p)
        {
            float3 q = p - _Eye;
            float depth = dot(_AxisZ,q);
            float2 plane = float2(dot(q,_AxisX),dot(q,_AxisY)) / max(depth,.001);
            return float3(plane*_Lens.xy+_Lens.zw, depth);
        }
        float3 ray(float2 uv)
        {
            float2 d = (uv*2-1-_Lens.zw)/_Lens.xy;
            return normalize(_AxisX*d.x + _AxisY*d.y + _AxisZ);
        }
        float rho(float3 p)
        {
            return _Field.SampleLevel(sampler_Field, (p+float3(2.16,.12,1.2))/float3(4.32,1.44,2.4),0);
        }
        float3 gradient(float3 p)
        {
            float3 d = float3(.035,0,0);
            return float3(rho(p-d.xyy)-rho(p+d.xyy),rho(p-d.yxy)-rho(p+d.yxy),
                          rho(p-d.yyx)-rho(p+d.yyx));
        }

        // The alpha component is the distance to the nearest opaque object.
        float4 studio(Varying i):SV_Target
        {
            float3 d = ray(i.uv);
            float t = (_Eye.y+.034)/max(.0001,-d.y);
            float3 p = _Eye + t*d;
            float2 coord = p.xz*float2(1.22,1.1)+float2(.52,.25);
            float tile = frac((floor(coord.x)+floor(coord.y))*.5)*2;
            float3 floorCol = lerp(float3(.838,.828,.831),float3(.995,.983,.98),tile);
            float2 edge = abs(p.xz)-float2(2,1);
            float contact = 1-smoothstep(-.12,.17,max(edge.x,edge.y));
            float cast = 1-smoothstep(.0,.42,max(abs(p.x-.38)-1.9,abs(p.z+.26)-.96));
            floorCol = lerp(floorCol,float3(.805,.792,.793),contact*.84);
            floorCol *= 1-.09*cast;
            float2 pool = (p.xz-float2(.36,-1.48))/float2(3.96,3.67);
            float light = 1-smoothstep(.895,1.035,length(pool));
            float3 wall = float3(.286,.279,.279) + .05*i.uv.y + .021*sin(p.x*.7);
            float3 c = lerp(wall,floorCol,light);
            return float4(c,min(t,90));
        }

        struct Sphere
        {
            float4 pos:SV_POSITION;
            float2 uv:TEXCOORD0;
            nointerpolation float4 ball:TEXCOORD1;
            nointerpolation float gold:TEXCOORD2;
        };
        float _Gold;
        Sphere vertSphere(uint vid:SV_VertexID,uint iid:SV_InstanceID)
        {
            Sphere o;
            o.ball = _Points[iid];
            o.gold = _Gold;
            if (_Gold>.5) o.ball.w = .033;
            float3 centre = project(o.ball.xyz);
            float2 corner = float2(vid==1 || vid==2 || vid==4,vid==2 || vid==4 || vid==5)*2-1;
            float2 ndc = centre.xy+corner*_Lens.xy*(1.29*o.ball.w/centre.z);
            o.uv = ndc*.5+.5;
            o.pos = raster(ndc);
            return o;
        }
        struct Hit {float4 c:SV_Target; float z:SV_Depth;};
        Hit fragSphere(Sphere i)
        {
            float3 d = ray(i.uv);
            float3 v = i.ball.xyz-_Eye;
            float t = dot(d,v);
            float3 q = t*d-v;
            float r2 = i.ball.w*i.ball.w-dot(q,q);
            clip(r2);
            float dz = sqrt(max(0,r2));
            float3 n = (q-d*dz)/i.ball.w;
            t -= dz;
            float3 p = _Eye+d*t;
            float3 L = normalize(float3(-.71,.81,.12));
            float diffuse = saturate(dot(n,L)*.84+.16);
            float rim = saturate(dot(n,-d));
            float gleam = pow(saturate(dot(n,normalize(L-d))),22);
            float3 c;
            if (i.gold>.5)
            {
                float occ = saturate(.72*rho(p+L*.081)+.49*rho(p+L*.207)+.33*rho(p+L*.43));
                float fill = saturate(.35+.5*p.y-.19*p.x);
                float k = (1-occ)*(.51+.12*fill+.35*diffuse+.15*gleam);
                k += (.12+.14*fill)*(.27+.8*diffuse+.19*rim);
                k *= .40+.60*rim;
                c = float3(.047,.023,.007)+float3(.815,.564,.169)*k;
            }
            else
            {
                float k = .14+.69*diffuse+.26*gleam;
                k *= (.46+.54*rim)*(.63+.33*p.y);
                c = float3(.008,.069,.117)+float3(.21,.47,.62)*k;
            }
            Hit o;
            o.c = float4(c,t);
            o.z = .25/(t*dot(d,_AxisZ));
            #if !UNITY_REVERSED_Z
                o.z = 1-o.z;
            #endif
            return o;
        }

        // Trace one continuous density isosurface. Finite optical depth keeps
        // the submerged baffles visible, even where the tank is full.
        float4 liquid(Varying i):SV_Target
        {
            float3 d = ray(i.uv);
            float4 bg = _Scene.SampleLevel(sampler_linear_clamp,i.uv,0);
            float3 inv = sign(d)/max(abs(d),.00001);
            float3 a = (float3(-2.05,-.05,-1.05)-_Eye)*inv;
            float3 b = (float3(2.05,1.23,1.05)-_Eye)*inv;
            float3 nearT = min(a,b), farT = max(a,b);
            float start = max(nearT.x,max(nearT.y,nearT.z));
            float end = min(min(bg.a,farT.x),min(farT.y,farT.z));
            float first = -1, lengthIn = 0, prev = 0;
            const float threshold = .355;
            const float stepSize = .038;
            [loop] for(float t=start;t<end;t+=stepSize)
            {
                float f = rho(_Eye+t*d);
                if(first<0 && f>threshold)
                    first = t-stepSize*saturate((f-threshold)/max(.001,f-prev));
                lengthIn += saturate((f-.08)*1.36)*min(stepSize,end-t);
                prev=f;
            }
            if(first<0) return float4(bg.rgb,1);
            float3 p = _Eye+d*first;
            float3 normal = normalize(gradient(p)+float3(0,.00001,0));
            float3 r = reflect(d,normal);
            float fr = pow(1-saturate(-dot(normal,d)),4);
            float2 bend = float2(dot(normal,_AxisX),dot(normal,_AxisY));
            float2 uv = saturate(i.uv+.024*bend*float2(1,2.7)*saturate(lengthIn*2));
            float4 through = _Scene.SampleLevel(sampler_linear_clamp,uv,0);
            float3 backdrop = lerp(bg.rgb,through.rgb,step(first,through.a)*.74);
            float3 transmission = exp(-float3(1.47,.99,.76)*lengthIn);
            float3 inside = lerp(float3(.044,.123,.187),backdrop,transmission);
            float3 sky = lerp(float3(.13,.21,.29),float3(.52,.625,.712),smoothstep(-.25,.68,r.y));
            float spec = pow(saturate(dot(r,normalize(float3(-.63,.73,.26)))),46);
            float strip = smoothstep(.97,1,dot(r,normalize(float3(.3,.85,-.39))));
            float3 c = lerp(inside,sky,.125+.47*fr);
            c += .74*spec+.21*strip+.024*saturate(normal.y);
            return float4(lerp(bg.rgb,c,saturate(lengthIn*17)),1);
        }

        struct LineIn {float3 p:POSITION;float3 q:TEXCOORD0;float2 side:TEXCOORD1;float4 paint:COLOR;};
        struct LineOut {float4 pos:SV_POSITION;float4 ink:TEXCOORD0;};
        LineOut vertLine(LineIn i)
        {
            float3 a = project(i.p), b = project(i.q);
            float2 delta = (b.xy-a.xy)*_SizePx.xy;
            float2 perp = float2(-delta.y,delta.x)*rsqrt(max(dot(delta,delta),1e-7));
            float width = i.paint.g*_SizePx.x/800*(i.paint.r>.90?1.55:1.05);
            float dist = i.side.y*(width+.65);
            LineOut o;
            o.pos = raster(lerp(a.xy,b.xy,i.side.x)+perp*(2*dist)/_SizePx.xy);
            bool behind = i.p.z>.99 && i.q.z>.99 && min(i.p.y,i.q.y)<1;
            o.ink = float4(i.paint.r,i.paint.a*(behind?.28:1),dist,width);
            return o;
        }
        float4 fragLine(LineOut i):SV_Target
        {
            float coverage = saturate(i.ink.w+.5-abs(i.ink.z))-saturate(.5-i.ink.w-abs(i.ink.z));
            return float4(i.ink.xxx,i.ink.y*coverage);
        }
        float4 composite(Varying i):SV_Target
        {
            if(_Mode==1) return float4(_Upper.SampleLevel(sampler_linear_clamp,i.uv,0).rgb,1);
            if(_Mode==2) return float4(_Lower.SampleLevel(sampler_linear_clamp,i.uv,0).rgb,1);
            float y = i.uv.y*293;
            if(y<157) return float4(_Lower.SampleLevel(sampler_linear_clamp,float2(i.uv.x,y/157),0).rgb,1);
            if(y>=159) return float4(_Upper.SampleLevel(sampler_linear_clamp,float2(i.uv.x,(y-159)/134),0).rgb,1);
            return 1;
        }
        Varying displayVert(float3 p:POSITION,float2 uv:TEXCOORD0)
        {
            Varying o;
            o.pos=TransformObjectToHClip(p);
            o.uv=uv;
            return o;
        }
        float4 displayFrag(Varying i):SV_Target
        {
            float3 c = _Image.SampleLevel(sampler_linear_clamp,i.uv,0).rgb;
            #ifndef UNITY_COLORSPACE_GAMMA
                c=SRGBToLinear(c);
            #endif
            return float4(c,1);
        }
        ENDHLSL

        Pass
        {
            Name "Display"
            Tags {"LightMode"="SRPDefaultUnlit"}
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex displayVert
            #pragma fragment displayFrag
            ENDHLSL
        }
        Pass
        {
            Name "Studio"
            Tags {"LightMode"="TankStudio"}
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex full
            #pragma fragment studio
            ENDHLSL
        }
        Pass
        {
            Name "Grains"
            Tags {"LightMode"="TankGrains"}
            ZWrite On ZTest LEqual
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex vertSphere
            #pragma fragment fragSphere
            ENDHLSL
        }
        Pass
        {
            Name "Liquid"
            Tags {"LightMode"="TankLiquid"}
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex full
            #pragma fragment liquid
            ENDHLSL
        }
        Pass
        {
            Name "Shell"
            Tags {"LightMode"="TankShell"}
            Blend SrcAlpha OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex vertLine
            #pragma fragment fragLine
            ENDHLSL
        }
        Pass
        {
            Name "Composite"
            Tags {"LightMode"="TankComposite"}
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex full
            #pragma fragment composite
            ENDHLSL
        }
    }
}
