#ifndef WIND_CHAPTER_FIVE
#define WIND_CHAPTER_FIVE
// World space on all three plates. InkMesh tags are decoded before interpolation.
float4 _Stride, _Rush, _Trace, _Draft;
float4 _Walk, _BellCall, _BloomLaunch, _SwiftBurst, _SkyDash;
float4 _Soles[2], _Steps[2];
float4 _CourierFlash;
float _Hero;
float canyonCenter(float z){return 15.*sin(z*.009)+8.*sin(z*.021);}
float duskFactor(){return smoothstep(520.,910.,_Stride.z)-.66*smoothstep(1370.,1740.,_Stride.z);}


#include "Moonstone.hlsl"
#include "Rainbed.hlsl"
float4 _Ruts[32], _Skate, _BriarHit;
// Coordinates are pinned to the trail. After the rider passes, each leaf
// has its own delayed recoil rather than following the board's current yaw.
float4 boardTrace(float z)
{
    float sampleZ=min(z,_Stride.z)/_Skate.x;
    int j=(int)floor(sampleZ);
    float4 a=_Ruts[j&31];
    float4 b=_Ruts[(j+1)&31];
    float f=frac(sampleZ);
    float head=(_Stride.z/_Skate.x)-floor(sampleZ);
    if(head<1.)
    {
        b=float4(_Stride.xy,_Wind.x,_Wind.y*_Skate.y);
        f=saturate(f/max(.001,head));
    }
    float4 h=lerp(a,b,f);
    h.z=max(0.,_Wind.x-h.z);
    h.w*=smoothstep(-22.,-17.,z-_Stride.z)*(1.-smoothstep(.48,.83,h.z));
    return h;
}
float _TerrainLayer;
struct GroveStroke
{
    float4 pos:SV_POSITION;
    float3 p:TEXCOORD0;
    float3 n:TEXCOORD1;
    float3 c:TEXCOORD2;
    float kind:TEXCOORD3;
    float3 local:TEXCOORD4;
    float2 uv:TEXCOORD5;
};

GroveStroke cragVert(InputV a)
{
    GroveStroke o;
    float flag=a.wind.x;
    float t=_Wind.x;
    float3 p=mul(unity_ObjectToWorld,float4(a.p,1)).xyz;
    float3 n=normalize(mul(a.n,(float3x3)unity_WorldToObject)+1.e-7);
    float3 c=a.c.rgb;
    float tag=0.;
    if(abs(flag-1.)<.01)tag=1.;
    if(abs(flag-3.)<.01)tag=3.;
    if(flag>=7.)tag=flag;
    if(flag>=20. && flag<=21.)
    {
        float drop=saturate(flag-20.);
        float drift=cos(.48*p.x+.43*p.z-t*.76);
        float wave=sin(3.42*p.y+t*14.+p.x*.87);
        p.xz+=drop*float2(.42*drift+.11*wave,.14*wave-.39*drift);
    }
    if(abs(flag-2.)<.01 || (flag>=8. && flag<10.) || flag==17.)
    {
        float3 s=p-_Stride.xyz;
        float wave=dot(p.xz,float2(.38,.57));
        float flex=.48*sin(wave-3.14*t)+.19*sin(wave*2.-t*4.92);
        float gust=sin(.17*p.x+.225*p.z-1.54*t+.65*sin(t*.4));
        p.xz+=float2(.18,.084)*(.18+flex+gust*.68);
        p.y+=.047*sin(.94*wave-t*4.25);
        [branch] if(s.z<4. && s.z>-22. && abs(s.x)<17.)
        {
            float4 tile=boardTrace(p.z);
            float2 dif=p.xy-tile.xy;
            float edge=1.-smoothstep(.48,3.45,length(dif*float2(1.,.72)));
            float kick=tile.w*edge*(1.-smoothstep(0.,3.65,s.z));
            float spring=exp2(-5.9*tile.z)*cos(16.*tile.z);
            float age=t-_Touchdown.z;
            float2 center=p.xz-_Touchdown.xy;
            float wavefront=gaussian((length(center)-age*7.)*1.43)*_Touchdown.w*saturate(1.-age*1.16);
            p.xz+=float2(clamp(dif.x*1.62,-1.,1.)*.89,.52)*spring*kick;
            p.xz+=.47*wavefront*center/max(.21,length(center));
            p.y-=.51*kick*spring+.32*wavefront;
            c+=float3(.08,.49,.22)*(kick*exp2(-3.6*tile.z)+wavefront)*.62;
        }
        c*=1.03+.075*flex;
    }

    if((flag>=7. && flag<9.5) || flag==17. || abs(flag-2.)<.01)
    {
        float3 delta=p-_Stride.xyz;
        float stepAside=_Walk.x*(1.-smoothstep(.17,1.53,length(delta*float3(1.,.43,1.))));
        p.xz+=delta.xz*.88*stepAside;
        p.y-=.36*stepAside;
        if(_BellCall.w<1.72)
        {
            float3 d=p-_BellCall.xyz;
            float radius=length(d);
            float after=_BellCall.w-radius/10.6;
            float bend=smoothstep(-.095,.05,after)*exp2(-5.5*abs(after))*cos(14.*after);
            bend*=1.-smoothstep(10.,16.,radius);
            p.xz+=.94*d.xz/max(.3,radius)*bend;
            p.y-=.35*bend;
            c+=float3(.08,.4,.32)*saturate(bend);
        }
    }
    o.local=a.p;o.uv=a.wind;
    o.p=p;o.n=n;o.c=c;o.kind=tag;
    o.pos=mul(_Film,float4(p,1));
    return o;
}
Stroke cragShadow(InputV a)
{
    GroveStroke k=cragVert(a);
    Stroke o=(Stroke)0;
    o.pos=mul(_LightFilm,float4(k.p,1));
    if(k.kind>=20. && k.kind<=21.)o.pos=float4(0.,0.,-1.,1.);
    return o;
}

