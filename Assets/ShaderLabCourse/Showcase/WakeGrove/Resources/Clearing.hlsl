#include "Blossoms.hlsl"
#include "Wings.hlsl"

// Sunlit shafts are projected from the opening in the far canopy. The noise
// scrolls in angular space, like overlapping leaves crossing the aperture.
float3 canopyLight(float2 p,float t,float a)
{
    float2 v=float2(.686,1.082)-p;
    float column=v.x/(v.y+.022);
    float drift=.019*sin(t*.33)+.006*sin(t*.88+column*16.);
    float u=column+drift;
    float channels=.54*g((u-.507)*13.)+.25*g((u-.422)*46.)+
                   .37*g((u-.278)*23.)+.15*g((u-.36)*75.)+.27*g((u-.6)*56.);
    float leaves=waveNoise(float2(u*63.+.73*sin(.61*t),t*.19));
    float dust=turbulence(p*float2(8.,13.)-float2(t*.129,.13*t));
    float light=channels*(.24+.76*leaves)*(.65+.65*dust);
    float halo=exp2(-norm2((p-float2(.647,.906))*AR)*20.);
    return (float3(.103,.286,.297)*light*smoothstep(.13,.68,p.y)+float3(.29,.405,.35)*halo)*
        (.044+.75*a*_Look.w);
}

// Fine waterfall striations in world space, varying in speed and depth.
float3 cascade(float2 p,float x,float y,float t,float width)
{
    float d=(y-p.y);
    float h=saturate(d/.475);
    float s=x-.019*(1.-exp2(-d*18.))-.013*h+.0019*sin(h*8.);
    float u=(p.x-s)/width;
    if(abs(u)>2.6 || h<=0.) return 0.;
    float streams=waveNoise(float2(u*6.,sqrt(h)*8.-t*3.9));
    float thread=waveNoise(float2(u*18.+2.*streams,h*4.-t*3.8));
    float shimmer=(.22+streams*streams*1.44)*(.23+.91*thread);
    float mist=waveNoise(float2(u*1.7,h*9.+t*1.5));
    float body=g(u/(.74+.26*h))*shimmer*smoothstep(0.,.019,h)*(1.-smoothstep(.67,1.,h));
    return float3(.21,.50,.67)*(body+.28*mist*g(u*.65)*g((h-.91)*6.));
}

float3 pollen(float2 uv,float2 density,float t,float drift,float a,float size)
{
    float2 p=uv*density;
    p.y-=t*drift;
    float2 cell=floor(p);
    float r=rnd(cell+37.), r2=rnd(cell.yx-53.);
    float phi=t*(.61+.4*r)+38.*r2;
    float2 center=.5+.56*(float2(r,r2)-.5)+.156*circleAt(phi);
    float2 q=(frac(p)-center)*AR/density;
    float intensity=saturate(.5+.48*sin(phi*2.+2.*r)+.27*cos(phi*3.45));
    float radius=size*(.4+.72*r2);
    float d2=norm2(q)/sq(radius);
    float3 color=lerp(float3(.21,1.05,1.2),float3(1.5,1.02,.26),smoothstep(.41,.6,r));
    return color*(.19+.81*a)*(.16+intensity*intensity)*(.56+.42*r)*
        (exp2(-d2)*2.2+.072*exp2(-d2*.046));
}

float3 risingSparks(float2 uv,float2 seed,float t,float a)
{
    if(abs(uv.x-seed.x)>.22 || abs(uv.y-seed.y)>.36) return 0.;
    float3 c=0.;
    [loop] for(int k=0;k<21;k++)
    {
        float id=rnd(float2(k,7.91));
        float f=frac(t*.48+id);
        float2 arc=circleAt(6.28*id+f*4.98+t*.78);
        float2 trail=seedAt(max(t-1.36*f,0.));
        float2 off=arc*float2(.049+.071*id,.046)*(.37+f);
        off.y+=.27*f*f-.054*f;
        float2 q=((uv-trail)*AR-off)*float2(1.3,.81);
        float r=norm2(q)*lerp(890000.,198000.,id);
        float power=sin(3.14159*f);
        c+=lerp(float3(.18,1.04,1.23),float3(1.,.7,.18),id*id)*power*
           (2.2*exp2(-r)+.16*exp2(-r*.065));
    }
    return c*a;
}

// A handful of individual falling leaves in front of the still bank. Project a
// spinning pair of axes to get true foreshortening and change which edge is lit.
float3 leafFall(float3 bg, float2 uv,float t,float a)
{
    [loop] for(int k=0;k<10;k++)
    {
        float z=rnd(float2(k,2.16));
        float age=frac(.75487766*k+t*(.043+.051*z));
        float phase=13.*k+age*13.7;
        float2 pos=float2(.092+.78*rnd(float2(k,3.79))+.098*sin(phase)+.112*age,
                         1.13-age*1.185+.031*sin(phase*2.1));
        pos-=viewShift()*float2(.048,.029)*z;
        float2 d=(uv-pos)*AR;
        if(norm2(d)>.00039) continue;
        float tilt=sin(phase*2.73);
        float2 p=rot(d,phase+sin(phase*1.64)*1.65)/(.0042+.012*z);
        float width=.16+.84*abs(tilt);
        float v=p.y/width-.136*(1.-p.x*p.x);
        float mask=1.-smoothstep(.8,1.14,abs(p.x*p.x)+2.38*abs(v));
        float lit=lerp(.29,1.,smoothstep(-.47,.6,tilt));
        float3 col=lerp(float3(.024,.209,.143),float3(.72,.285,.043),smoothstep(.47,.73,z));
        col*=lit*(.4+1.25*step(0.,v)+.44*g(v*15.));
        bg=lerp(bg,col*(.19+.94*a),mask*smoothstep(.156,.24,pos.y));
    }
    return bg;
}

