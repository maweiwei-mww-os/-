using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using static UnityEngine.Mathf;
using V = UnityEngine.Vector3;

namespace ShaderLabCourse.Showcase.TradeWind
{
    // Local Z recedes into the cliff. The stair and its retaining walls follow
    // the same 9:10 rise as the terrain under the old river crossing.
    internal static class RiverHold
    {
        internal static Mesh Build() => Build(Matrix4x4.identity,null);
        internal static Mesh Build(Matrix4x4 site,System.Func<float,float,float> terrain)
            => new Mason().Build(site,terrain);
        internal static Mesh BankArch() => new Mason().Sluice();

        sealed class Mason
        {
            readonly List<V> vertices = new List<V>(98000);
            readonly List<V> normals = new List<V>(98000);
            readonly List<Vector2> uv = new List<Vector2>(98000);
            readonly List<Color32> colors = new List<Color32>(98000);
            readonly List<int> indices = new List<int>(147000);
            readonly System.Random random = new System.Random(3781);
            Matrix4x4 site;
            System.Func<float,float,float> terrain;
            float Ground(float x,float z)
            {
                if(terrain==null)return .9f*z;
                V p=site.MultiplyPoint3x4(new V(x,0,z));
                return terrain(p.x,p.z)-p.y;
            }
            static readonly V X = V.right, Y = V.up, Z = V.forward;
            static readonly Color Stone = new Color(.484f,.459f,.416f);
            static readonly Color Cap = new Color(.593f,.551f,.473f);
            static readonly Color Dark = new Color(.075f,.071f,.063f,.4f);
            static readonly Color Rock = new Color(.342f,.331f,.316f,.1f);
            static readonly Color Lichen = new Color(.271f,.259f,.158f,.7f);
            static Color Tint(Color c,float s) => new Color(c.r*s,c.g*s,c.b*s,c.a);
            float R(float lo,float hi) => Lerp(lo,hi,(float)random.NextDouble());

            // Keep the joints aligned in metres on faces of neighbouring blocks.
            void Face(V a,V b,V c,V d,Color stone,float shade=1,bool tri=false)
            {
                V n=V.Cross(b-a,c-a).normalized;
                int k=vertices.Count;
                void Add(V p,Color color)
                {
                    vertices.Add(p);
                    normals.Add(n);
                    colors.Add(color);
                    uv.Add(Abs(n.y)>.78f ? new Vector2(p.x,p.z) :
                        new Vector2(Abs(n.x)>Abs(n.z)?p.z:p.x,p.y));
                }
                var shadow=Tint(stone,shade);
                Add(a,shadow);Add(b,stone);Add(c,stone);
                indices.Add(k);indices.Add(k+1);indices.Add(k+2);
                if(tri)return;
                Add(d,shadow);
                indices.Add(k);indices.Add(k+2);indices.Add(k+3);
            }
            void Tri(V a,V b,V c,Color stone) => Face(a,b,c,a,stone,1,true);

            // Taper the external walls toward the ledge. The back stays embedded
            // in the hillside. Arguments are extents, with z the outermost face.
            void Ashlar(float left,float right,float bottom,float top,float z,float depth,
                        Color stone,float batter=0,float inset=0,float shade=.73f)
            {
                V a=new V(left,bottom,z),b=new V(right,bottom,z);
                V c=new V(left+inset,top,z+batter),d=new V(right-inset,top,z+batter);
                V rear=Z*depth,upper=Z*(depth-batter);
                Face(a,c,d,b,stone,shade);
                Face(a+rear,c+upper,c,a,Tint(stone,.88f),shade);
                Face(b,d,d+upper,b+rear,Tint(stone,.94f),shade);
                Face(c,c+upper,d+upper,d,stone);
                Face(b+rear,d+upper,c+upper,a+rear,Tint(stone,.82f),shade);
                Face(a,b,b+rear,a+rear,Tint(stone,.59f));
            }

