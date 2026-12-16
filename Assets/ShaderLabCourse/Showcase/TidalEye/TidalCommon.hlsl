#ifndef TIDAL_COMMON
#define TIDAL_COMMON
// Coordinates are measured in frame heights, with (0,0) on the horizon.
sampler2D _GrainTex;
float4 _FieldSpan; // xy = sky texture coverage, zw = reciprocal resolution
float4 _Orbit;     // seconds, tilt in radians, shadow radius, disk intensity

float2 turn(float2 p, float a)
{
    float s, c;
    sincos(a,s,c);
    return float2(c*p.x-s*p.y,s*p.x+c*p.y);
}

float rnd(float2 p)
{
    float3 v = frac(p.xyx * float3(.1031,.103,.0973));
    v += dot(v,v.yzx + 33.33);
    return frac((v.x+v.y)*v.z);
}

// One filtered lookup per octave. Noise has a period of 256 cells.
float noise2(float2 p)
{
    float2 f = frac(p);
    p += f*f*(3.-2.*f) - f;
    return tex2Dlod(_GrainTex,float4((p+.5)/256.,0,0)).r;
}

float fbm(float2 p)
{
    float v=0.;
    float w=.515;
    [unroll] for(int i=0;i<5;i++)
    {
        v += noise2(p)*w;
        p = mul(float2x2(1.64,1.23,-1.23,1.64),p) + float2(17.12,12.51);
        w *= .49;
    }
    return v;
}

float gaussian(float v){ return exp2(-v*v); }
float sqrTE(float v){return v*v;}
#endif
