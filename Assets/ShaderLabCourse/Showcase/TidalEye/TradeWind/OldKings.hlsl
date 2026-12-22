#ifndef TRADEWIND_OLD_KINGS
#define TRADEWIND_OLD_KINGS

// Coordinates below are registration marks on the two 1060 x 1484 scans,
// measured from the top left. Keep them independent of the imported mip size.
float3 oldKingsPigment(float2 uv, float lod)
{
    float3 rgb = tex2Dlod(_Artwork, float4(uv, 0., lod)).rgb;
    #if !defined(UNITY_COLORSPACE_GAMMA)
        rgb = LinearToSRGB(rgb);
    #endif
    return rgb;
}

// The rear facets return coloured light opposite the moving, white table
// reflection. Preserve the natural occlusions and cuts in the photographed gem.
float3 oldKingsStone(float2 q, float2 eye, float3 stone, float power, float3 pigment)
{
    float r = length(q);
    float inside = 1.-smoothstep(.89, 1.04, r);
    float2 rear = q - .34*eye - float2(.16,.32);
    float2 front = q + .53*eye + float2(.38,.32);
    float sparkle = soft((front.x + .43*front.y)*15.)*soft(front.y*5.);
    float returnLight = soft(length(rear)*1.93) + .42*soft((r-.83)*12.);
    float facets = .48 + .65*saturate(max(pigment.r, pigment.b)*3.4);
    return power*(inside*(stone*returnLight*facets + float3(.8,.88,1.)*sparkle)
                + stone*.14*soft(r*.69));
}

float3 oldKingsBlade(float2 xy, float2 eye, float touch, float aa,
                     float3 dye, float relief, float3 ink)
{
    float t = _CardView.z;
    float heat = saturate(_Kindle);
    float2 hilt = xy-float2(480.,775.);
    float2 cut = xy-float2(696.,534.);
    float2 axis = float2(.642,-.767);
    float along = dot(hilt,axis);
    float crossBlade = dot(hilt,float2(.767,.642)) - 8.*soft((along-340.)/220.);
    float width = max(0., (848.-along)*.110);
    float blade = smoothstep(-aa, aa, width-abs(crossBlade))*smoothstep(19.,46.,along);
    float guard = soft((hilt.y-.31*hilt.x-18.)/55.)*soft(hilt.x/335.);
    float gold = smoothstep(.037,.175,dye.r-dye.b)*smoothstep(.19,.52,dye.g);
    float engraved = gold*saturate(1.55*guard+blade);
    float front = heat*1030.-82.;
    float awake = smoothstep(-55.,59.,front-along)*smoothstep(.015,.15,heat);
    float sweep = soft((along-front)/59.)*smoothstep(0.,.15,heat);
    float catchSky = soft((along-395.+398.*eye.x+285.*eye.y-171.*sin(.67*t))/62.);
    float bevel = soft((abs(crossBlade)-.87*width)/max(aa,6.));
    float steel = (.11+bevel*.43+relief*.40)*(.3+dye.g);
    ink += float3(.61,.79,1.)*blade*steel*(catchSky*.62+touch+awake*.25+sweep);
    ink += float3(1.,.70,.30)*engraved*(.12*catchSky+.39*awake+.66*sweep+.66*touch);
    float core = soft(length(hilt)*.014);
    ink += float3(.16,.44,.92)*core*(.09+.19*heat+.25*touch);
    ink += oldKingsStone(float2(hilt.x+.42*hilt.y, hilt.y)/float2(16.,15.),
                         eye, float3(.18,.58,1.), .18+.70*heat+touch, dye);

    // The solder follows both irregular lips of the fracture. Its centre
    // freezes to chased gold after the white-hot meniscus has passed.
    [branch] if(abs(cut.x)<152. && abs(cut.y)<130.)
    {
        float upper = 510.+.20*(xy.x-650.)+13.*smoothstep(691.,708.,xy.x);
        float lower = 528.+15.*smoothstep(673.,697.,xy.x)+15.*smoothstep(713.,743.,xy.x);
        float seam = xy.y-.5*(upper+lower);
        float brim = abs(seam)-.5*(lower-upper);
        float span = 1.-smoothstep(51.-aa,54.+aa,abs(cut.x+.44*cut.y));
        float gap = span*(1.-smoothstep(-aa,aa,brim))*(1.-smoothstep(.13,.31,dye.g));
        float arrive = 149.-305.*heat;
        float fused = smoothstep(-13.,12.,cut.x-arrive);
        float white = soft((cut.x-arrive)/23.);
        float grain = cloud(xy*.29);
        float3 solder = float3(.93,.68,.34)*(.68+.30*grain+.35*soft(brim/3.));
        ink = lerp(ink,solder,gap*fused);
        ink += float3(1.,.66,.22)*(white+.31*touch)*span*soft(brim/6.);
        ink += float3(1.,.41,.12)*soft(seam/31.)*soft(cut.x/78.)*
               (.38*white+.092*fused+.12*touch);
    }
    return ink;
}

