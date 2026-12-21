#ifndef TRADE_HIGH_RIVER
#define TRADE_HIGH_RIVER
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

float4x4 _Film, _Pose, _HighSun, _NearSun;
float3 _RiverEye, _Ahead, _High, _Across, _Sun, _Hull;
float4 _Sailing, _Texel;
float _Kind, _InMirror, _Overcast;
sampler2D _MountainDepth, _ShipDepth, _Lattice, _Bank, _Reflection, _Pines, _Atmosphere;
sampler3D _Vapour;

float noise2(float2 p)
{
    float2 f=frac(p);
    return tex2Dlod(_Lattice,float4((floor(p)+f*f*(3-2*f)+.5)/256.,0,0)).r;
}
float4 samples(float2 p){return tex2Dlod(_Lattice,float4(p/256.,0,0));}
float fbm(float2 p)
{
    float2 q=float2(.79*p.x+.61*p.y,-.61*p.x+.79*p.y);
    return noise2(p)*.47+noise2(q*2.12)*.269+noise2(p*4.56)*.154+noise2(q*9.71)*.107;
}
float noise3(float3 p)
{
    float3 f=frac(p);
    f=f*f*(3-2*f);
    float2 q=floor(p.xz)+f.xz+floor(p.y)*float2(37,17)+.5;
    return lerp(samples(q).r,samples(q+float2(37,17)).r,f.y);
}
float2 sunUV(float3 p)
{
    #if UNITY_UV_STARTS_AT_TOP
    p.y=-p.y;
    #endif
    return p.xy*.5+.5;
}
float shadeAt(sampler2D map,float3 sc,float2 uv,float bias)
{
    float delta=tex2Dlod(map,float4(uv,0,0)).r-sc.z;
    #if !UNITY_REVERSED_Z
        delta=-delta;
    #endif
    return 1.-smoothstep(.3*bias,bias,delta);
}
float daylight(sampler2D map,float3 sc,float pixel,float bias)
{
    float2 uv=sunUV(sc);
    float2 a=pixel*float2(.6,.32);
    float2 b=pixel*float2(.32,-.6);
    float vis=shadeAt(map,sc,uv+a,bias)+shadeAt(map,sc,uv-a,bias)+
              shadeAt(map,sc,uv+b,bias)+shadeAt(map,sc,uv-b,bias);
    return lerp(1.,vis*.25,saturate(22*(.5-max(abs(uv.x-.5),abs(uv.y-.5)))));
}
float sunlit(float3 p,float3 normal)
{
    float3 uvw=mul(_HighSun,float4(p+.6*normal,1)).xyz;
    float large=daylight(_MountainDepth,uvw,1./4096.,.00023);
    float radius=length(p-_Hull);
    if(radius<23.)
    {
        float ship=daylight(_ShipDepth,mul(_NearSun,float4(p+.018*normal,1)).xyz,1./768.,.0012);
        large*=lerp(ship,1.,smoothstep(17.,23.,radius));
    }
    return large;
}
struct Film {float4 pos:SV_POSITION;float2 uv:TEXCOORD0;};
Film screenVertex(float2 uv:TEXCOORD0)
{
    Film o;
    o.pos=float4(uv*2-1,0,1);
    #if UNITY_UV_STARTS_AT_TOP
    o.pos.y=-o.pos.y;
    #endif
    o.uv=uv;
    return o;
}
float3 lineOfSight(float2 uv)
{
    float2 p=uv*2-1;
    return normalize(_Ahead+_Across*p.x+_High*p.y);
}

