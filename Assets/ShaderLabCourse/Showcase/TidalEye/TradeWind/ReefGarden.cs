using UnityEngine;
using static UnityEngine.Mathf;
using V = UnityEngine.Vector3;

namespace ShaderLabCourse.Showcase.TradeWind
{
    // A 16 m stretch of the reef. The local zero plane is the sand surface.
    // Positions remain in bed space; the shader adds the same bathymetry to
    // the whole tile. Negative UV.x marks stone and never participates in sway.
    internal static class ReefGarden
    {
        public static Mesh Build(int variant)
        {
            int index = ((variant % 3) + 3) % 3;
            var patch = new Patch(index);
            patch.Populate();
            return patch.mesh.Bake("Reef garden " + index);
        }

        sealed class Patch
        {
            public readonly InkMesh mesh = new InkMesh();
            readonly System.Random random;
            readonly int variant;
            static readonly V Y = V.up;
            const float Tau = 2 * PI;

            // The three colonies share a few pigments, but their dominant
            // colour and the order of the large silhouettes change each time.
            static readonly string[] Dark = {"84234D","AC441F","722871","682958","B03841","793232"};
            static readonly string[] Body = {"F03551","FF8D20","C04CDE","FC5C99","FF6651","D94B25"};
            static readonly string[] Rim  = {"FF9E85","FFDD5A","FFA4EC","FFC897","FFBC59","FFAA38"};
            static readonly string[] Bud  = {"FFD4BC","FFF4AE","FFD9FE","FFE9C6","FFFFA2","FFE8A6"};
            static readonly string[] Basalt = {"284456","213D4A","344D58","344F59","394457"};
            static readonly string[] Crust = {"567979","607974","578683","4F6967","417678"};
            static readonly string[] Algae = {"54885D","6E9364","558278","44897A","5A986D"};
            static readonly string[] Grass = {"189365","0A885F","1AA586","119A6E","29A453"};
            static readonly string[] Lime = {"6ED891","97E861","68D89C","47DDBC","86D963"};
            static readonly string[] Sand = {"CFAE7D","DAB781","D2C594","A69E7D","C2A877"};

            public Patch(int index)
            {
                variant = index;
                random = new System.Random(5733 + 8761*index);
            }

            float R(float a,float b) => a + (b-a)*(float)random.NextDouble();
            string Pick(string[] palette) => palette[random.Next(palette.Length)];
            static V Ray(float a) => new V(Cos(a),0,Sin(a));

            void Strip(V a,V b,V c,V d,string color,float low,float high)
            {
                mesh.Face(a,b,c,color,low,high,high);
                mesh.Face(a,c,d,color,low,high,low);
            }

            // Branch sections overlap at the joints. Only the final ivory
            // tips need caps. A shared weight at each fork keeps it connected.
            void Branch(V a,V b,float r,float tip,string color,float wa,float wb,int sides=4)
            {
                V axis=(b-a).normalized;
                V u=V.Cross(axis,Abs(axis.y)>.9f?V.right:Y).normalized;
                V v=V.Cross(u,axis);
                V old=u;
                for(int i=1;i<=sides;i++)
                {
                    float f=i*Tau/sides;
                    V q=i==sides?u:u*Cos(f)+v*Sin(f);
                    if(tip==0)mesh.Face(a+r*old,b,a+r*q,color,wa,wb,wa);
                    else Strip(a+r*old,b+tip*old,b+tip*q,a+r*q,color,wa,wb);
                    old=q;
                }
            }

