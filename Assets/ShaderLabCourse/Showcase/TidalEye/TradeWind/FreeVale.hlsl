#ifndef TRADEWIND_FREE_VALE
#define TRADEWIND_FREE_VALE

// The bow has three piercing holes and a stone set between the lobes.
// The wards are cut through the entire thickness of the bit.
float valeKey(float3 q)
{
    float r=length(q.xz);
    float shaft=max(r-.034,abs(q.y+.143)-.351);
    float ring=max(r-.053,abs(abs(q.y+.09)-.222)-.018);
    float collar=max(r-.045,abs(q.y-.087)-.009);
    float bit=max(abs(q.x-.104)-.083,max(abs(q.y+.411)-.063,abs(q.z)-.023));
    bit=max(bit,min(.102-q.x,abs(q.y+.413)-.020));
    bit=max(bit,min(.023-abs(q.x-.082),.021-abs(q.y+.357)));
    float d=min(min(shaft,bit-.004),min(ring,collar)-.003);
    float2 p=float2(abs(q.x),q.y-.254);
    float hole=min(abs(length(p-float2(0.,.132))-.097),
                   abs(length(p-float2(.123,-.011))-.096));
    float bow=length(float2(hole,q.z*1.09))-.027;
    float bezel=length(float2(length(p)-.076,q.z))-.017;
    float gem=length(float3(p,q.z*1.2))-.071;
    return min(min(bow,bezel),min(d,gem));
}

float3 valeKeyMetal(float3 q,float3 rd,float heat,float t)
{
    float2 h=float2(.0006,0.);
    float3 n=normalize(float3(valeKey(q+h.xyy)-valeKey(q-h.xyy),
                              valeKey(q+h.yxy)-valeKey(q-h.yxy),
                              valeKey(q+h.yyx)-valeKey(q-h.yyx))+1.e-8);
    float3 r=reflect(rd,n);
    float rough=cloud(q.xy*140.+q.z*44.);
    float sky=r.y+.18*r.x+.08*sin(9.*r.z)+.029*rough;
    float sun=soft((sky-.32)*6.)+.72*soft((r.x+.62+.1*r.z)*10.);
    float glint=soft((r.z-.7)*17.)+.84*soft((sky+.43)*18.);
    float3 brass=float3(.92,.58,.201);
    float3 c=brass*(.59+.25*r.y+.17*r.z+.18*rough);
    c*=1.-.76*soft((sky+.058)*9.);
    c+=float3(.74,.53,.26)*sun+float3(.84,.72,.36)*glint;
    float2 p=q.xy-float2(0.,.254);
    if(length(p)<.062)
    {
        // A cut moss-green cabochon with a moving reflected window.
        float facet=cos(9.*atan2(p.y,p.x)+.19*sin(t));
        c=float3(.012,.22,.135)*(.39+.93*r.y+.73*facet)+float3(.034,.5,.32)*(.35+heat);
        c+=sun*.35+glint*.44;
    }
    if(q.y<.068 && q.y>-.285)
    {
        float wire=cos(q.y*177.+2.*atan2(q.z,q.x));
        c*=.47+.53*smoothstep(-.81,-.16,wire);
    }
    float edge=1.-saturate(dot(-rd,n));
    return c+edge*edge*float3(.44,.36,.14)+brass*heat*.12;
}

float3 valeLock(float2 p,float3 rd,float pix,float3 paper,float t,float heat)
{
    // A circle of light sweeps around the door as the key turns in its lock.
    float2 halo=p+rd.xy*.059;
    float radius=length(halo);
    float phase=atan2(halo.y,halo.x);
    float doorway=soft((radius-.425)*114.)+.56*soft((radius-.451)*186.);
    float notches=soft(sin(36.*phase)*4.)*soft((radius-.438)*175.);
    float shine=soft(sin(.5*phase-t*1.07-heat*2.)*3.);
    float light=(.26+.49*heat+shine*.53)*doorway+notches*heat;
    light+=soft((radius-.42)*15.)*(.28+.34*shine)+.30*soft(radius*4.);
    paper+=float3(1.,.68,.208)*light*(.13+.9*heat);
    float roll=.73+.058*sin(t*.89)-.57*heat;
    float turn=.17*sin(.81*t)+heat*3.141593+.28*_CardTouch.x*_CardTouch.z;
    float3 ro=float3(goldRotate(p,-roll),-.051);
    rd.xy=goldRotate(rd.xy,-roll);
    if(length(ro.xy)>.665)return paper;
    ro.xz=goldRotate(ro.xz,turn);
    rd.xz=goldRotate(rd.xz,turn);
    float nearest=-dot(ro,rd);
    float travel=nearest-.56,at=travel,best=2.;
    [loop] for(int i=0;i<42;i++)
    {
        float d=valeKey(ro+travel*rd);
        if(d<best){best=d;at=travel;}
        if(d<.055*pix || travel>nearest+.55)break;
        travel+=max(d*.81,pix*.072);
    }
    if(best>pix)return paper;
    float3 colour=valeKeyMetal(ro+rd*at,rd,heat,t);
    return lerp(paper,colour,1.-smoothstep(.01*pix,pix*.67,best));
}

