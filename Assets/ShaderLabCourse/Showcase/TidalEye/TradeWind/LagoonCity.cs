using UnityEngine;
using static UnityEngine.Mathf;
using V = UnityEngine.Vector3;

namespace ShaderLabCourse.Showcase.TradeWind
{
    // One world-space mesh. Distances across the two banks are measured from
    // the navigable canal axis, positive away from the centre on either side.
    internal static class LagoonCity
    {
        const float Axis=-115, Crossing=38, Tau=2*PI;
        const float Channel=-1, Glow=-1.5f, Spray=-1.75f;
        const string Cream="ECDABB", Stone="D8AE75", Sand="C78656", Brick="974E44",
                     Shade="80424A", Ink="302E47", Roof="137776", Jade="2DB399",
                     Blue="1D5161", Gold="E8A73E", Light="FFDA87", Rose="D63956",
                     Foam="DDFFF2", Water="1CCFD5";
        static readonly V X=V.right,Y=V.up,Z=V.forward;
        static V P(float x,float y,float z)=>new V(x,y,z);
        static V Bank(int side,float u,float y,float z)=>new V(Axis+side*u,y,z);
        static V Rad(float a)=>X*Cos(a)+Z*Sin(a);

        public static Mesh Build()
        {
            var m=new InkMesh();
            Embankment(m,-1);
            Embankment(m,1);
            // The palace garden projects past the start of the east gallery.
            V prow=Bank(1,20.7f,0,5.22f);
            m.Rod(prow-Y*1.2f,prow+Y*9.48f,3.17f,Brick,16,3.3f);
            m.Rod(prow+Y*9.48f,prow+Y*9.96f,3.32f,Cream,16,3.53f);
            m.Rod(prow-Y*2.4f,prow+Y*.93f,3.68f,Ink,16,3.52f);
            m.Rod(prow+Y*.93f,prow+Y*1.28f,3.54f,Stone,16);
            m.Rod(prow+Y*8.74f,prow+Y*9.06f,3.45f,Gold,16);
            for(int k=0;k<3;k++)
            {
                V n=Rad(PI+(k+.5f)*PI/8);
                Casement(m,prow+n*3.22f+Y*2.41f,n,.44f,4.66f,k==1);
            }
            // The three original courts now share one continuous shoreline.
            TideArchitecture.SunGarden(m,Bank(-1,21,10,7.9f),0);
            TideArchitecture.Palace(m,Bank(1,20.7f,10,5.22f),1);
            TideArchitecture.Observatory(m,Bank(1,26,24,38),0);
            Campanile(m,Bank(-1,29,10,27));
            Loggia(m,Bank(-1,29.48f,10,14.7f),4);
            Loggia(m,Bank(1,26.5f,10,20.5f),5);
            Loggia(m,Bank(-1,27,10,46.7f),3);
            LanternHouse(m,Bank(1,23.5f,10,47.6f),3.96f);
            CrossingBridge(m);
            NorthLanding(m);
            return m.Bake("The Meridian / arcades of the bronze sun",true);
        }

        // A ruled stone slab between two edges of a curved terrace.
        static void Slab(InkMesh m,V a,V b,V c,V d,float h,string front,string top)
        {
            V down=h*Y;
            m.Quad(a,b,c,d,top);
            m.Quad(a-down,b-down,c-down,d-down,Shade);
            m.Quad(a,b,b-down,a-down,front);
            m.Quad(d,c,c-down,d-down,front);
            m.Quad(a,d,d-down,a-down,front);
            m.Quad(b,c,c-down,b-down,front);
        }

        static void Column(InkMesh m,V p,float h,float r)
        {
            m.Rod(p,p+Y*.39f,r*1.44f,Stone,7,r*1.14f);
            m.Rod(p+Y*.37f,p+Y*(h-.53f),r,Cream,7,r*.78f);
            m.Rod(p+Y*(h-.56f),p+Y*(h-.19f),r*.86f,Gold,7,r*1.57f);
            m.Box(p+Y*(h-.1f),P(r*2.91f,.24f,r*2.91f),Stone);
        }

