using UnityEngine;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector3;

namespace ShaderLabCourse.Showcase.TradeWind
{
    // All dimensions are in world metres. The springheads, terraces and spans
    // share the island profiles in SkyRuins so a change of height propagates.
    internal static class HangingGardens
    {
        const string Ivory="FFF2CF", Travertine="EFBA7C", Clay="BC6942", Bronze="97452E",
            Copper="E78237", Gold="FFC33C", Teal="118781", Blue="1C4F64", Rope="855238",
            Lamp="FFE896", Lime="A6D945", Fern="498F49", Moss="186E56", Plum="75409A";
        const float Tau=2*PI, Landing=.084f;
        static readonly V X=V.right,Y=V.up,Z=V.forward;
        static readonly V Port=new V(-129,10,53);
        static readonly Vector4[] Isles={
            new Vector4(-130,80,10,15),new Vector4(-148,99,8,20.6f),
            new Vector4(-132,119,8.2f,26.4f),new Vector4(-109,135,8.3f,32.25f),
            new Vector4(-123,164,12,39)
        };
        public static readonly V Lookout=new V(-123.6f,15.22f,74.4f);
        public const float LookoutYaw=131;

        static V Centre(int i)=>new V(Isles[i].x,Isles[i].w,Isles[i].y);
        static V Rad(float a)=>Cos(a)*X+Sin(a)*Z;
        static V Horizontal(V v)=>new V(v.x,0,v.z).normalized;
        static float Noise(int i)=>Repeat(Sin(i*6.199f+2.17f)*347.87f,1);
        static float Yaw(V v)=>Atan2(v.x,v.z)*Rad2Deg;

        public static Mesh Build()
        {
            var m=new InkMesh();
            SkyRuins.Append(m,Isles);
            for(int i=0;i<Isles.Length;i++)
            {
                V p=Centre(i),last=i==0?Port:Centre(i-1);
                float r=Isles[i].z;
                V axis=Horizontal(p-last);
                V a=i==0?Port:last+Y*Landing+axis*(Isles[i-1].z-1.03f);
                V b=p+Y*Landing-axis*(r-1.03f);
                Stairs(m,a,b,i);
                if(i!=0) Pave(m,last,a);
                Pave(m,p,b);
                m.Rod(p-Y*.19f,p+Y*.105f,2.49f,Travertine,16,2.45f);
                m.Rod(p+Y*.1f,p+Y*.122f,2.34f,Ivory,16);
                RimGarden(m,p,r,axis,i);
            }
            Pave(m,Centre(0),Lookout);
            Belvedere(m);
            Spring(m,0,X,.142f);
            Spring(m,1,-X,.22f);
            Spring(m,3,X,.18f);
            Spring(m,4,-X,.145f);
            Trellis(m,Centre(2),Horizontal(Centre(3)-Centre(2)),1.14f);
            Trellis(m,Centre(4)-Z*6.26f+X*2.91f,Horizontal(Centre(4)-Centre(3)),1.33f);
            return m.Bake("Hanging gardens / Stair of the spring herons",true);
        }

        public static Mesh BuildTrail(Vector4[] sites)
        {
            var m=new InkMesh();
            SkyRuins.Append(m,sites);
            V Site(int i)=>new V(sites[i].x,sites[i].w,sites[i].y);
            // Leave the jump gaps open. Inlaid chevrons face the next landing.
            for(int i=0;i<sites.Length-1;i++)
            {
                V z=Horizontal(Site(i+1)-Site(i)),x=V.Cross(Y,z);
                for(int k=0;k<3;k++)
                {
                    V tip=Site(i)+z*(sites[i].z-1.95f+.62f*k)+Y*.048f;
                    for(int s=-1;s<=1;s+=2)
                    {
                        V wing=tip+x*(.73f*s)-z*.315f;
                        m.Quad(tip,wing,wing-z*.165f,tip-z*.165f,k==2?Gold:Ivory,-1.5f);
                    }
                }
            }
            // Link the two arrival decks by a cable car. It hangs clear of
            // the spring on terrace two and of the first jump's approach.
            V lower=Centre(1)+Horizontal(-X-Z*.86f)*(Isles[1].z-.75f);
            V upper=Site(0)+Horizontal(X-Z*.59f)*(sites[0].z-.49f);
            CableCar(m,lower,upper);
            return m.Bake("West branch / Seven wind gardens");
        }

