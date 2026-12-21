#ifndef TRADE_SONG_WHALE
#define TRADE_SONG_WHALE

struct WhaleVertex
{
    float3 p:POSITION;
    float3 n:NORMAL;
    float4 paint:TEXCOORD0;
};
struct WhalePoint
{
    float4 pos:SV_POSITION;
    float3 world:TEXCOORD0;
    float3 normal:TEXCOORD1;
    float3 local:TEXCOORD2;
    float4 paint:TEXCOORD3;
};

// Flexion is evaluated once per vertex for each view of the animal. Rotations
// accumulate around the joints so the flukes keep their chord through the kick.
WhalePoint whaleVert(WhaleVertex a)
{
    WhalePoint o;
    float t=_Song.y-7.5;
    float3 p=a.p,n=a.n;
    float u=a.paint.z,side=a.paint.y;
    float beat=1.53*t;
    if(a.paint.x==1.)
    {
        float swing=.23*sin(.84*t-1.8*u+.53*side)-.085;
        // Counter the roll near the apex. The inner foil opens first.
        swing+=(.32-.22*side)*gaussian((t+.4-.33*u)*.74);
        float roll=side*swing*smoothstep(0.,.56,u);
        float2 hinge=float2(-1.2,side*2.8);
        p.yz=turn(p.yz-hinge,roll)+hinge;
        n.yz=turn(n.yz,roll);
    }
    else
    {
        float down=smoothstep(1.,10.,-a.p.x)*(-.07+.23*sin(beat-.25));
        float pitch=down+smoothstep(7.,13.7,-a.p.x)*(.05+.27*sin(beat-1.33));
        float kick=smoothstep(10.6,14.,-a.p.x)*(.23+.39*sin(beat-2.64));
        p.xy=turn(p.xy+float2(12.9,0.),-kick)-float2(12.9,0.);
        p.xy=turn(p.xy+float2(7.4,0.),down-pitch)-float2(7.4,0.);
        p.xy=turn(p.xy+float2(2.,0.),-down)-float2(2.,0.);
        n.xy=turn(n.xy,-pitch-kick);
        float bank=.15*sin(.78*t-1.12)*smoothstep(3.,12.,-a.p.x);
        p.yz=turn(p.yz,bank);
        n.yz=turn(n.yz,bank);
    }
    o.local=a.p;
    o.paint=a.paint;
    o.world=mul(unity_ObjectToWorld,float4(p,1.)).xyz;
    o.normal=mul((float3x3)unity_ObjectToWorld,n);
    o.pos=mul(_Film,float4(o.world,1.));
    return o;
}
WhalePoint whaleMirror(WhaleVertex a)
{
    WhalePoint o=whaleVert(a);
    o.pos=mul(_Film,float4(o.world*float3(1,-1,1),1.));
    return o;
}
Stroke whaleSun(WhaleVertex a)
{
    Stroke o=(Stroke)0;
    o.pos=mul(_LightFilm,float4(whaleVert(a).world,1.));
    return o;
}

float whaleStars(float2 uv,float aa,float phase)
{
    float2 cell=floor(uv);
    float4 seed=tex2Dlod(_GrainTex,float4((cell+.5)/256.,0.,0.));
    float2 p=frac(uv)-.5+.57*(seed.xy-.5);
    float d=length(p);
    float pulse=.65+.35*sin(phase+seed.y*32.);
    float size=.044+.098*seed.z*seed.z;
    aa=min(.35,max(.017,aa*.43));
    float pin=1.-smoothstep(size-aa,size+aa,d);
    pin+=.33*exp2(-36.*d*d);
    return pin*pulse*smoothstep(.48,.82,seed.w);
}