// A pointed blade with silver midrib, alternating etched veins and a
// rolled edge, opening out from its attachment point on the shoot.
float3 valeLeaf(float2 p,float angle,float growth,float pix,float3 paper)
{
    float2 q=goldRotate(p,-angle)/max(.02,growth);
    float u=saturate(q.y/.278);
    float arch=4.*u*(1.-u);
    float x=q.x+.026*arch;
    float width=.057*arch*(1.+.038*sin(q.y*254.));
    float sdf=max(abs(x)-width,max(-q.y,q.y-.278));
    float vein=soft(x*406.)+.36*soft(sin(123.*(q.y-.68*abs(x)))*5.);
    float3 leaf=lerp(float3(.056,.188,.052),float3(.62,.72,.18),.35+.27*sign(x)+.34*u);
    leaf+=float3(.77,.65,.22)*(.62*vein+.68*soft(sdf*225.));
    float mask=1.-smoothstep(-pix,pix,sdf*growth);
    return lerp(paper,leaf,mask*smoothstep(.025,.14,growth));
}

float3 valeSeed(float2 p,float3 rd,float pix,float3 paper,float t,float heat)
{
    float2 shoot=p+.092*rd.xy/rd.z;
    float bloom=.57+.43*heat;
    float stem=.029*sin(18.*shoot.y+.5*sin(t));
    float y=.22+.116*bloom;
    float x=.029*sin(18.*y+.5*sin(t));
    float twig=max(abs(shoot.x-stem)-.009,max(.10-shoot.y,shoot.y-y));
    paper=lerp(paper,float3(.57,.68,.17),1.-smoothstep(-pix,pix,twig));
    float sway=.078*sin(t*1.44)+.34*_CardTouch.x*_CardTouch.z;
    paper=valeLeaf(shoot-float2(x,y-.02),.98+sway,bloom,pix,paper);
    paper=valeLeaf(shoot-float2(x,y-.02),-.84+sway,bloom*.94,pix,paper);
    paper=valeLeaf(shoot-float2(x,y-.02),.13+sway,heat*.71,pix,paper);

    // Intersect an ellipsoid in its unit frame. Its amber captures several
    // layers of suspended pollen at different optical depths.
    float size=.92+.08*heat;
    float3 extent=float3(.214,.298,.186)*size;
    float3 ro=float3(p+float2(0.,.069),-.031)/extent;
    float3 ray=normalize(rd/extent);
    float3 mid=ro-dot(ro,ray)*ray;
    float r=length(mid);
    paper+=soft((r-.87)*2.84)*float3(.37,.184,.034)*(.56+heat);
    if(r>1.+pix*6.)return paper;
    float path=sqrt(saturate(1.-r*r));
    float3 pos=mid-ray*path;
    float3 n=normalize(pos/extent);
    float3 refl=reflect(rd,n);
    float fire=soft(length(mid.xy+.08*ray.xy)*2.65);
    float k=cloud(5.*pos.xy+1.7*mid.xy+t*.093);
    float flecks=pow(saturate(cloud(31.*(pos.xy+.14*refl.xy))),9.);
    float3 core=lerp(float3(.145,.049,.013),float3(1.02,.435,.052),path*k+.27*path);
    core+=float3(1.,.72,.286)*(fire+.45*heat*path+flecks);
    float window=soft(length(refl.xy-float2(-.48,.51))*6.7);
    core+=float3(.99,.94,.69)*(window+.58*soft((r-.965)*47.));
    // Three rising tendrils spiral around the seed, then part at the top.
    float phase=3.*atan2(pos.x,pos.z)-pos.y*4.2+.22*sin(t)+heat*.63;
    float gap=abs(sin(phase))*(.9+.27*pos.y);
    float width=.135-.12*pos.y+.025*sin(18.*pos.y+phase);
    float vine=(1.-smoothstep(width,width+.042,gap))*(1.-smoothstep(.48,.83,pos.y));
    float3 bark=lerp(float3(.105,.057,.014),float3(.72,.65,.22),soft((gap-width*.66)*25.));
    core=lerp(core,bark,vine);
    return lerp(paper,core,1.-smoothstep(1.-pix*4.,1.+pix*4.,r));
}

float3 FreeVale(float2 p,float3 ray,float pix,float3 c,int id)
{
    float t=_CardView.z,heat=_Kindle;
    float3 rd=normalize(float3(.61*ray.xy,min(ray.z,-.71*length(ray.xy))));
    float2 q=p-float2(0.,.221+.013*sin(1.31*t));
    float touch=soft(length(p-_CardTouch.xy)*7.)*_CardTouch.z;
    float3 light=id==5?float3(1.,.71,.21):float3(.88,.90,.31);
    c+=light*.12*touch;
    [branch] if(id==5)c=valeLock(q,rd,pix,c,t,heat);
    else c=valeSeed(q,rd,pix,c,t,heat);
    float motes=cinders(q+.14*rd.xy,t*.79,8.6);
    return c+light*motes*(.41+.57*heat+touch);
}
#endif
