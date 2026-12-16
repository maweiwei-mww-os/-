#ifndef TRADE_STAR_CURRENT
#define TRADE_STAR_CURRENT

// Chapter IV. The course is measured on the XZ plane. Refraction only displaces
// the light underneath the surface; the luminous banks stay on the playable edges.
float harvestAxis(float x)
{
    float u=saturate(x/140.);
    return -55.*smoothstep(0.,1.,u)+12.*sin(TWO_PI*u)*sin(PI*u);
}

// One revolution is exactly 192 pattern metres. Both the school and its seeds
// wrap on that period so a fish swims across the atan2 cut without popping.
float2 starShoal(float2 course,float t,float span)
{
    float2 cells=(course-float2(4.8*t,0.))*float2(1./6.,1./3.5);
    float2 id=floor(cells);
    id.x=frac(id.x/32.)*32.;
    float4 seed=tex2Dlod(_GrainTex,float4((id+.5)/256.,0,0));
    float2 q=(frac(cells)-.5-(seed.xy-.5)*.51)*float2(6.,3.5);
    float phase=t*(4.+2.*seed.z)+seed.x*TWO_PI;
    float scale=.58+.58*seed.w;
    q/=scale;
    q.y+=.21*sin(phase*.51)+(.055-.11*q.x)*sin(phase+q.x*4.);
    // A bright head tapers to a shifting tail. A handful of the shoal are
    // single glints, with a tiny transverse arc catching the sun.
    float outline=max(abs(q.x)-.36,abs(q.y)-(.155+.162*q.x)*(1.-saturate(q.x*3.)));
    float tail=max(abs(q.x+.513)-.165,abs(q.y)+.47*(q.x+.33));
    float d=lerp(length(q)-.084,min(outline,tail),step(.55,seed.z));
    float aa=.017+.65*span/scale;
    float spark=1.-smoothstep(-aa,aa,d);
    float gleam=gaussian(length(q*float2(1.25,2.65)));
    return float2(spark,gleam)*(.51+.49*sin(phase*.71))*(1.-smoothstep(.085,.36,span));
}

// The narrow surface tracery and the deeper drifting schools have separate
// motion. The latter slide under the surface as the camera moves.
float3 starRibbon(float theta,float side,float halfWidth,float arc,float parallax,
                  float2 ripple,float t,float span,float pulse)
{
    float2 axis=float2(theta*(192./TWO_PI),side);
    float refraction=ripple.x*.55+ripple.y*.32;
    float thread=side+refraction;
    float depth=side+parallax+refraction*2.;
    float aa=min(.85,span*.7);
    float bank=abs(thread)-halfWidth;
    float inlay=1.-smoothstep(-1.7,1.5,bank);
    float drift=theta*6.-t*1.65;
    float run=frac((drift+abs(side)*.36)/TWO_PI+.5)-.5;
    float crest=gaussian(run*14.);
    float cable=sin(theta*8.-1.27*t+refraction);
    float braid=depth-2.8*cable;
    float fibre=gaussian(braid*.51)+.63*gaussian((braid+.72)*2.3);
    float other=depth+3.8*sin(theta*7.-t+1.74);
    float silk=gaussian(other*.36)+.48*gaussian((other-.67)*2.);
    float lobe=sin(theta*11.-t*.88+side*.62);
    float cap=1.-smoothstep(.046,.28+aa,abs(bank));
    float foam=gaussian(bank*.59);
    float lace=gaussian((bank+1.8+.74*lobe)*2.2);
    float vein=gaussian((bank+4.+1.3*cable)*1.06);
    float flicker=saturate(.52+.33*lobe+.38*ripple.y);
    float tracery=cap*(.33+.22*flicker)+.22*foam+.38*lace*flicker+.19*vein;
    float energy=.47+.11*sin(t*1.8+theta*5.)+.2*_Weft.z+.27*_Weft.y;
    float3 blue=float3(.087,.19,.79),jade=float3(.013,.85,.79);
    float3 brass=float3(1.,.495,.103),gold=float3(1.,.808,.34);
    float3 dye=lerp(jade,brass,arc);
    // Keep the reflected hull, whitecaps and sky readable through the band.
    float3 light=lerp(blue,brass,arc)*(.124*inlay+.13*silk);
    light+=dye*(tracery+inlay*(.087+.076*flicker+.156*fibre));
    float middle=gaussian(thread*.59);
    float spine=gaussian((thread-.21*cable)*1.81);
    light+=lerp(float3(.19,.944,.9),gold,arc)*
        ((.194*middle+.21*spine)*energy+inlay*(.185+.62*middle)*crest);
    light+=inlay*pulse*float3(.17,.47,.29)*.4;
    [branch] if(span<.36 && inlay>.002)
    {
        float2 fish=starShoal(axis+float2(refraction,depth-side),t,span);
        light+=inlay*gold*(.96*fish.x+.23*fish.y);
    }
    return light*(.93+.29*ripple.x+.26*_Weft.y);
}

