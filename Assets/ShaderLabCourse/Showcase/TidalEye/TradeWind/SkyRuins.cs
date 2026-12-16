using UnityEngine;
using static UnityEngine.Mathf;
using V = UnityEngine.Vector3;

namespace ShaderLabCourse.Showcase.TradeWind
{
    // Wind gardens. Each site holds x, z, radius and upper terrace height.
    internal static class SkyRuins
    {
        const string Stone="FFE4A6", Marble="FFF6DC", Rust="B85F46", Shadow="573448",
                     Gold="FFA628", Light="FFF792", Roof="087E89", Jade="174E65",
                     Leaf="AFDC43", Lime="D6EB57", Ink="272544", Stream="44DBE1";
        static readonly V X=V.right,Y=V.up,Z=V.forward;
        static readonly string[] Rock={"634360","9D5053","8A4853","BB6556","CA7258","644463"};
        static readonly string[] Grass={"80BD55","53A657","91C657","69B14E"};
        const float Tau=2*PI;
        static V Rad(float a)=>Cos(a)*X+Sin(a)*Z;
        static V Face(float a)=>Cos(a)*X+Sin(a)*Y;
        static float Random01(int i)=>Repeat(Sin(i*17.395f+3.78f)*913.73f,1);
        static V Centre(Vector4 p)=>new V(p.x,p.w,p.y);

        public static Mesh Build(Vector4[] isles)
        {
            var m=new InkMesh();
            Append(m,isles);
            return m.Bake("Garden of the copper sun");
        }

        internal static void Append(InkMesh m,Vector4[] isles)
        {
            for(int i=0;i<isles.Length;i++)
            {
                V p=Centre(isles[i]);
                float r=isles[i].z;
                Mesa(m,p,r,i,false);
                Meadow(m,p,r,i);
                if(i==isles.Length-1)
                {
                    SunGate(m,p,1.14f);
                    Maple(m,p-X*r*.79f+Z*3.5f,-1,1.52f);
                    Maple(m,p+X*r*.79f+Z*3.14f,1,1.2f);
                    Belfry(m,p+X*7.4f-Z*4.22f,1);
                }
                else if(i%4==0)
                {
                    Maple(m,p-X*r*.81f-Z*1.22f,-1,1.5f);
                    Belfry(m,p+Rad(.71f)*r*.83f,1);
                }
                else if(i%4==1)
                {
                    Maple(m,p+X*r*.76f,1,1.22f);
                    Belfry(m,p+Rad(2.27f)*r*.79f,-1);
                }
                else if(i%4==2)
                {
                    Sanctuary(m,p-X*r*.586f+Z*1.74f,r*.432f,3);
                    Maple(m,p+X*r*.77f-Z*2.61f,1,.91f);
                }
                else
                {
                    Maple(m,p-X*r*.77f,-1,1.18f);
                    BrokenPier(m,p+Rad(-.77f)*r*.87f,1.08f);
                }
            }
            if(isles.Length>0) Horizon(m,Centre(isles[isles.Length-1]));
        }

        // A clean cornice rests on the irregular basalt under the garden.
        static void Mesa(InkMesh m,V p,float r,int seed,bool far)
        {
            int n=far?16:32;
            float depth=r*(.87f+.42f*Random01(seed));
            V Point(int k,int row)
            {
                int j=k%n;
                float a=j*Tau/n, f=Random01(j+51*seed);
                V dir=Rad(a);
                switch(row)
                {
                    case 0:return p+dir*r;
                    case 1:return p+dir*r*1.004f-Y*(.22f+.14f*f);
                    case 2:return p+dir*r*.979f-Y*(.48f+.4f*f);
                    case 3:return p+dir*r*(.82f+.15f*f)-Y*depth*(.32f+.21f*f);
                    case 4:return p+dir*r*(.34f+.32f*f)-Y*depth*(.64f+.27f*f);
                    default:return p-Y*depth*1.13f+X*.11f*r;
                }
            }
            for(int j=0;j<n;j++)
            {
                V a=Point(j,0), b=Point(j+1,0);
                m.Tri(p,b,a,Grass[seed%4]);
                for(int row=1;row<=5;row++)
                {
                    V c=Point(j+1,row),d=Point(j,row);
                    string tone=row==1?(j%3==0?Leaf:"67AB40"):row==2?"F2AB56":
                        row==5?Shadow:Rock[(j+seed*2+row)%6];
                    m.Tri(a,b,c,tone);
                    if(row<5)m.Tri(a,c,d,row==3?Rock[(j*5+seed)%6]:tone);
                    a=d;b=c;
                }
                if(j%4==1)
                {
                    V spur=Point(j,3);
                    m.Rod(spur,Point(j,4)-Y*depth*.31f,r*.126f,Shadow,5,0);
                    m.Gem(spur-Y*.68f,new V(.24f,.89f,.23f),j%3==0?Gold:Jade,4);
                }
            }
        }

