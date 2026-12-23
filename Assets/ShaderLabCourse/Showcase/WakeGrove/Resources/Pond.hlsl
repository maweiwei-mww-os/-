#include "Blossoms.hlsl"

// Perspective-compressed ring waves. Each packet has a leading crest, trailing
// oscillations and a signed slope used to displace the reflected scene.
float2 ringPacket(float2 delta,float age,float speed,float scale)
{
    float dist=length(delta*float2(1.77778,3.5));
    float q=dist-speed*age;
    float envelope=g(q*13.)*saturate(age*8.)*exp2(-age*1.74);
    float phase=q*119.;
    return float2(sin(phase),sq(saturate(cos(phase))))*envelope*scale;
}

float3 pondAt(float2 uv,float level,float t,float2 seed,float awake)
{
    float depth=max(0.,level-uv.y);
    float z=saturate(depth*6.);
    float2 p=float2(uv.x,(uv.y-level)*5.9);
    float2 wind=float2(.47,-.49)*t;
    float swell=waveNoise(p*float2(21.,16.)+wind);
    float waves=turbulence(p*float2(51.,47.)+wind*2.1+1.76*swell);
    float chop=waveNoise(p*float2(93.,86.)-wind*3.7+.57*swell);
    float rough=(waves-.5)+.38*(chop-.5);
    float2 rings=0.;
    if(_Pulse.z>=0.)
    {
        float2 impact=float2(_Pulse.x,min(_Pulse.y,level-.021));
        rings+=ringPacket(uv-impact,_Pulse.z,.565,1.5);
        rings+=ringPacket(uv-impact,max(0.,_Pulse.z-.14),.456,.81);
    }
    float nearWater=1.-smoothstep(.025,.176,seed.y-level);
    float2 contact=uv-float2(seed.x,min(seed.y,level-.013));
    rings+=ringPacket(contact,frac(t*.84)*1.19,.39,nearWater*.97);
    float2 spray=float2(.781,.182);
    float2 atFalls=(spray-.5-viewShift()*float2(.01,.009))*(_Look.z/.965)+.5;
    rings+=ringPacket(uv-atFalls,frac(.56*t)*1.78,.247,.47);
    float2 distort=float2(.033*rough,.124*rough+.035*rings.x+.01*(swell-.5));
    float2 mirror=float2(uv.x,level+depth*2.92)+distort*(.24+.86*z);
    mirror.y=max(level+.003,mirror.y);
    float3 reflection=_WorldTex.SampleLevel(sampler_WorldTex,mirror,0).rgb;
    float3 body=lerp(float3(.004,.041,.072),float3(.002,.008,.023),z);
    body*=.24+.76*awake;
    float3 color=reflection*float3(.39,.55,.79)*(.89-.32*z)+body;
    float twinkle=smoothstep(.09,.39,rough);
    float path=g((uv.x-.626+rough*.08)*10.);
    float glitter=.73*path+.16*g((uv.x-.789)*17.);
    color+=float3(.13,.37,.46)*glitter*(.21+twinkle*1.8)*(.18+awake*_Look.w);
    float lineLight=g((uv.x-seed.x+distort.x)*29.)*(.064+.78*twinkle)*(.28+.72*awake);
    color+=float3(.06,.83,1.04)*lineLight*(.67+nearWater);
    color+=float3(.18,.68,.75)*rings.y*(.06+1.23*chop);
    color+=float3(.11,.43,.52)*g(depth*339.)*(.28+awake*.55)*(.32+swell);
    return color;
}

// Short ballistic arcs fan out from a low contact. The streaks shorten at the
// turning point of each flight and disappear as soon as the droplet lands.
float3 splash(float2 uv,float level)
{
    float age=_Pulse.z;
    if(age<0. || age>.76 || _Pulse.y>level+.067 || abs(uv.x-_Pulse.x)>.24 || uv.y>level+.21) return 0.;
    float2 impact=float2(_Pulse.x,min(_Pulse.y,level-.012));
    float3 color=0.;
    [loop] for(int k=0;k<24;k++)
    {
        float r=rnd(float2(k,3.762));
        float dt=age-.07*r;
        if(dt<=0.) continue;
        float side=(k&1)?1.:-1.;
        float2 v=float2((.10+.62*r)*side,.26+.73*rnd(float2(k,9.319)));
        float2 offset=dt*(v-float2(0.,1.56*dt));
        if(offset.y<=0.) continue;
        float2 delta=(uv-impact)*AR-offset;
        float2 velocity=v-float2(0.,3.12*dt);
        float2 h=normalize(velocity);
        float2 chip=float2(dot(h,delta)/(1.+1.75*length(velocity)),dot(float2(-h.y,h.x),delta));
        float d2=norm2(chip)*lerp(850000.,169000.,r);
        color+=float3(.39,1.48,1.56)*(exp2(-d2)+.07*exp2(-.061*d2))*smoothstep(0.,.028,offset.y);
    }
    return color;
}