            // A deeply undercut shelf. Colour strata follow the uneven
            // erosion line, with encrusting algae only on the sunward lips.
            void Shelf(V p,float rx,float rz,float h,int count)
            {
                V skew=Ray(R(0,Tau))*Min(rx,rz)*.13f;
                float phase=R(0,Tau);
                string bed=Pick(Basalt),top=Pick(Crust);
                var baseRing=new V[count];
                var ledge=new V[count];
                var rim=new V[count];
                var cap=new V[count];
                for(int k=0;k<count;k++)
                {
                    float f=phase+(k+R(-.19f,.19f))*Tau/count;
                    V q=new V(rx*Cos(f),0,rz*Sin(f))*R(.82f,1.06f);
                    baseRing[k]=p+q*.8f-Y*.27f;
                    ledge[k]=p+q*.86f+Y*(h*R(.13f,.44f));
                    rim[k]=p+q+Y*(h*R(.49f,.76f))+skew;
                    cap[k]=p+q*R(.53f,.78f)+Y*(h*R(.81f,.99f))+skew;
                }
                for(int k=0;k<count;k++)
                {
                    int j=(k+1)%count;
                    mesh.Quad(baseRing[k],ledge[k],ledge[j],baseRing[j],bed,-1);
                    mesh.Quad(ledge[k],rim[k],rim[j],ledge[j],Pick(Basalt),-1);
                    mesh.Quad(rim[k],cap[k],cap[j],rim[j],Pick(Crust),-1);
                    mesh.Tri(cap[k],p+Y*h,cap[j],random.Next(3)==0?Pick(Algae):top,-1);
                    if(count>=9 && k%3==0)
                    {
                        // Short tufts of living fringe sit directly on the
                        // eroded rim. A different aspect for each outcrop
                        // prevents a repeated, evenly spaced grass border.
                        V outward=(rim[k]-p).normalized;
                        for(int u=0;u<4;u++)
                        {
                            float t=.09f+.12f*u;
                            V root=V.Lerp(rim[k],rim[j],t);
                            V normal=Ray(k+2.4f*u+phase);
                            float rise=.14f+.057f*Cos(3*u+phase);
                            V mid=root+rise*(outward*.31f+Y*.65f+normal*.31f);
                            V tip=mid+rise*(normal*.72f+Y*.64f);
                            V cross=V.Cross(normal,Y)*.031f;
                            Strip(root-cross*.4f,mid-cross,mid+cross,root+cross*.4f,"138D72",0,.15f);
                            mesh.Face(mid-cross,tip,mid+cross,"66C274",.15f,.41f,.15f);
                        }
                    }
                    if(k%3!=0)
                    {
                        V tip=V.Lerp(cap[k],rim[k],R(.34f,.98f))+Y*.006f;
                        mesh.Tri(cap[k]+Y*.006f,tip,cap[j]+Y*.006f,Pick(Algae),-1);
                    }
                }
            }

            // Acropora: horizontal elbows carry staggered vertical shoots.
            // Each daughter grows away from the interior of its parent.
            void Staghorn(V p,float scale,int shade)
            {
                V root=p+Y*scale*.22f;
                Branch(p,root,.105f*scale,.09f*scale,Dark[shade],0,.016f,6);
                float phase=R(0,Tau);
                for(int j=0;j<6;j++)
                {
                    V dir=Ray(phase+j*2.4f);
                    V side=V.Cross(Y,dir);
                    V elbow=root+scale*(dir*R(.15f,.33f)+Y*R(.11f,.26f));
                    V end=elbow+scale*(dir*R(.11f,.32f)+Y*R(.07f,.23f));
                    V start=j%2==0?root:V.Lerp(p,root,.72f);
                    Branch(start,elbow,scale*.078f,scale*.062f,Dark[shade],.013f,.035f,5);
                    Branch(elbow,end,scale*.068f,scale*.037f,Body[shade],.035f,.057f,5);
                    for(int k=0;k<4;k++)
                    {
                        float t=k/3f;
                        V basePoint=V.Lerp(elbow,end,t);
                        V outward=dir*R(-.035f,.14f)+side*R(.05f,.19f)*(k%2==0?-1:1);
                        V knuckle=basePoint+(outward+Y*R(.09f,.18f))*scale;
                        V tip=knuckle+scale*(outward*.43f+Y*R(.08f,.25f));
                        float w=Lerp(.035f,.057f,t);
                        Branch(basePoint,knuckle,.041f*scale,.032f*scale,Body[shade],w,.072f);
                        Branch(knuckle,tip,.034f*scale,.023f*scale,Rim[shade],.072f,.1f);
                        Branch(tip,tip+Y*.047f*scale,.024f*scale,0,Bud[shade],.1f,.112f);
                        if(k%2!=0)continue;
                        V spur=knuckle+scale*(Y*.092f+dir*.073f-outward*.4f);
                        Branch(knuckle,spur,.026f*scale,.018f*scale,Body[shade],.072f,.09f);
                        Branch(spur,spur+Y*.041f*scale,.019f*scale,0,Rim[shade],.09f,.1f);
                    }
                }
            }

