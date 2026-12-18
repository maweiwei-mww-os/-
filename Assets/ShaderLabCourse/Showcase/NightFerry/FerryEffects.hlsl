struct VFX {float4 pos:SV_POSITION;float4 paint:COLOR0;float3 param:TEXCOORD0;};
// Each bristle leaves the tip at a different speed. The stroke breaks as rain crosses it.
float3 stroke(float u,float k,float offset,float seed){
    float3 n=0;
    float3 tip=sourcePos+gesture(float3(1.49,.41,-.39),float4(1,1,1,0),n);
    float a=max(0,AGE-.19);
    float lead=saturate(a*.77);
    float t=u*(lead*(2-lead));
    float ride=max(0,a-.61);
    float drift=seed-.5;
    float3 p;
    if(k<12){
        float reach=t*(.93+.11*seed);
        // Short rising cut. Momentum carries the outer fibres further than the root.
        float x=1.36*sin(4.68*reach)-1.22*reach+.11*offset*reach;
        p=tip+float3(x,reach*(1.12+.91*sin(reach*3.31)+.16*offset),reach*reach*6.3+.42*reach);
        p+=ride*float3(-.67,.32,6.46);
    }else{
        // Moisture drawn off the stone in a thin wake running up the bridge.
        float z=12*t+ride*5;
        float h=.65*sin(PI*saturate((z-5)/7));
        p=float3(.55+sin(t*6.84)*1.21+.082*offset,.068+h+.28*t+.13*sin(8*t)+t*.051*offset,z);
    }
    float ripple=sin(t*16.0-AGE*4.7+seed)*.041+sin(t*9.7+seed*12)*.064;
    p.xy+=float2(ripple,drift*.12)*smoothstep(.0,.31,t);
    return p;
}
VFX ArcVS(float3 id:POSITION,float2 uv:TEXCOORD0){
    VFX o;
    float k=id.x;
    float group=k<12?k-5:k-16;
    float head=smoothstep(.17,.43,AGE);
    float tail=smoothstep(.51,1.94,AGE);
    float u=lerp(tail,1,uv.x);
    float thick=group==0?1:(.041+.118*id.y);
    float3 p=stroke(u,k,group,id.z);
    float3 tangent=stroke(u+.002,k,group,id.z)-p;
    float3 side=cross(tangent,p-_Eye);
    float taper=pow(saturate(4*uv.x*(1-uv.x)),.58);
    float width=(.071+.125*uv.x)*thick*head*(1-.63*tail)*taper;
    if(k>=12)width*=.57;
    p+=side*rsqrt(dot(side,side)+.00000001)*uv.y*width;
    o.pos=projectPoint(p);
    float3 col=abs(group)>4?float3(.864,.528,.224):float3(.258,.694,.674);
    float fade=head*(1-smoothstep(.76,1.94,AGE))*(.53+.42*uv.x);
    o.paint=float4(col,fade*(.57+.35*thick));
    o.param=float3(uv,k);
    return o;
}
float4 ArcPS(VFX i):SV_Target{
    float2 u=i.param.xy;
    float r=u.y+.053*sin(u.x*15+AGE*8);
    float stripe=n2(float2(u.x*6-AGE*6,r*19+i.param.z));
    float ink=paper(float2(u.x*10-AGE*7,r*3.1+i.param.z));
    float core=1-smoothstep(.018,.18,abs(r));
    float a=saturate(1-abs(r)*1.06)*smoothstep(.24,.64,.58*ink+.42*stripe);
    return float4(i.paint.rgb+core*float3(.79,.835,.696),a*i.paint.a);
}

