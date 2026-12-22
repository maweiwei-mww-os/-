#ifndef TRADE_WIND_COASTAL_ROCK
#define TRADE_WIND_COASTAL_ROCK
// Smooth 3-D value noise from two slices of the existing grain atlas.
// No tangent seams between a sheer rock face, its ledges and the beach.
float coastField(float3 p)
{
    float k=floor(p.y),f=frac(p.y);
    float2 st=p.xz+float2(37.,17.)*k;
    return lerp(noise2(st),noise2(st+float2(37.,17.)),f*f*(3.-2.*f));
}
float3 coastalFinish(float3 color,Stroke i,float3 n,float depth)
{
    float3 p=i.p;
    float nearWeight=1.-smoothstep(105.,299.,depth);
    float daylight=1.-_Vista.x;
    float exposure=saturate(dot(n,_Sun)*.67+.45);
    float3 sunTint=lerp(float3(.42,.55,.76),lerp(float3(.72,.83,.91),float3(1.16,1.05,.86),exposure),daylight);
    float3 q=p+float3(173.,41.,111.);
    float wash=coastField(q*.103);
    float ridge=coastField(q*float3(.311,.183,.275)+wash*1.98);
    float chips=.5,grain=.5;
    [branch] if(nearWeight>.001)
    {
        chips=coastField(q*float3(.88,1.18,.78)+.94*ridge);
        grain=coastField(q*float3(2.7,3.15,2.9)+.81*chips);
    }
    float chipsMix=(chips-.5)*nearWeight;
    float grainMix=(grain-.5)*nearWeight;
    if(i.kind<-.455)
    {
        float crown=smoothstep(.36,.69,.6*ridge+.4*wash+.33*chipsMix+.42*grainMix+.18*n.y);
        return color*(.71+.37*crown+.26*chipsMix+.30*grainMix)
                +daylight*float3(.083,.078,.014)*crown*exposure;
    }

    // Discontinuous, folded sediment. Fine fissures break up at the edge of
    // the band instead of cutting a single repeating contour around an island.
    float3 tilted=float3(p.x+.46*p.z,p.y-.27*p.x+.09*p.z,p.z-.23*p.x);
    float strata=coastField(tilted*float3(.092,.83,.11)+1.43*wash+.26*ridge+.15*chipsMix);
    float crack=1.-smoothstep(.027,.111,abs(strata-.43)+.035*grainMix);
    crack*=smoothstep(.34,.67,ridge+.22*chipsMix)*nearWeight;
    float fracture=coastField(q*float3(.83,.14,.67)+.51*wash+.18*chipsMix);
    float fissure=smoothstep(.65,.89,fracture+.14*grainMix)*smoothstep(.18,.73,wash);
    float deposits=smoothstep(.49,.81,.57*strata+.43*ridge+.22*chipsMix);
    float face=.84+.19*ridge+.16*(strata-.5)+.21*chipsMix+.14*grainMix-.31*crack-.29*fissure;
    float3 stone=color*face;
    float ridgeLight=smoothstep(4.,48.,p.y)*(.32+.68*exposure)*daylight;
    stone+=float3(.124,.094,.054)*ridgeLight*smoothstep(.23,.68,.58*wash+.42*ridge);
    stone+=daylight*sunTint*float3(.132,.117,.093)*deposits;
    stone*=1.-.25*smoothstep(.12,.65,-n.y);

    // Lower, damp pockets support a different palette from exposed ridges.
    // Keep the basalt and the old red sandstone outcrops recognisable.
    float waterline=p.y+.93*chipsMix-1.51*ridge;
    if(i.kind>-.438)
    {
        float flora=.48*wash+.31*ridge+.21*fracture+.41*chipsMix+.34*grainMix;
        float pockets=smoothstep(.57,.71,flora+.37*(n.y-.53));
        float turf=smoothstep(.69,.85,n.y+.31*(flora-.5));
        float growth=max(pockets,turf)*smoothstep(1.,5.,waterline);
        float3 forest=lerp(float3(.071,.216,.176),float3(.39,.54,.231),
            saturate(.26+.4*n.y+.24*exposure+.37*chipsMix+.32*grainMix-.32*wash));
        forest*=sunTint*(.89+.32*chipsMix+.29*grainMix+.11*ridge)*(.57+.43*daylight);
        stone=lerp(stone,forest,.91*growth);
        float salt=smoothstep(.64,.86,ridge+.47*chipsMix)*smoothstep(.4,.8,fracture+.21*grainMix);
        stone+=float3(.081,.105,.061)*salt*daylight;
    }
    if(abs(i.kind+.43)<.002)
    {
        float snowline=p.y+15.*ridge+9.*chipsMix+17.*n.y-6.*fracture;
        float frost=smoothstep(57.,68.,snowline)*smoothstep(-.08,.57,n.y+.36*wash+.45*chipsMix);
        float3 ice=lerp(float3(.52,.67,.83),float3(1.,.98,.91),exposure)*(.29+.71*daylight);
        stone=lerp(stone,ice*(.95+.088*grainMix-.16*crack),frost);
    }
    float tide=1.-smoothstep(.47,2.94,waterline+.16*sin(_Wind.x*1.81+p.z));
    return lerp(stone,stone*float3(.51,.66,.77)+float3(.006,.023,.025),.77*tide);
}
#endif
