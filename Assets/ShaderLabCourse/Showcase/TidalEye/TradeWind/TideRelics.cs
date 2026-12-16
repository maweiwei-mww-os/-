using UnityEngine;
using static UnityEngine.Mathf;
using V = UnityEngine.Vector3;

namespace ShaderLabCourse.Showcase.TradeWind
{
    // The reliefs frame the puzzle in the resting view. Their geometry lives
    // in world space so that the reveal, shadows and reflections have depth.
    internal static class TideRelics
    {
        const float Tau = 2 * PI;
        const string Gold="F9AC31", Light="FFEB9B", Cream="FFF3D7", Dark="3D3051";
        const string Vermilion="EF4E34", Rose="FC7081", Jade="108575";
        static readonly V Y=V.up, Right=new V(.83867f,0,.54464f), Far=new V(-.54464f,0,.83867f);
        static readonly V PageUp=Far*.77715f+Y*.62932f;
        static V Ray(float angle) => Right*Cos(angle) + Far*Sin(angle);

        public static Mesh Spinner(int chapter)
        {
            var m=new InkMesh();
            if(chapter==0) Balloon(m,V.zero,.87f);
            else if(chapter==1) Bloom(m,V.zero,3.3f,true);
            else Planet(m,V.zero,3.42f,1,-24);
            return m.Bake("Tide Court / moving relic");
        }

        public static Mesh Border(int chapter,int size)
        {
            var m=new InkMesh();
            float h=6.75f*size+10.4f;
            V Place(float x,float y,float elevation=0) => new V(-.75f,elevation,.4f)+
                Right*(x*h)+Far*((y*h-(elevation-5.7f)*.62932f)/.77715f);
            if(chapter==0)
            {
                Arcade(m,Place(.61f,.109f),h);
                Balloon(m,Place(-.564f,.115f,8.3f),1.24f);
                Balloon(m,Place(-.731f,.214f,10.4f),.55f);
                Garden(m,Place(-.645f,-.225f),1.16f);
                Garden(m,Place(-.487f,-.312f),.57f);
                Garden(m,Place(.738f,-.284f),.91f);
            }
            else if(chapter==1)
            {
                // Broad negative spaces between the banks let the evening sea show through.
                void Raft(float x,float y,float r,float turn)
                {
                    V p=Place(x,y,.18f);
                    Leaf(m,p-Ray(turn)*(.48f*r),1.26f*r,turn);
                    Leaf(m,p+Ray(turn)*(.93f*r),.78f*r,turn+2.37f);
                    Bloom(m,p,r,true);
                }
                Raft(.662f,.18f,5.19f,.12f);
                Raft(-.604f,-.112f,4.33f,2.09f);
                Raft(-.736f,.173f,2.34f,1.34f);
                Raft(.664f,-.306f,1.8f,-.52f);
                for(int s=-1;s<=1;s+=2)
                for(int i=0;i<6;i++)
                {
                    float x=s*(.48f+.33f*i/5);
                    float y=(s<0 ? -.29f:.30f)+.043f*Sin(4*i);
                    V p=Place(x,y,.23f);
                    float r=.66f+.59f*(1+Cos(i*3.63f));
                    Leaf(m,p,r,i*1.38f);
                    if(i%2==1) Bloom(m,p,.63f*r,false);
                }
            }
            else
            {
                Planet(m,Place(-.602f,-.035f,7.9f),7.84f,0,32);
                Planet(m,Place(.684f,.244f,6.7f),4.95f,2,-25);
                Planet(m,Place(-.446f,-.284f,4.6f),2.19f,1,13);
                Planet(m,Place(.734f,-.287f,4.4f),1.95f,0,-32);
                for(int s=-1;s<=1;s+=2)
                for(int i=0;i<7;i++)
                {
                    float x=s*(.50f+.347f*i/6);
                    float y=.265f*Cos(2.38f*i+.48f*s);
                    V p=Place(x,y,4.5f);
                    Spark(m,p,.42f+.25f*Sin(1.97f*i));
                }
            }
            return m.Bake("Tide Court / relief");
        }

