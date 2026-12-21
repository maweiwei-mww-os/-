using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using static UnityEngine.Mathf;
using V = UnityEngine.Vector3;

namespace ShaderLabCourse.Showcase.TradeWind
{
    // The old abbey and the newer watch are built on separate rock needles.
    // The gap underneath the causeway is a true opening.
    internal static class RiverHold
    {
        internal static Mesh Build() => new Mason().Build();

        sealed class Mason
        {
            readonly List<V> vertices = new List<V>(52000);
            readonly List<V> normals = new List<V>(52000);
            readonly List<Color32> colors = new List<Color32>(52000);
            readonly List<int> indices = new List<int>(78000);
            readonly System.Random random = new System.Random(3781);
            static readonly V X = V.right, Y = V.up, Z = V.forward;
            static readonly Color Stone = new Color(.645f,.595f,.504f);
            static readonly Color Lime = new Color(.773f,.722f,.62f);
            static readonly Color Ash = new Color(.523f,.5f,.45f);
            static readonly Color Slate = new Color(.214f,.287f,.283f,.7f);
            static readonly Color Copper = new Color(.57f,.39f,.213f,.7f);
            static readonly Color Silk = new Color(.505f,.107f,.063f,.7f);
            static readonly Color Dark = new Color(.087f,.073f,.065f,.7f);
            static readonly Color Light = new Color(1f,.635f,.217f,.4f);
            static readonly Color Rock = new Color(.39f,.374f,.331f,.1f);
            static Color Tint(Color c,float s) => new Color(c.r*s,c.g*s,c.b*s,c.a);
            static V Radial(float a) => new V(Sin(a),0,-Cos(a));
            static V Front(V u) => V.Cross(Y,u);
            float Rand(float lo,float hi) => Lerp(lo,hi,(float)random.NextDouble());

            void Face(V a,V b,V c,V d,Color col,float shade=1,bool triangle=false)
            {
                V n=V.Cross(b-a,c-a).normalized;
                int i=vertices.Count;
                vertices.Add(a); vertices.Add(b); vertices.Add(c);
                normals.Add(n); normals.Add(n); normals.Add(n);
                colors.Add(Tint(col,shade)); colors.Add(col); colors.Add(col);
                indices.Add(i); indices.Add(i+1); indices.Add(i+2);
                if(triangle)return;
                vertices.Add(d); normals.Add(n); colors.Add(Tint(col,shade));
                indices.Add(i); indices.Add(i+2); indices.Add(i+3);
            }

            void Tri(V a,V b,V c,Color col) => Face(a,b,c,a,col,1,true);

            // Origin at centre of base. U is the horizontal tangent of the visible wall.
            void Block(V p,V u,float width,float h,float depth,Color col,float shade=.83f)
            {
                V l=u*(width*.5f), f=Front(u)*(depth*.5f), y=Y*h;
                V a=p+f-l,b=p+f+l,c=p-f+l,d=p-f-l;
                Face(a,a+y,b+y,b,col,shade); Face(b,b+y,c+y,c,col,shade);
                Face(c,c+y,d+y,d,col,shade); Face(d,d+y,a+y,a,col,shade);
                Face(a+y,d+y,c+y,b+y,col);
                Face(a,b,c,d,Tint(col,.65f));
            }

            void Drum(V p,float r,float end,float h,int sides,Color col,float shade=.76f)
            {
                float step=2*PI/sides;
                V q=p+Y*h;
                for(int i=0;i<sides;i++)
                {
                    V a=Radial(step*(i-.5f)),b=Radial(step*(i+.5f));
                    Face(p+r*a,q+end*a,q+end*b,p+r*b,col,shade);
                    Tri(q,q+end*b,q+end*a,col);
                }
            }

