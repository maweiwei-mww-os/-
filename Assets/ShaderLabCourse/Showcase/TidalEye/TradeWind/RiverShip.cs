using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using static UnityEngine.Mathf;
using V = UnityEngine.Vector3;

namespace ShaderLabCourse.Showcase.TradeWind
{
    // Shallow draft clinker boat. Stations run from stern (-1) to stem (+1).
    // Dimensions in metres, +Z forward. The shader interprets colour.a as material.
    internal static class RiverShip
    {
        static readonly V X = V.right, Y = V.up, Z = V.forward;
        static readonly Color Oak = Stain(0x71563e), Tar = Stain(0x241f19), Rail = Stain(0x463830),
            Iron = Stain(0x5b4d42,.6f), Hemp = Stain(0xa58e6e,.4f), Stay = Stain(0x6c5745,.4f),
            Linen = Stain(0xd8c8a9,.8f), Skin = Stain(0xe5a681,.2f), Leather = Stain(0x75462b,.46f),
            Indigo = Stain(0x26436d,.46f), Poppy = Stain(0xc42d21,.8f), Chestnut = Stain(0x462b1f,.35f),
            Straw = Stain(0xdcae62,.7f), Brass = Stain(0xbd8b43,.6f);

        // Keep the two angles, pivot and length in sync with RiverRowing.hlsl.
        // The port tip is the mirror image about the keel.
        internal static V Blade(float phase, float strength)
        {
            float yaw=.48f*Cos(phase)*strength;
            float elevation=.215f+.234f*Sin(phase)*strength;
            return new V(.742f,.513f,-.107f)+1.81f*new V(Cos(yaw)*Cos(elevation),
                -Sin(elevation),Sin(yaw)*Cos(elevation));
        }

        static Color Stain(int rgb, float material = 1) =>
            new Color((rgb >> 16) / 255f, ((rgb >> 8) & 255) / 255f, (rgb & 255) / 255f, material);

        static Color Shade(Color c, float light) => new Color(c.r*light, c.g*light, c.b*light, c.a);

        public static Mesh Build()
        {
            var builder = new Builder();
            builder.Hull();
            builder.Interior();
            builder.Traveller();
            builder.Sweeps();
            return builder.Finish();
        }

        sealed class Builder
        {
            readonly List<V> points = new List<V>();
            readonly List<Vector2> uv = new List<Vector2>();
            readonly List<Color32> colors = new List<Color32>();
            readonly List<int> faces = new List<int>();

            // 0 hull, 1 chest, 2/3 upper arms, 4/5 forearms, 6/7 oars and hands,
            // 8 loose scarf ends, 9 head and hat. See RiverRowing.hlsl.
            int link;

            public Mesh Finish()
            {
                var mesh = new Mesh { name = "High River / lowland ferry", hideFlags = HideFlags.HideAndDontSave,
                    indexFormat = points.Count > 65535 ? IndexFormat.UInt32 : IndexFormat.UInt16 };
                mesh.SetVertices(points);
                mesh.SetColors(colors);
                mesh.SetUVs(0, uv);
                mesh.SetTriangles(faces, 0);
                mesh.RecalculateNormals();
                return mesh;
            }

            void Vertex(V p, float u, float v, Color c)
            {
                points.Add(p);
                uv.Add(new Vector2(u+10*link, v));
                colors.Add(c);
            }

            void Tri(int a, int b, int c)
            {
                faces.Add(a); faces.Add(b); faces.Add(c);
            }

            // Grids retain smooth normals inside a panel, hard seams between panels.
            void Grid(int nx, int ny, Action<float,float> point, bool flip = false)
            {
                for (int j=0; j<=ny; j++)
                for (int i=0; i<=nx; i++)
                {
                    point((float)i/nx, (float)j/ny);
                    if (i == 0 || j == 0) continue;
                    int d=points.Count-1, a=d-nx-2, b=flip ? d-1 : a+1, c=flip ? a+1 : d-1;
                    Tri(a,b,d); Tri(a,d,c);
                }
            }

            // Sweep a section along a centre line. Shared ring indices avoid a light seam.
            void Sweep(Func<float,V> path, int steps, float radius, Color color, int sides=6,
                float endRadius=-1, bool capped=false)
            {
                if (endRadius < 0) endRadius=radius;
                int first=points.Count;
                V start=path(0), last=start, axis=V.zero;
                float distance=0;
                for(int i=0;i<=steps;i++)
                {
                    float u=(float)i/steps;
                    V p=path(u);
                    V t=(path(Min(1,u+.01f))-path(Max(0,u-.01f))).normalized;
                    if(i==0) axis=Abs(t.x)>.9f ? Y : X;
                    V b=V.Cross(t,axis).normalized;
                    axis=V.Cross(b,t);
                    distance+=V.Distance(p,last);
                    last=p;
                    float r=Lerp(radius,endRadius,u);
                    for(int j=0;j<sides;j++)
                    {
                        float a=j*2*PI/sides;
                        int at=points.Count, next=j+1==sides ? at+1-sides : at+1;
                        Vertex(p+r*(axis*Cos(a)+b*Sin(a)),distance,r*a,color);
                        if(i==0) continue;
                        Tri(at-sides,next-sides,at);
                        Tri(at,next-sides,next);
                    }
                }
                if(!capped) return;
                int end=first+steps*sides;
                for(int j=1;j<sides-1;j++)
                {
                    Tri(first,first+j+1,first+j);
                    Tri(end,end+j,end+j+1);
                }
            }