            // Gorgonians form open lace rather than a filled surface. The
            // midrib, lateral veins and irregular cross-links all share nodes.
            void Fan(V p,float scale,float angle,int shade)
            {
                V side=Ray(angle),normal=V.Cross(side,Y);
                V foot=p+Y*.21f*scale;
                Branch(p,foot,.082f*scale,.05f*scale,Dark[shade],0,.015f,5);
                const int rays=11, steps=7;
                var nodes=new V[rays,steps+1];
                float bend=R(-.33f,.33f);
                for(int i=0;i<rays;i++)
                {
                    float u=i/(rays-1f)*2-1;
                    float reach=R(.9f,1.1f);
                    nodes[i,0]=foot;
                    for(int j=1;j<=steps;j++)
                    {
                        float t=j/(float)steps;
                        float a=u*1.19f+R(-.07f,.07f);
                        float spread=Sin(a)*1.04f+bend*t;
                        float rise=.38f+.84f*Cos(a)+R(-.044f,.044f);
                        V curl=normal*(.14f*Sin(5*u+t*4)+.15f*u*u);
                        V pt=foot+scale*t*reach*(side*spread+Y*rise+curl);
                        V prev=nodes[i,j-1];
                        nodes[i,j]=pt;
                        float w=.015f+.19f*t,w0=w-.19f/steps;
                        float r=scale*(.034f-.025f*t);
                        string tone=j<3?Dark[shade]:j<6?Body[shade]:Rim[shade];
                        Branch(prev,pt,r+scale*.005f,r,tone,w0,w,3);
                        if(i>0 && j>2 && random.Next(4)!=0)
                        {
                            int k=j>3 && random.Next(3)==0?j-1:j;
                            V mate=nodes[i-1,k];
                            float wm=.015f+.19f*k/steps;
                            V joint=(pt+mate)*.5f+scale*(Y*R(-.067f,.064f)+normal*R(-.042f,.042f));
                            Branch(pt,joint,scale*.012f,scale*.009f,tone,w,(w+wm)*.5f,3);
                            Branch(joint,mate,scale*.009f,scale*.011f,tone,(w+wm)*.5f,wm,3);
                        }
                        if(j<4)continue;
                        V shoot=pt+scale*(Y*R(.07f,.17f)+side*(.071f*u+R(-.09f,.09f)));
                        Branch(pt,shoot,scale*.014f,scale*.008f,Rim[shade],w,w+.01f,3);
                        Branch(shoot,shoot+Y*.031f*scale,scale*.011f,0,Bud[shade],w+.01f,w+.015f,3);
                    }
                }
            }

            // Thin, bright growth margins around overlapping whorls.
            void Table(V p,float scale,int shade)
            {
                float phase=R(0,Tau);
                for(int j=0;j<4;j++)
                {
                    V dir=Ray(phase+j*2.4f);
                    V root=p+scale*(dir*R(.13f,.32f)+Y*(.19f+j*.118f));
                    float size=scale*R(.38f,.58f)*(1-j*.066f);
                    Branch(p,root,.113f*scale,.069f*scale,Dark[shade],0,.023f,5);
                    const int n=16;
                    var lip=new V[n];
                    var inside=new V[n];
                    V tilt=Y*R(-.21f,.21f);
                    for(int i=0;i<n;i++)
                    {
                        float a=i*Tau/n;
                        float wave=.071f*Sin(3*a+phase)+.044f*Cos(7*a-phase);
                        V dr=Ray(a);
                        float r=.92f+wave+R(-.045f,.045f);
                        V rise=Y*(.23f+wave)+tilt*V.Dot(dir,dr);
                        lip[i]=root+size*(dr*r+rise);
                        inside[i]=root+size*(dr*r*.84f+rise*.68f);
                    }
                    for(int i=0;i<n;i++)
                    {
                        int k=(i+1)%n;
                        V under=lip[i]-Y*.042f*scale,next=lip[k]-Y*.042f*scale;
                        mesh.Face(root,inside[k],inside[i],Body[shade],.023f,.059f,.059f);
                        Strip(inside[i],lip[i],lip[k],inside[k],Rim[shade],.059f,.068f);
                        mesh.Quad(under,lip[i],lip[k],next,Bud[shade],.068f);
                        mesh.Face(root-Y*.045f*scale,under,next,Dark[shade],.023f,.068f,.068f);
                        if(i%2!=0)continue;
                        V bud=V.Lerp(root,inside[i],R(.27f,.94f));
                        Branch(bud,bud+Y*size*R(.063f,.16f),size*.044f,0,Rim[shade],.046f,.052f,4);
                    }
                }
            }

