using UnityEngine;
using UnityEngine.Rendering;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector3;

namespace ShaderLabCourse.Showcase.TradeWind
{
    // The animals live in world cells, not on the lens or the ship. The focus
    // camera uses exactly the same animated centre as the first bell in each cell.
    internal sealed class BellGarden
    {
        const float Spacing=26;
        static readonly V Home=new V(-62.53f,-1.60f,-7.32f);
        public static readonly Vector4 Habitat=new Vector4(Home.x,Home.z,Spacing,1f/Spacing);
        // Offsets in the bay. W is the resting radius in metres.
        static readonly Vector4[] Stations={
            new Vector4(0,0,0,.89f),new Vector4(1.65f,-.48f,2.97f,.49f),
            new Vector4(1.7f,.16f,-2.36f,.42f),new Vector4(4.1f,-1.01f,-4.44f,.56f),
            new Vector4(5.6f,.48f,2.19f,.335f),new Vector4(6.54f,-.79f,4.84f,.61f),
            new Vector4(7.33f,.08f,-.83f,.67f),new Vector4(-2.09f,-.57f,-3.43f,.41f),
            new Vector4(-4.1f,-.33f,1.69f,.56f),new Vector4(-5.17f,.33f,-2.74f,.45f),
            new Vector4(-5.4f,-.41f,5.27f,.64f),new Vector4(-.76f,-.9f,-7.1f,.4f),
            new Vector4(1.4f,.25f,8.91f,.48f),new Vector4(8.4f,-.55f,-8.04f,.72f)
        };
        struct Bell
        {
            public Vector4 pose,style;
            public float distance;
        }
        readonly Bell[] visible=new Bell[9*Stations.Length];
        readonly Vector4[] avoidance=new Vector4[Stations.Length];

        public Vector4[] Obstacles(Vector3 eye,float t)
        {
            V group=Cell(new Vector2(eye.x,eye.z));
            for(int i=0;i<Stations.Length;i++)
            {
                V c=Centre(group,t,i);
                avoidance[i]=new Vector4(c.x,c.y,c.z,Stations[i].w);
            }
            return avoidance;
        }

        public static V Cell(Vector2 here)
        {
            return Home+Spacing*new V(Round((here.x-Home.x)/Spacing),0,Round((here.y-Home.z)/Spacing));
        }

        public static V Centre(V anchor,float t,int i=0)
        {
            var pos=Stations[i];
            float k=2.471f*i;
            float beat=t*(1.84f+.23f*Sin(k))+k;
            return anchor+(V)pos+new V(
                .29f*Sin(.368f*t+k)+.115f*Sin(.81f*t+k),
                .127f*Sin(.63f*t+.7f*k)+.054f*Sin(beat-.55f),
                .31f*Cos(.432f*t+.62f*k)+.106f*Sin(.79f*t+.38f*k));
        }

        static readonly int Root=Shader.PropertyToID("_BellRoot");
        static readonly int Traits=Shader.PropertyToID("_BellTraits");

        public void Draw(CommandBuffer cmd,Material ink,MaterialPropertyBlock props,V eye,V look,float t,CoastVisibility views)
        {
            if(eye.y>16)return;
            var origin=Cell(new Vector2(eye.x,eye.z));
            int count=0;
            for(int x=-1;x<=1;x++)for(int z=-1;z<=1;z++)
            {
                var cell=origin+new V(x*Spacing,0,z*Spacing);
                if((cell-eye).sqrMagnitude>34*34)continue;
                for(int i=0;i<Stations.Length;i++)
                {
                    float size=Stations[i].w;
                    var centre=Centre(cell,t,i);
                    var to=centre-V.up*size*.92f-eye;
                    float d=to.magnitude;
                    if(d>22 || V.Dot(look,to)<.22f*d-2.9f*size)continue;
                    // Fade neighbouring animals just before a close orbit crosses a
                    // trailing arm. The tracked animal stays visible at full zoom.
                    float clearance=i==0?1:SmoothStep(0,1,InverseLerp(size+.43f,size+1.18f,d));
                    if(clearance<=0)continue;
                    int lod=d<size*8.4f?2:d<size*18f?1:0;
                    var bell=new Bell{
                        pose=new Vector4(centre.x,centre.y,centre.z,size),
                        style=new Vector4(i*2.471f,Repeat(i*.683f,1),lod,clearance*(1-SmoothStep(0,1,InverseLerp(13,22,d)))),
                        distance=d
                    };
                    int j=count++;
                    while(j>0 && visible[j-1].distance<d){visible[j]=visible[j-1];j--;}
                    visible[j]=bell;
                }
            }
            for(int i=0;i<count;i++)
            {
                var b=visible[i];
                props.SetVector(Root,b.pose);
                props.SetVector(Traits,b.style);
                int lod=(int)b.style.z;
                // Shared grid sizes with BellGarden.hlsl. All surfaces are generated
                // by vertex ID and pass through the same depth test as the hull.
                int cap=lod==2?112*40:lod==1?56*20:32*10;
                int arms=lod==2?4*10*112:lod==1?4*5*40:4*3*20;
                int petals=lod==2?4*9*48:4*5*22;
                int threads=lod==2?48*5*54:lod==1?24*4*28:12*3*14;
                // Allow for the bell tilt, current and trailing oral arms.
                var box=new Bounds((V)b.pose-V.up*b.pose.w*.92f,V.one*(6.2f*b.pose.w));
                if(!views.Visible(box,3,2*(cap*(eye.y>-.32f?3:2)+arms+(lod>0?petals:0)+threads)))continue;
                void Emit(int pass,int quads)=>cmd.DrawProcedural(Matrix4x4.identity,ink,pass,MeshTopology.Triangles,6*quads,1,props);
                Emit(27,cap);
                Emit(28,threads);
                Emit(29,arms);
                if(lod>0)Emit(32,petals);
                Emit(30,cap);
                // When looking through the interface the transmission pass needs
                // the first surface's metric range, not an opacity in alpha.
                if(eye.y>-.32f)Emit(31,cap);
            }
        }
    }
}
