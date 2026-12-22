#ifndef TRADE_SURF
#define TRADE_SURF

float4 _Wake[16];
float4 _Beacons[5];
float4 _Dive, _FlowMap;
sampler2D _Below, _FlowBed;
float4 reefFlow(float2 p)
{
    float2 uv=p*_FlowMap.zw+_FlowMap.xy;
    float2 margin=min(uv,1.-uv);
    return tex2Dlod(_FlowBed,float4(saturate(uv),0,0))*saturate(min(margin.x,margin.y)*23.);
}

// This derivative and SeaSwell.EddyHeight must locate the same funnel.
float3 eddyProfile(float2 offset)
{
    float r2=dot(offset,offset);
    float rim=.044*r2-1.;
    return 1.22*exp(-.032*r2)*float3(rim,2.*offset*(.044-.032*rim));
}

// Nearest waterfall in metres. Non-overlapping radii let whole screen tiles
// outside the canals skip all nine distance calculations.
float2 basinOffset(float2 p)
{
    if(p.y < -110.)return p-float2(12.,-123.08);
    if(p.x > -88.)return 99.;
    if(p.y < 61.)
    {
        if(p.x< -115.)return p-(p.y<20.5?float2(-129.43,13.5):float2(-130.81,27.5));
        return p-(p.y<34.?float2(-99.55,20.5):float2(-102.04,48.5));
    }
    if(p.y<116.)return p-(p.y<89.5?float2(-119.06,80.):float2(-156.94,99.));
    return p-(p.y<150.?float2(-99.76,135.):float2(-135.94,164.));
}

// An impulse lifts a leading rim and pulls down the surface immediately
// behind it. Differentiate that same profile for the refracted glints.
float3 waveImpulse(float2 offset,float radius,float frequency,float power)
{
    float r=max(.001,length(offset));
    float x=(r-radius)*frequency;
    return float3(x,(1.-2.*x*x)*frequency*offset/r)*power*exp(-x*x);
}

// SeaSwell.Surface on the CPU uses the same wave vectors, deep water dispersion
// and second harmonic. The other two outputs are the analytic X,Z derivatives.
float3 offshoreField(float2 p,float t,float storm,float range)
{
    const float4 kx=float4(.227,.310,.153,.889), kz=float4(.091,-.248,.572,.478);
    float4 phase=p.x*kx+p.y*kz-t*float4(1.549,1.973,2.410,3.146);
    float4 s,c;
    sincos(phase,s,c);
    float4 windAlign=.62+.49*saturate(_Breeze.x*float4(.928,.781,.258,.881)+_Breeze.y*float4(.372,-.625,.966,.474));
    float4 a=float4(.321,.184,.107,.056)+storm*(.8+.28*_Breeze.z)*float4(.56,.29,.201,.078)*windAlign;
    // Fade geometric detail *before* the expanding grid undersamples it.
    a*=1.-smoothstep(float4(58,44,34,23),float4(117,88,67,52),range);
    float curvature=.115+.193*storm;
    float4 d=a*c*(1.+2.*curvature*s);
    float3 field=float3(dot(a,s+curvature*(s*s-.5)),dot(d,kx),dot(d,kz));
    // Two slightly different periods create wave groups that run offshore
    // well beyond the wind chop and break in sets as they enter the bay.
    float2 sx=float2(.131,.164),sz=float2(.043,-.027),rs,rc;
    sincos(p.x*sx+p.y*sz-t*float2(1.163,1.277),rs,rc);
    float2 weight=storm*storm*float2(.56,.29)*(1.-smoothstep(107.,237.,range));
    float2 ds=weight*rc*(1.+2.*curvature*rs);
    field+=float3(dot(weight,rs+curvature*(rs*rs-.5)),dot(ds,sx),dot(ds,sz));
    // The arcades are a breakwater. Mirror this attenuation on the hull.
    float channel=(1.-smoothstep(10.,26.,abs(p.x+115.)))*smoothstep(-12.,12.,p.y)*(1.-smoothstep(49.,68.,p.y));
    float harbour=(1.-smoothstep(49.,66.,abs(p.x+28.)))*smoothstep(10.,35.,p.y)*(1.-smoothstep(61.,75.,p.y));
    field*=1.-max(.64*channel,.56*harbour*storm);
    [branch] if(_Song.x>.5)
    {
        [unroll] for(int k=0;k<5;k++)
        {
            float4 ring=_SongRings[k];
            float radius=k<2?ring.z:4.5*(_Song.w-ring.z)+.65;
            field+=waveImpulse(p-ring.xy,radius,k<2?.63:1.15,ring.w*(k<2?1.24:.59));
        }
    }
    if(_EventWave.w>0. && _EventWave.z>=0.)
        field+=waveImpulse(p-_EventWave.xy,_EventWave.z,.38,.4*_EventWave.w);
    if(_Impact.w>0. && _Impact.z>=0. && _Impact.z<2.2)
        field+=waveImpulse(p-_Impact.xy,_Impact.z*6.,.79,.73*_Impact.w*(1.-smoothstep(.22,2.2,_Impact.z)));
    float2 outflow=basinOffset(p);
    [branch] if(dot(outflow,outflow)<81.)
    {
        float r=max(length(outflow),.001);
        float ring,grad;
        sincos(r*2.64-t*6.23,ring,grad);
        field+=.126*(1.-smoothstep(1.,9.,r))*float3(ring,2.64*grad*outflow/r);
    }
    [branch] if(_Rescue.x==2.)
        field+=(1.-.85*_EddyEase)*(eddyProfile(p-_Eddies.xy)+eddyProfile(p-_Eddies.zw));
    return field;
}
float offshoreY(float2 p,float t,float storm)
{
    return offshoreField(p,t,storm,0.).x;
}

