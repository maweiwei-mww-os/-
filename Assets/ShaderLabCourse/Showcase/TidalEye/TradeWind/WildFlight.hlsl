#ifndef WIND_WILD_FLIGHT
#define WIND_WILD_FLIGHT
float4 _Tips[8];

struct QuillStroke
{
    float4 pos:SV_POSITION;
    float4 pigment:TEXCOORD0;
    float3 uv:TEXCOORD1;
};

QuillStroke quillVert(InputV a)
{
    QuillStroke o;
    float t=_Wind.x, dash=_Walk.z;
    float lift=1.-smoothstep(.32,1.32,_SwiftBurst.w);
    float launch=1.-smoothstep(.28,1.21,_BloomLaunch.w);
    float force=max(dash,max(launch,lift));
    float3 right=normalize(_Right),up=normalize(_Up);
    float3 amber=float3(2.8,.91,.067),ice=float3(.05,1.48,1.97);
    float3 q;
    if(a.p.z<0.)
    {
        int id=(int)a.p.y;
        float side=id<4?-1.:1.;
        float j=(float)(id&3),u=a.p.x;
        float3 tip=_Tips[id].xyz;
        float back=u*(8.55-.39*j);
        float4 path=boardTrace(_Stride.z-back);
        float3 center=float3(path.xy,_Stride.z-back);
        // Follow the actual bend in the course, with slight recoil off the feather.
        float3 delta=tip-_Stride.xyz;
        float roll=side*.52*sin(4.1*u-t*6.+.36*j);
        float fan=(1.4+.66*j+force*1.36)*u;
        q=center+delta+right*side*fan;
        q+=up*u*(.6+roll+.75*force+sin(7.*u-j*.75-6.1*t)*(.57+.56*force));
        float width=(j<.5?.079:j<1.5?.032:j<2.5?.102:.036)*(.61+1.23*force);
        width*=smoothstep(.0,.11,u+.022)*(1.-u*u);
        q+=up*width*a.wind.y+right*a.wind.y*width*.17*side;
        o.uv=float3(u,a.wind.y,-1.);
        float3 dye=lerp(ice,amber,(j==1. || j==2.)?.97:.0);
        float alpha=(.76+.24*force)*(1.-smoothstep(.33,1.,u))*smoothstep(.29,.94,_Walk.w);
        alpha*=1.-smoothstep(.3,.67,path.z);
        o.pigment=float4(dye,alpha*(1.-.83*_Walk.x));
    }
    else
    {
        float i=a.p.x,f=a.p.y,h=a.p.z;
        float angle=f*6.2831853;
        float life,size,alpha;
        float3 dye;
        float spin=t*(1.3+f*2.)+h*17.;
        if(_CourierFlash.w>.001 && h<.135)
        {
            float phase=angle+t*3.9;
            float radius=.33+.67*i;
            q=_CourierFlash.xyz+radius*(right*cos(phase)+up*sin(phase));
            alpha=_CourierFlash.w;
            size=.05+.11*h+.09*i;
            dye=lerp(ice,amber,step(.6,i));
            i*=.32;
        }
        else if(h<.39)
        {
            // The first pulse follows a fixed world point. Waiting for launch leaves
            // a separate, quiet spiral at the courier's feet.
            float age=min(1.8,_BellCall.w);
            life=saturate((age-.21*i)*(.67+.38*f));
            float radius=.41+(1.-(1.-life)*(1.-life))*(1.68+6.*i);
            angle+=life*2.4;
            q=_BellCall.xyz+float3(radius*cos(angle),.15+life*(1.-life)*(4.+16.*h),radius*sin(angle));
            alpha=smoothstep(.0,.13,life)*(1.-smoothstep(.53,1.,life));
            if(h<.081 && _SkyDash.w>.5)
            {
                life=frac(t*.48+i);
                angle+=life*4.6;
                q=_Stride.xyz+float3(1.16*cos(angle),.11+life*2.2,1.16*sin(angle));
                alpha=sin(3.14159*life);
            }
            size=.043+.17*i;
            dye=lerp(ice,amber,_SkyDash.y*step(.24,f));
        }
        else if(h<.73)
        {
            // A double helix of wind seeds unfurls around the bird encounter.
            float age=min(_SwiftBurst.w,_BloomLaunch.w);
            float3 from=_SwiftBurst.w<_BloomLaunch.w?_SwiftBurst.xyz:_BloomLaunch.xyz;
            life=saturate((age-.27*f)*(.72+.33*i));
            float trail=1.-pow(1.-life,3.);
            angle=3.14159*step(.56,h)+11.2*life+3.*f+i;
            float radius=1.46+4.44*trail+1.85*i;
            q=lerp(from,_Stride.xyz,trail*.94);
            q+=float3(cos(angle)*radius,life*(10.-6.*life)+i*2.2-1.,sin(angle)*radius+1.3);
            alpha=smoothstep(.0,.09,life)*(1.-smoothstep(.54,1.,life));
            size=.084+.23*i;
            dye=lerp(amber,float3(2.18,.099,.025),step(.61,h));
            spin=angle;
        }
        else
        {
            // Broken flecks of ink caught in the leading edge of the slipstream.
            life=frac(i+t*(1.47+.57*h));
            float radius=3.6+life*4.8+1.73*i;
            q=_Stride.xyz+right*(cos(angle)*radius)+up*(1.56+sin(angle)*radius*.71);
            q+=_Forward*(7.9-14.8*life);
            size=(.06+.17*i)*(.49+1.55*dash);
            alpha=force*sin(life*3.14159);
            dye=lerp(ice,amber,step(.83,h));
            spin=angle;
        }
        float2 uv=a.wind;
        float2 axis=float2(cos(spin),sin(spin));
        float2 offset=size*(uv.x*axis+uv.y*axis.yx*float2(-.47,.47));
        q+=right*offset.x+up*offset.y;
        o.uv=float3(uv,i);
        // Ease out the motes between the camera and the character's silhouette.
        float3 hero=_Stride.xyz+float3(0.,1.5,0.)-_Eye;
        float along=dot(q-_Eye,hero)/max(.01,dot(hero,hero));
        float away=length(q-_Eye-along*hero);
        alpha*=lerp(smoothstep(.46,1.47,away),1.,smoothstep(.91,1.1,along));
        o.pigment=float4(dye,alpha*smoothstep(1.4,3.9,distance(q,_Eye)));
    }
    o.pos=mul(_Film,float4(q,1.));
    return o;
}

