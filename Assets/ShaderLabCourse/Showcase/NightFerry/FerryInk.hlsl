// Display-referred colours, linear HDR buffers. +Z looks along the bridge.
float3 _Eye,_Right,_Up,_Forward;
float4 _Lens,_Clock;
float _Family,_Reflect,_Photo;
float4 _Lamps[32],_Hues[32];
int _Count;
sampler2D _ShadowSheet,_Mirror,_Page,_Veil,_Filter,_Grain;
#define T _Clock.x
#define AGE _Clock.y
#define RAIN _Clock.z
#define TAU_F 6.2831853
static const float3 sourcePos=float3(-1,0,0);

float n2(float2 q){return tex2D(_Grain,(q+.5)/256).r;}
float paper(float2 p){
    float a=.55*n2(p);p=mul(float2x2(1.7,-1.24,1.24,1.7),p);
    a+=.26*n2(p);a+=.13*n2(p*2.16);return a+.06*n2(p*4.4);
}
float h1(float t){return frac(sin(t*47.3821+13)*13576.1);}
float2 screenUV(float4 p){
    float2 uv=p.xy/p.w*.5+.5;
    #if UNITY_UV_STARTS_AT_TOP
        uv.y=1-uv.y;
    #endif
    return uv;
}
float4 projectPoint(float3 p){
    p.y*=1-2*_Reflect;
    float3 d=p-_Eye;
    float z=dot(d,_Forward);
    float2 q=float2(dot(d,_Right)/_Lens.y,dot(d,_Up))/_Lens.x;
    #if UNITY_REVERSED_Z
        return float4(q,.068,z);
    #else
        return float4(q,z-.136,z);
    #endif
}
struct Flat{float4 pos:SV_POSITION;float2 uv:TEXCOORD0;};
Flat ScreenVS(float2 uv:TEXCOORD0){
    Flat o;o.pos=float4(uv*2-1,UNITY_NEAR_CLIP_VALUE,1);o.uv=screenUV(o.pos);return o;
}
Flat FinalVS(float2 uv:TEXCOORD0){
    Flat o=ScreenVS(uv);
    o.pos.y*=(_Photo>.5?-1:_ProjectionParams.x);
    return o;
}
float length2(float2 v){return dot(v,v);}
float pulse(float3 p){
    float a=AGE-.23-length(p.xz-sourcePos.xz)*.116;
    return smoothstep(-.21,.02,a)*(1-smoothstep(.02,.58,a));
}
float3 fog(float3 rgb,float3 p,float z){
    float fogginess=(.028+RAIN*.019)*(1+.86*exp2(-abs(p.y-.2)*.53));
    float t=1-exp2(-fogginess*max(0,z-5.6));
    float3 blue=lerp(float3(.145,.246,.291),float3(.269,.463,.531),smoothstep(12,85,z));
    blue+=float3(.062,.067,.063)*saturate(1-p.y*.28);
    return lerp(rgb,blue,t);
}

float4 SkyPS(Flat i):SV_Target{
    float2 q=i.uv*2-1;
    #if UNITY_UV_STARTS_AT_TOP
        q.y=-q.y;
    #endif
    float3 rd=normalize(_Forward+_Lens.x*(_Right*q.x*_Lens.y+_Up*q.y));
    rd.y*=1-2*_Reflect;
    float2 sky=float2(atan2(rd.x,rd.z),rd.y);
    float3 moon=normalize(float3(-.066,.308,1));
    float dist=length(rd-moon);
    float3 c=lerp(float3(.255,.501,.565),float3(.009,.032,.094),smoothstep(.012,.465,rd.y));
    float cloud=paper(sky*float2(5,19)+float2(T*.046,32));
    float ink=paper(sky*float2(17,95)+float2(T*.15,cloud*4));
    c+=float3(.11,.21,.24)*((cloud-.48)*1.3+(ink-.5)*.47);
    c+=float3(.26,.41,.40)*exp2(-dist*15);
    float disc=1-smoothstep(.025,.026,dist);
    float marbling=paper(sky*93.0+cloud*.62);
    float3 lunar=float3(.88,.997,.948)*(.702+.36*marbling+.08*ink);
    c=lerp(c,lunar,disc);
    c+=float3(.078,.089,.087)*exp2(-abs(dist-.025)*93);
    float cirrus=smoothstep(.341,.68,cloud*.56+ink*.44);
    c=lerp(c,float3(.06,.148,.216),cirrus*(.79+.2*RAIN));
    // Receding ink washes. The pale edge of each ridge dissolves into the next.
    [unroll] for(int layer=0;layer<4;layer++){
        float x=sky.x*4.35+layer*52.4;
        float mountain=.171-layer*.049+.092*sin(x*1.26)+.18*(paper(float2(x*2,3.8))-.5);
        mountain+=.008*(n2(float2(x*63,35))-.5);
        float mist=saturate((mountain-rd.y)*10);
        float3 ridge=lerp(float3(.115,.25,.31),float3(.037,.109,.155),layer*.29)+mist*.067;
        c=lerp(c,ridge,smoothstep(-.001,.002,mountain-rd.y)*.85);
    }
    c+=float3(.095,.17,.20)*smoothstep(.43,.68,paper(sky*float2(6,68)+float2(T*.09,25)))*saturate(1-abs(rd.y-.199)*8);
    return float4(c*(1-.18*RAIN),255);
}

