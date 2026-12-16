using System;
using UnityEngine;
using System.Collections.Generic;
using static UnityEngine.Mathf;
using V = UnityEngine.Vector3;

namespace ShaderLabCourse.Showcase.TradeWind
{
    // The visible trail shares its centre, elevations and break points with the
    // rider. Baking strips once also pins every plant to the same world rock.
    internal sealed class SunMeadow
    {
        const int First=-80, Length=40, Count=(2400-First)/Length;
        const float Soil=3, Leaf=7, Fleck=8, Glow=9, Stone=15;
        static readonly V X=V.right, Y=V.up, Z=V.forward;
        readonly Mesh[] terrain=new Mesh[Count], cliffs=new Mesh[Count];
        readonly Mesh body,wing,skimmer;
        readonly Mesh[] silk=new Mesh[2];
        readonly List<Perch> perches=new List<Perch>(96);

        static V Radial(float angle)=>new V(Cos(angle),0,Sin(angle));
        static V At(float offset,float z)
        {
            float x=SunRun.Center(z)+offset;
            return new V(x,SunRun.Ground(x,z),z);
        }
        static int Season(float z)=>z<670?0:z<1320?1:2;
        // All three scales of the verge follow the same shifting waterline.
        static float Margin(float side,float z)=>.76f*Sin(.154f*z+side*1.63f)
            +.49f*Cos(.312f*z+side*.88f)+.31f*Sin(.059f*z-.62f*side);

        // Shared vertices keep the finely sampled track smooth. Past the
        // shoulders the grid can open up to six metres between samples.
        sealed class Trail
        {
            static readonly int[] Edge={0,1,2,3,4,5,6,7,8,9,10,11,12,13,14,15,16,17,18,20,22,24,26,27,30,34,40,46,52};
            static readonly int Width=2*Edge.Length-1;
            readonly V[] positions=new V[Width*(Length+1)],normals=new V[Width*(Length+1)];
            readonly Vector2[] flags=new Vector2[Width*(Length+1)];
            readonly Color32[] colors=new Color32[Width*(Length+1)];
            readonly int[] indices=new int[6*(Width-1)*Length];
            static Color Pigment(int rgb)=>new Color32((byte)(rgb>>16),(byte)(rgb>>8),(byte)rgb,255);
            static readonly Color[] quartz={Pigment(0x689196),Pigment(0x657FB2),Pigment(0x95A9B7)};
            static readonly Color[] slate={Pigment(0x1C434A),Pigment(0x1F3154),Pigment(0x273D56)};
            static readonly Color[] field={Pigment(0x24866C),Pigment(0x1B6C86),Pigment(0x317777)};
            static readonly Color[] dark={Pigment(0x0B2835),Pigment(0x152447),Pigment(0x1A2744)};
            static Color32 Paint(float u,float z,int act,int next,float blend)
            {
                // Streaks follow the bends; the two borders meander separately.
                float cross=Sin(.31f*z+Sin(u*.39f)+u*1.34f);
                float r=Abs(u+Sin(z*.13f)*.59f+.22f*cross);
                float edge=r-Margin(Sign(u),z)+.42f*cross;
                float wash=.51f+.14f*Sin(r*3.1f-.084f*z)+.12f*cross+.12f*Cos(u*.82f+.16f*z);
                float mix=.56f+.23f*Sin(r*1.35f+.3f*z)+.13f*cross;
                Color path=Color.Lerp(Color.Lerp(slate[act],slate[next],blend),Color.Lerp(quartz[act],quartz[next],blend),wash);
                Color moss=Color.Lerp(Color.Lerp(dark[act],dark[next],blend),Color.Lerp(field[act],field[next],blend),mix);
                return Color.Lerp(path,moss,SmoothStep(0,1,InverseLerp(4.1f,7.1f,edge)));
            }

            public Mesh Make(int start)
            {
                int k=0;
                for(int row=0;row<=Length;row++)
                {
                    int z=start+row;
                    bool solid=row<Length && !SunRun.Gap(z+.5f);
                    int act=z<995?0:1;
                    float blend=SmoothStep(0,1,InverseLerp(-48,48,z-(act==0?670:1320)));
                    for(int j=0;j<Width;j++)
                    {
                        int col=j-Width/2, u=col<0?-Edge[-col]:Edge[col], i=row*Width+j;
                        V p=At(u,z);positions[i]=p;
                        // Sample on both sides of chunk seams, including the lip.
                        float dx=SunRun.Ground(p.x-.5f,z)-SunRun.Ground(p.x+.5f,z);
                        float dz=SunRun.Ground(p.x,z-.5f)-SunRun.Ground(p.x,z+.5f);
                        normals[i]=new V(dx,1,dz).normalized;
                        flags[i]=new Vector2(Soil,0);
                        colors[i]=Paint(u,z,act,act+1,blend);
                        if(!solid || j==Width-1)continue;
                        indices[k++]=i;indices[k++]=i+Width;indices[k++]=i+1;
                        indices[k++]=i+1;indices[k++]=i+Width;indices[k++]=i+Width+1;
                    }
                }
                var m=new Mesh{name="Night garden / "+start,hideFlags=HideFlags.HideAndDontSave};
                m.vertices=positions;m.normals=normals;m.colors32=colors;m.uv=flags;
                m.SetTriangles(indices,0,k,0);m.UploadMeshData(true);
                return m;
            }

            // The upper edge uses the exact terrain samples. Successive strata
            // cut back into the wall, revealing dark fractures as the board flies over.
            public static void Escarpment(InkMesh m,int z,float side)
            {
                for(int j=0;j<Width-1;j++)
                {
                    V Wall(int col,int seam)
                    {
                        int i=col-Width/2, u=i<0?-Edge[-i]:Edge[i];
                        V p=At(u,z);
                        if(seam==0)return p;
                        float flake=.5f+.5f*Sin(u*7.15f+z);
                        float h=seam==1?.28f:seam==2?2.7f:seam==3?4:seam==4?11:62;
                        float cut=seam==1?0:seam==2?.28f:seam==3?.14f:seam==4?1.3f:3;
                        return p-Y*(h*(.88f+.27f*flake))+side*Z*cut*(.3f+flake);
                    }
                    for(int layer=0;layer<5;layer++)
                    {
                        string ink=layer==0?"7DDEBC":layer==1?(j%3==0?"26485D":"273555"):
                            layer==2?"216679":layer==3?(j%4==1?"163355":"151F4B"):"090D28";
                        m.Quad(Wall(j,layer),Wall(j+1,layer),Wall(j+1,layer+1),Wall(j,layer+1),ink,15);
                    }
                    float phase=17.61f*j+.315f*z;
                    float colony=Sin(.71f*j+z*.52f)+.56f*Cos(phase);
                    if(colony<-.28f)continue;
                    var root=V.Lerp(Wall(j,0),Wall(j+1,0),.42f)+Y*.03f;
                    for(int k=0;k<(colony>.72f?3:1);k++)
                    {
                        float a=phase+2.89f*k;
                        float length=(2.1f+1.23f*colony)*(1.48f+.79f*Sin(a));
                        V origin=root+X*(k-1)*.21f;
                        V last=origin;
                        for(int seg=1;seg<=10;seg++)
                        {
                            float t=seg*.1f;
                            V next=origin+X*((.17f*Sin(t*9+a)+.35f*Cos(a))*t)-Y*(length*t)-Z*side*(.14f+.21f*t);
                            V wide=X*(.044f*(1-.76f*t));
                            float flag=seg<4?Leaf:Fleck, previous=seg<=4?Leaf:Fleck;
                            m.Face(last-wide,last+wide,next+wide,"293F50",previous,previous,flag);
                            m.Face(last-wide,next+wide,next-wide,"293F50",previous,flag,flag);
                            float size=(.52f-.35f*t)*(.93f+.34f*Sin(a+seg*3.7f));
                            V blade=V.Lerp(last,next,.43f);
                            V reach=(X*(seg%2==0?.88f:-.88f)-Y*.83f-Z*side*.5f)*size;
                            V fold=blade+reach*.41f-Z*(side*.15f*size);
                            V edge=(X*.17f+Y*(seg%2==0?.22f:-.22f))*size;
                            m.Quad(blade,fold+edge,blade+reach,fold,seg%3==0?"50A58A":"218476",flag);
                            m.Quad(blade,fold,blade+reach,fold-edge,"1A5862",flag);
                            last=next;
                        }
                    }
                }
            }
        }