        // A true open intrados, extruded voussoirs and two inset cornices.
        // The central arch springs at y=15.4 with a 13 m inner half-span.
        static void Arch(InkMesh m,V a,V b,float rise,float depth,bool principal=false)
        {
            V u=(b-a).normalized,w=V.Cross(Y,u),mid=(a+b)*.5f;
            float span=(b-a).magnitude*.5f-(principal?.8f:.35f);
            float rim=principal?1.14f:.31f;
            int n=principal?30:8;
            V Curve(int j,float outwards)
            {
                float angle=PI*j/n;
                return mid+u*((span+outwards)*Cos(angle))+Y*((rise+outwards)*Sin(angle));
            }
            for(int j=0;j<n;j++)
            {
                V l=Curve(j,0), r=Curve(j+1,0);
                V tl=Curve(j,rim), tr=Curve(j+1,rim);
                V edge=w*depth;
                m.Quad(l-edge,r-edge,r+edge,l+edge,principal?Blue:Shade);
                for(int sign=-1;sign<=1;sign+=2)
                {
                    V f=edge*sign;
                    string c=j==n/2 || j==n/2-1?Gold:j%3==1?Stone:Cream;
                    m.Quad(l+f,r+f,tr+f,tl+f,c);
                    V e=tl+f,g=tr+f;
                    float top=mid.y+rise+rim+.16f;
                    m.Quad(e,g,g+Y*(top-g.y),e+Y*(top-e.y),principal?Stone:Sand);
                    if(!principal)continue;
                    V emb=f+sign*w*.045f;
                    m.Quad(l+emb,r+emb,Curve(j+1,.16f)+emb,Curve(j,.16f)+emb,Light,Glow);
                    m.Quad(tl+emb,tr+emb,Curve(j+1,rim-.29f)+emb,Curve(j,rim-.29f)+emb,Roof);
                }
            }
        }

        // Ashlar water tables rise above the spring tide. Projecting courses turn
        // the corner beneath the loggias, leaving a solid footing in a trough.
        static void Quay(InkMesh m,int side)
        {
            V basePoint=Bank(side,27,0,27.5f);
            m.Box(basePoint+Y*3.78f,P(9.67f,11.14f,48.8f),side<0?Brick:Sand);
            m.Box(basePoint-Y*.52f,P(10.32f,5.99f,49.26f),Shade);
            m.Box(basePoint-Y*1.09f,P(10.86f,3.47f,49.8f),Ink);
            m.Box(basePoint+Y*.69f,P(11.13f,.29f,50.04f),Blue);
            m.Box(basePoint+Y*2.47f,P(10.74f,.38f,49.79f),Stone);
            m.Box(basePoint+Y*2.81f,P(10.03f,.34f,49.25f),Brick);
            m.Box(basePoint+Y*8.89f,P(10.31f,.42f,49.51f),Stone);
            m.Box(basePoint+Y*9.14f,P(10.85f,.21f,49.86f),Shade);
            foreach(int end in new[]{-1,1})
            {
                V n=Z*end;
                V face=basePoint+n*24.4f;
                for(int row=0;row<3;row++)
                for(int j=0;j<6;j++)
                {
                    float dx=(j-2.5f)*1.68f+(row==1?.19f:0);
                    m.Box(face+X*dx+n*.239f+Y*(1.05f+.49f*row),
                        P(1.63f,.45f,.09f),(row+j)%3==0?"995454":"78404A");
                }
                for(int j=-1;j<=1;j++)
                {
                    V foot=face+X*j*3.13f;
                    Casement(m,foot+Y*3.3f,n,1.01f,3.17f,j==0);
                    if(j!=0)Blossom(m,foot+Y*3.49f+n*.49f,X,n);
                }
                for(int j=-1;j<=1;j+=2)
                {
                    V edge=face+X*(4.64f*j);
                    Column(m,edge+Y*2.74f,5.96f,.287f);
                    Lamp(m,face+X*(1.57f*j)+Y*6.69f,n);
                    V pile=edge+n*1.29f;
                    m.Rod(pile-Y*2.67f,pile+Y*2.61f,.31f,"593740",7);
                    m.Rod(pile+Y*2.35f,pile+Y*2.81f,.39f,Gold,7);
                    m.Gem(pile+Y*2.91f,P(.24f,.35f,.24f),Light,6);
                }
                // Close the formerly unsupported end of the side arcade with
                // a transverse vault. The palace outfall occupies the east end.
                if(side<0||end>0)
                {
                    V pier=Bank(side,15.56f,0,end<0?3:side<0?51:52);
                    V buttress=pier+X*side*6.41f;
                    m.Box(buttress+Y*.34f,P(1.63f,4.47f,2.19f),Shade);
                    Column(m,buttress+Y*2.51f,4.11f,.43f);
                    Arch(m,pier+Y*6.6f,buttress+Y*6.6f,2.19f,.68f);
                    Lamp(m,(pier+buttress)*.5f+Y*8.86f,n);
                }
                for(int k=-2;k<=2;k++)
                {
                    V keystone=face+X*(2.05f*k)+n*.27f;
                    m.Box(keystone+Y*8.58f,P(.42f,.54f,.48f),Stone);
                }
                Blossom(m,face+X*3.12f*side+n*.83f+Y*9.86f,X,n);
            }
        }

