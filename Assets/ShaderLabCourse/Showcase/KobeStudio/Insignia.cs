using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
using P=UnityEngine.Vector2;

namespace KobeStudio
{
    // Bake a narrow signed distance field from a hand-fitted cubic outline.
    // Unlike a flat decal, this lets the pigment inherit the material under it.
    internal static class Insignia
    {
        const int W=1024,H=384;
        public static Texture2D Draw(int model)
        {
            var path=new List<P>{new P(.155f,1)};
            void Arc(P a,P b,P c)
            {
                P d=path[path.Count-1];
                for(int i=1;i<=32;i++)
                {
                    float t=i/32f,v=1-t;
                    path.Add(v*v*v*d+3*v*v*t*a+3*v*t*t*b+t*t*t*c);
                }
            }
            Arc(new P(.08f,.43f),new P(.144f,.342f),new P(.288f,.403f));
            Arc(new P(.48f,.485f),new P(.821f,.807f),new P(1,.966f));
            Arc(new P(.76f,.703f),new P(.483f,.344f),new P(.246f,.082f));
            Arc(new P(.006f,-.16f),new P(-.09f,.248f),new P(.155f,1));
            float x=model==4?.433f:model==5?.445f:.416f;
            float y=model==4?.122f:model==5?.141f:.151f;
            float w=model==4?.406f:model==5?.343f:.396f;
            float h=model==4?.125f:model==5?.116f:.137f;
            var data=new byte[W*H];
            P Point(P p)=>new P(x+p.x*w,y+h*p.y);
            for(int row=0;row<H;row++)
            {
                float py=(row+.5f)/2048+.106f;
                int offset=row*W;
                for(int i=1;i<path.Count;i++)
                {
                    P a=Point(path[i-1]),b=Point(path[i]),d=b-a;
                    if((py<a.y)!=(py<b.y))
                    {
                        float cross=a.x+d.x*(py-a.y)/d.y;
                        int until=Clamp(RoundToInt((cross-.35f)*2048),0,W);
                        for(int k=0;k<until;k++)data[offset+k]=(byte)(255-data[offset+k]);
                    }
                }
                const float band=.009f;
                for(int i=1;i<path.Count;i++)
                {
                    P a=Point(path[i-1]),b=Point(path[i]),d=b-a;
                    if(py<Min(a.y,b.y)-band || py>Max(a.y,b.y)+band)continue;
                    int start=Max(0,FloorToInt((Min(a.x,b.x)-.35f-band)*2048));
                    int stop=Min(W,CeilToInt((Max(a.x,b.x)-.35f+band)*2048));
                    for(int k=start;k<stop;k++)
                    {
                        P q=new P((k+.5f)/2048+.35f,py)-a;
                        float distance=(q-d*Clamp01(P.Dot(q,d)/d.sqrMagnitude)).magnitude;
                        int e=Clamp(RoundToInt(127*distance/band),0,127);
                        byte val=data[offset+k];
                        data[offset+k]=(byte)(val<128?Max(val,127-e):Min(val,128+e));
                    }
                }
            }
            var tex=new Texture2D(W,H,TextureFormat.R8,false,true){name="Contour",wrapMode=TextureWrapMode.Clamp};
            tex.SetPixelData(data,0);
            tex.Apply(false,true);
            return tex;
        }
    }
}