        // Each specimen is grown in its own local frame. Repeating a family of
        // these meshes on the slopes keeps the kilometre-scale forest resident
        // without paying for all of its individual leaves in graphics memory.
        sealed class Botany
        {
            readonly List<V> points=new List<V>();
            readonly List<Color32> colors=new List<Color32>();
            readonly List<Vector2> tags=new List<Vector2>();
            readonly List<int> faces=new List<int>();
            System.Random random;
            readonly bool distant;
            readonly Color jade,blue,orchid,flash,pearl;
            static Color Tint(int rgb)=>new Color32((byte)(rgb>>16),(byte)(rgb>>8),(byte)rgb,255);
            static readonly Color shadow=Tint(0x0A1936), bark=Tint(0x352A4F), moss=Tint(0x1B665D);
            public Botany(int seed,int biome,bool far=false)
            {
                random=new System.Random(seed);
                distant=far;
                jade=Tint(biome==0?0x20A985:biome==1?0x318DB6:0x45BE9E);
                blue=Tint(biome==0?0x215B92:biome==1?0x5546A5:0x326E9F);
                orchid=Tint(biome==0?0xAE64DB:biome==1?0xE860AC:0x6D76EF);
                flash=Tint(biome==0?0x53FFDF:biome==1?0xA9E4FF:0x69F2FF);
                pearl=Tint(biome==0?0xFFA6E4:biome==1?0xFFB0CA:0xF2B1FF);
            }
            float R(float lo=0,float hi=1)=>Lerp(lo,hi,(float)random.NextDouble());
            float Phase()=>R(0,PI*2);
            int Point(V p,Color c,float kind=0,float rib=1)
            {
                int i=points.Count;
                points.Add(p);colors.Add(c);tags.Add(new Vector2(kind,rib));
                return i;
            }
            void Tri(int a,int b,int c)
            {
                faces.Add(a);faces.Add(b);faces.Add(c);
            }
            void Quad(int a,int b,int c,int d){Tri(a,b,c);Tri(c,d,a);}
            Mesh Bake(string name)
            {
                var mesh=new Mesh{name=name,hideFlags=HideFlags.HideAndDontSave};
                mesh.SetVertices(points);mesh.SetColors(colors);mesh.SetUVs(0,tags);
                mesh.SetTriangles(faces,0);mesh.RecalculateNormals();mesh.UploadMeshData(true);
                return mesh;
            }
            // Detritus is below the height error of a bent forest stand. Sample
            // the actual track under every footprint instead of tilting a decal.
            static V Rest(V p,float lift=0)=>new V(p.x,SunRun.Ground(p.x,p.z)+lift,p.z);
            void Shingle(V p,float size,float angle,Color pigment)
            {
                V along=Radial(angle)*size;
                V across=V.Cross(Y,along)*R(.43f,.86f);
                float h=size*R(.23f,.67f);
                int peak=Point(Rest(p+.21f*along,h),Color.Lerp(pigment,moss,R(0,.56f)),Stone);
                const int sides=6;
                for(int j=0;j<sides;j++)
                {
                    float a=j*(2*PI/sides)+R(-.15f,.15f);
                    V rim=(along*Cos(a)+across*Sin(a))*R(.82f,1.16f);
                    Point(Rest(p+rim,-.027f),Color.Lerp(shadow,pigment,.28f),Stone);
                    Point(Rest(p+rim*R(.53f,.85f),h*R(.51f,.84f)),pigment,Stone);
                }
                for(int j=0;j<sides;j++)
                {
                    int i=peak+1+2*j,next=peak+1+2*((j+1)%sides);
                    Quad(i,next,next+1,i+1);
                    Tri(i+1,next+1,peak);
                }
            }
            void SpentLeaf(V p,float size,float angle,Color pigment)
            {
                V along=Radial(angle)*size;
                V across=V.Cross(Y,along);
                float fold=R(.09f,.29f);
                int start=Point(Rest(p,.009f),shadow,Leaf,0);
                for(int j=1;j<=4;j++)
                {
                    float t=j*.2f;
                    float w=Sin(t*PI);
                    V spine=p+along*t+across*(.17f*w);
                    V edge=.19f*w*across;
                    float lift=.012f+size*(.034f*w+fold*t*t*t);
                    int a=Point(Rest(spine-edge,lift),Color.Lerp(shadow,pigment,.68f),Leaf,-1);
                    Point(Rest(spine,lift+size*.07f*w),Color.Lerp(pigment,Tint(0xE6CE8A),.24f),Leaf,0);
                    Point(Rest(spine+edge,lift+.034f*size),pigment,Leaf,1);
                    if(j==1){Tri(start,a,a+1);Tri(start,a+1,a+2);}
                    else{Quad(a-3,a,a+1,a-2);Quad(a-2,a+1,a+2,a-1);}
                }
                int tip=Point(Rest(p+along,.013f+fold*size),pigment,Leaf,0);
                Tri(tip-3,tip,tip-2);Tri(tip-2,tip,tip-1);
            }
            // A fluted umbrella with a pale rolled lip. The cap and the
            // stalk share a centre so the wind cannot detach them.
            V Bell(V p,float h,Color pigment)
            {
                V lean=Radial(Phase());
                V crown=p+Y*h+lean*(.28f*h);
                float radius=h*R(.36f,.59f);
                const int sides=12;
                int stem=Point(p-Y*.035f,shadow,Leaf);
                int cap=Point(crown+Y*(.22f*radius),Color.Lerp(orchid,pigment,.41f),Leaf,0);
                for(int j=0;j<sides;j++)
                {
                    V v=Radial(j*(2*PI/sides));
                    float fold=j%2==0?1:.89f;
                    V ray=(v-Y*(.22f*V.Dot(v,lean)))*radius;
                    Color skin=Color.Lerp(pigment,pearl,j%2==0?.15f:.49f);
                    Point(crown-Y*(.45f*radius)+ray*.15f,jade,Leaf,.37f);
                    Point(crown+ray*fold-Y*(.35f*radius),Color.Lerp(skin,Tint(0xFFDCA0),.64f),Leaf,0);
                    Point(crown+ray*.68f+Y*(radius*(fold-.89f)),skin,Leaf,1);
                }
                for(int j=0;j<sides;j++)
                {
                    int a=cap+1+3*j,b=cap+1+3*((j+1)%sides);
                    Tri(stem,b,a);Quad(a,b,b+1,a+1);Quad(a+1,b+1,b+2,a+2);
                    Tri(a+2,b+2,cap);
                }
                return crown+Y*(.22f*radius);
            }
            public Mesh Litter(int start,List<Perch> hosts)
            {
                for(int side=-1;side<=1;side+=2)
                for(int j=0;j<18;j++)
                {
                    float z=start+(j+R(.1f,.9f))*Length/18;
                    if(SunRun.Gap(z)||SunRun.Gap(z-1.8f)||SunRun.Gap(z+1.8f))continue;
                    float radius=Max(2.18f,4.31f+Margin(side,z)+R(-1.13f,.84f));
                    V origin=At(side*radius,z);
                    float angle=R(.78f,2.21f);
                    V wash=Radial(angle);
                    Color slate=Color.Lerp(Tint(0x475268),Tint(0x79948B),R());
                    int stones=random.Next(4,9);
                    for(int k=0;k<stones;k++)
                    {
                        float s=k==0?R(.17f,.43f):R(.037f,.156f);
                        Shingle(origin+wash*R(-.82f,.86f)+X*R(-.36f,.36f),s,angle+R(-.55f,.55f),slate);
                    }
                    Color dry=Color.Lerp(Tint(0xD2714D),Tint(0xCAB067),R());
                    int blades=random.Next(2,6);
                    for(int k=0;k<blades;k++)
                    {
                        V p=origin+Z*R(-1.1f,1.1f)-X*side*R(.48f,k==0?radius:1.68f);
                        SpentLeaf(p,R(.21f,.49f),angle+R(-1.64f,1.64f),k%3==0?dry:Color.Lerp(blue,jade,R()));
                    }
                    if(j%4!=(side>0?0:2))continue;
                    Color tint=R()>.35f?Tint(0xFF965B):orchid;
                    for(int k=0;k<5;k++)
                    {
                        V p=Rest(origin+Radial(k*2.4f)*(.19f*k));
                        Bell(p,R(.48f,.82f)*(1-k*.137f),tint);
                    }
                    Fern(origin-Y*.04f,Radial(Phase())*1.24f,.89f,jade);
                    Fern(origin-Y*.04f,Radial(Phase())*.89f,.63f,moss);
                }
                // Grow each colony on the caps themselves. The opening clearing
                // has both varieties, later clusters alternate between banks.
                if(start>=0 && start<SunRun.Finish && start%(2*Length)==0)
                {
                    int group=start/(2*Length);
                    for(int side=-1;side<=1;side+=2)
                    {
                        if(group!=0 && (group%2==0?1:-1)!=side)continue;
                        float site=group==0?(side<0?.42f:2.95f):start+R(5,29);
                        if(SunRun.Gap(site)||SunRun.Gap(site+6))continue;
                        int count=group%3==1?4:3;
                        for(int k=0;k<count;k++)
                        {
                            float z=site+1.16f*k+R(-.14f,.14f);
                            float u=side*(3.19f+R(-.34f,.45f)+.49f*Margin(side,z));
                            V p=At(u,z);
                            V cap=Bell(p,k==1?1.05f:R(.53f,.86f),Color.Lerp(orchid,blue,.36f));
                            hosts.Add(new Perch(cap,side,Phase(),R(.72f,1.16f),side<0?0:1));
                            Bell(Rest(p+X*side*.28f),.36f,jade);
                        }
                    }
                }
                return Bake("Gully / rainwash "+start);
            }

