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
        struct FaceInfo
        {
            public Vector2 Anchor;
            public int Building;
            public sbyte Side;
            public byte Levels;
        }
        readonly List<FaceInfo> faces=new List<FaceInfo>();
        byte levels=7;
        Vector3? anchor;
        int building,buildingCount,landmark;
        internal int LandmarkCell {get;private set;}=-1;
        // Scopes apply to complete components. A replacement and its original
        // share the same cell even when their triangles cross a grid boundary.
        public readonly struct Layer : System.IDisposable
        {
            readonly InkMesh owner;
            readonly byte previous;
            readonly Vector3? origin;
            readonly int building;
            internal Layer(InkMesh mesh)
            {owner=mesh;previous=mesh.levels;origin=mesh.anchor;building=mesh.building;}
            public void Dispose(){owner.levels=previous;owner.anchor=origin;owner.building=building;}
        }
        // A house has its own visibility bounds. Its windows, eaves and
        // replacement parts cannot switch independently across a cell seam.
        internal Layer Building(bool track=false)
        {
            var state=new Layer(this);
            building=++buildingCount;
            if(track)landmark=building;
            return state;
        }
        public Layer Group(Vector3 center)
        {
            var state=new Layer(this);
            anchor=center;
            return state;
        }
        public Layer Detail(int maxLevel,int minLevel=0)
        {
            if(minLevel<0 || maxLevel>2 || minLevel>maxLevel)
                throw new System.ArgumentOutOfRangeException(nameof(maxLevel));
            var state=new Layer(this);
            levels&=(byte)((2<<maxLevel)-(1<<minLevel));
            return state;
        }
        // Only small, self-contained decorations qualify for the default
        // cutoffs. Long ropes, whole walls and authored replacements survive.
        byte Ornament(float width,float length)
        {
            byte previous=levels;
            if(levels==7 && !anchor.HasValue && length<3.6f)
                levels=(byte)(width<.075f && length<1.9f?1:width<.165f?3:7);
            return previous;
        }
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
            var at=anchor??(solid?interior:(a+b+c)/3);
            faces.Add(new FaceInfo{Anchor=new Vector2(at.x,at.z),Levels=levels,Building=building,
                Side=!solid?(sbyte)0:Vector3.Dot(n,a-interior)<0?(sbyte)-1:(sbyte)1});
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
            int index=faces.Count-1;
            var face=faces[index];face.Side=1;faces[index]=face;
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
            float longest=Mathf.Max(size.x,Mathf.Max(size.y,size.z));
            float median=size.x+size.y+size.z-longest-Mathf.Min(size.x,Mathf.Min(size.y,size.z));
            var saved=Ornament(median,longest);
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
            solid=false;levels=saved;
        }
        public void Rod(Vector3 a,Vector3 b,float radius,string color,int sides=6,float endRadius=-1,float tag=0)
        {
            var saved=Ornament(2*Mathf.Max(radius,endRadius),(a-b).magnitude);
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
            solid=false;levels=saved;
        }
        public void Gem(Vector3 center,Vector3 radii,string color,int sides=7)
        {
            float diameter=2*Mathf.Max(radii.x,Mathf.Max(radii.y,radii.z));
            var saved=Ornament(diameter,diameter);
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
            solid=false;levels=saved;
        }
        public Mesh Bake(string label,bool spatial=false,bool separateFaces=false)
        {
            var mesh=new Mesh{name=label,hideFlags=HideFlags.HideAndDontSave,indexFormat=IndexFormat.UInt32};
            mesh.SetVertices(pos);mesh.SetNormals(normals);mesh.SetUVs(0,flags);mesh.SetColors(colors);
            if(spatial || separateFaces)Partition(mesh,spatial);
            else
            {
                var indices=new List<int>(pos.Count);
                for(int i=0;i<faces.Count;i++)
                    if((faces[i].Levels&1)!=0)
                    {indices.Add(3*i);indices.Add(3*i+1);indices.Add(3*i+2);}
                mesh.SetTriangles(indices,0);
            }
            mesh.UploadMeshData(true);
            return mesh;
        }

        // Each static cell shares one vertex buffer and three pairs of index
        // ranges. Each pair stores open sheets first, closed solids second.
        internal const int Stride=6;
        void Partition(Mesh mesh,bool spatial)
        {
            var cells=new Dictionary<Vector2Int,List<int>[]>();
            float cellSize=pos.Count>210000?34f:70f;
            for(int i=0;i<pos.Count;i+=3)
            {
                var f=faces[i/3];
                if(f.Levels==0)continue;
                var key=f.Building!=0?new Vector2Int(int.MinValue,f.Building):
                    spatial?new Vector2Int(Mathf.FloorToInt(f.Anchor.x/cellSize),
                    Mathf.FloorToInt(f.Anchor.y/cellSize)):Vector2Int.zero;
                if(!cells.TryGetValue(key,out var bins))
                {
                    bins=new List<int>[Stride];
                    for(int j=0;j<Stride;j++)bins[j]=new List<int>();
                    cells.Add(key,bins);
                }
                for(int lod=0;lod<3;lod++)
                {
                    if((f.Levels&(1<<lod))==0)continue;
                    var list=bins[2*lod+(f.Side==0?0:1)];
                    list.Add(i);list.Add(i+(f.Side<0?2:1));list.Add(i+(f.Side<0?1:2));
                }
            }
            mesh.subMeshCount=cells.Count*Stride;
            int index=0;
            foreach(var entry in cells)
            {
                var bins=entry.Value;
                if(entry.Key.x==int.MinValue && entry.Key.y==landmark)LandmarkCell=index/Stride;
                for(int side=0;side<2;side++)
                {
                    // Union the bounds of all alternatives. LOD changes must
                    // never change frustum/occlusion classification.
                    Bounds box=default;
                    bool first=true;
                    for(int slot=side;slot<Stride;slot+=2)
                    {
                        var bin=bins[slot];
                        mesh.SetTriangles(bin,index+slot,false);
                        foreach(int vertex in bin)
                        {
                            if(first){box=new Bounds(pos[vertex],Vector3.zero);first=false;}
                            else box.Encapsulate(pos[vertex]);
                        }
                    }
                    if(first)continue;
                    for(int slot=side;slot<Stride;slot+=2)
                    {
                        var part=mesh.GetSubMesh(index+slot);
                        part.bounds=box;
                        mesh.SetSubMesh(index+slot,part,MeshUpdateFlags.DontRecalculateBounds);
                    }
                }
                index+=Stride;
            }
            mesh.RecalculateBounds();
        }
    }
}
