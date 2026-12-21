#ifndef TRADE_RIVER_WATER
#define TRADE_RIVER_WATER
// Planar reflection offsets from capillary wave slopes in world space.
// Fade reflection offsets at grazing angles to avoid sampling above the bank.
float _Turn;
float3 riverLight(float2 uv,float3 rd,float dist,float farDepth)
{
    float3 p=_RiverEye+rd*dist;
    float2 q=p.xz;
    float t=_Sailing.x;
    float breeze=.62+.45*noise2(q*.071+t*.11);
    float2 a=samples(q*float2(1.54,4.5)+t*float2(.7,1.2)).xy-.5;
    float2 b=samples(q*float2(3.1,11.2)-t*float2(1.37,2.1)).zw-.5;
    float2 drift=lerp(a+.52*b,0,smoothstep(16,108,dist));
    float2 ripples=(samples(q*float2(.51,1.66)+t*float2(.138,.77)).zw-.5)*1.16+drift;
    ripples+=float2(.25,.38)*sin(q.x*.83+q.y*3.4+t*1.4+2*noise2(q*.4));
    float2 delta=q-_Hull.xz;
    float2 aft=-_Sailing.zw,side=float2(-aft.y,aft.x);
    float tail=dot(delta,aft),beam=dot(delta,side);
    float track=tail*sign(_Sailing.y);
    float behind=max(track-1.,0.);
    float curve=beam-_Turn*min(behind*behind*.014,6.);
    float ch=abs(curve)-.241*(track+3.8);
    float energy=saturate(abs(_Sailing.y)*.137);
    float wake=energy*smoothstep(-4.,2.,track)*(1-smoothstep(3,35,track));
    float rings=exp(-abs(ch)*.67)*wake;
    float path=length(float2(beam,tail*.32));
    float turbulence=exp(-.77*abs(curve))*wake;
    float white=fbm(q*12+t*float2(.18,.7));
    float foam=(.72*rings+.61*turbulence)*smoothstep(.44,.73,white);
    float2 n=ripples*breeze*.069;
    n+=side*sign(beam)*rings*.18*sin(5.8*ch-3*t+1.4*white);
    n+=delta*.015*sin(path*8-t*2)*exp(-abs(path-1.1)*2.35);
    float3 normal=normalize(float3(n.x,1,n.y));
    float2 warp=float2(dot(normal.xz,normalize(_Across.xz)),dot(normal.xz,normalize(_Ahead.xz)));
    float2 shift=warp*float2(.186,.64)*saturate(51/dist);
    shift.y=clamp(shift.y,rd.y*.36,-rd.y*.36);
    float4 mirror=tex2Dlod(_Reflection,float4(saturate(uv+shift),0,0));
    float3 reflected=mirror.rgb;
    if(mirror.a>dist+2000. && dist>55.)
        reflected=tex2Dlod(_Reflection,float4(uv,0,0)).rgb;
    float f=pow(1.-saturate(dot(-rd,normal)),4.);
    float lit=sunlit(p,float3(0,1,0));
    float3 river=lerp(float3(.047,.119,.118),float3(.125,.254,.212),lit);
    float3 col=lerp(river,reflected*float3(.86,.944,.973),.245+.72*f);
    float sun=pow(saturate(dot(reflect(rd,normal),_Sun)),925.);
    col+=float3(1.,.86,.59)*sun*4.*lit;
    float banks=1-smoothstep(.02,2.35,farDepth-dist);
    col+=float3(.53,.6,.58)*(.87*foam+.26*banks*white);
    col*=1.-.59*exp(-1.55*max(0.,path-.9));
    return mist(col,p,_RiverEye,dist*.36);
}

// Single scattering in the actual shadow of the valley, restricted to the
// lowest air layer. Phase and screen grain stay stable when the ship stops.
float3 airColumn(float3 rd,float d,float jitter)
{
    float extent=min(d,690.);
    float3 stepRay=rd*(extent/14.);
    float light=0;
    float3 p=_RiverEye+jitter*stepRay;
    [unroll]for(int j=0;j<14;j++)
    {
        float3 v=mul(_HighSun,float4(p,1)).xyz;
        float lit=shadeAt(_MountainDepth,v,sunUV(v),.000082);
        light+=lit*exp(-.008*max(0.,p.y));
        p+=stepRay;
    }
    float phase=pow(saturate(dot(_Sun,rd)),6);
    return float3(1.,.827,.503)*light*(extent/9800.)*(.018+.236*phase);
}
float4 riverPrint(Film i):SV_Target
{
    float2 uv=i.uv;
    float3 rd=lineOfSight(uv);
    float4 plate=tex2D(_Bank,uv);
    float dist=_RiverEye.y/max(1e-5,-rd.y);
    float3 col=plate.rgb;
    if(dist<plate.a && dist<2400)col=riverLight(uv,rd,dist,plate.a);
    float random=samples(i.pos.xy).g;
    col+=airColumn(rd,min(plate.a,dist),random);
    // Retain soft rolloff in the sun and aged ivory whites in the canvas.
    float2 edge=(uv-.5)*float2(1,.86);
    float vignette=1.-.43*dot(edge,edge);
    col*=vignette;
    col=max(0,(col-.19)*1.108+.181);
    col=lerp(col,.739+.261*(1-exp(-max(col-.739,0)*3.83)),step(.739,col));
    float tone=dot(col,float3(.22,.66,.12));
    col=lerp(tone.xxx,col,.93);
    col+=float3(.014,.026,.034)*saturate(1-2*tone);
    col+=(random-.5)*.012;
    return float4(saturate(col),1);
}
#endif