VFX AirVS(float3 id:POSITION,float2 uv:TEXCOORD0){
    VFX o;
    float2 q=float2(uv.x*2-1,uv.y);
    float k=id.x,b=id.y,c=id.z,s=h1(k+43);
    float3 p,r=_Right,v=_Up;
    float kind=0;
    float4 col;
    if(k<58){
        float cycle=frac(b+T*(.055+.051*c));
        p=float3((s-.42)*12-cycle*2,7*(1-cycle),c*18-3.8);
        float wind=pulse(p);
        p+=float3(.62*sin(cycle*10+k)-wind*1.56,wind*1.13,.63*cos(b*7+T)+wind*.63);
        float turn=k+T*(1+s)+wind*2;
        r=(_Right*cos(turn)+_Up*sin(turn))*(.031+.064*s);
        v=(_Right*-sin(turn)+_Up*cos(turn))*(.021+.043*c)*cos(turn*2);
        kind=1;
        col=float4(lerp(float3(.21,.043,.034),float3(.57,.196,.075),s),smoothstep(0,.06,cycle)*(1-smoothstep(.85,1,cycle))*.81);
    }else if(k<112){
        p=float3((s-.5)*14+sin(T*.5+k),frac(b+T*.053)*4+.24,c*19-3);
        r*=.015+s*.038;v*=.015+s*.038;
        col=float4(1.7,1.04,.34,.16+.16*sin(T*1.7+id.x));
    }else if(k<580){
        float a=saturate((AGE-.22-b*.52)*(.61+s*.29));
        float angle=c*TAU_F+1.6*a;
        float rad=.23+(1-pow(1-a,3))*(.98+s*1.43);
        p=float3(.46+rad*cos(angle),.53+sin(a*3)*(2.28*b+.41),rad*sin(angle)+a*10);
        float scale=(.005+.022*b*b)*(.43+.66*s);
        r*=scale;v*=scale*(1+.83*s);
        col=float4(lerp(float3(.674,1.16,1.13),float3(1.47,.93,.41),step(.77,h1(k+7))),sin(a*PI)*(.53+.4*sin(k+T*7)));
        col.a*=1-smoothstep(3.1,4.35,AGE);
    }else{
        float cycle=frac(c+T*(.82+.35*b));
        p=float3((b-.5)*21-cycle*1.28,10*(1-cycle),s*21-5.9);
        r*=.0034;
        v=float3(.13,1,0)*(.076+.065*c);
        col=float4(.71,.90,1,(.11+.27*c)*RAIN);
        kind=2;
    }
    p+=q.x*r+q.y*v;
    o.pos=projectPoint(p);
    col.a*=smoothstep(.54,2.2,o.pos.w);
    o.paint=col;o.param=float3(q,kind);
    return o;
}
float4 AirPS(VFX i):SV_Target{
    float2 q=i.param.xy;
    float a=saturate(1-dot(q,q));
    if(i.param.z==1){
        float angle=atan2(q.y,q.x);
        a=1-smoothstep(.62,.74,length(q)+.21*sin(5*angle));
    }else if(i.param.z<.5)a=a*a*a;
    return float4(i.paint.rgb,saturate(i.paint.a*a));
}

