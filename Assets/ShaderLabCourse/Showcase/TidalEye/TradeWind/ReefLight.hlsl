#ifndef TRADE_WIND_REEF
#define TRADE_WIND_REEF
float _BedType;
float3 _BellLight;
float4 _BellHabitat;

float floorLevel(float2 p)
{
    return -5.47+.32*sin(p.x*.34+.5*sin(p.y*.39))+.27*cos(p.y*.59)+.42*(noise2(p*.22)-.5)
          -2.36*smoothstep(152.,224.,length(p));
}

Stroke reefVert(InputV a)
{
    Stroke o=(Stroke)0;
    float3 p=mul(unity_ObjectToWorld,float4(a.p,1)).xyz;
    float level=floorLevel(p.xz);
    // The 26 m shoal grid crosses the seams of the 16 m reef meshes.
    // Limit the tallest growth around each shoal in world space, preserving
    // the low shelves. Both the shadow and the colour passes use this shape.
    float2 cell=p.xz-_BellHabitat.xy;
    cell-=round(cell*_BellHabitat.w)*_BellHabitat.z;
    float basin=1.-smoothstep(6.,8.,length(cell));
    float room=max(.64,-3.94-level);
    float top=max(0.,p.y-room*.58);
    float squash=rcp(1.+top/(.42*room));
    p.y-=basin*top*(1.-squash);
    p.y+=level;
    float w=max(0.,a.wind.x);
    if(w>0.)
    {
        float4 wake=reefFlow(p.xz);
        float phase=.84*p.x+.51*p.z;
        float swish=.71*sin(phase+_Wind.x*1.46)+.29*sin(.89*phase-p.y*2.36+_Wind.x*2.21);
        float2 flow=(.37+swish)*float2(.31,.126)*(1.+_Squall.x)+wake.rg*.73;
        float strain=saturate(length(flow)*.84);
        p.xz+=flow*(.31+.69*w)*w;
        p.y=max(level+.006,p.y-w*w*(.34*strain+.19*wake.a));
    }
    o.p=p;o.pos=mul(_Film,float4(p,1));
    o.c=a.c.rgb;
    o.kind=_BedType<.5?-5.:a.wind.x;
    o.n=mul((float3x3)unity_ObjectToWorld,a.n);
    o.n.y/=max(.23,lerp(1.,squash*squash,basin));
    return o;
}
Stroke reefSun(InputV a)
{
    Stroke o=reefVert(a);
    o.pos=mul(_LightFilm,float4(o.p,1));
    return o;
}

#ifdef REEF_FISH_PASS
struct FishState { float4 body; float4 swim; };
StructuredBuffer<FishState> _Swimmers;
int _FishStart;
void setupReefInstance(){}
// Keep an undeformed coordinate for scales, lateral lines and fins.
struct ReefFishHit
{
    float4 pos:SV_POSITION;
    float3 p:TEXCOORD0;
    float3 n:TEXCOORD1;
    float3 c:TEXCOORD2;
    float4 rest:TEXCOORD3;
};
ReefFishHit fishVert(InputV a,uint instance:SV_InstanceID)
{
    uint ix=instance+_FishStart;
    FishState state=_Swimmers[ix];
    float3 f=normalize(state.swim.xyz+float3(.00003,.00001,0));
    float3 across=normalize(cross(f,float3(0,1,0)));
    float3 up=cross(across,f);
    float phase=state.swim.w;
    float3 p=a.p;
    float wave=sin(phase+5.6*p.x);
    float tail=saturate(.31-p.x);
    p.z+=wave*(.017+tail*tail*.266);
    p.y+=.023*sin(phase*.44)+a.wind.x*.016*cos(phase+4*p.x);
    float3 localNormal=a.n;
    if(ix>=124)
    {
        float wing=abs(p.z);
        p.y+=sin(phase+wing*3.5)*wing*.59;
        localNormal.z+=sign(p.z)*.52*cos(phase+wing*3.5);
    }
    else
    {
        // Blend the faceted flank into the gradient of the elliptical profile.
        // Fan fins and the fine eye/jaw geometry retain their own normals.
        float body=smoothstep(.012,.042,abs(a.p.z))*(1.-smoothstep(.30,.38,a.p.x))
                   *(1.-smoothstep(.001,.04,a.wind.x));
        float height=ix<64?.147:(ix<96?.303:.203);
        float3 axis=float3(.41,height,ix<96?.079:.108);
        float3 smoothN=normalize((a.p-float3(.093,ix<64?-.012:0.,0.))/(axis*axis)+.00001);
        localNormal=lerp(dot(localNormal,smoothN)<0.?-localNormal:localNormal,smoothN,.94*body);
        localNormal.x+=localNormal.z*tail*.56*cos(phase+5.6*p.x);
    }
    float3 wp=state.body.xyz+state.body.w*(f*p.x+up*p.y+across*p.z);
    float guard=smoothstep(.38,.97,distance(_Eye,state.body.xyz)-state.body.w*.42);
    wp=lerp(state.body.xyz,wp,guard);
    ReefFishHit o;
    o.p=wp;o.c=a.c.rgb;
    o.pos=mul(_Film,float4(wp,1));
    o.rest=float4(a.p,a.wind.x);
    o.n=f*localNormal.x+up*localNormal.y+across*localNormal.z;
    return o;
}

