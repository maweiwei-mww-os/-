using UnityEngine;
using static UnityEngine.Mathf;
using V = UnityEngine.Vector3;

namespace ShaderLabCourse.Showcase.TradeWind
{
    // The chart, the collision solver and the illustrations use the same waterline.
    public static class Archipelago
    {
        const string Ink = "21334B", Gold = "FFB933", Ivory = "FFF0CA", Red = "DC4D33",
            Oak = "915333", Jade = "177461", Lime = "A8C544", Foam = "EDFFF1";
        static readonly V Gate = new V(-151, 0, -42), Falls = new V(12, 0, -142),
            Farm = new V(156, 0, -97), Crater = new V(210, 0, 73);
        static readonly V Axis = new V(91, 0, 42).normalized;
        static readonly V Across = new V(-Axis.z, 0, Axis.x);
        static V Disc(V p, float radius) => new V(p.x, p.z, radius);

        // Stored as world X, world Z, radius. Keep the middle of the gate navigable.
        public static readonly V[] Reefs = {
            Disc(Gate - Across * 15.8f, 7.9f), Disc(Gate + Across * 15.8f, 7.9f),
            Disc(Falls, 21), Disc(Farm, 21.5f), Disc(Crater, 22)
        };

        public static void Build(InkMesh m)
        {
            SharkGate(m);
            TwinFalls(m);
            WindFarm(m);
            Caldera(m);
            CloudForest(m);
        }

        static V Up(float y) => V.up * y;
        static V Radial(float a) => new V(Cos(a), 0, Sin(a));
        static readonly string[] Rock = { "8B5154", "C16C50", "DF9462", "AA5950", "E9AB6B" };
        static readonly string[] Greenstone = { "37616B", "397972", "4D8982", "265768", "5D877A" };
        static readonly string[] Basalt = { "39354B", "67445C", "40435E", "242C43", "81505B" };

        // A second, distant chain beyond the playable coast. Each eroded pillar
        // has an individual lean and fork, rather than a flat mountain card.
        static void CloudForest(InkMesh m)
        {
            var forest=new System.Random(719);
            float U(float a,float b)=>a+(b-a)*(float)forest.NextDouble();
            void Grove(V p,float r)
            {
                V top=p+Up(U(.58f,1.41f)*r);
                m.Rod(p-Up(.55f*r),top,.19f*r,"344755",4,.11f*r);
                m.Gem(top,new V(r,.65f*r,r*.83f),"246B61",6);
                m.Gem(top+new V(.31f,.42f,.13f)*r,new V(.73f,.47f,.76f)*r,"489060",5);
            }
            void Pinnacle(V p,float r,float h,int seed)
            {
                const int edges=11;
                var summit=p+Up(h)+Radial(2.4f*seed)*(.25f*r);
                var ring=new V[edges];
                var next=new V[edges];
                float[] tiers={-.1f,.11f,.28f,.52f,.64f,.83f,.94f,.966f,1};
                float[] girth={1.21f,1,.74f,.63f,.72f,.55f,.68f,.76f,.67f};
                string[] tone={"314D63","4A646C","50666A","3E5261","486563","48716B","506765","275A58","428160"};
                float phase=seed*2.21f;
                V D(int i)=>Radial(i*(PI*2/edges)+phase);
                for(int j=0;j<tiers.Length;j++)
                {
                    for(int k=0;k<edges;k++)
                    {
                        float fold=1+.18f*Cos(k*4.3f+phase)+.13f*Sin(k*3.21f);
                        float slope=Cos(k*1.47f+phase+.47f*j)*(j>=6?.023f:.047f);
                        next[k]=V.LerpUnclamped(p,summit,tiers[j]+slope)+D(k)*(girth[j]*fold*r*U(.96f,1.04f));
                    }
                    if(j>0)
                    for(int k=0;k<edges;k++)
                    {
                        int l=(k+1)%edges;
                        string color=k%3==1 && j<7?"3A515D":tone[j];
                        m.Tri(ring[k],next[k],ring[l],color);
                        m.Tri(next[k],next[l],ring[l],color);
                        if(j==8)m.Tri(next[k],next[l],summit,tone[j]);
                        if((j==8 || j==4) && U(0,1)<.58f)
                        {
                            float width=U(.16f,.42f)*r;
                            Grove(next[k]-D(k)*width*.21f,width);
                            if(j==8)
                            {
                                V a=ring[k]+D(k)*.17f;
                                V h0=ring[l]+D(l)*.17f;
                                V b=V.Lerp(a,h0,.53f)+Up(-U(.11f,.35f)*h);
                                m.Tri(a,h0,b,"28675C",.51f);
                            }
                        }
                    }
                    V[] old=next;next=ring;ring=old;
                }
                Grove(summit,r*.45f);
            }
            void Massif(float bearing,float radius,float width,float height,int seed)
            {
                V d=Radial(bearing*Deg2Rad),side=new V(-d.z,0,d.x);
                V peak=d*radius;
                Pinnacle(peak,width,height,seed);
                Pinnacle(peak+side*width*1.44f-d*width*.16f,width*.66f,height*U(.55f,.91f),seed+1);
                Pinnacle(peak-side*width*1.15f-d*width*.7f,width*.47f,height*U(.24f,.57f),seed+2);
                Pinnacle(peak+side*width*2.5f+d*width*.34f,width*.49f,height*.29f,seed+3);
            }
            Massif(19,377,36,79,11);
            Massif(55,358,27,64,26);
            Massif(73,395,39,110,31);
            Massif(121,374,29,95,46);
            Massif(148,365,25,68,52);
            Massif(207,391,44,80,66);
            Massif(265,363,33,96,72);
            Massif(302,366,28,64,81);
        }

