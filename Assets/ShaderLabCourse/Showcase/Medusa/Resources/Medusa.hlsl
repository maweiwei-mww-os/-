// Medusa / a procedural pelagic study. No geometry, textures, noise tables or history.
// In standalone D3D11 the only input is two float4 uniforms.
#ifdef MEDUSA_UNITY
float4 _Frame, _Pointer;
#else
cbuffer Frame : register(b0) { float4 _Frame; float4 _Pointer; };
#endif

static const float TAU_M = 6.28318530718;
float hash12(float2 p)
{
    float3 v = frac(p.xyx*float3(.1031,.11369,.13787));
    v += dot(v, v.yzx+19.19);
    return frac((v.x+v.y)*v.z);
}
float hash1(float x) { return hash12(float2(x,x+.721)); }
float2 spin(float2 p, float a)
{
    float s,c;
    sincos(a,s,c);
    return float2(p.x*c-p.y*s,p.x*s+p.y*c);
}
float noise2(float2 uv)
{
    float2 i = floor(uv);
    float2 f = frac(uv);
    f = f*f*(3.-2.*f);
    return lerp(lerp(hash12(i),hash12(i+float2(1,0)),f.x),
                lerp(hash12(i+float2(0,1)),hash12(i+1.),f.x),f.y);
}
float fb(float2 p)
{
    float n = noise2(p)*.56;
    p = float2(p.x*1.58+p.y*1.33,p.y*1.58-p.x*1.33)+11.5;
    n += noise2(p)*.28;
    p = float2(p.x*1.65+p.y*1.36,p.y*1.65-p.x*1.36)+21.7;
    return n+.16*noise2(p);
}
float sq(float a) { return a*a; }
float gauss(float x) { return exp2(-x*x); }
float bead(float x) { return abs(frac(x+.5)-.5); }

// Project shafts back to a moving patch on the sea surface.
float3 water(float2 p,float t)
{
    float2 l = p-float2(-.44,.635);
    float depth = .69-p.y;
    float k = l.x/(depth+.27);
    float skylight = exp2(-2.9*dot(l*float2(.78,1.14),l*float2(.78,1.14)));
    float3 col = lerp(float3(.006,.014,.066),float3(.006,.162,.218),saturate(p.y+.56));
    float haze = fb(p*3.7+float2(.016*t,0));
    col += float3(.012,.095,.153)*haze*(.45+.55*skylight);
    col += float3(.016,.285,.33)*skylight;
    float2 shaftUV = float2(k*5+.5*t*.12, .11*t+.3*p.y);
    float rays = fb(shaftUV);
    float thin = fb(shaftUV*4.83+float2(-.18*t,0));
    float power = smoothstep(.33,.93,.55*rays+.45*thin);
    col += float3(.095,.38,.42)*(.11+.93*skylight)*power;
    col *= .8+.37*rays;
    // Ripples foreshorten into the distance. Distort the sun's reflection.
    float2 q = float2((l.x+.24)/depth, 1./depth)*float2(2.85,3.25);
    q += float2(.13*t,.36*t);
    float r = fb(q*float2(.77,.86)+fb(q*1.1-.22*t)*2.9);
    float ripples = smoothstep(.095,.49,p.y)*skylight;
    float light = gauss((l.x+.07)/.35)*gauss((p.y-.54)/.17);
    col += ripples*float3(.16,.33,.32)*(r*r*2.-.44+gauss((r-.61)/.032)*.41);
    col += float3(.65,.65,.55)*light*max(.04, .16+1.5*(r-.37));
    return col;
}

