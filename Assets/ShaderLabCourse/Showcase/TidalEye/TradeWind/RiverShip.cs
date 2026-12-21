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
        static readonly Color Oak = Stain(0x815133), Tar = Stain(0x322721), Rail = Stain(0x472f24),
            Bronze = Stain(0xbf9251,.6f), Iron = Stain(0x504941,.6f),
            Hemp = Stain(0x978064,.4f), Stay = Stain(0x453a30,.4f);

        static Color Stain(int rgb, float material = 1) =>
            new Color((rgb >> 16) / 255f, ((rgb >> 8) & 255) / 255f, (rgb & 255) / 255f, material);

        static Color Shade(Color c, float light) => new Color(c.r*light, c.g*light, c.b*light, c.a);

        public static Mesh Build()
        {
            var builder = new Builder();
            builder.Hull();
            builder.Interior();
            builder.Rig();
            return builder.Finish();
        }

        sealed class Builder
        {
            readonly List<V> points = new List<V>();
            readonly List<Vector2> uv = new List<Vector2>();
            readonly List<Color32> colors = new List<Color32>();
            readonly List<int> faces = new List<int>();

            public Mesh Finish()
            {
                var mesh = new Mesh { name = "High River / Swallow", hideFlags = HideFlags.HideAndDontSave,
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
                uv.Add(new Vector2(u, v));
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

            void Line(V a,V b,float sag,float r,Color c) =>
                Sweep(t=>V.Lerp(a,b,t)-4*t*(1-t)*sag*Y,8,r,c,5);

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

            static V Frame(int side,float t,float level,float lip=0)
            {
                float q=t*t, crown=q*q;
                float beam=(1.066f*(1-q)*(1-.085f*t)+.022f);
                float width=beam*Sin((.018f+.982f*level)*1.52f)+lip;
                float rail=.626f+crown*(.55f+.125f*t);
                return new V(width*side,Lerp(-.425f+.185f*crown,rail,level),
                    t*(3.86f-.56f*q*(1-level)*(1-level)));
            }

            public void Hull()
            {
                int[] plank={0x2a2520,0x38302a,0x4e362a,0x5c3a28,0x794e33,0x895739,0x71462c,0x273d38};
                for(int s=-1;s<=1;s+=2)
                {
                    int side=s;
                    for(int k=0;k<8;k++)
                    {
                        // Each strake overhangs the previous one at its lower edge.
                        Grid(54,2,(u,v)=>{
                            float t=2*u-1, level=(k+v)/8;
                            float wear=.86f+.14f*v+.025f*Sin(34*t+8*k);
                            Vertex(Frame(side,t,level,.024f*(1-v)),8*u,.15f*v,
                                Shade(Stain(plank[k]),wear));
                        },side>0);
                        Grid(54,1,(u,v)=>Vertex(Frame(side,2*u-1,k/8f,.024f*v),8*u,.024f*v,Tar),side>0);
                    }
                    Grid(54,6,(u,v)=>Vertex(Frame(side,2*u-1,.4f+.6f*v,-.026f),u*8,v*.64f,
                        Shade(Oak,.36f+.49f*v)),side<0);
                    Sweep(u=>Frame(side,2*u-1,1),54,.059f,Rail,9);
                    Sweep(u=>Frame(side,2*u-1,.883f,.029f),54,.013f,Bronze);
                    Sweep(u=>Frame(side,2*u-1,1,.055f),54,.008f,Bronze);
                    for(int i=-11;i<=11;i++)
                    {
                        float t=i/12f;
                        Sweep(v=>Frame(side,t,.445f+.55f*v,-.029f),6,.035f,Rail);
                        for(int j=4;j<=7;j++)
                        {
                            V pin=Frame(side,t,(j+.18f)/8,.018f);
                            Rod(pin-.006f*side*X,pin+.012f*side*X,.012f,j==7?Bronze:Iron);
                        }
                    }
                    // Leaf-shaped chasing in the painted sheer strake by the two ends.
                    for(int end=-1;end<=1;end+=2)
                    for(int i=0;i<4;i++)
                    for(int arc=-1;arc<=1;arc+=2)
                        Sweep(u=>Frame(side,end*(.56f+.105f*(i+u)),.935f+arc*.03f*Sin(PI*u),
                            .024f-.006f*arc*Sin(PI*u)),10,.007f,Bronze,5);
                }
                Grid(54,1,(u,v)=>Vertex(V.Lerp(Frame(-1,2*u-1,0),Frame(1,2*u-1,0),v),u*8,v*.07f,Tar));
                for(int s=-1;s<=1;s+=2)
                {
                    V Post(float t) => Frame(0,s,t);
                    Sweep(Post,16,.085f,Rail,10,.11f,true);
                    V tip=Post(1);
                    V Crest(float t) => tip+s*Z*(.31f*t-.19f*t*t*t)+Y*((s==1?.68f:.45f)*t);
                    Sweep(Crest,16,.11f,Oak,10,.039f,true);
                    Sweep(t=>Crest(.76f+.24f*t),6,.065f,Bronze,10,.042f,true);
                    for(int i=0;i<3;i++) Rod(Crest(.13f+.07f*i),Crest(.16f+.07f*i),.107f-.004f*i,Bronze,10);
                    Sweep(t=>Post(t)+s*Z*(.085f+.022f*t),12,.018f,Bronze);
                }
            }

            public void Interior()
            {
                // Recessed lining keeps daylight out of the caulk seams and lazarettes.
                Grid(56,1,(u,v)=>{
                    V p=Frame(1,2*u-1,.536f);
                    p.x*=2*v-1;
                    Vertex(p,u*7.7f,v*1.6f,Tar);
                });
                for(int k=0;k<11;k++)
                {
                    Grid(40,1,(u,v)=>{
                        float t=1.84f*u-.92f, offset=(k+.025f+v*.95f)/5.5f-1;
                        V p=Frame(1,t,.56f,-.035f);
                        p.x*=offset;
                        Vertex(p,u*7.3f,v*.14f,Shade(Oak,.725f+.065f*Sin(k*5f)));
                    });
                }
                for(int i=-3;i<=3;i++)
                {
                    V p=Frame(1,i*.215f,.84f);
                    Board(new V(0,p.y,p.z), X*(2*p.x-.065f), Z*.24f, Y*.064f,Shade(Oak,1.12f));
                    for(int s=-1;s<=1;s+=2)
                    {
                        V foot=new V((p.x-.175f)*s,p.y,p.z);
                        Rod(foot,foot-.32f*Y,.043f,Rail);
                        Rod(foot,foot+.037f*Y,.023f,Bronze);
                    }
                }
                // Spare rope and a pair of bundled sweeps.
                for(int k=0;k<6;k++)
                    Sweep(t=>new V(-.28f+(.14f+.011f*k)*Sin(t*PI*2),.232f+.007f*k,
                        -2.13f+(.21f+.009f*k)*Cos(t*PI*2)),24,.012f,Hemp);
                for(int s=-1;s<=1;s+=2)
                {
                    V grip=new V(.485f*s,.541f,1.4f);
                    Rod(grip,grip-2.46f*Z,.036f,Oak,8,.028f);
                    Board(grip-2.68f*Z,.59f*Z,.119f*X,.039f*Y,Oak);
                    Rod(grip,grip-.27f*Z,.028f,Rail);
                }
                // Outboard steering oar, offset to starboard.
                V heel=new V(.57f,-.31f,-3.47f), shaft=new V(.115f,.9f,.42f).normalized;
                Board(heel+.23f*shaft,.82f*shaft,.285f*V.Cross(X,shaft),.055f*X,Rail);
                Rod(heel,heel+1.36f*shaft,.07f,Oak,9,.044f);
                Rod(heel+1.3f*shaft,heel+1.3f*shaft-.65f*X+.475f*Z,.045f,Rail,8,.027f);
                V band=heel+shaft*1.025f;
                Rod(band,band+.09f*shaft,.064f,Bronze,9);
                Rod(Frame(1,-.78f,.99f),band,.063f,Rail,8);
            }

            static readonly V Mast = Z*.66f, Yard = new V(.67f,0,-.742f).normalized;
            static readonly V Wind = V.Cross(Yard,Y);
            static V Spar(float u) => Mast+.165f*Wind+(-1.39f+3.38f*u)*Yard+(4.13f+1.58f*u)*Y;

            // A high-cut, canted lug with alternating panel tension. UVs pin its edges.
            static V Sail(float u,float v)
            {
                float arch=Sin(PI*u), billow=Sin(PI*v);
                float ridge=Sin(PI*7*u);
                float crease=.014f*Sin(108*u+9*v)*Pow(1-v,5)
                             + .01f*Sin(57*v-6*u)*Pow(Abs(2*u-1),3);
                V foot=Mast+.27f*Wind+(-1.28f+3.92f*u)*Yard+(1.62f+.79f*u+.13f*arch)*Y;
                return V.Lerp(foot,Spar(u)-.069f*Y,v)
                       +Wind*(arch*(.245f*(1-v)+.36f*billow+.025f*ridge*ridge)+crease)
                       +Yard*(.078f*billow*(1-2*u));
            }

            static Color Linen(float u,float v)
            {
                float edge=Min(Min(u,1-u),Min(v,1-v));
                float seam=Abs(7*u-Round(7*u));
                Color linen=Stain(0xe6d5ae,.8f), madder=Stain(0x863f2b,.8f);
                float grain=.96f+.029f*Sin(22*Floor(7*u))-.14f*Clamp01(1-18*seam);
                grain*=.795f+.205f*SmoothStep(0,1,edge*8);
                if(edge<.017f || (edge>.029f && edge<.04f)) return Shade(madder,grain);
                // A faded sun and the sweeping wings of a swallow woven into the canvas.
                float x=Abs(u-.5f)*2, y=v-.51f;
                float disc=Sqrt(.25f*x*x+(y-.13f)*(y-.13f));
                float ink=Clamp01((.081f-disc)*135);
                if(disc<.069f && disc>.05f) ink=0;
                for(int k=0;k<3;k++)
                {
                    float t=x/(.71f-.124f*k);
                    float path=.21f*t*t-.066f*k+.045f*Sin(PI*t);
                    float halfWidth=(.041f-.005f*k)*(1-t);
                    ink=Max(ink,Clamp01((halfWidth-Abs(path-y))*144));
                }
                float tail=Clamp01(-y*4.3f);
                if(y<0 && y>-.233f) ink=Max(ink,Clamp01((.089f*(1-tail)-Abs(x-.105f*tail*tail))*75));
                return Shade(Color.Lerp(linen,madder,.72f*ink),grain);
            }

            public void Rig()
            {
                V Head(float h) => Mast+h*Y;
                Rod(Head(.13f),Head(5.89f),.089f,Oak,12,.048f);
                Rod(Head(5.82f),Head(5.96f),.061f,Bronze,10,.021f);
                Rod(Head(.18f),Head(.43f),.145f,Rail,10);
                foreach(float h in new[]{.47f,.66f,1.015f,4.8f,5.26f,5.8f})
                {
                    float r=.1f-.0068f*h;
                    Rod(Head(h),Head(h+.052f),r,Bronze,10);
                    for(int k=0;k<4;k++)
                        Rod(Head(h-.018f*(k+1)),Head(h-.018f*k),r,Hemp,10);
                }
                Rod(Spar(-.05f),Spar(1.045f),.053f,Rail,10,.036f);
                Line(Head(5.23f),Spar(.41f),.006f,.021f,Stay);
                for(int i=0;i<=14;i++)
                {
                    V a=Spar(i/14f);
                    Rod(a+.016f*Yard,a-.016f*Yard,.055f,Hemp,8);
                    Rod(a,Sail(i/14f,1),.013f,Stay);
                }
                for(int s=-1;s<=1;s+=2)
                {
                    V anchor=Frame(s,s==1?-.46f:-.21f,1);
                    V block=V.Lerp(anchor,Head(5.23f),.089f);
                    Line(block,Head(5.23f),.06f,.013f,Stay);
                    Rod(block,block+.094f*Y,.044f,Rail);
                    for(int i=-1;i<=1;i++) Line(anchor+i*.064f*Z,block,.01f,.009f,Hemp);
                    Rod(anchor+.105f*Z,anchor-.105f*Z,.062f,Bronze,8);
                }
                Line(Sail(0,0),Frame(-1,.803f,1),.041f,.017f,Hemp);
                Line(Sail(1,0),Frame(1,-.58f,1),.09f,.017f,Hemp);
                Line(Spar(.01f),Frame(-1,.935f,1),.078f,.009f,Stay);
                Line(Spar(.93f),Frame(1,-.763f,1),.121f,.01f,Stay);
                // 7 widths of stitched cloth, with a bolt rope around the free edges.
                Grid(126,100,(u,v)=>Vertex(Sail(u,v),u,v,Linen(u,v)),true);
                Sweep(u=>Sail(u,0),50,.011f,Hemp,5);
                Sweep(v=>Sail(0,v),30,.011f,Hemp,5);
                Sweep(v=>Sail(1,v),30,.011f,Hemp,5);
                Grid(32,10,(u,v)=>{
                    float length=u*(1.39f-.42f*(1-Abs(2*v-1)));
                    V p=Head(5.84f)-length*X+(.47f*length+.119f*Sin(8*length))*Z
                        +((v-1)*.398f+.061f*Sin(length*6)-.075f*length)*Y;
                    Color dye=v<.08f || v>.92f || u<.054f ? Stain(0xba7940,.2f) : Stain(0x8b261d,.2f);
                    Vertex(p,u,v,dye);
                });
            }
        }
    }
}
