#ifndef SUN_SLIPSTREAM
#define SUN_SLIPSTREAM
// Reuse the spore mesh as a stable set of seeds. Every particle is integrated
// from a release point in world space, including when the rider changes lanes.
struct Scatter
{
    float4 pos:SV_POSITION;
    float2 uv:TEXCOORD0;
    float4 ink:TEXCOORD1;
    float type:TEXCOORD2;
};
float floorHeight(float2 xz)
{
    float dx=xz.x-valleyAxis(xz.y);
    return 4.6*sin(.016*xz.y)+2.2*sin(.031*xz.y)+.43*sin(.075*xz.y+.16*dx)+min(4.3,dx*dx*.006);
}
Scatter litterVert(float3 seed:POSITION,float2 uv:TEXCOORD0)
{
    Scatter o=(Scatter)0;
    float a=rnd(seed.xz), b=rnd(seed.zx+5.), c=rnd(seed.xz+78.);
    float side=seed.x<0.?-1.:1.;
    float angle=b*6.283185;
    float age,toss,speed,fade;
    float3 at;
    float2 travel;
    float mode=0.;
    float width=.009+.027*a;
    float3 pigment=float3(.42,.93,1.27);
    if(seed.y<0.)
    {
        bool hit=_BriarHit.w>_Touchdown.z;
        age=_Wind.x-(hit?_BriarHit.w:_Touchdown.z);
        speed=hit?1.:_Touchdown.w;
        at=hit?_BriarHit.xyz:float3(_Touchdown.x,floorHeight(_Touchdown.xy)+.08,_Touchdown.y);
        travel=float2(cos(angle),sin(angle))*(2.+c*8.)*speed;
        toss=(1.57+5.*a)*speed;
        fade=saturate(1.-age*1.89)*speed;
        if(hit)
        {
            mode=2.;
            width*=1.53;
            pigment=lerp(float3(.61,.032,.008),float3(2.9,.96,.086),a);
        }
    }
    else
    {
        int index=(int)floor(a*32.);
        int last=(int)floor(_Stride.z/_Skate.x);
        int row=last-((last-index)&31);
        float4 contact=_Ruts[index];
        age=_Wind.x-contact.z-.035*b;
        speed=contact.w;
        float z=row*_Skate.x;
        float2 position=float2(contact.x+side*(.21+.39*b),z-.45*c);
        float bank=smoothstep(2.67,6.1,abs(position.x-valleyAxis(z)));
        float stone=tex2Dlod(_Relief,float4(position*.087,0,1.)).z;
        float grit=tex2Dlod(_Relief,float4(turn(position,.74)*.228,0,1.)).z;
        float wet=poolMask(position,stone,grit);
        bool leaf=bank>.26 && b>.57;
        at=float3(position.x,contact.y+.081,position.y);
        float strength=1.57+4.7*c;
        travel=float2(side*strength,-1.+3.*b)*speed;
        toss=(1.44+3.33*c)*speed;
        fade=speed*saturate(1.-age*2.35)*(.36+.64*wet);
        if(leaf)
        {
            mode=1.;
            width=.044+.067*b;
            toss+=1.16;
            fade=bank*speed*saturate(1.-age*1.73);
            pigment=lerp(float3(.026,.139,.064),float3(.77,.284,.035),c*c);
        }
        else pigment=lerp(float3(.44,.277,.089),float3(.51,1.27,1.56),wet);
    }
    if(age<0. || fade<.006)
    {
        o.pos=float4(0.,0.,-1.,1.);
        return o;
    }
    float3 q=at+float3(travel.x*age,age*(toss-8.2*age),travel.y*age);
    float altitude=q.y-floorHeight(q.xz);
    fade*=smoothstep(-.02,.074,altitude);
    float spin=mode==1.?angle+age*(11.+6.*c):atan2(toss-age*16.4,travel.x);
    float2 size=mode==1.?float2(1.49,.37+.35*abs(sin(spin))):float2(1.32+abs(toss-age*16.4)*.41,.53);
    float2 v=turn(uv*width*size,spin);
    q+=normalize(_Right)*v.x+normalize(_Up)*v.y;
    o.pos=mul(_Film,float4(q,1.));
    o.ink=float4(pigment,saturate(fade*1.44)*smoothstep(.51,1.6,distance(q,_Eye)));
    o.uv=uv;
    o.type=mode;
    return o;
}
float4 litterFrag(Scatter i):SV_Target
{
    float2 p=i.uv;
    if(i.type>.5 && i.type<1.5)
    {
        float rib=p.y-.19*(1.-p.x*p.x);
        float leaf=1.-smoothstep(.58,.93,p.x*p.x+abs(rib));
        float vein=1.-smoothstep(.01,.077,abs(rib));
        return float4(i.ink.rgb*(.87+.38*p.y+.49*vein),i.ink.a*leaf);
    }
    float v=dot(p,p);
    float sparkle=exp2(-v*7.);
    return float4(i.ink.rgb*(.58+1.95*sparkle),i.ink.a*(1.-smoothstep(.03,.91,v)));
}
#endif