            // Ring samples are shared vertically to keep distinct tilted strata and
            // long fractures, rather than a series of disconnected piles of stone.
            void Crag(V p,float rx,float rz,float low,int count)
            {
                var rim=new V[count];
                var lip=new float[count];
                for(int i=0;i<count;i++)
                {
                    V r=Radial(2*PI*(i+Rand(-.26f,.26f))/count)*Rand(.87f,1.11f);
                    rim[i]=new V(rx*r.x,0,rz*r.z);
                    lip[i]=Rand(-.11f,.04f);
                }
                float h=p.y-low;
                V Pt(int i,int j)
                {
                    float t=j==0?0:j==1?.25f:j==2?.32f:j==3?.69f:j==4?.74f:1;
                    float k=j==0?1.45f:j==1?1.14f:j==2?1.17f:j==3?.98f:j==4?1.04f:.88f;
                    float offset=Sin(i*3.76f+j*2.56f)*.047f;
                    return p+rim[i]*(k+offset)+Y*h*(t-1+lip[i]*t)+X*(1-t)*h*.06f;
                }
                Color tint=Tint(Rock,Rand(.85f,1.15f));
                for(int i=0;i<count;i++)
                {
                    int b=(i+1)%count;
                    var col=Tint(tint,Rand(.68f,1.15f));
                    for(int j=0;j<5;j++)
                    {
                        var c=Tint(col,j==1||j==3?.74f:1);
                        V a0=Pt(i,j),a1=Pt(i,j+1),b0=Pt(b,j),b1=Pt(b,j+1);
                        Tri(a0,a1,b1,c);
                        Tri(a0,b1,b0,Tint(c,Rand(.93f,1.07f)));
                    }
                    Tri(p,Pt(b,5),Pt(i,5),tint);
                }
            }

            // Lancet windows with bevelled reveals. The dark pane sits just clear
            // of the wall plane and the surrounding masonry projects outwards.
            void Lancet(V p,V u,float w,float h,bool lit,bool tracery=false)
            {
                V f=Front(u), v=u*w*.5f, y=Y*(h-w*.64f);
                p+=f*.055f;
                var glass=lit?Light:Dark;
                Face(p-v,p+y-v,p+y+v,p+v,glass,.6f);
                Tri(p+y-v,p+Y*h,p+y+v,glass);
                V outwards=f*Min(.43f,w*.24f);
                for(int i=-1;i<=1;i+=2)
                {
                    V a=p+v*i,b=p+outwards+v*(i*1.32f);
                    Face(a,a+y,b+y,b,Tint(Stone,.61f),.65f);
                    Face(a+y,p+Y*h,p+Y*(h+w*.24f)+outwards,b+y,Lime,.7f);
                }
                Face(p-v,p+v,p+outwards+v*1.32f,p+outwards-v*1.32f,Lime);
                if(tracery)
                {
                    Block(p+f*.1f,u,.17f*w,h-.35f*w,.29f,Stone);
                    Block(p+y*.68f+f*.1f,u,w,w*.105f,.29f,Stone);
                }
            }

            void Pennon(V p,float size)
            {
                Drum(p,size*.037f,size*.019f,size*1.65f,5,Copper);
                V Fold(float t) => p+size*new V(-1.88f*t,1.48f-.28f*t+.057f*Sin(9*t),.2f*Sin(11*t)+.18f*t);
                for(int i=0;i<10;i++)
                {
                    float a=i*.1f,b=a+.1f;
                    V u=Fold(a),v=Fold(b);
                    Face(u-Y*(size*(.68f-.59f*a)),u,v,v-Y*(size*(.68f-.59f*b)),Silk,.73f);
                }
            }

