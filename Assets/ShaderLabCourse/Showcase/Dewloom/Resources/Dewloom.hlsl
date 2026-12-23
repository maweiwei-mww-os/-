// Dewloom. The camera, flower and veins all share one mathematical space.
// Z points up. The ray starts on the focal plane, so negative depths are legal.
#ifdef DEW_UNITY
float4 _Frame, _Pointer;
#else
cbuffer Frame : register(b0) { float4 _Frame; float4 _Pointer; };
#endif

static const float turnD=6.28318530718;
static const float3 sunD=float3(-.661,.576,.48);

float sqD(float v){return v*v;}
float bell(float v){return exp2(-v*v);}
float2 polar(float theta)
{
    float s,c;
    sincos(theta,s,c);
    return float2(c,s);
}
float rnd(float2 p)
{
    float3 a=frac(p.xyx*float3(.1031,.0973,.1099));
    a+=dot(a,a.zxy+31.32);
    return frac((a.x+a.y)*a.z);
}
float valueD(float2 p)
{
    float2 f=frac(p), k=floor(p);
    f=f*f*(3.-2.*f);
    return lerp(lerp(rnd(k),rnd(k+float2(1,0)),f.x),
                lerp(rnd(k+float2(0,1)),rnd(k+1.),f.x),f.y);
}
float mist(float2 p)
{
    float2x2 m=float2x2(1.61,-1.28,1.28,1.61);
    return .57*valueD(p)+.28*valueD(mul(m,p))+.15*valueD(mul(m,mul(m,p)));
}

// A staggered canopy, lit from the opening above the left edge.
float bokeh(float2 p,float scale,float key,float t)
{
    float2 q=p*scale+key, cell=floor(q);
    float a=rnd(cell+key), b=rnd(cell+3.16);
    float2 u=frac(q)-.5-.54*(float2(a,b)-.5);
    u+=.04*polar(t*.46+b*17.);
    float r=length(u*float2(1.,.94))/(.054+.102*b);
    float2 edge=abs(frac(q)-.5);
    float fade=1.-smoothstep(.37,.5,max(edge.x,edge.y));
    return fade*smoothstep(.38,.99,rnd(cell-3.6))*(.59+.41*sin(t*.83+a*62.))*
        (.53*(1.-smoothstep(.45,1.32,r))+.24*bell((r-.9)*4.)+.23*bell(r*.56));
}
float3 orchard(float2 p,float t,float2 look)
{
    p+=look*.25;
    float2 w=p+float2(.97,-.82);
    float sun=exp2(-dot(w,w)*.84);
    float n=mist(p*1.38+float2(.03*t,1.7));
    float recess=mist(float2(p.x*.8+1.1*valueD(p*.85),p.y)*float2(3.7,1.22)+10.);
    float glow=bokeh(p,1.47,8.8,t)+.92*bokeh(p+look*.08,3.5,20.,t);
    glow+=.68*bokeh(p+look*.13,6.4,13.,t);
    float3 cool=lerp(float3(.016,.038,.087),float3(.065,.41,.39),sqD(n));
    float3 warm=lerp(float3(.045,.148,.20),float3(.48,.71,.53),n);
    float3 c=lerp(cool,warm,sun*.91)*(.30+.91*recess);
    c+=float3(.44,.35,.13)*sun*sun*(.18+.75*recess)*(.52+.48*n);
    c+=glow*lerp(float3(.15,.44,.44),float3(.84,.79,.42),sun)*(.4+recess);
    return c*(.55+.45*smoothstep(-1.4,.33,p.y));
}

struct PetalHit
{
    float t, next, tier, seed;
    float3 n;
    float2 xy;                 // tangent-plane coordinates
    float2 param;              // signed transverse position, fraction of length
    float edge;
};

