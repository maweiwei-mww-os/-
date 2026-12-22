using System.Collections.Generic;
using static UnityEngine.Mathf;
using V = UnityEngine.Vector3;

namespace ShaderLabCourse.Showcase.TradeWind
{
    // The little lantern, pennant and raised clew carry over from Skiff.hlsl.
    // Local X points through the bow, Y=0 is the design waterline.
    public static class Clipper
    {
        const string Ink = "11162D", Blue = "16375A", Teal = "28618A", Sun = "FFBC37",
            Gold = "DA7431", Cream = "FFF0C6", White = "FFFBE2", Red = "FA3B27",
            Wine = "9E1631", Wood = "8A3E29", Oak = "DF8545";
        static readonly V X = V.right, Y = V.up, Z = V.forward;

        public static void Build(InkMesh m)
        {
            Hull(m);
            Deck(m);
            Rig(m);
            RiggingDetails(m);
            Canvas(m, false);
            Canvas(m, true);
        }

        // Half breadth, raised sheer and raked stem at successive frame stations.
        static readonly float[] Stations = {-5.1f,-4.53f,-3.4f,-2,-.5f,1,2.35f,3.48f,4.55f,5.65f};
        static readonly float[] Widths = {1.02f,1.36f,1.61f,1.745f,1.78f,1.69f,1.47f,1.11f,.635f,.046f};
        static readonly float[] Rail = {1.66f,1.51f,1.32f,1.19f,1.14f,1.18f,1.29f,1.47f,1.7f,2.04f};
        static V Gunwale(int i, int side) => new V(Stations[i], Rail[i], Widths[i]*side);
        static void Hull(InkMesh m)
        {
            V End(int i, int s, int k)
            {
                var g = Gunwale(i,s);
                float rake = (i == 9 ? -1.54f : i == 8 ? -.7f : i < 2 ? .69f : .06f);
                switch (k)
                {
                    case 0: return new V(g.x+rake, -1.12f, g.z*.25f);
                    case 1: return new V(g.x+rake*.45f, .015f, g.z*.802f);
                    case 2: return new V(g.x+rake*.38f, .142f, g.z*.835f);
                    case 3: return new V(g.x+rake*.18f, g.y*.46f, g.z*.935f);
                    case 4: return new V(g.x+rake*.08f, g.y-.27f, g.z*.989f);
                    case 5: return g-Y*.205f;
                    case 6: return g-Y*.11f;
                    case 7: return g;
                    default: return g-Z*(s*.106f);
                }
            }
            string[] paints = { Wine, Red, Ink, Blue, Sun, Ink, Oak, Sun };
            foreach (int s in new[]{-1,1})
            {
                for(int i=0;i<9;i++)
                {
                    // The camera can look up at the hull. Close the bilge, with
                    // separate strakes, caulk seams and copper fastenings.
                    V Plank(int frame,float u)=>V.Lerp(End(frame,s,0),End(frame,s,1),u);
                    for(int k=0;k<6;k++)
                    {
                        float u=k/6f,v=(k+1)/6f;
                        m.Quad(Plank(i,u),Plank(i+1,u),Plank(i+1,v),Plank(i,v),
                            k==0?"402641":k%2==0?"932F39":"77253A");
                        var lip=new V(0,-.006f,.006f*s);
                        m.Rod(Plank(i,u)+lip,Plank(i+1,u)+lip,.012f,Ink,4);
                        if(i>0 && i<8 && k%2==1)
                        {
                            V pin=V.Lerp(Plank(i,(u+v)*.5f),Plank(i+1,(u+v)*.5f),.07f);
                            m.Rod(pin-lip,pin+lip*3,.025f,"E7A05A",6);
                        }
                    }
                    for(int k=1;k<8;k++)
                        m.Quad(End(i,s,k),End(i+1,s,k),End(i+1,s,k+1),End(i,s,k+1),paints[k]);
                    V a=Gunwale(i,s), b=Gunwale(i+1,s);
                    // Pinstripe that sweeps upward to meet the bowsprit.
                    m.Quad(End(i,s,3),End(i+1,s,3),End(i+1,s,3)+new V(0,.058f,s*.016f),
                        End(i,s,3)+new V(0,.058f,s*.016f),Teal);
                    if(i<8)
                    {
                        m.Rod(a,a+Y*.4f,.043f,Ink,5);
                        m.Rod(a+Y*.38f,b+Y*.38f,.034f,Ink,5);
                    }
                    else m.Rod(a,a+Y*.4f,.048f,Ink,5);
                    if(i>=1 && i<=6)
                    {
                        V hole = (a+b)*.5f-Y*.465f;
                        V n = new V(-(b.z-a.z)*s,.24f,b.x-a.x);
                        n.z *= s;
                        n.Normalize();
                        m.Rod(hole-n*.14f,hole+n*.036f,.153f,Sun,10);
                        m.Rod(hole+n*.036f,hole+n*.049f,.111f,Ink,10);
                        m.Rod(hole+n*.047f+Y*.037f,hole+n*.054f+Y*.037f,.046f,"75DFE8",6);
                    }
                }
            }
            for(int i=0;i<9;i++)
            {
                m.Quad(End(i,-1,0),End(i+1,-1,0),End(i+1,1,0),End(i,1,0),"462538");
                V Rib(int n)=>new V(End(n,1,0).x,-1.19f,0);
                m.Rod(Rib(i),Rib(i+1),.116f,Ink,6);
                if(i>0 && i<8)m.Rod(Rib(i)-X*.042f,Rib(i)+X*.042f,.125f,Gold,6);
            }
            for(int k=0;k<7;k++)
                foreach(int i in new[]{0,9})
                    m.Quad(End(i,-1,k),End(i,1,k),End(i,1,k+1),End(i,-1,k+1),paints[k]);
            for(int i=0;i<9;i++)
            {
                V P(int l, int j) => V.Lerp(Gunwale(l,-1),Gunwale(l,1),.017f+.0966f*j) - Y*.022f;
                for(int j=0;j<10;j++)
                    m.Quad(P(i,j),P(i+1,j),P(i+1,j+1),P(i,j+1),j%2==0?"BD633A":"DA7D3B");
            }
            // Transom, rudder, and two caps on the taffrail.
            m.Box(new V(-5.11f,.52f,0),new V(.26f,1.74f,.13f),Wood);
            m.Box(new V(-5.02f,-.87f,0),new V(.61f,1.16f,.124f),"562C35");
            m.Box(new V(-4.81f,-.78f,0),new V(.081f,1.35f,.146f),Gold);
            for(int j=0;j<3;j++)m.Box(new V(-5.02f,-.43f-.42f*j,0),new V(.63f,.065f,.155f),Ink);
            m.Rod(new V(-5.29f,-.48f,0),new V(-5.12f,1.55f,0),.073f,Ink);
            m.Rod(Gunwale(0,-1)+Y*.39f,Gunwale(0,1)+Y*.39f,.075f,Wood);
            for(int i=0;i<3;i++)
            {
                V p = new V(-5.08f,1.24f,(i-1)*.54f);
                m.Box(p,new V(.115f,.41f,.51f),Ink);
                m.Box(p-X*.061f,new V(.026f,.295f,.37f),Sun);
                m.Box(p-X*.08f,new V(.023f,.28f,.038f),Wood);
            }
        }