float4 quillFrag(QuillStroke i):SV_Target
{
    float2 v=i.uv.xy;
    float3 dye=i.pigment.rgb;
    float opacity=i.pigment.a;
    float3 paper=float3(3.57,2.85,1.72);
    float3 ink=float3(.041,.026,.097);
    if(i.uv.z<0.)
    {
        float edge=abs(v.y);
        dye=lerp(dye,paper,.86*(1.-smoothstep(.1,.42,edge)));
        dye=lerp(dye,ink,smoothstep(.68,.84,edge));
        opacity*=1.-smoothstep(.9,1.,edge);
    }
    else if(i.uv.z<.33)
    {
        float star=abs(v.x)*.73+abs(v.y)*.58+abs(v.x*v.y)*5.;
        opacity*=1.-smoothstep(.62,.76,star);
        dye=lerp(paper,dye,smoothstep(.05,.56,star));
    }
    else
    {
        float curve=v.y+.26*(v.x*v.x-.27);
        float outline=abs(curve)+v.x*v.x+.1*v.x;
        opacity*=1.-smoothstep(.66,.86,outline);
        dye=lerp(dye*.57,dye,step(0.,curve));
        dye=lerp(dye,paper,1.-smoothstep(.01,.116,abs(curve)));
        dye=lerp(dye,ink,smoothstep(.54,.73,outline));
    }
    return float4(dye,opacity);
}
#endif
