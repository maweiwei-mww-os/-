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

float3 realmLight(float2 screen,float2 px,float2 tilt)
{
    float t=_CardView.z;
    float heat=_Kindle;
    float aspect=max(.2,_CardView.x);
    float2 unit=screen/float2(aspect,1.);
    float2 gate=float2(1.77778,1.);
    float cover=min(1.,gate.x/aspect);
    float2 pan=float2(sin(t*.25+.83),cos(t*.21))*.009-.016*tilt;
    float push=.939-.024*heat-.027*_Passage-.013*sin(t*.31);
    float2 uv=.5+screen*.5*cover*push/gate+pan;
    // The diorama recedes behind the print. Level of detail also softens
    // the backdrop on close inspection without blurring the foil itself.
    float blur=.55+.55*saturate(_CardView.y-1.)+.81*_Passage;
    float3 plate=valeSample(uv,blur);
    float3 c;
    [branch] if(_Relic<1.5)c=VolcanicVale(uv,plate,screen,t,heat);
    else if(_Relic<2.5)c=MortalVale(uv,plate,screen,t,heat);
    else if(_Relic<3.5)c=ElvenVale(uv,plate,screen,t,heat);
    else c=DwarvenVale(uv,plate,screen,t,heat);

    float2 outside=max(abs(screen)-float2(.48,.78),0.);
    float penumbra=soft(length(outside)*3.2);
    float vignette=smoothstep(.36,1.81,dot(unit,unit));
    float exposure=(_Relic>1.5 && _Relic<2.5)?.77:.93;
    c*=exposure*(1.-.38*vignette)*(1.-.38*penumbra);
    c*=1.-.44*smoothstep(.82,1.02,abs(unit.y));
    c+=.014*(coin(px)-.5);
    return c;
}
#endif
