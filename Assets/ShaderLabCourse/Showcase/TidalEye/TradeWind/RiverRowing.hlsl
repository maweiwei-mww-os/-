#ifndef TRADEWIND_RIVER_ROWING
#define TRADEWIND_RIVER_ROWING
// A pair of forward-facing sweeps. UV.x carries the rigid link index in blocks
// of ten metres. All three render passes solve exactly the same linkage.
void Rowing(inout float3 p, inout float3 n, float4 c, float2 uv, float phase, float strength)
{
    int link=(int)floor(uv.x*.1);
    if(link==0)return;
    const float3 hip=float3(0,.35,-.59);
    float drive=sin(phase)*strength;
    float sweep=cos(phase)*strength;
    // The chest leads the drive. Shift the shoulder pivot with it rather than
    // stretching the sleeves, and ease the load off the hips during recovery.
    float breath=sin(_Sailing.x*1.66);
    float3 weightShift=float3(.011*drive,.004*breath-.014*drive*drive,.012*drive);
    float pitch=.012-.235*sweep+.044*drive-.029*drive*sweep+.007*breath;
    float2 rot=float2(cos(pitch),sin(pitch));
    float2x2 lean=float2x2(rot.x,-rot.y,rot.y,rot.x);
    if(link==1 || link==8 || link==9)
    {
        // The head turns as a single piece so neither the face nor the wide
        // hat distorts during a stroke. Hair below the ribbon lags slightly.
        float weight=link==1?smoothstep(.30,.77,p.y):1.;
        float neck=link==9?1.:0.;
        if(link==9 && abs(c.a-.35)<.005)
        {
            float tail=1.-smoothstep(.712,.989,p.y);
            p.x+=tail*.026*sin(_Sailing.x*3.34+.33*drive);
            p.z+=tail*(.031*drive-.012*sin(_Sailing.x*4.1+p.z*21.));
        }
        if(link==8)
        {
            // Propagate air down the two free scarf tails. The knot is fixed.
            // Lift increases with speed, while the breeze continues at rest.
            float reach=saturate((-p.z-.525)/.506);
            float speed=saturate(abs(_Sailing.y)*.18);
            float wave=_Sailing.x*4.9-reach*8.2;
            float amp=.044+.039*speed;
            float waveHeight=amp*sin(wave)+.017*sin(1.8*wave+p.x*7.);
            p.y+=reach*(.18*speed+waveHeight-.04*sweep);
            p.x+=reach*(.053*sin(.74*wave)-.046*(1.-speed));
            n.z+=n.y*(.18*speed+waveHeight-.04*sweep-8.2*reach*
                (amp*cos(wave)+.0306*cos(1.8*wave+p.x*7.)))/.506;
            n=normalize(n+1.e-7);
        }
        float head=neck*(-.7*pitch+.034*drive+.017);
        float2x2 nod=float2x2(cos(head),-sin(head),sin(head),cos(head));
        const float3 collar=float3(0,.95,-.412);
        float glance=neck*(.115*sin(.57*_Sailing.x)+.078*sin(.29*_Sailing.x));
        float2x2 turn=float2x2(cos(glance),sin(glance),-sin(glance),cos(glance));
        p.xz=collar.xz+mul(turn,p.xz-collar.xz);
        n.xz=mul(turn,n.xz);
        p.yz=collar.yz+mul(nod,p.yz-collar.yz);
        n.yz=mul(nod,n.yz);
        p.yz=lerp(p.yz,hip.yz+mul(lean,p.yz-hip.yz),weight);
        p+=weightShift*weight;
        n.yz=lerp(n.yz,mul(lean,n.yz),weight);
        return;
    }

    // Pivot and arc mirrored in RiverShip.Blade() for the surface impulse.
    float side=(link&1)?-1.:1.;
    float3 pin=float3(.742*side,.513,-.107);
    float elevation=.215+.234*drive;
    float yaw=.48*sweep;
    float3 shaft=float3(side*cos(yaw)*cos(elevation),-sin(elevation),sin(yaw)*cos(elevation));
    float3 origin=pin,axis=shaft;
    float angle=side*1.14*smoothstep(.02,.82,-drive);
    float2x2 feather=float2x2(cos(angle),-sin(angle),sin(angle),cos(angle));
    if(link<6)
    {
        // Solve unequal arm lengths to a point on the palm, rotating the
        // wrist with the same feather angle as the fingers around the handle.
        float3 shoulder=hip+weightShift+float3(.184*side,mul(lean,float2(.484,.133)));
        float3 radial=normalize(cross(float3(0,1,0),shaft));
        float2 wrist=mul(feather,float2(.036*side,.021));
        float3 grip=pin-.582*shaft+radial*wrist.x+cross(shaft,radial)*wrist.y;
        float3 d=grip-shoulder;
        float3 bend=float3((.77+.18*drive)*side,-1.,-.47-.19*sweep);
        bend=normalize(bend-d*(dot(d,bend)/max(1.e-5,dot(d,d))));
        const float upper=.298,lower=.312;
        float arm2=max(1.e-5,dot(d,d));
        float along=.5*(1.+(upper*upper-lower*lower)/arm2);
        float3 elbow=shoulder+along*d+bend*sqrt(max(.0001,upper*upper-along*along*arm2));
        origin=link<4?shoulder:elbow;
        axis=normalize((link<4?elbow:grip)-origin);
    }
    else
    {
        // Feather the spoon only above the water. Its centre line and the
        // immersion interval stay identical to the CPU contact model.
        p.xy=mul(feather,p.xy);
        n.xy=mul(feather,n.xy);
    }
    // Arm sleeves and oars share a local +Z length axis. An independent
    // reference vector for the elbow avoids a roll flip on vertical strokes.
    float3 across=normalize(cross(link<6?float3(1,0,0):float3(0,1,0),axis));
    float3 up=cross(axis,across);
    p=origin+p.x*across+p.y*up+p.z*axis;
    n=n.x*across+n.y*up+n.z*axis;
}
#endif
