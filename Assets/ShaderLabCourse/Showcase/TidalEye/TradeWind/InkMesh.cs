using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace ShaderLabCourse.Showcase.TradeWind
{
    // Pigments are stored in display space so the illustrator's palette stays the same in both project color spaces.
    public sealed class InkMesh
    {
        readonly List<Vector3> pos = new List<Vector3>();
        readonly List<Vector3> normals = new List<Vector3>();
        readonly List<Color32> colors = new List<Color32>();
        readonly List<Vector2> flags = new List<Vector2>();
        // Only known watertight primitives may be back-face culled. The
        // triangle normal of the original illustrations is not a winding rule.
        readonly List<sbyte> sides=new List<sbyte>();
        bool solid;
        internal List<Bounds> Walls;
        Vector3 interior;
        readonly Dictionary<string,Color32> palette = new Dictionary<string,Color32>();

        public void Face(Vector3 a, Vector3 b, Vector3 c, string color, float wa, float wb, float wc,
            Vector3 cloth=default)
        {
            Color32 ink;
            if (!palette.TryGetValue(color,out ink))
            {
                Color parsed;
                if (!ColorUtility.TryParseHtmlString(color.StartsWith("#") ? color : "#"+color, out parsed))
                    throw new System.ArgumentException("Invalid pigment "+color);
                palette[color] = ink = parsed;
            }
            Vector3 n = Vector3.Cross(b-a,c-a).normalized;
            sides.Add(!solid?(sbyte)0:Vector3.Dot(n,a-interior)<0?(sbyte)-1:(sbyte)1);
            pos.Add(a); pos.Add(b); pos.Add(c);
            normals.Add(n); normals.Add(n); normals.Add(n);
            colors.Add(ink); colors.Add(ink); colors.Add(ink);
            flags.Add(new Vector2(wa,cloth.x));flags.Add(new Vector2(wb,cloth.y));flags.Add(new Vector2(wc,cloth.z));
        }
        public void Tri(Vector3 a, Vector3 b, Vector3 c, string color, float wind=0)
        {
            Face(a,b,c,color,wind,wind,wind);
        }
        // The caller supplies an outward wound face of a closed, indexed solid.
        public void SmoothSolidTri(Vector3 a,Vector3 b,Vector3 c,Vector3 na,Vector3 nb,Vector3 nc,string color,float tag)
        {
            Tri(a,b,c,color,tag);
            sides[sides.Count-1]=1;
            int start=normals.Count-3;
            normals[start]=na;normals[start+1]=nb;normals[start+2]=nc;
        }
        public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, string color, float wind=0)
        {
            Tri(a,b,c,color,wind); Tri(a,c,d,color,wind);
        }
        public void Box(Vector3 center, Vector3 size, string color, float yaw=0, float tag=0)
        {
            // Only concrete, stationary volumes. Keep recessed shop fronts,
            // roof planes, glazed openings and deforming foliage out of the list.
            if(Walls!=null && yaw==0 && (tag==0 || tag==-.10f || tag==-.11f) &&
                size.x>2 && size.y>2 && size.z>1.5f)
                Walls.Add(new Bounds(center,size-Vector3.one*.16f));
            solid=tag<=0;interior=center;
            var rot = Quaternion.Euler(0,yaw,0);
            var u=rot*Vector3.right*size.x*.5f;
            var v=Vector3.up*size.y*.5f;
            var w=rot*Vector3.forward*size.z*.5f;
            for(int i=0;i<3;i++)
            {
                for(int j=-1;j<=1;j+=2)
                {
                    Vector3 h=center+j*w;
                    Quad(h-u-v,h+u-v,h+u+v,h-u+v,color,tag);
                }
                var t=u; u=v; v=w; w=t;
            }
            solid=false;
        }
        public void Rod(Vector3 a,Vector3 b,float radius,string color,int sides=6,float endRadius=-1,float tag=0)
        {
            solid=tag<=0;interior=(a+b)*.5f;
            var d=(b-a).normalized;
            var u=Vector3.Cross(d,Mathf.Abs(d.y)>.9f ? Vector3.forward : Vector3.up).normalized;
            var v=Vector3.Cross(d,u);
            if(endRadius<0) endRadius=radius;
            Vector3 p=u;
            for(int i=1;i<=sides;i++)
            {
                float f=2*Mathf.PI*i/sides;
                var q=Mathf.Cos(f)*u+Mathf.Sin(f)*v;
                Quad(a+radius*p,b+endRadius*p,b+endRadius*q,a+radius*q,color,tag);
                Tri(a,a+radius*p,a+radius*q,color,tag);
                if(endRadius>0) Tri(b,b+endRadius*p,b+endRadius*q,color,tag);
                p=q;
            }
            solid=false;
        }
        public void Gem(Vector3 center,Vector3 radii,string color,int sides=7)
        {
            solid=true;interior=center;
            Vector3 Pt(int i,float h)
            {
                float f=2*Mathf.PI*(i+h*.23f)/sides;
                float r=Mathf.Sqrt(Mathf.Max(0,1-h*h));
                return center+Vector3.Scale(radii,new Vector3(Mathf.Cos(f)*r,h,Mathf.Sin(f)*r));
            }
            for(int i=0;i<sides;i++)
            {
                var a=Pt(i,-.47f);var b=Pt(i+1,-.47f);var c=Pt(i+1,.37f);var d=Pt(i,.37f);
                Tri(a,b,Pt(i,-1),color); Quad(a,b,c,d,color); Tri(c,d,Pt(i,1),color);
            }
            solid=false;
        }
        public Mesh Bake(string label,bool spatial=false,bool separateFaces=false)
        {
            var mesh=new Mesh{name=label,hideFlags=HideFlags.HideAndDontSave,indexFormat=IndexFormat.UInt32};
            mesh.SetVertices(pos);mesh.SetNormals(normals);mesh.SetUVs(0,flags);mesh.SetColors(colors);
            if(spatial || separateFaces)Partition(mesh,spatial);
            else
            {
                var indices=new int[pos.Count]; for(int i=0;i<indices.Length;i++)indices[i]=i;
                mesh.SetTriangles(indices,0);
            }
            mesh.UploadMeshData(true);
            return mesh;
        }

        // Partition once, by centroid. Submesh bounds still include every
        // vertex of a spanning face, so large bridges do not pop at cell edges.
        // Pairs contain double-sided faces followed by closed solids.
        void Partition(Mesh mesh,bool spatial)
        {
            var cells=new Dictionary<Vector2Int,List<int>[]>();
            float cellSize=pos.Count>210000?34f:70f;
            for(int i=0;i<pos.Count;i+=3)
            {
                Vector3 center=(pos[i]+pos[i+1]+pos[i+2])/(3*cellSize);
                var key=spatial?new Vector2Int(Mathf.FloorToInt(center.x),Mathf.FloorToInt(center.z)):Vector2Int.zero;
                if(!cells.TryGetValue(key,out var bins))
                {
                    bins=new[]{new List<int>(),new List<int>()};
                    cells.Add(key,bins);
                }
                int side=sides[i/3];
                var list=bins[side==0?0:1];
                list.Add(i);list.Add(i+(side<0?2:1));list.Add(i+(side<0?1:2));
            }
            mesh.subMeshCount=cells.Count*2;
            int index=0;
            foreach(var bins in cells.Values)
                foreach(var bin in bins)
                {
                    mesh.SetTriangles(bin,index,false);
                    if(bin.Count>0)
                    {
                        var block=mesh.GetSubMesh(index);
                        var box=new Bounds(pos[bin[0]],Vector3.zero);
                        foreach(int vertex in bin)box.Encapsulate(pos[vertex]);
                        block.bounds=box;
                        mesh.SetSubMesh(index,block,MeshUpdateFlags.DontRecalculateBounds);
                    }
                    index++;
                }
            mesh.RecalculateBounds();
        }
    }
}