            // A flared rim, constricted throat and recessed dark cavity make
            // the tubes readable even in steep aerial views.
            void Sponge(V p,float scale,int shade)
            {
                float phase=R(0,Tau);
                for(int j=0;j<6;j++)
                {
                    V dir=Ray(phase+j*2.4f);
                    V root=p+scale*(dir*(j==0?0:.16f));
                    float length=scale*(j==0?.84f:R(.34f,.73f));
                    float width=length*R(.14f,.225f);
                    V drift=dir*R(.14f,.47f);
                    V end=root+length*(Y+drift);
                    int n=j==0?9:7;
                    V Point(int i,int ring)
                    {
                        float a=i*Tau/n;
                        V q=Ray(a)*width*(1+.085f*Sin(3*a+phase));
                        V tip=end+Y*width*(.12f*Cos(4*a)+.37f*V.Dot(dir,Ray(a)));
                        switch(ring)
                        {
                            case 0:return root+q*.69f;
                            case 1:return V.Lerp(root,end,.48f)+q*.88f-dir*.035f*length;
                            case 2:return V.Lerp(root,end,.79f)+q*.79f;
                            case 3:return tip+q*1.09f;
                            case 4:return tip+q*.71f-Y*.054f*width;
                            default:return V.Lerp(root,end,.73f)+q*.45f;
                        }
                    }
                    for(int i=0;i<n;i++)
                    {
                        int k=(i+1)%n;
                        void Wall(int from,string col,float a,float b)
                        {
                            Strip(Point(i,from),Point(i,from+1),Point(k,from+1),Point(k,from),col,a,b);
                        }
                        Wall(0,Dark[shade],0,.027f);
                        Wall(1,Body[shade],.027f,.061f);
                        Wall(2,i%3==0?Body[shade]:Rim[shade],.061f,.084f);
                        Wall(3,Bud[shade],.084f,.084f);
                        Wall(4,Dark[shade],.084f,.061f);
                        mesh.Tri(Point(i,5),V.Lerp(root,end,.69f),Point(k,5),"2D233B",.061f);
                    }
                }
            }

            // Two slivers per articulated segment. The asymmetrical blade
            // profile rolls in the current and tapers to a flexible tip.
            void Seagrass(V p,float height,int blades)
            {
                V current=Ray(R(-.5f,.5f));
                string shadow=Pick(Grass),tip=Pick(Lime);
                for(int k=0;k<blades;k++)
                {
                    V dir=Ray(k*2.4f);
                    V root=p+dir*R(.015f,.19f)-Y*.085f;
                    float length=height*R(.52f,1.19f);
                    float width=R(.024f,.06f)*Sqrt(length);
                    float twist=R(-1.37f,1.37f);
                    V lastA=root-V.right*width*.25f,lastB=root+V.right*width*.25f;
                    float lastW=0;
                    float spread=R(.085f,.39f);
                    for(int i=1;i<=4;i++)
                    {
                        float t=i/4f;
                        V drift=dir*spread*t+current*(.24f*t+.125f*Sin(7*t+k));
                        V center=root+length*t*(Y*(1-.21f*spread*t)+drift);
                        V edge=Ray(k*2.4f+1.5f+twist*t)*width*(.033f+Sin(PI*Pow(t,.83f)));
                        V a=center-edge,b=center+edge;
                        float w=t*t;
                        string color=i<2?"176350":i<4?shadow:tip;
                        Strip(lastA,a,b,lastB,color,lastW,w);
                        lastA=a;lastB=b;lastW=w;
                    }
                }
            }

            void Star(V p,float r)
            {
                float phase=R(0,Tau);
                V center=p+Y*r*.255f;
                for(int j=0;j<5;j++)
                {
                    float angle=phase+j*Tau/5;
                    V direction=Ray(angle);
                    V side=V.Cross(direction,Y);
                    V left=p+Ray(angle-Tau/10)*r*.37f;
                    V right=p+Ray(angle+Tau/10)*r*.37f;
                    V end=p+r*(direction*R(.83f,1.1f)+side*R(-.15f,.15f)+Y*.038f);
                    V mid=V.Lerp(center,end,.54f)+Y*r*.086f;
                    V a=V.Lerp(left,end,.49f)+Y*r*.062f;
                    V b=V.Lerp(right,end,.49f)+Y*r*.062f;
                    mesh.Quad(left,center,mid,a,"EB532E");
                    mesh.Quad(center,right,b,mid,"FF8542");
                    mesh.Tri(a,mid,end,"FF7551");
                    mesh.Tri(mid,b,end,"EC4F26");
                    for(int i=1;i<=2;i++)
                    {
                        V q=i==1?V.Lerp(center,mid,.68f):V.Lerp(mid,end,.35f);
                        Branch(q-Y*r*.011f,q+Y*r*.046f,r*.041f,0,"FFF3A3",0,0,4);
                    }
                }
            }