float3 whalePaint(WhalePoint i,float3 eye)
{
    float3 v=normalize(eye-i.world);
    float3 n=normalize(i.normal+1.e-6);
    n=dot(v,n)<0.?-n:n;
    float rim=1.-saturate(dot(n,v));
    float light=dot(n,_Sun);
    float key=smoothstep(-.3,.85,light);
    float mat=i.paint.x,u=i.paint.z,y=i.paint.w;
    float3 p=i.local;
    float x=p.x;
    float2 st=float2(p.x,p.y+.42*abs(p.z));
    float scale=clamp(length(fwidth(st)),.008,.7);
    float t=_Song.w;
    float strength=.54+.46*saturate(_Song.z);
    float3 amber=float3(1.34,.78,.26);
    float3 frost=float3(.14,1.07,1.34);
    float3 glow=0.;
    float grain=noise2(st*float2(1.7,3.8))-.5;
    float3 c=lerp(float3(.045,.068,.22),float3(.071,.32,.55),.2+.71*key+.09*grain);
    float2 salt=st*1.18;
    float flecks=whaleStars(salt,scale,2.8*t);
    if(mat<.5)
    {
        float head=smoothstep(6.6,11.8,x);
        float jaw=.025+.046*head;
        float chin=lerp(-.49-.081*cos(.71*x),jaw-.074,head);
        float belly=1.-smoothstep(chin-.024,chin+.014,y+.019*grain);
        float3 pearl=lerp(float3(.43,.68,.81),float3(1.,.93,.77),saturate(.13+key*.79+head*.34));
        float grooves=asin(clamp(y,-.999,.999))*(40.-.042*(x-6.)*(x-6.))+.77*head;
        float fold=sin(grooves);
        float ridge=smoothstep(.47,.97,fold);
        float narrow=smoothstep(.71,.98,-fold);
        float ventral=1.-smoothstep(.97,1.,abs(y));
        float throat=smoothstep(-3.,4.,x)*(1.-smoothstep(13.3,15.,x));
        float pleats=ventral*throat*(1.-smoothstep(1.8,3.6,fwidth(grooves)));
        pearl*=1.-pleats*(.238*narrow+.108*cos(grooves)+.063);
        pearl+=pleats*(.086*ridge+.025*sin(grooves*2.2));
        pearl+=float3(.041,.018,0.)*throat;
        c=lerp(c,pearl,belly);
        float seam=1.-smoothstep(.017,.046,abs(y-jaw));
        c=lerp(c,float3(.023,.031,.095),seam*smoothstep(7.3,8.2,x));
        float ribbon=.258+.177*sin(.51*x+.68)+.068*sin(.91*x);
        float spread=smoothstep(-13.,-5.,x)*(1.-smoothstep(3.,8.,x));
        float dy=(y-ribbon)*3.31;
        float pulse=.5+.5*cos(.72*x+2.3*t);
        float lineA=gaussian(dy/(.034+.027*pulse+scale*.36));
        float lineB=gaussian((dy-.52*spread*(.55+.45*cos(x*.72)))/(.029+scale*.32));
        float tide=gaussian((dy+.61*spread*(.53+.47*cos(.54*x)))/(.071+scale*.41));
        float stream=smoothstep(-13.6,-10.,x)*(1.-smoothstep(5.,7.6,x));
        glow+=stream*(amber*(lineA+.49*lineB+.17*gaussian(dy*4.))+
              frost*(.13*gaussian(dy+.26)+.52*tide));
        float milky=smoothstep(-.36,.36,y)*(1.-.69*head);
        glow+=milky*frost*(.98*flecks+.44*whaleStars(st*3.66,scale*3.,1.81*t));
        // Three unequal, four-pointed stars along the animal's lateral line.
        [unroll] for(int k=0;k<3;k++)
        {
            float2 d=abs(float2(x-(k==0?-7.85:k==1?-2.55:2.2),dy));
            float r=(k==1?1.:.62)*(.89+.11*sin(2.2*t+k));
            float spark=gaussian((sqrt(d.x)+sqrt(d.y))*(2.66/r));
            glow+=amber*(2.2*spark+.36*gaussian(length(d)*3.6/r));
        }
    }
    else if(mat<3.5)
    {
        float blade=mat<1.5?1.:0.;
        float border=abs(y);
        float pearl=smoothstep(.52,.89,u+.23*grain)*.7;
        c+=float3(.037,.104,.126)*border;
        c=lerp(c,float3(.53,.79,.84),pearl);
        float band=gaussian((border-.29-.17*sin(15.*u))*16.);
        glow+=frost*(.64*flecks+.24*band);
        glow+=amber*(.77*gaussian(border*7.2)+.33*band*blade);
    }
    else if(mat<4.5)
    {
        // Curved lids partly cover the amber iris. The pupil looks towards
        // the water as the whale returns, with a reflected sliver of moon.
        float2 uv=float2(cos(PI*u),y*sin(PI*u));
        float opening=saturate(1.-1.21*uv.x*uv.x);
        float top=.51*opening+.02;
        float lower=-.64*opening+.02;
        float lid=min(top-uv.y,uv.y-lower);
        float2 gaze=float2(.074+.061*sin(.9*t),.09-.20*smoothstep(7.5,10.,_Song.y));
        float2 d=(uv-gaze)*float2(1.55,1.);
        float r=length(d);
        float iris=smoothstep(.4,.51,r)*(1.-smoothstep(.72,.79,r));
        float wet=gaussian(length(d-float2(.19,.16))*6.1)+.61*gaussian(length(d+float2(.19,.077))*11.);
        float openEye=smoothstep(-.014,.067,lid);
        c=lerp(c,float3(.014,.027,.086),smoothstep(-.16,-.038,lid));
        glow=amber*iris*openEye*(.40+.63*saturate(.45-d.y));
        glow+=openEye*(wet*1.65+float3(.045,.12,.19)*gaussian((d.y-.25)*5.));
        glow+=opening*(float3(.092,.33,.46)*gaussian((uv.y-top-.19)*11.)
                     +float3(.58,.38,.16)*gaussian((uv.y-lower+.12)*12.));
        rim*=.23;
    }
    else
    {
        float underside=step(5.5,mat);
        float sheen=.5+.5*n.y;
        c=lerp(float3(.102,.35,.59),float3(.54,.77,.83),underside);
        c+=float3(.21,.25,.21)*sheen;
        glow+=float3(.16,.21,.20)*sheen*sheen;
        rim*=.34;
    }
    c*=.76+.24*key+.06*grain;
    float3 edge=lerp(float3(.07,.49,.77),float3(.77,.9,.82),key);
    c+=edge*(.61*rim*rim+.31*smoothstep(.61,.79,rim));
    c+=.18*smoothstep(.76,.86,light)*float3(.72,.93,1.);
    c+=glow*strength;
    c+=frost*.41*(1.-smoothstep(.0,1.08,abs(i.world.y)));
    return c;
}

float4 whaleFrag(WhalePoint i):SV_Target
{
    return float4(whalePaint(i,_Eye),distance(_Eye,i.world));
}
float4 whaleGlass(WhalePoint i):SV_Target
{
    clip(i.world.y+.13);
    return float4(saturate(whalePaint(i,_Eye*float3(1.,-1.,1.))),1.);
}
#endif