            public Mesh SkimmerBody()
            {
                Stem(-Z*.16f,-Z*.02f,Z*.071f,.011f,.031f,shadow,7,6);
                Pearl(Z*.079f,.029f,bark,Leaf);
                for(int s=-1;s<=1;s+=2)
                {
                    V feeler=Z*.181f+X*(s*.053f)+Y*.051f;
                    Stem(Z*.08f,Z*.133f+Y*.08f,feeler,.006f,.002f,pearl,5,3);
                    for(int j=-1;j<=1;j++)
                    {
                        V p=Z*(j*.035f);
                        Stem(p,p+X*(s*.047f),p+X*(s*.051f)-Y*.036f,.004f,.002f,bark,2,3);
                    }
                }
                return Bake("Silkwing / thorax");
            }
            // Forewing and hindwing have independent camber, pigmented cells,
            // a scalloped margin and a tapered swallowtail on the lower lobe.
            public Mesh Silkwing(bool coral)
            {
                Color dark=Tint(0x181538),rim=Tint(0xFFE29A);
                Color pigment=Tint(coral?0xF55365:0xF47B2E);
                Color inner=Tint(coral?0xF5A7EE:0xFFE679);
                const int ribs=18,chord=16;
                for(int lobe=0;lobe<2;lobe++)
                {
                    bool fore=lobe==0;
                    for(int j=0;j<=ribs;j++)
                    for(int k=0;k<=chord;k++)
                    {
                        float u=j/(float)ribs,v=k/(float)chord;
                        float arch=Sqrt(Max(0,4*u*(1-u)));
                        float lead=fore?.077f+.229f*Sin(1.82f*u):.002f-.059f*u;
                        float depth=fore?.064f+arch*(.20f+.103f*u):.049f+arch*.204f;
                        float scallop=.018f*v*v*Sin(29*u);
                        float tail=fore?0:.154f*Exp(-480*(u-.67f)*(u-.67f))*v*v*v;
                        float x=.013f+(fore?.402f:.286f)*u+.049f*tail;
                        float y=(fore?.015f:-.003f)+.047f*arch*Sin(PI*v)+u*u*(.032f+.051f*v);
                        V point=new V(x,y,lead-v*depth+scallop-tail);
                        float eye=Vector2.Distance(new Vector2(u,v),new Vector2(.72f,.56f));
                        Color c=Color.Lerp(inner,pigment,Clamp01(.71f*u+.47f*v));
                        if(k%4==0)c=Color.Lerp(c,dark,.44f);
                        if(j<=1 || j>=ribs-2 || k==0 || k>=chord-2)c=dark;
                        if(j==ribs-1 && k%4==2)c=rim;
                        if(eye<.195f)c=rim;
                        if(eye<.151f)c=dark;
                        if(eye<.089f)c=flash;
                        int a=Point(point,c,Leaf,k%4==2?0:1);
                        if(j>0 && k>0)Quad(a-chord-2,a-chord-1,a,a-1);
                    }
                }
                return Bake(coral?"Silkwing / raspberry":"Silkwing / saffron");
            }
            static V Curve(V root,V bend,V tip,float t)
            {
                float u=1-t;
                return root*(u*u)+bend*(2*u*t)+tip*(t*t);
            }
            // A distinct central vein folds the blade. Roots, ridges and the
            // changing width of the lamina share vertices across every segment.
            void Blade(V root,V reach,float lift,float arch,float width,Color pigment,int divisions,bool luminous=false)
            {
                V side=V.Cross(Y,reach).normalized;
                V tip=root+reach+Y*lift;
                float twist=Sin(reach.x*5.1f-reach.z*3.8f);
                V bend=root+reach*.38f+Y*(lift*.6f+arch)+side*(.47f*width*twist);
                int stem=Point(root,Color.Lerp(shadow,pigment,.26f),Leaf,0);
                for(int k=1;k<divisions;k++)
                {
                    float t=(float)k/divisions;
                    V spine=Curve(root,bend,tip,t);
                    float r=width*Pow(Sin(PI*t),.69f)*(.95f+.17f*t);
                    V span=(side+Y*(.27f*Sin(t*5+reach.z)+.32f*twist*t))*r;
                    float curl=luminous?.22f:.086f;
                    V margin=Y*(r*curl*(1.1f+Sin(t*12+twist*4)));
                    Color ink=Color.Lerp(shadow,pigment,.25f+.82f*t);
                    float tag=t<.47f?Leaf:Fleck;
                    int i=Point(spine-span*(1-.083f*twist)+margin,ink,tag,-1);
                    Point(spine+Y*(r*(luminous?-.15f:.27f)),Color.Lerp(ink,luminous?pearl:flash,luminous?.37f:.25f),tag,0);
                    Point(spine+span+margin*.63f,Color.Lerp(ink,blue,.22f),tag);
                    if(k==1){Tri(stem,i,i+1);Tri(stem,i+1,i+2);}
                    else{Quad(i-3,i,i+1,i-2);Quad(i-2,i+1,i+2,i-1);}
                }
                int end=Point(tip,luminous?Color.Lerp(pigment,pearl,.28f):pigment,luminous?Glow:Fleck,0);
                Tri(end-3,end,end-2);Tri(end-2,end,end-1);
            }
            void Rosette(V p,float r,int count,int detail,Color color)
            {
                float phase=Phase();
                float profile=.5f+.5f*Sin(phase*3.7f);
                Color tip=Color.Lerp(Tint(0x6C9560),Tint(0x18768A),profile);
                for(int k=0;k<count;k++)
                {
                    float a=(float)k/count;
                    V reach=Radial(phase+2.39996f*k)*r*(1-.53f*a)*R(.81f,1.19f);
                    float height=r*(.07f+.87f*a+.32f*profile-.24f*Cos(phase+k*3.17f));
                    float width=r*(.29f-.12f*a)*(1.13f-.57f*profile);
                    int steps=detail>=5 && k<3?8:detail;
                    Blade(p,reach,height,r*R(.32f,.98f),width,
                        Color.Lerp(Color.Lerp(color,blue,R(.02f,.72f)),tip,.39f),steps);
                }
            }
            // A pinnate fern is a continuous arch with staggered opposing
            // leaflets, each narrowing and turning toward the growing tip.
            void Fern(V root,V reach,float h,Color pigment)
            {
                V side=V.Cross(Y,reach).normalized;
                V tip=root+reach+Y*(.42f*h), bend=root+reach*.21f+Y*(1.73f*h);
                int prev=0;
                for(int j=0;j<=10;j++)
                {
                    float t=j*.1f;
                    V p=Curve(root,bend,tip,t);
                    V d=side*(.014f*h*(1.1f-.7f*t));
                    float tag=j<4?Leaf:Fleck;
                    int n=Point(p-d,pigment,tag);Point(p+d,jade,tag);
                    if(j!=0)Quad(prev,n,n+1,prev+1);
                    prev=n;
                    if(j<2 || j==10)continue;
                    for(int s=-1;s<=1;s+=2)
                    {
                        V v=Curve(root,bend,tip,t+s*.014f);
                        V step=(.26f*side*s*h+.19f*reach+Y*(.14f-.15f*t)*h)*Sin(.14f+t*2.76f);
                        int i=Point(v,Color.Lerp(shadow,pigment,.54f),tag,0);
                        V mid=v+step*.47f+Y*(h*.047f);
                        V edge=reach*(.038f+.018f*Sin(3.41f*j));
                        Point(mid-edge,pigment,tag,-1);
                        Point(mid+Y*(h*.012f),Color.Lerp(pigment,flash,.21f),tag,0);
                        Point(mid+edge,Color.Lerp(jade,pigment,t),tag);
                        V taper=v+step*.79f+Y*(h*.038f);
                        Point(taper-edge*.47f,pigment,Fleck,-1);
                        Point(taper+edge*.44f,jade,Fleck);
                        Point(v+step,Color.Lerp(pigment,flash,t*.46f),Fleck,0);
                        Tri(i,i+1,i+2);Tri(i,i+2,i+3);
                        Tri(i+1,i+4,i+2);Tri(i+2,i+4,i+5);
                        Tri(i+2,i+5,i+3);Tri(i+4,i+6,i+5);
                    }
                }
            }
            // A tapering sweep transports its ring frame from one station
            // to the next. Uneven longitudinal flutes catch the canopy light.
            void Stem(V a,V b,V c,float r0,float r1,Color ink,int steps,int sides,bool woody=false)
            {
                V tangent=(b-a).normalized;
                V axis=V.Cross(tangent,Abs(tangent.y)>.92f?Z:Y).normalized;
                int start=points.Count;
                for(int k=0;k<=steps;k++)
                {
                    float f=(float)k/steps;
                    V p=Curve(a,b,c,f);
                    tangent=V.Lerp(b-a,c-b,f).normalized;
                    V across=V.Cross(tangent,axis).normalized;
                    axis=V.Cross(across,tangent);
                    float radius=Lerp(r0,r1,woody?Sqrt(f):f);
                    for(int j=0;j<sides;j++)
                    {
                        float phi=2*PI*j/sides+(woody?.92f*f:0);
                        float groove=woody?.5f+.5f*Cos(2.71f*j+.76f*Sin(5*f+j*.42f)):0;
                        V offset=(axis*Cos(phi)+across*Sin(phi))*radius*(woody?.85f+.29f*groove+.063f*Sin(3*phi+f):1);
                        Color tone=ink;
                        if(woody)
                        {
                            float cover=Clamp01(.23f+.57f*offset.normalized.y+.38f*Sin(j*1.71f+f*7));
                            Color wood=Color.Lerp(ink,Tint(0xAB6D3D),.18f+.59f*groove);
                            tone=Color.Lerp(shadow,Color.Lerp(wood,Tint(0x659044),cover),.38f+.65f*groove);
                        }
                        int n=Point(p+offset,tone);
                        if(k==0)continue;
                        int m=start+k*sides+(j+1)%sides;
                        Quad(n-sides,m-sides,m,n);
                    }
                }
            }
            void Pearl(V p,float r,Color tint,float tag)
            {
                int baseIndex=Point(p-Y*r*1.55f,tint,tag);
                Point(p+Y*r,Color.Lerp(tint,Color.white,.37f),tag);
                for(int k=0;k<5;k++)Point(p+Radial(k*PI*.4f)*r,tint,tag);
                for(int k=0;k<5;k++)
                {
                    int a=baseIndex+2+k,b=baseIndex+2+(k+1)%5;
                    Tri(baseIndex,a,b);Tri(baseIndex+1,b,a);
                }
            }
            // Pin the specular crescent to the same moving petal vertex.
            void Bead(V p,float r,Color tone,float flag)
            {
                int low=Point(p-Y*r,tone*.42f,flag);
                int top=Point(p+Y*r,Color.Lerp(tone,Color.white,.82f),flag);
                const int n=7;
                for(int j=0;j<n;j++)
                {
                    V d=Radial(j*2*PI/n)*(.84f*r);
                    Point(p+d-Y*(.42f*r),tone*.65f,flag);
                    Point(p+d+Y*(.42f*r),Color.Lerp(tone,Color.white,j==5?.72f:.10f),flag);
                }
                for(int j=0;j<n;j++)
                {
                    int a=top+1+2*j,b=top+1+2*((j+1)%n);
                    Tri(low,a,b);Quad(a,a+1,b+1,b);Tri(top,b+1,a+1);
                }
            }
            void Blossom(V p,float r,Color color)
            {
                float phase=Phase();
                bool full=!distant && r>.47f;
                Color edge=Color.Lerp(Tint(0xFFB178),Tint(0xF0C6FD),.5f+.5f*Sin(phase*2.46f));
                Color nectar=Tint(0xDB7D2D);
                for(int k=0;k<10;k++)
                {
                    bool inner=k>=6;
                    float a=phase+(inner?(k-6)*PI*.5f+.29f:k*PI/3)+.11f*Sin(phase+k);
                    V ray=Radial(a),side=V.Cross(Y,ray);
                    float h=R(.22f,.56f)+(inner?.28f:0);
                    Color pigment=Color.Lerp(orchid,color,R(.25f,.95f));
                    int steps=full?9:5,across=full?4:2;
                    int first=points.Count;
                    for(int j=0;j<=steps;j++)
                    {
                        float t=j/(float)steps;
                        float span=Pow(Max(0,Sin(t*PI)),.57f)*(.56f+.59f*t)+.035f;
                        float sweep=t*(inner?.57f:1)+.067f*Sin(t*PI);
                        float rise=h*t*t+.19f*Sin(t*PI)-.107f*Pow(t,7);
                        V center=p+r*(ray*sweep+Y*rise+side*(.086f*Sin(t*PI)*Cos(a)));
                        Color petal=Color.Lerp(Color.Lerp(Tint(0x872F55),pigment,Min(1,t*2.4f)),edge,t*t);
                        for(int l=0;l<=across;l++)
                        {
                            float u=2f*l/across-1;
                            float roll=.102f*u*u+.064f*u*Sin(7*t+a)+.022f*Cos(19*t+a)*u*u;
                            V q=center+(side*(u*(inner?.224f:.341f))+Y*roll)*(r*span);
                            Color c=Color.Lerp(petal,edge,.32f*Abs(u)+.13f*(l%2));
                            Point(q,c,t<.49f?Leaf:Fleck,u);
                        }
                    }
                    for(int j=0;j<steps;j++)
                    for(int l=0;l<across;l++)
                    {
                        int b=first+j*(across+1)+l,d=b+across+1;
                        Quad(b,d,d+1,b+1);
                    }
                    if(full && (k==0 || k==3 || k==5))
                    {
                        float drop=r*(k==0?.041f:.028f);
                        Bead(points[first+6*(across+1)+1]+Y*(drop*.74f),drop,Tint(0x96C8D6),8.38f);
                    }
                }
                int filaments=full?11:5;
                for(int j=0;j<filaments;j++)
                {
                    V ray=Radial(phase+j*2.4f)*r;
                    float t=(j+.5f)/filaments;
                    V anther=p+Y*(r*(.58f-.27f*t+.059f*Sin(j*4.7f)))+ray*(.036f+.246f*t);
                    Stem(p+ray*.047f,p+Y*(r*.27f)+ray*(.084f*t),anther,.016f*r,.007f*r,Tint(0xF9B566),full?4:2,3);
                    if(full)Bead(anther,r*(.028f+.01f*Cos(j)),nectar,1);
                    else Pearl(anther,.032f*r,nectar,1);
                }
            }
            // A curled crozier carries tiny luminous spores along the outside.
            void Crozier(V p,float h,V right)
            {
                V side=V.Cross(right,Y)*.028f*h;
                int prev=0;
                for(int k=0;k<21;k++)
                {
                    float t=k*.05f;
                    float angle=Max(0,t-.34f)*8.4f;
                    float radius=.245f*(1-.82f*t);
                    V q=t<.34f?p+Y*(t*2.5f*h):p+h*(Y*(.85f+radius*Sin(angle))+right*(.18f-radius*Cos(angle)));
                    float tag=k<8?Leaf:Fleck;
                    Color c=Color.Lerp(blue,flash,t);
                    int j=Point(q-side*(1.12f-.73f*t),c,tag);
                    Point(q+side*(1.12f-.73f*t),c,tag);
                    if(k>0)Quad(prev,j,j+1,prev+1);
                    if(k>=8 && k%2==0)Pearl(q,(k==20?.043f:.018f)*h,flash,Glow);
                    prev=j;
                }
            }
            void Shelf(V p,V dir,float r,Color c)
            {
                V side=V.Cross(dir,Y);
                int hub=Point(p+Y*(.11f*r),blue),under=Point(p-Y*(.14f*r),shadow);
                for(int j=0;j<=10;j++)
                {
                    float a=(j-5)*.296f;
                    V ray=(dir*Cos(a)+side*Sin(a)*.83f)*(r*(.93f+.07f*Cos(5*a)));
                    V rim=p+ray+Y*(.087f*r*Sin(4*a));
                    int k=Point(p+ray*.71f+Y*(.18f*r),c);
                    Point(rim,Color.Lerp(c,Tint(0xFFBF77),.69f),Leaf,0);
                    Point(rim-Y*(.076f*r),c);
                    if(j==0)continue;
                    Tri(hub,k-3,k);Quad(k-3,k-2,k+1,k);Quad(k-2,k-1,k+2,k+1);Tri(under,k+2,k-1);
                }
            }