Stroke sprayLip(InputV a)
{
    Stroke o=(Stroke)0;
    o.pos=float4(0,0,0,1);
    if(_Squall.x<.31 || _Hall.x>.5)return o;
    float2 box=floor(float2(unity_ObjectToWorld._m03,unity_ObjectToWorld._m23)*.5)+a.p.xz;
    float4 seed=tex2Dlod(_GrainTex,float4((box+.5)/256.,0,0));
    float life=frac(_Wind.x*1.52+seed.x);
    float2 start=(box+seed.yz)*2.;
    float reach=length(a.p.xz);
    float3 sampleField=offshoreField(start,_Wind.x-life*.658,_Squall.x,reach*2.);
    float thrust=smoothstep(.36,.95,_Squall.x)*smoothstep(.37,1.28,sampleField.x-.52*dot(_Breeze.xy,sampleField.yz));
    thrust*=1.-smoothstep(17.,24.,reach);
    if(thrust<.02)return o;
    float scale=thrust*(.45+.55*seed.w);
    float2 drift=(_Breeze.xy*(.9+1.65*seed.z)-sampleField.yz*.56)*life;
    float rise=life*(1.-life);
    float3 pointWS=float3(start.x+drift.x,sampleField.x+(.42+3.1*scale)*rise-.31*life*life,start.y+drift.y);
    float3 tangent=float3(_Breeze.x,.91-1.91*life,_Breeze.y);
    float3 lateral=normalize(cross(tangent,_Forward)+float3(.0001,.0001,0));
    float size=scale*rise;
    pointWS+=size*(a.wind.x>2.5?tangent*1.23:(a.wind.x>1.5?lateral:-lateral)*.29);
    o.pos=mul(_Film,float4(pointWS,1));
    o.p=pointWS;
    o.kind=1.;
    o.c=lerp(float3(.54,.78,.85),float3(.93,.99,1.),seed.y);
    return o;
}
Stroke waveVert(InputV a)
{
    [branch] if(a.wind.x>.5)return sprayLip(a);
    Stroke o;
    float3 p=mul(unity_ObjectToWorld,float4(a.p,1)).xyz;
    float range=length(a.p.xz);
    float3 field=offshoreField(p.xz,_Wind.x,_Squall.x,range);
    p.y=field.x;
    if(_Hall.x>.5)
    {
        float2 st=p.xz;
        float t=_Wind.x;
        float ripple=.23*sin(dot(st,float2(.51,.65))-t*2.12)
            +.17*sin(dot(st,float2(-.88,.42))+t*1.56)+.095*sin(dot(st,float2(.24,-1.43))+t*2.2);
        p.y=.18*ripple*(1.-smoothstep(33.,128.,range));
    }
    o.p=p;
    o.n=float3(-field.y,1,-field.z);
    o.c=1.;
    o.kind=0;
    o.pos=mul(_Film,float4(p,1));
    return o;
}

// All four channels of the project's small filtered noise texture are independent.
float4 seaOctave(float2 p)
{
    float2 f=frac(p);
    p+=f*f*(3.-2.*f)-f;
    return tex2Dlod(_GrainTex,float4((p+.5)/256.,0,0))-.5;
}

// One droplet at a time per world cell. Short-lived pairs of rings bend the
// local normal, even when their sky reflection is darker than their surroundings.
float3 rainRings(float2 uv,float t)
{
    float4 seed=tex2Dlod(_GrainTex,float4((floor(uv)+.5)/256.,0,0));
    float age=frac(seed.x+t*(1.34+.77*seed.w));
    float2 d=frac(uv)-.5-.31*(seed.yz-.5)-.027*_Breeze.xy*age;
    float r=max(.001,length(d));
    float edge=(r-.284*age)*37.;
    float pulse=1.-smoothstep(.04,.19,abs(age-.14));
    float inner=gaussian(edge+1.22);
    float outer=gaussian(edge);
    float envelope=(1.-age)*smoothstep(.0,.13,age);
    return float3(d/r*(outer-inner)*.235,outer*.61+pulse*inner)*envelope;
}