            // Rotated fragments with an off-centre broken crown. Used both for
            // scree and for large spalls where the outer courses have collapsed.
            void Fragment(V p,float size,Color color,float height=.7f)
            {
                float phi=R(-1.2f,1.2f);
                V u=new V(Cos(phi),R(-.37f,.34f),Sin(phi))*size;
                V v=new V(-Sin(phi),R(-.21f,.23f),Cos(phi))*(size*R(.49f,1.2f));
                V a=p-u-v,b=p+u-v,c=p+u+v,d=p-u+v;
                V lower=Y*(size*1.52f);
                V ridge=p+size*(Y*height+X*R(-.7f,.7f)+Z*R(-.41f,.47f));
                a+=Y*size*R(-.42f,.29f);
                b+=Y*size*R(-.31f,.32f);
                c+=Y*size*R(-.4f,.25f);
                d+=Y*size*R(-.17f,.41f);
                void Side(V m,V n)
                {
                    Face(m-lower,m,n,n-lower,color,.46f);
                    Tri(m,ridge,n,Tint(color,R(.78f,1.07f)));
                }
                Side(a,b);Side(b,c);Side(c,d);Side(d,a);
            }

            // An actual barrel-vault opening; each wedge has its own recessed
            // soffit, outer radius and chipped face. The lower gate has fallen.
            void Vault(float x,float y,float z,float radius,float rise,float trim,
                       float depth,int count,bool breach=false)
            {
                V Rim(int i,float thickness)
                {
                    float t=PI*i/count;
                    return new V(x-Cos(t)*(radius+thickness),y+Sin(t)*(rise+thickness),z);
                }
                V back=Z*depth;
                for(int i=0;i<count;i++)
                {
                    if(breach && i>count*.24f && i<count*.78f)continue;
                    float chip=trim*R(.91f,1.08f);
                    float jut=trim*(i==count/2?.31f:R(-.047f,.13f));
                    V a=Rim(i,0),b=Rim(i+1,0),c=Rim(i,chip),d=Rim(i+1,chip);
                    var stone=Tint(Cap,R(.74f,1.04f));
                    Face(a-jut*Z,c-jut*Z,d-jut*Z,b-jut*Z,stone,.78f);
                    Face(a-jut*Z,b-jut*Z,b+back,a+back,Tint(stone,.43f));
                    Face(c-jut*Z,c+back,d+back,d-jut*Z,Tint(stone,.8f));
                    Face(b+back,d+back,c+back,a+back,Tint(stone,.5f));
                    Face(a+back,c+back,c-jut*Z,a-jut*Z,Tint(stone,.6f));
                    Face(b-jut*Z,d-jut*Z,d+back,b+back,Tint(stone,.65f));
                }
            }

            // Bow slits are splayed in elevation and have deep black reveals
            // behind their raised sandstone mouldings.
            void Aperture(float x,float y,float z,float w,float h,float setback)
            {
                float r=.5f*w;
                V l=new V(x-r,y,z),p=l+w*X,t=Y*h,f=-Z*setback;
                V s=X*(.25f*r);
                Face(l,l+t,p+t,p,Dark,.7f);
                var lining=Tint(Stone,.53f);
                Face(l-s+f,l+t-s+f,l+t,l,lining);
                Face(p,p+t,p+t+s+f,p+s+f,lining);
                Face(l-s+f,l,p,p+s+f,Tint(Cap,.72f));
                Face(l+t,l+t-s+f,p+t+s+f,p+t,Dark);
                float width=r*1.25f;
                foreach(int k in new[]{-1,1})
                {
                    float a=x+k*width;
                    Ashlar(Min(a,a+k*.39f),Max(a,a+k*.39f),y,y+h,z-setback,setback+.7f,Stone);
                }
                Ashlar(x-width-.53f,x+width+.53f,y+h,y+h+.55f,z-setback-.08f,setback+1,Cap);
            }