// Intersect z = ax*x^2 + ay*y*(y-L) + twist*x*y + cant*x.
// A whole curved petal takes one quadratic, including its far sheet.
void castPetal(float3 ro,float3 rd,int id,float time,float shut,float wave,inout PetalHit hit)
{
    // 12 outer, 10 middle, 8 upright, 6 at the heart
    bool green=id>=36;
    float layer=green?-1.:(id<12?0.:(id<22?1.:(id<30?2.:3.)));
    float k=id, f=layer/3.;
    float a=rnd(float2(k,41.)), b=rnd(float2(32.8,k)), c=rnd(float2(k,3.51));
    float angle=turnD*k/(green?7.:12.-2.*layer)+layer*1.116+.14*(a-.5);
    float2 radial=polar(angle);
    float wind=sin(1.06*time+angle*2.+a)+.46*sin(time*.58-angle*3.);
    float fold=smoothstep(.11*(1.-f),.87+.13*(1.-f),shut);
    float beta=.094+.886*f+(b-.5)*.24+wind*.047;
    beta=lerp(beta,1.696-.108*f+.044*(a-.5),fold)-.118*wave*(1.-.41*f);
    if(green)beta=lerp(-.144+wind*.04,1.307+.132*a,fold);
    float2 sc=polar(beta);
    float3 across=float3(-radial.y,radial.x,0);
    float3 along=float3(radial*sc.x,sc.y);
    float3 up=float3(-radial*sc.y,sc.x);
    float L=(green?1.24:lerp(1.35,.57,f))*(.94+.142*c);
    float W=(green?.189:.362-.047*layer)*(.94+.132*b);
    float3 base=float3(radial*(.071+.157*fold*(1.-.62*f)),-.066+.062*layer);
    if(green)base=float3(radial*.068,-.163);
    float3 q=ro-base;
    float3 o=float3(dot(q,across),dot(q,along),dot(q,up));
    float3 d=float3(dot(rd,across),dot(rd,along),dot(rd,up));
    float ax=(.20+.18*c)/W;
    float ay=lerp(-.138+.46*f+.22*(a-.5),.64/L,fold);
    if(green)ay=lerp(.05,1.19/L,fold);
    float twist=(.62*(b-.5)+.069*wind)/L;
    float cant=(.176+.23*(c-.5))*(1.-.73*fold);
    float A=ax*d.x*d.x+ay*d.y*d.y+twist*d.x*d.y;
    float B=ax*d.x*o.x+ay*d.y*(o.y-.5*L)+.5*(twist*(d.x*o.y+d.y*o.x)+cant*d.x-d.z);
    float C=ax*o.x*o.x+ay*o.y*(o.y-L)+twist*o.x*o.y+cant*o.x-o.z;
    float delta=B*B-A*C;
    if(delta<0.)return;
    // Stable quadratic formula. Use the product of roots for the second one.
    float h=-B-(B<0.?-1.:1.)*sqrt(delta);
    float2 roots=float2(abs(A)>1.e-7?h/A:30.,abs(h)>1.e-7?C/h:30.);
    [unroll] for(int side=0;side<2;side++)
    {
        float z=roots[side];
        if(abs(z)>2.5 || z>=hit.next)continue;
        float2 pt=o.xy+d.xy*z;
        float v=pt.y/L;
        if(v<0. || v>1. || abs(pt.x)>W*1.2)continue;
        float profile=sqrt(saturate(4.*v*(1.-v)))*(.56+.96*v*(1.-v)+.20*v);
        profile*=1.-.55*smoothstep(.63,1.01,v);
        float rib=pt.x/W;
        float lineX=rib-.096*sin(turnD*v+3.*c)*v;
        float serration=.017*sin(31.*v+9.*rib+b*11.)+.009*sin(74.*v-13.*rib+c*13.);
        float width=profile*(1.+serration);
        if(abs(lineX)>width)continue;
        if(z<hit.t)
        {
            hit.next=hit.t;
            hit.t=z;
            hit.xy=pt;
            hit.param=float2(lineX/max(.0001,width),v);
            hit.tier=f;
            hit.seed=b;
            hit.edge=min((width-abs(lineX))*W,L*(1.-v));
            float dx=2.*ax*pt.x+twist*pt.y+cant;
            float dy=ay*(2.*pt.y-L)+twist*pt.x;
            hit.n=normalize(up-across*dx-along*dy);
        }
        else hit.next=z;
    }
}

// Refraction, the dark upper meniscus and the lower caustic of a water lens.
float3 dewLens(float3 under,float2 pt,float seed,float freq,float pix,float3 eye,float3 normal)
{
    float2 grid=pt*freq+seed*81.7;
    float2 id=floor(grid);
    float a=rnd(id+2.2),b=rnd(id+6.2);
    float radius=.074+.232*pow(a,4.);
    if(b<.68 || radius<.52*freq*pix)return under;
    float2 q=(frac(grid)-.5+.32*(float2(b,rnd(id+9.81))-.5))/radius;
    float r2=dot(q,q);
    if(r2>2.75)return under;
    float r=sqrt(r2);
    float2 lightDir=polar(turnD*seed+.73*eye.x+.44*normal.x);
    float2 p=float2(dot(q,lightDir),dot(q,float2(-lightDir.y,lightDir.x)));
    float glint=bell(length(p-float2(.48,.12))*6.)+.26*bell(length(p-float2(.18,.52))*8.);
    float caustic=bell((r-.72)*6.2)*saturate(-p.x*1.23);
    float3 core=under*(.74-.32*p.x)+float3(.29,.19,.18)*caustic;
    core+=float3(1.35,1.30,1.15)*(glint+.12*pow(saturate(r),6.));
    float aa=clamp(pix*freq/radius,.04,.53);
    return lerp(under*(1.-.34*bell(length(p+float2(.72,0)) *1.8)),core,
                1.-smoothstep(1.-aa,1.+aa,r));
}

