#ifndef TRADE_WIND_WEATHER
#define TRADE_WIND_WEATHER
// Layer floor, reciprocal thickness, coverage bias, depth-limited view.
float4 _CloudBand, _CloudMotion, _CloudMap;
sampler2D _CloudView, _CloudShade;
float3 cloudKey(){return normalize(lerp(_Disk.xyz,_Sun,.51));}
float cloudOcclusion(float3 p)
{
    float3 key=cloudKey();
    float2 uv=(p.xz-p.y*key.xz/max(.15,key.y)-_CloudMap.xy)*_CloudMap.z+.5;
    float2 border=abs(uv-.5);
    float visible=1.-smoothstep(.42,.5,max(border.x,border.y));
    return visible*(1.-tex2Dlod(_CloudShade,float4(uv,0,0)).r);
}
float3 cloudOver(float3 sky,float2 uv)
{
    float4 clouds=tex2Dlod(_CloudView,float4(uv,0,0));
    return clouds.rgb+sky*clouds.a;
}
// Heights, distance and cloud parallax use the same world units as the boat.
// Preserve the colours of the horizon across the atmosphere, islands and ocean.
float3 marineMist(float3 dir)
{
    float glimmer=saturate(dot(dir.xz,normalize(_Disk.xz)));
    float3 sunlit=lerp(float3(.49,.728,.798),float3(.931,.81,.647),glimmer*glimmer);
    float3 horizon=lerp(sunlit,lerp(float3(.579,.36,.489),float3(1.,.603,.284),glimmer),_Wind.w);
    horizon=lerp(horizon,float3(.118,.281,.421)+float3(.082,.075,.074)*glimmer,_Vista.x);
    float3 cold=lerp(float3(.321,.502,.593),float3(.095,.175,.279),_Vista.x);
    cold+=float3(.19,.045,.027)*_Wind.w*glimmer;
    horizon=lerp(horizon,cold,saturate(.93*_Squall.x+.18*_Squall.y));
    float3 pearl=lerp(float3(.779,.857,.86),float3(.203,.319,.424),_Vista.x);
    return lerp(horizon,pearl,_Squall.z*(.79-.48*_Squall.x))+float3(.069,.078,.118)*_Squall.w;
}
float3 distantWater(float3 ray)
{
    float3 colour=marineMist(ray);
    float sea=smoothstep(.04,.48,-ray.y)*smoothstep(71.,158.,_Eye.y);
    float3 basin=lerp(float3(.07,.32,.456),float3(.462,.23,.279),_Wind.w);
    return lerp(colour,basin*(1.-.74*_Vista.x),sea*(1.-.63*_Squall.z));
}
float seaVeil(float depth,float y)
{
    float density=.023*_Squall.z*(1.-.66*smoothstep(2.,67.,y))+.006*_Squall.y+.0015*_Squall.x;
    return 1.-(1.-smoothstep(165.,555.,depth))*exp2(-max(depth-22.,0.)*density);
}

// Two heights of cloud drift independently. The stereographic dome has no
// azimuth seam. Limiting the wind offset prevents a heading change from
// teleporting the clouds as the elapsed game time grows.
float2 tradeCirrus(float3 ray)
{
    return ray.xz*(3.3/(.78+max(0.,ray.y)))+_Eye.xz*.00134-_Wind.x*float2(.032,.012)-.057*_Breeze.xy;
}
float2 tradeShelf(float3 ray)
{
    return ray.xz*(2.92/(.71+max(0.,ray.y)))+_Eye.xz*.00317-_Wind.x*float2(.081,.033)-.056*_Breeze.xy;
}

// The water sees a filtered approximation of the same sky. Direct glints
// are evaluated separately by the wave shader.
float3 cloudLight(float3 ray)
{
    float h=saturate(ray.y);
    float3 zenith=lerp(float3(.114,.538,.788),float3(.325,.212,.53),_Wind.w);
    float3 white=lerp(float3(1.,.948,.756),float3(.968,.542,.279),_Wind.w);
    float3 skyColour=0.;
    [branch] if(_CloudBand.y>0. && _CloudBand.w<.5)
    {
        // Reproject reflected directions through the same lens. Beyond its
        // border, blend to diffuse skylight instead of clamping the image.
        float d=max(.001,dot(ray,_Forward));
        float2 proj=float2(dot(ray,_Right)/dot(_Right,_Right),dot(ray,_Up)/dot(_Up,_Up))/d;
        float2 uv=.5+.5*proj;
        float margin=1.-smoothstep(.76,.998,max(abs(proj.x),abs(proj.y)));
        zenith=lerp(zenith,float3(.047,.097,.198),_Vista.x);
        zenith=lerp(zenith,float3(.227,.319,.455)*(1.-.63*_Vista.x),_Squall.x);
        float3 blue=lerp(marineMist(ray),zenith,smoothstep(.004,.43,h));
        float3 reflected=cloudOver(blue,saturate(uv));
        skyColour=lerp(lerp(blue,white,.14*(1.-_Vista.x)),reflected,margin);
    }
    else
    {
        float body=noise2(tradeCirrus(ray)*float2(1.03,1.89)+float2(42.,24.));
        zenith=lerp(zenith,white,smoothstep(.49,.85,body)*.67);
        zenith=lerp(zenith,float3(.05,.089,.235)+.104*body,_Vista.x);
        float3 storm=lerp(float3(.118,.189,.325),float3(.356,.488,.583),noise2(tradeShelf(ray)));
        storm*=1.-.56*_Vista.x;
        zenith=lerp(zenith,storm,_Squall.x)+float3(.11,.149,.209)*_Squall.w;
        skyColour=lerp(marineMist(ray),zenith,smoothstep(.004,.43,h));
    }
    return skyColour;
}