float forestShadow(float3 p,float3 n)
{
    float4 v=mul(_LightFilm,float4(p+.034*n,1.));
    float2 st=filmUV(v);
    float fade=saturate((.5-max(abs(st.x-.5),abs(st.y-.5)))*16.);
    float4 tap;
    float2 ofs=float2(.47,1.21)/2048.;
    tap.x=tex2Dlod(_Shade,float4(st+ofs.xy,0,0)).r;
    tap.y=tex2Dlod(_Shade,float4(st-ofs.xy,0,0)).r;
    tap.z=tex2Dlod(_Shade,float4(st+float2(-ofs.y,ofs.x),0,0)).r;
    tap.w=tex2Dlod(_Shade,float4(st+float2(ofs.y,-ofs.x),0,0)).r;
    #if UNITY_REVERSED_Z
        tap-=v.z;
    #else
        tap=v.z-tap;
    #endif
    return dot(smoothstep(.00025,.00065,tap),.25)*fade;
}

float3 stratum(float3 p,float3 n,inout float3 normal)
{
    float3 wt=abs(n);wt*=wt;wt*=wt;
    wt/=max(.001,wt.x+wt.y+wt.z);
    float4 hx=tex2D(_Relief,p.zy*float2(.058,.103))-.5;
    float4 hy=tex2D(_Relief,p.xz*.071)-.5;
    float4 hz=tex2D(_Relief,p.xy*float2(.058,.103))-.5;
    float3 grad=wt.x*float3(0.,hx.y,hx.x)+wt.y*float3(hy.x,0.,hy.y)+wt.z*float3(hz.x,hz.y,0.);
    normal=normalize(n-.94*(grad-n*dot(n,grad)));
    float2 stone=hx.zw*wt.x+hy.zw*wt.y+hz.zw*wt.z;
    float bend=p.y*.44+p.z*.024+.29*sin(.21*p.x+.054*p.z)+stone.x*.26;
    float layer=noise2(float2(bend,p.x*.046+p.z*.014));
    float band=noise2(float2(bend*6.2+.52*layer,.17*p.x+.14*p.z));
    float moss=smoothstep(.14,.68,normal.y+.56*stone.x+.53*(layer-.41));
    float3 ochre=lerp(float3(.72,.81,1.04),float3(1.56,1.06,.78),smoothstep(.27,.79,layer));
    float3 rock=lerp(ochre,float3(.59,1.56,.75),moss);
    return max(.17,.81+stone.x*1.38+stone.y*.29+.49*(layer-.56)+.44*band)*rock;
}