            // Each branch ends in overlapping scalloped lobes. The underside
            // stays in a cool, solid shadow while small satin leaves cut its rim.
            void Bower(V p,V axis,float radius,float seed,Color top)
            {
                int n=distant?13:19;
                V across=V.Cross(Y,axis);
                float h=radius*(.43f+.15f*Cos(seed));
                Color shade=Color.Lerp(Tint(0x102339),jade,.14f);
                int floor=Point(p-Y*h*.64f,shade,17,0);
                int peak=Point(p+Y*h*1.18f+axis*(.18f*radius),top,17,0);
                for(int j=0;j<n;j++)
                {
                    float a=j*(2*PI/n);
                    float tooth=.18f*Cos(5*a+seed)+.09f*Sin(a*7-seed);
                    V reach=(axis*Cos(a)+across*(.76f*Sin(a)))*radius;
                    float line=h*(.34f*Sin(3*a-seed)+.19f*Cos(5*a+seed));
                    Point(p+.68f*reach+Y*(line-.49f*h),shade,17,.53f);
                    Point(p+reach*(1+tooth)+Y*line,Color.Lerp(shade,top,.37f+tooth),17,1);
                    Point(p+reach*(.67f+.69f*tooth)+Y*(.71f*h+line),Color.Lerp(top,jade,.13f+tooth),17,.72f);
                }
                for(int j=0;j<n;j++)
                {
                    int a=peak+1+3*j,b=peak+1+3*((j+1)%n);
                    Tri(floor,b,a);Quad(a,b,b+1,a+1);Quad(a+1,b+1,b+2,a+2);Tri(a+2,b+2,peak);
                    if(distant && (radius<3 || j%2==1))continue;
                    V lip=points[a+1],ray=(lip-p).normalized;
                    float l=radius*(.29f+.125f*Sin(j*1.4f-seed));
                    Color c=Color.Lerp(shade,top,.67f+.31f*Sin(j*4.7f));
                    V lateral=V.Cross(Y,ray);
                    V start=V.Lerp(p,lip,.81f);
                    for(int k=-1;k<=1;k++)
                    {
                        float curl=Sin(seed+j*2.16f+k*1.83f);
                        V axisTip=ray*(1+.16f*curl)+lateral*(k*.55f)-Y*(.26f+.47f*curl);
                        V tip=start+axisTip*l;
                        V mid=V.Lerp(start,tip,.54f)+Y*(l*.17f);
                        V edge=l*(.25f+.077f*curl)*(lateral-.55f*k*ray+Y*.39f);
                        int index=Point(start,shade,Leaf,0);
                        Point(mid-edge,c,Fleck,-1);
                        Point(mid+edge,Color.Lerp(c,jade,.35f),Fleck);
                        Point(tip,Color.Lerp(c,top,.55f),Fleck,0);
                        Tri(index,index+1,index+2);
                        Tri(index+1,index+3,index+2);
                    }
                    if(!distant && j%3==1)Veil(lip,Min(lip.y-4.8f,l*2.81f),seed+j,c);
                }
            }

