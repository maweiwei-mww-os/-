using System;
using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
using V = UnityEngine.Vector3;

namespace ShaderLabCourse.Showcase.TradeWind
{
    // One continuous body from the peduncle to the rostrum. Surface coordinates
    // live in bind space, so markings stay attached as the flukes flex.
    internal static class SongWhale
    {
        // X, centre height, vertical and lateral radii in metres.
        static readonly Vector4[] Stations={
            new Vector4(-14.8f,.27f,.01f,.01f),new Vector4(-14,.28f,.42f,.78f),
            new Vector4(-12.5f,.27f,.78f,.59f),new Vector4(-11.3f,.24f,1.05f,.61f),
            new Vector4(-9.5f,.1f,1.39f,.89f),new Vector4(-7.4f,.05f,1.99f,1.4f),
            new Vector4(-5,0,2.58f,2.03f),new Vector4(-2.4f,-.03f,3.16f,2.7f),
            new Vector4(.6f,-.06f,3.67f,3.12f),new Vector4(3.6f,.05f,3.87f,3.51f),
            new Vector4(5.7f,.24f,3.77f,3.55f),new Vector4(7.1f,.38f,3.5f,3.45f),
            new Vector4(8.4f,.38f,3.13f,3.24f),new Vector4(10.1f,.25f,2.62f,2.96f),
            new Vector4(12.2f,.2f,2.1f,2.45f),new Vector4(13.7f,.26f,1.6f,1.83f),
            new Vector4(14.51f,.35f,1.05f,1.18f),new Vector4(14.92f,.43f,.51f,.56f),
            new Vector4(15,.46f,0,0)
        };

        static V Body(float u,float a)
        {
            float k=Clamp01(u)*(Stations.Length-1);
            int i=Min((int)k,Stations.Length-2);
            float f=k-i;
            Vector4 b=Stations[i],c=Stations[i+1];
            Vector4 d=c-Stations[Max(0,i-1)],e=Stations[Min(Stations.Length-1,i+2)]-b;
            Vector4 s=b+(c-b)*(f*f*(3-2*f))+.5f*f*(1-f)*(d*(1-f)-e*f);
            float y=Sin(a),z=Cos(a);
            float x=s.x;
            // Slightly flattened crown, raised upper lip and broad throat.
            float head=SmoothStep(0,1,InverseLerp(7,12,x));
            float mouth=.025f+.046f*head;
            float crease=Exp(-Pow(14*(y-mouth),2))*head;
            float width=s.w*(1-.062f*crease-.092f*y*head);
            float crown=(1-.19f*head*Max(0,y))*s.z;
            return new V(x,s.y+y*crown,z*width);
        }

        sealed class Loft
        {
            readonly List<V> positions=new List<V>(), normals=new List<V>();
            readonly List<Vector4> paint=new List<Vector4>();
            readonly List<int> indices=new List<int>();

            // Rings need no split UV seam. Local derivatives give smooth normals
            // across the seam and keep the blunt nose and thin tips round.
            public void Rings(int n,int sides,int material,int side,Func<float,float,V> at)
            {
                int start=positions.Count;
                for(int i=0;i<=n;i++)
                for(int j=0;j<sides;j++)
                {
                    float u=i/(float)n,a=j*2*PI/sides;
                    float v=Clamp(u,.001f,.999f);
                    V dv=at(v+.0005f,a)-at(v-.0005f,a);
                    V da=at(v,a+.013f)-at(v,a-.013f);
                    positions.Add(at(u,a));
                    normals.Add((Vector3.Cross(dv,da)*100000).normalized);
                    paint.Add(new Vector4(material,side,u,Sin(a)));
                    if(i==n)continue;
                    int l=start+i*sides+j,r=start+i*sides+(j+1)%sides;
                    indices.Add(l);indices.Add(l+sides);indices.Add(r);
                    indices.Add(r);indices.Add(l+sides);indices.Add(r+sides);
                }
            }