            void Scallop(V p,float r)
            {
                float phase=R(0,Tau);
                V spine=Ray(phase),side=V.Cross(Y,spine);
                V Point(int i,float t)
                {
                    float angle=-1.04f+2.08f*i/14;
                    float rib=i%2==0?1:.86f;
                    float rise=.28f*Sin(PI*t)+t*.105f+.18f*(rib-.9f);
                    return p+r*(t*(spine*Cos(angle)+side*Sin(angle))*(.89f+rib*.1f)+Y*rise*Cos(angle*.7f));
                }
                for(int i=0;i<14;i++)
                {
                    V a=Point(i,.59f),b=Point(i+1,.59f);
                    V c=Point(i,1),d=Point(i+1,1);
                    string tone=i%2==0?"E4A979":"FFE7B9";
                    mesh.Tri(p,a,b,tone);
                    mesh.Quad(a,c,d,b,tone);
                    mesh.Quad(c,c-Y*r*.16f,d-Y*r*.16f,d,"9C766A");
                }
            }

            void Rubble(V p,float r)
            {
                string pigment=Pick(Sand);
                V top=p+Y*r*.46f;
                for(int j=0;j<5;j++)
                {
                    V a=Ray(j*Tau/5), b=Ray((j+1)*Tau/5);
                    mesh.Tri(p+a*r-Y*.04f,top,p+b*r-Y*.04f,pigment,-1);
                }
            }

            // Lower colonies fill the wet edge in scales of crustose coral.
            // Each cup grows out of the shelf rather than a common plane.
            void Cups(V p,float r,int shade)
            {
                float phase=R(0,Tau);
                for(int n=0;n<4;n++)
                {
                    V d=Ray(phase+n*2.4f);
                    V basePoint=p+r*(d*.38f-Y*.34f);
                    V heart=p+r*(d*.55f+Y*(.15f+.14f*n));
                    float size=r*R(.47f,.82f);
                    V Edge(int i)
                    {
                        V dir=Ray(i*Tau/8);
                        float lift=.31f+.14f*Cos(3*i+phase)+.27f*V.Dot(d,dir);
                        return heart+size*(dir+Y*lift);
                    }
                    V prev=Edge(0);
                    for(int k=1;k<=8;k++)
                    {
                        V edge=Edge(k%8);
                        V a=V.Lerp(heart,prev,.72f),b=V.Lerp(heart,edge,.72f);
                        mesh.Face(basePoint,prev,edge,Dark[shade],0,.042f,.042f);
                        mesh.Face(heart,b,a,Body[shade],.018f,.03f,.03f);
                        Strip(a,prev,edge,b,Rim[shade],.03f,.042f);
                        prev=edge;
                    }
                }
            }

            void Anemone(V p,float height,int shade)
            {
                float phase=R(0,Tau);
                for(int i=0;i<17;i++)
                {
                    V outwards=Ray(phase+2.4f*i);
                    V side=V.Cross(Y,outwards);
                    float length=R(.57f,1.16f)*height;
                    V offset=outwards*R(.27f,.61f);
                    V root=p+height*(offset*.23f-Y*.16f);
                    V a=root+height*offset*.58f+Y*length*.65f;
                    V q=a+length*(Y*.22f+side*R(-.18f,.18f));
                    V tip=q+length*(Y*.29f+V.right*.17f+offset*.16f);
                    V w=side*height*.068f + Y*height*.011f;
                    Strip(root-w, a-w, a+w,root+w,Dark[shade],0,.054f);
                    Strip(a-w,q-w*.8f,q+w*.8f,a+w,Body[shade],.054f,.143f);
                    Strip(q-w*.8f,tip-w*.39f,tip+w*.39f,q+w*.8f,Rim[shade],.143f,.22f);
                }
            }