        static void CableCar(InkMesh m,V lower,V upper)
        {
            V z=Horizontal(upper-lower),x=V.Cross(Y,z);
            float yaw=Yaw(z);
            V Cable(float u)=>V.Lerp(lower,upper,u)+Y*(5.55f-4.36f*u*(1-u));
            for(int i=0;i<2;i++)
            {
                V p=i==0?lower:upper;
                for(int s=-1;s<=1;s+=2)
                {
                    V support=p+x*(s*1.24f);
                    m.Rod(support-Y*.93f,support+Y*.45f,.383f,Clay,7,.32f);
                    m.Rod(support+Y*.45f,support+Y*5.62f,.221f,Teal,7,.146f);
                    m.Rod(support+Y*4.7f,p+Y*5.55f,.092f,Gold,6);
                    Lantern(m,support+Y*5.7f,.71f);
                }
                m.Box(p+Y*5.54f,new V(3.52f,.34f,.41f),Blue,yaw);
            }
            for(int s=-1;s<=1;s+=2)
            {
                V shift=x*(s*.41f);
                for(int k=0;k<20;k++)
                    Tube(m,Cable(k*.05f)+shift,Cable((k+1)*.05f)+shift,.049f,Bronze);
                V hanger=Cable(.52f)+shift;
                m.Gem(hanger,V.one*.21f,Gold,6);
                m.Rod(hanger,hanger-Y*.76f,.067f,Blue,5);
            }
            V roof=Cable(.52f)-Y*.76f;
            m.Box(roof,new V(2.53f,.21f,2.91f),Teal,yaw);
            m.Box(roof-Y*.156f,new V(2.4f,.105f,2.81f),Gold,yaw);
            m.Box(roof-Y*2.31f,new V(2.06f,.92f,2.45f),"D64232",yaw);
            m.Box(roof-Y*2.71f,new V(2.11f,.12f,2.52f),Blue,yaw);
            for(int s=-1;s<=1;s+=2)
            {
                V edge=roof+x*(s*.964f);
                for(int i=-1;i<=1;i++)
                {
                    V post=edge+z*(i*1.14f);
                    m.Rod(post,post-Y*1.94f,.096f,Ivory,5);
                }
                m.Gem(edge-Y*2.24f,V.one*.272f,Gold,6);
            }
        }

        static void Pave(InkMesh m,V start,V end)
        {
            V z=Horizontal(end-start);
            V x=V.Cross(Y,z);
            float span=V.Dot(end-start,z);
            float yaw=Yaw(z);
            int n=CeilToInt((span-1.83f)/.88f);
            float step=(span-1.83f)/n;
            for(int i=0;i<n;i++)
            {
                V p=start+z*(1.83f+step*(i+.5f));
                float height=Landing+(i%3)*.003f+(z.z>0?.011f:0);
                m.Box(p+Y*(height-.094f),new V(2.87f,.188f,step-.021f),
                      i%3==1?"FFE1B2":Ivory,yaw);
                for(int s=-1;s<=1;s+=2)
                    m.Box(p+x*(1.55f*s)+Y*(height-.073f),new V(.231f,.146f,step-.025f),
                        i%4==1?Gold:Teal,yaw);
            }
        }

