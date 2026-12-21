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
            V right=V.Cross(line,V.up).normalized,up=V.Cross(line,right).normalized;
            int start=wood.v.Count;
            Color color=Color.Lerp(new Color(.22f,.174f,.138f),new Color(.48f,.414f,.34f),U());
            for(int i=0;i<=6;i++)
            {
                V off=right*Sin(i*PI/3)+up*Cos(i*PI/3);
                wood.Add(a+r*off,color*.8f,r*i,0);
                wood.Add(b+end*off,color,r*i,line.magnitude);
                int f=start+i*2;
                if(i<6){wood.Face(f,f+2,f+1);wood.Face(f+2,f+3,f+1);}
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
                V side=new V(x.z,0,-x.x)*.28f;
                int a=wood.v.Count;
                var baseCol=new Color(.137f,.115f,.072f,.2f);
                wood.Add(root-side,baseCol,0,0);
                wood.Add(root+side,baseCol,1,0);
                wood.Add(tip,new Color(.63f,.53f,.29f,.2f),.5f,1);
                wood.Face(a,a+1,a+2);
            }
        }
        internal void Grove(V p,float h,float tint)
        {
            float rot=PI*U();
            int type=rng.Next(4);
            float width=h*(.52f+U()*.44f);
            Color leaves=Color.Lerp(new Color(.145f,.164f,.132f),new Color(.39f,.364f,.195f),tint);
            p-=V.up*(h*.21f);
            for(int j=0;j<2;j++)
            {
                V x=new V(Cos(rot),0,Sin(rot))*width;
                rot+=PI*.5f;
                int a=canopy.v.Count;
                for(int i=0;i<4;i++)
                {
                    float u=i%2,v=i/2;
                    canopy.Add(p+x*(2*u-1)+h*v*V.up,leaves,(type+.011f+.978f*u)*.25f,v);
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
            void Limb(float x,float y,float angle,float len,int depth)
            {
                float dx=Sin(angle)*len,dy=Cos(angle)*len;
                for(float u=0;u<1;u+=.82f/len)
                    Dot(x+dx*u,y+dy*u,Max(.5f,len*.063f*(1-.4f*u)),.23f+.12f*u);
                x+=dx;y+=dy;
                if(depth>0)
                {
                    for(int i=-1;i<=1;i++)
                        Limb(x,y,angle*.64f+.77f*i+(U()-.5f)*.96f,len*(.495f+.31f*U()),depth-1);
                    return;
                }
                float shade=.24f+.35f*U()+.31f*y/size-.14f*x/size;
                for(int a=0;a<8;a++)
                {
                    float u=x+26*(U()-.5f),v=y+22*(U()-.5f);
                    float r=3+U()*10;
                    if(u<r+8 || u>size-10-r || v>size-r-8)continue;
                    float value=shade+.12f*U();
                    for(int k=0;k<47;k++)
                    {
                        float t=6.28f*U(),l=U()*r;
                        Dot(u+l*Cos(t),v+l*.76f*Sin(t),.76f+1.59f*U(),value+.29f*l/r*Sin(t)+.31f*(U()-.5f));
                    }
                }
            }
            for(sheet=0;sheet<4;sheet++)
            {
                float lean=(U()-.57f)*.37f;
                Limb(size*.5f,0,lean,82,5);
                Limb(size*.5f,0,lean-.31f,69,5);
                Limb(size*.5f,0,lean+.31f,64,5);
            }
            var tex=new Texture2D(size*4,size,TextureFormat.RGBA32,true,true)
            {name="Floodplain / crowns",hideFlags=HideFlags.HideAndDontSave,wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Trilinear};
            tex.SetPixels32(data);tex.Apply(true,true);
            return tex;
        }
    }
}