            // Split-tail standards hang from the high walk, with a narrow braid
            // and a hammered bronze bar at the top.
            void Standard(V p,V u,float w,float height)
            {
                V f=Front(u);
                Block(p,u,w*1.34f,.24f,.32f,Copper);
                for(int j=0;j<8;j++)
                {
                    V Fold(int i) => p+u*(w*(i*.125f-.5f))+f*(Sin(i*1.54f)*.12f);
                    V Tail(int i) => Fold(i)-Y*(height-((4-Abs(i-4))*.15f*w))+f*.32f;
                    Face(Tail(j),Fold(j),Fold(j+1),Tail(j+1),j==0||j==7?Copper:Silk,.7f);
                }
            }

            // Sloped skirts undercut the walk, keeping the skyline broken into
            // highlights even in shadow. A zero roof leaves the tower open.
            void Tower(V p,float r,float h,float roof,int n,bool standard=false)
            {
                Color stone=Tint(Stone,Rand(.93f,1.1f));
                V q=p+h*Y;
                Drum(p,r*1.24f,r,.24f*h,n,Ash,.53f);
                Drum(p+Y*(.24f*h),r,r,.76f*h,n,stone,.71f);
                Drum(p+Y*(.24f*h),r*1.075f,r*1.055f,r*.11f,n,Lime);
                Drum(q-Y*(.41f*r),r,1.16f*r,.35f*r,n,stone,.52f);
                Drum(q-Y*(.06f*r),1.18f*r,1.18f*r,.14f*r,n,Lime);
                float width=2*r*Sin(PI/n), face=r*Cos(PI/n);
                float arch=Min(.33f*h,1.21f*r);
                for(int i=0;i<n;i++)
                {
                    V outDir=Radial(i*PI*2/n),u=V.Cross(outDir,Y);
                    V top=q+outDir*face;
                    Lancet(top-Y*(.53f*r+arch),u,width*.41f,arch,Rand(0,1)<.21f,r>6);
                    if(r>8 && (i==1 || i==n-1))
                        Standard(top-Y*(.53f*r+arch+.81f)+outDir*.75f,u,width*.47f,h*.34f);
                    if(h>r*4.65f)
                        Lancet(top-Y*(.56f*h),u,width*.22f,.6f*r,false);
                    if(r>4.5f)
                    {
                        V corner=outDir*face+u*(width*.5f);
                        V side=V.Cross(corner.normalized,Y);
                        Block(p+corner,side,.146f*r,h-.21f*r,.17f*r,stone,.52f);
                        Block(q+corner-Y*(.34f*r),side,.19f*r,.32f*r,.29f*r,Lime);
                    }
                    if(roof<=0)
                    {
                        Block(q+outDir*(face*1.09f),u,width*1.17f,.66f,.8f,stone);
                        Block(q+outDir*(face*1.09f)+Y*.63f,u,width*.59f,1.09f,.86f,Lime);
                    }
                }
                if(roof>0)
                {
                    Drum(q,r*1.25f,r*.88f,roof*.14f,n,Slate);
                    Drum(q+Y*(roof*.14f),r*.88f,.17f,roof*.86f,n,Slate,1.19f);
                    Drum(q+Y*(roof*.85f),.16f*r,.1f,roof*.21f,n,Copper);
                }
                if(standard)Pennon(q+Y*roof,Min(4.4f,.72f*r));
            }

