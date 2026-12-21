using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector3;

namespace ShaderLabCourse.Showcase.TradeWind
{
    // Snags are solid geometry. Distant wind-pruned trees have intersecting
    // branch crowns, with light and occlusion baked into a small coverage atlas.
    internal sealed class RiverBank
    {
        readonly System.Random rng=new System.Random(323);
        float U()=>(float)rng.NextDouble();
        readonly System.Random twigs=new System.Random(9504);
        float Breeze()=>(float)twigs.NextDouble();
        sealed class Batch
        {
            internal readonly List<V> v=new List<V>();
            internal readonly List<Color32> c=new List<Color32>();
            internal readonly List<Vector2> uv=new List<Vector2>();
            internal readonly List<int> tri=new List<int>();
            internal void Add(V p,Color col,float x,float y)
            {
                v.Add(p);c.Add(col);uv.Add(new Vector2(x,y));
            }
            internal void Face(int a,int b,int d){tri.Add(a);tri.Add(b);tri.Add(d);}
            internal Mesh Mesh(string name,bool normals)
            {
                var m=new Mesh{name=name,hideFlags=HideFlags.HideAndDontSave,indexFormat=IndexFormat.UInt32};
                m.SetVertices(v);m.SetColors(c);m.SetUVs(0,uv);m.SetTriangles(tri,0);
                if(normals)m.RecalculateNormals();
                m.UploadMeshData(true);
                return m;
            }
        }
        readonly Batch wood=new Batch(),canopy=new Batch();
        internal Mesh Trees()=>canopy.Mesh("Floodplain / beech and willow",false);
        internal Mesh Wood()=>wood.Mesh("Floodplain / drowned limbs and rushes",true);
        void Stick(V a,V b,float r,float end)
        {
            V line=b-a;
            V right=V.Cross(line,Abs(line.normalized.y)>.999f?V.right:V.up).normalized,up=V.Cross(line,right).normalized;
            Color color=Color.Lerp(new Color(.22f,.174f,.138f),new Color(.48f,.414f,.34f),U());
            int rings=r>.086f?5:1, count=r>.086f?10:5;
            float rough=(.036f+.074f*Breeze())*line.magnitude;
            V kink=right*(Breeze()-.5f)+up*(Breeze()-.5f);
            V bend=rough*kink;
            V head=a-line.normalized*r*.53f,tail=b+line.normalized*end*.56f;
            int start=wood.v.Count;
            float phase=Breeze()*2*PI;
            for(int j=0;j<=rings;j++)
            {
                float t=j/(float)rings;
                V axis=V.Lerp(head,tail,t)+bend*Sin(PI*t)+rough*up*.2f*Sin(t*PI*2);
                float radius=Lerp(r,end,t)*(1+.066f*Cos(t*7+phase));
                for(int i=0;i<count;i++)
                {
                    float angle=i*PI*2/count+phase;
                    float fold=Sin(angle*5.26f+phase+t*.91f);
                    V off=(right*Sin(angle)+up*Cos(angle))*(1+.125f*fold);
                    wood.Add(axis+off*radius,color*(.76f+.123f*fold+.12f*t),r*i*.57f,t*line.magnitude);
                    if(j==0)continue;
                    int f=start+j*count+i,g=start+j*count+(i+1)%count;
                    wood.Face(f-count,g-count,f);wood.Face(g-count,g,f);
                }
            }
            int cap=start+count*rings;
            for(int j=1;j<count-1;j++)
            {
                wood.Face(start,start+j,start+j+1);
                wood.Face(cap,cap+j+1,cap+j);
            }
        }
        internal void Snag(V p)
        {
            float dir=U()>.5f?1:-1;
            V a=p-V.up*.32f;
            for(int j=0;j<4;j++)
            {
                V b=a+new V((U()-.6f)*1.3f,.26f+(U()-.46f)*.67f,dir*(1+U()));
                Stick(a,b,.19f-j*.03f,.162f-j*.034f);
                for(int i=0;i<3;i++)
                {
                    V c=b+new V(2*U()-1,U(),dir*(U()-.2f));
                    Stick(b,c,.054f,.027f);
                    Stick(c,c+(c-b)*.7f+V.up*(U()-.23f),.027f,.003f);
                }
                a=b;
            }
        }
        internal void Sedges(V p)
        {
            float h=.5f+U()*.76f;
            for(int j=0;j<14;j++)
            {
                V x=new V(U()-.5f,0,U()-.5f);
                V root=p-V.up*.35f+x*(1+U());
                V tip=root+x*.81f+new V(-.33f,(.44f+.82f*U())*h,0);
                V side=new V(x.z,0,-x.x)*.061f;
                for(int n=0;n<2;n++)
                {
                    int a=wood.v.Count;
                    V curl=x*(.042f+.31f*Breeze())+V.up*(Breeze()*.37f-.16f);
                    var baseCol=new Color(.115f,.112f,.059f,.2f);
                    var mid=new Color(.393f,.348f,.147f,.2f);
                    V knee=V.Lerp(root,tip,.63f)+curl*.32f+V.up*.09f;
                    wood.Add(root-side,baseCol,0,0);
                    wood.Add(root+side,baseCol,1,0);
                    wood.Add(knee-side*.7f,mid,0,.38f);
                    wood.Add(knee+side*.7f,mid,1,.38f);
                    wood.Add(tip+curl,new Color(.63f,.53f,.29f,.2f),.5f,1);
                    wood.Face(a,a+1,a+2);wood.Face(a+1,a+3,a+2);wood.Face(a+2,a+3,a+4);
                }
            }
        }
        // Long, nearly bare tips break the outline of the canopy against the sky.
        void Reach(V root,V direction,int depth)
        {
            float length=direction.magnitude;
            float r=.008f+.0205f*length;
            V curl=new V(Breeze()-.5f,Breeze()-.5f,Breeze()-.5f)*length*.39f;
            V Arc(float u)=>root+direction*u+curl*Sin(PI*u);
            for(int i=0;i<5;i++)Stick(Arc(i*.2f),Arc((i+1)*.2f),r*(1-.093f*i),r*(.95f-.093f*i));
            if(depth>0)
            {
                for(int j=0;j<4;j++)
                {
                    V dir=direction.normalized+new V(.23f-Breeze(),1.34f*(Breeze()-.43f),(j%2==0?-1:1)*.81f);
                    Reach(Arc(.34f+j*.218f),dir.normalized*length*(.42f+Breeze()*.39f),depth-1);
                }
            }
            if(depth>1)return;
            for(int j=0;j<32;j++)
            {
                float t=Breeze();
                V basePt=Arc(t);
                V tip=basePt+new V(Breeze()-.5f,Breeze()-.44f,Breeze()-.5f)*.42f;
                V mid=(tip+basePt)*.5f+V.up*.022f;
                V leaf=V.Cross(tip-basePt,new V(Breeze(),Breeze(),Breeze())).normalized*.046f;
                Color paint=Color.Lerp(new Color(.192f,.216f,.086f,.31f),new Color(.643f,.346f,.098f,.31f),Breeze());
                int a=wood.v.Count;
                wood.Add(basePt,paint,.5f,0);
                wood.Add(mid-leaf,paint,0,.54f);
                wood.Add(mid+leaf,paint,1,.54f);
                wood.Add(tip,paint,.5f,1);
                wood.Face(a,a+1,a+2);wood.Face(a+2,a+1,a+3);
            }
        }
        // In the near field the branch forks are actual timber. Each cluster
        // of leaves is attached to a fork, away from the pivot of the trunk.
        internal void Alder(V p,float h,float side)
        {
            void Fork(V foot,V dir,float radius,int depth)
            {
                V joint=foot+dir;
                V fork=(foot+joint)*.5f+new V(U()-.5f,U()-.5f,U()-.5f)*dir.magnitude*.155f;
                Stick(foot,fork,radius,radius*.86f);
                Stick(fork,joint,radius*.87f,radius*.71f);
                if(depth<2)
                {
                    float r=h*(.105f+.13f*U());
                    if(U()<.78f)Grove(joint-V.up*(r*.22f),r,.41f+.52f*U(),true);
                }
                if(depth==0)
                {
                    for(int k=0;k<3;k++)
                    {
                        V tip=joint+dir*.65f+new V(Breeze()-.5f,Breeze()-.43f,Breeze()-.5f)*.97f;
                        Stick(joint,tip,.014f,.003f);
                        if(Breeze()>.46f)Grove(tip,.67f+.53f*Breeze(),.45f+.43f*Breeze(),true);
                    }
                    return;
                }
                float a=U()*PI;
                for(int i=0;i<3;i++)
                {
                    float turn=a+2.1f*i;
                    V limb=new V(Cos(turn),U()-.14f,Sin(turn));
                    V heading=(dir.normalized*(i==0?1.24f:.66f)+limb*.92f+new V(side*.19f,.14f,0)).normalized;
                    Fork(joint,heading*dir.magnitude*(.58f+.26f*U()),radius*(i==0?.68f:.54f),depth-1);
                }
            }
            V foot=p-V.up*1.35f;
            V knee=foot+h*new V(side*.12f,.31f,.043f);
            Stick(foot,knee,h*.048f,h*.036f);
            Fork(knee,h*new V(side*.32f,.134f,-.092f),h*.025f,4);
            Fork(knee,h*new V(-.061f*side,.31f,.076f),h*.031f,4);
            if(h>12.3f)
            {
                Reach(knee+h*new V(-.32f,.134f,-.092f),new V(-5.65f,3.6f,-1.16f),3);
                Reach(knee+h*new V(-.32f,.134f,-.092f),new V(-5.2f,.951f,1.75f),3);
                Reach(knee,new V(-4.7f,1.94f,-3.38f),3);
            }
            // Seed only the leeward side of each mature tree. The same
            // wind clock drives both mirror and main views of a falling leaf.
            for(int j=0;j<37;j++)
            {
                var anchor=knee+h*new V(side*(.23f+.39f*Breeze()),.07f+.41f*Breeze(),Breeze()-.58f);
                var ochre=Color.Lerp(new Color(.42f,.239f,.076f,.4f),new Color(.817f,.541f,.126f,.4f),Breeze());
                float size=.051f+.063f*Breeze();
                int a=wood.v.Count;
                wood.Add(anchor,ochre,0,-size);
                wood.Add(anchor,ochre,-size*.45f,-size*.2f);
                wood.Add(anchor,ochre,size*.42f,-size*.2f);
                wood.Add(anchor,ochre,0,size*.65f);
                wood.Face(a,a+1,a+2);wood.Face(a+2,a+1,a+3);
            }
            for(int k=0;k<7;k++)
            {
                V root=foot+new V(Cos(k)*1.58f,.45f,Sin(k)*1.58f);
                Stick(foot+V.up*2.06f,root,.32f,.14f);
                Stick(root,foot+2*(root-foot)-V.up*1.9f,.15f,.032f);
            }
        }
        internal void Grove(V p,float h,float tint,bool tuft=false)
        {
            float rot=PI*U();
            int type=tuft?3:rng.Next(3);
            float width=h*(type==2?.24f+U()*.135f:.41f+U()*.29f);
            Color leaves=Color.Lerp(new Color(.091f,.137f,.119f),new Color(.345f,.339f,.148f),tint);
            leaves=Color.Lerp(leaves,new Color(.639f,.323f,.082f),SmoothStep(0,1,InverseLerp(.52f,1,tint)));
            if(type==2)leaves=Color.Lerp(leaves,new Color(.065f,.121f,.105f),.72f);
            p-=V.up*(h*(tuft?.35f:.12f));
            for(int j=0;j<(tuft?3:2);j++)
            {
                V x=new V(Cos(rot),0,Sin(rot))*width;
                rot+=tuft?PI/3:PI*.5f;
                int a=canopy.v.Count;
                V lean=h*new V((U()-.5f)*.21f,.84f+U()*.24f,(U()-.5f)*.21f);
                for(int i=0;i<4;i++)
                {
                    float u=i%2,v=i/2;
                    canopy.Add(p+x*(2*u-1)+v*lean,leaves,(type+.011f+.978f*u)*.25f,v);
                }
                canopy.Face(a,a+2,a+1);canopy.Face(a+2,a+3,a+1);
            }
        }
        public Texture2D WoodlandAtlas()
        {
            const int size=384;
            var data=new Color32[4*size*size];
            int sheet=0;
            void Dot(float x,float y,float radius,float light)
            {
                int l=(int)x,b=(int)y,r=(int)radius;
                byte v=(byte)(Clamp01(light)*255);
                for(int i=-r;i<=r;i++)for(int j=-r;j<=r;j++)
                {
                    if(i*i+j*j>r*r || l+i<4 || l+i>size-5 || b+j<0 || b+j>=size-5)continue;
                    int at=(b+j)*4*size+sheet*size+l+i;
                    data[at]=new Color32(v,v,v,255);
                }
            }
            void LeafSpray(float x,float y,float scale,float shade)
            {
                for(int j=0;j<8;j++)
                {
                    float phi=U()*6.28f,extent=U()*scale*1.38f;
                    float u=x+Cos(phi)*extent,v=y+.83f*Sin(phi)*extent;
                    float r=scale*(.29f+.51f*U());
                    float value=shade+U()*.21f+.14f*Sin(phi);
                    for(int k=0;k<57;k++)
                    {
                        float angle=U()*6.28f,dx=r*U();
                        float xx=u+dx*Cos(angle),yy=v+dx*Sin(angle);
                        if(xx<8||yy<6||xx>size-8||yy>size-8)continue;
                        Dot(xx,yy,(.81f+U()*1.73f)*Min(1,scale*.12f),value+.18f*Sin(angle)+.39f*(U()-.5f));
                    }
                }
            }
            void Limb(float x,float y,float angle,float len,int depth)
            {
                float dx=Sin(angle)*len,dy=Cos(angle)*len;
                for(float u=0;u<1;u+=.82f/len)
                    Dot(x+dx*u,y+dy*u,Max(.5f,len*.054f*(1-.42f*u)),.18f+.08f*u);
                x+=dx;y+=dy;
                if(depth>0)
                {
                    for(int i=-1;i<=1;i++)
                        Limb(x,y,angle*.66f+.81f*i+(U()-.5f)*.95f,len*(.57f+.24f*U()),depth-1);
                    return;
                }
                LeafSpray(x,y,14+U()*8,.18f+.32f*U()+.28f*y/size-.11f*x/size);
            }
            for(sheet=0;sheet<4;sheet++)
            {
                if(sheet==2)
                {
                    for(int j=0;j<306;j++)Dot(193,j,4-j*.011f,.215f);
                    for(int i=0;i<53;i++)
                    {
                        float t=i/52f;
                        float width=(1-t)*(.52f+.56f*U())*149;
                        float y=53+t*299;
                        for(int j=-6;j<=6;j++)
                        {
                            float s=j/6f;
                            LeafSpray(192+s*width,y+s*s*(U()-.69f)*47,9+4*U(),.2f+U()*.35f+.16f*t);
                        }
                    }
                    continue;
                }
                if(sheet==3)
                {
                    for(int j=0;j<43;j++)
                    {
                        float angle=6.28f*U(),extent=151*U();
                        LeafSpray(191+extent*Cos(angle),188+extent*.83f*Sin(angle),15+U()*15,.18f+.45f*U()+.082f*Sin(angle));
                    }
                    continue;
                }
                float lean=(U()-.57f)*.24f;
                Limb(size*.5f,0,lean,102,4);
                Limb(size*.5f,0,lean-.46f,78,4);
                Limb(size*.5f,0,lean+.51f,68,4);
            }
            var tex=new Texture2D(size*4,size,TextureFormat.RGBA32,true,true)
            {name="Floodplain / crowns",hideFlags=HideFlags.HideAndDontSave,wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Trilinear};
            tex.SetPixels32(data);tex.Apply(true,true);
            return tex;
        }
    }
}
