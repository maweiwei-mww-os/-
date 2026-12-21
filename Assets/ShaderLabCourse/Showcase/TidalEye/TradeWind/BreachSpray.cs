using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
using V = UnityEngine.Vector3;

namespace ShaderLabCourse.Showcase.TradeWind
{
    // A single static mesh stores launch conditions in the whale's local sea.
    // Scrubbing the leap in either direction gives exactly the same spray.
    internal static class BreachSpray
    {
        public static Mesh Build()
        {
            var origin=new List<V>(28000);
            var corners=new List<Vector2>(28000);
            var jets=new List<Vector4>(28000);
            var detail=new List<Vector2>(28000);
            var faces=new List<int>(68000);

            // Draw drifting vapour, then curling sheets, then separate droplets.
            // The common seed gives each layer the same radial fans.
            for(int layer=0;layer<3;layer++)
            {
                var rng=new System.Random(5381);
                var flecks=new System.Random(145+layer);
                float Pick(float a,float b)=>Lerp(a,b,(float)rng.NextDouble());
                float Roll(float a,float b)=>Lerp(a,b,(float)flecks.NextDouble());

                void Emit(float x,float z,float start,float breadth,float energy,int fans)
                {
                    float phase=Pick(0,2*PI);
                    for(int i=0;i<fans;i++)
                    {
                        float angle=phase+(i+Pick(-.29f,.29f))*2*PI/fans;
                        V radial=new V(Cos(angle),0,Sin(angle));
                        V side=new V(-radial.z,0,radial.x);
                        float lift=energy*Pick(6.2f,10.3f)*(1+.15f*radial.z);
                        float reach=energy*Pick(2.5f,6.5f);
                        float skirt=Pick(.68f,1.55f)*energy;
                        V v=radial*reach+new V(.78f,lift,0);
                        V p=new V(x,start+Pick(-.12f,.21f),z)+radial*(breadth*Pick(.59f,1.03f));

                        if(layer==1)
                        {
                            // A little lateral curvature across each rib keeps a
                            // sheet visible from above and at grazing angles.
                            Grid(p,v,skirt,layer,Roll(0,1),6,7);
                            continue;
                        }
                        int count=layer==0?4:24;
                        for(int j=0;j<count;j++)
                        {
                            V q=p+side*Roll(-skirt,skirt)+V.up*Roll(-.055f,.31f);
                            V velocity=v*Roll(.64f,1.38f)+side*Roll(-1.8f,1.8f);
                            float radius;
                            if(layer==0)
                            {
                                radius=Roll(.83f,1.6f)*energy;
                                velocity.y*=.42f;
                            }
                            else
                            {
                                radius=.027f+.068f*Pow(Roll(0,1),2.8f);
                                // A few long splinters split from the crest.
                                if(j%7==0)velocity.y+=1.4f;
                            }
                            Grid(q,velocity,radius,layer,Roll(0,1),1,1);
                        }
                    }
                }

                // The point of contact travels back along the whale. A forked
                // final impulse follows the two lobes of the fluke.
                Emit(-18.8f,0,2.84f,1.75f,.78f,16);
                Emit(-21.6f,0,3.68f,3.45f,1.00f,22);
                Emit(-24.6f,0,4.62f,2.30f,.74f,17);
                Emit( 27.6f,0,9.83f,2.30f,1.03f,18);
                Emit( 23.4f,0,10.74f,3.72f,1.21f,26);
                Emit( 20.7f,0,11.63f,2.65f,.91f,18);
                for(int s=-1;s<=1;s+=2)
                {
                    Emit(-28.1f,3.32f*s,5.21f,1.43f,.68f,10);
                    Emit( 18.7f,3.44f*s,12.18f,1.66f,.76f,12);
                }
            }
            // Filaments of water peel off the belly. Bake each launch point
            // on the very same arc as the whale, never in view space.
            var fleck=new System.Random(7158);
            float Unit()=>(float)fleck.NextDouble();
            for(int i=0;i<2500;i++)
            {
                float t=4.05f+Unit()*6.42f,x=-10.7f+Unit()*24;
                float z=Unit()*2-1;
                float radius=3.48f*Max(.26f,1-.0034f*(x-4)*(x-4));
                V p=NightPassage.Arc(t).MultiplyPoint3x4(new V(x,-radius*Sqrt(1-z*z),radius*z));
                if(p.y<.35f)continue;
                bool spark=i%6==0;
                var drift=new V(1.17f+Unit()*4.1f,t,z*(1.2f+Unit()*2.1f));
                Grid(p,drift,spark?.29f+Unit()*.32f:.012f+Unit()*.034f,spark?4:3,Unit(),1,1);
            }
            var mesh=new Mesh{name="Whale / parting spray",hideFlags=HideFlags.HideAndDontSave};
            mesh.SetVertices(origin);
            mesh.SetUVs(0,corners);
            mesh.SetUVs(1,jets);
            mesh.SetUVs(2,detail);
            mesh.SetTriangles(faces,0);
            mesh.UploadMeshData(true);
            return mesh;

            void Grid(V p,V speed,float radius,int layer,float seed,int cols,int rows)
            {
                int stride=cols+1;
                for(int j=0;j<=rows;j++)
                for(int i=0;i<=cols;i++)
                {
                    int k=origin.Count;
                    origin.Add(p);
                    corners.Add(new Vector2(i*2f/cols-1,j/(float)rows));
                    jets.Add(new Vector4(speed.x,speed.y,speed.z,radius));
                    detail.Add(new Vector2(layer,seed));
                    if(i==cols || j==rows)continue;
                    faces.Add(k);faces.Add(k+1);faces.Add(k+stride);
                    faces.Add(k+stride);faces.Add(k+1);faces.Add(k+stride+1);
                }
            }
        }
    }
}
