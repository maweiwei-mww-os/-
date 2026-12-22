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
    float bevel=oathFacet(uv,folk==4?6.:(folk==2?8.:12.));
    float seat=max(bevel-.116+.34*max(0.,abs(p.z-.406)-.032),abs(p.z-.406)-.045);
    float gem=max(bevel+.65*abs(p.z-.46)-.098,abs(p.z-.46)-.051);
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
        float braid=soft(filigree*94.);
        float trace=soft((ridge-.031*abs(cos(phi*12.)))*106.);
        float pin=soft(q.y*93.)*pow(abs(cos(24.*phi)),10.);
        float etch=saturate(braid+.63*trace);
        float ribbon=.5+.5*sin(40.*phi+3.*n.y+.57*t);
        colour=lerp(metal,lerp(.11*gold,1.1*gold,ribbon),etch*.84);
        colour+=border*float3(.35,.24,.115)+.09*spec+pin*float3(.58,.51,.33);
        colour+=jewel*power*(.055+.38*etch+.16*border);
    }
    else if(part<1.5)
    {
        float grooves=.5+.5*cos(24.*atan2(q.y,q.x+.000001));
        colour=gold*(.78+.33*grooves);
        colour+=.34*soft(170.*(q.z-.44))+.19*soft(160.*(q.z-.402));
    }
    else
    {
        // Star-cut facets. The table and the pavilion refract different
        // parts of the lantern reflection as the card turns.
        float2 uv=q.xy*float2(.84,1.);
        float radial=length(uv);
        float az=atan2(uv.y,uv.x+.000001);
        float sides=folk==4?6.:(folk==2?8.:12.);
        float cell=az*sides/TWO_PI;
        float sector=floor(cell+.5);
        float crown=step(.064,radial);
        float cut=step(abs(frac(cell+.5)-.5),.48*abs(radial-.057)/.053);
        float spark=cos((sector+cut*.48+crown*.60)*TWO_PI*3./sides+5.*r.x+2.*r.y+t);
        float fire=.5+.5*spark;
        float core=soft(radial*22.);
        float raylet=pow(abs(cos(az*3.+t*.64)),14.)*core;
        float girdle=soft((radial-.071)*152.);
        colour=jewel*(.14+.67*fire+.16*core+.27*power);
        colour+=float3(.80,.95,1.)*(.14*girdle+.17*spec+.52*pow(fire,14.)+.32*raylet);
        colour+=power*core*(.32+.52*raylet);
    }
    return colour+fres*float3(.23,.205,.15);
}

float3 oathSignet(float2 local,float3 ray,float pix,float3 plate,int folk,int index,float strength,float hover)
{
    float t=_CardView.z;
    float phase=t*.79+index*1.72;
    float pitch=.793+.194*sin(phase)+strength*.058-hover*.10;
    float direction=((index&1)==0?1.:-1.);
    float roll=direction*(.34+t*(.41+.061*((uint)index%3u))+.155*sin(phase*.75))+strength*.26;
    float3 ro=jewelFrame(float3(local,-.027-.065*hover),pitch,roll);
    // At grazing angles the optical window limits radial displacement;
    // preserve the separation between the projected bezels.
    float3 incoming=normalize(float3(.42*ray.xy,min(ray.z,-1.40*length(ray.xy))));
    float3 rd=jewelFrame(incoming,pitch,roll);
    ro.xz=goldRotate(ro.xz,.50*sin(phase*.9));
    rd.xz=goldRotate(rd.xz,.50*sin(phase*.9));
    float nearT=-dot(ro,rd);
    float d=length(ro+nearT*rd);
    float3 jewel=oathJewel(folk,index);
    float shadow=soft(length(local+float2(.025,.071+.053*hover))*2.8);
    float3 c=plate*(1.-shadow*.42)+jewel*(.03+.125*strength+.13*hover)*soft(d*2.12);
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
    metal+=hover*(metal*.14+jewel*.075);
    return lerp(c,metal,1.-smoothstep(.02*pix,.84*pix,best));
}