        static void Deck(InkMesh m)
        {
            // Companionway and skylight.
            V roof = new V(-1.24f,1.66f,0);
            m.Box(roof-Y*.31f,new V(1.94f,.62f,1.93f),Wood);
            m.Box(roof,new V(2.12f,.13f,2.1f),Cream);
            m.Box(roof+Y*.119f,new V(.87f,.11f,.98f),Oak);
            for(int i=0;i<5;i++)
                m.Box(roof+Y*.185f+X*((i-2)*.148f),new V(.08f,.028f,.78f),Wood);
            foreach(int s in new[]{-1,1})
            {
                for(int i=0;i<3;i++)
                    m.Box(roof+Z*(s*.968f)-Y*.218f+X*((i-1)*.57f),new V(.48f,.2f,.045f),Ink);
                V p=Gunwale(0,s);
                m.Rod(p,p+Y*.94f,.048f,Ink);
                m.Rod(p+Y*.45f,p+Y*.88f,.137f,Sun,6);
                m.Rod(p+Y*.86f,p+Y*1.012f,.228f,Ink,6,.045f);
                m.Rod(p+Y*.48f,p+Y*.547f,.18f,Wood);
                V bollard = Gunwale(6,s)-Z*(s*.4f);
                m.Rod(bollard,bollard+Y*.23f,.112f,Blue);
                m.Rod(bollard+Y*.23f,bollard+Y*.282f,.143f,Gold);
            }
            V wheel = new V(-3.11f,2.05f,-.71f);
            m.Rod(wheel-Y*.75f,wheel,.099f,Wood);
            m.Rod(wheel-X*.16f,wheel+X*.16f,.112f,Sun);
            V Spoke(int j) => Y*Cos(j*PI/6)+Z*Sin(j*PI/6);
            for(int i=0;i<12;i++)
            {
                m.Rod(wheel+Spoke(i)*.326f,wheel+Spoke(i+1)*.326f,.031f,Wood,5);
                if(i%2==0)m.Rod(wheel,wheel+Spoke(i)*.43f,.026f,Gold,5);
            }
            // The courier leans into the turn, one hand high on the wheel.
            V c = new V(-3.8f,1.385f,-.72f);
            const string skin = "C96A3D";
            foreach(int s in new[]{-1,1})
            {
                V boot=c+Z*(s*.204f)-X*(s*.135f);
                V hip=c+Z*(s*.11f)+Y*.56f;
                V knee=(boot+hip)*.5f+X*.124f;
                m.Rod(boot,knee,.089f,Ink);
                m.Rod(knee,hip,.097f,Blue,6,.112f);
                m.Gem(boot+X*.061f,new V(.164f,.1f,.092f),Wood);
                V shoulder=c+Y*1.017f+X*.132f+Z*(s*.19f);
                V elbow=shoulder+X*.236f-Y*.212f;
                V hand=wheel+Y*(s*.23f)+Z*(s*.23f);
                m.Rod(shoulder,elbow,.108f,Cream,6,.08f);
                m.Rod(elbow,hand,.069f,skin,6,.048f);
                m.Gem(hand,V.one*.082f,Ink);
            }
            m.Rod(c+Y*.5f,c+Y*1.08f+X*.14f,.174f,Red,7,.24f);
            m.Rod(c+Y*.53f,c+Y*.638f+X*.037f,.202f,Ink);
            V head=c+Y*1.317f+X*.191f;
            m.Gem(head,new V(.184f,.22f,.171f),skin);
            m.Gem(head-X*.069f+Y*.047f,new V(.181f,.209f,.19f),Ink);
            m.Gem(head+X*.088f+Y*.038f,new V(.146f,.065f,.177f),Ink);
            m.Gem(head+Y*.138f,new V(.225f,.146f,.207f),Cream);
            m.Gem(head+Y*.118f+X*.139f,new V(.208f,.039f,.21f),Blue);
            m.Gem(head-Y*.208f,new V(.235f,.095f,.219f),Sun);
        }

