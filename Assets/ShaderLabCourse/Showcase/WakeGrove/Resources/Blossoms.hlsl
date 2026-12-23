// Root-local UV coordinates. Stem lengths are expressed in image heights.
// Staggering the activation along the branch makes the light walk back to the trunk.
float4 _History[12];
float residualLight(float2 pos,float t)
{
    float power=0.;
    [unroll] for(int h=0;h<12;h++)
    {
        float4 mark=_History[h];
        float age=max(0.,t-mark.w);
        float d=norm2((pos-mark.xy)*AR);
        power=max(power,mark.z*exp2(-173.*d-2.45*age)*(1.-smoothstep(.84,1.13,age)));
    }
    return power;
}
static const float4 Sprouts[15] = {
    float4(.112,.377,.040,-.32), float4(.130,.355,.067,.43),
    float4(.161,.326,.038,-.27), float4(.188,.321,.072,.32),
    float4(.211,.321,.033,.50), float4(.257,.312,.032,-.32),
    float4(.276,.312,.073,-.37), float4(.299,.321,.046,.34),
    float4(.347,.302,.047,-.31), float4(.374,.290,.078,.17),
    float4(.407,.296,.037,.53), float4(.429,.308,.049,-.38),
    float4(.495,.315,.039,.50), float4(.518,.333,.034,.12),
    float4(.461,.314,.107,.09)
};

// Local coordinates along and across a tapered petal. Its tip bends outwards
// around a fixed receptacle. Adjacent petals open at slightly different times.
float3 petal(float3 scene,float2 p,float angle,float span,float width,float open,
             float3 pigment,float light,float aa,float edge)
{
    float2 q=rot(p,angle);
    float u=q.y/span;
    float v=saturate(u);
    float arc=sin(3.141593*v);
    float profile=width*(.083+arc*(.84+.28*v));
    float lateral=q.x+arc*edge*.047;
    float mask=smoothstep(-aa,aa,min(profile-abs(lateral),min(u,1.-u)*span));
    float rib=g(lateral/(width*.077+aa));
    float rim=smoothstep(.62,.99,abs(lateral)/max(.002,profile));
    float fibre=.055*cos(24.*lateral/width+.42*v);
    float3 body=pigment*(.048+.52*v+fibre+.33*rim+.24*rib);
    body+=float3(.13,.2,.27)*rim*v*v;
    return lerp(scene,body*light*(.27+.73*open)+float3(.002,.015,.029),mask*.96);
}