// Each wake station has a timestamp and a speed. The nearest point on the
// curved trail gives the age and local heading of a detached wave after a turn.
float4 wakeWash(float2 p,float along,float side,float m,float t)
{
    float tuft=m-.5;
    float bowWidth=1.57-.057*sqrTE(max(0.,along));
    float bowDist=abs(abs(side)-bowWidth+.49*tuft);
    float bow=(1.-smoothstep(.11,.82,bowDist))*smoothstep(-4.5,.75,along)
        *(1.-smoothstep(4.27,5.46,along))*saturate(_Wind.y*1.53);
    float travelled=0., nearest=1e4;
    float3 stamp=0;
    float2 lateral=0;
    [loop] for(int k=0;k<15;k++)
    {
        float4 a=_Wake[k], b=_Wake[k+1];
        if(t-a.w>=6.1) break;
        float2 edge=b.xy-a.xy;
        float l2=dot(edge,edge);
        if(l2<.0001) continue;
        float u=saturate(dot(p-a.xy,edge)/l2);
        float2 delta=(p-a.xy)-u*edge;
        float d2=dot(delta,delta);
        float len=sqrt(l2);
        if(d2<nearest)
        {
            nearest=d2;
            lateral=delta;
            stamp=float3(travelled+len*u,lerp(a.zw,b.zw,u));
        }
        travelled+=len;
    }
    float aft=max(0.,stamp.x-2.);
    float spread=1.51+aft*.338;
    float age=max(t-stamp.z,0.);
    float gain=(1.-smoothstep(1.4,6.1,age))*smoothstep(.0,3.,stamp.x)
        *stamp.y*saturate(1.-aft/37.);
    float ribbon=sqrt(nearest);
    float wing=ribbon-spread-.38*age+tuft*(.91+aft*.037);
    float ridge=gaussian(wing/(.61+aft*.039));
    float train=gaussian((wing-1.16-.075*aft)*3.4);
    float churn=gaussian(ribbon/(1.36+aft*.155))*smoothstep(.6,5.1,aft);
    float2 normal=lateral/max(.001,ribbon);
    float2 disturbance=normal*gain*(-.34*ridge*wing+.11*train);
    // A secondary set of transverse crests remains with the water as the
    // boat turns, using the travelled distance on its historical course.
    float ribs=sin(aft*2.23-age*4.41+tuft*2.3+ribbon*.41);
    disturbance+=normal*(gain*churn*(.128*ribs+.051));
    disturbance+=float2(-_Boat.w,_Boat.z)*bow*(side<0.?-.14:.14);
    float bubbles=gain*(ridge*.92+train*.48+churn*(.75+tuft));
    return float4(max(bow*1.26,bubbles+gain*churn*ribs*.22),max(bow,gain*(ridge+train*.43+churn)),disturbance);
}

#include "OuterCoast.hlsl"
// Approximate bathymetry in chart coordinates. Terrace edges match the islands,
// pier ends and the two support rocks of the shark arch.
float shoreRange(float2 p)
{
    float coast=length((p-float2(45,51))*float2(.72,1))-18.;
    coast=min(coast,length(p-float2(12,-142))-21.);
    coast=min(coast,length(p-float2(156,-97))-21.5);
    coast=min(coast,length(p-float2(210,73))-22.);
    coast=min(coast,length(p-float2(-157.54,-27.62))-8.);
    coast=min(coast,length(p-float2(-144.46,-56.38))-8.);
    coast=min(coast,max(abs(p.x+28.)-46.,abs(p.y-57.)-18.));
    coast=min(coast,length(p-float2(87,60))-12.);
    coast=min(coast,length(p-float2(119,57))-12.);
    float offset=abs(p.x+115.);
    float canal=max(20.9-offset,abs(p.y-27.)-25.);
    coast=min(coast,max(canal,offset-33.));
    float j=clamp(round((p.y-3.)/7.),0.,7.);
    float2 pillar=abs(float2(offset-(14.7+3.76*sin(j*.448799)),p.y-3.-7.*j))-float2(1.61,1.2);
    if(j!=5.)coast=min(coast,max(pillar.x,pillar.y));
    coast=min(coast,max(abs(offset-14.9)-3.3,abs(p.y-38.)-3.9));
    coast=min(coast,max(abs(p.x+72.5)-12.2,abs(p.y-39.4)-1.8));
    float pier=abs(p.x+25.-23.*clamp(round((p.x+25.)/23.),-1.,1.));
    return outerShore(p,min(coast,max(pier-1.7,abs(p.y-39.)-10.)));
}

float3 seaMarks(float3 col,float2 p,float m,float t)
{
    float edge=abs(length(p)-(max(285.,_OuterLimit)-3.)+m*3.+sin(t*2));
    col=lerp(col,float3(.86,.98,.98),1.-smoothstep(.3,1.1,edge));
    if(_Rescue.x>.5 || _Weft.w>.5) return col;
    float ringInk=0.;
    [unroll] for(int j=0;j<5;j++)
    {
        float4 mark=_Beacons[j];
        float age=t-mark.w;
        float r=length(p-mark.xy);
        float width=mark.z>.5?age*12.:5.4+.74*sin(t*2.9);
        float ring=abs(r-width+.81*(m-.5));
        float pulse=(1.-smoothstep(.09,.42,ring))*lerp(1.,1.-smoothstep(.1,1.38,age),mark.z);
        ringInk=max(ringInk,pulse);
    }
    return lerp(col,float3(1.,.886,.289),ringInk);
}

// A plane reflection is a projection in the mirrored camera. Perturb with
// the difference from a flat-water ray, so a flat patch makes no UV shift.
float4 objectReflection(float3 p,float3 v,float3 ray,float range)
{
    float2 uv=filmUV(mul(_Film,float4(p.x,0,p.z,1)));
    float3 delta=ray*float3(1,-1,1)+v;
    float2 bend=float2(dot(delta,_Right),dot(delta,_Up));
    bend/=max(float2(dot(_Right,_Right),dot(_Up,_Up)),.01);
    #if UNITY_UV_STARTS_AT_TOP
        bend.y=-bend.y;
    #endif
    uv+=clamp(bend*(2.25/(12.+range)),-.082,.082);
    float fade=saturate((.5-max(abs(uv.x-.5),abs(uv.y-.5)))*44.);
    // The reflection target is cleared to transparent black. Sampling the
    // bilinear alpha as coverage avoids cutting holes in pale objects.
    float4 obj=tex2Dlod(_Mirror,float4(saturate(uv),0,0))*fade;
    obj.rgb*=lerp(float3(.92,.96,1.),float3(1.,.79,.64),_Wind.w)
            *lerp(1.,float3(.3,.47,.72),_Vista.x)
            *lerp(1.,float3(.61,.75,.87),_Squall.x);
    return obj;
}