        // Each landing has a different mosaic of grass and small blossoms.
        static void Meadow(InkMesh m,V p,float r,int seed)
        {
            for(int j=0;j<86;j++)
            {
                int k=seed*203+j;
                float a=k*2.4f;
                V u=Rad(a), v=Rad(a+PI*.5f);
                V t=p+u*r*(.68f+.305f*Random01(k))+Y*.017f;
                float h=.115f+Random01(k+847)*.31f;
                m.Tri(t-v*h*.7f,t-u*h*2,t+v*h*.87f,j%2==0?"64AA41":Leaf);
                if(j%3!=0)m.Face(t-v*.09f,t+v*.09f,t+Y*h+X*h*.4f,j%4==0?Lime:"62A644",0,0,.37f);
                if(j%4==0)
                {
                    V b=t+Y*.23f;
                    for(int f=0;f<5;f++)
                        m.Tri(b,b+Rad(f*1.257f)*.17f+Y*.043f,b+Rad(f*1.257f+.94f)*.18f+Y*.056f,
                            j%12==0?"FF711E":Marble);
                    m.Tri(b-X*.054f,b+Y*.105f,b+X*.054f,Gold);
                }
                if(Abs(u.x)>.72f && j%7==0)
                    m.Gem(t,new V(.46f,h*1.34f,.45f),j%2==0?"29A569":"5FB939",5);
            }
        }


        // Sweeping branches reach out over the drop. Three overlapping planes
        // of foliage colour each crown from dark carmine to sunlit apricot.
        static void Maple(InkMesh m,V p,int side,float s)
        {
            V outwards=X*side;
            V knot=p+s*(Y*1.82f+outwards*.6f);
            m.Rod(p-Y*.08f,knot,.51f*s,Shadow,7,.29f*s);
            for(int j=0;j<4;j++)
                m.Rod(p+Y*.39f,p+Rad(j*1.57f)*s*.96f,.224f*s,"843749",5,.045f);
            for(int j=0;j<7;j++)
            {
                V axis=Rad(j*2.4f);
                float radius=j==6?.24f:1.52f+.38f*Sin(j*5);
                V tip=knot+s*(axis*radius+outwards*.86f+Y*(1.18f+.382f*j));
                V elbow=V.Lerp(knot,tip,.53f)-Y*.47f;
                m.Rod(knot,elbow,s*.196f,Shadow,5,s*.148f);
                m.Rod(elbow,tip,s*.152f,"7E3244",5,.054f);
                m.Gem(tip,s*new V(1.74f,.73f,1.62f),j%2==0?"B3223D":"DB2832",7);
                m.Gem(tip+Y*s*.48f,s*new V(1.56f,.79f,1.49f),j%2==0?"FB402C":"FE6326",7);
                m.Gem(tip+s*(Y*.91f+axis*.32f),s*new V(.93f,.48f,.86f),j%2==0?"FF8424":"FFAB29",6);
                for(int f=0;f<4;f++)
                {
                    V leaf=tip+Rad(j+f*1.72f)*1.72f*s-Y*(.63f*Random01(j*9+f));
                    m.Tri(leaf-X*.18f,leaf+Z*.19f,leaf+X*.16f+Y*.21f,f==0?Gold:"FF4931",-3);
                }
            }
        }

