using UnityEngine;
using UnityEngine.Rendering;
using System.Collections.Generic;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector3;

namespace ShaderLabCourse.Showcase.TradeWind
{
    // The trailing ripples use the same world coordinates as the swimming birds.
    internal sealed class RiverWildlife
    {
        public readonly Mesh swan,young,lilies;
        public readonly Vector4[] track=new Vector4[4];

        public RiverWildlife()
        {
            swan=new Shapes().Bird(false);
            young=new Shapes().Bird(true);
            lilies=new Shapes().WaterGarden();
        }
        public void Swim(float t,V boat)
        {
            for(int j=0;j<track.Length;j++)
            {
                float phase=(t-j*1.28f-(j>0?.83f:0))*.103f;
                float x=-6.1f+4.9f*Sin(phase),z=17.2f-6.46f*Cos(phase);
                if(j>0){x+=.067f*Sin(2*t+j);z+=.29f*Cos(j*3.5f);}
                Vector2 v=new Vector2(4.9f*Cos(phase),6.46f*Sin(phase)).normalized;
                Vector2 fromBoat=new Vector2(x-boat.x,z-boat.z);
                // Keep them on the flower bank side of a passing boat.
                float gap=1-SmoothStep(0,1,InverseLerp(1.9f,8.3f,fromBoat.magnitude));
                x+=gap*(4.9f*TanhSign(fromBoat.x*.56f));
                z+=gap*2.14f;
                float shore=-RiverValley.Axis(z)-RiverValley.Width(z);
                x=Max(x,shore+3.6f);
                track[j]=new Vector4(x,z,v.x,v.y);
            }
        }
        static float TanhSign(float x)=>x/Sqrt(.37f+x*x);
        public Matrix4x4 Pose(int index,float time)
        {
            var s=track[index];
            float bob=Sin(time*2.37f-index);
            return Matrix4x4.TRS(new V(s.x,bob*.013f,s.y),
                Quaternion.Euler(1.4f*bob,Atan2(s.z,s.w)*Rad2Deg,bob*.93f),V.one);
        }

