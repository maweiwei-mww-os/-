#ifndef TRADEWIND_ASH_MAGIC
#define TRADEWIND_ASH_MAGIC

// Follow the meanders in AshenPass, measured in local card coordinates.
// Closest distance and cumulative arc length give a continuous flow coordinate
// even on the almost horizontal stretches of the river.
void ashReach(float2 p,float2 a,float2 b,inout float run,inout float2 nearest)
{
    float2 v=b-a;
    float k=saturate(dot(p-a,v)/dot(v,v));
    float2 q=p-a-k*v;
    float d=dot(q,q);
    float len=length(v);
    if(d<nearest.x)nearest=float2(d,run+k*len);
    run+=len;
}

float3 ashRiver(float2 p,float t,float3 ink,float heat,float local)
{
    float run=0.;
    float2 channel=float2(8.,0.);
    ashReach(p,float2(.098,-.190),float2(.014,-.205),run,channel);
    ashReach(p,float2(.014,-.205),float2(.177,-.252),run,channel);
    ashReach(p,float2(.177,-.252),float2(.236,-.307),run,channel);
    ashReach(p,float2(.236,-.307),float2(.176,-.341),run,channel);
    ashReach(p,float2(.176,-.341),float2(.023,-.389),run,channel);
    ashReach(p,float2(.023,-.389),float2(-.038,-.455),run,channel);

    float depth=saturate(channel.y*1.58);
    float width=.014+.022*depth;
    float seam=exp2(-channel.x/(width*width));
    float hot=smoothstep(.19,.55,ink.r-ink.b)*smoothstep(.28,.82,ink.r);
    float bed=hot*(.17+.83*seam);
    float s=channel.y-.134*t;
    float skin=cloud(float2(24.*s,126.*channel.x+27.*p.y));
    float surge=.5+.5*sin(41.*s+skin*4.8);
    float fissure=soft((skin-.59)*8.);
    // Cool crust passes in front of the luminous interior. A second, broader
    // pulse carries orange bounce light onto the neighbouring rock.
    float dark=smoothstep(.44,.83,skin)*(.81-.62*surge);
    float3 c=ink*(1.-bed*dark*(.69-.34*heat));
    float strength=.17+.64*surge+.39*fissure+heat*.71+local*.56;
    c+=bed*strength*float3(.54,.49,.16);
    c+=exp2(-channel.x*113.)*(.065+.14*surge+.19*heat+.23*local)*float3(1.,.31,.046);
    return c;
}

// Analytic ballistic jets. Different lifetimes produce a spray of sparks
// bending under gravity, their short trails aligned with instantaneous speed.
float3 ashVent(float2 p,float t,float heat,float local)
{
    float power=.28+.58*heat+.47*local;
    float duration=.98+.09*sin(t*1.24);
    float glow=soft(length(p*float2(10.,19.)));
    float3 fire=glow*float3(1.,.28,.028)*(.21+.49*power);
    if(p.y<-.018 || p.y>.46 || abs(p.x)>.34)return fire;
    float jets=0.;
    [loop] for(int j=0;j<11;j++)
    {
        float moment=t*(1.05+.052*j)+j*.618034;
        float age=frac(moment);
        float seed=coin(float2(floor(moment),j+7.98));
        float2 impulse=float2((seed-.51)*.68,.44+.31*frac(seed*7.45)+.52*power)*duration;
        float2 d=p-age*(impulse-float2(0.,1.24*age));
        float2 speed=impulse-float2(0.,2.48*age);
        float tail=clamp(-dot(speed,d)/max(.004,dot(speed,speed)),0.,.068);
        d+=speed*tail;
        float radius=.0022+.0017*seed-.019*tail;
        float dist=dot(d,d);
        jets+=(exp2(-dist/(radius*radius))+.21*exp2(-dist*5900.))*(1.-12.8*tail);
    }
    return fire+float3(1.,.56,.13)*jets*smoothstep(-.012,.009,p.y)*(.86+.7*power);
}

