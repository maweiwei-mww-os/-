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
    // Cracks in a darker high cloud deck send a warm key over the shoulder
    // of the valley. The reflected hemisphere shares this exact luminance.
    float ridgeLight=exp(-5.3*length((rd.xz-float2(.071,.934))*float2(1,.5))-7.*abs(rd.y-.302));
    float grain=fbm((rd.xz/max(.13,rd.y))*2.6+float2(.008*t,0));
    float cut=saturate((luminance(sky)-.64)*2.86+(grain-.5)*1.17+.5*ridgeLight);
    float3 storm=lerp(float3(.168,.219,.275),float3(.71,.789,.846),cut);
    storm=lerp(storm,float3(1.15,.999,.749),saturate(ridgeLight*(.34+cut)));
    storm+=float3(.97,.849,.625)*pow(cut,7.)*(.14+.66*ridgeLight);
    sky=lerp(float3(.814,.83,.842),lerp(sky,storm,.91*_Row.z),smoothstep(.0,.24,rd.y)*(.47+.53*_Row.z));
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
    else o.pos=mul(_HighSun,float4(o.p,1));
    return o;
}
float castDepth(Vary i):SV_Target
{
    if(_Kind==3)clip(tex2D(_Pines,i.uv).a-.36);
    if(_Kind==2 && abs(i.c.a-.26)<.02)discard;
    if(_Kind==6 && i.c.a>.36 && i.c.a<.45)discard;
    return i.pos.z;
}

float3 mist(float3 col,float3 p,float3 eye,float d)
{
    float wet=1-_Row.z;
    float3 haze=lerp(float3(.528,.626,.697),float3(.701,.749,.783),wet);
    float low=exp(-max(0,p.y)*.005);
    float fog=saturate(d*.00087);
    // Trace the sightline through a low stratus bank. Sampling at a fixed
    // distance avoids drawing a white contour along every distant hillside.
    float3 air=eye+(p-eye)*min(1.,1490./max(d,.01));
    float3 rolled=air+float3(31,38,29)*noise3(air*.009);
    float band=noise3(rolled*float3(.003,.014,.004)+float3(.016*_Sailing.x,0,0));
    float amount=d*(.000146+.00028*low+wet*.00024)+low*fog*band*.148;
    // Ragged cloud banks slide through high cols, leaving the lower valleys clear.
    float veil=smoothstep(.56,.95,band+.37*(noise3(air*.019)-.5))*smoothstep(210,560,p.y)*fog;
    float shelf=air.y-179.-27.*sin(.0039*air.x+.0023*air.z)-57.*(band-.5);
    float2 cloudUV=float2(air.x*.0057+air.z*.0049+.019*_Sailing.x,air.y*.021+.002*air.z);
    float mask=fbm(cloudUV+band*.42);
    float valleyCloud=exp(-abs(shelf)*.024)*smoothstep(.423,.835,mask+.143*band)*smoothstep(660,1790,d);
    amount+=veil*(.61+wet*.64)+valleyCloud*1.79;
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
    float edge=1-smoothstep(1.36,4.56,p.y+.6*strata);
    float3 vegetation=lerp(grass*float3(.217,.369,.39),grass*float3(1.13,.86,1.14),smoothstep(.19,.85,fault));
    vegetation+=float3(.012,.029,.018);
    vegetation=lerp(vegetation,luminance(vegetation).xxx,.278)*(.81+.64*(strata-.23));
    float3 base=lerp(stone,vegetation,moss);
    if(type>.5){base=stone*.92;moss=0;edge=0;}
    base=lerp(base,lerp(pebbles,luminance(pebbles).xxx,.57),groundMask*edge);
    float frost=smoothstep(393,708,p.y+155.*large-142.*strata);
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
    p.x=-p.x;q.x=-q.x;
    float shade=.69*noise2(q)+.31*noise2(q*3.42);
    float sunbreak=smoothstep(.44,.712,shade);
    float gap=abs(p.z-492.+p.x*.32-p.y*.115+56.*noise2(p.xz*.013)+35.*sin(.061*_Sailing.x));
    float beam=1.-smoothstep(42.,156.,gap);
    float heights=smoothstep(260.,690.,p.y);
    float bow=1.-smoothstep(29.,83.,abs(p.z-.39*p.x-71.+24.*shade));
    return _Row.z*(.076+1.19*max(max(beam,bow*.82),max(sunbreak,.84*heights)));
}

