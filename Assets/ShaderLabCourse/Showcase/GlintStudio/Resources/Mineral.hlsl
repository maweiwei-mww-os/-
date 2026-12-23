// Procedural mica in a shallow layer. All distances inside traceBed are in cell units.
float noise2(float2 xy)
{
    float2 f=frac(xy), p=floor(xy);
    f=f*f*(3.-2.*f);
    return lerp(lerp(h12(p),h12(p+float2(1,0)),f.x),
                lerp(h12(p+float2(0,1)),h12(p+1.),f.x),f.y);
}

float marble(float2 p)
{
    float r=0., amp=.55;
    [unroll] for(int j=0;j<4;j++)
    {
        r+=amp*(noise2(p)-.5);
        p=float2(p.x*1.67-p.y*1.24,p.x*1.24+p.y*1.67)+7.9;
        amp*=.51;
    }
    return r;
}

float bell(float x) { return exp2(-x*x); }

struct Pigment
{
    float3 diffuse, metal;
    float2 slope;
    float gloss, sparkle, frequency;
};

Pigment pigmentAt(float2 p, float t)
{
    Pigment m;
    float2 drift=float2(.023*sin(.31*t),.014*sin(.27*t));
    float s=marble((p-drift)*float2(8,5)+.61);
    float f=marble((p+drift)*float2(22,17)-15.);
    m.slope=float2(.11*s+.03*f,.07*f);
    m.gloss=1.;
    m.sparkle=1.;
    m.frequency=500.;
    // Flowing bands of lapis, verdigris and gold leaf.
    float x=p.x+.042*sin(9.*p.y+.23*t)-.27*p.y+.035*s+.009*f;
    x-=.032*sin(p.y*6.-.15*t)+.036*bell((p.y-.14)*12.);
    float u=x+.009*sin(24.*p.y+21.*x+.36*t);
    float seam=u+.055*sin(16.*x+10.*p.y+1.5+.21*t)+.034*bell((p.y-.068)*20.);
    float tidal=.5+.5*sin(10.*p.y-8.*x+2.2*s+2.46);
    float lagoon=smoothstep(-.047,.019,x-.019-.062*sin(9.*p.y-.46))
                 *(1.-smoothstep(.151,.166,u))*(.62+.38*tidal)*(1.-smoothstep(.10,.214,p.y));
    float jades=(smoothstep(.286,.376,seam)+.22*bell((x+.25-.046*sin(13.*p.y))*26.))*
                (1.-smoothstep(.08,.25,p.y));
    float whorl=length((p-float2(-.156,-.008))*float2(1.,1.91)+float2(.018*f,.024*s));
    float lapis=.6*bell((seam+.112)*105.)+bell((u-.174)*155.)+.36*bell((u+.257)*105.);
    lapis+=.49*bell((whorl-.082)*92.)*bell((p.y-.02)*33.);
    float ore=bell((u-.141)*220.)+.22*bell((u-.126)*52.)+
              .11*bell((seam+.064)*41.)+.19*bell((u+.298)*80.);
    ore*=1.-smoothstep(.06,.23,p.y);
    ore+=.31*bell((p.y-.608)*7.)*(.7+.3*sin(21.*p.x))+.42*bell((p.y+.201)*15.)*bell((u-.05)*12.);
    float fleck=saturate(ore*(.8+1.1*s+.45*f));
    float3 ink=float3(.0075,.016,.035)*(1.1+s*1.7);
    float3 blue=float3(.026,.051,.205);
    float3 malachite=lerp(float3(.017,.15,.18),float3(.159,.42,.298),saturate(.52+2.5*f+1.3*s));
    float3 green=lerp(ink,malachite,saturate(lagoon+.55*jades));
    m.diffuse=lerp(green,blue,saturate(lapis));
    m.diffuse=lerp(m.diffuse,float3(.49,.29,.113),fleck);
    m.metal=lerp(float3(.37,.55,1.),float3(.41,1.,.89),saturate(lagoon*1.5+jades));
    m.metal=lerp(m.metal,float3(1.,.58,.23),saturate(fleck*2.2));
    m.sparkle=.91+lagoon*.32+.18*ore;
    return m;
}

