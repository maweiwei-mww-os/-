#ifndef TRADEWIND_OATHS
#define TRADEWIND_OATHS

// The order on a seal also determines how the activation travels through it.
// The elves bear three different stones. The smaller human and dwarf bands
// orbit a larger signet; neither the setting nor the gems are part of the ink.
float3 oathJewel(int folk,int i)
{
    if(folk==3)
        return i==0?float3(.66,.92,1.):(i==1?float3(.14,.51,1.):float3(1.,.16,.07));
    if(folk==4)return lerp(float3(1.,.12,.025),float3(1.,.72,.11),frac(i*.418));
    return lerp(float3(.24,.48,1.),float3(.70,.91,1.),frac(i*.61));
}

float oathFacet(float2 q,float count)
{
    float angle=atan2(q.y,q.x+.000001);
    return length(q)*cos((frac(angle*count/TWO_PI+.5)-.5)*TWO_PI/count);
}

float2 oathField(float3 p,int folk)
{
    float2 shape=float2(length(p.xz)-.394,p.y);
    if(folk==4)shape.x=oathFacet(p.xz,10.)-.384;
    float width=folk==3?.062:(folk==4?.103:.083);
    float2 box=abs(shape)-float2(.031,width)+.016;
    float band=length(max(box,0.))+min(0.,max(box.x,box.y))-.016;
    // Shoulders widen toward the bezel, which rises out of the ring.
    float2 uv=p.xy*float2(.84,1.);
    float bevel=folk==3?length(uv):oathFacet(uv,folk==4?6.:8.);
    float seat=max(bevel-.114,abs(p.z-.406)-.045);
    float gem=max(bevel+.61*abs(p.z-.46)-.098,abs(p.z-.46)-.051);
    float setting=min(band,seat);
    return float2(min(setting,gem),gem<setting?2.:(seat<band?1.:0.));
}

float3 oathShade(float3 q,float3 rd,float3 n,float part,int folk,float3 jewel,float power,float t)
{
    float3 r=reflect(rd,n);
    float fres=pow(1.-saturate(dot(-rd,n)),3.);
    float phi=atan2(q.x,q.z);
    float3 gold=gildedReflection(r,.14*sin(phi*58.),0.);
    float3 silver=dot(gold,float3(.36,.54,.10))*float3(.85,.97,1.13);
    float3 metal=folk==2?lerp(silver,gold,.18):gold;
    if(folk==3 && jewel.y>.8)metal=lerp(silver,gold,.10);
    if(folk==4)metal*=float3(1.,.845,.72);
    float spec=soft(7.*(r.x+.48*r.z-.35*sin(t)));
    float3 colour=metal;
    if(part<.5)
    {
        float ridge=abs(q.y);
        float edge=folk==3?.04:(folk==4?.077:.057);
        float border=soft(110.*(ridge-edge));
        float filigree=abs(q.y-.036*sin(phi*18.));
        if(folk==4)filigree=abs(ridge-.072*abs(frac(phi*5.1)-.5));
        float braid=soft(filigree*98.);
        colour=lerp(metal,lerp(.17*gold,1.1*gold,saturate(.6+.55*sin(40.*phi))),braid*.77);
        colour+=border*float3(.35,.24,.115)+.09*spec;
        colour+=jewel*power*(.18+.60*braid+.33*border);
    }
    else if(part<1.5)
    {
        colour=gold*1.07;
        colour+=.28*soft(170.*(q.z-.44));
    }
    else
    {
        // Star-cut facets. The table and the pavilion refract different
        // parts of the lantern reflection as the card turns.
        float facet=floor(atan2(q.y,q.x+.000001)*1.91);
        float radial=length(q.xy);
        float gleam=.56+.44*cos(facet*3.68+4.*r.x+2.*r.y+t);
        float core=soft(radial*18.);
        colour=jewel*(.19+.71*gleam+core*.36+power*.54);
        colour+=(.1+.56*power)*core+spec*.37+soft((gleam-1.)*32.)*.39;
    }
    return colour+fres*float3(.23,.205,.15);
}