float3 oldKingsCrown(float2 xy, float2 eye, float touch, float3 dye, float relief, float3 ink)
{
    float t = _CardView.z;
    float heat = saturate(_Kindle);
    float2 centre = xy-float2(605.,566.);
    // Size and shear change around the receding ellipse of the circlet.
    float4 setting = xy.x<206. ? float4(131.,587.,15.,24.) :
                     xy.x<425. ? float4(294.,565.,21.,26.) :
                     xy.x<779. ? float4(605.,566.,56.,61.) :
                     xy.x<930. ? float4(872.,566.,17.,26.) :
                                 float4(986.,596.,10.,21.);
    float2 q = (xy-setting.xy)/setting.zw;
    q.x -= .28*q.y*clamp((setting.x-605.)/314.,-1.,1.);
    float pulse = .93+.07*sin(2.7*t+.012*xy.x);
    float travel = 737.*heat-67.;
    float distanceToCut = abs(centre.x)+.41*abs(centre.y);
    float front = soft((distanceToCut-travel)/47.);
    float ember = smoothstep(-51.,30.,travel-distanceToCut);
    float lit = smoothstep(-66.,20.,travel-abs(setting.x-605.));
    float power = .13+touch*.74+lit*pulse*.82;
    ink += oldKingsStone(q,eye,float3(1.,.164,.046),power,dye);

    // Light propagates around the engraved chevrons, leaving the recessed
    // iron dark. Rake the enamel with a second, view-dependent highlight.
    float band = xy.y-.000131*(xy.x-530.)*(xy.x-530.);
    float top = min(594.,468.+.66*abs(xy.x-605.));
    float mask = smoothstep(top-29.,top,xy.y)*(1.-smoothstep(793.,813.,band));
    float metal = smoothstep(.135,.48,dye.g);
    float inlay = smoothstep(.057,.196,dye.r-dye.b)*metal;
    float sweep = soft((centre.x+.41*centre.y-655.*eye.x-214.*sin(.49*t))/76.);
    float lustre = sweep*.36+touch*.85;
    ink += float3(1.,.67,.24)*mask*inlay*(front*.69+ember*.31*pulse+lustre);
    ink += float3(.91,.89,.84)*mask*relief*metal*(lustre+.26*front);
    float spill = soft((band-868.)/85.)*soft(centre.x/380.);
    float furnace = .54+.27*sin(t*3.7)+.19*sin(t*7.6);
    ink += float3(1.,.30,.06)*spill*metal*(.52*ember+.08*furnace);
    ink += float3(1.,.36,.10)*soft(length(xy-float2(974.,299.))/101.)*
           (.22*furnace+.21*heat)*smoothstep(.28,.66,dye.r);
    return ink;
}

float3 OldKings(float2 p, float3 ray, float pix, float3 ink, int id)
{
    float2 uv = p/(2.*(cardSize-.012))+.5;
    float2 xy = float2(uv.x,1.-uv.y)*float2(1060.,1484.);
    float t = _CardView.z;
    float2 view = normalize(ray).xy;
    float2 eye = clamp(view*1.38+_CardTouch.xy*_CardTouch.z*.81,-1.,1.);
    float touch = _CardTouch.z*soft(length(p-_CardTouch.xy)*6.9);
    float aa = clamp(pix*750.,1.,7.);
    float lod = max(0.,log2(aa)-.47);
    float3 dye = oldKingsPigment(uv,lod);
    float2 stepUV = aa*float2(.00085,.00043);
    float relief = saturate(3.4*(oldKingsPigment(uv+stepUV,lod).g
                                -oldKingsPigment(uv-stepUV,lod).g));
    [branch] if(id==2)
    {
        ink = oldKingsBlade(xy,eye,touch,aa,dye,relief,ink);
        float2 snow = float2(p.x+.083*t,-p.y)+view*.061;
        float flakes = cinders(snow,t*2.5,13.)+.66*cinders(snow*.68+.08*view,t*1.51,8.);
        ink += float3(.63,.79,.93)*flakes*(.67+.35*_Kindle+.47*touch);
    }
    else
    {
        ink = oldKingsCrown(xy,eye,touch,dye,relief,ink);
        float motes = cinders(p-.05*view,t*.46,14.)*soft((p.x+.51-.18*p.y)*2.6);
        float sparks = cinders(p+.09*view,t*1.53,8.)*smoothstep(-.45,.38,p.x);
        ink += float3(.93,.77,.52)*motes*.48+float3(1.,.38,.08)*sparks*(.43+.79*_Kindle);
    }
    return ink;
}

#endif
