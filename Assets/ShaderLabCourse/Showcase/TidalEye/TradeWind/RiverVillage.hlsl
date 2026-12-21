#ifndef TRADEWIND_MEADOW_MILL
#define TRADEWIND_MEADOW_MILL

// Distances are in metres. Each timber and roof face has its own grain
// direction, carried by UV0 even on the turning wheel.
float3 villageSurface(float3 p,inout float3 n,float4 color,float2 uv,float3 viewDir,inout float spec)
{
    float3 albedo=color.rgb;
    float kind=color.a;
    if(kind<.15)
    {
        float patch=fbm(p.xz*.68+p.y*.38);
        float chalk=tex2D(_Schist,uv*.27).r;
        float tide=1.-smoothstep(.85,3.8,p.y-.43*patch);
        float rain=noise3(p*float3(3.18,.31,3.28));
        float grain=tex2D(_Masonry,uv*.72).r;
        albedo*=.521+.211*patch+.29*chalk+.226*grain+.114*rain;
        albedo*=lerp(1.,float3(.61,.69,.55),saturate((.33+rain)*tide));
        n=riverDetail(p,n,uv,(tex2D(_SchistN,uv*.59).rg-.5)*.138);
    }
    else if(kind<.29)
    {
        float3 grain=tex2D(_Oak,uv.yx*float2(.61,.315)).rgb;
        albedo*=.4+1.32*grain;
        albedo*=.49+.51*smoothstep(.0,.53,p.y);
        spec=.055;
    }
    else if(kind<.4)
    {
        float2 q=uv*float2(3.95,3.1);
        q.x+=floor(q.y)*.5;
        float2 f=frac(q);
        float fade=1.-smoothstep(.37,1.18,length(fwidth(uv))*3.);
        float seam=smoothstep(.00,.119,min(f.x,1.-f.x))*smoothstep(.0,.108,f.y);
        float variation=noise2(floor(q)+.1);
        albedo*=lerp(.92,(.67+.49*variation)*(.57+.53*seam)*(.79+.31*f.y),fade);
        n=riverDetail(p,n,uv,float2((f.x-.5)*.51,.26*(1.-seam))*fade);
    }
    else if(kind<.55)
    {
        float2 q=uv*.29;
        albedo*=.27+1.39*tex2D(_Masonry,q).rgb;
        n=riverDetail(p,n,q,(tex2D(_MasonryN,q).xy-.5)*1.34);
        albedo*=.55+.45*smoothstep(.05,.98,p.y);
    }
    else if(kind<.68)
    {
        float3 reflected=reflect(-viewDir,n);
        float sun=pow(saturate(dot(reflected,_Sun)),31.);
        float2 farUV=reflected.xz*2.76+float2(4.1*reflected.y,0.);
        float trees=fbm(farUV*1.6+p.y*.028);
        float skyline=smoothstep(.038,.17,reflected.y+.47*(trees-.43));
        float curtain=smoothstep(.22,.54,noise3(p*float3(3.7,.47,3.5)));
        float3 house=albedo+float3(.153,.107,.063)*curtain;
        float3 outside=lerp(float3(.107,.167,.102),float3(.49,.678,.81),skyline);
        albedo=lerp(house,outside,saturate(.21+reflected.y*.77+.13*trees));
        albedo+=sun*.42;
        spec=.28;
    }
    else if(kind<.78)spec=.34;
    else if(kind<.88)albedo*=.59+tex2D(_Wool,uv).rgb*.91;
    return albedo;
}
#endif
