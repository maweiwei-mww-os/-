#ifndef TRADEWIND_IRON_CHRONICLES
#define TRADEWIND_IRON_CHRONICLES

// Anchors are in pixels of the original 1060 by 1484 plates, origin top left.
// Resample only the moving material. Subtracting the matching stationary
// sample preserves the separate layer of tilt-sensitive foil.
float3 chroniclePrint(float2 xy,float mip)
{
    float2 uv=float2(xy.x/1060.,1.-xy.y/1484.);
    float3 paper=tex2Dlod(_Artwork,float4(uv,0.,mip)).rgb;
    #if !defined(UNITY_COLORSPACE_GAMMA)
        paper=LinearToSRGB(paper);
    #endif
    return paper;
}

float chronicleSpot(float2 q,float2 centre,float2 size)
{
    float2 d=(q-centre)/size;
    return exp2(-dot(d,d));
}

float chronicleRain(float2 q,float t,float width)
{
    float2 st=float2(q.x+.067*q.y,q.y-935.*t);
    st/=float2(41.,173.);
    float2 id=floor(st);
    float phase=coin(id);
    float2 v=frac(st)-.5;
    v.x-=.38*(phase*2.-1.);
    v.y-=.45*(coin(id+5.)-.5);
    return soft(v.x*width)*soft(v.y*(5.+phase*12.))*(.35+.65*phase);
}

float chroniclePyre(float2 q,float t)
{
    float plume=cloud(q*float2(4.,1.4)+float2(.38*t,3.44*t));
    q.x+=.27*(plume-.5)-.13*q.y;
    float core=soft(q.x)*soft((q.y+.21)*1.24);
    return core*(.12+.88*plume)*smoothstep(-.27,.03,-q.y+.08);
}

float3 chronicleCamp(float2 q,float3 ink,float t,float heat,float hover,float touch,float mip)
{
    float3 cold=float3(.71,.855,1.);
    float3 fire=float3(1.,.375,.078);
    float3 outInk=ink;
    float sky=1.-smoothstep(276.,368.,q.y);
    float flash=soft((frac(t*.139)-.63)*72.)+.56*soft((frac(t*.139)-.661)*121.);
    outInk+=cold*(.035+.15*flash)*sky*(.21+cloud(q*.011+t*.29));

    // The narrow flag stays tied to the crossbar while the torn end whips.
    [branch] if(q.x<227. && q.y<455.)
    {
        float flap=chronicleSpot(q,float2(107.,272.),float2(103.,120.));
        flap*=smoothstep(116.,252.,q.y)*(1.-smoothstep(164.,220.,q.x));
        float breeze=sin(q.y*.048-q.x*.013-4.84*t)+.47*sin(q.x*.08-8.24*t);
        float2 shift=float2(12.*breeze,4.5*sin(.043*q.y-5.61*t))*flap;
        outInk+=flap*(chroniclePrint(q+shift,mip)-chroniclePrint(q,mip));
    }
    float blaze=chroniclePyre((q-float2(753.,654.))/float2(61.,45.),t);
    blaze+=chroniclePyre((q-float2(1011.,777.))/float2(56.,83.),t+13.);
    outInk+=fire*blaze*(.48+.62*heat);

    // The left edge of the axe is curved. Bright, wet highlights travel
    // separately on the sharpened edge, dark iron and pockets of red oxide.
    float y=q.y-542.;
    float edge=q.x-(43.+.133*y+.000965*y*y);
    float blade=smoothstep(-5.,12.,edge)*(1.-smoothstep(604.,669.,q.x));
    blade*=smoothstep(359.,464.,q.y)*(1.-smoothstep(975.,1036.,q.y));
    float wedge=blade*soft((edge-24.)*.015)*smoothstep(459.,547.,q.y);
    float roll=soft((q.y-.3*q.x-328.-764.*frac(.344*t))*.018);
    float stoke=cloud(q*float2(.011,.004)+float2(.12*t,1.48*t));
    float rust=smoothstep(.024,.204,ink.r-ink.b);
    float counter=chronicleSpot(q,float2(295.,772.),float2(202.,237.));
    float heatMap=blade*(.24+1.25*rust)*counter;
    outInk+=cold*wedge*(.08+.37*roll+.35*touch+.13*flash);
    outInk+=fire*heatMap*(.065+stoke*(.28+1.03*heat)+.31*hover);
    outInk+=fire*blade*(touch*.31+.054*heat)*(.4+stoke);
    outInk+=flash*blade*ink*.34;
    // Hanging drops run down from the rivet strip and accelerate toward the cut.
    float2 cell=float2(q.x+.006*q.y,q.y)/float2(39.,292.);
    float seed=coin(float2(floor(cell.x),4.1));
    float life=frac(t*(.53+.53*seed)+seed*12.);
    float2 v=frac(cell)-float2(.22+.55*seed,.08+.81*life*life);
    v.x+=.028*sin(cell.y*43.+seed*64.);
    float drop=soft(v.x*15.)*soft(v.y*41.);
    float trace=soft(v.x*29.)*soft((v.y+.075)*12.)*step(v.y,0.);
    outInk+=blade*(.62*drop+.12*trace)*cold*soft((life-.54)*2.);
    float rain=chronicleRain(q,t,21.)+.63*chronicleRain(q*.765,t*.916+6.,13.);
    outInk+=cold*rain*(.246+.174*heat+.13*sky);
    float sparks=cinders(q*float2(.00135,-.00135),t*2.5,14.);
    outInk+=fire*sparks*(heat+.36*hover)*counter;
    return outInk;
}