        // Real curved fanlight, radial bronze bars and moulded sill. Facing
        // may be any azimuth, including the facets on the bridge drums.
        static void Casement(InkMesh m,V p,V facing,float radius,float h,bool gilded)
        {
            V u=Vector3.Cross(Y,facing);
            V O(float x,float y,float z)=>p+u*x+Y*y+facing*z;
            V spring=O(0,h,.081f);
            V Arc(float a,float r)=>spring+r*(u*Cos(a)+Y*Sin(a));
            string pane=gilded?"22697A":"163754";
            m.Quad(O(-radius,0,.081f),O(radius,0,.081f),spring+u*radius,spring-u*radius,pane,-1.25f);
            for(int k=0;k<8;k++)
            {
                float a=k*PI/8,b=(k+1)*PI/8;
                V v=Arc(a,radius),w=Arc(b,radius);
                m.Tri(spring,v,w,pane,-1.25f);
                V f=facing*.099f;
                float rim=radius*1.27f;
                m.Quad(v+f,w+f,Arc(b,rim)+f,Arc(a,rim)+f,k==3||k==4?Gold:k%2==0?Stone:Cream);
                m.Quad(v,w,w+f,v+f,Shade);
                m.Quad(Arc(a,rim)+f,Arc(b,rim)+f,Arc(b,rim)-f,Arc(a,rim)-f,Brick);
                if(k%2==0 && k>0)
                    m.Tri(spring+f*.55f,Arc(a-.054f,radius)+f*.55f,Arc(a+.054f,radius)+f*.55f,Gold);
            }
            for(int j=-1;j<=1;j++)
            {
                V a=O(j*radius*1.087f,0,.135f);
                m.Rod(a,a+Y*h,j==0?.046f:radius*.146f,j==0?Gold:Cream,5);
            }
            m.Rod(O(-radius,h,.19f),O(radius,h,.19f),.069f,Gold,5);
            m.Rod(O(-radius,h*.46f,.18f),O(radius,h*.46f,.18f),.057f,Roof,5);
            m.Gem(O(0,h,.203f),P(.14f,.22f,.14f),Light,5);
            V end=u*radius*1.41f;
            Slab(m,p-end,p+end,p+end+facing*.61f,p-end+facing*.61f,.24f,Stone,Cream);
        }

        static void Blossom(InkMesh m,V p,V u,V n)
        {
            m.Rod(p-u*1.15f,p+u*1.15f,.19f,Brick,5);
            for(int j=-3;j<=3;j++)
            {
                V leaf=p+u*(j*.331f)-Y*(.069f+.22f*Sin(p.z+j*2.92f));
                m.Gem(leaf,P(.28f,.37f,.28f),j%2==0?"287154":"558E41",4);
                m.Gem(leaf+n*.155f+Y*.096f,P(.205f,.21f,.2f),j%3==0?"FF8D69":Rose,4);
                if(j%3==0)
                    m.Tri(leaf-u*.17f,leaf+u*.17f,leaf-Y*.95f+n*.15f,"3A8458");
            }
        }