            void Hall(V p,float w,float h,float depth,float roof,int bays)
            {
                V q=p+Y*h;
                Block(p,X,w,h,depth,Stone,.58f);
                Block(q-Y*.63f,X,w+1,.62f,depth+1,Lime);
                for(int i=-1;i<=1;i+=2)
                {
                    V a=q+Z*(i*depth*.5f);
                    Tri(a+X*(i*w*.5f),a+Y*roof,a-X*(i*w*.5f),Stone);
                    Lancet(a+Y*(roof*.12f),X*(-i),w*.13f,roof*.48f,false,true);
                    V front=p+Z*(i*depth*.5f);
                    for(int j=-1;j<=1;j++)
                        Lancet(front+X*(j*w*.24f)+Y*(h*.23f),X*(-i),w*.138f,h*(j==0?.76f:.58f),j==0,true);
                    V side=p+X*(i*w*.5f);
                    for(int j=0;j<=bays;j++)
                    {
                        V buttress=side+Z*(depth*(j/(float)bays-.5f));
                        Block(buttress,Z,1.16f,h*.89f,2.1f,Lime,.55f);
                        Block(buttress,Z,1.33f,h*.4f,3.7f,Ash);
                        if(j<bays)
                            Lancet(buttress+Z*(depth/(2*bays))+Y*(h*.21f),Z*i,depth*.4f/bays,h*.63f,j%3==1);
                    }
                    V eave=q+X*(i*(w*.5f+.82f))-Y*.45f,ridge=q+Y*(roof+.5f);
                    V run=Z*(i*(depth*.5f+.65f));
                    Face(eave-run,ridge-run,ridge+run,eave+run,Slate,.72f);
                }
                Block(q+Y*(roof+.16f),X,.61f,.49f,depth+1.8f,Copper);
            }

            void Wall(V a,V b,float h,float depth,bool broken=false)
            {
                float w=(b-a).magnitude;
                V u=(b-a)/w,p=(a+b)*.5f;
                Block(p,u,w,h,depth,Ash,.51f);
                Block(p+Y*(h-.82f),u,w,.81f,depth+.79f,Stone);
                int n=CeilToInt(w/3);
                for(int i=0;i<n;i++)
                {
                    V start=a+u*((i+.5f)*w/n);
                    if(i%3==1)Block(start,u,1.65f,h-.25f,depth+2.13f,Stone,.51f);
                    if(!broken||Rand(0,1)>.44f)
                        Block(start+Y*h,u,w/n*.59f,broken?Rand(.25f,1.47f):1.42f,depth*.8f,Stone);
                }
            }

            // The causeway is a true opening visible from either side of the river.
            void Bridge(V p,float r)
            {
                const int count=22;
                V rim=Z*3.16f;
                V Arc(int i,float radius) => p+new V(-Cos(i*PI/count),Sin(i*PI/count),0)*radius;
                for(int i=0;i<count;i++)
                {
                    V a=Arc(i,r),b=Arc(i+1,r),c=Arc(i,r+1.38f),d=Arc(i+1,r+1.38f);
                    V t=new V(c.x,p.y+r+2.25f,p.z),s=new V(d.x,t.y,p.z);
                    Face(a-rim,b-rim,b+rim,a+rim,Tint(Ash,.47f));
                    for(int j=-1;j<=1;j+=2)
                    {
                        V z=rim*j;
                        V left=j<0?a:b,right=j<0?b:a;
                        V start=j<0?c:d,end=j<0?d:c;
                        Face(left+z,start+z,end+z,right+z,Tint(Lime,Rand(.77f,1.05f)),.56f);
                        Face(start+z,(j<0?t:s)+z,(j<0?s:t)+z,end+z,Ash);
                    }
                }
                V deck=p+Y*(r+2.16f);
                Block(deck,X,r*2+9,.74f,7.19f,Lime);
                for(int j=-1;j<=1;j+=2)
                {
                    Block(deck+rim*j,X,r*2+9,1.74f,.71f,Stone);
                    Block(p+X*((r+2)*j)-Y*32,X,5.15f,34,8.61f,Ash,.58f);
                }
            }

