using UnityEngine;
using static UnityEngine.Mathf;
using V = UnityEngine.Vector3;

namespace ShaderLabCourse.Showcase.TradeWind
{
    // The quay clock. Heights are measured from sea level so that the open
    // arches, hanging bell and dome line up from both hill and harbour.
    internal static class HarborClock
    {
        const float Lime=-.10f, Stone=-.11f, Timber=-.12f, Copper=-.13f;
        const string Ivory="F8E0B5", Sand="DEB987", Umber="985D40", Patina="387E76",
                     Slate="18354A", Bronze="9F5E2D", Gold="EFB557";
        static readonly V Y=V.up;
        static V At(float h)=>new V(-33,h,59);
        static V Ray(float a)=>new V(Cos(a),0,Sin(a));

        public static void Build(InkMesh m)
        {
            using var tower=m.Building(track:true);
            void Course(float y,float size,float h,string color,float kind=Stone)
                =>m.Box(At(y),new V(size,h,size),color,0,kind);
            Course(13.43f,5.16f,15.26f,"E9B57D",Lime);
            Course(6.18f,5.82f,.89f,Sand);
            Course(6.74f,5.99f,.23f,Ivory);
            Course(15.78f,5.87f,.34f,Sand);
            Course(16.04f,6.08f,.18f,Ivory);
            Course(16.19f,5.72f,.11f,Umber);
            Course(20.97f,5.82f,.28f,Sand);
            Course(21.25f,6.11f,.28f,Ivory);
            Course(21.46f,6.32f,.14f,"65443C",Timber);
            Course(21.6f,6.21f,.16f,Ivory);
            for(int side=0;side<4;side++)
            {
                var n=Ray(side*PI*.5f);
                var u=V.Cross(n,Y);
                var end=n+u;
                // Continuous corner pilasters frame both adjacent dials.
                m.Box(At(13.84f)+end*2.39f,new V(.71f,14.04f,.71f),"F2D2A1",0,Stone);
                using(m.Detail(1))
                for(int i=0;i<6;i++)
                    m.Box(At(7.21f+i*1.44f)+end*2.45f,new V(.72f,.42f,.72f),Sand,0,Stone);
                for(int i=-1;i<=1;i+=2)
                {
                    var foot=At(11.25f)+n*2.61f+u*(.67f*i);
                    m.Quad(foot-u*.32f,foot+u*.32f,foot+u*.32f+Y*2.91f,foot-u*.32f+Y*2.91f,Slate);
                    m.Rod(foot+Y*2.91f,foot+Y*2.91f+n*.022f,.32f,Slate,10);
                    using(m.Detail(0))
                    for(int k=0;k<7;k++)
                    {
                        V louvre=foot+Y*(.26f+k*.4f)+n*.032f;
                        m.Quad(louvre-u*.32f,louvre+u*.32f,louvre+u*.32f+Y*.11f,louvre-u*.32f+Y*.11f,Patina,Timber);
                    }
                }
                Dial(m,At(18.57f)+n*2.58f,n,u);
                Arch(m,n,u);
            }
            Bell(m);
            Course(25.66f,5.78f,.22f,Sand);
            Course(25.84f,6.12f,.14f,Ivory);
            Course(25.98f,6.22f,.16f,Umber);
            Course(26.12f,6.46f,.15f,Ivory);
            Course(26.24f,6.52f,.12f,"205B58",Copper);
            Roof(m);
        }

