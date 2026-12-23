#ifndef KOBE_OUTSOLE_INCLUDED
#define KOBE_OUTSOLE_INCLUDED

sampler2D _Tread, _Rubber;
float _Sampled;

// Row 0 is lateral, row 1 medial in the rectified sole. Reserve a strip
// at either edge for the tread which rolls onto the rubber bumper.
float2 SoleUV(float x, float v, int part)
{
    // The scan already excludes the outer 2.8% of the half-width. A further
    // 0.6% at each side matches the actual radius of the contact surface.
    float row = part==16 ? .003+.994*v : (part==17 ? .003*v : 1.-.003*v);
    return float2(clamp(x,.001,.999),row);
}

float3 TreadDeform(float3 p, float3 uv)
{
    if (uv.z==16 && _Sampled>.5)
    {
        float2 st=SoleUV(uv.x,uv.y,16);
        float height=tex2Dlod(_Tread,float4(st,0,0)).a;
        // Fade into the bevel and both end caps to keep the seams welded.
        float mask=smoothstep(0,.045,min(uv.y,1.-uv.y))*smoothstep(0,.014,min(uv.x,1.-uv.x));
        p.y-=(height-.5)*.0048*mask;
    }
    return p;
}

float SoleFill(float d,float blur) { return 1.-smoothstep(-blur,blur,d); }

float SoleStroke(float2 p, float2 a, float2 b)
{
    float2 d=b-a;
    return length(p-a-d*saturate(dot(p-a,d)/dot(d,d)));
}

// The embossed heel stamps on the IV and VI use different baselines
// and letter spacing. All distances below are in cap-height units.
float SoleZoom(float2 p)
{
    if (abs(p.y)>.67 || abs(p.x-2.61)>3.01) return 0;
    float z=min(SoleStroke(p,float2(0,.4),float2(1.12,.4)),
                SoleStroke(p,float2(0,-.4),float2(1.12,-.4)));
    z=min(z,SoleStroke(p,float2(0,-.4),float2(1.12,.4)));
    float2 q=abs(float2(abs(p.x-2.47)-.66,p.y))-float2(.38,.23);
    float o=abs(length(max(q,0.))+min(0.,max(q.x,q.y))-.17);
    float2 r=float2(abs(p.x-4.56),p.y);
    float m=min(SoleStroke(r,float2(.72,-.42),float2(.72,.4)),
                SoleStroke(r,float2(.72,.4),float2(0,-.04)));
    return SoleFill(min(min(z,o),m)-.096,.052);
}

float SoleNike(float2 p)
{
    if (abs(p.y)>.69 || abs(p.x-1.65)>1.94) return 0;
    float d=abs(p.x-.42)-.42;
    d=abs(d);
    d=min(d,SoleStroke(p,float2(0,.4),float2(.84,-.4)));
    d=min(d,min(abs(p.x-1.17),abs(p.x-1.54)));
    d=min(d,SoleStroke(float2(p.x,abs(p.y)),float2(1.54,0),float2(2.27,.43)));
    d=min(d,abs(p.x-2.57));
    float bar=min(abs(abs(p.y)-.4),abs(p.y));
    d=min(max(d,abs(p.y)-.35),max(bar,abs(p.x-2.94)-.28));
    return SoleFill(d-.108,.074);
}

float SoleAir(float2 p)
{
    if (abs(p.y)>.7 || abs(p.x-1.42)>1.73) return 0;
    float a=SoleStroke(float2(abs(p.x-.47),p.y),float2(.47,-.4),float2(0,.4));
    a=min(a,SoleStroke(p,float2(.2,-.1),float2(.74,-.1)));
    float d=max(abs(p.y)-.39,min(abs(p.x-1.31),abs(p.x-1.71)));
    float r=min(SoleStroke(p,float2(1.71,.4),float2(2.39,.4)),SoleStroke(p,float2(1.71,0),float2(2.39,0)));
    r=min(r,abs(length(float2(max(0.,p.x-2.39),p.y-.20))-.20)+max(0.,2.39-p.x));
    r=min(r,SoleStroke(p,float2(2.08,0),float2(2.59,-.41)));
    return SoleFill(min(min(a,d),r)-.073,.047);
}

float SoleStamp(int id, float2 xy)
{
    if (xy.x<.698 || xy.x>.961 || xy.y>.076) return 0.;
    if (id==4)
    {
        float2 q=(xy-float2(.743,.0155))/float2(.014,.0095);
        q.x-=.29*q.y;
        return max(SoleZoom(q),SoleAir(q-float2(5.84,0)));
    }
    float2 v=id==5 ? (xy-float2(.837,.019))/float2(.016,.011)
                   : (xy-float2(.814,.054))/float2(.023,.017);
    v.y-=.044*v.x;
    float2 smallType=(v+float2(.27,0))*float2(1.92,1.45)+float2(3.2,0);
    return max(SoleNike(smallType),SoleZoom(v));
}