float3 silk(PetalHit hit,float3 pos,float3 eye,float t,float shut,float wave,float pix)
{
    float f=hit.tier;
    float x=hit.param.x, v=hit.param.y;
    float u=hit.seed;
    float fold=x*(.69+.31*v)+.054*sin(v*7.+u*13.+x*5.);
    float wobble=mist(float2(fold*3.8,v*7.)+u*9.);
    float wrinkles=fold*38.+.92*wobble;
    float stems=bell(sin(wrinkles)*4.3);
    float rib=bell(x*33.)+.24*bell(x*9.);
    float bristles=valueD(float2(wrinkles*2.,v*18.));
    float grain=valueD(hit.xy*228.);
    float3 n=hit.n;
    float3 tangent=cross(n,float3(pos.xy,.16));
    float3 bitangent=tangent*rsqrt(max(dot(tangent,tangent),1.e-8));
    n=normalize(n+bitangent*(.042*sin(2.*wrinkles)+.077*(bristles-.43))+.012*(grain-.5));
    float side=dot(n,eye);
    float3 face=side<0.?-n:n;
    float direct=dot(face,sunD);
    float backlight=saturate(-direct);
    float reflectivity=saturate(dot(face,normalize(sunD+eye)));
    float contact=.49+.51*(1.-exp(-max(0.,hit.next-hit.t)*12.));
    float3 flame=float3(1.19,.41,.069);
    float warmth=saturate(.2+.80*f+.25*(u-.5));
    float3 root=lerp(float3(.343,.017,.12),float3(.83,.15,.066),warmth);
    float3 tip=lerp(float3(.89,.154,.298),float3(1.18,.642,.334),warmth);
    float3 dye=lerp(root,tip,smoothstep(.13,.97,v+.15*wobble-.06));
    float pale=smoothstep(.55,1.,v+.21*abs(x)+.074*wobble-.08);
    dye=lerp(dye,float3(1.08,.822,.70),pale*.58);
    dye*=.903+.105*wobble+.106*bristles+.061*grain+.088*stems;
    dye+=float3(.145,.071,.032)*rib;
    float ao=(.44+.56*smoothstep(.02,.74,v))*contact;
    float3 scatter=float3(1.,.87,.68)*(.22+max(0.,direct)*.77+.77*backlight);
    float3 c=dye*(scatter*ao+float3(.16,.124,.26));
    c+=dye*float3(.34,.11,.074)*bell(hit.edge*18.)*v;
    c+=float3(.62,.39,.31)*pow(reflectivity,34.)*(.27+.68*bristles)*contact;
    float rim=pow(1.-saturate(abs(side)),3.);
    c+=float3(.29,.40,.49)*rim*(.36+.64*v);
    float r=length(pos.xy);
    float heart=exp2(-r*r*5.8)*(.45+.069*sin(t*2.3)+.13*shut)*(1.-.48*shut);
    c+=flame*heart*(.58+.55*f+.5*stems);
    if(f<0.)
    {
        c=lerp(float3(.012,.069,.080),float3(.21,.54,.39),saturate(.18+.71*v-.23*abs(x)));
        c*=contact*(.69+.17*direct+.18*bristles+.16*stems);
        c+=float3(.11,.17,.058)*rib+float3(.104,.21,.19)*rim;
    }
    float gild=bell(hit.edge/(.004+pix));
    c+=float3(1.,.72,.36)*(.13+.32*backlight+.20*valueD(pos.xy*74.))*gild;
    c+=float3(.96,.48,.17)*wave*(.36+.44*stems)*bell((v-frac(.92*_Pointer.w))*4.);
    c=dewLens(c,hit.xy,u,6.2,pix,eye,n);
    c=dewLens(c,hit.xy,u+4.38,17.,pix,eye,n);
    return c;
}

