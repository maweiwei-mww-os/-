using UnityEngine;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector3;

namespace ShaderLabCourse.Showcase.TradeWind
{
    internal static class Quayside
    {
        const string Ivory="EAC48E", Iron="174457", Brass="CA822C", Red="C2403A";
        // The western pier carries a cargo derrick. A short string of pot
        // buoys on the next pier marks the edge of the unloading berth.
        static void Derrick(InkMesh m,V foot)
        {
            const string Teak="81513A", Sun="CB8042", Line="523847";
            V Mast(float h)=>foot+V.up*h;
            V boom=new V(-.855f,0,-.518f);
            V end=Mast(6.12f)+boom*4.19f;
            m.Rod(foot,Mast(.56f),.62f,Iron,8,.51f);
            m.Rod(Mast(.49f),Mast(7.91f),.37f,Teak,7,.19f);
            m.Rod(Mast(2.11f),end,.24f,Sun,6,.15f);
            m.Rod(Mast(.82f),Mast(3.69f)+boom*1.51f,.16f,Teak,5);
            m.Rod(Mast(7.37f),end,.073f,Line,4);
            m.Rod(Mast(7.37f),foot+new V(-1.57f,0,1.14f),.061f,Line,4);
            foreach(float y in new[]{.62f,1.98f,2.35f,6.93f,7.34f})
                m.Rod(Mast(y),Mast(y+.136f),.33f-.014f*y,Brass,7);
            // Two pulleys and an open sling put a recognisable silhouette
            // over water without a suspended crate obstructing navigation.
            V low=end-V.up*2.6f;
            foreach(V p in new[]{end,low})
            {
                m.Rod(p-V.right*.14f,p+V.right*.14f,.286f,Iron,9);
                m.Rod(p-V.right*.17f,p+V.right*.17f,.141f,Brass,7);
            }
            for(int s=-1;s<=1;s+=2)
            {
                V a=V.forward*(s*.21f);
                m.Rod(end+a,low+a,.041f,Line,4);
                m.Rod(low,low+boom*.74f*s-V.up*.77f,.043f,Teak,4);
            }
            m.Rod(low+boom*.74f-V.up*.77f,low-boom*.74f-V.up*.77f,.097f,Sun,5);
            for(int i=0;i<7;i++)
            {
                float u=i/3f-1;
                V a=low+boom*u*.72f-V.up*.77f;
                V b=a+V.up*(-.93f+.34f*u*u)+V.right*.15f;
                m.Rod(a,b,.03f,Iron,4);
                if(i!=0)
                {
                    float v=u-1/3f;
                    V c=low+boom*v*.72f+V.up*(-1.7f+.34f*v*v)+V.right*.15f;
                    m.Rod(b,c,.056f,Teak,4);
                    m.Rod(a,c,.019f,Line,4);
                }
            }
            V tip=Mast(7.87f);
            m.Face(tip,tip-V.up*.79f,tip+V.right*2.39f-V.up*.32f,Red,2,2,3.3f);
        }

        // Tethered caiques occupy the existing collision circles of the piers.
        // Hull, rub rail and benches share one swell sample per vertex.
        static void Caique(InkMesh m,float pier,int sign,float yaw,string hull)
        {
            const float buoy=-.32f;
            V origin=new V(pier+sign*3.38f,0,32.1f);
            V run=new V(Sin(yaw),0,Cos(yaw)),across=V.Cross(V.up,run);
            V P(float t,float side,float h)
            {
                float beam=(1-.81f*t*t-.145f*t)*(.59f+.37f*h);
                return origin+run*(2.33f*t)+across*side*beam+V.up*(h+.26f*t*t+.094f*t);
            }
            for(int j=0;j<10;j++)
            {
                float t=j*.2f-1,u=t+.2f;
                for(int k=-1;k<=1;k+=2)
                {
                    m.Quad(P(t,k,-.37f),P(u,k,-.37f),P(u,k,.46f),P(t,k,.46f),hull,buoy);
                    m.Quad(P(t,k,.46f),P(u,k,.46f),P(u,k,.58f),P(t,k,.58f),Ivory,buoy);
                    m.Quad(P(t,k,.58f),P(u,k,.58f),P(u,k,.71f),P(t,k,.71f),Iron,buoy);
                }
                m.Quad(P(t,-1,.18f),P(u,-1,.18f),P(u,1,.18f),P(t,1,.18f),"6A4242",buoy);
                if(j==2 || j==5 || j==8)
                    m.Quad(P(t,-1,.48f),P(u,-1,.48f),P(u,1,.48f),P(t,1,.48f),"C58D53",buoy);
            }
            for(int side=-1;side<=1;side+=2)
            {
                m.Quad(P(side,-1,-.37f),P(side,1,-.37f),P(side,1,.71f),P(side,-1,.71f),hull,buoy);
                V a=P(side,-sign,.71f),b=new V(pier+sign*1.86f,1.71f,32.32f+side*1.66f);
                V r=run*.035f;
                m.Face(a-r,a+r,b-r,"693D31",buoy,buoy,0);
                m.Face(a+r,b+r,b-r,"693D31",buoy,0,0);
            }
            // A port-hand fender and cork fishing floats.
            for(int i=0;i<6;i++)
            {
                V p=origin+across*(sign*1.08f)+run*(1.17f-i*.48f)+V.up*.135f;
                for(int j=0;j<5;j++)
                {
                    float a=j*2*PI/5,b=a+2*PI/5;
                    V l=p+new V(Cos(a),0,Sin(a))*.17f,r=p+new V(Cos(b),0,Sin(b))*.17f;
                    m.Tri(l,r,p+V.up*.29f,i%3==2?Red:"DEAC65",buoy);
                    m.Tri(l,r,p-V.up*.29f,Iron,buoy);
                }
            }
        }