// World-anchored cloud density with two octaves of erosion. Integrate through
// the deck once at half resolution. Negative rays see its mirrored hemisphere.
float density(float3 p,float t,float mip)
{
    float3 q=p*float3(.00024,.00033,.00024)+float3(t*.0019,.17,.1);
    float4 billow=tex3Dlod(_Vapour,float4(q,mip));
    float4 curl=tex3Dlod(_Vapour,float4(q*3.45,mip+.25));
    float layer=saturate(1.-abs((p.y-1230)/413.));
    return saturate((billow.r+.18*billow.g+.21*curl.r+.105*curl.b-.828)*3.9+layer*.77)*saturate(layer*4.);
}
float4 atmosphere(Film i):SV_Target
{
    float3 rd=lineOfSight(i.uv);
    rd.y=abs(rd.y);
    float align=saturate(dot(_Sun,rd));
    float horizon=exp(-rd.y*3.45);
    float3 sky=lerp(float3(.24,.394,.54),float3(.91,.892,.78),horizon);
    sky+=float3(.76,.54,.26)*pow(align,7)*.63;
    float2 w=rd.xz/(rd.y+.07);
    sky+=.30*smoothstep(.47,.78,fbm(w*float2(2.5,8)+_Sailing.x*.007));
    float3 cloud=0;
    float through=1;
    [branch] if(rd.y>.05 && _Overcast>.5)
    {
        float ds=786./(22*rd.y);
        float jitter=samples(i.pos.xy+.5).r;
        float3 p=_RiverEye+rd*((833-_RiverEye.y)/rd.y+ds*jitter);
        [loop] for(int n=0;n<22;n++)
        {
            float d=density(p,_Sailing.x,0);
            if(d>.005)
            {
                float cover=density(p+_Sun*167,_Sailing.x,1)+.58*density(p+_Sun*400,_Sailing.x,1.5);
                float light=exp(-1.95*cover);
                float3 tint=lerp(float3(.29,.33,.39),float3(.65,.684,.72),saturate((p.y-803)*.0014));
                tint+=float3(1.02,.84,.54)*(.42+pow(align,12)*.53)*light;
                float a=1.-exp(-ds*.0048*d);
                cloud+=tint*a*through;
                through*=1.-a;
                if(through<.018)break;
            }
            p+=rd*ds;
        }
        sky=lerp(sky,cloud+through*sky,smoothstep(.05,.145,rd.y));
    }
    sky+=float3(1,.828,.52)*(.38*pow(align,78)+(.225+through)*(1.3*pow(align,960)+2.8*smoothstep(.99990,.99996,align)));
    return float4(sky,9000);
}
float4 skyCopy(Film i):SV_Target{return tex2D(_Atmosphere,i.uv);}

struct Form
{
    float3 p:POSITION;
    float3 n:NORMAL;
    float4 c:COLOR;
    float2 uv:TEXCOORD0;
};
struct Vary
{
    float4 pos:SV_POSITION;
    float3 p:TEXCOORD0;
    float3 n:TEXCOORD1;
    float4 c:TEXCOORD2;
    float2 uv:TEXCOORD3;
};
Vary shape(Form a)
{
    Vary o;
    float t=_Sailing.x;
    if(_Kind==4)
    {
        if(a.c.a>.75 && a.c.a<.85)
            a.p.z+=sin(3.14159*a.uv.x)*sin(3.14159*a.uv.y)*(.073*sin(2.1*t+5*a.uv.x)+.023*sin(5.7*t+8*a.uv.y));
        if(a.c.a<.28)
            a.p.x+=a.uv.x*(.17*sin(5*t-8*a.uv.x)+.08*sin(8*t-9*a.uv.x));
    }
    if(_Kind==5)
    {
        a.p.y+=sin(t*4.+a.uv.x*18.5)*a.uv.y+4.*sin(t*.24+a.uv.x*.25);
        a.p.x+=94*sin(t*.071-.88);a.p.z+=57*cos(t*.071-.88);
    }
    o.p=mul(_Pose,float4(a.p,1)).xyz;
    o.n=mul((float3x3)_Pose,a.n);
    o.uv=a.uv;o.c=a.c;o.pos=0;
    return o;
}
Vary worldVertex(Form a)
{
    Vary o=shape(a);
    float3 p=o.p;
    if(_InMirror>.5)p.y*=-1;
    o.pos=mul(_Film,float4(p,1));
    return o;
}
Vary shadowVertex(Form a)
{
    Vary o=shape(a);
    if(_Kind==4)o.pos=mul(_NearSun,float4(o.p,1));
    else o.pos=mul(_HighSun,float4(o.p,1));
    return o;
}
float castDepth(Vary i):SV_Target
{
    if(_Kind==3)clip(tex2D(_Pines,i.uv).a-.36);
    return i.pos.z;
}

