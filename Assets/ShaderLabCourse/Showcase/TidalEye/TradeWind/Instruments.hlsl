#ifndef TRADE_WIND_INSTRUMENTS
#define TRADE_WIND_INSTRUMENTS
#include "Chart.hlsl"

float4 _Meter; // sheet, gust refill, active gust, visibility

// In-flight gust lines and the live map are projected on the print itself.
float3 instruments(float3 c,float2 uv)
{
    float2 resolution=_Pixel.zw;
    float aspect=resolution.x/resolution.y;
    if(_Rescue.x>.5 && _Rescue.z>1.67)
        c=lerp(c,float3(.99,.11,.04),smoothstep(.3,.64,length(uv-.5))*.53*saturate((_Rescue.z-1.67)*1.62));
    if(_Meter.z>0.)
    {
        // Hand-inked speed lines at the edge of the page during a gust.
        float2 rel=(uv-.5)*float2(aspect,1.);
        float angle=floor(atan2(rel.y,rel.x)*84.);
        float streak=frac(rnd(float2(angle,22.))-_Wind.x*1.3);
        float radial=length(rel)/length(float2(aspect,1.));
        float stroke=smoothstep(.27,.46,radial)*smoothstep(.85,.96,streak);
        c=lerp(c,float3(1,.94,.74),_Meter.z*.6*stroke);
    }
    if(_Meter.w<.5) return c;
    c=lerp(c,chartInk,.59*_Compass.z);
    return SeaChart(c,uv,aspect);
}
#endif