// Four decorrelated 24-bit fractions. The input identifies a cell, generation and flake.
float4 seed4(uint3 q)
{
    uint4 a=uint4(q.x,q.y,q.z,q.x^q.y)*1664525u+1013904223u;
    // Mix in sequence: simultaneous opposing products leave X/Z strongly correlated.
    a.x+=a.y*a.w; a.y+=a.z*a.x; a.z+=a.x*a.y; a.w+=a.y*a.z;
    a^=a>>16;
    a.x+=a.y*a.w; a.y+=a.z*a.x; a.z+=a.x*a.y; a.w+=a.y*a.z;
    return (a>>8)*(1./16777216.);
}

struct Hit
{
    float3 normal;
    float alpha, height, tint, brightness;
};

float4 flakeMask(float4 x, float4 y)
{
    // Clipped corners give individual chips a slightly irregular octagonal silhouette.
    x=abs(x); y=abs(y);
    return saturate(5.5-5.*max(max(x,y),.64*(x+y)));
}

Hit traceBed(float2 p, float2 dx, float2 dy, float2 slope, float2 tilt, float t, uint epoch)
{
    Hit result;
    result.height=-1.;
    result.alpha=result.tint=result.brightness=0.;
    result.normal=float3(0,0,1);
    const float roof=.8;
    float2 start=p+slope*roof;
    int2 cell=(int2)floor(start);
    float2 stride=-sign(slope);
    float2 stepSize=rcp(max(abs(slope),.0001));
    float2 boundary=(.5+stride*(.5-frac(start)))*stepSize;
    [loop] for(int j=0;j<7;j++)
    {
        [unroll] for(int k=0;k<4;k++)
        {
            float4 a=seed4(uint3(asuint(cell),epoch*17u+uint(k)+337u));
            float z=.152+.498*a.z;
            float2 q=p-cell+z*slope-(.25+.5*float2(k&1,k>>1)+.18*(a.xy-.5));
            if (dot(q,q)>.68) continue;
            float4 b=seed4(uint3(asuint(cell.yx),epoch*23u+uint(k)+13021u));
            float2 rot=polar(6.2831853*a.w);
            float2 wobble=polar(t*(.23+.275*a.x)+6.2831853*b.w);
            float3 n=normalize(float3(tilt+(b.xy-.5)*1.04+wobble*.132,1.));
            float3 u=normalize(float3(rot,-dot(rot,n.xy)/n.z));
            float3 w=cross(n,u);
            float2 A=u.xy-u.z*slope, B=w.xy-w.z*slope;
            float det=A.x*B.y-A.y*B.x;
            if(det<.065) continue;
            float2 widths=.18+.104*float2(a.x,b.z);
            float2 rowX=float2(B.y,-B.x)/(det*widths.x);
            float2 rowY=float2(-A.y,A.x)/(det*widths.y);
            float2 xy=float2(dot(q,rowX),dot(q,rowY));
            float depth=z+u.z*xy.x*widths.x+w.z*xy.y*widths.y;
            if(depth<result.height || max(abs(xy.x),abs(xy.y))>1.57) continue;
            float2 l=.38*(dx+dy), r=.38*(dx-dy);
            float4 X=xy.x+float2(dot(l,rowX),dot(r,rowX)).xyxy*float4(1,1,-1,-1);
            float4 Y=xy.y+float2(dot(l,rowY),dot(r,rowY)).xyxy*float4(1,1,-1,-1);
            float cover=dot(flakeMask(X,Y),.15)+.4*flakeMask(xy.x,xy.y).x;
            if(cover<.016) continue;
            result.normal=n;
            result.height=depth;
            result.alpha=cover;
            result.brightness=b.z;
            result.tint=a.y;
        }
        float next=min(boundary.x,boundary.y);
        if(roof-next<=max(0.,result.height)) break;
        bool goX=boundary.x<boundary.y;
        cell+=int2(goX?stride.x:0.,goX?0.:stride.y);
        boundary+=goX?float2(stepSize.x,0):float2(0,stepSize.y);
    }
    return result;
}

