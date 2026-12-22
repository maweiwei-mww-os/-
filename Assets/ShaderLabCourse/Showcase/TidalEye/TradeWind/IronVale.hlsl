#ifndef TRADEWIND_IRON_VALE
#define TRADEWIND_IRON_VALE

// The three trophies share a caster and studio lighting. Each distance field
// also carries its material index. Everything lives in the card's local frame.
float2 ironSelect(float2 oldHit,float d,float material)
{
    return d<oldHit.x ? float2(d,material) : oldHit;
}

float2 ironAxe(float3 p)
{
    float x=abs(p.x),y=abs(p.y-.178),z=abs(p.z);
    float r=length(p.xz);
    float2 hit=float2(max(r-.029,abs(p.y+.13)-.312)-.003,1.);
    float ferrule=max(r-.042,min(abs(p.y+.418)-.023,abs(p.y+.052)-.016));
    hit=ironSelect(hit,ferrule-.004,2.);
    float tip=min(max(r-.054+(-.435-p.y)*.66,p.y+.428),
                  max(r-.062+(p.y-.393)*.57,.372-p.y));
    hit=ironSelect(hit,tip-.002,3.);

    // Crescent cheeks, a honed wedge and two triangular piercings.
    float rim=length(float2(x-.111,.83*y))-.284;
    float lip=(y-.109-.80*max(0.,x-.13))*.76;
    float slot=max((.178-x), (x-.231)*.71+y*.81);
    float planeD=max(max(rim,lip),-slot);
    float thickness=.011+.32*min(.119,max(0.,-rim))+.067*(.32-x);
    float side=z-thickness;
    float blade=max(max(planeD,side),.707*(planeD+side)+.006);
    hit=ironSelect(hit,blade-.0015,4.);

    // Blackened socket with chamfered corners, brass collars and a boss.
    float block=max(max(x,z)-.064,.707*(x+z)-.072);
    hit=ironSelect(hit,max(block,y-.214)-.006,5.);
    hit=ironSelect(hit,max(block-.011,abs(y-.17)-.015)-.004,2.);
    hit=ironSelect(hit,max((x+.664*y)*.83-.064,z+.44*x+.28*y-.117),6.);
    return hit;
}

float ironLink(float3 q)
{
    q.y-=clamp(q.y,-.024,.024);
    return length(float2(length(q.xy)-.043,q.z))-.017;
}

float2 ironFlail(float3 p)
{
    float3 q=p+float3(0.,.063,0.);
    float3 a=abs(q);
    float r=length(q);
    float2 hit=float2(r-.294,7.);
    float belt=min(a.y,min(a.z,a.x));
    hit=ironSelect(hit,max(r-.312,belt-.030)-.005,5.);
    // The nearest of the eight corners and six principal axes determines
    // the spike profile. Leave the upper socket free to interlock with a link.
    float axis=max(max(max(a.x,a.z),-q.y),dot(a,float3(.57735,.57735,.57735)));
    float radial=sqrt(max(0.,dot(a,a)-axis*axis));
    hit=ironSelect(hit,max((radial+.484*(axis-.455))*.9,.266-axis)-.002,3.);
    hit=ironSelect(hit,max(radial-.086,abs(axis-.304)-.018)-.005,2.);
    float chain=ironLink(p-float3(0.,.248,0.));
    chain=min(chain,ironLink(p.zyx-float3(0.,.343,0.)));
    chain=min(chain,ironLink(p-float3(0.,.438,0.)));
    return ironSelect(hit,chain,8.);
}

float2 ironShape(float3 p,int id)
{
    float2 result=float2(1.,0.);
    [branch] if(id==8) result=ironAxe(p);
    else if(id==9) result=ironFlail(p);
    else
    {
        float scale=1.+.49*p.y;
        result=float2((length(p*float3(scale,.744,scale))-.332)*.81,9.);
    }
    return result;
}

