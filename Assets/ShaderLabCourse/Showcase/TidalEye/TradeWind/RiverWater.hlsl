#ifndef TRADE_RIVER_WATER
#define TRADE_RIVER_WATER
float _Turn;
float _CutActive;
float4 _Spoon[2], _Pressure[2], _CutBounds[2];
float4 _CutStart[20], _CutEnd[20];
float4 _Spray[48], _Kick[48];
float4 _Brood[4];
sampler2D _ChannelEdges;

// Draw the surface response in the same frame of reference as each swimmer.
float streamLife(float2 q,float t,float white,inout float2 slope,inout float foam)
{
    float ao=1;
    [branch]if(distance(q,_Brood[0].xy)<10.)
    {
        [unroll]for(int j=0;j<4;j++)
        {
            float4 bird=_Brood[j];
            float2 across=float2(bird.w,-bird.z);
            float size=j==0?1.:.48;
            float2 r=(q-bird.xy)/size;
            float aft=-dot(r,bird.zw);
            float crosswise=dot(r,across);
            float hull=length(float2(crosswise*1.6,aft));
            float v=abs(crosswise)-.28*aft-.31;
            float trail=smoothstep(-.39,.36,aft)*(1.-smoothstep(.15,4.78,aft))*exp(-4.*abs(v));
            slope+=.116*size*across*sign(crosswise)*trail*cos(v*21.-t*2.2);
            slope+=.059*r/(length(r)+.01)*exp(-abs(hull-.61)*5.)*sin(21.*hull-t*3.9);
            foam+=.27*trail*white;
            ao*=1.-.47*exp(-2.68*hull*hull);
        }
    }
    float2 delta=q-_Mill.xz;
    [branch]if(dot(delta,delta)<88.)
    {
        float2 drive=float2(-_Axle.z,_Axle.x);
        float downstream=dot(delta,drive);
        float across=dot(delta,_Axle.xz);
        float boil=length(float2(across,max(0.,abs(downstream-.29)-1.86)));
        float splash=1.-smoothstep(.64,1.81,boil+white*.39);
        float tail=1.-smoothstep(.27,1.,length(float2(across*.389,downstream*.14)));
        float churn=noise2(float2(3.17*across,downstream*1.57-t*2.39));
        foam+=smoothstep(.195,.649,.52*churn+.48*white)*(.77*splash+.54*tail);
        slope+=drive*(.19*splash*sin(11.*downstream-6.9*t)+.06*tail*churn);
        slope+=_Axle.xz*sign(across)*.055*exp(-1.83*boil)*sin(boil*11.-t*6.);
    }
    return ao;
}

// Refract into a bed fixed in world space. A gravel shelf gives way to
// clear green water in the channel. Avoid projected textures at grazing angles.
float3 throughWater(float2 q,float3 rd,float3 normal,float t,float lit,float d)
{
    float2 banks=tex2Dlod(_ChannelEdges,float4((q.y+256.5)/2048.,.5,0,0)).rg;
    float width=max(0.,min(q.x-banks.x,banks.y-q.x));
    float shoal=noise2(q*.061+noise2(q*.128)*.56);
    float depth=.21+smoothstep(0.,46.,width+2.4*shoal)*1.68+1.1*shoal;
    float3 ray=refract(rd,normal,.75);
    float2 bed=q+depth*ray.xz/max(.53,-ray.y);
    float3 stream=lerp(float3(.042,.337,.294),float3(.019,.183,.203),smoothstep(.3,2.87,depth));
    float see=(1.-smoothstep(14.,45.,d))*exp(-.81*depth)*smoothstep(.035,.24,-rd.y);
    [branch] if(see>.001)
    {
        float3 shingle=tex2Dlod(_Scree,float4(bed*.39,0,clamp(log2(d*_Texel.y*437.),0.,4.))).rgb;
        float2 lens=bed*1.31+.57*noise2(bed*2.07+t*.17);
        float sun1=noise2(lens*2.09+float2(.13,-.27)*t);
        float sun2=noise2(lens.yx*1.59+float2(.29,.1)*t);
        float lace=exp(-18.*abs(sun1-sun2-.115))*smoothstep(.06,.4,sun1);
        float3 gravel=.11+shingle*float3(1.43,1.55,1.13);
        gravel+=float3(.49,.49,.22)*lace*lit;
        stream+=see*gravel*float3(.85,.925,.71);
    }
    return stream*(.56+.64*lit+.081*noise2(q*.65));
}

