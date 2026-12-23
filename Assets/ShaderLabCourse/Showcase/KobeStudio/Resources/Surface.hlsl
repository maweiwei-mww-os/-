sampler2D _Badge, _DepthAtlas;

float speck(float2 p)
{
    float3 k=frac(float3(p.xyx)*float3(.1031,.103,.0973));
    k+=dot(k,k.yzx+33.33);
    return frac((k.x+k.y)*k.z);
}
float ink(float d,float w){return 1.-smoothstep(-w,w,d);}
float star(float2 v)
{
    float r=length(v);
    float a=abs(frac(atan2(v.x,v.y)*.7957747+.5)-.5);
    return 1-smoothstep(.82,1.05,r*(1+2.6*a));
}
float2 diamond(float2 p)
{
    float2 v=abs(frac(p)-.5);
    return smoothstep(.395,.5,v);
}
float2 snake(float2 uv)
{
    // Staggered, non-circular scales with a steep lip over a softer crown.
    float2 id=floor(uv);
    float2 ripple=float2(speck(id+19),speck(id))-.5;
    float2 v=frac(uv)-.5+ripple*.104;
    v.x+=.08*v.y;
    float r=length(v*(1.03+(.09*ripple.x)))+.74*abs(v.x*v.y);
    r*=.924+.16*ripple.y;
    float rim=ink(r-.46,.055);
    float h=ink(r-.413,.078)*(.98-.96*r*r-.43*v.y);
    return float2(h,rim);
}
float2 scales(float3 p)
{
    float meridian=p.y-.72*sqrt(p.z*p.z+.00034)+.004*sin(28*p.x+7*p.z);
    float2 q=float2(44*p.x-22*meridian+10*p.x*p.x, 23*p.x+52*meridian-4*meridian*meridian);

    q+=float2(.39*sin(p.x*38.+meridian*10.),.26*cos(p.x*24.-meridian*13.));
    float2 a=snake(q);
    return a;
}
float shadowAt(float3 p,float3 n)
{
    float3 q=mul((float3x3)_Studio,p+.00155*n-pivot());
    float2 uv=.5+.82*q.xy;
    #if UNITY_UV_STARTS_AT_TOP
    uv.y=1-uv.y;
    #endif
    float visibility=0;
    float bias=.0012;
    [unroll]for(int i=0;i<12;i++)
    {
        float a=i*2.399963;
        float2 o=float2(cos(a),sin(a))*(.0009*sqrt(i+.25));
        float d=tex2Dlod(_DepthAtlas,float4(uv+o,0,0)).r;
        visibility+=smoothstep(-.001, .001, d+bias-(q.z+.5));
    }
    return visibility/12.;
}

void philly(float3 p,float2 uv,float edge,inout float3 base,inout float bump,inout float gloss)
{
    float x=p.x,y=p.y,z=abs(p.z);
    float border=x-.367-3.8*pow(abs(y-.153),2.);
    float quarter=smoothstep(-.002,.002,border);
    float rail=y-.211-.68*max(.79-x,0.)-.232*max(x-.792,0.);
    float collar=smoothstep(-.003,.002,rail)*smoothstep(.61,.66,x);

    float box=ink(z-.114+.072*smoothstep(.135,.24,x),.002)*ink(x-.232,.004)*smoothstep(.149,.166,y);
    float2 punch=frac(float2(x,p.z)*float2(50,56))-.5;
    float dotMask=box*ink(length(punch)-.099,.043)*smoothstep(.054,.092,x);
    float3 upper=lerp(float3(.064,.286,.65),float3(.17,.405,.789),box);

    float cable=frac((x+lerp(.65,1.18,x)*(y-.097)*(x-.446)*2.94)*34.);
    float white=ink(abs(cable-.5)-.023,.019);
    float3 navy=lerp(float3(.062,.075,.208),float3(.184,.255,.482),smoothstep(.77,.353,x));
    navy=lerp(navy,float3(.82,.854,.91),.82*white);
    base=lerp(upper,navy,quarter);
    base*=1-.86*dotMask;
    float stars=star((p.xy-float2(.660,.322))/.014)+star((p.xy-float2(.707,.289))/.024)
       +star((p.xy-float2(.768,.248))/.031)+star((p.xy-float2(.755,.303))/.011)
       +star((p.xy-float2(.828,.242))/.014)+star((p.xy-float2(.888,.255))/.026)
       +star((p.xy-float2(.942,.303))/.016)+star((p.xy-float2(.652,.279))/.012);
    base=lerp(base,lerp(float3(.154,.388,.78),float3(.021,.135,.389),saturate(stars)),collar);
    float e=ink(abs(edge+.001)-.0023,.0006);
    float fill=smoothstep(-.0007,.0007,edge-.001);
    base=lerp(base,float3(.417,.019,.043),e);
    base=lerp(base,float3(.941,.93,.91),fill);
    gloss=.19+.16*quarter-.18*collar;
    bump=.0011*box-.0018*dotMask+.00165*(1-quarter)+.0027*collar+.00185*smoothstep(-.004,.001,edge);
    base*=1-.31*ink(abs(border)-.001,.001);
}