struct Shape{float3 p:POSITION;float3 n:NORMAL;float4 c:COLOR;float2 attr:TEXCOORD0;float4 rig:TEXCOORD1;};
float2 rotateJoint(float2 p,float a){
    float s,c;sincos(a,s,c);
    return float2(c*p.x-s*p.y,s*p.x+c*p.y);
}
// Rotate around the original pivots from the blade back to the shoulder.
float3 gesture(float3 p,float4 weights,inout float3 normal){
    float lift=smoothstep(.02,.49,AGE)*(1-smoothstep(.67,1.45,AGE));
    lift+=.013*sin(T*2.45);
    float3 q=weights.xyz*lift;
    float3 a=float3(.172,1.416,-.038);
    p.xy=rotateJoint(p.xy-float2(.37053,.98655),.28*q.z)+float2(.37053,.98655);
    p.xy=rotateJoint(p.xy-float2(.279,1.185),.22*q.y)+float2(.279,1.185);
    p.xy=rotateJoint(p.xy-a.xy,.34*q.x)+a.xy;
    p.xz=rotateJoint(p.xz-a.xz,.31*q.x)+a.xz;
    normal.xy=rotateJoint(normal.xy,dot(float3(.34,.22,.28),q));
    normal.xz=rotateJoint(normal.xz,.31*q.x);
    float stepAmount=smoothstep(0,.34,AGE)*(1-smoothstep(1.31,1.97,AGE));
    p+=float3(.065,.055*sin(PI*stepAmount),.153)*weights.w*stepAmount;
    return p+float3(.032,-.039,.071)*smoothstep(.14,.92,p.y)*stepAmount;
}
float3 model(float3 p){return _Family==1?p+sourcePos:p;}
// Orthographic map in coordinates sheared towards the light.
float2 shadeXY(float3 p){return (p.xz-p.y*float2(.53,.41)-float2(0,7))/18;}
float4 ShadowVS(Shape v):SV_POSITION{
    float3 p=model(v.p);
    float3 normal=v.n;
    if(_Family==1)p=gesture(v.p,v.rig,normal)+sourcePos;
    float z=saturate(.16+p.y*.032);
    #if !UNITY_REVERSED_Z
        z=1-z;
    #endif
    return float4(shadeXY(p),z,1);
}
float ShadowPS(float4 pos:SV_POSITION):SV_Target{
    #if UNITY_REVERSED_Z
        return pos.z;
    #else
        return 1-pos.z;
    #endif
}
float shadow(float3 p){
    float2 q=shadeXY(p);
    float2 uv=screenUV(float4(q,0,1));
    float lit=0;
    [unroll] for(int j=0;j<4;j++){
        float2 tap=float2(j%2,j/2)-.5;
        float test=tex2D(_ShadowSheet,uv+tap*.00081).r;
        lit+=saturate((test-.16-p.y*.032-.0014)*515);
    }
    return .25*lit*(1-smoothstep(.91,1,max(abs(q.x),abs(q.y))));
}

