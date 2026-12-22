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

        // One entry per island. The keel, chart, surrounding shoals and render
        // batches use this exact same waterline. Adjacent stacks leave a sail lane.
        // X, Z, radius and summit height in metres.
        static readonly Vector4[] Outer =
        {
            new Vector4(-363,-116,48,82), new Vector4(-448,-66,27,44), new Vector4(-320,-199,18,34),
            new Vector4(-338,192,41,68), new Vector4(-401,255,32,47), new Vector4(-301,122,13,26),
            new Vector4(-125,407,49,102), new Vector4(-207,356,25,51), new Vector4(-36,389,18,37),
            new Vector4(141,364,43,79), new Vector4(87,439,31,63), new Vector4(210,335,15,23),
            new Vector4(366,259,47,87), new Vector4(284,297,24,39), new Vector4(435,201,16,58),
            new Vector4(383,-43,51,76), new Vector4(433,39,25,64), new Vector4(401,-129,16,36),
            new Vector4(224,-326,43,86), new Vector4(309,-306,27,43), new Vector4(196,-404,22,46),
            new Vector4(-105,-383,52,93), new Vector4(-197,-341,29,57), new Vector4(-21,-406,14,23)
        };
        public static readonly V[] Reefs=Coastline();
        static readonly string[] Groups={
            "双鲸岬","西风湾","雪鹭峰","青瓷屿","白礁群岛","玄武角","赤帆岛","暮潮群山"
        };
        internal static string NearbyGroup(Vector2 vessel,out float shore)
        {
            int nearest=0;
            shore=float.PositiveInfinity;
            for(int i=0;i<Outer.Length;i++)
            {
                Vector4 site=Outer[i];
                float gap=Vector2.Distance(vessel,(Vector2)site)-site.z;
                if(gap>=shore)continue;
                nearest=i;
                shore=gap;
            }
            return Groups[nearest/3];
        }
        static V[] Coastline()
        {
            var reefs=new V[5+Outer.Length];
            reefs[0]=Disc(Gate-Across*15.8f,7.9f);
            reefs[1]=Disc(Gate+Across*15.8f,7.9f);
            reefs[2]=Disc(Falls,21);
            reefs[3]=Disc(Farm,21.5f);
            reefs[4]=Disc(Crater,22);
            for(int i=0;i<Outer.Length;i++)reefs[5+i]=(V)Outer[i];
            return reefs;
        }

        static readonly int IslandsId=Shader.PropertyToID("_OuterRocks");
        static readonly int LimitId=Shader.PropertyToID("_OuterLimit");
        public static void BindOuter(MaterialPropertyBlock block)
        {
            block.SetVectorArray(IslandsId,Outer);
            block.SetFloat(LimitId,Voyage.Limit);
        }

        public static void BuildOuter(System.Action<Mesh> add,System.Collections.Generic.List<Bounds> walls=null)
        {
            for(int i=0;i<Outer.Length;i++)
            {
                var mesh=new InkMesh{Walls=walls};
                Headland(mesh,Outer[i],i);
                add(mesh.Bake("Outer coast / "+i,separateFaces:true));
            }
        }

        public static void Build(InkMesh m)
        {
            SharkGate(m);
            TwinFalls(m);
            WindFarm(m);
            Caldera(m);
        }

        static V Up(float y) => V.up * y;
        static V Radial(float a) => new V(Cos(a), 0, Sin(a));
        static readonly string[] Rock = { "8B5154", "C16C50", "DF9462", "AA5950", "E9AB6B" };
        static readonly string[] Greenstone = { "37616B", "397972", "4D8982", "265768", "5D877A" };
        static readonly string[] Basalt = { "39354B", "67445C", "40435E", "242C43", "81505B" };

        // A low apron, offset intersecting spines and detached surf boulders.
        // All roots stay within the conservative keel envelope of their island.
        static void Headland(InkMesh m,Vector4 chart,int id)
        {
            V center=new V(chart.x,0,chart.y);
            float r=chart.z,h=chart.w;
            float phase=id*2.371f+.36f;
            V axis=Radial(phase),side=Radial(phase+PI*.5f);
            int zone=(id/3+id%3)%3;
            var rng=new System.Random(id*2851+241);
            float R()=> (float)rng.NextDouble();
            bool large=id%3==0;
            string limestone=zone==0?"929587":zone==1?"B0A597":"758383";
            string shade=zone==0?"636D5F":zone==1?"8B745D":"536575";
            bool snow=id/3==2;
            bool bridge=id==12 || id==3;
            bool needle=snow || id/3==5 || id%3==2;
            if(id/3==6){limestone="BD7852";shade="985344";}
            if(id/3==5){limestone="626577";shade="4B5063";}
            if(bridge){limestone="C7BBA1";shade="A39276";}
            if(snow){limestone="798598";shade="697384";}
            float kind=snow?-.43f:-.40f-zone*.01f;

            // One smooth normal per grid intersection, then introduce a
            // fraction of each face normal to keep broken edges readable.
            void Crag(V foot,float xRadius,float zRadius,float high,float bearing,float bend,int n,int rows,bool apron)
            {
                V x=Radial(bearing),z=Radial(bearing+PI*.5f);
                int N=n*rows;
                var vert=new V[N];
                var normal=new V[N];
                float seed=R()*5.94f;
                float cap=apron?.73f:needle?.07f+.12f*R():.23f+R()*.47f;
                for(int k=0;k<n;k++)
                {
                    float a=(k+.14f*Sin(2.23f*k))*PI*2/n;
                    float rib=Cos(a*5+seed)+.43f*Sin(9*a-seed)+.21f*Sin(17*a+seed*2);
                    float fracture=.126f*Sin(a*3+seed)+.072f*rib;
                    float folds=.095f*Sin(2*a+seed)+.055f*Cos(5*a+.7f*seed);
                    V radial=x*(xRadius*Cos(a))+z*(zRadius*Sin(a));
                    for(int j=0;j<rows;j++)
                    {
                        float t=Max(0,j-1)/(float)(rows-2);
                        float u=t*.92f;
                        float lift=Sin(PI*t);
                        float toe=apron?.938f+.036f*Sin(a*5+seed)+.018f*rib:.92f;
                        float shoulder=.112f*lift*Sin(13.1f*u+.49f*rib+seed);
                        float mass=Lerp(toe,cap,needle?t:t*t)+fracture*(needle?lift:t)+shoulder;
                        mass+=.03f*lift*(R()-.5f);
                        float slope=apron?1f:1.18f;
                        float erosion=apron?.41f:needle?.48f:1.06f;
                        float height=j==0?-4f:high*(u+erosion*folds*t+.07f*lift*(R()-.5f));
                        V v=foot+x*(bend*xRadius*t)+radial*Max(.103f,mass*slope);
                        V delta=v-center;
                        if(delta.sqrMagnitude>r*r)v=center+delta.normalized*r;
                        vert[k*rows+j]=v+Up(height);
                    }
                }
                V summit=foot+x*(bend*xRadius)+Up(high*(needle && !apron?1.052f:1f));
                // Fit a solid core to the lower rings of each closed crag.
                // Every side triangle in this height range stays outside the
                // corresponding radial half-plane. No boxes span an archway.
                if(m.Walls!=null && high>20 && !apron)
                {
                    float ceiling=high*.52f, radius=float.MaxValue;
                    for(int k=0;k<n;k++)
                    {
                        int q=k*rows,s=(q+rows)%N;
                        V outward=vert[q]+vert[s]-2*foot;
                        outward.y=0;outward.Normalize();
                        for(int j=0;j<rows-1;j++)
                        {
                            V a=vert[q+j],b=vert[s+j],c=vert[q+j+1],d=vert[s+j+1];
                            if(Min(Min(a.y,b.y),Min(c.y,d.y))>ceiling)continue;
                            radius=Min(radius,Min(Min(V.Dot(a-foot,outward),V.Dot(b-foot,outward)),
                                Min(V.Dot(c-foot,outward),V.Dot(d-foot,outward))));
                        }
                    }
                    if(radius>2 && radius<float.MaxValue)
                        m.Walls.Add(new Bounds(foot+Up(ceiling*.5f),new V(radius*1.31f,ceiling-.5f,radius*1.31f)));
                }
                for(int k=0;k<n;k++)
                for(int j=0;j<rows;j++)
                {
                    int q=k*rows+j;
                    V width=vert[(q+rows)%N]-vert[(q-rows+N)%N];
                    V up=(j==rows-1?summit:vert[q+1])-vert[j==0?q:q-1];
                    normal[q]=V.Cross(up,width).normalized;
                }
                void RockFace(int a,int b,int c,string color)
                {
                    V face=V.Cross(vert[b]-vert[a],vert[c]-vert[a]).normalized;
                    V Blend(int idx)=>V.Lerp(normal[idx],face,.29f).normalized;
                    m.SmoothSolidTri(vert[a],vert[b],vert[c],Blend(a),Blend(b),Blend(c),color,kind);
                }
                // All tiers reuse the sampled rings. Keep the waterline row,
                // both caps and every even column where a tree can take root.
                void Slice(int q,int s,string color,int step)
                {
                    for(int j=0;j<rows-1;)
                    {
                        int next=j==0?1:Min(j+step,rows-1);
                        RockFace(q+j,q+next,s+next,color);
                        RockFace(q+j,s+next,s+j,color);
                        j=next;
                    }
                    int t=q+rows-1,u=s+rows-1;
                    m.SmoothSolidTri(vert[t],summit,vert[u],normal[t],V.up,normal[u],limestone,kind);
                    m.SmoothSolidTri(vert[q],vert[s],foot-Up(4),V.down,V.down,V.down,shade,kind);
                }
                // Only secondary rocks can simplify. The tall occluding cores,
                // apron, arch supports and principal ridges keep their full mesh.
                bool reduce=!apron && rows<=6 && high<=20;
                for(int k=0;k<n;k++)
                {
                    int q=k*rows,s=(q+rows)%N;
                    string color=high<h*.47f && R()<.43f?shade:limestone;
                    if(!reduce)Slice(q,s,color,1);
                    else
                    {
                        using(m.Detail(0))Slice(q,s,color,1);
                        using(m.Detail(1,1))Slice(q,s,color,2);
                        if(k%2==0)
                            using(m.Detail(2,2))Slice(q,k+2<n?q+2*rows:0,color,rows);
                    }
                    if(high>4 && (apron || k%2==0) && (!needle || high<42))
                    {
                        float r0=apron?.98f+R()*1.93f:.73f+R()*1.28f;
                        Tuft(m,vert[q+rows-1],r0,phase+k,!apron && R()>.73f);
                    }
                }
            }

            float shelf=Min(h*.18f,5f+R()*4);
            Crag(center,r*.98f,r*.95f,shelf,phase,0,large?47:26,5,true);
            // Limestone bridges sit on the rock shelf, above the navigation line.
            if(bridge)
            {
                float yaw=id==12?-.46f:.85f;
                axis=Radial(yaw);side=Radial(yaw+PI*.5f);
                Crag(center-axis*r*.56f,r*.238f,r*.43f,h*.94f,yaw,-.26f,23,11,false);
                Crag(center+axis*r*.55f,r*.26f,r*.35f,h*.66f,yaw,.13f,21,9,false);
                const int steps=27,ring=12;
                V Point(int step,int k)
                {
                    float t=step/(float)steps,angle=(k%ring)*2*PI/ring;
                    float wave=Sin(PI*t);
                    V spine=center+axis*(r*1.18f*(t-.5f))+side*(r*.034f*Sin(t*8))+
                        Up(h*(.57f-.14f*t+.176f*wave));
                    return spine+Up(h*(.189f-.096f*wave)*Cos(angle)*(1+.13f*Cos(2.25f*step+k%ring)))
                        +side*(r*Sin(angle)*(.26f+.044f*Sin(.7f*step+3*angle)));
                }
                for(int j=0;j<steps;j++)
                {
                    for(int k=0;k<ring;k++)
                        m.Quad(Point(j,k),Point(j,k+1),Point(j+1,k+1),Point(j+1,k),k>3 && k<9?shade:limestone,kind);
                    if(j%2==0)Tuft(m,Point(j,0),.74f+1.28f*R(),j*2.4f,j==6);
                }
            }
            else
            {
                Crag(center-axis*(.17f*r),r*(needle?.52f:.43f),r*.37f,h,phase,-.36f,large?35:23,11,false);
                Crag(center+axis*(.24f*r)+side*(.085f*r),r*.39f,r*.29f,h*(.49f+.34f*R()),phase+.37f,.41f,23,9,false);
            }
            for(int k=0;k<(large?8:4);k++)
            {
                float a=k*2.4f+phase;
                V root=center+Radial(a)*(r*(.43f+.21f*R()));
                float high=h*(.16f+.31f*R())*(bridge?.47f:needle?1.29f:1);
                Crag(root,r*(.185f+.124f*R()),r*.23f,high,a,-.37f,13,6,false);
            }
            // Broken rim of sea stacks, set into the sloping coast at various heights.
            for(int k=0;k<(large?32:15);k++)
            {
                float a=k*2.4f+phase;
                V root=center+Radial(a)*(r*(.778f+.12f*R()));
                float size=Min(.19f*r,1.7f+R()*5.3f);
                Crag(root,size*.84f,size,1.5f+R()*size*1.69f,a,-.44f,7,4,false);
            }
        }

        static void Tuft(InkMesh m,V root,float radius,float phase,bool tall)
        {
            float scale=radius*(tall?1.31f:1f);
            V stem=Up(scale*(tall?1.35f:.18f))+Radial(phase)*(.14f*scale);
            if(tall)
            {
                V basePoint=root-Up(.33f*scale);
                using(m.Detail(0))m.Rod(basePoint,root+stem,.097f*scale,"544C37",5,.035f*scale);
                using(m.Detail(2,1))m.Rod(basePoint,root+stem,.097f*scale,"544C37",3,.035f*scale);
            }
            V p=root+stem;
            // Keep one complete crown in the distance and two extra lobes
            // on mid-range pines. A lobe never loses individual faces.
            for(int j=0;j<(tall?4:2);j++)
            using(m.Detail(j==0?2:tall && j<=2?1:0))
            {
                float r=scale*(j==0?.82f:.55f);
                V tip=p+Radial(phase+j*2.4f)*r*(j==0?.07f:.83f);
                tip.y+=j==0?.23f*r:-.046f*r;
                V Rim(int i)
                {
                    float a=i%7*PI*2/7+phase;
                    return tip+Radial(a)*(r*(.93f+.16f*Cos(3*a)))+Up(.29f*r*Sin(4*a+phase));
                }
                for(int k=0;k<7;k++)
                {
                    V a=Rim(k),b=Rim(k+1);
                    V c=tip+Up(.81f*r)+Radial(phase)*r*.14f;
                    string color=j==0?(k%2==0?"729D56":"568B4F"):(k%3==0?"40774F":"395E3A");
                    m.Tri(a,c,b,color,-.46f);
                    m.Tri(a,b,tip-Up(r*.75f),"254D43",-.46f);
                }
            }
        }

        // Keep the top level where the mill and waterfalls sit. A broken second
        // contour at the waterline interrupts the otherwise straight cliff sides.
        static void Mesa(InkMesh m, V p, float radius, float height, string[] palette, string top, int n)
        {
            n*=2;
            float phase=p.x*.74f-p.z*.62f;
            V Vertex(int index, float y, float size)
            {
                int j = index % n;
                float theta = (j + .09f * Sin(j * 13.7f)) * 2 * PI / n;
                return p + Radial(theta) * (radius * size * (.96f + .04f * Cos(4.3f * j))) + Up(y);
            }
            for (int i = 0; i < n; i++)
            {
                int j = (i + 1) % n;
                V a = Vertex(i, -2.3f, 1), b = Vertex(j, -2.3f, 1);
                V Foot(int k)=>Vertex(k,height*(.23f+.09f*Cos(k*1.6f+phase)),.935f+.064f*Sin(1.42f*k+phase));
                V Rim(int k)=>Vertex(k,height*(.72f+.13f*Sin(k*4.2f+phase)),.84f+.055f*Cos(k*2.34f));
                V c = Rim(i), d = Rim(j);
                V e = Vertex(i, height * .94f, .91f), f = Vertex(j, height * .94f, .91f);
                V g = Vertex(i, height, .875f), h = Vertex(j, height, .875f);
                V u=Foot(i),v=Foot(j);
                string tint=palette==Greenstone?"6A897F":"BA795B";
                m.Quad(a,b,v,u,tint,-.44f);
                m.Quad(u,v,d,c,tint,-.44f);
                m.Quad(c,d,f,e,tint,-.44f);
                m.Quad(e, f, h, g, top);
                m.Tri(g, h, p + Up(height), top);
                if(height>4.2f && i%4==0 && radius>5 && Abs(c.x-12)>4.7f)
                    using(m.Group(c))Tuft(m,c,.73f+.43f*Cos(i*.728f+phase),i*2.14f,false);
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
                if(i%2==0) HarborGrove.Cypress(m,p.x,p.y,p.z,h*1.25f);
                else HarborGrove.Pine(m,p.x,p.y,p.z,h);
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
                        m.Quad(a,e,g,d,Basalt[(i+j)%5],-.45f);m.Quad(f,b,c,h,Basalt[(i*3+j+1)%5],-.45f);
                        m.Quad(e,f,h,g,j==0?"9A3C43":"FF8627");
                        if(j==1 || j==2)
                        {
                            V root=V.Lerp(e,g,.47f);
                            m.Tri(root,V.Lerp(root,e,.21f),V.Lerp(a,d,.56f),"D14D43");
                        }
                    }
                    else
                    {
                        m.Tri(a,b,d,j==3?Red:Basalt[(i+j)%5],j==3?0:-.45f);
                        m.Tri(b,c,d,j==3?"FD732B":Basalt[(i*2+j+1)%5],j==3?0:-.45f);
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
