#ifndef WIND_GROVE_FINISH
#define WIND_GROVE_FINISH
sampler2D _Halo;
float _CloseLens;
float4 _WildInk;
#include "Rainbed.hlsl"

float2 poolProject(float3 origin,float3 delta,float travel)
{
    float3 loc=origin+delta*travel;
    return .5+.5*loc.xy/max(.01,loc.z);
}
float poolDepth(float depth,float along,float travel)
{
    return sqrt(max(.001,depth*depth+travel*(2.*along+travel)));
}
// Search the colour/depth plate in increasing steps, then refine only at a
// surface crossing. Sampling at the coarse step would echo high contrast edges.
float3 traceCanopy(float3 p,float3 view,float depth,float2 xy,float2 uv)
{
    float2 position=p.xz;
    float2 ripple=poolSlope(position,_Wind.x);
    float3 n=normalize(valleyNormal(position)-float3(ripple.x,0.,ripple.y));
    float3 dir=reflect(view,n);
    float grazing=1.-saturate(-dot(view,n));
    float3 glass=lerp(float3(.104,.204,.252),float3(.029,.085,.167),saturate(dir.y));
    float3 axisX=_Right/max(.0001,dot(_Right,_Right));
    float3 axisY=_Up/max(.0001,dot(_Up,_Up));
    float3 stepRay=float3(dot(dir,axisX),dot(dir,axisY),dot(dir,_Forward));
    float3 source=float3(xy,1.)*max(.01,dot(p-_Eye,_Forward));
    float lengthAlong=dot(view,dir)*depth;
    float march=.21, prior=.0;
    float2 st=uv;
    float4 scene=0.;
    float hit=0.;
    [loop] for(int j=0;j<12;j++)
    {
        st=poolProject(source,stepRay,march);
        if(any(st<=0.) || any(st>=1.) || source.z+stepRay.z*march<.1)break;
        scene=tex2Dlod(_Page,float4(st,0,0));
        float diff=poolDepth(depth,lengthAlong,march)-scene.a;
        if(diff>0. && scene.a>0.)
        {
            [unroll] for(int k=0;k<5;k++)
            {
                float mid=.5*(prior+march);
                float2 sampleUV=poolProject(source,stepRay,mid);
                float4 nearer=tex2Dlod(_Page,float4(sampleUV,0,0));
                if(nearer.a>0. && nearer.a<poolDepth(depth,lengthAlong,mid))
                {
                    march=mid;st=sampleUV;scene=nearer;
                }
                else prior=mid;
            }
            float error=poolDepth(depth,lengthAlong,march)-scene.a;
            hit=1.-smoothstep(.095+.056*march,.45+.18*march,error);
            break;
        }
        prior=march;
        march=march*1.45+.18;
    }
    float2 border=min(st,1.-st);
    float weight=smoothstep(.0,.087,min(border.x,border.y));
    float sky=step(380.,scene.a);
    float2 offset=_Pixel.xy*min(2.7,.58+.18*march);
    float3 blur=.46*scene.rgb+.27*(tex2Dlod(_Page,float4(st+offset,0,0)).rgb+tex2Dlod(_Page,float4(st-offset,0,0)).rgb);
    glass=lerp(glass,min(blur,1.37),max(hit,.69*sky)*weight);
    return glass*(.114+.58*pow(grazing,3.))*float3(.76,.91,1.);
}
float3 wetImage(float2 uv,float depth,float3 original)
{
    float2 xy=2.*uv-1.;
    float3 view=normalize(_Forward+xy.x*_Right+xy.y*_Up);
    float3 p=_Eye+depth*view;
    float bed=tex2Dlod(_Relief,float4(p.xz*.087,0,1.)).b;
    float grit=tex2Dlod(_Relief,float4(turn(p.xz,.74)*.228,0,1.4)).b;
    float wet=poolMask(p.xz,bed,grit)*(1.-smoothstep(22.,42.,depth));
    float3 reflected=0.;
    [branch] if(wet>.014)reflected=wet*traceCanopy(p,view,depth,xy,uv);
    return original+reflected;
}