        internal static void Falls(InkMesh m,V p,V outward,float r,float width,float height)
        {
            V across=Vector3.Cross(Y,outward);
            float w=width*r;
            V crest=p+outward*(r+.082f)+Y*.062f;
            V Bottom(int j,float offset)=>crest+outward*(.86f+.22f*Sin(j*3.4f))
                +across*offset*w*.82f-Y*height;
            for(int i=0;i<9;i++)
            {
                float u=i/9f*2-1,v=(i+1)/9f*2-1;
                string c=i==0 || i==8?Marble:i%3==1?"8EFFFF":i%2==0?"158FB7":Stream;
                V bottom=Bottom(i,u);
                V a=crest+across*u*w,b=crest+across*v*w;
                m.Quad(a,b,b-outward*w,a-outward*w,c,-1f);
                m.Quad(a,b,Bottom(i+1,v),bottom,c,-1.75f);
                m.Gem(a,new V(.32f,.175f,.32f),i%3==0?Stream:Marble,5);
                m.Gem(bottom,new V(.61f,.4f,.78f),"B8FCF8",5);
            }
        }

        static void BrokenPier(InkMesh m,V p,float s)
        {
            m.Box(p+Y*.19f,s*new V(1.28f,.42f,1.28f),Rust);
            m.Box(p+Y*.45f,s*new V(1.39f,.22f,1.39f),Stone);
            m.Rod(p+Y*.43f,p+Y*1.97f*s,.61f*s,Marble,8,.48f*s);
            m.Box(p+Y*1.95f*s,new V(1.25f,.37f,1.25f)*s,Stone,17);
            m.Box(p+X*.42f+Y*.19f-Z*.94f,new V(.88f,.43f,.66f),Stone,-32);
        }

        static void Belfry(InkMesh m,V p,int side)
        {
            BrokenPier(m,p,.82f);
            V mast=p+Y*4.48f, end=mast+X*side*1.73f;
            m.Rod(p+Y,mast+Y*.71f,.112f,Jade,6,.081f);
            m.Rod(mast-X*side*.39f,end,.085f,Rust,5);
            m.Gem(mast+Y*.61f,new V(.23f,.41f,.22f),Gold);
            for(int i=0;i<3;i++)
            {
                V a=end-X*side*.47f*i;
                V b=a-Y*(.65f+.64f*Random01(i));
                m.Rod(a,b,.029f,Gold,4);
                m.Rod(b,b-Y*.41f,.134f,Gold,6,.246f);
                m.Gem(b-Y*.59f,new V(.085f,.26f,.093f),Stream,5);
            }
            V foot=mast+Y*.48f;
            V fly=foot+X*(2.5f*side)+Y*.21f;
            m.Face(foot,foot-Y*.76f,fly,"F73831",2,2,2.89f);
            m.Face(foot-Y*.68f,foot-Y*1.08f,fly-Y*.7f,Gold,2,2,3);
        }