        static void Dial(InkMesh m,V p,V n,V u)
        {
            using var dial=m.Group(p);
            // A raised stone surround, bevelled bezel and indigo enamel face.
            using(m.Detail(0))
            {
                m.Rod(p-n*.035f,p+n*.11f,2.03f,Ivory,32,1.96f,Stone);
                m.Rod(p+n*.09f,p+n*.18f,1.89f,Bronze,32,1.85f,Copper);
                m.Rod(p+n*.17f,p+n*.22f,1.79f,Gold,32,1.76f,Copper);
                m.Rod(p+n*.21f,p+n*.24f,1.65f,Slate,32);
            }
            V Axis(float angle)=>u*Sin(angle)+Y*Cos(angle);
            // Keep the same dial radius, centre and hand depths. Replace
            // the four overlapping bronze cylinders with one enamel inlay.
            using(m.Detail(2,1))
            for(int j=0;j<20;j++)
            {
                V a=Axis(j*PI/10),b=Axis((j+1)%20*PI/10);
                V rim=p+n*.11f,face=p+n*.24f;
                m.Quad(rim+a*1.96f,rim+b*1.96f,face+b*1.65f,face+a*1.65f,Ivory,Stone);
                m.Tri(face,face+a*1.65f,face+b*1.65f,Slate);
            }
            for(int j=0;j<12;j++)
            {
                float a=j*PI/6;
                var r=Axis(a);
                var s=Axis(a+PI*.5f);
                bool cardinal=j%3==0;
                using var tick=m.Detail(cardinal?2:1);
                V origin=p+n*.26f;
                V mid=origin+r*1.39f;
                V w=s*(cardinal?.14f:.078f);
                m.Quad(origin+r*(cardinal?1.06f:1.23f),mid-w,origin+r*1.57f,mid+w,cardinal?Gold:Ivory,-1.5f);
            }
            void Hand(float angle,float len,float width,float depth)
            {
                V hub=p+n*depth;
                V r=Axis(angle);
                V shoulder=hub+r*len*.56f;
                V edge=Axis(angle+PI*.5f)*width;
                m.Quad(hub-r*.34f,shoulder-edge,hub+r*len,shoulder+edge,"FFF2CB",-1.5f);
            }
            Hand(-PI*.31f,1.04f,.134f,.284f);
            Hand(PI*.33f,1.36f,.091f,.31f);
            using(m.Detail(1))m.Rod(p+n*.313f,p+n*.384f,.151f,Gold,10,.12f,Copper);
        }

        static void Arch(InkMesh m,V n,V u)
        {
            const float spring=23.78f, radius=1.62f, front=2.62f, back=1.62f;
            V Point(float x,float y,float d)=>At(y)+u*x+n*d;
            // One corner per face, shared with the next opening.
            V corner=(n+u)*2.12f;
            void Pier(float y,float h,float span,string tone)
                =>m.Box(At(y)+corner,new V(span,h,span),tone,0,Stone);
            Pier(22.79f,2.24f,1f,"EAC493");
            Pier(21.82f,.28f,1.27f,Sand);
            Pier(22.02f,.12f,1.16f,Ivory);
            Pier(23.56f,.28f,1.19f,Sand);
            Pier(23.75f,.16f,1.38f,Ivory);
            Pier(24.72f,1.79f,1f,"E4B685");
            for(int sign=-1;sign<=1;sign+=2)
            {
                var pilaster=Point(sign*2.12f,22.06f,2.6f);
                m.Rod(pilaster,pilaster+Y*1.39f,.234f,Ivory,8,.193f,Stone);
            }
            V Arc(int j,float d,float r)
            {
                float a=j*PI/12;
                return Point(Cos(a)*r,spring+Sin(a)*r,d);
            }
            for(int j=0;j<12;j++)
            {
                V a=Arc(j,front,radius), b=Arc(j+1,front,radius);
                V c=Arc(j+1,back,radius), d=Arc(j,back,radius);
                V Top(V v)=>v+Y*(25.59f-v.y);
                m.Quad(a,b,c,d,"B07853",Stone);
                m.Quad(a,Top(a),Top(b),b,"EBC192",Stone);
                m.Quad(d,c,Top(c),Top(d),"CA976C",Stone);
                // Project alternating voussoirs onto the arch. Their outside
                // corners meet the cornice at the centre of the opening.
                using var bevel=m.Detail(1);
                float lip=front+(j==5 || j==6?.191f:.113f);
                V lo=Arc(j,lip,radius), hi=Arc(j+1,lip,radius);
                var l=Arc(j,lip,1.93f); var r=Arc(j+1,lip,1.93f);
                m.Quad(lo,hi,r,l,j%2==0?Ivory:"EBCB9A",Stone);
                m.Quad(lo,hi,b,a,Sand,Stone);
                m.Quad(l,r,Arc(j+1,front,1.93f),Arc(j,front,1.93f),Sand,Stone);
            }
            using(m.Detail(0))
            for(int k=-4;k<=4;k++)
                m.Box(Point(k*.59f,25.54f,2.74f),new V(.27f,.33f,.27f),Ivory,0,Stone);
        }

