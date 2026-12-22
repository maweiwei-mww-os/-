#ifndef TRADEWIND_DWARVEN_CROWN
#define TRADEWIND_DWARVEN_CROWN

// Eight hammer-forged plates. Fold into an octant with the outward face on +Z.
// The seam between plates is itself a smaller spire.
float3 diademPanel(float3 q)
{
    float2 h=abs(q.xz);
    float2 k=float2(abs(h.x-h.y),h.x+h.y)*.70710678;
    return k.y>max(h.x,h.y)?float3(k.x,q.y,k.y):float3(min(h.x,h.y),q.y,max(h.x,h.y));
}

float diademCut(float3 p)
{
    float3 q=diademPanel(p);
    float y=q.y,x=q.x;
    float ridge=q.z-.368-.104*y;
    // The diadem rises towards the brow. Vary continuously across seams
    // to keep the marcher conservative even when seen from below.
    float peak=.36-.18*saturate((.395-p.z)*1.3);
    float spire=(y+2.55*x-peak)*.36;
    float spur=(y+1.54*abs(x-.156)-.102)*.54;
    float top=min(min(spire,spur),y-.014);
    // A raised lip at the foot, a broad chiselled ridge down each spearhead.
    float lift=.014*saturate(1.-x*7.3)+.010*saturate(1.-abs(y+.147)*56.);
    float face=max(-ridge-.021,ridge-lift);
    float limit=max(-y-.167,top);
    float body=max(max(face,limit),.70710678*(face+limit+.009));
    // Open lozenge below each tip and a faceted, raised bezel for the cut ruby.
    float aperture=(x+.46*abs(y-.64*peak)-.021*saturate((peak-.238)*12.))*.90;
    float lozenge=x+.64*abs(y-.028);
    float seat=max(max(lozenge-.074,ridge-.040),lozenge*.54+ridge-.070);
    seat=max(seat,-ridge);
    float jewel=max(max(lozenge-.052,ridge-.068),lozenge*.69+ridge-.078);
    jewel=max(jewel,.028-ridge);
    return min(max(body,-aperture),min(jewel,seat)*.81);
}

float2 diademSpin(float2 p,float a)
{
    float s,c;
    sincos(a,s,c);
    return float2(c*p.x-s*p.y,s*p.x+c*p.y);
}

float3 diademFrame(float3 p,float yaw,float pitch)
{
    p.xy=diademSpin(p.xy,.055);
    p.yz=diademSpin(p.yz,-pitch);
    p.xz=diademSpin(p.xz,-yaw);
    return p;
}

float3 diademGold(float3 r,float n,float age)
{
    // Reflections of the windows and the line of furnaces in the gallery.
    float2 uv=float2(.5+.43*r.x,.581+.27*r.y);
    float3 hall=tex2Dlod(_Artwork,float4(uv,0.,2.45)).rgb;
    #if !defined(UNITY_COLORSPACE_GAMMA)
        hall=LinearToSRGB(hall);
    #endif
    float horizon=r.y+.108*sin(5.*r.x+3.*r.z);
    float skylight=soft((horizon-.32)*4.8);
    float rim=soft((horizon+.59)*9.3);
    float port=soft((r.x-.35-.28*r.z)*10.);
    float lintel=soft((r.x+.56+.32*r.z)*26.);
    float3 gold=float3(.37,.21,.069)+hall*float3(.79,.80,.57);
    gold+=float3(.52,.43,.27)*skylight+float3(.66,.35,.08)*rim;
    gold*=.95-.68*soft((horizon+.014)*12.);
    gold+=float3(1.,.80,.49)*(.61*port+.91*lintel+.69*soft((horizon-.55)*22.));
    return gold*(.89+.105*age)+float3(.42,.32,.18)*pow(1.-n,3.);
}