float4 BrightPS(Flat i):SV_Target{
    float3 c=0;
    [unroll] for(int j=0;j<4;j++){
        float2 uv=i.uv+(float2(j%2,j/2)-.5)*2*_Lens.zw;
        float3 s=tex2D(_Page,uv).rgb;
        c+=s*smoothstep(.71,1.36,max(s.r,max(s.g,s.b)));
    }
    return float4(c*.25,1);
}
float4 blurBloom(float2 uv,float2 dir){
    float3 c=tex2D(_Filter,uv).rgb*.19;
    [unroll] for(int j=1;j<=6;j++){
        float w=.188*exp2(-.15*j*j);
        c+=w*(tex2D(_Filter,uv+dir*j).rgb+tex2D(_Filter,uv-dir*j).rgb);
    }
    return float4(c,1);
}
float4 BlurX(Flat i):SV_Target{return blurBloom(i.uv,float2(2.35*_Lens.w/_Lens.y,0)*4);}
float4 BlurY(Flat i):SV_Target{return blurBloom(i.uv,float2(0,2.35*_Lens.w)*4);}
float contact(float a,float b,float distance){
    float delta=max(a-b,0);
    return smoothstep(.014,.14,delta)*(1-smoothstep(.18,.73,delta))*saturate(.022*distance/max(delta,.01));
}
// Paired samples discriminate corners from surfaces receding at a constant slope.
float recess(float2 uv,float2 offset,float z){
    float l=tex2D(_Page,uv-offset).w,r=tex2D(_Page,uv+offset).w;
    float facing=saturate((z*2-l-r)*24);
    return facing*(contact(z,l,z)+contact(z,r,z));
}
float4 FinishPS(Flat i):SV_Target{
    float2 uv=i.uv;
    float4 m=tex2D(_Page,uv);
    float2 dx=float2(_Lens.z,0),dy=float2(0,_Lens.w);
    float4 a=tex2D(_Page,uv-dx),b=tex2D(_Page,uv+dx),d=tex2D(_Page,uv-dy),e=tex2D(_Page,uv+dy);
    float z=min(min(a.w,b.w),min(d.w,e.w));
    float lineart=smoothstep(.02,.09,(m.w-z)/max(.1,z))*(1-smoothstep(8,28,z));
    // A small directional resolve keeps the tapered strands smooth without blurring silk.
    float3 weights=float3(.22,.65,.13);
    float2 edge=float2(dot(b.rgb-a.rgb,weights),dot(e.rgb-d.rgb,weights));
    float flatness=max(abs(edge.x),abs(edge.y));
    float2 tangent=float2(-edge.y,edge.x)*rsqrt(.0004+dot(edge,edge))*_Lens.zw;
    float3 aligned=.5*(tex2D(_Page,uv+tangent*.72).rgb+tex2D(_Page,uv-tangent*.72).rgb);
    float3 c=lerp(m.rgb,(a+b+d+e).rgb*.25,.24);
    c=lerp(c,aligned,.54*smoothstep(.062,.32,flatness));
    float occlusion=recess(uv,dx*5,m.w)+recess(uv,dy*5,m.w)+
        recess(uv,(dx+dy)*10,m.w)+recess(uv,(dx-dy)*10,m.w);
    c*=(1-.176*lineart)*(1-.127*min(2.7,occlusion));
    // Moonlit banks of mist across the road. Three depths are enough for parallax.
    float2 lens=uv*2-1;
    #if UNITY_UV_STARTS_AT_TOP
        lens.y=-lens.y;
    #endif
    float3 r=_Forward+_Lens.x*(_Right*lens.x*_Lens.y+_Up*lens.y);
    float veil=0;
    [unroll]for(int s=0;s<3;s++){
        float depth=8+s*4.7;
        float3 w=_Eye+depth*r;
        float2 pos=w.xy*float2(.45,1.33)+float2(T*.129,53*s);
        float wave=smoothstep(.34,.76,.68*n2(pos)+.32*n2(pos*2.1+T*.082));
        veil+=wave*saturate((m.w-depth)*.7)*exp2(-abs(w.y-.83)*.92);
    }
    c+=veil*float3(.039,.068,.08)*(.53+RAIN);
    // Shafts in the humid air, constrained by the roof shadows and view depth.
    float shaft=0;
    [unroll]for(int j=0;j<7;j++){
        float z=3.5+j*2.3;
        float3 p=_Eye+r*z;
        float2 key=p.xz-float2(.53,.41)*p.y;
        float4 ray=float4(shadeXY(p),0,1);
        float test=tex2D(_ShadowSheet,screenUV(ray)).r;
        float open=1-smoothstep(.003,.012,test-.16-.032*p.y);
        float lit=smoothstep(.36,.68,n2(key*float2(.61,.28)+float2(.064*T,0)));
        float inAir=saturate(p.y*.74)*saturate((m.w-z)*.5);
        shaft+=open*inAir*lit*saturate(1-abs(key.x+.82)*.23);
    }
    c+=float3(.0065,.0136,.0158)*shaft*(.64+.68*RAIN);
    float3 halo=tex2D(_Veil,uv+float2(.006,0)).rgb;
    float edgeLight=saturate((max(b.w,e.w)-m.w)*1.5)*smoothstep(4,5.3,m.w)*(1-smoothstep(7.6,10,m.w));
    c+=float3(.061,.117,.142)*edgeLight;
    float3 bloom=tex2D(_Veil,uv).rgb;
    c+=bloom*.38+float3(.07,.114,.139)*sqrt((bloom+halo)*.5);
    c+=_Clock.w*float3(.009,.017,.021);
    float2 q=uv*2-1;
    c*=1-.138*smoothstep(.24,1.92,dot(q,q));
    // Lift diffuse night values separately from speculars and lantern paper.
    c=max(0,c*.92);
    float grey=dot(c,weights);
    float diffuse=1-smoothstep(.20,.62,max(c.r,max(c.g,c.b)));
    float lift=1+diffuse*.91/(1+4.7*grey);
    c=lerp(c,grey.xxx,.151+.082*diffuse)*lift;
    c+=float3(.024,.043,.059)*exp2(-6.9*grey);
    c*=lerp(1,float3(.956,1.043,1.014),diffuse);
    float3 hot=max(0,c-.78);
    c=min(c,.78)+hot/(1+hot*3.8);
    c+=(tex2D(_Grain,uv/(_Lens.zw*256)).r-.5)*.021;
    #ifndef UNITY_COLORSPACE_GAMMA
        if(_Photo<.5)c=pow(max(0,c),2.2);
    #endif
    return float4(c,1);
}