void fever(float3 p,float2 uv,float edge,inout float3 base,inout float bump,inout float gloss)
{
    float x=p.x,y=p.y,z=abs(p.z);
    float slash=x-.36-.84*(y-.14);
    float window=smoothstep(-.002,.002,slash)*smoothstep(.093,.136,y)*smoothstep(.47,.32,y);
    float collar=smoothstep(.981,.994,x+1.022*y)*smoothstep(.64,.718,x);
    // The molded yellow cup is separate from the navy upper.
    float2 mat=diamond(float2(x+.82*(y-.66*z),x-.82*(y-.66*z))*58);
    float weave=max(mat.x,mat.y);
    float toe=smoothstep(.067,.08,z+.68*(x-.174))*smoothstep(.235,.17,x);
    float holeStrip=ink(abs(frac((x+.71*y)*9.95+.18)-.38)-.119,.023);
    float2 dotGrid=frac(float2(x+.71*y,y)*float2(41,68))-.5;
    float stud=ink(length(dotGrid)-.188,.05)*holeStrip*window*smoothstep(.132,.155,y)*(1.-collar)*smoothstep(.002,.008,abs(edge));
    float holes=ink(length(frac(float2(x,p.z)*55)-.5)-.105,.04)*smoothstep(.086,.11,x)*ink(x-.216,.003)*ink(z-.059,.003);
    float track=ink(abs(frac((x+.76*y)*12.4)-.21)-.027,.018);
    float dimples=saturate(stud+holes);
    base=lerp(float3(.038,.076,.139),float3(.018,.038,.091),window);
    base=lerp(base,float3(.045,.063,.109),collar);
    weave*=max(1.-window,collar)*(1.-.69*toe);
    float stripe=window*(1-collar)*track;
    base+=.024*weave+.038*stripe;
    base*=1-dimples*.88;
    float e=ink(abs(edge)-.00235,.0006);
    float3 accent=lerp(float3(1.,.744,.039),float3(1.,.08,.24),smoothstep(.465,.795,x));
    base=lerp(base,float3(.056,.081,.146),smoothstep(-.0008,.0008,edge));
    base=lerp(base,accent,e);
    base*=1.195;
    bump=(.00016*weave+.0012*window-.0018*dimples-.00031*stripe+.0015*collar)+.00057*e;
    gloss=lerp(.44,.87,window);
    gloss=lerp(gloss,.144,collar);
}

void crimson(float3 p,float2 uv,float edge,inout float3 base,inout float bump,inout float gloss)
{
    float2 a=scales(p);
    float heel=smoothstep(.744,.751,p.x-.88*(p.y-.184)+1.87*max(0.,p.y-.239));
    heel*=smoothstep(.711,.85,p.x);
    float3 skin=lerp(float3(.779,.018,.066),float3(.988,.075,.106),a.y);
    skin=lerp(skin,float3(.853,.04,.064),heel);
    base=lerp(skin,float3(.044,.032,.047)*(.6+.4*a.y),smoothstep(-.00082,.00082,edge));
    bump=.0034*a.x*(1.-heel)+.0021*heel;
    gloss=lerp(.51,.794,a.y)-.142*heel;
}