        static void Bell(InkMesh m)
        {
            m.Box(At(25.15f),new V(3.67f,.29f,.46f),"5E3932",0,Timber);
            m.Rod(At(24.39f),At(25.22f),.15f,Slate,8);
            m.Rod(At(24.21f),At(24.46f),.5f,Bronze,16,.24f,Copper);
            m.Rod(At(23.32f),At(24.22f),.64f,"C28139",16,.49f,Copper);
            m.Rod(At(22.99f),At(23.33f),.91f,"CA893B",16,.63f,Copper);
            m.Rod(At(22.85f),At(23f),.96f,Gold,16,.91f,Copper);
            m.Rod(At(22.81f),At(22.86f),.82f,"4A2A21",16);
            m.Rod(At(22.41f),At(22.83f),.069f,Slate,6);
            m.Gem(At(22.41f),new V(.153f,.193f,.153f),Bronze,8);
        }

        static void Roof(InkMesh m)
        {
            // A flared skirt, flattened drum and rising copper shell.
            float[] y={26.29f,26.64f,26.93f,27.4f,27.86f,28.32f,28.69f,29.03f,29.32f};
            float[] r={3.07f,2.54f,2.45f,2.38f,2.19f,1.88f,1.45f,.94f,.56f};
            const int steps=24;
            for(int j=0;j<steps;j++)
            {
                V a=Ray(2*PI*j/steps), b=Ray(2*PI*(j+1)/steps);
                string sheet=(j/2)%3==0?"307A72":(j/2)%3==1?"488F7F":"448379";
                for(int k=1;k<y.Length;k++)
                {
                    V base0=At(y[k-1]), base1=At(y[k]);
                    V start=base0+a*r[k-1], end=base1+a*r[k];
                    m.Quad(start,base0+b*r[k-1],base1+b*r[k],end,k==2?"215658":sheet,Copper);
                    if(j%2==0)
                    {
                        using var rib=m.Detail(1);
                        V w=V.Cross(a,Y)*.057f;
                        V lift=(a+Y*.64f)*.074f;
                        m.Quad(start-w,start+lift,end+lift,end-w,"9CC1A2",Copper);
                        m.Quad(start+w,start+lift,end+lift,end+w,"256563",Copper);
                    }
                }
            }
            m.Rod(At(29.26f),At(29.48f),.69f,Bronze,12,.62f,Copper);
            for(int k=0;k<6;k++)
            {
                V shift=Ray(k*PI/3)*.44f;
                m.Rod(At(29.46f)+shift,At(30.11f)+shift,.079f,Ivory,6);
            }
            m.Rod(At(30.08f),At(30.2f),.74f,Gold,12,.68f,Copper);
            m.Rod(At(30.2f),At(30.69f),.69f,Patina,12,.121f,Copper);
            m.Rod(At(30.65f),At(31.59f),.065f,Bronze,6,.038f,Copper);
            m.Gem(At(30.86f),V.one*.16f,Gold,8);
            var flag=At(31.49f);
            var tail=new V(-1.12f,-.11f,.38f);
            m.Quad(flag,flag+tail,flag+tail*.71f-Y*.23f,flag-Y*.47f,"C8422B");
            m.Tri(flag-Y*.47f,flag+tail*.71f-Y*.23f,flag+tail-Y*.47f,"B43324");
        }
    }
}
