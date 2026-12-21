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
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Color.hlsl"
            #include "TidalCommon.hlsl"
            sampler2D _Page;
            sampler2D _CloudView;
            float _AboveDeck;
            float4 _Wind, _Pixel;
            float4 _Rush;
            float4 _Squall, _Breeze;
            float4 _Dive;
            float3 _Eye, _Right, _Up, _Forward;
            sampler2D _Veil;
            float4 _Vista;
            float4 _Song;
            float _Postcard, _SprayFilm;
            float4 _Hall;
            float _Iris, _Bars;
            float _DawnFade;
            float _HighRiver;
            #define TRADE_MERIDIAN_HARBOR
            #include "TradeWind/Instruments.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float _Keyline, _ScreenPrint, _Patina;
            CBUFFER_END
            struct Varyings {float4 clip:SV_POSITION;float2 uv:TEXCOORD0;};
            Varyings vert(float2 uv:TEXCOORD0)
            {
                Varyings o;
                o.clip=float4((2*uv-1.)*float2(1.,_Postcard>.5?-1.:_ProjectionParams.x),UNITY_NEAR_CLIP_VALUE,1.);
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
            // Both chapters go to the same pair of screen plates in display space.
            float3 printScreen(float3 c,float3 key,float2 xy,float tone,float density)
            {
                float2 screen=xy/max(4.1,5.25*_Pixel.w/856.);
                float radius=lerp(.367,.024,smoothstep(.195,.94,tone));
                float plate=dots(turn(screen,.38),radius);
                float amber=dots(turn(screen+1.95,1.31),.163);
                c=lerp(c,key,plate*_ScreenPrint*density);
                return c+amber*float3(.083,.047,.003)*_ScreenPrint;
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
            // A little airborne salt reaches the lens. Refract nearby ink through
            // the round bottom of each drop. The front follows gravity while the
            // wind skews incoming spray. Map lettering is drawn after refraction.
            float3 wetGlass(float2 st,float amount)
            {
                st.x*=_Pixel.z/_Pixel.w;
                float t=_Wind.x;
                float2 q=st*14.;
                q.y+=t*.16;
                float2 id=floor(q);
                float4 seed=tex2Dlod(_GrainTex,float4((id+.5)/256.,0,0));
                float life=frac(seed.r+t*(.25+.41*seed.g));
                float alive=step(seed.b,.42*amount)*smoothstep(.0,.09,life)*(1.-smoothstep(.45,.94,life));
                float2 p=frac(q)-.5-(seed.rg-.5)*.49;
                p.x+=.048*life*_Breeze.x;
                p.y+=.27*life*life-.06;
                p.y*=1.-.45*life;
                float width=.076+.076*seed.a;
                float bead=alive*(1.-smoothstep(width*.7,width,length(p)));
                float shine=smoothstep(.16,.9,dot(p/width,float2(-.62,.71)));
                return float3(bead*p*.039,shine*bead);
            }
            #include "TradeWind/GroveFinish.hlsl"
            // Reconstruct high-contrast edges along their local tangent.
            float3 riverResolve(float2 uv)
            {
                float2 h=_Pixel.xy*.67;
                float3 m=tex2D(_Page,uv).rgb;
                float a=dark(tex2D(_Page,uv-h).rgb);
                float b=dark(tex2D(_Page,uv+float2(h.x,-h.y)).rgb);
                float c=dark(tex2D(_Page,uv+float2(-h.x,h.y)).rgb);
                float d=dark(tex2D(_Page,uv+h).rgb);
                float low=min(dark(m),min(min(a,b),min(c,d)));
                float high=max(dark(m),max(max(a,b),max(c,d)));
                float2 dir=float2(c+d-a-b,a+c-b-d);
                dir=clamp(dir/(min(abs(dir.x),abs(dir.y))+.055),-4.,4.)*_Pixel.xy;
                float3 nearLine=.5*(tex2D(_Page,uv-dir*.167).rgb+tex2D(_Page,uv+dir*.167).rgb);
                float3 longLine=.5*nearLine+.25*(tex2D(_Page,uv-dir*.5).rgb+tex2D(_Page,uv+dir*.5).rgb);
                float y=dark(longLine);
                return lerp(m,(y<low || y>high)?nearLine:longLine,smoothstep(.055,.19,high-low)*.88);
            }
            float4 frag(Varyings i):SV_Target
            {
                float2 uv=i.uv;
                [branch] if(_HighRiver>.5)
                {
                    float3 river=riverResolve(uv);
                    #if !defined(UNITY_COLORSPACE_GAMMA)
                        river=SRGBToLinear(river);
                    #endif
                    return float4(river,1);
                }
                [branch] if(_Rush.x>.5)return grovePrint(uv);
                float wet=saturate(max(_SprayFilm,.8*_Squall.y*_Squall.x))*(1.-_Dive.y);
                float3 bead=0;
                if(wet>.07)
                {
                    bead=wetGlass(uv,wet);
                    uv+=bead.xy;
                }
                float4 m=tex2D(_Page,uv);
                float3 c=m.rgb;
                float2 xy=uv*_Pixel.zw;
                float h=.82*_Keyline*clamp(_Pixel.w/856.,.72,1.6);
                float tooth=noise2(xy*.108);
                float2 pixel=_Pixel.xy*h*(.76+.41*tooth);
                float2 dx=float2(pixel.x,0.),dy=float2(0.,pixel.y);
                float4 l=tex2D(_Page,uv-dx),r=tex2D(_Page,uv+dx),u=tex2D(_Page,uv+dy),b=tex2D(_Page,uv-dy);
                float4 strength=max(abs(l+r-2*m),abs(u+b-2*m));
                float water=step(m.a,0.);
                float depth=strength.a/max(.2,abs(m.a));
                if(max(max(l.a,r.a),max(u.a,b.a))<=0 && water>.5)depth=0;
                if(m.a>400 && min(min(l.a,r.a),min(u.a,b.a))<0)depth=0;
                float proximity=1.-smoothstep(40,180,abs(m.a));
                float edge=smoothstep(.015,.078,depth)*(.09+.91*proximity);
                float contour=smoothstep(.225,.695,dark(strength.rgb))*proximity;
                edge=max(edge,(.69-.54*water)*contour);
                edge*=lerp(1.,.52*(1.-smoothstep(3.7,12.,abs(m.a))),_Dive.y);
                if(_AboveDeck>.5)edge*=smoothstep(.04,.83,tex2Dlod(_CloudView,float4(uv,0,0)).a);
                float3 key=lerp(float3(.044,.058,.155),float3(.23,.112,.167),_Wind.w*.48);
                float tone=dark(c);
                if(_Song.x<.5)c=printScreen(c,key,xy,tone,(.22-.085*water)*(1.-.61*_Dive.y));
                c=lerp(c,lerp(key,c,.084),saturate(edge)*(_Song.x>.5?.24:.85));
                c+=_Patina*((rnd(floor(xy))-.5)*.089+(tooth-.5)*.041)*.5;
                float2 corner=uv-.5;
                c*=1.02-.236*dot(corner,corner);
                // Split the warmer sun from cool skylight without tinting specular whites.
                float4 light=tex2D(_Veil,uv);
                float3 tint=lerp(float3(1.,.877,.57),float3(1.,.49,.21),_Wind.w);
                tint=lerp(tint,float3(.26,.61,1.),_Vista.x);
                float3 scatter=light.a*tint*(.31+.19*_Wind.w);
                float3 bloom=light.rgb*(.21+.33*_Vista.x+.18*_Wind.w);
                c+=max(0.,1.-c)*scatter;
                c+=bloom*max(0.,1.-.61*c);
                // Gentle film shoulder and cool bounced skylight.
                c+=float3(.003,.016,.019)*(1.-smoothstep(.0,.5,tone));
                if(_Song.x>.5)c=min(c,1.46);
                c=lerp(c,c*c*(3.-2.*c),.086);
                if(_Song.x>.5)
                {
                    c=max(0.,c)+float3(.004,.003,.015);
                    c=lerp(c,1.-exp2(-2.3*c),smoothstep(.73,1.37,c));
                }
                if(_Squall.y>.002 && _Hall.x<.5 && _Dive.y<1.)c=lerp(rainPass(c,uv,abs(m.a)),c,_Dive.y);
                // Ink the chart after atmospheric colour so bearings stay
                // readable through fog and lightning. The iris covers both.
                c+=bead.z*float3(.32,.38,.39);
                if(_Hall.x<.5 && (_Dive.y<.5 || _Compass.z>.01))c=instruments(c,i.uv);
                if(_Bars>.001)c*=smoothstep(.062*_Bars-.002,.062*_Bars+.001,min(uv.y,1.-uv.y));
                if(_Iris>.001)
                {
                    float2 delta=corner*float2(_Pixel.z/_Pixel.w,1.);
                    float rot=atan2(delta.y,delta.x+.00001)+_Iris*.5;
                    float extent=length(float2(_Pixel.z/_Pixel.w,1.));
                    float aperture=length(delta)*(.95+.045*cos(8*rot))-(1.-_Iris)*.55*extent+.062;
                    float3 blind=lerp(float3(.025,.065,.147),float3(.057,.196,.261),.5+.5*cos(rot*8));
                    c=lerp(c,blind,smoothstep(-.003,0.,aperture));
                    c=lerp(c,float3(1.,.755,.262),1.-smoothstep(.003,.006,abs(aperture-.012)));
                }
                if(_DawnFade>.001)c=lerp(c,float3(1.,.924,.716),_DawnFade);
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