float3 RingsOfPower(float2 p,float3 ray,float pix,float3 paper,int folk)
{
    int count=folk==3?3:(folk==4?7:9);
    float t=_CardView.z;
    float2 q=p-float2(0.,.254);
    float radius=length(q);
    float3 tint=folk==2?float3(.48,.72,1.):(folk==3?float3(.20,.90,.80):float3(1.,.49,.125));
    float orbit=folk==3?.305:.419;
    int satellites=folk==3?count:count-1;
    float drift=.204*t+.097*sin(t*.86)+.18*_Kindle;
    float nearest=100.;
    int chosen=0;
    float size=1.;
    float2 local=0.;
    float power=0.,hover=0.;
    // Keep the stations on a common moving axis. With the shortest pitch
    // of 45 degrees, even an enlarged outer band clears its neighbours.
    float2 cursor=_CardTouch.xy-float2(0.,.254);
    [loop] for(int i=0;i<count;i++)
    {
        bool centre=i==0 && folk!=3;
        float angle=drift+TWO_PI*(folk==3?i:i-1.)/satellites;
        float2 basePos=centre?float2(0.,0.):float2(sin(angle),cos(angle))*(orbit+.005*sin(t*1.5+i));
        basePos.y*=.963;
        float scale=folk==3?.413:(centre?.374:(folk==4?.279:.241));
        float reach=length(cursor-basePos)/scale;
        float focus=_CardTouch.z*(1.-smoothstep(.26,.588,reach));
        float lit=smoothstep(0.,.20,_Kindle-.80*i/(count-1.));
        basePos.y+=.013*focus;
        scale*=1.+.082*focus+.024*lit;
        float2 offset=(q-basePos)/scale;
        float dst=dot(offset,offset);
        if(dst<nearest)
        {
            nearest=dst;chosen=i;local=offset;size=scale;
            power=lit;hover=focus;
        }
    }
    // A travelling star touches each station and a fading trail follows it.
    float2 ellipse=float2(q.x,q.y/.963);
    float a=atan2(ellipse.x,ellipse.y+.000001)-drift;
    float phase=a*satellites;
    float phaseOffset=sin(phase)*.024;
    float band=length(ellipse)-orbit;
    float trace=band-phaseOffset;
    float width=max(pix,.0017);
    float chain=soft(trace/width)+.54*soft((band+phaseOffset)/width);
    float beacon=a-t*.88-1.28*_Kindle;
    float pulse=soft(sin(beacon*.5)*7.5);
    float stars=pow(saturate(cos(phase*2.+PI)),12.)*soft(band*121.);
    float level=max(_Kindle,_CardTouch.w*.32);
    float3 c=paper+chain*(float3(.24,.19,.102)+tint*(.13+.18*level));
    c+=tint*(.39+.31*level)*pulse*soft(trace*55.);
    c+=(.43+.57*tint)*(.57*pulse*chain+.38*stars);
    c+=tint*((.047+.084*level)*soft(radius*3.6)+cinders(q,t*.47,13.)*(.37+.62*level));
    // Elven leaves, forged hexagons and the spokes of a silver wheel.
    float magic;
    if(folk==3)
    {
        float blossom=abs(cos(3.*a+.63*t));
        float stem=radius-.147*blossom*level;
        magic=soft(stem*152.)+.24*soft(stem*34.);
    }
    else if(folk==4)
    {
        float hex=radius*cos((frac(a*6./TWO_PI+.5)-.5)*TWO_PI/6.);
        float beat=hex-.219-.061*frac(.67*t);
        magic=soft(beat*105.)*soft((beat-hex+.249)*40.)+.64*soft((hex-.284)*187.);
    }
    else
    {
        float spokes=soft(sin(phase*.5)*radius*109.);
        float flash=soft((frac(radius*3.6-.98*t)-.5)*7.);
        magic=spokes*(.58+flash)*smoothstep(.09,.18,radius)*(1.-smoothstep(.28,.44,radius));
    }
    c+=tint*level*(.34*magic+.21*soft((radius-.59*level)*27.));
    if(nearest<.67)
    {
        c=oathSignet(local,ray,pix/size,c,folk,chosen,power,hover);
        // As each oath answers, a glint crosses the band then fades.
        float flash=4.*power*(1.-power);
        float sweep=soft((local.x-.4*local.y+.52-1.04*power)*13.);
        c+=(.44+.56*tint)*flash*(.088+.34*sweep)*(1.-smoothstep(.35,.58,length(local)));
    }
    return c;
}
#endif
