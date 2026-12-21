#ifndef TRADE_WIND_NIGHT_LIGHT
#define TRADE_WIND_NIGHT_LIGHT
// Polar curtains fold around the horizon in azimuth. Their upper parts
// trail the foot of each ray. Jitter in fibre spacing breaks up the comb.
float3 polarLight(float3 ray,float quality)
{
    float az=atan2(ray.x,ray.z+.00001);
    float height=ray.y;
    float clock=_Song.w*.16;
    float3 light=0;
    [unroll] for(int k=0;k<2;k++)
    {
        float u=az+.43*k-.21*height+.044*clock;
        float h=.315+.073*k+.159*sin(3.*u-1.3-.29*clock)+.065*sin(8.*u+.43*clock);
        float x=u+.016*sin(u*21.+clock)+.011*noise2(float2(u*51.-clock,3.));
        float v=height-h-.034*(noise2(float2(x*15.,clock))-.5);
        float envelope=smoothstep(-.053,.05,v)*exp2(-max(0.,v)*8.4);
        float seam=gaussian((v-.006)*41.);
        float fold=.33+.48*noise2(float2(x*32.+clock,2.))+.32*noise2(float2(x*10.-clock,1.));
        float thread=.68+.49*noise2(float2(x*271.-clock*2.,v*1.4));
        thread+=.13*cos(551.*x+.85*clock);
        float3 a=lerp(float3(.092,.913,.714),float3(.132,.514,.963),k);
        float3 b=lerp(float3(.402,.184,.879),float3(.859,.199,.647),k);
        float3 colour=lerp(a,b,smoothstep(.03,.23,v));
        light+=colour*fold*(.21*seam+envelope)*lerp(.93,thread,quality)*(.81-.36*k);
    }
    return light*(.71+.48*_Song.z)*smoothstep(.024,.2,height)*(1.-smoothstep(.64,.93,height));
}

float3 moonrise(float3 ray,float radius,float2 tangent)
{
    float y=ray.y;
    float3 sky=lerp(float3(.43,.32,.53),float3(.077,.102,.289),smoothstep(-.01,.35,y));
    sky=lerp(sky,float3(.016,.024,.105),smoothstep(.22,.72,y));
    float2 q=ray.xz/(1.+abs(y));
    float dust=fbm(q*9.);
    float nebula=gaussian((dot(ray,float3(.383,.831,-.31))-.127+.29*(dust-.5))*8.);
    sky+=nebula*dust*float3(.176,.09,.31);
    float grain=starPlate(q*128.,.85,.073)+starPlate(q*249.,.77,.078)*.62;
    float suns=starPlate(q*44.,.94,.035);
    sky+=float3(.73,.83,1.)*(grain+1.4*suns)*smoothstep(.052,.26,y);
    sky+=polarLight(ray,1.);
    // The moon is rendered in its own tangent frame. Fine and broad washes
    // share the same chart when the camera pans or a wave reflects the limb.
    float2 moon=tangent/.126;
    float r=radius/.126;
    float halo=exp2(-1.79*r);
    sky+=float3(1.,.692,.518)*(halo*1.65+.157*gaussian((r-1.)*8.));
    sky+=float3(.17,.21,.38)*gaussian((r-1.38)*23.)*.17;
    [branch] if(r<1.03)
    {
        float depth=sqrt(saturate(1.-dot(moon,moon)));
        float2 uv=moon*(1.22-.38*depth)+5.2;
        float pool=fbm(uv*2.95);
        float sea=smoothstep(.43,.69,pool)*(.43+.5*noise2(uv*19.))+.28*noise2(uv*47.);
        float3 maria=lerp(float3(1.17,1.094,.872),float3(.94,.761,.548),sea);
        maria-=float3(.057,.107,.118)*(1.-depth);
        maria+=.14*gaussian((r-.985)*48.);
        sky=lerp(sky,maria,1.-smoothstep(.989,1.007,r));
    }
    return sky;
}

float3 songWater(float3 c,float2 p,float3 ray,float crest,float wash,float chop,float grain,float span)
{
    float t=_Song.w;
    float2 delta=p-_Leap.xy;
    float active=0.,light=0.,honey=0.;
    [unroll] for(int k=0;k<5;k++)
    {
        float4 ring=_SongRings[k];
        float r=length(p-ring.xy);
        float wave=k<2?ring.z:4.5*(t-ring.z)+.65;
        float d=r-wave+.57*chop+.18*grain;
        float roll=gaussian(d*.65)+.66*gaussian((d+2.75)*1.36);
        float lace=gaussian(d*4.)+.47*gaussian((d+1.9)*7.);
        active+=ring.w*roll;
        light+=ring.w*lace;
        if(k>=2)honey+=ring.w*(gaussian(d*3.1)+.7*gaussian(r*.39)*gaussian(wave*.28));
    }
    float u=_Song.y-7.5;
    float2 upwelling=delta-float2(6.3*u,0.);
    float deep=gaussian(length(upwelling*float2(.076,.168)))*saturate((abs(u)-1.)*.6)*(1.-smoothstep(4.2,7.,abs(u)));
    float edge=1.-smoothstep(.44,2.1,span);
    float foam=(.11+1.53*wash+.27*active)*smoothstep(.31,.68,grain*.37+chop+.45);
    float sparks=smoothstep(.24,.46,grain)*smoothstep(.21,.46,chop);
    float tide=.19*active+light*.62+foam+.58*deep+smoothstep(.25,.81,crest)*(.08+.26*chop);
    float3 blue=float3(.035,.91,1.22);
    c+=blue*(tide*edge+.13*deep)+float3(.26,1.,.89)*sparks*(1.4*active+.55+deep)*edge;
    c+=float3(1.3,.56,.142)*honey*(.67+chop*.49);
    return c;
}
#endif
