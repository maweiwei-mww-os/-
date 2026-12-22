#ifndef TRADE_WIND_VEIL
#define TRADE_WIND_VEIL
// The alpha channel of the main plate is range in metres. Only unoccluded
// sky contributes to rays, so a sail can split the shaft even over bright whitecaps.
sampler2D _Source;
float4 _Flare; // sun uv (camera plate), strength, moon
float4 _SampleStep;

float3 emitter(float2 uv)
{
    float4 c=tex2Dlod(_Source,float4(uv,0,0));
    float high=dot(c.rgb,float3(.29,.55,.16));
    // Diffuse limestone should not glow. A saturated emissive pigment can
    // bloom when one channel escapes the printable range, even at twilight.
    float peak=max(max(c.r,c.g),c.b);
    float charge=max(smoothstep(.855,1.21,high),smoothstep(1.03,1.48,peak));
    charge=max(charge,smoothstep(.57,1.06,peak)*_Dive.y);
    return max(0.,c.rgb-.17)*charge;
}
float4 sunVeil(Canvas i):SV_Target
{
    float2 uv=i.uv;
    float2 o=_SampleStep.xy*.33;
    float3 bright=(emitter(uv+o)+emitter(uv-o)+emitter(uv+float2(o.x,-o.y))+emitter(uv+float2(-o.x,o.y)))*.25;
    float shafts=0.;
    [branch] if(_Flare.z>.001)
    {
        float seed=rnd(floor(i.pos.xy));
        float2 ray=_Flare.xy-uv;
        float2 q=uv+ray*(seed/17.);
        [unroll] for(int j=0;j<16;j++)
        {
            float4 s=tex2Dlod(_Source,float4(q,0,0));
            shafts+=step(430.,s.a)*smoothstep(.695,1.03,dot(s.rgb,float3(.27,.58,.15)));
            q+=ray*(1./17.);
        }
        shafts*=_Flare.z*exp2(-length(ray*float2(1.6,1.))*2.95)/16.;
    }
    // Integrate the illuminated gaps below the deck. The depth stop keeps
    // the haze behind nearby masts and lets a shaft fall across an island.
    [branch] if(_CloudBand.y>0. && _Eye.y<_CloudBand.x && _Eye.y>0.)
    {
        float2 xy=uv*2.-1.;
        float3 ray=normalize(_Forward+xy.x*_Right+xy.y*_Up);
        float range=min(239.,abs(tex2Dlod(_Source,float4(uv,0,0)).a));
        if(ray.y>0.)range=min(range,(_CloudBand.x-_Eye.y)/max(.001,ray.y));
        float sunlight=0.;
        float seed=rnd(floor(i.pos.xy));
        [unroll] for(int k=0;k<12;k++)
        {
            float3 p=_Eye+ray*((k+seed)*range/12.);
            float open=1.-cloudOcclusion(p);
            sunlight+=open*open*smoothstep(-1.,4.,p.y);
        }
        float phase=pow(saturate(dot(ray,_Disk.xyz)),4.);
        shafts+=sunlight*(range/2868.)*(.085+.69*phase)*(1.-.72*_Squall.x);
    }
    // Finite shaft in world space. Clip the cone at the first visible surface,
    // and integrate a short interval around the closest approach of both rays.
    float strength=saturate(_Vista.x+.85*_Squall.x+.32*_Wind.w);
    [branch] if(strength>.025)
    {
        float2 p=uv*2.-1.;
        #if UNITY_UV_STARTS_AT_TOP
            p.y=-p.y;
        #endif
        float3 sight=normalize(_Forward+p.x*_Right+p.y*_Up);
        float depth=abs(tex2Dlod(_Source,float4(uv,0,0)).a);
        float3 origin=_Eye-float3(48,32.8,48);
        float sweep=.48*_Wind.x;
        float3 axis=normalize(float3(cos(sweep),-.185,sin(sweep)));
        float3 localRay=origin-axis*dot(origin,axis);
        float3 transverse=sight-axis*dot(sight,axis);
        float rayT=clamp(-dot(transverse,localRay)/max(.001,dot(transverse,transverse)),0.,depth);
        float3 nearPoint=origin+sight*rayT;
        float z=dot(axis,nearPoint);
        float radius=.93+.093*max(0.,z);
        float d=length(nearPoint-axis*z)/radius;
        float cone=(1.-smoothstep(.28,1.1,d))*smoothstep(1.,9.,z)*(1.-smoothstep(50.,137.,z));
        float lens=max(0.,min(-dot(origin,sight),depth));
        float lamp=exp2(-.67*length(origin+sight*lens));
        bright+=strength*float3(1.,.755,.28)*(cone*.82+lamp*3.4);
    }
    return float4(bright,shafts);
}
float4 blurVeil(Canvas i):SV_Target
{
    float2 stepUV=_SampleStep.xy;
    float4 sum=tex2D(_Source,i.uv)*.227027;
    sum+=(tex2D(_Source,i.uv+stepUV*1.384615)+tex2D(_Source,i.uv-stepUV*1.384615))*.316216;
    sum+=(tex2D(_Source,i.uv+stepUV*3.230769)+tex2D(_Source,i.uv-stepUV*3.230769))*.070270;
    return sum;
}
#endif
