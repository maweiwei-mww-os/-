#ifndef TRADE_WIND_CHART
#define TRADE_WIND_CHART
#include "OuterCoast.hlsl"

float4 _Vessel;     // world XZ, heading XZ
float4 _Stamps[5];  // world XZ, collected, collection time
float4 _Compass;    // wind XZ, chart enlargement 0..1, spare
float4 _Rescue, _Whale, _Eddies, _Pulse, _Hunter, _Strike;
float4 _Landfall, _Spindle, _Weft, _Loom, _Needle;

float chartFill(float d, float aa) { return saturate(.5 - d / aa); }

// Shoreline in metres, north up. Keep the channels between the sea stacks open.
float chartCoast(float2 p)
{
    float2 quay=abs(p-float2(-24,48))-float2(37,10);
    float d=min(max(quay.x,quay.y),length((p-float2(-26,67))*float2(.51,1))-26);
    float2 docks=abs(float2(abs(abs(p.x+25.)-11.5)-11.5,p.y-32.))-float2(2.4,6.);
    d=min(d,max(max(docks.x,docks.y),abs(p.x+25.)-26.));
    d=min(d,length(p-float2(-66,67))-19);
    d=min(d,length(p-float2(-73,47))-10);
    d=min(d,length((p-float2(45,51))*float2(.71,1))-17);
    d=min(d,length((p-float2(87,58))*float2(1,.76))-11);
    d=min(d,length((p-float2(119,55))*float2(1,.79))-10);
    d=min(d,length(p-float2(-157.54,-27.62))-8);
    d=min(d,length(p-float2(-144.46,-56.38))-8);
    d=min(d,length(p-float2(12,-142))-21);
    d=min(d,length(p-float2(156,-97))-21.5);
    d=min(d,length(p-float2(210,73))-22);
    d=outerShore(p,d);
    #ifdef TRADE_MERIDIAN_HARBOR
    // Keep both arcades legible even on the pocket chart. No contour noise
    // on the canal walls, as even a small offset can obscure the passage.
    float2 pier=abs(float2(abs(p.x+115.)-23.,p.y-27.5))-float2(10.,25.5);
    float2 steps=abs(p-float2(-72.5,39.5))-float2(12.5,2.5);
    d+=5.8*(noise2(p*.077)-.5)+2.7*(noise2(p*.22)-.5);
    return min(d,min(max(pier.x,pier.y),max(steps.x,steps.y)));
    #else
    return d+5.8*(noise2(p*.077)-.5)+2.7*(noise2(p*.22)-.5);
    #endif
}

// Fold into the heading's frame. Positive Y points along the local forward vector.
float2 chartBearing(float2 p,float2 forward)
{
    return float2(dot(p,float2(forward.y,-forward.x)),dot(p,forward));
}

float chartArrow(float2 p, float size)
{
    return max(.91*abs(p.x)+.42*(p.y-size),-.36*abs(p.x)-.93*p.y-.41*size);
}

static const float3 chartInk=float3(.048,.087,.165);

#ifdef TRADE_MERIDIAN_HARBOR
// The suspended garden is one cluster of terraces, not a second course.
float3 chartHeights(float3 c,float2 p,float aa,float3 ivory)
{
    const float2 sites[5]={float2(-130,80),float2(-148,99),float2(-132,119),float2(-109,135),float2(-123,164)};
    float d=999.;
    [unroll] for(int i=0;i<5;i++)d=min(d,length((p-sites[i])*float2(.84,1.13)));
    return lerp(c,ivory,.59*chartFill(abs(d-5.6)-.84,aa));
}
#endif

