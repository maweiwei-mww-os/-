#ifndef TRADE_WIND_INCLUDED
#define TRADE_WIND_INCLUDED
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
#include "../TidalCommon.hlsl"
sampler2D _Shade, _Mirror;
float4 _Wind, _Boat; // clock, speed / 12, steering, evening / hull XZ, forward XZ
float4 _Power; // trim, available gust, active gust, crosswind
float4 _Pickup; // time since last star, moonlight, five-star hull livery
float4 _Squall; // storm, rainfall, low visibility, lightning envelope
float4 _Breeze; // XZ wind direction, strength, lightning bearing (from +X)
float _OnShore; // land = 1, clipper = -1, other actors = 0
float4 _Hall, _Valve;
float4 _Runner, _Pounce;
float3 _Eye, _Sun, _Right, _Up, _Forward;
float4x4 _Film, _LightFilm;
#include "WeatherSky.hlsl"
float offshoreY(float2 p,float t,float storm);

struct InputV { float3 p:POSITION;float3 n:NORMAL;float4 c:COLOR;float2 wind:TEXCOORD0; };
struct Stroke { float4 pos:SV_POSITION;float3 p:TEXCOORD0;float3 n:TEXCOORD1;float3 c:TEXCOORD2;float kind:TEXCOORD3; };
struct Canvas { float4 pos:SV_POSITION;float2 uv:TEXCOORD0; };
float2 filmUV(float4 p)
{
    float2 xy=p.xy/p.w;
    #if UNITY_UV_STARTS_AT_TOP
        xy.y=-xy.y;
    #endif
    return xy*.5+.5;
}
float oceanY(float2 p,float t)
{
    return .23*sin(dot(p,float2(.51,.65))-t*2.12)+.17*sin(dot(p,float2(-.88,.42))+t*1.56)+.095*sin(dot(p,float2(.24,-1.43))+t*2.2);
}
float3 inkWorld(InputV a)
{
    float t=_Wind.x;
    float f=a.wind.x;
    float3 p=a.p;
    // Movement travels from the shoulders to flexible tips on the storm ray.
    if(_Hall.x<.5 && f==-2.)
    {
        float span=abs(p.z);
        p.y+=.043*span*span*sin(t*4.1-span*.34+p.x*.12);
        p.z+=max(0.,-p.x-3.)*.12*sin(p.x*.84+t*4.);
    }
    if(f< -2.5)
    {
        p.x+=1.45*sin(t*.65+p.y);
        p.z+=1.2*cos(t*.86+p.x*.28);
        p.y+=.74*cos(t*.73+p.z*.13);
    }
    if(f>=20)
    {
        float u=p.x;
        float v=p.z;
        float k=f-20.;
        float phase=42.*u-11.7*t;
        float surf=.1+.82*pow(saturate(1.-abs(2.*u-1.)),.67)+.09*sin(phase)+.047*cos(phase*2.+1.2);
        float w=sin(u*3.14159);
        float x=5.24-u*7.38-.69*v*surf;
        float y=surf*(.49+.12*sin(phase*.39))*(.56+.44*k)*v-.065*(1.-v);
        float breadth=1.95-.058*pow(max(0.,x),2.);
        p=float3(x,y,p.y*(breadth+(.57-.36*k)*w+.23*v*w+.045*cos(phase)));
    }
    else if(f>9)
    {
        float l=frac(t*(1.28+.74*p.z)+p.y*23.);
        float side=sign(p.x);
        float s=abs(p.x)-1;
        float k=step(11.5,f);
        l=saturate(l+k*.075);
        float h=l*(1-l);
        float r=.072*(1.-l)*(.42+p.z);
        p=float3(4.5-4.*s*s-l*(2.4+4.5*p.z)+r*(f<10.5?-1:1),
           .02+h*(1.85+5.46*p.z*p.z),side*(.88+1.16*s+l*(1.1+1.85*s)+r));
    }
    else if(f>=7)
    {
        float age=saturate(_Pickup.x/1.42);
        p.xz*=.17+1.77*age;
        p.y=p.y*3.6*age-17.5*age*age;
    }
    else if(f>=5)
    {
        p.y+=(f-5)*sin(5.68*t+unity_ObjectToWorld._m23*1.31)*.415;
    }
    else if(f>=2)
    {
        p.z+=(f-2)*sin(8.5*t+p.x*3.6)*.31;
        p.y+=(f-2)*cos(6.2*t+p.x*2.67)*.095;
    }
    else if(f>0)
    {
        float loaded=.20+.8*_Power.x;
        float ripple=.135*sin(3.6*t+1.08*p.y+.72*p.x)+.044*cos(5.5*t+p.y*.36+3.1*p.x);
        ripple+=_Squall.x*(.098*sin(t*9.7+p.y*1.51)+.051*sin(p.x*4.8+t*15.));
        p.z+=f*(_OnShore>.5?ripple:
            ripple*(1.4-.61*loaded)+.46*_Power.w*loaded+.43*(1-loaded)-.29*_Power.z);
    }
    if(_OnShore>.5 && p.x>190 && p.y>25.5)
    {
        float height=max(0.,p.y-25.5);
        p.x+=.15*height*sin(.91*t-.29*height);
        p.y+=.095*height*cos(1.23*t-.46*height+.1*p.z);
    }
    float3 ws=mul(unity_ObjectToWorld,float4(p,1)).xyz;
    if(f>9) ws.y=p.y*min(1.54,_Wind.y*1.4)+offshoreY(ws.xz,t,_Squall.x)-.22*(1-saturate(2.*_Wind.y));
    return ws;
}
Stroke inkVert(InputV a)
{
    Stroke o;
    o.kind=a.wind.x;
    o.p=inkWorld(a);
    o.pos=mul(_Film,float4(o.p,1));
    o.n=a.wind.x>9?float3(0,1,0):mul((float3x3)unity_ObjectToWorld,a.n);
    o.c=a.wind.x>=7?-a.c.rgb:a.c.rgb;
    return o;
}
Stroke mirrorVert(InputV a)
{
    Stroke o=inkVert(a);
    o.pos=mul(_Film,float4(o.p*float3(1,-1,1),1));
    return o;
}
Stroke sunVert(InputV a)
{
    Stroke o=inkVert(a);
    o.pos=mul(_LightFilm,float4(o.p,1));
    return o;
}
float sunFrag(Stroke i):SV_Target {return i.pos.z;}
float shadow(float3 p)
{
    float4 v=mul(_LightFilm,float4(p,1));
    float2 uv=filmUV(v);
    float fade=saturate((.5-max(abs(uv.x-.5),abs(uv.y-.5)))*20);
    #if UNITY_REVERSED_Z
    float d=tex2Dlod(_Shade,float4(uv,0,0)).r-v.z;
    #else
    float d=v.z-tex2Dlod(_Shade,float4(uv,0,0)).r;
    #endif
    return smoothstep(.00038,.00075,d)*fade;
}
#include "TideSurface.hlsl"
float4 pigment(Stroke i):SV_Target
{
    float depth=distance(_Eye,i.p);
    if(_Hall.x>.5) return tidePigment(i,depth);
    if(i.c.x<0) return float4(-i.c*lerp(1.,float3(.67,.79,.94),_Squall.x),-depth);
    // Cut a sight line to the ship when the player orbits behind a cliff.
    float3 focus=float3(_Boat.x,_Runner.y>.5?_Runner.x+1.65:5.,_Boat.y);
    float3 lineOfSight=focus-_Eye;
    float u=dot(i.p-_Eye,lineOfSight)/max(1.,dot(lineOfSight,lineOfSight));
    float farFromBoat=distance(i.p.xz,_Boat.xy);
    if(_Runner.y>.5 && _OnShore>.5 && u<.88 && i.p.y>_Runner.x+.05)
    {
        float clearance=length(i.p-_Eye-lineOfSight*u);
        clip(clearance-1.8+.4*rnd(floor(i.pos.xy)));
    }
    else if(_Runner.y<.5 && _OnShore>.5 && u<.98 && (farFromBoat>3.9 || i.p.y>14.))
    {
        float clearance=length(i.p-_Eye-lineOfSight*u);
        clip(clearance-lerp(4.,9.,saturate(u))+1.5*rnd(floor(i.pos.xy)));
    }
    float3 n=normalize(i.n+1.e-6);
    n=dot(n,_Eye-i.p)>0?n:-n;
    float key=dot(n,_Sun);
    float lit=smoothstep(-.05,.015,key)*(1-shadow(i.p+n*.052));
    float3 base=i.c;
    float d=_Wind.w;
    float night=_Pickup.y;
    // Unlock the gilded sails while keeping the lightning-bolt roundel legible.
    if(_OnShore<-.5 && _Pickup.z>.5 && base.r>base.g*1.75 && i.p.y>3.)
        base=float3(1.,.49,.048)+.18*step(.6,frac(i.p.y*.61-.42*_Wind.x));
    float3 cool=base*float3(.61,.67,.8)+float3(.022,.018,.066);
    float3 hot=base*lerp(float3(1.075,1.013,.978),float3(1.22,.85,.63),d)+float3(.025,.011,.003);
    float3 c=lerp(cool,hot,lit);
    c=lerp(c,c*float3(.94,.91,1.03)+float3(.052,.014,.022),d*(1-lit));
    float3 moon=base*lerp(float3(.27,.34,.55),float3(.52,.7,.87),lit)+float3(.014,.044,.107);
    if(_OnShore<-.5) moon+=base*float3(.32,.21,.095);
    if(_OnShore>.5)
    {
        // Lit windows, ribbons of moving lava and white strakes falling down the cataracts.
        bool window=i.p.z>35 && i.p.x<25 && i.p.x>-66 && i.p.y>2.6 &&
            abs(base.r-.145)<.013 && abs(base.g-.212)<.014;
        if(window) moon=lerp(moon,float3(1.,.746,.29),.96*step(.31,rnd(floor(i.p.xy*float2(.53,.34)))));
        if(i.p.x>187 && i.p.y<27 && base.r>.805 && base.b<.23)
        {
            float fire=.5+.5*sin(i.p.y*1.16+_Wind.x*2.9+1.6*noise2(i.p.xz));
            moon=c=lerp(float3(1.,.26,.057),float3(1.,.874,.218),fire);
        }
        if(i.p.z < -118 && abs(i.p.x-12)<6. && base.g>.8 && base.b>.77)
        {
            float white=noise2(float2(i.p.x*3.3,i.p.y*.72+_Wind.x*6.));
            c=lerp(c,float3(.91,1.,1.),smoothstep(.57,.62,white));
            moon=c*float3(.37,.93,1.);
        }
    }
    c=lerp(c,moon,night);
    float rim=1-saturate(dot(n,normalize(_Eye-i.p)));
    c+=float3(.21,.14,.06)*smoothstep(.83,.89,rim)*lit;
    c*=lerp(.78,1.,smoothstep(-.04,.41,i.p.y));
    c=weatheredPigment(c,i.p,n,rim,depth);
    if(i.kind==-1.5 && _Hall.x<.5) c=lerp(c,base,.92);
    if(_Runner.y>.5 && _OnShore>.5)
    {
        if(i.kind==-1.75)
        {
            float2 p=float2(dot(i.p.xz,float2(2.51,1.5)),i.p.y*.76+_Wind.x*7.);
            float stripe=noise2(p)*.75+.25*noise2(p*2.3);
            c=lerp(base*float3(.82,1.,.97),float3(.89,1.,1.),smoothstep(.51,.69,stripe));
        }
        // Moving canopy light, small tufts and horizontal seams in the cliff stone.
        if(base.g>base.r*1.12 && base.g>base.b*1.28 && n.y>.66)
        {
            float dapples=noise2(i.p.xz*.56+_Wind.x*.14)+.42*noise2(i.p.xz*1.45-_Wind.x*.23);
            c*=.84+.18*smoothstep(.32,.65,dapples);
            c+=float3(.079,.056,.013)*smoothstep(.84,.97,dapples);
        }
        if(base.r>base.g*1.45 && base.b>base.g*.82 && abs(n.y)<.82 && base.r<.82)
        {
            float a=noise2(float2(dot(i.p.xz,float2(.35,.43)),i.p.y*1.33));
            float seam=frac(.51*i.p.y+.28*a+.09*i.p.x);
            c*=.86+.17*smoothstep(.16,.85,a);
            c+=float3(.092,.064,.045)*(1.-smoothstep(.02,.081,seam))*smoothstep(.38,.66,a);
        }
        float contact=1.-smoothstep(.23,.96,farFromBoat);
        if(i.p.y<=_Runner.x+.14)c*=1.-contact*.46;
        if(_Pounce.z>=0. && abs(i.p.y-_Pounce.w)<.46)
        {
            float d=length(i.p.xz-_Pounce.xy);
            float ring=min(abs(d-3.3),abs(d-3.3*(1.-_Pounce.z)));
            c=lerp(c,float3(1.,.16,.05),saturate(.36*(1.-smoothstep(3.15,3.38,d))+1.-smoothstep(.03,.17,ring)));
        }
    }
    // Sediment veins break up the long rock faces of the headland.
    if(_OnShore>.5 && i.p.z>25 && i.p.y<16 && i.p.x>23 && i.c.r>i.c.g*1.23)
    {
        float2 st=float2(.39*i.p.x+.16*i.p.z,i.p.y*1.8);
        float stratum=st.y+.6*noise2(st*.22)+.087*st.x;
        float slash=1.-smoothstep(.012,.104,abs(frac(stratum*.66)-.5));
        c*=1.-.28*slash*smoothstep(.49,.56,noise2(st*.73));
    }
    float3 lamp=i.p-float3(48,32.8,48);
    float sweep=saturate(.5+.5*cos(_Wind.x*3.2+.46));
    c+=float3(.73,.52,.12)*exp2(-dot(lamp,lamp)*.144)*(sweep*sweep+.86*night);
    return float4(saturate(c),depth);
}
float4 glass(Stroke i):SV_Target
{
    clip(i.p.y+.13);
    return float4(i.c,1);
}
Canvas skyVert(float2 uv:TEXCOORD0)
{
    Canvas o;
    o.pos=float4(2.*uv-1.,0.,1.);
    #if UNITY_UV_STARTS_AT_TOP
        o.pos.y=-o.pos.y;
    #endif
    o.uv=uv;
    return o;
}
// Billows are drawn in the same sky directions for every lens and camera move.
float cloud(float2 v,float seed)
{
    float2 q=v+float2(21.,12.)*seed;
    float bulk=noise2(q*float2(1.03,1.89));
    float detail=fbm(q*float2(3.3,2.8));
    return bulk*.66+detail*.57;
}
float4 firmament(Canvas i):SV_Target
{
    float2 p=2*i.uv-1;
    float3 ray=normalize(_Forward+p.x*_Right+p.y*_Up);
    [branch] if(ray.y<-.001) return float4(marineMist(ray),460.);
    float d=_Wind.w;
    float az=atan2(ray.x,ray.z), y=ray.y;
    float3 sunRay=normalize(float3(.985,.31-.158*d,.67));
    float radius=length(ray-sunRay);
    float inlet=1.-smoothstep(.072,.66,abs(az-.99));
    float3 low=lerp(float3(1.,.867,.602),float3(1.,.646,.243),d);
    float3 high=lerp(float3(.069,.50,.742),float3(.26,.173,.467),d);
    float3 sky=lerp(low,high,smoothstep(-.045,.51,y));
    sky=lerp(sky,float3(.035,.24,.531),smoothstep(.42,1.,y)*.57);
    sky+=exp2(-radius*5.7)*float3(.56,.34,.11);
    float2 v=tradeCirrus(ray);
    float cover=cloud(v,2.)-.25*smoothstep(.4,.85,y);
    float lower=cloud(v+float2(-.045,.121),2.);
    float3 puff=lerp(float3(1.,.972,.824),float3(1.,.738,.434),d);
    float3 underside=lerp(float3(.65,.827,.88),float3(.78,.363,.434),d);
    float3 cumulus=lerp(puff,underside,smoothstep(.681,.697,lower)*.87);
    cumulus=lerp(cumulus,puff,smoothstep(.76,.775,cover)*.66);
    float op=smoothstep(.611,.629,cover)*smoothstep(.026,.18,y);
    sky=lerp(sky,cumulus,op);
    float2 feather=v+float2(_Wind.x*.013,0.);
    float streak=noise2(feather*float2(2.,25.))+.28*noise2(feather*float2(5,96.));
    sky=lerp(sky,puff,smoothstep(1.06,1.105,streak)*.71*smoothstep(.14,.29,y));
    sky=lerp(sky,float3(1.,.981,.758),1.-smoothstep(.098,.100,radius));
    float belt=exp2(-abs(y-.09)*13.);
    sky+=belt*float3(.07,.036,.002);
    float night=_Pickup.y;
    [branch] if(night>.001)
    {
        float3 blue=lerp(float3(.14,.371,.564),float3(.035,.044,.196),smoothstep(-.03,.44,y));
        // Stereographic projection keeps stars fixed on the celestial sphere.
        float2 cell=ray.xz*117./max(.1,1.+y);
        float2 index=floor(cell);
        float brightness=rnd(index);
        float2 pointOffset=frac(cell)-.2-.6*float2(rnd(index+7),rnd(index-53));
        float twinkle=.77+.23*sin(_Wind.x*1.9+brightness*521.);
        float star=(1-smoothstep(.028,.094,length(pointOffset)))*step(.938,brightness);
        float bands=sin(az*3.+_Wind.x*.14)*.053+.24;
        float curtain=smoothstep(bands-.03,bands+.045,y)*(1-smoothstep(bands+.04,bands+.41,y));
        float veil=noise2(ray.xz*26.+float2(_Wind.x*.081,0));
        blue+=float3(.031,.47,.349)*curtain*(.16+veil*.7);
        blue+=twinkle*star*smoothstep(.06,.15,y);
        blue=lerp(blue,lerp(float3(.22,.396,.574),float3(.096,.142,.317),step(.69,lower)),op*.84);
        float r=distance(ray,normalize(float3(.985,.233,.67)));
        blue+=float3(.27,.58,.7)*exp2(-r*11);
        blue=lerp(blue,float3(.91,1.,.94),1.-smoothstep(.069,.071,r));
        sky=lerp(sky,blue,night);
    }
    sky=weatherDome(sky,ray);
    float3 mist=marineMist(ray);
    [unroll]for(int k=0;k<3;k++)
    {
        float u=sin(az+k*1.47)*7.3+k*13.7+dot(_Eye.xz,float2(.7,-.4))*(.009+k*.004);
        float f=floor(u);
        float peak=lerp(rnd(float2(f,k)),rnd(float2(f+1,k)),frac(u));
        float edge=(.086+.13*peak+.041*noise2(float2(u*6.8,k))-.061*k)*.9-.00036*_Eye.y;
        edge=edge*(1.-.894*inlet)-.005*inlet;
        float3 mountain=lerp(float3(.42,.668,.774),float3(.116,.36,.55),k*.493);
        mountain=lerp(mountain,float3(.692,.374,.43)-float3(.158,.107,.067)*k,d);
        mountain+=float3(.075,.062,.047)*step(.59,noise2(float2(u*3-y*24.,k)));
        mountain=lerp(mountain,float3(.11,.248,.412)-float3(.033,.059,.079)*k,night);
        mountain=lerp(mountain,mist,saturate(_Squall.z*1.14+(.76-k*.146)*_Squall.x));
        sky=lerp(sky,mountain,1.-smoothstep(edge-.001,edge+.001,y));
    }
    sky+=float3(.45,.17,.053)*exp2(-radius*9.)*d*(1.-saturate(_Squall.x+_Squall.z));
    sky=lerp(sky,mist,1.-smoothstep(-.001,.033,y));
    return float4(saturate(sky),460.);
}
#include "Distress.hlsl"
#endif
