#ifndef TRADE_HIGH_RIVER
#define TRADE_HIGH_RIVER
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

float4x4 _Film, _Pose, _HighSun, _NearSun;
float3 _RiverEye, _Ahead, _High, _Across, _Sun, _Hull;
float4 _Sailing, _Texel;
float _Kind, _InMirror, _Overcast;
sampler2D _MountainDepth, _ShipDepth, _Lattice, _Bank, _Reflection, _Pines, _Atmosphere;
sampler3D _Vapour;
sampler2D _Schist, _SchistN, _Moor, _MoorN, _Scree, _ScreeN, _Oak, _Weather;
float4 _Row;
#include "RiverRowing.hlsl"
float luminance(float3 c){return dot(c,float3(.244,.654,.102));}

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
// A photographic sky supplies high-frequency detail behind a moving cloud
// deck. Haze changes on the slopes at the same rate as the cover overhead.
float4 atmosphere(Film i):SV_Target
{
    float3 rd=lineOfSight(i.uv);
    rd.y=abs(rd.y);
    float t=_Sailing.x;
    float2 sphere=float2(.316+atan2(rd.x,rd.z)*.159155+.00012*t,.525+.31831*asin(saturate(rd.y*1.19)));
    float3 exposure=tex2Dlod(_Weather,float4(sphere,0,.28)).rgb;
    float3 sky=pow(saturate(3.9*exposure/(.61+3.5*exposure)),.45);
    sky=lerp(luminance(sky).xxx,sky,.71)*float3(1.,1.,1.015);
    float blueBreak=smoothstep(.09,.64,rd.y+.28*rd.x)*_Row.z;
    sky=lerp(sky,float3(.46,.63,.84),blueBreak*(1-smoothstep(.745,.91,sky.r)));
    float3 cloud=0;
    float through=1;
    [branch] if(rd.y>.026 && _Overcast>.5)
    {
        float ds=789./(24*rd.y);
        float3 p=_RiverEye+rd*((833-_RiverEye.y)/rd.y+ds*samples(i.pos.xy+.5).r);
        [loop] for(int n=0;n<24;n++)
        {
            float d=density(p,t,0);
            if(d>.005)
            {
                float cover=density(p+_Sun*156,t,1)+.63*density(p+_Sun*407,t,1.5);
                float light=exp(-1.51*cover);
                float3 tint=lerp(float3(.387,.421,.489),float3(.796,.802,.86),saturate((p.y-813)*.0015));
                tint+=float3(.39,.353,.302)*light;
                float a=1.-exp(-ds*.0056*d);
                cloud+=tint*a*through;
                through*=1.-a;
                if(through<.015)break;
            }
            p+=rd*ds;
        }
        sky=lerp(sky,cloud+through*sky,smoothstep(.026,.079,rd.y)*.63);
    }
    sky=lerp(float3(.825,.837,.846),sky,smoothstep(.0,.19,rd.y)*(.22+.78*_Row.z));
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
    if(_Kind==4)Rowing(a.p,a.n,a.c,a.uv,_Row.x,_Row.y);
    if(_Kind==6 && a.c.a<.35)a.p.x+=.092*a.uv.y*sin(t*1.74+dot(a.p.xz,float2(.18,.32)));
    if(_Kind==3)a.p.x+=.17*a.uv.y*sin(t*1.16+dot(a.p.xz,float2(.16,.058)));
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
    float wet=1-_Row.z;
    float3 haze=lerp(float3(.625,.674,.735),float3(.747,.759,.783),wet);
    float low=exp(-max(0,p.y)*.005);
    float fog=saturate(d*.00087);
    float3 rolled=p+float3(51,86,29)*noise3(p*.009);
    float band=noise3(rolled*float3(.004,.011,.006)+float3(.016*_Sailing.x,0,0));
    float amount=d*(.00032+.00019*low+wet*.00028)+low*fog*band*.139;
    // Ragged cloud banks slide through high cols, leaving the lower valleys clear.
    float veil=smoothstep(.42,.91,band+.34*(noise3(p*.019)-.5))*smoothstep(210,560,p.y)*fog;
    amount+=veil*(.55+wet*.6);
    haze+=veil*.029;
    return lerp(col,haze,1.-exp(-amount));
}

