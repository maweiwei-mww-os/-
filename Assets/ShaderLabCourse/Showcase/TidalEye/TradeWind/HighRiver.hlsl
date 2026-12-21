#ifndef TRADE_HIGH_RIVER
#define TRADE_HIGH_RIVER
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

float4x4 _Film, _Pose, _HighSun, _NearSun;
float4x4 _MillSun;
sampler2D _WheelDepth;
float3 _Mill, _Axle;
float3 _RiverEye, _Ahead, _High, _Across, _Sun, _Hull;
float4 _Sailing, _Texel;
float _Kind, _InMirror, _Overcast;
sampler2D _MountainDepth, _ShipDepth, _Lattice, _Bank, _Reflection, _Pines, _Atmosphere;
sampler3D _Vapour;
sampler2D _Schist, _SchistN, _Moor, _MoorN, _Scree, _ScreeN, _Oak, _Weather;
sampler2D _Masonry, _MasonryN, _Wool, _WoolN;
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
    float3 uvw=mul(_HighSun,float4(p+.102*normal,1)).xyz;
    float large=daylight(_MountainDepth,uvw,1./4096.,.000091);
    float radius=length(p-_Hull);
    if(radius<23.)
    {
        float ship=daylight(_ShipDepth,mul(_NearSun,float4(p+.018*normal,1)).xyz,1./768.,.0012);
        large*=lerp(ship,1.,smoothstep(17.,23.,radius));
    }
    if(distance(p,_Mill)<17.)
    {
        float wheel=daylight(_WheelDepth,mul(_MillSun,float4(p+.023*normal,1)).xyz,1./512.,.0015);
        large*=lerp(wheel,1.,smoothstep(13.,17.,distance(p,_Mill)));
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
    float lightSky=saturate((luminance(exposure)-.31)*1.01);
    float noon=_Row.z;
    float3 horizon=lerp(float3(.79,.876,.951),float3(.881,.943,.948),noon);
    float3 zenith=lerp(float3(.412,.614,.822),float3(.139,.485,.789),noon);
    float3 sky=lerp(horizon,zenith,smoothstep(.035,.484,rd.y)*.955);
    float3 puffs=lerp(float3(.716,.809,.905),float3(1.17,1.107,.99),lightSky);
    float curl=fbm(rd.xz*float2(3.4,6.3)/max(.137,rd.y)+t*.004);
    sky=lerp(sky,puffs,smoothstep(.48,.882,lightSky*.53+curl*.84-.07)*.49);
    float3 cloud=0;
    float through=1;
    [branch] if(rd.y>.026 && _Overcast>.5)
    {
        float ds=789./(24*rd.y);
        float3 p=_RiverEye+rd*((833-_RiverEye.y)/rd.y+ds*samples(i.pos.xy+.5).r);
        [loop] for(int n=0;n<24;n++)
        {
            float d=saturate((density(p,t,0)-.405-.272*noon)*3.2);
            if(d>.005)
            {
                float cover=density(p+_Sun*156,t,1)+.63*density(p+_Sun*407,t,1.5);
                float light=exp(-1.51*cover);
                float3 tint=lerp(float3(.636,.741,.842),float3(.967,.986,1.),saturate((p.y-813)*.002));
                tint+=float3(.424,.396,.33)*sqrt(light);
                float a=1.-exp(-ds*.0056*d);
                cloud+=tint*a*through;
                through*=1.-a;
                if(through<.015)break;
            }
            p+=rd*ds;
        }
        sky=lerp(sky,cloud+through*sky,smoothstep(.05,.19,rd.y)*.86);
    }
    float halo=pow(saturate(dot(rd,_Sun)),12.);
    sky+=float3(.412,.354,.25)*halo;
    return float4(sky,9000);
}
float4 skyCopy(Film i):SV_Target{return tex2D(_Atmosphere,i.uv);}

