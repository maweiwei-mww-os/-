// Pelagic bells. Parametric surfaces in metres, evaluated independently of
// the observer. Only the optical response depends on the viewing direction.
float4 _BellRoot;   // centre in the bay, resting radius
float4 _BellTraits; // phase, pigmentation, tessellation level, far fade
static const float BellTau=6.28318530718;

struct BellVertex
{
    float4 clipPos:SV_POSITION;
    float3 p:TEXCOORD0;
    float3 n:TEXCOORD1;
    float4 uv:TEXCOORD2;
    float2 light:TEXCOORD3;
};

float2 bellCircle(float a){return float2(cos(a),sin(a));}
float bellGauss(float a){return exp2(-a*a);}
float bellPin(float u){return abs(frac(u+.5)-.5);}
float bellSeed(float i){return frac(52.982*(frac(i*.06711056+.00583715)));}
float3 bellTone()
{
    float k=_BellTraits.y;
    return lerp(float3(.094,.752,1.),lerp(float3(.56,.201,1.),float3(1.,.305,.55),smoothstep(.56,.86,k)),smoothstep(.2,.64,k));
}
float3 bellGold(){return lerp(float3(1.,.37,.095),float3(1.,.69,.23),_BellTraits.y);}

float3 bellGrid(uint id,uint across,uint along)
{
    uint tri=id/6;
    uint v=id%6;
    float2 offset=float2(v==1||v==2||v==4,v==2||v==4||v==5);
    return float3((float2(tri%across,(tri/across)%along)+offset)/float2(across,along),tri/(across*along));
}

struct BellMotion
{
    float beat,phase,squeeze,age,signal;
    float2 flow,tilt;
};
BellMotion bellMotion()
{
    BellMotion m;
    m.phase=_BellTraits.x;
    m.age=_Wind.x;
    m.beat=m.age*(1.84+.23*sin(m.phase))+m.phase;
    float v=.5+.5*sin(m.beat+.48*sin(m.beat));
    // The sound travels ahead of the visible plankton response on the reef.
    float echo=.183*_EventWave.z-distance(_BellRoot.xyz,float3(_EventWave.x,0,_EventWave.y));
    m.signal=smoothstep(-1.7,.75,echo)*exp2(-.28*max(echo,0.))*saturate(_EventWave.w);
    m.squeeze=v*v+.17*m.signal;
    float2 water=reefFlow(_BellRoot.xz).rg;
    m.flow=clamp(water,-.8,.8)*.46+.15*bellCircle(.31*m.age+.82*m.phase)+float2(.135,-.065);
    m.tilt=.20*bellCircle(.57*m.age+m.phase)+.106*bellCircle(.25*m.age+3.14)+.31*m.flow;
    return m;
}
float3 bellTilt(float3 p,float2 tilt)
{
    // Two actual rotations; keep the attachment points and normals aligned.
    float2 c=cos(tilt),s=sin(tilt);
    p.xy=float2(p.x*c.x+p.y*s.x,p.y*c.x-p.x*s.x);
    p.zy=float2(p.z*c.y+p.y*s.y,p.y*c.y-p.z*s.y);
    return p;
}
float3 bellPlace(float3 p,BellMotion m)
{
    return _BellRoot.xyz+_BellRoot.w*bellTilt(p,m.tilt);
}

// Pole to scalloped rim, with an in-turning hem. A contraction travels
// down the radial canals after each muscular pulse under the crown.
float3 bellMantle(float angle,float u,BellMotion m)
{
    float body=1.758*u;
    float ribs=angle*16.+.33*sin(5.2*u+m.phase-m.age*.55);
    float edge=u*u*u;
    float breathing=1.-.18*m.squeeze*smoothstep(.1,1.,u);
    float folds=.024*cos(ribs)+.004*cos(2.*ribs)+.022*sin(5.*angle+m.age*.46);
    float r=sin(body)*breathing*(1.+folds*edge+.036*sin(5.*u-m.beat)*u);
    float y=.124+(.765+.112*m.squeeze)*cos(body);
    y+=edge*(.047*cos(ribs)+.026*sin(7.*angle+m.age*.83)-.039*m.squeeze);
    y+=u*u*.029*sin(3.*angle-m.beat*.51+3.*u);
    float2 circle=bellCircle(angle)*r;
    return float3(circle.x,y,circle.y);
}

