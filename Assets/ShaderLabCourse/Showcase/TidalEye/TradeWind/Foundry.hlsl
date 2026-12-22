#ifndef TRADEWIND_FOUNDRY
#define TRADEWIND_FOUNDRY

// Art is printed in this plane. The ring has its own local 3D frame inside the
// card. Shallow grazing rays are limited by the optical window in front of it.
float2 goldRotate(float2 p,float a)
{
    float s,c;
    sincos(a,s,c);
    return float2(c*p.x-s*p.y,s*p.x+c*p.y);
}

float3 jewelFrame(float3 p,float pitch,float roll)
{
    p.xy=goldRotate(p.xy,-roll);
    p.yz=goldRotate(p.yz,-pitch);
    return p;
}

float goldDistance(float3 x)
{
    // Radial section of a crowned band, rounded at the four cut edges.
    float2 q=float2(length(x.xz)-.397,x.y);
    float2 a=abs(q)-float2(.030,.082)+.019;
    // Limit both bevels to the cross-section. Extending the quadratics
    // through the empty centre would let a ray step across the far wall.
    a.x+=lerp(.47,1.62,step(0.,q.x))*min(q.y*q.y,.082*.082);
    a.y+=3.8*min(q.x*q.x,.030*.030);
    return length(max(a,0.))+min(max(a.x,a.y),0.)-.019;
}

float strokeDistance(float2 p,float2 a,float2 b)
{
    float2 d=b-a;
    return length(p-a-d*saturate(dot(p-a,d)/dot(d,d)));
}

// Original engraved ligatures. Parameterise by arc length so the strokes
// continue around the shoulders, including on the inside of the band.
float inscription(float3 x)
{
    float u=atan2(x.x,x.z)*(38./TWO_PI)+.39;
    float v=x.y/.116;
    u-=v*.29;
    float id=floor(u);
    float k=coin(float2(id,13.)), j=coin(float2(id,35.7));
    float2 q=float2(frac(u),v);
    // Link the ends into a wandering hairline, with staggered ascenders.
    float wave=sin(u*PI);
    float d=abs(v+.084-.078*wave)-.015;
    if(k<.118)return min(d,length(q-float2(.5,.087))-.052);
    if(j<.38)q.x=1.-q.x;
    if(k>.69)q.y=-q.y;
    float h=lerp(.15,.44,smoothstep(.27,.72,j));
    float2 a=q+float2(.07*sin(v*7.),0.);
    d=min(d,strokeDistance(a,float2(.25,-.22),float2(.25,h))-.032);
    d=min(d,strokeDistance(a,float2(.25,h),float2(.446,h+.065))-.018);
    if(k<.33)
    {
        float arch=abs(length((q-float2(.52,-.115))*float2(.79,1.))-.236);
        d=min(d,max(arch-.027,-.116-q.y));
        d=min(d,strokeDistance(q,float2(.72,.09),float2(.84,-.365))-.021);
    }
    else if(k<.61)
    {
        d=min(d,strokeDistance(q,float2(.18,-.186),float2(.65,.226))-.022);
        d=min(d,strokeDistance(q,float2(.66,.23),float2(.82,-.17))-.028);
        d=min(d,length((q-float2(.54,-.233))*float2(.74,1.))-.049);
    }
    else
    {
        float curl=abs(length((q-float2(.463,.016))*float2(.75,1.))-.177);
        d=min(d,max(curl-.023,min(.41-q.x,q.y+.025)));
        d=min(d,strokeDistance(a,float2(.64,.1),float2(.64,-.37))-.024);
        d=min(d,strokeDistance(a,float2(.64,-.37),float2(.88,-.294))-.016);
    }
    float dotY=j>.57?.31:-.31;
    return min(d,length((q-float2(.51,dotY))*float2(.8,1.))-.042);
}

float3 gildedReflection(float3 r,float fine,float inside)
{
    // A cool break in the clouds, the dark ridge, and a low furnace are
    // reflected in the polished surface. Keep a narrow black line in the gold.
    float horizon=r.y+.10*sin(5.*r.x+2.*r.z)+fine*.004;
    float key=soft((horizon-.37)*4.3);
    float window=soft((horizon-.55)*16.);
    float furnace=soft((horizon+.26)*6.4);
    float rim=soft((horizon+.53)*22.);
    float strip=soft((r.x+.58+.24*r.z)*16.);
    float glint=soft((r.x-.52+.37*r.z)*32.);
    float3 c=lerp(float3(.33,.17,.046),float3(.82,.58,.235),smoothstep(-.19,.32,horizon));
    c+=key*float3(.29,.385,.29)+window*float3(.42,.43,.47);
    c+=furnace*float3(.64,.365,.054)+rim*float3(.89,.63,.26);
    c*=1.-.76*soft((horizon-.021)*10.);
    c=lerp(c,c*float3(.84,.73,.61),inside);
    c+=float3(1.,.81,.47)*(strip*.73+glint*.57)*(.48+.52*abs(r.z));
    // Reflect the actual gorge in the curved gold. Stay within the painted
    // landscape and use its mip chain for the rough reflection.
    float2 env=float2(.5+.43*r.x,.568+.278*r.y);
    float3 rock=tex2Dlod(_Artwork,float4(env,0.,2.7)).rgb;
    #if !defined(UNITY_COLORSPACE_GAMMA)
        rock=LinearToSRGB(rock);
    #endif
    float luma=dot(rock,float3(.34,.56,.10));
    float shade=.62+.25*r.z+.15*cos(r.x*6.-r.z*3.);
    c*=.48+.46*shade+.58*luma;
    c+=float3(1.,.765,.48)*luma*.38;
    c+=soft((r.z+.28)*5.)*float3(.27,.24,.13);
    c*=1.-.49*soft((r.x+.19-r.z*.38)*5.);
    return c;
}