float3 mist(float3 col,float3 p,float3 eye,float d)
{
    float3 dir=normalize(p-eye);
    float into=pow(saturate(dot(dir,_Sun)),4.);
    float3 haze=lerp(float3(.505,.625,.71),float3(1.,.865,.63),into*.86);
    float low=exp(-max(0,p.y)*.008);
    float band=noise2(p.xz*.005+float2(.021*_Sailing.x,0));
    float amount=d*(.000359+.00053*low)+low*smoothstep(44,620,d)*band*.64;
    return lerp(col,haze,1-exp(-amount));
}
float3 terrain(float3 p,inout float3 n,float d,float type)
{
    float3 slope=normalize(cross(ddy(p),ddx(p))+1e-7);
    if(slope.y<0)slope=-slope;
    if(type<.5)n=normalize(n+.47*slope);
    float3 warp=p+17*noise3(p*.039)+3*noise3(p*.17);
    float fault=noise3(warp*float3(.045,.021,.039));
    float strata=noise3(float3(p.x*.16,p.y*.67+.124*p.x+.195*p.z,p.z*.16)+2*fault);
    float fissure=noise3(p*float3(.65,.18,.66)+1.3*strata);
    float fine=lerp(noise3(p*3.85),.5,smoothstep(84,460,d));
    float scree=fbm((p.xz+p.y*float2(.4,.81))*8.7);
    float ribs=noise3(float3(warp.x*.024,(warp.y+.39*p.z+.275*p.x)*.077,warp.z*.019));
    float value=.32*fault+.23*strata+.15*fissure+.12*fine+.18*ribs;
    float3 base=lerp(float3(.119,.115,.099),float3(.645,.634,.589),value);
    base*=1+.43*(fine-.5)+.44*(ribs-.5)+.88*(scree-.5)*(1-smoothstep(80,195,d));
    float pasture=smoothstep(.52,.86,n.y+(value-.52)*.57)*smoothstep(.8,6.,p.y);
    pasture*=1-smoothstep(149.,420.,p.y+74.*fault);
    float3 moss=lerp(float3(.105,.166,.091),float3(.535,.494,.219),smoothstep(.33,.85,value));
    if(type<.5)base=lerp(base,moss,pasture);
    float wet=smoothstep(.01,1.42,p.y+strata*.28);
    float frost=smoothstep(272.,496.,p.y+132.*fault-92.*strata);
    float snow=frost*smoothstep(.30,.69,n.y+.65*(value-.54)+.178*n.x+.13*(fissure-.5)+.14);
    base=lerp(base,float3(.84,.894,.95)*(.91+.15*value),snow);
    n=normalize(n+(.14+.18*(1.-snow))*float3(strata-.5,fissure-.5,fine-.5));
    return base*(.56+.44*wet);
}
float4 surface(Vary i):SV_Target
{
    float3 p=i.p;
    clip(p.y+.11);
    float3 eye=_RiverEye;
    if(_InMirror>.5)eye.y*=-1;
    float dist=distance(eye,p);
    float3 v=(eye-p)/max(.01,dist);
    float3 n=normalize(i.n+1e-7);
    if(_Kind>=2 && dot(n,v)<0)n=-n;
    float3 albedo=i.c.rgb;
    float transmission=0;
    float spec=0;
    if(_Kind==3)
    {
        float2 fir=tex2D(_Pines,i.uv).ra;
        clip(fir.y-.33);
        albedo*=(.19+1.14*fir.x)*(.56+.61*i.uv.y);
        n=normalize(float3((frac(i.uv.x*4)-.5)*1.4,.29+.26*i.uv.y,-.36));
        transmission=.41;
    }
    else if(_Kind<=1 || (_Kind==2 && i.c.a<.2))
    {
        albedo=terrain(p,n,dist,_Kind);
    }
    else if(_Kind==2)
    {
        float2 wall=float2(p.x-.68*p.z,p.y)*float2(.8,1.65);
        wall.x+=floor(wall.y)*.5;
        float2 cell=abs(frac(wall)-.5);
        float edge=1.-smoothstep(.42,.5,max(cell.x,cell.y));
        float g=noise2(floor(wall));
        float stain=noise3(p*float3(.53,.09,.53));
        albedo*=.65+.29*g+.27*stain+.093*edge;
        if(i.c.a>.3 && i.c.a<.5)return float4(mist(albedo*1.34,p,eye,dist),dist);
    }
    else if(_Kind==4)
    {
        float2 uv=i.uv;
        if(i.c.a>.92)
        {
            float grain=fbm(uv*float2(3,81)+noise2(uv*6)*1.54);
            albedo*=.69+.58*grain+.135*noise3(p*18);
            spec=.07;
        }
        else if(i.c.a>.74 || i.c.a<.28)
        {
            float wrinkle=fbm(uv*float2(30,5));
            albedo*=.87+.19*wrinkle+.075*noise2(uv*500);
            n=normalize(n+.31*float3(wrinkle-.5,0,0));
            transmission=.58;
        }
        else if(i.c.a>.5)spec=.59;
    }
    else return float4(mist(float3(.112,.1,.083),p,eye,dist),dist);

    float vis=sunlit(p,n);
    float sun=dot(n,_Sun);
    float lambert=saturate(sun+transmission*abs(sun)*1.96+.058);
    float3 ambient=float3(.432,.531,.647)*(.84+.29*n.y);
    float3 key=float3(1.08,.913,.665)*sqrt(lambert)*vis;
    float3 result=albedo*(ambient+key);
    if(_Kind<2)result*=.78+.29*saturate(n.y+.95*abs(n.x));
    result+=spec*pow(saturate(dot(n,normalize(v+_Sun))),29.)*vis*float3(1,.86,.6);
    if(_Kind==3)result+=float3(.143,.14,.055)*vis*pow(saturate(dot(-v,_Sun)),3.)*i.uv.y;
    return float4(mist(result,p,eye,dist),dist);
}
#include "RiverWater.hlsl"
#endif