        static V Mast(float y) => new V(.672f-.036f*y,y,0);
        static void Rig(InkMesh m)
        {
            m.Rod(Mast(1),Mast(13.31f),.144f,Wood,8,.065f);
            m.Rod(Mast(1.12f),Mast(1.51f),.241f,Ink);
            foreach(float y in new[]{1.55f,2.94f,3.76f,7.92f,10.69f,12.19f,13.28f})
                m.Rod(Mast(y-.09f),Mast(y+.038f),y<4?.165f:.123f,Sun);
            m.Gem(Mast(13.37f),V.one*.124f,Sun);
            m.Rod(Mast(3.21f),new V(-5.54f,3.63f,-1.015f),.095f,Wood,7,.061f);
            m.Rod(Mast(12.14f),new V(-1.25f,11.85f,-.244f),.056f,Wood);
            V spar = new V(6.76f,2.355f,0);
            m.Rod(new V(3.66f,1.613f,0),spar,.139f,Oak,7,.076f);
            m.Rod(spar,new V(5,.56f,0),.028f,Ink,5);
            m.Rod(spar,Mast(11.89f),.031f,Ink,5);
            m.Rod(Mast(12.16f),Gunwale(0,1),.026f,Ink,5);
            m.Rod(Mast(12.39f),new V(-5.54f,3.63f,-1.015f),.021f,Ink,5);
            foreach(int s in new[]{-1,1})
            {
                m.Rod(Mast(8.14f),Gunwale(5,s),.027f,Ink,5);
                m.Rod(new V(1.36f,2.425f,-.215f),Gunwale(4,s),.023f,Ink,5);
            }
            // Swallowtail. A wind weight of 2 is pinned; the free tips receive 3.
            V Pennant(float u,float v) => Mast(12.592f)+new V(
                -u*3.46f + Abs(Sin(PI*v))*.625f*Pow(u,6), (.81f-u*.164f)*v-.192f*u
                + .168f*Sin(u*8)*u, .34f*Sin(7*u-.28f)*u);
            for(int i=0;i<16;i++)
                for(int j=0;j<2;j++)
                {
                    float a=i/16f,b=(i+1)/16f,v=j*.5f;
                    V p=Pennant(a,v), q=Pennant(b,v), r=Pennant(b,v+.5f), h=Pennant(a,v+.5f);
                    string color=i==2||i==3?Sun:Red;
                    m.Face(p,q,r,color,2+a,2+b,2+b);
                    m.Face(r,h,p,color,2+b,2+a,2+a);
                }
        }