// The masonry is generated from actual stone faces. Derive tangent directions
// per face, including the underside of the arches and the skiff's moving cloth.
float3 riverDetail(float3 p,float3 n,float2 uv,float2 bump)
{
    float3 ax=cross(ddy(p),n),ay=cross(n,ddx(p));
    float2 a=ddx(uv),b=ddy(uv);
    float3 du=ax*a.x+ay*b.x, dv=ax*a.y+ay*b.y;
    float scale=rsqrt(max(1.e-18,max(dot(du,du),dot(dv,dv))));
    return normalize(n+(du*bump.x+dv*bump.y)*scale);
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
        clip(fir.y-.32);
        float leaf=fir.x/max(.16,fir.y);
        float sway=frac(i.uv.x*4)-.5;
        float occlusion=.41+.77*i.uv.y;
        albedo*=(.145+1.37*leaf)*occlusion;
        n=normalize(float3(-sway*1.56-.53*(leaf-.5),i.uv.y-.27+leaf*.5,-.46));
        transmission=.39;
    }
    else if(_Kind<=1 || (_Kind==2 && i.c.a<.2))
    {
        albedo=terrain(p,n,dist,_Kind)*(_Kind<2 && i.c.r>0?i.c.r:1.);
        if(_Kind==1)
        {
            float lichen=fbm(p.xz*.73+p.y*.33);
            float moss=smoothstep(.52,.78,n.y*.57+.81*lichen)*smoothstep(.04,.57,p.y);
            albedo=lerp(albedo,float3(.239,.273,.106)*(.48+lichen),moss*.76);
            spec=.232*(1.-smoothstep(.07,.89,p.y));
        }
    }
    else if(_Kind==2 && abs(i.c.a-.26)<.02)
    {
        float run=i.uv.y+_Sailing.x*6.8;
        float edge=abs(i.uv.x);
        float spray=fbm(float2(i.uv.x*3.7,run*.46));
        float threads=noise2(float2(i.uv.x*20+spray,run*.31));
        float sparkle=noise2(float2(i.uv.x*12,run*1.24));
        float broken=1.-smoothstep(.56,.92,edge+.65*(threads-.43));
        clip(broken-.068);
        float foam=saturate((spray*.81+threads*.52+sparkle*.33-.25)*broken);
        float3 chute=lerp(float3(.202,.242,.231),float3(.937,.954,.936),foam);
        return float4(mist(chute*(.731+.28*patchSun(p)),p,eye,dist),dist);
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
        float2 facing=i.uv*(p.z<100?.339:.093);
        float3 blocks=tex2D(_Masonry,facing).rgb;
        float2 pits=tex2D(_MasonryN,facing).xy-.5;
        n=riverDetail(p,n,facing,pits*1.73);
        float wash=noise3(p*float3(.162,.026,.161))+.48*stain;
        float weathering=smoothstep(.38,.72,stain+.13*g);
        albedo*=(.24+.177*g+.19*stain+.15*edge+.53*stone);
        albedo*=lerp(float3(.859,.895,.942),float3(1.14,1.11,1.02),weathering);
        albedo*=saturate((blocks.g-.2)*1.67+.23)*1.38+.071;
        albedo*=lerp(float3(.44,.487,.365),float3(1.08,1.023,.925),smoothstep(.32,.86,wash));
        if(i.c.a>.3 && i.c.a<.5)albedo*=.32;
        float waterline=smoothstep(-.13,.61,p.y+.13*stain);
        albedo*=.37+.63*waterline;
        spec=.139*(1.-waterline);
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
            albedo*=.21+1.53*oak+.23*woodgrain;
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
    float3 ambient=lerp(float3(.615,.676,.752),float3(.409,.481,.555),_Row.z)*(.835+.278*n.y);
    if(_Kind==4)ambient+=.207;
    float bankLight=1.-smoothstep(26.,73.,distance(p.xz,float2(-25,32)));
    ambient+=bankLight*float3(.158,.127,.081);
    float3 key=float3(1.15,.879,.539)*pow(lambert,.75)*vis;
    if(_Kind==3)key*=float3(.88,.93,.751);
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
