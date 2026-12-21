using UnityEngine;
using UnityEngine.Rendering;
using System.Collections.Generic;
using static UnityEngine.Mathf;
using V = UnityEngine.Vector3;

namespace ShaderLabCourse.Showcase.TradeWind
{
    // Metres, Y up. Navigation, banks and the planted forest share one continuous river.
    internal sealed class RiverValley
    {
        public readonly Mesh ground, firs, stones, birds;
        public readonly Texture2D needles;
        public readonly Matrix4x4 keep = Matrix4x4.TRS(new V(113,36,411),Quaternion.Euler(0,18,0),V.one);
        public const float Start=-159,End=1440;
        static float N(float x,float z)=>PerlinNoise(x+134.37f,z+86.91f)-.475f;
        static float S(float a,float b,float v)=>SmoothStep(0,1,InverseLerp(a,b,v));
        static float Hump(float x)=>Exp(-x*x);
        public static float Axis(float z)=>36*Sin(z*.0073f)-48*Sin(z*.00395f)+90*S(620,1100,z);
        public static float Width(float z)=>84+16*Sin(z*.017f)+19*Sin(z*.008f+.4f)+27*Hump((z-1200)/160);
        // At the narrows the shoulder of bare rock rises directly from the water.
        static float Height(float x,float z)
        {
            float bank=Abs(x-Axis(z))-Width(z)+12*N(z*.033f,x*.022f)+19*N(.009f*x,.013f*z);
            float end=Max(-z-245,z-1520);
            float d=Max(bank,end);
            float foot=S(-3,95,d);
            float high=S(240,1130,d);
            float spur=Hump((x-113)/81)*Hump((z-411)/84);
            float f=N(x*.004f,z*.005f);
            float steep=.29f+S(-.16f,.34f,f)*.70f;
            steep+=1.22f*Hump((z-158)/91)*S(-42,-135,x);
            steep+=1.38f*Hump((z-785)/105)*S(90,171,x);
            float side=Min(d,285)*steep*(1-.39f*Hump((z-538)/211)*S(171,311,x));
            float u=x+64*N(x/157,z/194),v=z+59*N(z/236,x/129);
            float folded=Abs(N(u*.0018f,v*.0018f));
            float ice=1-.89f*folded-.41f*Abs(N(u*.0043f,v*.0043f))-.19f*Abs(N(u*.0082f,v*.0082f));
            float crown=Hump((x+300)/570)*Hump((z-2610)/440)+.65f*Hump((x-560)/335)*Hump((z-2350)/363);
            float ranges=97+ice*(491+462*crown+485*N(x/764,z/942))+138*N(z/262,x/321);
            float ridges=70*N(u/78,v/111)+25*N(x/31,z/44)+8*N(x/11,z/13);
            float shore=Lerp(d*.26f,side+foot*(ridges+22*f),S(-3,51,d));
            shore=Lerp(shore,ranges+.74f*ridges,high);
            shore=Lerp(shore,16+9*spur+Min(0,d),S(.32f,.70f,spur));
            if(d>0)shore=Max(shore,Min(11,.18f*d));
            return shore+1.63f*N(x/4,z/4);
        }
        static Mesh Surface(string label,List<V> points,List<int> indices,List<Color32> colors=null,List<Vector2> uv=null)
        {
            var m=new Mesh{name=label,indexFormat=IndexFormat.UInt32,hideFlags=HideFlags.HideAndDontSave};
            m.SetVertices(points);m.SetTriangles(indices,0);
            if(colors!=null)m.SetColors(colors);
            if(uv!=null)m.SetUVs(0,uv);
            if(uv==null)m.RecalculateNormals();
            m.UploadMeshData(true);
            return m;
        }
        readonly System.Random rng=new System.Random(9172);
        float U()=> (float)rng.NextDouble();
        public RiverValley()
        {
            var verts=new List<V>(370000);
            var tris=new List<int>(2150000);
            var trees=new List<V>();
            var cards=new List<int>();
            var atlas=new List<Vector2>();
            var pigment=new List<Color32>();
            var rocks=new List<V>();
            var faces=new List<int>();
            // Nonuniform grid: sub-two metre banks, broad cells beyond the snow line.
            var xs=new List<float>{0};
            var zs=new List<float>();
            for(float x=2.4f;x<4200;x+=2.4f+Max(0,x-145)*.022f)xs.Add(x);
            for(float z=-3300;z<4800;z+=3.2f+Max(0,Max(-z-216,z-1540))*.014f)zs.Add(z);
            foreach(int sign in new[]{-1,1})
            {
                int start=verts.Count;
                for(int j=0;j<zs.Count;j++)
                for(int i=0;i<xs.Count;i++)
                {
                    float x=xs[i]*sign,z=zs[j];
                    if(i>0)
                    {
                        x+=(U()-.5f)*(xs[i]-xs[i-1])*.69f;
                        if(j>0)z+=(U()-.5f)*Min(3,zs[j]-zs[j-1])*.65f;
                    }
                    float y=Height(x,z);
                    int a=verts.Count,b=a-xs.Count;
                    verts.Add(new V(x,y,z));
                    if(i>0 && j>0)
                    {
                        int c=sign>0?a-1:b,e=sign>0?b:a-1;
                        tris.Add(b-1);tris.Add(c);tris.Add(a);
                        tris.Add(b-1);tris.Add(a);tris.Add(e);
                    }
                    if(y<-.9f || y>326 || Abs(x)>552 || z< -620 || z>1820)continue;
                    if(y<3.7f && U()<.49f)
                    {
                        float r=.29f+2.74f*Pow(U(),4);
                        Boulder(new V(x,y-.23f*r,z),r,rocks,faces);
                    }
                    if(y<1 || U()>.46f || a<=start+xs.Count || i==0)continue;
                    float scatter=N(x*.022f,z*.017f)+.44f*N(z*.06f,x*.092f);
                    float slope=Abs(verts[a-1].y-y)/(xs[i]-xs[i-1])+Abs(verts[b].y-y)/(zs[j]-zs[j-1]);
                    if(slope>1.85f || scatter<-.35f || U()>.83f+scatter*.68f-y*.0018f || ((x-113)*(x-113)+(z-411)*(z-411)<2600))continue;
                    float h=(5+13*U())*(1+scatter*.68f);
                    var pos=new V(x,y-1.28f,z);
                    float yellow=SmoothStep(0,1,InverseLerp(.12f,.53f,scatter+.28f*U()));
                    Color32 tone=new Color(.155f+.089f*U()+.24f*yellow,.224f+.104f*U()+.12f*yellow,.157f+.046f*U(),1);
                    float direction=PI*U();
                    int style=rng.Next(4);
                    for(int k=0;k<2;k++)
                    {
                        V half=new V(Cos(direction),0,Sin(direction))*(h*(.164f+.112f*U()));
                        direction+=PI*.5f;
                        int q=trees.Count;
                        trees.Add(pos-half);trees.Add(pos+half);
                        trees.Add(pos-half+V.up*h);trees.Add(pos+half+V.up*h);
                        for(int l=0;l<4;l++)
                        {
                            pigment.Add(tone);
                            atlas.Add(new Vector2((style+((l&1)==0?.01f:.99f))*.25f,l/2));
                        }
                        cards.Add(q);cards.Add(q+2);cards.Add(q+1);
                        cards.Add(q+1);cards.Add(q+2);cards.Add(q+3);
                    }
                }
            }
            ground=Surface("High river / glacial basin",verts,tris);
            firs=Surface("High river / fir stands",trees,cards,pigment,atlas);
            stones=Surface("High river / fractured banks",rocks,faces);
            needles=Spruce();
            birds=Flock();
        }

