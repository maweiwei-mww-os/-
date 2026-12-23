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
        readonly List<Vector2> station = new List<Vector2>(95000);
        readonly List<Color32> dye = new List<Color32>(95000);
        readonly List<int> indices = new List<int>(480000);
        readonly float[] rim, height;
        readonly Planform profile;
        static readonly float[] RimX={0,.014f,.04f,.1f,.2f,.27f,.315f,.36f,.382f,.414f,.46f,.56f,.68f,.776f,.825f,.86f,.93f,.97f,1};
        static readonly float[] HeightX={0,.014f,.038f,.078f,.145f,.20f,.24f,.32f,.4f,.50f,.57f,.62f,.66f,.69f,.75f,.825f,.855f,.90f,.944f,.957f,.97f,.984f,.996f,1};
        public Shoe(int generation)
        {
            Model=generation;
            profile=new Planform(Model);
            switch(Model)
            {
                case 4:
                    rim=new[]{0.142f,0.129f,0.113f,0.098f,0.09f,0.091f,0.094f,0.099f,0.078f,0.08f,0.083f,0.091f,0.094f,0.101f,0.107f,0.11f,0.118f,0.123f,0.125f};
                    height=new[]{0.142f,0.17f,0.189f,0.199f,0.203f,0.211f,0.222f,0.245f,0.272f,0.318f,0.353f,0.39f,0.409f,0.403f,0.378f,0.337f,0.331f,0.352f,0.374f,0.345f,0.3f,0.216f,0.168f,0.125f};
                    break;
                case 5:
                    rim=new[]{0.163f,0.126f,0.111f,0.102f,0.101f,0.108f,0.113f,0.119f,0.115f,0.092f,0.091f,0.094f,0.103f,0.114f,0.133f,0.162f,0.133f,0.119f,0.117f};
                    height=new[]{0.163f,0.168f,0.188f,0.2f,0.214f,0.225f,0.238f,0.252f,0.284f,0.325f,0.36f,0.386f,0.394f,0.381f,0.335f,0.316f,0.332f,0.378f,0.359f,0.323f,0.285f,0.189f,0.138f,0.117f};
                    break;
                default:
                    rim=new[]{0.19f,0.164f,0.152f,0.135f,0.118f,0.111f,0.111f,0.117f,0.141f,0.143f,0.138f,0.127f,0.115f,0.115f,0.116f,0.116f,0.119f,0.124f,0.123f};
                    height=new[]{0.19f,0.196f,0.214f,0.221f,0.232f,0.238f,0.249f,0.272f,0.288f,0.332f,0.369f,0.388f,0.408f,0.402f,0.356f,0.307f,0.307f,0.356f,0.379f,0.353f,0.316f,0.25f,0.146f,0.123f};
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
        public float Width(float x)=>profile.Width(x);
        public float Center(float x)=>profile.Center(x);
        public float Rim(float x)=>Curve(RimX,rim,x);
        public float Crown(float x)
        {
            // Round the back lip into the sock liner. At the heel pole the two
            // collar halves meet, so the last sample defines the notch height.
            float y=Curve(HeightX,height,x);
            float rise=Model==4?.014f:Model==5?.026f:-.012f;
            return y+rise*Exp(-Pow((x-.954f)/.010f,2));
        }

        // The collar wraps round a separate hollow lining. A smooth incision makes the throat
        // deeper towards the heel and leaves the under-tongue surface intact at the forefoot.
        static float Opening(float x)
        {
            float q=(x-.807f)/.144f;
            return .593f*Sqrt(Max(0,1-q*q));
        }
        public V Upper(float x,float f)
        {
            float opening=Opening(x);
            float arch=SmoothStep(0,1,(x-.451f)/.177f)*SmoothStep(0,1,(.763f-x)/.093f);
            float a=Abs(f)*PI*.5f, h=Pow(Clamp01(Cos(a)/Cos(opening*PI*.5f)),Lerp(.47f,.19f,arch)+.26f*opening);
            float e=Rim(x)-.006f;
            float wing=SmoothStep(0,1,(x-.573f)/.085f)*SmoothStep(0,1,(.696f-x)/.031f);
            float y=Lerp(e,Crown(x),h)+.010f*wing*Exp(-36*Pow(Abs(f)-.39f,2));
            float waist=Exp(-115*Pow(x-.545f,2));
            float z=Width(x)*Sin(a)*(.96f-.079f*h+.051f*opening-.049f*h*waist);
            float v=Sign(f)*z;
            float toe=.009f*Exp(-79*x)*h;
            return new V(x+toe,y,Center(x)+v);
        }
        public V AtHeight(float x,float y,float side)
        {
            float lo=Opening(x),hi=1;
            for(int i=0;i<12;i++)
            {
                float f=(lo+hi)*.5f;
                if(Upper(x,side*f).y>y)lo=f; else hi=f;
            }
            return Upper(x,side*(lo+hi)*.5f);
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
                    float inset=.014f*Sin(PI*v)+.013f*(1-Exp(-v*60));
                    a.z-=side*inset*Cos(angle);
                    a.x-=inset*Sin(angle);
                    a.y=Lerp(a.y-.001f,Rim(a.x)+.004f,v);
                    return a;
                }
                int trim=Model==4?0xbc1335:Model==5?0x14182a:0xcc1423;
                Grid(128,32,2,trim,Inside);
                Tube(142,14,3,trim,Model==5?.0135f:Model==6?.0128f:.011f,Lip);
            }
            Heel.Build(this);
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
                V point=surface(u,v);
                xyz.Add(point);
                station.Add(part==1||part==6 ? new Vector2((point.z-Center(point.x))/Max(.00001f,Width(point.x)),Rim(point.x)) : Vector2.zero);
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
            m.SetUVs(1,station);
            m.SetColors(dye);
            m.SetTriangles(indices,0);
            m.RecalculateNormals();
            m.UploadMeshData(true);
            return m;
        }
    }
}