float3 cliffUV(float3 p)
{
    return float3(p.x+.093*p.y,p.y+.267*p.x-.34*p.z,p.z+.084*p.x);
}
float3 cliff(float3 p,float3 weights)
{
    return tex2D(_Schist,p.zy).rgb*weights.x+tex2D(_Schist,p.xz).rgb*weights.y+
           tex2D(_Schist,p.xy).rgb*weights.z;
}
float3 relief(float3 p,float3 w)
{
    float2 x=tex2D(_SchistN,p.zy).rg-.5;
    float2 y=tex2D(_SchistN,p.xz).rg-.5;
    float2 z=tex2D(_SchistN,p.xy).rg-.5;
    return float3(0,x.y,x.x)*w.x+float3(y.x,0,y.y)*w.y+float3(z,0)*w.z;
}
float3 terrain(float3 p,inout float3 n,float d,float type)
{
    float3 slope=normalize(cross(ddy(p),ddx(p))+1e-7);
    if(slope.y<0)slope=-slope;
    if(type<.5)n=normalize(n+.25*slope);
    float3 w=n*n;w*=w;
    w/=max(.001,w.x+w.y+w.z);
    float3 warp=cliffUV(p)+5.14*noise3(p*.029)+1.62*noise3(p*.079);
    float fault=noise3(warp*float3(.012,.025,.018));
    float strata=noise3(warp*float3(.04,.12,.048)+fault*.7);
    float3 tile=warp*.0069;
    float large=luminance(cliff(tile,w));
    float3 uv=cliffUV(p)*.055;
    float detail=luminance(cliff(uv,w));
    float3 crag=relief(uv,w)*1.31+relief(tile,w)*1.84;
    float value=saturate(.56*large+.44*detail);
    float3 stone=lerp(float3(.032,.037,.045),float3(.625,.604,.555),saturate((value-.24)*1.82+.29));
    float fracture=luminance(tex2D(_Scree,float2(warp.x+.67*warp.z,warp.y)*.036).rgb);
    float cleft=smoothstep(.269,.561,fracture);
    stone*=.137+.46*fault+.45*strata+.56*cleft;
    stone*=.81+.37*smoothstep(.13,.5,large+.24*crag.y);
    float2 floorUV=p.xz*.028+p.y*float2(.003,.015);
    float3 grass=tex2D(_Moor,floorUV).rgb;
    float2 gNorm=tex2D(_MoorN,floorUV).xy-.5;
    float3 pebbles=tex2D(_Scree,p.xz*.152+p.y*.092).rgb;
    float2 pebNorm=tex2D(_ScreeN,p.xz*.152+p.y*.092).xy-.5;
    float groundMask=smoothstep(.45,.84,n.y+.50*(strata-.52)+crag.y*.17);
    float moss=groundMask*(1-smoothstep(170.,525.,p.y+164.*fault));
    float edge=1-smoothstep(1.36,4.56,p.y+.6*strata);
    float3 vegetation=lerp(grass*float3(.383,.427,.58),grass*float3(1.02,.85,1.17),fault);
    vegetation+=float3(.021,.042,.026);
    vegetation=lerp(vegetation,luminance(vegetation).xxx,.278)*(.81+.64*(strata-.23));
    float3 base=lerp(stone,vegetation,moss);
    if(type>.5){base=stone*.92;moss=0;edge=0;}
    base=lerp(base,lerp(pebbles,luminance(pebbles).xxx,.57),groundMask*edge);
    float frost=smoothstep(397,633,p.y+123.*large-114.*strata);
    float snow=frost*smoothstep(.56,.85,n.y+.64*(value-.47)+.13*n.x+.19*crag.y);
    base=lerp(base,float3(.82,.867,.942)*(.89+.23*value),snow);
    float2 grain=lerp(gNorm,pebNorm,edge)*1.48;
    n=normalize(n+lerp(crag,float3(grain.x,0,grain.y),moss)*(1.-.65*snow));
    return base*(.58+.42*smoothstep(-.22,.77,p.y+.31*strata));
}