        static void RiggingDetails(InkMesh m)
        {
            // Polished brass bell, two caged navigation lights and a stern rail.
            void Lantern(V c,float radius)
            {
                for(int j=0;j<8;j++)
                {
                    V Point(int k)=>c+new V(Cos(k*PI/4),0,Sin(k*PI/4))*radius;
                    V a=Point(j),b=Point(j+1);
                    m.Quad(a,b,b+Y*radius*1.98f,a+Y*radius*1.98f,"FFCB64",-1.5f);
                    if(j%2==0)m.Rod(a,a+Y*radius*2,.019f,Ink,4);
                }
                m.Rod(c-Y*.055f,c,radius*1.2f,Wood,8);
                m.Rod(c+Y*radius*2,c+Y*radius*2.98f,radius*1.34f,Teal,8,.038f);
                m.Gem(c+Y*radius*3,V.one*.053f,Sun);
            }
            foreach(int side in new[]{-1,1})
            {
                var post=Gunwale(0,side);
                Lantern(post+Y*.91f,.177f);
                var top=Mast(7.81f);
                var end=Gunwale(4,side)+Y*.21f;
                m.Rod(top,end,.023f,"6D4133",4);
                V Rope(int n,float t)=>V.Lerp(Gunwale(n,side),Gunwale(n+1,side),t)+Y*(.28f-.29f*4*t*(1-t));
                for(int n=1;n<=7;n++)
                {
                    for(int j=0;j<5;j++)m.Rod(Rope(n,j*.2f),Rope(n,(j+1)*.2f),.016f,"EDC675",4);
                    m.Gem(Gunwale(n,side)+Y*.413f,V.one*.061f,Sun,5);
                }
                for(int j=1;j<11;j++)
                {
                    float u=j*.064f;
                    V start=V.Lerp(end,top,u),finish=V.Lerp(Gunwale(5,side),Mast(8.14f),u);
                    m.Rod(start,finish,.013f,j%4==0?Sun:"543733",4);
                }
                for(int j=0;j<2;j++)
                {
                    V rim=Gunwale(2+j*3,side)+Z*(side*.15f);
                    m.Rod(rim+Y*.26f,rim-Y*.31f,.031f,Oak,5);
                    m.Rod(rim-Y*.26f,rim-Y*.75f,.102f,"F2B867",8,.14f);
                    m.Rod(rim-Y*.43f,rim-Y*.54f,.145f,"A63E23",8);
                }
            }
            var hook=new V(4.47f,2.66f,0);
            m.Rod(hook,hook-X*.64f+Y*.12f,.04f,Sun);
            m.Rod(hook-X*.64f+Y*.12f,hook-X*.64f-Y*.84f,.051f,Wood);
            m.Rod(hook,hook-Y*.38f,.132f,"D18A39",10,.29f);
            m.Gem(hook-Y*.41f,V.one*.086f,Ink);
            Lantern(new V(5.52f,2.21f,0),.125f);
        }

        static V Cloth(bool jib,float u,float v)
        {
            float arch=4*v*(1-v);
            float belly=4*u*(1-u);
            float y0=jib?2.417f-.064f*u+.219f*belly:3.31f+.43f*(1-u)+.093f*belly;
            float y=Lerp(y0,jib?11.483f:11.835f+u*.321f,v);
            float left=jib?Lerp(1.36f,.404f,v)-.295f*arch:Lerp(-5.47f,-1.221f,v)-.383f*arch;
            float right=jib?Lerp(6.5f,.479f,v)+.005f*arch:Mast(y).x-.073f;
            float z=jib?-.22f*(1-u)*(1-v):-(1-u)*Lerp(1.014f,.244f,v);
            z -= belly*(.185f+.773f*arch)*(jib ? 1-v*v : 1-.39f*v*v);
            z += .043f*Sin(u*PI*8+v*4)*belly*arch;
            return new V(Lerp(left,right,u),y,z);
        }

