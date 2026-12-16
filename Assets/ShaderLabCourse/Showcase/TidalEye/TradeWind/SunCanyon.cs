using System;
using UnityEngine;
using static UnityEngine.Mathf;
using V = UnityEngine.Vector3;

namespace ShaderLabCourse.Showcase.TradeWind
{
    // Sky forest. The high vaults divide the run into upland, open mist
    // and the old sanctuary. All geometry is static except for the wind and
    // flower tips animated by SunLand. Each section costs one draw per pass.
    internal sealed class SunCanyon
    {
        const int Length=100;
        readonly Mesh[] walls=new Mesh[26];

        public SunCanyon(Func<Mesh,Mesh> own)
        {
            for(int i=0;i<walls.Length;i++)
            {
                int z=(i-1)*Length;
                walls[i]=own(new Grove(z).Build(z));
            }
        }

        public void Draw(float time,float z,Action<Mesh,Matrix4x4> append,bool walking=false)
        {
            for(int i=0;i<walls.Length;i++)
                if(i*Length>=z-(walking?250:65) && (i-1)*Length<=z+370)
                    append(walls[i],Matrix4x4.identity);
        }

        sealed class Grove
        {
            const string Pine="12625F", Moss="3E9670", Ink="232745", Bark="3F3653",
                Teal="157678", Bloom="68F9ED", Coral="FA808F", Honey="FFCC76";
            const float Stem=7, Leaf=8, Flower=9;
            static readonly string[] Stone={"36334F","494262","405367","39616B","284555","2C3E59"};
            static readonly string[] Leaves={"185D5D","268775","4BB578","309E85","3C77A3","5C90A8"};
            static readonly V X=V.right,Y=V.up,Z=V.forward;
            static V Rad(float a)=>X*Cos(a)+Z*Sin(a);
            static V At(float z,float dx=0)
            {
                float x=SunRun.Center(z)+dx;
                return new V(x,SunRun.Ground(x,z),z);
            }

            readonly System.Random rng;
            readonly InkMesh m=new InkMesh();
            readonly V[] edge=new V[24];
            public Grove(int z){rng=new System.Random(4181+z*7);}
            float R(float a,float b)=>a+(b-a)*(float)rng.NextDouble();

            // Sediment beds share vertical joints. A hard cap protrudes past the
            // softer layer underneath; offsetting the strata breaks the outline
            // without relying on the shader to suggest relief at grazing angles.
            static readonly string[] Beds={"535069","566D79","7B686D","445775","686277"};
            static readonly string[] Caps={"907D78","71938C","928984","798995"};
            void Bedding(V root,V crown,float width,float depth,float tilt,int count,int facets,
                float neck=0,bool inGorge=false,bool lintel=false)
            {
                float seed=R(0,2*PI);
                float radius=Min(width,depth);
                float side=Sign(root.x-SunRun.Center(root.z));
                float h=crown.y-root.y;
                float notch=R(.37f,.61f);
                float strike=R(-.35f,.35f);
                V Center(float t)=>V.Lerp(root,crown,t)+Rad(seed+1.93f*t)*(.24f*radius*Sin(PI*t));
                V Rim(float t,float swell,int j)
                {
                    float a=seed+2*PI*j/facets;
                    float flute=1+.12f*Sin(a*3+seed)+.078f*Cos(a*5-t)+.043f*Sin(a*11+t*13);
                    float cut=Max(0,1-Abs(t-notch)*2.76f);
                    float r=swell*flute*(1-neck*cut*cut)*(1+.06f*Cos(14*t+seed));
                    float dx=width*r*Cos(a), dz=depth*r*Sin(a)+dx*strike;
                    float fold=(tilt*dx-.065f*dz+radius*(.054f*Sin(a*3+2*t)+.023f*Cos(a*7+t)));
                    V p=Center(t)+new V(dx,fold,dz);
                    if(inGorge)
                        p.y=Min(p.y,SunRun.Ground(p.x,p.z)-.37f);
                    else
                    {
                        // Leave the entire steering envelope open, even on bends.
                        float center=SunRun.Center(p.z);
                        p.x=center+side*Max(15.2f,side*(p.x-center));
                    }
                    return p;
                }
                void Band(float t,float scale,string ink,bool close=false)
                {
                    V first=edge[0],low=first,high=Rim(t,scale,0);
                    edge[0]=high;
                    for(int j=1;j<=facets;j++)
                    {
                        V nextLow=j==facets?first:edge[j];
                        V nextHigh=j==facets?edge[0]:Rim(t,scale,j);
                        m.Quad(low,high,nextHigh,nextLow,ink);
                        if(close)m.Tri(high,crown,nextHigh,inGorge?Pine:Moss);
                        if(j<facets)edge[j]=nextHigh;
                        low=nextLow;high=nextHigh;
                    }
                }
                for(int j=0;j<facets;j++)edge[j]=Rim(0,1,j);
                if(lintel)
                    for(int j=0;j<facets;j++)m.Tri(root,edge[j],edge[(j+1)%facets],"43324B");
                for(int k=0;k<count;k++)
                {
                    float t=(k+1==count?1:(k+R(.69f,1.12f))/count);
                    float bevel=Min(.16f/count,.19f*radius/h);
                    float span=(1.06f-.26f*t+.096f*Sin(8*t+seed))*R(.93f,1.09f);
                    bool last=k+1==count;
                    Band(t-bevel*2,span*.91f,Beds[rng.Next(Beds.Length)]);
                    Band(t-bevel,span*1.05f,"31334C");
                    Band(t,span*(last ? .75f : 1),last?Pine:Caps[rng.Next(Caps.Length)],last);
                }
            }

