#ifndef TRADEWIND_RIVER_ROWING
#define TRADEWIND_RIVER_ROWING
// A pair of forward-facing sweeps. UV.x carries the rigid link index in blocks
// of ten metres. All three render passes solve exactly the same linkage.
void Rowing(inout float3 p, inout float3 n, float4 c, float2 uv, float phase, float strength)
{
    int link=(int)floor(uv.x*.1);
    if(link==0)return;
    const float3 hip=float3(0,.35,-.59);
    float sweep=cos(phase)*strength;
    float pitch=-.24*sweep+.019*sin(phase*2.);
    float2 rot=float2(cos(pitch),sin(pitch));
    float2x2 lean=float2x2(rot.x,-rot.y,rot.y,rot.x);
    if(link==1)
    {
        // Lower folds pool on the seat. Head and shoulders go with the drive.
        float weight=smoothstep(.29,.76,p.y);
        p.yz=lerp(p.yz,hip.yz+mul(lean,p.yz-hip.yz),weight);
        n.yz=lerp(n.yz,mul(lean,n.yz),weight);
        return;
    }

    // Pivot and arc mirrored in RiverShip.Blade() for the surface impulse.
    float side=(link&1)?-1.:1.;
    float3 pin=float3(.742*side,.513,-.107);
    float elevation=.215+.234*sin(phase)*strength;
    float yaw=.48*sweep;
    float3 shaft=float3(side*cos(yaw)*cos(elevation),-sin(elevation),sin(yaw)*cos(elevation));
    float3 origin=pin,axis=shaft;
    if(link<6)
    {
        // The hand cannot drift off the wood: it is the other end of the lever.
        // Intersect two equal reach spheres, with the elbow biased down and out.
        float3 shoulder=hip+float3(.213*side,mul(lean,float2(.485,.134)));
        float3 grip=pin-.598*shaft;
        float3 d=grip-shoulder;
        float3 bend=float3(.78*side,-1.,-.26);
        bend=normalize(bend-d*(dot(d,bend)/max(1.e-5,dot(d,d))));
        float3 elbow=shoulder+.5*d+bend*sqrt(max(.0001,.322*.322-.25*dot(d,d)));
        origin=link<4?shoulder:elbow;
        axis=normalize((link<4?elbow:grip)-origin);
    }
    // Arm sleeves and oars share a local +Z length axis. An independent
    // reference vector for the elbow avoids a roll flip on vertical strokes.
    float3 across=normalize(cross(link<6?float3(1,0,0):float3(0,1,0),axis));
    float3 up=cross(axis,across);
    p=origin+p.x*across+p.y*up+p.z*axis;
    n=n.x*across+n.y*up+n.z*axis;
}
#endif