            void Rod(V a,V b,float r,Color c,int sides=6,float tip=-1) =>
                Sweep(t=>V.Lerp(a,b,t),1,r,c,sides,tip,true);

            void Board(V center,V span,V depth,V thickness,Color color)
            {
                for(int k=0;k<3;k++)
                {
                    V l=span, w=depth, h=thickness;
                    for(int s=-1;s<=1;s+=2)
                        Grid(1,1,(u,v)=>Vertex(center+(u-.5f)*l+(v-.5f)*w+s*.5f*h,
                            u*l.magnitude,v*w.magnitude,color), V.Dot(V.Cross(l,w),h)*s<0);
                    span=w; depth=h; thickness=l;
                }
            }

            static float Noise(float x,float y) => PerlinNoise(x+57.83f,y+123.17f);

            static V Frame(int side,float t,float level,float lip=0)
            {
                float q=t*t, crown=q*q;
                float beam=.726f*(1-q)*(1-.075f*t)+.022f;
                float width=beam*Sin((.018f+.982f*level)*1.52f)+lip;
                float rail=.402f+crown*(.339f+.076f*t)+.004f*Sin(17*t+side);
                return new V(width*side,Lerp(-.341f+.14f*crown,rail,level),
                    t*(3.094f-.38f*q*(1-level)*(1-level)));
            }

            public void Hull()
            {
                int[] plank={0x282623,0x262425,0x39342a,0x423328,0x40352c,0x4d4035,0x27302c};
                for(int s=-1;s<=1;s+=2)
                {
                    int side=s;
                    for(int k=0;k<plank.Length;k++)
                    {
                        // Each clinker plank has a proud lower edge with a scraped lip,
                        // and a dark line of caulking where it sits under its neighbour.
                        Grid(112,6,(u,v)=>{
                            float t=2*u-1, level=(k+v)/7;
                            float grain=Noise(15*t,k*8+v*3.7f);
                            float scrape=v==0?.15f+.82f*SmoothStep(0,1,4*grain-1.7f):v==1?-.46f:0;
                            float wear=.57f+.57f*grain+scrape+.085f*Sin(77*t+v+k);
                            Color stain=Stain(plank[k]);
                            if(k==5 && t>-.71f && t<-.31f && side==1)stain=Stain(0x5f4934);
                            V p=Frame(side,t,level,.018f*(1-v));
                            wear*=.52f+.48f*SmoothStep(0,1,(p.y+.04f*grain)*6);
                            Vertex(p,6.32f*u,v*.135f+k*.21f,Shade(stain,wear));
                        },side>0);
                        Grid(56,1,(u,v)=>Vertex(Frame(side,2*u-1,k/7f,.018f*v),6.32f*u,.018f*v,Tar),side>0);
                    }
                    Grid(56,8,(u,v)=>Vertex(Frame(side,2*u-1,.42f+.58f*v,-.026f),u*6.32f,v*.48f,
                        Shade(Oak,.22f+.62f*v)),side<0);
                    Inlay(side);
                    // Worn hand rail with a strip of pale exposed grain on the crown.
                    Grid(144,12,(u,v)=>{
                        float a=v*2*PI,t=u*2-1,wear=Noise(30*t,1.92f*v+side);
                        V p=Frame(side,t,1)+X*(.042f*Cos(a))+Y*(.031f*Sin(a)+.009f*wear);
                        float rub=Clamp01(3*Sin(a)+2*wear-3);
                        Vertex(p,6.35f*u,v*.24f,Shade(Color.Lerp(Rail,Stain(0xccaa73),rub),.74f+.53f*wear));
                    },true);
                    for(int i=-10;i<=10;i++)
                    {
                        float t=i/11f;
                        Sweep(v=>Frame(side,t,.465f+.52f*v,-.036f),6,.025f,Rail);
                        for(int j=3;j<=6;j++)
                        {
                            V pin=Frame(side,t,(j+.18f)/7,.014f);
                            Rod(pin-.005f*side*X,pin+.008f*side*X,.009f,Iron);
                        }
                    }
                }
                Grid(56,1,(u,v)=>Vertex(V.Lerp(Frame(-1,2*u-1,0),Frame(1,2*u-1,0),v),u*6.32f,v*.053f,Tar));
                for(int s=-1;s<=1;s+=2)
                {
                    V tip=Frame(0,s,1);
                    Sweep(v=>Frame(0,s,v),14,.051f,Rail,8,.065f,true);
                    V Crest(float v)=>tip+v*Y*(s==1?.289f:.223f)+s*Z*(.104f*v-.163f*v*v*v);
                    Sweep(Crest,16,.065f,Rail,10,.033f,true);
                    Rod(Crest(.944f),Crest(1),.041f,Stain(0x95734a,.59f),10,.032f);
                    Sweep(u=>Crest(.744f+u*.07f),6,.049f,Stain(0x93663b,.59f),10,.045f);
                    for(int i=0;i<2;i++)
                    {
                        float start=i*.34f+.053f;
                        Sweep(u=>Crest(start+u*.17f)+(.066f-.011f*i)*(Cos(6*PI*u)*X+Sin(6*PI*u)*Z),
                            38,.008f,i==0?Stay:Hemp,5);
                    }
                    V cleat=Crest(.32f);
                    Sweep(t=>cleat+s*.063f*Z-.045f*t*X-.62f*t*Y+.023f*Sin(t*8)*X
                        -s*t*Z*.031f,14,.008f,Stay,6,.004f);
                }
            }

