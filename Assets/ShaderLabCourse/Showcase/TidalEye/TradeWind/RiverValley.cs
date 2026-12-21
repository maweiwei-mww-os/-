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
        public readonly Mesh ground, trees, stones, birds, bank;
        public readonly Texture2D leaves,channelEdges;
        public const float Start=-159, End=1440;
        static float N(float x,float z)=>PerlinNoise(x+134.37f,z+86.91f)-.475f;
        static float S(float a,float b,float v)=>SmoothStep(0,1,InverseLerp(a,b,v));
        static float Hump(float x)=>Exp(-x*x);

        // The settlement follows a sheltered bank. Construction and steering
        // both depend on this curve, in world coordinates, metres from centre.
        public static float VillageShore(float z)
        {
            float bend=73+27*Sin(z*.0105f)-37*Sin(z*.0048f)+36*Hump((z-288)/112);
            float lane=36+.18f*(z-90)+1.7f*Sin((z-92)*.062f);
            return Lerp(bend,lane,S(8,67,z)*S(278,179,z));
        }
        static float West(float z)=>-VillageShore(z);
        static float East(float z)
        {
            float bank=95-26*Sin(z*.0157f+.55f)+71*Sin(z*.0047f-.4f)+65*Hump((z-916)/174);
            // A short, eroded spur drops into the water beside the starting cove.
            return Lerp(bank,17.3f+.007f*(z-35)*(z-35),Hump((z-35)/30));
        }
        static float Bar(float z)=>Max(0,East(z)-(38+.018f*Abs(z-195)))*Hump((z-195)/88);
        public static float Axis(float z)=>(West(z)+East(z)-Bar(z))*.5f;
        public static float Width(float z)=>Max(14,(East(z)-Bar(z)-West(z))*.5f);
        public static float Clearance(float z)=>Min(Width(z)-6,Lerp(12.8f,19,S(117,235,z)));
        // Bed and water share the lip of each ledge, in the watch's coordinates.
        internal static float RillX(float z)=>-169.8f+2.37f*Sin(.107f*z)+1.15f*Cos(z*.319f)+.047f*z;
        internal static float RillY(float z)=>.254f*z+16*S(8,16,z)+14*S(28,34,z)+18*S(61,67,z)+4*S(77,88,z);

        // Carve successive tributaries into a broken arête. Vary the direction
        // of the two sides of the ridge so that erosion follows the valley.
        static float Divide(float x,float z,float u,float v,float relief)
        {
            float cross=x+.21f*(z-3070)+108*N(u/261,v/388)+24*N(u/103,v/98);
            float spine=z-3220+202*N(u/630,v/988)+54*N(u/215,v/260)-.08f*x;
            float horn=Max(273-Abs(cross-458)*.79f,Max(191-Abs(cross+227)*.56f,229-Abs(cross-1209)*.67f));
            float ridge=Max(0,696+Max(-112,horn)-Abs(spine)*.547f);
            float spur=Max(0,517-Abs(z-2510+.26f*x+210*N(u/497,v/629))*.57f);
            float side=Max(relief*.82f,Max(ridge,spur));
            float a=u+.33f*v+104*N(u/187,v/411)+29*N(v/176,u/78);
            float b=v-.31f*u+141*N(v/514,u/331);
            float gouge=Abs(N(a/272,b/611))+.58f*Abs(N((a-.46f*b)/112,b/223))
                       +.28f*Abs(N(a/53,b/99))+.13f*Abs(N(a/22,b/46));
            float teeth=56*N(a/81,b/140)+29*N(u/49,v/52)+13*N(u/21,v/24);
            return side+(.33f-gouge)*213+teeth*.91f;
        }

        internal static float Height(float x,float z)
        {
            float w=West(z)-x,e=x-East(z);
            float town=S(14,59,z)*S(307,204,z);
            if(w> -5 && town==1 && w<75)
                return Meadow(w,z);
            float margin=Max(w,e);
            float d=Max(margin,Max(-z-198,z-1490));
            d+=10*N(z*.023f,x*.016f)+4*N(x*.128f,z*.095f);
            float bar=e+Bar(z)+5*N(z*.053f,x*.037f);
            float spit=Min(2.7f,.047f*bar)+.47f*N(x/7,z/9)+.73f*N(z/38,x/48);
            float apron=Bar(z)>1?spit:-4;
            if(d< -6)return Max(-4,apron);
            float far=S(690,1550,d);
            float u=x+(83-49*far)*N(x/300,z/238),v=z+(95-43*far)*N(z/434,x/235);
            float f=N(u*.0023f,v*.0025f);
            float rib=Abs(N((u+v*.26f)/111,v/318));
            float r=54*N(u/96,v/101)+21*N(x/34,z/42)+7*N(x/11,z/13)+2.4f*N(z/6,x/4);
            float high=S(213,1570,d);
            float ridges=.44f-Abs(N(u*.0012f,v*.0014f))+.24f*N(u*.0027f,v*.003f);
            float slope=.29f+.34f*f+.42f*rib;
            float west=slope*.76f+.04f*Hump((z-419)/256);
            float east=Max(.067f,slope*.49f)+.081f*Hump((z-1050)/248);
            float scarp=S(-108,110,w-e);
            float side=Min(660,d)*Lerp(east,west,scarp);
            float summit=394+442*ridges+578*f+214*N(u/480,v/610)+
                          276*Hump((x-530)/650)*Hump((z-3160)/565);
            if(d>340)summit=Lerp(summit,Divide(x,z,u,v,summit*.88f),S(340,880,d));
            float land=Lerp(side,summit*.652f,high)+S(6,77,d)*(r+38*(.27f-rib))*(.55f-.24f*far);
            land*=1-.29f*Hump((x-227)/508)*Hump((z-2635)/336);
            float saddle=S(1250,1990,z)*S(3180,2270,z)*Hump((x-88)/690);
            land*=1-.43f*saddle;
            float shoal=Hump((z-248)/126)+.65f*Hump((z-1160)/173);
            float beach=Lerp(.154f-.113f*shoal,.29f,scarp);
            float coast=d*beach+1.1f*N(x*.13f,z*.095f)+.34f*N(x*.43f,z*.42f);
            float rise=S(1,Lerp(32+43*shoal,16,scarp),d);
            float cape=S(-1,7,e)*Hump((z-35)/18)*Hump((x-28)/29);
            float ground=Max(apron,Lerp(coast,Max(d*.091f,land),rise)+cape*(5.2f+4.2f*N(x*.14f,z*.061f)));
            if(w>-9 && w<158 && town>0)ground=Lerp(ground,Meadow(w,z),town*S(158,75,w)*S(-9,-5,w));
            return ground;
        }
        static float Meadow(float d,float z)
        {
            float terrace=S(11,61,d);
            return .36f*Min(d,3)+.075f*Max(0,d-3)+terrace*(.192f*d+4.55f*N(z*.029f,d*.032f))
                +.17f*N(d*.41f,z*.14f)+.095f*N(z*.87f,d*.46f);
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
            // Distance to the banks drives the underwater gravel shelf. The
            // curve is in sailing coordinates at one-metre intervals from z=-256.
            var edges=new Color[2048];
            for(int k=0;k<edges.Length;k++)
            {
                float z=k-256;
                edges[k]=new Color(-East(z)+Bar(z),-West(z),0,1);
            }
            channelEdges=new Texture2D(edges.Length,1,TextureFormat.RGBAHalf,false,true)
            {
                name="River / channel survey",hideFlags=HideFlags.HideAndDontSave,
                filterMode=FilterMode.Bilinear,wrapMode=TextureWrapMode.Clamp
            };
            channelEdges.SetPixels(edges);
            channelEdges.Apply(false,true);
            var verts=new List<V>(370000);
            var tris=new List<int>(2150000);
            var shade=new List<Color32>();
            var rocks=new List<V>();
            var faces=new List<int>();
            var undergrowth=new RiverBank();
            var xs=new List<float>{0};
            var zs=new List<float>();
            for(float x=2;x<4800;x+=2+Max(0,x-180)*.014f)xs.Add(x);
            for(float z=-3450;z<5200;z+=3.1f+Max(0,Max(-z-181,z-1510))*.0065f)zs.Add(z);
            foreach(int sign in new[]{-1,1})
            {
                int start=verts.Count;
                for(int j=0;j<zs.Count;j++)
                for(int i=0;i<xs.Count;i++)
                {
                    float x=xs[i]*sign,z=zs[j];
                    if(i>0)
                    {
                        x+=(U()-.5f)*(xs[i]-xs[i-1])*.63f;
                        if(j>0)z+=(U()-.5f)*Min(3,zs[j]-zs[j-1])*.65f;
                    }
                    float y=Height(x,z);
                    int a=verts.Count,b=a-xs.Count;
                    var p=new V(x,y,z);
                    verts.Add(p);
                    if(i>0 && j>0)
                    {
                        int c=sign>0?a-1:b,e=sign>0?b:a-1;
                        tris.Add(b-1);tris.Add(c);tris.Add(a);
                        tris.Add(b-1);tris.Add(a);tris.Add(e);
                    }
                    if(y<-.64f || y>310 || Abs(x)>734 || z< -670 || z>2240 || a<=start+xs.Count || i==0)continue;
                    float slope=Abs(verts[a-1].y-y)/(xs[i]-xs[i-1])+Abs(verts[b].y-y)/(zs[j]-zs[j-1]);
                    float cluster=N(x*.017f,z*.011f)+.41f*N(z*.077f,x*.062f);
                    bool west=x<Axis(z);
                    if(west && z>53 && z<211 && -x<VillageShore(z)+65)continue;
                    if(!west && z>9 && z<67 && x<39)continue;
                    if(y<4.4f && U()<(west?.72f:.42f))
                    {
                        float r=(.25f+1.55f*Pow(U(),3))*(west?1.16f:.47f);
                        Boulder(p-V.up*(.22f*r),r,rocks,faces);
                        if(y<1.8f && U()<.71f)
                            for(int k=0;k<4;k++)Boulder(p+new V(U()-.5f,-.09f,U()-.5f),.09f+.25f*U(),rocks,faces);
                    }
                    if(west && y>5 && slope>1.07f && U()<.145f)
                        Boulder(p-V.up*1.25f,1.56f+3.5f*U(),rocks,faces);
                    if(y>-.12f && y<1.94f && U()<.017f)undergrowth.Snag(p);
                    if(!west && Bar(z)>16 && x<East(z)-12)continue;
                    if(y>.96f && y<26 && slope<1.6f && U()<.48f+cluster)undergrowth.Sedges(p);
                    if(y<1.3f || slope>1.46f || cluster<(west?-.035f:-.08f) || U()>.72f+cluster-y*.0029f)continue;
                    float h=(3.5f+9.7f*U())*(.91f+cluster*.52f);
                    float tint=Clamp01(.31f+N(x*.018f,z*.013f)+.29f*U()+.28f*N(x*.09f,z*.082f));
                    undergrowth.Grove(p,h,tint);
                    if(U()<.55f)undergrowth.Grove(p+new V(U()*2-1,-.16f,U()*2-1),h*.6f,tint*.9f);
                }
            }
            // Give the first bend a foreground at human scale, plus a few
            // recognisable trees and overhangs farther downstream.
            foreach(float z in new[]{75f,314f,409f,615f,882f,1105f,1217f,1406f})
            {
                float x=East(z)+5;
                V root=new V(x,Height(x,z)-.42f,z);
                undergrowth.Alder(root,7.4f+U()*4,-1);
                for(int k=0;k<24;k++)
                {
                    float rz=z+(U()-.5f)*15,rx=East(rz)+U()*6-1.8f;
                    var pt=new V(rx,Height(rx,rz),rz);
                    if(pt.y<-.8f)continue;
                    float scale=.72f+U()*2.2f;
                    Boulder(pt-V.up*(scale*.21f),scale,rocks,faces);
                    undergrowth.Sedges(pt);
                }
            }
            for(int k=0;k<520;k++)
            {
                float z=17+U()*37,x=East(z)+9*U();
                float y=Height(x,z);
                if(y<-.06f)continue;
                var pt=new V(x,y,z);
                if(U()<.12f)Boulder(pt-V.up*.11f,.23f+U()*.49f,rocks,faces);
                if(y>.35f)
                {
                    undergrowth.Sedges(pt);
                    if(U()<.21f)undergrowth.Grove(pt,1.16f+2.3f*U(),U()*.81f);
                }
                if(y<1.7f && k%65==0)undergrowth.Snag(pt);
            }
            // Break up the grass/water seam with low irregular drifts. Leave
            // the mill race clear and keep objects below the deck of the pier.
            for(int patch=0;patch<43;patch++)
            {
                float centre=55+U()*148;
                if(Abs(centre-99)<9)continue;
                float reach=U()*2.4f-.11f;
                float height=.4f+.52f*U();
                for(int j=0;j<22;j++)
                {
                    float z=centre+(U()+U()-1)*8;
                    float offset=reach+(U()+U()-1)*2.4f;
                    float x=West(z)-offset;
                    float y=Height(x,z);
                    if(y<-.44f)continue;
                    var pt=new V(x,y,z);
                    if(j%3!=0 && y>-.22f)undergrowth.Sedges(pt);
                    else
                    {
                        float size=height*(.11f+.88f*Pow(U(),2.1f));
                        Boulder(pt-V.up*(size*.15f),size,rocks,faces);
                    }
                }
            }
            // Small-scale ground occlusion and the exposure of each slope.
            int stride=xs.Count;
            for(int i=0;i<verts.Count;i++)
            {
                int col=i%stride,row=i/stride%zs.Count;
                var p=verts[i];
                float basin=0;
                for(int j=2;j<=14;j+=6)
                {
                    if(col<j || col+j>=stride || row<j || row+j>=zs.Count)continue;
                    float Curvature(int k)
                    {
                        V l=verts[i-k]-p,r=verts[i+k]-p;
                        return Max(0,l.normalized.y+r.normalized.y);
                    }
                    basin+=Curvature(j)+Curvature(j*stride);
                }
                float ao=Max(.42f,1-basin*.148f);
                shade.Add(new Color(ao,ao,ao,1));
            }
            ground=Surface("High river / glacial basin",verts,tris,shade);
            stones=Surface("High river / fractured banks",rocks,faces);
            bank=undergrowth.Wood();
            trees=undergrowth.Trees();
            leaves=undergrowth.WoodlandAtlas();
            birds=Flock();
        }
        void Boulder(V p,float r,List<V> v,List<int> indices)
        {
            float rot=U()*PI,s=.52f+.43f*U(),h=.31f+.51f*U();
            int a=v.Count;
            for(int j=0;j<=3;j++)for(int i=0;i<6;i++)
            {
                float t=rot+i*PI/3+.22f*U();
                float w=(j==3?.38f:j==2?.75f:1)*(.79f+.4f*U());
                v.Add(p+r*new V(w*Cos(t),h*((j-1)*.52f+.28f*U()),s*w*Sin(t)));
                if(j==3)
                {
                    if(i>0 && i<5){indices.Add(a+18);indices.Add(a+19+i);indices.Add(a+18+i);}
                    continue;
                }
                int b=a+j*6+i,c=a+j*6+(i+1)%6;
                indices.Add(b);indices.Add(b+6);indices.Add(c);
                indices.Add(c);indices.Add(b+6);indices.Add(c+6);
            }
        }

        Mesh Flock()
        {
            var v=new List<V>();var f=new List<int>();var uv=new List<Vector2>();
            for(int i=0;i<9;i++)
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