float3 mote(float2 uv, float t, float frequency, float radius, float crisp, float seed)
{
    float2 v = uv*frequency+float2(seed+.15*t,-.23*t);
    v.x += .21*sin(.82*v.y+.45*t);
    float2 cell = floor(v);
    float h=hash12(cell+seed), h2=hash12(cell+14.31);
    float2 delta=frac(v)-.5+.72*(float2(h,h2)-.5);
    float d=length(delta);
    float size = radius*(.13+h2*h2);
    float r=d/max(size,.001);
    float f=gauss(r)*.86+gauss(r*.28)*.07+gauss((r-.88)*5.)*(1-crisp)*.24;
    float3 hue = lerp(float3(.30,.80,1),float3(1,.62,.30),smoothstep(.76,.93,h));
    return hue*f*(.54+.46*sin(3.6*h+8*h2+t*(.32+h)))*smoothstep(.22,.88,h);
}

struct Animal
{
    float time, pulse, phase, width, height, tilt, px, detail;
    float3 cold, hot, warm;
};

// In local space the viewer looks slightly up at the umbrella. Both roots
// of the ray/ellipsoid equation are shaded so the far lip shows through.
float3 mantle(float3 under,float2 p,Animal j,float face)
{
    float s=j.tilt, c=sqrt(1.-s*s);
    float2 axis = float2(j.width,j.height);
    float screenHeight = length(axis.yx*float2(c,s));
    float2 unit = p/float2(axis.x,screenHeight);
    float r2=dot(unit,unit);
    if (r2>1.07 || p.y < -.65) return under;
    float3 rd=float3(0,-s,c);
    float3 org=float3(p.x,c*p.y,s*p.y);
    float3 invR=rcp(axis.xyx);
    float3 nd=rd*invR;
    float a=dot(nd,nd);
    float rayMid=-dot(org*invR,nd)/a;
    float3 q=(org+rd*(rayMid+face*sqrt(max(.00001,(1.-r2)/a))))*invR;
    float theta=atan2(q.z,q.x+1e-6);
    float lat = saturate(q.y);
    float flutes = theta*16.+.53*sin(5.*lat-j.time);
    float edgeWave = (.010*cos(flutes)+.003*cos(2.*flutes)+.014*sin(5*theta+.6*j.time))*(1.-lat);
    float disc=1.-r2+edgeWave;
    float aa=max(.0015,j.px*1.55);
    float3 glow = j.cold*(.145*gauss(disc*11.)+.025*gauss(disc*4.));
    if(disc < -aa) return under+glow*smoothstep(-.30,.1,p.y);
    q = (org+rd*(rayMid+face*sqrt(max(.00001,disc/a))))*invR;
    float rimY= .019*cos(flutes)+.012*sin(theta*5.+j.time*.82)-.057;
    float h = q.y-rimY;
    if (h < -aa) return under + glow*smoothstep(-.04,.0,h);
    float exist = smoothstep(-aa,aa,disc)*smoothstep(-aa,aa,h);
    float3 normal=normalize(q*invR);
    float fres=1.-saturate(abs(dot(rd,normal)));
    float side = face<0?.51:1.;
    float pole = length(q.xz);
    float f = atan2(pole,q.y);
    // Branching radial canals and a pair of finer capillaries in each sector.
    float turn=theta/TAU_M*16.+.065*sin(5.*f+j.time*.71)+.025*sin(13*f-j.time);
    float b=bead(turn);
    float branch=abs(b-.26*smoothstep(.57,1.39,f));
    float softness = min(.125,aa*2./(.18+pole));
    float veins = gauss(b/(.023+softness))+.37*gauss(branch/(.021+softness))*smoothstep(.63,1.,f);
    veins *= smoothstep(.04,.31,pole);
    float lobes=.5+.5*cos(turn*TAU_M);
    float2 pattern=float2(turn*3.,f*20.);
    float fibre = fb(pattern*float2(1.,.76)+float2(0,-.39*j.time));
    float fleck = noise2(float2(theta*32.,f*26.)+.24*sin(f*17.));
    float surface = .45+.55*fibre;
    float flow = .5+.5*cos(13.*f+1.3*lobes-2.3*j.time);
    float band = gauss((h-.044)*41.)+.23*gauss((h-.13)*53.);
    float dotrow = gauss((h-.075)*78.)*gauss(bead(turn*4.)*6.5);
    float caustic = gauss((h-.24-.056*lobes)*36.)*.4;
    float highlight = pow(saturate(dot(normal,normalize(float3(-.62,.78,.15)))),12.);
    float flash = pow(saturate(dot(normal,normalize(float3(-.42,.64,.64)))),46.);
    float pearl = smoothstep(.76,.965,fleck)*smoothstep(.1,.45,pole);
    float halo=gauss((f-.67)*6.);
    float3 tissue=lerp(j.cold,j.hot,.25+.58*surface);
    float3 layer = tissue*(.046+.084*lobes+.083*fibre+.26*pow(fres,2.6));
    layer += j.cold*(.24*highlight+.13*halo*surface+.087*flow*surface);
    layer += j.hot*(.20*caustic+.26*veins*(.39+.6*flow)+.17*pearl);
    layer += lerp(j.cold,j.warm,.48)*(.18+.9*fibre)*band;
    layer += float3(.90,1.,1.)*(.52*pow(fres,8.)+.67*flash*surface+.68*dotrow+.28*pearl);
    layer += j.warm*(.56*gauss(h*86.)+.12*gauss(h*13.)+.21*halo*veins);
    float atten=1.-side*(.115+.19*fres+.24*lobes*surface);
    return lerp(under,under*atten+layer*side,exist)+glow*side;
}