        sealed class Shapes
        {
            readonly List<V> point=new List<V>();
            readonly List<Color32> colors=new List<Color32>();
            readonly List<int> faces=new List<int>();
            readonly System.Random rng=new System.Random(75121);
            float U()=>(float)rng.NextDouble();
            static Color Paint(int rgb,float light=1)=>new Color(((rgb>>16)&255)*light/255f,((rgb>>8)&255)*light/255f,(rgb&255)*light/255f);
            void Grid(int w,int h,System.Func<float,float,V> shape, Color dye,float shade=.77f)
            {
                for(int j=0;j<=h;j++)
                for(int i=0;i<=w;i++)
                {
                    float u=i/(float)w,v=j/(float)h;
                    int a=point.Count;
                    point.Add(shape(u,v));
                    colors.Add(Color.Lerp(dye*shade,dye,v));
                    if(i==0||j==0)continue;
                    faces.Add(a-w-2);faces.Add(a-w-1);faces.Add(a);
                    faces.Add(a-w-2);faces.Add(a);faces.Add(a-1);
                }
            }
            void Oval(V p,V r,Color dye,int count=12)
            {
                Grid(count,count/2,(u,v)=>{
                    float a=(v-.5f)*3.134f;
                    return p+V.Scale(r,new V(Cos(a)*Sin(2*PI*u),Sin(a),Cos(a)*Cos(2*PI*u)));
                },dye);
            }
            Mesh Finish(string label)
            {
                var m=new Mesh{name=label,hideFlags=HideFlags.HideAndDontSave};
                if(point.Count>65535)m.indexFormat=IndexFormat.UInt32;
                m.SetVertices(point);m.SetColors(colors);m.SetTriangles(faces,0);
                m.RecalculateNormals();m.UploadMeshData(true);return m;
            }
            public Mesh Bird(bool chick)
            {
                Color feather=Paint(chick?0xb3a693:0xeae6d9), eye=Paint(0x18151a);
                float size=chick?.43f:1;
                Grid(26,23,(u,v)=>{
                    float a=u*2*PI,r=Pow(Sin(v*3.1415f),.64f);
                    return size*new V(.252f*r*Cos(a),.082f+.245f*r*Sin(a)+.232f*Pow(1-v,5),v*1.25f-.721f);
                },feather);
                for(int s=-1;s<=1;s+=2)
                for(int k=0;k<12;k++)
                {
                    float t=k/11f;
                    Grid(6,8,(u,v)=>{
                        float w=(u-.5f)*.119f*Sqrt(Sin(PI*.999f*v));
                        return size*new V(s*(.242f-.131f*t*t-.144f*v*v+.023f*Sin(PI*u)),
                            .135f+.178f*t+.103f*v+.086f*Sin(PI*(v*.86f+.07f))+w*.76f,
                            .315f-.218f*t-.917f*v+.042f*w);
                    },Color.Lerp(feather,Paint(0xffffff),.18f*t),.65f);
                }
                V Neck(float v)=>size*new V(.044f*Sin(4*v),.147f+v*(chick?.45f:.688f),
                    .389f+.26f*v+.122f*Sin(2*PI*v-.28f));
                Grid(16,36,(u,v)=>{
                    V n=(Neck(v+.001f)-Neck(v-.001f)).normalized;
                    float r=size*(.076f+.073f*Pow(1-v,5)+.025f*Pow(v,6));
                    return Neck(v)+r*(V.right*Cos(2*PI*u)+V.Cross(n,V.right).normalized*Sin(2*PI*u));
                },feather,.68f);
                V head=Neck(1)+size*new V(0,.016f,.049f);
                Oval(head,size*new V(.103f,.112f,.137f),feather,18);
                Oval(head+size*new V(0,-.02f,.116f),size*new V(.078f,.061f,.044f),eye);
                for(int s=-1;s<=1;s+=2)Oval(head+size*new V(s*.083f,.005f,.076f),size*new V(.015f,.017f,.023f),eye);
                Grid(12,8,(u,v)=>head+size*new V((.057f-.018f*v)*Sin(PI*2*u),
                    -.021f-.064f*v+(.042f-.024f*v)*Cos(PI*2*u),.131f+.14f*v),chick?eye:Paint(0xe46c23));
                return Finish(chick?"Orchard / cygnet":"Orchard / river swan");
            }
            public Mesh WaterGarden()
            {
                foreach(float z in new[]{17f,27f,37f,52f,72f,134f,202f,323f,447f,516f,819f,1065f,1260f})
                {
                    int side=z<122 || U()<.5f?-1:1;
                    for(int n=0;n<5;n++)
                    {
                        float along=z+U()*10;
                        float shore=-RiverValley.Axis(along)+side*RiverValley.Width(along);
                        float x=shore-side*(1.4f+6.4f*U());
                        for(int k=0;k<18;k++)
                        {
                            float spin=PI*2*U(),r=.13f+.151f*U(),d=Sqrt(U())*1.8f;
                            V p=new V(x+Cos(spin)*d,.014f+U()*.018f,along+Sin(spin)*d);
                            Grid(14,2,(u,v)=>{
                                float a=u*5.98f+spin;
                                return p+r*new V(Cos(a)*v,.038f*Sin(3*a)*v+.111f*v*v,.92f*Sin(a)*v);
                            },Color.Lerp(Paint(0x356134),Paint(0x93ab41),U()),.67f);
                            if(U()>.139f)continue;
                            for(int j=0;j<10;j++)
                            {
                                float a=j*2.39996f;
                                V radial=new V(Cos(a),0,Sin(a)),cross=V.Cross(V.up,radial);
                                float length=.134f-.004f*j;
                                Grid(2,4,(u,v)=>p+length*(radial*v+cross*(u-.5f)*Sin(v*PI)*.64f)+
                                    V.up*(.021f+.086f*v*v+j*.009f*v),j<5?Paint(0xfbb1bd):Paint(0xfff0eb),.73f);
                            }
                            Oval(p+.085f*V.up,V.one*.045f,Paint(0xfbb732),6);
                        }
                    }
                }
                return Finish("Orchard / flowering water lilies");
            }
        }
    }
}