// Closest point along the actual immersed portion of a spoon in world XZ.
float alongCut(float2 q,float2 a,float2 b)
{
    float2 ab=b-a;
    return saturate(dot(q-a,ab)/max(dot(ab,ab),.00001));
}
float2 fromSpoon(float2 q,float4 spoon)
{
    return q-lerp(spoon.xy,spoon.zw,alongCut(q,spoon.xy,spoon.zw));
}
float raisedLip(float2 q)
{
    float h=0;
    [unroll] for(int j=0;j<2;j++)
    {
        float2 away=fromSpoon(q,_Spoon[j]);
        float pressure=dot(away,_Pressure[j].xy);
        // A roll of water on the loaded face, a depression in its lee.
        h+=pressure*exp(-dot(away,away)*20.)*_Pressure[j].z*.395;
    }
    return h;
}

void disturbedWater(float2 q,float t,float bubbles,bool2 sides,inout float2 slope,inout float foam)
{
    float grain=noise2(q*4.73+float2(.16,-1.96)*t);
    float fleck=noise2(q*24.73+float2(1.4,-12.6)*t);
    float salt=0;
    [unroll] for(int j=0;j<2;j++)
    {
        float2 away=fromSpoon(q,_Spoon[j]);
        float2 pressure=_Pressure[j].xy;
        float r=length(away);
        float m=dot(away,pressure);
        float roll=exp(-13.*abs(m-.139))*_Pressure[j].w;
        float push=_Pressure[j].z*(1.-smoothstep(.09,.44,r));
        slope+=push*(away/(r+.025)*(.16+.24*roll)-pressure*.28*cos(m*15.));
        salt+=push*(.34+.7*roll+.43*grain)*smoothstep(.22,.68,.57*bubbles+.43*fleck);
    }

    // Each sample joins two consecutive points of a stroke, not two points on
    // the moving hull. Drift, broaden and curl the streak after the blade exits.
    float2 current=float2(-.07,.54);
    int stride=all(sides)?1:2;
    [loop] for(int k=sides.x?0:1;k<20;k+=stride)
    {
        float4 a=_CutStart[k], b=_CutEnd[k];
        if(a.w==0. || t-b.z>=2.65)continue;
        float2 first=a.xy+current*(t-a.z), last=b.xy+current*(t-b.z);
        float u=alongCut(q,first,last);
        float age=t-lerp(a.z,b.z,u);
        float2 offset=q-lerp(first,last,u);
        float range=.63+.91*age;
        if(dot(offset,offset)>range*range)continue;

        float radius=length(offset);
        float2 radial=offset/(radius+.026);
        float2 tangent=float2(-radial.y,radial.x)*sign(a.w);
        float weight=lerp(abs(a.w),b.w,u)*(1.-smoothstep(.14,2.65,age));
        float rim=radius-.101-age*.806+(.5-grain)*(.067+.096*age);
        float pulse=exp(-5.9*abs(rim))/(1.+age*.55);
        slope+=radial*(.171*weight*pulse*sin(rim*25.7));
        float core=exp(-radius*radius/(.052+.134*age));
        float spin=(radial.x*radial.y*3.+sin(radius*20.-age*8.3+2.54*grain));
        slope+=core*weight*(.164*tangent+.089*spin*radial);
        float broken=smoothstep(.392,.675,.64*bubbles+.36*fleck+.24*(grain-.48)+.059*spin);
        salt+=weight*broken*(.148*pulse+.64*core*exp(-age*.65));
    }
    foam+=.74*(1.-exp(-1.66*salt));
}

// Short-crested wind waves in two crossing trains. The long ripples advect with
// the current. Return both height and slope so reflections meet the waterline.
float3 riverWaves(float2 p,float t,float d)
{
    float2 drift=p-float2(-.32,.83)*t;
    float gust=noise2(drift*.134);
    float2 front=float2(.764,.645);
    float amplitude=.055;
    float freq=1.92;
    float3 waves=0;
    [unroll]for(int j=0;j<8;j++)
    {
        float a=dot(drift,front)*freq+sqrt(9.81*freq)*t+.8*sin(dot(drift,front.yx)*freq*.27+t);
        float fade=1.-smoothstep(.29,1.28,freq*d*_Texel.y);
        float2 slope=front*(sin(a)*.71+.28*sin(2.*a))*amplitude*fade;
        waves+=float3(slope,amplitude/freq*(cos(a)*.71+.14*cos(2*a))*fade);
        drift+=slope*.52;
        front=mul(float2x2(.337,-.941,.941,.337),front);
        freq*=1.797;
        amplitude*=.742;
    }
    return waves*(.52+.92*gust);
}