        static void Lamp(InkMesh m,V p,V n)
        {
            V q=p+n*.84f;
            m.Rod(p,q,.059f,Ink,5);
            m.Rod(q,q-Y*.39f,.045f,Gold,4);
            m.Rod(q-Y*.37f,q-Y*.71f,.11f,Roof,6,.41f);
            m.Rod(q-Y*.71f,q-Y*1.32f,.29f,Light,6,.21f);
            m.Gem(q-Y*1.34f,P(.28f,.163f,.28f),Gold,6);
            V u=Vector3.Cross(Y,n);
            V light=q+n*.315f-Y*.95f;
            m.Quad(light-u*.157f,light+Y*.19f,light+u*.157f,light-Y*.21f,Light,Glow);
        }

        static void Embankment(InkMesh m,int side)
        {
            V outwards=X*side;
            float Station(int j)=>side<0 && j==7?51:3+j*7;
            V Facade(int j)=>Bank(side,14.7f+3.76f*Sin(j*PI/7),0,Station(j));
            V Rear(int j)=>Bank(side,side<0?35:32,0,Station(j));
            // The upper canal follows the stone cornice. The lower level is
            // open to the sea, leaving a dark layer of reflected vaults.
            Quay(m,side);
            for(int j=0;j<=7;j++)
            {
                V p=Facade(j);
                if(j!=5)
                {
                    m.Box(p+Y*.25f,P(3.21f,3.91f,2.39f),Shade);
                    m.Box(p+Y*2.11f,P(3.51f,.42f,2.53f),Sand);
                    m.Box(p+Y*2.43f,P(3.64f,.24f,2.68f),Cream);
                    Column(m,p-outwards*.78f+Y*2.53f,4.09f,.455f);
                    Column(m,p+outwards*.78f+Y*2.53f,4.09f,.455f);
                }
                if(j==7)break;
                V q=Facade(j+1),a=p-outwards*1.41f,b=q-outwards*1.41f;
                V c=Rear(j+1),d=Rear(j);
                Arch(m,p+Y*6.6f,q+Y*6.6f,2.19f,1.07f);
                Slab(m,a+Y*9.81f,b+Y*9.81f,c+Y*9.81f,d+Y*9.81f,.58f,Cream,Stone);
                Slab(m,a+Y*10,b+Y*10,c+Y*10,d+Y*10,.19f,Roof,Stone);
                V x=a+Y*10.07f,y=b+Y*10.07f,t=outwards*2.62f;
                m.Quad(x,y,y+t,x+t,Water,Channel);
                m.Rod(x+t,y+t,.195f,Cream,5);
                bool falls=(side<0?(j==1||j==3):(j==2||j==6));
                if(falls)
                {
                    m.Rod(x,V.Lerp(x,y,.29f),.19f,Gold,5);
                    m.Rod(V.Lerp(x,y,.71f),y,.19f,Gold,5);
                    Cascade(m,(x+y)*.5f,-outwards,2.95f);
                }
                else m.Rod(x,y,.182f,Gold,5);
                if(j==4||j==5)continue;
                V patio=p+Y*10+outwards*2.44f;
                Cypress(m,patio,3.2f+1.72f*Cos(j*2.2f));
                Flowers(m,a+Y*10.2f,outwards,side*j);
                V panel=(p+q)*.5f;
                panel.x=Axis+side*22.165f;
                Casement(m,panel+Y*3.21f,-outwards,1.46f,3.15f,j%2==1);
            }
        }

        // Split spray into a darker base and a broken white edge. The surf tag
        // lets the water shader move this rim independently from the island.
        internal static void Surf(InkMesh m,V p,V outwards,float radius,int seed)
        {
            V side=V.Cross(Y,outwards);
            int n=6;
            V Ring(int i)=>p+Rad(i*Tau/n)*radius;
            float h=(.51f+.26f*Sin(seed*2.14f))*radius;
            V apex=p+Y*h+outwards*radius*.29f;
            for(int i=0;i<n;i++)
            {
                V a=Ring(i),b=Ring((i+1)%n);
                V u=V.Lerp(a,apex,.33f),v=V.Lerp(b,apex,.33f);
                m.Quad(a,b,v,u,"51B3B4",Spray);
                m.Tri(u,v,apex,i%2==0?Foam:"B1E9DD",Spray);
            }
            V peak=apex+outwards*radius*.5f+Y*h*.65f;
            m.Tri(apex,peak+Y*.13f,apex+side*.14f,Foam,Spray);
            m.Tri(peak+Y*.27f,peak+side*.073f,peak-side*.068f,Foam,Spray);
        }