float3 fishPigment(float4 rest,float3 base,out float sheen)
{
    float3 a=rest.xyz;
    float flank=1.-smoothstep(.002,.06,rest.w);
    float2 uv=a.xy;
    float3 ivory=float3(.80,.83,.75),charcoal=float3(.051,.088,.113);
    float3 pigment=base;
    if(_FishStart<64)
    {
        float stripe=a.y-.014+.14*(a.x-.1)*(a.x-.1);
        pigment=lerp(float3(.61,.75,.76),float3(.064,.29,.35),smoothstep(-.08,.12,stripe));
        pigment+=float3(.37,.22,.035)*gaussian(stripe*70.);
    }
    else if(_FishStart<96)
    {
        float x=a.x-.15*a.y+.67*a.y*a.y;
        float mask=min(abs(x+.14)-.048,min(abs(x-.124)-.062,abs(x-.302)-.024));
        float gold=smoothstep(.18,.34,abs(x))+.53*smoothstep(.07,.27,a.y);
        pigment=lerp(ivory,float3(.92,.62,.12),saturate(gold+.19));
        pigment=lerp(charcoal,pigment,smoothstep(-.015,.014,mask));
        float spot=length((uv-float2(-.16,.082))*float2(.92,1.));
        pigment=lerp(lerp(charcoal,ivory,smoothstep(.035,.049,spot)),pigment,smoothstep(.049,.055,spot));
    }
    else if(_FishStart<124)
    {
        float x=a.x-.58*a.y*a.y;
        float mask=min(abs(x+.23)-.025,min(abs(a.x+.065*exp2(-350.*a.y*a.y)-.025)-.061,abs(x-.267)-.038));
        float3 orange=lerp(float3(.94,.49,.157),float3(.69,.17,.055),smoothstep(-.17,.17,a.y));
        pigment=lerp(lerp(ivory,charcoal,smoothstep(-.014,.001,mask)),orange,smoothstep(.009,.023,mask));
    }
    float body=flank*(1.-smoothstep(.275,.35,a.x))*smoothstep(-.358,-.31,a.x);
    // Offset every other row and fade before the scales become subpixel.
    float2 tile=uv*float2(40.,53.);
    float resolved=1.-smoothstep(.33,.92,length(fwidth(tile)));
    tile.x+=frac(floor(tile.y)*.5);
    float2 cell=frac(tile)-.5;
    float arc=gaussian((cell.x+.97*cell.y*cell.y-.19)*10.);
    float glint=rnd(floor(tile));
    sheen=lerp(.39,.84+.42*(arc+glint-.5)*resolved,body);
    pigment=lerp(base,pigment,.97*body);
    pigment*=1.+.19*body*resolved*(arc+glint-.66);
    float fin=1.-flank;
    float rays=sin(atan2(a.y,a.x+.31)*59.);
    pigment*=.83+.16*smoothstep(-.23,.12,a.y)+fin*.07*rays*resolved;
    if(_FishStart>=124)
    {
        float mottle=noise2(a.xz*49.);
        sheen=.24+.22*mottle;
        pigment=base*(.71+.28*mottle);
    }
    return pigment;
}
#endif