float3 riverLight(float2 uv,float3 rd,float dist,float farDepth,float3 waves)
{
    float3 p=_RiverEye+rd*dist;
    float2 q=p.xz;
    float t=_Sailing.x;
    float2 delta=q-_Hull.xz;
    float2 aft=-_Sailing.zw,side=float2(-aft.y,aft.x);
    float tail=dot(delta,aft),beam=dot(delta,side);
    float track=tail*sign(_Sailing.y);
    float behind=max(track-1.,0.);
    float curve=beam-_Turn*min(behind*behind*.029,6.);
    float ch=abs(curve)-.268*(track+3.);
    float energy=saturate(abs(_Sailing.y)*.17);
    float wake=energy*smoothstep(-3.1,.74,track)*(1-smoothstep(2,20,track));
    float rings=exp(-abs(ch)*1.54)*wake;
    float path=length(float2(beam*1.3,tail*.33));
    float bow=exp(-13.*abs(path-.89))*energy;
    float2 flow=q-float2(-.11,.77)*t;
    float white=fbm(flow*float2(13,6)+.72*noise2(q*1.7));
    float2 n=waves.xy;
    n+=side*sign(curve)*rings*.129*sin(8.26*ch+2.8*white);
    n+=side*sign(beam)*bow*.083;
    float foam=(.34*rings+.095*wake*exp(-abs(curve))+.47*bow)*smoothstep(.445,.7,white);
    bool2 sides=bool2(all(q>=_CutBounds[0].xy) && all(q<=_CutBounds[0].zw),
                      all(q>=_CutBounds[1].xy) && all(q<=_CutBounds[1].zw));
    [branch]if(_CutActive>.5 && any(sides))
        disturbedWater(q,t,white,sides,n,foam);
    float birdShade=streamLife(q,t,white,n,foam);
    float3 normal=normalize(float3(n.x,1,n.y));
    float3 reflectedRay=reflect(rd,normal);
    float2 warp=float2(dot(normal.xz,normalize(_Across.xz)),dot(normal.xz,normalize(_Ahead.xz)));
    float2 shift=warp*float2(.32,.83)*saturate(38/dist);
    shift.y=clamp(shift.y,rd.y*.76,-rd.y*.68);
    float4 mirror=tex2Dlod(_Reflection,float4(saturate(uv+shift),0,0));
    float3 reflected=mirror.rgb;
    if(mirror.a>dist+2000. && dist>13.)
    {
        // Avoid pulling a strip of sky across the reflected shoreline
        // when a high wave facet samples above a very close bank.
        float4 nearRay=tex2Dlod(_Reflection,float4(uv+shift*.18,0,0));
        float4 straight=tex2Dlod(_Reflection,float4(uv,0,0));
        reflected=lerp(reflected,nearRay.a<dist+2000.?nearRay.rgb:straight.rgb,smoothstep(13.,28.,dist));
    }
    float f=pow(1.-saturate(dot(-rd,normal)),4.4);
    float lit=sunlit(p,float3(0,1,0))*patchSun(p);
    float3 river=throughWater(q,rd,normal,t,lit,dist);
    float3 col=lerp(river,reflected*float3(.967,.994,.999),.078+.849*f);
    // Small steep wave facets see the bright sky between the peaks.
    float window=exp(-13.*abs(reflectedRay.x-.205)-9.*abs(reflectedRay.y-.325));
    float sparkle=smoothstep(.23,.74,window)*smoothstep(.1,.45,white);
    float fleck=smoothstep(.09,.17,normal.z+.58*normal.x)*smoothstep(.51,.765,white);
    col+=float3(1.,.926,.684)*(.073*window+.57*sparkle+1.65*fleck)*lit;
    col+=float3(.53,.583,.613)*smoothstep(.47,.94,reflectedRay.y)*.23;
    col+=pow(saturate(dot(reflectedRay,_Sun)),672.)*2.*lit*float3(1.,.9,.74);
    float banks=1-smoothstep(.05,1.75,farDepth-dist);
    float tide=smoothstep(.665,.83,white)*smoothstep(.69,.82,noise2(flow*float2(3.4,.51)));
    col=lerp(col,float3(.776,.795,.814),saturate(foam+.36*banks*white+.48*tide));
    col*=birdShade*(1.-.54*exp(-2.34*max(0.,path-.82)));
    return mist(col,p,_RiverEye,dist*.51);
}

