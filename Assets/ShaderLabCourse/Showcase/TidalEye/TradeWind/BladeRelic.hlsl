#ifndef TRADEWIND_BLADE_RELIC
#define TRADEWIND_BLADE_RELIC

// The point, two loose shards and the root share three irregular cutting
// planes. Their edges key into one another at the end of the forge stroke.
float3 bladeCuts(float x)
{
    float saw=.014-abs(x+.011)*.67+abs(x-.024)*.52;
    return float3(.276+.53*x+saw,.514-.73*x-saw,.723+.47*x+saw*.75);
}

float3 bladeGaps(float heat)
{
    return 1.-smoothstep(float3(.0,.18,.37),float3(.53,.73,.95),heat);
}

float bladeSection(float3 q)
{
    float w=.076-.036*q.y-.24*max(0.,q.y-.827)+.008*max(0.,1.-q.y*8.);
    float x=abs(q.x);
    float high=.021-.009*q.y;
    // Hollow ground blade with a raised diamond spine and sharpened bevels.
    return max(x-w,abs(q.z)-min(high-.15*x,.70*(w-x)));
}

float2 bladeField(float3 q,float3 gap,float wobble)
{
    float2 hit=float2(1.,0.);
    if(q.y<.161)
    {
        float r=length(q.xz);
        hit.x=max(bladeSection(q),max(0.-q.y,q.y-.166));
        // The guard arches out in swept wings and carries a faceted cabochon.
        float x=abs(q.x);
        float u=x/.318;
        float bow=q.y+.022+.049*u-.133*u*u;
        float guard=max(max(abs(bow)-(.045-.023*u),x-.318),abs(q.z)-.033+.022*u);
        guard=max(guard,.73*abs(bow)+abs(q.z)-.048+.026*u);
        guard=max(guard,x-.290-.67*bow);
        guard=max(guard,q.y-.12);
        if(guard<hit.x)hit=float2(guard,1.);
        float socket=max((x*.94+abs(q.y+.015)*.66)-.082,abs(q.z)-.061+.25*x);
        if(socket<hit.x)hit=float2(socket,2.);
        float gem=max(x*1.45+abs(q.y+.009)-.075,abs(q.z)-.088+.47*x+.25*abs(q.y+.009));
        if(gem<hit.x)hit=float2(gem,3.);
        float handle=max(r-.03-.007*abs(q.y+.19)*6.,abs(q.y+.176)-.134);
        if(handle<hit.x)hit=float2(handle,4.);
        float pom=length(float3(q.x,(q.y+.35)*.86,q.z))-.059;
        if(pom<hit.x)hit=float2(pom,5.);
        float bands=max(r-.044,abs(abs(q.y+.192)-.109)-.014);
        if(bands<hit.x)hit=float2(bands,6.);
    }
    else
    {
        // Lower and upper section bounds refer to the same unbroken blade.
        [unroll] for(int i=0;i<4;i++)
        {
            float3 part=q;
            float k=i==1?gap.x:i==2?gap.y:i==3?gap.z:0.;
            part.y-=(i>=1?.042*gap.x:0.)+(i>=2?.035*gap.y:0.)+(i>=3?.043*gap.z:0.);
            part.x-=k*(i==1?.056+.012*wobble:i==2?-.047+.008*wobble:.012);
            part.z-=k*(i==2?-.036:.023);
            float3 split=bladeCuts(part.x);
            float lo=i==0?.129:i==1?split.x:i==2?split.y:split.z;
            float hi=i==0?split.x:i==1?split.y:i==2?split.z:1.;
            float dist=max(bladeSection(part),.69*max(lo-part.y,part.y-hi));
            if(dist<hit.x)hit=float2(dist,-float(i));
        }
    }
    return hit;
}

