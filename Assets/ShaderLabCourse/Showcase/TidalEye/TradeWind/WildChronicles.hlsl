#ifndef TRADEWIND_WILD_CHRONICLES
#define TRADEWIND_WILD_CHRONICLES

// Landmarks are in the source plate's top-left convention, v down.
// Keep the lacquer's view-dependent lighting distinct from the image.
float wildPatch(float2 uv,float2 at,float2 radius)
{
    float2 d=(uv-at)/radius;
    return exp2(-dot(d,d));
}

float3 wildPrint(float3 ink,float2 uv,float2 src)
{
    float2 a=float2(uv.x,1.-uv.y), b=float2(src.x,1.-src.y);
    // Let tips disappear under the frame without pulling its engraving inward.
    float room=max(0.,min(min(a.x,1.-a.x),min(a.y,1.-a.y))-.026);
    float2 d=b-a;
    b=a+d*room*rsqrt(room*room+dot(d,d)+1.e-7);
    return max(0.,ink+plateColour(_Artwork,b)-plateColour(_Artwork,a));
}

// Project a joint's out-of-plane rotation onto the card. Solve for
// the original distance from the hinge, accounting for foreshortening.
float2 wildJoint(float2 uv,float2 pivot,float2 span,float bend,float2 tilt)
{
    const float2 metric=float2(1.,1.4);
    float reach=max(0.,dot((uv-pivot)*metric,span));
    float s,c;
    sincos(.36+bend,s,c);
    float2 axis=span*c+tilt*(s-.352274);
    return reach*(span*.935897-axis)/(max(.49,dot(axis,span))*metric);
}

float wildSpark(float2 uv,float2 xy,float radius)
{
    float2 d=(uv-xy)*float2(1.,1.4)/radius;
    return exp2(-dot(d,d))+.17*(soft(d.x*2.3)*soft(d.y*.28)+soft(d.y*2.3)*soft(d.x*.28));
}

float3 wildEagle(float2 uv,float2 tilt,float3 ink,float t,float heat,float2 touch,float hover)
{
    // Opposite shoulders bank together. The primaries lag the downstroke.
    bool left=uv.x<.5;
    float2 pivot=left?float2(.397,.284):float2(.612,.381);
    float2 span=left?float2(-.759,-.651):float2(.731,.682);
    float2 delta=(uv-pivot)*float2(1.,1.4);
    float run=dot(delta,span);
    float side=dot(delta,float2(-span.y,span.x));
    float vane=soft((side-(left?-.071:.025))*5.2)*smoothstep(.01,.135,run);
    // The bird tucks the primaries slightly when the pointer nears its
    // head, even when the pointer is centred and bank alone is zero.
    float alert=hover*wildPatch(touch,float2(.522,.391),float2(.204,.133));
    float bank=hover*(touch.x-.5)*(left?-1.:1.);
    float beat=sin(2.38*t-1.75*run)+.22*sin(4.76*t-2.5*run);
    float bend=(.112+.092*heat)*beat+.16*bank+.093*alert;
    float2 src=uv+vane*wildJoint(uv,pivot,span,bend,tilt);
    float body=wildPatch(uv,float2(.458,.37),float2(.237,.117));
    src+=body*float2(.004*sin(1.14*t),.008*sin(2.38*t)+.013*heat);
    float talons=wildPatch(uv,float2(.249,.49),float2(.133,.076));
    src+=talons*float2(.014*heat,-.011*sin(2.38*t-.8)-.017*heat-.011*alert);
    float3 c=wildPrint(ink,uv,src);
    float plumage=smoothstep(.026,.111,c.r-c.b);
    float crown=wildPatch(uv,float2(.484,.357),float2(.078,.051));
    c+=float3(.14,.087,.039)*crown*alert*plumage;
    float sweep=soft((run-.57*frac(.58*t)+.035)*12.);
    c+=float3(1.,.78,.41)*vane*plumage*(.48*bend+sweep*(.12+.26*heat));

    // Light through the cloud gap is shadowed by the leading wing.
    float2 sun=uv-float2(.858,.080);
    float shaft=sun.x/max(.032,sun.y+.075);
    float mist=cloud(float2(shaft*8.+.21*t,1.6*sun.y-.21*t));
    float beam=cloud(float2(shaft*31.-.54*t,.85*t));
    float sky=wildPatch(uv,float2(.776,.174),float2(.237,.201));
    float glimmer=sky*(.26+.36*heat)*mist*(.35+.65*beam);
    c+=float3(1.,.724,.393)*glimmer*smoothstep(.22,.67,c.g);

    // Water accelerates down the curved drop on the lower left.
    float fall=saturate((uv.y-.628)/.16);
    float across=uv.x-.146-.076*sqrt(fall);
    float water=soft(across*46.)*smoothstep(.624,.65,uv.y)*(1.-smoothstep(.737,.799,uv.y));
    float spray=cloud(float2(across*151.,sqrt(fall)*5.-t*4.6));
    c+=float3(.93,.94,1.)*water*(spray-.18)*.41;
    float2 eye=float2(.495,.391);
    float gaze=wildSpark(src,eye,.0046)+.56*wildSpark(src,float2(.566,.402),.0039);
    c+=float3(1.,.681,.205)*gaze*(.25+.35*hover+.7*heat);
    c+=float3(1.,.846,.573)*cinders(uv*float2(1.,-1.4)-float2(.069*t,0.),t*1.73,8.)*(.28+.59*heat);
    return max(0.,c);
}

