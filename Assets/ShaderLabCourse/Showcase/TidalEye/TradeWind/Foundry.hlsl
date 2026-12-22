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
    float2 aim=_CardTouch.xy-float2(0.,.19);
    float wake=_CardTouch.z*soft(length(aim)*1.86);
    float pitch=lerp(.535+.087*sin(.69*t)+.13*heat-.32*wake*aim.y,.352,_Read);
    float roll=lerp(.338+.104*sin(.52*t)-.17*heat+wake*aim.x*.56,.07,_Read);
    float2 centre=float2(-.008,.189+.014*sin(t*.92));
    centre=lerp(centre,float2(0.,.07),_Read);
    float2 uv=(p-centre-.026*aim*wake)/(1.+.038*wake+.075*heat);
    float3 ray=normalize(float3(.72*incoming.xy,min(incoming.z,-.62*length(incoming.xy))));
    float3 ro=jewelFrame(float3(uv,-.045),pitch,roll);
    float3 rd=jewelFrame(ray,pitch,roll);

    // A single analytic bounding sphere bounds the march on both ends.
    float closest=-dot(rd,ro);
    float radial=length(ro+closest*rd);
    float radius=.445;
    float halo=soft(radial*2.83);
    paper=paper*(1.-.30*halo)+halo*float3(.18,.058,.009)*(.31+heat*1.59);
    // A broken double arc of light is seen through the hole and beyond
    // the silhouette. The plane follows the actual tilt of the band.
    float2 arc=goldRotate(uv,-roll);
    arc.y/=max(.32,sin(pitch));
    float az=atan2(arc.y,arc.x+.00001);
    float spin=t*.83+.21*sin(t*.63)+.72*heat;
    float plume=cloud(arc*7.+float2(sin(spin),cos(spin)));
    float lineR=length(arc)-.468-.023*sin(az*3.-spin*3.)-.045*(plume-.5);
    float strands=soft(lineR*115.)*.59+soft((lineR+.044)*183.)*.41;
    float hot=saturate(.22+.84*heat+.32*wake);
    float stream=pow(saturate(.53+.47*sin(2.*az-2.4*spin)),3.);
    float flare=soft(lineR*19.)*stream;
    paper+=float3(1.,.47,.08)*hot*(.91*strands+.49*flare)*(.15+stream);
    paper+=float3(.83,.24,.04)*soft(radial*3.8)*(.24+.33*heat)*plume;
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
    // The inside is viewed from the opposite side. Reverse its arc so both
    // lines read left-to-right. Spin the inscription with the gold, never in UV.
    float orient=lerp(1.,-1.,inner);
    float rotation=t*lerp(.022,.039,_Read)+.18*heat+.12*wake*aim.x;
    float arcU=(baseAngle/TWO_PI+rotation)*orient+.085+.16*inner;
    float2 scriptUV=float2(frac(arcU),.25+.5*inner+clamp(pos.y/.148,-.48,.48)*.5);
    float lod=clamp(log2(max(.9,2048.*pixel/(2.5*max(.31,facing))))-.38,0.,3.);
    float letters=tex2Dlod(_Script,float4(scriptUV,0.,lod)).r;
    float spill=tex2Dlod(_Script,float4(scriptUV,0.,lod+1.9)).r;
    float bank=tex2Dlod(_Script,float4(scriptUV+float2(.00045,-.003),0.,lod)).r;
    float side=1.-smoothstep(.055,.069,abs(pos.y));
    float fireTrail=soft(3.7*sin(baseAngle-1.08*t+inner));
    float touch=_CardTouch.z*soft(length(p-_CardTouch.xy)*6.);
    float power=saturate(.35+.55*fireTrail+.19*plume+.6*heat+.54*touch);
    // Dark amber behind each cut, a white-hot centre, and a raking gold lip.
    float coverage=saturate(letters*1.33);
    float3 gold=lerp(c,c*float3(.71,.54,.45),side);
    gold+=float3(.41,.17,.03)*saturate(bank-letters)*side;
    gold+=float3(1.,.27,.012)*spill*power*1.18*side;
    float3 lava=lerp(float3(.64,.11,.004),float3(1.65,1.06,.42),power*power);
    c=lerp(gold,lava,coverage*side);
    c+=pow(1.-facing,2.)*float3(1.,.45,.09)*.38*hot+fine*.014;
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
#include "OldKings.hlsl"
#include "StarlightRelic.hlsl"

#include "Legends.hlsl"
#include "AshMagic.hlsl"
#include "TreeMagic.hlsl"

float3 giltPrint(float2 p,float3 ray,float2 tilt,float margin,float pix,float3 spectrum,float light,bool front)
{
    int folk=(int)(_Relic+.5);
    bool power=folk>=2 && folk<=4 && front;
    bool artifact=folk>=2?!front:front;
    if(!front)ray.xz=-ray.xz;
    float2 uv=p/(2.*(cardSize-.012))+.5;
    if(folk==6)uv.x=.5*(uv.x+1.);
    float3 ink=(folk>=5 || artifact)?plateColour(_Artwork,uv):plateColour(_Reverse,uv);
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
    bool plate=(front && (folk==5 || folk>=7)) || (!front && (folk==2 || folk==4));
    if(plate)
    {
        // Reserve metallic response for the frame and the letterpress title.
        // The subject has its own local light, including weather and wear.
        float foilEdge=max(1.-smoothstep(.024,.090,margin),1.-smoothstep(-.69,-.54,p.y));
        float fibres=cloud(p*float2(115.,217.))-.5;
        float rub=cloud(p*18.+fibres*.34);
        float bevel=soft((margin-.034)*29.);
        c*=.972+.031*rub+.027*fibres;
        c+=.014*sheet;
        c*=1.-.18*(1.-rub)*bevel;
        if(_CardView.w>.5)
            c+=foilEdge*gilt*((key*.28+.088*ambient+ridge)*float3(1.,.85,.58)+grain*.41);
    }
    else if(_CardView.w>.5)
    {
        c*=.90+.09*light+.07*ambient;
        c+=gilt*((.37*key+.11*ambient+ridge)*float3(1.,.84,.52)+.092*tint);
        c+=gilt*grain*float3(1.,.82,.50);
        c+=sheet*.027;
        // A restrained diffraction band on the lacquer, separate from the foil.
        c+=tint*key*(.068+.074*brightness)+.033*light;
    }
    [branch] if(folk>=5)
    {
        [branch] if(front)c=lerp(c,chapterFace(p,ray,pix,c,folk,t),image);
        else c=chapterCompass(p,chapterDye(folk),t,folk,pix);
    }
    else if(power)
    {
        float3 group=RingsOfPower(p,ray,pix,c,folk);
        c=lerp(c,group,image);
    }
    else if(artifact && folk>=2)
    {
        float3 objectColour=c;
        [branch] if(folk==3)objectColour=StarlightRelic(p,ray,pix,c);
        else objectColour=OldKings(p,ray,pix,c,folk);
        c=lerp(c,objectColour,image);
    }
    else if(artifact)
    {
        c=lerp(c,AshMagic(p,t,ash,c,_CardTouch.xy,_CardTouch.z),image);
        c+=image*float3(1.,.51,.13)*cinders(p-.07*tilt,t,12.)*(.87+ash);
        c=lerp(c,castRing(p,ray,pix,c),image);
        c+=image*(1.+ash)*float3(1.,.435,.06)*cinders(p+.22*tilt+.347,t*1.43,7.);
    }
    else if(folk==1)
    {
        c=TreeMagic(p,t,ash,c,gilt,_CardTouch.xy,_CardTouch.z);
    }
    return c;
}
#endif