// Filaments are finite segments in object space. Test the closest points
// on the ray and the segment, then look for a pollen sac at the tip.
float3 pollenCrown(float3 c,float3 ro,float3 rd,float nearest,float t,float shut,float pix)
{
    float3 core=float3(0.,0.,.25);
    float z=dot(core-ro,rd);
    float3 rel=ro+rd*z-core;
    float d=dot(rel,rel);
    if(d>.32)return c;
    float glow=0.;
    if(d<.0196)
    {
        float x=sqrt(.0196-d);
        if(z-x<nearest)
        {
            nearest=z-x;
            float3 n=(rel-rd*x)/.14;
            float seed=valueD(n.xy*14.);
            c=lerp(float3(.69,.26,.008),float3(1.47,.83,.18),seed)*
                (.73+.36*dot(n,sunD));
        }
    }
    [loop] for(int i=0;i<52;i++)
    {
        float k=i;
        float b=rnd(float2(i,54.3));
        float q=sqrt((k+.5)/52.);
        float2 dir=polar(2.3999632*k+.037*sin(t+16.*b));
        float3 base=float3(dir*q*.128,.093);
        float3 tip=float3(dir*(.045+.308*q)*(.92+.17*b)*(1.-.61*shut),
            .49+.118*b-.245*q*q+.023*sin(t*1.59+7.*k));
        float3 e=tip-base;
        float3 a=base-ro;
        float3 ortho=e-rd*dot(rd,e);
        float u=saturate(-dot(ortho,a)/max(.0000001,dot(ortho,ortho)));
        float3 delta=a+e*u;
        float depth=dot(delta,rd);
        float dist=length(delta-rd*depth);
        float rad=lerp(.0036,.0064,u);
        if(depth<nearest && dist<rad+pix)
        {
            float3 stalk=lerp(float3(.67,.167,.021),float3(1.42,.84,.22),.22+u*.62);
            c=lerp(c,stalk*(1.-.21*dist/rad),1.-smoothstep(rad-pix,rad+pix,dist));
            if(dist<rad)nearest=depth;
        }
        delta=tip-ro;
        depth=dot(delta,rd);
        float3 v=delta-rd*depth;
        dist=length(v);
        rad=.0118+.011*b;
        if(depth<nearest+rad)
        {
            glow+=bell(dist*26.)*(.58+.29*sin(3.*t+57.*b));
            if(dist<rad+pix)
            {
                float weight=saturate(1.-dist*dist/(rad*rad));
                float3 n=-v/rad-rd*sqrt(weight);
                float light=saturate(.38+.62*dot(n,sunD));
                float3 pollen=lerp(float3(.99,.348,.036),float3(1.58,1.26,.49),light);
                c=lerp(c,pollen,1.-smoothstep(rad-pix,rad+pix,dist));
                if(dist<rad)nearest=depth-rad*sqrt(weight);
            }
        }
    }
    return c+float3(.53,.283,.069)*glow;
}

float dustD(float2 p,float t,float scale,float size)
{
    float2 q=p*scale+float2(-.22,-.37)*t;
    float2 id=floor(q);
    float a=rnd(id),b=rnd(id-1.);
    float2 v=frac(q)-.5+.48*(float2(a,b)-.5)+.13*polar(.64*t+110.*a);
    float d=length(v)*size;
    float2 edge=abs(frac(q)-.5);
    float fade=1.-smoothstep(.375,.5,max(edge.x,edge.y));
    return fade*smoothstep(.53,.98,rnd(id+14.2))*(.55+.45*sin(t*(1.43+a)+6.28*b))*
        (bell(d)+.21*bell(.25*d));
}

