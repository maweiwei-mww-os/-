#ifndef TRADE_RIVER_WATER
#define TRADE_RIVER_WATER
float _Turn;
float4 _Strokes[12];
float3 _Blade;

// Short-crested wind waves in two crossing trains. The long ripples advect with
// the current. Return both height and slope so reflections meet the waterline.
float3 riverWaves(float2 p,float t,float d)
{
    float2 drift=p-float2(-.32,.83)*t;
    float gust=noise2(drift*.134);
    float2 front=float2(.764,.645);
    float amplitude=.044;
    float freq=2.2;
    float3 waves=0;
    [unroll]for(int j=0;j<8;j++)
    {
        float a=dot(drift,front)*freq+sqrt(9.81*freq)*t+.8*sin(dot(drift,front.yx)*freq*.27+t);
        float fade=1.-smoothstep(.29,1.28,freq*d*_Texel.y);
        float2 slope=front*(sin(a)*.71+.28*sin(2.*a))*amplitude*fade;
        waves+=float3(slope,amplitude/freq*(cos(a)*.71+.14*cos(2*a))*fade);
        drift+=slope*.52;
        front=mul(float2x2(.337,-.941,.941,.337),front);
        freq*=1.797;
        amplitude*=.792;
    }
    return waves*(.52+.92*gust);
}

float3 riverLight(float2 uv,float3 rd,float dist,float farDepth,float3 waves)
{
    float3 p=_RiverEye+rd*dist;
    float2 q=p.xz;
    float t=_Sailing.x;
    float2 delta=q-_Hull.xz;
    float2 aft=-_Sailing.zw,side=float2(-aft.y,aft.x);
    float tail=dot(delta,aft),beam=dot(delta,side);
    float track=tail*sign(_Sailing.y);
    float behind=max(track-1.,0.);
    float curve=beam-_Turn*min(behind*behind*.029,6.);
    float ch=abs(curve)-.268*(track+3.);
    float energy=saturate(abs(_Sailing.y)*.17);
    float wake=energy*smoothstep(-3.1,.74,track)*(1-smoothstep(2,20,track));
    float rings=exp(-abs(ch)*1.54)*wake;
    float path=length(float2(beam*1.3,tail*.33));
    float bow=exp(-13.*abs(path-.89))*energy;
    float2 flow=q-float2(-.11,.77)*t;
    float white=fbm(flow*float2(13,6)+.72*noise2(q*1.7));
    float2 n=waves.xy;
    n+=side*sign(curve)*rings*.129*sin(8.26*ch+2.8*white);
    n+=side*sign(beam)*bow*.083;
    float foam=(.34*rings+.095*wake*exp(-abs(curve))+.47*bow)*smoothstep(.445,.7,white);
    [branch]if(dot(delta,delta)<462.)
    {
        float2 hit=float2(abs(beam)-_Blade.x,tail+_Blade.z);
        float contact=saturate(.27-_Blade.y*5)*_Row.y;
        foam+=contact*(1.-smoothstep(.05,.42,length(hit)))*smoothstep(.21,.69,white);
        [unroll]for(int k=0;k<12;k++)
        {
            float age=t-_Strokes[k].z;
            float2 offset=q-_Strokes[k].xy-float2(-.07,.54)*age;
            float radius=length(offset);
            float rim=radius-age*.97-.074;
            float weight=_Strokes[k].w*saturate(1.-age*.72)*exp(-abs(rim)*5.5);
            n+=offset/(radius+.03)*weight*.145*sin(27*rim);
            foam+=weight*.26*smoothstep(.36,.73,white);
        }
    }
    float3 normal=normalize(float3(n.x,1,n.y));
    float3 reflectedRay=reflect(rd,normal);
    float2 warp=float2(dot(normal.xz,normalize(_Across.xz)),dot(normal.xz,normalize(_Ahead.xz)));
    float2 shift=warp*float2(.32,.83)*saturate(38/dist);
    shift.y=clamp(shift.y,rd.y*.76,-rd.y*.68);
    float4 mirror=tex2Dlod(_Reflection,float4(saturate(uv+shift),0,0));
    float3 reflected=mirror.rgb;
    if(mirror.a>dist+2000. && dist>66.)
        reflected=tex2Dlod(_Reflection,float4(uv,0,0)).rgb;
    float f=pow(1.-saturate(dot(-rd,normal)),4.4);
    float lit=sunlit(p,float3(0,1,0))*patchSun(p);
    float mud=noise2(flow*.053);
    float3 river=lerp(float3(.164,.215,.197),float3(.345,.344,.261),mud);
    river*=.85+.4*lit+.084*noise2(flow*.7);
    float3 col=lerp(river,reflected*float3(.94,.967,.986),.112+.807*f);
    col+=float3(.53,.583,.613)*smoothstep(.47,.94,reflectedRay.y)*.23;
    col+=pow(saturate(dot(reflectedRay,_Sun)),672.)*2.*lit*float3(1.,.9,.74);
    float banks=1-smoothstep(.05,1.75,farDepth-dist);
    float tide=smoothstep(.665,.83,white)*smoothstep(.69,.82,noise2(flow*float2(3.4,.51)));
    col=lerp(col,float3(.776,.795,.814),saturate(foam+.36*banks*white+.48*tide));
    col*=1.-.54*exp(-2.34*max(0.,path-.82));
    return mist(col,p,_RiverEye,dist*.51);
}

// Compare nearby depths at two radii. This darkens sheltered cracks where
// loose blocks meet the hillside while rejecting distant silhouettes.
float shelter(float2 uv,float depth)
{
    float f=0;
    [unroll]for(int j=0;j<10;j++)
    {
        float angle=j*2.39996;
        float r=1.44+.128*j*j;
        float2 offset=_Texel.xy*float2(cos(angle),sin(angle))*r;
        float rel=(depth-tex2Dlod(_Bank,float4(uv+offset,0,0)).a)/max(depth,.1);
        f+=smoothstep(.00052*r,.003*r,rel)*(1.-smoothstep(.018,.103,rel));
    }
    return 1.-min(.29,.063*f)*(1-.7*smoothstep(92.,430.,depth));
}
float4 riverPrint(Film i):SV_Target
{
    float2 uv=i.uv;
    float3 rd=lineOfSight(uv);
    float4 plate=tex2D(_Bank,uv);
    float dist=_RiverEye.y/max(1e-5,-rd.y);
    float3 col=plate.rgb;
    if(plate.a<1100)col*=shelter(uv,plate.a);
    [branch] if(dist<plate.a+.48 && dist<2400)
    {
        float3 waves=riverWaves(_RiverEye.xz+rd.xz*dist,_Sailing.x,dist);
        dist*=1.-waves.z/_RiverEye.y;
        if(dist<plate.a)col=riverLight(uv,rd,dist,plate.a,waves);
    }
    float2 edge=(uv-.5)*float2(1,.86);
    col*=1.-.17*dot(edge,edge);
    col=max(0,(col-.185)*1.107+.165);
    col=lerp(col,.768+.232*(1-exp(-max(col-.768,0)*4.31)),step(.768,col));
    float tone=luminance(col);
    col=lerp(tone.xxx,col,.89);
    col+=float3(.006,.008,.011)*saturate(1-2*tone);
    col+=(samples(i.pos.xy).g-.5)*.012;
    return float4(saturate(col),1);
}
#endif