float3 diademShade(float3 p,float3 d,float pitch,float yaw,float pix,float fire)
{
    float3 q=diademPanel(p);
    float e=.00038;
    float3 h=float3(e,0.,0.);
    float3 norm=float3(diademCut(p+h)-diademCut(p-h),
                       diademCut(p+h.yxz)-diademCut(p-h.yxz),
                       diademCut(p+h.zyx)-diademCut(p-h.zyx));
    norm*=rsqrt(max(1.e-13,dot(norm,norm)));
    float x=q.x,y=q.y;
    float z=q.z-.368-.104*y;
    float diamond=x+.64*abs(y-.028);
    float facing=saturate(dot(norm,-d));
    float aa=clamp(pix*.63/max(.31,facing),.00045,.005);
    float age=coin(floor(q.xy*float2(320.,410.)));
    float3 r=reflect(d,norm);
    r.xz=diademSpin(r.xz,yaw);
    r.yz=diademSpin(r.yz,pitch);
    r.xy=diademSpin(r.xy,-.055);
    float3 col=diademGold(r,facing,age);
    float t=_CardView.z;
    float sweep=soft((p.x+.38*p.y-.65*sin(t*.93))*13.);
    float flare=sweep*(.26+.59*fire);
    // A double incised braid and blackened inlay. The engraved lines follow
    // the geometry all the way around the circlet, even at steep angles.
    float trim=abs(abs(y+.113)-.031);
    float braid=abs(abs(y+.113)-.019*abs(frac(x*12.8)*2.-1.));
    float arabesque=max(braid,abs(y+.113)-.024);
    float notch=abs(abs(diamond-.085)-.007);
    float spear=abs(y+2.55*x-(.302-.18*saturate((.395-p.z)*1.3)))*.36;
    float knot=max(abs(abs(y+.016)+1.23*abs(x-.122)-.037)*.66, .085-x);
    float strokes=min(min(trim,arabesque),min(knot,min(notch,max(spear,.051-y))));
    float ink=1.-smoothstep(.0013,.002+aa,strokes);
    float wire=1.-smoothstep(.001,.002+aa,abs(strokes-.004));
    float bronze=step(-.002,z);
    col*=lerp(.46,.91+.33*soft((y+.15)*95.),bronze);
    col*=1.-.80*ink;
    col+=float3(1.,.72,.30)*wire*(.33+.36*fire);
    col+=float3(1.,.75,.29)*(flare+.095*fire+fire*ink*.70);
    col+=float3(1.,.88,.63)*soft((diamond-.059)*228.)*(.45+flare)*bronze;
    // A lozenge-cut ruby: dark facets at the girdle and moving caustics
    // seen through the polished top table.
    if(z>.0401 && diamond<.054)
    {
        float2 g=float2(x,(y-.028)*.64)/.052;
        float side=abs(g.y)+g.x;
        float facet=step(abs(g.y),g.x);
        float flash=soft((r.x-.14+facet*.27)*6.);
        float core=soft((side-.63)*5.);
        float light=.42+.42*sin(t*2.2+14.*p.x+facet*2.7);
        col=float3(.25,.006,.028)+float3(.68,.028,.045)*(.31+.61*core+.27*facet+light*.36);
        col+=float3(.9,.42,.08)*fire*(.28+.87*core);
        col+=float3(1.,.84,.74)*(flash*.80+flare+.87*soft((side-.34)*29.));
    }
    return col;
}

// Six braziers painted into DwarvenPass. The recession of the galleries also
// changes the aperture of the glow and the visible speed of their sparks.
float3 diademForges(float2 p,float t,float fire)
{
    if(p.y>.17 || p.y<-.46)return 0.;
    float x=abs(p.x);
    // Small asymmetries in the paired bowls are visible when zoomed in.
    float3 bowl=x>.361?float3(p.x<0.?.464:.489,-.199,1.):
        (x>.193?float3(p.x<0.?.253:.260,-.292,.55):float3(p.x<0.?.131:.136,-.302,.39));
    float2 uv=(float2(x,p.y)-bowl.xy)/bowl.z;
    float phase=11.*t+13.*bowl.z+sign(p.x);
    float flicker=.72+.16*sin(phase)+.115*sin(phase*2.74)+.07*sin(phase*4.3);
    float spill=soft(length(uv)*9.8);
    float vertical=uv.y-.013;
    float plume=uv.x+vertical*.27*sin(12.*t-vertical*53.+p.x*14.);
    float height=.044*flicker+.035*fire+.019;
    float core=soft(length(float2(plume*(55.+335.*vertical),vertical/height)));
    core*=smoothstep(-.022,-.005,vertical);
    float2 st=uv*float2(57.,23.);
    st+=float2(.41*sin(7.*st.y+t*2.5),-t*4.65);
    float spark=soft(length((frac(st)-.5)*float2(11.,9.)));
    spark*=step(.67,coin(floor(st)))*soft(length(uv*float2(21.,5.)));
    return (float3(1.,.43,.07)*(.24*spill+.67*core)+float3(1.,.71,.25)*spark)*(flicker+fire);
}

float3 CrownRelic(float2 p,float3 ray,float pix,float3 paper)
{
    float t=_CardView.z,fire=_Kindle;
    paper+=diademForges(p,t,fire);
    float yaw=.135*sin(t*.79)+.058+.18*fire;
    float pitch=.125+.048*cos(t*.65)-.07*fire;
    float2 uv=p-float2(0.,.134+.016*sin(t*1.39)+.045*fire);
    float3 ro=diademFrame(float3(uv,-.014),yaw,pitch);
    float3 rd=diademFrame(normalize(float3(.62*ray.xy,min(ray.z,-.76*length(ray.xy)))),yaw,pitch);
    float start=-dot(rd,ro);
    float radial=length(ro+rd*start);
    float haze=soft(radial*2.94);
    float shine=soft((p.y-.68*p.x-.16-.042*sin(t*.81))*8.);
    paper+=float3(1.,.67,.25)*(.064*shine+fire*(.28*haze+.14*shine));
    // Incandescent beads floating away from the forge.
    float2 dust=uv*float2(17.,10.);
    dust.y-=t*1.15;
    dust.x+=.47*sin(uv.y*7.+t);
    float grain=coin(floor(dust));
    float mote=length((frac(dust)-.5)*float2(13.,19.));
    paper+=float3(1.,.56,.12)*soft(mote)*haze*step(.52,grain)*(.6+fire);
    if(radial>.588)return paper;
    float extent=sqrt(max(0.,.588*.588-radial*radial));
    float travel=start-extent,best=1.,at=travel;
    [loop] for(int i=0;i<64;i++)
    {
        float gap=diademCut(ro+rd*travel);
        if(gap<best){best=gap;at=travel;}
        if(gap<pix*.055 || travel>start+extent)break;
        travel+=max(pix*.11,gap*.82);
    }
    if(best>pix)return paper;
    float3 result=diademShade(ro+rd*at,rd,pitch,yaw,pix,fire);
    return lerp(paper,result,1.-smoothstep(.055*pix,.74*pix,best));
}
#endif