#include "RiverGarden.hlsl"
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
    if(_Kind==8)gardenWind(a.p,a.n,a.c,a.uv,t);
    if(_Kind==7 && a.c.a>.97)a.p.z+=a.uv.y*.146*sin(t*3.12+a.p.x*2.7+a.p.y*.83);
    if(_Kind==6 && a.c.a<.35)a.p.x+=.092*a.uv.y*sin(t*1.74+dot(a.p.xz,float2(.18,.32)));
    if(_Kind==6 && a.c.a>.36 && a.c.a<.45)
    {
        float seed=noise2(a.p.xz*61.);
        float cycle=frac(t*(.049+.013*seed)+seed);
        float fall=saturate(cycle*1.49);
        float roll=seed*24.+fall*31.;
        float spin=roll*.51+sin(roll*.71);
        float drift=saturate((cycle-.67)*3.);
        a.p.x-=fall*(13.+8.*seed)+sin(spin*1.44)*.84+drift*.72;
        a.p.z+=2.63*fall+cos(spin)*.83+drift*3.4;
        a.p.y=lerp(a.p.y,.009+.011*sin(t*4.+seed*8.),fall)+.24*sin(roll)*sin(fall*3.14159);
        float3 right=float3(cos(spin),0,sin(spin));
        float tilt=sin(roll)*(1.-drift)*1.06;
        float3 forward=float3(-right.z*cos(tilt),sin(tilt),right.x*cos(tilt));
        a.p+=(right*a.uv.x+forward*a.uv.y)*(1.-smoothstep(.88,.999,cycle));
        a.n=cross(forward,right);
    }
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
    else if(_Kind==11)o.pos=mul(_MillSun,float4(o.p,1));
    else o.pos=mul(_HighSun,float4(o.p,1));
    return o;
}
float castDepth(Vary i):SV_Target
{
    if(_Kind==3)clip(tex2D(_Pines,i.uv).a-.36);
    if(_Kind==8)gardenShadow(i.c,i.uv);
    if(_Kind==6 && i.c.a>.36 && i.c.a<.45)discard;
    return i.pos.z;
}

float3 mist(float3 col,float3 p,float3 eye,float d)
{
    float wet=1-_Row.z;
    float3 haze=lerp(float3(.563,.765,.913),float3(.738,.84,.921),wet);
    float low=exp(-max(0,p.y)*.005);
    float fog=saturate(d*.00087);
    // Trace the sightline through a low stratus bank. Sampling at a fixed
    // distance avoids drawing a white contour along every distant hillside.
    float3 air=eye+(p-eye)*min(1.,1490./max(d,.01));
    float3 rolled=air+float3(31,38,29)*noise3(air*.009);
    float band=noise3(rolled*float3(.003,.014,.004)+float3(.016*_Sailing.x,0,0));
    float amount=d*(.000257+.00032*low+wet*.000113)+low*fog*band*.109;
    // Ragged cloud banks slide through high cols, leaving the lower valleys clear.
    float veil=smoothstep(.56,.95,band+.37*(noise3(air*.019)-.5))*smoothstep(210,560,p.y)*fog;
    float shelf=air.y-179.-27.*sin(.0039*air.x+.0023*air.z)-57.*(band-.5);
    float2 cloudUV=float2(air.x*.0057+air.z*.0049+.019*_Sailing.x,air.y*.021+.002*air.z);
    float mask=fbm(cloudUV+band*.42);
    float valleyCloud=exp(-abs(shelf)*.024)*smoothstep(.423,.835,mask+.143*band)*smoothstep(660,1790,d);
    amount+=veil*(.29+wet*.57)+valleyCloud*.92;
    haze+=veil*.135+valleyCloud*float3(.241,.213,.159);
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
    float3 stone=lerp(float3(.031,.044,.058),float3(.542,.529,.481),saturate((value-.24)*1.82+.29));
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
    float edge=1-smoothstep(.19,1.49,p.y+.54*strata);
    float meadow=smoothstep(.18,.86,fault+.22*(strata-.5));
    float3 vegetation=lerp(float3(.178,.312,.146),float3(.526,.569,.203),meadow);
    float g=luminance(grass);
    float tufts=tex2D(_Moor,p.xz*.273).g;
    float pathWear=fbm(p.xz*float2(.46,.32)+2.7*fault);
    float nearGrass=1.-smoothstep(70.,189.,d);
    vegetation*=.496+1.02*g+.313*strata+nearGrass*(.52*(tufts-.25)+.36*(pathWear-.5));
    float hay=smoothstep(.63,.82,noise2(p.xz*.024)+.18*strata);
    vegetation=lerp(vegetation,float3(.579,.54,.216)*(.83+.51*g),hay*.61);
    float3 base=lerp(stone,vegetation,moss);
    if(type>.5){base=stone*.92;moss=0;edge=0;}
    base=lerp(base,lerp(pebbles,luminance(pebbles).xxx,.57),groundMask*edge);
    float frost=smoothstep(315,451,p.y+138.*large-95.*strata);
    float chutes=fbm(float2(p.x*.013+p.z*.008,p.y*.0027)+float2(strata*.36,large*.92));
    float snow=frost*smoothstep(.406,.64,n.y+.48*(value-.42)+.086*n.x+.32*crag.y+.72*(chutes-.5));
    float bed=smoothstep(174.,491.,p.y);
    base*=1.-.27*bed+.39*bed*(chutes-.46);
    base=lerp(base,float3(.89,.932,.99)*(.91+.21*value),snow);
    float2 grain=lerp(gNorm,pebNorm,edge)*1.48;
    n=normalize(n+lerp(crag,float3(grain.x,0,grain.y),moss)*(1.-.65*snow));
    return base*(.58+.42*smoothstep(-.22,.77,p.y+.31*strata));
}

