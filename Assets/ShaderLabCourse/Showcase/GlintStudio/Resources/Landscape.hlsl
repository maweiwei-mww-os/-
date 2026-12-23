// Coordinates measured in image heights, with +y up and x=0 on the optical axis.
// The distant layers use analytic penumbrae. Only the grains go through the lens.
float3 sunsetRidges(float2 p, float sunX)
{
    float x = p.x, y = p.y, u = x - sunX;
    float d = length(float2(u, y - .79));
    float disc = 1. - smoothstep(.119, .157, d);
    float3 sky = float3(.332,.133,.044)
        + float3(.34,.188,.062) * bell(u / .40)
        + float3(1.32,.70,.264) * bell(u / .242)
        + float3(.93,1.34,.855) * bell(u / .127)
        + float3(.89,.86,.72) * bell(d / .178)
        + float3(3.6,3.5,3.2) * disc;

    float summit = .691 + .195 * bell(x / .141) - .054 * bell(x / .029);
    float3 ridge = float3(.374,.157,.044) + float3(.097,.054,.019) * bell(u / .28);
    ridge += float3(.31,.218,.118) * disc;
    ridge += float3(.67,.56,.38) * bell(d / .145) * smoothstep(.716,.865,y);
    ridge += float3(.47,.346,.197) * bell((y - summit) / .018) * bell(u / .235);
    sky = lerp(sky, ridge, 1. - smoothstep(summit - .011, summit + .014, y));

    float lip = .692 + .005 * cos(17. * x - 2.)
        - .023 * bell((x + .10) / .127) - .020 * bell((x - .229) / .114)
        + .009 * bell((x - .469) / .132);
    float3 dune = float3(.249,.099,.032) + float3(.231,.111,.039) * bell(u / .455);
    dune += float3(.018,.009,.004) + float3(.136,.081,.033) * bell((y - lip) / .006);
    return lerp(sky, dune, 1. - smoothstep(lip - .005, lip + .006, y));
}

float3 winterSky(float2 p, float sunX)
{
    float x = p.x, y = p.y, u = x - sunX;
    float d = length(float2(u, y - .855));
    float3 sky = float3(.123,.22,.413)
        + float3(.284,.212,.084) * (1. - smoothstep(.64,.893,y))
        + float3(.147,.123,.095) * bell(u / .413)
        + float3(1.92,1.78,1.49) * bell(d / .168)
        + float3(2.58,2.45,2.46) * (1. - smoothstep(.053,.094,d));
    float ridge = .644 + .009 * cos(17. * x - .3)
        + .025 * bell((x - .254) / .177) + .016 * bell((x + .52) / .104);
    float3 bank = float3(.303,.356,.466)
        + float3(.321,.291,.23) * bell((u + .012) / .223)
        + float3(.064,.051,.037) * sin(23. * x + 8. * y);
    return lerp(sky, bank, 1. - smoothstep(ridge - .012, ridge + .013, y));
}

float3 sandSurface(float2 p, float sunX, float ripple)
{
    float x = p.x, y = p.y;
    float crest = .279 + .23 * smoothstep(-.714,.005,x) + .017 * sin(x * 7.);
    float slope = bell((y - crest) / .108) * (1. - smoothstep(-.11,.27,x));
    float glow = bell((x - sunX) / .434);
    float rise = bell((y - .652) / .125) * (.47 + .58 * glow);
    float shade = .038 * bell((x + .64) / .33) + .111 * slope + .304 * rise
        + .061 * glow + .073 * bell((y - .54) / .15) * smoothstep(.084,.72,x);
    float3 sand = float3(.109,.036,.009) + shade * float3(1.,.442,.13);
    return sand * (1. + .12 * ripple);
}

float3 snowSurface(float2 p, float sunX, float ripple)
{
    float x = p.x, y = p.y;
    float drift = 1. - smoothstep(-.57,.51,x + .043 * sin(27. * y + 6. * x));
    float shelf = .497 + .173 * x + .032 * sin(5. * x - .72);
    float slope = smoothstep(shelf - .08,shelf + .118,y);
    float crest = bell((x + .023) / .527) * bell((y - .604) / .139);
    float3 snow = float3(.077,.125,.272)
        + float3(.103,.107,.087) * drift
        + float3(.088,.085,.079) * slope
        + float3(.236,.207,.17) * crest;
    snow += float3(.082,.074,.059) * bell((x - sunX) / .218) * smoothstep(.517,.652,y);
    snow += float3(.032,.031,.023) * bell((y - .247 - x * .15) / .089);
    snow -= float3(.073,.055,.043) * bell((y - .601 - .145 * (x + .52)) / .012)
        * bell((x + .481) / .197);
    return snow * (1. + .123 * ripple);
}