float3 castRing(float2 p,float3 incoming,float pixel,float3 paper)
{
    float t=_CardView.z;
    float heat=_Kindle;
    float pitch=.57+.042*sin(.69*t)+.15*heat;
    float roll=.37+.047*sin(.52*t)-.1*heat;
    float2 centre=float2(-.008,.189+.014*sin(t*.92));
    float2 uv=p-centre;
    float3 ray=normalize(float3(.72*incoming.xy,min(incoming.z,-.62*length(incoming.xy))));
    float3 ro=jewelFrame(float3(uv,-.045),pitch,roll);
    float3 rd=jewelFrame(ray,pitch,roll);

    // A single analytic bounding sphere bounds the march on both ends.
    float closest=-dot(rd,ro);
    float radial=length(ro+closest*rd);
    float radius=.445;
    float halo=soft(radial*2.83);
    paper=paper*(1.-.30*halo)+halo*float3(.18,.058,.009)*(.31+heat*1.59);
    if(radial>radius)return paper;
    float halfPath=sqrt(max(0.,radius*radius-radial*radial));
    float travel=closest-halfPath;
    float best=1.,at=travel;
    [loop] for(int i=0;i<64;i++)
    {
        float h=goldDistance(ro+rd*travel);
        if(h<best){best=h;at=travel;}
        if(h<pixel*.055 || travel>closest+halfPath)break;
        travel+=max(pixel*.12,h*.76);
    }
    if(best>pixel*1.1)return paper;
    float3 pos=ro+rd*at;
    float2 dr=normalize(pos.xz);
    float e=.00025;
    float3 ex=float3(e*dr.x,0.,e*dr.y);
    float3 ey=float3(0.,e,0.);
    float h1=goldDistance(pos+ex)-goldDistance(pos-ex);
    float h2=goldDistance(pos+ey)-goldDistance(pos-ey);
    float3 normal=normalize(float3(dr.x*h1,h2,dr.y*h1));
    float inner=step(h1,0.);
    float baseAngle=atan2(pos.x,pos.z);
    float fine=coin(floor(float2(baseAngle*154.,pos.y*1733.)))-.5;
    normal.y+=.006*fine;
    normal=normalize(normal);
    float3 r=reflect(rd,normal);
    r.yz=goldRotate(r.yz,pitch);
    r.xy=goldRotate(r.xy,roll);
    float3 c=gildedReflection(r,fine,inner);
    float facing=saturate(dot(-rd,normal));
    c+=float3(.39,.28,.13)*pow(1.-facing,3.);
    float d=inscription(pos);
    float aa=clamp(.45*pixel/(.075*max(.25,facing)),.009,.104);
    float letters=1.-smoothstep(-aa,aa,d);
    float extent=1.-smoothstep(.056,.067,abs(pos.y));
    float burning=saturate(.255+.16*sin(t*.92+4.*baseAngle)+heat*.81);
    float glow=soft(max(d,0.)*7.)*extent;
    c*=1.-.86*letters*extent;
    c+=glow*burning*float3(.81,.202,.008);
    c+=letters*extent*float3(1.35,.99,.41)*burning;
    c+=heat*float3(.17,.038,0.)+fine*.031;
    // Coverage tapers just outside the silhouette instead of a hard binary step.
    return lerp(paper,c,1.-smoothstep(.005*pixel,pixel*.66,best));
}

// Different drift speeds put embers at distinct depths. No screen-locked
// particles: the card clips them at the printed frame and the title.
float cinders(float2 q,float time,float density)
{
    float2 st=q*density;
    st.x+=.43*sin(st.y*.29+time*.54);
    st.y-=time*.61;
    float2 id=floor(st);
    float seed=coin(id+17.84);
    float2 d=frac(st)-.22-.56*float2(coin(id),coin(id+2.73));
    d.x+=d.y*.22;
    float a=soft(length(d*float2(48.,22.)))+.14*soft(length(d)*9.);
    return a*step(.55,seed)*(.55+.44*sin(seed*87.+time*3.));
}

float3 plateColour(sampler2D plate,float2 uv)
{
    float3 ink=tex2D(plate,uv).rgb;
    #if !defined(UNITY_COLORSPACE_GAMMA)
        ink=LinearToSRGB(ink);
    #endif
    return ink;
}

