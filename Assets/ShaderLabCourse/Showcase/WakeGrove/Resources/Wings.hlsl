#ifndef WAKE_GROVE_WINGS_INCLUDED
#define WAKE_GROVE_WINGS_INCLUDED

// Local +Y follows the thorax. Each side has a separate hinge and projected depth.
float3 mothPaint(float3 scene, float2 p, float phase, float bank, float pixel, float visibility, float gold)
{
    float side = p.x < 0. ? -1. : 1.;
    float angle = .76 + .74 * sin(phase + .093 * side) + side * bank;
    float2 hinge;
    sincos(angle, hinge.y, hinge.x);
    float opening = max(.095, hinge.x);
    float x = abs(p.x) / opening;
    float y = p.y - x * (.37 * hinge.y + side * .075);
    float aa = pixel * (.6 + .4 / opening);

    // Two overlapping sails. The pointed forewing curls up at the tip.
    float u = saturate(x);
    float curve = .082 + u * (.28 + .243 * u);
    float fore = min(.998 - x, .014 + .98 * u * (1. - u) - abs(y - curve));
    float v = saturate(x * 1.487);
    float aft = min(.672 - x, .019 + .865 * v * (1. - v) - abs(y + .018 + .41 * v * v));
    float edge = max(fore, aft);
    float wing = saturate(.5 + edge / aa);
    float rib = abs(frac((y - curve) * 6.1 + x * x + .5) - .5);
    float veins = saturate(1. - rib * 4.) * saturate(1.4 - aa * 7.);
    float spot = length(float2(x - .684, y - .387));
    float rim = saturate(.5 + (.044 - abs(spot - .086)) / aa);
    float pupil = saturate(.5 + (.060 - spot) / aa);
    float tip = saturate(.5 + (.026 - abs(edge)) / aa);

    float3 tint = lerp(float3(.24, .96, .86), float3(1., .66, .27), gold);
    float3 pigment = lerp(tint, float3(.98, 1., .95), saturate(.38 * u + .61 * tip + rim));
    float glint = saturate(hinge.x + side * .16);
    float3 light = pigment * (.66 + glint * glint * 1.46) * (1. - .28 * veins - .52 * pupil);
    float shade = smoothstep(-.31, .18, y);
    light *= .53 + .47 * shade;

    // Slim body, forked feelers and a trailing filament on each hindwing.
    float body = length(float2(p.x * 1.65, p.y - clamp(p.y, -.24, .25)));
    float feeler = abs(abs(p.x) - .032 - .73 * (p.y - .25));
    float tailY = saturate((-y - .334) * 1.76);
    float tail = abs(x - (.628 - .265 * tailY + .041 * sin(6.2 * tailY - phase * .25)));
    float filament = saturate(.5 + (.018 - tail) / aa) * tailY * (1. - tailY) * 3.;
    filament += saturate(.5 + (.015 - feeler) / pixel) * saturate(5. - abs(p.y - .4) * 24.);
    float core = saturate(.5 + (.086 - body) / (pixel * 1.35));
    float3 haze = .046 * exp2(-2.7 * dot(p,p)) * tint;
    float3 c = scene * (1. - .44 * wing * visibility);
    return c + visibility * (haze + light * wing + tint * (.83 * filament + .60 * core));
}

float3 groveMoths(float3 scene, float2 uv, float2 seed, float t, float awake)
{
    if (awake <= .004) return scene;
    float2 aspect = float2(_Frame.x / _Frame.y, 1.);
    float2 perch = clamp(seed, float2(.112, .283), float2(.868, .81));
    [unroll] for (int j = 0; j < 4; ++j)
    {
        bool nearSeed = j < 2;
        float2 origin = nearSeed ? perch : (j == 2 ? float2(.718,.539) : float2(.83,.393));
        float a = t * (1.034 - .119 * j) + j * 2.77 + .29;
        float2 arc;
        sincos(a, arc.y, arc.x);
        float2 drift;
        sincos(2.24 * a + .48 * j, drift.y, drift.x);
        float2 radius = float2(.125 + .028 * j, .064 + .01 * j);
        float2 offset = radius * arc + float2(.014, .023) * drift;
        offset.y += nearSeed ? .086 : .012;
        float2 d = (uv - origin) * aspect - offset;
        float span = .0175 - .0029 * j;
        [branch] if (dot(d,d) < 2.48 * span * span)
        {
            float2 heading = float2(-radius.x * arc.y - .03136 * drift.y,
                                     radius.y * arc.x + .05152 * drift.x + .016);
            heading *= rsqrt(max(.00001, dot(heading,heading)));
            float2 p = float2(dot(d, float2(heading.y, -heading.x)), dot(d, heading)) / span;
            float phase = (24.37 + j * 2.311) * t + .77 * j + .94 * drift.y;
            float visibility = smoothstep(.035 * j, .72 + .075 * j, awake) * (.91 - .155 * j);
            scene = mothPaint(scene, p, phase, .21 * arc.x, rcp(span * _Frame.y), visibility, j == 1 ? .87 : .04);
        }
    }
    return scene;
}

#endif
