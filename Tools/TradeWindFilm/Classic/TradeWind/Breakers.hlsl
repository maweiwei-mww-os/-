#ifndef TRADE_SURF
#define TRADE_SURF

float4 _Wake[16];
float4 _Beacons[5];

// A smooth funnel with a raised shoulder. The derivative warps the sky,
// surface glints and foam in the same place as the visible depression.
float3 eddyProfile(float2 offset)
{
    float r2=dot(offset,offset);
    float rim=.044*r2-1.;
    return 1.22*exp(-.032*r2)*float3(rim,2.*offset*(.044-.032*rim));
}

// SeaSwell.Height on the CPU uses the same wave vectors, deep water dispersion
// and second harmonic. The other two outputs are the analytic X,Z derivatives.
float3 offshoreField(float2 p,float t,float storm,float range)
{
    const float4 kx=float4(.227,.310,.153,.889), kz=float4(.091,-.248,.572,.478);
    float4 phase=p.x*kx+p.y*kz-t*float4(1.549,1.973,2.410,3.146);
    float4 s,c;
    sincos(phase,s,c);
    float4 a=float4(.321,.184,.107,.056)+storm*float4(.461,.235,.140,.067);
    // Fade geometric detail *before* the expanding grid undersamples it.
    a*=1.-smoothstep(float4(58,44,34,23),float4(117,88,67,52),range);
    float curvature=.115*(1.+storm);
    float4 d=a*c*(1.+2.*curvature*s);
    float3 field=float3(dot(a,s+curvature*(s*s-.5)),dot(d,kx),dot(d,kz));
    [branch] if(_Rescue.x==2.)
        field+=eddyProfile(p-_Eddies.xy)+eddyProfile(p-_Eddies.zw);
    return field;
}
float offshoreY(float2 p,float t,float storm)
{
    return offshoreField(p,t,storm,0.).x;
}
Stroke waveVert(InputV a)
{
    Stroke o;
    float3 p=mul(unity_ObjectToWorld,float4(a.p,1)).xyz;
    float range=length(a.p.xz);
    float3 field=offshoreField(p.xz,_Wind.x,_Squall.x,range);
    p.y=field.x;
    if(_Hall.x>.5) p.y=.18*oceanY(p.xz,_Wind.x)*(1.-smoothstep(33,128,range));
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
    float age=frac(seed.x+t*(.94+.58*seed.w));
    float2 d=frac(uv)-.5-.43*(seed.yz-.5);
    float r=max(.001,length(d));
    float edge=(r-.256*age)*32.;
    float pulse=1.-smoothstep(.04,.19,abs(age-.14));
    float inner=gaussian(edge+1.22);
    float outer=gaussian(edge);
    float envelope=(1.-age)*smoothstep(.0,.13,age);
    return float3(d/r*(outer-inner)*.19,outer*.57+pulse*inner)*envelope;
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
    float2 disturbance=lateral/max(.001,ribbon)*gain*(-.34*ridge*wing+.11*train);
    float bubbles=gain*(ridge*.92+train*.48+churn*(.75+tuft));
    return float4(max(bow*1.23,bubbles),max(bow,gain*(ridge+train*.43+churn)),disturbance);
}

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
    float pier=abs(p.x+25.-23.*clamp(round((p.x+25.)/23.),-1.,1.));
    return min(coast,max(pier-1.7,abs(p.y-39.)-10.));
}

float3 seaMarks(float3 col,float2 p,float m,float t)
{
    float edge=abs(length(p)-282.+m*3.+sin(t*2));
    col=lerp(col,float3(.86,.98,.98),1.-smoothstep(.3,1.1,edge));
    float ringInk=0;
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
    return lerp(col,float3(1.,.886,.289),ringInk*(1.-step(.5,_Rescue.x)));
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
            *lerp(1.,float3(.3,.47,.72),_Pickup.y)
            *lerp(1.,float3(.61,.75,.87),_Squall.x);
    return obj;
}

