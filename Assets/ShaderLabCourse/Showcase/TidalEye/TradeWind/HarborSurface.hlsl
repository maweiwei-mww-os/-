#ifndef TRADE_WIND_HARBOR_SURFACE
#define TRADE_WIND_HARBOR_SURFACE

sampler2D _HarborShade;
float4x4 _HarborFilm;
float harborCover(float3 p,float3 n)
{
    float4 v=mul(_HarborFilm,float4(p+.081*n,1.));
    float2 uv=filmUV(v);
    float fade=1.-smoothstep(.46,.495,max(abs(uv.x-.5),abs(uv.y-.5)));
    float sum=0.;
    [unroll] for(int k=0;k<5;k++)
    {
        float a=k*2.39996;
        float2 st=uv+float2(cos(a),sin(a))*sqrt(float(k))*float2(.00051,.00061);
        float delta=tex2Dlod(_HarborShade,float4(st,0,0)).r-v.z;
        #if !UNITY_REVERSED_Z
            delta=-delta;
        #endif
        sum+=smoothstep(.00044,.0019,delta);
    }
    return fade*sum*.2;
}

// Material IDs are carried in the original mesh's UV.x. In the bay these
// small negative values do not participate in the rigging/wave simulation.
bool isHarborMaterial(float kind)
{
    return (kind<-.095 && kind>-.195) || abs(kind+.8)<.002;
}

float3 harborWindow(float3 p,float2 uv,float rim)
{
    // Light one room at a time. The sky is reflected near the top of the
    // reveal, while the deeper, lower half catches light from the quay.
    float room=noise2(float2(uv.x*.67,p.y*.29)+1.47);
    float glint=.5+.5*sin(6.*uv.x+1.34*p.y+.21*sin(p.y*8.));
    float reflectedSky=.58*smoothstep(.24,.69,noise2(float2(uv.x*.19+p.y*.164,p.y*1.58)));
    float curtains=smoothstep(.61,.94,noise2(float2(uv.x*6.9,p.y*.147)));
    float3 sea=lerp(float3(.065,.134,.177),float3(.295,.479,.519),saturate(rim*rim+reflectedSky+glint*.11));
    sea+=float3(.237,.175,.108)*curtains;
    float lantern=smoothstep(.335,.579,room+.09*noise2(float2(uv.x*5.,.041*p.y)));
    float pulse=harbourPulse(p);
    float light=saturate(.86*_Vista.x+.47*_Wind.w+.23*_Squall.x+.6*pulse);
    float amber=.51+.34*room+.11*glint+.034*sin(_Wind.x*1.79+p.x);
    float3 wick=float3(1.29,.673,.195)*amber+float3(.28,.216,.12)*room;
    return lerp(sea*(1.-.58*_Vista.x),wick*(1.-.52*curtains),light*lantern);
}