void SoleIV(float2 xy,float v,bool inside,inout float3 base,inout float bump,inout float gloss)
{
    float x=xy.x,y=xy.y;
    float split=inside ? .353-.55*y : .463-1.02*max(0.,y-.014);
    float blue=SoleFill(x-split,.0016);
    float rail=1.-v;
    float seam=SoleFill(abs(rail-.327)-.013,.02);
    float lower=SoleFill(rail-.327,.02);
    float plate=SoleFill(max(y-.027,abs(x-.805)+.87*y-.084),.001)*(inside?0.:1.);
    float field=(1.-lower)*(1.-plate)*(1.-blue);
    float angle=abs(frac((x+.8*y)/.033)-.5);
    float slits=SoleFill(angle-.036,.039)*field;
    float silicone=SoleFill(abs(x-split)-.0013,.0017);
    float knurl=cos((x+y)*1775.)*cos((x-y)*1775.);
    base=lerp(float3(.944,.938,.926),float3(.117,.255,.636)+float3(.035,.047,.048)*v,blue);
    base*=1.-.111*seam-.084*silicone-.049*slits+.037*knurl*field;
    bump=.001*lower-.0007*seam-.00045*slits+.00013*knurl*field+.0008*plate;
    gloss=.115+.266*blue;
    if (inside)
    {
        // The red traction compound catches the blue toe in three teeth.
        float peaks=1.-abs(frac((x-.084)/.065)*2.-1.);
        float toe=min(.018+.63*max(0.,x-.067),.038+.019*peaks);
        float redEdge=lerp(toe,.028,smoothstep(.297,.367,x));
        float red=SoleFill(y-redEdge,.0012)*smoothstep(.083,.121,x)*SoleFill(x-.79,.002);
        base=lerp(base,float3(.728,.021,.069),red);
        bump+=red*(.0018-.00085*SoleFill(abs(y-redEdge)-.001,.001));
    }
}

void SoleV(float2 xy,float v,bool inside,inout float3 base,inout float bump,inout float gloss)
{
    float x=xy.x,y=xy.y;
    float cusp=x-.636-1.47*(y-.018);
    float wing=smoothstep(-.003,.004,cusp);
    float slash=x+1.46*(y-.016)-.524;
    float front=inside?0.:SoleFill(slash,.002);
    float bevel=SoleFill(abs(slash)-.0015,.0016)*(inside?0.:1.);
    base=lerp(float3(.046,.096,.176),float3(.089,.179,.276),wing);
    base=lerp(base,float3(.107,.178,.289),front);
    float upper=smoothstep(.935,.991,v);
    base+=float3(.103,.121,.143)*front*upper+.093*bevel;
    float nose=.047+.071*exp(-29.*x)+.009*smoothstep(.163,.279,x)-.039*smoothstep(.28,.418,x);
    float rear=.044-.225*abs(x-.869);
    float boundary=max(.016,max(nose,rear));
    if (inside) boundary=.024+.081*exp(-15.*x)+.008*smoothstep(.241,.427,x);
    float rubber=SoleFill(y-boundary,.0016);
    float lip=SoleFill(abs(y-boundary)-.0013,.0016);
    float drills=SoleFill(length(frac(xy*float2(108,112))-.5)-.177,.064)
        *SoleFill(abs(x-.244)-.043,.003)*SoleFill(abs(y-.032)-.01,.002)*front;
    float3 compound=float3(.067,.075,.146)+.036*front;
    if(inside)
    {
        float red=SoleFill(max(abs(x-.24)-.069,y-.023),.001);
        compound=lerp(compound,float3(1.,.029,.075),red);
        float rib=SoleFill(abs(v-.54)-.028,.025)*SoleFill(x-.373,.06);
        base+=.089*rib;
        bump+=.001*rib;
    }
    base=lerp(base,compound,rubber);
    base+=.085*lip;
    base*=1.-.70*drills;
    bump+=.0011*front+.00068*bevel-.0011*lip-.00145*drills+.0012*wing;
    gloss=.225+.137*front+.118*wing-.084*rubber;
}

void SoleVI(float2 xy,float v,bool inside,inout float3 base,inout float bump,inout float gloss)
{
    float x=xy.x,y=xy.y;
    float toe=.046+.122*exp(-14.*x);
    float crest=inside ? .007*smoothstep(.26,.37,x) : .026*smoothstep(.271,.473,x);
    float boundary=max(.021,toe+crest-.055*smoothstep(.467,.564,x));
    float orange=SoleFill(y-boundary,.0015)*SoleFill(x-.551,.002);
    float rail=SoleFill(abs(y-boundary)-.0013,.0015)*SoleFill(x-.545,.003);
    float ridge=y-.026-.003*(x-.784);
    float heel=smoothstep(.648,.76,x+1.3*(y-.028));
    float panel=heel*SoleFill(y-.087+.30*max(0.,.861-x),.002)*smoothstep(-.001,.004,ridge);
    float bead=heel*SoleFill(abs(ridge)-.0014,.0016);
    float knurl=cos(x*1673.)*cos(y*1560.);
    float micro=knurl*panel;
    base=lerp(float3(.892,.066,.146),float3(.978,.142,.146),panel);
    base=lerp(base,float3(.987,.247,.086)+float3(.063,.025,.046)*v,orange);
    base*=1.+micro*.056-.152*bead-.13*rail;
    bump+=.0013*orange+.0012*panel-.00092*rail-.0011*bead+.00016*micro;
    gloss=.19+.202*orange+.068*panel;
}