        // Flat summit, eroded underside, narrow band of exposed stone just below the turf.
        static void Mesa(InkMesh m, V p, float radius, float height, string[] palette, string top, int n)
        {
            V Vertex(int index, float y, float size)
            {
                int j = index % n;
                float theta = (j + .09f * Sin(j * 13.7f)) * 2 * PI / n;
                return p + Radial(theta) * (radius * size * (.96f + .04f * Cos(4.3f * j))) + Up(y);
            }
            for (int i = 0; i < n; i++)
            {
                int j = (i + 1) % n;
                V a = Vertex(i, -1.6f, 1.05f), b = Vertex(j, -1.6f, 1.05f);
                V c = Vertex(i, height * (.70f + .14f * Sin(i * 5)), .86f);
                V d = Vertex(j, height * (.70f + .14f * Sin(j * 5)), .86f);
                V e = Vertex(i, height * .94f, .91f), f = Vertex(j, height * .94f, .91f);
                V g = Vertex(i, height, .875f), h = Vertex(j, height, .875f);
                m.Tri(a, b, c, palette[i % 5]);
                m.Tri(c, b, d, palette[(i + 2) % 5]);
                m.Quad(c, d, f, e, palette[(i + 1) % 5]);
                m.Quad(e, f, h, g, top);
                m.Tri(g, h, p + Up(height), top);
            }
        }

        static void Palm(InkMesh m, V p, float height, float angle)
        {
            V lean = Radial(angle) * height;
            V knee = p + Up(.44f * height) + .21f * lean;
            V crown = p + Up(height) + .32f * lean;
            m.Rod(p - Up(.33f), knee, .062f * height, "AC6437", 6, .039f * height);
            m.Rod(knee, crown, .042f * height, "DA9150", 6, .027f * height);
            for (int i = 0; i < 10; i++)
            {
                float a = i * .2f * PI + angle;
                V d = Radial(a) * height, width = Radial(a + PI * .5f) * height * .113f;
                float bend = i % 2 == 0 ? .16f : .01f;
                V mid = crown + .25f * d + Up((.14f + bend) * height);
                V tip = crown + (.49f + .045f * Sin(i * 2)) * d + Up((bend * 2 - .21f) * height);
                for (int side = -1; side <= 1; side += 2)
                {
                    V edge = mid + side * width - Up(.077f * height);
                    V notch = V.Lerp(edge, tip, .43f) + .023f * d;
                    string ink = side == 1 ? (i % 2 == 0 ? Lime : "77B642") : (i % 2 == 0 ? "408E46" : Jade);
                    m.Tri(crown, edge, mid, ink,-.8f);
                    m.Tri(edge, notch, mid, ink,-.8f);
                    m.Tri(mid, notch - side * width * .27f, tip, ink,-.8f);
                }
            }
            for (int i = 0; i < 3; i++)
                m.Gem(crown + Radial(i * 2) * .30f - Up(.28f), new V(.31f, .4f, .31f), i == 0 ? Gold : Oak, 5);
        }