// Screen derivatives give the tangent-space gradient in last coordinates,
// including across the curved heel cup and the toe.
float3 emboss(float3 N,float3 p,float relief)
{
    float3 a=ddx(p), b=ddy(p);
    float3 r=cross(b,N),s=cross(N,a);
    float det=dot(r,a);
    float3 slope=(ddx(relief)*r+ddy(relief)*s)*sign(det)/max(abs(det),1.e-9);
    return normalize(N-slope/max(1.,length(slope)*.96));
}
float boxLight(float3 r,float3 dir,float3 across,float2 size,float blur)
{
    float3 up=cross(dir,across);
    float2 u=abs(float2(dot(r,across),dot(r,up)))/max(.01,dot(r,dir));
    float2 v=1.-smoothstep(size-blur,size+blur,u);
    return v.x*v.y*smoothstep(.1,.55,dot(r,dir));
}
sampler2D _ContactAtlas, _Panel, _Deck;
#include "Lacing.hlsl"
#include "Heel.hlsl"

// Material-space registration. Coordinates are attached to the last, independent
// of camera orientation. The two shoe faces have independent panel cuts.
void Quarter(int id,float3 p,float2 station,inout float3 base,inout float bump,inout float gloss)
{
    float across=station.x;
    float x=p.x, y=p.y;
    float2 st=float2(x,y+(across>0. ? .5:0.));
    float4 leather=tex2Dlod(_Panel,float4(st,0,0));
    float4 cap=tex2Dlod(_Deck,float4(x,across*.5+.5,0,0));
    float flank=smoothstep(.47,.71,abs(across));
    float box=1.-smoothstep(.196,.243,x);
    float flankCut=1.-smoothstep(.91,.962,x);
    float lip=smoothstep(.001,.012,y-station.y);
    float weight=flank*leather.a*flankCut*lip;
    // The strands themselves are ribbons on the mesh. Reject stray reds
    // near the lacing channel in the V's dark blue quarter.
    if(id==5 && x<.59 && y>.186 && leather.r>leather.b*.98) weight=0.;
    float vamp=(1.-flank)*box*cap.a*lip*smoothstep(.035,.078,x);
    // Keep the ink thin and continuous over deep, curved quarters.
    float badge=smoothstep(.411,.44,x)*smoothstep(.866,.808,x)*smoothstep(.103,.139,y)*smoothstep(.306,.261,y);
    weight=max(weight,badge*leather.a*flank);
    if(id==5 && x>.81 && leather.r>leather.b*1.14) weight=0.;
    float3 cloth=leather.rgb;
    float total=saturate(weight+vamp);
    float3 detail=(weight*cloth+vamp*cap.rgb)/max(.0001,weight+vamp);
    float lum=dot(detail,float3(.28,.59,.13));
    if(id==4)
    {
        base=lerp(base,detail*1.034, total);
        gloss=lerp(gloss,.247,total*.58);
        bump=lerp(bump,.00052*lum,total*.85);
    }
    else if(id==5)
    {
        base=lerp(base,detail*1.045,total);
        bump=lerp(bump,.00049*lum,total*.85);
        gloss=lerp(gloss,.68,total*.24);
    }
    else
    {
        float3 pigment=detail*float3(1.015,1.03,1.05);
        base=lerp(base,pigment,total);
        bump=lerp(bump,.0052*lum,total);
        gloss=lerp(gloss,.515+.26*lum,total);
    }
}

