#ifndef TRADE_WIND_CUMULUS
#define TRADE_WIND_CUMULUS
// The noise atlas is periodic. A separate, slower pressure field breaks
// repetition, and bends the rising lobes in the prevailing wind.
sampler3D _CloudNoise;
float4 vaporCells(float3 p,float lod)
{
    return tex3Dlod(_CloudNoise,float4(p,lod));
}

float cloudDensity(float3 p,float lod,bool detail)
{
    float h=(p.y-_CloudBand.x)*_CloudBand.y;
    if(h<=0. || h>=1.)return 0.;
    float seconds=_CloudMotion.x;
    float storm=_Squall.x;
    float2 wind=float2(3.04,1.14);
    float2 q=p.xz-wind*seconds-(_Breeze.xy-float2(.8,.4))*10.;
    float pressure=noise2(q*.0038+float2(16.5,7.25));
    float height=h+.09*(pressure-.5);
    float2 shear=wind*(h*h*9.+.7*sin(seconds*.28+h*5.));
    float3 u=float3(q.x-shear.x,p.y*.91-.91*seconds,q.y-shear.y)/415.+float3(.15,.38,.24);
    float3 roll=float3(seconds*.0021,-seconds*.0019,seconds*.0013);
    float4 fray=vaporCells(u*2.64+roll,lod*.67);
    float4 n=vaporCells(u+.03*(fray.zxy-.48),lod*.78);
    float lump=.54*n.x+.36*n.y+.10*n.z;
    float growth=lerp(.44,1.,saturate(pressure*1.51-.19+storm*.54));
    float skirt=.19*(1.-smoothstep(.02,.19,height));
    float crest=.56*smoothstep(.28*growth,1.03*growth,height);
    float field=lump+.31*(pressure-.5)-.525-skirt-crest+_CloudBand.z*.78+storm*.15;
    field+=.158*(fray.y-.48)+.092*(fray.x-.5);
    [branch] if(detail && field>-.10)
    {
        float4 fine=vaporCells(u*6.87-roll*1.78,lod*.6);
        field+=.12*(fray.z-.48)+.082*(fray.w-.48)+.078*(fine.x-.5);
    }
    float boundary=smoothstep(.0,.092,h)*(1.-smoothstep(.84,1.,h));
    return smoothstep(-.009,.11,field)*boundary;
}

