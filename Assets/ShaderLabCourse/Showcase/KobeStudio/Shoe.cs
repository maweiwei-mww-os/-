using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using static UnityEngine.Mathf;
using V = UnityEngine.Vector3;

namespace KobeStudio
{
    // One shoe length is one unit. X: toe to heel, Y: up, Z: lateral to medial.
    // Last sections deliberately stay independent from graphics quality and camera rotation.
    internal sealed class Shoe
    {
        public readonly int Model;
        readonly List<V> xyz = new List<V>(95000);
        readonly List<V> uv = new List<V>(95000);
        readonly List<Color32> dye = new List<Color32>(95000);
        readonly List<int> indices = new List<int>(480000);
        readonly float[] rim, height;
        static readonly float[] RimX={0,.04f,.12f,.24f,.36f,.46f,.56f,.68f,.78f,.89f,.97f,1};
        static readonly float[] HeightX={0,.014f,.038f,.078f,.145f,.20f,.24f,.32f,.4f,.50f,.57f,.62f,.66f,.69f,.75f,.825f,.855f,.90f,.944f,.957f,.97f,.984f,.996f,1};
        static readonly float[] BreadthX={0,.007f,.025f,.055f,.105f,.16f,.24f,.32f,.4f,.49f,.60f,.75f,.825f,.89f,.94f,.975f,.993f,1};
        static readonly float[] Breadth={0,.051f,.091f,.128f,.157f,.175f,.182f,.185f,.176f,.157f,.143f,.143f,.146f,.14f,.116f,.079f,.041f,0};
        public Shoe(int generation)
        {
            Model=generation;
            switch(Model)
            {
                case 4:
                    rim=new[]{.13f,.102f,.094f,.09f,.09f,.078f,.084f,.093f,.102f,.11f,.12f,.116f};
                    height=new[]{.13f,.166f,.185f,.195f,.199f,.202f,.207f,.24f,.27f,.302f,.342f,.377f,.39f,.398f,.388f,.346f,.34f,.352f,.353f,.329f,.306f,.213f,.127f,.116f};
                    break;
                case 5:
                    rim=new[]{.128f,.118f,.093f,.082f,.081f,.092f,.115f,.118f,.105f,.109f,.12f,.124f};
                    height=new[]{.128f,.158f,.173f,.182f,.193f,.202f,.211f,.235f,.269f,.31f,.344f,.38f,.39f,.39f,.377f,.362f,.36f,.374f,.36f,.343f,.297f,.211f,.164f,.124f};
                    break;
                default:
                    rim=new[]{.134f,.095f,.082f,.078f,.105f,.109f,.098f,.104f,.11f,.112f,.115f,.115f};
                    height=new[]{.134f,.167f,.178f,.184f,.19f,.195f,.2f,.231f,.262f,.305f,.338f,.366f,.375f,.383f,.36f,.331f,.328f,.375f,.35f,.326f,.302f,.246f,.166f,.115f};
                    break;
            }
        }

        static float Curve(float[] x,float[] y,float t)
        {
            if(t<=0) return y[0];
            int i=0;
            while(i<x.Length-2 && x[i+1]<t) i++;
            int l=Max(0,i-1),r=Min(x.Length-1,i+2);
            float dx=x[i+1]-x[i],a=Clamp01((t-x[i])/dx);
            float m=dx*(y[i+1]-y[l])/(x[i+1]-x[l]),n=dx*(y[r]-y[i])/(x[r]-x[i]);
            return Lerp(y[i],y[i+1],a*a*(3-2*a))+a*(1-a)*(m*(1-a)-n*a);
        }
        public float Width(float x)=>Max(0,Curve(BreadthX,Breadth,x))*(Model==4?1.018f:Model==5?.976f:1f);
        public float Center(float x)=>.024f*Exp(-90*(x-.04f)*(x-.04f))-.013f*Exp(-48*(x-.36f)*(x-.36f));
        public float Rim(float x)=>Curve(RimX,rim,x);
        public float Crown(float x)=>Curve(HeightX,height,x);

