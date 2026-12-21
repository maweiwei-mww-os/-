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
            Wool = Stain(0x726752,.8f), Skin = Stain(0xbb8163,.2f), Leather = Stain(0x593d29,.46f),
            Flax = Stain(0xa99271,.8f), Russet = Stain(0x603d2d,.8f), Chestnut = Stain(0x362921,.35f);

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

            // 0 hull, 1 chest, 2/3 upper arms, 4/5 forearms, 6/7 oars and hands.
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
                Color breeches=Stain(0x514432,.8f), leather=Shade(Leather,.7f);
                // Pelvis and knees stay braced on the thwart throughout the stroke.
                Ball(new V(0,.389f,-.555f),new V(.229f,.142f,.183f),breeches,16);
                for(int s=-1;s<=1;s+=2)
                {
                    V knee=new V(s*.22f,.47f,-.144f);
                    Rod(new V(s*.127f,.391f,-.552f),knee,.127f,breeches,12,.091f);
                    Ball(knee,new V(.092f,.091f,.098f),breeches);
                    Rod(knee,new V(s*.211f,.183f,.104f),.085f,breeches,9,.061f);
                    Ball(new V(s*.213f,.151f,.15f),new V(.081f,.072f,.145f),leather);
                    for(int i=0;i<3;i++)
                    {
                        V p=new V(s*.215f,.215f+.027f*i,.075f-.026f*i);
                        Rod(p,p+new V(0,.015f,-.015f),.079f,leather,9);
                    }
                }
                link=1;
                Tunic();
                Mantle();
                Head();
                Hair();
                link=0;
            }

            // The undyed tunic gathers at a wide belt against the lumbar spine.
            void Tunic()
            {
                V Coat(float a,float v)
                {
                    float x=Sin(a), z=Cos(a);
                    float w=.218f+.052f*SmoothStep(0,1,(v-.41f)*2.6f)-.175f*Pow(v,9);
                    float r=.159f+.047f*Pow(1-v,4)-.065f*Pow(v,10);
                    float crease=.011f*Sin(37*v+4*x+2*Sin(4*a))+.008f*Cos(7*a-4*v);
                    return new V(x*(w+crease),.299f+.654f*v,-.576f+.142f*SmoothStep(0,1,v)+z*(r+crease));
                }
                Grid(40,26,(u,v)=>{
                    float a=u*2*PI;
                    Vertex(Coat(a,v),u*1.36f,v*.7f,Shade(Wool,.73f+.30f*Noise(u*53,v*15)));
                });
                V Shawl(float a,float t)
                {
                    float bottom=.739f+.048f*Sin(a+.94f)+.049f*Cos(3*a)+.013f*Cos(19*a);
                    float v=Lerp(bottom,.992f,t);
                    float breadth=.046f+.017f*Cos(11*a+6*t)+.014f*Cos(3*a);
                    return Coat(a,v)+new V(Sin(a)*(breadth+.021f*(1-t)),.014f,
                        Cos(a)*(.041f+.012f*Sin(12*a+6*t)));
                }
                Grid(66,16,(u,v)=>{
                    float a=u*2*PI;
                    float sun=.59f+.38f*Noise(u*31,v*5)+.15f*Sin(32*a+v);
                    Vertex(Shawl(a,v),u*1.68f,v*.28f,Shade(Russet,sun*SmoothStep(1,.68f,v)));
                });
                Sweep(t=>Shawl(t*2*PI,0),108,.006f,Shade(Leather,1.27f));
                // A broad cross belt gathers the front panels under a tarnished clasp.
                V Belt(float u,float v)
                {
                    float a=Lerp(-1.04f,1.26f,u);
                    float h=.862f-.51f*u+v*.074f;
                    V p=Coat(a,h);
                    p.z+=.065f*(1-SmoothStep(0,1,(u-.33f)*2.1f))+.018f;
                    return p;
                }
                Grid(29,4,(u,v)=>Vertex(Belt(u,v),u*.73f,v*.06f,Shade(Leather,v==0 || v==1?1.38f:.84f)));
                V pin=Belt(.156f,.5f)+.01f*Z;
                Sweep(t=>pin+.038f*(X*Cos(t*2*PI)+Y*Sin(t*2*PI)),20,.006f,Stain(0x947551,.6f));
                Rod(pin-.036f*X,pin+.034f*X,.0055f,Iron);
                V Waist(float a,float v)
                {
                    float h=.505f+.071f*v+.011f*Sin(a*2-.2f);
                    return new V(.239f*Sin(a),h,-.536f+.187f*Cos(a));
                }
                Grid(46,6,(u,v)=>Vertex(Waist(2*PI*u,v),1.47f*u,v*.069f,
                    Shade(Leather,v==0 || v==1?1.48f:.78f+.17f*Sin(17*u))));
                // A forged rectangular slide and belt tongue on the exposed right hip.
                Color brass=Stain(0xab8851,.6f);
                V Buckle(float u,float v)=>Waist(2.21f+.16f*u,v)+new V(.008f,0,-.009f);
                for(int j=0;j<=1;j++)
                {
                    Rod(Buckle(j,0),Buckle(j,1),.006f,brass);
                    Rod(Buckle(0,j),Buckle(1,j),.006f,brass);
                }
                Rod(Buckle(.5f,0),Buckle(.5f,.68f),.004f,brass);
                V pouch=new V(.118f,.431f,-.728f);
                Ball(pouch,new V(.089f,.079f,.053f),Shade(Leather,.87f),20);
                V Flap(float u,float v)=>pouch+new V(.079f*(2*u-1),.093f-.112f*v+.018f*Abs(2*u-1),
                    -.035f-.028f*Sin(PI*v*.74f)+.012f*(2*u-1));
                Grid(14,7,(u,v)=>Vertex(Flap(u,v),.16f*u,.11f*v,Shade(Leather,1.15f)));
                Sweep(t=>Flap(t,1),12,.004f,Stay);
                Rod(Flap(.5f,.84f),Flap(.5f,.84f)-Z*.009f,.01f,brass,10);
                Grid(26,5,(u,v)=>{
                    float a=1.48f+1.09f*u;
                    float t=.87f-.528f*u+.062f*v;
                    V p=Coat(a,t)+new V(.022f*Sin(a),0,.03f*Cos(a));
                    Vertex(p,u*.46f,v*.052f,Shade(Leather,v==0 || v==1?1.48f:.9f));
                });
            }

            // Wool gathered over the right shoulder, pulled across the spine by the
            // weight of the loose end. The two selvages hang at different lengths.
            void Mantle()
            {
                V Fold(float u,float v,out float shade)
                {
                    float x=2*u-1, hem=Pow(1-v,3), upper=SmoothStep(0,1,(v-.2f)*1.26f);
                    float w=.155f+.133f*upper;
                    float center=-.294f+.313f*SmoothStep(0,1,v);
                    float a=x*1.23f+.052f*Sin(4*v+x);
                    float gather=14*u-3*v+1.25f*Sin(4*v+.73f*x);
                    float ripple=Sin(gather)+.30f*Sin(gather*2+.7f);
                    float tuck=Exp(-Pow(14*(v-.833f-.103f*x+.034f*x*x),2));
                    float bias=v-.176f*x-.058f*Sin(u*PI+.74f);
                    float roll1=Exp(-Pow((bias-.694f)*18,2))-.72f*Exp(-Pow((bias-.631f)*23,2));
                    float roll2=Exp(-Pow((bias-.52f-.084f*x)*19,2))-.78f*Exp(-Pow((bias-.46f-.084f*x)*19,2));
                    float ridges=roll1+.76f*roll2;
                    float crease=.018f*ripple+.0041f*Sin(42*u-5*v)+.03f*tuck+.032f*ridges;
                    float px=center+(w+crease)*Sin(a);
                    float py=Lerp(.215f+.043f*x+.012f*Sin(18*u),.944f-.053f*x*x+.016f*x,v);
                    float pz=-.444f-.294f*(1-upper)-.144f*hem-Cos(a)*(.222f+crease-.077f*Pow(v,6));
                    // Keep the outer face clear of the leather belt when the spine bends.
                    float back=-.576f+.142f*SmoothStep(0,1,v)-.224f*Sqrt(Max(0,1-px*px/.08f));
                    pz=Min(pz,back-.013f-crease);
                    // Turn the upper edge inward over the shoulder and under the collar.
                    // This closes the neckline when the player looks down from above.
                    float roll=SmoothStep(0,1,(v-.921f)/.079f);
                    px*=1-.19f*roll;
                    py+=.027f*Sin(PI*roll);
                    pz=Lerp(pz,-.436f-.083f*Cos(a),roll);
                    shade=(.771f+.135f*ripple+.132f*tuck+.203f*Noise(27*u,14*v)+.28f*ridges)*(1-.42f*hem);
                    return new V(px,py,pz);
                }
                Grid(60,52,(u,v)=>{
                    V p=Fold(u,v,out float shade);
                    Vertex(p,.59f*u,.92f*v,Shade(Russet,shade));
                });
                // A bound diagonal edge breaks up the main drape at the shoulder.
                V Welt(float u,float offset)
                {
                    float h=.693f+.176f*(2*u-1)+.058f*Sin(u*PI+.74f)+offset;
                    return Fold(u,h,out _)-.006f*Z;
                }
                Sweep(t=>Welt(t,.002f),62,.0053f,Shade(Russet,1.14f));
                for(int j=0;j<20;j++)
                    Sweep(t=>Welt(.028f+.047f*j+.024f*t,.013f),3,.0017f,Shade(Flax,.63f),4);
                for(int edge=0;edge<2;edge++)
                {
                    Sweep(t=>Fold(edge,t,out _),70,.006f,Shade(Russet,.58f));
                    for(int j=0;j<36;j++)
                    {
                        float at=.016f+.025f*j;
                        V p=Fold(edge,at,out _);
                        float wear=Noise(12.6f,j*.76f);
                        Rod(p,p+new V(.011f*Sin(j),-.01f-.041f*wear,-.009f*wear),
                            .003f,Shade(Russet,1.35f),4,.0007f);
                    }
                }
                // A slip of darker woven cloth patched into the lower diagonal.
                V Patch(float u,float v)=>Fold(.61f+.246f*u+.023f*v,.357f+.149f*v-.038f*u,out _)-.006f*Z;
                Grid(12,12,(u,v)=>Vertex(Patch(u,v),.15f*u,.17f*v,Shade(Russet,.72f+.19f*u)));
                for(int side=0;side<=1;side++)
                for(int i=0;i<8;i++)
                {
                    float start=i*.125f;
                    Sweep(t=>Patch(start+.066f*t,side)-.003f*Z,3,.0017f,Flax,4);
                    Sweep(t=>Patch(side,start+.069f*t)-.003f*Z,3,.0017f,Flax,4);
                }
                Grid(56,19,(u,v)=>{
                    float a=2*PI*u, x=Sin(a), z=Cos(a);
                    float rear=Max(0,-z), t=Pow(1-v,2);
                    float fold=Sin(12*v+.84f*Sin(3*a)+x*2.1f);
                    float depth=.145f+.142f*t+.022f*fold+.153f*rear*t;
                    float y=.838f+.131f*v-.017f*rear-.099f*rear*t+.051f*x*t;
                    V p=new V(x*(.127f+.177f*t+.016f*fold),y,-.424f+z*depth);
                    Vertex(p,1.31f*u,.26f*v,Shade(Russet,.8f+.175f*fold+.087f*Noise(31*u,6*v)));
                });
            }

            // Each station stores the half-width, depth and longitudinal centre of
            // the skull. Paired cheek ridges and recessed eye sockets sit on that form.
            void Head()
            {
                var profile=new[]{
                    new V(.026f,.038f,-.309f),new V(.054f,.059f,-.325f),new V(.073f,.076f,-.339f),
                    new V(.08f,.088f,-.35f),new V(.081f,.094f,-.358f),new V(.084f,.097f,-.361f),
                    new V(.086f,.102f,-.361f),new V(.085f,.096f,-.363f),new V(.085f,.104f,-.364f),
                    new V(.083f,.103f,-.365f),new V(.081f,.099f,-.368f),new V(.067f,.088f,-.37f),
                    new V(.051f,.071f,-.37f),new V(.002f,.007f,-.37f)};
                V Face(float a,float step)
                {
                    int k=Clamp(FloorToInt(step),0,profile.Length-2);
                    V p=V.Lerp(profile[k],profile[k+1],step-k);
                    float x=Sin(a), z=Cos(a);
                    float cheek=Exp(-Pow((Abs(x)-.52f)*4.5f,2))*Max(0,z);
                    float socket=Exp(-Pow((step-7)*1.8f,2));
                    float plane=.008f*Exp(-Pow(step-5.8f,2))-.004f*socket;
                    return new V(p.x*x,.94f+.018f*step,p.z+p.y*z+cheek*plane);
                }
                Rod(new V(0,.881f,-.434f),new V(0,1.04f,-.369f),.083f,Shade(Skin,.65f),18,.071f);
                Grid(54,39,(u,v)=>{
                    float step=13*v, a=u*2*PI;
                    float shadow=.92f-.16f*Exp(-Pow((step-7)*1.6f,2))-.24f*SmoothStep(0,1,(step-8)/3);
                    Vertex(Face(a,step),.59f*u,.28f*v,Shade(Skin,shadow*(.9f+.15f*Noise(u*29,v*18))));
                });
                Color shadowHair=Shade(Chestnut,.61f), brindle=Shade(Chestnut,.92f);
                for(int side=-1;side<=1;side+=2)
                {
                    Ball(Face(side*1.54f,6.55f),new V(.015f,.032f,.015f),Shade(Skin,.72f));
                    // Upper and lower lids meet at both corners, under the brow ridge.
                    Sweep(t=>Face(side*(.152f+.53f*t),7.85f+.183f*Sin(PI*t))+.002f*Z,
                        8,.006f,shadowHair,6,.002f);
                    Sweep(t=>Face(side*(.197f+.359f*t),7.014f+.09f*t)+Z*.0035f,8,.0031f,shadowHair,6,.001f);
                    Sweep(t=>Face(side*(.197f+.359f*t),6.99f-.21f*Sin(PI*t))+.004f*Z,
                        9,.003f,Shade(Skin,.8f),6,.001f);
                    Ball(Face(side*.36f,7.02f)+.005f*Z,new V(.004f,.004f,.003f),shadowHair);
                    Ball(Face(.13f*side,4.67f)+.009f*Z,new V(.009f,.007f,.012f),Shade(Skin,.84f));
                }
                Grid(16,12,(u,v)=>{
                    float x=2*u-1;
                    V p=Face(x*(.13f+.11f*(1-v)),4.55f+3.47f*v);
                    p.z+=(1-x*x)*(.033f-.032f*v+.007f*Sin(v*PI));
                    p.y+=.004f*x*x;
                    Vertex(p,u*.04f,v*.065f,Shade(Skin,.81f+.19f*v));
                });
                // Model the beard as a broken edge descending from each sideburn.
                V Beard(float a,float v)
                {
                    float edge=3.46f+3.76f*Pow(Abs(Sin(a)),3)+.17f*Sin(17*a);
                    float t=Sin(v*1.54f);
                    V p=Face(a,edge*(1-t));
                    p.z+=Cos(a)*(.011f+.016f*t);
                    p.x+=Sin(a)*(.009f+.041f*t*t);
                    p.y-=(.042f+.013f*Sin(16*a)+.005f*Cos(39*a))*v*v;
                    return p;
                }
                Grid(42,12,(u,v)=>{
                    float a=(u-.5f)*3.21f;
                    Vertex(Beard(a,v),u*.31f,v*.16f,Shade(brindle,.72f+.39f*Noise(31*u,v*5)));
                });
                for(int j=0;j<45;j++)
                {
                    float a=(j-22)*.071f;
                    Color dye=Shade(Chestnut,j%6==0?1.39f:.81f+.33f*Sin(37*j));
                    Sweep(t=>Beard(a+.033f*Sin(7*t+3*a),t)+.002f*Z,8,.006f,dye,5,.0009f);
                }
                for(int side=-1;side<=1;side+=2)
                    Sweep(t=>Face(side*t*.61f,4.15f-t*.72f)+Z*.014f,9,.008f,brindle,8,.003f);
                Sweep(t=>Face(t*.49f-.245f,3.52f+.043f*Sin(PI*t))+.017f*Z,10,.0027f,Shade(Skin,.54f));
            }

            void Hair()
            {
                // Rain groups the hair in tapered locks. The crest follows the skull
                // and the free ends turn under gravity, with a broken parting above the brow.
                Ball(new V(0,1.103f,-.384f),new V(.096f,.085f,.113f),Shade(Chestnut,.75f),24);
                Ball(new V(0,1.044f,-.428f),new V(.093f,.101f,.079f),Shade(Chestnut,.69f),20);
                V Lock(float a,float v,float layer)
                {
                    float side=Sin(a), front=SmoothStep(0,1,(Cos(a)-.31f)*1.86f);
                    float arc=Min(1,v*1.62f), tail=1-arc;
                    float free=Max(0,(v-.56f)/.44f);
                    float q=a+.121f*Sin(11*v+4*a)+.086f*Sin(18*v-9*a)+.4f*front*side*v;
                    float wind=.013f*Sin(7*a+8*v)+.006f*Cos(9*a-13*v);
                    float radius=Sin(arc*PI*.5f)*(.102f+.012f*layer+wind+.008f*free);
                    float fall=.141f+.029f*Sin(6*a)+.019f*Cos(13*a)+.009f*layer;
                    float y=1.176f+.009f*layer-(1-Cos(arc*1.48f))*(.103f-.039f*front);
                    y+=.008f*Sin(a*7+v*6)-free*fall*(1-.81f*front);
                    return new V(-.028f*tail+Sin(q)*radius,y,
                        -.376f+Cos(q)*radius*1.12f-.049f*free*(1-front)+.021f*front);
                }
                for(int j=0;j<44;j++)
                {
                    float a=j*2.39996f, layer=(j%5)*.25f;
                    Color dye=Shade(Chestnut,.9f+.27f*Sin(12.7f*j)+.15f*layer);
                    Sweep(v=>Lock(a,v,layer),17,.017f,dye,7,.0014f);
                    for(int l=0;l<2;l++)
                    {
                        float q=a+.043f*(l*2-1);
                        Sweep(v=>Lock(q,v,layer+1.29f),19,.0029f,
                            Shade(dye,l==0?1.32f:.81f),4,.0006f);
                    }
                }
            }

            // Arm links and oars are modelled with +Z along their length.
            void Sleeve(bool upper)
            {
                Color dye=upper?Stain(0x615944,.8f):Stain(0x695f4c,.8f);
                Grid(22,26,(u,v)=>{
                    float a=u*PI*2;
                    float h=(upper?.397f:.344f)*v-(upper?.045f:.033f);
                    float crease=Sin(22*v+2*Cos(a))+.46f*Sin(51*v+3*a);
                    float r=upper?Lerp(.095f,.078f,v):Lerp(.081f,.049f,v);
                    r+=.009f*crease+.005f*Cos(6*a+v*4);
                    Vertex(new V(r*Cos(a),r*Sin(a),h),u*.53f,v*.37f,Shade(dye,.86f+.19f*crease));
                });
                if(upper)
                {
                    Ball(V.zero,new V(.103f,.104f,.106f),Russet,16);
                    Ball(Z*.322f,new V(.079f,.079f,.083f),dye);
                    V Capelet(float a,float v)
                    {
                        float r=.108f+.008f*Sin(6*a-2*v)+.004f*Sin(17*a);
                        float h=Lerp(-.015f,.13f+.021f*Cos(a)+.007f*Cos(9*a),v);
                        return new V(Cos(a)*r,Sin(a)*r,h);
                    }
                    Grid(36,10,(u,v)=>Vertex(Capelet(2*PI*u,v),.67f*u,.15f*v,
                        Shade(Russet,.66f+.36f*Noise(17*u,5*v))));
                    Sweep(t=>Capelet(2*PI*t,1),45,.005f,Shade(Russet,1.19f));
                    for(int i=0;i<17;i++)
                    {
                        V p=Capelet(i*2.4f,1);
                        Rod(p,p+Z*(.004f+.028f*Noise(i,1)),.0025f,Shade(Russet,.78f),4,.001f);
                    }
                }
                else
                {
                    Rod(.166f*Z,.308f*Z,.078f,Leather,16,.053f);
                    for(int i=0;i<2;i++)
                    {
                        float h=.172f+.092f*i, r=.081f-.014f*i;
                        Rod(h*Z,(h+.019f)*Z,r,Shade(Leather,1.31f),16,r-.003f);
                        Rod(h*Z,(h+.004f)*Z,r+.002f,Stay,16);
                    }
                    Sweep(t=>new V(Sin(11*t),Cos(11*t),0)*(.077f-.017f*t)+Z*(.195f+.082f*t),
                        31,.004f,Stay);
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
                    Ball(grip+.022f*Y,new V(.048f,.033f,.053f),Leather,14);
                    float palm=side==0?1:-1;
                    for(int f=0;f<4;f++)
                        Sweep(t=>grip+new V(.038f*Cos(t*PI*1.56f)*palm,.037f*Sin(t*PI*1.56f),f*.021f-.032f),
                            11,.013f,Shade(Leather,1.35f),6,.009f);
                    Sweep(t=>grip+new V(.038f*palm*Cos(t*2.1f),.024f-.059f*t,-.03f-.016f*Sin(PI*t)),
                        6,.018f,Shade(Leather,1.28f),7,.013f);
                }
            }
        }
    }
}