        static void Pilings(InkMesh m)
        {
            Derrick(m,new V(-49.44f,1.29f,31.92f));
            Caique(m,-48,-1,-.18f,"237F7F");
            Caique(m,-25,1,.12f,"AC422B");
            Caique(m,-2,-1,.17f,"1E6A79");
            Caique(m,-2,1,-.15f,"D18238");
            // Block facing, submerged course and asymmetric storm repairs.
            for(int i=0;i<52;i++)
            {
                float x=-59.76f+i*1.4f;
                float h=.57f+.12f*Sin(i*3.22f);
                m.Box(new V(x,.62f+h*.5f,37.98f),new V(1.372f,h,.28f),
                    i%7==1?"84565C":i%3==2?"A5694C":"9D624A");
                if(i%3!=1)continue;
                V a=new V(x,1.52f,37.71f),b=a+V.right*4.2f;
                for(int j=0;j<6;j++)
                {
                    V U(float f)=>V.Lerp(a,b,f)-new V(0,f*(1-f)*2.94f,.22f);
                    m.Rod(U(j/6f),U((j+1)/6f),.057f,Iron,4);
                    if(i%2==1 && j%2==1)m.Gem(U(j/6f),V.one*.18f,Brass,4);
                }
            }
            for(int i=0;i<3;i++)
            {
                float x=-48+23*i;
                for(int j=0;j<22;j++)
                {
                    float len=3.76f+.076f*Cos(j*5.3f);
                    m.Box(new V(x,1.306f,27.23f+j*.5f),new V(len,.052f,.474f),
                        j%5==1?"8E5C3C":j%3==1?"AA724B":"A56743");
                }
                for(int j=0;j<2+i;j++)
                {
                    V p=new V(x-1.23f+.11f*Sin(j),1.31f,34.85f-1.07f*j);
                    m.Rod(p,p+V.up*.57f,.418f,"AC6D42",8,.52f);
                    m.Rod(p+V.up*.57f,p+V.up*1.14f,.52f,"845236",8,.412f);
                    m.Rod(p+V.up*.09f,p+V.up*.2f,.473f,Iron,8);
                    m.Rod(p+V.up*.96f,p+V.up*1.06f,.471f,Iron,8);
                }
                Light(m,new V(x+1.81f,2.1f,27.33f),.89f);
            }
        }