// A travelling contraction moves from the bell to the tips with a delay.
float current(float d,float time,float ph)
{
    return -.123*d*d/(1.+.26*d)
      + .137*(sin(d*1.97-time*.71+ph)-sin(ph-time*.71))
      + .037*d*sin(d*2.4+ph*.65-time*1.15);
}

// Each filament originates at a specific point on the moving circumference.
// Reconstruct its centre at this scanline and integrate its subpixel coverage.
float3 streamers(float2 p, Animal j)
{
    float3 sum=0;
    float t=j.time;
    float s=j.tilt;
    int count=j.detail>.9?46:(j.detail>.4?25:13);
    float sharedDrift=current(max(0.,-p.y),t,j.phase);
    [loop] for(int i=0; i<count; i++)
    {
        float id=i+13.6*j.phase;
        float a=(i+.2)*TAU_M/count+.042*sin(.35*t);
        float ca,sa;
        sincos(a,sa,ca);
        float h=hash1(id), h2=hash1(id+37.);
        float y0=sa*j.width*s-.026;
        float d=y0-p.y;
        float l=.23+2.93*h*h+.34*h2;
        if(d<-.02 || d>l) continue;
        float lag = t-1.7*d;
        float radius = lerp(j.width, .80+.12*sin(.74*lag),smoothstep(0.,.68,d));
        float roots = ca*radius*(.99-.18*smoothstep(.05,.86,d));
        float x=roots+sharedDrift+(.05+.125*d)*sin(2.69*d+.54*a-.89*t)*saturate(2.*d);
        x += min(.33,d)*(.092*sin(d*8.5+a*8.-1.54*t)+.13*sin(5.7*d+a*5.+t));
        x += .17*d*(h2-.46);
        float gap=abs(p.x-x);
        if(gap>.084) continue;
        float spot=.44+.56*sq(cos(17*d+.32*t+id+sin(11*d+id)));
        float endfade=1.-smoothstep(.6*l,l,d);
        float width=(.00083+.0023*h2)*(.56+.61*endfade)*spot;
        float core = gauss(gap/(width+j.px*.69))*saturate(1.42*width/j.px);
        float aura = gauss(gap/(.008+width*2.1+j.px));
        float pearls=gauss(bead(9.*d-.47*t+h)*16.)*gauss(gap/(.005+j.px));
        float3 hue = lerp(j.cold,j.warm,smoothstep(.43,.89,h2));
        float strength=(.54+.36*sa)*(.72+.28*sin(5*d+id-t))*endfade;
        sum += (hue*(.86*core+.109*aura)+j.hot*(.15*core+.28*pearls))*strength;
    }
    return sum;
}

