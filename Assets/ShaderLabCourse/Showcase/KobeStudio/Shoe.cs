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
                    height=new[]{0.142f,0.177f,0.195f,0.201f,0.206f,0.213f,0.222f,0.245f,0.272f,0.318f,0.353f,0.39f,0.409f,0.403f,0.38f,0.335f,0.323f,0.335f,0.374f,0.345f,0.3f,0.216f,0.168f,0.125f};
                    break;
                case 5:
                    rim=new[]{0.163f,0.126f,0.111f,0.102f,0.101f,0.108f,0.113f,0.119f,0.115f,0.092f,0.091f,0.094f,0.103f,0.114f,0.133f,0.162f,0.137f,0.114f,0.108f};
                    height=new[]{0.163f,0.176f,0.193f,0.2f,0.214f,0.225f,0.238f,0.252f,0.284f,0.325f,0.36f,0.386f,0.394f,0.381f,0.329f,0.301f,0.321f,0.368f,0.359f,0.323f,0.285f,0.189f,0.138f,0.117f};
                    break;
                default:
                    rim=new[]{0.19f,0.164f,0.152f,0.135f,0.118f,0.111f,0.111f,0.117f,0.141f,0.143f,0.138f,0.127f,0.115f,0.115f,0.116f,0.116f,0.119f,0.124f,0.123f};
                    height=new[]{0.19f,0.21f,0.22f,0.226f,0.238f,0.245f,0.249f,0.272f,0.288f,0.332f,0.369f,0.388f,0.408f,0.402f,0.347f,0.301f,0.308f,0.359f,0.379f,0.353f,0.316f,0.25f,0.146f,0.123f};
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
        static readonly float[][] Instep = {
            new[]{.142f,.136f,.122f,.106f,.098f,.098f,.1f,.1f,.10f,.1f,.099f,.105f,.108f,.111f,.112f,.114f,.119f,.122f,.125f},
            new[]{.163f,.129f,.115f,.107f,.103f,.096f,.092f,.088f,.088f,.092f,.095f,.106f,.124f,.116f,.134f,.157f,.137f,.114f,.108f},
            new[]{.19f,.162f,.144f,.131f,.124f,.124f,.125f,.125f,.124f,.122f,.118f,.116f,.117f,.113f,.111f,.113f,.12f,.124f,.123f}
        };
        public float Rim(float x,float side)=>side<0?Rim(x):Curve(RimX,Instep[Model-4],x);
        public float Crown(float x)
        {
            float y=Curve(HeightX,height,x);
            float rise=Model==4?.014f:Model==5?.026f:-.012f;
            return y+rise*Exp(-Pow((x-.954f)/.010f,2));
        }

        // Forefoot roll, saddle compression and padded heel width vary independently.
        // IV uses a flatter toe box. V narrows at the saddle, VI is rounder over the toes.
        static readonly float[] CutX={0,.075f,.17f,.27f,.39f,.50f,.60f,.68f,.76f,.82f,.90f,.95f,1};
        static readonly float[][] Cut = {
            new[]{.61f,.44f,.39f,.47f,.46f,.35f,.207f,.24f,.49f,.59f,.66f,.65f,.62f},
            new[]{.72f,.56f,.61f,.59f,.475f,.304f,.181f,.212f,.48f,.59f,.72f,.69f,.64f},
            new[]{.59f,.46f,.49f,.54f,.46f,.34f,.186f,.23f,.55f,.64f,.69f,.66f,.63f}
        };
        static readonly float[][] Shoulder = {
            new[]{.924f,.91f,.893f,.882f,.856f,.838f,.855f,.914f,.96f,.964f,.966f,.927f,.887f},
            new[]{.891f,.842f,.86f,.865f,.875f,.855f,.833f,.867f,.883f,.88f,.835f,.806f,.80f},
            new[]{.956f,.926f,.903f,.885f,.871f,.861f,.852f,.884f,.914f,.935f,.916f,.899f,.834f}
        };
        float Opening(float x)
        {
            float q=(x-.807f)/.144f;
            float opening=Model==4?.618f:Model==5?.569f:.593f;
            return opening*Sqrt(Max(0,1-q*q));
        }
        public V Upper(float x,float f)
        {
            float opening=Opening(x);
            float a=Abs(f)*PI*.5f;
            float h=Pow(Clamp01(Cos(a)/Cos(opening*PI*.5f)),Curve(CutX,Cut[Model-4],x));
            float side=Sign(f);
            float e=Rim(x,side)-.004f;
            // Match both halves at the throat. Below the lace stays they rise
            // from distinct medial and lateral lips at the footbed.
            e=Lerp(Rim(x)-.004f,e,SmoothStep(0,1,Abs(f)*3));
            float wing=SmoothStep(0,1,(x-.573f)/.085f)*SmoothStep(0,1,(.696f-x)/.031f);
            float y=Lerp(e,Crown(x),h)+.010f*wing*Exp(-36*Pow(Abs(f)-.39f,2));
            float seat=Curve(CutX,Shoulder[Model-4],x);
            float quarter=Exp(-92*Pow(x-.54f,2));
            float girth=Lerp(.96f,seat,h)-.026f*quarter*h*side;
            float z=Width(x)*Sin(a)*girth;
            // The waist of the outsole sits under the overhanging quarter.
            // Model the flare above the shank without widening ground contact.
            float shell=Model==6?.021f:Model==5?.033f:.029f;
            float flare=Exp(-Pow((x-.603f)/.116f,2))*Exp(-Pow((y-.239f)/.096f,2));
            z+=shell*flare*Pow(Sin(a),2)*SmoothStep(0,1,(y-e)/.067f);
            float toe=(Model==5?.0105f:.006f)*Exp(-26*x);
            return new V(x+toe,y,Center(x)+side*z);
        }

        V Shape(V p)
        {
            // Apply the same longitudinal contour correction to the carrier,
            // laces and TPU so that raised surfaces do not detach from the last.
            if(Model==6)
            {
                float arch=Exp(-Pow((p.x-.518f)/.066f,2));
                float vamp=Exp(-Pow((p.x-.154f)/.092f,2));
                float cuff=Exp(-Pow((p.x-.76f)/.047f,2));
                p.y-=(.0118f*arch+.0054f*vamp+.006f*cuff)*SmoothStep(0,1,(p.y-.153f)/.086f);
                p.x-=.0047f*SmoothStep(0,1,(p.y-.403f)/.08f);
            }
            if(Model==5)
            {
                p.y+=.0102f*Exp(-Pow((p.x-.565f)/.055f,2))*SmoothStep(0,1,(p.y-.19f)/.144f);
                p.x-=.004f*SmoothStep(0,1,(p.y-.415f)/.062f);
            }
            if(Model==4 && p.x>.8f)
            {
                float fit=Exp(-Pow((p.x-.918f)/.075f,2))*(1-SmoothStep(0,1,(p.y-.117f)/.135f));
                p.z=Lerp(p.z,Center(p.x),.062f*fit);
            }
            // Allow more space at the folded ankle seam without changing
            // the rear outsole width. IV has the thickest collar of the set.
            if(p.x>.57f && p.y>.218f)
            {
                float pad=Model==4?.014f:Model==5?.009f:.003f;
                float shoulder=SmoothStep(0,1,(p.y-.218f)/.111f)*SmoothStep(0,1,(p.x-.57f)/.11f);
                p.z+=pad*shoulder*Clamp((p.z-Center(p.x))/.103f,-1,1);
            }
            if(p.x>.80f)
            {
                // The supporting shell, trim, lining and upper share this tilt,
                // keeping the elevated collar inside the rear edge of the sole.
                float lift=Clamp01((p.y-.13f)/.24f);
                float tilt=Model==5?.030f:Model==4?.017f:.010f;
                p.x-=tilt*lift*(1.28f-.28f*lift)*SmoothStep(0,1,(p.x-.80f)/.138f);
            }
            return p;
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
                    return .951f+.049f*(1-Cos(PI*Clamp01((u-.9f)/.1f)))*.5f;
                }
                Grid(420,96,1,0xffffff,(u,v)=>Shell(At(u),side,v));
                V Lip(float u)=>Shell(.807f-.144f*Cos(u*PI),side,0);
                V Inside(float u,float v)
                {
                    V a=Lip(u);
                    float angle=(u-.5f)*PI;
                    float pad=Model==4?.021f:Model==5?.025f:.028f;
                    float cushion=Exp(-36*Pow(v-.235f,2));
                    float inset=pad*(.74f*cushion+.52f*Sin(PI*v))+.012f*(1-Exp(-v*58));
                    a.z-=side*inset*Cos(angle);
                    a.x-=inset*Sin(angle);
                    a.y=Lerp(a.y-.001f,Rim(a.x)+.004f,v);
                    return a;
                }
                int trim=Model==4?0xbc1335:Model==5?0x14182a:0xcc1423;
                Grid(128,32,2,trim,Inside);
                // Flatten the piping into the liner along the side and bulk it up
                // through the back seam where the layers fold over each other.
                Grid(158,20,3,trim,(u,v)=>{
                    V a=Lip(u);
                    float phi=PI*2*v;
                    float theta=(u-.5f)*PI;
                    float rear=SmoothStep(0,1,(u-.65f)/.33f);
                    float pad=Model==5?.015f:Model==4?.0135f:.0155f;
                    float spread=pad*(1-rear*.24f)*(Cos(phi)-.23f);
                    a.x+=Sin(theta)*spread;
                    a.z+=side*Cos(theta)*spread;
                    a.y+=pad*(.79f*Sin(phi)-.12f);
                    return a;
                });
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
                xyz.Add(Shape(point));
                station.Add(part==1||part==6 ? new Vector2((point.z-Center(point.x))/Max(.00001f,Width(point.x)),Rim(point.x,point.z-Center(point.x))) : Vector2.zero);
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
            if(Model==6)Scutes.Build(this);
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
