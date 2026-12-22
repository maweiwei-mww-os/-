#ifndef TRADEWIND_STARLIGHT_RELIC
#define TRADEWIND_STARLIGHT_RELIC

// A turned crystal flask. The two tapers end in a beaded collar and
// a cut-glass stopper. Bounds, detail and camera are in card units.
float vialDistance(float3 p)
{
    float y=p.y, r=length(p.xz);
    float u=saturate((y+.332)/.269);
    float radius=.020+.191*u*(1.68-.68*u);
    radius-=.155*smoothstep(-.063,.210,y);
    radius+=.019*smoothstep(.219,.238,y);
    radius+=.012*soft((y-.254)*125.)+.009*soft((y-.289)*162.);
    radius=lerp(radius,.047+.031*(1.-abs(y-.358)/.054),smoothstep(.29,.31,y));
    radius=min(radius,(.432-y)*1.06);
    radius+=.008*soft((y+.299)*105.);
    return max(r-radius,-y-.333);
}

// Leaf-shaped silver wires meet in a gold binding at each end.
float3 vialInlay(float y,float angle,float aa)
{
    float taper=saturate((y+.325)/.54);
    float cap=smoothstep(.204,.212,y)*(1.-smoothstep(.294,.305,y));
    float vine=abs(cos(4.*angle+.72*taper));
    float bend=.87*vine*vine+.13*vine;
    float lower=y+.277-.154*bend;
    float upper=.171-y-.123*bend;
    float gold=min(abs(lower),abs(upper));
    float petal=min(abs(lower-.027+.061*bend),abs(upper-.021+.050*bend));
    float twig=abs(vine-.985)*.115+max(.085-abs(y+.042),0.);
    float fillet=min(min(abs(y-.222),abs(y-.285)),min(abs(y+.284),abs(y+.306)));
    float silver=1.-smoothstep(.002,.004+aa,min(min(petal,twig),abs(fillet-.010)));
    float gilt=1.-smoothstep(.003,.005+aa,min(gold,fillet));
    float base=max(cap,1.-smoothstep(-.279,-.268,y));
    return float3(max(base,max(silver,gilt)),max(gilt,.33*base),min(petal,gold));
}

float3 vialPlate(float2 uv,float mip)
{
    float3 c=tex2Dlod(_Artwork,float4(clamp(uv,float2(.075,.286),float2(.925,.876)),0.,mip)).rgb;
    #if !defined(UNITY_COLORSPACE_GAMMA)
        c=LinearToSRGB(c);
    #endif
    return c;
}

float vialGlint(float2 p,float power)
{
    float d=length(p);
    float star=soft(p.x*241.)*soft(p.y*13.)+soft(p.y*392.)*soft(p.x*20.);
    float rays=soft((abs(p.x)-abs(p.y))*370.)*soft(d*32.);
    return soft(d*73.)+power*(.61*star+.43*rays);
}

// Each mote has a different rise, side drift and phase, but stays on
// the same side of its lattice cell to avoid seams when wrapping.
float vialMotes(float2 p,float t,float freq)
{
    float2 uv=p*freq;
    uv.x+=.29*sin(t+1.13*uv.y);
    uv.y-=t*.35;
    float2 id=floor(uv);
    float seed=coin(id+12.84);
    float2 q=frac(uv)-.25-.50*float2(seed,coin(id-1.64));
    float r=length(q);
    float glow=soft(28.*r)+.18*soft(7.*r);
    return glow*step(.31,seed)*(.52+.48*sin(t*2.1+seed*71.));
}

float3 vialForest(float2 p,float3 c,float t,float lit)
{
    // The painted falls are at the left bank and feed a lake. Keep the
    // silver ripples between the waterline and the black title plate.
    float fall=smoothstep(.28,.68,c.g)*smoothstep(.018,.12,c.b-c.r);
    fall*=smoothstep(.275,.55,-p.x)*smoothstep(-.305,-.224,p.y)*(1.-smoothstep(.27,.34,p.y));
    float flow=.56+.31*sin(164.*p.y+16.*t+7.*sin(p.x*120.))+.13*sin(79.*p.y+12.*t);
    c+=float3(.21,.33,.39)*flow*fall;
    float lake=smoothstep(.282,.302,-p.y)*(1.-smoothstep(.425,.497,-p.y));
    float wave=.5+.5*sin(p.y*365.+5.9*t+cos(46.*p.x+2.3*t)*1.84);
    float echo=length(float2(p.x,(p.y+.363)*4.8));
    float crest=soft((frac(1.62*echo-.74*t)-.48)*14.);
    float mirror=soft((p.x+.042*sin(171.*p.y+t))*9.)*wave*wave;
    c+=lake*float3(.49,.93,1.)*(mirror*(.34+.48*lit)+crest*(.06+.29*lit)*soft(2.*echo));
    float specks=vialMotes(p,t,8.5);
    c+=float3(.76,.99,.78)*specks*(.55+.49*lit);
    return c;
}

