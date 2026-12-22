#ifndef TRADEWIND_WILD_VALE
#define TRADEWIND_WILD_VALE

// A folded, swept vane. Intersect the curved surface along the viewing ray,
// then split its trailing edge into individual tapered primary barbs.
float3 wildFlight(float3 ro,float3 rd,float aa,float t,float heat,float3 paper)
{
    float3 x=ro;
    float spine=0.;
    [unroll] for(int i=0;i<4;i++)
    {
        spine=.41*x.y*x.y+.011*sin(7.*x.y+t);
        float height=.093*x.y*x.y-.285*abs(x.x-spine)+.01*sin(9.*x.y+t);
        x=ro+rd*((height-ro.z)/rd.z);
    }
    float u=x.x-spine;
    float v=saturate((x.y+.337)/.82);
    float edge=sin(PI*v);
    float width=pow(saturate(edge),.66)*(u>0.?.124:.186)*(1.14-.30*v);
    float s=abs(u)/max(.0005,width);
    float strand=x.y-abs(u)*(.58+.56*v)-.83*u*u;
    float seed=coin(float2(floor(strand*21.),sign(u)));
    float split=abs(frac(strand*21.)-.5);
    float cut=soft(split*17.)*step(.55,seed)*smoothstep(.23,.86,s)*.092;
    float outline=abs(u)-width+cut+.006*sin(370.*strand)*saturate(s);
    outline=max(outline,max(-.337-x.y,x.y-.483));
    float stem=.010-.007*v;
    float shaft=max(abs(u)-stem,abs(x.y+.01)-.49);
    float mask=1.-smoothstep(-aa,aa,min(outline,shaft));
    float3 gold=float3(1.,.626,.17), ivory=float3(1.,.922,.704);
    float shine=soft((strand+.24*sin(t*1.79)+rd.x*.44)*11.);
    float wave=soft((x.y-.31*sin(t*1.22)-.059*sin(8.*u))*26.);
    float3 c=paper+gold*(.043+.15*heat)*soft(outline*17.);
    if(mask<=.001)return c;
    float grooves=sin(486.*strand)*.118+cos(251.*strand)*.073;
    float facing=.62+.26*sin(13.*x.y-6.*rd.x+sign(u)*1.96+8.*u);
    float3 metal=lerp(float3(.42,.191,.048),gold,saturate(facing+grooves));
    metal+=ivory*(.11*facing+.43*shine+.25*soft(outline*175.));
    float stripe=cos((u/stem-.13)*PI)*.31+.58;
    metal=lerp(metal,gold*stripe+ivory*pow(saturate(stripe),6.),1.-smoothstep(-aa,aa,shaft));
    metal+=ivory*(.096+.57*heat)*wave+heat*gold*.12;
    return lerp(c,metal,mask);
}

// Frost fang and web crystal share a bound and a metal finial, but have
// distinct sections and ray intersections. y=0 is the pendant centre.
float wildField(float3 p,bool fang)
{
    float v=saturate((p.y+.415)/.668);
    float2 q=p.xz;
    float shape;
    if(fang)
    {
        q.x-=.278*(1.-v)*(1.-v)-.083;
        shape=length(q*float2(.90,1.10))-.137*v*(1.70-.70*v);
        shape=max(shape,max(-p.y-.415,p.y-.249));
    }
    else
    {
        // Eight planar facets meeting a double crown.
        float2 side=abs(q);
        float oct=max(max(side.x,side.y),dot(side,float2(.707107,.707107)));
        shape=oct-min(.198-.26*abs(p.y+.034),.239-.646*abs(p.y+.034));
    }
    float2 top=p.xz+float2(fang?.083:0.,0.);
    float width=fang?.152:.106;
    float flange=length(top)-width;
    float metal=max(flange+.34*abs(p.y-.247),abs(p.y-.247)-.053);
    float eye=length(float2(length(float2(top.x,p.y-.347))-.069,top.y))-.014;
    return min(shape,min(metal,eye));
}