// Two moving caustic scales share the surface light path, with local
// magnification varying along each ribbon instead of flat white lines.
float lightLace(float2 p,float t)
{
    float2 s=turn(p,.46);
    float2 drift=seaOctave(s*.39+float2(.23,-.17)*t).xy;
    s+=drift*.91;
    float2 a=seaOctave(s*1.48+t*float2(.22,.16)).zw;
    float2 b=seaOctave(turn(s,-1.2)*1.79+t*float2(-.21,.25)).xy;
    float2 fine=seaOctave(s*3.47+float2(.33,-.16)*t+b*.69).xz;
    float focus=min(abs(a.x+.58*b.y+.14*fine.x),abs(b.x-.72*a.y+.11*fine.y));
    float sharp=exp2(-focus*37.);
    return (.64*sharp+.32*exp2(-focus*8.))*(.81+.79*drift.y)
          +.24*exp2(-abs(fine.x-fine.y*.69)*44.)*(.42+b.x);
}
#ifdef REEF_FISH_PASS
float4 reefFrag(ReefFishHit i):SV_Target
#else
float4 reefFrag(Stroke i):SV_Target
#endif
{
    float3 p=i.p;
    float d=distance(_Eye,p);
    float2 s=p.xz;
    float t=_Wind.x;
    float3 v=(_Eye-p)/max(d,.001);
    float3 n=normalize(i.n+.0001);
    if(dot(n,v)<0.)n=-n;
    float sheen=0.;
#ifdef REEF_FISH_PASS
    float kind=3.;
    float3 ink=fishPigment(i.rest,i.c,sheen);
#else
    float kind=i.kind;
    float3 ink=i.c;
#endif
    float stone=0.;
    float floorValue=0.;
    float4 wake=reefFlow(s);
    float coarse=noise2(s*.44+1.8);
    float grit=noise2(s*18.6+p.y*11.7);
    float closeDetail=1.-smoothstep(4.,12.,d);
    if(kind< -4.)
    {
        // Wind-built sand ripples, shell fragments, and pockets of darker grit.
        float grains=seaOctave(s*37.).z;
        float ridge=s.y*8.6+sin(s.x*2.)+5.47*noise2(s*.55)+coarse*8.33;
        float form=sin(ridge)+.36*sin(2.*ridge+.36);
        float tint=noise2(s*1.14);
        float dark=1.-smoothstep(.24,.61,coarse*.71+tint*.29);
        float stripe=smoothstep(.902,.996,grit);
        ink=lerp(float3(.74,.737,.593),float3(.30,.513,.455),dark);
        float channels=sin(ridge*1.94+tint*3.);
        ink*=.80+.081*form+.14*grit+.11*grains*closeDetail-.29*stripe+.028*channels;
        n=normalize(float3(.079*cos(s.x*.38)+.03*grains,1,.17*cos(ridge)+.048*channels));
        floorValue=1.;
    }
    else if(kind<-.5)
    {
        stone=1.;
        float2 plane=float2(p.x+.41*p.z,p.y+.73*p.z);
        float4 rock=seaOctave(plane*4.35);
        float4 pits=seaOctave(plane*26.+rock.xy);
        float layer=.5+.5*sin(p.y*24.+rock.y*4.7+coarse*9.);
        float crust=smoothstep(.12,.49,rock.z+.33*pits.y+.31*n.y);
        ink=lerp(ink,float3(.32,.54,.38),.58*crust);
        ink*=.83+.43*rock.x+.28*pits.z*closeDetail+.14*layer;
        ink+=float3(.22,.146,.106)*smoothstep(.28,.49,pits.y)*layer;
        n=normalize(n+.37*rock.yzw+.29*pits.xyz*closeDetail);
    }
    else if(kind<2.)
    {
        // Rough polyp relief and the thin translucent ends of seagrass.
        float4 polyps=seaOctave((s+float2(.31,.69)*p.y)*39.);
        float blade=smoothstep(.10,.35,kind)*smoothstep(.0,.39,ink.g-ink.r);
        float margin=smoothstep(.015,.133,kind);
        float pores=smoothstep(.20,.45,polyps.x+.16*polyps.z);
        ink*=.72+.19*margin+.22*polyps.y*closeDetail+.23*grit;
        ink=lerp(ink,ink.g*float3(.52,.86,.627),blade*.39);
        ink+=float3(.15,.112,.077)*margin*pores*closeDetail;
        n=normalize(n+.22*polyps.xyz*closeDetail);
    }
    float3 light=normalize(float3(.55*_Sun.x,.87,.55*_Sun.z));
    float NdotL=saturate(dot(n,light));
    float3 hit=p+n*.048;
    float cover=.42*shadow(hit)+.29*shadow(hit+float3(.058,0,.038))+.29*shadow(hit-float3(.038,0,.062));
    float sun=(1.-cover*.78)*(1.-.72*_Squall.x);
    if(_CloudBand.y>0.)sun*=1.-.23*cloudOcclusion(p);
    float flash=lightLace(p.xz-light.xz*p.y/light.y+.16*wake.xy,t)*sun;
    float facing=1.-saturate(dot(n,v));
    float3 diffuse=lerp(float3(.143,.245,.304),float3(.292,.426,.486),saturate(.5+.5*n.y));
    float3 col=ink*(diffuse+sun*float3(.67,.62,.568)*(.135+.865*NdotL));
    col*=1.-(.16*stone+.08*floorValue)*(1.-coarse);
    col+=flash*(.083+.49*NdotL)*lerp(float3(.48,.92,.87),ink,.42);
    float3 lamp=_BellLight-p;
    float luminous=exp2(-.26*dot(lamp,lamp));
    col+=float3(.045,.31,.45)*luminous*(.48+.52*saturate(dot(n,normalize(lamp+.001))));
    if(kind>2.)
    {
        float scale=pow(saturate(dot(reflect(-v,n),light)),17.);
        float gloss=.36*scale+.103*facing*facing+.038*NdotL;
        float edge=saturate(dot(n,normalize(v+float3(.03,.93,.044))));
        col+=float3(.68,.94,1.)*sheen*(gloss+.23*pow(edge,14.))*(.39+.67*sun);
        col+=ink*float3(.35,.31,.24)*(.72+.28*n.y)+float3(.046,.092,.107)*facing;
        col*=smoothstep(.25,1.12,d)*.23+.77;
    }
    else
    {
        float rise=saturate((p.y-floorLevel(s))*.78);
        col*=lerp(.53+.41*floorValue,1.12,rise);
        col+=ink*(.115*facing*rise+.099);
    }
    float night=_Vista.x;
    float coral=(1.-stone)*(1.-floorValue)*(1.-step(2.,kind));
    float warm=saturate((ink.r-ink.g*.62)*2.1);
    col*=1.+coral*(.12+.14*warm);
    col+=float3(.068,.035,.024)*warm*coral*(.4+NdotL);
    col*=lerp(float3(.972,1.018,.984),float3(.31,.54,.716),night);
    col*=lerp(1.,float3(1.,.808,.64),_Wind.w);
    float plankton=smoothstep(.49,.81,ink.r+ink.b*.44-ink.g*.31);
    float3 glow=lerp(float3(.055,.85,1.),float3(1.,.24,.40),warm);
    col+=night*coral*plankton*glow*(.22+.11*sin(t*1.37+s.y*.79)+.32*flash);
    col+=floorValue*flash*night*float3(.04,.26,.32);
    // Delayed bioluminescence follows the existing whale call. The much
    // faster surface wave is already travelling outward in Breakers.
    if(_EventWave.z>=0. && _EventWave.w>0.)
    {
        float distanceFromCall=distance(p,float3(_EventWave.x,0.,_EventWave.y));
        float age=.183*_EventWave.z-distanceFromCall+.72*(coarse-.5);
        float response=smoothstep(-.43,.32,age)*exp2(-max(0.,age)*.26)*_EventWave.w;
        float rim=gaussian(age*1.24);
        float3 radiance=lerp(float3(.046,.81,1.),float3(.61,1.,.48),saturate(warm+flash));
        col+=radiance*(coral*(.24+.73*facing+plankton*.31)*response+(.066+.31*grit)*rim)*saturate(1.-col*.92);
        col+=floorValue*response*float3(.03,.75,.82)*(flash*.64+smoothstep(.81,.89,grit));
    }
    col+=_Squall.w*float3(.11,.235,.25);
    float3 farWater=lerp(float3(.017,.253,.342),float3(.013,.084,.165),night);
    col=lerp(col,farWater,smoothstep(17,28,d)*_Dive.y);
    return float4(col,d);
}