float3 StarlightRelic(float2 p,float3 ray,float pix,float3 paper)
{
    float t=_CardView.z;
    float lit=_Kindle;
    float2 delta=p-float2(.012*sin(.68*t),.144+.018*sin(1.29*t)+.044*lit);
    float roll=.153+.078*sin(.84*t)-.14*lit;
    float3 ro=float3(goldRotate(delta,roll),-.051);
    float3 rd=normalize(float3(goldRotate(ray.xy,roll)*.56,min(ray.z,-.75*length(ray.xy))));
    float3 c=vialForest(p,paper,t,lit);
    float2 center=ro.xy-float2(0.,-.054);
    float aura=soft(length(center)*3.88);
    c=c*(1.-.32*aura)+float3(.08,.45,.54)*aura*(.38+lit);
    c+=lit*float3(.39,.86,1.)*vialGlint(center*.41,.84);
    c+=lit*float3(.71,1.,.91)*vialMotes(ro.xy,t*2.97,12.);
    // Thin, slanting shafts from the star disperse between the trees.
    float shaft=soft((delta.x-.33*delta.y)*23.)*soft(delta.y*2.86);
    c+=float3(.06,.15,.16)*shaft*(.27+lit);
    float3 nearEdge=(-float3(.228,.333,.228)-ro)*(2.*step(0.,rd)-1.)/max(abs(rd),.00001);
    float3 farEdge=(float3(.228,.433,.228)-ro)*(2.*step(0.,rd)-1.)/max(abs(rd),.00001);
    float3 boxMin=min(nearEdge,farEdge),boxMax=max(nearEdge,farEdge);
    float travel=max(boxMin.x,max(boxMin.y,boxMin.z));
    float last=min(boxMax.x,min(boxMax.y,boxMax.z));
    if(travel>last)return c;
    float nearest=1., at=travel;
    [loop] for(int i=0;i<48;i++)
    {
        float h=vialDistance(ro+travel*rd);
        if(h<nearest){nearest=h;at=travel;}
        if(h<pix*.046 || travel>last)break;
        travel+=max(pix*.12,h*.51);
    }
    if(nearest>pix)return c;
    float3 hit=ro+rd*at;
    float3 dy=float3(0.,.00026,0.);
    float slope=(vialDistance(hit+dy)-vialDistance(hit-dy))/.00052;
    float angle=atan2(hit.x,hit.z);
    float spin=angle+.24*sin(t*.89);
    float faceting=lerp(.29,1.,smoothstep(.26,.32,hit.y));
    float cut=angle-(frac(spin*(12./TWO_PI)+.5)-.5)*(TWO_PI/12.)*faceting;
    float3 n=normalize(float3(sin(cut),slope,cos(cut)));
    float3 refl=reflect(rd,n);
    float cosine=saturate(dot(-rd,n));
    float edge=pow(1.-cosine,3.);
    float3 inward=refract(rd,n,1./1.47);
    float3 interior=hit+inward*max(0.,-dot(hit,inward));
    float2 focal=lerp(interior.xy,hit.xy,.38);
    float2 sampleUV=.5+(p+.30*inward.xy+.079*refl.xy)/float2(1.401,1.976);
    float3 glass=vialPlate(sampleUV,1.24)*float3(.56,.89,1.12);
    float3 sky=vialPlate(float2(.50,.579)+refl.xy*float2(.42,.31),2.);
    float strip=soft((refl.x+.75+.09*refl.y)*23.)+.74*soft((refl.x-.83)*58.);
    float rim=soft((refl.y-.56+.31*refl.z)*10.);
    float key=soft((refl.x+.34+.63*refl.y)*6.);
    float3 silver=.072+sky*1.21+(.21+.24*sin(19.*refl.y+6.*refl.x))*float3(.71,.88,.93);
    silver+=float3(.91,.97,1.)*(.48*key+.85*strip+.66*rim+.24*edge);
    float3 wires=vialInlay(hit.y,spin,pix);
    float3 metal=silver*lerp(float3(.93,1.,1.),float3(1.17,.826,.458),wires.y);
    metal+=soft((wires.z-.002)*772.)*.33;
    float shine=.54+.13*sin(t*2.4)+.63*lit;
    float2 star=focal+float2(.011*sin(t*1.54),.058+.015*sin(t*1.21));
    float radius=length(star);
    float stream=soft((focal.y+.071-.046*sin(focal.x*22.+t*2.3)+.02*sin(11.*angle-t))*72.);
    glass=lerp(glass,sky,.12+.64*edge);
    glass+=float3(.013,.126,.19)+float3(.054,.47,.64)*soft(radius*9.)*shine;
    glass+=float3(.33,.84,1.)*(stream*.29+.72*vialMotes(focal,t*1.67,28.));
    glass+=float3(.91,1.,1.)*vialGlint(star,.85+lit)*shine;
    glass+=(strip*.44+rim*.22+edge*.56)*float3(.62,.96,1.);
    glass+=soft((hit.y-.352)*31.)*float3(.19,.64,.7)*shine;
    float3 finish=lerp(glass,metal,wires.x);
    return lerp(c,finish,1.-smoothstep(.04*pix,.82*pix,nearest));
}
#endif