            // An old river tunnel has lost most of its roof. The two piers
            // lean towards each other, leaving a tapered, sky-lit window.
            void WindEye(float z,int side,float scale)
            {
                V outward=side*X;
                V foot=At(z,side*(17+6*scale))-Y*5;
                V flank=foot+(outward*24+Z*6)*scale;
                V ledge=foot+(Y*24+outward*3+Z*3)*scale;
                V crest=flank+(Y*33-outward*10-Z*3)*scale;
                float dip=side*.23f;
                Bedding(foot,ledge,6.5f*scale,7.1f*scale,dip,7,12,.32f);
                Bedding(flank,crest,9*scale,8*scale,dip,9,14,.16f);
                // A sloping lintel made of overlapping undercut beds.
                V cross=V.Lerp(ledge,crest,.46f);
                Bedding(cross-Y*3*scale,cross+(Y*3+outward*1.8f)*scale,
                    12*scale,6*scale,dip,3,16,lintel:true);
                for(int i=0;i<5;i++)
                {
                    bool outer=i<3;
                    V p=(outer?flank:foot)+Rad(1.9f*i)*(scale*(outer?8:5));
                    float w=scale*R(1.34f,3.3f);
                    V top=p+(outer?crest-flank:ledge-foot)*R(.41f,.94f);
                    Bedding(p,top,w,w*1.3f,dip,4,7);
                    Rosette(top,w*.95f,i==2?Coral:Bloom,7);
                }
                for(int j=0;j<11;j++)
                {
                    float t=j/10f;
                    V lip=cross+scale*(outward*((t-.5f)*17)-Z*(2.58f+2*Sin(PI*t)));
                    lip.y+=scale*(t-.5f)*4;
                    Vine(lip,R(4,11)*scale,.093f*scale,false);
                    if(j%3==0)Rosette(lip+Y*2.9f*scale,R(1.55f,3.42f)*scale,Coral,8);
                }
                if(z<600)Spring(cross,outward,scale,side>0);
            }