        static void Pennant(InkMesh m, V top, float length, string color)
        {
            V a = top + V.right * length * .54f, b = top + V.right * length;
            V h = Up(length * .33f);
            m.Face(top, top - h, a, color, 2, 2, 2.62f);
            m.Face(a, top - h, a - h, color, 2.62f, 2, 2.62f);
            m.Face(a, a - h, b - h * .5f, color, 2.62f, 2.62f, 3);
        }

        // A weathered fossil jaw. The axis through its two piers points back at the home port.
        static V G(float u, float y, float depth) => Gate + Across * u + Up(y) + Axis * depth;
        static void SharkGate(InkMesh m)
        {
            for (int s = -1; s <= 1; s += 2)
            {
                V foot = G(s * 15.8f, 0, 0);
                Mesa(m, foot, 7.9f, 15.9f, Rock, "DC934B", 12);
                for (int j = 0; j < 8; j++)
                {
                    float h = 1.8f + 1.4f * Sin(2.46f * j);
                    m.Gem(foot + Radial(j * PI * .25f) * 6.4f, new V(2, h, 1.8f), Rock[j % 5], 5);
                }
                for (int k = -1; k <= 1; k += 2)
                {
                    V cheek = G(s * 14, 17, k * 3.65f);
                    m.Gem(cheek, new V(4.1f, 5.65f, 4.1f), "C77C55", 7);
                    V eye = cheek + Axis * (k * 3.24f) + Up(1.3f);
                    m.Rod(eye, eye + Axis * k * .94f, 2.11f, "4A394D", 8, 1.55f);
                    m.Rod(eye + Axis * k * .96f, eye + Axis * k * 1.12f, .94f, Gold, 7);
                    m.Rod(eye + Axis * k * 1.13f, eye + Axis * k * 1.2f, .49f, Ink, 6);
                    m.Rod(eye + Up(.63f) - Across * (1.78f * s) + Axis * k,
                          eye + Up(2.29f) + Across * (1.86f * s) + Axis * k, .68f, "F1AC68", 5);
                }
            }
            const int n = 20;
            V Ring(int i, float band, float z)
            {
                float t = PI * i / n;
                float r = 10.65f + band * (8.8f + 1.15f * Cos(1.9f * i)) + .46f * Sin(i * 2.2f);
                float h = 10 + 12 * Sin(t) + band * (6 + 1.45f * Sin(i * 1.6f));
                return G(r * Cos(t), h, z * (4.84f + .5f * Sin(i * 2.65f) - band * .55f));
            }
            for (int i = 0; i < n; i++)
            {
                for (int s = -1; s <= 1; s += 2)
                {
                    V a = Ring(i, 0, s), b = Ring(i + 1, 0, s);
                    V c = Ring(i + 1, .35f, s), d = Ring(i, .35f, s);
                    m.Quad(a, b, c, d, i % 3 == 0 ? "EFBB7B" : "FAD495");
                    m.Tri(c, d, Ring(i, 1, s), Rock[(i + 2) % 5]);
                    m.Tri(c, Ring(i, 1, s), Ring(i + 1, 1, s), Rock[i % 5]);
                    if (i < 3 || i >= n - 3 || i % 5 == 2) continue;
                    V tooth = (a + b) * .5f - Axis * (s * .72f);
                    m.Rod(tooth + Up(.64f), tooth - Up(1.3f + .86f * Abs(Sin(4.7f * i))) -
                          Across * (Sign(n * .5f - i) * .55f), .81f, Ivory, 5, .05f);
                }
                m.Quad(Ring(i, 0, -1), Ring(i, 0, 1), Ring(i + 1, 0, 1), Ring(i + 1, 0, -1), "754559");
                m.Quad(Ring(i, 1, -1), Ring(i, 1, 1), Ring(i + 1, 1, 1), Ring(i + 1, 1, -1), "DF9B58");
            }
            // Broken ship lodged in the stone above the passage. Torn panels hang from its tilted mast.
            V Hull(float x, float y, float z) => G(x - .32f * y, 28.6f + y + .32f * x, z);
            V HullEdge(int i, int side, float h)
            {
                float x = i - 4;
                return Hull(1.88f * x, h + x * x * .085f, side * (2.4f - .138f * x * x) * (.83f + .11f * h));
            }
            for (int i = 0; i < 8; i++)
            {
                for (int s = -1; s <= 1; s += 2)
                {
                    m.Quad(HullEdge(i,s,-2), HullEdge(i+1,s,-2), HullEdge(i+1,s,1), HullEdge(i,s,1), Oak);
                    m.Quad(HullEdge(i,s,1), HullEdge(i+1,s,1), HullEdge(i+1,s,1.38f), HullEdge(i,s,1.38f), Gold);
                    m.Rod(HullEdge(i,s,-1.8f), HullEdge(i,s,1.57f), .13f, Ink, 4);
                }
                m.Quad(HullEdge(i,-1,-2), HullEdge(i+1,-1,-2), HullEdge(i+1,1,-2), HullEdge(i,1,-2), "5F3940");
                m.Quad(HullEdge(i,-1,1.29f), HullEdge(i+1,-1,1.29f), HullEdge(i+1,1,1.29f), HullEdge(i,1,1.29f), "B26E45");
            }
            for (int i = 0; i <= 8; i += 8)
                m.Quad(HullEdge(i,-1,-2), HullEdge(i,1,-2), HullEdge(i,1,1.38f), HullEdge(i,-1,1.38f), Oak);
            m.Rod(Hull(0,0,0), Hull(0,12,0), .27f, Oak, 7, .13f);
            m.Rod(Hull(-4.8f,9,0), Hull(4.8f,9,0), .15f, Oak, 6);
            m.Rod(Hull(-6,2,0), Hull(0,11,0), .045f, Ink, 4);
            m.Rod(Hull(7,2,0), Hull(0,11,0), .045f, Ink, 4);
            for (int i = -4; i < 4; i++)
            {
                V a = Hull(i,9,.1f), b = Hull(i+1,9,.1f), c = Hull(i+1,5,.73f), d = Hull(i,5,.73f);
                m.Quad(a,b,c,d,Ink);
                m.Face(c,d,Hull(i+.33f,3.7f+Cos(i*2),.72f),Ink,0,0,.92f);
            }
            m.Rod(Hull(0,7,.26f),Hull(0,7,.85f),1.21f,Ivory,8);
            for (int s = -1; s <= 1; s += 2)
                m.Rod(Hull(.47f*s,7,.85f),Hull(.47f*s,7,.93f),.31f,Ink,6);
            Pennant(m, Hull(0,12,0), 4, Red);
        }

