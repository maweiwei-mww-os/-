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
    // A constant prevailing current advects the field. Gusts only bend it
    // locally, so a change in heading cannot teleport a day-old cloud.
    float2 q=p.xz-wind*seconds-(_Breeze.xy-float2(.8,.4))*(10.+h*13.);
    float pressure=noise2(q*.0038+float2(16.5,7.25));
    float height=h+.067*(pressure-.5);
    float growth=lerp(.42,1.,saturate(pressure*1.48-.16+storm*.56+_CloudBand.z*.42));
    // The vertical profile vanishes before the top of a low-pressure cell.
    // This test also culls light-cone probes that leave a cumulus tower.
    [branch] if(height>=growth+.07)return 0.;
    float2 shear=wind*(h*h*11.+.75*sin(seconds*.28+h*5.));
    float3 u=float3(q.x-shear.x,p.y*.91-.91*seconds,q.y-shear.y)/415.+float3(.15,.38,.24);
    float3 roll=float3(seconds*.0021,-seconds*.0019,seconds*.0013);
    // Integrating a cone averages the high-frequency erosion and curl.
    // The projection and distant sun probes need just the broad RGBA volume.
    float4 fray=.48;
    if(detail)fray=vaporCells(u*2.64+roll,lod*.74);
    float4 n=vaporCells(u+.026*(fray.zxy-.48),lod*.78);
    float lump=.56*n.x+.35*n.y+.09*n.z;
    float skirt=.218*(1.-smoothstep(.018,.184,height));
    float crest=.54*smoothstep(.30*growth,1.04*growth,height);
    float field=lump+.36*(pressure-.5)-.549-skirt-crest+_CloudBand.z*.78+storm*.178;
    field+=.142*(fray.y-.48)+.094*(fray.x-.48);
    [branch] if(detail && field>-.158 && field<.28)
    {
        float4 fine=vaporCells(u*6.87-roll*1.78,lod*.84);
        float erosion=.116*(fray.z-.48)+.071*(fray.w-.48)+.075*(fine.x-.5)+.034*(fine.y-.5);
        field+=erosion;
    }
    float boundary=smoothstep(.0,.115,h)*(1.-smoothstep(.83,1.,h));
    boundary*=1.-smoothstep(growth-.065,growth+.07,height);
    return smoothstep(-.036,.14,field)*boundary;
}

// A short cone towards the disc. The last sample spans a broad footprint
// and keeps the dark side of a tower stable when the sun skims its flank.
float opticalThickness(float3 p,float3 light)
{
    float optical=cloudDensity(p+light*4.,.1,false)*8.;
    optical+=cloudDensity(p+light*16.,.59,false)*16.;
    optical+=cloudDensity(p+light*39.,1.48,false)*29.;
    optical+=cloudDensity(p+light*74.,2.16,false)*39.;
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
    float3 sunlight=lerp(float3(1.018,.997,.923),float3(1.106,.734,.485),dusk);
    float3 base=lerp(float3(.239,.342,.521),float3(.24,.169,.35),dusk);
    float3 bounce=lerp(float3(.358,.399,.359),float3(.47,.265,.291),dusk);
    float3 rim=lerp(float3(.99,.874,.708),float3(1.,.50,.163),dusk);
    sunlight=lerp(sunlight,float3(.345,.47,.649),night);
    base=lerp(base,float3(.052,.073,.147),night);
    bounce=lerp(bounce,float3(.086,.142,.197),night);
    rim=lerp(rim,float3(.651,.747,.929),night);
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
    float count=clamp(ceil((end-start)*.157),min(20.,_CloudMotion.y),_CloudMotion.y);
    float stride=(end-start)/count;
    // Spatial jitter only. Pausing the world also freezes every sample.
    float seed=frac(52.982*frac(dot(floor(i.pos.xy),float2(.06711056,.00583715))));
    float d=start+stride*(.255+.49*seed);
    float3 rgb=0.;
    float tr=1.;
    float extinction=.122+.048*storm;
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
            float direct=exp2(-.133*sunPath);
            float multiple=exp2(-.033*sunPath);
            float milk=1.-exp2(-4.1*density);
            // Continuous transmittance avoids bands on backlit lobes. A broad
            // diffuse term fills the core, the short cone shapes the silver rim.
            float exposure=saturate(.58*direct+.46*multiple);
            float3 dark=base+bounce*(.044+.68*sqrt(h)+.19*multiple)*(1.-.45*storm);
            float3 pigment=lerp(dark,sunlight,exposure*(.63+.35*milk));
            float lining=(1.-.67*milk)*(.16+.84*direct);
            pigment+=rim*(.051+.26*forward+.36*aureole)*lining*(1.-.83*storm);
            pigment+=rim*direct*(.011+.076*forward)*(.56+.44*h)*(1.-.89*storm);
            pigment+=float3(.54,.71,1.)*flash*(.28+.87*multiple);
            float haze=(.3+.35*_Squall.z)*smoothstep(225.,920.,d);
            pigment=lerp(pigment,horizon,haze);
            float absorbed=1.-exp2(-extinction*stride*density*(1.-smoothstep(720.,1040.,d)));
            rgb+=tr*absorbed*pigment;
            tr*=1.-absorbed;
            if(tr<.014)break;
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