            // The stream leaves a split in the upstream face, arcs away from
            // the rock and frays under gravity. Tag 20..21 carries drop fraction.
            void Spring(V lintel,V outward,float s,bool fork)
            {
                V source=lintel+s*(Y*.64f-outward*1.7f-Z*4.1f);
                V across=outward*.92f-Z*.39f;
                V flow=-Z*.92f-outward*.39f;
                void Fall(V spring,float width,float reach,float drift)
                {
                    V end=spring+s*(flow*reach+across*drift);
                    float drop=spring.y-SunRun.Ground(end.x,end.z)+.36f;
                    V Water(float u,float t)
                    {
                        float v=t*t;
                          float spread=width*(1.51f-.24f*Sin(PI*t)+.33f*v);
                        float fluting=.13f*Sin(6*u+t)+.055f*Sin(12*u-3*t);
                        float ripple=.034f*Sin(21*t+u)*v;
                        return spring-Y*(drop*v)+s*(flow*(reach*t+fluting+ripple)
                            +across*(u*spread+drift*v+.07f*Sin(9*t)*v));
                    }
                    const int steps=22, strips=7;
                    for(int i=0;i<steps;i++)
                    {
                        float t=i/(float)steps,q=(i+1)/(float)steps;
                        float a=20+t*t,b=20+q*q;
                        V high=Water(-1,t),low=Water(-1,q);
                        for(int j=1;j<=strips;j++)
                        {
                            float u=2f*j/strips-1;
                            V h=Water(u,t),l=Water(u,q);
                            m.Face(high,low,l,"FFFFFF",a,b,b);
                            m.Face(high,l,h,"FFFFFF",a,b,a);
                            high=h;low=l;
                        }
                    }
                }
                Fall(source,1.11f,9.1f,-.46f);
                if(fork)Fall(source+s*(across*2.86f+Y*.54f),.38f,7.86f,.41f);
                for(int k=0;k<3;k++)
                {
                    float x=k==0?-3.39f:k==1?1.85f:4.72f;
                    float w=k==1?.84f:1.67f;
                    V lip=source+s*(across*x+Y*(.22f*x-.32f)+flow*.21f);
                    m.Gem(lip,new V(w,.73f*w,2.85f)*s,"39575B",9);
                    Rosette(lip+Y*(.53f*w*s),s*w*1.39f,k==1?Bloom:Coral,13);
                    for(int j=0;j<4;j++)
                        Vine(lip+s*(flow*R(1.21f,2.17f)+across*w*R(-.46f,.52f)),
                            s*R(5.3f,14.6f),s*R(.084f,.17f),false);
                }
            }

            // Parallel raked fins rise out of the scree. Their silhouette
            // carries the bedding direction from the valley up to the skyline.
            void Fins(float z,int side,float scale)
            {
                V root=At(z,side*(17+7*scale))-Y*6;
                V across=side*X;
                for(int i=0;i<5;i++)
                {
                    V p=root+scale*(across*(i*3.6f)+Z*(i*1.48f+R(-3.2f,3.2f)));
                    float rise=scale*(i==1?25:R(10,22));
                    V summit=p+rise*(Y-across*.21f+Z*.23f);
                    float w=scale*(i==1?4.48f:R(1.9f,3.79f));
                    Bedding(p,summit,w,w*1.63f,.46f*side,i==1?7:5,i==1?11:8,.21f);
                    Rosette(summit,w*.93f,i%2==1?Coral:Bloom,8);
                    if(i%2!=0)continue;
                    for(int k=0;k<4;k++)
                        Vine(summit-Z*w+X*w*R(-.41f,.39f),rise*R(.19f,.55f),.088f*scale,false);
                }
            }

            // These outcrops emerge from the escarpment only below the
            // collision surface. Leave breaks between them for hanging roots.
            void Fault(int z,int sign)
            {
                float x=-22;
                while(x<22)
                {
                    float w=R(.83f,2.49f);
                    V p=At(z,x)-Y*R(1.14f,3.24f)-Z*sign*.31f;
                    V basePoint=p-Y*R(12,24)+X*R(-2,2)-Z*sign*R(.4f,1.9f);
                    Bedding(basePoint,p,w,w*R(.74f,1.26f),.13f,4,7,.08f,true);
                    x+=w*R(1.29f,2.22f);
                }
            }