// Rough metallic lobe plus a much tighter, individually coloured polished reflection.
float3 shadeFlake(Hit chip, Pigment m, float3 v, float3 l, float3 h)
{
    float3 n=chip.normal;
    float noV=saturate(dot(n,v)), noL=saturate(dot(n,l));
    float noH=saturate(dot(n,h));
    float d2=max(0.,1.-noH*noH);
    float alpha2=.043;
    float den=d2*(1.-alpha2)+alpha2;
    float D=alpha2/(3.141593*den*den);
    float vis=.5/max(.07,noL*lerp(noV,1.,.16)+noV*lerp(noL,1.,.16));
    float brdf=D*vis*noL;
    float3 alloy=lerp(m.metal,float3(1.,.71,.428),step(.55,chip.tint));
    float3 ambient=m.diffuse*(.13+noL*1.41);
    float3 base=ambient*(.55+1.03*saturate(chip.tint))+(.023*alloy+m.diffuse*1.01)*brdf*m.gloss;
    float s=chip.brightness;
    float s3=s*s*s;
    float3 fire=lerp(alloy*alloy,alloy,.79);
    // Dull chips and a few clean metal facets alternate along every coloured vein.
    float3 foil=lerp(alloy,m.metal,.32);
    base+=foil*(.011+.057*brdf)*s3*s3;
    base*=.41+.97*smoothstep(.13,.89,s);
    float3 glint=fire*(.20*exp2(-79.*d2)+(1.8+129.*s3*s)*exp2(-1880.*d2));
    return lerp(m.diffuse*.44,base+glint*m.sparkle,chip.alpha);
}

float3 viewRay(float2 uv)
{
    float2 q=(uv-.5)*float2(_Frame.x/_Frame.y,1.)*.405/max(.7,_Lens.z);
    return float3(q.x,.891+.454*q.y,min(-.135,-.454+.891*q.y));
}

float2 onBed(float3 ray) { return ray.xy*(-.454/ray.z)-float2(0,.891); }

#include "Landscape.hlsl"
#include "Pearl.hlsl"

float4 BedPS(Screen i):SV_Target
{
    // RenderTexture UVs here already match the normalized pointer used by the player.
    float2 uv=i.uv;
    float t=_Frame.z*_Lens.w;
    if(_Frame.w>2.5) return pearlScene(uv,t);
    if(_Frame.w>.5) return landscapeScene(uv,t);
    float3 ray=viewRay(uv);
    float3 view=-normalize(ray);
    float2 p=onBed(ray);
    float2 delta=p-onBed(viewRay(_Pointer.xy));
    float influence=exp2(-dot(delta,delta)*98.)*_Pointer.z;
    p+=spin(delta,2.48*influence)-delta;
    float2 flow=float2(.008*sin(.26*t+p.y*6.),.010*sin(.206*t-4.*p.x));
    p+=flow;
    float rotation=_Pointer.w+.084*sin(t*.47);
    float3 light=normalize(float3(spin(float2(-.04,.86),rotation),.52+.071*sin(t*.39)));
    float3 halfway=normalize(view+light);
    Pigment m=pigmentAt(p,t);
    m.slope+=influence*spin(delta,1.4)*3.5;
    float2 velocity=float2(.87,-.29)+float2(1.3*sin(8.*p.y),cos(11.*p.x));
    // The macro lens frames a fraction of one unit of the 500-cell bed.
    float2 grid=p*float2(.66,.54)*m.frequency;
    float2 dx=ddx(grid), dy=ddy(grid);
    float cycle=t*.137+.37;
    float a=frac(cycle), b=frac(cycle+.5);
    float2 slope=view.xy/view.z;
    Hit g1=traceBed(grid+velocity*(a-.5),dx,dy,slope,m.slope,t,(uint)floor(cycle)*2u);
    Hit g2=traceBed(grid+velocity*(b-.5),dx,dy,slope,m.slope,t,(uint)floor(cycle+.5)*2u+1u);
    float mix1=smoothstep(0.,.5,min(a,1.-a));
    float3 rgb=lerp(shadeFlake(g2,m,view,light,halfway),shadeFlake(g1,m,view,light,halfway),mix1);
    float defocus=uv.y-_Lens.x-.026+.002*(g1.height*mix1+g2.height*(1.-mix1));
    float coc=defocus*pow(abs(defocus)*2.,.72)*_Frame.y*.057*_Lens.y;
    return float4(max(0.,rgb),clamp(coc,-_Frame.y*.062,_Frame.y*.062));
}
