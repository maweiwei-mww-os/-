#ifndef TRADE_WIND_TIDES
#define TRADE_WIND_TIDES

// Use a separate palette for the miniature world. Heights are still world metres.
float4 tidePigment(Stroke i,float depth)
{
    float t=_Wind.x;
    float amber=1.-step(.5,abs(_Hall.x-2.));
    float night=step(2.5,_Hall.x);
    float3 n=normalize(i.n+1e-6);
    n=dot(n,_Eye-i.p)<0?-n:n;
    float3 base=i.c;
    float d=depth*.5;
    float shade=shadow(i.p+n*.06);
    float light=smoothstep(-.06,.06,dot(n,_Sun))*(1.-.94*shade);
    float3 halfTone=lerp(float3(.53,.691,.796),float3(.72,.47,.54),amber);
    halfTone=lerp(halfTone,float3(.34,.32,.641),night);
    float3 diffuse=lerp(float3(1.,1.,.965),float3(1.12,.93,.78),amber);
    diffuse=lerp(diffuse,float3(.91,.83,1.05),night);
    float3 c=base*lerp(halfTone,diffuse,.12+.88*light);
    c+=float3(.045,.046,.076)*(1.-light);
    float warmMetal=step(.84,base.r)*step(.53,base.g)*step(base.b,.55);
    c+=warmMetal*float3(.09,.075,.01)*(.7+night);
    if(i.kind< -2.5) return float4(base,-d); // windborne petals
    if(i.kind<-.5)
    {
        float2 st=i.p.xz;
        if(i.kind< -1.5) st=float2(i.p.x+i.p.z,i.p.y+t*4.);
        float scud=noise2(st*float2(2.2,1.4)+t*float2(.95,-1.5));
        float lace=noise2(st*float2(1.64,3.4)+float2(-1.66,.89)*t);
        float3 dry=lerp(float3(.16,.244,.33),float3(.201,.159,.329),night);
        dry+=.056*smoothstep(.57,.61,scud);
        float3 water=lerp(float3(.006,.681,.787),float3(.055,.793,.995),night);
        water=lerp(water,float3(.021,.554,.701),.4*amber);
        water+=smoothstep(.41,.47,scud)*float3(.035,.219,.091);
        water=lerp(water,float3(.852,1.,.923),smoothstep(.72,.772,.61*scud+.48*lace));
        float wet=i.kind< -1.5?1.:_Valve.x;
        c=lerp(dry,water,wet);
        if(i.kind< -1.5) c+=float3(.52,.205,.093)*step(.56,lace);
        return float4(c,d);
    }
    if(_Valve.z>.5)
    {
        c*=1.-.18*(1.-smoothstep(.1,2.6,i.p.y));
        // A wet stone catches bounced light from the live stream.
        c+=float3(.0,.129,.132)*_Valve.x*step(2.6,i.p.y);
        if(_Valve.z>1.5)
        {
            float3 glaze=_Valve.z<2.5?float3(.13,.824,.824):_Valve.z<3.5?float3(.96,.301,.204):
                         _Valve.z<4.5?float3(.14,.893,.923):float3(.997,.318,.742);
            if(base.b>.57 && base.r>.65) c=lerp(c,glaze,.52);
            if(base.r<.4 && base.g<.34 && base.b>.37) c=glaze*.77;
            if(base.r>.95 && base.g<.5 || base.g>.81 && base.r<.35) c=glaze*1.26;
            if(_Valve.y>0) c+=glaze*.23*_Valve.y;
        }
    }
    if(base.b>.78 && base.g>.83 && base.r<.89 && i.p.y<7. && _Valve.z<.5)
    {
        float flow=noise2(float2(i.p.x*3.6,i.p.y*1.1+t*3.7));
        c=lerp(c,float3(.92,1.,.982),smoothstep(.59,.63,flow));
    }
    c+=_Valve.y*lerp(float3(.144,.118,.045),float3(.27,.148,.0),_Valve.w);
    c+=_Valve.y*warmMetal*float3(.17,.137,.047);
    if(_Valve.w>.1) c=lerp(c,float3(1.,.686,.096),.23+.115*cos(t*6.));
    c=lerp(c,float3(.187,.867,.813),.19*(1-smoothstep(.15,.76,i.p.y)));
    return float4(saturate(c),d);
}

float tidalRing(float offset,float width)
{
    return 1.-smoothstep(width,width+.056,abs(offset));
}