struct Brush{
    float4 pos:SV_POSITION;
    float3 wp:TEXCOORD0;
    float3 nn:TEXCOORD1;
    float4 pigment:TEXCOORD2;
    float3 lamps:TEXCOORD3;
    float depth:TEXCOORD4;
    float3 rest:TEXCOORD5;
};
Brush WorldVS(Shape v){
    Brush o;
    float3 nn=v.n;
    float3 p=model(v.p);
    if(_Family==1)p=gesture(v.p,v.rig,nn)+sourcePos;
    float gust=pulse(p);
    float drift=sin(p.x*1.7+p.z*1.4+T*2.5+p.y)+.38*sin(p.y*6-p.z*1.6+T*5.5);
    if(_Family==1){
        p.y+=.0085*sin(T*2.45)*saturate(p.y*.77);
        p.z+=.006*cos(T*2.45)*p.y;
    }
    if(v.attr.y<0){
        p.y+=gust*(.16+.27*cos(p.z*3)*cos(p.x*2)+.14);
        p.x-=gust*.36;
    }else{
        float w=v.attr.y*(.58+RAIN*.8);
        p+=w*float3(.076*drift-.26*gust,.025*drift+.11*gust,.04*drift+.151*gust);
    }
    float3 eye=_Eye;eye.y*=1-2*_Reflect;
    if(dot(nn,eye-p)<0)nn=-nn;
    float3 light=0;
    [loop] for(int j=0;j<_Count;j++){
        float3 vL=_Lamps[j].xyz-p;
        float d2=dot(vL,vL);
        float u=saturate(1-d2*_Lamps[j].w);
        float incidence=.28+.72*saturate(dot(nn,vL)*rsqrt(.001+d2));
        light+=_Hues[j].rgb*(u*u/(1+d2*1.27))*incidence;
    }
    o.wp=p;o.nn=nn;o.lamps=light;o.rest=v.p;
    o.pigment=float4(v.c.rgb,v.attr.x);
    o.pos=projectPoint(p);o.depth=o.pos.w;
    return o;
}
float2 ripples(float2 coord){
    float2 cell=floor(coord);
    float3 seed=tex2Dlod(_Grain,float4((cell+.5)/256,0,0)).rgb;
    float f=frac(T*(.95+seed.z)+seed.x*22);
    float2 q=frac(coord)-.5-(seed.xy-.5)*.32;
    float r=length(q);
    return q/max(.001,r)*cos(76*r-f*25)*(1-smoothstep(0,.10,abs(r-f*.34)))*(1-f)*step(seed.y,RAIN*.78);
}
float3 lacquer(float3 p,float3 c,float3 eyeDir,float gust,float2 uv,float water){
    float2 q=p.xz;
    float2 drops=ripples(q*2.6)+ripples(q*1.4+13);
    float n=paper(q*1.65+38);
    float2 d=tex2D(_Grain,q*float2(.13,.26)).rg-.5;
    float2 flow=tex2D(_Grain,q*float2(3.7,21)/256+float2(-.022,.01)*T).rg-.5;
    float wave=sin(length(q-sourcePos.xz)*12-AGE*103)*gust;
    float2 bend=lerp(d*.22+float2(0,n-.5)*.39,flow*1.8,water)+drops*.66+wave*.29;
    uv.y+=water*.075;
    float3 refl=tex2D(_Mirror,saturate(uv+bend*float2(.018,.043))).rgb;
    float lichen=paper(q*5.2+d*.48);
    float sheen=smoothstep(.402,.622,n+.10*RAIN+.12*d.x);
    float grazing=pow(1-saturate(eyeDir.y),2);
    // Separate dry raised stone from pools in the broken mortar.
    float edge=1-smoothstep(1.62,2.48,abs(p.x));
    float broken=smoothstep(.15,.55,lichen+.18*flow.x);
    float3 road=c*(.42+.37*broken-.34*sheen);
    road=lerp(road,road*float3(.58,.87,.58),smoothstep(.61,.88,lichen)*saturate(abs(p.x)-.98));
    road+=refl*(.041+.48*sheen)*(.35+grazing)*(.52+.48*broken);
    road*=.57+.43*edge;
    float3 canal=lerp(float3(.025,.13,.17),refl,.48+.35*grazing);
    canal+=float3(.31,.62,.67)*smoothstep(.29,.49,flow.y+.13*n)*.38;
    return lerp(road,canal,water)+float3(.12,.28,.34)*max(0,drops.y+wave*.48);
}
float4 WorldPS(Brush i):SV_Target{
    float3 p=i.wp;
    if(_Reflect>.5)clip(p.y+.015);
    float3 N=i.nn*rsqrt(.0001+dot(i.nn,i.nn)),V=normalize(_Eye-p),base=i.pigment.rgb;
    float3 key=normalize(float3(.53,1,.41));
    float value=dot(N,key);
    float occ=shadow(p);
    float silk=_Family==1?1:0;
    float upward=saturate(N.y);
    float3 moon=lerp(float3(.316,.412,.513),float3(.558,.732,.852),smoothstep(-.06,.23,value));
    moon+=(float3(.084,.094,.105)*smoothstep(.68,.87,value));
    moon*=1-occ*float3(.52,.46,.39);
    float3 rest=i.rest;
    float2 tc=float2(rest.x+rest.z*.77,rest.y+(rest.z*.72-rest.x*.43)*abs(N.y));
    float wash=paper(tc*3.8);
    float fiber=n2(tc*float2(32,138));
    float grain=(wash-.5)*.43+(fiber-.5)*.16;
    float3 ambient=lerp(moon,moon*.68+float3(.396,.417,.443),silk);
    float3 c=base*(ambient+grain*(1-.73*silk));
    if(_Family<.5){
        float timber=smoothstep(.014,.131,base.r-base.b);
        float2 rings=float2(tc.x*36+2*wash,tc.y*3.9);
        float grooves=paper(rings+wash*2);
        float stains=paper(tc*float2(7,1.65)+float2(0,12));
        float runoff=smoothstep(.31,.6,stains+fiber*.06);
        c*=.72+.33*runoff+timber*((grooves-.5)*.77-.19);
        c*=.74+.26*smoothstep(.02,.78,p.y);
    }
    c+=i.lamps*(base*.54+float3(.319,.246,.19))*(.91+.05*sin(T*8+p.x));
    float rim=smoothstep(.64,.92,1-abs(dot(N,V)))*saturate(value+.58);
    c+=float3(.275,.70,.84)*rim*(.121+.42*silk)*(1-.64*occ);
    float gloss=saturate(dot(reflect(-V,N),key));
    c+=float3(.09,.182,.228)*pow(gloss,24)*(1-occ);
    if(_Family==1){
        float weave=n2(tc*float2(172,320));
        float stitch=sin(tc.x*143+wash*5)*sin(tc.y*75+6*wash);
        float brocade=smoothstep(.58,.9,stitch);
        float border=smoothstep(.37,.9,base.r-base.b);
        c*=.96+.05*weave+.085*brocade;
        c+=float3(.29,.133,.056)*border*(.26+.49*gloss);
        c+=float3(.17,.26,.297)*smoothstep(.61,.95,value)*(.31+.46*rim);
        // Cool shoulder light and the bounce from the tea stall fall on opposite sides.
        float grazing=1-saturate(dot(V,N));
        float warm=saturate(dot(N,float3(-.87,.41,-.2)));
        c+=float3(.31,.124,.051)*warm*(.12+.72*grazing)*saturate(.8-rest.x);
        c+=float3(.10,.21,.24)*saturate(.3+N.x)*(.12+grazing*grazing);
        c+=float3(.008,.035,.038)*saturate(rest.y*.9);
    }
    float emit=i.pigment.w;
    float candle=.98+.035*sin(T*3.2+p.z+p.x)+.012*sin(T*9.2+p.y);
    float shade=lerp(.73+.28*wash,1,smoothstep(.62,1.55,emit));
    c=lerp(c,base*(.61+.38*emit)*candle*shade,saturate(emit*1.15));
    if(_Family==1&&rest.x>.523){
        float charge=smoothstep(0,.18,AGE)*(1-smoothstep(.5,1.03,AGE));
        float along=saturate((rest.x-.52)*1.027);
        float sweep=abs(along-frac(T*.213)*4+.5);
        float glint=exp(-sweep*16)+exp(-sweep*78);
        c+=float3(.36,.773,.818)*(glint+.61*charge);
    }
    float gust=pulse(p);
    if(_Family>1.5){
        c=lacquer(p,c,V,gust,i.pos.xy*_Lens.zw,_Family>2.5?1:0);
        float2 feet=p.xz-sourcePos.xz;
        c*=1-.62*exp2(-length2(feet*float2(1.8,3.65)));
    }
    float radius=length((p-sourcePos).xz);
    float aura=smoothstep(.0,.32,AGE)*(1-smoothstep(.65,1.65,AGE));
    c+=float3(.098,.362,.364)*(gust*(.056+.22*exp(-abs(p.y)*2))+
        exp(-radius*.92)*aura*(.25+rim*.27)+_Clock.w*.12);
    c=fog(c,p,i.depth);
    float mist=(1-smoothstep(0,1.43,p.y))*smoothstep(6,17,i.depth);
    c+=float3(.071,.128,.153)*mist*smoothstep(.28,.74,paper(p.xz*float2(.38,.72)+float2(.25*T,.06*T)));
    return float4(c,i.depth);
}