            // A continuous series of substantial weathered coping
            // blocks, interrupted by missing courses and pockets of vegetation.
            void Coping(float a,float b,float y,float z,float depth)
            {
                int count=CeilToInt((b-a)/2.8f);
                float width=(b-a)/count;
                for(int j=0;j<count;j++)
                {
                    float x=a+j*width;
                    if(R(0,1)<.17f)continue;
                    float h=R(.65f,1.29f);
                    Ashlar(x,x+width-.04f,y-.17f,y+h,z-R(.21f,.76f),depth,Tint(Cap,R(.71f,.98f)),.25f,.04f);
                    if(R(0,1)<.29f)Fragment(new V(x+width*.51f,y+h,z+.71f),R(.6f,1.54f),Lichen,.43f);
                }
            }

            // Battered fins cast long narrow shadows down the wall. Their tops
            // fall at different heights where the outer limestone has flaked off.
            void Rib(float x,float floor,float high,float z,float width,float jut,Color color)
            {
                float h=high-floor,w=width*.5f;
                Ashlar(x-w,x+w,floor,high,z-jut,jut+4,color,jut*.68f,w*.375f,.48f);
                float split=floor+R(.25f,.48f)*h;
                Ashlar(x-w*1.17f,x+w*1.17f,floor-.14f,split,z-jut-1.94f,jut+3,
                       Tint(color,.86f),jut*.32f+1.74f,w*.29f,.49f);
                if(R(0,1)>.23f)
                    Ashlar(x-w*.73f,x+w*.73f,high-.09f,high+R(.42f,1.23f),z-jut*.32f-.29f,jut*.35f+1,Cap,.37f);
                else Fragment(new V(x,high,z-.63f),w*.72f,color);
            }

            void Bay(float a,float b,float z,float top,float floor,bool keep=false)
            {
                float x=.5f*(a+b),w=b-a;
                Color body=Tint(Stone,R(.84f,1.14f));
                Ashlar(a-.09f,b+.09f,floor,top,z,37,body,0,0,.5f);
                // Deep vertical fall of shadow at the root of the buttress.
                Rib(a,floor-3,top-R(3,13),z,R(4.6f,6.8f),R(6.1f,9.9f),Tint(body,1.06f));
                bool tall=top>floor+49;
                if(tall)
                {
                    float spring=keep?top-25:top-R(12,19);
                    float height=R(4.9f,8.45f);
                    Aperture(x,spring,z-.08f,keep?2.38f:R(1.22f,2.12f),height,keep?1.3f:.64f);
                    if(keep)
                    {
                        Aperture(x,top-8,z-.08f,1.66f,3.78f,.65f);
                        Ashlar(a-.28f,b+.28f,top-11,top-9.16f,z-.69f,4,Tint(body,.93f));
                    }
                    if(R(0,1)<.83f)
                    {
                        float head=spring-R(5,11);
                        float h=Min(25,head-floor-12);
                        if(h>5)Aperture(x-.5f,head-h,z-.11f,R(2.37f,3.43f),h,.88f);
                    }
                }
                // Select missing facing stones in patches, expose a few roots
                // and leave some of the upper walk collapsed into scree.
                for(int j=0;j<7;j++)
                {
                    int side=R(0,1)>.5f?1:-1;
                    float l=x+side*w*.313f;
                    float y=R(floor+9,top-5);
                    float size=R(.41f,1.65f);
                    Ashlar(l-size,l+size,y,y+R(.6f,1.91f),z-R(.09f,.36f),1,
                           Tint(Stone,R(.5f,1.21f)),0,.06f);
                }
                if(R(0,1)<.64f)
                    Ashlar(a,b,top-2.8f,top-1.94f,z-.52f,1.37f,Tint(Cap,.83f));
                Coping(a,b,top,z,4);
                for(int j=0;j<5;j++)
                {
                    float u=R(a,b);
                    Fragment(new V(u,top-.2f,z+R(1,8)),R(.8f,2.29f),R(0,1)>.4f?Rock:Lichen);
                }
            }

            const float GateX=-19;
            static float StairX(float z)=>Lerp(3,GateX,InverseLerp(16,87,z));
            static float StairY(float z)=>.9f*z+8.1f;

