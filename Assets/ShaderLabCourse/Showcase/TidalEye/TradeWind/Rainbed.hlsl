#ifndef SUN_RAINBED
#define SUN_RAINBED
// Shared world coordinates for the surface, the splash pass and the reflected image.
sampler2D _Relief;
float4 _Touchdown;
float valleyAxis(float z){return 15.*sin(z*.009)+8.*sin(z*.021);}
float3 valleyNormal(float2 p)
{
    float side=p.x-valleyAxis(p.y);
    float dz=.135*cos(.009*p.y)+.168*cos(.021*p.y);
    float wave=.43*cos(.075*p.y+.16*side);
    float dx=.16*wave+.012*side;
    float slope=.0736*cos(.016*p.y)+.0682*cos(.031*p.y)+.075*wave-dx*dz;
    return normalize(float3(-dx,1.,-slope));
}
float poolMask(float2 p,float stone,float grit)
{
    float lane=p.x-valleyAxis(p.y);
    // Drainage channels collect in uneven patches. The summit is drier.
    float g=noise2(p*float2(.352,.17)+float2(11.6,17.7));
    float hollow=noise2(p*float2(.14,.081)-float2(3.,1.));
    float mud=.36*g+.47*hollow+.17*(1.-stone)+.097*(.5-grit);
    float basin=.486+.043*sin(.053*p.y)+.078*smoothstep(1320.,1610.,p.y);
    return smoothstep(basin-.019,basin+.029,mud)*(1.-smoothstep(3.1,6.3,abs(lane)+.8*g));
}
// Only a small fraction of the leaf tips release water at any instant.
float2 canopyDrops(float2 p,float t)
{
    float2 cell=floor(p);
    float seed=rnd(cell);
    float2 r=frac(p)-float2(.29+.42*seed,.28+.44*rnd(cell+14.));
    float age=frac(.73*t+seed*41.);
    float dist=length(r);
    float phase=(dist-.36*age)*122.;
    float amp=sin(phase)*exp2(-.018*phase*phase)*saturate(1.-1.26*age);
    return r*amp/max(.019,dist);
}
float2 poolSlope(float2 p,float t)
{
    float2 r=p-_Touchdown.xy;
    float age=max(0.,t-_Touchdown.z);
    float radius=length(r);
    float wave=(radius-age*6.3)*12.;
    float impact=_Touchdown.w*(1.-smoothstep(.04,.85,age))*exp2(-.008*wave*wave);
    float2 flicker=tex2Dlod(_Relief,float4(p*.144+float2(.009,.004)*t,0,1.65)).xy-.5;
    return .081*canopyDrops(p*1.33,t)+.037*canopyDrops(p*.73+4.51,t*.82)+.081*flicker+
           r/max(.021,radius)*(.125*impact*sin(wave));
}
#endif