// Translucent oral arms. Each is a folded, twisting ribbon with a ruffled
// double edge, and a light-scattering canal running through its centre.
float3 arms(float2 p,Animal j)
{
    float d=.18-p.y;
    if (d<-.16 || d>3.1) return 0;
    float t=j.time;
    float3 col=0;
    float bend=current(max(0.,d-.19),t,j.phase);
    [loop] for(int i=0;i<5;i++)
    {
        float a=1.256637*i+.45*j.phase;
        float ph=a+.085*t;
        float len=1.36+1.4*hash1(i*3.13+j.phase);
        float along=saturate(d/len);
        if(d>=len) continue;
        float fall=(1.-smoothstep(.59,1.,along))*smoothstep(-.14,.12,d);
        float off=sin(a*3.7)*1.3;
        float twist=4.55*d-1.52*t+off+.47*sin(6.3*d-.68*t+ph);
        float amp=.132*(.52+.48*sq(sin(twist*.77)))*(.41+.59*fall);
        float centre=(.247+.067*d)*cos(ph+1.44*d-.21*t)+bend+.109*sin(twist*.72);
        centre+=.022*sin(10.*d-t*1.41+off);
        float u=p.x-centre;
        if(abs(u)>.32) continue;
        float ruffle=sin(17.*d+off+1.5*sin(7.*d-ph)-t*2.4+5.*u);
        float grain = fb(float2(23.*u,22.*d-2.3*t)+a);
        float whisk=sin(39*d-t*3.5+1.6*ruffle+8.*u+2.*grain);
        float w=amp*(.94+.168*ruffle+.082*whisk);
        float g=u+.014*ruffle+.006*whisk;
        float dist=abs(g)-w;
        float ridge = gauss(dist/(.008+j.px));
        float lip=gauss((dist+.018*ruffle-.015*whisk)/(.014+j.px))*.63;
        float membrane=1.-smoothstep(-.01,.016,dist);
        float silk=membrane*(.11+.44*sq(ruffle*.52+whisk*.48)+.71*grain*grain);
        float shaft=gauss((u+.014*ruffle)/(.021+j.px));
        float3 tone=lerp(j.cold,j.warm,.49+.48*cos(ph+twist*.65));
        float3 layer=tone*(.69*silk+.26*ridge+.16*lip+.185*shaft);
        layer+=j.hot*(.145*ridge+.15*lip+.052*shaft+.32*membrane*smoothstep(.6,.82,grain));
        col = col*(1.-.29*membrane*fall)+layer*fall*(.57+.3*cos(ph-.64*d));
    }
    return col;
}

float3 jelly(float3 under, float2 uv, float2 centre, float radius, float angle,
             float phase, float tone, float brightness, float detail, float t, float pixel)
{
    Animal j;
    j.phase=phase;
    j.time=t+phase;
    j.detail=detail;
    j.px=pixel/radius;
    float beat=t*(1.81+.27*sin(phase)) + 3.*phase;
    j.pulse=sq(.5+.5*sin(beat+.37*sin(beat)));
    j.width=1.035-.168*j.pulse;
    j.height=.761+.112*j.pulse;
    j.tilt=.33+.09*sin(phase+.73*t)+.07*(_Pointer.y-.5);
    j.cold=lerp(float3(.085,.63,1.),float3(.61,.19,.96),tone);
    j.hot=lerp(float3(.54,1.,.97),float3(1.,.62,.67),tone);
    j.warm=lerp(float3(1.,.31,.094),float3(1.,.24,.15),tone);
    centre += radius*float2(.085*sin(.54*t+phase),.149*sin(.58*t+phase)+.061*sin(beat-.73));
    float2 p=spin((uv-centre)/radius,angle+.075*sin(t*.51+phase));
    float halo=exp2(-1.46*dot(p,p));
    float3 glow=(.076*j.cold+.046*j.warm)*halo;
    if(p.y>1.13 || p.y< -3.87 || abs(p.x)>1.35+max(0.,-p.y)*.63) return under+glow*brightness;
    float3 col=under+glow;
    if (p.y>-.6 && abs(p.x)<1.1) col=mantle(col,p,j,-1.);
    float2 mid=(p-float2(0,.165))*float2(1.,1.83);
    float lens=length(mid);
    if(lens<1.13)
    {
        float a=atan2(mid.y,mid.x+1e-6)+t*.18+phase;
        float r=.32+.112*cos(4.*a)+.038*sin(7.*a+1.51*t);
        float ring=gauss((lens-r)*24.);
        float bloom=gauss((lens-r)*6.5);
        float3 ember=j.warm*(.34*ring+.21*bloom+.38*gauss(lens*2.45));
        float petals=gauss((lens-.48-.09*cos(8*a+sin(t)))*11.);
        col+=ember+j.hot*(.086*petals+.14*ring);
    }
    if(p.y<.54)
    {
        col+=streamers(p,j);
        col+=arms(p,j);
    }
    if(p.y>-.6 && abs(p.x)<1.1) col=mantle(col,p,j,1.);
    return lerp(under,col,brightness);
}