            void Stairs()
            {
                // Each landing takes up some of the total run of a flight.
                // The side stones are lost along the broken stretches.
                for(int flight=0;flight<6;flight++)
                {
                    const int steps=37;
                    const float run=18;
                    float start=-10+run*flight;
                    float width=flight<2?6.17f:7.35f;
                    float dz=(run-1.82f)/steps;
                    // The outside cheeks follow the grade and bind the
                    // individual treads, with one side largely washed away.
                    for(int side=-1;side<=1;side+=2)
                    {
                        V a=new V(StairX(start)+(width+.63f)*side,StairY(start),start);
                        V b=new V(StairX(start+run)+(width+.63f)*side,StairY(start+run),start+run);
                        float sink=(flight==1 && side<0)?2.4f:.26f;
                        V edge=X*side*1.38f,low=Y*14;
                        a-=Y*sink;b-=Y*sink;
                        Face(a-low,a,b,b-low,Tint(Stone,.76f),.49f);
                        Face(a-edge,b-edge,b,a,Stone);
                        Face(a-low,a,a-edge,a-edge-low,Tint(Stone,.66f),.6f);
                    }
                    for(int j=0;j<=steps;j++)
                    {
                        float z=start+j*dz;
                        float y=StairY(start)+run*.9f*j/steps;
                        float x=StairX(z),depth=j==steps?1.87f:dz+.062f;
                        float eroded=flight==1 || flight==4?1.23f:.49f;
                        float a=x-width+R(-.06f,eroded),b=x+width-R(-.06f,eroded);
                        Color stone=Tint(Stone,R(.76f,1.09f)*Lerp(.65f,1,InverseLerp(0,9,y)));
                        Ashlar(a,b,y-17,y+R(0,.068f),z,depth,stone,0,0,.66f);
                        if(j<steps && j%3==0)
                        {
                            for(int side=-1;side<=1;side+=2)
                            {
                                float foot=x+side*width;
                                if((j+flight)%9==0 || (flight==1 && j>18 && side<0))
                                {
                                    Fragment(new V(foot,y-.19f,z),R(.41f,1.09f),Rock);
                                    continue;
                                }
                                float h=y+R(1.42f,2.56f);
                                Ashlar(foot-1.03f,foot+1.03f,y-15,h,z-.07f,1.73f,
                                       Tint(Stone,R(.74f,1)),.17f,.18f);
                                if(j%2==0)
                                    Ashlar(foot-1,foot+1,h-.05f,h+.33f,z,1.77f,Cap);
                            }
                        }
                        if(R(0,1)<.31f)
                            Fragment(new V(x+R(-width,width),y+.09f,z+.24f),R(.14f,.49f),Rock);
                    }
                }
                // Surviving lower gate over the second landing.
                float lower=25,door=StairX(lower);
                for(int i=-1;i<=1;i+=2)
                {
                    float x=door+9.15f*i;
                    Ashlar(x-2.52f,x+2.52f,11,40,lower,7.15f,Stone,.31f,.25f);
                    Ashlar(x-2.82f,x+2.82f,39.6f,40.43f,lower-.38f,8.15f,Cap);
                }
                Vault(door,40.4f,lower,6.92f,7,2.57f,6.73f,19,true);
                for(int j=0;j<79;j++)
                {
                    float z=R(-8,104),sz=R(.38f,2.96f);
                    float x=StairX(z)+(R(0,1)<.5f?1:-1)*R(8.6f,17.9f);
                    float y=Ground(x,z)+sz*R(.13f,.72f);
                    Fragment(new V(x,y,z),sz,R(0,1)<.46f?Stone:Rock);
                }
            }

            void Gate()
            {
                const float z=96,r=10.6f,spring=111;
                // The stair disappears into shadow behind the opening.
                float outer=r+8;
                Face(new V(GateX-r,87,z+11),new V(GateX-r,123,z+11),
                     new V(GateX+r,123,z+11),new V(GateX+r,87,z+11),Dark);
                for(int side=-1;side<=1;side+=2)
                {
                    float mid=GateX+(r+4)*side;
                    Ashlar(mid-4,mid+4,60,spring,z,21,Stone,0,0,.48f);
                    Ashlar(mid-4.44f,mid+4.44f,spring-1.57f,spring,z-.84f,11.4f,Cap);
                    float x=GateX+(outer+.5f)*side;
                    Rib(x,61,120+9*side,z+2,6,5.1f,Stone);
                }
                Vault(GateX,spring,z-.6f,r,11.2f,3.7f,11.8f,21);
                for(int j=0;j<29;j++)
                {
                    float x=R(-r-3,r+3);
                    float y=spring+14.7f*Sqrt(Max(0,1-x*x/204.5f));
                    Fragment(new V(GateX+x,y,z+R(1.3f,8.52f)),R(.69f,2.43f),R(0,1)<.38f?Lichen:Stone,.43f);
                }
            }