        static void Cascade(InkMesh m,V lip,V outwards,float width)
        {
            V across=V.Cross(Y,outwards);
            for(int k=0;k<8;k++)
            {
                float u=(k-4)*width/8,v=(k-3)*width/8;
                V a=lip+across*u,b=lip+across*v;
                V c=b+outwards*.44f-Y*.28f,d=a+outwards*.44f-Y*.28f;
                V pool=lip+outwards*1.15f-Y*(lip.y+.32f);
                V l=pool+across*u*1.28f,r=pool+across*v*1.28f;
                m.Quad(a,b,c,d,Foam,-2);
                V w=outwards*.32f;
                V ca=V.Lerp(c,r,.37f)+w,da=V.Lerp(d,l,.37f)+w;
                string shade=k%4==0?"87CACB":k%3==1?"58C0C2":"2D9BA9";
                m.Quad(d,c,ca,da,shade,-2);
                m.Quad(da,ca,r,l,shade,-2);
                if(k%3!=0)
                {
                    V jet=outwards*.049f;
                    m.Tri(da+jet,V.Lerp(da,ca,.48f)+jet,V.Lerp(da,l,.33f+.28f*Cos(k*3))+jet,Foam,-2);
                }
                Surf(m,l+Y*.48f+outwards*.24f,outwards,.89f,k);
            }
        }

        static void Flowers(InkMesh m,V origin,V inward,int seed)
        {
            for(int j=0;j<8;j++)
            {
                V p=origin+Z*(j*.234f)-inward*.12f;
                p-=Y*(.087f+.71f*Abs(Cos(j*2.6f+seed)));
                m.Gem(p,P(.34f,.73f,.46f),j%3==0?"277A56":"54A44F",5);
                m.Gem(p-inward*.25f,P(.26f,.38f,.33f),j%3==0?"FF8879":Rose,5);
            }
        }

        static void Cypress(InkMesh m,V p,float h)
        {
            m.Rod(p,p+Y*.72f,.59f,Brick,7,.78f);
            m.Rod(p+Y*.72f,p+Y*.93f,.86f,Gold,7);
            m.Gem(p+Y*(h*.52f+.73f),P(h*.22f,h*.56f,h*.21f),"1F7654",6);
            m.Gem(p+Y*(h*.69f+.82f),P(h*.159f,h*.41f,h*.158f),"64AC54",6);
        }