        // Water flows north over two lips. Staggered strips with the existing cloth ripple
        // soften the leading edge while the cliff behind remains stationary.
        static void Cataract(InkMesh m, V lip, float height, float width)
        {
            const int strips = 13;
            V Edge(int i, int step)
            {
                float x = (i / (float)strips - .5f) * width;
                float z = .16f * Sin(i * 2.8f);
                switch(step)
                {
                    case 0: return lip + new V(x, 0, -3.5f);
                    case 1: return lip + new V(x, .16f, z);
                    case 2: return lip + new V(x, -.48f, z + .77f);
                    case 3: return lip+new V(x*1.03f,-height*.32f,z+1.42f);
                    case 4: return lip+new V(x*1.07f,-height*.61f,z+1.87f);
                    default: return lip+new V(x*1.12f,-height,z+2.2f);
                }
            }
            for (int i = 0; i < strips; i++)
            {
                string water = i % 4 == 0 ? "51D9E6" : i % 3 == 0 ? "D8FFF0" : "85F4E3";
                for (int j = 0; j < 5; j++)
                    m.Quad(Edge(i,j), Edge(i+1,j), Edge(i+1,j+1), Edge(i,j+1), j == 1 ? Foam : water, -2);
                V a = Edge(i,2), b = Edge(i+1,2);
                m.Tri(a + V.forward*.04f,b + V.forward*.04f,
                      V.Lerp(a,Edge(i,5),.19f+.62f*Abs(Sin(i*1.62f))) + V.forward*.51f, Foam, -2);
                V p = Edge(i,5);
                if(p.y<1) { LagoonCity.Surf(m,p+Up(.16f),V.forward,1.12f,i); continue; }
                m.Gem(p, new V(1.3f, 1.23f+.56f*Sin(i*3.83f), 1.16f), Foam, 5);
                m.Gem(p + new V(.28f,.1f,.96f), new V(.92f,.44f,.75f), "94F3E8", 5);
            }
        }

