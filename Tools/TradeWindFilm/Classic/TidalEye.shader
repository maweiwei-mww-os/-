Shader "ShaderLabCourse/Showcase/Tidal Eye"
{
    Properties
    {
        _Keyline ("Ink width", Range(0,2.5)) = 1.22
        _ScreenPrint ("Halftone", Range(0,1)) = .58
        _Patina ("Paper tooth", Range(0,1)) = .42
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Background" }
        Pass
        {
            Name "Keyline and print"
            ZTest Always ZWrite Off Cull Off
            HLSLPROGRAM
            #pragma target 4.0
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "TidalCommon.hlsl"
            sampler2D _Page;
            float4 _Wind, _Pixel;
            float4 _Squall, _Breeze;
            float3 _Eye, _Right, _Up, _Forward;
            float4 _Hall;
            float _Iris, _Bars;
            #include "TradeWind/Instruments.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float _Keyline, _ScreenPrint, _Patina;
            CBUFFER_END
            struct Varyings {float4 clip:SV_POSITION;float2 uv:TEXCOORD0;};
            Varyings vert(float2 uv:TEXCOORD0)
            {
                Varyings o;
                o.clip=float4((2*uv-1.)*float2(1.,_ProjectionParams.x),UNITY_NEAR_CLIP_VALUE,1.);
                o.uv=uv;
                return o;
            }
            float dark(float3 c){return dot(c,float3(.26,.61,.13));}
            float dots(float2 q,float r)
            {
                float d=length(frac(q)-.5);
                float aa=clamp(.64*fwidth(d),.057,.27);
                return 1.-smoothstep(r-aa,r+aa,d);
            }
            // In wind-sheared coordinates a raindrop travels straight down.
            // Intersect two perpendicular families of world planes so showers
            // stay in place when orbiting, and stop at the page depth.
            float rainStroke(float2 pos,float width,float index)
            {
                float col=pos.x*2.6;
                float speed=13.+5.*rnd(float2(floor(col),index));
                float2 st=float2(col,(pos.y+_Wind.x*speed)*.35+speed);
                float2 cell=floor(st);
                float2 salt=cell+index*float2(11.,29.);
                float3 spawn=tex2Dlod(_GrainTex,float4((salt+.5)/256.,0.,0.)).rgb;
                float drop=spawn.r;
                float2 dst=abs(frac(st)-.5-float2(.71,.66)*(spawn.gb-.5));
                float len=(.028+.049*drop)*(.72+.43*_Squall.x);
                float streak=(1.-smoothstep(.22,1.,dst.x/width))*(1.-smoothstep(.27,1.,dst.y/len));
                return streak*(.39+.61*drop)*smoothstep(.55-.51*_Squall.y,.66-.51*_Squall.y,drop);
            }
            float rainPlane(float3 origin,float3 ray,float z,float maxZ,float pixelSize,float index)
            {
                float vis=smoothstep(1.1,4.,z)*(1.-smoothstep(17.,32.,z))*
                          smoothstep(0.,.85,maxZ-z)*smoothstep(.075,.37,abs(ray.z));
                float result=0.;
                [branch] if(vis>.001)
                {
                    float width=clamp(2.6*z*pixelSize/max(.32,abs(ray.z)),.012,.19);
                    result=vis*rainStroke(origin.xy+ray.xy*z,width,index);
                }
                return result;
            }
            float rainPair(float3 origin,float3 ray,float maxZ,float pixelSize,float spacing)
            {
                float dir=ray.z<0.?-1.:1.;
                float plane=floor(origin.z/spacing)+step(0.,ray.z);
                float inv=dir/max(.001,abs(ray.z));
                float z=(plane*spacing-origin.z)*inv;
                return rainPlane(origin,ray,z,maxZ,pixelSize,plane)
                      +rainPlane(origin,ray,z+spacing*abs(inv),maxZ,pixelSize,plane+dir);
            }
            float3 rainPass(float3 c,float2 uv,float depth)
            {
                float2 v=uv*2.-1.;
                float3 ray=_Forward+v.x*_Right+v.y*_Up;
                float maxZ=depth*rsqrt(dot(ray,ray));
                float pixelSize=2.*length(_Up)*_Pixel.y;
                float2 drift=_Breeze.xy*(.18+.31*_Squall.x+.11*_Breeze.z);
                float3 origin=_Eye;
                // Above mast height anchor the moving shear near the lens,
                // so small wind changes do not sweep a whole rain field past it.
                origin.xz+=drift*min(16.,origin.y);
                ray.xz+=drift*ray.y;
                float rain=rainPair(origin,ray,maxZ,pixelSize,15.8)
                          +rainPair(origin.zyx,ray.zyx,maxZ,pixelSize,16.3);
                float3 sheen=float3(.78,.91,1.)+_Squall.w*.16;
                return lerp(c,sheen,saturate(rain*(.42+.17*_Squall.w)*sqrt(_Squall.y)));
            }
            float4 frag(Varyings i):SV_Target
            {
                float2 uv=i.uv;
                float4 m=tex2D(_Page,uv);
                float3 c=m.rgb;
                float miniature=step(.5,_Hall.x);
                float2 xy=uv*_Pixel.zw;
                float h=_Keyline*clamp(_Pixel.w/856.,.72,1.6);
                float tooth=noise2(xy*.108);
                float2 pixel=_Pixel.xy*h*(.76+.41*tooth);
                float2 dx=float2(pixel.x,0.),dy=float2(0.,pixel.y);
                float4 l=tex2D(_Page,uv-dx),r=tex2D(_Page,uv+dx),u=tex2D(_Page,uv+dy),b=tex2D(_Page,uv-dy);
                float4 strength=max(abs(l+r-2*m),abs(u+b-2*m));
                float water=step(m.a,0.);
                float depth=strength.a/max(.2,abs(m.a));
                if(max(max(l.a,r.a),max(u.a,b.a))<=0 && water>.5)depth=0;
                if(m.a>400 && min(min(l.a,r.a),min(u.a,b.a))<0)depth=0;
                float proximity=1.-smoothstep(55,155,abs(m.a));
                float edge=smoothstep(.012,.06,depth)*(.54+.46*proximity);
                float contour=smoothstep(.225,.695,dark(strength.rgb))*proximity;
                edge=max(edge,(.69-.54*water)*contour);
                float3 key=float3(.039,.066,.146);
                float tone=dark(c);
                float2 screen=xy/max(4.1,5.25*_Pixel.w/856.);
                float radius=lerp(.367,.024,smoothstep(.195,.94,tone));
                float plate=dots(turn(screen,.38),radius);
                float amber=dots(turn(screen+1.95,1.31),.163);
                c=lerp(c,key,plate*_ScreenPrint*(.46-.23*miniature));
                c+=amber*float3(.083,.047,.003)*_ScreenPrint;
                c=lerp(c,lerp(key,c,.084),saturate(edge)*(1.-.26*miniature));
                c+=_Patina*((rnd(floor(xy))-.5)*.089+(tooth-.5)*.041)*(1.-.46*miniature);
                float2 corner=uv-.5;
                c*=1.02-.236*dot(corner,corner);
                [branch] if(_Squall.y>.002 && miniature<.5)
                    c=rainPass(c,uv,abs(m.a));
                c=instruments(c,uv);
                c*=smoothstep(.062*_Bars-.002,.062*_Bars+.001,min(uv.y,1.-uv.y));
                if(_Iris>.001)
                {
                    // A brass-edged iris closes over the actual scene change.
                    float2 delta=corner*float2(_Pixel.z/_Pixel.w,1.);
                    float rot=atan2(delta.y,delta.x+.00001)+_Iris*.5;
                    float extent=length(float2(_Pixel.z/_Pixel.w,1.));
                    float aperture=length(delta)*(.95+.045*cos(8*rot))-(1.-_Iris)*.55*extent+.062;
                    float3 blind=lerp(float3(.025,.065,.147),float3(.057,.196,.261),.5+.5*cos(rot*8));
                    c=lerp(c,blind,smoothstep(-.003,0.,aperture));
                    c=lerp(c,float3(1.,.755,.262),1.-smoothstep(.003,.006,abs(aperture-.012)));
                }
                #if !defined(UNITY_COLORSPACE_GAMMA)
                    c=SRGBToLinear(saturate(c));
                #endif
                return float4(saturate(c),1);
            }
            ENDHLSL
        }
    }
    Fallback Off
}
