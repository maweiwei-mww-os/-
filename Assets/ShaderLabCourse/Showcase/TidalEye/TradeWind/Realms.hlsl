#ifndef TRADEWIND_REALMS
#define TRADEWIND_REALMS

float3 valeSample(float2 uv,float mip)
{
    float3 c=tex2Dlod(_Landscape,float4(uv,0.,mip)).rgb;
    #if !defined(UNITY_COLORSPACE_GAMMA)
        c=LinearToSRGB(c);
    #endif
    return c;
}

#include "ValeWeather.hlsl"
#include "ForgeWeather.hlsl"

float3 realmLight(float2 screen,float2 tilt)
{
    float t=_CardView.z;
    float heat=.36*_Kindle;
    float aspect=max(.2,_CardView.x);
    float2 unit=screen/float2(aspect,1.);
    float2 gate=float2(1.77778,1.);
    float cover=min(1.,gate.x/aspect);
    float2 pan=float2(sin(t*.25+.83),cos(t*.21))*.006-.010*tilt;
    float push=.939-.024*heat-.027*_Passage-.013*sin(t*.31);
    float2 uv=.5+screen*.5*cover*push/gate+pan;
    // Prefilter the source painting at the lower resolution of the lens pass.
    float3 plate=valeSample(uv,1.65);
    float3 c;
    [branch] if(_Relic>4.5)
    {
        // Keep the paired page, title band and printed frames outside the lens.
        float2 sky=float2(.135+.72*uv.x,.30+.40*uv.y);
        sky+=.013*float2(sin(.5*t),cos(.31*t));
        sky.x=(sky.x+fmod(_Relic-5.,2.))*.5;
        if(_Relic<5.5)sky=float2(.061+.878*uv.x,.708+.255*uv.y)+.01*sin(t*.38);
        float drift=cloud(uv*float2(6.,4.)+float2(t*.24,.09*t));
        c=valeSample(sky,1.3)*(.74+.40*drift)+.084*drift;
    }
    else if(_Relic<1.5)c=VolcanicVale(uv,plate,screen,t,heat);
    else if(_Relic<2.5)c=MortalVale(uv,plate,screen,t,heat);
    else if(_Relic<3.5)c=ElvenVale(uv,plate,screen,t,heat);
    else c=DwarvenVale(uv,plate,screen,t,heat);

    float2 outside=max(abs(screen)-float2(.48,.78),0.);
    float penumbra=soft(length(outside)*3.2);
    float vignette=smoothstep(.16,1.55,dot(unit,unit));
    // Reduce saturation and compress bright lava, sun and snow as a group.
    // Keep shadow colours separated, even at the outer corners.
    c=max(0.,c);
    float peak=max(c.r,max(c.g,c.b));
    float luma=dot(c,float3(.213,.715,.072));
    float exposure=(_Relic>1.5 && _Relic<2.5)?.63:.79;
    c=lerp(luma.xxx,c,.69)*exposure/(1.+.98*peak);
    c*=1.-.48*vignette;
    c*=1.-.36*penumbra;
    c*=1.-.44*smoothstep(.74,1.02,abs(unit.y));
    c*=1.-.22*_Kindle-.23*saturate(_CardView.y-1.);
    return c+float3(.009,.011,.019);
}
#endif