            // A diagonal fracture has sheared through the western watch. The
            // surviving course ends in offset blocks with its rubble core bare.
            void Breach(float x,float y,float z,float fall)
            {
                const int steps=11;
                const float dx=2.45f;
                for(int j=0;j<steps;j++)
                {
                    float a=x+dx*j,b=a+dx;
                    float t=j/(steps-1f);
                    float cap=y+fall*(1-t)+R(.37f,2.18f);
                    float face=z+R(-.36f,.61f);
                    Ashlar(a,b+.02f,y-.37f,cap,face,12,Tint(Stone,R(.78f,1.04f)));
                    for(int k=0;k<4;k++)
                    {
                        float size=R(.69f,1.46f);
                        Fragment(new V(a+R(.27f,dx),cap,face+R(.75f,6)),size,k==0?Lichen:Rock);
                    }
                }
            }

            void Curtain()
            {
                // Beside the stair gate two distinct heights of masonry survive.
                // Each course follows the old quarry ledge, offset in plan.
                float[] heights={119,135,137,136,112,111,102,124,116,111,110,109,
                                  131,142,145,166,165,151,149,144,134,114,103};
                float[] depth={117,115,114,112,111,111,111,116,118,119,120,121,
                                103,104,104,94,94,104,104,105,108,111,113};
                for(int i=0;i<heights.Length;i++)
                {
                    const float bay=13.8f;
                    float a=-156+i*bay;
                    float z=depth[i];
                    bool tower=i==15 || i==16;
                    Bay(a,a+bay,z,heights[i],z*.9f-18,tower);
                    if(i==3 || i==16)
                    {
                        Rib(a+bay,z*.9f-21,heights[i]-4,z,6.7f,9.3f,Tint(Stone,1.13f));
                    }
                }
                Breach(-100.8f,110.85f,110.88f,19.6f);
                Breach(78.6f,148.96f,104.22f,12.4f);
                // Long open talus and collapse piles break up the bedrock contact.
                for(int j=0;j<820;j++)
                {
                    float x=R(-156,157),z=R(-1,115);
                    if(Abs(x-StairX(z))<16)continue;
                    float seam=.5f+.5f*Sin(x*.12f+z*.043f);
                    float size=R(.44f,1.18f)+Pow(R(0,1),3)*(1.5f+3.7f*seam);
                    V p=new V(x,Ground(x,z)+size*R(.13f,.72f),z);
                    Fragment(p,size,R(0,1)<.15f?Stone:Rock,R(.4f,1.61f));
                    if(R(0,1)<.21f)
                        Fragment(p+Y*size*.63f,size*.73f,Lichen,.45f);
                }
            }