            // Long, irregular flutes follow the seam of the rock. A broken
            // lip catches moss overhanging the sheer wall.
            static readonly float[] Layer={0,.19f,.36f,.58f,.71f,.83f,.9f,.947f,.986f,1};
            static readonly float[] Crag={1.35f,1,.82f,.8f,.62f,.59f,.55f,.47f,.35f,.1f};
            V Rock(V p,float w,float depth,float h,V lean,int n)
            {
                float seed=R(-7,7);
                float side=Sign(p.x-SunRun.Center(p.z));
                int col=rng.Next(Stone.Length);
                V top=p+Y*h+lean;
                for(int k=0;k<Layer.Length;k++)
                {
                    if(n<=8 && (k==2 || k==4 || k==6 || k==8))continue;
                    float t=Layer[k];
                    V mid=p+Y*(t*h)+lean*t+Rad(seed+4*t)*(.12f*w*Sin(PI*t));
                    V first=default,firstOld=edge[0],prev=default,prevOld=default;
                    for(int j=0;j<=n;j++)
                    {
                        V v;
                        if(j==n)v=first;
                        else
                        {
                            float a=seed+j*2*PI/n;
                            float rib=.97f+.154f*Sin(5*a+seed)+.092f*Cos(7*a-1.3f*t)+.05f*Sin(3.67f*j+k*1.32f);
                            float r=rib*Crag[k];
                            float rough=.059f*Sin(2*a+seed)+.021f*Cos(3.2f*j+k*.94f);
                            float offset=rough*Min(h,w*1.7f)*(.34f+Sin(PI*t));
                            v=mid+new V(w*r*Cos(a+.28f*t),offset,depth*r*Sin(a+.28f*t));
                            float cx=SunRun.Center(v.z);
                            v.x=cx+side*Max(17.35f,(v.x-cx)*side);
                        }
                        V old=j==n?firstOld:edge[j];
                        if(j==0)first=v;
                        else
                        {
                            bool green=k>=8 || (k>=6 && Sin(j*1.49f+seed)>.56f);
                            int vein=(col+(j*5)%3)%Stone.Length;
                            string ink=green ? (k==9?Moss:Pine) : Stone[vein];
                            if(k>0)m.Quad(prevOld,prev,v,old,ink);
                            if(k==9)m.Tri(top,v,prev,Moss);
                        }
                        if(j<n)edge[j]=v;
                        prev=v;prevOld=old;
                    }
                }
                return top;
            }

            // Irregular swept sections. Transport the side axis from one
            // section to the next to keep bark ribbons continuous at bends.
            void Limb(Func<float,V> path,float radius,float end,int steps,int sides,string ink)
            {
                V u=Z,first=default;
                float phase=R(0,6);
                for(int k=0;k<=steps;k++)
                {
                    float t=(float)k/steps;
                    V p=path(t),tangent=(path(t+.007f)-path(t-.007f)).normalized;
                    u=V.Cross(tangent,V.Cross(u,tangent)).normalized;
                    if(u.sqrMagnitude<.5f)u=V.Cross(tangent,X).normalized;
                    V v=V.Cross(tangent,u);
                    float r=Lerp(radius,end,t)*(1+.087f*Sin(phase+13*t));
                    V prev=default,prevOld=default,firstOld=edge[0];
                    for(int j=0;j<=sides;j++)
                    {
                        float a=2*PI*j/sides;
                        V normal=u*Cos(a)+v*Sin(a);
                        float crinkle=1+.11f*Sin(phase+3*a+t*7)+.056f*Sin(a*5+t*17);
                        V pt=j==sides?first:p+normal*(r*crinkle);
                        V old=j==sides?firstOld:edge[j];
                        if(j==0)first=pt;
                        else
                        {
                            if(k!=0)m.Quad(prevOld,prev,pt,old,r>2 && normal.y>.62f?Pine:ink);
                            if(k==steps)m.Tri(prev,p,pt,ink);
                        }
                        if(j<sides)edge[j]=pt;
                        prev=pt;prevOld=old;
                    }
                }
            }

            // Split paired fronds with an emissive throat. A few clusters
            // form a second tier of long arching filaments over the foliage.
            void Rosette(V p,float w,string accent,int count)
            {
                float seed=R(0,6);
                for(int j=0;j<count;j++)
                {
                    V d=Rad(j*2.4f+seed),u=V.Cross(d,Y);
                    float s=w*R(.59f,1.2f);
                    V fold=p+(d*.56f+Y*R(.39f,.64f))*s;
                    V l=fold-u*.18f*s-Y*.068f*s,r=fold+u*.18f*s-Y*.068f*s;
                    V tip=p+(d+Y*R(.03f,.68f))*s;
                    string c=Leaves[(j/3)%Leaves.Length];
                    m.Face(p,l,fold,c,Stem,Leaf,Leaf);
                    m.Face(p,fold,r,c,Stem,Leaf,Leaf);
                    m.Face(l,tip,fold,c,Leaf,Leaf,Leaf);
                    m.Face(r,fold,tip,j%6==0?accent:c,Leaf,Leaf,j%6==0?Flower:Leaf);
                    if(j%4!=0)continue;
                    V point=fold+Y*R(.24f,.9f)*w;
                    V b=point-Y*.21f*w;
                    m.Face(fold-u*.03f*w,fold+u*.03f*w,point,Moss,Leaf,Leaf,Leaf);
                    // A cupped bloom with a darker base. Keep its silhouette from every angle.
                    for(int petal=0;petal<5;petal++)
                    {
                        float a=petal*PI*.4f+seed;
                        V outwards=Rad(a),across=Rad(a+PI*.5f);
                        V cup=b+(.056f*outwards+.088f*Y)*w;
                        V head=b+(.097f*outwards+Y*(.139f+.042f*Sin(a)))*w;
                        V left=cup-across*.023f*w,right=cup+across*.023f*w;
                        m.Face(b,left,right,c,Leaf,Leaf,Leaf);
                        m.Face(left,head,right,accent,Leaf,Flower,Leaf);
                    }
                }
            }

