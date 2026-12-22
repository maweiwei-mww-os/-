#ifndef TRADEWIND_GREEN_DOOR
#define TRADEWIND_GREEN_DOOR

// The frame and planks are distinct surfaces. Units are radii in the plane
// of the round opening. Positive local z points away from the viewer.
float3 cottageInk(sampler2D sheet,float2 uv,float lod)
{
    float3 c=tex2Dlod(sheet,float4(uv,0.,lod)).rgb;
    #if !defined(UNITY_COLORSPACE_GAMMA)
        c=LinearToSRGB(c);
    #endif
    return c;
}

float3 cottageRoom(float2 wall,float t,float flicker,float lod)
{
    float2 uv=.5+.394*wall;
    float3 room=cottageInk(_Reverse,uv,lod);
    float2 fire=(uv-float2(.487,.373))*float2(15.,8.);
    float2 wood=fire*float2(1.77,.82)-float2(.14,2.82)*t;
    float gust=cloud(wood+cloud(wood*2.+t));
    float flame=smoothstep(-.11,.05,fire.y)*soft((fire.x+.32*(gust-.5))*1.2)
        *smoothstep(.02,.21,.62+gust*.67-fire.y);
    float lamp=soft(length((uv-float2(.349,.625))*float2(18.,17.)));
    float light=soft(length(fire)*.56);
    room*=.81+.09*flicker+.18*flicker*light;
    room+=float3(1.,.54,.17)*(.38*flame*(.42+gust)+.14*light*flicker+.16*lamp);
    return room;
}

float3 cottageDoor(float2 uv,float3 ray,float pix,float3 ink,float t,float open,float focus,float flicker)
{
    const float2 centre=float2(498.5,1484.-669.)/float2(1060.,1484.);
    const float2 radius=float2(235.5,254.)/float2(1060.,1484.);
    float2 q=(uv-centre)/radius;
    float r=length(q);
    float aa=max(.003,pix*3.05);
    if(r>1.07)return ink;
    float3 light=float3(1.,.52,.16);
    float2 handle=q-float2(.046,.049);
    float glint=soft(length(handle-float2(.024,.018))*34.);
    ink+=light*glint*(.22+.35*focus);
    if(open<.002)return ink;

    // Trace a ray through the arch and a rotating finite cylinder. The
    // hinge runs down the left jamb. Restrict parallax at grazing angles.
    float2 slope=.21*ray.xy/max(-ray.z,.61);
    float lod=max(0.,log2(pix*760.));
    float3 room=cottageRoom(q+1.28*slope,t,flicker,lod);
    float jamb=length(q+.18*slope);
    float grain=cloud(float2(atan2(q.y,q.x+.00001)*41.,r*60.));
    float3 oak=float3(.17,.11,.063)*(.39+.64*grain);
    room*=.58+.42*(1.-smoothstep(.69,1.,r));
    room=lerp(room,oak,smoothstep(.931,.96,jamb));
    float sn,cs;
    sincos(1.375*open,sn,cs);
    float2 v=float2(cs*slope.x+sn,slope.y);
    float2 a=float2(cs*(1.+q.x)-1.,q.y);
    float k=cs-sn*slope.x;
    float denom=max(dot(v,v),1.e-7);
    float b=dot(a,v);
    float disc=b*b-denom*(dot(a,a)-1.);
    float nearSide=(-b-sqrt(max(0.,disc)))/denom;
    float farSide=(-b+sqrt(max(0.,disc)))/denom;
    float frontDepth=sn*(1.+q.x)/max(.001,k);
    float nearHit=max(frontDepth,nearSide);
    float farHit=min(frontDepth+.086/max(.001,k),farSide);
    if(k>.001 && disc>=0. && farHit>nearHit)
    {
        float2 leaf=a+nearHit*v;
        float2 sampleUV=centre+leaf*radius*.992;
        float3 wood=cottageInk(_Artwork,sampleUV,lod+.63*(1.-cs));
        float inside=1.-smoothstep(.86,1.02,length(leaf));
        wood*=lerp(.63,1.,inside)*(.94-.48*open);
        wood+=light*(.026+.082*flicker)*open*soft((leaf.x-.86)*3.);
        wood+=light*soft(length(leaf-float2(.063,.064))*37.)*.28;
        float3 panel=nearSide>frontDepth?oak:wood;
        room=lerp(room,panel,saturate((farHit-nearHit)*.82/aa));
    }
    float lip=soft((r-.989)*65.)*.14*open;
    return lerp(ink,room,1.-smoothstep(.985-aa,1.+aa,r))+lip*light;
}

float3 GreenDoor(float2 p,float3 ray,float pix,float3 ink)
{
    float2 uv=p/(2.*(cardSize-.012))+.5;
    float t=_CardView.z;
    float focus=_CardTouch.z*soft(length(_CardTouch.xy-float2(-.04,.10))*2.66);
    float open=saturate(_Kindle+.135*focus*(1.-_Kindle));
    float flicker=.48+.23*sin(8.13*t)+.16*sin(14.8*t)+.12*cos(17.2*t);
    // The tree canopy breaks up the light over the bank and flagstones.
    float2 canopy=uv*float2(6.,9.)+float2(-.29*t,.12*sin(.7*t));
    float wind=cloud(canopy+.72*cloud(1.7*canopy+float2(.44*t,0.)));
    float direct=smoothstep(.33,.78,wind);
    float3 c=ink*lerp(float3(.76,.84,.83),float3(1.065,1.044,.96),direct);
    float2 smoke=uv-float2(.814,.887);
    float plume=soft((smoke.x-.46*smoke.y+.012*sin(47.*smoke.y-2.*t))*48.);
    float ash=cloud(smoke*float2(48.,27.)-float2(.34,1.26)*t);
    c=lerp(c,float3(.83,.845,.83),.53*plume*ash*smoothstep(.0,.014,smoke.y));
    float window=soft(length((uv-float2(.882,.586))*float2(12.,17.)));
    c+=window*float3(.17,.093,.027)*(.4+flicker+.38*open);
    c=cottageDoor(uv,ray,pix,c,t,open,focus,flicker);
    float stone=soft((uv.x-.48-.046*(1.-open))*(6.+25.*(1.-open)))*soft((uv.y-.341)*12.);
    c+=open*float3(.33,.167,.049)*stone*(.48+.52*flicker)*(.53+.57*ink.r);
    // Windborne apple blossom, near and far, crossing the threshold.
    [unroll] for(int i=0;i<2;i++)
    {
        float2 cell=(p-float2(.046,-.074)*t*(1.+.56*i))*(4.+2.*i);
        float2 id=floor(cell);
        float seed=coin(id+3.15);
        float2 petal=frac(cell)-.5-.28*sin(float2(1.3,.59)*t+seed*27.);
        petal=goldRotate(petal,4.*seed+2.*t);
        petal.y+=.033*sin(6.*petal.x);
        float spot=soft(length(petal*float2(27.,58.+27.*cos(t*3.+seed*8.))));
        c=lerp(c,float3(.91,.84,.68),spot*step(.77,seed)*(.77-.20*i));
    }
    return c;
}
#endif
