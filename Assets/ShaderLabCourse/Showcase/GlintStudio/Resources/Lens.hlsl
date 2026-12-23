// Alpha carries the signed circle of confusion in full-resolution pixels.
float3 diffusePart(float3 c) { return c*min(1.,.73/max(peak(c),.0001)); }

float4 GatherPS(Screen i):SV_Target
{
    float4 center=_SceneTex.SampleLevel(sampler_SceneTex,i.uv,0);
    float radius=abs(center.a);
    if(radius<.8) return center;
    float2 inv=rcp(_Frame.xy);
    float3 sum=diffusePart(center.rgb);
    float weight=1.;
    // Golden-angle quadrature. Very bright fragments get their own disc in the next draw.
    float2 dir=polar(6.2831853*h12(floor(i.clipPos.xy)));
    [loop] for(int k=0;k<64;k++)
    {
        float dist=sqrt((k+.5)/64.)*radius;
        float4 s=_SceneTex.SampleLevel(sampler_SceneTex,i.uv+inv*dir*dist,0);
        float w=saturate(abs(s.a)-dist+1.)*saturate(1.-abs(center.a-s.a)/max(radius,.5));
        sum+=diffusePart(s.rgb)*w;
        weight+=w;
        dir=float2(-.73736888*dir.x-.67549029*dir.y,.67549029*dir.x-.73736888*dir.y);
    }
    return float4(sum/weight,center.a);
}

struct ApertureQuad
{
    float4 clipPos:SV_POSITION;
    float2 local:TEXCOORD0;
    nointerpolation float4 light:TEXCOORD1;
};

ApertureQuad ApertureVS(uint id:SV_VertexID, uint instanceID:SV_InstanceID)
{
    uint cols=((uint)_Frame.x+3u)/4u;
    uint2 tile=uint2(instanceID%cols,instanceID/cols)*4u;
    float4 mean=0.;
    float3 sum=0.;
    [unroll] for(uint j=0u;j<16u;j++)
    {
        uint2 pos=tile+uint2(j&3u,j>>2u);
        float4 s=_SceneTex.Load(int3(pos,0));
        float3 hot=s.rgb-diffusePart(s.rgb);
        float w=peak(hot);
        sum+=hot;
        mean+=w*float4(pos+.5,abs(s.a),1.);
    }
    mean.xyz/=max(mean.w,.0001);
    float radius=max(mean.z,1.4);
    float2 corner=float2(id==1u||id==4u||id==5u, id==2u||id==3u||id==5u)*2.-1.;
    ApertureQuad o;
    o.clipPos=clipUV((mean.xy+corner*(radius+1.8))/_Frame.xy);
    if(mean.w<.017 || mean.z<.9) o.clipPos=float4(-2.,-2.,.5,1.);
    o.local=corner*(radius+1.8)/radius;
    o.light=float4(sum/(3.141593*radius*radius),radius);
    return o;
}

float4 AperturePS(ApertureQuad i):SV_Target
{
    float d=length(i.local);
    float edge=.095+1.27/i.light.w;
    float disc=1.-smoothstep(1.-edge,1.+edge,d);
    float rim=1.+.24*smoothstep(.64,.99,d);
    return float4(i.light.rgb*rim*disc,0.);
}

float4 RefinePS(Screen i):SV_Target
{
    float4 center=_BlurTex.SampleLevel(sampler_BlurTex,i.uv,0);
    float2 texel=rcp(ceil(.5*_Frame.xy));
    float3 sum=0.;
    float weight=0.;
    [unroll] for(int j=-1;j<=1;j++)
    [unroll] for(int k=-1;k<=1;k++)
    {
        float4 s=_BlurTex.SampleLevel(sampler_BlurTex,i.uv+float2(k,j)*texel,0);
        float w=(k==0?2.:1.)*(j==0?2.:1.)*saturate(1.-abs(s.a-center.a)*.7);
        sum+=s.rgb*w;
        weight+=w;
    }
    return float4(lerp(center.rgb,sum/max(weight,.01),smoothstep(1.,6.,abs(center.a))*.76),center.a);
}

float3 expose(float3 x)
{
    x=max(0.,x);
    return saturate((x*(2.51*x+.03))/(x*(2.43*x+.59)+.14));
}

float4 GradePS(Screen i):SV_Target
{
    float4 sharp=_SceneTex.SampleLevel(sampler_SceneTex,i.uv,0);
    float blur=smoothstep(.65,2.9,abs(sharp.a));
    float2 p=i.uv-.5;
    float2 fringe=p*1.7/_Frame.xy;
    float3 soft;
    soft.r=_RefineTex.SampleLevel(sampler_RefineTex,i.uv-fringe,0).r;
    soft.g=_RefineTex.SampleLevel(sampler_RefineTex,i.uv,0).g;
    soft.b=_RefineTex.SampleLevel(sampler_RefineTex,i.uv+fringe,0).b;
    float3 rgb=lerp(sharp.rgb,soft,blur);
    float3 display=pow(expose(rgb*(1.06-.55*dot(p,p))),1./2.2);
    float grain=h12(floor(i.clipPos.xy/1.8))+h12(floor(i.clipPos.yx)+183.23)-1.;
    display=saturate(display+grain*.037);
    #if !defined(UNITY_COLORSPACE_GAMMA)
        display=GammaToLinearSpace(display);
    #endif
    return float4(display,1.);
}