// Engraver's compass rose and port vignettes on the unfolded chart.
float3 chartDetails(float3 sea, float2 p, float aa, float3 ivory, float3 red)
{
    #ifdef TRADE_MERIDIAN_HARBOR
    // The new island chain fills the north-west quadrant.
    float2 q=p-float2(105,164);
    [branch] if(abs(p.x+151.)<49. && abs(p.y-149.)<84.)sea=chartHeights(sea,p,aa,ivory);
    float2 bank=abs(float2(abs(p.x+115.)-20.,p.y-38.));
    float pillar=max(bank.x-3.,bank.y-7.);
    float bridge=max(abs(p.x+115.)-18.,abs(abs(p.y-38.)-2.4)-.65);
    sea=lerp(sea,chartInk,chartFill(pillar-1.44,aa));
    sea=lerp(sea,red,chartFill(pillar,aa));
    sea=lerp(sea,ivory,.89*chartFill(bridge,aa));
    #else
    float2 q=p-float2(-151,147);
    #endif
    float2 u=abs(q);
    float r=length(q);
    float axis=min(u.x,u.y);
    float diagonal=abs(u.x-u.y)*.7071;
    float rings=min(abs(r-35.),abs(r-40.));
    float ray=min(axis,diagonal);
    float spoke=min(rings-.57,max(ray-.44,r-58.));
    float kite=axis+.237*(max(u.x,u.y)-52.);
    float wing=diagonal+.204*((u.x+u.y)*.7071-34.);
    float facets=(u.x-u.y)*q.x*q.y;
    float engraving=max(chartFill(spoke,aa)*.52,chartFill(wing,aa)*.48);
    engraving=lerp(engraving,facets>0.?.84:.16,chartFill(kite,aa));
    engraving=max(engraving,.8*chartFill(abs(kite)-.6,aa));
    sea=lerp(sea,ivory,.64*engraving);

    // Lighthouse, windmill and the black slopes of the volcanic cone.
    float2 light=p-float2(46,52);
    float tower=max(abs(light.x)+.145*light.y-5.,abs(light.y)-9.);
    float lantern=max(abs(light.x)-6.,abs(light.y-10.)-3.);
    float roof=max(abs(light.x)+.99*light.y-19.,13.-light.y);
    float mark=min(tower,min(lantern,roof));
    sea=lerp(sea,chartInk,chartFill(mark-1.3,aa));
    sea=lerp(sea,abs(light.y)<3.||light.y>13.?red:ivory,chartFill(mark,aa));
    float2 farm=p-float2(156,-97);
    float mill=max(abs(farm.x)+.16*farm.y-4.,abs(farm.y+3.)-8.);
    sea=lerp(sea,chartInk,chartFill(mill-1.5,aa));
    sea=lerp(sea,red,chartFill(mill,aa));
    float2 blades=abs(turn(farm-float2(0,4),.59));
    float span=max(blades.x,blades.y);
    float wheel=max(min(blades.x,blades.y)-.21*span-.35,span-12.);
    sea=lerp(sea,chartInk,chartFill(wheel-1.6,aa));
    sea=lerp(sea,ivory,chartFill(wheel,aa));
    float2 cone=p-float2(210,73);
    float crater=max(abs(cone.x)+.7*cone.y-10.,abs(cone.y)-9.);
    sea=lerp(sea,cone.y>5.?red:chartInk,chartFill(crater,aa));
    float2 falls=p-float2(12,-142);
    float cascade=max(abs(falls.x)-6.+.17*falls.y,abs(falls.y)-9.);
    cascade=min(cascade,length(float2(falls.x*.5,falls.y+8.))-5.);
    sea=lerp(sea,chartInk,chartFill(cascade-1.45,aa));
    sea=lerp(sea,float3(.15,.756,.86),chartFill(cascade,aa));
    float crest=abs(falls.y+6.+1.45*cos(falls.x))-.98;
    sea=lerp(sea,ivory,chartFill(max(crest,cascade),aa));
    float2 town=p-float2(-31,65);
    float belfry=max(abs(town.x)-5.,abs(town.y)-9.);
    town.x=abs(abs(town.x)-13.);
    float houses=max(town.x-6.,abs(town.y+4.)-5.);
    float roofs=max(.87*town.x+town.y-6.,1.-town.y);
    float port=min(min(houses,roofs),belfry);
    sea=lerp(sea,chartInk,chartFill(port-1.5,aa));
    return lerp(sea,town.y>1.?red:ivory,chartFill(port,aa));
}

