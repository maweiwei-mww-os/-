#ifndef TRADEWIND_FORGE_WEATHER
#define TRADEWIND_FORGE_WEATHER

// Locations below are anchors on the two 1672 x 941 paintings. UVs already
// include the camera projection. The architecture is never resampled or warped.
float brassWave(float t)
{
    return .58+.21*sin(t)+.135*sin(t*2.67+.71)+.075*sin(t*5.1);
}

// A cluster of flames rooted at one bowl. Scale controls width and recession.
float3 brassFire(float2 p,float width,float t,float heat)
{
    p/=width;
    p.y=-p.y;
    float h=p.y;
    if(abs(p.x)>2.9 || h>4.6 || h< -1.6)return 0.;
    float flap=brassWave(7.7*t);
    float flash=.65+.60*flap+heat*.54;
    float roll=cloud(p*float2(3.7,1.45)-float2(.2*t,4.6*t));
    float edge=abs(p.x+h*(.14*sin(4.1*t-2.9*h)+.30*(roll-.5)));
    float cone=h/(flash+.78*roll);
    float fire=soft(edge*(2.05+1.6*max(h,0.)))*soft(cone*1.34);
    float burn=smoothstep(-.065,.065,h)*(fire*(.38+roll)*flash);
    float aura=soft(length(float2(p.x,h-.22))*.88);
    return float3(1.,.56,.135)*burn+float3(.38,.118,.022)*aura*(flap-.33+.42*heat);
}

// Glowing scale drifts past a cooler air layer. Each cell has its own phase,
// rest position and aerodynamic oscillation, with no statically painted trail.
float brassDust(float2 at,float t,float3 wind)
{
    float2 v=at*wind.z-wind.xy*t;
    float2 id=floor(v);
    float k=coin(id+.334);
    float wave=sin(1.81*t+36.*k);
    float2 q=frac(v)-.5+.45*(float2(k,coin(id+5.3))-.5);
    q.x+=.127*wave;
    q.x+=q.y*wind.x/max(.15,abs(wind.y));
    float spot=dot(q,q*float2(2900.,1320.));
    return step(.69,k)*(.59+.39*wave)*(exp2(-spot)+.13*exp2(-.125*spot));
}

// Ejected flecks trace gravitational arcs. Coordinates are in local forge
// scale, measured upwards from the source. Evaluate only near a hot vent.
float brassShower(float2 p,float t,float heat)
{
    float r=length(p);
    if(r>1.4 || p.y<-.1)return 0.;
    float a=0.;
    [loop] for(int i=0;i<9;i++)
    {
        float clock=t*1.42+i*.618;
        float age=frac(clock);
        float seed=coin(float2(i,floor(clock)));
        float2 speed=float2(1.67*(seed-.46),1.84+.98*frac(seed*8.67)+heat*.37);
        float2 d=p-age*(speed-float2(0.,2.86*age));
        float2 velocity=speed-float2(0.,5.72*age);
        d-=velocity*clamp(dot(velocity,d)/max(dot(velocity,velocity),.01),-.009,.009);
        float dd=dot(d,d);
        a+=(exp2(-dd*3200.)+.145*exp2(-dd*435.))*(1.-smoothstep(.47,.91,age));
    }
    return a*smoothstep(-.1,.02,p.y);
}

float3 volcanoColumn(float2 p,float3 rock,float t,float heat)
{
    // The rock's sloping lip occludes ash below the opening.
    float h=-p.y, foot=smoothstep(-5.,8.,h+.265*abs(p.x));
    if(foot<=0. || abs(p.x)>375.)return rock;
    float z=max(0.,h);
    float2 q=float2(p.x-.43*z,z);
    float2 uv=q/73.-float2(.063,.39)*t;
    float curl=cloud(uv+float2(0.,t*.13));
    float2 advect=uv+float2(.77,-.41)*(curl-.5);
    float bubbles=cloud(advect*2.81+float2(t*.16,0.));
    float grit=cloud(advect*6.13-float2(t*.12,t*.22));
    float f=.42*curl+.39*bubbles+.19*grit;
    float spread=42.+.64*z;
    float column=foot*soft((q.x+(f-.5)*69.)/spread);
    float dense=smoothstep(.27,.69,f)*column;
    float furnace=brassWave(t*6.24)+.52*heat;
    float3 smoke=lerp(float3(.047,.048,.059),float3(.37,.316,.282),smoothstep(.39,.78,f));
    smoke+=float3(.51,.116,.018)*soft(z/61.)*(.42+furnace);
    float3 colour=lerp(rock,smoke,.87*dense*smoothstep(18.,87.,z));
    float burst=soft(q.x/(17.+.22*z))*soft(z/(28.+46.*furnace));
    float jet=burst*foot*max(0.,.92+.41*furnace-1.13*f);
    colour+=float3(1.,.58,.17)*jet+float3(.43,.113,.014)*column*soft(z/121.)*(furnace-.34)*(.35+bubbles);
    colour+=float3(1.,.39,.052)*brassShower(float2(p.x,h)/(145.+63.*heat),t*.59,heat)*foot;
    return colour;
}