// Linear-light shading. Keep surface frequencies relative to the object for moving limbs.
float4 cragFrag(GroveStroke i):SV_Target
{
    float3 p=i.p;
    float3 V=normalize(_Eye-p);
    float distanceToEye=length(_Eye-p);
    float3 n=normalize(i.n+1.e-7); n=dot(n,V)<0.?-n:n;
    float3 base=saturate(i.c);base=base*base;
    float3 emission=0.;
    float3 f0=.036;
    float rough=.69;
    float dusk=duskFactor();
    float2 rel=p.xz-_Stride.xz;
    float lane=p.x-canyonCenter(p.z);
    float k=i.kind,face=abs(i.uv.y);
    bool leaf=k>=6.99 && k<9.5;
    bool soil=abs(k-3.)<.01;
    bool glow=abs(k-1.)<.01;
    bool metal=false;
    bool fall=k>=19.99 && k<=21.01;
    // Preserve the near edge of the canopy, but clear the line of sight to
    // the rider. The light pass still sees intact foliage.
    if(_Hero<.5 && !soil && distanceToEye<12.)
    {
        float3 look=_Stride.xyz+float3(0.,1.31,0.)-_Eye;
        float depth=dot(p-_Eye,look)/max(.001,dot(look,look));
        float axis=length((p-_Eye)-look*depth);
        float clear=(1.-smoothstep(.65,.89,depth))*(1.-smoothstep(1.4,2.45,axis));
        float adjacent=1.-smoothstep(2.,3.45,distanceToEye);
        float fade=max(clear,adjacent);
        if(fade>.001)clip(.75+.25*rnd(floor(i.pos.xy))-fade);
    }
    float pulse=sin(.83*p.y+p.x*.49+p.z*.34+1.87*_Wind.x);
    float contact=1.;
    float localLight=0.;
    [branch] if(_Hero>.5)
    {
        float2 uv=i.local.xy+float2(.42,.84)*i.local.z;
        float4 pore=tex2D(_Relief,uv*1.42);
        float2 fibril=uv*float2(241.,395.);
        float warp=sin(fibril.x+.82*sin(fibril.y))*sin(fibril.y);
        warp*=1.-smoothstep(.79,3.82,max(fwidth(fibril.x),fwidth(fibril.y)));
        float detail=pore.b-.5;
        base*=.86;
        if(abs(k-10.)<.2)
        {
            float thread=sin(uv.y*438.+sin(uv.x*63.)*.61)*(1.-smoothstep(.6,3.,fwidth(uv.y)*438.));
            base*=1.+.19*warp+detail*.46+.065*thread;
            rough=.78;
            emission+=base*.098*pow(1.-saturate(dot(n,V)),2.);
        }
        else if(abs(k-11.)<.2)
        {
            rough=.27+.18*detail;f0=lerp(.083,base,.92);
            metal=true;
            base*=.49;
        }
        else if(abs(k-12.)<.2)
        {
            rough=.47+detail*.36;
            base*=.89+.24*pore.a+.72*detail;
        }
        else if(abs(k-13.)<.2)
        {
            rough=.37;f0=float3(.043,.068,.089);
            base*=1.+.116*warp+.49*detail;
            emission+=.13*base;
        }
        else if(abs(k-14.)<.2)
        {
            rough=.55;
            emission+=float3(.103,.031,.012)*saturate(1.-dot(n,V));
        }
        n=normalize(n+(pore.rgg-.5)*.085);
        contact=.61+.39*saturate((p.y-_Stride.y)*.87);
    }
    else if(soil)
    {
        float2 uv=p.xz;
        float4 bed=tex2D(_Relief,uv*.087);
        float4 coarse=tex2D(_Relief,turn(uv,.74)*.228);
        float4 pebbles=tex2D(_Relief,uv*.874);
        float2 slope=.61*(bed.xy-.5)+.32*(coarse.xy-.5)+.21*(pebbles.xy-.5);
        float banks=smoothstep(2.5,6.5,abs(lane)+2.81*(coarse.z-.5));
        float path=1.-banks;
        float wear=bed.z*.47+coarse.z*.38+.15*pebbles.z;
        float wet=poolMask(uv,bed.b,coarse.b);
        float stain=noise2(uv*float2(.8,.36)+coarse.xy*1.46);
        float patches=smoothstep(.38,.78,stain+.71*(bed.z-.5)+.42*banks);
        float chips=smoothstep(.59,.77,pebbles.b+.22*(stain-.44));
        float fine=tex2D(_Relief,uv*2.81).b;
        slope*=1.45-.87*wet;
        slope+=wet*poolSlope(uv,_Wind.x);
        n=normalize(n-float3(slope.x,0.,slope.y));
        rough=lerp(.81-.22*chips,.29,wet);
        f0=lerp(.028,float3(.039,.048,.053),wet);
        float3 silt=lerp(float3(.102,.074,.062),float3(.165,.174,.157),stain);
        base=lerp(base,silt,path*.68);
        base=lerp(base,float3(.047,.113,.049),.73*patches*(.41+.59*banks));
        base*=clamp(.61+1.86*(wear-.47)+.24*bed.a+.15*pebbles.a+.35*(fine-.51),.28,1.53);
        base*=.79+.21*smoothstep(.016,.092,bed.a);
        base+=float3(.083,.078,.069)*chips*(.33+.67*pebbles.a);
        base*=1.-wet*.63;
        float filaments=1.-smoothstep(.0,.065,bed.a);
        float pulseEdge=sin(uv.y*.46+_Wind.x*.93+uv.x*.16+coarse.z*4.);
        emission+=float3(.006,.067,.083)*filaments*patches*coarse.b*(.55+.44*pulseEdge);
        emission+=float3(.004,.022,.014)*banks*coarse.b;
        float board=length(rel*float2(1.26,.71));
        float touch=1.-smoothstep(.17,2.85,_Trace.w);
        contact=(1.-.81*gaussian(board)*touch)*lerp(.92,1.,pebbles.w);
        localLight=exp2(-.84*board*board)*touch*(1.-_Walk.x);
        emission+=float3(.003,.145,.21)*localLight*(.58+.13*pulse);
        [branch] if(_Walk.x>0. && dot(rel,rel)<36.)
        {
            [unroll] for(int shoe=0;shoe<2;shoe++)
            {
                float3 foot=p-_Soles[shoe].xyz;
                foot.y*=1.91;
                float shadow=exp2(-16.*dot(foot,foot));
                contact*=1.-.87*_Walk.x*shadow;
                float4 plant=_Steps[shoe];
                float age=_Wind.x-plant.z;
                float r=length(p.xz-plant.xy);
                float wave=gaussian((r-.063-1.84*age)*25.)+.43*gaussian((r-1.53*age+.1)*37.);
                float strength=plant.w*saturate(1.-age*1.5)*_Walk.x;
                emission+=float3(.09,.65,.81)*wave*strength*(.17+.83*wet);
                contact*=1.-.36*gaussian(r*5.)*strength;
            }
        }
        [branch] if(rel.y<.2 && rel.y>-22.)
        {
            float4 cut=boardTrace(p.z);
            float dist=abs(p.x-cut.x);
            float mask=cut.w*smoothstep(.0,.55,-rel.y);
            float edgeCut=dist-.32-.54*cut.z-.12*(pebbles.b-.5);
            float blade=gaussian(edgeCut*(14.-8.*cut.z))*mask;
            float roughed=gaussian(dist*1.69)*mask;
            float spray=gaussian((edgeCut-.93*cut.z)*4.)*mask*wet;
            base*=1.-.56*roughed;
            rough=lerp(rough,.21,roughed);
            emission+=(float3(.013,.58,.79)*blade+float3(.087,.35,.51)*spray)*
                       (.51+.7*stain)*exp2(-4.91*cut.z);
        }
        float age=_Wind.x-_Touchdown.z;
        float dist=length(uv-_Touchdown.xy);
        float splash=gaussian((dist-age*6.3)*4.2)*_Touchdown.w*saturate(1.-age*1.39);
        emission+=float3(.11,.77,.81)*splash*(.25+.86*wet)*stain;
        [branch] if(_Draft.x>.001)
        {
            float trail=lane-6.8*sin((p.z-764.)*.041);
            float along=rel.y;
            float ageFlow=_Wind.x*5.1;
            float spin=p.z*.57-ageFlow;
            float weave=.39*sin(.36*p.z-ageFlow*.36)+.13*cos(.86*p.z-ageFlow*.27);
            float arc=abs(trail+weave)+.27*(coarse.z-.5);
            float wave=.5+.5*cos(arc*1.7+along*1.86-ageFlow);
            float cover=_Draft.x*smoothstep(-10.,-3.,along)*(1.-smoothstep(13.,19.,along));
            float fleck=noise2(float2(arc*7.3+.49*sin(spin),spin*.39));
            float rim=gaussian((arc-2.73-.18*cos(spin*.38))*9.5);
            float vane=sin((arc+.29*cos(spin*.58))*12.+.63*spin);
            float feathers=pow(saturate(.5+.5*vane),10.)*smoothstep(.26,.87,fleck);
            float guide=gaussian((frac((spin+.88*arc)*.23)-.56)*16.)*(1.-smoothstep(.27,1.85,arc));
            float3 flow=lerp(float3(.012,.34,.42),float3(.14,.79,.55),_Draft.y);
            emission+=flow*cover*(.13+.31*wave*fleck+.84*feathers)*(1.-smoothstep(2.14,3.35,arc));
            emission+=cover*(.39*rim*(.17+.83*wave)+.61*guide)*float3(.26,1.27,1.13);
        }
    }
    else if(leaf)
    {
        float2 q=i.local.xz*.39+float2(.067,.264)*i.local.y;
        float4 scale=tex2D(_Relief,q);
        float ribs=exp2(-face*35.);
        float vascular=face*12.+i.local.y*43.+i.local.x*13.+2.1*scale.b;
        float veins=pow(saturate(.5+.5*sin(vascular)),9.)*(1.-face)*(1.-smoothstep(.64,3.,fwidth(vascular)));
        base*=.86+.83*(scale.b-.45)+.39*ribs+.28*veins;
        float veinlet=noise2(p.xz*.88+p.y*.48);
        float colony=noise2(p.xz*.087+float2(1.,67.));
        base*=lerp(float3(.41,.54,.64),float3(1.21,1.33,.71),veinlet);
        base*=lerp(float3(.73,.82,1.14),float3(1.23,1.35,.53),colony);
        float green=smoothstep(.03,.23,i.c.y-i.c.r);
        float gold=green*smoothstep(.55,.76,colony)*smoothstep(.45,.75,veinlet);
        float3 olive=base.g*float3(1.27,.91,.16);
        base=lerp(base,olive,gold*.78);
        float sheen=tex2D(_Relief,q*4.1).b;
        float beads=smoothstep(.716,.814,sheen);
        base*=.84+.27*sheen+.29*veins;
        rough=.3+.25*scale.b-.14*beads;
        f0+=.049*beads;
        n=normalize(n+(scale.rgg-.5)*.203);
        float tip=saturate(k-8.);
        float echo=0.;
        [branch] if(rel.y<3. && rel.y>-22.)
        {
            float4 cut=boardTrace(p.z);
            echo=cut.w*(1.-smoothstep(.57,4.6,length(p.xy-cut.xy)))*exp2(-3.1*cut.z)*(1.-smoothstep(0.,3.,rel.y));
        }
        float age=_Wind.x-_Touchdown.z;
        echo+=gaussian((length(p.xz-_Touchdown.xy)-age*7.)*1.34)*_Touchdown.w*saturate(1.-1.16*age);
        float tint=smoothstep(.26,.68,colony);
        emission+=base*(.011+.087*ribs+.061*veins);
        emission+=i.c*i.c*tip*(.43+.23*pulse+echo*.92+.42*tint);
        emission+=float3(.023,.47,.35)*echo*(.19+.71*max(.0,k-7.)+.4*veins);
    }
    else if(abs(k-17.)<.25)
    {
        // Broad masses read as a single brush shape at a distance. A second
        // broken colour and small leaf silhouettes appear on the outer lobes.
        float2 brush=i.local.xy+i.local.z*float2(.62,.45);
        float2 branchUV=brush*float2(1.29,1.56);
        float bunch=noise2(branchUV);
        float pattern=noise2(branchUV*3.44+float2(.21,.14)*sin(_Wind.x*.9));
        float daub=.65*bunch+.35*pattern;
        float warm=smoothstep(.49,.56,daub+.17*n.y);
        float trim=smoothstep(.68,.73,daub+.094*n.y);
        base*=.62+.57*warm;
        base+=float3(.026,.088,.037)*warm+float3(.19,.181,.023)*trim;
        float ragged=smoothstep(.67,.96,face);
        base+=float3(.051,.124,.037)*ragged*smoothstep(.32,.55,pattern);
        n=normalize(n+float3(daub-.5,pattern-.53,bunch-.5)*.54);
        emission+=float3(.036,.049,.014)*trim;
        rough=.79;
    }
    else if(fall)
    {
        float drop=saturate(k-20.);
        float channel=i.local.x-.37*i.local.z;
        float2 q=float2(channel*3.33,p.y*.27+_Wind.x*(2.31+1.42*drop));
        float rush=noise2(q+float2(.06*sin(q.y*1.7),0.));
        float thread=noise2(q*float2(2.8,2.1)+float2(.44*drop,_Wind.x*1.17));
        float rift=noise2(float2(channel*2.11,p.y*.031+_Wind.x*.096));
        float silver=saturate(.26*rift+.38*rush+.42*thread);
        float spray=smoothstep(.51,.96,drop)*rush;
        float3 turquoise=lerp(float3(.016,.097,.128),float3(.14,.43,.51),rift);
        float3 foam=lerp(float3(.34,.71,.75),float3(.89,.97,.81),thread);
        base=lerp(turquoise,foam,smoothstep(.33,.91,silver+spray*.47));
        emission=base*(.21+.35*silver+.24*spray);
        rough=.53;
    }
    else if(abs(k-16.)<.1)
    {
        float vane=sin(i.uv.y*148.-10.*i.local.x);
        float filament=.77+.21*vane*(1.-smoothstep(.004,.025,fwidth(i.uv.y)));
        base*=filament;
        emission+=base*float3(.84,.49,.15)*(.69+.11*pulse);
        rough=.38;
    }
    else if(abs(k-22.)<.15)
    {
        // Red lacquer, fine vein work and a translucent amber lip on the petals.
        float red=saturate((base.r-base.b)*1.52);
        float gold=red*smoothstep(.45,.98,face);
        float vein=abs(frac(face*8.+.48*sin(i.local.x*6.+i.local.z*3.))-.5);
        base*=1.-.17*red*(1.-smoothstep(.02,.047+fwidth(vein),vein));
        float rim=pow(1.-saturate(dot(n,V)),3.);
        emission+=base*(.24+.25*red)+float3(1.3,.51,.06)*gold*(.27+.91*rim);
        emission+=float3(.83,.14,.024)*red*rim*saturate(dot(-V,_Sun));
        rough=.38;
    }
    else if(!glow && (_TerrainLayer>.5 || k>14.5))
    {
        float3 geom=n;
        base*=stratum(p,geom,n);
        if(k>14.5)
        {
            float4 flake=tex2D(_Relief,p.xy*float2(.122,.081));
            float seep=noise2(float2(p.x*1.5+p.y*.034,p.y*.11));
            base+=float3(.013,.054,.078)*(.27+flake.b)*seep;
            emission+=float3(.015,.33,.39)*saturate(1.-11.*flake.a)*seep*seep;
        }
        rough=.62;
    }
    else if(!glow && distanceToEye<84.)
    {
        float2 barkUV=float2(p.x*.62+p.z*.39,p.y*.065);
        float4 bark=tex2D(_Relief,barkUV);
        float fluting=noise2(float2(barkUV.x*12.+bark.z,barkUV.y*6.));
        float barkInk=smoothstep(.24,.285,fluting);
        float woodMoss=smoothstep(.56,.73,bark.b+.21*bark.w+.061*n.y);
        base*=.41+.75*barkInk+.35*fluting+.27*bark.b;
        base+=float3(.029,.116,.061)*woodMoss*smoothstep(.16,.56,fluting);
        base+=float3(.131,.081,.026)*smoothstep(.76,.82,fluting)*bark.b;
        n=normalize(n+(bark.rgg-.5)*.55);
    }
    if(glow)emission+=i.c*i.c*(1.73+.38*pulse-.89*_Hero);
    [branch] if(_BellCall.w<1.72 && _Hero<.5)
    {
        float3 d=p-_BellCall.xyz;
        float radius=length(d);
        float front=radius-10.6*_BellCall.w;
        float wave=(1.-smoothstep(9.5,16.,radius))*smoothstep(.0,.1,_BellCall.w);
        float3 pigment=lerp(float3(.05,1.36,1.62),float3(2.35,.85,.11),_SkyDash.y);
        if(soil)
        {
            float stroke=noise2(p.xz*3.31);
            float strokeA=1.-smoothstep(.024,.125,abs(front+.15*stroke));
            float strokeB=1.-smoothstep(.013,.057,abs(front+.55+.11*stroke));
            float raised=gaussian(front*1.34);
            emission+=pigment*wave*(.34*raised+1.16*strokeA+.55*strokeB)*(.38+.62*stroke);
        }
        else emission+=pigment*wave*gaussian(front*1.31)*(.081+.56*base);
    }
    if(_SkyDash.w>.5)
    {
        float3 d=p-_Stride.xyz-float3(0.,.47,0.);
        float aura=exp2(-dot(d,d)*1.08)*(.65+.15*pulse);
        emission+=float3(.68,.24,.043)*aura*(_Hero>.5?.11:contact);
    }
    float cloud=noise2(p.xz*.043-float2(.046*_Wind.x,.007*_Wind.x));
    if(_CloudBand.y>0.)cloud=lerp(cloud,1.-cloudOcclusion(p),.47);
    float sunlit=1.-forestShadow(p,n)*.93;
    float NdotL=dot(n,_Sun);
    float NoV=saturate(dot(n,V));
    float3 halfDir=normalize(_Sun+V);
    float NoH=saturate(dot(n,halfDir));
    float NoL=saturate(NdotL);
    float3 moonlight=lerp(float3(2.49,1.82,1.02),float3(1.59,1.37,1.78),dusk);
    float3 mistlight=lerp(float3(.222,.362,.435),float3(.223,.257,.429),dusk);
    float3 ambient=lerp(float3(.014,.019,.048),mistlight*.59,saturate(.57+.43*n.y));
    float mottled=noise2(p.xz*.21+p.y*.072+float2(.014,.011)*_Wind.x);
    float dapple=cloud*.49+.51*mottled;
    float filterLight=.129+.33*smoothstep(.326,.376,dapple)+.69*smoothstep(.554,.594,dapple);
    float illumination=sunlit*filterLight;
    if(soil) illumination*=.61;
    float band=.31*smoothstep(.025,.103,NdotL)+.32*smoothstep(.37,.438,NdotL)+.36*smoothstep(.74,.797,NdotL);
    float3 radiance=ambient+moonlight*illumination*lerp(NoL,band,.75);
    float back=saturate(dot(n,normalize(float3(-.53,.74,-.56))));
    radiance+=float3(.254,.188,.099)*smoothstep(.26,.37,back)*(.63+.37*mottled);
    float trans=pow(saturate(dot(-V,_Sun)),3.);
    if(leaf)radiance+=lerp(float3(1.19,1.38,.48),float3(.34,.75,.85),dusk)*
        (.11+.97*trans)*saturate(-NdotL+.45)*(.17+.83*sunlit);
    float fres=pow(1.-NoV,4.);
    float3 fresnel=lerp(f0,1.,fres);
    float alpha=rough*rough;
    float D=alpha*alpha/max(.0001,sqrTE(NoH*NoH*(alpha*alpha-1.)+1.));
    float3 spec=fresnel*D*NoL*.23*moonlight*illumination;
    float3 ref=reflect(-V,n);
    float3 env=lerp(.019,mistlight*1.28,saturate(.5+.48*ref.y));
    env+=float3(.113,.566,.72)*pow(saturate(ref.x*.67+ref.y*.72),6.);
    float edge=pow(1.-NoV,2.68);
    spec+=env*fresnel*(1.08-rough*.87)*(.46+.54*illumination);
    if(_Hero>.5)
    {
        float key=lerp(back,.38*smoothstep(.12,.18,back)+.62*smoothstep(.61,.66,back),.72);
        float wrap=saturate(n.y*.75+.34);
        radiance+=float3(.894,.685,.501)*(.109+.61*key)+float3(.18,.21,.26)*wrap;
        radiance+=float3(.052,.415,.51)*saturate(dot(n,float3(.8,.26,-.45)));
        spec+=float3(.186,.552,.86)*edge*saturate(n.y+.46)*.67;
        spec+=float3(1.42,.59,.162)*edge*saturate(-n.x)*.38;
        if(metal)spec+=f0*(.076+1.42*smoothstep(.47,.92,ref.y)+.44*pow(saturate(1.-abs(ref.y)),7.));
        emission+=float3(.04,.33,.48)*_Trace.y*edge;
        float3 spark=p-_CourierFlash.xyz;
        emission+=float3(.035,1.03,1.42)*_CourierFlash.w*(.11+1.62*edge)*exp2(-dot(spark,spark)*2.8);
    }
    float3 color=(base*radiance+spec)*contact+emission;
    float rimInk=smoothstep(.63,.71,edge)*smoothstep(.12,.31,NdotL)*sunlit;
    color+=float3(.37,.226,.065)*rimInk*(.51+.49*mottled);
    if(_Hero<.5)
    {
        float3 lamp=p-_Stride.xyz-float3(0.,.32,0.);
        float flare=saturate(1.-4.5*(_Wind.x-_BriarHit.w));
        float3 ember=p-_BriarHit.xyz;
        color+=base*float3(.04,1.21,1.66)*exp2(-.57*dot(lamp,lamp))*(.42+_Rush.y)*(1.-_Walk.x);
        color+=base*float3(4.2,1.12,.29)*exp2(-.32*dot(ember,ember))*flare;
    }
    float fog=1.-exp2(-max(.0,distanceToEye-10.)*(.0081+.0031*dusk));
    float floorMist=1.-smoothstep(-25.,-4.,p.y);
    fog=saturate(fog+.87*floorMist*smoothstep(6.,46.,distanceToEye));
    float skyward=smoothstep(5.,83.,p.y);
    float3 haze=lerp(float3(.069,.211,.251),float3(.094,.093,.213),dusk);
    haze=lerp(haze,float3(.086,.217,.314),skyward);
    float sunset=pow(saturate(dot(-V,_Disk.xyz)),14.)*(1.-.65*dusk);
    haze+=float3(.357,.151,.049)*sunset*smoothstep(24.,178.,distanceToEye);
    float breath=noise2(p.xz*.062+float2(.11,.016)*_Wind.x);
    float feet=p.y-4.6*sin(.016*p.z)-2.2*sin(.031*p.z);
    float lowFog=exp2(-.51*abs(feet-1.2-1.6*breath))*smoothstep(13.,60.,distanceToEye);
    fog+=.39*lowFog*(1.-fog)*smoothstep(.12,.82,breath);
    color=lerp(color,haze,fog);
    color=lerp(color,float3(.342,.102,.121)+.08*cloud,_Rush.z*smoothstep(3.,55.,distanceToEye)*.84);
    // Preserve absolute range for occlusion, use its sign to mark exposed trail.
    return float4(max(.0,color),soil?-distanceToEye:distanceToEye);
}