float4 GrovePond(Screen i):SV_Target
{
    float2 uv=i.uv;
    float4 scene=_WorldTex.SampleLevel(sampler_WorldTex,uv,0);
    float level=waterLevel();
    float t=_Frame.z;
    float2 seed=seedAt(t);
    float a=awakening();
    if(uv.y<level+.007)
    {
        float3 pool=pondAt(uv,level,t,seed,a);
        pool+=lightSeed(uv,seed,t,a);
        float mask=(1.-smoothstep(level-.005,level+.007,uv.y))*(1.-scene.a);
        scene.rgb=lerp(scene.rgb,pool,mask);
    }
    scene.rgb+=splash(uv,level);
    return float4(scene.rgb,1.);
}

float4 GroveExtract(Screen i):SV_Target
{
    float3 sum=0.;
    [unroll] for(int j=0;j<4;j++)
    {
        float2 off=(float2(j&1,j>>1)-.5)/_Frame.xy;
        float3 c=_WaterTex.SampleLevel(sampler_WaterTex,i.uv+off,0).rgb;
        float brightness=max(c.r,max(c.g,c.b));
        sum+=min(c,5.)*smoothstep(.26,1.05,brightness);
    }
    return float4(sum*.25,1.);
}

float4 GroveSoft(Screen i):SV_Target
{
    float3 sum=0.;
    float2 dir=float2(1.,0.);
    [loop] for(int k=0;k<37;k++)
    {
        float2 offset=(.22+.47*k)*dir/_Frame.xy;
        sum+=_GlowTex.SampleLevel(sampler_GlowTex,i.uv+offset,0).rgb;
        dir=float2(-.73736888*dir.x-.67549029*dir.y,.67549029*dir.x-.73736888*dir.y);
    }
    return float4(sum/37.,1.);
}

float4 GroveGrade(Screen i):SV_Target
{
    float2 uv=i.uv;
    float2 focus=frondUV(uv);
    float3 c=_WaterTex.SampleLevel(sampler_WaterTex,uv,0).rgb;
    float3 bloom=_SoftTex.SampleLevel(sampler_SoftTex,uv,0).rgb;
    float3 veil=0.;
    [unroll] for(int k=0;k<12;k++)
    {
        float2 off=circleAt(k*2.4)*(k*2.91)/_Frame.xy;
        veil+=_SoftTex.SampleLevel(sampler_SoftTex,uv+off,0).rgb;
    }
    c+=.26*bloom+veil*.019;
    // Near leaves are slightly outside the focal plane.
    float4 leaves=_FrondsTex.SampleLevel(sampler_FrondsTex,focus,1.62);
    float3 leafColor=paint(leaves.rgb)*float3(.21,.38,.52)*(.27+.73*awakening());
    float backlight=1.-_FrondsTex.SampleLevel(sampler_FrondsTex,focus+float2(-.002,.003),1.59).a;
    leafColor+=float3(.013,.056,.077)*backlight*awakening();
    c=lerp(c,leafColor,leaves.a);
    c+=.13*veil/12.;
    float edge=dot(uv-.5,uv-.5);
    c*=1.056-1.16*edge;
    c+=float3(.0018,.0024,.0068);
    c=saturate((c*(2.51*c+.03))/(c*(2.43*c+.59)+.14));
    float3 display=pow(c,1./2.2);
    display+=.018*(rnd(i.clipPos.xy)-.5);
    #if !defined(UNITY_COLORSPACE_GAMMA)
        display=GammaToLinearSpace(display);
    #endif
    return float4(saturate(display),1.);
}