            public Mesh Finish()
            {
                var whale=new Mesh {name="Whale song / pelagic voyager"};
                whale.SetVertices(positions);
                whale.SetNormals(normals);
                whale.SetUVs(0,paint);
                whale.SetTriangles(indices,0);
                whale.bounds=new Bounds(V.zero,new V(39,25,31));
                whale.UploadMeshData(true);
                return whale;
            }
        }

        public static Mesh Build()
        {
            var mesh=new Loft();
            mesh.Rings(144,88,0,0,Body);
            // Swept dorsal hump, slightly hooked at the tip.
            mesh.Rings(19,16,3,0,(u,a)=>new V(-6.23f-1.5f*u*u+(1-u)*(1.75f-.83f*u)*Cos(a),
                1.84f+1.56f*u+.45f*(1-u)*Cos(a),(.59f-.57f*u)*Sin(a)));
            for(int side=-1;side<=1;side+=2)
            {
                int s=side;
                // Broad, crescent-shaped horizontal flukes with a V notch.
                mesh.Rings(60,24,2,s,(u,a)=>{
                    float leading=-11.72f-4.91f*u*u;
                    float trailing=-15.84f-1.02f*u+.86f*Exp(-58*u*u)+.56f*Sin(PI*u);
                    float tooth=.043f*Sin(122*u)*Sin(PI*u);
                    float chord=Max(0,leading-trailing+tooth);
                    float x=leading-.5f*(1-Cos(a))*chord;
                    return new V(x,.24f+.78f*Sin(PI*u)-.43f*u+.135f*chord*Sin(a),s*(7.31f*u-.052f));
                });
                // A humpback's pectorals are long hydrofoils with tubercles on
                // the leading edge. The roots enter the body below the jaw.
                mesh.Rings(84,24,1,s,(u,a)=>{
                    float wave=Cos(66*u+.9f*Sin(13*u));
                    float edge=.22f*(wave+.36f*wave*wave)*Sin(PI*u)*(1+Cos(a))*.5f;
                    float chord=(1.11f+.49f*Sin(PI*u))*Sqrt(1-u*u);
                    float x=3.87f-4.35f*u-2.9f*u*u+chord*Cos(a)+edge;
                    float y=-.88f-4.17f*u-.82f*Sin(PI*u)+chord*(.36f*Sin(a)-.15f*Cos(a));
                    float z=2.19f+7.82f*u-.74f*u*u+.22f*chord*Sin(a);
                    return new V(x,y,s*z);
                });
                // Raised eye, iris and highlights are painted in object space.
                V eye=Body(11.06f/18,s>0?-.074f:PI+.074f);
                mesh.Rings(28,32,4,s,(u,a)=>{
                    float r=Sin(u*PI);
                    float lid=Cos(u*PI);
                    return eye+new V(.68f*lid,.386f*r*Sin(a)-.065f*lid,
                        s*(.185f*r*Cos(a)-.082f*lid));
                });
                // Rows of sensory nodules across the snout and under the chin.
                for(int j=0;j<3;j++)
                for(int n=0;n<9;n++)
                {
                    float seed=n*2.16f+j*3.86f+.44f*s;
                    float u=(12.79f+.455f*n+.09f*j+.13f*Cos(seed))/18;
                    float a=(j==0?.24f:j==1?1.12f:-.237f)+.107f*Sin(seed)+.028f*n*(j==0?1:-1);
                    V p=Body(u,s>0?a:PI-a);
                    float r=(.079f+.029f*Sin(seed*1.7f))*(j==1?.79f:1);
                    mesh.Rings(7,11,j==2?6:5,s,(f,b)=>p+r*new V(1.42f*Cos(PI*f),.88f*Sin(PI*f)*Sin(b),.72f*Sin(PI*f)*Cos(b)));
                }
            }
            return mesh.Finish();
        }
    }
}
