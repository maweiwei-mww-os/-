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
    float pitch=.055-.247*sweep+.044*drive-.029*drive*sweep+.007*breath;
    float2 rot=float2(cos(pitch),sin(pitch));
    float2x2 lean=float2x2(rot.x,-rot.y,rot.y,rot.x);
    if(link==1)
    {
        // Lower folds pool on the seat. The head counterbalances part of the
        // torso rotation so the ferryman can keep watching the channel.
        float weight=smoothstep(.30,.77,p.y);
        float neck=smoothstep(.921,1.035,p.y);
        float overhang=saturate((-p.z-.68)*5.)*weight*(1.-weight);
        p.z-=overhang*(.081*drive+.024*sin(_Sailing.x*3.7+p.x*11.));
        // Only free hair at the nape drags behind the head; the beard and
        // scalp are rigidly attached. The wet hem follows a slower arc.
        if(abs(c.a-.35)<.005)
        {
            float freeEnds=smoothstep(.371,.46,-p.z)*(1.-smoothstep(.924,1.093,p.y));
            p.x+=freeEnds*.006*sin(_Sailing.x*3.34+p.x*28.);
            p.z+=freeEnds*(.017*drive-.006*sin(_Sailing.x*4.1+p.z*21.));
        }
        p.x+=overhang*(.058*sweep+.026*sin(_Sailing.x*1.21));
        float head=neck*(-.61*pitch+.054*drive-.047);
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
    if(link<6)
    {
        // The hand cannot drift off the wood: it is the other end of the lever.
        // Intersect two equal reach spheres, with the elbow biased down and out.
        float3 shoulder=hip+weightShift+float3(.221*side,mul(lean,float2(.485,.134)));
        float3 grip=pin-.598*shaft;
        float3 d=grip-shoulder;
        float3 bend=float3((.77+.18*drive)*side,-1.,-.47-.19*sweep);
        bend=normalize(bend-d*(dot(d,bend)/max(1.e-5,dot(d,d))));
        float3 elbow=shoulder+.5*d+bend*sqrt(max(.0001,.322*.322-.25*dot(d,d)));
        origin=link<4?shoulder:elbow;
        axis=normalize((link<4?elbow:grip)-origin);
    }
    else
    {
        // Feather the spoon only above the water. Its centre line and the
        // immersion interval stay identical to the CPU contact model.
        float angle=side*1.14*smoothstep(.02,.82,-drive);
        float2x2 feather=float2x2(cos(angle),-sin(angle),sin(angle),cos(angle));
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
