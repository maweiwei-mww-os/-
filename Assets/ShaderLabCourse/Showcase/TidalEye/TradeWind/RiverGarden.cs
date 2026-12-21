using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector3;

namespace ShaderLabCourse.Showcase.TradeWind
{
    // Positions here are in sailing coordinates. The terrain generator models
    // the valley in the opposite handedness, so only the height lookup flips X.
    internal static class RiverGarden
    {
        public static Mesh Build()=>new Grower().Plant();

        sealed class Grower
        {
            const float Bark=.08f, Grass=.2f, Foliage=.33f, Blossom=.5f, Flower=.68f, Petal=.96f;
            readonly System.Random random=new System.Random(7313);
            readonly List<V> points=new List<V>(190000), normals=new List<V>(190000);
            readonly List<Color32> paint=new List<Color32>(190000);
            readonly List<Vector2> uv=new List<Vector2>(190000);
            readonly List<int> faces=new List<int>(390000);
            static readonly Color Dark=new Color(.189f,.143f,.127f);
            static readonly Color White=new Color(.962f,.815f,.754f);
            static readonly Color Rose=new Color(.869f,.393f,.467f);
            static readonly Color Leaf=new Color(.181f,.355f,.103f);
            static readonly Color Lime=new Color(.596f,.711f,.159f);
            static readonly Color Cream=new Color(.99f,.928f,.747f);
            static readonly Color Butter=new Color(1,.694f,.057f);
            static readonly Color Violet=new Color(.458f,.36f,.79f);
            static readonly V X=V.right,Y=V.up,Z=V.forward;
            static float Height(float x,float z)=>RiverValley.Height(-x,z);
            static float Left(float z)=>-RiverValley.Axis(z)-RiverValley.Width(z);
            float R(float a=0,float b=1)=>Lerp(a,b,(float)random.NextDouble());
            V Rand()=>new V(R(-1,1),R(-1,1),R(-1,1));
            static V Radial(float angle)=>new V(Cos(angle),0,Sin(angle));
            void Vertex(V p,V n,Color c,float material,float u,float v)
            {
                c.a=material;
                points.Add(p);
                normals.Add(n);
                paint.Add(c);
                uv.Add(new Vector2(u,v));
            }
            void Tri(int a,int b,int c){faces.Add(a);faces.Add(b);faces.Add(c);}
            void Quad(int a,int b,int c,int d){Tri(a,c,b);Tri(c,d,b);}

            // Rotate the cross-section by parallel transport so the grain
            // follows the bend. Buttresses taper much faster than main limbs.
            void Bough(V a,V b,V c,V d,float start,float end,int rings,int sides)
            {
                V radial=V.Cross((b-a).normalized,Abs((b-a).normalized.x)<.9f?X:Z).normalized;
                float phase=R(0,2*PI),length=0;
                V last=a;
                for(int i=0;i<=rings;i++)
                {
                    float t=i/(float)rings,k=1-t;
                    V tangent=((b-a)*(k*k)+2*(c-b)*(t*k)+(d-c)*(t*t)).normalized;
                    V p=a*(k*k*k)+3*b*(k*k*t)+3*c*(k*t*t)+d*(t*t*t);
                    if(i==0)p-=tangent*start*.46f;
                    length+=V.Distance(p,last);last=p;
                    V side=V.Cross(tangent,radial).normalized;
                    radial=V.Cross(side,tangent);
                    float size=Lerp(start,end,t)*(1+.104f*Sin(phase+t*8)+.054f*Sin(2*phase+27*t));
                    if(sides>=9)
                    {
                        size+=start*(.137f*Pow(k,6)+.112f*Pow(t,8));
                        p+=size*(t*k)*(radial*.53f*Sin(t*15+phase)+side*.62f*Cos(t*21+phase));
                    }
                    for(int j=0;j<=sides;j++)
                    {
                        float angle=j*2*PI/sides;
                        V n=radial*Cos(angle)+side*Sin(angle);
                        float vein=Sin(angle*5+phase+t*4)+.64f*Sin(angle*9+phase*.8f-t*6);
                        float radius=size*(1+.108f*vein);
                        float shade=(.842f+.252f*t+.179f*vein)*(1+.18f*n.y);
                        int at=points.Count;
                        Vertex(p+n*radius,n,Dark*(1.44f*shade),Bark,angle*(start+end)*.5f,length);
                        if(i>0 && j>0)Quad(at-sides-2,at-sides-1,at-1,at);
                    }
                }
            }