#include "RingsOfPower.hlsl"
#include "BladeRelic.hlsl"
#include "StarlightRelic.hlsl"
#include "CrownRelic.hlsl"

// The top inscription, the gold border and the letterpress area remain stationary.
float3 passWeather(float2 p,float t,float heat,float3 ink)
{
    float sky=smoothstep(.095,.60,p.y)*(1.-smoothstep(.29,.52,abs(p.x)));
    float2 st=p*float2(3.,6.)+float2(.21*t,-.11*t);
    float fog=cloud(st+.49*cloud(2.2*st+.093*t));
    float mist=soft((p.y-.035+.15*p.x)*6.);
    float window=smoothstep(.025,.24,ink.r-ink.b)*smoothstep(.34,.68,ink.r);
    float path=window*smoothstep(-.52,-.41,p.y)*(1.-smoothstep(-.19,.02,p.y));
    // Move a molten front downhill along the red channel of the printed river.
    float flow=cloud(float2(p.x*13.,p.y*22.+t*2.8)+fog*.65);
    float pulse=.5+.5*sin(p.y*59.+8.7*t+flow*6.);
    float3 c=ink*(1.+sky*(fog-.43)*.46);
    c+=mist*fog*fog*float3(.105,.115,.12);
    c+=path*float3(.42,.235,.041)*(.24+flow*.74+pulse*.51+heat);
    c+=window*float3(.12,.056,.008)*(.51+.49*sin(7.*t+17.*p.x)+heat);
    return c;
}

float3 giltPrint(float2 p,float3 ray,float2 tilt,float margin,float pix,float3 spectrum,float light,bool front)
{
    int folk=(int)(_Relic+.5);
    bool power=folk>=2 && front;
    bool artifact=folk>=2?!front:front;
    if(!front)ray.xz=-ray.xz;
    float2 uv=p/(2.*(cardSize-.012))+.5;
    float3 ink;
    if(artifact)ink=plateColour(_Artwork,uv);
    else ink=plateColour(_Reverse,uv);
    float t=_CardView.z;
    float ash=_Kindle;
    float image=smoothstep(-.535,-.426,p.y)*(1.-smoothstep(.81,.9,p.y))*smoothstep(.045,.128,margin);
    float3 c=ink;
    float brightness=dot(ink,float3(.30,.59,.11));
    float warm=smoothstep(.074,.30,ink.r-ink.b);
    float gilt=smoothstep(.18,.54,brightness)*(.22+.78*warm);
    if(artifact)gilt*=1.-.88*image;
    float ridge=clamp((ddx(brightness)+ddy(brightness))*.72,-.24,.24);
    float across=dot(tilt,float2(2.15,-1.42))+p.x*.82+p.y*.36;
    float key=soft((across-.05)*5.)+.58*soft((across+.86)*8.);
    float ambient=soft(across*1.38);
    float sheet=coin(floor((p+1.)*707.))-.5;
    float grain=grains(p,tilt,116.)*(1.-smoothstep(.004,.009,pix));
    float3 tint=.55*spectrum+.45*float3(1.,.70,.39);
    if(_CardView.w>.5)
    {
        c*=.90+.09*light+.07*ambient;
        c+=gilt*((.37*key+.11*ambient+ridge)*float3(1.,.84,.52)+.092*tint);
        c+=gilt*grain*float3(1.,.82,.50);
        c+=sheet*.027;
        // A restrained diffraction band on the lacquer, separate from the foil.
        c+=tint*key*(.068+.074*brightness)+.033*light;
    }
    if(power)
    {
        float3 group=RingsOfPower(p,ray,pix,c,folk);
        c=lerp(c,group,image);
    }
    else if(artifact && folk>=2)
    {
        float3 objectColour=c;
        [branch] if(folk==2)
        {
            float storm=cloud(p*float2(4.,10.)+float2(.30,.21)*t);
            objectColour+=soft((p.y-.1)*4.)*storm*float3(.111,.14,.177);
            objectColour=BladeRelic(p,ray,pix,objectColour);
            objectColour+=cinders(float2(p.x+.18*t,-p.y)+.09*tilt,t*2.54,14.)*float3(.70,.84,.94);
        }
        else if(folk==3)objectColour=StarlightRelic(p,ray,pix,c);
        else objectColour=CrownRelic(p,ray,pix,c);
        c=lerp(c,objectColour,image);
    }
    else if(artifact)
    {
        c=lerp(c,passWeather(p,t,ash,c),image);
        c+=image*float3(1.,.51,.13)*cinders(p-.07*tilt,t,12.)*(.87+ash);
        c=lerp(c,castRing(p,ray,pix,c),image);
        c+=image*(1.+ash)*float3(1.,.435,.06)*cinders(p+.22*tilt+.347,t*1.43,7.);
    }
    else if(folk==1)
    {
        float sap=soft((p.y+1.4-2.8*frac(t*.193)-.075*sin(p.x*13.))*5.1);
        c+=gilt*float3(.48,.29,.055)*(sap+.24*ash);
        c+=cinders(p+.2*tilt,t*.54,9.)*float3(.91,.65,.19);
    }
    return c;
}
#endif