float3 meadow(float3 scene,float2 p,float2 seed,float t)
{
    if(p.y<.26 || p.y>.53 || p.x<.073 || p.x>.575) return scene;
    [loop] for(int j=0;j<15;j++)
    {
        float4 spec=Sprouts[j];
        float2 q=(p-spec.xy)*AR/spec.z;
        if(abs(q.x)>1.35 || q.y<-.21 || q.y>1.57) continue;
        float r=rnd(float2(j,8.16));
        float2 anchor=bankScreen(spec.xy);
        float2 rel=(anchor-seed)*AR;
        float touch=pulseAt(length((anchor-_Pulse.xy)*AR));
        float influence=exp2(-norm2(rel)*61.);
        float memory=residualLight(spec.xy+float2(0.,spec.z*.72),t);
        float age=t-.46-5.45*abs(.46-spec.x)-.55*r;
        float open=saturate(smoothstep(0.,1.63,age)+touch*.53+_Seed.z*influence+memory*.56);
        float glow=(.135+.79*open*open+.68*influence+2.*touch+1.84*memory)*(.83+.17*sin(t*2.7+37.*r));
        float height=lerp(.206,.57+.14*r,open);
        float bend=spec.w-.4*memory*(rel.x<0.?-1.:1.)*saturate(abs(rel.x)*12.)+.087*sin(2.1*t+spec.x*21.)-.16*rel.x*influence;
        float y=saturate(q.y/height);
        float aa=.78/(spec.z*_Frame.y*_Look.z);
        float stem=1.-smoothstep(.013,.022+aa,abs(q.x-bend*y*y*height));
        stem*=smoothstep(-.205,-.05,q.y)*(1.-smoothstep(height,height+.018,q.y));
        scene=lerp(scene,float3(.012,.174,.129)*(.42+.56*glow),stem);
        float2 tip=float2(bend,1.)*height;
        // Paired slender calyx leaves.
        float2 leaf=q-float2(bend*.05,.11);
        float3 green=float3(.017,.184,.136);
        scene=petal(scene,leaf,1.11+bend,.38,.065,open,green,glow,aa,1.);
        scene=petal(scene,leaf,-.84+bend,.30,.046,open,green,glow,aa,-1.);
        float2 bud=rot(q-tip,bend*.84+.27*sin(23.*r));
        float3 hue=lerp(float3(.178,.346,.91),float3(.067,.82,.50),r);
        if(j==14) hue=float3(.273,.93,1.03);
        else if(j==1||j==5||j==10) hue=float3(1.16,.482,.14);
        float bloom=.22+open*.78;
        float spread=.13+open*(j==14?1.04:(.37+.91*r));
        [unroll] for(int k=0;k<5;k++)
        {
            float a=(k-2)*.595*spread+.091*sin(1.85*t+k*4.+r*8.);
            float len=bloom*(.51-.026*abs(k-2)+.077*sin(k*5.+14.*r))*(.93+.15*r);
            scene=petal(scene,bud,a,len,(.074+.056*r)*bloom,open,hue,
                        glow*(.67+.19*cos(k*3.)),aa,(k-2)*.5);
        }
        scene=petal(scene,bud,-1.61*spread,.44*bloom,.082*bloom,open,hue,glow,aa,.8);
        scene=petal(scene,bud,1.65*spread,.37*bloom,.071*bloom,open,hue,glow,aa,-.7);
        float d2=norm2((bud-float2(0.,.055))*float2(.89,1.));
        scene+=glow*(float3(1.21,.89,.32)*exp2(-d2*181.)+hue*.09*exp2(-d2*14.));
        [unroll] for(int st=0;st<3;st++)
        {
            float2 a=rot(bud,(st-1)*.48);
            float h=(.29+.054*sin(2.*st+7.*r))*bloom;
            scene+=float3(1.,.93,.53)*glow*open*
                (.31*g(a.x/(.008+aa))*step(0.,a.y)*step(a.y,h)+1.83*exp2(-norm2(a-float2(0.,h))*1640.));
        }
    }
    return scene;
}

// Six slim bracts orbit a luminous airborne kernel. The shape is defined in 3D,
// with front-to-back motion visible in the ellipses and their projected width.
float3 lightSeed(float2 uv,float2 seed,float t,float awake)
{
    float lift=smoothstep(.25,1.76,t);
    float2 q=(uv-seed)*AR;
    float glow=.52+.42*awake+.15*sin(3.1*t)+.36*_Seed.z;
    float d2=norm2(q);
    float3 aura=float3(.081,.71,1.)*(.026*exp2(-52.*d2)+.16*exp2(-480.*d2)+.76*exp2(-3160.*d2));
    if (d2>.010) return aura*glow;
    float2 n=rot(q,.135*sin(t*1.49))/(.031*(.65+.35*lift)*_Look.z);
    float3 shine=0.;
    [unroll] for(int k=0;k<6;k++)
    {
        float a=PI2*k/6.+t*1.28;
        float2 r=circleAt(a);
        float2 axis=float2(r.x*(.72+.19*sin(t*2.1)),.98+.32*r.y);
        float2 h=n+float2(0.,.43);
        float along=dot(h,axis)/dot(axis,axis);
        float side=h.x*axis.y-h.y*axis.x;
        float v=saturate(along);
        float width=.097*sin(3.14159*v);
        float mask=smoothstep(-.036,.036,min(width-abs(side),min(along,1.-along)));
        shine+=mask*(1.+.5*r.y)*float3(.104,.39,.671);
    }
    float core=exp2(-norm2(n*float2(1.28,.89))*5.2);
    float3 hot=float3(3.4,2.9,1.27)*core;
    float halo=g(n.x*14.)*g(n.y*.65)+g(n.y*26.)*g(n.x*.61);
    // Two slender, tilted filaments split away from the kernel as it rises.
    [unroll] for(int j=0;j<2;j++)
    {
        float an=j*3.14159+t*1.74;
        float2 axis=rot(n,.62*sin(an*.73+1.13*j));
        float k=axis.y/1.72;
        float span=saturate(1.-k*k);
        float side=axis.x-(j==1?1.:-1.)*(span*.736+.24*k*sin(an));
        float gleam=g(side*19.)*span*g((axis.y-.72*cos(an))*1.34);
        shine+=gleam*lift*float3(.36,1.28,1.13);
    }
    return (aura+shine+hot+.32*halo*float3(.44,.81,1.))*glow;
}