            // The ferryman's willow mark is let into the curved strakes. Both
            // the groove and its surviving strips of bronze follow the flare.
            void Inlay(int s)
            {
                Color bronze=Stain(0x966e3b,.583f), glint=Stain(0xae8b55,.587f);
                for(int end=-1;end<=1;end+=2)
                {
                    V Along(float u,float h,float proud=0)
                    {
                        float t=end*(.986f-.48f*u);
                        return Frame(s,t,h,.023f+proud);
                    }
                    float Stem(float u)=>.666f+.267f*(1-Exp(-3.9f*u))-.067f*Sin(2*PI*u);
                    Sweep(t=>Along(t,Stem(t),-.005f),58,.015f,Tar,5,.004f);
                    Sweep(t=>Along(t,Stem(t)),63,.011f,bronze,6,.0021f);
                    for(int j=0;j<7;j++)
                    {
                        float a=.035f+.074f*j;
                        float h=.143f-.009f*j;
                        float width=.041f-j*.0035f;
                        for(int k=-1;k<=1;k+=2)
                        {
                            if(j==2 && k==1 && end==-1)continue;
                            Grid(15,3,(u,v)=>{
                                float dist=a+(.125f+.044f*Sin(j))*u;
                                float sweep=Sin(u*2.3f)*h+(v-.5f)*width*Sin(u*PI);
                                float y=Stem(a)+k*sweep+.026f*u;
                                float wear=Noise(u*6+j*11,v);
                                Vertex(Along(dist,y,.003f+.004f*Sin(v*PI)),u*.22f,v*.041f,
                                    Shade(v<.25f?glint:bronze,.53f+.65f*wear));
                            });
                        }
                    }
                    Sweep(t=>Along(.088f+.047f*Cos(t*2*PI),.846f+.076f*Sin(t*2*PI)),34,.006f,glint);
                }
                for(int k=0;k<2;k++)
                    Sweep(t=>Frame(s,1.96f*t-.98f,.865f+.082f*k,.023f),124,.0054f,k==1?bronze:Shade(bronze,.68f));
                // A scarf joint at each end and hand-peened copper roves.
                for(int j=-8;j<=8;j++)
                {
                    float along=.108f*j;
                    V p=Frame(s,along,.902f,.024f);
                    Rod(p,p+s*.008f*X,.011f,Shade(bronze,.84f),8,.008f);
                }
            }

            void Basket(V p,float r,float height)
            {
                Color osier=Stain(0x926334,.4f);
                V Weave(float t,float u,float offset)
                {
                    float a=2*PI*t;
                    float w=r*(.868f+.14f*u+.051f*Sin(PI*u))+offset;
                    return p+new V(w*Cos(a),height*u+.009f*Sin(3*a),w*.81f*Sin(a));
                }
                for(int k=0;k<28;k++)
                    Sweep(t=>Weave(k/28f,t,0),8,.009f,Shade(osier,.71f));
                for(int k=0;k<17;k++)
                {
                    float h=k/16f;
                    Sweep(t=>Weave(t,h,(k%2==0?1:-1)*.008f*Cos(t*28*PI)),96,
                        k==16?.014f:.0083f,Shade(osier,.65f+.64f*Noise(15,k)),5);
                }
                Sweep(t=>Weave(.5f*t,1,0)+Y*.152f*Sin(t*PI)-Z*.144f*Sin(t*PI),36,.018f,Rail,8);
                Bundle(p+.78f*height*Y,new V(.9f*r,.082f,.67f*r),Stain(0x6c6a4f,.8f));
            }

            void Bundle(V center,V size,Color dye,float bias=0)
            {
                Grid(20,14,(u,v)=>{
                    float a=2*PI*u, end=2*v-1, crimp=Sin(a*7+bias+v*3);
                    float r=.84f+.13f*Sin(PI*v)+.042f*crimp;
                    r*=1-.17f*Pow(Abs(end),6);
                    V p=center+V.Scale(size,new V(end,r*Sin(a),r*Cos(a)+bias*end*.053f));
                    Vertex(p,u*.98f,v*1.08f,Shade(dye,.87f+.108f*Sin(a)+.11f*crimp));
                });
                for(int side=-1;side<=1;side+=2)
                {
                    V tip=center+side*size.x*X;
                    Ball(tip,new V(.024f,.83f*size.y,.83f*size.z),Shade(dye,.55f));
                    Sweep(t=>tip+.017f*side*X+.78f*t*(size.y*Y*Sin(t*PI*7)+size.z*Z*Cos(t*PI*7)),
                        28,.009f,dye);
                    for(int i=0;i<2;i++)
                    {
                        float x=side*(.66f+.049f*i);
                        Sweep(t=>center+V.Scale(size,new V(x,.974f*Sin(PI*2*t),.99f*Cos(PI*2*t)+bias*x*.053f)),
                            18,.009f,Hemp);
                    }
                }
            }