float3 weatheredPigment(float3 c,float3 p,float3 n,float rim,float depth)
{
    // Project a moving cloud mask along the key light. Broad penumbrae move
    // over whole rooftops; the small bright patches stay attached to wet rock.
    float2 ground=(p.xz-_Sun.xz*p.y/max(.2,_Sun.y))*.0117-_Wind.x*float2(.081,.033)-.43*_Breeze.xy;
    float cover=smoothstep(.36,.63,.71*noise2(ground)+.29*noise2(ground*2.8));
    if(_CloudBand.y>0.)cover=cloudOcclusion(p);
    float shade=(.123+.196*_Squall.x)*cover*(1.-.46*_Vista.x);
    float under=(_OnShore<-.5?.49:1.);
    c*=1.-under*(shade+.42*_Squall.x*float3(1.,.71,.35));
    c+=float3(.022,.048,.077)*_Squall.x;
    if(_OnShore>.5 && _OnShore<2.5 && p.y<3.)
    {
        // Uneven salt line, stained by wave run-up. Light bounced off the
        // chop reaches the undersides of archways as well as harbour piers.
        float face=p.x*.47+p.z*.71;
        float surge=.43+.47*_Squall.x+.18*sin(_Wind.x*1.55+face);
        float salt=p.y-surge-.52*noise2(p.xz*1.21);
        float moss=1.-smoothstep(.05,.44,salt);
        float glint=noise2(float2(face*4.2-_Wind.x,p.y*5.42+_Wind.x*1.5));
        c=lerp(c,c*float3(.51,.74,.77)+float3(.008,.054,.054),moss);
        c+=float3(.067,.054,.034)*gaussian((salt-.28)*9.);
        c+=float3(.049,.135,.132)*smoothstep(.38,.72,glint)*(1.-smoothstep(.45,2.95,p.y))*(1.-.77*_Squall.x);
    }
    [branch] if(_Squall.y>.004)
    {
        float2 wetUV=p.xz*.981+p.y*.17;
        float film=noise2(wetUV);
        float windward=saturate(-dot(n.xz,_Breeze.xy));
        float catchSky=saturate(n.y*.67+.17+rim*rim*.55+.12*windward);
        float glimmer=smoothstep(.41,.71,film)*smoothstep(.48,.69,catchSky);
        float streak=noise2(float2(dot(p.xz,float2(7.2,11.9)),p.y*.73+_Wind.x*2.41));
        float runs=smoothstep(.68,.84,streak)*windward*(1.-smoothstep(26.,95.,depth));
        c*=1.-(.128+.077*windward)*_Squall.y;
        c+=float3(.126,.195,.253)*(glimmer+.75*runs)*_Squall.y*(1.-.42*_Vista.x);
    }
    [branch] if(_Squall.w>.001)
    {
        float sn,cs;
        sincos(_Breeze.w,sn,cs);
        float lash=saturate(dot(n,float3(cs,.58,sn))+.37);
        c+=float3(.224,.281,.404)*_Squall.w*(.17+.62*lash+.49*rim*rim);
    }
    float veil=seaVeil(depth,p.y);
    float air=.56*smoothstep(35.,319.,depth);
    float3 dir=(p-_Eye)/max(.001,depth);
    float fog=lerp(air,1.,veil);
    float3 airLight=marineMist(dir);
    if(_CloudBand.y>0.)
    {
        float clear=1.-max(_Squall.x,_Squall.z);
        float back=smoothstep(114.,269.,depth)*clear*(1.-_Vista.x);
        float3 blue=lerp(float3(.229,.483,.645),float3(.453,.242,.394),_Wind.w);
        airLight=lerp(airLight,blue,back*(.44+.26*saturate(p.y*.015)));
        fog*=1.-.27*clear;
    }
    return lerp(c,airLight,fog*under);
}