float wildFlurry(float2 uv,float t,float scale,float lengthening)
{
    float2 cell=goldRotate(uv*float2(1.,1.4),-.52)*scale;
    cell.y-=t;
    cell.x+=.29*sin(.36*cell.y+.32*t);
    float2 key=floor(cell);
    float rnd=coin(key);
    float2 d=frac(cell)-.24-.52*float2(coin(key+6.),rnd);
    float2 q=d*float2(28.,lengthening);
    return exp2(-dot(q,q))*(.29+.71*rnd);
}

float3 wildPack(float2 uv,float2 tilt,float3 ink,float t,float heat,float2 touch,float hover)
{
    float run=4.65*t, stride=sin(run)+.17*sin(2.*run-.42);
    float2 head=float2(.372,.334);
    float face=wildPatch(uv,head,float2(.301,.217));
    float jaw=wildPatch(uv,float2(.359,.526),float2(.082,.033));
    float paw=wildPatch(uv,float2(.478,.706),float2(.14,.089));
    float2 src=uv+float2(.007*sin(.5*run),.009*stride+.015*heat)*face;
    src.x-=face*(touch.x-head.x)*hover*.034;
    src+=jaw*wildJoint(uv,float2(.356,.455),float2(0.,1.),.19*sin(2.9*t)+.21*heat,tilt);
    src+=paw*float2(.012*cos(run),.022*stride-.017*heat);
    float3 c=wildPrint(ink,uv,src);

    float eyes=wildSpark(src,float2(.288,.301),.0076)+wildSpark(src,float2(.452,.311),.006);
    c+=float3(1.,.599,.182)*eyes*(.10+.34*hover+.52*heat);
    // Advect successive breaths into the prevailing wind, expanding and cooling.
    float x=.347-uv.x;
    float smoke=uv.y-.479-.21*x+.016*sin(23.*x-t*2.4);
    float lung=soft((frac(.45*t-x*1.93)-.5)*4.1);
    float plume=soft(smoke/max(.012,.012+.22*x))*smoothstep(.0,.063,x)*(1.-smoothstep(.17,.37,x));
    float2 gust=float2(x-.255*t,smoke);
    float fog=.67*cloud(gust*23.)+.33*cloud(gust*63.);
    c=lerp(c,float3(.784,.859,.911),plume*fog*(.13+lung*(.56+.38*heat)));

    // Footfall ejects a brief crown of powder. Faster near flakes cross the card.
    float impact=frac((run-4.71)/TWO_PI);
    float2 drift=uv-float2(.452,.731);
    drift.y+=.125*impact*(2.-2.*impact);
    float splash=wildPatch(drift,0.,float2(.21,.073))*(1.-impact);
    float flakes=.37*wildFlurry(uv,t*3.42,19.,15.)+.56*wildFlurry(uv+.024*tilt,t*2.41,8.,8.);
    flakes+=splash*wildFlurry(drift/(1.+impact),t*.64,29.,19.)*1.46;
    c+=float3(.844,.922,1.)*(flakes*(.71+.78*heat)+splash*.23*fog);
    return c;
}