            public void Interior()
            {
                // Tar under the replaceable floorboards keeps the seams dark.
                Grid(56,1,(u,v)=>{
                    V p=Frame(1,2*u-1,.546f);
                    p.x*=2*v-1;
                    Vertex(p,u*6.25f,v*1.4f,Tar);
                });
                for(int k=0;k<9;k++)
                    Grid(40,1,(u,v)=>{
                        float t=1.86f*u-.93f;
                        V p=Frame(1,t,.565f,-.035f);
                        p.x*= (k+.026f+v*.948f)/4.5f-1;
                        Vertex(p,u*6.03f,v*.133f,Shade(Oak,.57f+.092f*Sin(k*5f)));
                    });
                foreach(float z in new []{-2.17f,-.585f,.73f,1.85f})
                {
                    float x=Frame(1,z/3.094f,.87f).x-.035f;
                    Board(new V(0,.237f,z),2*x*X,.241f*Z,.046f*Y,Shade(Oak,.93f));
                    for(int side=-1;side<=1;side+=2)
                    {
                        V foot=new V((x-.135f)*side,.237f,z);
                        Rod(foot,foot-.169f*Y,.036f,Rail);
                        Rod(foot,foot+.026f*Y,.014f,Iron);
                    }
                }
                // A saturated canvas sheet hangs over the provisions in the stern.
                Bundle(new V(0,.269f,-1.74f),new V(.423f,.169f,.282f),Stain(0x715141,.8f),.8f);
                Bundle(new V(0,.403f,-2.09f),new V(.324f,.155f,.16f),Stain(0x786450,.8f),1.1f);
                Bundle(new V(.03f,.241f,1.29f),new V(.413f,.17f,.325f),Stain(0x635c4c,.8f),-1.25f);
                Basket(new V(.032f,.26f,1.856f),.222f,.307f);
                Grid(36,38,(u,v)=>{
                    float x=2*u-1,z=2*v-1;
                    float crease=Sin(9*x+2*Sin(z*3)+z)+.31f*Sin(14*z+9*x);
                    float y=.572f-.054f*z-.075f*x*x-.194f*Pow(Abs(x),7)
                        -.142f*Pow(Abs(z),5)+.013f*crease+.019f*Noise(4*x,4*z);
                    float light=.79f+.141f*crease+.27f*Noise(19*x,15*z);
                    if(u==0 || u==1 || v==0 || v==1)light*=.61f;
                    Vertex(new V((.37f+.073f*z)*x+.02f*Sin(6*z),y,-1.899f+.341f*z+.067f*x),
                        u*.87f,v*.74f,Shade(Stain(0x998975,.8f),light));
                },true);
                for(int i=-1;i<=1;i+=2)
                {
                    V Lashing(float t)
                    {
                        float a=PI*2*t;
                        return new V(i*(.213f+.034f*Cos(a))+.017f*Sin(a),.355f+.266f*Cos(a),-1.892f+.369f*Sin(a));
                    }
                    Sweep(Lashing,52,.015f,Hemp,7);
                    Sweep(t=>Lashing(t)+.011f*(Cos(t*98)*X+Sin(t*98)*Y),132,.0051f,Stay,4);
                }
                for(int k=0;k<6;k++)
                    Sweep(t=>new V(-.044f+(.119f+.017f*k)*Cos(t*PI*2),.535f+.012f*k+.009f*Sin(3*t*PI),
                        -1.617f+(.097f+.015f*k)*Sin(t*PI*2)),36,.014f,k%2==0?Stay:Hemp,7);
                for(int i=0;i<7;i++)
                    Sweep(t=>new V(-.21f+(.095f+.016f*i)*Sin(t*PI*2),.146f+.013f*i,
                        -1.26f+(.112f+.011f*i)*Cos(t*PI*2)),25,.013f,Hemp);
                for(int i=0;i<3;i++)
                {
                    float t=-.483f+i*.01f;
                    V p=Frame(1,t,1);
                    V Rope(float u)=>p+X*(.058f-.48f*u)+Y*(.046f+.084f*u+.008f*Sin(7*u+i))+Z*(.017f*Sin(5*u)-.203f*u);
                    Sweep(Rope,9,.012f,i==1?Hemp:Stay);
                    Sweep(u=>p+.058f*X+.046f*Y+Sin(PI*u)*X*.012f-Y*u*(.132f+.023f*i),
                        6,.012f,i==1?Hemp:Stay,6,.008f);
                }
                for(int s=-1;s<=1;s+=2)
                {
                    V hinge=new V(s*.742f,.513f,-.107f);
                    Rod(hinge-.126f*Y,hinge,.028f,Iron,8);
                    Sweep(t=>hinge+.049f*(Sin(t*2*PI)*Y+Cos(t*2*PI)*Z),18,.011f,Iron);
                    Rod(hinge-.069f*Y,hinge-.083f*Y,.039f,Hemp,9);
                }
            }

            // Organic forms. A narrow ring at pole prevents coincident triangles.
            void Ball(V centre,V size,Color dye,int count=10)
            {
                Grid(count,Max(6,count/2),(u,v)=>{
                    float a=u*PI*2,b=(v-.5f)*(PI-.008f);
                    var unit=new V(Cos(b)*Sin(a),Sin(b),Cos(b)*Cos(a));
                    Vertex(centre+V.Scale(size,unit),u*size.x*6.28f,v*size.y*3.14f,
                        Shade(dye,.895f+.104f*unit.y));
                });
            }

            public void Traveller()
            {
                // Keep both feet on the floorboards. The pelvis stays on its thwart.
                Color denim=Stain(0x334656,.8f);
                Ball(new V(0,.381f,-.558f),new V(.193f,.126f,.158f),denim,24);
                for(int s=-1;s<=1;s+=2)
                {
                    V knee=new V(s*.137f,.464f,-.153f);
                    Rod(new V(s*.091f,.388f,-.556f),knee,.105f,denim,16,.077f);
                    Ball(knee,new V(.078f,.081f,.083f),denim,16);
                    V ankle=new V(s*.146f,.153f,.077f);
                    Rod(knee,ankle,.076f,denim,14,.044f);
                    V cuff=V.Lerp(ankle,knee,.345f);
                    Rod(ankle,cuff,.049f,Leather,16,.068f);
                    Rod(cuff,V.Lerp(ankle,knee,.41f),.073f,Shade(Leather,1.26f),14);
                    Ball(ankle+.063f*Z,new V(.068f,.066f,.127f),Leather,14);
                }
                link=1;
                LinenShirt();
                NeckTie();
                link=9;
                Portrait();
                Ponytail();
                SunHat();
                link=0;
            }