            void Spray(V center,V right,V top,V n,Color tint,float material)
            {
                int a=points.Count;
                Vertex(center-right-top,n,tint,material,0,0);
                Vertex(center+right-top,n,tint,material,1,0);
                Vertex(center-right+top,n,tint,material,0,1);
                Vertex(center+right+top,n,tint,material,1,1);
                Quad(a,a+1,a+2,a+3);
            }

            // These layered sprays are oriented to the branch, never to the
            // camera. Their normals fan out from the supporting scion, leaving
            // a cooler core with light catching the individual outside buds.
            void Truss(V p,V axis,float size,bool near)
            {
                float turn=R(0,2*PI);
                V baseDir=(axis.normalized+Y*.51f).normalized;
                int count=near?11:8;
                float blush=R(0,.96f);
                for(int j=0;j<count;j++)
                {
                    float a=turn+j*2.39996f;
                    float high=R(-.58f,.94f);
                    V rim=Radial(a);
                    V pole=(rim+Y*high).normalized;
                    V right=Radial(a+PI*.5f);
                    V up=V.Cross(right,pole);
                    bool flower=j!=0;
                    float r=size*(flower?R(.67f,1.52f):.59f);
                    V center=p+size*(flower?(.18f*baseDir+R(.24f,.8f)*pole+.11f*Y):(-.33f*baseDir));
                    V n=(pole+.64f*baseDir+.242f*Y).normalized;
                    float shade=R(.88f,1.04f)+.1f*high;
                    Color tint=flower?Color.Lerp(Rose,White,Clamp01(.47f+.23f*high+R(-.25f,.26f)+.29f*blush)):
                        Color.Lerp(Leaf,Lime,R(.04f,.23f));
                    Spray(center,right*r+up*r*R(-.57f,.57f),up*r*R(.39f,.82f),n,tint*shade,flower?Blossom:Foliage);
                    if(!near || j<4)continue;
                    for(int k=0;k<3;k++)
                    {
                        float t=R(0,2*PI);
                        V pt=center+r*(right*Cos(t)+up*Sin(t)*.68f)*R(.46f,.92f)+pole*.086f;
                        float d=R(.043f,.085f);
                        Spray(pt,right*d,up*d,n,Color.Lerp(Rose,Cream,R(.38f,1f)),Flower);
                    }
                }
            }
            void Scion(V a,V direction,float radius,int level,bool near)
            {
                float length=direction.magnitude;
                V b=a+.32f*direction+Rand()*length*.136f;
                V c=a+.65f*direction+Rand()*length*.106f;
                V d=a+direction;
                Bough(a,b,c,d,radius,radius*(level==0?.32f:.54f),level==0?3:5,level>0?6:4);
                if(level==0)
                {
                    float r=Clamp(length*.69f,.39f,1.52f);
                    Truss(d,d-c,r,near);
                    if(R()<.82f)
                    {
                        V middle=.125f*(a+3*b+3*c+d);
                        V spur=(Rand()+Y*.61f).normalized*(.46f*r);
                        Bough(middle,middle+.5f*spur,middle+.72f*spur+.04f*Y,middle+spur,.018f,.007f,2,3);
                        Truss(middle+spur,spur,r*.67f,near);
                    }
                    return;
                }
                float rot=R(0,6.28f);
                for(int j=0;j<3;j++)
                {
                    float u=.28f+.35f*j,v=1-u;
                    V root=a*(v*v*v)+3*b*(v*v*u)+3*c*(v*u*u)+d*(u*u*u);
                    V next=(.54f*direction.normalized+Radial(rot+j*2.29f)+Y*R(-.23f,1.23f)).normalized;
                    Scion(root,next*length*R(.48f,.79f),radius*.47f,level-1,near);
                }
            }
            void CloudLimb(V a,V b,V c,V d,float radius,bool near)
            {
                float length=V.Distance(a,d);
                Bough(a,b,c,d,radius,radius*.34f,12,near?13:9);
                float turn=R(0,6.28f);
                for(int j=0;j<4;j++)
                {
                    float t=.34f+.218f*j,k=1-t;
                    var p=a*(k*k*k)+3*b*(k*k*t)+3*c*(k*t*t)+d*(t*t*t);
                    V next=(Radial(turn+j*2.46f)+Y*R(.38f,1.54f)+.67f*(d-a).normalized).normalized;
                    float reach=Clamp(length*.439f,2.12f,3.78f);
                    Scion(p,next*R(.77f,1.24f)*reach,radius*R(.24f,.38f),near?2:1,near);
                    if(near)
                    {
                        V fan=(Radial(turn+j*2.46f+2.7f)+Y*R(.1f,.76f)).normalized;
                        Scion(p,fan*reach*R(.41f,.66f),radius*.21f,1,true);
                    }
                }
            }
            void Petals(V branch,int count)
            {
                for(int i=0;i<count;i++)
                {
                    V p=branch+Rand()*2.4f;
                    float size=R(.019f,.061f);
                    Color hue=Color.Lerp(White,Rose,R(0,.51f));
                    int a=points.Count;
                    Vertex(p,Y,hue,Petal,0,-size);
                    Vertex(p,Y,hue,Petal,-size*.63f,0);
                    Vertex(p,Y,hue,Petal,size*.66f,0);
                    Vertex(p,Y,hue,Petal,.19f*size,size*.78f);
                    Quad(a,a+1,a+2,a+3);
                }
            }
            void BlossomTree()
            {
                float x=-21.18f,z=33.7f;
                float y=Height(x,z);
                var foot=new V(x,y-.97f,z);
                var fork=new V(-19.63f,y+3.15f,33.34f);
                Bough(foot,foot+Y*1.76f,fork-2.03f*X-.95f*Y,fork,.847f,.51f,20,24);
                for(int j=0;j<9;j++)
                {
                    V away=Radial(j*.698f)*R(1.36f,2.88f);
                    V root=foot+away;
                    root.y=Height(root.x,root.z)-.34f;
                    Bough(foot+1.94f*Y,foot+1.21f*Y+.29f*away,root+.74f*Y,root,.319f,.041f,7,9);
                }
                V crown=new V(-18.49f,12.1f,33.63f);
                Bough(fork,fork+Y*1.56f,crown-1.09f*Y+Z,crown,.456f,.305f,14,17);
                CloudLimb(crown,crown+new V(1.4f,1.8f,.8f),new V(-16,16,32),new V(-13.7f,16.31f,32.74f),.275f,true);
                CloudLimb(crown,crown+new V(-2f,2,0),new V(-22,16,33),new V(-23.17f,17.6f,36.66f),.21f,true);
                CloudLimb(crown,crown+new V(-1.6f,.5f,2),new V(-18,16,39),new V(-18.1f,16.45f,40.86f),.23f,true);
                var elbow=new V(-14.06f,9.74f,34.96f);
                Bough(fork,fork+new V(1,-.184f,.85f),elbow+new V(-2,.651f,-.131f),elbow,.39f,.245f,13,15);
                CloudLimb(elbow,elbow+new V(2,-.64f,.27f),new V(-11.35f,11.82f,36),new V(-7.24f,11.83f,36.4f),.215f,true);
                CloudLimb(elbow,elbow+new V(.3f,1.34f,-1.37f),new V(-13.12f,12.27f,30.8f),new V(-11.9f,13.16f,30.68f),.16f,true);
                CloudLimb(fork,fork+new V(-.59f,.32f,2.3f),new V(-15.35f,8.49f,39),new V(-14.4f,9.42f,42.22f),.27f,true);
                CloudLimb(fork,fork+new V(-1.25f,1.1f,-.26f),new V(-23.35f,11.32f,30),new V(-24.6f,13.7f,29.6f),.31f,true);
                Petals(new V(-9.7f,12.3f,36.55f),76);
                Petals(new V(-13.21f,13.28f,31.9f),51);
            }
            void Orchard(float x,float z,float h,int limbs)
            {
                V p=new V(x,Height(x,z)-.58f,z);
                V top=p+h*new V(R(-.12f,.12f),.417f,R(-.13f,.13f));
                Bough(p,p+h*Y*.16f,top+Rand()*h*.12f,top,h*.042f,h*.029f,9,12);
                float turn=R(0,6.28f);
                for(int j=0;j<limbs;j++)
                {
                    V rim=Radial(turn+j*2.4f);
                    V end=top+h*(rim*R(.31f,.5f)+Y*R(.18f,.54f));
                    CloudLimb(top,top+h*(Y*.115f+rim*.14f),end+h*Rand()*.113f,end,h*.018f,false);
                }
            }