BellVertex bellOutput(float3 pos,float3 n,float4 uv,BellMotion m)
{
    BellVertex o;
    o.p=bellPlace(pos,m);
    o.n=bellTilt(n,m.tilt);
    o.clipPos=mul(_Film,float4(o.p,1.));
    o.uv=uv;
    o.light=float2(m.squeeze,m.signal);
    return o;
}

BellVertex bellVert(uint id:SV_VertexID)
{
    uint level=(uint)_BellTraits.z;
    float2 ij=bellGrid(id,level==2?112:level==1?56:32,level==2?40:level==1?20:10).xy;
    BellMotion m=bellMotion();
    float a=ij.x*BellTau,u=ij.y;
    float3 p=bellMantle(a,u,m);
    float3 tangent=bellMantle(a+.008,max(.001,u),m)-bellMantle(a-.008,max(.001,u),m);
    float3 down=bellMantle(a,u+.004,m)-bellMantle(a,u-.004,m);
    float3 n=normalize(cross(tangent,down));
    return bellOutput(p,n,float4(ij,p.xz),m);
}

// Round tapered tentacles. Circumferential coordinates never face the camera.
BellVertex bellThreads(uint id:SV_VertexID)
{
    uint level=(uint)_BellTraits.z;
    float3 ij=bellGrid(id,level==2?5:level==1?4:3,level==2?54:level==1?28:14);
    float strand=ij.z*(level==2?1.:level==1?2.:4.);
    BellMotion m=bellMotion();
    float seed=bellSeed(strand+13.);
    float a=BellTau*(strand+.28)/48.;
    float u=ij.y;
    float len=.34+2.54*pow(seed,1.32);
    float d=u*len;
    float lag=m.age-1.85*d;
    float3 p=bellMantle(a,1.,m);
    float2 outward=bellCircle(a);
    float2 lateral=outward.yx*float2(-1,1);
    float sway=.14*sin(3.6*d-1.42*m.age+4.*a)+.078*sin(7.2*d-2.*m.age-3.*a);
    float fall=1.-exp(-3.1*d);
    p.xz*=1.-.25*fall+.101*fall*sin(1.52*lag+2.*a);
    p.xz+=fall*(sway*lateral+.095*bellCircle(.81*lag+2.*a)
          +.027*bellCircle(12.*d-2.*m.age+5.*a)) + d*(m.flow+.118*bellCircle(lag+seed));
    p.y-=d*(.92+.07*cos(.91*lag+3.*a));
    float2 arc=bellCircle(ij.x*BellTau);
    float3 n=float3(arc.x,.0,arc.y);
    float r=(.0058+.0047*seed)*(1.-.84*u);
    r*=1.+.19*cos(47.*d-2.*m.age)+.56*bellGauss((u-.958)*78.);
    // Conserve energy on filaments narrower than a pixel.
    float footprint=1.54*distance(_Eye,_BellRoot.xyz)*length(_Up)*_Dive.w/_BellRoot.w;
    p+=n*max(r,footprint);
    return bellOutput(p,n,float4(saturate(r/max(footprint,.0001)),ij.y,seed,d),m);
}

// Four folded oral arms form helicoidal translucent membranes. Their tips
// follow the local current, and their folds open progressively down the arm.
float3 oralSheet(float u,float v,float index,BellMotion m)
{
    float a=.25*BellTau*index+m.phase;
    float d=(2.28+.37*sin(3.7*index+1.5))*v;
    float lag=m.age-1.41*d;
    float loop=2.8*d-.78*m.age+a;
    float curl=.63*sin(loop+.22*sin(2.*loop));
    float2 side=bellCircle(a+curl-.27*lag);
    float2 centre=side*(.175+.056*sin(4.76*d+1.43*a-.72*m.age));
    centre+=(m.flow+.124*bellCircle(.65*lag))*d;
    centre+=.098*bellCircle(4.3*d-a-.91*m.age)*smoothstep(.07,.85,d);
    float radius=.18*(.81+.25*sin(6.*v+a-.3*m.age))*(1.-.85*pow(v,4.));
    float x=2.*u-1.;
    float wave=18.6*d-1.74*m.age+2.1*a+1.1*sin(13.*d-a)+3.7*x;
    float fold=(sin(wave)+.22*sin(2.5*wave-.3*m.age))*x*x;
    float2 transverse=bellCircle(a+curl+3.74*d-.53*m.age+x*.65+.24*fold);
    centre+=radius*x*transverse*(1.+.27*fold);
    return float3(centre.x,.41-d+.025*fold+.032*sin(8.*d-1.4*m.age),centre.y);
}
BellVertex bellOral(uint id:SV_VertexID)
{
    uint level=(uint)_BellTraits.z;
    float3 ij=bellGrid(id,level==2?10:level==1?5:3,level==2?112:level==1?40:20);
    BellMotion m=bellMotion();
    float3 p=oralSheet(ij.x,ij.y,ij.z,m);
    float3 n=normalize(cross(oralSheet(ij.x+.008,ij.y,ij.z,m)-p,oralSheet(ij.x,ij.y+.002,ij.z,m)-p));
    return bellOutput(p,n,float4(ij,0.),m);
}