            // Soft linen blouses out just above the waistband. The braces use the
            // same stations as the shirt, keeping their buckles against the fabric.
            void LinenShirt()
            {
                V Shirt(float a,float v,float lift=0)
                {
                    float x=Sin(a),z=Cos(a),bottom=1-v;
                    float gather=.009f*Sin(33*v+3*x+1.3f*Cos(4*a))+.005f*Cos(11*a-3*v);
                    float chest=SmoothStep(0,1,(v-.36f)*2.4f), neck=Pow(v,9);
                    float w=.16f+.055f*chest+.036f*bottom*bottom-.137f*neck;
                    float r=.129f+.014f*chest+.033f*bottom*bottom-.073f*neck;
                    float cloth=gather*(.6f+.6f*bottom)+lift;
                    return new V(x*(w+cloth),.365f+.569f*v,-.564f+.138f*SmoothStep(0,1,v)+z*(r+cloth));
                }
                Grid(56,38,(u,v)=>{
                    float a=u*PI*2;
                    float dye=.861f+.164f*Noise(u*36,v*11)+.066f*Cos(11*a-3*v);
                    Vertex(Shirt(a,v),u*1.14f,v*.62f,Shade(Linen,dye));
                });
                Grid(52,9,(u,v)=>{
                    float a=2*PI*u;
                    float t=.066f+.185f*v+.012f*Sin(a*2);
                    Vertex(Shirt(a,t,.013f),1.29f*u,.11f*v,Stain(0x354a60,.8f));
                });
                Grid(52,5,(u,v)=>{
                    float a=2*PI*u;
                    Vertex(Shirt(a,.162f+.068f*v+.012f*Sin(a*2),.021f),
                        1.28f*u,.043f*v,Shade(Leather,v==0 || v==1?1.32f:.83f));
                });
                for(int s=-1;s<=1;s+=2)
                {
                    // Two near-vertical straps in front, a Y junction at the back.
                    V Brace(float u,float v,bool back)
                    {
                        float a=back?PI-s*(.081f+.81f*SmoothStep(0,1,v)):s*(.69f+.168f*v);
                        a+=(u-.5f)*.305f;
                        float h=Lerp(back?.4f:.214f,.968f,v);
                        return Shirt(a,h,.018f);
                    }
                    for(int j=0;j<2;j++)
                    {
                        bool back=j==1;
                        Grid(7,32,(u,v)=>Vertex(Brace(u,v,back),u*.056f,v*.5f,
                            Shade(Indigo,u==0 || u==1?1.53f:1)));
                        for(int k=0;k<2;k++)
                        {
                            float r=.1f+.8f*k;
                            Sweep(t=>Brace(r,t,back)+(back?-.003f:.003f)*Z,35,.0016f,Stain(0xbca77e,.46f),4);
                        }
                        float slide=back?.541f:.36f;
                        V Ring(float u,float v)=>Brace(u,slide+v*.106f,back)+(back?-.006f:.006f)*Z;
                        for(int k=0;k<2;k++)
                        {
                            Rod(Ring(k,0),Ring(k,1),.0038f,Brass);
                            Rod(Ring(0,k),Ring(1,k),.0041f,Brass);
                        }
                        Rod(Ring(0,.51f),Ring(1,.51f),.0041f,Brass);
                    }
                    Grid(8,7,(u,v)=>Vertex(V.Lerp(Brace(u,1,false),Brace(1-u,1,true),v)
                        +.027f*Sin(v*PI)*Y,u*.046f,v*.154f,Indigo));
                }
                Grid(8,14,(u,v)=>{
                    float x=(u-.5f)*(.39f+.31f*v*v);
                    Vertex(Shirt(PI+x,.197f+.24f*v,.029f),.083f*u,.141f*v,Leather);
                });
                for(int j=0;j<2;j++)
                {
                    V p=Shirt(PI,.243f+.14f*j,.032f);
                    Rod(p,p-.007f*Z,.009f,Brass,10);
                }
                for(int j=0;j<4;j++)
                {
                    V p=Shirt(0,.314f+.119f*j,.001f);
                    Rod(p,p+.006f*Z,.009f,Shade(Linen,.75f),12);
                }
            }

