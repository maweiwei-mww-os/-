#ifndef TE_SKIFF_INCLUDED
#define TE_SKIFF_INCLUDED

// Distances in mast heights. A thread narrower than a pixel loses coverage
// instead of turning into a thick black line as the camera pulls back.
float TE_Thread(float2 q, float2 a, float2 b, float radius, float aa)
{
    float2 d = b - a;
    float t = saturate(dot(q - a, d) / dot(d, d));
    float dist = length(q - a - t * d);
    return saturate(0.5 + (radius - dist) / aa) * min(1.0, 2.0 * radius / aa);
}

float3 TE_Skiff(float3 rgb, float2 p, float time, float2 chop, float px)
{
    float2 q = (p - float2(-0.300 + 0.011 * sin(time * 0.18),
                           -0.137 + 0.001 * sin(time * 1.64))) * 10.0;


    float aa = max(px * 10.0, 0.001);
    float3 sea = rgb;
    float ripple = sin(q.y * 158.0 + 3.0 * time + chop.x * 4.0);
    float surface = q.y + chop.y * 0.013;
    bool mirror = surface < 0.0;
    float depth = max(-surface, 0.0);
    float breakup = saturate(0.48 + 0.54 * ripple + 0.63 * chop.y);
    if (mirror)
    {
        q.y = depth * 1.14 + 0.13 * chop.y + 0.052 * ripple;
        q.x += (chop.x * 0.32 + ripple * 0.097) * saturate(0.23 + 2.2 * depth);
    }
    float roll = 0.028 * sin(1.42 * time + 0.8);
    q += float2(-q.y, q.x) * roll;
    float x = q.x, y = q.y;
    float3 ink = float3(0.003, 0.006, 0.012);
    float3 flame = float3(1.0, 0.34, 0.065);

    // Backstay, forestay and a fine bowsprit.
    float rig = TE_Thread(q, float2(-0.435, 0.082), float2(-0.069, 0.936), 0.0029, aa);
    rig += TE_Thread(q, float2(-0.066, 0.866), float2(0.499, 0.099), 0.0032, aa);
    rig += TE_Thread(q, float2(0.25, 0.070), float2(0.516, 0.102), 0.005, aa);
    rgb = lerp(rgb, ink, saturate(rig));

    // Two panels of sailcloth, each with a curved leech and a raised clew.
    bool jib = x > -0.040;
    float side = jib ? 1.0 : -1.0;
    float mast = -0.040 - 0.030 * y;
    float h = saturate((y - 0.13) / (jib ? 0.671 : 0.770));
    float bow = h * (1.0 - h);
    float billow = 0.015 * sin(2.3 * time + h * 4.0);
    float inner = jib ? 0.018 + (1.0 - h) * 0.088 - bow * 0.067 : 0.016;
    float outer = 0.016 + (1.0 - h) * (jib ? 0.416 : 0.399)
                  + bow * ((jib ? 0.038 : 0.14) + billow);
    float u = (x - mast) * side;
    float s = saturate((u - inner) / max(outer - inner, 0.001));
    float foot = y - (jib ? 0.134 : 0.167) - u * (jib ? 0.028 : 0.137)
                 + (jib ? -0.053 : 0.038) * s * (1.0 - s);
    float edge = min(min(u - inner, outer - u), min(foot, (jib ? 0.801 : 0.900) - y));
    float coverage = smoothstep(-0.56 * aa, 0.56 * aa, edge);
    float folds = 0.5 + 0.5 * cos(32.0 * s + h * 2.2 + billow * 17.0);
    float panel = abs(frac(6.0 * h + 0.42 * s - 0.36 * s * s) - 0.5);
    float cloth = (0.52 + 0.34 * sin(s * 3.14) + 0.14 * folds + 0.62 * h)
                  * (0.76 + 0.24 * smoothstep(0.0, aa * 8.0, panel));
    float3 linen = jib ? float3(1.45, 0.76, 0.285) : float3(0.85, 0.37, 0.135);
    float rim = 1.0 - smoothstep(0.0, 0.012 + aa, edge);
    rgb = lerp(rgb, cloth * linen + rim * float3(0.69, 0.4, 0.19), coverage);

    float spars = TE_Thread(q, float2(-0.04, 0.035), float2(-0.069, 0.982), 0.008, aa);
    spars += TE_Thread(q, float2(-0.043, 0.155), float2(-0.426, 0.204), 0.006, aa);
    spars += TE_Thread(q, float2(-0.04, 0.335), float2(0.181, 0.074), 0.0026, aa);
    rgb = lerp(rgb, ink, saturate(spars));
    float flag = (-x - 0.069) / 0.171;
    float fy = y - 0.956 - flag * (0.018 * sin(flag * 7.5 + 5.5 * time) + 0.028);
    float pennant = min(0.171 * flag, 0.032 * (1.0 - flag) - abs(fy));
    rgb = lerp(rgb, float3(1.25, 0.078, 0.018), smoothstep(-aa, aa, pennant));

    // Curved gunwale, raised prow and the lantern at the stern.
    float rail = 0.061 + 0.192 * x * x + max(x - 0.28, 0.0) * 0.17;
    float hull = min(rail - y, min(0.436 + x + 0.31 * y, 0.322 - x + 1.21 * y));
    hull = min(hull, y + 0.034 - 0.161 * x * x);
    float3 wood = ink + flame * (0.011 + 0.15 * exp(-abs(rail - y - 0.015) * 110.0));
    rgb = lerp(rgb, wood, smoothstep(-aa, aa, hull));
    float2 lamp = float2(-0.322, 0.151);
    rgb = lerp(rgb, ink, TE_Thread(q, lamp, lamp - float2(0, 0.08), 0.006, aa));
    float d = length(q - lamp);
    rgb += flame * (0.48 * exp(-19.0 * d) + 5.0 * exp(-2800.0 * d * d));
    if (mirror)
        rgb = lerp(sea, rgb, (0.23 + 0.57 * breakup) * exp(-3.1 * depth));

    float wake = surface + abs(q.x) * 0.052 + chop.x * 0.013;
    float foam = exp(-abs(wake) * 54.0) * saturate((q.x + 1.04) * 1.46)
                 * saturate((0.52 - q.x) * 12.0) * (0.12 + breakup * breakup);
    float fade = 1.0 - smoothstep(0.87, 1.08, max(abs(q.x + 0.14), abs(q.y)));
    return lerp(sea, rgb + float3(0.27, 0.43, 0.47) * foam, fade);
}
#endif