            // Surviving bell openings above the square east watch. Stone on
            // the north wall has fallen away, leaving the sky visible through it.
            void Belfry()
            {
                const float mid=64.8f,z=95;
                Ashlar(mid-14.3f,mid+14.3f,163.2f,167.6f,z-2.7f,29,Stone);
                Ashlar(mid-14.9f,mid+14.9f,166.8f,168.1f,z-3.2f,29.9f,Cap);
                for(int wall=0;wall<2;wall++)
                {
                    float front=z+wall*17;
                    for(int j=-1;j<=1;j++)
                    {
                        float x=mid+j*11.3f;
                        float top=wall==1 && j==1?184:191+R(-1.5f,2.5f);
                        Ashlar(x-2.52f,x+2.52f,167,top,front,5.6f,Stone,.36f,.41f);
                        Ashlar(x-2.61f,x+2.61f,182,x>mid && wall==1?183:184,front-.64f,6.9f,Cap);
                        if(j<1)Vault(x+5.65f,184,front-.57f,3.6f,5.5f,1.65f,6.1f,15,wall==1&&j==0);
                        if(j<0 || (j>0 && wall==0))
                        {
                            float height=j<0?202-wall*4:194;
                            Rib(x,167.3f,height,front+2.6f,4.93f,3.72f,Stone);
                            BreachCap(x,height,front);
                        }
                    }
                    if(wall==0)
                    {
                        Ashlar(mid-13.8f,mid+9.7f,190.8f,193.4f,front-.91f,6.8f,Stone);
                        Coping(mid-13.8f,mid+8.2f,193.4f,front-.8f,5);
                    }
                }
                Ashlar(mid-13.8f,mid-9.7f,167,195,z+4,14,Tint(Stone,.74f));
                for(int k=0;k<9;k++)
                {
                    float y=199-.44f*k+R(-1,2);
                    Ashlar(mid-13.82f,mid-10,194,y,z+3+1.81f*k,1.89f,Tint(Stone,.78f));
                }
            }
            void BreachCap(float x,float y,float z)
            {
                for(int j=0;j<5;j++)
                {
                    var p=new V(x+R(-1.43f,1.42f),y,z+R(.02f,3.1f));
                    Fragment(p,R(.69f,1.46f),Stone,R(.57f,2.4f));
                }
            }

            // An exposed section of the old road crosses a sunken stream bed.
            // Each leg follows the hillside below the parapet, out of the stair path.
            void Viaduct()
            {
                const float z=41,level=61;
                for(int k=0;k<5;k++)
                {
                    float x=-160+24*k;
                    float baseY=Min(44,Ground(x,z)-6);
                    float top=level+R(10.2f,12.8f);
                    Ashlar(x-4,x+4,baseY,top,z,11,Stone,.92f,.49f,.35f);
                    Rib(x,baseY-3,level-.61f,z+.59f,5,4,Tint(Stone,.94f));
                    Ashlar(x-4.22f,x+4.22f,level-1.1f,level,z-.4f,12.3f,Cap);
                    if(k<4)
                    {
                        Vault(x+12,level,z-.4f,8.42f,9.7f,2.9f,11.7f,21,k==0);
                        if(k>0)
                        {
                            Ashlar(x-3,x+27,level+12.24f,level+14.1f,z-.18f,11.7f,Stone);
                            Coping(x-2,x+22,level+14,z,6.6f);
                        }
                    }
                    BreachCap(x,top,z);
                }
            }