        // The stair rests on two elliptical ribs, with a lamp at each keystone.
        static void Stairs(InkMesh m,V start,V end,int seed)
        {
            V z=Horizontal(end-start),x=V.Cross(Y,z);
            float length=V.Dot(z,end-start);
            float height=end.y-start.y;
            int n=Max(CeilToInt(height/.277f),CeilToInt(length/.624f));
            float rise=height/n,step=length/n,yaw=Yaw(z);
            for(int j=0;j<n;j++)
            {
                V p=start+z*((j+.5f)*step)+Y*rise*(j+1);
                m.Box(p-Y*(.193f+.5f*rise),new V(3.61f,.386f+rise,step+.004f),
                    j%3==1?Travertine:"EBD0A1",yaw);
                m.Box(p-Y*.064f-z*.026f,new V(3.72f,.132f,step+.067f),j%5==1?"FFE3AE":Ivory,yaw);
                for(int s=-1;s<=1;s+=2)
                    m.Box(p+x*(1.365f*s)+Y*.009f,new V(.125f,.028f,step+.038f),j%4==0?Gold:Teal,yaw);
            }
            int bays=Max(4,RoundToInt(length/3.14f));
            int segments=bays*4;
            for(int s=-1;s<=1;s+=2)
            {
                V outwards=x*s;
                V Rail(float u)=>V.Lerp(start,end,u)+outwards*1.676f;
                V Arch(float u)
                {
                    float h=1-Sqrt(Max(0,4*u*(1-u)));
                    return Rail(u)-Y*(.61f+length*.338f*h);
                }
                for(int i=0;i<segments;i++)
                {
                    float f=i/(float)segments,g=(i+1f)/segments;
                    V a=Arch(f),b=Arch(g),d=outwards*.159f;
                    V top=Rail(f)-Y*.23f,topB=Rail(g)-Y*.23f;
                    m.Quad(top+d,topB+d,b+d,a+d,i%3==0?Travertine:Clay);
                    m.Quad(top-d,topB-d,b-d,a-d,Blue);
                    m.Quad(a+d,b+d,b-d,a-d,Teal);
                    V edge=d*1.05f;
                    m.Quad(a+edge,b+edge,b+edge+Y*.295f,a+edge+Y*.295f,Blue);
                    m.Quad(a+edge*1.1f,b+edge*1.1f,b+edge*1.1f+Y*.075f,a+edge*1.1f+Y*.075f,Gold);
                    m.Quad(top+edge,topB+edge,topB+edge-Y*.117f,top+edge-Y*.117f,Teal);
                }
                for(int i=0;i<=bays;i++)
                {
                    float u=i/(float)bays;
                    V p=Rail(u);
                    bool pier=i==0 || i==bays;
                    m.Rod(p-Y*.39f,p+Y*1.34f,pier?.169f:.098f,pier?Blue:Bronze,6,.094f);
                    m.Rod(p+Y*.176f,p+Y*.323f,.152f,Copper,6,.134f);
                    m.Rod(p+Y*1.164f,p+Y*1.35f,.118f,Gold,6);
                    if(pier) Lantern(m,p+Y*1.31f,.78f);
                    else m.Gem(p+Y*1.405f,new V(.133f,.197f,.133f),Gold,6);
                    if(i==bays)continue;
                    V q=Rail((i+1f)/bays);
                    for(int bar=0;bar<2;bar++)
                    {
                        V RopeAt(float f)=>V.Lerp(p,q,f)+Y*(1.26f-.431f*bar-.7f*f*(1-f));
                        for(int k=0;k<4;k++)
                            Tube(m,RopeAt(k*.25f),RopeAt(k*.25f+.25f),.046f-bar*.013f,
                                 bar==0?Rope:Copper);
                    }
                    if((i+seed+(s>0?1:0))%3==1)
                    {
                        V pot=V.Lerp(p,q,.5f)+outwards*.31f;
                        m.Box(pot+Y*.43f,new V(.414f,.3f,1.92f),Teal,yaw);
                        m.Box(pot+Y*.56f,new V(.486f,.084f,1.97f),Gold,yaw);
                        Wisteria(m,pot+Y*.69f+outwards*.17f,-z*s,1.14f,i+seed*41);
                    }
                }
                V key=Arch(.5f);
                m.Box(key-Y*.101f,new V(.648f,.626f,.627f),Copper,yaw);
                m.Rod(key,key-Y*.812f,.053f,Bronze,5);
                Lantern(m,key-Y*1.96f,.93f);
            }
        }

        // Four faces and no end caps for the many connected rope segments.
        static void Tube(InkMesh m,V a,V b,float rad,string ink)
        {
            V spine=(b-a).normalized;
            V u=V.Cross(spine,Abs(spine.y)>.9f?X:Y).normalized*rad;
            V v=V.Cross(spine,u);
            m.Quad(a+u,a+v,b+v,b+u,ink);
            m.Quad(a+v,a-u,b-u,b+v,ink);
            m.Quad(a-u,a-v,b-v,b-u,ink);
            m.Quad(a-v,a+u,b+u,b-v,ink);
        }

        static void Lantern(InkMesh m,V p,float s)
        {
            m.Rod(p,p+Y*(.2f*s),.18f*s,Blue,6,.31f*s);
            m.Rod(p+Y*(.18f*s),p+Y*(.262f*s),.286f*s,Gold,6);
            V a=p+Y*(.237f*s),b=p+Y*(.854f*s);
            for(int j=0;j<6;j++)
            {
                V x=Rad(j*Tau/6)*s*.238f,y=Rad((j+1)*Tau/6)*s*.238f;
                m.Quad(a+x,a+y,b+y,b+x,Lamp,-1.5f);
                Tube(m,a+x,b+x,s*.024f,Bronze);
            }
            m.Rod(b,b+Y*(.305f*s),.404f*s,Teal,6,.091f*s);
            m.Gem(p+Y*(1.164f*s),new V(.103f,.162f,.103f)*s,Gold,6);
        }