            void Vine(V p,float length,float width,bool bright)
            {
                float phase=R(0,6);
                V Pt(float t)=>p-length*t*Y+Rad(7*t+phase)*(.043f*length*t);
                V a=p;
                for(int k=1;k<=7;k++)
                {
                    float t=k/7f;
                    V b=Pt(t);
                    V u=X*width*(1-.76f*t);
                    m.Face(a-u,a+u,b+u,Pine,Stem,Stem,Stem);
                    m.Face(a-u,b+u,b-u,Pine,Stem,Stem,Stem);
                    V side=Rad(2.4f*k+phase);
                    V blade=a+side*(width*R(2,5))-Y*width*2;
                    m.Face(a,a-Y*width*2.2f,blade,k%2==0?Moss:Teal,Stem,Stem,Leaf);
                    if(bright && k>3 && k%2==1)
                    {
                        V drop=b-Y*width*2;
                        m.Face(b-X*width,b+X*width,drop,k==7?Bloom:Honey,Flower,Flower,Flower);
                    }
                    a=b;
                }
            }

            // Overlapping lobes form one scalloped crown. Narrow facets along
            // the lit shoulder separate each mass from the ink-dark underside.
            void Crown(V p,float r,int variant)
            {
                const int n=13;
                float seed=p.x*.17f+p.z*.36f;
                V peak=p+Y*(r*.51f)+Rad(seed)*(.23f*r);
                V keel=p-Y*(r*.35f);
                V Rim(int j,float scale,float height)
                {
                    float a=2*PI*(j%n)/n;
                    float bulge=1+.13f*Sin(5*a+seed)+.18f*Cos(3*a+seed)+.079f*Sin(a+seed);
                    return p+r*(scale*bulge*Rad(a)+Y*(height+.09f*Sin(a*3+seed)+.05f*Cos(a*5)));
                }
                string hue=variant%2==0?"236655":"1F5750";
                V a=Rim(0,1,0),b=Rim(0,.83f,.26f),c=Rim(0,.72f,.31f);
                for(int j=1;j<=n;j++)
                {
                    V d=Rim(j,1,0),e=Rim(j,.83f,.26f),f=Rim(j,.72f,.31f);
                    m.Tri(keel,a,d,"142F38",Stem);
                    m.Quad(a,b,e,d,hue,Stem);
                    m.Quad(b,c,f,e,j%4==1?"49A45D":"72BA6A",Stem);
                    m.Tri(c,peak,f,variant%3==0?"357F50":"498F52",Stem);
                    a=d;b=e;c=f;
                }
            }

            // Roots and branches grow from terraces that continue beneath the
            // valley floor. Keep the tall trees concentrated on the skyline.
            void Mesa(V top,float r)
            {
                float h=top.y+36;
                V lean=Rad(R(0,6))*r*.47f;
                Rock(top-Y*h-lean,r*1.38f,r*1.16f,h,lean,16);
                for(int j=0;j<8;j++)
                {
                    V d=Rad(j*2.4f);
                    float w=r*R(.24f,.47f);
                    V shelf=top+d*r*R(.39f,.7f)-Y*R(.08f,.74f)*r;
                    float drop=shelf.y+29;
                    V offset=d*r*R(-.48f,.13f);
                    Rock(shelf-Y*drop-offset,w*1.42f,w,drop,offset,8);
                    Crown(shelf,w,j);
                    for(int k=0;k<3;k++)
                    {
                        V sprig=shelf+Rad(j*2.4f+k-1)*w*.72f;
                        Crown(sprig+Y*w*R(-.17f,.24f),w*R(.32f,.64f),k);
                        Vine(sprig+d*w*.21f,r*R(.24f,.81f),r*.012f,false);
                    }
                }
                for(int j=0;j<3;j++)
                {
                    V d=Rad(j*2.4f+top.y);
                    V foot=top+d*(.18f*r)-Y*r*.18f;
                    float height=r*(j==0?.97f:R(.52f,.71f));
                    V Trunk(float t)=>foot+Y*(t*height)+d*r*(.26f*t+.074f*Sin(5*t));
                    Limb(Trunk,r*.089f,r*.024f,6,5,"2A2634");
                    for(int k=0;k<4;k++)
                    {
                        V b=Rad(2.4f*k+j);
                        V joint=Trunk(.43f+k*.086f);
                        V apex=Trunk(.81f+.06f*k)+b*r*R(.15f,.3f);
                        Limb(t=>V.Lerp(joint,apex,t)-Y*(Sin(PI*t)*height*.09f),
                            r*.034f,r*.008f,3,4,"2A2837");
                        Crown(apex,r*R(.22f,.34f),k+j);
                    }
                    Crown(Trunk(1)+Y*r*.06f,r*.34f,j);
                }
            }