        static void Loggia(InkMesh m,V p,int count)
        {
            // Opposite galleries have different numbers of bays, roof lengths
            // and wall pigments. Tall shutters open on the shadowed courtyard.
            int side=p.x>Axis?1:-1;
            V canal=-X*side;
            float length=count*3.72f;
            m.Box(p+Y*3.68f-canal*.74f,P(4.46f,7.36f,length),side<0?"BD7451":"D6AE7D");
            m.Box(p+Y*.25f,P(7.27f,.53f,length+.84f),Cream);
            for(int faceSign=-1;faceSign<=1;faceSign+=2)
            {
                V face=p-canal*.74f+Z*faceSign*length*.5f;
                for(int k=-1;k<=1;k+=2)
                    Casement(m,face+X*k+.92f*Y,Z*faceSign,.663f,4.38f,k>0);
                Blossom(m,face+Z*faceSign*.55f+Y*1.33f,X,Z*faceSign);
                Lamp(m,face+Y*6.83f,Z*faceSign);
            }
            V start=p-Z*length*.5f;
            for(int j=0;j<=count;j++)
            {
                V a=start+Z*(3.72f*j)+canal*3.23f;
                Column(m,a+Y*.5f,4.66f,.293f);
                if(j==count)break;
                V b=a+Z*3.72f;
                Arch(m,a+Y*5.16f,b+Y*5.16f,1.51f,.39f);
                V window=(a+b)*.5f-canal*1.72f+Y*3.36f;
                m.Box(window,P(.13f,4.04f,1.82f),Blue);
                m.Box(window+Y*.62f,P(.17f,.16f,1.82f),Gold);
                m.Box(window,P(.17f,4.04f,.12f),Stone);
                if(j%2==0)
                {
                    V knot=(a+b)*.5f+Y*7.23f+canal*.48f;
                    V left=knot-Z*.56f,right=knot+Z*.56f;
                    m.Quad(left,right,right-Y*2.6f,left-Y*2.6f,Rose);
                    m.Tri(left-Y*2.6f,right-Y*2.6f,knot-Y*3.42f,Gold);
                    m.Gem(knot+canal*.078f-Y*1.48f,P(.1f,.6f,.29f),Light,4);
                }
            }
            m.Box(p+Y*7.27f,P(7.58f,.41f,length+1.14f),Cream);
            m.Box(p+Y*7.58f,P(7.75f,.29f,length+1.21f),Blue);
            V end=Z*(length*.5f+.63f), l=p+Y*7.73f-end,r=p+Y*7.73f+end;
            V ridgeA=l+Y*2.41f+Z*2.18f,ridgeB=r+Y*2.41f-Z*2.18f;
            for(int s=-1;s<=1;s+=2)
            {
                V edge=X*s*3.87f;
                m.Quad(l+edge,r+edge,ridgeB,ridgeA,Roof,-1.1f);
                m.Rod(l+edge,ridgeA,.096f,Gold,5);
                m.Rod(r+edge,ridgeB,.096f,Gold,5);
            }
            m.Tri(l-X*3.87f,l+X*3.87f,ridgeA,Jade,-1.1f);
            m.Tri(r-X*3.87f,r+X*3.87f,ridgeB,Jade,-1.1f);
            m.Rod(ridgeA,ridgeB,.154f,Jade,6);
        }

        // Seamed copper panels over a ring of open stone columns.
        static void Cupola(InkMesh m,V basePoint,float r)
        {
            const int n=16;
            V Rib(int j,int tier)
            {
                float a=tier*PI*.125f;
                return basePoint+r*(Cos(a)*Rad(j*Tau/n)+1.1f*Y*Sin(a));
            }
            for(int j=0;j<n;j++)
            for(int i=0;i<4;i++)
            {
                V a=Rib(j,i),b=Rib(j+1,i),c=Rib(j+1,i+1),d=Rib(j,i+1);
                if(i==3)m.Tri(a,b,d,j%2==0?Roof:Jade);
                else m.Quad(a,b,c,d,j%2==0?Roof:"239A8B");
                if(j%4==0)
                {
                    V lift=Rad(j*Tau/n)*.034f+Y*.034f;
                    if(i==3)m.Tri(a+lift,V.Lerp(a,b,.082f)+lift,d+lift,Gold);
                    else m.Quad(a+lift,V.Lerp(a,b,.082f)+lift,V.Lerp(d,c,.082f)+lift,d+lift,Gold);
                }
            }
            V tip=basePoint+Y*r*1.1f;
            m.Rod(tip-Y*.13f,tip+Y*r*.79f,r*.105f,Gold,6,.018f);
            m.Gem(tip+Y*r*.29f,V.one*r*.155f,Light,7);
        }

        static void LanternHouse(InkMesh m,V p,float r)
        {
            m.Rod(p,p+Y*.58f,r,Blue,12);
            m.Rod(p+Y*.58f,p+Y*.88f,r*1.09f,Gold,12);
            for(int j=0;j<8;j++)
                Column(m,p+Y*.83f+Rad(j*PI*.25f)*r*.76f,r*1.19f,r*.11f);
            V cap=p+Y*(.83f+r*1.19f);
            m.Rod(cap,cap+Y*.42f,r*.94f,Stone,12,r*1.07f);
            m.Rod(cap+Y*.42f,cap+Y*.71f,r*1.09f,Gold,12);
            Cupola(m,cap+Y*.71f,r);
        }