        static void TwinFalls(InkMesh m)
        {
            V peak = Falls - V.forward * 6, pool = Falls + V.forward * 9.6f;
            Mesa(m, Falls, 20.95f, 1.6f, Rock, "FFD681", 21);
            Mesa(m, Falls - V.forward * 2, 17.1f, 4.35f, Greenstone, Lime, 17);
            Mesa(m, peak, 11.15f, 22, Greenstone, "5DAB50", 15);
            Mesa(m, pool, 7.38f, 7.65f, Greenstone, "67C572", 13);
            for (int i = 0; i < 14; i++)
            {
                V basePt = peak + Radial(2.1f + i * .395f) * 9.5f;
                float h = 13 + 7 * Sin(i * 1.8f) + (i % 3 == 0 ? 6 : 0);
                Mesa(m, basePt, 3.19f, h, Greenstone, "91BD3D", 7);
                if (i % 3 == 1) Palm(m, basePt + Up(h), 4.65f, i);
                m.Gem(basePt + Up(h), new V(2.16f, 1.5f, 1.7f), Jade, 6);
            }
            m.Rod(pool + Up(7.62f), pool + Up(7.77f), 5.7f, "55CBCD", 13);
            m.Rod(peak + Up(21.99f), peak + Up(22.14f), 8.6f, "66E0E0", 15);
            Cataract(m, peak + new V(0,22.2f,10.2f), 14.5f, 7.8f);
            Cataract(m, pool + new V(0,7.81f,7.12f), 7.87f, 5.65f);
            for (int s = -1; s <= 1; s += 2)
            {
                Palm(m, pool + new V(s*4.6f,7.65f,2), 6.72f, s*1.88f);
                Palm(m, Falls + new V(s*11,1.6f,12.5f), 7.56f, s+.56f);
                Palm(m, peak + new V(s*6.9f,22.12f,4), 8, s*1.24f);
                for(int i=0;i<7;i++)
                {
                    V p = Falls + new V(s*(8.2f+i*1.34f),1.6f,12.1f-i*.79f);
                    m.Gem(p,new V(2,1.62f,1.86f),i%2==0?Jade:"6AA93D",6);
                    m.Gem(p+Up(1.3f),new V(1.1f,.64f,.75f),i%3==0?"F93E46":Lime,5);
                }
            }
        }

        // The mill's axle is angled toward the home port. Only its sails need a second draw.
        static readonly V Tower = Farm + new V(2,4.7f,-3);
        static readonly Quaternion Face = Quaternion.Euler(0,-54,0);
        static readonly V Hub = Tower + Up(11.6f) + Face * V.forward * 4.95f;
        public static Matrix4x4 MillPose(float seconds) =>
            Matrix4x4.TRS(Hub, Face * Quaternion.Euler(0,0,24 - 27 * seconds), V.one);