            void NeckTie()
            {
                Grid(60,19,(u,v)=>{
                    float a=u*2*PI,x=Sin(a),z=Cos(a);
                    float fold=Sin(14*v+1.68f*x+Sin(4*a));
                    float r=.087f+.087f*Pow(1-v,2)+.008f*fold;
                    float y=.849f+.106f*v-.086f*Max(0,z)*(1-v)+.017f*x;
                    V p=new V(r*x,y,-.407f+z*(r+.018f));
                    Vertex(p,1.01f*u,.199f*v,Shade(Poppy,.883f+.148f*fold));
                });
                V knot=new V(.087f,.907f,-.525f);
                Ball(knot,new V(.047f,.039f,.058f),Poppy,18);
                link=8;
                // Two free ends stitched into one knot. Their depth is also the
                // distance measure used by the wind function in RiverRowing.
                for(int j=0;j<2;j++)
                {
                    Grid(16,44,(u,v)=>{
                        float x=2*u-1;
                        float t=v*(1-.096f*Pow(v,9)*Abs(x));
                        float wave=Sin(t*10.4f+j*1.95f+x*.44f);
                        float width=(.041f+.019f*Sin(PI*v))*(.51f+.49f*SmoothStep(0,1,v*6));
                        float twist=1.42f*Sin(4.81f*t+.7f+j*.57f);
                        float reach=j==0?.513f:.338f;
                        V p=knot+new V(t*reach+.022f*wave*t+x*width*Sin(twist),
                            -(.194f+.091f*j)*t+.026f*wave*t+x*width*Cos(twist),
                            -t*(.506f-.137f*j)-.024f*Sin(PI*t));
                        float light=.94f+.118f*wave+.061f*Cos(8*x+3*v);
                        bool line=u==.0625f || u==.9375f || (v>.878f && v<.912f);
                        Vertex(p,u*width*2,t*.74f,Shade(line?Stain(0xf4aa65,.8f):Poppy,light));
                    });
                }
                link=1;
            }

            // Soft jaw, cheeks and orbital plane. Interpolating the skull stations
            // with a cubic curve avoids rings along the cheeks even in profile.
            void Portrait()
            {
                var profile=new[]{
                    new V(.002f,.004f,-.297f),new V(.033f,.045f,-.320f),new V(.051f,.063f,-.332f),
                    new V(.061f,.078f,-.346f),new V(.068f,.085f,-.355f),new V(.074f,.091f,-.358f),
                    new V(.079f,.096f,-.361f),new V(.079f,.094f,-.363f),new V(.078f,.099f,-.364f),
                    new V(.077f,.096f,-.366f),new V(.073f,.094f,-.368f),new V(.065f,.083f,-.37f),
                    new V(.048f,.065f,-.37f),new V(.002f,.007f,-.37f)};
                V Face(float a,float step)
                {
                    int k=Clamp(FloorToInt(step),0,profile.Length-2);
                    float t=step-k;
                    V b=profile[k],c=profile[k+1];
                    V m=.5f*(c-profile[Max(0,k-1)]), n=.5f*(profile[Min(13,k+2)]-b);
                    V p=b+(c-b)*(t*t*(3-2*t))+t*(1-t)*((1-t)*m-t*n);
                    float x=Sin(a),z=Cos(a),front=Max(0,z);
                    float cheek=Exp(-Pow((Abs(x)-.54f)*4.4f,2))*front;
                    float plane=.006f*Exp(-Pow(step-5.59f,2))-.003f*Exp(-Pow((step-7)*1.8f,2));
                    float nose=Exp(-Pow(x*9.2f,2))*front*(.021f*Exp(-Pow((step-4.98f)*1.63f,2))
                        +.011f*Exp(-Pow((step-6.2f)*.7f,2)));
                    return new V(p.x*x,.948f+.017f*step,p.z+p.y*z+cheek*plane+nose);
                }
                Rod(new V(0,.891f,-.424f),new V(0,1.038f,-.379f),.056f,Shade(Skin,.83f),20,.053f);
                Grid(88,58,(u,v)=>{
                    float h=13*v,a=(u-.5f)*2*PI;
                    float blush=Exp(-Pow((Abs(a)-.57f)*4,2)-Pow((h-5.17f)*.92f,2));
                    float shadow=1-.13f*Exp(-Pow((h-7)*1.52f,2))-.25f*SmoothStep(0,1,(h-7)/2);
                    Color skin=Color.Lerp(Skin,Stain(0xe48966,.2f),.63f*blush);
                    Vertex(Face(a,h),.56f*u,.249f*v,Shade(skin,shadow));
                });
                Color cocoa=Stain(0x57362b,.2f);
                for(int s=-1;s<=1;s+=2)
                {
                    V ear=Face(s*1.61f,6.22f);
                    Ball(ear,new V(.012f,.026f,.015f),Shade(Skin,.9f),14);
                    Ball(ear-.019f*Y+.009f*s*X,new V(.005f,.006f,.005f),Brass);
                    // A relaxed gaze. The iris is clipped against the eyelid contour.
                    V Eye(float u,float v)
                    {
                        float h=6.88f+.135f*u+Sin(PI*u)*(.47f*v-.151f);
                        return Face(s*(.194f+.441f*u),h)+.002f*Z;
                    }
                    Grid(20,6,(u,v)=>{
                        float pupil=Pow((u-.454f)*5.1f,2)+Pow((v-.6f)*1.32f,2);
                        Color c=pupil<.36f?Shade(cocoa,.55f):pupil<=1?cocoa:Stain(0xd4c1a2,.2f);
                        Vertex(Eye(u,v),u*.034f,v*.008f,c);
                    });
                    Sweep(t=>Eye(t,1)+.0008f*Z,11,.0014f,cocoa,5,.001f);
                    Sweep(t=>Face(s*(.183f+.532f*t),7.58f+.235f*Sin(t*PI))+.0011f*Z,13,.0031f,cocoa,6,.0007f);
                    Ball(Face(s*.118f,4.89f)+.003f*Z,new V(.007f,.005f,.007f),Shade(Skin,.95f),12);
                }
                // Slight smile, with the lip lying on the curve of the lower face.
                Grid(22,6,(u,v)=>{
                    float x=u*2-1;
                    float h=3.26f+.28f*x*x+(v-.5f)*(.51f+.076f*Cos(7*x))*(1-x*x);
                    Vertex(Face(.352f*x,h)+.0016f*Z,.05f*u,.008f*v,
                        Shade(Stain(0xbf6e54,.2f),v<.5f?1:.83f));
                });
            }