// Piecewise-linear noise keeps the branches angular, with the same seed for
// the entire flash. The incoming envelope controls brightness only.
float boltNoise(float s,float seed)
{
    // Bilinear sampling along one row preserves the hard turns at cell centres.
    return tex2Dlod(_GrainTex,float4((float2(s,seed)+.5)/256.,0.,0.)).r-.5;
}
float boltPath(float y,float seed)
{
    return .196*(y-.18)+.072*boltNoise(y*24.,seed)
          +.029*boltNoise(y*83.,seed+37.)+.009*boltNoise(y*271.,seed+71.);
}
float3 forkedArc(float3 sky,float x,float y,float baseHeight)
{
    float seed=floor(_Breeze.w*51.);
    float d=abs(x-boltPath(y,seed));
    float fork=boltPath(.191,seed)-(.191-y)*.68+.047*boltNoise((y-.191)*32.,seed+15.)
              +.017*boltNoise((y-.191)*124.,seed+41.);
    fork-=.047*boltNoise(0.,seed+15.)+.017*boltNoise(0.,seed+41.);
    float branchDist=abs(x-fork);
    float farFork=boltPath(.15,seed)+.66*(.15-y)+.034*(boltNoise((y-.15)*49.,seed+5.)-boltNoise(0.,seed+5.));
    float branch=exp2(-branchDist*857.)*smoothstep(.067,.149,y)*(1.-step(.191,y))
               +exp2(-abs(x-farFork)*1210.)*smoothstep(.029,.121,y)*(1.-step(.15,y));
    float bridge=exp2(-d*697.)+branch*.72;
    float radiance=exp2(-d*114.);
    float shroud=1.-smoothstep(baseHeight+.047,baseHeight+.278,y);
    float3 stroke=bridge*float3(1.55,1.52,1.32)+radiance*float3(.196,.3,.61);
    float2 q=float2(x*1.24,y-baseHeight-.079);
    float canopy=exp2(-dot(q,q)*22.)*exp2(-d*2.1);
    sky+=_Squall.w*(stroke*shroud+canopy*float3(.295,.318,.444));
    return sky;
}

float3 weatherDome(float3 sky,float3 ray)
{
    float y=ray.y;
    float3 horizon=marineMist(ray);
    float nearHorizon=1.-smoothstep(.003,.16,y);
    sky=lerp(sky,horizon,.49*nearHorizon);
    float storm=_Squall.x, rain=_Squall.y;
    [branch] if(storm+rain+_Squall.w>.001)
    {
        float2 q=tradeShelf(ray);
        float upwind=saturate(.5-.5*dot(_Breeze.xy,ray.xz));
        float body=noise2(q);
        float coarse=noise2(q*2.18+float2(3.,19.));
        float fray=noise2(q*7.93+float2(7.,41.));
        float bank=body*.57+coarse*.31+fray*.12;
        // A windward gust front, with a dark rolling lip and lit lower rim.
        float baseHeight=.236-.122*storm+.076*(1.-upwind)+.18*(.45-bank)+.017*(fray-.5);
        float y0=y-baseHeight;
        float shelf=smoothstep(-.009,.007,y0);
        float occupancy=smoothstep(.21,.46,bank+.43*storm+.34*upwind-.57);
        float3 front=lerp(float3(.137,.197,.339),float3(.308,.391,.517),body);
        front+=float3(.06,.097,.117)*smoothstep(.54,.59,coarse+.19*fray);
        float curl=y0+.059*coarse-.029*fray;
        front*=1.-.29*smoothstep(.018,.028,curl)*(1.-smoothstep(.051,.066,curl));
        float lining=(1.-smoothstep(.005,.021,y0))*(.43+.57*coarse);
        front+=lerp(float3(.278,.339,.295),float3(.539,.287,.096),_Wind.w)*lining;
        front+=float3(.114,.049,.061)*_Wind.w;
        front*=1.-_Vista.x*.58;
        float overcast=saturate(storm*.81+rain*.32);
        if(_CloudBand.y<=0.)
        {
            sky=lerp(sky,lerp(horizon,front,smoothstep(.06,.39,y)),overcast*.74);
            sky=lerp(sky,front,shelf*occupancy*smoothstep(.012,.71,overcast));
        }
        else sky=lerp(sky,front,overcast*.24);
        // Distant curtains of rain stream from the bottom of the bank.
        float2 streakUV=ray.xz/max(.25,length(ray.xz))+y*.27*_Breeze.xy;
        float streak=noise2(streakUV*26.-_Wind.x*.137);
        float shafts=smoothstep(.26,.79,streak)*occupancy*(1.-shelf)*rain;
        sky=lerp(sky,front,shafts*smoothstep(-.05,.092,y)*.68);
        [branch] if(_Squall.w>.001)
        {
            float sn,cs;
            sincos(_Breeze.w,sn,cs);
            float facing=dot(ray.xz,float2(cs,sn));
            [branch] if(facing>.72 && y<.79)
                sky=forkedArc(sky,dot(ray.xz,float2(-sn,cs)),y,baseHeight);
        }
    }
    float milk=_Squall.z*(1.-smoothstep(-.02,.66,y));
    return lerp(sky,horizon,milk*.86);
}
#endif