            // Tangled aerial roots ride the trunk without repeating the shape
            // of every other trunk. A collar of epiphytes grows at each crotch.
            void Strangler(V foot,V bend,V joint,float seed)
            {
                for(int j=0;j<3;j++)
                {
                    V last=foot;
                    for(int k=0;k<=10;k++)
                    {
                        float f=k*.1f;
                        V tree=Curve(foot,bend,joint,f);
                        float a=seed+2.1f*j+f*(j==1?-3.2f:4.9f);
                        V ray=Radial(a);
                        V knot=tree+ray*(2.82f-1.69f*Sqrt(f));
                        if(k>0)
                        {
                            float r=(j==0?.24f:.14f)*(1-.59f*f);
                            Stem(last,(last+knot)*.5f+ray*.084f,knot,r,r*.92f,moss,2,5);
                            if(k%3==2)
                            {
                                for(int l=-1;l<=1;l++)
                                    Blade(knot,Radial(a+l*.69f)*(.87f+.21f*l),.54f+.51f*Sin(l+j),.63f,.23f,
                                        Color.Lerp(jade,Tint(0xB1CA44),.68f-.3f*l),5);
                                if(j==1)Veil(knot,1.8f,a,moss);
                            }
                        }
                        last=knot;
                    }
                }
            }

            void Veil(V origin,float h,float seed,Color tint)
            {
                if(h<.5f)return;
                int prev=0;
                int count=distant?5:13;
                for(int k=0;k<=count;k++)
                {
                    float t=(float)k/count;
                    V d=Radial(t*6+seed)*(.12f*h*t);
                    V p=origin-Y*(t*h)+d;
                    V edge=(X+Z*(.46f*Sin(seed+t*5)))*((.048f+.015f*Sin(14*t+seed))*(1.3f-t*.5f));
                    float tag=k==0?Leaf:Fleck;
                    int a=Point(p-edge,Color.Lerp(moss,tint,t),tag);
                    Point(p+edge,Color.Lerp(blue,tint,t),tag);
                    if(k!=0)Quad(prev,a,a+1,prev+1);
                    if(!distant && k>0 && k%3!=0)
                    {
                        V blade=Radial(seed+k*2.67f)*(.51f*(1.4f-t));
                        V width=V.Cross(Y,blade)*.41f;
                        int j=Point(p,moss,Fleck,0);
                        Point(p+blade*.49f-Y*.14f-width,jade,Fleck,-1);
                        Point(p+blade*.66f-Y*.1f,tint,Fleck,0);
                        Point(p+blade*.49f-Y*.14f+width,moss,Fleck,1);
                        Point(p+blade-Y*(.68f-.25f*t),tint,Fleck,0);
                        Tri(j,j+1,j+2);Tri(j,j+2,j+3);Tri(j+1,j+4,j+2);Tri(j+2,j+4,j+3);
                    }
                    prev=a;
                }
            }