float4 lagoon(Stroke i)
{
    float2 p=i.p.xz;
    float t=_Wind.x;
    float r=length(p);
    float theta=atan2(p.x,p.y+.00001);
    float amber=1.-step(.5,abs(_Hall.x-2.));
    float night=step(2.5,_Hall.x);
    float2 st=p*.38;
    float a=noise2(st*.41+t*.044);
    float b=noise2(st+float2(t*.2,a*2.5));
    float foam=noise2(st*float2(1.8,5.5)+float2(b*1.8-t*.42,t*.58));
    float shelf=r+2.35*a+1.72*b+.47*cos(theta*5.+t*.47);
    float3 deep=lerp(float3(.035,.36,.482),float3(.37,.21,.412),amber);
    float3 jade=lerp(float3(.092,.761,.742),float3(.987,.585,.394),amber);
    float3 shallow=lerp(float3(.624,.917,.811),float3(1.,.84,.558),amber);
    deep=lerp(deep,float3(.079,.068,.229),night);
    jade=lerp(jade,float3(.223,.215,.564),night);
    shallow=lerp(shallow,float3(.23,.572,.755),night);
    float dist=shelf/(_Hall.y+9.);
    float3 c=lerp(shallow,jade,smoothstep(.38,.94,dist));
    c=lerp(c,deep,smoothstep(.78,1.74,dist));
    c+=.106*(b-.5)+.038*(foam-.49);
    c+=float3(.052,.06,.06)*smoothstep(.53,.59,a+b*.28);
    c+=float3(.138,.158,.11)*smoothstep(.721,.764,foam)*smoothstep(.25,.44,b);
    if(amber>.5)
    {
        float sunset=abs(dot(p,float2(.74,.67))-16.+1.86*(b-.5)+.59*sin(.32*t+p.y));
        float glint=1-smoothstep(0.,9.,sunset);
        c+=float3(.24,.33,.17)*glint;
        c=lerp(c,float3(1.,.963,.626),glint*smoothstep(.58,.65,foam));
        float2 ripple=p+float2(13.,6.);
        float pad=length(ripple);
        c+=float3(.086,.153,.081)*smoothstep(.94,.99,cos(pad*4.-1.74*t))*(1.-smoothstep(2.,12.,pad));
    }
    if(night>.5)
    {
        float2 orbit=turn(p,.018*t);
        float filaments=fbm(.115*orbit+3.65);
        float nebula=abs(orbit.y+.34*orbit.x+8.*sin(orbit.x*.089)+7.*filaments-7.);
        float band=1.-smoothstep(.0,13.,nebula);
        float3 space=lerp(float3(.032,.029,.144),float3(.155,.115,.398),filaments);
        space+=band*filaments*lerp(float3(.008,.753,.788),float3(.704,.135,.771),smoothstep(-18.,16.,orbit.x));
        float2 dust=orbit*3.6;
        float dustMask=step(.81,rnd(floor(dust)))*(1-smoothstep(.02,.195,length(frac(dust)-.5)));
        space+=dustMask*(.24+.67*band);
        float finale=smoothstep(.03,.92,_Hall.w);
        c=lerp(c,space,.75+.25*finale);
        float helix=abs(sin(theta*3.+r*.173-t*.42));
        c+=float3(.074,.519,.546)*finale*smoothstep(.73,1.,helix)*smoothstep(12.,27.,r);
    }
    // Reflection and contact shadow share the same light and mirror passes as the ship.
    float2 uv=filmUV(mul(_Film,float4(i.p,1)));
    float2 ru=uv+float2(foam-.5,b-.5)*.023;
    float4 reflection=tex2D(_Mirror,saturate(ru));
    c=lerp(c,reflection.rgb,(.29-.17*night)*reflection.a);
    c*=1.-.37*shadow(i.p);
    float rim=_Hall.y*1.41+2.65;
    float ticks=step(.77,frac(theta*20.371833));
    float dial=tidalRing(r-rim,.04)+tidalRing(r-rim-.49,.026);
    dial+=ticks*step(abs(r-rim-.24),.21);
    float rays=abs(frac(theta*1.27323954+.5)-.5);
    dial+=step(rays,.013)*smoothstep(rim,rim+.52,r)*(1-smoothstep(rim+.59,rim+1.5,r));
    c=lerp(c,float3(1.,.903,.604),saturate(dial)*.53);
    // Spreading waves from the stone garden and the gate opening.
    float ring=tidalRing(shelf-_Hall.z*(_Hall.y+21.),.24)*(1.-smoothstep(.7,1.,_Hall.z));
    ring+=tidalRing(shelf-_Hall.w*(_Hall.y+29.),.18)*step(.001,_Hall.w)*(1-smoothstep(.74,1.,_Hall.w));
    c=lerp(c,float3(1.,.968,.745),saturate(ring));
    float2 speck=p*1.73;
    float2 cell=floor(speck);
    float seed=rnd(cell);
    float2 q=abs(frac(speck)-.5);
    float star=1.-smoothstep(.042,.114,min(q.x,q.y)+max(q.x,q.y)*.26);
    float wink=saturate(1.38*sin(t*2.+seed*128.)-.35);
    c+=float3(.76,.82,.75)*star*wink*step(.94-.085*night,seed);
    return float4(saturate(c),-.5*distance(i.p,_Eye));
}
#endif
