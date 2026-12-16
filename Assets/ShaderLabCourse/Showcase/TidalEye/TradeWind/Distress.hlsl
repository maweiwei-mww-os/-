#ifndef TRADE_WIND_DISTRESS
#define TRADE_WIND_DISTRESS
float4 _Rescue; // phase, located, damage, time in current phase
float4 _Whale;  // calf XZ, refuge XZ
float4 _Pulse;  // origin, expanding radius (-1 if silent), recoil
float _EddyEase;
float _CoastRun;
float4 _Eddies; // port / starboard centres
float4 _Strike; // XZ target, telegraph, leap
float4 _Hunter; // position, direction
float spiralInk(float2 z,float sense,float t,float m)
{
    float d=length(z);
    float angle=atan2(z.y,z.x+.00001);
    float streak=cos(angle*4.+sense*(d*1.44+5.6*t)+(m-.5)*3.);
    float shoulder=(1.-smoothstep(8.,16.,d)) * smoothstep(2.8,6.,d);
    return shoulder*(smoothstep(.54,.96,streak)*.79+.17*m);
}
float3 whirlpool(float3 c,float2 z,float sense,float t,float m)
{
    float d=length(z);
    if(d>18.)return c;
    float mask=1.-smoothstep(3.,15.,d+.9*m);
    float trace=spiralInk(z,sense,t,m);
    float3 trough=lerp(float3(.027,.015,.138),float3(.08,.05,.36),m);
    c=lerp(c,trough,mask*.92);
    c=lerp(c,float3(.39,.83,.99),trace);
    float rim=abs(d-5.3+.35*sin(atan2(z.y,z.x+1e-4)*3.+t*4.));
    c+=float3(.94,.23,.12)*(1.-smoothstep(0.,.57,rim))*(.7+m*.34);
    return c;
}
float3 distressSea(float3 c,float2 p,float t,float m,float depth)
{
    float blur=.04+.003*depth;
    if(_Rescue.x==2.)
    {
        float3 original=c;
        c=whirlpool(c,p-_Eddies.xy,1.,t,m);
        c=whirlpool(c,p-_Eddies.zw,-1.,t,m);
        c=lerp(c,original,.85*_EddyEase);
    }
    if(_Rescue.x>=2. && _Rescue.x<=4.)
    {
        float2 z=p-_Whale.zw;
        float d=length(z),angle=atan2(z.x,z.y+.0001);
        float wick=smoothstep(.4,.85,cos(angle*14.+t));
        float rim=abs(d-18.-.25*sin(t*3.+angle*8.));
        float beam=pow(saturate(.5+.5*cos(angle-t*1.42)),38.)*(1.-smoothstep(.5,36.,d));
        float gleam=(1.-smoothstep(.05,.53+blur,rim))*(.5+.5*wick)+beam*.42;
        float ring=abs(d-(1.+frac(.34*t)*17.));
        c=lerp(c,float3(1.,.82,.26),saturate(gleam+.17*exp2(-ring*ring)));
    }
    if(_Rescue.y>0.)
    {
        float r=length(p-_Whale.xy);
        float ripple=frac(t*.71);
        float trace=exp2(-2.*abs(r-(2.3+5.6*ripple)))*(1.-ripple);
        float specks=smoothstep(.68,.88,m+.06*sin(p.x*7.+t*3.));
        c+=float3(.05,.76,.95)*exp2(-.067*r*r)*(.26+specks*1.9);
        float halo=exp2(-.044*r*r);
        c+=float3(.08,.75,.65)*(trace+(.57+.42*m)*halo);
        if(_Rescue.x==4.)
        {
            float a=.36*_Rescue.w+.46;
            float dist=length(p-(_Whale.zw+float2(16.*cos(a),13.*sin(a))));
            float leapT=_Rescue.w-5.72;
            float ring=exp2(-1.9*abs(dist-max(0.,leapT)*8.))*step(.0,leapT)*(1.-smoothstep(.3,2.9,leapT));
            c+=float3(.15,.72,.88)*(.32*exp2(-.024*dist*dist)*(.42+m)+ring);
        }
    }
    if(_Rescue.x==2. || _Rescue.x==3.)
    {
        float2 diff=p-_Hunter.xy;
        float2 wing=float2(dot(diff,_Hunter.zw),dot(diff,float2(-_Hunter.w,_Hunter.z)));
        float body=length(wing*float2(.21,.112));
        float shark=1.-smoothstep(.55,1.1,body+.09*m);
        c=lerp(c,float3(.042,.016,.156),shark*.86);
        if(_Strike.z>=0. || _Strike.w>0.)
        {
            float2 pos=p-_Strike.xy;
            float d=length(pos);
            float progress=_Strike.w>0.?1.:_Strike.z;
            float alarm=abs(d-10.);
            float tight=abs(d-11.*(1.-progress));
            float danger=1.-smoothstep(.14,.63+blur,min(alarm,tight));
            float zone=1.-smoothstep(6.,10.,d);
            float teeth=step(.68,frac(atan2(pos.x,pos.y+.001)*2.546+t*.68));
            float3 red=lerp(float3(1.,.13,.097),float3(1.,.67,.18),teeth);
            c=lerp(c,red,saturate(danger+.3*zone)*(1.-_Strike.w));
        }
    }
    if(_CoastRun<.5 && _Pulse.z>0.)
    {
        float wave=length(p-_Pulse.xy)-_Pulse.z;
        float energy=(1.-smoothstep(90.,183.,_Pulse.z));
        float crestInk=exp2(-abs(wave)*1.3)+.42*exp2(-abs(wave+3.)*1.9);
        float sonar=crestInk+.33*exp2(-abs(wave)*.15)*step(wave,0.);
        c+=float3(.28,1.,.85)*sonar*energy;
    }
    return c;
}
#endif
