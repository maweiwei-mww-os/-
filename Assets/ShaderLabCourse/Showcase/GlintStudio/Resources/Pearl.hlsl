// A lacquer sample in a dark photographic studio. Distances in p are sphere radii.
float3 pearlStudio(float2 p)
{
    float3 ceiling=float3(.0096,.0116,.0178)*(.48+.8*smoothstep(.24,.93,p.y));
    float windowEdge=p.x+.689-.379*p.y;
    float panel=smoothstep(-.042,.047,p.y-.55+.039*p.x);
    float key=1.-smoothstep(-.41,-.12,windowEdge);
    ceiling+=float3(.765,.615,.538)*panel*key;
    ceiling+=float3(.054,.062,.071)*bell((p.x+1.99)*1.22)*bell((p.y-.75)*2.37);

    float3 floorLight=float3(.017,.020,.027)*smoothstep(-.23,.29,.01-p.y-.11*p.x*p.x);
    float reflection=1.-smoothstep(-.055,.063,-p.y-.60+.121*p.x);
    reflection*=smoothstep(.23,.65,-p.y+.075*p.x+.166);
    floorLight+=float3(.082,.068,.060)*reflection*(1.-smoothstep(-.94,-.53,p.x));
    float shadow=bell(p.x*1.51)*bell((p.y+1.01)*2.8);
    floorLight*=1.-.97*shadow;
    return lerp(floorLight,ceiling,smoothstep(.273,.282,p.y));
}

// Angular extents of three softboxes and the dark flag between the left two.
// Evaluating in reflection space lets their silhouettes bend with the clear coat.
float3 pearlBoxes(float3 r,float edge)
{
    float z=r.z, y=r.y;
    float front=min(y-.323+.067*(z+.18)*(z+.18),.64-.171*z*z-y);
    front=min(front,min(z+.945-.33*y,.203+.393*y-z));
    float rear=min(y-.055-.46*(z+1.),.146+1.2*(z+1.)-y);
    rear=min(rear,min(-.862-z,z+.995));
    float rim=min(y-.159-.04*z,.401+.126*z-y);
    rim=min(rim,min(z+.845,-.407-z));
    float side=smoothstep(-.095,.095,r.x);
    float key=smoothstep(-edge,edge,front)*(1.-side);
    float kick=smoothstep(-edge,edge,rear)*(1.-side);
    float fill=smoothstep(-edge,edge,rim)*side;
    float strip=bell((y+.079*z-.024+.034*r.x)*10.6)*bell((abs(r.x)-.91)*3.54);
    float3 silk=float3(.076,.061,.082)*strip;
    return silk+float3(.954,.752,.688)*(key+.51*kick)+float3(.43,.34,.30)*fill;
}

// Equal-area projection keeps the embedded mica fixed to the curved substrate.
// The platelets have static random slopes. Only their alignment with the light
// changes over time, so a stationary light produces a stationary sparkle field.
float3 pearlMica(float3 n,float2 offAxis,float radiusPixels,float lit)
{
    float2 grid=spin(n.xy,.31)*sqrt(2./(1.+n.z))*156.;
    float4 m=seed4(uint3(asuint((int2)floor(grid)),5317u));
    float2 local=frac(grid)-.5-.36*(m.xy-.5);
    float2 slope=polar(m.z*6.2831853)*(.274*sqrt(-log(max(m.w,.00001))));
    float2 miss=offAxis-slope;
    float spec=exp2(-485.*dot(miss,miss));
    float diameter=radiusPixels/156.;
    float footprint=saturate(diameter*diameter*.58)*smoothstep(.025,.36,n.z);
    float shape=exp2(-dot(local,local)*lerp(4.2,14.,saturate(.24*diameter)));
    float lobe=exp2(-10.3*dot(offAxis,offAxis))*lit;
    float3 shimmer=lerp(float3(1.,.29,.12),float3(1.,.86,.75),m.x);
    float3 fire=shimmer*(.36+3.32*m.y*m.y)*spec*shape*footprint*lit;
    float dust=(m.z-.42)*(.34*lobe+.012*lit)*footprint;
    return fire+float3(1.,.36,.206)*dust;
}

float4 pearlScene(float2 uv,float t)
{
    float2 viewport=float2(_Frame.x/_Frame.y,1.);
    float radius=.4*min(1.,viewport.x)*_Lens.z;
    float pixels=radius*_Frame.y;
    float2 p=(uv-float2(.5,.514))*viewport/radius;
    float3 background=pearlStudio(p);
    float focus=.51-_Lens.x;
    float cocScale=_Frame.y*.033*_Lens.y;
    float d2=dot(p,p);
    float coverage=saturate(.5+.5*(1.-d2)*pixels);
    if(coverage<=0.) return float4(background,(focus+.071)*cocScale);

    // Positive root of the orthographic ray / unit-sphere intersection.
    float3 n=float3(p,sqrt(saturate(1.-d2)));
    float angle=_Pointer.w+.092*sin(t*.42);
    float2 delta=(uv-_Pointer.xy)*viewport/radius;
    float stir=_Pointer.z*exp2(-7.8*dot(delta,delta));
    float2 tilt=spin(delta,1.2)*(.55*stir);
    float3 localN=float3(spin(n.xy+tilt,-angle),n.z);
    float3 r=reflect(float3(0,0,-1),normalize(localN));
    float3 light=normalize(float3(-.754,.621,.303));
    float diffuse=dot(localN,light);
    float lit=.5*(diffuse+sqrt(diffuse*diffuse+.005));
    float3 wine=float3(.024,.00046,.0026)+float3(.022,.00010,.00075)*n.z;
    wine+=float3(.151,.0038,.013)*lit;
    float2 key=float2(-.556,.439+.02*sin(.37*t));
    float2 offAxis=localN.xy-key;
    float d=dot(offAxis,offAxis);
    float pearl=exp2(-10.1*d);
    float sheen=exp2(-38.*d);
    wine+=float3(.174,.045,.024)*pearl+float3(.591,.142,.082)*sheen;
    wine+=pearlMica(n,spin(offAxis,angle),pixels,lit);
    wine+=float3(.30,.097,.032)*stir*(.45+.55*bell(length(delta)*8.));

    float grazing=1.-n.z;
    float fresnel=grazing*grazing*grazing*grazing*grazing;
    float3 coat=pearlBoxes(r,.018+2.1/max(pixels,1.));
    coat+=float3(1.,.94,.87)*(2.83*exp2(-1080.*d)+.23*exp2(-171.*d));
    coat+=float3(.014,.020,.033)*fresnel;
    float3 rgb=max(0.,wine*(1.-.47*fresnel)+coat);
    float depth=lerp(.071,.077*grazing*grazing*grazing,coverage);
    return float4(lerp(background,rgb,coverage),(focus+depth)*cocScale);
}
