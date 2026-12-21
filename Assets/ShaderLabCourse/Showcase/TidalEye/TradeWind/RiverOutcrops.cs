using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.Rendering;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector3;

namespace ShaderLabCourse.Showcase.TradeWind
{
    // Boulder 01 by Rico Cilliers, Poly Haven. https://polyhaven.com/a/boulder_01
    // CC0 https://polyhaven.com/license . See Tools/TradeWindTests/RiverOutcrops.cjs.
    internal static class RiverOutcrops
    {
        sealed class Rock
        {
            public readonly V[] positions,normals;
            public readonly int[] indices;
            public Rock(BinaryReader src)
            {
                int count=src.ReadInt32();
                indices=new int[src.ReadInt32()];
                positions=new V[count];
                normals=new V[count];
                for(int i=0;i<count;i++)
                {
                    positions[i]=new V(src.ReadInt16(),src.ReadInt16(),src.ReadInt16())/60000f;
                    normals[i]=new V(src.ReadSByte(),src.ReadSByte(),src.ReadSByte()).normalized;
                }
                for(int i=0;i<indices.Length;i++)indices[i]=src.ReadUInt16();
            }
        }

        public static Mesh Build()
        {
            var mesh=new Mesh{name="River / broken slate headlands",hideFlags=HideFlags.HideAndDontSave};
            var source=Resources.Load<TextAsset>("TradeWind/RiverOutcrops");
            if(!source)
            {
                Debug.LogError("Missing river boulder data");
                return mesh;
            }
            Rock ledge,stone,chip;
            using(var data=new BinaryReader(new MemoryStream(source.bytes)))
            {
                if(data.ReadUInt32()!=0x314f4252)throw new InvalidDataException("Unknown river boulder format");
                ledge=new Rock(data);
                stone=new Rock(data);
                chip=new Rock(data);
            }

            var vertices=new List<V>(62000);
            var normals=new List<V>(62000);
            var faces=new List<int>(400000);
            var colors=new List<Color32>(62000);
            var uv=new List<Vector2>(62000);
            var random=new System.Random(88357);
            float Rand()=>(float)random.NextDouble();
            float Bank(int side,float z)=>RiverValley.Axis(z)+side*RiverValley.Width(z);
            void Place(Rock rock,int side,float x,float z,float size,float yaw,float tilt,float height)
            {
                // Keep the entire outcrop outside the oar sweep, including
                // the narrow starting curve beside the bridge.
                float radius=.84f*size;
                for(int k=-2;k<=2;k++)
                {
                    float station=z+radius*k*.5f;
                    if(side*(Bank(side,station)-x)+radius>RiverValley.Clearance(station)-4.5f)return;
                }
                float y=Max(-.05f*size,RiverValley.Height(x,z));
                V center=new V(x,y-.05f*size,z);
                var turn=Quaternion.Euler(tilt,yaw,side*(Rand()-.55f)*33);
                V scale=new V(.83f+.34f*Rand(),height,1);
                V inv=new V(1/scale.x,1/scale.y,1);
                int offset=vertices.Count;
                float tint=.81f+.19f*Rand();
                for(int i=0;i<rock.positions.Length;i++)
                {
                    V local=rock.positions[i];
                    V p=center+turn*V.Scale(local,scale)*size;
                    vertices.Add(p);
                    normals.Add((turn*V.Scale(rock.normals[i],inv)).normalized);
                    uv.Add(new Vector2(local.z,local.y)*size);
                    float occlusion=tint*Lerp(.65f,1,InverseLerp(-.15f,.17f,(p.y-y)/size));
                    colors.Add(new Color(occlusion,occlusion,occlusion,1));
                }
                foreach(int index in rock.indices)faces.Add(index+offset);
            }

            // A broken ridge emerging under the two large alders. Show the
            // battered end of one slab and the long split face of the next.
            Place(ledge,1,17.1f,32.8f,8.9f,-16,-9,1.05f);
            Place(ledge,1,16.4f,38.7f,5.2f,144,15,.81f);
            Place(ledge,1,19.3f,41.8f,8.3f,111,-23,1.10f);
            Place(ledge,1,26.4f,47.7f,7.7f,52,19,.96f);
            Place(ledge,1,32.2f,52.5f,8.9f,238,11,1.05f);
            Place(stone,1,14.2f,30.7f,4.7f,37,-2,.72f);
            Place(stone,1,14.7f,35.2f,3.2f,84,9,1.14f);
            Place(stone,1,21.8f,46.4f,4.9f,52,12,.79f);

            void Talus(int side,float z,float scale,int chips)
            {
                float x=Bank(side,z)-side*.76f*scale;
                float bearing=170*Rand();
                Place(stone,side,x,z,scale,bearing,Rand()*42-21,.8f+Rand()*.36f);
                Place(stone,side,x+side*.23f*scale,z-scale*.47f,scale*.62f,
                    bearing+135,-17,.75f);
                for(int j=0;j<chips;j++)
                {
                    float along=scale*(Rand()-.54f)*2.1f;
                    float bank=Bank(side,z+along);
                    float r=scale*(.124f+.34f*Rand()*Rand());
                    Place(chip,side,bank-side*scale*(.16f+Rand()*1.2f),z+along,
                        r,Rand()*360,Rand()*49-28,.71f+Rand()*.51f);
                }
            }
            Talus(1,29,4.8f,12);
            Talus(1,38,3.6f,13);
            Talus(1,46,4.8f,10);
            Talus(1,54,3.6f,8);
            Talus(-1,129,7.1f,6);
            Talus(1,241,5.8f,7);
            Talus(-1,473,7.4f,9);
            Talus(-1,579,8.2f,6);
            Talus(1,872,6.9f,8);
            Talus(-1,1083,8.7f,7);
            Talus(1,1211,7.3f,6);

            mesh.indexFormat=vertices.Count>65535?IndexFormat.UInt32:IndexFormat.UInt16;
            mesh.SetVertices(vertices);
            mesh.SetNormals(normals);
            mesh.SetColors(colors);
            mesh.SetUVs(0,uv);
            mesh.SetTriangles(faces,0);
            mesh.UploadMeshData(true);
            return mesh;
        }
    }
}