// Overlapping convex scales. Angular frequency is an even integer to match
// the longitude seam. xy are the scale slope, z is a molten seam.
float4 ironScales(float3 p)
{
    float2 uv=float2(atan2(p.x,p.z)*3.18309886,p.y*11.2);
    float row=floor(uv.y);
    float u=frac(uv.x+.5*row)-.5;
    float v=frac(uv.y);
    float border=v-2.15*u*u;
    float seam=abs(border);
    if(border<0.)
    {
        u=frac(u)-.5;
        row-=1.;
        v+=1.;
        border=v-2.15*u*u;
    }
    float nextU=frac(u)-.5;
    seam=min(seam,min(border,1.+2.15*nextU*nextU-v));
    float seed=coin(float2(floor(uv.x+.5*row),row));
    return float4(u,.56-v,soft(18.*seam),seed);
}

float3 ironFacing(float3 a,float pitch,float roll,float yaw)
{
    a.xz=goldRotate(a.xz,yaw);
    a.yz=goldRotate(a.yz,pitch);
    a.xy=goldRotate(a.xy,roll);
    return a;
}

float3 IronVale(float2 p,float3 ray,float pix,float3 c,int id)
{
    float t=_CardView.z;
    float heat=saturate(_Kindle+.19*_CardTouch.w);
    float2 aim=(_CardTouch.xy-float2(0.,.22))*_CardTouch.z;
    float2 uv=p-float2(0.,.215+.014*sin(t*1.44));
    float roll=(id==8?-.327:(id==9?.075:.013))+.078*sin(.92*t)+.10*aim.x;
    float pitch=(id==8?.042:-.105)+.12*cos(.8*t)-.36*aim.y;
    float yaw=id==8?.18+.49*sin(t*.78)+.27*heat:(id==9?.39*t:.345*t)+.68*heat;
    yaw+=aim.x*.6;

    float3 ro=jewelFrame(float3(uv,-.018),pitch,roll);
    float3 rd=jewelFrame(normalize(float3(.55*ray.xy,min(ray.z,-.91*length(ray.xy)))),pitch,roll);
    ro.xz=goldRotate(ro.xz,-yaw);
    rd.xz=goldRotate(rd.xz,-yaw);
    float closest=-dot(rd,ro);
    float radial=length(ro+closest*rd);
    float3 fire=id==9?float3(.24,.75,1.):(id==8?float3(1.,.445,.067):float3(1.,.185,.02));
    float halo=soft(2.9*radial);
    float ripple=soft((radial-.3-.055*sin(t*2.-uv.y*9.))*9.);
    c=c*(1.-.50*halo)+fire*(.12+.28*heat)*halo;
    c+=fire*(.04+.17*heat)*ripple;
    c+=fire*(.64+heat)*cinders(uv,t*1.3,14.);
    float radius=id==8?.594:(id==9?.614:.488);
    if(radial>radius)return c;
    float span=sqrt(max(0.,radius*radius-radial*radial));
    float d=closest-span;
    float best=1.,at=d,mat=0.;
    [loop] for(int i=0;i<76;i++)
    {
        float2 hit=ironShape(ro+d*rd,id);
        if(hit.x<best){ best=hit.x;at=d;mat=hit.y; }
        if(hit.x<.054*pix || d>closest+span)break;
        d+=max(.12*pix,.84*hit.x);
    }
    if(best>.8*pix)return c;
    float3 q=ro+rd*at;
    float2 e=float2(.00056,-.00056);
    float3 n=normalize(e.xyy*ironShape(q+e.xyy,id).x+e.yyx*ironShape(q+e.yyx,id).x+
                       e.yxy*ironShape(q+e.yxy,id).x+e.xxx*ironShape(q+e.xxx,id).x);
    float2 grainUV=float2(q.x+q.z*.49,q.y-q.z*.71);
    float pits=cloud(71.*grainUV);
    float grain=coin(floor(460.*grainUV))-.5;
    float3 metal=float3(.49,.54,.60);
    float shine=1.,burn=0.,inlay=0.;
    float x=abs(q.x),y=abs(q.y-.178);
    float surge=soft(10.*(q.y-.54+1.23*frac(t*.34)));
    float touch=_CardTouch.z*soft(length(p-_CardTouch.xy)*6.8);
    if(mat==1.)
    {
        float wrap=frac(33.*q.y+atan2(q.x,q.z)*.159155);
        metal=float3(.28,.126,.066)*(.55+.45*smoothstep(.01,.2,wrap));
        shine=.16;
        n.y+=.25*(wrap-.5);
    }
    if(mat==2. || mat==8.)metal=mat==2.?float3(.85,.48,.18):float3(.59,.53,.39);
    if(mat==3.)metal=float3(.72,.79,.89);
    if(mat==4.)
    {
        float rim=.284-length(float2(x-.111,.83*y));
        float sharp=1.-smoothstep(.024,.029,rim);
        float flute=soft((rim-.044)*265.);
        float ribs=abs(frac(19.*q.y+.5)-.5);
        float rune=abs(rim-.08-.058*ribs);
        burn=soft(rune*235.)+.29*soft(rune*46.);
        metal=lerp(float3(.285,.296,.32),float3(.94,.95,1.),sharp);
        metal*=1.-.81*flute;
        metal+=float3(.59,.32,.103)*soft((rim-.051)*372.);
        n.y+=.025*sin(470.*q.y)+.056*sharp;
    }
    if(mat==5.)metal=float3(.24,.27,.29);
    if(mat==6.)
    {
        float core=x+.664*y;
        metal=float3(.81,.365,.052);
        burn=1.2*soft(core*28.);
    }
    if(mat==7.)
    {
        float fault=cloud(19.*grainUV+.45*pits);
        float vein=abs(fault-.5);
        metal=float3(.245,.31,.395)*(.42+.92*pits);
        shine=.26;
        n.xy+=.335*float2(fault-.5,pits-.5);
        burn=.78*soft(30.*vein)+.19*soft(9.*vein);
    }
    if(mat==9.)
    {
        float4 s=ironScales(q);
        float3 axis=normalize(float3(q.z+.00001,0.,-q.x));
        n+=.93*s.x*axis+.52*s.y*cross(axis,n);
        float stripe=soft((s.y-.37)*8.);
        metal=lerp(float3(.19,.054,.061),float3(.67,.155,.035),s.w);
        metal+=float3(.51,.29,.126)*stripe;
        float flames=.52+.25*sin(15.*q.y-t*2.8+4.*pits)+.43*s.w;
        burn=flames*(.99*s.z+.27*stripe+.07);
        inlay=.13*soft((s.y-.27)*9.)*soft(s.x*7.);
    }

    n=normalize(n+float3(.026*grain,.039*(pits-.5),0.));
    float3 wn=ironFacing(n,pitch,roll,yaw);
    float3 refl=ironFacing(reflect(rd,n),pitch,roll,yaw);
    float facing=saturate(-dot(n,rd));
    float key=saturate(dot(wn,float3(-.55,.751,.357)));
    float lip=soft((refl.y-.52+.28*refl.x)*6.);
    float strip=soft((refl.x-.76-.24*refl.y)*12.);
    float3 sky=float3(.84,.91,1.)*(.84*lip+.58*strip+.28*saturate(refl.y+.2));
    sky+=float3(1.,.72,.39)*soft((refl.x+.52-.35*refl.z)*12.);
    sky+=fire*.65*soft((refl.y+.55)*6.);
    float3 lit=metal*(.36+.62*key+.084*grain+.11*pits);
    lit+=shine*sky*(.175+.763*metal);
    float fresnel=pow(1.-facing,3.);
    lit+=fresnel*(.38*float3(.77,.88,1.)+fire*(.31+.65*heat));
    lit+=fire*(.095+.4*heat)*saturate(-wn.y)+inlay;
    float energy=.62+1.33*heat+.83*touch+.49*surge+.14*sin(t*3.46+q.y*9.);
    lit+=burn*energy*(fire+.25*energy*float3(1.,.85,.46));
    lit+=float3(1.,.76,.42)*shine*(.15*surge+.31*touch);
    return lerp(c,lit,1.-smoothstep(.01*pix,.69*pix,best));
}
#endif