#include "StarCurrent.hlsl"

// The long swell is shared with the hull. The four shorter trains only
// change shading. Keep their wave vectors in world space as the wind veers.
float2 windRiffles(float2 p,float t,float footprint,float2 warp)
{
    const float4 kx=float4(4.1,8.4,14.1,-9.8);
    const float4 kz=float4(2.8,-4.9,7.8,26.3);
    const float4 invK=float4(.20145,.10284,.06206,.03563);
    float4 phase=kx*p.x+kz*p.y-float4(6.98,9.77,12.58,16.59)*t;
    float4 c=cos(phase+warp.xyxy*float4(1.1,1.6,2.1,3.4));
    float4 aligned=saturate(.44+.56*(_Breeze.x*kx+_Breeze.y*kz)*invK);
    float4 weight=(1.-smoothstep(.52,2.31,footprint/invK))*(.43+.64*aligned);
    float4 d=c*weight*float4(.041,.036,.028,.021)*invK;
    return float2(dot(kx,d),dot(kz,d));
}

// Reproject using the same lens as the world pass. The input vector points
// from the eye to an arbitrary point on a reflected or transmitted ray.
float2 waterUV(float3 delta)
{
    float2 screen=float2(dot(delta,_Right),dot(delta,_Up));
    screen/=max(float2(dot(_Right,_Right),dot(_Up,_Up)),.001);
    return .5+.5*screen/max(.001,dot(delta,_Forward));
}
float waterMargin(float2 uv)
{
    float2 clipEdge=abs(uv-.5);
    return 1.-smoothstep(.439,.499,max(clipEdge.x,clipEdge.y));
}

// A submerged camera sees the reef reflected in the underside of the
// ripples. Test actual signed ranges from before the interface was drawn.
// Misses and rays outside the view smoothly resolve to deep-water scatter.
float3 reefReturn(float3 result,float3 offset,float3 dir)
{
    float best=0.;
    float3 found=0.;
    float stepWS=1.15;
    [unroll] for(int i=0;i<4;i++)
    {
        float3 candidate=offset+dir*stepWS;
        float2 uv=waterUV(candidate);
        float4 plate=tex2Dlod(_Below,float4(saturate(uv),0,0));
        float range=max(.001,length(candidate));
        float heightWS=_Eye.y+candidate.y*(plate.a/range);
        float weight=waterMargin(uv)*smoothstep(.14,.69,-heightWS);
        float tolerance=.56+.29*stepWS;
        weight*=1.-smoothstep(.17*tolerance,tolerance,abs(plate.a-range));
        found=lerp(found,plate.rgb,step(best,weight));
        best=max(best,weight);
        stepWS*=1.94;
    }
    float visibility=best*smoothstep(.04,.41,-dir.y)*.28;
    return lerp(result,found*float3(.42,.79,.85),visibility);
}

float3 submergedGlass(float3 p,float3 v,float3 ns,float span,float4 chop,float4 ripple,float4 lace,float turbulence)
{
    // Water to air. Handle grazing incidence explicitly so the critical
    // angle follows the waves and the outside of Snell's window is a mirror.
    const float eta=1.333;
    float incident=saturate(dot(ns,-v));
    float discriminant=1.-eta*eta*(1.-incident*incident);
    float transmitted=sqrt(max(discriminant,0.));
    float rs=(eta*incident-transmitted)/max(.001,eta*incident+transmitted);
    float rp=(incident-eta*transmitted)/max(.001,incident+eta*transmitted);
    float passLight=(1.-.5*(rs*rs+rp*rp))*smoothstep(0.,.049+.17*min(span,.44),discriminant);
    float3 bent=-eta*v+(transmitted-eta*incident)*ns;
    float3 reflected=reflect(-v,ns);
    float3 offset=p-_Eye;
    float3 sunRay=normalize(float3(_Sun.x*.55,.87,_Sun.z*.55));
    float light=saturate(dot(-v,sunRay));
    float3 nightTint=lerp(1.,float3(.17,.37,.55),_Vista.x);
    float3 lighting=nightTint*lerp(1.,.51,_Squall.x);
    float3 deep=lerp(float3(.008,.086,.158),float3(.01,.316,.385),saturate(reflected.y+1.03));
    float rippleEdge=1.-smoothstep(.028,.25,span);
    float2 caustic=chop.xz+.49*ripple.yx+.22*lace.zw;
    float seam=min(abs(caustic.x),abs(caustic.y));
    float focus=exp2(-seam*47.)+.24*exp2(-seam*13.);
    float field=saturate(.42+.72*dot(ns.xz,sunRay.xz)+.79*chop.y+.28*ripple.x);
    float horizon=smoothstep(.29,.718,incident);
    deep+=float3(.042,.257,.263)*field*(.4+.6*field);
    deep+=float3(.21,.56,.52)*focus*(.06+.24*field+.25*horizon)*rippleEdge;
    deep*=lighting;
    [branch] if(passLight<.97 && reflected.y<-.04 && span<.48)
        deep=reefReturn(deep,offset,reflected);
    float3 col=deep;
    [branch] if(passLight>.001)
    {
        float2 uv=waterUV(offset+bent*32.);
        float4 through=tex2Dlod(_Below,float4(saturate(uv),0,0));
        float skyMask=waterMargin(uv)*smoothstep(length(offset)+.2,length(offset)+1.,through.a);
        float3 vault=lerp(float3(.63,.845,.901),float3(.181,.585,.824),saturate(bent.y))*lighting;
        float3 sky=lerp(vault,through.rgb,skyMask*.91);
        // The disk is compact in air, and wide forward scattering in water
        // remains visible even when its centre is outside the camera frustum.
        float highlight=exp2(-max(0.,1.-dot(_Disk.xyz,bent))*246.);
        sky=sky*float3(.76,.96,1.)+lighting*float3(.067,.158,.135);
        sky+=lighting*float3(1.,.897,.646)*highlight*1.18;
        col=lerp(deep,sky,passLight);
    }
    float shadowing=.32*shadow(p)+.17*(shadow(p+float3(.11,0,.05))+shadow(p-float3(.11,0,.05))
                     +shadow(p+float3(-.05,0,.11))+shadow(p-float3(-.05,0,.11)));
    float haze=.025+.24*pow(light,9.)+.31*pow(light,42.);
    float edge=exp2(-abs(discriminant)*14.)*(.1+.18*field);
    col+=float3(.46,.91,1.)*lighting*(haze+edge)*(1.-.67*shadowing);
    col+=float3(.058,.149,.173)*lighting*turbulence;
    return col*(1.-.34*shadowing)+float3(.22,.33,.45)*_Squall.w;
}