// At quarter resolution, integrate the moonlight visible along each camera ray.
// World-space shadow taps let branches cast moving shafts into the haze.
float4 moonVeil(Canvas i):SV_Target
{
    float2 uv=i.uv, off=_SampleStep.xy*.29;
    float3 bright=(emitter(uv+off)+emitter(uv-off)+emitter(uv+float2(off.x,-off.y))+emitter(uv+float2(-off.x,off.y)))*.25;
    float2 xy=uv*2.-1.;
    float3 ray=normalize(_Forward+xy.x*_Right+xy.y*_Up);
    float z=min(69.,abs(tex2Dlod(_Source,float4(uv,0,0)).a));
    float seed=rnd(floor(i.pos.xy));
    float shaft=0.;
    float4 origin=mul(_LightFilm,float4(_Eye,1.));
    float4 delta=mul(_LightFilm,float4(ray*(z/16.),0.));
    float4 lightPos=origin+seed*delta;
    float dt=z/16.;
    [unroll] for(int j=0;j<16;j++)
    {
        float2 q=filmUV(lightPos);
        float blocked=tex2Dlod(_Shade,float4(q,0,0)).r-lightPos.z;
        #if !UNITY_REVERSED_Z
            blocked=-blocked;
        #endif
        float3 p=_Eye+ray*((seed+j)*dt);
        float vapor=noise2(p.xz*.047+p.y*.034+float2(.014,-.007)*_Wind.x);
        float lit=(1.-smoothstep(.00017,.00062,blocked));
        shaft+=lit*vapor*(.17+.83*exp2(-.061*abs(p.y-6.)));
        lightPos+=delta;
    }
    float forward=pow(saturate(dot(ray,_Sun)),6.);
    shaft*=dt*(.00087+.0065*forward);
    return float4(bright,shaft);
}