float bellVisibility(BellVertex i)
{
    float d=distance(_Eye,i.p);
    return _BellTraits.w*exp2(-.122*max(0.,d-3.8))*(1.-smoothstep(8.,22.,d))*(1.-.42*_Squall.x)*smoothstep(.15,.43,d);
}

// The four horseshoe-shaped organs sit between the oral arms and the crown.
// Their curvature and height follow the beat, keeping a separate silhouette
// when viewed upwards through the transparent dome.
BellVertex bellPetal(uint id:SV_VertexID)
{
    bool close=_BellTraits.z>1.;
    float3 ij=bellGrid(id,close?9:5,close?48:22);
    BellMotion m=bellMotion();
    float a=BellTau*(.25*ij.z+.067)+.14*sin(.6*m.age)+m.phase;
    float2 axis=bellCircle(a);
    float2 side=float2(-axis.y,axis.x);
    float bend=5.12*(ij.y-.5);
    float2 outDir=axis*cos(bend)+side*sin(bend);
    float2 radial=axis*(.254+.178*cos(bend))+side*(.152*sin(bend));
    float2 ring=bellCircle(BellTau*ij.x);
    float3 n=float3(outDir.x*ring.x,ring.y,outDir.y*ring.x);
    float thick=.038*(.12+.88*sin(3.14159*ij.y))*(1.+.16*cos(96.*ij.y));
    float height=.574-.099*cos(bend)+m.squeeze*.095+.016*sin(5.*bend+.8*m.age);
    float3 p=float3(radial.x,height,radial.y)+n*thick*float3(1.,.65,1.);
    p.xz*=1.-.105*m.squeeze;
    return bellOutput(p,n,float4(ij,0.),m);
}
float4 bellRose(BellVertex i):SV_Target
{
    float depth=abs(dot(normalize(i.n),normalize(_Eye-i.p)));
    float lace=.5+.5*cos(96.*i.uv.y+1.2*sin(i.uv.x*BellTau));
    float beat=bellGauss((i.uv.y-.5-.5*sin(_Wind.x*1.8+i.uv.z))*7.);
    float3 tissue=lerp(float3(.93,.12,.43),float3(1.,.61,.32),.19+.5*depth);
    float3 col=tissue*(.41+.46*lace+.57*beat)+float3(.71,.76,.98)*pow(1.-depth,2.);
    float a=bellVisibility(i)*(.31+.29*depth);
    return float4(col*a*(1.+i.light.y),a*.64);
}