            void Outcrop(V p,int bank,int index,float h)
            {
                V land=V.forward*bank;
                int orientation=p.x>1?-1:p.x<-1?1:random.Next(2)==0?1:-1;
                V along=V.right*orientation;
                int shape=(index+variant+(bank<0?1+variant%2:0))%3;
                int color=(index*5+variant*2)%6;
                int complement=(color+2+variant)%6;
                float radius=R(1.38f,1.86f);
                Shelf(p,radius,R(1.19f,1.54f),h,13);
                V foot=p+Y*(h*.79f);
                if(shape==0)Staghorn(foot,R(1.12f,1.29f),color);
                else if(shape==1)Fan(foot,R(1.02f,1.14f),R(-.97f,.97f),color);
                else Table(foot,R(1.23f,1.51f),color);

                // The terrace projects towards the viewer in the channel.
                V near=p-land*1.31f-along*.46f;
                float low=R(.31f,.69f);
                Shelf(near,.95f,.82f,low,9);
                Sponge(near+Y*(low*.78f)-land*.21f,R(.77f,1.19f),complement);
                V spur=p+along*1.39f-land*.57f;
                float middle=h*R(.43f,.81f);
                Shelf(spur,.93f,.86f,middle,10);
                V joint=spur+Y*(middle*.83f);
                if(shape==0)Table(joint,.84f,complement);
                else if(shape==1)Staghorn(joint,.75f,(color+4)%6);
                else Fan(joint,.79f,R(.64f,1.72f),(color+3)%6);

                for(int k=0;k<5;k++)
                {
                    V d=Ray(2.4f*k+index);
                    V ridge=p+d*R(1.09f,1.55f);
                    Shelf(ridge,R(.34f,.73f),R(.38f,.72f),h*R(.24f,.65f),7);
                }
                for(int k=0;k<5;k++)
                {
                    V d=Ray(R(0,Tau));
                    V patch=p+along*R(-1.38f,1.38f)+d*.24f+land*R(.91f,1.42f);
                    Seagrass(patch,R(.78f,1.51f),10);
                }
                for(int k=0;k<4;k++)
                {
                    V grass=p-land*R(1.42f,1.82f)+along*R(-1.26f,1.42f);
                    Seagrass(grass,R(.57f,.94f),8);
                }
                V beach=p-land*R(1.98f,2.31f)+along*R(-1,1);
                Star(beach,R(.19f,.34f));
                Scallop(beach+along*R(.48f,.88f),R(.16f,.29f));
                for(int k=0;k<12;k++)
                {
                    V p1=beach+along*R(-1.28f,1.43f)-land*R(-.43f,.33f);
                    Rubble(p1,R(.061f,.145f));
                }

                // A second, smaller order of silhouettes runs across the
                // shelves. The emerald blades separate adjacent warm hues.
                for(int j=0;j<3;j++)
                {
                    V d=Ray(j*2.4f+index);
                    Seagrass(p+d*.58f+Y*h*.88f,R(.49f,.86f),7);
                }
                Cups(p-along*.71f+Y*h*.88f,.39f,(color+1)%6);
                Cups(p+along*.48f-land*.49f+Y*h*.89f,.34f,(color+3)%6);
                Cups(near-along*.39f+Y*low*.89f,.26f,(complement+3)%6);
                Cups(spur+along*.39f+Y*middle*.86f,.3f,color);
                Anemone(p+land*.37f-along*.47f+Y*h*.93f,.54f,complement);
                Anemone(near+along*.36f+Y*low*.93f,.39f,color);
                Anemone(spur-land*.41f+Y*middle*.85f,.31f,complement);
                Seagrass(near-along*.29f-land*.27f+Y*low*.91f,.62f,6);
            }

            public void Populate()
            {
                // The sand corridor is deliberately offset between banks.
                // No mirroring: stagger the broadest masses on opposite sides.
                for(int i=0;i<6;i++)
                {
                    int bank=i<3?1:-1;
                    float x=(i%3-1)*5.02f+bank*.42f+R(-.39f,.39f);
                    float z=bank*(4.88f+.59f*Sin(1.75f*i+variant)+R(-.17f,.17f));
                    float height=R(.72f,1.12f)+.24f*Cos((i+variant)*2.42f);
                    Outcrop(new V(x,0,z),bank,i,height);
                }
                // Low solitary colonies feather the transitions across tiles.
                for(int j=0;j<7;j++)
                {
                    int side=j%2==0?-1:1;
                    V p=new V(R(-7.17f,7.17f),0,side*R(2.08f,3.34f));
                    if(j%2==0)
                    {
                        Scallop(p,R(.19f,.27f));
                        Star(p+V.right*.43f,R(.13f,.19f));
                    }
                    else
                    {
                        Shelf(p,.48f,.46f,.24f,7);
                        Seagrass(p+V.right*.33f,R(.46f,.75f),10);
                    }
                }
            }
        }
    }
}