struct Pollen { float4 clip:SV_POSITION; float2 uv:TEXCOORD0; float3 glow:TEXCOORD1; };
Pollen driftVert(float3 p:POSITION,float2 uv:TEXCOORD0)
{
    float id=rnd(p.xz);
    float t=_Wind.x*(.62+.74*id)+36.*p.z;
    float z=p.z+96.*ceil((_Stride.z-17.-p.z)/96.);
    float x=p.x+1.17*sin(t*.61);
    float h=4.6*sin(.016*z)+2.2*sin(.031*z)+.43*sin(.075*z+.16*x)+x*x*.006;
    float3 q=float3(x+canyonCenter(z),h+p.y+.57+.52*sin(t*1.19),z);
    float wake=1.-smoothstep(0.,5.,distance(q,_Stride.xyz));
    q+=float3(sign(q.x-_Stride.x)*.96,1.27,-.6)*wake*_Wind.y;
    float d=distance(q,_Eye);
    float cluster=noise2(q.xz*.091+float2(.16,5.3));
    float vis=smoothstep(1.72,5.,d)*(1.-smoothstep(44.,76.,d))*smoothstep(.27,.75,cluster);
    float phase=.5+.5*sin(1.37*t);
    float3 tint=lerp(float3(.035,.87,1.47),float3(1.36,.59,.15),smoothstep(.54,.93,id));
    float size=(.044+.095*id+.0019*d)*(.76+.24*phase);
    // Twin jets shed sparks into the same additive pass as the free floating spores.
    if(p.y<0.)
    {
        float seed=p.z/96.;
        float life=frac(_Wind.x*lerp(1.31+.79*id,.37+.15*id,_Stride.w)+seed);
        float side=p.x<0.?-1.:1.;
        float back=1.22+life*4.46;
        float3 jet=float3(.28*side+.052*life*p.x,.31+sin(life*3.14)*(.47*id-.19),-back);
        float4 rut=boardTrace(_Stride.z-back);
        jet.x=lerp(jet.x-back*(_Trace.z+.52*_Wind.z),jet.x+rut.x-_Stride.x,saturate(rut.w*2.)*_Skate.y);
        jet.y+=clamp(rut.y-_Stride.y,-.15,.73)*_Skate.y*rut.w;
        float3 shower=float3(p.x*.52+.46*cos(t),13.*(1.-life),12.*(id-.5));
        q=_Stride.xyz+lerp(jet,shower,_Stride.w);
        phase=sin(life*3.14159);
        size=(.062+.125*id)*lerp(.92,1.94,_Stride.w);
        tint=lerp(float3(.052,.945,1.53),float3(1.42,.51,.089),max(_Stride.w,step(.81,id)));
        vis=phase*saturate(_Wind.y*(.43+1.16*_Rush.y)+_Stride.w);wake=_Rush.y;
    }
    q+=size*(normalize(_Right)*uv.x+normalize(_Up)*uv.y);
    Pollen o;
    o.clip=mul(_Film,float4(q,1));o.uv=uv;
    o.glow=vis*tint*(.16+.88*phase*phase+wake*.81);
    return o;
}
float4 driftFrag(Pollen i):SV_Target
{
    float v=dot(i.uv,i.uv);
    return float4(i.glow*(2.43*exp2(-v*94.)+.28*exp2(-v*10.)+.077*exp2(-v*4.)),0.);
}
#endif