        // Twelve inflated gores, gold scallops, pennants and a wicker gondola.
        static void Balloon(InkMesh m,V p,float r)
        {
            float[] height={-1.56f,-1.37f,-.83f,.34f,1.3f,2.03f,2.57f,2.8f};
            float[] radius={.54f,.62f,1.2f,1.94f,2.09f,1.79f,1.06f,.31f};
            V At(float a,float h,float w) => p+r*(Ray(a)*w+Y*h);
            V Gore(int i,int j) => At(i*Tau/24,height[j],radius[j]*(i%2==0?.958f:1));
            for(int i=0;i<24;i++)
            {
                for(int j=0;j<7;j++)
                {
                    string c=j==0?Jade:j==1||j==6?Gold:i%4<2?Cream:j==2?Vermilion:"FF7326";
                    m.Quad(Gore(i,j),Gore(i+1,j),Gore(i+1,j+1),Gore(i,j+1),c);
                }
                if(i%2!=0) continue;
                V a=Gore(i,4), b=At((i+1)*Tau/24,.82f,2.08f), c1=Gore(i+2,4);
                m.Rod(a,b,.04f*r,Gold,4);
                m.Rod(c1,b,.04f*r,Gold,4);
                m.Tri(a,c1,b,i%4==0?Vermilion:Gold);
                if(i%4==0)
                {
                    V l=At(i*Tau/24,-1.41f,.65f),basket=At(i*Tau/24,-2.48f,.59f);
                    m.Rod(l,basket,.035f*r,Dark,4);
                    m.Gem(a,V.one*.14f*r,Light,5);
                    V tip=Gore(i,2)-Y*.68f*r;
                    m.Tri(Gore(i,2),Gore(i+1,2),tip,Jade);
                }
            }
            m.Rod(p+Y*2.8f*r,p+Y*3.1f*r,.37f*r,Gold,10,.08f*r);
            m.Rod(p-Y*3.25f*r,p-Y*2.56f*r,.44f*r,"AB5334",8,.64f*r);
            m.Rod(p-Y*2.6f*r,p-Y*2.44f*r,.72f*r,Gold,8);
            m.Gem(p-Y*2.26f*r,V.one*.25f*r,Light);
        }

        // A crumbling arcade, broken midway above the lagoon.
        static void Arcade(InkMesh m,V p,float h)
        {
            V Column(int i) => p+Right*(.112f*h*i)+Far*(.027f*h*i*(1-i));
            for(int i=-1;i<=2;i++)
            {
                V q=Column(i);
                float top=i==2?2.15f:3.91f;
                m.Rod(q-Y,q+Y*top,.53f,"DBC29C",8,.389f);
                m.Rod(q-Y,q+Y*.58f,.79f,Jade,8);
                m.Rod(q+Y*.58f,q+Y*.74f,.71f,Gold,8);
                m.Rod(q+Y*(top-.42f),q+Y*top,.47f,Cream,8,.69f);
                if(i==2) { Bloom(m,q+Y*top,.91f,false); continue; }
                V t=(Column(i+1)-q).normalized, n=V.Cross(t,Y);
                float span=V.Distance(q,Column(i+1))*.5f;
                V Arch(int j,int side,bool upper)
                {
                    float a=PI*j/12;
                    return q+t*(span*(1-Cos(a)))+n*(side*.48f)+Y*(upper?3.92f:1.97f+1.64f*Sin(a));
                }
                for(int j=0;j<(i==1?4:12);j++)
                {
                    for(int s=-1;s<=1;s+=2)
                        m.Quad(Arch(j,s,false),Arch(j+1,s,false),Arch(j+1,s,true),Arch(j,s,true),j%3==1?"FFD393":Cream);
                    m.Quad(Arch(j,1,false),Arch(j+1,1,false),Arch(j+1,-1,false),Arch(j,-1,false),"B77761");
                    m.Quad(Arch(j,1,true),Arch(j+1,1,true),Arch(j+1,-1,true),Arch(j,-1,true),Jade);
                }
                if(i==1)
                {
                    V a=Arch(4,1,true),b=Arch(4,-1,true);
                    m.Quad(a,b,b-4.1f*Y+.45f*t,a-4.1f*Y+.45f*t,"7ADDE1",-2);
                    m.Gem((a+b)*.5f-3.83f*Y,new V(.92f,.38f,.75f),Cream);
                }
                else m.Rod(q+Y*3.94f,Column(i+1)+Y*3.94f,.16f,Gold,6);
            }
        }

        static void Garden(InkMesh m,V p,float r)
        {
            m.Gem(p,new V(3,.95f,2.34f)*r,"937777",8);
            for(int i=0;i<7;i++)
            {
                V q=p+(Ray(i*Tau/7)*1.62f+Y*(1+.23f*Sin(i*3)))*r;
                m.Gem(q,V.one*r*(.84f+.29f*Cos(3*i)),i%2==0?Jade:"67AF68",6);
                if(i%2==0) Bloom(m,q+Y*.81f*r,r*(.87f+.31f*Sin(4*i)),false);
            }
            Bloom(m,p+Y*1.71f*r,1.16f*r,false);
        }

        static void Leaf(InkMesh m,V p,float r,float turn)
        {
            // Radial folds and a notch at the stem.
            V Edge(int i) => p+r*(Ray(turn+i*Tau/19)*(1+.08f*Cos(i*3.6f))+Y*(.057f+.032f*Sin(2.7f*i)));
            for(int i=0;i<18;i++)
            {
                V a=Edge(i),b=Edge(i+1);
                m.Tri(p,a,b,i%2==0?Jade:"239879");
                m.Quad(a,b,b-Y*.14f,a-Y*.14f,"095E69");
                if(i%3==0) m.Tri(p+Y*.03f,a+Y*.03f,V.Lerp(p,b,.22f)+Y*.03f,"7AC36C");
            }
        }