float4 GroveWorld(Screen input):SV_Target
{
    float2 uv=input.uv;
    float t=_Frame.z;
    float awake=awakening();
    float2 seed=seedAt(t);
    float2 delta=(uv-seed)*AR;
    float proximity=exp2(-norm2(delta)*29.);
    float ripple=pulseAt(length((uv-_Pulse.xy)*AR));
    float2 distUV=farUV(uv);
    float2 base=bankUV(uv);
    float3 pigment=paint(_DistanceTex.SampleLevel(sampler_DistanceTex,distUV,0).rgb);
    float3 bark=pow(max(pigment,.00001),float3(1.34,1.39,1.22));
    float d=length((distUV-float2(.448,.364))*AR);
    float sweep=smoothstep(.06,.98,1.14-d+.52*(t-3.3));
    float daylight=.16+.84*awake*(.43+.57*sweep);
    float3 moon=lerp(float3(.137,.134,.353),float3(.385,.453,.678),_Look.w);
    float3 sky=bark*moon*daylight;
    // A pocket of shadow behind the luminous wildflowers keeps their silhouettes readable.
    float hollow=exp2(-norm2((distUV-float2(.432,.432))*float2(3.55,4.85)));
    sky*=1.-.62*hollow;
    sky+=daylight*float3(.014,.004,.042)*hollow;
    float rim=exp2(-norm2((distUV-float2(.642,.888))*AR)*26.);
    sky+=rim*pigment*float3(.102,.123,.131);
    float3 falls=cascade(distUV,.805,.66,t,.009)+cascade(distUV,.844,.577,t+.921,.0053);
    sky+=falls*(.137+.65*awake)*(.42+.58*_Look.w);
    float fog=turbulence(float2(6.3,21.)*distUV-float2(.18*t,.15*sin(t*.71)));
    float vapor=g((distUV.y-.211-.069*fog)*11.)*(.15+.85*fog);
    sky+=vapor*float3(.019,.085,.119)*(.14+.86*daylight);
    sky+=canopyLight(distUV,t,awake)*(1.-.48*hollow);
    sky+=pollen(distUV,float2(23.,13.),t,.112,awake,.00122)*.68;
    sky+=float3(.012,.089,.13)*(proximity*.23+ripple*.55);
    // The front bank occludes shafts. Feed a narrow band of transmitted light
    // back to its silhouette and relight moss wherever the seed passes.
    float4 bank=_BankTex.SampleLevel(sampler_BankTex,base,0);
    float along=exp2(-sq((base.y-.327)*21.));
    float growth=smoothstep(-.15,1.46,t-.36-5.9*abs(.47-base.x));
    float3 raw=paint(bank.rgb);
    float3 root=pow(max(raw,.00001),1.13)*float3(.26,.32,.53)*(.3+.7*daylight);
    float tuft=saturate((raw.g-raw.r*.49)*2.91);
    float edge=1.-_BankTex.SampleLevel(sampler_BankTex,base+float2(.0012,.0025),0).a;
    float light=growth*(.52+.42*along)+proximity*1.16+ripple*2.8;
    root+=float3(.024,.40,.43)*tuft*tuft*light*(.28+.59*raw.g);
    root+=raw*float3(.5,.64,.81)*proximity;
    root+=float3(.092,.27,.39)*edge*(.11+.93*daylight);
    float shelf=saturate(3.4*(raw.r-raw.b*1.5))*smoothstep(.04,.35,raw.r);
    root+=shelf*float3(.79,.331,.062)*(.19+.8*growth);
    float3 scene=lerp(sky,root,bank.a);
    scene=meadow(scene,base,seed,t);
    scene+=pollen(base,float2(17.,9.),t*.71,.14,awake,.00184);
    scene=leafFall(scene,uv,t,awake);
    scene+=risingSparks(uv,seed,t,awake);
    scene=groveMoths(scene,uv,seed,t,awake);
    scene+=lightSeed(uv,seed,t,awake);
    float crest=g((d-.448*max(0.,t-1.21))*22.)*smoothstep(1.2,1.6,t)*exp2(-1.05*max(0.,t-1.6));
    scene+=float3(.058,.27,.24)*(crest+ripple*.44)*(fog+.38);
    // The alpha channel preserves the bank silhouette through the water pass.
    return float4(max(scene,0.),bank.a);
}