// Two staggered advection intervals avoid reversing or jumping when a phase
// wraps. The mask follows cool, foamy water, excluding the warm metal links.
float3 chronicleCurrent(float2 q,float2 drift,float t,float mip)
{
    float a=frac(t);
    float b=frac(t+.5);
    return lerp(chroniclePrint(q+drift*(.5-a),mip),
                chroniclePrint(q+drift*(.5-b),mip),abs(2.*a-1.));
}

float3 chronicleVale(float2 q,float3 ink,float t,float heat,float hover,float touch,float mip)
{
    float3 aurora=float3(.45,.81,1.);
    float3 outInk=ink;
    float fall=chronicleSpot(q,float2(829.,137.),float2(52.,83.));
    fall+=chronicleSpot(q,float2(922.,532.),float2(61.,145.));
    fall+=chronicleSpot(q,float2(973.,654.),float2(54.,91.));
    float river=smoothstep(811.,967.,q.y+.145*(q.x-427.));
    // Preserve the sunlit chain and hinge even at the whitewater boundary.
    float rightBank=soft((q.x-750.-.44*(q.y-650.))*.0069)*soft((q.y-840.)*.0048);
    float tornEnd=chronicleSpot(q,float2(843.,1024.),float2(180.,91.));
    river*=1.-smoothstep(.32,.63,max(rightBank,tornEnd));
    float foam=smoothstep(.253,.555,ink.g)*(1.-smoothstep(.006,.066,ink.r-ink.b));
    float wet=foam*saturate(1.73*fall+river);
    [branch] if(wet>.012)
    {
        float2 field=q*float2(.017,.029)+float2(1.72,-1.63)*t;
        float froth=cloud(field);
        float2 flow=lerp(float2(-69.,36.),float2(15.,89.),saturate(fall*2.));
        flow+=float2(29.,19.)*(froth-.5);
        float3 moving=chronicleCurrent(q,flow*(1.+.37*heat),1.47*t,mip);
        outInk+=wet*(.92*(moving-chroniclePrint(q,mip))+.19*(froth-.42));
    }

    float2 v=q-float2(372.,475.);
    v.x-=.278*v.y;
    v/=float2(330.,323.);
    float radius=length(v);
    float band=soft((radius-.865)*6.);
    float angle=atan2(v.y,v.x+.0001);
    float wave=soft(4.6*sin(angle-.97*t));
    float chain=soft((q.x-742.-.50*(q.y-622.))*.0086)*soft((q.y-841.)*.004);
    float metal=saturate(band+chain)*(1.-.79*wet);
    float metalLight=smoothstep(.112,.58,ink.r);
    float glint=wave*band+chain*soft((q.y-508.-678.*frac(.57*t))*.023);
    float pulse=soft(3.7*sin(angle+.73*t+radius*.79));
    outInk+=float3(1.,.855,.62)*glint*metalLight*(.28+.32*hover);
    outInk+=aurora*metal*((.11+.36*heat)*pulse*(.35+metalLight)+.265*touch);
    // Cold discharge jumps across the two torn jaws of the broken shackle.
    float2 gap=q-float2(174.,246.);
    float u=saturate(dot(gap,float2(.00997,-.0096)));
    float bolt=length(gap-u*float2(52.,-49.)+
             float2(1.,1.)*(cloud(float2(u*8.,14.*t))-.5)*27.*u*(1.-u)*4.);
    float charge=.19*soft((frac(t*.395)-.45)*14.)+.53*hover+.99*heat;
    outInk+=aurora*charge*(.74*soft(bolt*.443)+.26*soft(bolt*.074)+.31*soft(bolt*.018));

    float beam=soft((q.x-.503*q.y-124.-37.*sin(t*.58))*.0102);
    float mist=chronicleSpot(q,float2(326.,417.),float2(164.,220.));
    outInk+=float3(1.,.92,.72)*mist*(.037+.087*beam)*cloud(q*.009-.37*t);
    float flecks=cinders(q*float2(.0015,-.00165),1.74*t,21.);
    outInk+=float3(.86,.935,1.)*flecks*(.78+heat)*soft((q.y-936.)*.0055);
    return outInk;
}