float3 wildStone(float3 ro,float3 rd,float aa,float t,float heat,float3 c,bool fang)
{
    float closest=-dot(ro,rd);
    float r2=dot(ro+rd*closest,ro+rd*closest);
    if(r2>.51*.51)return c;
    float l=sqrt(max(0.,.51*.51-r2)), dist=closest-l;
    float nearest=1.,hit=dist;
    [loop] for(int i=0;i<56;i++)
    {
        float h=wildField(ro+dist*rd,fang);
        if(h<nearest){nearest=h;hit=dist;}
        if(h<aa*.042 || dist>closest+l)break;
        dist+=max(h*.58,.11*aa);
    }
    if(nearest>aa)return c;
    float3 p=ro+rd*hit;
    float2 e=float2(.00053,0.);
    float3 n=normalize(float3(
        wildField(p+e.xyy,fang)-wildField(p-e.xyy,fang),
        wildField(p+e.yxy,fang)-wildField(p-e.yxy,fang),
        wildField(p+e.yyx,fang)-wildField(p-e.yyx,fang))+float3(0.,0.,1.e-8));
    float3 rv=reflect(rd,n);
    float fres=pow(1.-saturate(dot(-rd,n)),3.);
    float glint=soft((rv.x+rv.y*.64+.31*sin(t*.92))*6.);
    float rim=soft((rv.x+.68*rv.z-.19)*24.);
    float ang=atan2(p.x+(fang?.083:0.),p.z+.000001);
    float3 silver=float3(.85,.938,1.);
    float3 jewel=fang?float3(.25,.71,1.):float3(.628,.21,1.);
    float3 surface;
    if(p.y>.195)
    {
        float groove=soft((abs(p.y-.247)-.037)*172.);
        float braid=soft((abs(p.y-.247)-.021*abs(cos(8.*ang)))*154.);
        float spec=.47+.27*sin(rv.y*10.+rv.z*6.)+.35*glint+.39*rim;
        surface=silver*(spec+.27*groove)+fres*.26;
        surface=lerp(surface,jewel*(.17+.81*heat)+.121,braid);
    }
    else if(fang)
    {
        // Lines travel through the enamel along the bend of the tooth.
        float channel=p.x-.278*pow(saturate((.253-p.y)/.668),2.);
        float grain=sin(channel*309.+3.*sin(p.y*16.))*sin(p.y*172.+channel*174.);
        float crack=soft((sin(28.*p.y+cloud(p.xy*39.)*4.+sin(p.x*49.)))*10.);
        float ridges=pow(abs(cos(ang*7.+p.y*7.)),10.);
        float pulse=soft((p.y+.105-.30*cos(t*2.))*16.);
        float3 bone=lerp(float3(.233,.352,.45),float3(.949,.907,.75),saturate(.75*n.z-.27*n.x+.10*grain));
        surface=bone*(.89-.17*ridges)+silver*(.21*glint+.33*rim+.36*fres);
        surface+=jewel*(.12+.36*heat)*pulse+jewel*crack*(.11+.77*heat);
    }
    else
    {
        // A moving caustic behind the crystal, occluded by crossed silver wire.
        float3 path=refract(rd,n,.646);
        float2 core=p.xy+path.xy*.19;
        float fire=.5+.5*cos(29.*core.x+17.*core.y+rv.x*7.+t*1.77);
        float knot=soft(length(core*float2(11.,6.)));
        float hot=soft(length(core+float2(.018*cos(t*2.),.054*sin(t*2.)))*36.);
        float wire=abs(abs(p.y+.034)-(.19+.09*cos(4.*ang)));
        float silk=soft(wire*172.)+.6*soft((wire-.014)*218.);
        surface=jewel*(.21+.44*fire+.36*knot+.42*heat);
        surface+=silver*(.065+.46*glint+.35*rim+.23*fres+hot*(.29+.61*heat));
        surface=lerp(surface,silver*(.52+.29*rim+.19*fire),saturate(silk));
    }
    return lerp(c,surface,1.-smoothstep(.04*aa,.83*aa,nearest));
}