        public static Mesh MillSails()
        {
            var m = new InkMesh();
            m.Rod(V.back*2.76f,V.forward*.65f,.68f,Ink,12);
            m.Rod(V.forward*.65f,V.forward*.86f,.46f,Gold,10);
            for (int i = 0; i < 4; i++)
            {
                Quaternion q = Quaternion.Euler(0,0,90*i);
                V A(float x, float y) => q * new V(x,y,0);
                m.Rod(V.zero,A(0,10.35f),.18f,Oak,5,.095f);
                m.Rod(A(-2,2.95f),A(-2,10.35f),.065f,Ink,4);
                for (int j=0; j<7; j++)
                {
                    float y=3+j*1.025f;
                    m.Quad(A(-2,y),A(0,y),A(0,y+1),A(-2,y+1),j==0||j==5?Red:Ivory);
                    m.Rod(A(-2.11f,y),A(.26f,y),.078f,Oak,4);
                }
                m.Rod(A(-2.11f,10.21f),A(.26f,10.21f),.08f,Oak,4);
            }
            return m.Bake("South Mill / linen sails");
        }

        static void WindFarm(InkMesh m)
        {
            Mesa(m, Farm, 21.5f, 4.7f, Rock, "B5C33D", 23);
            void Band(float y, float h, float r, float end, string c)
                => m.Rod(Tower + Up(y), Tower + Up(y+h), r, c, 12, end);
            Band(-.2f,12.2f,4.38f,2.65f,Ivory);
            Band(0,1.28f,4.52f,4.33f,"96574A");
            Band(6,.52f,3.76f,3.81f,"9A5039");
            Band(11.91f,.45f,3.16f,3.35f,Ink);
            Band(12.32f,2.4f,3.42f,1.68f,Red);
            Band(14.7f,1.47f,1.69f,.14f,"AE4434");
            Band(16,.43f,.41f,.36f,Gold);
            Band(16.1f,2.54f,.079f,.062f,Ink);
            Pennant(m,Tower+Up(18.58f),4.08f,Red);
            for (int i=0;i<6;i++)
            {
                V d = Radial(i*PI/3);
                float yaw = 90-i*60;
                m.Box(Tower+d*3.91f+Up(2),new V(1.36f,3.98f,.72f),Ink,yaw);
                m.Box(Tower+d*4.17f+Up(1.73f),new V(1.12f,3.38f,.35f),"2D9584",yaw);
                m.Box(Tower+d*3.09f+Up(8.5f),new V(.84f,1.65f,.46f),Ink,yaw);
                m.Box(Tower+d*3.35f+Up(7.69f),new V(1.2f,.24f,.64f),Red,yaw);
            }
            for(int i=0;i<7;i++)
            {
                float a = .4f + i*.9f;
                V p = Farm + Radial(a)*14.3f + Up(4.7f);
                float h = 4.84f + 1.49f*Cos(i*3.1f);
                m.Rod(p-Up(.33f),p+Up(h*.71f),.25f,Oak,5);
                m.Gem(p+Up(h*.61f),new V(1.74f,h*.56f,1.77f),Jade,6);
                m.Gem(p+Up(h*.81f)+V.right*.55f,new V(1.29f,h*.43f,1.43f),"609D41",6);
            }
            // Each field follows the curved hillside. Leave two radial lanes between the sheaves.
            for(int i=0; i<36; i++)
            {
                if (i%9==0) continue;
                float a=i*PI/18, b=(i+1)*PI/18;
                V p=Farm+Up(4.72f), d=Radial(a), e=Radial(b);
                float near=9+.98f*Cos(a*2), far=15.44f+.53f*Sin(3*a);
                m.Quad(p+d*near,p+e*near,p+e*far,p+d*far,i%2==0?"FFCD46":"DC933D");
                for(int j=0;j<4;j++)
                {
                    float r = Lerp(near,far,(.53f+j)/4);
                    V s=p+d*r, t=p+e*r, mid=(s+t)*.5f;
                    m.Tri(s,mid,mid+Up(.8f+.35f*Cos(j*2.2f+i)),Gold,.5f);
                    m.Tri(t,mid,t+Up(.56f+.34f*Sin(i)),Ivory,.5f);
                }
                V u=p+d*16.21f, v=p+e*16.21f;
                m.Rod(u-Up(.24f),u+Up(1.23f),.13f,Oak,5);
                m.Rod(u+Up(.86f),v+Up(.86f),.116f,Ivory,4);
            }
        }