            void Ponytail()
            {
                Ball(new V(0,1.061f,-.410f),new V(.086f,.098f,.077f),Chestnut,22);
                V tie=new V(-.029f,.996f,-.497f);
                for(int s=-1;s<=1;s+=2)
                {
                    // Sweep the hair away from the face and gather it into the tie.
                    V Strand(float u,float v)
                    {
                        float a=.822f+.613f*u+v*(1.95f-.39f*u);
                        float fall=v*(.061f+.024f*u);
                        V p=new V(s*.089f*Sin(a),1.116f-.07f*u-fall,-.373f+.115f*Cos(a));
                        return V.Lerp(p,tie,SmoothStep(0,1,(v-.61f)*2.58f));
                    }
                    Grid(20,19,(u,v)=>Vertex(Strand(u,v),v*.27f,u*.09f,Shade(Chestnut,.82f+.12f*Sin(49*u))));
                    for(int i=0;i<12;i++)
                        Sweep(t=>Strand(i/12f,t),13,.006f,Shade(Chestnut,.95f+.22f*Sin(14*i)),5,.003f);
                    for(int i=0;i<3;i++)
                        Sweep(t=>new V(s*(.075f+.005f*i+.007f*Sin(5*t)),1.109f-(.104f+.012f*i)*t,
                            -.31f-.027f*t+.009f*Sin(8*t)),14,.005f,Chestnut,5,.0009f);
                }
                V Lock(float a,float u)
                {
                    float t=u*(.92f+.063f*Sin(a*3));
                    float r=.013f+.029f*Sin(t*PI);
                    float wave=a+1.87f*t+.37f*Sin(7*t+a);
                    return tie+new V(-.109f*t+.031f*Sin(6*t)+r*Cos(wave),-.291f*t+r*Sin(wave)*.58f,
                        -.225f*Sin(1.71f*t)+r*Sin(wave));
                }
                for(int i=0;i<18;i++)
                {
                    float a=i*2.39996f;
                    Color c=Shade(Chestnut,.921f+.28f*Sin(a*4.1f));
                    Sweep(t=>Lock(a,t),18,.021f,c,7,.0017f);
                    Sweep(t=>Lock(a+.08f,t)-.011f*Z,20,.0026f,Shade(c,1.43f),5,.0006f);
                }
                Ball(tie-.016f*Z,new V(.037f,.026f,.021f),Indigo,14);
            }

            void SunHat()
            {
                // The brim is woven in concentric courses, pitched down over the
                // eyes at the front and curling upward by the flower pin.
                V Place(float a,float r,float y)
                {
                    float x=r*Sin(a),z=r*Cos(a)*1.09f;
                    return new V(x,1.105f+y-.158f*z-.052f*x,-.369f+z);
                }
                V Brim(float a,float v)
                {
                    float r=Lerp(.091f,.234f,v)+.004f*Sin(3*a)*v;
                    float curl=.013f*Sin(2*a+.33f)+.006f*Cos(3*a)-.012f;
                    float y=.008f*Sin(v*PI)+v*v*curl+.0011f*Sin(102*v);
                    return Place(a,r,y);
                }
                Grid(112,40,(u,v)=>{
                    float a=2*PI*u;
                    float light=.85f+.13f*Noise(86*u,22*v)+.057f*Sin(102*v)+.047f*Sin(53*a+16*v);
                    Vertex(Brim(a,v),1.32f*u,.143f*v,Shade(Straw,light));
                });
                for(int i=0;i<3;i++)
                    Sweep(t=>Brim(t*2*PI,1-i*.044f),100,.0035f,Shade(Straw,.69f+i*.171f),5);
                V Crown(float a,float v,float lift=0)
                {
                    float r=.106f-.012f*v-.091f*Pow(v,8)+lift;
                    float h=.134f*v-.024f*Pow(v,6)-.006f*Pow(v,22);
                    return Place(a,r,h+.002f*Cos(5*a)*Sin(v*PI));
                }
                Grid(78,31,(u,v)=>{
                    float a=u*2*PI;
                    float tone=.867f+.067f*Sin(88*v)+.163f*Noise(u*66,v*24);
                    Vertex(Crown(a,v),u*.72f,v*.197f,Shade(Straw,tone));
                });
                // A woven indigo grosgrain band, with a double fold along its edge.
                Grid(74,8,(u,v)=>{
                    float a=u*2*PI;
                    Vertex(Crown(a,.041f+.309f*v,.004f),u*.729f,v*.047f,
                        Shade(Indigo,v==0 || v==1?1.47f:1.12f));
                });
                Sweep(t=>Crown(t*PI*2,.32f,.005f),80,.0015f,Stain(0x738eb0,.8f),4);
                V knot=Crown(-2.26f,.174f,.012f);
                V side=new V(-.71f,0,.71f),normal=new V(-.71f,.09f,-.71f);
                for(int j=-1;j<=1;j+=2)
                {
                    Grid(15,5,(u,v)=>{
                        float bow=Sin(u*PI);
                        V p=knot+side*(.058f*bow*j)+normal*(.014f*Sin(u*2*PI)+.011f);
                        p+=Y*((v-.5f)*(.014f+.027f*bow)+.009f*j*bow);
                        Vertex(p,u*.114f,v*.042f,Shade(Indigo,1+.24f*bow));
                    });
                }
                Ball(knot+.017f*normal,new V(.013f,.016f,.014f),Indigo);
                // Picked daisies and a single cornflower tucked into the band.
                Color leaf=Stain(0x677635,.4f);
                for(int j=0;j<5;j++)
                {
                    float t=j*.25f;
                    V stem=knot+normal*.014f;
                    V heart=stem+side*(t-.49f)*.122f+Y*(.046f+.028f*Sin(3.7f*j))+.013f*normal;
                    Rod(stem,heart,.0018f,leaf,5);
                    Sweep(v=>V.Lerp(stem,heart,v*.88f)+.016f*v*(j%2==0?side:-side),
                        5,.005f,Shade(leaf,1.23f),5,.0006f);
                    Color petals=j==1?Stain(0x4a6eb5,.4f):Stain(0xf8edda,.4f);
                    float size=j==2?.023f:.014f;
                    for(int i=0;i<10;i++)
                    {
                        float a=i*PI*.2f+j*.42f;
                        V axis=side*Cos(a)+Y*Sin(a), b=side*Sin(a)-Y*Cos(a);
                        Grid(2,4,(u,v)=>{
                            float width=(u-.5f)*(.15f+.36f*Sin(PI*v));
                            V p=heart+size*(axis*v+width*b+normal*(.33f*v*v+.072f*Sin(PI*u)));
                            Vertex(p,.01f*u,.02f*v,petals);
                        });
                    }
                    Ball(heart+.004f*normal,new V(.006f,.006f,.006f),Stain(0xdf8610,.4f),8);
                }
            }