        static void SunGate(InkMesh m,V p,float s)
        {
            void Block(float x,float y,float w,float h,float d,string ink)
                =>m.Box(p+s*(X*x+Y*y),s*new V(w,h,d),ink);
            foreach(int sign in new[]{-1,1})
            {
                float x=sign*3.84f;
                Block(x,.33f,1.68f,.66f,2.02f,Rust);
                Block(x,.85f,1.59f,.43f,1.84f,Gold);
                V b=p+X*x*s;
                m.Rod(b+Y*s,b+Y*s*5.51f,.796f*s,Marble,8,.65f*s);
                m.Rod(b+Y*s*5.37f,b+Y*s*5.85f,.7f*s,Stone,8,1.02f*s);
                Block(x,5.97f,1.95f,.39f,2.14f,Jade);
                Block(x,6.23f,2.07f,.19f,2.28f,Gold);
                V end=b+(X*sign*2.08f+Y*7.87f)*s;
                m.Rod(b+Y*6*s,end,.46f*s,Roof,6,.062f*s);
                m.Rod(end,end-Y*s*2.11f,.038f*s,Rust,4);
                m.Gem(end-Y*s*2.24f,new V(.35f,.81f,.35f)*s,Gold,6);
                V banner=b+X*sign*1.07f*s+Y*5.94f*s;
                V tail=banner-Y*3.05f*s, width=X*.42f*s;
                m.Quad(banner-width,banner+width,tail+width,tail-width,"F3492C",.55f);
                m.Tri(tail-width,tail+width,tail-Y*.85f*s,Gold,.55f);
            }
            V centre=p+Y*6.27f*s;
            int n=18;
            for(int j=0;j<n;j++)
            {
                float a=j*PI/n,b=(j+1)*PI/n;
                float outer=(j==8 || j==9?4.93f:4.62f)*s;
                V l=Face(a),r=Face(b),d=Z*.71f*s;
                V A=centre+l*(3.13f*s), B=centre+r*(3.13f*s), C=centre+r*outer,D=centre+l*outer;
                m.Quad(A-d,B-d,C-d,D-d,j%3==0?Stone:Marble);
                m.Quad(A+d,B+d,C+d,D+d,Stone);
                m.Quad(A-d,B-d,B+d,A+d,Roof);
                m.Quad(C-d,D-d,D+d,C+d,Jade);
                m.Quad(A-d*1.02f,B-d*1.02f,B+r*.25f*s-d*1.02f,A+l*.25f*s-d*1.02f,Gold);
            }
            V sun=centre+Y*3.67f*s-Z*s;
            m.Rod(sun,sun-Z*.22f*s,1.21f*s,Gold,18);
            m.Rod(sun-Z*.23f*s,sun-Z*.31f*s,.86f*s,Light,18);
            for(int i=0;i<17;i++)
            {
                float a=i*PI/16;
                V d=Face(a),w=Face(a+PI*.5f)*.23f;
                m.Tri(sun+s*(d-w),sun+s*(d+w),sun+s*d*(i%2==0?2.83f:1.85f),i%2==0?Gold:Light);
            }
        }

        // Tapering pagoda roofs and gilded fins.
        static void Sanctuary(InkMesh m,V p,float size,int floors)
        {
            for(int i=0;i<floors;i++)
            {
                float s=size*(1-.12f*i);
                m.Rod(p,p+Y*.65f*s,.55f*s,Stone,8);
                for(int j=0;j<8;j++)
                {
                    V post=p+Rad(j*PI*.25f)*s*.612f;
                    m.Rod(post,post+Y*.65f*s,.056f*s,Rust,5);
                }
                p+=Y*.65f*s;
                m.Rod(p,p+Y*.118f*s,.94f*s,Jade,8,1.01f*s);
                m.Rod(p+Y*.118f*s,p+Y*.172f*s,1.03f*s,Gold,8,1.07f*s);
                m.Rod(p+Y*.172f*s,p+Y*.59f*s,1.07f*s,Roof,8,.43f*s);
                for(int j=0;j<8;j++)
                {
                    V fin=Rad(j*PI*.25f);
                    m.Rod(p+s*(fin*.84f+Y*.19f),p+s*(fin*1.19f+Y*.38f),s*.098f,Roof,4,0);
                }
                p+=Y*.59f*s;
            }
            m.Rod(p,p+Y*size*.93f,size*.31f,Gold,6,.012f);
            m.Gem(p+Y*size*.67f,V.one*size*.13f,Light);
        }

        static void Horizon(InkMesh m,V goal)
        {
            // Keep distant silhouettes off the bay and leave air behind the sun gate.
            Vector3[] sites={
                new V(-71,5,48),new V(61,2,58),new V(-83,-7,-24),new V(59,-11,-27)
            };
            for(int i=0;i<sites.Length;i++)
            {
                int sign=i%2==0?-1:1;
                V p=goal+sites[i];
                float r=10.7f+2.2f*Sin(i*3.9f);
                Mesa(m,p,r,51+i,true);
                if(i<3) Sanctuary(m,p,r*.67f,4-i);
                else Belfry(m,p,1);
                if(i==0 || i==3) Falls(m,p,-Z,r,.22f,p.y);
                Maple(m,p+X*sign*r*.71f,sign,1.68f);
                for(int j=0;j<4;j++)
                {
                    V stone=p+Rad(i*7+j*3.7f)*r*1.32f-Y*(1.5f+Random01(i*7+j)*14);
                    m.Gem(stone,new V(.9f,1.88f,.9f),Rock[j],5);
                }
            }
        }
    }
}
