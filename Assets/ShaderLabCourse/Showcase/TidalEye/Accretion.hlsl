#ifndef TIDAL_ACCRETION
#define TIDAL_ACCRETION

// Thin, incandescent gas. Each orbit uses a different angular velocity.
// A Cartesian direction avoids a seam at -pi/pi when sampling polar noise.
float4 gas(float2 plane, float time, float beam, float range)
{
    float radius = max(.001, length(plane));
    float rin = 1.36;
    float w = min(.135,range * (1.0 + .19*radius));
    float aa = 1.-smoothstep(.035,.132,w);
    float2 dir = plane/radius;
    float2 a = turn(dir, -time*(.12 + 1.42*rsqrt(radius*radius*radius + .2)));
    float r = radius + .12*(noise2(a*3. + radius*2.)-.5);
    float shear = fbm(a*5.4 + float2(r*2.7, r*5.13+time*.026));
    r += (.154*shear-.077)*min(radius*.75,2.);
    float arc = noise2(a*4.5+float2(r*10.,1.4*r));
    float rag = noise2(a*9.+float2(1.1*r,r*32.));
    r += (.014*rag + .028*arc - .021) * min(radius,3.);
    float inner = smoothstep(rin-.045-w,rin+.02+w,r);
    float falloff = max(0.,r-rin);
    float coils = noise2(float2(12.71*r,a.y*2.6+a.x*4.03+r));
    float fibrils = noise2(float2(36.54*r+a.y*.9,6.3*a.x+a.y*.85));
    float threads = noise2(float2(91.*r+a.y*1.45,a.x*6.7+r));
    float density = .40*coils+.25*lerp(.5,fibrils,aa)+.18*rag+.17*arc;
    density = lerp(.48,density,.63+.37*aa);
    density += .16*(threads-.5)*(1.-smoothstep(.02,.09,w));
    float stripes = .5+.47*aa*sin(25.*r+3.*arc+1.4*a.y);
    float plasma = exp2((density-.49)*6.1)*(.42+stripes*1.1) * (.53+1.06*shear);
    float edge = gaussian((r-rin-.06)/(.063+w)) + .27*gaussian((r-1.73)/(.025+w));
    float vel = saturate(.5-.47*dir.x);
    float doppler = .50 + 1.15*vel*vel;
    float thermal = exp2(-1.32*falloff);
    float3 temp = lerp(float3(1.,.105,.035),float3(1.,.43,.122),thermal);
    temp += float3(.03,.138,.205)*vel*thermal;
    float glow = (plasma*1.02+edge*1.24)*thermal + .065*plasma*exp2(-.37*falloff);
    float shape = inner * (1.-smoothstep(3.2,5.7,r+arc*.42));
    float3 energy = temp * glow * doppler * beam * _Orbit.w;
    float opacity = shape * saturate(2.2*thermal+.21*plasma);
    return float4(energy*shape,opacity);
}

// Analytic screen-space approximation of the two lensed images of a disk.
// r -> r-1/r collapses the back image to the critical curve. The near
// half of the disk crosses the shadow without passing behind the lens.
float3 singularity(float3 sky, float2 q, float time, float footprint)
{
    float r = max(.0001,length(q));
    float sd = r-1.;
    float s = max(footprint,.001);
    float edge = smoothstep(-s,s,sd);
    float asym = saturate(.48-.5*q.x/r);
    float3 base = sky * edge;
    float3 gold = float3(1.,.39,.135);
    float3 spine = float3(1.,.83,.58);
    float3 redGlow = float3(1.,.14,.033);
    float offset = abs(sd);
    float excit = (.8 + .35*asym) * (1.+.07*sin(time*2.+q.x*3.));
    float shadowEdge = gaussian((sd-.006)/(.005+s*.64));
    float band = gaussian((sd-.026)/(.003+s*.53));
    float rim = exp2(-offset*25.)*.34 + exp2(-offset*6.8)*.07;
    base += _Orbit.w * excit*(spine*shadowEdge*2.8 + gold*(band*.53+rim) + redGlow*exp2(-offset*3.25)*.042);
    // Wide glow scattered into the sky outside the shadow.
    base += edge * float3(.29,.085,.028) * exp2(-abs(sd-.19)*3.55) * (.48+asym) * _Orbit.w;
    float thickness = .18+.18*abs(_Orbit.y);
    float2 mapped = q * max(0.,1.-1./(r*r));
    float2 farPlane = float2(mapped.x, abs(mapped.y)/(q.y>=0. ? thickness : .088));
    if(r>1. && length(farPlane)<5.92)
    {
        float4 back = gas(farPlane,time,q.y>=0. ? 1.16 : .52,s*(q.y>=0.? 1.23/thickness : 18.));
        float fade = q.y >= 0. ? 1. : 1.-smoothstep(1.07,1.67,abs(q.x));
        base = base*(1.-.91*back.a*fade) + back.rgb*fade;
    }
    // An optically thin corona spreads around both lensed arcs.
    float focus = abs(length(farPlane) - 1.55);
    base += edge*gold*.14*exp2(-focus*1.75) * _Orbit.w;
    base *= smoothstep(.91,.996,r);
    float x = q.x*(1.-.988*rsqrt(2.43+sqrTE(q.x*q.x)));
    float y = q.y;
    float frontH = .115+.04*abs(_Orbit.y);
    if(y<s*1.8 && y>-.91 && abs(x)<5.9)
    {
        float4 nearDisk = gas(float2(x,y/frontH),time,1.21,s/frontH);
        float visible = 1.-smoothstep(-s*2.5,s*1.8,y);
        base = base*(1.-nearDisk.a*visible) + nearDisk.rgb*visible;
    }
    float dist = y + frontH*sqrt(max(0.,2.25-x*x));
    float atten = exp2(-.68*max(abs(x)-1.,0.));
    base += redGlow * .045 * atten * exp2(-abs(dist)*15.) * _Orbit.w;
    base += gold * .078 * atten * exp2(-abs(dist)*25.) * _Orbit.w;
    return base;
}
#endif