float4 waterColumn(Canvas i):SV_Target
{
    float2 q=i.uv*2.-1.;
    float3 ray=normalize(_Forward+q.x*_Right+q.y*_Up);
    float y=offshoreY(_Eye.xz,_Wind.x,_Squall.x)-_Eye.y;
    float edge=y-.194*ray.y+.023*sin(q.x*13.+_Wind.x*4.);
    float wet=smoothstep(-.072,.071,edge);
    float meniscus=1.-smoothstep(.003,.039,abs(edge));
    float2 uv=i.uv;
    uv.y+=meniscus*.022;
    float4 plate=tex2Dlod(_Source,float4(uv,0,0));
    if(wet<=.001&&meniscus<.001)return plate;
    float lengthWS=min(abs(plate.a),45.);
    float3 light=normalize(float3(_Sun.x*.55,.87,_Sun.z*.55));
    float3 clear=lerp(float3(.006,.063,.127),float3(.027,.497,.586),smoothstep(-.39,.53,ray.y));
    float murk=.078*_Squall.x+.067*_Squall.z;
    float forwardLobe=pow(saturate(dot(light,ray)),4.3);
    clear+=float3(.082,.17,.147)*forwardLobe;
    clear=lerp(clear,float3(.105,.261,.296),.64*_Squall.x);
    float3 waterTint=lerp(float3(1.,1.,1.),float3(.21,.325,.49),_Vista.x);
    clear*=waterTint;
    // Preferential absorption of warm wavelengths, with range measured up
    // to the refracted surface or the nearest underwater fragment.
    float3 tr=exp2(-max(lengthWS-.91,0.)*(float3(.138,.073,.057)+murk)-max(0.,lengthWS-8.)*.145);
    float3 col=lerp(clear,plate.rgb,tr);
    // Scattering around the luminous bell is truncated by the first solid hit.
    float3 toBell=_BellLight-_Eye;
    float along=dot(toBell,ray);
    float3 offsetWS=toBell-along*ray;
    float haze=exp2(-1.53*dot(offsetWS,offsetWS)-.086*abs(along));
    col+=float3(.036,.225,.325)*haze*smoothstep(-.4,.6,along)*smoothstep(along-1.05,along+.32,lengthWS);
    float3 emission=max(plate.rgb-.91,0.);
    col+=emission*(1.-tr)*.63*(1.-smoothstep(5.,13.,lengthWS));
    float sunRays=0.,silt=0.,air=0.;
    float seed=frac(52.982*frac(dot(floor(i.pos.xy),float2(.06711056,.00583715))));
    float span=min(lengthWS,23.)/11.;
    float2 offset=_Wind.x*float2(.116,-.087);
    [unroll] for(int j=0;j<11;j++)
    {
        float3 p=_Eye+ray*((j+.42+.16*seed)*span);
        float2 caustic=p.xz-p.y*light.xz/light.y;
        float4 field=seaOctave(caustic*.48-offset);
        float beams=noise2(caustic*1.18+offset+field.xy*.61)*.67+(.5+field.z)*.33;
        float passage=(1.-shadow(p))*smoothstep(.42,.78,beams);
        sunRays+=passage*exp2(.31*min(0.,p.y)-.048*j*span);
        float4 flow=reefFlow(p.xz);
        float patchy=noise2(p.xz*1.56+float2(.28*_Wind.x,p.y*1.48));
        silt+=flow.b*smoothstep(.13,.82,patchy+.14)*smoothstep(1.,5.1,-p.y);
        air+=flow.a*saturate(.96+p.y*.29)*(.32+patchy*.68);
    }
    // The plane spanned by each view ray and the sun is constant along a
    // light shaft. Sample its angle to recover narrow bands between steps.
    float3 transverse=cross(ray,light);
    float2 arc=transverse.xz*rsqrt(max(dot(transverse.xz,transverse.xz),.001));
    float2 sweep=arc*8.4+_Eye.xz*.36+offset;
    float shaft=noise2(sweep)*.49+noise2(sweep*3.14-offset*3.6)*.31+noise2(sweep*8.12-offset*7.8)*.20;
    float scatter=(.46+forwardLobe)*(1.-.86*_Squall.x)*(1.-.52*_Squall.z);
    float bands=smoothstep(.39,.775,shaft);
    float beams=(.054+.112*bands)*sunRays*span;
    beams+=bands*smoothstep(.9,12.,lengthWS)*smoothstep(-.51,.33,ray.y)*.18;
    col+=beams*scatter*waterTint*float3(.43,.885,.91);
    col+=air*.055*waterTint*float3(.56,.91,.91);
    col=lerp(col,float3(.504,.519,.368)*waterTint,1.-exp2(-.63*silt*span));
    col+=_Squall.w*float3(.026,.109,.145);
    col+=float3(.16,.37,.39)*exp2(-abs(edge)*74.);
    plate.rgb=lerp(plate.rgb,col,wet)+float3(.031,.14,.15)*meniscus;
    return plate;
}

