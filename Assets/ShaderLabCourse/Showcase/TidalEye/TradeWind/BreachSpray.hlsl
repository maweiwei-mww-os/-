#ifndef TRADE_WIND_BREACH_SPRAY
#define TRADE_WIND_BREACH_SPRAY

struct BreachVertex
{
    float3 origin : POSITION; // x, release time, z
    float2 uv : TEXCOORD0;
    float4 jet : TEXCOORD1;   // launch velocity, width
    float2 detail : TEXCOORD2;// layer, noise phase
};

struct BreachPaint
{
    float4 pos : SV_POSITION;
    float2 uv : TEXCOORD0;
    float4 data : TEXCOORD1; // seed, age, visibility, layer
};

BreachPaint breachVert(BreachVertex a)
{
    BreachPaint o=(BreachPaint)0;
    o.pos=float4(0,0,-1,1);
    float age=_Song.y-a.origin.y;
    float seed=a.detail.y, kind=a.detail.x;
    float3 v=a.jet.xyz;
    float u=a.uv.x, h=a.uv.y;
    float life=kind<.5 ? 1.84+.67*seed : v.y*(2./9.81);
    if(kind>2.5)
    {
        age=_Song.y-a.jet.y;
        life=kind>3.5?2.86:2.1;
        v.y=(7.5-a.jet.y)*1.47-1.35;
    }
    if(age<=0. || age>=life)return o;
    float f=age/life;
    float alpha=smoothstep(0.,.12,age)*(1.-smoothstep(.68,1.,f));
    float3 p=float3(a.origin.x+_Leap.x,0.,a.origin.z+_Leap.y);
    float3 right=normalize(_Right), up=normalize(_Up);
    float width=a.jet.w;
    o.uv=float2(u,h*2.-1.);

    if(kind>3.5)
    {
        float3 stream=float3(.47*v.x,.56+2.68*seed,v.z);
        p.y=a.origin.y;
        p+=stream*age+float3(.72*sin(7.*seed+age*1.84),.4*cos(11.*seed+age),.46*age);
        p+=width*(right*u+up*o.uv.y);
        alpha*=smoothstep(.23,.94,age)*(.63+.37*cos(7.*age+seed*17.));
    }
    else if(kind<.5)
    {
        // Broken foam hangs briefly over the receding wave. Wind shears the
        // vapour away from the faster, ballistic water below.
        p.xz+=v.xz*(age/(1.+age))+.48*age*_Breeze.xy;
        p.y=v.y*age/(1.+2.8*age);
        alpha*=smoothstep(0.,.34,age);
        width*=.32+1.32*f;
        p+=width*(right*u+up*o.uv.y);
    }
    else if(kind<1.5)
    {
        float2 radial=normalize(v.xz-float2(.78,0));
        float2 tangent=float2(-radial.y,radial.x);
        float along=sin(4.7*u+seed*37.);
        float lobe=1.-.42*u*u+.11*along+.064*sin(9.*u+29.*seed);
        float arc=age*(v.y-4.905*age);
        float skirt=.65+.67*h+.38*age;
        p.xz+=v.xz*age*(.48+.52*h*h);
        p.xz+=width*(tangent*(u*skirt+.32*h*along)-radial*(.62*u*u+.23*sin(3.14*h)));
        p.y=lerp(-.68,.08+arc*lobe,h);
        o.uv=a.uv;
        alpha*=smoothstep(-.28,.42,p.y);
    }
    else
    {
        if(kind>2.5)p.y=a.origin.y;
        p+=v*age;
        p.y-=4.905*age*age;
        // Align the drop's long axis with its projected velocity. It becomes
        // a bead at the apex and a tapering streak as it falls.
        v.y-=9.81*age;
        float2 motion=float2(dot(v,right),dot(v,up));
        float speed=length(motion);
        float2 axis=speed>.01 ? motion/max(.01,speed) : float2(0,1);
        float2 crossAxis=float2(-axis.y,axis.x);
        float2 offset=axis*o.uv.y*(width+(kind>2.5?.009:.017)*speed)+crossAxis*u*width;
        p+=offset.x*right+offset.y*up;
        alpha*=smoothstep(.015,.38,p.y);
    }
    alpha*=smoothstep(.55,2.8,distance(_Eye,p));
    o.data=float4(seed,age,alpha,kind);
    o.pos=mul(_Film,float4(p,1));
    return o;
}

float4 breachFrag(BreachPaint i):SV_Target
{
    float2 uv=i.uv;
    float seed=i.data.x,age=i.data.y,alpha=i.data.z,kind=i.data.w;
    float3 col=0.;
    if(kind>3.5)
    {
        float2 arm=abs(uv);
        float star=gaussian(length(uv)*5.)+.16*gaussian(length(uv)*2.);
        star+=.68*gaussian((max(arm.x,arm.y)+10.*min(arm.x,arm.y))*1.55);
        return float4(lerp(float3(.26,1.27,1.5),float3(1.83,1.18,.33),step(.38,seed))*star*alpha,0.);
    }
    else if(kind<.5)
    {
        float haze=noise2(uv*2.8+seed*73.+float2(0.,age*.62));
        alpha*=.21*(1.-smoothstep(.05,.94,dot(uv,uv)))*smoothstep(.18,.86,haze);
        col=float3(.33,.78,.98);
    }
    else if(kind<1.5)
    {
        // Two scales of noise travel with the sheet. The opaque edge breaks
        // into beads while thin gaps open in the water behind it.
        float2 q=uv*float2(3.5,5.8)+seed*137.;
        float fold=noise2(q-float2(0.,age*1.7));
        float speck=noise2(q*3.3+fold*1.14);
        float edge=uv.y+.19*fold+.09*speck;
        float rim=smoothstep(.89,1.04,edge);
        float holes=smoothstep(.31,.53,.68*fold+.32*speck+.19*rim);
        float side=1.-smoothstep(.56,.99,abs(uv.x)+.16*speck);
        alpha*=side*(1.-smoothstep(1.065,1.12,edge))*(.18+.50*holes+.26*rim);
        col=lerp(float3(.018,.28,.46),float3(.12,.83,1.03),.64*fold+.36*uv.y);
        col+=float3(.67,.72,.68)*max(.76*rim,smoothstep(.67,.91,.42*fold+.58*speck));
    }
    else
    {
        uv.x*=1.-.34*uv.y;
        float bead=dot(uv,uv);
        alpha*=(.62+.38*seed)*(1.-smoothstep(.27,.97,bead));
        col=lerp(float3(.22,.76,1.03),float3(1.26,1.66,1.82),seed);
        col+=float3(.45,.67,.60)*exp2(-8.*bead);
    }
    return float4(col*alpha,alpha);
}
#endif
