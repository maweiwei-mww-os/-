using UnityEngine;
using System.Collections.Generic;
using UnityEngine.Rendering;
using static UnityEngine.Mathf;

// Feed the same panel calls into an off-screen atlas/font compositor. No Desktop or Editor pixels.
internal static class FilmCanvas
{
    public static Color color=Color.white;
    public static Matrix4x4 matrix=Matrix4x4.identity;
    static Material ink;
    static readonly List<Vector3> vert=new List<Vector3>(1024);
    static readonly List<Vector2> uv=new List<Vector2>(1024);
    static readonly List<Color32> tint=new List<Color32>(1024);
    static readonly List<int> tris=new List<int>(1536);
    static readonly List<Mesh> pool=new List<Mesh>();
    static int used;
    static Texture paper;
    static bool glyph;
    static readonly MaterialPropertyBlock block=new MaterialPropertyBlock();
    static CommandBuffer cmd;

    public static void Begin(CommandBuffer frame)
    {
        if(!ink) ink=new Material(Resources.Load<Shader>("InkFilm"));
        color=Color.white; matrix=Matrix4x4.identity;
        used=0; paper=null;cmd=frame;
    }
    static void Bind(Texture texture,bool isType)
    {
        if(paper==texture && glyph==isType) return;
        Flush();
        paper=texture;glyph=isType;
    }
    public static void Flush()
    {
        if(vert.Count==0)return;
        if(used>=pool.Count) {var m=new Mesh();m.MarkDynamic();pool.Add(m);}
        Mesh mesh=pool[used++];
        mesh.Clear();mesh.SetVertices(vert);mesh.SetUVs(0,uv);mesh.SetColors(tint);mesh.SetTriangles(tris,0,false);
        block.SetTexture("_MainTex",paper);
        block.SetFloat("_Glyph",glyph?1:0);
        cmd.DrawMesh(mesh,Matrix4x4.identity,ink,0,0,block);
        vert.Clear();uv.Clear();tint.Clear();tris.Clear();
    }
    public static void RotateAroundPivot(float angle,Vector2 pivot)
    {
        matrix=Matrix4x4.TRS(pivot,Quaternion.Euler(0,0,angle),Vector3.one)*Matrix4x4.Translate(-pivot)*matrix;
    }
    static void Vertex(float x,float y,Vector2 st,Color c)
    {
        vert.Add(matrix.MultiplyPoint3x4(new Vector3(x,y,0)));
        tint.Add(c);uv.Add(st);
    }
    static void Quad(Rect r,Vector2 tl,Vector2 tr,Vector2 br,Vector2 bl,Color c)
    {
        int n=vert.Count;
        Vertex(r.xMin,r.yMin,tl,c);Vertex(r.xMax,r.yMin,tr,c);
        Vertex(r.xMax,r.yMax,br,c);Vertex(r.xMin,r.yMax,bl,c);
        tris.Add(n);tris.Add(n+1);tris.Add(n+2);
        tris.Add(n);tris.Add(n+2);tris.Add(n+3);
    }
    public static void DrawTexture(Rect r,Texture tex)=>DrawTextureWithTexCoords(r,tex,new Rect(0,0,1,1));
    public static void DrawTextureWithTexCoords(Rect r,Texture tex,Rect st)
    {
        Bind(tex,false);
        float l=st.x,b=st.y,t=b+st.height,rr=l+st.width;
        Quad(r,new Vector2(l,t),new Vector2(rr,t),new Vector2(rr,b),new Vector2(l,b),color);
    }
    public static void Label(Rect r,GUIContent text,GUIStyle style)
    {
        string s=text.text;
        var font=style.font;
        int size=style.fontSize;
        if(!font || string.IsNullOrEmpty(s))return;
        font.RequestCharactersInTexture(s,size,FontStyle.Normal);
        float w=0;
        foreach(char ch in s)
            if(font.GetCharacterInfo(ch,out var ci,size,FontStyle.Normal)) w+=ci.advance;
        float x=Round(style.alignment==TextAnchor.MiddleLeft?r.xMin:style.alignment==TextAnchor.MiddleRight?r.xMax-w:r.center.x-w*.5f);
        float y=Round(r.center.y+size*.36f);
        Bind(font.material.mainTexture,true);
        foreach(char ch in s)
        {
            if(!font.GetCharacterInfo(ch,out var ci,size,FontStyle.Normal)) continue;
            Quad(new Rect(x+ci.minX,y-ci.maxY,ci.maxX-ci.minX,ci.maxY-ci.minY),
                ci.uvTopLeft,ci.uvTopRight,ci.uvBottomRight,ci.uvBottomLeft,style.normal.textColor*color);
            x+=ci.advance;
        }
    }
}