        // The east bank of the lagoon descends to the old sandstone quay.
        public static Mesh Build()
        {
            var m=new InkMesh();
            Pilings(m);
            V P(int i)=>new V(-84.75f+i*.61f,10.035f-i*.198f,39.42f);
            for(int i=0;i<=40;i++)
            {
                var p=P(i);
                m.Box(p-V.up*.21f,new V(.64f,.39f,3.83f),i%4==0?"FFEED5":"EBC68D");
                for(int s=-1;s<=1;s+=2)
                {
                    V z=new V(0,0,1.82f*s);
                    if(i<40)m.Rod(p+z-V.up*.465f,P(i+1)+z-V.up*.465f,.31f,"155766",5);
                    if(i%4!=0)continue;
                    V post=p+z;
                    m.Rod(post-V.up*.64f,post+V.up*1.02f,.14f,Iron,7);
                    m.Gem(post+V.up*1.06f,V.one*.183f,Brass);
                    if(i<40)m.Rod(post+V.up*.94f,P(i+4)+z+V.up*.94f,.087f,Brass,5);
                    if(i%8==0)
                    {
                        m.Rod(new V(post.x,-1.72f,post.z),post,.48f,"B86848",8,.346f);
                        m.Rod(post-V.up*.72f,post-V.up*.36f,.55f,Ivory,8);
                        Light(m,post+V.up*1.13f,.68f);
                    }
                }
            }
            for(int i=0;i<8;i++)
            {
                V p=new V(-55+8.9f*i,2.08f,39.25f);
                if(i!=0 && i!=5 && i!=7)continue;
                string fabric=i%3==0?Red:i%3==1?"279E95":"F3B23A";
                for(int s=-1;s<=1;s+=2)
                    m.Rod(p+V.right*s*2.21f,p+V.right*s*2.21f+V.up*3.15f,.078f,Iron);
                for(int k=-4;k<4;k++)
                {
                    string shade=k%2==0?fabric:Ivory;
                    V h=p+new V(k*.61f,3.21f,1.29f),edge=h-new V(0,.66f,1.86f);
                    V run=V.right*.61f;
                    m.Quad(h,h+run,edge+run,edge,shade);
                    m.Face(edge,edge+run,edge+.5f*run-V.up*.39f,shade,0,0,.65f);
                }
                m.Box(p+V.up*.43f,new V(3.3f,.88f,.88f),"954636");
                m.Box(p+V.up*.9f,new V(3.44f,.124f,.95f),Ivory);
                for(int k=0;k<8;k++)
                    m.Gem(p+new V(-1.34f+k*.38f,1.15f+.078f*Sin(k*7),.063f*Cos(k*11)),V.one*.229f,k%3==0?"DF9A35":"CD5930",4);
                Light(m,p+new V(2.19f,3.14f,0),.69f);
            }
            for(int i=0;i<7;i++)
            {
                float x=-56+i*9;
                if(i==2 || i==3 || i==4)continue;
                V Node(float f)=>new V(x+9*f,6.34f-(3.48f+1.35f*Sin(i*5))*f*(1-f),37.95f);
                m.Rod(Node(0),Node(0)-V.up*4.86f,.078f,Iron);
                for(int j=0;j<9;j++)
                {
                    V a=Node(j/9f),b=Node((j+1)/9f);
                    m.Rod(a,b,.019f,Iron,3);
                    if(j%2==1)m.Face(a,b,(a+b)*.5f-V.up*(.54f+.09f*Sin(j*4.56f)),(i+j)%3==0?Red:j%3==0?"E2A542":"308F7F",0,0,.39f);
                }
            }
            foreach(float x in new[]{-38f,7f})
                m.Rod(new V(x,2,37.95f),new V(x,6.34f,37.95f),.078f,Iron);
            return m.Bake("The silk stair / harbour market",true);
        }
        static void Light(InkMesh m,V p,float s)
        {
            var y=V.up*s;
            m.Rod(p,p+y*.17f,s*.29f,Brass);
            for(int i=0;i<6;i++)
            {
                float a=i*PI/3,b=a+PI/3;
                var l=p+new V(Cos(a),0,Sin(a))*s*.275f;
                var r=p+new V(Cos(b),0,Sin(b))*s*.275f;
                m.Quad(l,r,r+y,l+y,"FFDD74",-1.5f);
            }
            m.Rod(p+y,p+1.39f*y,.4f*s,Iron,6,.037f);
        }

        // A handful of seed tufts and flower petals carried along the hanging terraces.
        public static Mesh Petals()
        {
            var m=new InkMesh();
            var rng=new System.Random(543111);
            float Range(float lo,float hi)=>Lerp(lo,hi,(float)rng.NextDouble());
            for(int i=0;i<365;i++)
            {
                float f=Range(0,1);
                float r=Range(.042f,.128f);
                V p=new V(-127+Range(-16,15),17+f*25+Range(-3,7),69+f*98);
                V x=new V(.65f,.45f,.42f)*r,z=new V(-.44f,-.4f,1.44f)*r;
                m.Quad(p-x,p+z,p+x,p-z,i%3==0?"FFF8C3":i%3==1?"F67539":"FF92A0",-3);
            }
            return m.Bake("Drifting petals");
        }
    }
}
