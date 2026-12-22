#ifndef TRADE_WIND_STAR_COMPASS
#define TRADE_WIND_STAR_COMPASS

// Widths are in half-card heights. Keep hairlines from swelling at glancing angles.
float scStroke(float d,float w,float aa)
{
    return saturate((w+aa-abs(d))/(2.*aa))*min(1.,2.*w/(w+aa));
}

float scDiamond(float2 q,float2 radii)
{
    return (dot(abs(q),rcp(radii))-1.)*min(radii.x,radii.y);
}

float3 StarCompass(float2 p,float light,float3 spectrum)
{
    float aa=max(.00015,.54*length(fwidth(p)));
    float2 q=abs(p);
    float r=length(q);
    float angle=atan2(min(q.x,q.y),max(max(q.x,q.y),.00001));
    float3 ink=float3(.026,.070,.17);
    float3 blue=float3(.045,.22,.42);
    float3 gold=lerp(float3(.78,.51,.19),float3(1.,.88,.54),
                     .5+.5*sin(11.*p.x-6.*p.y+3.*light));
    gold+=light*(.10+.24*spectrum);

    // Interlocking arcs in staggered rows of scalloped sea silk.
    float x=abs(frac(p.x/.148)-.5)*.148;
    float other=.074-x;
    float dy=max(sqrt(max(0.,.075*.075-x*x)),
                 sqrt(max(0.,.075*.075-other*other))-.05);
    float wave=frac((p.y-dy)*10.+.5)-.5;
    float weave=.72*scStroke(wave*.10,.0014,aa)+.38*scStroke(abs(wave)*.10-.009,.0011,aa);
    float3 c=lerp(ink,blue,.18+.20*cos(4.*r)+.48*weave);

    // A mirrored pair of astrolabe bows joins the compass to each end seal.
    float bow=length(q-float2(.575,.955));
    float arc=scStroke(abs(bow-.586)-.011,.0018,aa);
    float seal=length(q-float2(0,.784));
    float trim=max(scStroke(seal-.079,.0025,aa),scStroke(seal-.101,.0013,aa));
    trim=max(trim,scStroke(scDiamond(float2(q.x,q.y-.784),float2(.146,.166)),.0027,aa));
    float endStar=scDiamond(float2(q.x,q.y-.784),float2(.046,.074));
    trim=max(trim,1.-smoothstep(-aa,aa,endStar));
    float2 edge=float2(.64,.925)-q;
    float corner=length(edge);
    float inset=min(min(edge.x,edge.y),corner-.124);
    trim=max(trim,scStroke(inset,.0032,aa));
    trim=max(trim,scStroke(inset+.017,.0012,aa));
    trim=max(trim,scStroke(corner-.071,.0017,aa));
    trim=max(trim,1.-smoothstep(-aa,aa,scDiamond(edge-.042,float2(.022,.036))));
    trim=max(trim,arc*smoothstep(0.,aa,inset));
    c=lerp(c,gold,.86*trim);

    // Engraved chapter ring. Use the distance to each spoke in card units.
    c=lerp(c,ink+.50*blue*(1.-smoothstep(.1,.52,r)),1.-smoothstep(.536-aa,.536+aa,r));
    float rings=scStroke(abs(r-.528)-.012,.002,aa);
    rings=max(rings,scStroke(r-.448,.004,aa));
    rings=max(rings,scStroke(abs(r-.397)-.010,.0016,aa));
    rings=max(rings,scStroke(r-.250,.0025,aa));
    float major=abs(sin(12.*angle))*r/12.;
    float minor=abs(sin(60.*angle))*r/60.;
    float ticks=max(scStroke(major,.0037,aa)*scStroke(r-.485,.028,aa),
                    scStroke(minor,.0018,aa)*scStroke(r-.501,.012,aa));
    float lace=scStroke(abs(r-.322)-.053*abs(cos(16.*angle)),.0017,aa*2.);
    c=lerp(c,gold,max(max(rings,ticks),.56*lace));

    // Two crossed four-point stars. Each needle is faceted along its spine.
    float2 diag=float2(p.x+p.y,p.y-p.x)*.70710678;
    float d=scDiamond(diag,float2(.355,.086));
    d=min(d,scDiamond(diag.yx,float2(.355,.086)));
    float g=min(scDiamond(p,float2(.494,.094)),scDiamond(p.yx,float2(.494,.094)));
    float side=smoothstep(-aa,aa,sign(p.x*p.y)*min(q.x,q.y));
    float cut=smoothstep(-aa,aa,sign(diag.x*diag.y)*min(abs(diag.x),abs(diag.y)));
    float3 bronze=float3(.44,.22,.085)+.31*light*spectrum;
    c=lerp(c,lerp(bronze,gold,cut),1.-smoothstep(-aa,aa,d));
    c=lerp(c,gold,scStroke(d,.003,aa));
    c=lerp(c,ink,1.-smoothstep(.007-aa,.007+aa,g));
    c=lerp(c,lerp(bronze,gold+.14,side),1.-smoothstep(-aa,aa,g));
    c=lerp(c,gold+.16,scStroke(g,.0028,aa));
    c=lerp(c,ink,1.-smoothstep(.062-aa,.062+aa,r));
    c=lerp(c,gold,max(scStroke(r-.061,.004,aa),scStroke(r-.043,.002,aa)));
    c=lerp(c,float3(.13,.89,.95)+light*spectrum,1.-smoothstep(.028-aa,.028+aa,r));
    return saturate(c+.13*light*spectrum);
}
#endif