// The pond and leaves are anchored on a horizontal plane. The same
// perspective rays sample them from above and at grazing angles.
float3 pad(float3 water,float2 world,float2 centre,float radius,float yaw,float time,float pix)
{
    float2 u=(world-centre)/radius;
    if(dot(u,u)>1.45)return water;
    float2 e=polar(yaw+.035*sin(.8*time+centre.x*2.));
    float2 q=float2(dot(u,e),dot(u,float2(-e.y,e.x)));
    q.y*=1.08;
    float tex=mist(4.*q+centre);
    float angle=atan2(q.y,q.x+.00001);
    float r=length(q);
    float d=r-1.+.027*cos(9.*angle)+.018*sin(23.*angle)+.14*(tex-.4);
    d=max(d,.169*q.x-abs(q.y+.016*sin(12.*q.x)));
    float edge=bell((d-.013)*43.);
    float profile=1.-smoothstep(-.02,.02,d);
    float a=angle+.169*r+.11*tex;
    float leafVeins=sin(a*(radius>.85?9.:7.));
    float ribs=bell(9.*leafVeins*max(.19,r));
    float fork=bell(4.*sin(41.*r-3.5*abs(leafVeins)-1.68*tex));
    float s=.45+.24*sin(3.*angle+centre.x)+.40*(tex-.43);
    float light=.55+.45*dot(normalize(u+.001),float2(-.68,.72));
    float3 leaf=lerp(float3(.018,.073,.081),float3(.13,.42,.293),s);
    leaf*=.58+.76*light+.13*sin(a*11.)+.15*fork;
    leaf+=float3(.21,.27,.096)*(.44*ribs+.53*edge+.8*bell(r*15.));
    leaf*=1.-.49*bell((r-.25)*2.54);
    leaf=dewLens(leaf,q,radius,5.2,pix*2.,float3(.22,-.52,.82),float3(0,0,1));
    water*=1.-.45*bell((d-.042)*14.);
    water+=float3(.32,.61,.53)*.47*edge*light;
    return lerp(water,leaf,profile);
}

// A falling drop produces a pair of dispersing wavefronts. The envelope
// fades before the periodic clock resets to avoid a seam at the impact.
float rainlet(float2 w,float2 from,float cycle,float warp)
{
    float age=frac(cycle);
    float r=length(w-from)+warp*.021;
    float d=r-age*(1.16-.2*age);
    float packet=bell(d*12.)*sin(d*69.)+.26*bell((d+.16)*18.)*sin((d+.16)*92.);
    return packet*smoothstep(0.,.13,age)*(1.-smoothstep(.19,1.,age));
}

float3 pond(float2 p,float3 ro,float3 rd,float time,float2 look,float age,float pix)
{
    float z=(-.60-ro.z)/min(-.058,rd.z);
    float2 w=ro.xy+z*rd.xy;
    float r=length(w);
    float flow=mist(w*float2(4.,8.)+float2(.3,-.27)*time);
    float broad=mist(w*1.8+float2(.16,.21)*time);
    float s=r+.036*flow+.031*broad;
    float d=s-.11-1.57*age;
    float pulse=bell(d*2.72)*smoothstep(.0,.23,age);
    float drops=rainlet(w,float2(-1.29,1.64),time*.258+.09,flow)
               +rainlet(w,float2(1.49,-.83),time*.217+.34,flow)
               +rainlet(w,float2(.31,-1.18),time*.181+.80,flow);
    float tide=.18*sin(24.*s-2.39*time)/(1.+s)+.39*pulse*sin(28.*d)+.23*drops;
    float ripple=flow-.5+.32*(broad-.5)+tide;
    float3 c=orchard(p+float2(.016,.064)*ripple,time,look);
    float glints=pow(saturate(.86*ripple+.69),9.);
    float sky=bell((p.x+.99)*1.35)*smoothstep(-1.48,.66,p.y);
    float froth=glints*(.23+.72*sky+.55*pulse);
    c+=lerp(float3(.24,.60,.66),float3(.87,.82,.50),sky)*froth;
    c+=float3(.03,.064,.068)*ripple;
    c+=float3(.73,.52,.24)*pulse*bell((d+.027)*51.)*(.25+.92*broad);
    c+=float3(.34,.54,.51)*max(0.,drops)*(.18+.42*flow);
    // Broken, warm reflection close to the stem.
    float2 reflected=w-float2(.13,-.19);
    reflected.y+=.32*ripple;
    c+=float3(.49,.098,.069)*exp2(-dot(reflected,reflected)*1.64)*(.56+flow);
    c=pad(c,w,float2(-2.23,.06),.88,.19,time,pix);
    c=pad(c,w,float2(1.92,1.15),1.10,-2.55,time,pix);
    c=pad(c,w,float2(2.52,-1.29),.76,2.85,time,pix);
    c=pad(c,w,float2(-1.02,-1.83),.65,1.79,time,pix);
    c*=.59+.41*smoothstep(.77,1.97,r);
    return c;
}

