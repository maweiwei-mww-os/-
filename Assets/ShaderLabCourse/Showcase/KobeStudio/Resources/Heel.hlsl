#ifndef KOBE_HEEL_INCLUDED
#define KOBE_HEEL_INCLUDED

sampler2D _Rear;

float heelStroke(float2 p, float2 a, float2 b)
{
    float2 d = b - a;
    return length((p - a) - d * saturate(dot(p - a, d) / dot(d, d)));
}

// Stamp relief in shoe coordinates. The upper bowl of the two is a partial ellipse.
float heelStamp(float2 p)
{
    float2 q = p - float2(-.015, .009);
    float bowl = abs(length(q * float2(.88, 1)) - .0082);
    float two = max(bowl, min(-q.y, .0046 - q.x));
    two = min(two, heelStroke(p, float2(-.007, .0048), float2(-.024, -.015)));
    two = min(two, heelStroke(p, float2(-.024, -.016), float2(-.006, -.016)));
    float four = heelStroke(p, float2(.019, .017), float2(.002, -.006));
    four = min(four, heelStroke(p, float2(.002, -.006), float2(.025, -.006)));
    four = min(four, heelStroke(p, float2(.019, .017), float2(.019, -.017)));
    return min(two, four) - .0036;
}

void HeelDetail(int id, int part, float3 p, float2 uv, inout float3 base, inout float bump, inout float gloss)
{
    float t = abs(2 * uv.x - 1);
    float medial = step(.5, uv.x);
    float d = t * t * (id == 4 ? .380 - .010 * medial : id == 5 ? .139 : .358 - .016 * medial);
    float y = p.y;
    float rear = smoothstep(.923, .972, p.x);
    float4 mark = tex2Dlod(_Rear, float4(.5 + p.z / .4, y / .5, 0, 0));
    float area = rear * ink(abs(p.z) - .091, .025) * smoothstep(.126, .144, y) * ink(y - .265, .019);
    area *= _Sampled;
    float signature = _Sampled * smoothstep(.861, .918, p.x) * mark.a;
    float3 paint;

    if (id == 4)
    {
        float a = .288 - .55 * d, b = .190 + .63 * d;
        float roundOver = max(0, .036 - abs(a - b));
        float edge = min(a, b) - roundOver * roundOver / .144 - y;
        float lacquer = smoothstep(-.0007, .0018, edge);
        float bevel = ink(abs(edge - .015) - .004, .005);
        float seam = ink(abs(edge) - .001, .0008);
        float3 leather = float3(.065, .238, .555) * (.92 + .18 * smoothstep(.16, .29, y));
        float3 tpu = lerp(float3(.029, .081, .272), float3(.043, .164, .451), bevel);
        base = lerp(leather, tpu, lacquer) * (1. - .39 * seam);
        base = lerp(base, mark.rgb, .29 * area);
        float relief = heelStamp(float2(p.z, (y - .2455) * .94));
        float numeral = ink(relief, .0012) * rear;
        base *= 1. - .44 * numeral;
        base += (.085 + .18 * saturate((.248 - y) * 75.)) * rear * ink(abs(relief) - .00045, .00075);
        bump = .0024 * numeral - .0007 * seam;
        gloss = lerp(.32, .927, lacquer) + .13 * numeral;
        paint = float3(.76, .80, .85);
    }
    else if (id == 5)
    {
        float2 field = float2(p.z / .145, (y - .181) / .117);
        float heat = exp(-dot(field, field) * 1.57 - d * 6.3);
        base = lerp(float3(1., .761, .036), float3(.987, .102, .041), heat);
        base = lerp(base, mark.rgb, .32 * area);
        float stepY = clamp(round((y - .227) / .0095), 0., 5.);
        float vent = length(float2(p.z * .83, y - .227 - stepY * .0095));
        float dotCap = ink(vent - .00235, .001) * rear;
        base *= 1. - .15 * dotCap;
        bump = -.0013 * dotCap;
        gloss = .402;
        paint = float3(.039, .051, .116);
    }
    else
    {
        // Same implicit cutting curve as the concave windows in Heel.Profile.
        float q = (t - .218) / .595;
        float h = (y - .217 + .105 * q) / (.067 * (1.06 - .34 * saturate(q)));
        float edge = (length(float2(2 * q - 1, h)) - 1) * .067;
        float lip = .317 - .579 * d - y;
        float window = ink(edge, .0021);
        float rail = ink(abs(lip - .016) - .004, .006);
        float piping = ink(abs(edge - .007) - .0025, .003);
        float3 frame = lerp(float3(.932, .073, .070), float3(1., .213, .081), saturate(rail + piping));
        float3 insert = lerp(float3(.797, .348, .358), float3(.571, .036, .051), smoothstep(-.92, .65, h));
        base = lerp(frame, insert, window);
        base *= 1. - .24 * ink(abs(edge) - .001, .001);
        base = lerp(base, mark.rgb, .205 * area * (1. - window));
        float stepX = clamp(round(p.z / .012), -2., 2.);
        float dotCap = rear * ink(length(float2(p.z - stepX * .012, y - .272)) - .0026, .001);
        bump = .0016 * dotCap + .00068 * piping;
        gloss = lerp(.915, .62, window);
        paint = float3(1., .658, .084);
    }

    if (part == 32)
    {
        base = id == 4 ? float3(.098, .285, .604) : id == 5 ? float3(1., .761, .097) : float3(.979, .181, .104);
        gloss = id == 6 ? .85 : .366;
        bump = 0.;
    }
    else
    {
        base = lerp(base, paint, signature);
        bump += .00038 * signature;
        gloss *= 1. - .6 * signature;
    }
}

#endif