// Lightning wanders only between strikes. The warm cloud interior moves
// continuously and diffuse illumination outlives each filament.
float3 ashStorm(float2 p,float t,float heat,float2 cursor,float wake,float3 ink)
{
    float2 drift=p*float2(4.2,7.3)+t*float2(.24,-.118);
    float curl=cloud(drift*.83-.095*t);
    float billow=cloud(drift+float2(.76,-1.1)*curl);
    float fringe=cloud(drift*2.63+billow*1.32+t*.123);
    float smoke=.59*billow+.41*fringe;
    float sky=smoothstep(.016,.204,p.y)*(1.-smoothstep(.29,.51,abs(p.x)));
    float fog=soft((p.y-.02+.109*p.x)*6.4)*smoothstep(.043,.38,ink.r);
    float3 colour=ink*(1.+sky*(smoke-.51)*.69);
    colour+=float3(.18,.204,.23)*fog*smoke*smoke;
    float sun=soft(length((p-float2(-.416,.727))*float2(3.65,6.)));
    colour+=sun*(.31+.29*heat)*float3(1.,.55,.17)*smoke;

    float cycle=t*.176+.079;
    float strike=floor(cycle);
    float phase=frac(cycle);
    float pulse=soft((phase-.37)*31.)+.32*soft((phase-.424)*48.);
    float active=saturate(.90*pulse+.75*heat+.29*wake);
    float2 base=lerp(float2(.29,.078),clamp(cursor,float2(-.44,-.26),float2(.444,.52)),wake);
    float sway=lerp(sin(strike*4.36+.55),sin(t*.87+.55),saturate(wake+heat));
    float2 top=float2(base.x*.47+.135*sway,.721);
    float age=saturate((p.y-base.y)/(top.y-base.y));
    float span=smoothstep(base.y-.018,base.y+.016,p.y)*(1.-smoothstep(.60,.762,p.y));
    if(active>.005 && span>.001)
    {
        float live=saturate(wake+heat);
        float seed=.37*t;
        float height=p.y*31.+t*2.95;
        float stepID=floor(height);
        float zig=lerp(coin(float2(stepID,5.3)),coin(float2(stepID+1.,5.3)),frac(height))-.5;
        float jitter=sin(231.*p.y+seed+t*7.)*.004+sin(533.*p.y+seed-t*9.)*.002;
        float lineX=lerp(base.x,top.x,age)+sin(PI*age)*((.064+live*.02)*zig+.031*sin(16.*p.y+seed)+jitter);
        float dist=p.x-lineX;
        float fork=dist-.46*max(0.,.47-p.y)+.014*sin(39.*p.y);
        float branch=soft(fork*580.)*soft((p.y-.368)*10.);
        float core=soft(dist*457.)+.39*branch+.14*soft(dist*63.);
        colour+=span*active*float3(1.,.822,.57)*(core+.16*soft(dist*10.));
    }
    colour+=sky*active*float3(.38,.31,.24)*soft(length(p-top)*3.6)*smoke;
    return colour;
}

float3 AshMagic(float2 p,float t,float heat,float3 ink,float2 cursor,float wake)
{
    float local=wake*soft(length(p-cursor)*5.9);
    float3 c=ink;
    if(p.y>-.27)c=ashStorm(p,t,heat,cursor,wake,c);
    if(p.y<-.085)
    {
        float blend=smoothstep(-.50,-.43,p.y)*(1.-smoothstep(-.193,-.085,p.y));
        c=lerp(c,ashRiver(p,t,c,heat,local),blend);
    }
    float2 vent=float2(.221,-.304);
    float2 vent2=float2(.004,-.412);
    float2 f=clamp(cursor,float2(-.44,-.28),float2(.44,.51));
    c+=ashVent(p-vent,t,heat,wake*soft(length(f-vent)*4.));
    c+=.68*ashVent((p-vent2)*1.33,t+.88,heat,wake*soft(length(f-vent2)*4.));
    c+=float3(1.,.405,.053)*local*(.125+.48*soft(length(p-cursor)*29.));
    return c;
}
#endif
