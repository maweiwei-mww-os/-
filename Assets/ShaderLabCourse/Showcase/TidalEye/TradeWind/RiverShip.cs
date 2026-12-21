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
        static readonly Color Oak = Stain(0x926c4e), Tar = Stain(0x302923), Rail = Stain(0x564338),
            Iron = Stain(0x5b4d42,.6f), Hemp = Stain(0xa58e6e,.4f), Stay = Stain(0x6c5745,.4f),
            Wool = Stain(0x605348,.8f), Skin = Stain(0xae8065,.2f), Hair = Stain(0x392f29,.4f);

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
                float rail=.402f+crown*(.245f+.061f*t)+.004f*Sin(17*t+side);
                return new V(width*side,Lerp(-.341f+.14f*crown,rail,level),
                    t*(3.094f-.38f*q*(1-level)*(1-level)));
            }

            public void Hull()
            {
                int[] plank={0x332e28,0x473a30,0x554638,0x604c3b,0x594638,0x6e5845,0x69523c};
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
                            float scrape=(v==0?.5f:v==1?-.33f:0);
                            float wear=.65f+.49f*grain+scrape+.087f*Sin(77*t+v+k);
                            Color stain=Stain(plank[k]);
                            if(k==5 && t>-.71f && t<-.31f && side==1)stain=Stain(0xa37d55);
                            V p=Frame(side,t,level,.018f*(1-v));
                            wear*=.52f+.48f*SmoothStep(0,1,(p.y+.04f*grain)*6);
                            Vertex(p,6.32f*u,v*.135f+k*.21f,Shade(stain,wear));
                        },side>0);
                        Grid(56,1,(u,v)=>Vertex(Frame(side,2*u-1,k/7f,.018f*v),6.32f*u,.018f*v,Tar),side>0);
                    }
                    Grid(56,8,(u,v)=>Vertex(Frame(side,2*u-1,.42f+.58f*v,-.026f),u*6.32f,v*.48f,
                        Shade(Oak,.22f+.62f*v)),side<0);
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
                    V Crest(float v)=>tip+v*Y*(s==1?.19f:.213f)+s*Z*(.065f*v);
                    Sweep(Crest,8,.065f,Rail,8,.055f,true);
                    Rod(Crest(.96f),Crest(1),.057f,Shade(Oak,.85f),8,.052f);
                    for(int i=0;i<2;i++)
                    {
                        float start=i*.34f+.053f;
                        Sweep(u=>Crest(start+u*.17f)+.065f*(Cos(6*PI*u)*X+Sin(6*PI*u)*Z),
                            38,.008f,i==0?Stay:Hemp,5);
                    }
                    V cleat=Crest(.32f);
                    Sweep(t=>cleat+s*.063f*Z-.045f*t*X-.62f*t*Y+.023f*Sin(t*8)*X
                        -s*t*Z*.031f,14,.008f,Stay,6,.004f);
                }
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
                Grid(36,38,(u,v)=>{
                    float x=2*u-1,z=2*v-1;
                    float crease=Sin(9*x+2*Sin(z*3)+z)+.31f*Sin(14*z+9*x);
                    float y=.631f-.061f*z-.075f*x*x-.194f*Pow(Abs(x),7)
                        -.142f*Pow(Abs(z),5)+.013f*crease+.019f*Noise(4*x,4*z);
                    float light=.88f+.085f*crease+.08f*Noise(19*x,15*z);
                    if(u==0 || u==1 || v==0 || v==1)light*=.61f;
                    Vertex(new V((.37f+.073f*z)*x+.02f*Sin(6*z),y,-1.899f+.341f*z+.067f*x),
                        u*.87f,v*.74f,Shade(Stain(0x89816b,.8f),light));
                },true);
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
                Color breeches=Stain(0x493e32,.8f), leather=Stain(0x423228,.8f);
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
                // Folds on a damp wool mantle run across the back in hanging arcs.
                V Drape(float a,float v)
                {
                    float x=Sin(a),z=Cos(a);
                    float rise=SmoothStep(0,1,v);
                    float heavy=Pow(1-v,3);
                    float drape=3.5f*x*x*Max(0,-z)+1.6f*x;
                    float ripple=Sin(25*v-drape+Sin(a*3))+.31f*Sin(48*v-2*drape+5*x);
                    float seam=Cos(11*a+4*v+.42f*ripple);
                    float fold=.013f*ripple+.011f*seam;
                    float w=.221f-.038f*Sin(PI*v)+.073f*SmoothStep(0,1,v*1.4f)
                        -.179f*Pow(v,8)+.072f*heavy+fold;
                    float depth=.183f+.054f*heavy-.065f*Pow(v,8)+fold;
                    float h=.304f+.651f*v+(.013f*Sin(7*a)+.019f*x)*heavy;
                    return new V(w*x,h,-.575f+.157f*rise+depth*z-.124f*heavy*Max(0,-z));
                }
                Grid(54,47,(u,v)=>{
                    float a=PI*2*u;
                    float wear=.76f+.18f*Noise(18*u,22*v)+.083f*Sin(42*v+3*Sin(a*3))+.09f*v;
                    float edge=SmoothStep(0,1,v*9);
                    Vertex(Drape(a,v),u*1.45f,v*.77f,Shade(Wool,wear*(.66f+.34f*edge)));
                });
                // A second torn capelet and folded hood bridge the shoulders.
                Color russet=Stain(0x764637,.8f);
                Grid(54,17,(u,v)=>{
                    float a=u*2*PI;
                    float hem=.604f+.091f*Sin(a)+.045f*Cos(a*3)+.02f*Sin(a*17);
                    float h=Lerp(hem,.992f,v);
                    V p=Drape(a,h);
                    p.x*=1.19f+.029f*Sin(7*a);
                    p.z+=.037f*Cos(a)+.012f*Sin(18*a+6*v);
                    p.y+=.011f*Sin(11*a)+.012f;
                    Vertex(p,u*1.49f,v*.282f,Shade(russet,.72f+.18f*Noise(v*5,u*48)+.16f*v));
                });
                for(int i=0;i<3;i++)
                {
                    float j=i;
                    Sweep(t=>{
                        float a=PI*(.49f+1.02f*t);
                        return new V(.215f*Sin(a),.926f-.034f*j+.192f*Cos(a),-.445f+(.221f+.018f*j)*Cos(a));
                    },24,.047f,Shade(Wool,1.14f-.1f*i),8);
                }
                Grid(32,20,(u,v)=>{
                    float x=2*u-1, taper=1-x*x;
                    float rim=Sin(x*8+v*10);
                    V p=new V(.21f*x,.957f-(.109f+.11f*taper)*(1-v)+.018f*rim,
                        -.485f-taper*(.22f+.043f*Sin(v*PI)+.021f*rim)+.132f*v*v);
                    Vertex(p,u*.44f,v*.22f,Shade(Wool,.91f+.121f*rim));
                },true);
                Rod(new V(0,.882f,-.434f),new V(0,1.079f,-.36f),.095f,Wool,12,.081f);
                Head();
                link=0;
            }

            void Head()
            {
                V face=new V(0,1.076f,-.369f);
                Ball(face,new V(.105f,.143f,.111f),Skin,22);
                // Cheeks, brow, eyes and bridge of the nose stay subdued in shadow.
                for(int s=-1;s<=1;s+=2)
                {
                    Ball(face+new V(.096f*s,-.012f,-.013f),new V(.024f,.041f,.02f),Skin);
                    Ball(face+new V(.05f*s,-.034f,.073f),new V(.038f,.036f,.029f),Skin);
                    Ball(face+new V(.039f*s,.001f,.104f),new V(.021f,.006f,.005f),Shade(Hair,.61f));
                    Sweep(t=>face+new V(s*(.019f+.052f*t),.017f+.007f*Sin(t*PI),.111f-.028f*t),
                        7,.008f,Hair,5,.004f);
                }
                Rod(face+new V(0,.01f,.1f),face+new V(0,-.042f,.134f),.011f,Skin,8,.015f);
                Ball(face+new V(0,-.096f,.053f),new V(.081f,.078f,.072f),Hair,16);
                Ball(face+new V(0,-.064f,.125f),new V(.026f,.007f,.004f),Shade(Skin,.49f));
                // Locks clump under rain, tapering to fine irregular ends at the nape.
                V Lock(float a,float u,float layer)
                {
                    float q=a+.166f*Sin(9*u+2*a)+.22f*Sin(a*2)*u;
                    float length=.205f+.056f*Sin(a*7)+layer*.027f;
                    float front=SmoothStep(0,1,(Cos(a)-.16f)*1.7f);
                    float root=Sin(Min(1,u*2.09f)*PI*.5f);
                    float w=root*(.117f+.014f*layer+.015f*Sin(a*11+8*u)+.017f*u*u);
                    float h=.146f-.073f*(1-Cos(Min(1,2*u)*PI*.5f))
                        -.015f*Sin(a*17+4*u)-length*Max(0,(u-.38f)/.62f)*(1-.88f*front);
                    return face+new V(Sin(q)*w,h,Cos(q)*w-.042f-.046f*u*u+.055f*front);
                }
                Ball(face+new V(0,.04f,-.045f),new V(.122f,.123f,.125f),Hair,18);
                for(int i=0;i<58;i++)
                {
                    float a=i*2.39996f,layer=(i%5)*.25f;
                    Color tint=Shade(Hair,.87f+.42f*Sin(17.04f*i)+.19f*layer);
                    Sweep(t=>Lock(a,t,layer),13,.021f,tint,5,.002f);
                    if(i%3==0)
                        Sweep(t=>Lock(a+.09f,t,layer+.67f),14,.004f,Shade(tint,1.36f),4,.001f);
                }
            }

            // Arm links and oars are modelled with +Z along their length.
            void Sleeve(bool upper)
            {
                Color dye=upper?Stain(0x574c40,.8f):Stain(0x756754,.8f);
                Grid(14,19,(u,v)=>{
                    float a=u*PI*2;
                    float h=(upper?.397f:.344f)*v-(upper?.045f:.033f);
                    float crease=Sin(27*v+2*Cos(a))+.46f*Sin(51*v+3*a);
                    float r=upper?Lerp(.095f,.078f,v):Lerp(.081f,.049f,v);
                    r+=.007f*crease+.005f*Cos(6*a+v*4);
                    Vertex(new V(r*Cos(a),r*Sin(a),h),u*.53f,v*.37f,Shade(dye,.89f+.124f*crease));
                });
                if(upper)
                {
                    Ball(V.zero,new V(.103f,.104f,.106f),Stain(0x6d4337,.8f));
                    Ball(Z*.322f,new V(.079f,.079f,.083f),dye);
                    Rod(Z*.21f,Z*.24f,.097f,Stain(0x483c34,.8f),12,.092f);
                }
                else
                {
                    Rod(.21f*Z,.298f*Z,.068f,Stain(0x48362b,.8f),10,.052f);
                    for(int i=0;i<3;i++)
                        Rod((.212f+.028f*i)*Z,(.221f+.028f*i)*Z,.071f-.005f*i,Stay,10);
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
                    Ball(grip+.013f*Y,new V(.053f,.043f,.064f),Shade(Skin,.92f),12);
                    float palm=side==0?1:-1;
                    for(int f=0;f<4;f++)
                        Sweep(t=>grip+new V(.033f*Cos(t*PI)*palm,.035f*Sin(t*PI),f*.019f-.029f),
                            6,.011f,Skin,5,.009f);
                    Rod(grip+.023f*Y-.033f*Z,grip-.024f*Y-.046f*Z,.018f,Shade(Skin,.94f),7,.013f);
                }
            }
        }
    }
}
