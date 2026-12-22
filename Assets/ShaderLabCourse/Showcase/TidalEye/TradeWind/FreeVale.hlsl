#ifndef TRADEWIND_FREE_VALE
#define TRADEWIND_FREE_VALE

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

float3 FreeVale(float2 p,float3 ray,float pix,float3 c)
{
    float t=_CardView.z,heat=_Kindle;
    float3 rd=normalize(float3(.61*ray.xy,min(ray.z,-.71*length(ray.xy))));
    float2 q=p-float2(0.,.221+.013*sin(1.31*t));
    float touch=soft(length(p-_CardTouch.xy)*7.)*_CardTouch.z;
    float3 light=float3(.88,.90,.31);
    c+=light*.12*touch;
    c=valeSeed(q,rd,pix,c,t,heat);
    float motes=cinders(q+.14*rd.xy,t*.79,8.6);
    return c+light*motes*(.41+.57*heat+touch);
}
#endif