        // Each petal has a bowed keel, curled edges and a fine gold lip.
        static void Bloom(InkMesh m,V p,float r,bool lotus)
        {
            int layers=lotus?3:2;
            for(int k=0;k<layers;k++)
            {
                int count=lotus?11-2*k:6-k;
                for(int i=0;i<count;i++)
                {
                    float angle=Tau*(i+.49f*k)/count;
                    V u=Ray(angle),v=V.Cross(Y,u);
                    float reach=1-k*.184f, lift=.245f+k*.237f+.054f*Sin(6.87f*i);
                    float width=lotus?.205f:.391f;
                    V Petal(float t,float side)
                    {
                        float bow=Sin(t*PI);
                        return p+r*(u*(.08f+t*reach+.104f*bow)+v*(width*side*bow)+
                            Y*(t*t*lift+.128f*bow*Abs(side)+.056f*k));
                    }
                    for(int j=0;j<4;j++)
                    for(int s=-1;s<=1;s+=2)
                    {
                        float a=.25f*j,b=a+.25f;
                        V l=Petal(a,s),q=Petal(b,s),x=Petal(a,0),z=Petal(b,0);
                        string color=!lotus?(k==0?Vermilion:Rose):
                            j==0?"BC285A":k==0?"F55142":k==1?Rose:j==3?"FFF0BE":"FFA183";
                        if(j==0) m.Tri(x,q,z,color);
                        else if(j==3) m.Tri(x,l,z,color);
                        else m.Quad(x,l,q,z,color);
                        V rim=Y*.011f;
                        if(lotus && j==2)
                            m.Quad(l+rim,q+rim,V.Lerp(q,z,.14f)+rim,V.Lerp(l,x,.14f)+rim,Gold);
                        if(lotus && j==3) m.Tri(l+rim,z+rim,V.Lerp(l,x,.14f)+rim,Gold);
                    }
                }
            }
            m.Gem(p+Y*r*.342f,new V(.23f,.32f,.23f)*r,Gold,9);
            m.Gem(p+Y*r*.58f,new V(.145f,.224f,.145f)*r,Light,7);
        }

        static void Spark(InkMesh m,V p,float r)
        {
            for(int s=-1;s<=1;s+=2)
            {
                V a=p+PageUp*r*s,b=p+Right*.68f*r*s;
                m.Tri(a,p+Right*r*.17f,p-Right*r*.17f,Light);
                m.Tri(b,p+PageUp*r*.16f,p-PageUp*r*.16f,Gold);
            }
        }

        // Painted atmospheric belts follow the same oblique equator as the orbit.
        static void Planet(InkMesh m,V p,float r,int tint,float tilt)
        {
            V x=Right*Cos(tilt*Deg2Rad)+PageUp*Sin(tilt*Deg2Rad);
            V w=V.Cross(Right,PageUp), y=V.Cross(w,x);
            V z=(w-.373f*y).normalized;
            V n=V.Cross(z,x);
            V Equator(float a) => x*Cos(a)+z*Sin(a);
            V Surface(int i,int j)
            {
                float a=i*Tau/32,b=PI*(j/16f-.5f);
                b+=.068f*Sin(3*a+j*.45f)*Cos(b);
                return p+r*.558f*(Equator(a)*Cos(b)+n*Sin(b));
            }
            string main=tint==0?"E27754":tint==1?"22BAAF":"9D73F4";
            string bright=tint==0?"FFCB87":tint==1?"6EE8AD":"FAB1DF";
            for(int i=0;i<32;i++)
            for(int j=0;j<16;j++)
            {
                string c=j==6||j==11?Light:j==1||j==2||j==9||j==13?bright:main;
                V a=Surface(i,j),b=Surface(i+1,j),q=Surface(i+1,j+1),d=Surface(i,j+1);
                if(j==0) m.Tri(a,q,d,c);
                else if(j==15) m.Tri(a,b,d,c);
                else m.Quad(a,b,q,d,c);
            }
            for(int i=0;i<64;i++)
            {
                V a=r*Equator(i*Tau/64),b=r*Equator((i+1)*Tau/64);
                void Ring(float inner,float outer,string color)
                    => m.Quad(p+a*inner,p+a*outer,p+b*outer,p+b*inner,color);
                Ring(.662f,.69f,Light);
                Ring(.736f,.854f,i%8==0?Light:Gold);
                Ring(.91f,.943f,"FFDB6D");
                if(i%2==0) Ring(.96f,i%8==0?1.06f:1,Light);
                if(i%16==0) m.Gem(p+a*1.04f,V.one*r*.079f,Cream);
            }
            V satellite=p+r*(n*.563f-x*.66f);
            m.Gem(satellite,V.one*r*.143f,bright,10);
            Spark(m,p+r*(n*.42f+x*.39f),.159f*r);
        }
    }
}