            // Local +X faces out of the trail. Stilt roots and canopy spread
            // independently, leaving generous headroom above the riding line.
            public Mesh LanternTree(bool framing=false)
            {
                float h=framing?17.3f:R(14.6f,26);
                V basePoint=Y*-1.38f;
                V middle=new V(framing?-2.75f:R(-3.2f,2.4f),.43f*h,R(-2,2));
                V joint=new V(R(-2.2f,3.7f),.72f*h,R(-1.7f,2.8f));
                V bendA=middle*.46f+new V(R(1,3),1,R(-2,2));
                V bendB=middle+new V(R(-3.6f,0),.28f*h,1.3f);
                Stem(basePoint,bendA,middle,2.82f,1.17f,bark,distant?4:12,distant?7:21,true);
                Stem(middle,bendB,joint,1.21f,.57f,bark,distant?4:9,distant?6:13,true);
                float phase=Phase();
                for(int k=0;k<7;k++)
                {
                    V ray=Radial(phase+k*2.4f);
                    float radius=R(3.6f,6.3f);
                    V root=Curve(basePoint,bendA,middle,R(.32f,.72f));
                    V toe=ray*radius-Y*1.8f;
                    V knee=root*.46f+ray*radius*.91f;
                    Stem(root,knee,toe,.83f,.29f,Color.Lerp(moss,bark,.74f),distant?2:7,distant?4:8,true);
                    if(!distant)
                    {
                        V fork=Curve(root,knee,toe,.59f);
                        V spur=toe+V.Cross(Y,ray)*(1.89f*Sin(k*4+phase));
                        Stem(fork,fork*.47f+spur*.61f+Y*1.18f,spur,.39f,.13f,bark,5,5,true);
                        Stem(root,root*.77f+ray*2.1f,fork,.31f,.22f,moss,4,5);
                    }
                }
                int canopySeed=random.Next();
                if(!distant)
                {
                    Strangler(basePoint,bendA,middle,phase);
                    for(int k=0;k<7;k++)
                    {
                        float t=.36f+.058f*k;
                        V ray=Radial(PI+.68f*Sin(k*.37f+phase)+.29f*Cos(k*2.7f));
                        V root=Curve(basePoint,bendA,middle,t)+ray*(2.57f-1.63f*Sqrt(t));
                        Shelf(root,ray,.49f+.79f*Abs(Cos(k*1.68f)),Color.Lerp(Tint(0xAB533B),orchid,.26f));
                    }
                    for(int k=0;k<3;k++)
                    {
                        V ray=Radial(PI+k*.72f);
                        V root=Curve(middle,bendB,joint,k*.33f)+ray*.62f;
                        Rosette(root,2.4f-k*.31f,7,5,k==1?Tint(0xC99042):jade);
                    }
                }
                // Both detail levels must keep every branch fork in place.
                random=new System.Random(canopySeed);
                int fans=framing?7:random.Next(5,8);
                float drift=R(-1,1);
                for(int k=0;k<fans;k++)
                {
                    float f=k/(fans-1f);
                    V root=Curve(middle,bendB,joint,f);
                    V ray=Radial(framing?PI-.13f+k*2.4f:phase+k*2.4f);
                    V cross=V.Cross(Y,ray);
                    float span=R(5.2f,9.9f)*(1-f*.36f);
                    V crown=root+ray*span+Y*(h*R(.18f,.42f))+Z*(drift*1.72f);
                    V elbow=root+ray*span*.8f+Y*(h*R(-.029f,.115f))+cross*(1.89f*Sin(k+phase));
                    if(framing && k==0)
                    {
                        crown=root+ray*6.37f+Y*3.58f+Z*1.18f;
                        elbow=root+ray*4.35f+Y*.39f;
                    }
                    Stem(root,elbow,crown,.82f-.46f*f,.15f,bark,distant?3:7,distant?4:8,true);
                    float size=R(3.19f,5.08f);
                    Color canopy=Color.Lerp(Tint(0x1A704A),Tint(0xA6BC47),Clamp01(f*.61f+.33f*Sin(k+phase)+.23f));
                    Bower(crown,ray,size,phase+k,canopy);
                    for(int j=-1;j<=1;j+=2)
                    {
                        V fork=Curve(root,elbow,crown,.58f+.161f*j);
                        V dir=(cross*j+ray*.43f).normalized;
                        V tip=fork+dir*size*.87f+Y*(size*(.24f+.19f*Sin(j+k+phase)));
                        Stem(fork,fork+dir*size*.58f-Y*.16f,tip,.31f,.085f,bark,distant?2:4,distant?3:5,true);
                        if(!distant || j<0)
                            Bower(tip,dir,size*(.68f+.12f*Cos(k+j)),phase+2*j+k,Color.Lerp(canopy,jade,.42f));
                        if(distant && j>0)continue;
                        float length=Min(tip.y-4.8f,3.82f+2.52f*Sin(phase+k+j*.78f));
                        Veil(tip,length,phase+j+k,Color.Lerp(jade,Tint(0x9FCC46),.43f));
                        if(!distant && j<0)
                        {
                            V loop=(tip+root)*.5f-Y*Min(4.7f,.6f*length+1.76f);
                            Stem(root,loop,tip,.076f,.041f,moss,11,4);
                            Veil(Curve(root,loop,tip,.41f),length*.61f,k,moss);
                        }
                    }
                }
                return Bake(distant?"Mist canopy":"Lantern fig / buttresses and hanging gardens");
            }

            // The central path is mostly bare. Short shoots at its edge give
            // way to croziers and flowering split ferns along the shoulder.
            public Mesh Verge()
            {
                for(int j=0;j<61;j++)
                {
                    float x=R(-3.25f,2.88f);
                    V root=new V(x,-.11f,R(-4,4));
                    float r=R(.24f,.56f)*Lerp(.5f,1.45f,InverseLerp(-3,-.61f,x));
                    for(int k=0;k<5;k++)
                    {
                        V ray=Radial(Phase());
                        V side=V.Cross(Y,ray)*(r*.146f);
                        V tip=root+(ray*R(.15f,1.16f)+Y*R(.63f,1.26f))*r;
                        int a=Point(root,shadow,Leaf);
                        V mid=V.Lerp(root,tip,.61f)+Y*(.24f*r);
                        Point(mid-side,moss,Leaf,-1);
                        Point(mid+side,jade,Leaf);
                        Point(tip,Color.Lerp(jade,flash,R(.08f,.44f)),Fleck,0);
                        Quad(a,a+1,a+3,a+2);
                        if(k==0 && j%5==0)Pearl(tip,r*.067f,flash,Glow);
                    }
                }
                for(int j=0;j<11;j++)
                {
                    float x=R(-1.89f,2.61f);
                    V p=new V(x,-.09f,R(-4,4));
                    float r=R(.53f,1.19f);
                    Rosette(p,r,6,distant?3:5,j%4==0?blue:jade);
                    if(j%3==0)
                    {
                        for(int k=0;k<3;k++)Fern(p,Radial(Phase())*(r*1.34f),r*R(.96f,1.61f),jade);
                    }
                }
                float z=R(-2.24f,2.24f);
                V heart=new V(R(-.98f,1.36f),-.04f,z);
                Color petals=R()>.35f?pearl:flash;
                int flowers=R()>.41f?4:1;
                for(int j=0;j<flowers;j++)
                {
                    V ray=Radial(Phase());
                    V root=heart+ray*R(.13f,1.82f);
                    float h=j==0?R(1.18f,1.84f):R(.72f,1.26f);
                    V bud=root+Y*h+ray*.31f;
                    Stem(root,root+Y*(h*.79f),bud,.041f,.026f,moss,4,4);
                    Blossom(bud,j==0?.61f:R(.22f,.43f),petals);
                }
                V sprout=new V(R(-1.2f,.83f),-.07f,z<0?2.61f:-2.61f);
                for(int k=0;k<3;k++)Crozier(sprout+Z*(.43f*k),R(.9f,1.81f),Radial(Phase()));
                return Bake("Moon orchids / sword ferns");
            }

