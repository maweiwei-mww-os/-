#ifndef TRADEWIND_VALE_WEATHER
#define TRADEWIND_VALE_WEATHER

// A drifting light owns one cell. Its path stays away from cell boundaries,
// so its halo never jumps when the lattice scrolls.
float forestLights(float2 p,float t,float focus)
{
    p+=float2(.24*sin(p.y*1.33+.47*t),.23*cos(p.x*.88-.42*t));
    p.y-=.18*t;
    float2 id=floor(p);
    float s=coin(id+71.37);
    float2 d=frac(p)-.5-.24*sin(float2(2.2,1.7)*s*18.+float2(.53,-.71)*t);
    float r=length(d);
    float pulse=.5+.5*sin(22.*s+1.83*t);
    return step(.37,s)*(.14+.86*pulse*pulse)*(soft(r*focus)+.17*soft(11.*r));
}

float3 forestWater(float2 uv,float3 plate,float t,float heat)
{
    float x=uv.x,y=uv.y;
    // The cascades flow down and left. Streaks move only over the bright
    // blue foam channel of the print, preserving the rocks and the trees.
    if(x>.61 && y>.225 && y<.84)
    {
        float top=.789-1.18*(.965-x);
        float foam=smoothstep(.21,.55,plate.b)*smoothstep(.025,.15,plate.b-plate.r);
        foam*=smoothstep(.228,.254,y)*(1.-smoothstep(top,top+.058,y));
        float2 st=float2((x-.105*y)*263.,y*16.+t*5.7);
        float sheet=cloud(st)+.55*cloud(st*float2(2.7,.51)+float2(.08*t,1.41*t));
        plate+=foam*(sheet-.6)*float3(.30,.38,.46)*(.84+.37*heat);
    }
    if(y<.252 && x>.095 && x<.943)
    {
        float pool=(1.-smoothstep(.232,.247,y))*smoothstep(.031,.125,y);
        pool*=smoothstep(.09,.29,x)*(1.-smoothstep(.835,.94,x));
        float ripple=cloud(float2(x*52.-t*1.1,y*264.+t*3.25));
        float dx=x-.802+.037*sin(y*136.+t)+.04*(ripple-.5);
        float silver=soft(dx*19.)+.57*soft((x-.245+.063*ripple)*29.);
        float radius=length(float2((x-.796)*1.78,(y-.239)*3.46));
        float wave=soft((frac(radius*13.-t*1.42)-.50)*6.);
        float glints=smoothstep(.49,.87,ripple)*(.20+silver);
        plate+=pool*float3(.40,.85,.97)*(.82+heat)*
            (glints*.48+(.081+.141*heat)*wave*soft(radius*2.03));
    }
    return plate;
}

float3 ElvenVale(float2 uv,float3 plate,float2 screen,float t,float heat)
{
    float3 c=forestWater(uv,plate,t,heat);
    float2 fromMoon=(uv-float2(.898,.924))*float2(1.778,1.);
    float radius=length(fromMoon);
    float2 air=uv*float2(7.,16.)+float2(t*.24,-t*.08);
    float drift=cloud(air)+.46*cloud(air*1.91-float2(t*.28,t*.11));
    float shafts=(fromMoon.x-.85*fromMoon.y)/max(.34,1.23-uv.y);
    float veins=cloud(float2(shafts*12.+.21*t,.16*t));
    float light=soft(radius*6.8)*(.39+.11*drift+heat*.58);
    light+=soft(shafts*1.95)*veins*veins*(.265+.40*heat);
    float mist=soft((uv.y-.343-.035*sin(13.*uv.x))*8.);
    float spray=soft(length((uv-float2(.819,.304))*float2(8.1,13.6)));
    light+=smoothstep(.42,1.32,drift)*(.23*mist+.31*spray);
    c=lerp(c,float3(.56,.872,1.),saturate(light)*.72);
    // Lanternlight and warm fireflies remain distinct from the cold moonbeams.
    float amber=smoothstep(.05,.35,plate.r-plate.b)*(1.-smoothstep(.21,.32,uv.x));
    c+=amber*float3(.177,.093,.035)*(.71+.29*sin(5.1*t+23.*uv.y)+heat);
    float pollen=forestLights(screen*6.9,t,54.);
    float fireflies=forestLights(screen*3.6+5.3,t*1.62,37.);
    c+=(float3(.48,.95,.85)*pollen+float3(1.,.86,.39)*fireflies)*
        (.94+.78*heat)*(1.-smoothstep(.58,.97,uv.y));
    return c;
}

// A moving lattice aligned with the prevailing wind. Foreshortened flakes
// become broad, out-of-focus streaks near the observer.
float winterFlurry(float2 p,float t,float density,float blur)
{
    float2 st=float2(.82*p.x-.572*p.y,.572*p.x+.82*p.y)*density;
    st.x-=t;
    st.y+=.26*sin(.51*st.x+t*.83);
    float2 id=floor(st);
    float seed=coin(id+3.174);
    float2 d=frac(st)-.50-.58*(float2(coin(id+34.92),coin(id-9.21))-.5);
    float len=lerp(23.,10.,seed);
    float spot=dot(d*float2(len,blur),d*float2(len,blur));
    return exp2(-spot)*(.32+.68*seed)*step(.26,seed);
}

float3 MortalVale(float2 uv,float3 plate,float2 screen,float t,float heat)
{
    float gust=.58+.42*sin(t*1.37+.53*sin(t*2.1));
    float travel=t-.18*cos(t*1.37);
    float2 wind=uv*float2(5.1,14.)+float2(-.49,.097)*travel;
    float billow=cloud(wind)+.48*cloud(wind*2.21+float2(-t*.17,t*.063));
    float ridge=.315+.61*abs(uv.x-.47)+.048*sin(uv.x*16.);
    float spindrift=soft((uv.y-ridge)*8.)+.63*soft((uv.y-.174)*8.2);
    float veil=spindrift*smoothstep(.31,1.30,billow)*(.30+.17*gust);
    float3 c=lerp(plate,float3(.76,.856,.98),saturate(veil));
    // Sunlight punches through breaks in the moving cloud cover.
    float2 sun=(uv-float2(.037,.894))*float2(1.78,1.);
    float dist=length(sun);
    float fan=(sun.x+.98*sun.y)/max(.28,dist);
    float shafts=cloud(float2(13.*fan+.16*t,t*.12));
    float breaks=smoothstep(.26,1.19,billow);
    float warmth=soft(dist*3.65)*(.23+.66*heat);
    warmth+=soft(fan*1.66)*soft(dist*1.28)*(.13+.69*heat)*(.22+shafts*shafts)*(.61+breaks);
    c+=float3(1.,.719,.36)*warmth*(1.-.72*c);
    float snow=winterFlurry(screen,travel*2.01,24.,36.)*.57;
    snow+=winterFlurry(screen+7.54,travel*3.11,11.,28.)*.79;
    snow+=winterFlurry(screen-23.41,travel*3.68,4.67,18.)*.62;
    return lerp(c,float3(.95,.984,1.),saturate(snow*(.82+.36*gust)));
}
#endif
