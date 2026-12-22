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
        readonly Dictionary<string,Color32> palette = new Dictionary<string,Color32>();

        public void Face(Vector3 a, Vector3 b, Vector3 c, string color, float wa, float wb, float wc)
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
            pos.Add(a); pos.Add(b); pos.Add(c);
            normals.Add(n); normals.Add(n); normals.Add(n);
            colors.Add(ink); colors.Add(ink); colors.Add(ink);
            flags.Add(new Vector2(wa,0));flags.Add(new Vector2(wb,0));flags.Add(new Vector2(wc,0));
        }
        public void Tri(Vector3 a, Vector3 b, Vector3 c, string color, float wind=0)
        {
            Face(a,b,c,color,wind,wind,wind);
        }
        public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, string color, float wind=0)
        {
            Tri(a,b,c,color,wind); Tri(a,c,d,color,wind);
        }
        public void Box(Vector3 center, Vector3 size, string color, float yaw=0, float tag=0)
        {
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
        }
        public void Rod(Vector3 a,Vector3 b,float radius,string color,int sides=6,float endRadius=-1,float tag=0)
        {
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
        }
        public void Gem(Vector3 center,Vector3 radii,string color,int sides=7)
        {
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
        }
        public Mesh Bake(string label)
        {
            var mesh=new Mesh{name=label,hideFlags=HideFlags.HideAndDontSave,indexFormat=IndexFormat.UInt32};
            mesh.SetVertices(pos);mesh.SetNormals(normals);mesh.SetUVs(0,flags);mesh.SetColors(colors);
            var indices=new int[pos.Count]; for(int i=0;i<indices.Length;i++)indices[i]=i;
            mesh.SetTriangles(indices,0);mesh.UploadMeshData(true);
            return mesh;
        }
    }
}