        // A lattice of two-tone leaves, with tapered hanging flower racemes.
        static void Wisteria(InkMesh m,V p,V axis,float size,int seed)
        {
            V off=V.Cross(axis,Y);
            m.Gem(p,new V(.61f,.328f,.602f)*size,Moss,6);
            for(int i=-2;i<=2;i++)
            {
                int k=seed*23+i;
                V q=p+axis*(.34f*i*size)+Y*(size*.138f)+off*(.16f*size*Sin(k));
                m.Gem(q,size*new V(.357f,.24f,.37f),i%2==0?Fern:Lime,5);
                float drop=(.66f+1.64f*Noise(k))*size;
                V root=q+off*(.19f*size);
                V tail=root-Y*drop+axis*(.26f*Sin(k)*size);
                m.Face(root-X*.028f,root+X*.028f,tail,Moss,0,0,.74f);
                for(int j=0;j<6;j++)
                {
                    float t=j*.165f;
                    V a=V.Lerp(root,tail,t);
                    V tip=a-Y*(.27f*size)+Rad(j*2.41f+k)*(.26f*size);
                    V side=Rad(j*2.41f+k+PI*.5f)*(.131f*size);
                    m.Face(a+Y*.039f,tip+side,tip-side,j%2==0?Fern:Moss,t*.74f,t,t);
                }
                if(i%2==0)
                {
                    V a=q+off*(size*.259f);
                    for(int j=0;j<4;j++)
                    {
                        V bud=a-Y*size*(.125f+j*.224f)+axis*(.08f*size*Sin(k+j));
                        float span=(.189f-j*.032f)*size;
                        string tone=j==0?Plum:j==1?"AD60BB":j==2?"DF7DC0":"FFB2B6";
                        V w=axis*span, d=off*span;
                        for(int sign=-1;sign<=1;sign+=2)
                        {
                            m.Tri(bud+w,bud+d*sign,bud-Y*(size*.38f),tone,.15f*j);
                            m.Tri(bud-w,bud+d*sign,bud-Y*(size*.38f),tone,.15f*j);
                        }
                        m.Quad(bud-w,bud+d,bud+w,bud-d,tone,.15f*j);
                    }
                }
            }
        }
        static void RimGarden(InkMesh m,V p,float r,V approach,int index)
        {
            V exit=index+1<Isles.Length?Horizontal(Centre(index+1)-p):Z;
            for(int j=0;j<19;j++)
            {
                V outwards=Rad(j*Tau/19+.081f*index);
                if(V.Dot(outwards,-approach)>.924f || V.Dot(outwards,exit)>.924f ||
                   Abs(outwards.x)>.957f || (index==0 && V.Dot(outwards,Horizontal(Lookout-p))>.918f))continue;
                V a=p+outwards*r;
                V side=V.Cross(Y,outwards);
                if(j%2==1)
                    Wisteria(m,a,side,1.15f+.85f*Noise(index*53+j),index*119+j);
                else
                {
                    V tip=a-outwards*.85f-Y*(r*(.25f+.17f*Noise(j+index*31)));
                    m.Rod(a-Y*.25f,tip,.54f,Travertine,6,.39f);
                    m.Rod(a-Y*.28f,a-Y*.75f,.59f,Teal,6,.586f);
                    m.Rod(a-Y*.71f,a-Y*.846f,.64f,Gold,6,.566f);
                    m.Rod(tip+Y*.28f,tip-Y*.84f,.474f,Copper,6,.014f);
                    m.Gem(a-Y*.019f,new V(.92f,.47f,.871f),Moss);
                    for(int k=0;k<5;k++)
                    {
                        V bud=a+side*(.49f*Sin(k*2.73f))+outwards*(.423f*Cos(k*2.73f))+Y*.338f;
                        m.Gem(bud,new V(.347f,.33f,.345f),k%2==1?"E8435A":"F88756",5);
                    }
                }
            }
        }
        static void Trellis(InkMesh m,V p,V ahead,float size)
        {
            V side=V.Cross(Y,ahead);
            V arch=p+Y*(3.18f*size);
            for(int s=-1;s<=1;s+=2)
            {
                V t=p+side*(2.31f*s*size);
                m.Rod(t-Y*.132f,t+Y*(.67f*size),.479f*size,Clay,8,.383f*size);
                m.Rod(t+Y*(.66f*size),t+Y*(3.137f*size),.34f*size,Ivory,8,.27f*size);
                m.Rod(t+Y*(2.83f*size),t+Y*(3.26f*size),.329f*size,Teal,8,.446f*size);
                m.Rod(t+Y*(3.19f*size),t+Y*(3.31f*size),.46f*size,Gold,8);
                for(int j=0;j<11;j++)
                {
                    V leaf=t+Y*((.61f+j*.213f)*size)+Rad(j*.51f+s)*(.331f*size);
                    m.Gem(leaf,size*new V(.217f,.216f,.196f),j%2==0?Fern:Lime,5);
                }
            }
            V Node(float a,float d)=>arch+size*(side*(2.31f*Cos(a))+Y*(1.832f*Sin(a))+ahead*d);
            for(int j=0;j<16;j++)
            {
                float a=j*PI/16,b=(j+1)*PI/16;
                for(int s=-1;s<=1;s+=2)
                {
                    V u=Node(a,.512f*s),v=Node(b,.512f*s);
                    m.Rod(u,v,.146f*size,Blue,5);
                    Tube(m,u+Y*.128f,v+Y*.128f,.067f*size,Gold);
                }
                if(j%2==0) m.Rod(Node(a,-.77f),Node(a,.77f),.064f*size,Copper,5);
                if(j==2||j==5||j==10||j==13)
                    Wisteria(m,Node(a,-.57f),side,.832f*size,j+11);
            }
            Tube(m,Node(PI*.5f,0),Node(PI*.5f,0)-Y*.46f,.042f,Bronze);
            Lantern(m,Node(PI*.5f,0)-Y*1.44f,.86f);
        }