void stem(float3 ro,float3 rd,float shut,inout float nearZ,inout float3 c)
{
    float3 o=ro+float3(0.,0.,.041);
    float v=dot(rd,o);
    float det=v*v-dot(o,o)+sqD(.181+.04*shut);
    if(det>0.)
    {
        float z=-v-sqrt(det);
        if(z<nearZ)
        {
            nearZ=z;
            float3 n=normalize(o+rd*z);
            c=lerp(float3(.071,.153,.085),float3(.64,.167,.043),smoothstep(-.76,.5,n.z));
        }
    }
    float A=dot(rd.xy,rd.xy);
    float B=dot(ro.xy,rd.xy);
    float C=dot(ro.xy,ro.xy)-.0046;
    det=B*B-A*C;
    if(det<=0.)return;
    float z=(-B-sqrt(det))/max(.00001,A);
    float3 pt=ro+rd*z;
    if(z<nearZ && pt.z<-.12 && pt.z>-.6)
    {
        nearZ=z;
        c=lerp(float3(.015,.042,.054),float3(.154,.31,.148),.47+dot(pt.xy,sunD.xy)*7.3);
    }
}

float3 shower(float2 p,float age,float px)
{
    if(age>3.8 || age<0.)return 0.;
    float3 c=0.;
    [loop] for(int k=0;k<76;k++)
    {
        float a=rnd(float2(k,14.6));
        float b=rnd(float2(k,12.7));
        float t=age-.26*a;
        if(t<0.)continue;
        float2 dir=polar(k*2.39996+.134*t);
        float2 at=dir*(.08+(1.-exp(-t*.974))*(.45+1.62*b));
        at.y=.17+at.y*.67+.51*t-.162*t*t;
        at.x+=.17*t*t+.11*sin(t*3.+a*29.);
        float r=length(p-at)/max(px,.004+.010*a*a);
        float intensity=(.62+.38*sin(t*6.75+39.*b))*(1.-smoothstep(1.1,3.55,t));
        c+=(bell(r)+.29*bell(.245*r))*intensity*float3(1.53,1.02,.34);
    }
    return c;
}

float4 PS(float4 pos : SV_POSITION) : SV_Target
{
    float2 uv=pos.xy/_Frame.xy;
    #if !defined(DEW_UNITY) || UNITY_UV_STARTS_AT_TOP
    uv.y=1.-uv.y;
    #endif
    float t=_Frame.z;
    float2 look=_Pointer.xy-.5;
    float age=_Pointer.w;
    float wave=sin(9.3*age)*exp(-2.45*age)*smoothstep(0.,.16,age);
    float shut=saturate(_Pointer.z+.032+.032*sin(1.07*t+.5));
    float pix=3.23/min(_Frame.y,.92*_Frame.x);
    float2 p=(uv-.5)*_Frame.xy*pix;
    float az=.125*sin(.427*t)-.12+look.x*1.82;
    float elev=.884+.062*sin(.51*t)+look.y*1.03;
    float2 pan=polar(az);
    float3 right=float3(pan,0);
    float3 eye=float3(pan.y*cos(elev),-pan.x*cos(elev),sin(elev));
    float3 vertical=cross(eye,right);
    float3 focal=float3(0.,0.,-.037+.54*shut);
    float3 offset=right*p.x+vertical*p.y;
    float3 ro=focal+offset;
    float3 rd=normalize(offset-eye*5.98);

    float3 col=0.;
    PetalHit h=(PetalHit)0;
    h.t=50.; h.next=50.;
    if(dot(p,p)<3.30)
    {
        [loop] for(int i=0;i<43;i++)castPetal(ro,rd,i,t,shut,wave,h);
        if(h.t<10.)
        {
            float3 pointWS=ro+h.t*rd;
            col=silk(h,pointWS,-rd,t,shut,wave,pix);
        }
        stem(ro,rd,shut,h.t,col);
    }
    [branch] if(h.t>=10.)
    {
        col=pond(p,ro,rd,t,look,age,pix);
        col+=float3(1.,.70,.27)*dustD(p+look*.22,t,5.8,30.);
    }
    col=pollenCrown(col,ro,rd,h.t,t,shut,pix);
    col+=shower(p,age-.175,pix);
    col+=float3(1.,.72,.33)*.36*dustD(p+look*.46+17.,t*.67,2.54,8.7);
    col*=max(.53,1.-.059*dot(p,p));
    float3 peak=max(0.,col-.77);
    col=min(col,.77)+.23*(1.-exp(-peak/.23));
    col+=(rnd(pos.xy)-.5)*.008;
    #ifdef DEW_UNITY
        #if !defined(UNITY_COLORSPACE_GAMMA)
            col=GammaToLinearSpace(max(0.,col));
        #endif
    #endif
    return float4(col,1.);
}