float4 bellGlass(BellVertex i,float face)
{
    float3 n=normalize(i.n);
    float3 viewDir=normalize(_Eye-i.p);
    float facing=dot(viewDir,n);
    clip(face*facing);
    float u=i.uv.y;
    float a=i.uv.x*BellTau;
    float2 disc=i.uv.zw;
    float time=_Wind.x;
    float fres=pow(saturate(1.-abs(facing)),2.45);
    float flare=i.light.y;
    float light=saturate(dot(n,_Sun)*.65+.42);
    float3 highlight=normalize(viewDir+normalize(float3(_Sun.x,.86,_Sun.z)));
    float gleam=pow(saturate(dot(n,highlight)),78.);
    float3 pigment=bellTone();
    float3 pearl=lerp(pigment,float3(.88,1.,1.),.58);
    float3 warm=bellGold();
    float turn=i.uv.x*16.+.055*sin(5.2*u+_BellTraits.x-.55*time);
    float2 seed=float2(disc*14.+_BellTraits.x*7.);
    float tissue=noise2(seed+noise2(seed*2.)*.65);
    float vein=bellPin(turn+.026*sin(28.*u-1.1*time));
    float aa=max(.015,min(fwidth(turn)*.68,.29));
    float delta=.285*smoothstep(.25,.88,u);
    float branch=abs(vein-delta-.021*sin(63.*u+a*8.));
    float ducts=(bellGauss(vein/(.026+aa))+.53*bellGauss(branch/(.014+aa))*smoothstep(.32,.49,u));
    ducts*=smoothstep(.06,.31,u)*saturate(.075/aa);
    float beads=bellGauss(bellPin(4.*turn)/.117)*bellGauss((u-.958)*78.);
    float crease=.5+.5*cos(turn*BellTau);
    float edge=bellGauss((u-.992)*141.)+.46*bellGauss((u-.936)*146.);
    float band=bellGauss((u-.966)*29.)+.24*bellGauss((u-.89-.024*crease)*57.);
    float pulse=bellGauss((u-.54+.49*sin(time*1.83+_BellTraits.x))*9.5);
    float pores=smoothstep(.72,.955,noise2(float2(i.uv.x*228.,u*74.)+.23*tissue));
    float dots=pores*(.58+.42*cos(11.*u+time*1.5+a*4.))*smoothstep(.11,.33,u);
    float rosette=bellGauss((u-.246-.095*cos(4.*a+.18*sin(time)))*33.);
    float violet=smoothstep(.57,.98,u+.079*sin(3.*a+time));
    float3 mantle=lerp(pigment,float3(.56,.18,1.),.48*violet);
    float3 col=mantle*((.122+.112*light+.149*crease)*(.52+.66*tissue)+fres*.67+.27*band+.096*pulse);
    col+=pearl*(.56*ducts*(.55+.84*pulse)+.62*dots+.86*beads+.71*edge+.28*fres);
    col+=warm*(.48*rosette+.22*band+.28*pow(crease,6.)*smoothstep(.74,.9,u));
    col+=float3(.77,.97,1.)*(gleam*.70+.59*pow(fres,4.)+.23*ducts*pulse);
    col+=flare*(pigment+pearl*.36)*(.31+1.5*ducts+.36*band);
    float side=face<0.?.53:1.;
    float vis=bellVisibility(i);
    float opacity=saturate(.265+.19*crease+.39*fres+.34*band+.18*tissue);
    return float4(col*(side*vis),opacity*side*vis);
}
float4 bellBack(BellVertex i):SV_Target {return bellGlass(i,-1.);}
float4 bellFront(BellVertex i):SV_Target {return bellGlass(i,1.);}
float4 bellRange(BellVertex i):SV_Target
{
    clip(bellVisibility(i)-.24);
    return float4(0,0,0,distance(i.p,_Eye));
}

float4 bellStrand(BellVertex i):SV_Target
{
    float3 v=normalize(_Eye-i.p);
    float u=i.uv.y,seed=i.uv.z;
    float pulse=bellGauss(bellPin(2.12*i.uv.w+seed-.68*_Wind.x)*14.);
    float graze=abs(dot(v,normalize(i.n)));
    float3 col=lerp(bellTone(),bellGold(),smoothstep(.52,.88,seed));
    col=col*(.29+.46*graze)+(.37+pulse*.4)*float3(.52,.71,.82);
    float a=(.39+.32*seed)*(1.-smoothstep(.76,1.,u))*bellVisibility(i)*sqrt(i.uv.x);
    return float4(col*a*(.74+.54*i.light.y),a*.57);
}
float4 bellLace(BellVertex i):SV_Target
{
    float3 v=normalize(_Eye-i.p);
    float u=i.uv.x,d=i.uv.y;
    float silk=noise2(i.uv.xy*float2(6.,29.)+.59*i.uv.z);
    float edge=bellGauss((abs(u-.5)-.477)*35.);
    float fres=pow(1.-abs(dot(normalize(i.n),v)),2.);
    float filament=bellGauss((u-.49-.08*sin(26.*d+i.uv.z))*29.);
    float bead=bellGauss(bellPin(d*23.-.58*_Wind.x)*6.);
    float3 tone=lerp(bellTone(),float3(1.,.315,.33),.39+.38*cos(i.uv.z*4.+8.*d));
    float lace=bellGauss(bellPin(5.*u+.14*sin(28.*d+6.*u)+.16*silk)*11.);
    float3 col=tone*(.33+.42*silk+.42*filament+.17*bead+.23*lace);
    col+=float3(.67,.92,.99)*(.46*edge+.28*fres+.14*bead+.26*filament);
    float vis=bellVisibility(i)*(1.-smoothstep(.84,1.,d));
    return float4(col*vis*(.74+.43*i.light.y),(.46+.14*silk+.25*edge)*vis);
}