        void Boulder(V p,float r,List<V> v,List<int> indices)
        {
            float rot=U()*PI,s=.53f+.62f*U(),h=.44f+.89f*U();
            int a=v.Count;
            for(int j=0;j<=3;j++)for(int i=0;i<6;i++)
            {
                float t=rot+i*PI/3+.22f*U();
                float w=(j==3?.08f:j==2?.75f:1)*(.79f+.4f*U());
                v.Add(p+r*new V(w*Cos(t),h*((j-1)*.52f+.28f*U()),s*w*Sin(t)));
                if(j==3)continue;
                int b=a+j*6+i,c=a+j*6+(i+1)%6;
                indices.Add(b);indices.Add(b+6);indices.Add(c);
                indices.Add(c);indices.Add(b+6);indices.Add(c+6);
            }
        }

        // Four branch hierarchies, with light values baked into the needles.
        Texture2D Spruce()
        {
            const int width=768,height=512;
            var pixels=new Color32[width*height];
            void Stroke(float x,float y,float dx,float dy,float r,float tone)
            {
                int count=1+(int)(1.25f*Max(Abs(dx),Abs(dy)));
                for(int k=0;k<=count;k++)
                {
                    float u=(float)k/count;
                    int a=(int)(x+dx*u),b=(int)(y+dy*u),w=(int)(r*(1-u*.8f));
                    for(int j=b-w;j<=b+w;j++)for(int i=a-w;i<=a+w;i++)
                    {
                        if(i<0 || j<0 || i>=width || j>=height)continue;
                        byte shade=(byte)(230*Clamp01(tone+u*.21f));
                        pixels[i+j*width]=new Color32(shade,shade,shade,255);
                    }
                }
            }
            for(int tree=0;tree<4;tree++)
            {
                int x=96+192*tree;
                Stroke(x,0,0,508,3,.27f);
                for(int i=0;i<183;i++)
                {
                    float u=i/183f,y=46+u*461;
                    float span=(4+82*Pow(1-u,1.04f))*(.47f+.53f*U())*(U()<.5f?-1:1);
                    float tilt=Abs(span)*(-.72f+.68f*U()+.28f*u);
                    float light=.11f+.58f*U()+.21f*u;
                    Stroke(x,y,span,tilt,1.9f,light);
                    for(int j=0;j<25;j++)
                    {
                        float f=U(),start=x+span*f,h=y+tilt*f;
                        float l=(14+U()*21)*(1-u*.76f)*(1-.63f*f);
                        float dx=l*(U()-.39f)*Sign(span),dy=l*(U()-.65f);
                        Stroke(start,h,dx,dy,1.43f,light);
                        for(int k=0;k<6;k++)
                        {
                            float a=U();
                            Stroke(start+dx*a,h+dy*a,7*U()-3.5f,9*U()-3,0,light+.2f*U());
                        }
                    }
                }
            }
            var image=new Texture2D(width,height,TextureFormat.RGBA32,true,true)
                {name="Spruce boughs",wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Trilinear,hideFlags=HideFlags.HideAndDontSave};
            image.SetPixels32(pixels);image.Apply(true,true);
            return image;
        }
        Mesh Flock()
        {
            var v=new List<V>();var f=new List<int>();var uv=new List<Vector2>();
            for(int i=0;i<24;i++)
            {
                V centre=new V(U()*62,22+U()*18,118+U()*47);
                foreach(float side in new[]{-1,1})
                {
                    int a=v.Count;
                    v.Add(centre-V.forward*.29f);v.Add(centre+V.forward*.18f);
                    v.Add(centre+new V(side*.43f,.21f,0));v.Add(centre+new V(side*.87f,-.05f,-.17f));
                    for(int j=0;j<4;j++)uv.Add(new Vector2(i,j<2?0:j==2?.27f:.56f));
                    f.Add(a);f.Add(a+1);f.Add(a+2);f.Add(a);f.Add(a+2);f.Add(a+3);
                }
            }
            return Surface("High river / returning birds",v,f,null,uv);
        }
    }
}