        // The collar wraps round a separate hollow lining. A smooth incision makes the throat
        // deeper towards the heel and leaves the under-tongue surface intact at the forefoot.
        static float Opening(float x)
        {
            float q=(x-.807f)/.144f;
            return .409f*Sqrt(Max(0,1-q*q));
        }
        public V Upper(float x,float f)
        {
            float a=Abs(f)*PI*.5f, h=Pow(Max(0,Cos(a)),.71f);
            float e=Rim(x)-.009f;
            float wing=SmoothStep(0,1,(x-.54f)/.12f)*SmoothStep(0,1,(.743f-x)/.070f);
            float y=Lerp(e,Crown(x),h)+.031f*wing*Exp(-36*Pow(Abs(f)-.39f,2));
            float z=Width(x)*Sin(a)*(.965f-.069f*h);
            return new V(x+.006f*Exp(-134*x)*h,y,Center(x)+Sign(f)*z);
        }
        V Shell(float x,float side,float v)
        {
            return Upper(x,side*Lerp(Opening(x),1,v));
        }
        void Last()
        {
            foreach(int side in new[]{-1,1})
            {
                // Denser sections around the two poles of the collar, so its piping closes cleanly.
                float At(float u)
                {
                    if(u<=.54f) return .663f*(1-Cos(PI*u/.54f))*.5f;
                    if(u<=.90f) return .807f-.144f*Cos(PI*(u-.54f)/.36f);
                    return .951f+.049f*(u-.9f)/.1f;
                }
                Grid(300,88,1,0xffffff,(u,v)=>Shell(At(u),side,v));
                V Lip(float u)=>Shell(.807f-.144f*Cos(u*PI),side,0);
                V Inside(float u,float v)
                {
                    V a=Lip(u);
                    float angle=(u-.5f)*PI;
                    float inset=.014f*Sin(PI*v)+.012f*(1-Exp(-v*60));
                    a.z-=side*inset*Cos(angle);
                    a.x-=inset*Sin(angle);
                    a.y=Lerp(a.y-.001f,Rim(a.x)+.001f,v);
                    return a;
                }
                int trim=Model==4?0xbc1335:Model==5?0x14182a:0xcc1423;
                Grid(128,32,2,trim,Inside);
                Tube(142,14,3,trim,Model==5?.0095f:.0074f,Lip);
                // A heel stiffener with two machined lips and sculpted side windows.
                if(Model!=5)
                {
                    float top(float x)=>Model==4?.09f+.608f*(x-.594f)-2.6f*Pow(Max(0,x-.872f),2):.099f+.711f*(x-.60f)-3.45f*Pow(Max(0,x-.88f),2);
                    float start=Model==4?.582f:.6f;
                    V Brace(float u,float v)
                    {
                        float x=Lerp(start,.997f,u);
                        float y0=Rim(x)-.003f, y1=Min(top(x),Crown(x)-.002f);
                        float y=Lerp(y0,Max(y0,y1),v);
                        float f=Acos(Pow(InverseLerp(Rim(x)-.009f,Crown(x),y),1/.71f))*2/PI;
                        V a=Upper(x,f*side);
                        a.z+=side*(.0008f+.0064f*Sin(v*PI)+.004f*v)*SmoothStep(0,1,Min(u*17,(1-u)*22));
                        return a;
                    }
                    int c=Model==4?0x143490:0xf72824;
                    Grid(140,48,4,c,Brace);
                    Tube(115,9,5,c,.0024f,u=>Brace(u,1));
                }
            }
            Grid(64,4,6,0x161420,(u,v)=>{
                float x=Lerp(.59f,.99f,u);
                return new V(x,Rim(x)+.006f,Center(x)+(v*2-1)*Width(x)*.85f);
            });
        }

        public void Grid(int nx,int ny,int part,int rgb,Func<float,float,V> surface)
            =>Grid(nx,ny,part,(u,v)=>rgb,surface);
        public void Grid(int nx,int ny,int part,Func<float,float,int> rgb,Func<float,float,V> surface)
        {
            for(int i=0;i<=nx;i++)
            for(int j=0;j<=ny;j++)
            {
                float u=(float)i/nx,v=(float)j/ny;
                int c=rgb(u,v),k=xyz.Count;
                xyz.Add(surface(u,v));
                uv.Add(new V(u,v,part));
                dye.Add(new Color32((byte)(c>>16),(byte)(c>>8),(byte)c,255));
                if(i==0||j==0)continue;
                int a=k-ny-2,b=k-1,d=k-ny-1;
                indices.Add(a);indices.Add(b);indices.Add(k);
                indices.Add(a);indices.Add(k);indices.Add(d);
            }
        }
        public void Tube(int n,int sides,int part,int rgb,float radius,Func<float,V> path)
        {
            V axis=V.zero;
            V[] centers=new V[n+1],p=new V[n+1],q=new V[n+1];
            for(int i=0;i<=n;i++)
            {
                float u=(float)i/n;
                centers[i]=path(u);
                V t=(path(Min(1,u+.25f/n))-path(Max(0,u-.25f/n))).normalized;
                if(i==0) axis=Abs(t.y)<.9f?V.up:V.right;
                axis=(axis-V.Dot(axis,t)*t).normalized;
                p[i]=axis*radius;q[i]=V.Cross(t,axis)*radius;
            }
            Grid(n,sides,part,rgb,(u,v)=>{
                int i=RoundToInt(u*n);
                return centers[i]+p[i]*Cos(v*2*PI)+q[i]*Sin(v*2*PI);
            });
        }
        public Mesh Create()
        {
            Last();
            Sole.Build(this);
            Lacing.Build(this);
            var m=new Mesh{name="Protro "+Model, indexFormat=IndexFormat.UInt32, hideFlags=HideFlags.HideAndDontSave};
            m.SetVertices(xyz);
            m.SetUVs(0,uv);
            m.SetColors(dye);
            m.SetTriangles(indices,0);
            m.RecalculateNormals();
            m.UploadMeshData(true);
            return m;
        }
    }
}