float3 bladeSteel(float3 q,float3 n,float3 ray,float material,float3 gap,float bob)
{
    float3 r=reflect(ray,n);
    float metal=step(.5,material);
    float h=material<.5?q.y:abs(q.x);
    float axial=q.y*10.+q.x*2.2+r.y*7.;
    float exposure=.35+.32*sin(axial)+.18*cos(34.*h+r.y*5.);
    float3 cold=float3(.63,.797,.99);
    float3 sun=float3(1.,.82,.49);
    float3 warm=float3(.82,.47,.15);
    float3 env=tex2Dlod(_Artwork,float4(.5+.34*r.x,.59+.27*r.y,0.,2.4)).rgb;
    #if !defined(UNITY_COLORSPACE_GAMMA)
        env=LinearToSRGB(env);
    #endif
    float bright=soft((r.x+.55+.14*sin(axial))*5.)+.95*soft((r.x-.27+.08*sin(axial))*11.);
    float shine=soft((r.y-.285+.20*cos(11.*h))*10.);
    float scratch=coin(floor(float2(q.x*1840.,q.y*69.)))-.5;
    float3 c=cold*(.23+.32*exposure+.25*r.x+.40*bright)+.36*env+.50*sun*shine+scratch*.068;
    if(material<.5)
    {
        // Recover each shard's lateral coordinate for matching fullers and inlay.
        float x=q.x;
        if(material==-1.)x-=gap.x*(.056+.012*bob);
        if(material==-2.)x-=gap.y*(-.047+.008*bob);
        if(material==-3.)x-=gap.z*.012;
        x=abs(x);
        float fuller=smoothstep(.009,.015,x)*(1.-smoothstep(.019,.022,x))*(1.-smoothstep(.64,.81,q.y));
        c*=1.-.67*fuller;
        c+=.39*sun*soft((x-.013)/.00175)*(1.-smoothstep(.62,.77,q.y));
        c+=.40*soft(x/.002);
        c+=.52*cold*saturate((abs(n.x)-.28)*4.);
        float3 d=abs(bladeCuts(q.x)-q.y);
        c+=float3(.95,.63,.22)*_Kindle*exp2(-100.*min(d.x,min(d.y,d.z)));
        c+=.49*cold*soft((q.y-_Kindle)*13.)*_Kindle;
    }
    else
    {
        float x=abs(q.x), u=x/.318;
        float wing=q.y+.022+.049*u-.133*u*u;
        float braid=abs(sin(91.*x+wing*65.));
        float gilt=1.;
        if(material==1.)gilt=step(.016-.01*u,abs(wing));
        float3 brass=warm*(.50+.26*r.x+.45*exposure)+sun*(.41*bright+.54*shine+.30*abs(n.y));
        c=lerp(c,brass,gilt);
        if(material==1.)c*=.53+.47*smoothstep(.04,.36,braid);
        if(material==2.)c*=.39+.6*smoothstep(.065,.073,x*1.45+abs(q.y+.009));
        if(material==3.)c=(.10+bright+.65*r.y)*float3(.18,.60,1.)+shine*.52+_Kindle*float3(.39,.64,.94);
        if(material==4.)
        {
            float grip=sin(q.y*266.+q.x*61.);
            c=lerp(float3(.048,.055,.073)+.12*env+.039*grip,brass,smoothstep(.66,.995,grip));
        }
        if(material==5.)c=lerp(float3(.054,.17,.28)+.42*c,sun,smoothstep(.026,.032,length(q.xy+float2(0.,.35))));
    }
    return c+(.08+.22*metal)*pow(1.-saturate(dot(n,-ray)),3.);
}

float3 BladeRelic(float2 p,float3 ray,float pix,float3 paper)
{
    float time=_CardView.z,heat=_Kindle;
    float bob=sin(time*1.32);
    float3 gap=bladeGaps(heat);
    float roll=.596+.021*bob;
    float2 sword=goldRotate(p-float2(.008,.181+.009*bob),roll)+float2(0.,.309);
    float3 rd=normalize(float3(goldRotate(ray.xy,roll)*.68,min(ray.z,-.69*length(ray.xy))));
    float3 origin=float3(sword,-.046);
    origin+=rd*((.105-origin.z)/rd.z);
    float2 axis=sword+rd.xy*(.046/rd.z);
    float reach=abs(axis.x);
    float energy=soft((axis.y-.56)*2.);
    float sweep=soft((axis.y-heat)*11.)*heat;
    float3 aura=float3(.22,.59,1.)*(.16+.18*heat)+float3(.94,.56,.16)*sweep;
    paper=paper*(1.-.36*soft(reach*6.)*energy)+aura*soft(reach*7.)*energy;
    float3 seams=bladeCuts(clamp(axis.x,-.069,.069))+float3(.021,.060,.1)*(1.-heat);
    float3 fades=abs(axis.y-seams);
    float seam=min(fades.x,min(fades.y,fades.z));
    paper+=soft(reach*8.)*soft(seam*19.)*float3(1.,.68,.26)*(.21+.52*heat);
    if(reach>.45 || axis.y<-.527 || axis.y>1.20 || (axis.y>.205 && reach>.196))return paper;
    float travel=0.,best=1.,at=0.,mat=0.;
    [loop] for(int i=0;i<36;i++)
    {
        float2 hit=bladeField(origin+rd*travel,gap,bob);
        if(hit.x<best){best=hit.x;at=travel;mat=hit.y;}
        if(hit.x<pix*.065 || travel*rd.z<-.22)break;
        travel+=max(hit.x*.71,pix*.075);
    }
    if(best>pix)return paper;
    float3 q=origin+rd*at;
    float2 e=float2(.00046,0.);
    float3 n=float3(
        bladeField(q+e.xyy,gap,bob).x-bladeField(q-e.xyy,gap,bob).x,
        bladeField(q+e.yxy,gap,bob).x-bladeField(q-e.yxy,gap,bob).x,
        bladeField(q+e.yyx,gap,bob).x-bladeField(q-e.yyx,gap,bob).x);
    n=normalize(n+float3(0.,0.,1.e-8));
    float3 steel=bladeSteel(q,n,rd,mat,gap,bob);
    return lerp(paper,steel,1.-smoothstep(.05*pix,.73*pix,best));
}
#endif