            // The old shrines have been almost swallowed by the forest.
            // Broken inward-curving ribs clasp a narrow vein of amber.
            void Shrine(float z,int side,float size)
            {
                V origin=At(z,side*(22+size*.52f))-Y*2;
                V along=(X*.91f-Z*.42f*side);
                for(int row=0;row<4;row++)
                {
                    int sign=row%2==0?-1:1;
                    float h=size*(row<2?1: .65f)*R(.88f,1.23f);
                    V p=origin+Z*size*(row<2?0:.37f);
                    V Curl(float t)=>p+Y*(t*h)+along*(sign*size*(.15f+.16f*Sin(t*PI*1.21f)-.035f*t))+
                        Z*(.19f*size*Sin(t*PI));
                    Limb(Curl,.091f*size,.012f*size,14,7,row==2?Bark:Stone[3]);
                    for(int j=0;j<12;j++)
                    {
                        float a=.25f+j*.057f,b=a+.048f;
                        V u=Curl(a)-Z*size*(.11f-.092f*a);
                        V v=Curl(b)-Z*size*(.11f-.092f*b);
                        V trim=along*size*.013f;
                        m.Quad(u-trim,u+trim,v+trim,v-trim,j%4==3?Bloom:Honey,1);
                    }
                    Rosette(Curl(.63f),size*R(.084f,.154f),Coral,13);
                    Vine(Curl(.87f),size*R(.28f,.63f),.012f*size,true);
                }
                Rosette(origin+Y*2,size*.34f,Bloom,21);
            }

            void Vault(float z,float height,float twist)
            {
                V p=At(z);
                V Spine(float t)
                {
                    float a=(t-.5f)*3.82f;
                    float x=Sin(a)*38+5*Sin(a*1.9f);
                    float y=height*Cos(a)+3.3f*Sin(a*3.6f);
                    return p+X*x+Y*y+Z*(twist*x+4*Cos(5*a));
                }
                Limb(Spine,8.6f,5.7f,47,13,Stone[2]);
                for(int i=0;i<5;i++)
                {
                    float k=i*1.26f;
                    V Fork(float t)
                    {
                        V cross=V.Cross((Spine(t+.002f)-Spine(t-.002f)).normalized,Z);
                        float a=6*t+k+.82f*Sin(8*t+k);
                        return Spine(t)+cross*(Cos(a)*5)+Z*(Sin(a)*7.5f);
                    }
                    Limb(Fork,R(.97f,2.75f),R(.78f,2.04f),32,6,i%2==0?Bark:Pine);
                    if(i==0 || i==3)
                    {
                        V branch=Spine(i==0?.29f:.73f);
                        float side=i==0?-1:1;
                        Limb(t=>branch+side*X*(25*t)+Z*(16*Sin(3*t))-Y*(43*t*t),3,6,17,8,Stone[3]);
                    }
                }
                for(int i=0;i<32;i++)
                {
                    float t=R(.18f,.83f);
                    V ledge=Spine(t)+Rad(R(0,6))*R(3,7);
                    float w=R(2.1f,6);
                    m.Gem(ledge,new V(w,1.68f*w,.86f*w),Stone[i%6],7);
                    m.Gem(ledge+Y*w,new V(1.34f*w,.82f*w,1.11f*w),i%2==0?Teal:Pine,6);
                    Rosette(ledge+Y*1.5f*w,1.39f*w,i%3==0?Coral:Bloom,8);
                    Vine(ledge-Z*w*.72f,R(5,13),R(.13f,.28f),i%2==0);
                }
            }