// A shallow optical window keeps slender silhouettes readable when tilted.
float3 WildVale(float2 p,float3 ray,float pix,float3 c,int id)
{
    float t=_CardView.z;
    bool bird=id==7, fang=id==11;
    float2 center=float2(.015*sin(.84*t),.22+.021*cos(1.1*t));
    float hover=_CardTouch.z*soft(length(_CardTouch.xy-center)*3.4);
    float heat=saturate(max(_Kindle,.24*_CardTouch.w)+.10*hover);
    float2 q=p-center;
    float r=length(q), aa=max(.00065,pix);
    float pitch=.14*sin(1.31*t);
    float roll=bird?-.56+.12*cos(.78*t):.124*sin(1.11*t);
    float yaw=bird?.31*sin(t*1.33):(fang?.62*sin(t*1.17):t*.42);
    yaw+=.24*hover*_CardTouch.x;
    float lift=.048+.042*hover+.041*heat;
    float3 view=normalize(float3(.38*ray.xy,min(ray.z,-.86*length(ray.xy)-.001)));
    float3 ro=jewelFrame(float3(q,-lift),pitch,roll);
    float3 rd=jewelFrame(view,pitch,roll);
    ro.xz=goldRotate(ro.xz,-yaw);
    rd.xz=goldRotate(rd.xz,-yaw);
    float3 tint=bird?float3(1.,.63,.16):(fang?float3(.36,.78,1.):float3(.75,.30,1.));
    c=c*(1.-.32*soft(r*3.))+tint*(.06+.14*heat)*soft(r*3.3);
    c+=tint*cinders(q,t*1.54,11.)*(.42+.72*heat);
    if(bird)
    {
        float2 d=goldRotate(q,-roll);
        float wind=d.x-.11*sin(8.*d.y-1.8*t)-.09*sin(5.*d.y+t);
        float streak=soft((abs(wind)-.23)*165.)+.42*soft((abs(wind)-.251)*220.);
        float spangle=soft((d.y+.57-1.14*frac(.51*t+step(0.,wind)*.5))*9.);
        c+=tint*streak*soft(r*2.)*(.25+heat*.32+spangle);
        c=wildFlight(ro,rd,aa,t,heat,c);
    }
    else
    {
        // Anchor the suspension to the projection of the rotating eyelet.
        float3 eye=float3(fang?-.083:0.,.413,0.);
        eye.xz=goldRotate(eye.xz,yaw);
        eye.yz=goldRotate(eye.yz,pitch);
        eye.xy=goldRotate(eye.xy,roll);
        float2 cord=q-eye.xy+view.xy*((eye.z+lift)/view.z);
        float silk=soft(cord.x/max(.0017,aa))*smoothstep(-.011,.002,cord.y);
        c+=silk*float3(.49,.53,.58);
        if(fang)
        {
            float moon=max(length(q)-.365,.334-length(q-float2(.072,.075)));
            float moonlight=.34+.25*heat+.16*sin(t-8.*q.y);
            c+=tint*moonlight*(.35*soft(moon*48.)+1.-smoothstep(-aa,aa,moon));
            float2 d=goldRotate(q,.47);
            float claw=abs(d.x-.222-.083*sin(6.*d.y+t*.44));
            float score=abs(frac(claw*16.+.5)-.5)/16.;
            float taper=soft(d.y*3.8)*soft(claw*11.);
            c+=tint*(.16+.93*heat)*taper*soft(score/(aa+.006*taper));
        }
        else
        {
            float a=atan2(q.y,q.x+.000001);
            float spokes=soft(sin(7.*a)*r/(7.*aa));
            float sag=.145*cos(14.*a)+.044*sin(5.*a+t);
            float arc=soft((frac(r*10.+sag)-.5)/(10.*aa));
            float pulse=soft((frac(r*2.-t*.68)-.5)*9.);
            float gleam=.22+(.27+heat*.69)*pulse;
            c+=float3(.69,.51,.96)*gleam*(spokes+.71*arc)*(1.-smoothstep(.39,.64,r));
        }
        c=wildStone(ro,rd,aa,t,heat,c,fang);
    }
    return c;
}
#endif
