#ifndef TRADE_WIND_INCLUDED
#define TRADE_WIND_INCLUDED
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
#include "../TidalCommon.hlsl"
sampler2D _Shade, _Mirror;
float4 _Wind, _Boat; // clock, speed / 12, steering, evening / hull XZ, forward XZ
float4 _Power; // trim, available gust, active gust, crosswind
float4 _Vista, _Disk; // moonlight, twilight, daylight, spare / direction to sun or moon
float4 _Squall; // storm, rainfall, low visibility, lightning envelope
float4 _Breeze; // XZ wind direction, strength, lightning bearing (from +X)
float4 _EventWave, _Impact; // XZ, signal radius / contact age, intensity
float _OnShore; // land = 1, clipper = -1, other actors = 0
float4 _Hall, _Valve; // chapter and tide; current tile's wetness, focus, seal and hint
float4 _Loom, _Spindle, _Weft, _Landfall, _Needle;
float4 _Pickup; // age, reserved, golden sail, helm view
float4 _Runner, _Pounce; // foot height and attack centre are in common world space
float4 _Song, _Leap; // enabled, phase in seconds, radiance, clock / arc origin XZ
float4 _SongRings[5]; // xz, radius (whale) or birth time (touch), amplitude

float3 _Eye, _Sun, _Right, _Up, _Forward;
float4x4 _Film, _LightFilm;
#include "WeatherSky.hlsl"
#include "Distress.hlsl"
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
float3 inkWorld(InputV a)
{
    float t=_Wind.x;
    float f=a.wind.x;
    float3 p=a.p;
    if(_OnShore>3.5)
    {
        // Local span and distance down the tail delay the muscular wave.
        if(f>91.5)
        {
            float span=saturate((abs(p.x)-2.)/19.);
            float lengthDown=max(0.,p.z-7.);
            float phase=2.31*t-2.85*span-.054*p.z;
            p.y+=(.2+7.6*span*span)*sin(phase)+.20*lengthDown*sin(2.31*t-.24*lengthDown);
            p.x=p.x*(1.-.081*span*span*abs(sin(phase)))+.18*lengthDown*cos(1.76*t-.21*lengthDown);
            p.z+=1.24*span*span*cos(phase);
        }
        return mul(unity_ObjectToWorld,float4(p,1)).xyz;
    }
    // The storm ray shares a vertex tag with the city's waterfall strips.
    if(_Rescue.x>.5 && _OnShore==0. && f==-2.)
    {
        float span=abs(p.z);
        p.y+=.043*span*span*sin(t*4.1-span*.34+p.x*.12);
        p.z+=max(0.,-p.x-3.)*.12*sin(p.x*.84+t*4.);
    }
    if(_OnShore>.5 && _OnShore<2.5)
    {
        // Leave the crest riveted to the stone lip; the driving wind and
        // height of the swell only move the foot of the sheet.
        if(abs(f+1.75)<.01 || abs(f+2.)<.01)
        {
            float foot=1.-smoothstep(1.45,4.1,p.y);
            float pressure=_Breeze.z+.37*_Squall.x;
            float2 stream=p.xz;
            float flutter=sin(3.7*t+dot(stream,float2(.69,.97)));
            p.xz+=foot*(_Breeze.xy*(.11+.69*pressure)+flutter*float2(.084,.059));
            p.y+=foot*(.1*flutter+.74*offshoreY(stream,t,_Squall.x)-.39*step(p.y,.18));
        }
        if(abs(f+.8)<.01)
        {
            float shear=dot(p.xz,float2(.43,.27));
            float phase=1.84*t-shear;
            float lean=(.093+.31*_Breeze.z+.13*_Squall.x)*(.59+.41*sin(phase)+.2*sin(phase*2.73+p.y*.92));
            p.xz+=_Breeze.xy*lean;
            p.y+=lean*.23*cos(phase*3.6+p.z+.28*p.y);
        }
    }
    if(f< -2.5 && f> -5.5)
    {
        p.x+=2.11*sin(t*.65+p.y);
        p.z+=1.31*cos(t*.86+p.x*.28);
        p.y+=1.2*cos(t*.73+p.z*.13);
    }
    if(f<=-6.)
    {
        float u=saturate(-6.-f);
        float dust=step(7.5,-f);
        float phase=dot(p.xz,float2(.37,.58))+p.y*.49;
        float beat=sin(t*1.51-phase);
        float wind=saturate(.82*_Breeze.z+.4*_Squall.x);
        float pulse=1.-smoothstep(0.,8.,abs(_EventWave.z-distance(p.xz,_EventWave.xy)));
        pulse*=_EventWave.w*step(0.,_EventWave.z);
        float bend=u*((.087+.174*wind)*beat+.145*wind+.072*pulse);
        p.xz+=bend*_Breeze.xy;
        p.y+=u*(.066*cos(phase+t*1.63)+.094*pulse);
        p+=dust*float3(.34*cos(t*1.3+phase),.31*sin(t*1.21+phase*1.74),.21*sin(t*.83+phase));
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
        float snap=8.5*t+p.x*3.6+.24*sin(t*7.+p.y);
        float tension=saturate(_Breeze.z+.68*_Squall.x+.24*_Wind.y);
        p.z+=(f-2)*(sin(snap)*(.26+.22*tension)+.099*sin(1.93*snap)*tension);
        p.y+=(f-2)*(cos(6.2*t+p.x*2.67)*(.095+.12*tension)+.12*tension);
    }
    else if(f>0)
    {
        float loaded=.20+.8*_Power.x;
        float ripple=.135*sin(3.6*t+1.08*p.y+.72*p.x)+.044*cos(5.5*t+p.y*.36+3.1*p.x);
        ripple+=_Squall.x*(.098*sin(t*9.7+p.y*1.51)+.051*sin(p.x*4.8+t*15.));
        float tension=saturate(_Breeze.z+.52*_Squall.x);
        float billow=_Power.w*(.46+.34*tension)*loaded;
        p.z+=f*(_OnShore>.5?ripple*(1.+.71*tension):
            ripple*(1.4-.61*loaded)+billow+.43*(1-loaded)-.29*_Power.z);
        p.y+=f*(.039+.09*tension)*cos(4.1*t+2.35*p.x-.72*p.y);
    }
    if(_OnShore>.5 && p.x>190 && p.y>25.5 && distance(p.xz,float2(210,73))<55.)
    {
        float height=max(0.,p.y-25.5);
        p.x+=.15*height*sin(.91*t-.29*height);
        p.y+=.095*height*cos(1.23*t-.46*height+.1*p.z);
    }
    float3 ws=mul(unity_ObjectToWorld,float4(p,1)).xyz;
    if(abs(f+.32)<.002 && _OnShore>.5) ws.y+=.8*offshoreY(ws.xz,t,_Squall.x);
    if(f>9) ws.y=p.y*min(1.54,_Wind.y*1.4)+offshoreY(ws.xz,t,_Squall.x)-.22*(1-saturate(2.*_Wind.y));
    return ws;
}
Stroke inkVert(InputV a)
{
    Stroke o;
    o.kind=_OnShore<-.5 && a.wind.y>=4.?a.wind.y:a.wind.x;
    o.p=inkWorld(a);
    o.pos=mul(_Film,float4(o.p,1));
    o.n=a.wind.x>9 && _OnShore<3.5?float3(0,1,0):mul((float3x3)unity_ObjectToWorld,a.n);
    o.c=a.wind.x>=7 && _OnShore<3.5?-a.c.rgb:a.c.rgb;
    // The gilded sail also appears in the reflection.
    if(_OnShore<-.5 && _Pickup.z>.5 && o.c.r>o.c.g*1.75 && o.p.y>3.)
        o.c=float3(1.,.49,.048)+.18*step(.6,frac(o.p.y*.61-.42*_Wind.x));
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

// Fade just the occluding rockwork in the player's sight line. A free
// observer can still inspect the entire city, even when looking past a wall.
void keepPlayerVisible(Stroke i)
{
    if(_OnShore<.5 || max(_Pickup.w,_Runner.y)<.5)return;
    bool runner=_Runner.y>.5;
    float3 focus=float3(_Boat.x,runner?_Runner.x+1.65:5.,_Boat.y);
    float3 path=focus-_Eye;
    float u=dot(i.p-_Eye,path)/max(1.,dot(path,path));
    if(u<0. || u>(runner?.88:.98))return;
    if(runner && i.p.y<=_Runner.x+.05)return;
    if(!runner && distance(i.p.xz,_Boat.xy)<3.9 && i.p.y<=14.)return;
    float clearance=length(i.p-_Eye-path*u);
    float aperture=runner?1.8:lerp(4.,9.,u);
    clip(clearance-aperture+(runner?.4:1.5)*rnd(floor(i.pos.xy)));
}

float harbourPulse(float3 p)
{
    float lag=_EventWave.z-distance(_EventWave.xy,p.xz);
    return _EventWave.w*smoothstep(-3.,4.,lag)*(1.-smoothstep(4.,39.,lag))*step(0.,_EventWave.z);
}
#include "HarborSurface.hlsl"
#include "CoastalRock.hlsl"
float3 portGlass(float3 c,float3 p,float rim)
{
    // A coloured upper pane reflects the sky, with an independently lit
    // interior below. The sonic pulse sweeps across both banks in world space.
    float house=noise2(p.xz*.12);
    float band=frac(.284*p.y+.005*p.x);
    float reflection=.33*smoothstep(.37,.41,band)+.62*rim*rim;
    float glint=1.-smoothstep(.01,.075,abs(band-.82));
    float signal=harbourPulse(p);
    float lamp=smoothstep(.31,.59,house+.11*band);
    float3 warmth=lerp(float3(.93,.397,.082),float3(1.16,.839,.39),house);
    float flicker=.925+.055*sin(_Wind.x*1.42+p.z+.63*p.x)+.03*sin(_Wind.x*4.17+p.y);
    float light=lamp*saturate(_Vista.x+.49*_Squall.x+.23*_Wind.w);
    c+=float3(.108,.212,.245)*(reflection+.36*glint)*(1.-.56*_Squall.x);
    c=lerp(c,warmth*flicker,saturate(light+.78*signal));
    return c+signal*float3(.44,.233,.054)*(glint+.27);
}
float3 citySurface(float3 c,Stroke i,float3 n,float rim,float depth)
{
    float3 p=i.p;
    float detail=1.-smoothstep(63.,150.,depth);
    if(abs(i.kind+1.25)<.01)c=portGlass(c,p,rim);
    else if(detail>.001)
    {
        float2 wall=float2(dot(p.xz,float2(.88,1.13)),p.y);
        if(abs(i.kind+1.1)<.01)
        {
            float2 roof=float2(dot(p.xz,float2(1.,.49)),p.y*1.9);
            roof*=float2(2.65,2.05);
            roof.x+=floor(roof.y)*.5;
            float2 local=frac(roof);
            float width=max(.025,fwidth(roof.y));
            float overlap=1.-smoothstep(.018,.039+width,abs(local.y-.1-.39*(local.x-.5)*(local.x-.5)));
            float patina=.886+.175*rnd(floor(roof))+.072*sin(local.x*6.283);
            c*=lerp(1.,patina-.16*overlap,detail*(1.-smoothstep(.37,1.09,width)));
        }
        else if(abs(n.y)<.67 && i.kind>-.2 && i.c.g>.31)
        {
            float lime=noise2(wall*.68);
            float glaze=noise2(wall*float2(4.53,.39));
            float plaster=.879+.117*smoothstep(.26,.61,lime)+.047*smoothstep(.33,.71,glaze);
            float wash=smoothstep(.72,.785,lime*.64+.36*glaze);
            c*=lerp(1.,plaster,detail);
            c+=float3(.041,.024,.009)*wash*detail;
        }
    }
    return c;
}
float3 cataract(float3 c,Stroke i,float depth)
{
    float3 p=i.p;
    float t=_Wind.x;
    float3 base=i.c;
    float wind=_Squall.x+.46*_Breeze.z;
    float2 uv=float2(dot(p.xz,float2(4.57,5.39)),p.y*.56+t*6.4);
    uv.x+=.27*sin(p.y*.37+2.43*t)+.132*wind*sin(p.y*2.3+t*5.1);
    float ribbons=noise2(uv);
    float lace=noise2(uv*float2(2.54,1.69)-float2(.37,t*.89));
    float white=smoothstep(.56,.68,.71*ribbons+.29*lace);
    float knee=1.-smoothstep(.32,1.68+1.06*wind,p.y-.64*lace);
    float plume=smoothstep(.24,.68,lace+.22*wind)*knee;
    float3 sheet=lerp(base*float3(.54,.89,.94),float3(.814,.97,1.),white);
    sheet=lerp(sheet,float3(.935,1.,1.),plume);
    sheet*=lerp(1.,float3(.53,.696,.814),_Squall.x);
    sheet*=lerp(1.,float3(.26,.704,.806),_Vista.x);
    sheet+=float3(.02,.247,.35)*_Vista.x*(white+plume);
    return lerp(c,sheet,(1.-seaVeil(depth,p.y))*(1.-.35*smoothstep(65.,210.,depth)));
}
float3 luminousGrove(float3 c,Stroke i,float rim)
{
    float3 p=i.p;
    float power=harbourPulse(p);
    float leaf=saturate(-i.kind-6.);
    float dust=step(7.5,-i.kind);
    float phase=p.x*.57+p.z*.89+p.y*1.34;
    float breath=.57+.24*sin(phase-_Wind.x*1.67)+.19*sin(phase*1.3-_Wind.x*2.8);
    float wake=1.-smoothstep(3.,21.,distance(p.xz,_Boat.xy));
    float dusk=saturate(_Vista.x+.49*_Wind.w+.5*_Squall.x);
    float gain=(.44+leaf*.67+dust*.37)*(.57+.53*breath);
    float3 hue=i.c;
    float3 aura=lerp(hue,float3(.57,1.,.96),.23+.36*power);
    float3 filament=lerp(c,hue*.87,.46)+hue*gain*(.11+.55*dusk+.44*wake);
    filament+=aura*(.32*rim*rim*dusk+.78*power+.32*dust*breath);
    return lerp(c,filament,1.-seaVeil(distance(_Eye,p),p.y));
}
// Subsurface colour on the petals, with a moving gold pulse along their veins.
// Use the same phase for the reflection and the visible surface.
float3 starEnamel(Stroke i,float3 n,float depth,float lit)
{
    float3 viewDir=normalize(_Eye-i.p);
    float edge=1.-saturate(abs(dot(n,viewDir)));
    float rim=edge*edge;
    float tag=i.kind>91.5?i.kind-3.:i.kind;
    float shine=step(89.5,tag);
    float pointLight=step(90.5,tag);
    float silk=noise2(i.p.xz*.34+float2(.32,.68)*i.p.y);
    float phase=.51*i.p.y+.135*i.p.x-.13*i.p.z-2.3*_Wind.x+silk;
    float breath=.5+.5*sin(phase);
    float crest=pow(saturate(breath),6.);
    float sound=harbourPulse(i.p);
    float3 dyed=i.c*lerp(float3(.46,.51,.74),float3(.97,.95,1.11),lit);
    float3 indirect=float3(.039,.079,.141)*(.6+.4*silk);
    float3 c=dyed*(.88+.16*silk)+indirect;
    c+=rim*float3(.094,.328,.46)*(.61+.44*breath);
    c+=shine*i.c*(.29+.32*crest+.66*pointLight+.3*sound);
    c+=shine*rim*lerp(float3(.22,.87,1.),float3(1.,.59,.19),i.c.r);
    c+=float3(.26,.59,.68)*sound*(.28+rim);
    c+=pointLight*crest*float3(.13,.135,.102);
    return lerp(c,marineMist(-viewDir),seaVeil(depth,i.p.y)*(.87-.42*shine));
}
float4 pigment(Stroke i):SV_Target
{
    float depth=distance(_Eye,i.p);
    if(_Hall.x>.5) return tidePigment(i,depth);
    if(i.c.x<0) return float4(-i.c*lerp(1.,float3(.67,.79,.94),_Squall.x),-depth);
    if(_OnShore<3.5 || _Loom.w<=0.)keepPlayerVisible(i);
    float3 n=normalize(i.n+1.e-6);
    n=dot(n,_Eye-i.p)>0?n:-n;
    float key=dot(n,_Sun);
    float lit=smoothstep(-.063,.044,key)*(1-shadow(i.p+n*.052));
    if(_OnShore>3.5)
    {
        if(i.kind>91.5)
        {
            n=normalize(cross(ddx(i.p),ddy(i.p))+1.e-6);
            n=dot(n,_Eye-i.p)>0?n:-n;
            lit=smoothstep(-.27,.18,dot(n,_Sun));
        }
        return float4(starEnamel(i,n,depth,lit),depth);
    }
    float3 base=i.c;
    float d=_Wind.w;
    float night=_Vista.x;
    float3 cool=base*float3(.61,.67,.8)+float3(.022,.018,.066);
    float3 hot=base*lerp(float3(1.075,1.013,.978),float3(1.22,.85,.63),d)+float3(.025,.011,.003);
    float3 c=lerp(cool,hot,lit);
    if(_OnShore>.5 && _OnShore<2.5)
    {
        // Keep the painted stair in the terminator but retain form on the
        // sunny side of a dome. Reserve paper white for surf and glints.
        float slope=.766+.191*saturate(key)+.047*saturate(n.y);
        float bounce=.031*saturate(-n.y);
        c=c*lerp(.968,slope,lit)+bounce*float3(.41,.76,.90);
    }
    c=lerp(c,c*float3(.94,.91,1.03)+float3(.052,.014,.022),d*(1-lit));
    float3 moon=base*lerp(float3(.274,.38,.601),float3(.567,.71,.91),lit)+float3(.022,.057,.121);
    if(_OnShore<-.5) moon+=base*float3(.32,.21,.095);
    if(_OnShore>.5)
    {
        // Lit windows, ribbons of moving lava and white strakes falling down the cataracts.
        bool window=i.p.z>35 && i.p.x<25 && i.p.x>-66 && i.p.y>2.6 &&
            abs(base.r-.145)<.013 && abs(base.g-.212)<.014;
        if(window)
        {
            float panes=step(.23,rnd(floor(i.p.xy*float2(.34,.22))));
            c=lerp(c,float3(1.2,.81,.34),.82*panes*_Squall.x);
            moon=lerp(moon,float3(1.4,.87,.34),panes);
        }
        if(distance(i.p.xz,float2(210,73))<34. && i.p.y<27 && base.r>.805 && base.b<.23)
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
    c+=float3(.17,.113,.048)*smoothstep(.83,.89,rim)*lit;
    if(_OnShore>.5 && _OnShore<1.5 && isHarborMaterial(i.kind))
        c=harborFinish(i,n,key,lit,rim,depth);
    else if(_OnShore>.5 && _OnShore<2.5)c=citySurface(c,i,n,rim,depth);
    if(_OnShore>.5 && _OnShore<1.5 && i.kind<=-.395 && i.kind>=-.595)
        c=coastalFinish(c,i,n,depth);
    // The panel coordinate belongs to the cut fabric, so the hems never
    // slide when the hull pitches or the sail takes up the wind.
    [branch] if(_OnShore<-.5 && i.kind>=4. && i.kind<=5.)
    {
        float panel=(i.kind-4.)*10.;
        float footprint=max(.002,fwidth(panel));
        float hem=1.-smoothstep(.009,.024+footprint,abs(frac(panel+.5)-.5));
        float fold=sin(panel*6.283185+.45)*.5+.5;
        float through=saturate(-key)*(.96-.64*_Squall.x);
        float thread=sin(panel*131.95)*(1.-smoothstep(.007,.023,footprint));
        c*=1.+(.052*fold-.014+.036*thread-.18*hem)*(1.-smoothstep(.14,.47,footprint));
        c+=base*float3(.43,.31,.18)*through*(1.-night);
    }
    c*=lerp(.78,1.,smoothstep(-.04,.41,i.p.y));
    c=weatheredPigment(c,i.p,n,rim,depth);
    if(abs(i.kind+1.5)<.01)
        c=lerp(c,base*(.98+night*.51+harbourPulse(i.p)*.69),1.-seaVeil(depth,i.p.y));
    if(i.kind< -2.5 && i.kind> -5.5) c=lerp(c,base,.82);
    if(_OnShore>2.5)
    {
        float speck=step(.77,base.r)*step(.48,base.g);
        c+=.32*pow(rim,2.)*float3(.24,.82,1.);
        c=lerp(c,base*1.19,speck*.84);
    }
    if(abs(i.kind+1.)<.01 && _OnShore>.5)
    {
        float eddy=noise2(i.p.xz*1.26+float2(.54,-1.07)*_Wind.x);
        float silver=noise2(i.p.xz*2.5+eddy+.91*_Wind.x);
        c=lerp(float3(.01,.55,.65),float3(.23,.92,.83),eddy)+.29*smoothstep(.6,.8,silver);
        c*=1.-.45*night;
    }
    if(_OnShore>.5 && _OnShore<2.5 && (abs(i.kind+1.75)<.01 || abs(i.kind+2.)<.01))
        c=cataract(c,i,depth);
    if(_OnShore>1.5 && _OnShore<2.5)
    {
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
    }
    if(_Runner.y>.5 && _OnShore>.5)
    {
        float contact=1.-smoothstep(.23,.96,distance(i.p.xz,_Boat.xy));
        if(i.p.y<=_Runner.x+.14)c*=1.-contact*.46;
        if(_Pounce.z>=0. && abs(i.p.y-_Pounce.w)<.46)
        {
            float radius=length(i.p.xz-_Pounce.xy);
            float ring=min(abs(radius-3.3),abs(radius-3.3*(1.-_Pounce.z)));
            c=lerp(c,float3(1.,.16,.05),saturate(.36*(1.-smoothstep(3.15,3.38,radius))+1.-smoothstep(.03,.17,ring)));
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
    float sweep=saturate(.5+.5*cos(_Wind.x*.48));
    c+=float3(.79,.57,.13)*exp2(-dot(lamp,lamp)*.14)*(sweep*sweep+.9*night+.42*_Squall.x);
    if(_OnShore>1.5 && _OnShore<2.5 && night>.006)
    {
        float amber=step(.93,base.r)*step(.53,base.g)*(1.-step(.51,base.b));
        float lantern=amber*step(.65,base.g)*(.68+.26*sin(_Wind.x*1.26+i.p.y*.47));
        c+=night*lantern*float3(1.08,.49,.044);
    }
    if(i.kind<=-5.99)c=luminousGrove(c,i,rim);
    return float4(c,depth);
}
float4 glass(Stroke i):SV_Target
{
    clip(i.p.y+.13);
    if(_OnShore>3.5)return float4(starEnamel(i,normalize(i.n+1.e-6),distance(_Eye,i.p),.33),1.);
    float3 reflection=i.c;
    if(_OnShore>.5 && _OnShore<1.5 && abs(i.kind+.17)<.002)
        reflection=harborWindow(i.p,float2(dot(i.p.xz,float2(.967,1.071)),i.p.y),.33);
    if(abs(i.kind+1.25)<.01)reflection=portGlass(reflection,i.p,.27);
    if(abs(i.kind+1.5)<.01)reflection*=1.+.64*harbourPulse(i.p);
    if(_OnShore>.5 && _OnShore<2.5)reflection*=.89;
    if(i.kind<=-5.99)reflection=luminousGrove(reflection,i,.54);
    if(_OnShore>1.5 && i.c.r>.92 && i.c.g>.6 && i.c.b<.55)
        reflection+=_Vista.x*float3(1.,.37,.03);
    return float4(saturate(reflection),1);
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
Canvas horizonVert(float2 uv:TEXCOORD0)
{
    Canvas o=skyVert(uv);
    o.pos.z=UNITY_RAW_FAR_CLIP_VALUE;
    return o;
}
// The sky's features are parameterised on a sphere. There is no texture
// wrap at north; only the near cloud banks have camera parallax.
float billow(float2 v)
{
    float2 q=v+float2(42.,24.);
    float large=noise2(q*float2(1.03,1.89));
    float knead=noise2(q*3.77+_Wind.x*.003);
    float scallop=noise2((q+.036*knead)*8.58);
    float edge=noise2(q*19.21+float2(.018,-.026)*_Wind.x);
    return .62*large+.211*knead+.119*scallop+.05*edge;
}
float starPlate(float2 p,float threshold,float radius)
{
    float2 cell=floor(p);
    float id=rnd(cell);
    float2 local=frac(p)-.19-.62*float2(rnd(cell+17),rnd(cell-49));
    float diam=radius*(.74+.62*rnd(cell+43));
    float distance2=dot(local,local);
    float sparkle=.73+.27*sin(id*389.+_Wind.x*1.97);
    return step(threshold,id)*sparkle*exp2(-distance2/(diam*diam));
}
#include "NightLight.hlsl"
float3 nightDome(float3 ray,float radius,float2 tangent)
{
    float y=ray.y;
    float3 night=lerp(float3(.178,.273,.41),float3(.053,.094,.205),smoothstep(-.017,.431,y));
    night=lerp(night,float3(.018,.032,.093),smoothstep(.34,.93,y));
    float2 starUV=ray.xz/(1.+max(y,0.));
    float dust=noise2(starUV*8.3)+.34*noise2(starUV*19.)+.12*noise2(starUV*42.);
    float arch=dot(ray,float3(.36,.89,-.275))-.43;
    float nursery=exp2(-abs(arch+.083*(dust-.54))*10.43);
    night+=float3(.066,.075,.117)*smoothstep(.39,1.16,dust)*nursery;
    float stars=starPlate(starUV*71.,.911,.044);
    stars+=.62*starPlate(starUV*138.,.87,.088)*(.32+nursery);
    night+=stars*smoothstep(.087,.258,y)*float3(.82,.925,1.);
    // The ordinary harbour has a moonlit sky. The polar curtains are reserved
    // for the whale passage, where the same light also appears in the sea.
    float limb=radius/.04;
    night+=float3(.117,.167,.258)*exp2(-.43*limb)+float3(.343,.326,.266)*exp2(-1.21*limb);
    [branch] if(limb<1.07)
    {
        float2 uv=tangent/.04;
        float relief=noise2(uv*3.75+1.9)+.28*noise2(uv*11.4+3.47);
        float maria=smoothstep(.51,.98,relief);
        float3 moon=lerp(float3(1.14,1.071,.897),float3(.837,.858,.886),maria);
        moon*=1.-.138*pow(saturate(limb),4.);
        night=lerp(night,moon,1.-smoothstep(.957,1.038,limb));
    }
    return night;
}

float3 headlands(float3 sky,float3 ray,float3 mist)
{
    // Three overlapping ridgelines frame the gaps between 3D islands.
    // These are geographical silhouettes, independent of the sun direction.
    float y=ray.y;
    float2 coast=normalize(ray.xz+float2(.00001,0.));
    float opening=smoothstep(.853,.996,dot(coast,float2(.29,.957)));
    float sunSide=saturate(dot(_Disk.xz,coast));
    [unroll] for(int k=0;k<3;k++)
    {
        float2 h=coast+_Eye.xz*(.00073+.00027*k);
        float2 uv=h*(6.21+k*1.41)+k*38.86;
        float low=noise2(uv);
        float ledges=noise2(uv*3.25+8.);
        float crags=noise2(uv*14.);
        float peak=.62*low+.31*ledges+.07*crags;
        float edge=(.026+.196*peak-.046*k)*(1.-.67*opening)-_Eye.y*(.00064+.00023*k);
        float shoulder=edge-y;
        float fold=noise2(uv*4.8+float2(y*24.,-y*21.));
        float albedo=.84+.16*smoothstep(.423,.46,fold+.15*ledges);
        float3 pigment=lerp(float3(.283,.496,.635),float3(.088,.291,.361),.5*k);
        pigment=lerp(pigment,float3(.548,.283,.354)-float3(.123,.073,.066)*k,_Wind.w);
        float3 dusk=lerp(float3(.223,.139,.068),float3(.298,.133,.064),_Wind.w);
        pigment+=dusk*(.18+.82*sunSide)*smoothstep(.536,.565,fold+.116*crags)*(1.-smoothstep(.005,.073,shoulder));
        pigment=lerp(pigment,float3(.093,.217,.337)-float3(.033,.051,.064)*k,_Vista.x);
        pigment*=albedo;
        float haze=.46-.146*k+.3*smoothstep(.012,.103,shoulder);
        pigment=lerp(pigment,mist,saturate(haze+_Squall.z+.63*_Squall.x));
        sky=lerp(sky,pigment,smoothstep(-.001,.001,shoulder));
    }
    return sky;
}

float4 firmament(Canvas i):SV_Target
{
    float2 p=2*i.uv-1;
    float3 ray=normalize(_Forward+p.x*_Right+p.y*_Up);
    float3 mist=marineMist(ray);
    [branch] if(ray.y<-.001)return float4(distantWater(ray),460.);
    float d=_Wind.w,y=ray.y;
    float night=_Vista.x;
    float3 sunRay=_Disk.xyz;
    float radius=length(ray-sunRay);
    float lightward=saturate(dot(ray,sunRay));
    float3 east=normalize(float3(sunRay.z,0.,-sunRay.x));
    float2 tangent=float2(dot(ray,east),dot(ray,cross(sunRay,east)));
    float3 low=lerp(float3(.639,.819,.884),float3(.93,.557,.395),d);
    float3 high=lerp(float3(.114,.434,.719),float3(.244,.246,.455),d);
    float3 sky=lerp(low,high,smoothstep(-.038,.516,y));
    sky=lerp(sky,float3(.043,.202,.422),smoothstep(.41,1.,y)*.65);
    float warm=exp2(-radius*4.);
    sky=lerp(sky,lerp(float3(.996,.805,.573),float3(1.,.558,.239),d),warm);
    float2 v=tradeCirrus(ray);
    float wisps=noise2(v*float2(2.,17.)+_Wind.x*.013)+.28*noise2(v*float2(5.,79.)+_Wind.x*.043);
    float3 puff=lerp(float3(.963,.91,.79),float3(.979,.578,.323),d);
    sky=lerp(sky,puff,smoothstep(.809,1.098,wisps)*(_CloudBand.y>0.?.15:.56)*smoothstep(.094,.26,y));
    sky+=float3(.386,.217,.096)*exp2(-radius*13.);
    // The solar disc sits behind translucent cirrus and opaque cumulus.
    float sunSize=.038+.013*d;
    float corona=1.-smoothstep(sunSize*.91,sunSize*1.08,radius);
    float3 sun=lerp(float3(1.16,1.074,.856),float3(1.126,.806,.388),d);
    sky=lerp(sky,sun,corona);
    [branch] if(_Song.x>.5)sky=moonrise(ray,radius,tangent);
    else if(night>.001)sky=lerp(sky,nightDome(ray,radius,tangent),night);

    float cover=0.;
    [branch] if(_CloudBand.y<=0.)cover=billow(v)-.194*smoothstep(.4,.94,y);
    float coverage=smoothstep(.502,.527,cover)*smoothstep(.029,.126,y);
    [branch] if(_CloudBand.y>0.)
    {
        if(_CloudBand.w<.5)sky=cloudOver(sky,i.uv);
    }
    else if(coverage>.001)
    {
        float2 toward=normalize(sunRay.xz-ray.xz+.0001);
        float side=billow(v+.138*toward);
        float flank=billow(v+.042*toward+.024*ray.xz);
        float thickness=.6*cover+.4*side;
        float3 shade=lerp(float3(.446,.611,.756),float3(.519,.257,.389),d);
        float silver=(1.-smoothstep(.416,.529,flank))*(.44+.56*lightward);
        float relief=smoothstep(.027,.069,cover-side)*.44+.56*(1.-smoothstep(.567,.598,thickness));
        float3 lit=lerp(shade,puff,relief);
        lit+=float3(.193,.141,.079)*silver+float3(.081,.026,.012)*warm;
        float3 cloudNight=lerp(float3(.067,.091,.216),float3(.203,.347,.476),relief);
        cloudNight+=float3(.171,.368,.399)*silver*lightward;
        float3 clouds=lerp(lit,cloudNight,night);
        sky=lerp(sky,clouds,coverage*(.879-.43*warm+.119*thickness));
    }
    sky=weatherDome(sky,ray);
    [branch] if(_Loom.x>.001)
    {
        float az=atan2(ray.x,ray.z);
        float2 veilUV=float2(az*7.4-.22*_Wind.x,ray.y*3.9);
        float grain=noise2(veilUV)+.38*noise2(veilUV*float2(8.,.52));
        float fold=.28+.12*sin(3.*az+.21*_Wind.x)+.04*sin(10.*az+grain);
        float arc=ray.y-fold;
        float fringe=exp2(-abs(arc)*49.)+.65*exp2(-abs(arc-.04)*72.);
        float rays=exp2(-max(0.,arc)*7.)*smoothstep(-.013,.02,arc)*grain;
        float3 tint=lerp(float3(.063,.88,.84),float3(.94,.216,.625),.5+.5*sin(3.*az+4.*ray.y+grain));
        float dawn=smoothstep(1.,6.,_Loom.w);
        sky+=_Loom.x*(fringe*.29+rays*.62)*lerp(tint,float3(1.,.614,.18),.62*dawn);
        sky+=_Loom.x*float3(.46,.164,.114)*dawn*exp2(-abs(ray.y-.18)*4.);
    }
    [branch] if(y<.232)sky=headlands(sky,ray,mist);
    sky=lerp(sky,mist,1.-smoothstep(-.001,.033,y));
    return float4(min(sky,1.16),460.);
}

#endif