struct Mote { float4 pos:SV_POSITION; float4 uv:TEXCOORD0; };
Mote moteVert(InputV a)
{
    float3 seed=a.p;
    float t=_Wind.x;
    float kind=step(.721,seed.z);
    float3 p=0;
    if(seed.z>.79)
    {
        float u=frac(seed.x*.85+t*(.29+.32*seed.y));
        float2 dir=_Boat.zw;
        float2 xz=_Boat.xy-dir*(3.3+seed.z*24.-19.+u*_Wind.y*10.)
            +float2(-dir.y,dir.x)*((seed.y-.5)*3.73+.31*sin(u*7+seed.z*42));
        p=float3(xz.x,-2.78+2.94*u,xz.y);
    }
    else if(kind>.5)
    {
        float u=frac(seed.x+t*(.13+.07*seed.y));
        float2 cell=float2(5.34,8.);
        float2 vent=(floor((_Eye.xz+float2(0,4.))/cell+frac(seed.yz*77.)*4.-1.5))*cell+float2(.72,-4.6);
        vent+=.11*float2(sin(seed.x*127.+7.*u),cos(seed.y*75.+13.*u))+.39*u*u;
        p=float3(vent.x,-4.47+4.62*u,vent.y);
    }
    else
    {
        float3 box=float3(29,6.7,29);
        float3 drift=float3(.084*t+sin(seed.y*81+t)*.17,.193*t,t*.058);
        p=frac(seed+(drift-_Eye)/box+.5)*box+_Eye-box*.5;
    }
    float d=distance(_Eye,p);
    float size=lerp(.003+seed.x*seed.x*.013,.007+seed.y*seed.y*.031,kind);
    float alpha=smoothstep(.5,1.,d)*(1.-smoothstep(9.,14.,d))*smoothstep(.26,1.,-p.y)*_Dive.y;
    alpha*=seed.z>.79?saturate(_Wind.y*1.65):(kind>.5?.62:.49+.26*sin(1.26*t+seed.x*71));
    p+=size*(normalize(_Right)*a.wind.x+normalize(_Up)*a.wind.y);
    Mote o;o.pos=mul(_Film,float4(p,1));o.uv=float4(a.wind,alpha,kind);
    return o;
}
float4 moteFrag(Mote i):SV_Target
{
    float r=length(i.uv.xy);
    float glint=gaussian(length(i.uv.xy-float2(-.37,.48))*4.9);
    float crescent=gaussian((r-.79)*8.)*(.64+.32*i.uv.y);
    float bubble=.075+glint+.74*crescent;
    float a=lerp(gaussian(r*2.3),bubble,i.uv.w)*(1.-smoothstep(.84,1.,r));
    float3 hue=lerp(float3(.68,.95,.90),float3(.27,.65,.83),_Vista.x);
    return float4(hue+glint*i.uv.w*.49,saturate(a*i.uv.z));
}
#endif