            internal Mesh Build()
            {
                Crag(new V(18,2,3),38,35,-49,42);
                Crag(new V(-46,13,-3),13,19,-49,21);
                Crag(new V(12,20,6),24,22,-33,34);
                Crag(new V(43,6,6),14,24,-38,19);
                for(int i=0;i<29;i++)
                {
                    V pos=Radial(i*2*PI/29);
                    var x=new V(17+pos.x*35,Rand(-15,3),3+pos.z*31);
                    Crag(x,Rand(3,8),Rand(3,8),-47,9);
                }
                Crag(new V(-52,2,-17),6,9,-46,10);
                Crag(new V(-42,5,12),8,8,-46,11);

                // Detached western bell tower. The access bridge reaches the first
                // enclosed courtyard at the shoulder of the upper crag.
                Bridge(new V(-28,6,-7),11.75f);
                Tower(new V(-46,7,-6),8.53f,37,17.1f,10,true);
                Tower(new V(-51,10,3),4.4f,20,0,8);
                Tower(new V(-41,9,1),3.45f,30,9.5f,8);
                Tower(new V(-10,-4,-7),6.5f,36,0,10);

                // Outer ward and broken curtain.
                V[] outer={new V(-15,-8,-8),new V(-3,-8,-24),new V(22,-8,-30),
                           new V(43,-8,-21),new V(52,-8,-6),new V(51,-8,18),
                           new V(33,-8,33),new V(2,-8,30),new V(-13,-8,18),new V(-15,-8,-8)};
                for(int i=1;i<outer.Length;i++)
                {
                    Wall(outer[i-1],outer[i],14,3.1f,i<3||i>6);
                    Tower(outer[i],i==3?6.6f:4.76f,Rand(18,23),i==5||i==3?9:0,8);
                }
                // Water gate and the stair cut into the lower buttress.
                Block(new V(12,-12,-28),X,12,22,10,Ash,.44f);
                Lancet(new V(12,-6,-33),X,5.7f,12.5f,false);
                Block(new V(12,9,-28),X,13.43f,1.42f,11.24f,Lime);
                for(int i=0;i<24;i++)
                    Block(new V(11.6f-i*.77f,-18,-35.4f),X,.77f,12.25f-i*.28f,5,Ash);
                Tower(new V(5,-10,-30),3.3f,24,0,8);
                Tower(new V(19,-10,-30),3.7f,28,8,8);
                Hall(new V(38,1,-4),12,16,23,8,5);
                Tower(new V(41,0,10),5.2f,31,0,9);

                // The abbey and its lantern. Lower slopes are deliberately denser
                // on the eastern side, preserving the outline of the bridge arch.
                Drum(new V(12,4,5),23.8f,22,17,12,Stone,.52f);
                Drum(new V(12,20,5),22.74f,22.74f,1.47f,12,Lime);
                Hall(new V(5,20,-2),16,21,24,12,5);
                Tower(new V(-4,16,-12),3.39f,28,8.76f,8);
                Tower(new V(14,16,-12),4.13f,24,0,8);
                Tower(new V(24,13,-5),6.04f,36,16,10);
                Tower(new V(12,20,10),14.06f,44,0,10);
                Tower(new V(1,24,11),5.4f,41,15,8);
                Tower(new V(23,23,15),4.8f,44,0,8,true);
                Tower(new V(13,56,10),8.38f,36,23,10,true);
                Tower(new V(20,59,6),2.84f,25,10,8);
                Tower(new V(9,57,2),3.15f,18,0,8);

                // Each pier has its own footing, even where cliff erosion has
                // taken a bite out of the edge of the main outcrop.
                for(int i=1;i<outer.Length;i++)
                {
                    var a=outer[i-1];
                    var b=outer[i];
                    Crag(b+Y*2,7,7,-46,9);
                    Crag((a+b)*.5f+Y*2,10,10,-46,11);
                }
                Crag(new V(7,-12,-33),11,7,-46,13);
                Crag(new V(-4,-16,-34),6,6,-46,8);

                var mesh=new Mesh{name="Westreach / abbey of the watch",hideFlags=HideFlags.HideAndDontSave};
                if(vertices.Count>65535)mesh.indexFormat=IndexFormat.UInt32;
                mesh.SetVertices(vertices);
                mesh.SetNormals(normals);
                mesh.SetColors(colors);
                mesh.SetTriangles(indices,0);
                mesh.UploadMeshData(true);
                return mesh;
            }
        }
    }
}