        static void Caldera(InkMesh m)
        {
            const int n=24;
            V Wall(int index, int tier)
            {
                int i = index%n;
                float a=2*PI*i/n, q=Cos(i*2.94f)+.64f*Sin(5.1f*i);
                V d=Radial(a);
                switch(tier)
                {
                    case 0: return Crater+d*(20.1f+q)-Up(1.3f);
                    case 1: return Crater+d*(15.1f+q)+Up(4.98f+q);
                    case 2: return Crater+d*(9.78f+q)+Up(14.8f+2*q)+V.right*1.59f;
                    case 3: return Crater+d*(5.86f+.59f*q)+Up(26+1.69f*q)+V.right*2.5f;
                    default: return Crater+d*4.62f+Up(23)+V.right*2.5f;
                }
            }
            for(int i=0;i<n;i++)
            {
                for(int j=0;j<4;j++)
                {
                    V a=Wall(i,j),b=Wall(i+1,j),c=Wall(i+1,j+1),d=Wall(i,j+1);
                    if(i%6==2)
                    {
                        // Incandescent fractures taper and fork, cooling to a crust at the shore.
                        float Seam(float z)=>.52f+.24f*Sin(2.66f*z+i*1.78f);
                        float q=Seam(j),w=Seam(j+1);
                        float l=j==0?.015f:j==1?.071f:.114f,r=j>=2?.119f:.071f;
                        V e=V.Lerp(a,b,q-l),f=V.Lerp(a,b,q+l);
                        V g=V.Lerp(d,c,w-r),h=V.Lerp(d,c,w+r);
                        m.Quad(a,e,g,d,Basalt[(i+j)%5]);m.Quad(f,b,c,h,Basalt[(i*3+j+1)%5]);
                        m.Quad(e,f,h,g,j==0?"9A3C43":"FF8627");
                        if(j==1 || j==2)
                        {
                            V root=V.Lerp(e,g,.47f);
                            m.Tri(root,V.Lerp(root,e,.21f),V.Lerp(a,d,.56f),"D14D43");
                        }
                    }
                    else
                    {
                        m.Tri(a,b,d,j==3?Red:Basalt[(i+j)%5]);
                        m.Tri(b,c,d,j==3?"FD732B":Basalt[(i*2+j+1)%5]);
                    }
                }
                m.Tri(Wall(i,4),Wall(i+1,4),Crater+V.right*2.5f+Up(22.81f),i%2==0?Gold:"FFF09A");
                if(i%6==2||i%6==3) continue;
                V radial=Radial(i*PI/12);
                for(int k=0;k<2;k++)
                {
                    float h=3.9f+2.3f*Cos(i*1.68f)+k*(4+2.56f*Sin(i*3.53f));
                    V p=Crater + radial * (19.1f-k*4.36f);
                    V top=p+Up(h)+radial*h*.17f;
                    m.Rod(p-Up(1.36f),top,2.66f,Basalt[(i+k)%5],6,2.02f);
                    m.Rod(top-Up(.03f),top+Up(.4f),2.05f,"8B666D",6,1.72f);
                }
            }
            // Stacked, offset silhouettes make the plume easy to recognise from the other islands.
            for(int i=0;i<8;i++)
            {
                float s=1.65f+i*.52f;
                V p=Crater+new V(2.5f+i*i*.24f,26.45f+i*2.28f,Sin(i)*1.57f);
                m.Gem(p,new V(1.3f*s,s,1.12f*s),i<2?"DA5742":i<5?"745570":"967589",8);
                m.Gem(p+new V(s*.76f,s*.43f,-s*.48f),V.one*(s*.66f),i<3?"EB8052":"B4838C",6);
            }
        }
    }
}