        static void Campanile(InkMesh m,V p)
        {
            m.Box(p+Y*7.05f,P(6.19f,14.1f,6.19f),"D46E4F");
            for(int i=0;i<4;i++)
            {
                V u=Rad(i*PI*.5f),v=Vector3.Cross(Y,u);
                V a=p+u*3.12f;
                m.Box(a+v*2.89f+Y*7,P(.53f,14,.53f),Stone);
                for(int j=-1;j<=1;j+=2)
                {
                    V window=a+Y*5.41f+v*j*1.03f;
                    m.Box(window,P(.37f,4.26f,.37f),Ink);
                    m.Gem(window+Y*2.18f,V.one*.214f,Gold,5);
                }
                V face=a+Y*10.86f;
                m.Rod(face,face+u*.17f,2.12f,Gold,16);
                m.Rod(face+u*.17f,face+u*.24f,1.89f,Blue,16);
                V center=face+.27f*u;
                for(int j=0;j<12;j++)
                {
                    V dir=Y*Cos(j*PI/6)+v*Sin(j*PI/6);
                    m.Tri(center+dir*1.33f,center+dir*1.8f+Vector3.Cross(u,dir)*.15f,
                        center+dir*1.8f-Vector3.Cross(u,dir)*.15f,Light,Glow);
                }
                m.Rod(center,center+Y*.83f+v*.67f,.095f,Gold,5);
                m.Rod(center,center-Y*.48f-v*1.26f,.082f,Light,5);
            }
            m.Box(p+Y*13.89f,P(6.74f,.71f,6.74f),Cream);
            LanternHouse(m,p+Y*14.16f,3.52f);
        }

        // Both sides of the arch carry the same fine brass outline so the
        // slow approach from the north and the view back to the sea agree.
        static void CrossingBridge(InkMesh m)
        {
            V centre=Bank(1,0,0,Crossing);
            Arch(m,centre-X*13.8f+Y*15.4f,centre+X*13.8f+Y*15.4f,6.7f,2.51f,true);
            m.Box(centre+Y*23.58f,P(54,.82f,5.71f),Cream);
            m.Box(centre+Y*23.98f,P(54,.04f,5.88f),Roof);
            foreach(int s in new[]{-1,1})
            {
                V pier=centre+X*(s*15.68f);
                m.Rod(pier-Y*1.85f,pier+Y*3.1f,4.15f,Shade,12,3.78f);
                m.Rod(pier+Y*3.1f,pier+Y*3.68f,4.12f,Gold,12);
                m.Rod(pier+Y*3.68f,pier+Y*15.62f,3.47f,Stone,12);
                m.Rod(pier+Y*15.58f,pier+Y*16.42f,3.57f,Blue,12,3.97f);
                m.Rod(pier+Y*16.42f,pier+Y*23.97f,3.59f,Cream,12);
                m.Rod(pier+Y*16.38f,pier+Y*16.71f,3.87f,Gold,12);
                m.Rod(pier+Y*22.91f,pier+Y*23.22f,3.76f,Roof,12);
                for(int k=0;k<12;k++)
                {
                    V n=Rad((k+.5f)*Tau/12);
                    Casement(m,pier+n*3.35f+Y*5.12f,n,.50f,7.27f,k%3==0);
                }
                for(int i=0;i<12;i++)
                {
                    V q=pier+Rad(i*Tau/12)*3.48f;
                    Column(m,q+Y*3.68f,11.93f,.194f);
                    V a=pier+Rad(i*Tau/12)*3.58f;
                    m.Gem(a+Y*20.13f,P(.38f,2.13f,.38f),Roof,5);
                }
                LanternHouse(m,pier+Y*24,3.93f);
                V h=Bank(s,26,10,38);
                m.Rod(h,h+Y*2,4.47f,Stone,12,4.03f);
                m.Rod(h+Y*2,h+Y*11.68f,4.03f,s<0?Brick:Blue,12);
                for(int k=0;k<12;k++)
                {
                    V n=Rad((k+.5f)*Tau/12);
                    Casement(m,h+n*3.89f+Y*2.82f,n,.73f,5.93f,k%2==0);
                }
                m.Rod(h+Y*11.68f,h+Y*13.68f,4.14f,Stone,12,4.93f);
                m.Rod(h+Y*13.68f,h+Y*14,4.93f,Gold,12);
                Arch(m,pier+Y*19,h+Y*9,3.54f,1.7f);
                if(s<0)LanternHouse(m,h+Y*14,3.1f);
                V edge=centre+Y*24+Z*2.43f*s;
                m.Rod(edge-X*12+Y*.69f,edge+X*12+Y*.69f,.107f,Gold,6);
                for(int k=-8;k<=8;k++)
                {
                    V p=edge+X*(k*1.5f);
                    m.Rod(p,p+Y*.76f,.126f,Stone,5);
                    if((k&1)==0)m.Gem(p+Y*.84f,V.one*.193f,Light,5);
                }
            }
            Meridian(m,centre+Y*24);
        }

