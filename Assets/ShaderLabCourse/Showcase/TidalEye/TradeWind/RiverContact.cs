using UnityEngine;
using UnityEngine.Rendering;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector3;

namespace ShaderLabCourse.Showcase.TradeWind
{
    // Each blade starts its own cut. Once the spoon leaves the water the cut
    // belongs to the river, even if the hull turns, stops, or backs over it.
    internal sealed class RiverContact
    {
        // Keep these capacities in step with RiverWater.hlsl.
        const int Cuts=20, Packets=48, Drops=32;
        readonly Vector4[] blade=new Vector4[2], push=new Vector4[2];
        readonly Vector4[] bounds=new Vector4[2];
        readonly Vector4[] start=new Vector4[Cuts], end=new Vector4[Cuts];
        readonly Vector4[] spray=new Vector4[Packets], kick=new Vector4[Packets];
        struct Sweep
        {
            public bool wet;
            public int cut;
            public float nextPacket, release, strength;
            public V previous;
        }
        readonly Sweep[] sweeps=new Sweep[2];
        int cursor;
        float sprayUntil,wakeUntil;

        public void Reset()
        {
            System.Array.Clear(sweeps,0,2);
            System.Array.Clear(start,0,Cuts);
            System.Array.Clear(end,0,Cuts);
            System.Array.Clear(blade,0,2);
            System.Array.Clear(push,0,2);
            System.Array.Clear(kick,0,Packets);
            cursor=0;
            sprayUntil=wakeUntil=0;
        }

        public void Step(float t,float dt,Matrix4x4 pose,V starboard,float pull,bool reverse,SailingSession audible)
        {
            if(dt<=0)return;
            float effort=Clamp01((pull-.155f)*1.19f);
            for(int i=0;i<2;i++)
            {
                ref Sweep s=ref sweeps[i];
                int side=i*2-1;
                var local=starboard;
                local.x*=side;
                V tip=pose.MultiplyPoint3x4(local);
                V pin=pose.MultiplyPoint3x4(new V(.742f*side,.513f,-.107f));
                V shaft=tip-pin;
                V drive=V.Cross(V.up,shaft).normalized*(reverse?-side:side);

                // The spoon's lower edge reaches the water before its centre.
                // Hysteresis keeps small heave at the surface from retriggering.
                float depth=.064f-tip.y;
                bool wet=effort>.05f && depth>(s.wet?-.018f:.009f);
                V line=V.Lerp(tip,pin,-tip.y/Max(.01f,-shaft.y));
                V source=V.Lerp(line,tip,.21f);
                source.y=.014f;
                float power=effort*(.58f+.42f*Clamp01(depth*6.7f));
                blade[i]=new Vector4(line.x,line.z,tip.x,tip.z);
                push[i]=new Vector4(drive.x,drive.z,wet?power:0,Clamp01(depth*5.5f));
                if(wet!=s.wet)
                {
                    if(!wet)s.release=t;
                    else s.strength=effort;
                    if(s.strength>.08f)audible?.OarSound(s.strength,side,wet);
                    Packet(t,source,drive,s.strength,wet?1:2);
                    s.nextPacket=t+.035f;
                    s.previous=source;
                }
                if(wet || s.wet)
                {
                    // Join successive points with short segments, so fast strokes
                    // at low frame rates cannot leave dotted trails on the water.
                    if(!s.wet || t-start[s.cut].z>=.185f)
                    {
                        var point=s.wet?s.previous:source;
                        s.cut=((s.cut/2+1)*2+i)%Cuts;
                        start[s.cut]=new Vector4(point.x,point.z,s.wet?t-dt:t,side*power);
                    }
                    end[s.cut]=new Vector4(source.x,source.z,t,wet?power:s.strength);
                    wakeUntil=t+2.65f;
                }
                if(!wet)
                {
                    // The last beads fall from the rising wood, not from the water.
                    source=tip;
                    source.y=Max(.013f,tip.y-.061f);
                }
                if(wet || (s.strength>.08f && t-s.release<.255f))
                {
                    // Sample in simulation time and interpolate between steps.
                    s.nextPacket=Max(s.nextPacket,t-dt);
                    for(int n=0;n<Packets/2 && s.nextPacket<=t;n++)
                    {
                        float f=1-(t-s.nextPacket)/dt;
                        Packet(s.nextPacket,V.Lerp(s.previous,source,f),drive,wet?power:s.strength,wet?0:3);
                        s.nextPacket+=wet?.035f:.053f;
                    }
                }
                s.previous=source;
                s.wet=wet;
            }
        }

        void Packet(float t,V from,V drive,float energy,int type)
        {
            spray[cursor]=new Vector4(from.x,from.y,from.z,t);
            kick[cursor]=new Vector4(drive.x,drive.z,energy,type);
            cursor=(cursor+1)%Packets;
            sprayUntil=t+.72f;
        }

        public void Bind(MaterialPropertyBlock block,float t)
        {
            block.SetFloat("_CutActive",t<wakeUntil?1:0);
            if(t>=wakeUntil)return;
            // Reject unrelated pixels before walking the segment lists. Each
            // box encloses one side's live cuts plus ring travel and drift.
            for(int side=0;side<2;side++)
            {
                var box=new Vector4(1e6f,1e6f,-1e6f,-1e6f);
                for(int k=side;k<Cuts;k+=2)
                {
                    Vector4 a=start[k],b=end[k];
                    if(a.w==0 || t-b.z>=2.65f)continue;
                    float pad=Max(1.25f,.65f+1.48f*(t-a.z));
                    box.x=Min(box.x,Min(a.x,b.x)-pad);
                    box.y=Min(box.y,Min(a.y,b.y)-pad);
                    box.z=Max(box.z,Max(a.x,b.x)+pad);
                    box.w=Max(box.w,Max(a.y,b.y)+pad);
                }
                bounds[side]=box;
            }
            block.SetVectorArray("_CutBounds",bounds);
            block.SetVectorArray("_Spoon",blade);
            block.SetVectorArray("_Pressure",push);
            block.SetVectorArray("_CutStart",start);
            block.SetVectorArray("_CutEnd",end);
        }

        public void Draw(CommandBuffer cmd,Material light,MaterialPropertyBlock block,float t)
        {
            if(t>=sprayUntil)return;
            block.SetVectorArray("_Spray",spray);
            block.SetVectorArray("_Kick",kick);
            cmd.DrawProcedural(Matrix4x4.identity,light,5,MeshTopology.Triangles,6*Packets*Drops,1,block);
        }
    }
}
