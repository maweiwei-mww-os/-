using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector3;
using Section=UnityEngine.Vector4;

namespace ShaderLabCourse.Showcase.TradeWind
{
    // Indexed patches for the courier. UV0.x identifies a material, UV0.y follows the grain.
    // Across a closed patch the first and last columns share vertices, including their normals.
    internal sealed class SunTailor
    {
        readonly List<V> vertices=new List<V>();
        readonly List<V> normals=new List<V>();
        readonly List<Color32> ink=new List<Color32>();
        readonly List<Vector2> grain=new List<Vector2>();
        readonly List<int> indices=new List<int>();
        static readonly V X=V.right,Y=V.up,Z=V.forward;
        public const float Tau=PI*2;

        public Mesh Bake(string name)
        {
            var result=new Mesh {name="Dawn courier / "+name,hideFlags=HideFlags.HideAndDontSave,
                indexFormat=vertices.Count>=65535?IndexFormat.UInt32:IndexFormat.UInt16};
            result.SetVertices(vertices); result.SetColors(ink);
            result.SetUVs(0,grain); result.SetNormals(normals);
            result.SetTriangles(indices,0);
            result.UploadMeshData(true);
            return result;
        }

        public static Color32 Dye(int rgb)=>new Color32((byte)(rgb>>16),(byte)(rgb>>8),(byte)rgb,255);
        public void Patch(int rgb,int tag,int steps,int rows,Func<float,float,V> point,
            bool closed=false,int end=-1,Func<float,float,float> gradient=null)
        {
            int start=vertices.Count,width=closed?steps:steps+1;
            Color32 baseColor=Dye(rgb), tip=end<0?baseColor:Dye(end);
            for(int y=0;y<=rows;y++)
            for(int x=0;x<width;x++)
            {
                float u=(float)x/steps,v=(float)y/rows;
                vertices.Add(point(u,v));
                ink.Add(Color32.Lerp(baseColor,tip,gradient==null?v:gradient(u,v)));
                grain.Add(new Vector2(tag,v));
            }
            for(int y=0;y<=rows;y++)
            for(int x=0;x<width;x++)
            {
                int a=start+y*width+x;
                int right=x+1<width?a+1:closed?a+1-width:a;
                int left=x>0?a-1:closed?a+width-1:a;
                V du=vertices[right]-vertices[left];
                V dv=vertices[y==rows?a:a+width]-vertices[y==0?a:a-width];
                V n=V.Cross(du,dv);
                float q=n.sqrMagnitude;
                normals.Add(q>1e-17f?n/Sqrt(q):Y);
                if(y==rows || right==a)continue;
                indices.Add(a);indices.Add(right);indices.Add(a+width);
                indices.Add(right);indices.Add(right+width);indices.Add(a+width);
            }
        }

        // Each station is (half-width, height, half-depth, centre Z). Hermite interpolation
        // follows the volume of the muscles and the rolled hems without angular banding.
        public void Loft(int rgb,int tag,int sides,params Section[] stations)
        {
            int n=stations.Length-1;
            Section Profile(float v)
            {
                int j=Min(n-1,(int)(v*n));
                float t=v*n-j;
                Section a=stations[Max(j-1,0)],b=stations[j],c=stations[j+1],d=stations[Min(j+2,n)];
                return b+.5f*t*((c-a)+t*((2*a-5*b+4*c-d)+t*(-a+3*b-3*c+d)));
            }
            Patch(rgb,tag,sides,2*n,(u,v)=>
            {
                Section p=Profile(v);
                return new V(Max(.001f,p.x)*Sin(u*Tau),p.y,p.w+Max(.001f,p.z)*Cos(u*Tau));
            },true);
        }

        public void Oval(V center,V radii,int rgb,int tag,int sides=10)
        {
            Patch(rgb,tag,sides,Max(5,sides/2),(u,v)=>
            {
                float a=(v-.5f)*(PI-.008f);
                float r=Cos(a);
                return center+new V(r*radii.x*Sin(u*Tau),radii.y*Sin(a),r*radii.z*Cos(u*Tau));
            },true);
        }

        // Parallel transport avoids a discontinuity when a strand turns past vertical.
        public void Thread(int rgb,int tag,int steps,float radius,Func<float,V> curve,
            float tip=-1,int sides=5)
        {
            if(tip<0)tip=radius;
            V tangent=Y,a=X,b=Z,center=V.zero;
            Patch(rgb,tag,sides,steps,(u,v)=>
            {
                if(u==0)
                {
                    center=curve(v);
                    float h=.42f/steps;
                    tangent=(curve(Min(1,v+h))-curve(Max(0,v-h))).normalized;
                    if(v==0)a=Abs(tangent.y)>.87f?X:Y;
                    a=V.ProjectOnPlane(a,tangent).normalized;
                    b=V.Cross(tangent,a);
                }
                return center+Lerp(radius,tip,v)*(a*Cos(u*Tau)+b*Sin(u*Tau));
            },true);
        }
        public void Link(V a,V b,float r,int rgb,int tag,float end=-1,int sides=7)
            =>Thread(rgb,tag,1,r,t=>V.Lerp(a,b,t),end,sides);
        public void Ring(V p,V a,V b,float r,int rgb,int tag,int steps=24)
            =>Thread(rgb,tag,steps,r,t=>p+a*Sin(t*Tau)+b*Cos(t*Tau));
    }
}