// Debossed toe lettering follows the curvature of the rubber bumper.
float toeWord(float3 p)
{
    float u=-(p.z+.005);
    float2 q=float2(u/.0114+4.5,(p.y-.149+6.45*u*u)/.024);
    if(abs(q.y)>.61 || q.x<=0. || q.x>=9.) return 0.;
    int letter=(int)floor(q.x);
    q.x=frac(q.x)-.5;
    float2 a=abs(q);
    float stem=abs(a.x-.321);
    float d=min(stem,heelStroke(q,float2(-.321,.48),float2(.321,-.48)));
    if(letter==0) d=heelStroke(float2(a.x,q.y),float2(.321,.48),float2(.0,-.48));
    if(letter==1 || letter==5) d=min(abs(q.x+.32),min(a.y,abs(a.y-.44)));
    if(letter==3 || letter==7) d=abs(length(float2(q.x,max(0.,a.y-.248)*1.53))-.31);
    if(letter==4) d=min(stem,heelStroke(float2(a.x,q.y),float2(.321,.48),float2(0.,-.19)));
    return ink(max(d-.076,max(a.y-.50,a.x-.39)),.045);
}

float contactAO(float3 p,float3 N,float noise)
{
    float3 q=mul((float3x3)_Pose,p-pivot());
    float3 normal=mul((float3x3)_Pose,N);
    float occ=0.;
    [unroll]for(int k=0;k<18;k++)
    {
        float a=k*2.39996+noise*5.6;
        float2 delta=float2(cos(a),sin(a))*(.00165+.000097*k*k);
        float2 uv=(q.xy+delta)*.82+.5;
        #if UNITY_UV_STARTS_AT_TOP
        uv.y=1-uv.y;
        #endif
        float d=tex2Dlod(_ContactAtlas,float4(uv,0,0)).r-.5-q.z;
        float3 v=float3(delta,d);
        float r=length(v);
        occ+=saturate(dot(normal,v)/r-.135)*saturate(1.-17.*r);
    }
    return 1.-min(.57,occ*(2.12/18.));
}
float4 formPS(Lit i):SV_Target
{
    float3 N=normalize(i.n),V=-_Pose[2].xyz,L=-_Studio[2].xyz;
    if(dot(N,V)<0)N=-N;
    float3 p=i.p;
    float ao=contactAO(p,N,speck(i.pos.xy));
    float2 uv=i.uv.xy;
    int part=(int)round(i.uv.z);
    int id=(int)round(_Window.z);
    float3 base=i.color;
    float y=p.y, x=p.x;
    float bump=0,gloss=.19;
    float grain=speck(floor((p.xy+float2(.32,-.83)*p.z)*1196))-.5;
    float pixelNoise=speck(i.pos.xy)-.5;
    float2 bc=(p.xy-float2(.35,.106))*float2(2.,5.333333);
    float edge=(tex2Dlod(_Badge,float4(bc,0,0)).r-.5)*.018;
    if(part==1)
    {
        if(id==4)philly(p,uv,edge,base,bump,gloss);
        if(id==5)fever(p,uv,edge,base,bump,gloss);
        if(id==6)crimson(p,uv,edge,base,bump,gloss);
        if(_Sampled>.5) Quarter(id,p,i.station,base,bump,gloss);
        // Contact under the eyestay; exposed areas retain their original hue.
        float throat=smoothstep(.223,.27,x)*smoothstep(.735,.61,x)*smoothstep(.092,.046,abs(p.z))*smoothstep(.164,.207,y);
        base*=1.-.245*throat;
        base*=.85+.15*smoothstep(.092,.132,y);
    }
    if(part==2) {base*=.12+.83*exp(-uv.y*7); gloss=.055;}
    if(part==3)
    {
        float2 q=uv*float2(196,23);
        float weave=sin(q.x*6.28)*sin(q.y*6.28);
        base*=.96+weave*.075;
        bump=.00027*weave;gloss=.135;
    }
    if(part==6)
    {
        float4 sock=tex2Dlod(_Deck,float4(p.x,i.station.x*.5+.5,0,0));
        base=lerp(base,sock.rgb,sock.a*.84*_Sampled);
        gloss=.04;
    }
    if(part>=10 && part<20) OutsoleDetail(id,part,p,uv,base,bump,gloss);
    if(id==5 && (part==17||part==18) && x<.02)
    {
        float toeDigit=ink(heelStamp(float2(-(p.z+.011)*1.82,(y-.135)*1.56)),.0016);
        base*=1.-.32*toeDigit;
        bump-=.00125*toeDigit;
    }
    if(id==6 && (part==17||part==18) && x<.04)
    {
        float stamp=toeWord(p);
        base*=1.-.19*stamp;
        bump-=.00074*stamp;
    }
    if(part>=20 && part<30) LaceDetail(id,part,p,uv,base,bump,gloss);
    if(part>=30 && part<40) HeelDetail(id,part,p,uv,base,bump,gloss);
    float rough=1.-gloss;
    bump+=.00022*grain*rough*rough;
    N=emboss(N,p,bump);
    float shadow=shadowAt(p,N);
    float3 reflection=reflect(-V,N);
    float facing=saturate(dot(N,V));
    float fresnel=pow(1.-facing,4.);
    float facingLight=saturate(dot(N,L));
    float grazing=saturate(dot(N,normalize(float3(.67,.54,.27))));
    float specPower=lerp(9.,92.,gloss);
    float lightBias=saturate(dot(reflection,L));
    float broad=pow(lightBias,specPower*.33);
    float diffusedStrip=exp(-abs(reflection.y-.193+.256*reflection.x)*8.)*smoothstep(.22,.91,-reflection.z);
    float strip=boxLight(reflection,L,_Studio[0].xyz,float2(.627,.111),.035+.35*rough*rough);
    float rim=boxLight(reflection,normalize(float3(.26,.8,.65)),normalize(float3(.965,-.245,-.089)),float2(1.2,.18),.039+rough*.4);
    float reflector=boxLight(reflection,normalize(float3(.908,.246,-.123)),normalize(float3(.12,.04,.989)),float2(.676,.097),.035+rough*.484);
    float occlusion=part==2?.42:part==6||part==25?.056:1.;
    float3 key=float3(1.02,1.006,.99)*(.614*facingLight+.14)*(.44+.56*shadow);
    float3 bounce=float3(.572,.576,.615)+.14*N.y+.105*grazing;
    // Large bounce cards at the two ends keep the signatures and toe
    // relief legible as the camera travels around the shoe.
    float axial=abs(N.x);
    float endFill=.37*axial*axial*(1.-.76*facingLight);
    float3 color=base*(bounce+key+endFill);
    if(part==16)color=base*(.90+.205*facingLight);
    float diffuseRibbon=exp(-9.*abs(dot(reflection,_Studio[1].xyz)+.73))*saturate(dot(reflection,L)+.55);
    color+=diffuseRibbon*float3(.54,.67,.91)*(.105*gloss+.018);
    float key2=pow(saturate(dot(reflection,normalize(L+float3(.25,-.32,-.67)))),18.);
    float shine=(.072+.325*gloss*gloss)*broad+.187*key2*gloss;
    shine+=diffusedStrip*gloss*.15;
    float3 sheenDir=normalize(.36*L+.64*V+float3(-.47,.48,.08));
    float edgeSheen=pow(saturate(dot(reflection,sheenDir)),55.);
    shine+=edgeSheen*(.17+.43*gloss);
    float3 tubeDir=normalize(.43*L+.57*V+float3(.22,-.11,.03));
    float sparkle=pow(saturate(dot(reflection,tubeDir)),78.);
    shine+=sparkle*gloss*.42;
    shine+=strip*(.07+.61*gloss*gloss);
    float3 spec=shine*(.26+.74*shadow)+float3(.91,.96,1.)*(rim+reflector*.57)*(.105+.339*gloss*gloss);
    spec+=fresnel*(.116+.225*gloss)*smoothstep(-.57,.21,N.y);
    color+=(spec+.021*saturate(N.y))*occlusion;
    color*=lerp(ao,1.,.58*smoothstep(.56,.92,axial));
    color+=.067*smoothstep(.85,1.,N.y)*occlusion;
    color+=rough*(grain*.048+pixelNoise*.034);
    color= min(.875,color)+.125*(1.-exp(-max(0.,color-.875)*8));
    return finish(color);
}