        // Paint the eclipse and its star as a tessellation of the curved canvas.
        // Both sides remain legible at grazing angles, with no offset decal layers.
        static void Canvas(InkMesh m,bool jib)
        {
            const int rows=64;
            var marks=new SortedSet<float>[rows+1];
            for(int i=0;i<=rows;i++)
            {
                marks[i]=new SortedSet<float>();
                for(int j=0;j<=16;j++) marks[i].Add(j/16f);
            }
            var bands=new List<(int row,float l0,float l1,float r0,float r1,string paint)>();
            void Band(float a,float b,float l0,float l1,float r0,float r1,string paint)
            {
                if(r0<=l0 && r1<=l1)return;
                int row=RoundToInt(a*rows);
                marks[row].Add(l0); marks[row].Add(r0);
                marks[row+1].Add(l1); marks[row+1].Add(r1);
                bands.Add((row,l0,l1,r0,r1,paint));
            }
            for(int i=0;i<rows;i++)
            {
                float a=i/(float)rows,b=(i+1f)/rows;
                void Stripe(float l,float r,string paint) => Band(a,b,l,l,r,r,paint);
                if(jib)
                {
                    Stripe(0,.054f,"E39B50");
                    Stripe(.054f,.157f,"FBCD78");
                    Stripe(.157f,.829f,i==3||i==4||i==45||i==46?Red:i==6?Sun:i%12==0?"EACFA0":"FFE7BB");
                    Stripe(.829f,.963f,Cream);
                    Stripe(.963f,1,Red);
                    continue;
                }
                Stripe(0,.031f,Ink);
                Stripe(.031f,.097f,Wine);
                Stripe(.097f,.146f,i<10?Wine:"CB1B29");
                Stripe(.901f,.963f,Wine);
                Stripe(.963f,1,Gold);
                if(i<10||i>=32)
                {
                    Stripe(.146f,.901f,i<2?Wine:i==3?Sun:i>=53?"FDD88A":i==50?Sun:i%9==0?"BF3032":"E94A35");
                    continue;
                }
                float Width(float v) => .331f*Sqrt(Max(0,1-Pow((v*rows-21)/11,2)));
                float w0=Width(a),w1=Width(b);
                const float c=.518f;
                const string Coral="E94A35",Dye="132F50";
                Band(a,b,.146f,.146f,c-w0,c-w1,Coral);
                Band(a,b,c+w0,c+w1,.901f,.901f,Coral);
                Band(a,b,c-w0,c-w1,c-.927f*w0,c-.927f*w1,Sun);
                Band(a,b,c+.927f*w0,c+.927f*w1,c+w0,c+w1,Sun);
                w0*=.927f; w1*=.927f;
                if(i<13 || i>=29)
                {
                    Band(a,b,c-w0,c-w1,c+w0,c+w1,Dye);
                    continue;
                }
                float Arc(int k)=>Sqrt(Max(0,1-Pow((k-21)/8f,2)));
                float Star(int k)=>.067f*Pow(Clamp01(1-Abs(k-21)/5f),2);
                float outer0=.516f-.23f*Arc(i),outer1=.516f-.23f*Arc(i+1);
                float inner0=.516f-.088f*Arc(i),inner1=.516f-.088f*Arc(i+1);
                float star0=Star(i),star1=Star(i+1);
                Band(a,b,c-w0,c-w1,outer0,outer1,Dye);
                Band(a,b,outer0,outer1,inner0,inner1,"FFE4A0");
                Band(a,b,inner0,inner1,.592f-star0,.592f-star1,Dye);
                Band(a,b,.592f-star0,.592f-star1,.592f+star0,.592f+star1,"FFEBB1");
                Band(a,b,.592f+star0,.592f+star1,c+w0,c+w1,Dye);
            }

            // Match every edge at the next panel seam to avoid pinholes in motion.
            float Flex(float u,float v) => 16*u*(1-u)*v*(1-v);
            var cuts=new List<float>[rows+1];
            for(int i=0;i<=rows;i++) cuts[i]=new List<float>(marks[i]);
            foreach(var band in bands)
            {
                int row=band.row;
                float a=row/(float)rows,b=(row+1f)/rows;
                var low=cuts[row];
                var high=cuts[row+1];
                int i=low.BinarySearch(band.l0),j=high.BinarySearch(band.l1);
                while(low[i]<band.r0 || high[j]<band.r1)
                {
                    float l=low[i],h=high[j];
                    V p=Cloth(jib,l,a),q=Cloth(jib,h,b);
                    if(h>=band.r1 || (l<band.r0 && low[i+1]-h<=high[j+1]-l))
                    {
                        float next=low[++i];
                        m.Face(p,Cloth(jib,next,a),q,band.paint,Flex(l,a),Flex(next,a),Flex(h,b),new V(4+a,4+a,4+b));
                    }
                    else
                    {
                        float next=high[++j];
                        m.Face(p,Cloth(jib,next,b),q,band.paint,Flex(l,a),Flex(next,b),Flex(h,b),new V(4+a,4+b,4+b));
                    }
                }
            }
        }
    }
}