float patchSun(float3 p)
{
    float2 q=(p.xz-_Sun.xz*p.y/_Sun.y)*.00326+float2(.0097,.0011)*_Sailing.x;
    float shade=.67*noise2(q)+.33*noise2(q*3.08);
    float patch=smoothstep(.17,.549,shade);
    float mill=1.-smoothstep(21.,92.,distance(p.xz,float2(33.,104.)));
    float pool=1.-smoothstep(14.,60.,distance(p.xz,float2(-14.,23.)));
    return lerp(.33,1.03,_Row.z)*(.58+.42*max(patch,max(.91*mill,.74*pool)));
}

// Derive per-face tangents, including the rotating paddles and moving cloth.
float3 riverDetail(float3 p,float3 n,float2 uv,float2 bump)
{
    float3 ax=cross(ddy(p),n),ay=cross(n,ddx(p));
    float2 a=ddx(uv),b=ddy(uv);
    float3 du=ax*a.x+ay*b.x, dv=ax*a.y+ay*b.y;
    float scale=rsqrt(max(1.e-18,max(dot(du,du),dot(dv,dv))));
    return normalize(n+(du*bump.x+dv*bump.y)*scale);
}

#include "RiverVillage.hlsl"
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
        clip(fir.y-.32);
        float leaf=fir.x/max(.16,fir.y);
        float sway=frac(i.uv.x*4)-.5;
        float occlusion=.41+.77*i.uv.y;
        albedo*=(.145+1.37*leaf)*occlusion;
        n=normalize(float3(-sway*1.56-.53*(leaf-.5),i.uv.y-.27+leaf*.5,-.46));
        transmission=.39;
    }
    else if(_Kind<=1)
    {
        albedo=terrain(p,n,dist,_Kind)*(i.c.r>0?i.c.r:1.);
        if(_Kind==1)
        {
            float lichen=fbm(p.xz*.73+p.y*.33);
            float moss=smoothstep(.52,.78,n.y*.57+.81*lichen)*smoothstep(.04,.57,p.y);
            albedo=lerp(albedo,float3(.239,.273,.106)*(.48+lichen),moss*.76);
            spec=.232*(1.-smoothstep(.07,.89,p.y));
        }
    }
    else if(_Kind==7)albedo=villageSurface(p,n,i.c,i.uv,v,spec);
    else if(_Kind==8)albedo=gardenSurface(p,n,i.c,i.uv,transmission);
    else if(_Kind==9 || _Kind==10)
    {
        transmission=_Kind==9?.31:.08;
        spec=.04;
        if(_Kind==10)albedo*=.918+.14*noise3(p*49.);
    }
    else if(_Kind==4)
    {
        float2 uv=i.uv;
        if(i.c.a>.92)
        {
            float3 oak=tex2D(_Oak,uv.yx*float2(.68,.42)).rgb;
            float gain=luminance(oak);
            float woodgrain=noise2(uv*float2(11.,157.)+gain*5.);
            float wet=1.-smoothstep(.013,.264,p.y+.042*(woodgrain-.5));
            albedo*=.308+1.63*oak+.245*woodgrain;
            albedo*=1.-.34*wet;
            n=riverDetail(p,n,uv,float2(gain-.36,woodgrain-.5)*.23);
            spec=.089+.185*wet;
        }
        else if(i.c.a>.74)
        {
            float dirt=noise2(i.uv*12.6);
            float2 weave=i.uv*1.32;
            float fiber=tex2D(_Wool,weave).r;
            float2 waviness=tex2D(_WoolN,weave).rg-.5;
            float thread=noise2(i.uv*float2(107.,140.))-.5;
            albedo*=.273+.4*dirt+1.09*fiber+.31*thread;
            n=riverDetail(p,n,weave,waviness*.69);
        }
        else if(i.c.a>.665)
        {
            albedo*=.861+.29*noise2(uv*float2(98,246));
            transmission=.19;
            spec=.016;
        }
        else if(i.c.a>.5)
        {
            albedo*=.81+.4*noise2(uv*77.);
            spec=.52;
        }
        else if(i.c.a>.42)
        {
            albedo*=.69+.41*noise2(uv*41.)+.26*noise2(uv*168.);
            spec=.11;
        }
        else if(i.c.a>.33 && i.c.a<.38)
        {
            albedo*=.55+.75*noise2(uv*float2(197.,18.));
            spec=.135;
        }
        else albedo*=.77+.38*noise2(i.uv*81);
    }
    else if(_Kind==6)
    {
        if(i.c.a>.47)
        {
            float2 bud=p.xz*float2(2.1,4.7)+p.y*float2(.32,.12);
            float bark=tex2D(_Schist,bud*.31).r+.5*tex2D(_Oak,i.uv*.44).r;
            float split=noise2(11.*bud);
            albedo*=.128+1.16*bark+.38*split;
            albedo=lerp(albedo,albedo*float3(.524,.861,.405),smoothstep(.62,.81,.55*bark+.76*n.y));
            n=normalize(n+.51*(split-.5)*float3(1.,-.3,.56));
        }
        else transmission=.42;
    }
    else return float4(mist(float3(.112,.1,.083),p,eye,dist),dist);

    float vis=sunlit(p,n)*patchSun(p);
    float sun=dot(n,_Sun);
    float lambert=saturate(sun+transmission*abs(sun)*1.8+.035);
    float3 ambient=lerp(float3(.728,.79,.865),float3(.499,.62,.731),_Row.z)*(.848+.289*n.y);
    if(_Kind==4)ambient+=.113;
    if(_Kind==7)
    {
        float2 shaft=p.xz-_Mill.xz;
        float r=length(float2(p.y-_Mill.y,dot(shaft,float2(-_Axle.z,_Axle.x))));
        ambient*=1.-.37*(1.-smoothstep(3.,5.,r))*(1.-smoothstep(2.,5.4,abs(dot(shaft,_Axle.xz))));
    }
    float3 key=float3(.978,.826,.627)*pow(lambert,.79)*vis;
    if(_Kind==3)key*=float3(.92,.87,.848);
    float3 result=albedo*(ambient+key);
    result+=spec*pow(saturate(dot(n,normalize(v+_Sun))),22.)*vis*float3(1,.86,.6);
    if(_Kind==4)
    {
        float fringe=pow(1.-saturate(dot(n,v)),2.7);
        float wool=step(.741,i.c.a)*step(i.c.a,.92);
        float hair=step(.33,i.c.a)*step(i.c.a,.38);
        result+=(.026+wool*.081-.021*hair)*fringe*float3(1.03,.949,.835);
    }
    return float4(mist(result,p,eye,dist),dist);
}
#include "RiverWater.hlsl"
#endif