float4 breakers(Stroke i):SV_Target
{
    if(_Hall.x>.5) return lagoon(i);
    float2 p=i.p.xz;
    float t=_Wind.x, dusk=_Wind.w, night=_Pickup.y, storm=_Squall.x;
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
    slope+=smallWaves*(.82+.37*_Breeze.z+.44*storm);
    float drops=0.;
    [branch] if(_Squall.y>.002 && fine>.001)
    {
        float3 rings=rainRings(p*1.31,t)+rainRings(crossSea*1.86+1.71,t*1.22);
        float strength=fine*_Squall.y;
        slope+=rings.xy*strength;
        drops=rings.z*strength;
    }
    float4 wash=0.;
    bool hasTrail=_Runner.y<.5 && (_Wind.y>.001 || (_Wake[1].z>.001 && t-_Wake[1].w<6.1));
    [branch] if(hasTrail && dot(q,q)<52.*52.) wash=wakeWash(p,along,side,m,t);
    slope+=wash.zw;
    float3 n=normalize(float3(-slope.x,1.,-slope.y));
    float3 ray=reflect(-v,n);
    float3 sunRay=normalize(float3(.985,lerp(.31-.158*dusk,.233,night),.67));
    float ndv=saturate(dot(n,v));
    float trace=(1.-_Runner.y)*(1.-smoothstep(.6,1.19,length(float2(along*.161,side*.438))));
    float shade=shadow(i.p);
    float cloud=seaOctave((p-_Sun.xz*i.p.y/max(.2,_Sun.y))*.0117
        -t*float2(.081,.033)-.43*_Breeze.xy).r;
    float sunlit=(1.-shade)*(1.-.86*storm)*(1.-.67*_Squall.z)*(1.-.25*smoothstep(-.14,.13,cloud));

    // Approximate two trips through the water column. The cosines account
    // for the sun and view rays bending towards the normal at the interface.
    float coast=shoreRange(p);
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
    float peak=i.p.y/(.668+.903*storm);
    float face=dot(slope,sunRay.xz);
    float backlight=saturate(-dot(v.xz,sunRay.xz));
    float scatter=saturate(.41+.43*peak-.79*face+.13*swell.r-.32*cloud);
    float3 body=lerp(float3(.009,.204,.368),float3(.013,.61,.704),scatter);
    body+=float3(.017,.172,.114)*backlight*smoothstep(-.04,.78,peak);
    body=lerp(body,bottom,transmittance);
    body*=lerp(1.,float3(1.22,.673,.78),dusk);
    body+=float3(.055,.015,.033)*dusk;
    body*=lerp(1.,float3(.64,.386,.523),night);
    body+=float3(.008,.012,.046)*night;
    body*=lerp(1.,float3(.71,.605,.689),storm);
    body*=1.-.52*shade;
    body*=1.-.64*trace;
    body+=float3(.028,.113,.18)*_Squall.w;

    // Dielectric Fresnel (air to water, n=1.333). This illustration pass
    // uses display colours, so mix approximate radiances and convert back.
    float grazing=1.-ndv;
    float fresnel=.02037+.97963*grazing*sqrTE(grazing*grazing);
    float4 obj=objectReflection(i.p,v,ray,distanceToEye);
    float3 env=obj.rgb+cloudLight(ray)*(1.-obj.a);
    float3 col=sqrt(max(0.,lerp(body*body,env*env,fresnel)));

    // The glint follows the disk in the sky, including the sunset and moon.
    float error=max(0.,1.-dot(ray,sunRay));
    float gloss=lerp(.0048,.0025,night)+.006*(1.-fine);
    float core=1.-smoothstep(.57*gloss,1.48*gloss,error);
    float halo=exp2(-error*31.);
    float3 gold=lerp(float3(1.,.962,.74),float3(1.,.666,.254),dusk);
    gold=lerp(gold,float3(.51,.891,1.),night);
    float sparkle=(core+.241*halo)*sunlit*(1.-obj.a)*(1.-trace);
    col=lerp(col,gold,saturate(sparkle));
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
    float breaker=coast+2.5*m-.83*sin(t*2.21+.26*coast)+.57*i.p.y;
    float shore=(1.-smoothstep(.9,5.4,breaker))*(.52+.36*chop.y);
    shore+=.56*gaussian((breaker-3.36)*1.92);
    // Thin aerated lips at the leading edge of a breaker. Interlocking patches
    // shear along the wind instead of painting a white disc over each summit.
    float crestMask=smoothstep(.38-.18*storm,.89-.18*storm,peak+.4*face+.41*chop.z);
    float smallCell=abs(ripple.z+.28*chop.w+.23*lace.y);
    float web=1.-smoothstep(.018,.14+.16*span,smallCell);
    float spill=saturate(.45+1.87*face+.37*swell.z+.85*ripple.x+.28*lace.z);
    float steep=crestMask*(.27+.36*spill+.29*web);
    float energy=max(wash.x,max(shore,steep))*(1.-smoothstep(84.,183.,distanceToEye));
    float filaments=.26*chop.w+.31*ripple.y+.38*lace.x;
    float froth=smoothstep(.47,.84,energy+filaments*fine+(m-.5)*.51)*smoothstep(.14,.5,energy);
    froth*=lerp(1.,.62+.38*web,saturate(crestMask-wash.x));
    float glow=saturate(wash.y*1.56+.49*shore+.29*steep);
    float3 bubbles=lerp(float3(.186,.861,.819),float3(.953,.869,.345),max(_Power.z,_Pickup.z)*.85);
    bubbles=lerp(bubbles,float3(.025,.748,.867),night);
    col=lerp(col,bubbles,glow*saturate(.53+.39*chop.x+.27*ripple.x));
    col+=float3(.006,.298,.37)*night*glow*(1.04+lace.w);
    float3 foam=lerp(float3(.943,1.,.958),float3(1.,.851,.683),dusk);
    foam=lerp(foam,lerp(float3(.196,.539,.73),float3(.515,.98,.993),glow),night);
    foam*=1.-.236*shade-.18*storm;
    col=lerp(col,foam,saturate(froth+.74*drops));
    if(_Runner.y<.5)col=seaMarks(col,p,m,t);
    [branch] if(_Rescue.x>=.5) col=distressSea(col,p,t,m,distanceToEye);
    col=lerp(col,marineMist(-v),seaVeil(distanceToEye,i.p.y));
    return float4(col,-distanceToEye);
}
#endif