float3 weaveStarSea(float3 c,float2 p,float t,float span,float2 slope,float2 viewXZ,
                    float2 ripple,float wash,float pulse,float trace)
{
    float2 q=p-_Spindle.xy;
    float r=length(q),radial=r-_Spindle.z;
    bool harvest=_Weft.w<1.5;
    bool finale=_Weft.w>2.5;
    if(r>55. && (!harvest || p.x< -15. || p.x>155. || p.y< -80. || p.y>29.)
       && !(finale && _Loom.w<8. && r<140.))return c;
    float2 refractXZ=-.88*viewXZ+.62*clamp(slope,-.5,.5);
    float3 emission=0;
    float bed=0.;
    float3 amber=float3(1.,.602,.14);
    float3 mint=float3(.11,.947,.78);
    [branch] if(harvest)
    {
        float width=10.+6.*_Weft.y;
        float lateral=p.y-harvestAxis(p.x);
        float mask=smoothstep(-13.,.2,p.x)*(1.-smoothstep(139.,151.,p.x));
        mask*=1.-smoothstep(width+3.,width+7.,abs(lateral));
        [branch] if(mask>.001)
        {
            float theta=p.x*(TWO_PI/192.);
            emission=mask*starRibbon(theta,lateral,width,0.,refractXZ.y,ripple,t,span,pulse);
            bed=mask*(1.-smoothstep(width,width+4.,abs(lateral)));
        }
    }
    [branch] if(r<55.)
    {
        float theta=atan2(q.y,q.x+.00001);
        float sweep=_Spindle.w;
        float sense=sweep<0.?-1.:1.;
        // Fold about the midpoint of the signed arc. This also works across
        // zero, on reversing the helm and after a complete revolution.
        float u=theta-_Weft.x;
        float da=abs(frac((u-.5*sweep)/TWO_PI+.5)-.5)*TWO_PI;
        float written=smoothstep(-.016,.016,abs(sweep)*.5-da)*smoothstep(0.,.035,abs(sweep));
        float orbit=1.-smoothstep(14.,19.,abs(radial));
        float head=length(q-_Spindle.z*float2(cos(_Weft.x+sweep),sin(_Weft.x+sweep)));
        [branch] if(!harvest && orbit>.001)
        {
            float parallax=dot(q/max(.01,r),refractXZ);
            float strength=orbit*(1.-.63*smoothstep(.1,5.,_Loom.w));
            emission+=strength*starRibbon(theta*sense,radial,12.,written,parallax,ripple,t,span,pulse);
            bed=max(bed,strength);
            // A warm edge and short, flaring stitches along the closed arc.
            float stitch=gaussian(sin(16.*u)*7.)*gaussian(radial*.44);
            float gilding=gaussian((radial+.32*ripple.x)*.43);
            emission+=strength*written*amber*(.39*gilding+.8*stitch+.097);
            [branch] if(!finale)
            {
                // The sailor can rejoin at the loose end in either direction.
                float loose=gaussian(head*.251);
                float buoy=gaussian((head-3.-.52*sin(t*3.))*2.6);
                emission+=amber*(.37+_Needle.z*.78)*(loose+buoy);
            }
        }
        float wave=sin(t*1.8-r*.41+theta*8.);
        float petals=cos(8.*theta+.23*sin(.83*t)+.063*r);
        float petalEdge=gaussian((r-10.6-4.75*petals+.25*wave)*1.6);
        float stems=gaussian(sin(4.*theta+r*.06)*8.)*smoothstep(4.,8.,r)*(1.-smoothstep(9.,18.,r));
        emission+=lerp(mint,amber,_Loom.z)*(.28*petalEdge+.31*stems+.15*gaussian((r-7.)*.18));
        if(harvest)
            emission+=mint*(.043+.12*_Loom.y)*gaussian(radial*.48);
    }
    [branch] if(finale && _Loom.w<8.)
    {
        float age=_Loom.w;
        float front=r-15.8*age+.45*ripple.y;
        float blast=smoothstep(.0,.53,age)*(1.-smoothstep(4.,8.,age));
        float echoes=gaussian(front*.8)+.64*gaussian((front+5.5)*1.52)+.31*gaussian((front+11.)*.71);
        float star=cos(12.*atan2(q.y,q.x+.00001)+.11*r-2.8*age);
        emission+=blast*(amber*echoes+mint*(.17+.22*star*star)*gaussian((front+4.)*.067));
    }
    emission+=amber*wash*_Weft.z*(.14+.33*_Loom.y);
    c=lerp(c,c*float3(.55,.66,.84)+float3(.016,.028,.105),bed*_Loom.x);
    return c+emission*(_Loom.x*(1.-.76*trace))*(1.-.88*saturate(c));
}
#endif
