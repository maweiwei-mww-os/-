using UnityEngine;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector3;

namespace ShaderLabCourse.Showcase.TradeWind
{
    // The same meshes pass through the sun, mirrored and main colour plates.
    internal sealed class WindGarden : System.IDisposable
    {
        public readonly Mesh Ruins;
        readonly Wayfarer runner=new Wayfarer();
        readonly Mesh spiral=Ribbons(),guardian=Spirit(),seal=Seal(),orb=Mote();
        // The garden owns its terrain whether baked here or by the shared world.
        public WindGarden(Mesh terrain=null)
        {
            Ruins=terrain?terrain:SkyRuins.Build(CliffRun.Isles);
        }
        static Mesh Ribbons()
        {
            var m=new InkMesh();
            for(int i=0;i<6;i++)
            {
                V Point(float u,float h)
                {
                    float angle=u*6.2f+i*PI/3;
                    float radius=1.54f+.25f*(i%3)+.92f*Sin(u*PI);
                    return new V(Cos(angle)*radius,u+h,Sin(angle)*radius);
                }
                for(int k=0;k<32;k++)
                {
                    float u=k/32f,v=(k+1)/32f;
                    m.Quad(Point(u,0),Point(u,.015f*Sin(u*PI)),Point(v,.015f*Sin(v*PI)),Point(v,0),
                        i%2==0?"42FFD5":"FFF294",-1.5f);
                }
            }
            return m.Bake("Rising wind / threads");
        }
        static Mesh Mote()
        {
            var m=new InkMesh();
            m.Gem(V.zero,new V(.19f,.58f,.19f),"FFF669",5);
            return m.Bake("Sunseed");
        }
        static Mesh Seal()
        {
            var m=new InkMesh();
            for(int i=0;i<72;i++)
            {
                V P(int j,float d)=>new V(Cos(j*PI/36)*d,.02f,Sin(j*PI/36)*d);
                m.Quad(P(i,1),P(i,.957f),P(i+1,.957f),P(i+1,1),i%6==0?"FFEB87":"55FCEA",-1.5f);
                if(i%6==0) m.Tri(P(i,1),P(i+1,1),P(i,1.12f),"FFEE87",-1.5f);
            }
            return m.Bake("Spirit / resonance");
        }
        static Mesh Spirit()
        {
            var m=new InkMesh();
            m.Gem(V.zero,new V(1.2f,1.15f,1.05f),"28214F",10);
            m.Gem(-V.forward*.87f,new V(.98f,.87f,.35f),"E44530",8);
            for(int s=-1;s<=1;s+=2)
            {
                V a=new V(.19f*s,0,-1.25f);
                m.Tri(a,a+new V(.69f*s,.36f,.14f),a+new V(.28f*s,-.2f,.04f),"FFF689",-1.5f);
                m.Rod(new V(s*.62f,.56f,0),new V(s*1.03f,1.73f,-.2f),.38f,"FFB63A",7,.03f);
                for(int k=0;k<4;k++)
                {
                    V p=new V(.72f*s,.5f-.27f*k,0);
                    V tip=new V(s*(3.5f-.38f*k),1.52f-.77f*k,.26f);
                    m.Face(p,p-V.up*.41f,tip,k%2==0?"692568":"D34964",5,5,6.1f);
                    m.Face(p+V.up*.11f,p,tip,"FFC55C",5,5,6.1f);
                }
            }
            m.Gem(V.down*1.29f,new V(.2f,.35f,.2f),"FFBD36");
            return m.Bake("The vermilion kite");
        }

        public void Populate(CliffRun r,System.Action<Mesh,Matrix4x4> draw)
        {
            float t=r.Age;
            runner.Pulse=r.Pulse;runner.Hurt=r.Hurt;
            runner.Draw(r.Foot,r.Yaw,r.Stride,r.Speed,r.Vertical,r.Ground>=0,r.Climbing,r.Gliding,t,draw);
            void Mark(Mesh m,V p,V scale,float spin=0)=>draw(m,Matrix4x4.TRS(p,Quaternion.Euler(0,spin,0),scale));
            var spout=CliffRun.Point(CliffRun.Thermal,11.4f);
            Mark(spiral,spout,new V(1.44f,16,1.44f),-122*t);
            for(int j=0;j<16;j++)
            {
                float a=j*7.666f+t*1.7f;
                var v=spout+new V(Cos(a)*3,Repeat(j*3.4f+t*7,16),Sin(a)*3);
                Mark(orb,v,V.one*.59f);
            }
            if(r.Pulse<.51f)
            {
                float k=.01f+r.Pulse*23;
                Mark(seal,r.Source,V.one*k,t*70);
                Mark(spiral,r.Source-V.up,new V(k*.34f,2.5f,k*.34f),t*138);
            }
            if(r.Combat)
            {
                var d=r.Enemy-r.Foot;
                Mark(guardian,r.Enemy,V.one,Atan2(d.x,d.z)*Rad2Deg);
                float k=CliffRun.Isles[r.Checkpoint].z-.3f;
                Mark(seal,CliffRun.Point(CliffRun.Center(r.Checkpoint),r.Floor+.11f),V.one*k,t*23);
            }
            else
            {
                var target=CliffRun.Point(CliffRun.Center(r.Next),CliffRun.Isles[r.Next].w+.12f);
                Mark(seal,target,V.one*2.16f,-t*45);
                Mark(orb,target+V.up*(1.73f+.32f*Sin(t*3)),V.one*1.8f,t*90);
                if(r.Won)Mark(spiral,target,new V(2,12,2),t*110);
            }
        }
        public void Dispose()
        {
            runner.Dispose();
            foreach(Mesh mesh in new[]{Ruins,spiral,guardian,orb,seal})
                if(Application.isPlaying)Object.Destroy(mesh);else Object.DestroyImmediate(mesh);
        }
    }
}