            // The washed-out bridge is on a much smaller human scale than
            // the fortress. Build the joints and displaced voussoirs in 3D.
            internal Mesh Sluice()
            {
                const float span=2.58f,spring=.8f,rise=2.32f;
                Color dressed=Tint(Stone,.94f);
                for(int s=-1;s<=1;s+=2)
                {
                    for(int j=0;j<6;j++)
                    {
                        float h=-1.24f+.333f*j;
                        float foot=span+.68f, w=j==5?.799f:.68f+(5-j)*.028f;
                        float x=s*foot;
                        float joint=x+R(-.235f,.235f);
                        float z=R(-.065f,.051f);
                        Ashlar(x-w,joint-.01f,h,h+.328f,z,2.9f,Tint(dressed,R(.71f,1.01f)),.043f,.005f);
                        Ashlar(joint,x+w,h,h+.326f,z+R(-.041f,.08f),2.89f,Tint(dressed,R(.65f,1.14f)),.026f,.009f);
                    }
                    Ashlar(s*3.24f-.86f,s*3.24f+.86f,.72f,.854f,-.14f,3.1f,Cap);
                }
                Vault(0,spring,.03f,span,rise,.66f,2.67f,23);
                // The outer course is picked out by a thin sandstone moulding.
                Vault(0,spring,-.069f,span+.592f,rise+.604f,.142f,.32f,29);
                for(int i=0;i<15;i++)
                {
                    float x=-3.84f+i*.585f;
                    float top=Max(1.21f,3.87f+x*.14f+R(-.16f,.23f));
                    float low=spring+2.92f*Sqrt(Max(0,1-x*x/10.1f));
                    if(x< -2.68f)top=low+R(.14f,.32f);
                    for(float h=low;h<top-.06f;h+=.295f)
                        Ashlar(x-.28f,x+.309f,h-.065f,Min(h+.227f,top),R(.079f,.27f),2.31f,Tint(dressed,R(.67f,1.07f)),.023f);
                    for(int j=0;j<8;j++)
                    {
                        var p=new V(x+R(-.266f,.266f),Max(top,low)-.074f,R(.177f,2.46f));
                        Fragment(p,R(.059f,.241f),R(0,1)<.62f?Lichen:Rock,R(.34f,1.12f));
                    }
                }
                for(int j=0;j<42;j++)
                {
                    float x=R(3.25f,7.18f);
                    Fragment(new V(x,4.12f-(x-3.24f)*.64f+R(-.29f,.17f),R(.3f,2.6f)),
                        R(.359f,.79f),R(0,1)<.78f?Rock:Lichen);
                }
                // Broken approach and blocks half lost in the shallows.
                for(int j=0;j<24;j++)
                {
                    float x=R(-4.93f,-3.28f), z=R(-1.07f,3.81f);
                    Fragment(new V(x,R(-.35f,.37f),z),R(.209f,.687f),j%4==0?Stone:Rock);
                }
                return Finish("High river / washed out bridge");
            }

            void Spillway()
            {
                // The stream breaks around shoulders of exposed rock. U is
                // transverse distance, V is the distance down the run.
                const int width=15,steps=214;
                int start=vertices.Count;
                for(int j=0;j<=steps;j++)
                {
                    float z=-2+95f*j/steps;
                    float center=RiverValley.RillX(z),level=RiverValley.RillY(z);
                    float rapid=1-SmoothStep(0,1,Clamp01((RiverValley.RillY(z+1)-level)*.39f));
                    float spread=2.2f+rapid*.66f+.44f*Sin(z*.81f);
                    for(int i=0;i<=width;i++)
                    {
                        float t=i*2f/width-1;
                        float h=level+.38f*Sin(7*t+.27f*z)+.17f*Cos(17*t+1.13f*z);
                        vertices.Add(new V(center+spread*t,h,z-.28f*Sin(t*14)));
                        colors.Add(new Color(.92f,.93f,.94f,.26f));
                        normals.Add(new V(.16f*Sin(t*14),.86f,-1+rapid*.73f).normalized);
                        uv.Add(new Vector2(t,z*.48f+level*.52f));
                        if(i==0 || j==0)continue;
                        int b=start+j*(width+1)+i;
                        indices.Add(b-width-2);indices.Add(b-1);indices.Add(b);
                        indices.Add(b);indices.Add(b-width-1);indices.Add(b-width-2);
                    }
                }
                for(int i=0;i<217;i++)
                {
                    float z=R(1,88);
                    float x=RiverValley.RillX(z)+(i%2==0?-1:1)*R(2.6f,9.1f);
                    float h=Ground(x,z);
                    Fragment(new V(x,h,z),R(.82f,2.35f),i%14==0?Lichen:Rock);
                }
            }

            internal Mesh Build(Matrix4x4 transform,System.Func<float,float,float> height)
            {
                site=transform;
                terrain=height;
                Stairs();
                Gate();
                Curtain();
                Belfry();
                Viaduct();
                Spillway();
                return Finish("High river / flood stair");
            }
            Mesh Finish(string name)
            {
                var mesh=new Mesh{name=name,hideFlags=HideFlags.HideAndDontSave};
                if(vertices.Count>65535)mesh.indexFormat=IndexFormat.UInt32;
                mesh.SetVertices(vertices);
                mesh.SetNormals(normals);
                mesh.SetColors(colors);
                mesh.SetUVs(0,uv);
                mesh.SetTriangles(indices,0);
                mesh.UploadMeshData(true);
                return mesh;
            }
        }
    }
}