float3 VolcanicVale(float2 uv,float3 plate,float2 screen,float t,float heat)
{
    float2 p=float2(uv.x,1.-uv.y)*float2(1672.,941.);
    float3 c=plate;
    if(p.x<575. && p.y<250.)c=volcanoColumn(p-float2(195.,177.),c,t,heat);
    // Animate only hot mineral seams. The downhill coordinate reverses
    // direction at the river bend in the valley.
    if(p.x<1120. && p.y>171.)
    {
        float warm=smoothstep(.19,.51,plate.r-plate.b)*smoothstep(.4,.91,plate.r);
        float lower=step(562.,p.y);
        float path=p.y*.132+lerp(.032,-.053,lower)*p.x-4.73*t;
        float ripple=.52*sin(path+.87*sin(path*.34+t*.51))+.28*sin(path*2.8+t*.96+.17*p.x);
        float surge=.18+ripple*.46+.46*heat;
        c+=float3(.38,.43,.19)*warm*surge;
        if(p.x<470. && p.y>399. && p.y<843.)
        {
            float2 pit=(p-float2(289.,708.))*float2(.009,-.0059);
            float jet=cloud(p*.018+float2(.12,1.34)*t);
            float falloff=smoothstep(399.,511.,p.y)*(1.-smoothstep(710.,843.,p.y))
                *(1.-smoothstep(366.,470.,p.x));
            float glow=soft(length(pit))*(.11+jet+.43*heat)*falloff;
            c+=float3(.31,.122,.024)*glow*smoothstep(.17,.51,plate.r);
            c+=float3(1.,.58,.13)*brassShower(pit,t*.87,heat);
        }
    }
    if(p.x>1160. && p.y<540.)
    {
        float3 bowl=p.x<1353.?float3(1246.,444.,10.):
            (p.x<1471.?float3(1445.,273.,12.):float3(1509.,308.,18.));
        c+=brassFire(p-bowl.xy,bowl.z,t+bowl.z,heat);
    }
    float sparks=brassDust(screen,t,float3(.41,1.22,6.1));
    sparks+=.66*brassDust(uv*float2(3.56,2.),t,float3(.33,.91,13.3));
    return c+float3(1.,.415,.082)*sparks*(.86+.93*heat);
}

// The three chutes carry an advecting, streaked skin of gold. A quadratic
// path joins the upper spout to the catch basin without touching the walls.
float3 brassSpill(float2 p,float3 rock,float t,float heat)
{
    float h=p.y-406.;
    if(h< -5. || h>450. || p.x<283. || p.x>583.)return 0.;
    float slide=saturate(h/155.);
    float x=308.+71.*sqrt(max(0.,slide*(2.-slide)));
    float width=10.+4.*slide;
    if(h>157.){x=443.;width=8.;}
    if(h>252.){x=527.;width=12.;}
    if(h>386.){x=568.;width=8.;}
    float dist=(p.x-x)/width;
    float fade=soft(dist*.61);
    float warm=smoothstep(.22,.56,rock.r-rock.b*.8)*smoothstep(.39,.73,rock.r);
    float flow=h*.076-t*12.;
    float tongue=sin(flow+4.*dist)+.44*sin(1.59*flow+12.*dist);
    float core=soft(dist*1.62)*(.41+.16*tongue+.34*heat);
    float3 c=float3(.21,.17,.09)*(brassWave(t*6.)+.68*heat)*soft(dist*.26);
    c+=float3(.58,.62,.38)*(core+fade*(.19*tongue-.09));
    return c*warm;
}

float3 DwarvenVale(float2 uv,float3 plate,float2 screen,float t,float heat)
{
    float2 p=float2(uv.x,1.-uv.y)*float2(1672.,941.);
    float3 c=plate;
    if(p.x<615.)
    {
        c+=brassSpill(p,plate,t,heat);
        if(p.y>386.)
        {
            float2 catchment=(p-float2(382.,554.))*float2(.008,-.008);
            float haze=soft(length(catchment)*1.55);
            c+=float3(.64,.26,.036)*haze*(.14+.45*heat+.3*brassWave(t*11.));
            c+=float3(1.,.71,.28)*brassShower(catchment,t,heat);
        }
        else
        {
            // The hanging chains remain dark where they cross the flames.
            float occlusion=smoothstep(.1,.39,plate.r);
            float3 bowl=p.y<232.?float3(144.,151.,79.):float3(237.,321.,34.);
            c+=occlusion*brassFire(p-bowl.xy,bowl.z,t+bowl.z,heat);
        }
    }
    if(p.x>996. && p.y>360.)
    {
        float3 bowl=p.x<1107.?float3(1055.,670.,15.):float3(1160.,540.,14.);
        if(p.x>1215.)bowl=float3(1300.,518.,27.);
        if(p.x>1430.)bowl=float3(1572.,606.,29.);
        if(p.x>1622.)bowl=float3(1658.,637.,17.);
        c+=brassFire(p-bowl.xy,bowl.z,t+bowl.z,heat);
    }

    // Window shafts diverge with depth; two independent layers of suspended
    // dust drifting through them vary transmission without shifting masonry.
    float reach=(p.x-1172.+p.y*.88)/(147.+p.y*.21);
    float beam=soft(reach)*soft((p.y-188.)/461.);
    float shafts=0.;
    if(beam>.009)
    {
        float haze=cloud(uv*float2(8.1,6.6)-float2(.09,.027)*t);
        float gate=cloud(float2(reach*8.5+.25*sin(.43*t),t*.17));
        float ribs=.50+.23*sin(39.*reach+1.32*gate)+.23*sin(12.7*reach+2.*gate);
        shafts=beam*(.28+.79*haze)*(.22+.73*gate+.57*ribs);
        c+=float3(1.,.79,.43)*shafts*(.235+.24*heat);
    }
    float motes=brassDust(screen,t,float3(.21,.38,8.5));
    motes+=.72*brassDust(uv*float2(3.56,2.),t,float3(-.36,.66,14.));
    return c+float3(1.,.74,.36)*motes*(.41+.97*shafts+.87*heat);
}
#endif