float wildDew(float2 uv,float2 at,float t,float phase)
{
    float age=frac(t*.44+phase);
    float drop=max(0.,age-.62);
    float2 q=uv-at-float2(.019*drop,1.55*drop*drop);
    float radius=.0037+.003*saturate(age/.62);
    float2 d=q*float2(1.,1.4)/radius;
    float rim=soft((length(d)-.85)*6.);
    return (rim*.46+soft(length(d+float2(.3,.37))*2.7))*(1.-smoothstep(.86,1.,age));
}

float3 wildWeb(float2 uv,float2 tilt,float3 ink,float t,float heat,float2 touch,float hover)
{
    float2 hub=float2(.501,.352);
    float2 toHub=uv-hub;
    float2 origin=lerp(hub,touch,hover);
    float2 spoke=(uv-origin)*float2(1.,1.4);
    float r=length(spoke);
    float radius=frac(.59*t)*1.17;
    float wave=soft((r-radius)*10.)*smoothstep(0.,.1,radius)*(1.-smoothstep(.91,1.17,radius));
    float signal=(.16+.46*hover+.68*heat)*wave;
    float abdomen=wildPatch(uv,float2(.496,.257),float2(.189,.11));
    float body=wildPatch(uv,hub,float2(.247,.169));
    float2 sway=float2(.009*sin(t*1.91),.006*cos(t*2.1)-.023*heat);
    float2 src=uv+body*(sway-.047*hover*(touch-hub));
    src-=abdomen*(uv-float2(.496,.257))*.075*sin(t*2.47);
    // The two front knees lift out of phase and transfer tension to the silk.
    bool left=uv.x<hub.x;
    float2 knee=left?float2(.305,.537):float2(.796,.416);
    float2 span=left?float2(.263,.965):float2(.119,.993);
    float leg=wildPatch(uv,knee+.084*span,float2(.091,.168));
    float raise=(.23+.18*heat)*sin(3.61*t+(left?0.:2.68));
    src+=leg*wildJoint(uv,knee,span,raise,tilt);
    src+=signal*(1.-body)*sin((r-radius)*61.)*float2(.003,.007);
    float3 c=wildPrint(ink,uv,src);

    // Pick out the fine wet silk from the painted forest, then sweep the
    // highlights along the actual strands as the tension wave travels.
    float3 blur=plateColour(_Artwork,float2(src.x,1.-src.y)+float2(.003,.002));
    float silk=saturate((dot(c-blur,float3(.28,.58,.14))-.048)*3.1);
    float3 dew=float3(.689,.907,1.);
    float glitter=wildDew(src,float2(.532,.564),t,.09)
                 +wildDew(src,float2(.766,.511),t,.39)
                 +wildDew(src,float2(.243,.721),t,.74);
    float spec=wildSpark(src,float2(.494,.359),.0048)+wildSpark(src,float2(.518,.358),.0042);
    c+=dew*(silk*signal*.79+glitter*.77+spec*(.34+.55*hover+.36*heat));
    float veil=wildPatch(uv,float2(.249,.205),float2(.25,.255));
    float light=cloud(float2((uv.x-.76*uv.y)*35.+t*.54,t*.53));
    c+=float3(1.,.809,.527)*veil*light*(.077+.21*heat);
    c+=dew*cinders(uv+.026*tilt,.58*t,9.)*(.21+.58*heat);
    return c;
}

float3 WildChronicles(float2 p,float3 ray,float pix,float3 ink,int id)
{
    float2 scale=float2(.5,-.5)/(cardSize-.012);
    float2 uv=p*scale+.5;
    float2 touch=saturate(_CardTouch.xy*scale+.5);
    float2 tilt=clamp(ray.xy/max(.7,abs(ray.z)),-1.,1.)*float2(.31,-.31);
    float hover=_CardTouch.z;
    float heat=max(_Kindle,.23*_CardTouch.w);
    float t=_CardView.z;
    float3 c;
    [branch] if(id==7)c=wildEagle(uv,tilt,ink,t,heat,touch,hover);
    else if(id==11)c=wildPack(uv,tilt,ink,t,heat,touch,hover);
    else c=wildWeb(uv,tilt,ink,t,heat,touch,hover);
    return lerp(c,ink,smoothstep(.014,.032,pix));
}

#endif