float3 chronicleWyrm(float2 q,float3 ink,float2 aim,float2 view,float t,float heat,float hover,float touch,float mip)
{
    float3 flame=float3(1.,.325,.046);
    float3 outInk=ink;
    float2 d=q-float2(590.,572.);
    float x=d.x;
    // Fitted upper and lower lids. Leave the brow, castle reflection and
    // pinpoint catchlight fixed on the outside of the moving, convex iris.
    float upper=445.-.45*x+.00115*x*x;
    float x2=max(0.,x)*max(0.,x);
    float lower=690.-.198*x-.00076*x*x-.000000013*x2*x2;
    float lid=smoothstep(1.,27.,min(q.y-upper,lower-q.y));
    lid*=1.-smoothstep(218.,271.,abs(x));
    float iris=lid*(1.-smoothstep(67.,151.,abs(x+.084*d.y)));
    float furnace=cloud(q*float2(.017,.009)+float2(.33,1.15)*t);
    [branch] if(lid>.001)
    {
        // Brief saccades with a stable gaze between them.
        float beat=t*.595;
        float2 watch=float2(floor(beat),3.28);
        float scan=lerp(coin(watch),coin(watch+float2(1.,0.)),smoothstep(.82,.992,frac(beat)))-.5;
        float2 rest=float2(45.*scan+3.*sin(1.74*t),4.*cos(1.04*t));
        float2 look=lerp(rest,clamp((aim-float2(590.,572.))*float2(.163,.054),
                                    float2(-44.,-18.),float2(44.,18.)),hover);
        look+=view*float2(9.,-6.);
        float2 shift=look*iris;
        float pupil=d.x-shift.x+.084*(d.y-shift.y);
        float constrict=.20*sin(2.35*t)+heat*.91+.32*hover-.19;
        shift.x-=pupil*constrict*soft(.026*pupil)*iris;
        float2 local=d-shift;
        float3 live=chroniclePrint(q-shift,mip);
        outInk+=.98*(live-chroniclePrint(q,mip));
        float radial=length(local*float2(.86,1.));
        float ripples=soft((radial-215.*frac(.48*t))*.035);
        float amber=smoothstep(.069,.44,live.r-live.b);
        float black=1.-smoothstep(.086,.25,live.r);
        outInk+=amber*lid*float3(1.,.57,.095)*
                (.14*ripples+.071*furnace+.152*hover+.26*heat);
        outInk+=black*iris*float3(1.,.27,.035)*.14*heat*soft((radial-57.)*.06);
        float city=chronicleSpot(q,float2(746.,561.),float2(63.,26.));
        outInk+=flame*city*(.11+.37*heat)*cloud(float2(.06*q.x,.082*q.y+6.*t));
        float2 catchXY=float2(728.,490.)+float2(23.*view.x,-19.*view.y)+.32*look;
        float2 spark=q-catchXY;
        spark.y+=.247*spark.x;
        outInk+=float3(.83,.914,1.)*soft(.039*spark.x)*soft(.245*spark.y)*(.23+.29*hover);
        // A cool translucent third eyelid sweeps across the cornea, never
        // displacing the surrounding scales or replacing them with a black mask.
        float blink=soft((frac(t*.132)-.805)*40.);
        float sweep=blink*656.-(x+.13*d.y+319.);
        float membrane=smoothstep(-16.,13.,sweep)*lid*(1.-heat);
        outInk=lerp(outInk,outInk*float3(.315,.48,.63)+float3(.065,.097,.132),membrane);
        outInk+=lid*(1.-heat)*soft(sweep*.118)*float3(.17,.214,.23);
    }
    float seam=smoothstep(.058,.28,ink.r-ink.b)*(1.-lid);
    float ember=soft((q.y+.31*q.x-1560.+1470.*frac(.248*t))*.007);
    outInk+=flame*seam*(.18+.27*ember+.77*heat+.32*hover)*(.32+furnace);
    outInk+=flame*(1.-lid)*touch*(.075+.15*furnace);
    float soot=chronicleSpot(q,float2(805.,1115.),float2(357.,164.));
    outInk+=flame*soot*cloud(q*.007+float2(-.29,.61)*t)*(.106+.24*heat);
    float embers=cinders(q*float2(.0011,-.0011)+float2(.039*t,0.),1.57*t,9.);
    outInk+=flame*embers*(.48+.87*heat)*(1.-.86*lid);
    return outInk;
}

float3 IronChronicles(float2 p,float3 ray,float pix,float3 ink,int id)
{
    float2 size=2.*(cardSize-.012);
    float2 scale=float2(1060.,-1484.)/size;
    float2 q=p*scale+float2(530.,742.);
    float2 aim=_CardTouch.xy*scale+float2(530.,742.);
    float t=_CardView.z;
    float heat=saturate(_Kindle);
    float hover=saturate(_CardTouch.z);
    float touch=hover*soft(length(p-_CardTouch.xy)*5.1);
    float mip=clamp(log2(max(1.,pix*scale.x)),0.,4.);
    [branch] if(id==8)ink=chronicleCamp(q,ink,t,heat,hover,touch,mip);
    else if(id==9)ink=chronicleVale(q,ink,t,heat,hover,touch,mip);
    else ink=chronicleWyrm(q,ink,aim,normalize(ray).xy,t,heat,hover,touch,mip);
    return ink;
}
#endif