            public Mesh Understory()
            {
                int seed=random.Next();
                for(int j=0;j<26;j++)
                {
                    random=new System.Random(unchecked(seed+49*j));
                    float x=R(-3.5f,6.9f);
                    V p=new V(x,-.34f,R(-7.65f,7.65f));
                    float r=R(1.47f,2.78f)*Lerp(.58f,1.58f,InverseLerp(-3.5f,3.5f,x));
                    Color c=Color.Lerp(jade,blue,R(.12f,.93f));
                    Rosette(p,r,distant?5:8,distant?3:5,c);
                    if(!distant && j%5==0)
                    {
                        for(int k=0;k<3;k++)Fern(p,Radial(Phase())*r*1.32f,r*1.38f,jade);
                    }
                    if(j%6==1)
                    {
                        V h=p+Y*(1.37f*r), crown=h+Z*(.48f*r);
                        Stem(p,h,crown,.09f*r,.048f*r,moss,4,4);
                        if(distant)Rosette(crown,r*.48f,6,2,orchid);
                        else Blossom(crown,r*.61f,j<13?pearl:flash);
                    }
                }
                return Bake("Broadleaf understory");
            }
        }
        // Forest swifts have forked tails and independently banked shoulders.
        static Mesh Swift(bool wings)
        {
            var m=new InkMesh();
            if(wings)
            {
                V wrist=new V(.74f,.14f,.15f),elbow=new V(.61f,.08f,-.33f);
                V tip=new V(1.63f,.28f,-.27f),root=new V(0,0,.17f);
                m.Quad(root,wrist,elbow,-Z*.27f,"83EFFB");
                m.Tri(wrist,tip,elbow,"1C4261");
                m.Tri(elbow,tip,new V(1.21f,.18f,-.43f),"B88AF2");
                return m.Bake("Swift / primaries");
            }
            m.Gem(V.zero,new V(.125f,.14f,.45f),"A2DDEC",5);
            m.Gem(Z*.34f,new V(.144f,.124f,.17f),"1F4C66",5);
            m.Tri(Z*.41f-X*.07f,Z*.61f,Z*.41f+X*.07f,"68FABE");
            for(int s=-1;s<=1;s+=2)
            {
                V tail=new V(s*.32f,-.13f,-1.18f);
                m.Tri(-Z*.15f+X*(s*.13f),tail,-Z*.46f,"9263DD");
            }
            return m.Bake("Swift / swallowtail");
        }

        readonly struct Stand
        {
            readonly Mesh near,far;
            readonly Matrix4x4 pose;
            readonly float change,limit;
            public Stand(Mesh near,Mesh far,Matrix4x4 pose,float change,float limit)
            {
                this.near=near;this.far=far;this.pose=pose;this.change=change;this.limit=limit;
            }
            public void Draw(float z,Action<Mesh,Matrix4x4> append,bool walking)
            {
                float d=pose.m23-z;
                if(d< -(walking?limit:29) || d>limit)return;
                append(Abs(d)<=change?near:far,pose);
            }
        }
        readonly List<Stand>[] groves=new List<Stand>[Count];

        // A stand is oriented by two terrain secants, preserving the vertical
        // growth direction. Match each band to the exact ends of solid ground
        // so no tree or flower can take root in the air over a chasm.
        static Matrix4x4 Bed(float offset,float z,float length,float scale,float halfWidth)
        {
            float side=Sign(offset);
            V x=(At(offset+halfWidth,z)-At(offset-halfWidth,z))*(side*scale/(2*halfWidth));
            V direction=(At(offset,z+length*.5f)-At(offset,z-length*.5f))/(2*halfWidth);
            V root=At(offset,z);
            return new Matrix4x4(x,Y*scale,direction,new Vector4(root.x,root.y,root.z,1));
        }
        void Add(Stand stand,float z)
        {
            int index=FloorToInt((z-First)/Length);
            groves[index].Add(stand);
        }

        void PlantForest(Func<Mesh,Mesh> own)
        {
            const int variants=4;
            var verge=new Mesh[variants*3];var vergeLow=new Mesh[variants*3];
            var leaves=new Mesh[variants*3];var leavesLow=new Mesh[variants*3];
            var tree=new Mesh[variants*3];var treeLow=new Mesh[variants*3];
            for(int k=0;k<variants*3;k++)
            {
                int biome=k/variants;
                int seed=773+307*k;
                verge[k]=own(new Botany(seed,biome).Verge());
                vergeLow[k]=own(new Botany(seed,biome,true).Verge());
                leaves[k]=own(new Botany(seed+1,biome).Understory());
                leavesLow[k]=own(new Botany(seed+1,biome,true).Understory());
                tree[k]=own(new Botany(seed+2,biome).LanternTree());
                treeLow[k]=own(new Botany(seed+2,biome,true).LanternTree());
            }
            var rng=new System.Random(3238593);
            float Unit()=>(float)rng.NextDouble();
            int Pick(float z)=>Season(z)*variants+rng.Next(variants);
            // A low leaning fig frames the left of the starting shot. Leave
            // the central flight line and the right-hand cascade visible.
            Mesh frame=own(new Botany(49672,0).LanternTree(true));
            Add(new Stand(frame,null,Matrix4x4.TRS(At(-19.15f,16),Quaternion.Euler(0,-8,0),
                new V(-1.04f,.73f,1.14f)),76,76),16);
            Add(new Stand(tree[1],treeLow[1],Matrix4x4.TRS(At(21.2f,10.4f),Quaternion.Euler(0,21,0),
                new V(.91f,.82f,1.06f)),65,112),10.4f);
            for(int region=0;region<=SunRun.Lips.Length;region++)
            {
                int start=region==0?First:SunRun.Lips[region-1]+SunRun.Widths[region-1];
                int end=region==SunRun.Lips.Length?First+Count*Length:SunRun.Lips[region];
                for(int sign=-1;sign<=1;sign+=2)
                {
                    for(int row=0;row<4;row++)
                    {
                        int pitch=row==0?8:row==1?16:26;
                        int sections=Max(1,RoundToInt((end-start)/(float)pitch));
                        float step=(end-start)/(float)sections;
                        for(int j=0;j<sections;j++)
                        {
                            float z=start+(j+.5f)*step;
                            int k=Pick(z);
                            if(row==0)
                            {
                                float x=sign*(6.81f+Margin(sign,z)+.28f*Unit());
                                var pose=Bed(x,z,step,.92f+.17f*Unit(),4);
                                Add(new Stand(verge[k],vergeLow[k],pose,36,76),z);
                            }
                            else if(row==1)
                            {
                                float x=sign*(13.14f+.89f*Unit());
                                var pose=Bed(x,z,step,.96f+.23f*Unit(),8);
                                Add(new Stand(leaves[k],leavesLow[k],pose,61,197),z);
                            }
                            else
                            {
                                float x=sign*((row==2?25.4f:39.7f)+1.72f*Unit());
                                var pose=Bed(x,z,step,1.42f+.59f*Unit(),8);
                                Add(new Stand(leavesLow[k],null,pose,133,133),z);
                            }
                        }
                    }
                    for(int row=0;row<2;row++)
                    {
                        float station=start+6+Unit()*9;
                        while(station<end-4)
                        {
                            float z=station;
                            int k=Pick(z);
                            float x=sign*((row==0?15.72f:26)+Unit()*(row==0?4.08f:9));
                            float s=row==0?.72f+Unit()*.5f:1.1f+Unit()*.74f;
                            // Open windows onto the cliffs from the launch and ravine lips.
                            float highland=SmoothStep(0,1,InverseLerp(-9,20,z))*(1-SmoothStep(0,1,InverseLerp(112,153,z)));
                            float clearing=SmoothStep(0,1,(Cos((z-373)*.019f)-.35f)/.58f);
                            s*=Lerp(1,.39f,Max(highland,.78f*clearing));
                            x+=sign*(23*highland+10*clearing);
                            var pose=Matrix4x4.TRS(At(x,z),Quaternion.Euler(0,Unit()*86-43,0),
                                new V(sign*s,s*(.87f+.38f*Unit()),s));
                            float detailed=row==0?65:35;
                            Add(new Stand(tree[k],treeLow[k],pose,detailed,248),z);
                            station+=row==0?12+Unit()*14:18+Unit()*19;
                        }
                    }
                }
            }
        }