            void Bluffs(int start,int side)
            {
                bool clearing=start>=0 && start<=300;
                bool high=start>=600 && start<1300;
                V far=At(start+R(7,93),side*R(130,177));
                far.y=-37;
                for(int i=0;i<6;i++)
                {
                    float h=R(77,163);
                    if(clearing && side>0)h*=.58f;
                    Rock(far+Rad(i*2.4f)*R(16,44),R(22,47),R(21,43),h,
                        Rad(i+1)*R(8,23),8);
                }
                V headland=At(start+R(20,80),side*R(61,92));
                float peak=R(32,78);
                if(high || clearing)peak*=clearing && side>0?.19f:.49f;
                for(int j=0;j<6;j++)
                {
                    V q=headland+Rad(2.4f*j)*R(13,30)-Y*27;
                    float w=R(6,21);
                    Rock(q,w,w*1.32f,22+peak*R(.5f,1.08f),Rad(j*.51f)*w*.6f,9);
                }
                for(int j=0;j<4;j++)
                {
                    float z=start+j*25+R(2,22);
                    if(SunRun.Gap(z))continue;
                    V p=At(z,side*R(30,39));
                    float h=R(6,22);
                    if(clearing || high)h*=.4f;
                    if(start==0)h*=.41f;
                    float width=R(5,11);
                    V summit=Rock(p-Y*12,width,width*R(1,1.68f),12+h,
                        X*side*R(-3,3),13);
                    Rosette(summit,width*.87f,Bloom,17);
                    for(int k=0;k<4;k++)
                    {
                        V spur=p+Rad(k*2.4f)*width*.71f;
                        float s=R(1.42f,.48f*width);
                        V crown=Rock(spur-Y*6,s,s*1.3f,6+h*R(.29f,.92f),Rad(k)*s*.34f,7);
                        m.Gem(crown,new V(s,.48f*s,1.23f*s),Leaves[k],6);
                        Rosette(crown+Y*.32f*s,s*1.28f,k%2==0?Coral:Bloom,9);
                        if(k%2==0)Vine(crown-Z*s,h*.45f,.135f,true);
                    }
                }
            }

            public Mesh Build(int start)
            {
                Bluffs(start,-1);
                Bluffs(start,1);
                if(start==100)
                {
                    Mesa(new V(-25,31,153),13);
                    Mesa(new V(76,41,161),16);
                }
                if(start>=300)
                {
                    bool sky=start>=600 && start<1300;
                    int side=Sin(start*.024f)>0?1:-1;
                    int count=sky?2:1;
                    for(int j=0;j<count;j++)
                    {
                        float r=R(9,23);
                        V q=At(start+R(9,91),side*R(53,95));
                        q.y=R(1.72f*r,2.9f*r)+R(8,21);
                        Mesa(q,r);
                        side=-side;
                    }
                }
                switch(start)
                {
                    case 0:
                        Fins(38,-1,.73f);
                        WindEye(72,1,.9f);
                        break;
                    case 200: Shrine(264,-1,19);break;
                    case 300: Vault(362,57,.21f);break;
                    case 400: Fins(448,1,1.32f);break;
                    case 500: WindEye(573,-1,1.43f);break;
                    case 600: Fins(664,-1,.82f);break;
                    case 800: Vault(816,47,-.38f);break;
                    case 1000: Fins(1038,1,1.97f);break;
                    case 1100: Shrine(1134,-1,25);break;
                    case 1200: Vault(1285,58,.31f);break;
                    case 1400: WindEye(1458,1,1.17f);break;
                    case 1500: Fins(1557,-1,1.28f);break;
                    case 1600: Vault(1637,62,.08f);break;
                    case 1800: Shrine(1813,1,24);break;
                    case 1900: Shrine(1961,-1,21); Shrine(1961,1,21);break;
                    case 2000: Vault(2039,56,-.33f);break;
                }
                for(int i=0;i<SunRun.Lips.Length;i++)
                {
                    int lip=SunRun.Lips[i], landing=lip+SunRun.Widths[i];
                    if(lip>=start && lip<start+Length)Fault(lip,1);
                    if(landing>=start && landing<start+Length)Fault(landing,-1);
                }
                return m.Bake("Canopy ridge "+start);
            }
        }
    }
}