// A short cone towards the disc. The last sample spans a broad footprint
// and keeps the dark side of a tower stable when the sun skims its flank.
float opticalThickness(float3 p,float3 light)
{
    float optical=cloudDensity(p+light*4.,.1,false)*7.;
    optical+=cloudDensity(p+light*13.,.52,false)*12.;
    optical+=cloudDensity(p+light*30.,1.12,false)*21.;
    optical+=cloudDensity(p+light*58.,1.82,false)*32.;
    return optical;
}
float4 cloudMarch(Canvas i):SV_Target
{
    float2 q=i.uv*2.-1.;
    float3 ray=normalize(_Forward+q.x*_Right+q.y*_Up);
    float bottom=_CloudBand.x,top=bottom+rcp(_CloudBand.y);
    float slope=abs(ray.y)<.0001?.0001:ray.y;
    float2 crossing=(float2(bottom,top)-_Eye.y)/slope;
    float start=max(0.,min(crossing.x,crossing.y));
    float end=min(1040.,max(crossing.x,crossing.y));
    [branch] if(_CloudBand.w>.5)
    {
        // Never bilinearly interpolate positive land and negative wave
        // ranges. Their zero crossing otherwise cuts holes in airborne fog.
        float2 pixel=(floor(i.uv*_CloudMotion.zw)+.5)/_CloudMotion.zw;
        float depth=abs(tex2Dlod(_Source,float4(pixel,0,0)).a);
        if(depth<454.)end=min(end,depth);
    }
    // RGB holds premultiplied in-scattering, alpha is transmission.
    if(end<=start)return float4(0,0,0,1);
    float storm=_Squall.x,night=_Vista.x,dusk=_Vista.y;
    float3 light=cloudKey();
    float match=saturate(dot(ray,_Disk.xyz));
    float forward=exp2(-11.*(1.-match));
    float aureole=exp2(-102.*(1.-match));
    float3 sunlight=lerp(float3(1.015,.983,.891),float3(1.106,.714,.414),dusk);
    float3 base=lerp(float3(.243,.367,.565),float3(.247,.152,.35),dusk);
    float3 bounce=lerp(float3(.291,.347,.30),float3(.38,.21,.25),dusk);
    float3 rim=lerp(float3(.99,.874,.708),float3(1.,.50,.163),dusk);
    sunlight=lerp(sunlight,float3(.37,.646,.801),night);
    base=lerp(base,float3(.041,.074,.181),night);
    bounce=lerp(bounce,float3(.072,.156,.221),night);
    rim=lerp(rim,float3(.198,.673,1.),night);
    float3 heavy=lerp(float3(.121,.184,.303),float3(.029,.048,.122),night);
    base=lerp(base,heavy,.89*storm);
    sunlight=lerp(sunlight,float3(.58,.692,.818)*(1.-.57*night),storm*.77);
    float3 horizon=marineMist(ray);
    if(_CloudMap.w>.5)horizon=lerp(float3(.97,.604,.378),float3(.45,.275,.39),night);
    float flash=0.;
    if(_Squall.w>.001)
    {
        float sn,cs;
        sincos(_Breeze.w,sn,cs);
        flash=_Squall.w*(.14+1.3*exp2(-22.*(1.-dot(ray,normalize(float3(cs,.24,sn))))));
    }
    float count=clamp(ceil((end-start)*.166),min(24.,_CloudMotion.y),_CloudMotion.y);
    float stride=(end-start)/count;
    // Spatial jitter only. Pausing the world also freezes every sample.
    float seed=frac(52.982*frac(dot(floor(i.pos.xy),float2(.06711056,.00583715))));
    float d=start+stride*(.15+.70*seed);
    float3 rgb=0.;
    float tr=1.;
    float extinction=.136+.037*storm;
    if(_Song.x>.5)extinction*=.68*smoothstep(.066,.19,1.-match)+.035;
    float lod=clamp(log2(max(1.,stride*.112)),0.,1.35);
    [loop] for(int j=0;j<(int)count;j++,d+=stride)
    {
        float3 p=_Eye+ray*d;
        float density=cloudDensity(p,lod,true);
        [branch] if(density>.001)
        {
            float h=saturate((p.y-bottom)*_CloudBand.y);
            float sunPath=opticalThickness(p,light);
            float direct=exp2(-.119*sunPath);
            float multiple=exp2(-.032*sunPath);
            float milk=1.-exp2(-4.1*density);
            float exposure=saturate(.68*direct+.38*multiple);
            float painted=.32*smoothstep(.11,.18,exposure)+.36*smoothstep(.41,.48,exposure)+.32*smoothstep(.78,.87,exposure);
            exposure=lerp(exposure,painted,.59);
            float3 dark=base+bounce*(.067+.73*pow(h,.81)+.22*multiple)*(1.-.42*storm);
            float3 pigment=lerp(dark,sunlight,exposure*(.69+.29*milk));
            float lining=(1.-.74*milk)*(.27+.73*direct);
            pigment+=rim*(.071+.26*forward+.47*aureole)*lining*(1.-.83*storm);
            pigment+=rim*direct*(.012+.094*forward)*(.56+.44*h)*(1.-.89*storm);
            pigment+=float3(.54,.71,1.)*flash*(.28+.87*multiple);
            float haze=(.3+.35*_Squall.z)*smoothstep(225.,920.,d);
            pigment=lerp(pigment,horizon,haze);
            float absorbed=1.-exp2(-extinction*stride*density*(1.-smoothstep(720.,1040.,d)));
            rgb+=tr*absorbed*pigment;
            tr*=1.-absorbed;
            if(tr<.009)break;
        }
    }
    return float4(rgb,tr);
}

float cloudProjection(Canvas i):SV_Target
{
    float2 ground=(i.uv-.5)/_CloudMap.z+_CloudMap.xy;
    float3 light=cloudKey();
    float2 slope=light.xz/max(.15,light.y);
    float density=0.;
    [unroll] for(int j=0;j<12;j++)
    {
        float y=_CloudBand.x+(j+.5)/(12.*_CloudBand.y);
        float2 pt=ground+slope*y;
        density+=cloudDensity(float3(pt.x,y,pt.y),.93,false);
    }
    return exp2(-density*.53/max(.3,light.y));
}
float4 cloudComposite(Canvas i):SV_Target
{
    float4 c=tex2Dlod(_Source,float4(i.uv,0,0));
    return float4(cloudOver(c.rgb,i.uv),c.a);
}
#endif