        public SunMeadow(Func<Mesh,Mesh> own)
        {
            var trail=new Trail();
            for(int i=0;i<Count;i++)
            {
                int start=First+i*Length;
                terrain[i]=own(trail.Make(start));
                groves[i]=new List<Stand>();
                if(start>=-Length && start<SunRun.Finish+80)
                {
                    // One batch for both sides. The geometry is in world space,
                    // so reuse the strip bounds rather than a stand transform.
                    litter[i]=own(new Botany(4151+i*271,Season(start+Length/2)).Litter(start,perches));
                }
                InkMesh wall=null;
                for(int z=start;z<start+Length;z++)
                {
                    bool gap=SunRun.Gap(z+.5f);
                    if(gap==SunRun.Gap(z-.5f))continue;
                    if(wall==null)wall=new InkMesh();
                    Trail.Escarpment(wall,z,gap?-1:1);
                }
                if(wall!=null)cliffs[i]=own(wall.Bake("Root gorge / "+start));
            }
            PlantForest(own);
            body=own(Swift(false));wing=own(Swift(true));
            skimmer=own(new Botany(3981,0).SkimmerBody());
            for(int k=0;k<silk.Length;k++)silk[k]=own(new Botany(3982+k,k).Silkwing(k==1));
        }

        readonly struct Perch
        {
            readonly V root;
            readonly float side,phase,size;
            readonly int tint;
            public Perch(V cap,float side,float phase,float size,int tint)
            {
                root=cap+Y*(.036f*size);
                this.side=side;this.phase=phase;this.size=size;this.tint=tint;
            }
            // Replay the first approach from the board's trail. A late turn
            // cannot pull a startled insect back to the cap. The entire visible
            // interval fits inside the track ring, including the flight delay.
            public void Draw(SunMeadow meadow,SunRun run,Action<Mesh,Matrix4x4> append)
            {
                float ahead=root.z-run.Z;
                if(ahead>44 || ahead< -20)return;
                float age=0,strength=0;
                int first=Max(0,CeilToInt((root.z-11)/SunRun.StepLength));
                int last=FloorToInt(run.Z/SunRun.StepLength);
                for(int j=first;j<=last;j++)
                {
                    Vector4 trail=run.Track[j&31];
                    if(trail.w<=.03f)continue;
                    float dz=root.z-j*SunRun.StepLength;
                    float dx=(root.x-trail.x)*1.54f;
                    float range=6.1f+4.5f*trail.w;
                    if(dx*dx+dz*dz>range*range)continue;
                    strength=trail.w*(1-.56f*Clamp01(Abs(dx)/range));
                    age=Max(0,run.Time-trail.z-.018f-.011f*phase);
                    break;
                }
                float t=run.Time,hover=.5f+.5f*Sin(phase+t*1.78f);
                if(run.CallAge<3 || run.OnFoot)
                {
                    float radius=V.Distance(root,run.CallCenter);
                    float delay=run.CallAge-radius/10.6f;
                    float pulse=SmoothStep(0,1,delay*5)*SmoothStep(0,1,(1.51f-delay)*1.1f)*(1-SmoothStep(0,1,(radius-10)/6));
                    float dx=root.x-run.X;
                    float near=run.FootBlend*(1-SmoothStep(0,1,(Sqrt(ahead*ahead+dx*dx)-1)/4));
                    age=Max(age,Max(pulse,near)*.94f);
                    strength=Max(strength,Max(pulse,near*.65f));
                }
                float leap=1-Exp(-age*(2.45f+1.8f*strength));
                float beat=Sin(phase+t*(3.37f+.18f*phase)+age*36);
                float open=SmoothStep(0,1,age*12);
                float flap=Lerp(38+17*hover+11*beat,23+48*beat,open);
                float fan=phase+t*3.4f;
                V p=root+leap*new V(side*(2.7f+1.56f*Sin(phase)+.48f*Sin(fan)),
                    2.82f+.94f*Cos(phase)+1.7f*strength+.23f*Sin(fan*2)+.13f*beat,
                    1.83f+1.64f*Cos(fan*.7f));
                float turn=side*Lerp(-19+22*Cos(phase),51+29*Cos(fan),leap);
                float scale=size*(1-SmoothStep(0,1,(ahead-36)/8));
                if(scale<.02f)return;
                var pose=Matrix4x4.TRS(p,Quaternion.Euler(-14*open,turn,side*(8*Sin(phase)+17*open*Cos(fan))),V.one*scale);
                append(meadow.skimmer,pose);
                for(int s=-1;s<=1;s+=2)
                    append(meadow.silk[tint],pose*Matrix4x4.TRS(V.zero,Quaternion.Euler(0,0,s*flap),new V(s,1,1)));
            }
        }

        readonly Mesh[] litter=new Mesh[Count];
        public void Draw(float time,SunRun run,Action<Mesh,Matrix4x4> append)
        {
            float z=run.Z;
            foreach(var perch in perches)perch.Draw(this,run,append);
            int lo=Max(0,FloorToInt((z-(run.OnFoot?228:50)-First)/Length));
            int hi=Min(Count-1,FloorToInt((z+330-First)/Length));
            for(int i=lo;i<=hi;i++)
            {
                append(terrain[i],Matrix4x4.identity);
                float start=First+i*Length;
                if(litter[i]!=null && start<=z+54 && start+Length>=z-(run.OnFoot?54:16))append(litter[i],Matrix4x4.identity);
                if(cliffs[i]!=null)append(cliffs[i],Matrix4x4.identity);
                foreach(var stand in groves[i])stand.Draw(z,append,run.OnFoot);
            }
            // A passing board splits each flock. The response is a function
            // of distance so a checkpoint retry can never leave birds behind.
            for(int i=0;i<10;i++)
            {
                float station=64+i*211,dist=station-z;
                if(dist< -66 || dist>191)continue;
                float scatter=SmoothStep(0,1,InverseLerp(64,-27,dist));
                float phase=.51f*time+2.42f*i;
                V anchor=At(0,station)+new V(6*Sin(phase),7.5f+Sin(phase*3),8*Cos(phase));
                for(int j=0;j<5;j++)
                {
                    float side=j%2==0?1:-1, wave=phase+j*2.41f;
                    float f=wave+5.25f*time;
                    V pos=anchor+new V(side*(1+j*1.29f+5*scatter),Cos(wave)+j*.68f+10*scatter,scatter*23-j*2.9f);
                    Quaternion bank=Quaternion.Euler(-9*scatter,24*Cos(phase)+31*side*scatter,12*Sin(wave)-29*scatter*side);
                    Matrix4x4 pose=Matrix4x4.TRS(pos,bank,V.one*(.82f+.13f*Cos(wave)));
                    append(body,pose);
                    float flap=32*Sin(f)*(.55f+.45f*Cos(.31f*wave));
                    for(int s=-1;s<=1;s+=2)
                        append(wing,pose*Matrix4x4.TRS(X*(s*.07f),Quaternion.Euler(0,0,s*flap),new V(s,1,1)));
                }
            }
        }
    }
}