        // Three non-coplanar orbits leave the sky visible through the instrument.
        // The central sun is two-sided and uses the same luminous material as the dial.
        static void Meridian(InkMesh m,V p)
        {
            m.Rod(p,p+Y*.83f,2.07f,Blue,12,1.49f);
            m.Rod(p+Y*.83f,p+Y*1.21f,1.62f,Gold,12);
            V hub=p+Y*6.97f;
            void Orbit(V u,V v,float width,string paint)
            {
                V normal=Vector3.Cross(u,v).normalized*width*.59f;
                V Arc(int k)=>hub+u*Cos(k*Tau/48)+v*Sin(k*Tau/48);
                for(int j=0;j<48;j++)
                {
                    V a=Arc(j),b=Arc(j+1),d=(a-hub).normalized*width,e=(b-hub).normalized*width;
                    m.Quad(a-d,b-e,b+e,a+d,paint);
                    m.Quad(a-normal,b-normal,b+normal,a+normal,Light,Glow);
                    if(j%8==0)m.Gem(a,V.one*width*2.11f,Light,6);
                }
            }
            Orbit(X*6.04f,Y*6.04f,.227f,Gold);
            Orbit(X*5.74f+Y*1.83f,Z*5.85f-Y*1.13f,.137f,Jade);
            Orbit(X*3.57f-Z*3.12f,Y*4.1f+X*1.4f,.116f,Gold);
            m.Gem(hub,V.one*1.33f,Gold,16);
            for(int j=0;j<24;j++)
            {
                float a=j*Tau/24;
                V lift=X*Cos(a)+Y*Sin(a),v=Vector3.Cross(lift,Z);
                V l=hub+lift*1.09f+v*.19f,r=hub+lift*1.09f-v*.19f;
                m.Tri(l,r,hub+lift*(j%2==0?3.41f:2.39f),Light,Glow);
                V mark=hub+lift*5.82f;
                m.Tri(mark-v*.18f,mark+v*.18f,mark-lift*(j%3==0?.72f:.41f),Gold);
            }
        }

        static void NorthLanding(InkMesh m)
        {
            // The sky walk docks at (-129,10,53). Keep its full eight-metre
            // threshold clear and both guard rails below the camera's eyeline.
            V p=P(-129,10,53);
            m.Box(p-Y*.56f,P(8,1.12f,4),Cream);
            m.Box(p-Y*1.21f,P(7.72f,.23f,3.92f),Gold);
            m.Box(p-X*4.8f-Y*.57f,P(3,1.08f,4),Stone);
            foreach(int sign in new[]{-1,1})
            {
                V q=p+X*(sign*3.71f);
                m.Rod(q-Y*11.3f,q-Y*1.31f,.52f,Brick,7,.36f);
                m.Rod(q-Y*2.25f,q-Y*1.29f,.4f,Gold,7,.69f);
                m.Rod(q-Z*1.69f+Y*.93f,q+Z*1.69f+Y*.93f,.088f,Gold,5);
                for(int j=-1;j<=1;j++)
                {
                    V post=q+Z*(1.69f*j);
                    m.Rod(post,post+Y*.97f,.153f,Stone,6);
                    m.Gem(post+Y,P(.25f,.44f,.25f),Light,6);
                }
            }
        }
    }
}