float3 chartFace(float3 c, float2 p, float r, float aa, float openMap)
{
    float3 ink=chartInk;
    float3 ivory=float3(1.,.936,.755);
    float3 red=float3(1.,.23,.125);
    float3 brass=float3(1.,.735,.194);

    // As the chart opens, retain a legible keyline without scaling the pen fourfold.
    float pen=lerp(4.8,1.95,openMap);
    float rim=300.+6.6*pen;
    float bob=sin(3.4*_Wind.x);
    float shade=chartFill(length(p+float2(-.52,1.22)*pen)-rim-pen,aa);
    c=lerp(c,ink,.52*shade);
    float3 sea=lerp(float3(.061,.212,.312),float3(.115,.406,.455),saturate(1.-r*.0026+p.y*.0011));
    float2 grid=abs(frac(p/60.+.5)-.5)*60.;
    float engraving=min(min(grid.x,grid.y),abs(frac(r/120.+.5)-.5)*120.);
    sea+=chartFill(engraving-.27*pen,aa)*float3(.064,.107,.095);
    sea+=(rnd(floor(p*1.1/aa))-.5)*.042;

    // Turquoise soundings and an engraved contour just beyond the sand.
    // Fold out the outer sheet with M. The pocket compass retains its canal
    // scale while docked and zooms out smoothly as the ship leaves the bay.
    float range=lerp(1.,max(1.,_OuterLimit/285.),max(openMap,smoothstep(157.,386.,length(_Vessel.xy))));
    float2 paper=p;
    p*=range;
    aa*=range;
    pen*=range;
    float coast=chartCoast(p);
    float3 lagoon=float3(.235,.743,.698);
    sea=lerp(sea,lagoon,.56*chartFill(coast-10.,aa));
    sea=lerp(sea,lagoon,.61*chartFill(abs(coast-16.)-.38*pen,aa));
    sea=lerp(sea,ink,chartFill(coast-.73*pen,aa));
    sea=lerp(sea,ivory,chartFill(coast,aa));
    sea=lerp(sea,float3(.815,.693,.352),chartFill(coast+3.5,aa));
    sea=lerp(sea,float3(.457,.607,.29),chartFill(coast+6.5,aa));
    [branch] if(openMap>.45) sea=lerp(sea,chartDetails(sea,p,aa,ivory,red),smoothstep(.45,.99,openMap));

    // Dashed course projection. The vessel and the wind have independent headings.
    float2 ship=chartBearing(p-_Vessel.xy,_Vessel.zw);
    float ahead=saturate(1.-ship.y/lerp(125.,210.,openMap))*step(0.,ship.y);
    float dash=step(.32,frac(ship.y/(5.8*pen)));
    sea=lerp(sea,ivory,.94*dash*ahead*chartFill(abs(ship.x)-.58*pen,aa));
    sea+=float3(.16,.119,.052)*ahead*chartFill(abs(ship.x)-ship.y*.24,aa);

    // Four-point gold glints. Visited locations leave small punched rings in the chart.
    if(_Rescue.x>.5)
    {
        float scale=lerp(15.,9.,openMap);
        if(_Rescue.x==2.)
        {
            float d=min(length(p-_Eddies.xy),length(p-_Eddies.zw));
            sea=lerp(sea,red,chartFill(d-scale,aa));
            sea=lerp(sea,ink,chartFill(d-scale*.65,aa));
        }
        if(_Pulse.z>0.)sea+=float3(.17,.61,.42)*chartFill(abs(length(p-_Pulse.xy)-_Pulse.z)-pen,aa);
        if(_Rescue.x>=2.)
        {
            float ring=abs(length(p-_Whale.zw)-18.);
            sea=lerp(sea,brass,chartFill(ring-1.21*pen,aa));
        }
        if(_Rescue.y>.5)
        {
            float2 delta=abs(p-_Whale.xy);
            float diamond=delta.x+delta.y-scale;
            sea=lerp(sea,ink,chartFill(diamond-pen,aa));
            sea=lerp(sea,float3(.26,1.,.86),chartFill(diamond,aa));
        }
        if(_Rescue.x==2. || _Rescue.x==3.)
        {
            float2 delta=abs(p-_Hunter.xy);
            sea=lerp(sea,float3(1.,.18,.29),chartFill(delta.x+.74*delta.y-scale*.85,aa));
        }
    }
    else if(_Weft.w<.5)
    [unroll] for(int k=0;k<5;k++)
    {
        float2 q=abs(p-_Stamps[k].xy);
        float n=lerp(17.,10.,openMap);
        float glint=min(q.x,q.y)+.39*(max(q.x,q.y)-n*(1.+.074*bob));
        float d=length(q);
        float picked=_Stamps[k].z;
        float signet=lerp(glint,abs(d-.5*n)-.56*pen,picked);
        sea=lerp(sea,ink,chartFill(signet-.93*pen,aa));
        sea=lerp(sea,lerp(brass,lagoon,picked),chartFill(signet,aa));
        sea=lerp(sea,ivory,(1.-picked)*chartFill(d-n*.22,aa));
        if(abs(_Compass.w-k)<.1)
        {
            float ring=abs(d-n*(1.74+.18*bob));
            sea=lerp(sea,ink,chartFill(ring-1.04*pen,aa));
            sea=lerp(sea,brass,chartFill(ring-.56*pen,aa));
        }
    }
    if(_Landfall.z>.5)
    {
        float2 axis=_Landfall.xy-_Vessel.xy;
        float fraction=saturate(dot(p-_Vessel.xy,axis)/max(1.,dot(axis,axis)));
        float d=distance(p,lerp(_Vessel.xy,_Landfall.xy,fraction));
        sea=lerp(sea,brass,chartFill(d-.62*pen,aa));
        float dist=distance(p,_Landfall.xy);
        sea=lerp(sea,ink,chartFill(dist-17.-pen,aa));
        sea=lerp(sea,brass,chartFill(abs(dist-13.)-pen,aa));
        sea=lerp(sea,ivory,chartFill(dist-5.,aa));
    }
    if(_Weft.w>.5)
    {
        float u=saturate(p.x/140.);
        float path=-55.*smoothstep(0.,1.,u)+12.*sin(6.283185*u)*sin(3.141593*u);
        float trace=abs(path-p.y)+abs(p.x-u*140.);
        float ring=abs(distance(p,_Spindle.xy)-_Spindle.z);
        sea=lerp(sea,float3(.128,.974,.921),chartFill(min(trace,ring)-1.31*pen,aa));
        sea=lerp(sea,brass,chartFill(distance(p,_Needle.xy)-2.75*pen,aa));
    }
    p=paper;
    aa/=range;
    pen/=range;
    ship/=range;
    c=lerp(c,sea,chartFill(r-300.,aa));

    // Enamel bezel, 32 compass points and an engraved N.
    float angle=atan2(p.x,p.y+1e-5);
    float tick=abs(frac(5.09295818*angle+.5)-.5)*58.9;
    float major=1.-step(.125,abs(frac(1.27323954*angle+.5)-.5));
    float3 band=lerp(ink,ivory,chartFill(abs(r-300.-3.15*pen)-1.99*pen,aa));
    float cut=max(tick-pen*(.45+.47*major),abs(r-300.-2.26*pen)-pen*(.98+1.13*major));
    band=lerp(band,lerp(ink,red,major),chartFill(cut,aa));
    band=lerp(band,brass,.85*chartFill(abs(r-300.-5.49*pen)-.27*pen,aa));
    c=lerp(c,band,chartFill(max(r-rim,298.-r),aa));
    float2 north=(p-float2(0,271))/lerp(13.,10.,openMap);
    float letter=max(abs(north.y)-1.,min(abs(abs(north.x)-.68),.82*abs(north.x+.68*north.y))-.18);
    c=lerp(c,ivory,chartFill(letter*lerp(13.,10.,openMap),aa));

    float2 windDir=normalize(_Compass.xy+float2(0.,.00001));
    float2 wind=chartBearing(p,windDir)-float2(0,rim-.2*pen);
    float vane=chartArrow(wind,5.6*pen);
    c=lerp(c,ink,chartFill(vane-1.1*pen,aa));
    c=lerp(c,wind.x<0.?ivory:brass,chartFill(vane,aa));

    // Draw last so that the skipper remains visible at the edge of the chart.
    float boat=chartArrow(ship,lerp(20.,14.,openMap));
    c=lerp(c,ink,chartFill(boat-1.96*pen,aa));
    c=lerp(c,ivory,chartFill(boat-1.02*pen,aa));
    return lerp(c,ship.x<0.?red:float3(.837,.105,.091),chartFill(boat,aa));
}

float3 SeaChart(float3 c, float2 uv, float aspect)
{
    float openMap=saturate(_Compass.z);
    float2 screen=float2(aspect,1);
    // Leave room for the clickable chapter seals and controls on both sides.
    float radius=lerp(.096,min(.4,.222*aspect),openMap);
    float2 centre=lerp(screen-.131,screen*.5,openMap);
    float2 p=(uv*screen-centre)*(300./radius);
    float aa=max(.15,1.2*fwidth(p.y));
    float r=length(p);
    c=lerp(c,chartInk,.68*openMap);
    [branch] if(r<lerp(375.,333.,openMap)) c=chartFace(c,p,r,aa,openMap);
    return c;
}
#endif