float3 oathSignet(float2 local,float3 ray,float pix,float3 plate,int folk,int index,float strength)
{
    float t=_CardView.z;
    float phase=t*.79+index*1.72;
    float pitch=.865+.205*sin(phase)+strength*.145;
    float roll=((index&1)==0?1.:-1.)*.34+.19*sin(phase*.75);
    if(folk==4)roll*=.60;
    float3 ro=jewelFrame(float3(local,-.027),pitch,roll);
    float3 incoming=normalize(float3(.45*ray.xy,min(ray.z,-.74*length(ray.xy))));
    float3 rd=jewelFrame(incoming,pitch,roll);
    ro.xz=goldRotate(ro.xz,.29*sin(phase*.9));
    rd.xz=goldRotate(rd.xz,.29*sin(phase*.9));
    float nearT=-dot(ro,rd);
    float d=length(ro+nearT*rd);
    float3 jewel=oathJewel(folk,index);
    float shadow=soft(length(local+float2(.025,.071))*2.8);
    float3 c=plate*(1.-shadow*.42)+jewel*(.045+.19*strength)*soft(d*2.12);
    if(d>.55)return c;
    float range=sqrt(max(.0,.55*.55-d*d));
    float dist=nearT-range;
    float best=1.,at=dist,part=0.;
    [loop] for(int k=0;k<42;k++)
    {
        float2 field=oathField(ro+dist*rd,folk);
        if(field.x<best){best=field.x;at=dist;part=field.y;}
        if(field.x<pix*.046 || dist>nearT+range)break;
        dist+=max(.12*pix,field.x*.83);
    }
    if(best>pix)return c;
    float3 pos=ro+rd*at;
    float2 e=float2(.0008,0.);
    float3 normal=normalize(float3(
        oathField(pos+e.xyy,folk).x-oathField(pos-e.xyy,folk).x,
        oathField(pos+e.yxy,folk).x-oathField(pos-e.yxy,folk).x,
        oathField(pos+e.yyx,folk).x-oathField(pos-e.yyx,folk).x)+float3(0.,0.,1.e-8));
    float3 metal=oathShade(pos,rd,normal,part,folk,jewel,strength,phase);
    return lerp(c,metal,1.-smoothstep(.02*pix,.84*pix,best));
}

float3 RingsOfPower(float2 p,float3 ray,float pix,float3 paper,int folk)
{
    int count=folk==3?3:(folk==4?7:9);
    float t=_CardView.z;
    float2 q=p-float2(0.,.254);
    float radius=length(q);
    float3 tint=folk==2?float3(.48,.72,1.):(folk==3?float3(.20,.90,.80):float3(1.,.49,.125));
    float orbit=folk==3?.278:.407;
    float nearest=100.;
    int chosen=0;
    float size=1.;
    float2 local=0.;
    float power=0.;
    // Only the closest signet needs a 3D intersection. Resolve placement
    // before tracing so the cost does not grow by nine ray marches per pixel.
    [loop] for(int i=0;i<count;i++)
    {
        bool centre=i==0 && folk!=3;
        float angle=TWO_PI*(folk==3?i/3.:(i-1.)/(count-1.));
        angle+=.078*sin(.55*t)+.19*_Kindle;
        float2 basePos=centre?float2(0.,0.):float2(sin(angle),cos(angle))*(orbit+.008*sin(t*1.5+i));
        basePos.y*=.96;
        basePos.y+=.009*sin(t*1.53+2.*i);
        float scale=folk==3?.459:(centre?.408:(folk==4?.302:.255));
        float lit=smoothstep(0.,.18,_Kindle-.82*i/(count-1.));
        float2 offset=(q-basePos)/(scale*(1.+lit*.045));
        float dst=dot(offset,offset);
        if(dst<nearest)
        {
            nearest=dst;chosen=i;local=offset;size=scale;power=lit;
        }
    }
    // Fine moving engraved orbits with a pulse of light through the knots.
    float a=atan2(q.y,q.x+.000001);
    float phase=a*(folk==4?6.:(folk==2?8.:3.))+t*.58;
    float pattern=abs(radius-orbit-.028*sin(phase));
    float filigree=soft(pattern/max(pix,.0016))+.57*soft((radius-orbit+.022*sin(phase))/max(pix,.0013));
    float wave=soft((radius-.61*_Kindle)*17.)*_Kindle;
    float sparks=cinders(q,t*.47,13.);
    float3 c=paper+filigree*(float3(.29,.21,.105)+_Kindle*tint*.5);
    c+=tint*(wave*.32+(.085+_Kindle*.18)*soft(radius*3.6)+sparks*(.5+_Kindle));
    if(nearest<.67)
    {
        c=oathSignet(local,ray,pix/size,c,folk,chosen,power);
        // As each oath answers, a glint crosses the band then fades.
        float flash=4.*power*(1.-power);
        float sweep=soft((local.x-.4*local.y+.52-1.04*power)*13.);
        c+=(.44+.56*tint)*flash*(.18+.45*sweep)*(1.-smoothstep(.35,.58,length(local)));
    }
    return c;
}
#endif
