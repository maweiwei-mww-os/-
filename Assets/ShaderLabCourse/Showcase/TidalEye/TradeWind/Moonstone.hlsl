#ifndef WIND_MOONSTONE
#define WIND_MOONSTONE

// Static, periodic relief baked once on the GPU. R/G are tangential slopes,
// B is the height of the stratum, A the distance to its fracture network.
float lattice(float2 p,float size)
{
    float2 cell=floor(p*size);
    float2 w=frac(p*size); w=w*w*(3.-2.*w);
    float4 corners=frac((cell.xyxy+float4(0.,0.,1.,1.))/size)*size;
    float2 low=round(corners.xy), high=round(corners.zw);
    return lerp(lerp(rnd(low),rnd(float2(high.x,low.y)),w.x),
                lerp(rnd(float2(low.x,high.y)),rnd(high),w.x),w.y);
}
float seam(float2 p)
{
    float2 cell=floor(p*14.);
    float2 local=frac(p*14.);
    float first=4.,second=4.;
    [unroll] for(int y=-1;y<=1;y++)
    [unroll] for(int x=-1;x<=1;x++)
    {
        float2 delta=float2(x,y);
        float2 k=round(frac((cell+delta)/14.)*14.);
        float2 v=delta-local+.13+.74*float2(rnd(k+29.),rnd(k+53.));
        float dist=dot(v,v);
        second=min(max(first,dist),second);first=min(first,dist);
    }
    return sqrt(second)-sqrt(first);
}
float4 bedrock(Canvas i):SV_Target
{
    float2 p=i.uv;
    float f=lattice(p,7.), crag=lattice(p,19.), facets=lattice(p,49.);
    float2 warp=.043*float2(f,crag)+.008*float2(facets,lattice(p,73.));
    float2 q=p+warp;
    float crack=seam(q);
    float coarse=.48*f+.30*crag+.22*facets;
    float fissure=smoothstep(.001,.071,crack);
    float detail=.39*lattice(q,91.)+.28*lattice(p,167.)+.21*lattice(q,326.)+.12*lattice(p,511.);
    float h=.59*coarse+.28*detail+.13*fissure;
    float2 slope=float2(ddx(h),ddy(h));
    #if UNITY_UV_STARTS_AT_TOP
        slope.y=-slope.y;
    #endif
    return float4(.5+clamp(slope*4.,-.5,.5),h,saturate(crack*2.8));
}

// The sky uses the same two inks and warm paper as the port. Cloud banks
// drift independently above the ridge, with a broken rim on the sunward side.
float3 stormCutout(float3 sky,float2 p,float rim,float dusk,float seed)
{
    float2 warp=float2(.14,-.083)*noise2(p*3.71+seed);
    float field=billow(p+warp+seed);
    float bevel=noise2(p*float2(6.2,16.4)+seed);
    float lineWidth=max(.002,fwidth(field)*.68);
    float bank=smoothstep(.453-lineWidth,.453+lineWidth,field);
    float core=smoothstep(.51,.53,field+.026*bevel);
    float underside=smoothstep(.58,.596,field+bevel*.023);
    float3 pearl=lerp(float3(1.29,1.03,.59),float3(.81,.68,.56),dusk);
    float3 body=lerp(float3(.59,.69,.69),float3(.31,.31,.49),dusk);
    float3 darkCloud=lerp(float3(.232,.353,.47),float3(.119,.139,.276),dusk);
    float3 cloud=lerp(pearl,body,core);
    cloud=lerp(cloud,darkCloud,underside*(1.-rim*.54));
    float seamInk=1.-smoothstep(.0,lineWidth*1.57,abs(field-.453));
    return lerp(lerp(sky,cloud,bank),float3(.079,.134,.23),.43*seamInk);
}
float4 dawn(Canvas i):SV_Target
{
    float2 w=2.*i.uv-1.;
    float3 ray=normalize(_Forward+w.x*_Right+w.y*_Up);
    float t=_Wind.x, deep=duskFactor();
    float3 horizon=lerp(float3(1.1,.691,.334),float3(.817,.368,.282),deep);
    float3 zenith=lerp(float3(.037,.222,.368),float3(.054,.082,.226),deep);
    float light=pow(saturate(dot(ray,_Disk.xyz)),12.);
    float high=smoothstep(.026,.57,ray.y);
    float3 sky=lerp(horizon,zenith,high);
    float2 q=ray.xz/(.35+max(0.,ray.y));
    float2 flow=float2(.013,-.0039)*t;
    if(_CloudBand.y<=0.)sky=stormCutout(sky,q*float2(1.31,2.15)+flow,light,deep,6.7);
    sky=lerp(sky,horizon,.55*(1.-smoothstep(.046,.197,ray.y)));
    sky+=float3(.64,.29,.083)*light*(1.-.69*deep);
    // Perspective wisps break up the broad areas of warm sky.
    float strokes=noise2(q*float2(6.,26.)+flow*3.);
    float plume=smoothstep(.62,.79,strokes)*smoothstep(.28,.62,noise2(q*3.+flow));
    sky+=float3(.28,.219,.164)*plume*(1.-deep*.71);
    if(_CloudBand.y>0.)sky=cloudOver(sky,i.uv);
    [branch] if(ray.y<.34)
    {
        float2 coast=normalize(ray.xz+float2(.0001,0.));
        [unroll] for(int k=0;k<3;k++)
        {
            float2 at=coast*(4.4+2.24*k)+_Eye.xz*(.0014+.0008*k)+k*41.;
            float shape=noise2(at)*.52+noise2(at*2.73)*.35+noise2(at*7.5)*.13;
            float grove=noise2(at*19.)*.61+noise2(at*49.)*.39;
            float crest=.041-.044*k+.24*shape+.025*grove-_Eye.y*(.00082+.00022*k);
            float ridge=crest-ray.y;
            float shade=noise2(at*3.+ray.y*float2(21.,12.));
            float3 ink=lerp(float3(.298,.461,.49),float3(.039,.153,.191),k*.46);
            ink=lerp(ink,float3(.122,.092,.216),deep*.54);
            ink+=float3(.198,.126,.048)*light*(1.-.28*k);
            ink+=float3(.107,.106,.058)*smoothstep(.53,.566,shade+.079*shape)*(1.-smoothstep(.01,.083,ridge));
            sky=lerp(sky,ink,smoothstep(-.001,.001,ridge));
            sky=lerp(sky,ink*.49,.57*(1.-smoothstep(0.,.0019,abs(ridge))));
        }
    }
    sky=lerp(sky,float3(.042,.107,.174),1.-smoothstep(-.36,.003,ray.y));
    return float4(lerp(sky,float3(.46,.123,.083),_Rush.z*.83),490.);
}
#endif
