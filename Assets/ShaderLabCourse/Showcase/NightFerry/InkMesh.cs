using UnityEngine;
using UnityEngine.Rendering;
using System.Collections.Generic;
using static UnityEngine.Mathf;
using V = UnityEngine.Vector3;

namespace NightFerry
{
    // One static batch per material family. Vertex colour is the artist's sRGB swatch.
    internal sealed class InkMesh
    {
        readonly List<V> positions=new List<V>(), normals=new List<V>();
        readonly List<Vector2> paint=new List<Vector2>();
        readonly List<Vector4> rig=new List<Vector4>();
        readonly List<Color32> colours=new List<Color32>();
        readonly List<int> indices=new List<int>();
        public const int MaxLamps=32;
        public readonly Vector4[] lamps=new Vector4[MaxLamps], hues=new Vector4[MaxLamps];
        public int count;

        public int VertexCount => positions.Count;

        // Bind completed pieces in draw order. Only meshes with posed pieces
        // allocate a second UV stream. Unbound vertices keep the rest pose.
        public void Bind(int start,System.Func<V,Vector4> weight)
        {
            if(start<rig.Count || start>positions.Count)
                throw new System.ArgumentOutOfRangeException(nameof(start));
            while(rig.Count<start)rig.Add(Vector4.zero);
            for(int i=start;i<positions.Count;i++)rig.Add(weight(positions[i]));
        }

        static Color32 Tint(int c)=>new Color32((byte)(c>>16),(byte)(c>>8),(byte)c,255);
        public void Light(V center,float radius,int color,float power=1)
        {
            if(count>=MaxLamps){Debug.LogWarning("NightFerry: lamp limit");return;}
            lamps[count]=new Vector4(center.x,center.y,center.z,1/(radius*radius));
            Color c=Tint(color);
            hues[count++]=new Vector4(c.r*power,c.g*power,c.b*power,1);
        }

