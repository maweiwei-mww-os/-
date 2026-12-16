using UnityEngine;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector3;

namespace ShaderLabCourse.Showcase.TradeWind
{
    internal static class TideProps
    {
        public static Mesh Aqueduct()
        {
            var m=new InkMesh();
            m.Box(new V(0,1.28f,0),new V(3.35f,3.27f,5.38f),"387F87");
            m.Box(new V(0,2.5f,0),new V(3.59f,.16f,5.4f),"F0A53C");
            m.Quad(new V(-1,3.05f,-2.7f),new V(-1,3.05f,2.7f),
                new V(1,3.05f,2.7f),new V(1,3.05f,-2.7f),"32B5CD",-1);
            for(int s=-1;s<=1;s+=2)
            {
                m.Box(new V(1.36f*s,3,0),new V(.72f,.4f,5.4f),"FFF0CB");
                m.Box(new V(1.14f*s,3.21f,0),new V(.16f,.06f,5.4f),"F0B74D");
                for(int i=-1;i<=1;i+=2)
                {
                    V p=new V(s*1.6f,3.14f,i*2.4f);
                    m.Rod(p,p+V.up*.67f,.25f,"275474");
                    m.Gem(p+V.up*.75f,V.one*.31f,"FFB637",6);
                }
            }
            return m.Bake("Tides / lock chamber");
        }

        public static Mesh Spill()
        {
            var m=new InkMesh();
            for(int i=0;i<8;i++)
            {
                V a=new V(i*.22f-.88f,3.1f,0);
                V b=a+new V(0,-.18f,.19f);
                V c=b+new V(0,-3.16f,.11f);
                V step=V.right*.218f;
                m.Quad(a,a+step,b+step,b,"BAFFFF",-2);
                m.Quad(b,b+step,c+step,c,"BAFFFF",-2);
                V crest=b+new V(0,.17f,0);
                m.Tri(crest,crest+step,crest+new V(.11f,.2f+.17f*Sin(i*3.5f),.12f),"FFFFFF",-2);
            }
            return m.Bake("Tides / spillway");
        }

        public static Mesh Pointer()
        {
            var m=new InkMesh();
            V p=new V(0,.38f,0);
            for(int i=0;i<6;i++)
            {
                float a=i*PI/3,b=(i+1)*PI/3;
                V u=p+new V(Cos(a),0,Sin(a))*.59f,v=p+new V(Cos(b),0,Sin(b))*.59f;
                m.Tri(u,v,p+V.up*.73f,i%2==0?"FFFFC5":"FFC93C");
                m.Tri(u,v,p-V.up*1.18f,i%2==0?"FFBD27":"FF741F");
            }
            return m.Bake("Tides / compass point");
        }

        public static Mesh Drift(int chapter,int size)
        {
            var m=new InkMesh();
            var rng=new System.Random(503+chapter);
            float R()=>(float)rng.NextDouble();
            for(int i=0;i<165;i++)
            {
                var p=new V((R()-.5f)*size*15,12*R()+.9f,(R()-.5f)*size*12);
                float r=.06f+R()*.13f;
                var u=new V(r,.36f*r,r*.15f);
                var v=new V(.32f*r,-.17f*r,.48f*r);
                m.Quad(p-u,p-v,p+u,p+v,i%3==0?"FFF6B3":chapter==0?"FF8190":chapter==1?"FFC45B":"98F6FF",-3);
            }
            return m.Bake("Tides / drifting petals");
        }

        public static Mesh Waystone()
        {
            var m=new InkMesh();
            for(int s=-1;s<=1;s+=2)
            {
                V p=V.right*(s*6.4f);
                m.Rod(p-V.up,p+V.up*1.1f,1.7f,"2A4563",8,1.51f);
                m.Rod(p+V.up*1.1f,p+V.up*1.4f,1.57f,"FDB02E",8,1.29f);
                m.Rod(p+V.up*1.4f,p+V.up*5.26f,1.26f,"FFEECA",8,.82f);
                m.Rod(p+V.up*5.26f,p+V.up*5.72f,1.24f,"1B777C",8);
                m.Gem(p+V.up*6.6f,new V(.73f,1.33f,.73f),"FFB62F",6);
                m.Gem(p+V.up*8.54f,V.one*.34f,"FFF1C6",7);
                for(int j=0;j<5;j++)
                {
                    float a=j*.27f;
                    V q=new V(s*(6.41f-j*.81f),9.63f+2.11f*Sin(a),0);
                    m.Gem(q,V.one*(.19f+.04f*j),"FFE177",5);
                }
            }
            return m.Bake("Tides / sea markers");
        }
    }
}