void OutsoleDetail(int id,int part,float3 p,float2 uv,inout float3 base,inout float bump,inout float gloss)
{
    if (part<16) return;
    if (part==19)
    {
        base=id==4 ? lerp(float3(.089,.169,.416),float3(.685,.691,.726),smoothstep(.36,.39,p.x))
             : id==5 ? float3(.036,.059,.106) : float3(.742,.063,.082);
        base*=1.-.61*uv.y;
        return;
    }
    bool inside=part==18;
    float2 st=SoleUV(uv.x,part==16 ? uv.y : saturate(1.-uv.y*5.3),part);
    float4 rubber=tex2Dlod(_Tread,float4(st,0,0));
    if (_Sampled<.5)
    {
        // Offline preview for a checkout without the local material pack.
        float2 q=st*float2(76,29);
        float ridge=abs(frac(q.x+abs(frac(q.y*.2)-.5)*4.)-.5);
        float3 scarlet=float3(.8,.016,.054);
        float3 pigment=st.x<.445 ? float3(.064,.19,.61) : float3(.79,.79,.79);
        if (st.y>.62 && st.x<.49) pigment=scarlet;
        if (id==5)
        {
            ridge=abs(length(frac(q*.52)-.5)-.42);
            pigment=(abs(st.x-.24)<.072 && st.y>.47) ? scarlet:float3(.048,.078,.138);
        }
        if (id==6)
        {
            float2 cell=float2(q.x+.39*sin(q.y*1.35),q.y+.36*cos(q.x*1.2));
            ridge=abs(length(frac(cell*.46)-.5)-.47);
            pigment=lerp(float3(.96,.25,.06),scarlet,st.x);
        }
        float groove=smoothstep(.03,.14,ridge);
        rubber=float4(pigment*(.58+.34*groove),.3+.43*groove);
    }
    float h=rubber.a-.5;
    if (part==16)
    {
        base=rubber.rgb*(1.26+.17*h);
        bump=h*.0034;
        gloss=id==6 ? .345 : id==4 ? .197 : .229;
        return;
    }
    if (id==4) SoleIV(p.xy,uv.y,inside,base,bump,gloss);
    else if (id==5) SoleV(p.xy,uv.y,inside,base,bump,gloss);
    else SoleVI(p.xy,uv.y,inside,base,bump,gloss);

    if (inside)
    {
        float2 a=(p.xy-float2(.562,.016))/float2(.119,.047);
        float shank=SoleFill(dot(a,a)-1.,.044);
        float2 weave=166.*float2(p.x+p.y,p.x-p.y);
        float twill=frac(.5*(floor(weave.x)+floor(weave.y)));
        base=lerp(base,float3(.063,.064,.078)+.089*twill,shank);
        bump+=shank*(.0011+.00038*twill);
        gloss=lerp(gloss,.428,shank);
    }
    else
    {
        float textMask=SoleStamp(id,p.xy);
        float shade=SoleStamp(id,p.xy-float2(.00035,-.0012));
        base*=1.-.42*textMask+.22*shade;
        bump-=.00132*textMask;
    }

    if (_Sampled>.5)
    {
        // Preserve fine molded edges in the dimensionally registered sidewall.
        // Main shading and the contour are calculated on the curved midsole.
        float2 pwall=float2(p.x,(inside?.5:0.)+clamp(p.y/.42,.002,.489));
        float4 skin=tex2Dlod(_Rubber,float4(pwall,0,0));
        float cut=smoothstep(.02,.078,p.x)*(1.-smoothstep(.91,.985,p.x));
        float lip=smoothstep(.0,.148,uv.y)*(1.-smoothstep(.83,1.,uv.y));
        float exists=smoothstep(.0,.015,skin.a);
        float amount=lip*cut*exists;
        if (id==4 && p.x>.48 && skin.b>skin.r+.15 && p.y>.062) amount=0.;
        if (id==6) amount*=smoothstep(.07,.44,skin.r);
        if (id==5 && skin.g>.47) amount=0.;
        float3 material=skin.rgb*(id==4?1.094:id==5?1.14:1.04);
        float relief=(skin.a-.502)*(id==4?.00054:.00137);
        base=lerp(base,material,amount*(id==4?.91:.87));
        bump=lerp(bump,relief,amount*.86);
        gloss=lerp(gloss,id==4?.158:id==5?.274:.328,amount*.82);
    }
    float blend=1.-smoothstep(.003,.075,uv.y);
    base=lerp(base,rubber.rgb*1.09,blend);
    bump=lerp(bump,h*.0034,blend);
    base*=1.-.125*smoothstep(.972,1.,uv.y);
}

#endif
