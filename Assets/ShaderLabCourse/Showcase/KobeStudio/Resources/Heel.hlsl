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
    float rear = smoothstep(.894, .950, p.x);
    float4 mark = tex2Dlod(_Rear, float4(.5 + p.z / .4, y / .5, 0, 0));
    float area = rear * ink(abs(p.z) - .100, .022) * smoothstep(.121, .132, y) * ink(y - .282, .011);
    area *= _Sampled;
    float signature = _Sampled * smoothstep(.861, .918, p.x) * mark.a;
    float3 paint;

    if (id == 4)
    {
        float a = .275 - .543 * d, b = .192 + .80 * d;
        float roundOver = max(0, .036 - abs(a - b));
        float edge = min(a, b) - roundOver * roundOver / .144 - y;
        float lacquer = smoothstep(-.0007, .0018, edge);
        float bevel = ink(abs(edge - .015) - .004, .005);
        float seam = ink(abs(edge) - .001, .0008);
        float3 leather = float3(.062, .212, .511) * (.92 + .18 * smoothstep(.16, .29, y));
        float3 tpu = lerp(float3(.080, .144, .355), float3(.092, .185, .442), bevel);
        base = lerp(leather, tpu, lacquer) * (1. - .39 * seam);
        // The injection-mold seam is visible underneath the hot-stamped number.
        float joinLine = ink(abs(p.z) - .00058, .00052) * lacquer * rear;
        base = lerp(base, mark.rgb, .72 * area);
        base += joinLine * .045;
        float relief = heelStamp(float2(p.z, (y - .2455) * .94));
        float numeral = ink(relief, .0012) * rear;
        base *= 1. - .19 * numeral;
        float flash = ink(heelStamp(float2(p.z, (y - .244) * .94)), .0006) * rear;
        base += .25 * saturate(flash - numeral);
        bump = .00135 * numeral - .00048 * seam + .00034 * joinLine;
        gloss = lerp(.47, .913, lacquer) + .15 * numeral;
        paint = float3(.82, .83, .85);
    }
    else if (id == 5)
    {
        float2 field = float2(p.z / .145, (y - .181) / .117);
        float heat = exp(-dot(field, field) * 1.25 - d * 5.5);
        base = lerp(float3(1., .761, .036), float3(.987, .102, .041), heat);
        base = lerp(base, mark.rgb * 1.028, .71 * area);
        float stepY = clamp(round((y - .227) / .0095), 0., 5.);
        float vent = length(float2(p.z * .83, y - .227 - stepY * .0095));
        float dotCap = ink(vent - .00205, .0012) * rear;
        base *= 1. - .052 * dotCap;
        bump = -.00072 * dotCap;
        gloss = .234;
        paint = float3(.103, .067, .175);
    }
    else
    {
        // Same implicit cutting curve as the concave windows in Heel.Profile.
        float q = (t - .190) / .603;
        float h = (y - .227 + .121 * q) / (.065 * (1.08 - .45 * saturate(q)));
        float edge = (length(float2(2 * q - 1, h)) - 1) * .067;
        float lip = .317 - .579 * d - y;
        float window = ink(edge, .0021);
        float rail = ink(abs(lip - .016) - .004, .006);
        float piping = ink(abs(edge - .007) - .0025, .003);
        float3 frame = lerp(float3(.990, .121, .067), float3(1., .229, .095), saturate(rail + piping));
        // A milky inner layer is visible through the clear molded shell.
        float3 insert = lerp(float3(.908, .494, .474), float3(.701, .072, .078), smoothstep(-.84, .62, h));
        float waterline = smoothstep(-.87, -.22, h + q * .42);
        insert *= 1. - .14 * waterline * smoothstep(-.043, -.006, edge);
        base = lerp(frame, insert, window);
        base *= 1. - .24 * ink(abs(edge) - .001, .001);
        base = lerp(base, mark.rgb, .49 * area * (1. - window));
        float stepX = clamp(round(p.z / .012), -2., 2.);
        float dotCap = rear * ink(length(float2(p.z - stepX * .012, y - .272)) - .0026, .001);
        bump = .00082 * dotCap + .00062 * piping;
        gloss = lerp(.824, .678, window);
        paint = float3(1., .673, .125);
    }

    if (part == 31 || part == 32)
    {
        base = id == 4 ? float3(.072, .203, .469) : id == 5 ? float3(.981, .675, .083) : float3(.923, .119, .082);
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