// Compare nearby depths at two radii. This darkens sheltered cracks where
// loose blocks meet the hillside while rejecting distant silhouettes.
float shelter(float2 uv,float depth)
{
    float f=0;
    [unroll]for(int j=0;j<10;j++)
    {
        float angle=j*2.39996;
        float r=1.44+.128*j*j;
        float2 offset=_Texel.xy*float2(cos(angle),sin(angle))*r;
        float rel=(depth-tex2Dlod(_Bank,float4(uv+offset,0,0)).a)/max(depth,.1);
        f+=smoothstep(.00052*r,.003*r,rel)*(1.-smoothstep(.018,.103,rel));
    }
    return 1.-min(.29,.063*f)*(1-.7*smoothstep(92.,430.,depth));
}
float4 riverPrint(Film i):SV_Target
{
    float2 uv=i.uv;
    float3 rd=lineOfSight(uv);
    float4 plate=tex2D(_Bank,uv);
    float dist=_RiverEye.y/max(1e-5,-rd.y);
    float3 col=plate.rgb;
    if(plate.a<1100)col*=shelter(uv,plate.a);
    [branch] if(dist<plate.a+.48 && dist<2400)
    {
        float2 shore=_RiverEye.xz+rd.xz*dist;
        float3 waves=riverWaves(shore,_Sailing.x,dist);
        [branch]if(_CutActive>.5 && distance(shore,_Hull.xz)<3.64)
            waves.z+=raisedLip(shore)*saturate(-rd.y*8.6);
        dist*=1.-waves.z/_RiverEye.y;
        if(dist<plate.a)col=riverLight(uv,rd,dist,plate.a,waves);
    }
    float2 edge=(uv-.5)*float2(1,.86);
    col*=1.-.17*dot(edge,edge);
    col=max(0,(col-.185)*1.065+.18);
    col=lerp(col,.768+.232*(1-exp(-max(col-.768,0)*4.31)),step(.768,col));
    float tone=luminance(col);
    col=lerp(tone.xxx,col,1.029);
    col+=float3(.006,.008,.011)*saturate(1-2*tone);
    col+=(samples(i.pos.xy).g-.5)*.012;
    return float4(saturate(col),1);
}
// Short ballistic fans at the catch, a lower sheet on the drive and beads
// falling independently from the wood on recovery. Slots are time-stamped,
// so there is no simulation step while paused or while orbiting the camera.
struct Spindrift
{
    float4 pos:SV_POSITION;
    float3 world:TEXCOORD0;
    float2 disc:TEXCOORD1;
    float4 tint:TEXCOORD2;
};
Spindrift splashVertex(uint vertex:SV_VertexID)
{
    Spindrift o=(Spindrift)0;
    o.pos=float4(0,0,0,1);
    uint id=vertex/6u, packet=id/32u, bead=id%32u;
    float4 start=_Spray[packet], kick=_Kick[packet];
    float age=_Sailing.x-start.w;
    bool drip=kick.w>2.5;
    if(kick.z<=0. || age<0. || age>.72 || (drip && bead>=7u))return o;
    float4 r=samples(float2(id%256u,id/256u+floor(start.w*53.))+.5);
    uint v=vertex%6u;
    float2 corner=float2((v==1u || v==2u || v==4u)?1:0,(v==0u || v==1u || v==3u)?0:1);
    float2 drive=kick.xy, across=float2(-drive.y,drive.x);
    float power=.36+.64*kick.z;
    if(!drip && bead<8u)
    {
        // Eight joined strips roll up from the surface. Keep the lower edge
        // rooted in the wake rather than throwing large billboards into the air.
        float2 seed=float2(packet,floor(start.w*71.));
        float4 strip=samples(seed+.5);
        float u=(bead+corner.x)*.25-1.;
        float ridge=noise2(seed+u*4.8);
        float speed=(1.24+.44*strip.x)*power;
        float h=age*(speed-4.905*age);
        if(h<=0)return o;
        float fan=1.-u*u;
        float peak=h*fan*(.54+.85*ridge);
        float along=age*(.57+.9*strip.y)+.071*corner.y+.035*ridge;
        float2 p=start.xz+drive*along+across*(u*(.135+.61*age)+.09*(strip.z-.5));
        o.world=float3(p.x,lerp(-.014,peak,corner.y),p.y);
        o.pos=mul(_Film,float4(o.world,1));
        o.disc=float2(u,corner.y);
        o.tint=float4(strip.zw,1.,power*fan*saturate(h*23.)*.52);
        return o;
    }
    float2 jet=drive*(.25+1.08*r.x)+(r.y-.5)*across*3.26;
    float lift=.78+1.36*r.w;
    if(kick.w>.5)lift*=1.23;
    if(drip){jet*=.24;lift=.16+.34*r.z;}
    float2 flow=jet*power+float2(-.05,.24);
    float3 velocity=float3(flow.x,lift*power,flow.y);
    float3 p=start.xyz+age*velocity;
    p.y-=4.905*age*age;
    if(p.y<-.039)return o;
    p.xz+=across*(r.z-.5)*(drip?.09:.26);
    velocity.y-=9.81*age;
    float3 right=normalize(_Across),up=normalize(_High);
    float2 dir=normalize(float2(dot(right,velocity),dot(up,velocity))+.0001);
    float3 axis=right*dir.x+up*dir.y;
    float3 width=right*dir.y-up*dir.x;
    o.disc=2.*corner-1.;
    float size=.0029+.0058*r.z;
    float stretch=1.25+min(1.98,abs(velocity.y)*.92);
    p+=size*power*(o.disc.x*width+o.disc.y*stretch*axis);
    o.world=p;
    o.pos=mul(_Film,float4(p,1));
    float fade=saturate((.72-age)*8.)*power*saturate(p.y*23.);
    o.tint=float4(r.x,r.y,0.,fade*(.57+.33*r.x));
    return o;
}
// A wet board crosses the waterline every 10 degrees. Reconstruct the
// release point at the instant each drop detached, then let it fall freely.
Spindrift paddleDrip(uint vertex:SV_VertexID)
{
    Spindrift o=(Spindrift)0;
    uint bead=vertex/6u;
    float4 r=samples(float2(bead%256u,bead/256u+117u)+.5);
    float omega=22.*.017453293;
    float theta=.563+.63*r.x*r.x;
    float cycle=360./(22.*36.);
    float age=frac((_Sailing.x-theta/omega)/(cycle*3.)+float(bead%3u)/3.)*cycle*3.;
    float2 forward=float2(-_Axle.z,_Axle.x);
    float2 u=float2(sin(theta),cos(theta));
    float2 velocity=omega*4.22*u.yx;
    float2 crossSection=float2(0,_Mill.y)+4.22*float2(u.x,-u.y);
    crossSection+=age*(velocity*(.67+.31*r.y)+float2(.41*(r.z-.5),-.39*r.w));
    crossSection.y-=4.905*age*age;
    float2 xz=_Mill.xz+_Axle.xz*((r.y-.5)*(2.07+.26*age))+forward*crossSection.x;
    float3 p=float3(xz.x,crossSection.y,xz.y);
    uint v=vertex%6u;
    float2 corner=float2((v==1u || v==2u || v==4u)?1:-1,(v==0u || v==1u || v==3u)?-1:1);
    float3 stretch=float3(velocity.x*forward.x,velocity.y-9.81*age,velocity.x*forward.y);
    p+=corner.x*normalize(_Across)*(.007+.017*r.z)+corner.y*.017*stretch;
    o.pos=mul(_Film,float4(p,1));
    o.world=p;
    o.disc=corner;
    o.tint=float4(r.xy,0.,.26+.53*r.w);
    return o;
}
float4 splashColour(Spindrift i):SV_Target
{
    // The film's alpha is not a depth buffer. Compare against pre-water
    // range so a far oar cannot shine through the hull, a rock, or the rower.
    float depth=tex2Dlod(_Bank,float4(i.pos.xy*_Texel.xy,0,0)).a;
    clip(min(depth-distance(i.world,_RiverEye),i.world.y+.006));
    float2 uv=i.disc;
    float alpha=i.tint.w,glint;
    if(i.tint.z>.5)
    {
        float2 seed=uv*float2(9.2,3.7)+i.tint.xy*137.;
        float grain=.64*noise2(seed)+.36*noise2(seed*3.54);
        float edge=smoothstep(.72,.98,uv.y+.23*(grain-.5));
        alpha*=smoothstep(.018,.28,uv.y)*(.53+.55*edge+.34*grain);
        glint=saturate(.19+.48*edge+1.54*(grain-.41));
    }
    else
    {
        alpha*=1.-smoothstep(.22,1.,dot(uv,uv));
        glint=saturate(.47+.51*i.tint.y+.29*uv.y);
    }
    float3 water=lerp(float3(.207,.284,.29),float3(.922,.948,.967),glint);
    return float4(water,alpha);
}
#endif