// Each projected patch has a fixed micro-normal, offset and tint. As the sun moves
// its reflection crosses a flake's narrow lobe without reseeding it each frame.
float3 fieldGlints(float2 q, float side, float depth, float t, float angle, bool ice, uint layer)
{
    float4 a = seed4(uint3(asuint((int2)floor(q)), layer + 291u));
    float4 b = seed4(uint3(asuint((int2)floor(q.yx)), layer + 995u));
    float2 v = frac(q) - .5 - (a.xy - .5) * .49;
    float2 dx = ddx(q), dy = ddy(q);
    float2 footprint = min(.054, .075 * (dx * dx + dy * dy));
    float radius = (.122 + .063 * b.w) * (1. - .31 * depth);
    float2 var = radius * radius + footprint;
    float spot = exp2(-dot(v, v / var)) * radius * radius * rsqrt(var.x * var.y);

    float phase = t * (.64 + .61 * b.y) + 6.283185 * a.z + 4. * angle;
    float2 tilt = float2(side * .72, 0.) + (float2(a.w,b.z) - .5) * 1.93;
    tilt += .244 * polar(phase);
    float lobe = exp2(-5.6 * dot(tilt, tilt));
    float stray = smoothstep(.965,1.,b.x) * bell(3.7 * sin(phase));
    float fire = (lobe + stray * (ice ? .39 : .087)) * (.23 + .77 * b.w);
    float3 tint = ice ? lerp(float3(.52,.81,1.),float3(1.,.68,.55),a.x)
                      : lerp(float3(1.,.52,.157),float3(1.,.85,.52),b.y);
    return spot * fire * tint;
}

float4 landscapeScene(float2 uv, float t)
{
    bool ice = _Frame.w > 1.5;
    float2 scale = float2(_Frame.x / _Frame.y, 1.) / max(.7,_Lens.z);
    float2 p = (uv - .5) * scale + float2(0.,.5);
    float angle = _Pointer.w + .112 * sin(.61 * t);
    float sunX = (ice ? .194 : 0.) + .39 * sin(angle);
    float3 sky = ice ? winterSky(p,sunX) : sunsetRidges(p,sunX);
    float horizon = ice ? .628 + .016 * cos(13. * p.x - 2.) + .012 * sin(6. * p.x - .5)
                        : .619 + .008 * sin(12. * p.x + 1.) + .005 * cos(19. * p.x - .2);
    float ground = 1. - smoothstep(horizon - .008, horizon + .007, p.y);

    float2 offset = (uv - _Pointer.xy) * scale;
    float stir = _Pointer.z * exp2(-dot(offset,offset) * 48.);
    float2 bed = p + spin(offset,stir * 2.35) - offset;
    float depth = saturate((.638 - bed.y) / .644);
    // Foreshorten the flakes into little horizontal dashes in the distance.
    float2 patch = float2(bed.x - (ice ? .194 : 0.), bed.y - .675);
    patch = patch * float2(1.,2.85) / max(.84,1. + 2.7 * (.638 - bed.y));
    float wave = marble(patch * float2(7.,16.) + float2(.09 * t,1.7));
    float ripple = marble(patch * float2(15.,107.) + float2(.07 * t,wave));
    float3 body = ice ? snowSurface(bed,sunX,ripple) : sandSurface(bed,sunX,ripple);
    float center = sunX + (ice ? .023 * sin(8. * depth) : .066 * smoothstep(.043,.239,depth));
    center += (.024 * sin(.72 * t + 9. * depth) + .088 * wave) * smoothstep(.01,.36,depth);
    float side = (bed.x - center + .023 * ripple) / (.047 + .149 * depth);
    float shine = (1. + .46 * wave + .54 * ripple) * (1. - .28 * depth);
    body += (ice ? float3(.027,.031,.041) : float3(.337,.208,.055)) * shine * bell(side * 1.32);
    body += float3(.089,.061,.031) * stir * sin(74. * length(offset) - 3.2 * t);
    float2 lattice = patch * (ice ? 254. : 221.);
    float3 grains = fieldGlints(lattice,side,depth,t,angle,ice,0u);
    grains += .294 * fieldGlints(lattice * 1.927 + 3.3,side,depth,t,angle,ice,17u);
    body += grains * shine * (ice ? 35. : 67.) * (1. + 1.4 * depth);
    float defocus = uv.y - _Lens.x;
    float coc = defocus * pow(abs(defocus) * 2.,.47) * _Frame.y * .0207 * _Lens.y;
    float3 rgb = lerp(sky,body,ground);
    return float4(max(0.,rgb),coc * ground);
}