// Each row is a lens-space position / apparent radius / roll, followed by
// the phase offset, palette, transmission through water and detail level.
static const float4 Shoal[14] = {
    float4(.650,.221,.053,.25),float4(5.,.25,.285,.19),
    float4(-.251,.305,.038,-.52),float4(7.7,.14,.31,.24),
    float4(.506,-.092,.058,.19),float4(4.4,.56,.245,.30),
    float4(-.31,-.236,.066,-.31),float4(16.,.77,.35,.4),
    float4(-.555,.103,.144,-.47),float4(9.2,.82,.78,.6),
    float4(.687,-.19,.126,.54),float4(3.71,.13,.61,.58),
    float4(.103,.121,.305,-.225),float4(1.1,.12,1.,1.)
};

float4 PS(float4 pos:SV_Position):SV_Target
{
    float t=_Frame.z;
    float2 uv=pos.xy/_Frame.xy;
    #if !defined(MEDUSA_UNITY) || UNITY_UV_STARTS_AT_TOP
        uv.y=1.-uv.y;
    #endif
    float scale=max(_Frame.y,_Frame.x*.50);
    float2 p=(uv-.5)*_Frame.xy/scale;
    float px=1./scale;
    float2 mouse=_Pointer.xy-.5;
    float2 diff=p-mouse*_Frame.xy/scale;
    float r=length(diff);
    float force=_Pointer.z;
    float ripple=sin(46.*r-7.*t)*exp2(-r*7.)*force;
    p+=diff*ripple*.112;
    float3 col=water(p+mouse*.013,t);
    col+=mote(p,t,35.,.048,.75,67.)*.33;
    p+=mouse*.024;
    col+=mote(p+mouse*.019,t,18.,.031,.9,53.3)*.40;
    [loop] for(int id=0; id<7; id++)
    {
        float4 lens=Shoal[id*2], data=Shoal[id*2+1];
        col=jelly(col,p+mouse*(.32*lens.z),lens.xy,lens.z,lens.w,
                  data.x,data.y,data.z,data.w,t,px);
    }
    p+=mouse*.097;
    col+=mote(p+mouse*.082,t,9.,.021,.93,90.1)*.69;
    col+=mote(p+mouse*.13,t,4.31,.055,.26,23.)*.23;
    col+=float3(.074,.37,.48)*(.16+.84*sq(.5+.5*sin(46*r-t*7.)))*exp2(-r*7.)*force;
    col*=max(.56,1.-.225*dot(p,p));
    // Shoulder compression keeps the luminous filaments coloured.
    float3 excess=max(0.,col-.72);
    col=min(.72,col)+.28*(1.-exp(-excess/.28));
    col+=(hash12(pos.xy)-.5)/255.;
    #ifdef MEDUSA_UNITY
        #if !defined(UNITY_COLORSPACE_GAMMA)
            col=GammaToLinearSpace(max(0.,col));
        #endif
    #endif
    return float4(col,1);
}