float patchSun(float3 p)
{
    float2 q=(p.xz-_Sun.xz*p.y/_Sun.y)*.00326+float2(.0097,.0011)*_Sailing.x;
    float shade=.69*noise2(q)+.31*noise2(q*3.42);
    float sunbreak=smoothstep(.451,.722,shade);
    float meadow=smoothstep(88,173,p.x)*smoothstep(2.,18.,p.y);
    float gap=abs(p.z-521.+p.x*.328-p.y*.42+42.*noise2(p.xz*.013)+21.*sin(.061*_Sailing.x));
    float beam=(1.-smoothstep(18.,83.,gap))*smoothstep(25.,98.,p.y);
    return _Row.z*(.052+1.04*max(beam,max(meadow*.89,sunbreak*.86)));
}

float4 surface(Vary i):SV_Target
{
    float3 p=i.p;
    clip(p.y+.24);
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
        clip(fir.y-.28);
        albedo*=(.136+1.37*fir.x)*(.49+.83*i.uv.y);
        n=normalize(float3((frac(i.uv.x*4)-.5)*1.76,.23+.48*i.uv.y,-.3));
        transmission=.31;
    }
    else if(_Kind<=1 || (_Kind==2 && i.c.a<.2))
    {
        albedo=terrain(p,n,dist,_Kind)*(_Kind==0?i.c.r:1.);
    }
    else if(_Kind==2)
    {
        float2 wall=i.uv*float2(1./2.7,1./1.32);
        wall.x+=floor(wall.y)*.5;
        float2 cell=abs(frac(wall)-.5);
        float edge=1.-smoothstep(.442,.5,max(cell.x,cell.y));
        float g=noise2(floor(wall));
        float stain=noise3(p*float3(.57,.067,.61));
        float stone=luminance(tex2D(_Schist,i.uv*.083).rgb);
        float2 pits=tex2D(_SchistN,i.uv*.083).xy-.5;
        n=normalize(n+float3(pits.x,pits.y,pits.x)*.58);
        albedo*=.148+.18*g+.33*stain+.126*edge+.84*stone;
        albedo*=lerp(float3(.69,.71,.61),float3(1,1,1),smoothstep(.18,.63,stain));
        if(i.c.a>.3 && i.c.a<.5)albedo*=.32;
    }
    else if(_Kind==4)
    {
        float2 uv=i.uv;
        if(i.c.a>.92)
        {
            float3 oak=tex2D(_Oak,uv.yx*float2(.68,.42)).rgb;
            albedo*=.26+1.78*oak;
            albedo*=.64+.36*smoothstep(.01,.23,p.y);
            spec=.092;
        }
        else if(i.c.a>.74)
        {
            float dirt=noise2(i.uv*12.6);
            albedo*=.67+.36*dirt+.25*noise2(i.uv*104);
        }
        else if(i.c.a>.5)spec=.49;
        else albedo*=.77+.38*noise2(i.uv*81);
    }
    else if(_Kind==6)
    {
        if(i.c.a>.47)albedo*=.42+tex2D(_Oak,i.uv).r*1.44;
        else transmission=.42;
    }
    else return float4(mist(float3(.112,.1,.083),p,eye,dist),dist);

    float vis=sunlit(p,n)*patchSun(p);
    float sun=dot(n,_Sun);
    float lambert=saturate(sun+transmission*abs(sun)*1.8+.035);
    float3 ambient=lerp(float3(.67,.693,.73),float3(.532,.587,.679),_Row.z)*(.855+.251*n.y);
    if(_Kind==4)ambient+=.116;
    float3 key=float3(.989,.819,.61)*sqrt(lambert)*vis;
    if(_Kind==3)key*=float3(.88,.93,.751);
    float3 result=albedo*(ambient+key);
    result+=spec*pow(saturate(dot(n,normalize(v+_Sun))),22.)*vis*float3(1,.86,.6);
    if(_Kind==4)result+=.027*pow(1.-saturate(dot(n,v)),2.);
    return float4(mist(result,p,eye,dist),dist);
}
#include "RiverWater.hlsl"
#endif