            // Arm links and oars are modelled with +Z along their length.
            void Sleeve(bool upper)
            {
                if(!upper)
                {
                    // Rolled sleeves leave the forearm and the narrow wrist visible.
                    Grid(24,18,(u,v)=>{
                        float a=u*PI*2;
                        float r=.052f+.009f*Sin(PI*Min(1,1.8f*v))-.022f*SmoothStep(0,1,v);
                        Vertex(new V(r*Cos(a),.93f*r*Sin(a),v*.312f),.323f*u,v*.312f,Shade(Skin,.93f));
                    });
                    Ball(.306f*Z,new V(.032f,.032f,.035f),Skin,14);
                }
                Grid(27,23,(u,v)=>{
                    float a=u*PI*2;
                    float h=(upper?.355f:.142f)*v-(upper?.041f:.037f);
                    float crease=Sin(16*v+1.65f*Cos(a))+.43f*Sin(37*v+3*a);
                    float puff=Sin(PI*v);
                    float r=(upper?.081f:.074f)+.013f*puff+.006f*crease+.005f*Cos(7*a+3*v);
                    Vertex(new V(r*Cos(a),r*Sin(a),h),u*.56f,v*(upper?.34f:.15f),Shade(Linen,.881f+.108f*crease));
                });
                if(upper)
                {
                    Ball(V.zero,new V(.088f,.081f,.084f),Linen,18);
                    Ball(.298f*Z,new V(.077f,.079f,.078f),Shade(Linen,.89f),16);
                }
                else
                {
                    Grid(26,12,(u,v)=>{
                        float a=u*2*PI,r=.074f+.004f*Sin(v*PI*3+.5f)+.002f*Cos(a*3);
                        Vertex(new V(r*Cos(a),r*Sin(a),.076f+.046f*v+.005f*Cos(a)),.475f*u,.055f*v,
                            Shade(Linen,.918f+.091f*Sin(3*PI*v)));
                    });
                    Rod(.121f*Z,.127f*Z,.071f,Shade(Linen,.7f),18,.055f);
                }
            }

            public void Sweeps()
            {
                for(int side=0;side<2;side++)
                {
                    link=2+side;Sleeve(true);
                    link=4+side;Sleeve(false);
                    link=6+side;
                    Rod(-.708f*Z,1.336f*Z,.026f,Shade(Oak,.86f),10,.033f);
                    Rod(-.697f*Z,-.529f*Z,.027f,Shade(Oak,1.16f),10,.024f);
                    Rod(-.097f*Z,.089f*Z,.037f,Stay,10);
                    for(int end=-1;end<=1;end+=2)
                        Rod(end*.078f*Z,end*.092f*Z,.043f,Hemp,9);
                    // Concave, weathered spoon attached to the shaft.
                    Grid(14,15,(u,v)=>{
                        float a=2*PI*u;
                        float width=.023f+.069f*SmoothStep(0,1,Min(1,v*1.66f));
                        float y=Sin(a)*width*(1-.12f*Pow(v,6));
                        float z=1.241f+.569f*v-.029f*Pow(v,5)*Abs(Sin(a));
                        float x=.022f*Cos(a)*(1-v*.62f)-1.41f*y*y;
                        Vertex(new V(x,y,z),v*.62f,u*.34f,Shade(Oak,.93f-.36f*v));
                    });
                    V grip=-.598f*Z;
                    float palm=side==0?1:-1;
                    Ball(grip+.023f*palm*X+.024f*Y,new V(.035f,.024f,.046f),Skin,16);
                    for(int f=0;f<4;f++)
                        Sweep(t=>grip+new V(.034f*Cos(.6f+t*PI*1.29f)*palm,.034f*Sin(.6f+t*PI*1.29f),
                            f*.019f-.029f+.003f*Sin(PI*t)),13,.011f,Shade(Skin,.982f-.037f*f),7,.008f);
                    Sweep(t=>grip+new V(.037f*palm*Cos(t*1.63f),.023f-.058f*t,-.021f-.022f*Sin(PI*t)),
                        7,.015f,Shade(Skin,.97f),8,.011f);
                }
            }
        }
    }
}