            void Blade(V root,V stem,float width,Color dye)
            {
                V reach=V.Cross(Y,stem).normalized*width;
                V mid=root+V.Scale(stem,new V(.41f,.72f,.41f));
                V n=(Y*.84f-stem.normalized*.5f).normalized;
                int i=points.Count;
                Vertex(root-reach,n,dye*.34f,Grass,0,0);
                Vertex(root+reach,n,dye*.34f,Grass,1,0);
                Vertex(mid-.75f*reach,n,dye,Grass,0,.48f);
                Vertex(mid+.75f*reach,n,dye,Grass,1,.48f);
                Vertex(root+stem,n,dye*1.28f,Grass,.5f,1);
                Quad(i,i+1,i+2,i+3);
                Tri(i+2,i+3,i+4);
            }
            void Clump(V p,Color blossom,float height,bool near,bool iris)
            {
                int blades=near?12:6;
                int blooms=near?5:4;
                float turn=R(0,2*PI);
                Color green=Color.Lerp(Leaf,Lime,R(.08f,.67f));
                for(int k=0;k<blades;k++)
                {
                    V dir=Radial(k*2.4f+turn);
                    V at=p+dir*R(.04f,.21f);
                    V stem=dir*R(.16f,.61f)+Y*R(.65f,1.14f)*height;
                    Blade(at,stem,R(.015f,.044f),green*R(.76f,1.13f));
                }
                for(int k=0;k<blooms;k++)
                {
                    V dir=Radial(k*2.4f+turn);
                    V basePt=p+dir*.156f;
                    V center=basePt+dir*R(.025f,.32f)+Y*height*R(.91f,1.38f);
                    int i=points.Count;
                    V right=V.Cross(Y,dir);
                    Vertex(basePt-.016f*right,Y,green*.37f,Grass,0,0);
                    Vertex(basePt+.016f*right,Y,green*.37f,Grass,1,0);
                    Vertex(center,Y,green,Grass,.5f,.89f);
                    Tri(i,i+1,i+2);
                    float r=R(.057f,.115f);
                    V n=(dir+Y*R(.27f,1.21f)).normalized;
                    V up=V.Cross(right,n);
                    Color dye=Color.Lerp(blossom,Cream,R(0,.22f));
                    Spray(center,right*r,up*r,n,dye,Flower);
                    if(iris)Spray(center+Y*r*.39f,up*r*.74f,Y*r,n,Color.Lerp(Violet,Rose,.25f),Flower);
                }
            }
            void Border(float x,float z,float width,float length,int number,Color petals,bool near=false)
            {
                float bend=R(0,2*PI);
                for(int i=0;i<number;i++)
                {
                    float t=R(-1,1);
                    float pz=z+t*length;
                    float px=x+width*(.35f*Sin(bend+t*3.6f)+R(-.71f,.71f)*(1-.46f*t*t));
                    // Keep the wheelhouse, tavern and their paths clear.
                    if(px>0 && ((pz>80 && pz<118) || (pz>132 && pz<143 && px-RiverValley.VillageShore(pz)<16)))continue;
                    float ground=Height(px,pz);
                    if(ground<.03f || ground>16)continue;
                    bool iris=ground<.57f && i%3==0;
                    float sink=near?.386f:.21f;
                    float scale=R(.304f,.641f)+sink+(iris?.21f:0);
                    var root=new V(px,ground-sink,pz);
                    Clump(root,iris?Violet:(R()>.164f?petals:Cream),scale,near,iris);
                }
            }
            void Meadows()
            {
                for(int i=0;i<22;i++)
                {
                    float z=R(24.4f,53.5f);
                    float x=Left(z)-R(1.1f,7.8f);
                    Color tint=i%3==0?Cream:i%3==1?Butter:Violet;
                    Border(x,z,R(.91f,2.8f),R(1.4f,3.83f),R()<.51f?10:18,tint,true);
                }
                for(int j=0;j<11;j++)
                {
                    float z=61+R(.12f,9.18f)+j*12.89f;
                    if(z>80 && z<110)continue;
                    float edge=RiverValley.VillageShore(z);
                    Border(edge+R(1.3f,3.9f),z,1.29f,4.71f,31,j%2==0?Butter:Cream);
                    Border(edge+R(16,42),z,5.66f,7.21f,33,j%3==0?Cream:Butter);
                }
                for(int j=0;j<7;j++)
                {
                    float z=R(71,186);
                    Border(Left(z)-R(2,6),z,2.76f,5.28f,28,j%3==0?Violet:Butter);
                }
            }
            internal Mesh Plant()
            {
                BlossomTree();
                Orchard(44.6f,71.4f,7.46f,5);
                Orchard(RiverValley.VillageShore(125.7f)+1.84f,125.7f,7.67f,5);
                Orchard(57.1f,166.8f,6.51f,5);
                Orchard(66.4f,178.1f,9.36f,5);
                Orchard(Left(90.36f)-4.51f,90.36f,8.95f,5);
                Orchard(Left(117.1f)-8.36f,117.1f,10.12f,6);
                Meadows();
                var mesh=new Mesh{name="River / orchard and buttercups",hideFlags=HideFlags.HideAndDontSave,
                    indexFormat=IndexFormat.UInt32};
                mesh.SetVertices(points);
                mesh.SetNormals(normals);
                mesh.SetColors(paint);
                mesh.SetUVs(0,uv);
                mesh.SetTriangles(faces,0);
                mesh.UploadMeshData(true);
                return mesh;
            }
        }
    }
}