        void Vertex(V p,V n,Color32 col,float emit,float w)
        {
            positions.Add(p); normals.Add(n); colours.Add(col); paint.Add(new Vector2(emit,w));
        }
        void Index(int i,int j,int k){indices.Add(i);indices.Add(j);indices.Add(k);}
        // The cross product of a hair or filigree triangle can be smaller than
        // Vector3.normalized's cutoff while still having a valid direction.
        static V FaceNormal(V u,V v)
        {
            V n=V.Cross(u,v);
            float area2=n.sqrMagnitude;
            return area2>1e-22f?n/Sqrt(area2):V.up;
        }
        public void Face(V a,V b,V c,V d,int color,float glow,float windA,float windB,float windC,float windD)
        {
            int id=positions.Count;
            var n=FaceNormal(c-a,d-b);
            var col=Tint(color);
            Vertex(a,n,col,glow,windA); Vertex(b,n,col,glow,windB);
            Vertex(c,n,col,glow,windC); Vertex(d,n,col,glow,windD);
            Index(id,id+1,id+2); Index(id,id+2,id+3);
        }
        public void Quad(V a,V b,V c,V d,int color,float glow=0,float wind=0)
            =>Face(a,b,c,d,color,glow,wind,wind,wind,wind);
        public void Tri(V a,V b,V c,int color,float glow=0,float wind=0)
        {
            int id=positions.Count;
            var n=FaceNormal(b-a,c-a);
            var col=Tint(color);
            Vertex(a,n,col,glow,wind); Vertex(b,n,col,glow,wind); Vertex(c,n,col,glow,wind);
            Index(id,id+1,id+2);
        }
        public void Box(V center,V size,int color,float glow=0,float wind=0)
            =>Box(center,size,Quaternion.identity,color,glow,wind);
        public void Box(V center,V size,Quaternion rotation,int color,float glow=0,float wind=0)
        {
            V u=rotation*V.right*size.x*.5f,v=rotation*V.up*size.y*.5f,w=rotation*V.forward*size.z*.5f;
            V a=center-u-v-w,b=a+u*2,c=b+v*2,d=a+v*2;
            w*=2;
            Quad(a,b,c,d,color,glow,wind); Quad(d+w,c+w,b+w,a+w,color,glow,wind);
            Quad(a,a+w,b+w,b,color,glow,wind); Quad(b,b+w,c+w,c,color,glow,wind);
            Quad(c,c+w,d+w,d,color,glow,wind); Quad(d,d+w,a+w,a,color,glow,wind);
        }
        public void Tube(V a,V b,float radiusA,float radiusB,int sides,int color,float glow=0,float wind=0)
        {
            V n=(b-a).normalized;
            V x=V.Cross(n,Abs(n.y)<.9f?V.up:V.forward).normalized, y=V.Cross(n,x),r=x;
            for(int i=1;i<=sides;i++){
                float angle=i*(2*PI/sides);
                V s=x*Cos(angle)+y*Sin(angle);
                Quad(a+r*radiusA,b+r*radiusB,b+s*radiusB,a+s*radiusA,color,glow,wind);
                if(radiusA>.0001f) Tri(a,a+r*radiusA,a+s*radiusA,color,glow,wind);
                if(radiusB>.0001f) Tri(b,b+r*radiusB,b+s*radiusB,color,glow,wind);
                r=s;
            }
        }
        public void Ball(V center,V radii,int sides,int rows,int color,float glow=0,float wind=0)
        {
            for(int j=0;j<rows;j++){
                float angle=PI*(j/(float)rows-.5f), top=angle+PI/rows;
                V P(float u,float v)=>center+V.Scale(radii,new V(Cos(u)*Cos(v),Sin(v),Sin(u)*Cos(v)));
                for(int i=0;i<sides;i++){
                    float a=2*PI*i/sides,b=2*PI*(i+1)/sides;
                    V p=P(a,angle),q=P(b,angle),r=P(b,top),s=P(a,top);
                    if(j==0) Tri(p,r,s,color,glow,wind);
                    else if(j==rows-1) Tri(p,q,r,color,glow,wind);
                    else Quad(p,q,r,s,color,glow,wind);
                }
            }
        }
        // Face generation duplicates corners for pigment and wind. Group just the
        // normal vectors. Two flat index arrays avoid per-vertex allocations, even
        // for the full town. A negative link refers to an earlier group leader.
        void SmoothNormals(float cosLimit)
        {
            int count=positions.Count;
            int mask=NextPowerOfTwo(Max(1,count/2))-1;
            int[] first=new int[mask+1], link=new int[count];
            for(int i=0;i<count;i++)
            {
                V p=positions[i], n=normals[i];
                int key=unchecked((RoundToInt(p.x*4096)*73856093 ^
                    RoundToInt(p.y*4096)*19349663 ^ RoundToInt(p.z*4096)*83492791) & mask);
                for(int j=first[key]-1;j>=0;j=link[j]-1)
                {
                    if((positions[j]-p).sqrMagnitude>4e-8f)continue;
                    V sum=normals[j];
                    float d=V.Dot(sum,n);
                    if(d<=0 || d*d<cosLimit*cosLimit*sum.sqrMagnitude)continue;
                    normals[j]=sum+n;
                    link[i]=~j;
                    break;
                }
                if(link[i]<0)continue;
                link[i]=first[key];
                first[key]=i+1;
            }
            for(int i=0;i<count;i++)
                normals[i]=link[i]<0?normals[~link[i]]:normals[i].normalized;
        }

        public Mesh Bake(string name)
        {
            if(name=="Town and red maple")SmoothNormals(.743145f);
            if(name=="Wandering swordswoman")SmoothNormals(.5f);
            var mesh=new Mesh{indexFormat=IndexFormat.UInt32,hideFlags=HideFlags.HideAndDontSave,name=name};
            mesh.SetVertices(positions);mesh.SetNormals(normals);mesh.SetColors(colours);
            if(rig.Count>0)
            {
                while(rig.Count<positions.Count)rig.Add(Vector4.zero);
                mesh.SetUVs(1,rig);
                rig.Clear();
            }
            mesh.SetUVs(0,paint);mesh.SetTriangles(indices,0);
            mesh.bounds=new Bounds(V.zero,V.one*500);
            mesh.UploadMeshData(true);
            positions.Clear(); normals.Clear(); colours.Clear(); paint.Clear(); indices.Clear();
            return mesh;
        }
    }
}