float3 harborFinish(Stroke i,float3 n,float key,float lit,float rim,float depth)
{
    float3 p=i.p;
    float2 uv=float2(dot(p.xz,float2(.967,1.071)),p.y);
    float mat=round(-100.*i.kind);
    float detail=1.-smoothstep(49.,129.,depth);
    float noise=noise2(uv*float2(.48,.69));
    float fine=noise2(uv*4.39);
    float3 base=i.c;
    float3 tint=1.;
    float stain=.67*noise+.33*fine;
    float relief=1.;
    if(mat==10.)
    {
        float streak=noise2(uv*float2(2.77,.26)+noise*.27);
        float lime=smoothstep(.45,.79,.38*streak+.62*stain);
        tint=lerp(float3(.87,.805,.77),float3(1.04,1.045,1.09),stain+.135);
        base=lerp(base,float3(.99,.852,.675),lime*.29);
        relief=.97+.07*streak-.088*smoothstep(.718,.91,streak);
    }
    else if(mat==11.)
    {
        float2 course=uv*float2(.98,2.46);
        course.x+=floor(course.y)*.486+.021*fine;
        float2 edge=abs(frac(course)-.5);
        float2 size=clamp(fwidth(course),.019,.51);
        float2 mortar=smoothstep(.469-size*.5,.482+size*.5,edge);
        float block=rnd(floor(course));
        relief=1.+detail*(.126*(block-.5)-.157*max(mortar.x,mortar.y)+.067*(fine-.47));
    }
    else if(mat==12. || mat==16.)
    {
        float timber=noise2(float2(uv.x*13.,uv.y*.93+fine));
        relief=.806+.24*timber+.09*fine;
        if(mat==16.)
        {
            float slat=uv.y*6.8;
            float grooves=.5+.5*cos(slat*6.283);
            relief*=1.01-.29*grooves*(1.-smoothstep(.35,.89,fwidth(slat)));
        }
    }
    else if(mat==13.)
    {
        float oxide=smoothstep(.35,.72,noise2(uv*.88+.202*fine));
        base=lerp(base,float3(.196,.576,.548),.18*oxide);
        float3 v=normalize(_Eye-p);
        float highlight=pow(saturate(dot(normalize(_Sun+v),n)),22.);
        base+=float3(.463,.337,.19)*highlight+.162*rim*rim;
    }
    else if(mat==14. || mat==80.)
    {
        // Sunlit leaf tips and the cooler inside of the crown.
        float leaves=noise2(uv*float2(8.,12.)+.76*fine);
        float bunch=smoothstep(.23,.77,.26*noise+.49*fine+.25*leaves);
        tint=lerp(float3(.53,.767,.823),float3(1.17,1.064,.86),saturate(n.y*.29+.27+.58*bunch));
        relief=.81+.37*bunch+.11*rim;
        if(mat==80.)base+=float3(.158,.156,.079)*smoothstep(.57,.86,leaves)*bunch;
    }
    else if(mat==15.)
    {
        // Pantiles run along the fall line of both the hips and the main roof.
        float2 tangent=normalize(float2(n.z,-n.x)+.0001);
        float2 tile=float2(dot(p.xz,tangent)*3.45,p.y*4.63);
        float2 fw=clamp(fwidth(tile),.005,.83);
        float u=frac(tile.x);
        float row=tile.y+.125*cos(u*6.283);
        float wave=.5+.5*cos(u*6.283);
        float lip=1.-smoothstep(.028,.079+fw.y,abs(frac(row+.5)-.5));
        float clay=rnd(float2(floor(tile.x),floor(row)));
        float wear=.81+.24*clay+.13*noise;
        relief=lerp(.932,wear+.158*wave-.244*lip,(1.-smoothstep(.37,1.03,max(fw.x,fw.y)))*detail);
        tint=lerp(float3(.916,.81,.77),float3(1.09,1.047,.94),noise);
    }
    else if(mat==18.)relief=.64;
    else if(mat==19.)relief=.97+.084*sin(uv.x*11.+p.z);
    base*=tint*relief;
    // The town faces away from the midday sun. Keep direct light on roof
    // planes, with soft directional fill from the sea on the shaded fronts.
    float exposure=saturate(.51+.42*n.y-.34*n.z+.16*n.x);
    float fill=.61+.31*exposure+.071*noise;
    float3 bounce=base*float3(.96,.972,1.025)*fill+float3(.012,.048,.061)*exposure;
    float drift=.5+.5*sin(1.82*p.x+.68*p.y+1.81*_Wind.x+3.4*noise);
    bounce+=float3(.034,.066,.064)*drift*(1.-smoothstep(2.,6.9,p.y));
    float3 sunlight=base*lerp(float3(1.1,1.02,.91),float3(1.25,.85,.56),_Wind.w)*(.915+.147*saturate(key));
    float3 color=lerp(bounce,sunlight,lit);
    float cover=harborCover(p,n);
    float lightFromBay=saturate(dot(n,float3(-.44,.74,-.52)));
    color*=lerp(float3(.504,.59,.707),float3(1.041,1.025,.977),1.-cover);
    color+=float3(.063,.038,.009)*lightFromBay*(1.-cover);
    color+=_Wind.w*float3(.137,.044,.006)*base*(.22+.78*exposure);
    float3 moon=base*float3(.31,.414,.62)*(.63+.47*exposure)+float3(.008,.028,.068);
    // Lamp spill around the open belfry, copper cap and arcades.
    float2 tower=p.xz-float2(-33,59);
    float falloff=exp2(-.093*dot(tower,tower));
    float bell=exp2(-.124*(p.y-23.4)*(p.y-23.4));
    moon+=float3(1.03,.54,.17)*falloff*(.72*bell+.24*smoothstep(12.,23.,p.y));
    moon+=float3(.36,.155,.038)*exp2(-.46*(p.y-4.36)*(p.y-4.36))*smoothstep(.15,.78,stain);
    float3 result=lerp(color,moon,_Vista.x);
    if(mat==17.)result=harborWindow(p,uv,rim);
    return result;
}
#endif
