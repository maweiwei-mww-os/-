#ifndef TRADEWIND_GARDEN_INCLUDED
#define TRADEWIND_GARDEN_INCLUDED

// Material IDs are stored in vertex alpha. Ground flora uses uv.y as bend
// weight. Crowns turn as a unit while the wind passes through the branch tips.
void gardenWind(inout float3 p,inout float3 n,float4 c,float2 uv,float t)
{
    if(c.a>.9)
    {
        float seed=dot(p.xz,float2(.7357,.3719));
        float age=frac(t*(.047+.022*frac(seed*1.38))+seed);
        float fly=saturate(age*1.29);
        float roll=seed*13.+fly*26.;
        float angle=fly*8.+seed+sin(roll)*.74;
        float drift=saturate((age-.775)*4.44);
        float flutter=sin(roll+.62)*1.26*(1.-drift);
        float3 first=float3(cos(angle),0.,sin(angle));
        float3 second=float3(-first.z*cos(flutter),sin(flutter),first.x*cos(flutter));
        float f=smoothstep(0.,.04,age)*(1.-smoothstep(.87,1.,age));
        p.x+=fly*(7.+13.*frac(seed*3.2))+sin(angle)*1.32+drift*.55;
        p.z+=cos(roll*.57)*.94-2.4*fly+drift*2.1;
        p.y=lerp(p.y,.014+.011*sin(t*4.+seed),fly)+.13*sin(roll)*sin(3.14159*fly);
        p+=(first*uv.x+second*uv.y)*f;
        n=cross(second,first);
    }
    else if(c.a>.15)
    {
        float s=sin(t*1.61+dot(p.xz,float2(.441,.277)))+.38*sin(.87*t-p.z*.157)+.13*sin(3.66*t+p.x*.87);
        float flex=c.a<.25?uv.y*.076:c.a<.775?.061:.043;
        p.xz+=float2(flex*s,-flex*.34*s);
        p.y+=.126*flex*sin(.72*t+p.z*.77);
    }
}

// The fourth atlas cell contains small sprays of leaves. Its alpha is the
// actual coverage in each mip, so divide out coverage before tinting.
float2 gardenSpray(float2 uv)
{
    float2 st=float2(.753+.244*uv.x,.012+.976*uv.y);
    return tex2D(_Pines,st).ra;
}

float gardenFlower(float2 uv)
{
    float2 q=2.*uv-1.;
    float r=length(q);
    float a=q.x/max(r,.001);
    float petals=a*(5.+a*a*(-20.+16.*a*a));
    clip(.861+.131*petals-r);
    return r;
}

void gardenShadow(float4 c,float2 uv)
{
    if(c.a>.774)discard;
    if(c.a>.59)gardenFlower(uv);
    else if(c.a>.25)clip(gardenSpray(uv).y-.32);
}

float3 gardenSurface(float3 p,inout float3 n,float4 c,float2 uv,inout float transmission)
{
    float3 albedo=c.rgb;
    if(c.a<.15)
    {
        float branch=tex2D(_Oak,uv*float2(.46,.24)).r;
        float fissure=tex2D(_Schist,uv*float2(.44,.19)).g;
        float rough=noise2(uv*float2(19.,5.7)+fissure*.9);
        float grain=noise2(uv*float2(7.5,1.9)+.55*rough);
        float ridge=smoothstep(.29,.53,grain+.22*fissure);
        float bark=(.17+1.14*branch+1.07*fissure+.48*rough)*(.47+.71*ridge);
        float moss=smoothstep(.51,.85,.45*n.y+.51*noise3(p*1.28)+.31*rough);
        n=normalize(n+float3(.35,.23,.4)*(fissure*1.63+rough+grain-1.41));
        albedo=lerp(c.rgb*bark,float3(.275,.362,.139)*(.58+rough),moss*.77);
    }
    else if(c.a<.25)
    {
        transmission=.57;
        n=normalize(n+float3(.077,.72,-.071));
        albedo=c.rgb*(.81+.2*uv.y+.095*smoothstep(.16,.32,abs(uv.x-.5)));
    }
    else if(c.a<.59)
    {
        float2 leaf=gardenSpray(uv);
        clip(leaf.y-.306);
        float bud=leaf.x/max(.18,leaf.y);
        float rim=length(uv-.5);
        float2 tuft=uv*2.-1.;
        transmission=c.a>.43?.649:.49;
        n=normalize(n+float3(tuft.x*.485,.34+tuft.y*.461,.317*(bud-.49)));
        float shade=.61+.82*bud+.19*uv.y-.17*rim;
        float3 tint=c.rgb;
        if(c.a>.43)tint=lerp(c.rgb*float3(.97,.77,.78),c.rgb*float3(1.,1.17,1.11),saturate(bud+.3*tuft.y));
        albedo=tint*shade;
    }
    else if(c.a<.775)
    {
        float r=gardenFlower(uv);
        transmission=.58;
        n=normalize(n+float3(uv.x-.5,.37+uv.y-.5,.09));
        albedo=lerp(float3(.927,.529,.053)*(.81+.64*r),c.rgb*(.796+.33*r),smoothstep(.18,.34,r));
    }
    else transmission=.56;
    return albedo;
}
#endif