float4 breakers(Stroke i):SV_Target
{
    if(_Hall.x>.5) return lagoon(i);
    if(i.kind>.5)
    {
        float d=distance(_Eye,i.p);
        float3 spindrift=i.c*lerp(float3(.82,.92,1.),float3(.45,.81,.95),_Vista.x);
        return float4(lerp(spindrift,marineMist(normalize(i.p-_Eye)),seaVeil(d,i.p.y)),-d);
    }
    float2 p=i.p.xz;
    float t=_Wind.x, dusk=_Wind.w, night=_Vista.x, storm=_Squall.x;
    float distanceToEye=max(.01,distance(_Eye,i.p));
    float3 v=(_Eye-i.p)/distanceToEye;
    float2 q=p-_Boat.xy;
    float along=dot(q,_Boat.zw), side=dot(q,float2(-_Boat.w,_Boat.z));

    // Directional chop, capillaries and entrained air live on different scales.
    // Filter by the footprint on the sea rather than the camera distance alone.
    float2 texel=fwidth(p);
    float span=max(texel.x,texel.y);
    float fine=1.-smoothstep(.08,.44,span);
    float medium=1.-smoothstep(.31,1.4,span);
    float2 st=mul(float2x2(.928,.372,-.372,.928),p);
    float4 swell=seaOctave(st*float2(.28,.17)-t*float2(.55,.12));
    float4 chop=seaOctave(st*float2(.95,.37)+swell.yz*.88-t*float2(1.28,.19));
    float2 crossSea=mul(float2x2(.83,-.554,.554,.83),p);
    float4 ripple=seaOctave(crossSea*float2(2.65,1.14)+swell.zw*1.36+chop.xy*.9-t*float2(2.15,.21));
    float4 lace=seaOctave(p*5.6+chop.zw*1.9+ripple.xy*.81-t*float2(1.65,.93));
    float m=.5+.31*swell.y+.37*chop.z+(.23*ripple.w+.09*lace.y)*fine;
    float2 slope=-i.n.xz;
    float2 smallWaves=medium*(chop.xy*.141+swell.xz*.069)
        +fine*(ripple.xy*.135+lace.xz*.059+_Breeze.xy*chop.y*.067);
    smallWaves+=windRiffles(p,t,span,.84*swell.xy+.78*chop.wz)*(.73+.42*swell.w);
    slope+=smallWaves*(.82+.37*_Breeze.z+.66*storm);
    float drops=0.;
    [branch] if(_Squall.y>.002 && fine>.001)
    {
        float3 rings=rainRings(p*.73,t)+rainRings(crossSea*1.56+1.71,t*1.22);
        float strength=fine*_Squall.y;
        slope+=rings.xy*strength;
        drops=rings.z*strength;
    }
    float4 wash=0.;
    bool hasTrail=_Runner.y<.5 && (_Wind.y>.001 || (_Wake[1].z>.001 && t-_Wake[1].w<6.1));
    [branch] if(hasTrail && dot(q,q)<52.*52.) wash=wakeWash(p,along,side,m,t);
    slope+=wash.zw;
    float pulse=0.,crash=0.,pool=0.;
    [branch] if(_EventWave.w>0. && _EventWave.z>=0.)
    {
        float d=length(p-_EventWave.xy)-_EventWave.z+(m-.5)*1.15;
        pulse=(gaussian(d*.91)+.52*gaussian((d+3.25)*1.27)+.26*gaussian((d+9.6)*.12))*_EventWave.w;
    }
    [branch] if(_Impact.w>0. && _Impact.z>=0. && _Impact.z<2.2)
    {
        float r=length(p-_Impact.xy);
        float d=r-6.*_Impact.z+1.65*(m-.5);
        crash=(gaussian(d*.83)+gaussian(r*.29))*_Impact.w*(1.-smoothstep(.22,2.2,_Impact.z));
    }
    float2 basin=basinOffset(p);
    [branch] if(dot(basin,basin)<100.)
    {
        float r=length(basin);
        float disc=r+.83*(m-.5);
        float rings=.5+.5*cos(2.64*disc-6.23*t);
        pool=(1.-smoothstep(1.5,9.,disc))*(.17+.69*rings*rings+.59*(1.-smoothstep(.9,3.7,disc)));
        // Aerated water bends its own reflection as it leaves a fall.
        slope+=.57*pool*(chop.xz+swell.xy*.33);
    }
    float3 n=normalize(float3(-slope.x,1.,-slope.y));
    if(_Dive.x>.5 && _Eye.y<2.3 && (dot(i.n,v)<0. || (_Dive.y>.96 && _Eye.y<-.32)))
    {
        float3 ns=normalize(lerp(i.n,n,.79));
        float3 ceiling=submergedGlass(i.p,v,ns,span,chop,ripple,lace,wash.y+pool+drops);
        return float4(ceiling,-distanceToEye);
    }
    float3 ray=reflect(-v,n);
    float3 sunRay=_Disk.xyz;
    float ndv=saturate(dot(n,v));
    float trace=(1.-_Runner.y)*(1.-smoothstep(.6,1.19,length(float2(along*.161,side*.438))));
    float shade=shadow(i.p);
    shade*=1.-.35*smoothstep(41.,153.,distanceToEye);
    float cloud=seaOctave((p-_Sun.xz*i.p.y/max(.2,_Sun.y))*.0117
        -t*float2(.081,.033)-.43*_Breeze.xy).r;
    if(_CloudBand.y>0.)cloud=.68*(cloudOcclusion(i.p)-.5);
    float sunlit=(1.-shade)*(1.-.86*storm)*(1.-.67*_Squall.z)*(1.-.25*smoothstep(-.14,.13,cloud));

    // Approximate two trips through the water column. The cosines account
    // for the sun and view rays bending towards the normal at the interface.
    float coast=shoreRange(p);
    // Turbulent fingers of white water gather on the outer shelves rather than
    // tracing the collision disc. Leave the canal and quay break untouched.
    float outerBreak=0.;
    [branch] if(dot(p,p)>255.*255. && coast<19.)
    {
        float shoal=noise2(.19*p+.31*chop.xy);
        float broken=noise2(.58*p+shoal*1.37+.36*ripple.xy);
        outerBreak=(1.-smoothstep(8.,19.,coast))*smoothstep(.128,.81,.63*shoal+.37*broken);
        coast+=(1.-smoothstep(9.,19.,coast))*(2.18+5.6*(shoal-.5)+2.61*(broken-.5));
    }
    float sandbank=noise2(p*.067)+.39*noise2(p*.142+1.97);
    float shelf=max(.6,1.35+.39*coast+2.74*(sandbank-.68)+.69*i.p.y);
    float path=shelf*(1.34+rsqrt(.438+.562*ndv*ndv));
    float3 transmittance=exp2(-path*float3(.531,.217,.259));
    float3 bottom=float3(.76,.956,.77)*(.79+.27*sandbank);
    [branch] if(shelf<9.)
    {
        float2 bed=p-(.69*shelf)*(v.xz+.27*n.xz);
        float lines=abs(noise2(bed*.99+.39*t+slope)-noise2(bed*1.45-.29*t));
        float caustics=1.-smoothstep(.009,.021+.28*span,lines);
        bottom+=caustics*sunlit*.27*medium*(1.-smoothstep(6.,9.,shelf));
    }
    float peak=i.p.y/(.668+.68*storm+.39*storm*storm);
    float face=dot(slope,sunRay.xz);
    float backlight=saturate(-dot(v.xz,sunRay.xz));
    float scatter=saturate(.41+.43*peak-.79*face+.13*swell.r-.32*cloud);
    float3 body=lerp(float3(.006,.142,.229),float3(.008,.534,.568),scatter);
    body+=float3(.017,.162,.126)*backlight*smoothstep(-.04,.78,peak);
    body=lerp(body,bottom,transmittance);
    body*=lerp(1.,float3(1.22,.673,.78),dusk);
    body+=float3(.055,.015,.033)*dusk;
    body*=lerp(1.,float3(.64,.386,.523),night);
    body+=float3(.008,.012,.046)*night;
    body*=lerp(1.,float3(.71,.605,.689),storm);
    body*=1.-.42*shade;
    body*=1.-.64*trace;
    body+=float3(.028,.113,.18)*_Squall.w;
    [branch] if(_Dive.x>.5 && distanceToEye<76.)
    {
        float2 uv=filmUV(mul(_Film,float4(i.p,1.)));
        // Estimate thickness on the original ray, then project along the
        // transmitted ray. A bell grazing the surface displaces by pixels,
        // whereas the floor beneath it shifts by metres. Fade back to the
        // original sample at the screen edge or in front of an occluder.
        float4 original=tex2Dlod(_Below,float4(uv,0,0));
        float3 bent=refract(-v,n,.75019);
        float depth=max(0.,original.a-distanceToEye);
        float opticalDepth=min(5.8,depth*max(.15,dot(-v,bent)));
        float2 distortion=waterUV(i.p-_Eye+bent*opticalDepth)-uv;
        float2 sampleUV=uv+distortion*(.8*rsqrt(1.+190.*dot(distortion,distortion)));
        float4 nextLayer=tex2Dlod(_Below,float4(saturate(sampleUV),0,0));
        float valid=waterMargin(sampleUV)*smoothstep(.015,.23,nextLayer.a-distanceToEye);
        valid*=1.-smoothstep(82.,124.,nextLayer.a);
        float4 bed=lerp(original,nextLayer,valid);
        float pathLength=max(0.,bed.a-distanceToEye);
        float visibility=smoothstep(.01,.21,pathLength)*(1.-smoothstep(10.,32.,pathLength));
        visibility*=smoothstep(.034,.43,ndv)*(1.-smoothstep(42.,76.,distanceToEye));
        float4 current=reefFlow(p);
        float3 clarity=exp2(-pathLength*float3(.219,.101,.089))*(.97-.57*storm);
        float3 through=lerp(body,bed.rgb,clarity);
        float3 silt=lerp(float3(.62,.596,.37),float3(.18,.31,.35),night);
        through=lerp(through,silt,current.b*.67);
        body=lerp(body,through,visibility);
    }

    // Dielectric Fresnel (air to water, n=1.333). This illustration pass
    // uses display colours, so mix approximate radiances and convert back.
    float grazing=1.-ndv;
    float fresnel=.02037+.97963*grazing*sqrTE(grazing*grazing);
    float4 obj=objectReflection(i.p,v,ray,distanceToEye);
    float3 env=obj.rgb+cloudLight(ray)*(1.-obj.a);
    [branch] if(_Song.x>.5)
        env+=polarLight(ray,0.)*(1.-obj.a)*.82;
    fresnel=saturate(fresnel+.115*obj.a*(1.-fresnel));
    float3 col=sqrt(max(0.,lerp(body*body,env*env,fresnel)));

    // The glint follows the disk in the sky, including the sunset and moon.
    float error=max(0.,1.-dot(ray,sunRay));
    float gloss=lerp(.00135,.00091,night)+.0019*storm+.0042*(1.-fine);
    float core=exp2(-error/gloss);
    float halo=exp2(-error*57.);
    float3 gold=lerp(float3(1.,.962,.74),float3(1.,.666,.254),dusk);
    gold=lerp(gold,float3(.51,.891,1.),night);
    if(_Song.x>.5)
    {
        core=1.-smoothstep(.002,.014,error);
        gold=float3(1.15,.894,.618);
    }
    float sparkle=(1.14*core+.202*halo)*sunlit*(1.-obj.a)*(1.-trace);
    col=lerp(col,gold,saturate(sparkle));
    col+=gold*core*core*sunlit*.46*(1.-obj.a);
    col+=float3(.36,.102,.018)*dusk*halo*sunlit;
    [branch] if(_Squall.w>.001)
    {
        float sn,cs;
        sincos(_Breeze.w,sn,cs);
        float spark=abs(dot(ray.xz,float2(-sn,cs)));
        col+=float3(.46,.69,.97)*_Squall.w*exp2(-spark*18.)*saturate(dot(ray.xz,float2(cs,sn)));
    }

    // A moving line of shore break, with aerated turquoise water below
    // white filaments. Offshore crests spill more often as wind builds.
    float breaker=coast+2.5*m-(.83+.76*storm)*sin(t*2.21+.26*coast)+.57*i.p.y;
    float shore=(1.-smoothstep(.9,5.4,breaker))*(.52+.36*chop.y);
    shore+=.56*gaussian((breaker-3.36)*1.92);
    float backwash=gaussian((breaker-2.+1.57*sin(.87*t+coast*.91+swell.z))*1.32);
    shore+=backwash*(.31+.39*storm)+.46*storm*(1.-smoothstep(1.,5.,coast));
    shore*=1.-outerBreak*.79;
    // Thin aerated lips at the leading edge of a breaker. Interlocking patches
    // shear along the wind instead of painting a white disc over each summit.
    float crestMask=smoothstep(.38-.18*storm,.89-.18*storm,peak+.4*face+.41*chop.z);
    float smallCell=abs(ripple.z+.28*chop.w+.23*lace.y);
    float web=1.-smoothstep(.018,.14+.16*span,smallCell);
    float spill=saturate(.45+1.87*face+.37*swell.z+.85*ripple.x+.28*lace.z);
    // The leading lip breaks into white foam where a travelling swell turns
    // steep under the wind, independent of where the sun happens to be.
    float windFace=-dot(_Breeze.xy,slope);
    float roll=smoothstep(.18,.61,peak*.78+.95*windFace+.38*swell.w+.26*chop.x);
    float streaks=1.-smoothstep(.021,.18,abs(swell.w+.39*chop.y+.18*ripple.w));
    float steep=crestMask*(.27+.36*spill+.29*web)
        +storm*roll*(.59+.31*streaks+.31*web+.39*spill);
    float driven=max(max(crash,pool),max(wash.x,max(shore,steep)));
    float energy=driven*(1.-smoothstep(84.+47.*storm,183.+89.*storm,distanceToEye));
    float filaments=.26*chop.w+.31*ripple.y+.38*lace.x;
    float froth=smoothstep(.47,.84,energy+filaments*fine+(m-.5)*.51)*smoothstep(.14,.5,energy);
    froth*=lerp(1.,.62+.38*web,saturate(crestMask-wash.x));
    [branch] if(energy>.12 && span<.16)
    {
        // A stretched cellular rim survives after the denser foam drains.
        // Advect both noise layers with swell, shear and the actual wake.
        float2 drift=p+chop.xy*.28+swell.zw*.42+wash.zw*.23-t*.18*_Breeze.xy;
        float4 cells=seaOctave(drift*float2(6.3,8.5)+lace.yz*.49);
        float gap=min(abs(cells.x+.56*lace.w),abs(cells.z+.33*ripple.y));
        float rim=1.-smoothstep(.009,.059+.42*span,gap);
        float holes=smoothstep(.03,.26,gap);
        float aeration=smoothstep(.12,.61,energy)*(1.-smoothstep(.04,.16,span));
        float gleam=(.19+.32*web)*rim+.22*smoothstep(.25,.44,cells.y);
        froth=lerp(froth,max(froth*(1.-.52*holes),gleam),aeration);
    }
    float glow=saturate(wash.y*1.42+.49*shore+.29*steep+.87*pool+.77*crash);
    float3 bubbles=lerp(float3(.214,.695,.664),float3(.025,.621,.731),night);
    bubbles=lerp(bubbles,float3(.953,.869,.345),max(_Power.z,_Pickup.z)*.85);
    col=lerp(col,bubbles,glow*saturate(.53+.39*chop.x+.27*ripple.x)*(1.-.42*night));
    float3 foam=lerp(float3(.943,1.,.958),float3(1.,.851,.683),dusk);
    foam=lerp(foam,lerp(float3(.196,.539,.73),float3(.515,.98,.993),glow),night);
    foam*=1.-.236*shade-.18*storm;
    col=lerp(col,foam,saturate(froth+.77*drops));
    // The hydrophone plume lights individual plankton colonies. Their
    // distribution is advected by chop, not attached to the moving hull.
    float response=saturate(.72*wash.y+.14*shore+.32*pool+.52*crash+.31*steep+.68*drops+.77*pulse);
    [branch] if(night>.01 && response>.012 && medium>.01)
    {
        float4 cell=seaOctave(p*float2(5.8,6.2)+swell.zy*1.1+chop.yz*.54+t*float2(-.29,.34));
        float clusters=smoothstep(-.25,.23,swell.x+chop.z*.82+.22*ripple.w);
        float sparks=smoothstep(.16,.39,cell.x+.16*cell.z+.12*ripple.z)*fine;
        float strand=1.-smoothstep(.03,.12,abs(cell.y+.48*chop.w));
        float blue=clamp(.53+1.68*swell.y+chop.x+.37*cell.z,0.,1.);
        float3 plankton=lerp(float3(.16,.087,.76),float3(.01,.93,.76),blue);
        float flecks=(sparks*(.85+clusters)+strand*.21*fine+.27*clusters+.13)*response;
        col+=night*medium*((plankton+float3(.02,.09,.28))*flecks+float3(.018,.09,.22)*response);
    }
    col+=pulse*lerp(float3(.19,.6,.49),float3(.13,.87,.83),night)*(.86+.55*chop.y+.43*lace.x);
    // Lanterns scatter down the illuminated pillars and the lighthouse beam skims the sea.
    float beamAngle=t*.48;
    float2 axis=float2(cos(beamAngle),sin(beamAngle));
    float2 fromLight=p-float2(48,48);
    float ribbon=abs(dot(fromLight,float2(-axis.y,axis.x)))+.7*chop.w;
    float beam=(1.-smoothstep(.3,6.7,ribbon))*smoothstep(5.,31.,dot(fromLight,axis))
        *(1.-smoothstep(48.,119.,length(fromLight)));
    col+=night*beam*float3(.69,.36,.076)*(.37+.36*lace.y+.32*m);
    float sparks=smoothstep(.72,.91,m)*smoothstep(.15,.44,peak);
    col+=float3(.13,.93,.87)*night*sparks*(1.-smoothstep(21.,61.,distanceToEye));
    [branch] if(_Pickup.w>.5) col=seaMarks(col,p,m,t);
    [branch] if(_Rescue.x>.5) col=distressSea(col,p,t,m,distanceToEye);
    [branch] if(_Landfall.z>.5)
    {
        float2 tile=p-_Landfall.xy;
        float rr=length(tile);
        float theta=atan2(tile.y,tile.x+.00001);
        float turn=theta*12.+t*.41;
        float foot=rr-_Landfall.w+.42*chop.x;
        float gild=gaussian(foot*3.6)+.54*gaussian((foot+1.06)*5.2);
        float hands=pow(saturate(.5+.5*cos(turn)),16.)*gaussian((foot+1.)*.59);
        float stars=pow(saturate(.5+.5*cos(5.*turn)),6.)*gaussian((foot+.47)*6.);
        float lift=frac(t*.32+rr/12.);
        float pulseLine=gaussian((lift-.5)*14.)*smoothstep(0.,6.,rr)*(1.-smoothstep(7.,12.,rr));
        float3 metal=lerp(float3(.99,.416,.092),float3(1.,.894,.381),m);
        col+=(metal*(gild+hands+stars)+float3(.11,.78,1.)*.45*pulseLine)*(1.-.54*col);
    }
    [branch] if(_Loom.x>.001)
        col=weaveStarSea(col,p,t,span,slope,v.xz,swell.xz+chop.zw*.35,wash.y,pulse,trace);
    [branch] if(_Song.x>.5)col=songWater(col,p,ray,peak,wash.y,chop.z,lace.y,span);
    col=lerp(col,distantWater(-v),seaVeil(distanceToEye,i.p.y));
    return float4(col,-distanceToEye);
}
#endif