float depthRidge(float2 uv,float2 offset,float z)
{
    float a=abs(tex2Dlod(_Page,float4(uv+offset,0,0)).a);
    float b=abs(tex2Dlod(_Page,float4(uv-offset,0,0)).a);
    float width=length(offset)*z;
    float cut=z-.5*(a+b);
    float reject=max(abs(z-a),abs(z-b));
    return smoothstep(.009,.12+width,cut)*(1.-smoothstep(.32,1.21+width,reject));
}
float4 grovePrint(float2 uv)
{
    float2 xy=uv*_Pixel.zw;
    float grain=noise2(xy*.108);
    float pen=max(.58,_Keyline*.79)*clamp(_Pixel.w/1010.,.72,1.48)*(.94+.12*grain);
    float2 dx=float2(_Pixel.x*pen,0.),dy=float2(0.,_Pixel.y*pen);
    float4 m=tex2D(_Page,uv);
    float z=abs(m.a);
    float3 lit=m.rgb;
    float4 left=tex2D(_Page,uv-dx), right=tex2D(_Page,uv+dx);
    float4 above=tex2D(_Page,uv+dy), below=tex2D(_Page,uv-dy);
    float3 l=left.rgb,r=right.rgb,u=above.rgb,b=below.rgb;
    float4 depths=float4(left.a,right.a,above.a,below.a);
    float4 ranges=abs(depths);
    float nearEdge=min(min(ranges.x,ranges.y),min(ranges.z,ranges.w));
    float close=1.-smoothstep(11.,82.,min(z,nearEdge));
    float jump=max(abs(ranges.x+ranges.y-2.*z),abs(ranges.z+ranges.w-2.*z));
    float silhouette=smoothstep(.014,.075,jump/max(.6,z));
    // Favour the outside edge, keeping small flowers and twigs readable.
    float outer=smoothstep(.014,.053,(z-nearEdge)/max(.8,z));
    float ink=silhouette*(.44+.56*outer)*(.12+.88*close);
    // Bilinear filtering can cancel signed ranges on the boundary between
    // soil and litter. Use the colour crease there, not a false depth cliff.
    float groundEdge=1.-step(0.,min(m.a,min(min(depths.x,depths.y),min(depths.z,depths.w))));
    ink*=1.-.74*groundEdge;
    float crease=dark(max(abs(l+r-2.*lit),abs(u+b-2.*lit)))/(.22+dark(lit));
    ink=max(ink,smoothstep(.51,1.45,crease)*(.41+.29*groundEdge)*close);
    ink*=saturate(_Keyline*1.35)*(1.-.7*step(.05,_CloseLens)*smoothstep(.9,4.9,z-_CloseLens));
    float4 tones=float4(dark(l),dark(r),dark(u),dark(b));
    float lo=min(min(tones.x,tones.y),min(tones.z,tones.w));
    float hi=max(max(tones.x,tones.y),max(tones.z,tones.w));
    float dif=hi-lo;
    float2 axis=float2(tones.z-tones.w,tones.x-tones.y);
    axis*=rsqrt(dot(axis,axis)+.0001);
    float2 tap=axis*_Pixel.xy*.741;
    float3 smoothColor=.5*(tex2D(_Page,uv+tap).rgb+tex2D(_Page,uv-tap).rgb);
    float3 pale=(l+r+u+b)*.25;
    lit=lerp(lit,lerp(smoothColor,pale,.32),.39*smoothstep(.058,.38,dif/(hi+.1)));
    lit+=clamp((m.rgb-pale)*.18,-.021,.032)*(1.-smoothstep(.025,.155,dif));
    [branch] if(z<52.)
    {
        // Opposite depth pairs cancel the slope of a planar surface.
        float radians=rnd(floor(uv*_Pixel.zw))*1.5708;
        float2 turn0=float2(cos(radians),sin(radians));
        float2 turn1=float2(turn0.y,-turn0.x);
        float2 ds=_Pixel.xy*clamp(41./z,1.7,10.);
        float cavity=depthRidge(uv,turn0*ds,z)+depthRidge(uv,turn1*ds,z);
        cavity+=.76*(depthRidge(uv,(turn0+turn1)*1.43*ds,z)+depthRidge(uv,(turn0-turn1)*1.43*ds,z));
        lit*=1.-.119*cavity*(1.-smoothstep(23.,50.,z));
    }
    [branch] if(m.a<0. && z<42.)lit=wetImage(uv,z,lit);
    if(_CloseLens>.05 && z>_CloseLens+.87)
    {
        float blur=smoothstep(.9,6.1,z-_CloseLens);
        float3 focus=0.;
        [unroll] for(int j=0;j<12;j++)
        {
            float a=2.4*j;
            float2 disc=float2(cos(a),sin(a))*(2.1*sqrt(j+.1))*_Pixel.xy;
            focus+=tex2Dlod(_Page,float4(uv+disc*blur,0,0)).rgb;
        }
        lit=lerp(lit,focus/12.,blur*.86);
    }
    float4 light=tex2D(_Veil,uv);
    float4 scatter=tex2D(_Halo,uv);
    lit+=.064*light.rgb+.074*scatter.rgb;
    float dusk=smoothstep(520.,910.,_Eye.z)-.66*smoothstep(1370.,1740.,_Eye.z);
    lit+=lerp(float3(1.39,1.05,.57),float3(.66,.88,1.24),dusk)*(.66*light.a+.14*scatter.a)*smoothstep(4.,19.,z);
    float2 pos=uv-.5;
    float mask=smoothstep(.263,.76,length(pos*float2(1.17,1.)));
    lit*=1.-mask*.19;
    if(_Rush.y>0.01 || _Rush.z>0.01 || _Rush.w>0.01)
    {
        float angle=atan2(pos.y,pos.x+.0001)*61.;
        float speed=noise2(float2(angle,length(pos)*3.-_Wind.x*4.2));
        float slash=smoothstep(.73,.89,speed)*mask*_Rush.y;
        lit+=.37*slash*float3(.83,1.,.86);
        float motes=fbm(pos*float2(6.,4.)-float2(_Wind.x*1.4,_Wind.x*.41));
        lit=lerp(lit,float3(.57,.129,.049)+.165*motes,mask*saturate(_Rush.z*(.28+1.13*motes)+.69*_Rush.w));
    }
    // Pack scene-linear lighting onto warm comic stock, with a blue-black
    // key for shadows. Do all screen and contour mixing before linear output.
    float3 x=max(0.,lit*float3(1.024,.966,.972)*.97);
    float3 a=x*(2.51*x+.03);
    float3 c=saturate(a/(x*(2.43*x+.59)+.14));
    c=LinearToSRGB(c);
    float tone=dark(c);
    float3 key=lerp(float3(.044,.058,.155),float3(.087,.041,.162),dusk);
    float3 paper=float3(1.,.96,.804);
    float3 shade=float3(.063,.084,.205);
    c=lerp(shade, c, .59+.41*smoothstep(.0,.38,tone));
    c+=float3(.018,.039,.052)*(1.-smoothstep(.12,.49,tone));
    c=lerp(c,paper,.31*smoothstep(.69,1.01,tone));
    c=printScreen(c,key,xy,tone,.304-.11*smoothstep(.61,.91,tone));
    // Short diagonal pen strokes only in the half-shadow. Avoid contouring
    // every pore of the ground or turning distant treetops into solid ink.
    float hatching=abs(frac(dot(xy,float2(.129,-.083))+.031*grain)-.5);
    float hatch=(1.-smoothstep(.011,.16,hatching))*smoothstep(.106,.27,tone)*(1.-smoothstep(.29,.49,tone));
    c=lerp(c,key,close*hatch*.17*_ScreenPrint);
    // The translucent strokes preserve the background depth buffer.
    // Suppress the silhouette of distant foliage inside their luminous cores.
    float highlight=smoothstep(.86,1.55,max(m.r,max(m.g,m.b)));
    c=lerp(c,key,saturate(ink)*.85*(1.-.92*highlight));
    // Taper each speed stroke separately. Leave the centre and HUD clear.
    float burst=1.-smoothstep(.06,.55,min(_WildInk.y,_WildInk.z));
    float speedInk=max(burst*.72,_WildInk.x);
    if(speedInk>.001)
    {
        float2 delta=pos*float2(1.3,1.);
        float r=length(delta);
        float angle=atan2(delta.y,delta.x+.00001)*28.01127;
        float seed=rnd(float2(floor(angle),19.));
        float travel=frac(seed*18.+_Wind.x*1.94);
        float head=.31+.19*travel+.13*seed;
        float taper=smoothstep(head,head+.26,r);
        float lineWidth=(.04+.27*seed)*taper;
        float side=abs(frac(angle)-.5);
        float stroke=1.-smoothstep(lineWidth,lineWidth+.064,side);
        float3 pen=seed>.77?key:lerp(paper,float3(.46,.97,1.),step(.39,seed));
        c=lerp(c,pen,stroke*speedInk*taper*(.37+.55*seed)*sin(3.14159*travel));
    }
    c+=_Patina*((rnd(floor(xy))-.5)*.089+(grain-.5)*.041)*.5;
    c=lerp(c,float3(.022,.053,.103),smoothstep(.0,1.,_Iris));
    c=lerp(c,float3(1.,.924,.716),_DawnFade);
    #if !defined(UNITY_COLORSPACE_GAMMA)
        c=SRGBToLinear(saturate(c));
    #endif
    return float4(saturate(c),1.);
}
#endif