        // A copper-lined spring feeds each waterfall. The fluted carved lips
        // are interrupted where the water sheets over the actual island rim.
        static void Spring(InkMesh m,int i,V outwards,float width)
        {
            float r=Isles[i].z,w=r*width;
            V side=V.Cross(Y,outwards);
            V p=Centre(i);
            V pool=p+outwards*(r-1.53f*w)+Y*.07f;
            V Arc(float a)=>pool+1.169f*w*(Cos(a)*outwards+Sin(a)*side);
            for(int j=0;j<24;j++)
            {
                float a=j*Tau/24,b=(j+1)*Tau/24;
                V u=Arc(a),v=Arc(b);
                m.Tri(pool,u,v,"49C9CE",-1);
                if(j<4 || j>=20)continue;
                m.Rod(u,v,.183f,j%3==0?Travertine:Ivory,5);
                Tube(m,u+Y*.168f,v+Y*.168f,.043f,Copper);
                if(j%3==1)
                {
                    V q=(u+v)*.5f+Y*.223f;
                    for(int k=0;k<5;k++)
                    {
                        V edge=Rad(k*Tau/5),axis=V.Cross(Y,edge);
                        m.Tri(q-axis*.139f,q+axis*.139f,q+edge*.33f+Y*.358f,
                             k%2==0?"F34962":"FF9296");
                    }
                    m.Gem(q+Y*.176f,V.one*.138f,Gold,5);
                }
            }
            Heron(m,pool,outwards,side,w);
            SkyRuins.Falls(m,p,outwards,r,width,p.y+.011f);
        }

        // A hammered copper heron pours from its bill, giving each stream a
        // source. The outstretched feathers double as the basin's sunshade.
        static void Heron(InkMesh m,V p,V forward,V side,float w)
        {
            V origin=p-forward*(w*1.12f);
            float s=Min(1.11f,w*.65f);
            V Pt(float x,float y,float z)=>origin+s*(x*side+y*Y+z*forward);
            m.Rod(origin,Pt(0,.36f,0),.59f*s,Blue,8,.45f*s);
            m.Rod(Pt(0,.32f,0),Pt(0,.48f,0),.52f*s,Gold,8,.59f*s);
            m.Gem(Pt(0,1,.05f),new V(.712f,.49f,.423f)*s,Teal,8);
            for(int k=-1;k<=1;k+=2)
            {
                float u=k*.21f;
                m.Rod(Pt(u,.48f,0),Pt(u,.94f,.136f),s*.066f,Bronze,5);
                m.Rod(Pt(u,.94f,.273f),Pt(u*4,1.43f,.397f),s*.126f,Gold,5,s*.043f);
                for(int j=0;j<5;j++)
                {
                    V a=Pt(u*3.24f,1.284f,.29f-.132f*j);
                    V b=Pt(k*(1.24f+j*.093f),1.38f+.211f*j,-.297f-.21f*j);
                    m.Tri(a+.207f*s*forward,a-.093f*s*forward,b,j%2==0?Teal:Blue);
                    m.Tri(a-.093f*s*forward,b,Pt(u,.96f,-.084f),j%2==0?Blue:Teal);
                    Tube(m,a,b,.021f*s,Gold);
                }
            }
            V neck=Pt(0,1.086f,.412f),bend=Pt(0,1.541f,.278f);
            V crown=Pt(0,2.032f,.667f),bill=Pt(0,1.637f,1.428f);
            m.Rod(neck,bend,.186f*s,Teal,7,.132f*s);
            m.Rod(bend,crown,.145f*s,Teal,7,.113f*s);
            m.Gem(crown,new V(.291f,.23f,.204f)*s,Copper);
            m.Rod(crown,bill,.155f*s,Gold,6,.046f*s);
            m.Rod(crown,Pt(0,2.319f,-.096f),.101f*s,Blue,5,0);
            for(int k=-1;k<=1;k+=2) m.Gem(crown+side*(.177f*k*s),V.one*(.068f*s),Blue,5);
            V end=Pt(0,0,1.724f);
            for(int j=0;j<7;j++)
            {
                V a=Rad(j*Tau/7)*s*.06f,b=Rad((j+1)*Tau/7)*s*.06f;
                m.Quad(bill+a,bill+b,end+b*.78f,end+a*.78f,j%3==0?Ivory:"58D8FF",-1.75f);
            }
            m.Gem(end,new V(.21f,.144f,.24f)*s,"C2F9EB",6);
        }

        static void Belvedere(InkMesh m)
        {
            V dir=Horizontal(Lookout-Centre(0)),side=V.Cross(Y,dir);
            V c=Lookout-dir*.53f;
            m.Rod(c-Y*1.27f,c-Y*.55f,2.51f,Clay,16,3.48f);
            m.Rod(c-Y*.561f,c-Y*.33f,3.49f,Blue,16,3.66f);
            m.Rod(c-Y*.33f,c-Y*.237f,3.68f,Gold,16);
            m.Rod(c-Y*.24f,c-Y*.098f,3.683f,Travertine,16);
            // Warm plank parquet bounded by a copper rim, with no painted prompts.
            float yaw=Yaw(dir);
            for(int j=-8;j<=8;j++)
            {
                float length=2*Sqrt(3.643f*3.643f-j*j*.42f*.42f);
                m.Box(c+side*(j*.42f)-Y*.062f,new V(.412f,.124f,length),
                    j%3==0?"D6894D":j%3==1?"EAAB65":"F2BE7E",yaw);
                for(int s=-1;s<=1;s+=2)
                    m.Gem(c+side*(j*.42f)+dir*(s*(length*.5f-.19f)),new V(.043f,.023f,.043f),Bronze,5);
            }
            V Edge(int j)=>c+3.518f*(dir*Cos(j*PI/8)+side*Sin(j*PI/8));
            for(int s=-1;s<=1;s+=2)
            {
                for(int j=2;j<=6;j++)
                {
                    V post=Edge(j*s);
                    m.Rod(post-Y*.334f,post+Y*1.24f,.141f,Blue,6,.111f);
                    m.Rod(post+Y*1.024f,post+Y*1.29f,.139f,Gold,6);
                    if(j==2||j==6) Lantern(m,post+Y*1.24f,.86f);
                    if(j==6)continue;
                    V next=Edge((j+1)*s);
                    m.Rod(post+Y*1.06f,next+Y*1.06f,.083f,Copper,6);
                    m.Rod(post+Y*.438f,next+Y*.438f,.062f,Bronze,5);
                }
                V wall=c+side*(3.42f*s);
                Wisteria(m,wall+side*(.28f*s)+Y*.537f,-dir*s,1.063f,37+s);
                m.Rod(c-dir*1.22f+side*(1.36f*s)-Y*4.29f,
                    c+dir*2.362f+side*(1.46f*s)-Y*.554f,.262f,Blue,6,.171f);
            }
            Trellis(m,c-dir*3.073f,dir,1.053f);
        }
    }
}
