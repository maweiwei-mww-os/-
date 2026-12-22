using UnityEngine;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector3;

namespace ShaderLabCourse.Showcase.TradeWind
{
    // x is along the quay, -z faces the sea. All dimensions are in metres.
    // Tag numbers correspond to the material branches in HarborSurface.hlsl.
    internal static class HarborHouses
    {
        const float Plaster=-.10f,Stone=-.11f,Wood=-.12f,Copper=-.13f,Roof=-.15f,
                    Shutter=-.16f,Pane=-.17f,Shade=-.18f,Canvas=-.19f;
        const string Cream="F6DDB2", Sand="DAAC83", ShadeStone="99674C",
                     Timber="774533", Dark="393039", Rail="334144", Sea="287674";
        static readonly string[] Wash={"EAB074","D8D7B8","BF614B","F2BB89","F6D69A","80ACA0","D59A68","D58258","EDB07B","F4DAB7"};
        static readonly string[] Paint={"357471","226965","466361","2E6576","395767","49867A"};
        static readonly string[] Tile={"C85C37","B85030","D37746","9B432B","B96242","CA693E"};
        static readonly V X=V.right,Y=V.up,F=V.back;

        static void Window(InkMesh m,V p,V n,string paint,int seed,bool near,bool arch,bool french)
        {
            V x=V.Cross(n,Y);
            V P(float a,float b,float d)=>p+x*a+Y*b+n*d;
            void Panel(float l,float b,float r,float t,float depth,string color,float tag)
                =>m.Quad(P(l,b,depth),P(r,b,depth),P(r,t,depth),P(l,t,depth),color,tag);
            float rx=arch?.60f:.51f, bottom=french?-1.23f:-.81f, lintel=arch?.42f:.82f;
            float yaw=n.x!=0?90:0;
            float span=2*rx+.35f;
            // Stone reveals, dark jambs and four independently shaded panes.
            using(m.Detail(1))
            {
                Panel(-rx-.12f,bottom-.12f,rx+.12f,lintel+.09f,.017f,"BB8666",Stone);
                Panel(-rx-.047f,bottom-.03f,rx+.047f,lintel+.035f,.035f,Dark,Shade);
            }
            Panel(-rx+.026f,bottom+.053f,rx-.026f,lintel-.034f,.054f,"293E49",Pane);
            using(m.Detail(0))
            {
                Panel(-.036f,bottom,.036f,lintel,.074f,Sand,Wood);
                Panel(-rx,.185f,rx,.253f,.082f,Sand,Wood);
            }
            if(arch)
            {
                V A(int k,float r,float d)=>P(r*Cos(k*PI/10),lintel+r*Sin(k*PI/10),d);
                for(int k=0;k<10;k++)
                {
                    m.Tri(A(k,rx,.058f),A(k+1,rx,.058f),P(0,lintel,.058f),"283F4D",Pane);
                    using var moulding=m.Detail(1);
                    m.Quad(A(k,rx,.09f),A(k+1,rx,.09f),A(k+1,rx+.15f,.09f),A(k,rx+.15f,.09f),Cream,Stone);
                    if(k==3 || k==5 || k==7)
                        m.Rod(P(0,lintel,.08f),A(k,rx,.08f),.023f,Sand,3);
                }
                using(m.Detail(1))m.Box(P(0,lintel+rx+.055f,.12f),new V(.19f,.26f,.21f),Cream,yaw,Stone);
            }
            else
            {
                Panel(-rx-.13f,.86f,rx+.13f,.98f,.058f,Cream,Stone);
                if(near)m.Box(P(0,1,.087f),new V(span,.095f,.24f),Cream,yaw,Stone);
            }
            using(m.Detail(1))
            {
                if(near)m.Box(P(0,bottom-.083f,.143f),new V(span,.153f,.39f),Cream,yaw,Stone);
                else Panel(-rx-.16f,bottom-.14f,rx+.16f,bottom,.071f,Cream,Stone);
            }
            for(int sign=-1;sign<=1;sign+=2)
            {
                float side=sign*rx, a=side+sign*.075f;
                if(arch)
                {
                    Panel(side,bottom,side+sign*.139f,lintel,.074f,Cream,Stone);
                    continue;
                }
                // A closed or half-open shutter has a distinct silhouette in profile.
                bool closed=seed%11==1 || (sign<0 && seed%8==4);
                float dx=closed?-sign*(rx+.047f):sign*(seed%5==1?.24f:.401f);
                float outwards=closed?.163f:.19f+.26f*(.5f+.5f*Sin(seed*3.27f+sign));
                V l=P(a,bottom,.111f),r=P(a+dx,bottom,outwards),v=Y*(.82f-bottom);
                m.Quad(l,r,r+v,l+v,paint,Shutter);
                if(!near)continue;
                using var battens=m.Detail(0);
                V lip=n*.024f;
                m.Quad(r,r+v,r+v+lip,r+lip,"24474A",Wood);
                for(int k=0;k<3;k++)
                {
                    V u=lip+Y*((.72f-bottom)*.5f*k+.028f);
                    m.Quad(l+u,r+u,r+u+Y*.069f,l+u+Y*.069f,"285558",Wood);
                }
            }
            if(near && !french && n.z<0 && seed%4==0)
            {
                using(m.Detail(1))m.Box(P(0,bottom+.035f,.24f),new V(span-.21f,.23f,.34f),"BC6039",0,Stone);
                HarborGrove.Vine(m,P(0,bottom+.21f,.41f),span,.52f,seed);
            }
        }

        static void Balcony(InkMesh m,V p,float w,int seed)
        {
            float end=w*.5f;
            m.Box(p+F*.47f,new V(w,.20f,1.12f),ShadeStone,0,Wood);
            m.Box(p+Y*.14f+F*.49f,new V(w+.14f,.13f,1.24f),Cream,0,Stone);
            for(int side=-1;side<=1;side+=2)
                m.Box(p+X*side*end+F*.54f+Y*1.15f,new V(.068f,.077f,1.08f),Rail);
            for(int i=0;i<2;i++)
                m.Box(p+F*1.055f+Y*(.42f+.73f*i),new V(w+.067f,.075f,.087f),i==0?Rail:Timber);
            int posts=CeilToInt(w/.32f);
            for(int j=0;j<=posts;j++)
            {
                V a=p+X*w*((float)j/posts-.5f);
                using(m.Detail(j%3==0 || j==posts ? 1 : 0))
                    m.Box(a+Y*.67f+F*1.057f,new V(.042f,.93f,.052f),Rail);
                if(j==0 || j==posts || j==posts/2)
                    using(m.Detail(1))m.Rod(a-Y*.64f,a+F*.92f-Y*.09f,.106f,Timber,5,.073f,Wood);
            }
            HarborGrove.Vine(m,p+F*1.12f+Y*1.26f+X*(seed%2==1?-.16f:.2f)*w,Min(w*.66f,3.42f),.86f,seed);
        }

        // A load-bearing arcade in front of recessed shop fronts, open at both ends.
        static void Arcade(InkMesh m,V left,float width,int bays,int seed)
        {
            const float spring=1.92f;
            float pitch=width/bays, r=pitch*.5f-.237f;
            var push=F*.43f;
            for(int i=0;i<=bays;i++)
            {
                V p=left+X*(i*pitch);
                m.Box(p+Y*.97f,new V(.44f,1.99f,.61f),"E9C39B",0,Stone);
                m.Box(p+Y*.19f,new V(.63f,.39f,.72f),"B98262",0,Stone);
                m.Box(p+Y*1.83f,new V(.63f,.21f,.74f),Cream,0,Stone);
                if(i==bays)break;
                V centre=p+X*(pitch*.5f);
                V A(int k,float swell)=>centre+X*((r+swell)*Cos(k*PI/12))+Y*(spring+(.965f+swell)*Sin(k*PI/12));
                for(int j=0;j<12;j++)
                {
                    V a=A(j,0),b=A(j+1,0);
                    V t=a+Y*(3.22f+left.y-a.y),u=b+Y*(3.22f+left.y-b.y);
                    m.Quad(a+push,b+push,u+push,t+push,"D6A479",Stone);
                    m.Quad(a+push,b+push,b-push,a-push,"975939",Shade);
                    m.Quad(a-push,b-push,u-push,t-push,"AD724E",Stone);
                    float d=j==5 || j==6?.5f:.464f;
                    using(m.Detail(1))m.Quad(a+F*d,b+F*d,A(j+1,.179f)+F*d,A(j,.179f)+F*d,j%3==0?"EBC99A":Cream,Stone);
                }
                m.Box(centre+Y*2.99f+F*.5f,new V(.27f,.37f,.21f),Cream,0,Stone);
                V back=centre-F*1.04f;
                m.Box(back+Y*1.29f,new V(pitch-.33f,2.57f,.14f),Dark,0,Shade);
                Window(m,back+F*.097f+Y*1.32f,F,Sea,seed+i,false,true,true);
                m.Rod(centre+Y*2.96f,centre+Y*2.54f,.023f,Rail,4);
                m.Rod(centre+Y*2.26f,centre+Y*2.54f,.119f,"FFCC78",7,.175f,-1.5f);
                m.Rod(centre+Y*2.54f,centre+Y*2.67f,.197f,Rail,7,.052f);
            }
            m.Box(left+X*(width*.5f)+Y*3.19f,new V(width+.64f,.22f,1.67f),Cream,0,Stone);
        }

        static void Awning(InkMesh m,V p,float width,int id)
        {
            int count=Max(5,RoundToInt(width/.58f)|1);
            for(int j=0;j<count;j++)
            {
                string stripe=j%2==1?"F4D8A5":id%3==1?"AB4330":Sea;
                V a=p+X*width*((float)j/count-.5f);
                V d=X*(width/count);
                V Pt(float k)=>a+F*(k*1.28f)-Y*(.56f*k+.124f*Sin(PI*k));
                using var stripeGroup=m.Group(a);
                using(m.Detail(2,2))m.Quad(a,Pt(1),Pt(1)+d,a+d,stripe,Canvas);
                using var drape=m.Detail(1);
                for(int l=0;l<4;l++)
                {
                    V e=Pt(l*.25f),h=Pt((l+1)*.25f);
                    m.Quad(e,h,h+d,e+d,stripe,Canvas);
                }
                V end=Pt(1);
                m.Quad(end,end+d,end+d-Y*.181f,end-Y*.181f,stripe,Canvas);
                m.Tri(end-Y*.181f,end+d-Y*.181f,end+d*.5f-Y*.278f,stripe,Canvas);
            }
        }

        static void Roofline(InkMesh m,V p,float width,float depth,string wash,int id)
        {
            float w=width*.5f+.32f, d=depth*.5f+.37f;
            m.Box(p-Y*.19f,new V(width+.26f,.38f,depth+.28f),ShadeStone,0,Wood);
            m.Box(p-Y*.085f,new V(2*w,.155f,2*d),Timber,0,Wood);
            m.Box(p-Y*.35f,new V(width+.22f,.12f,depth+.24f),Cream,0,Stone);
            if(id==2 || id==8 || id==14 || id==19)
            {
                // Sheltered roof garden with a vine pergola.
                m.Box(p,new V(2*w,.215f,2*d),Cream,0,Stone);
                for(int s=-1;s<=1;s+=2)
                {
                    V e=p+Y*.478f;
                    m.Box(e+X*s*(w-.38f),new V(.21f,.81f,2*d-.52f),wash,0,Plaster);
                    m.Box(e+F*s*(d-.38f),new V(2*w-.52f,.81f,.21f),wash,0,Plaster);
                    m.Box(e+F*s*(d-.38f)+Y*.437f,new V(2*w-.4f,.13f,.354f),Cream,0,Stone);
                    for(int j=-1;j<=1;j+=2)
                        m.Box(p+F*s*1.6f+X*j*2.34f+Y*1.46f,new V(.144f,2.94f,.144f),Timber,0,Wood);
                    m.Box(p+F*s*1.6f+Y*2.87f,new V(5.37f,.179f,.163f),Timber,0,Wood);
                }
                for(int i=-4;i<=4;i++)
                    m.Box(p+X*i*.599f+Y*2.995f,new V(.125f,.14f,3.98f),Timber,0,Wood);
                // Folded linen shade over the seaward half of the roof garden.
                for(int i=-4;i<=2;i++)
                {
                    V a=p+Y*3.094f+X*i*.599f-F*1.89f;
                    V u=X*.599f,drape=Y*.119f,v=F*3.81f;
                    m.Quad(a,a+v,a+v+u*.5f-drape,a+u*.5f-drape,"F6E4BF",Canvas);
                    m.Quad(a+u*.5f-drape,a+v+u*.5f-drape,a+v+u,a+u,"DFC091",Canvas);
                }
                HarborGrove.Vine(m,p+Y*3.13f+X*1.49f+F*1.93f,2.81f,1.21f,id);
                HarborGrove.Vine(m,p+Y*1.02f-X*.78f+F*(d-.12f),3.29f,1.45f,id+2);
                return;
            }
            V along=X,across=F;
            bool gable=id==1 || id==4 || id==10 || id==21;
            if(gable){along=F;across=X;(w,d)=(d,w);}
            float hip=gable?0:Min(w*.73f,1.54f+.89f*Cos(id*2.3f));
            float height=(gable?2.47f:1.99f)+.43f*Sin(id*1.99f);
            V ridge=p+Y*height;
            string tile=id==1 || id==18 ? "4B7372" : Tile[id%Tile.Length];
            for(int s=-1;s<=1;s+=2)
            {
                V e=p+across*(d*s),peak=ridge+along*(w-hip)*s;
                m.Quad(e-along*w,e+along*w,ridge+along*(w-hip),ridge-along*(w-hip),tile,Roof);
                V verge=p+along*(w*s);
                if(gable)
                {
                    V back=along*(-s*.26f);
                    m.Tri(verge+across*d+back,verge-across*d+back,peak+back,wash,Plaster);
                    if(s>0 && id!=4)
                    {
                        V o=verge+back+Y*height*.41f;
                        m.Rod(o,o+F*.13f,.518f,Cream,16,.47f,Stone);
                        m.Rod(o+F*.133f,o+F*.161f,.35f,Dark,16,.34f,Pane);
                        for(int i=-1;i<=1;i++)
                            m.Box(o+F*.174f+Y*i*.144f,new V(i==0?.69f:.57f,.062f,.074f),Timber);
                    }
                }
                else m.Tri(verge+across*d,verge-across*d,peak,tile,Roof);
                for(int j=-1;j<=1;j+=2)
                    m.Rod(verge+across*(d*j),peak,.101f,"C46740",6,.111f,Stone);
            }
            m.Rod(ridge-along*(w-hip+.08f),ridge+along*(w-hip+.08f),.146f,"DA794A",8,.146f,Stone);
            if(id%4!=2)
            {
                V chimney=ridge-along*(w*.318f)+across*(id%2==0?.76f:-.67f);
                float h=.68f+.37f*Cos(id*.64f);
                m.Box(chimney+Y*(h-.89f),new V(.63f,1.87f,.74f),wash,0,Stone);
                m.Box(chimney+Y*h,new V(.81f,.15f,.93f),"9B4730",0,Stone);
                m.Rod(chimney+Y*h,chimney+Y*(h+.29f),.245f,Dark,8);
                m.Rod(chimney+Y*(h+.27f),chimney+Y*(h+.43f),.409f,"B95D38",8,.227f,Stone);
            }
        }

        // The shipwright's gallery wraps around two bevelled corners. The
        // supporting knees and the copper drip edge make the depth legible.
        static void BayWindow(InkMesh m,V p,float w)
        {
            float half=w*.5f;
            V Edge(int i)
            {
                if(i==0 || i==7)return p+X*(i==0?-half:half);
                return p+X*((i-3.5f)*.4f*(half-.73f))+F*1.03f;
            }
            for(int i=0;i<7;i++)
            {
                V a=Edge(i),b=Edge(i+1);
                void Strip(float lo,float hi,string pigment,float tag)
                    =>m.Quad(a+Y*lo,b+Y*lo,b+Y*hi,a+Y*hi,pigment,tag);
                Strip(.08f,.62f,"275B58",Wood);
                Strip(.62f,2.41f,"246275",Pane);
                Strip(2.41f,2.63f,"35736A",Wood);
                V mid=(a+b)*.5f;
                V lip=i==0?F-X:i==6?F+X:F;
                m.Rod(mid+Y*.56f+lip*.018f,mid+Y*2.41f+lip*.018f,.027f,Sand,3);
                m.Rod(a+Y*1.95f+lip*.018f,b+Y*1.95f+lip*.018f,.032f,Cream,3);
                m.Rod(a+Y*.56f,b+Y*.56f,.066f,"D6A967",4);
                m.Rod(a+Y*.065f,a+Y*2.55f,.072f,"174348",5);
                m.Quad(a+Y*2.61f,b+Y*2.61f,b-F*1.03f+Y*2.79f,a-F*1.03f+Y*2.79f,"477976",Copper);
                if(i>0 && i<6 && i%2==1)
                    m.Rod(a-Y*.64f-F*1.01f,a+Y*.06f,.11f,Timber,4);
            }
            m.Box(p+F*.49f,new V(w-.69f,.19f,1.22f),Timber,0,Wood);
            m.Box(p+F*1.05f+Y*2.6f,new V(w-1.01f,.17f,.29f),"1F514F",0,Copper);
            HarborGrove.Vine(m,p+F*1.127f+Y*.62f+X*1.08f,2.16f,.84f,14);
        }

        public static void Build(InkMesh m,float x,float y,float z,float w,float d,int floors,int id,bool shop=false)
        {
            using var building=m.Building();
            bool front=y<3,arcade=front && (shop || id==4);
            string wall=Wash[id%Wash.Length], paint=Paint[id%Paint.Length];
            float step=3.09f+.21f*Cos(1.74f*id), ground=arcade?3.32f:3.06f;
            float h=ground+(floors-1)*step+.42f;
            V origin=new V(x,y,z),face=origin+F*(.5f*d);
            int count=w>7.64f?3:2;
            if(arcade)
            {
                m.Box(origin+Y*(ground*.5f)-F*.53f,new V(w,ground,d-1.06f),"986046",0,Shade);
                Arcade(m,face-X*(w-.48f)*.5f,w-.48f,count,id);
            }
            else
            {
                m.Box(origin+Y*(ground*.5f-.11f),new V(w,ground+.22f,d),wall,0,Plaster);
                m.Box(origin+Y*.29f,new V(w+.12f,.746f,d+.13f),"AB7858",0,Stone);
            }
            m.Box(origin+Y*((h+ground)*.5f),new V(w,h-ground,d),wall,0,Plaster);
            if(floors>=2)
                m.Box(origin+Y*ground,new V(w+.25f,.161f,d+.24f),Cream,0,Stone);
            for(int s=-1;s<=1;s+=2)
            {
                float low=arcade?ground:.42f;
                V edge=face+X*s*(w*.5f-.12f);
                m.Box(edge+Y*(h+low)*.5f,new V(.35f,h-low,.225f),Sand,0,Stone);
                if(front || id%3==0)
                {
                    using var cornerStones=m.Detail(0);
                    for(float v=low+.225f;v<h-.41f;v+=.875f)
                        m.Box(edge+Y*v-X*s*.066f,new V(.484f,.419f,.258f),"EBC598",0,Stone);
                }
            }
            for(int i=0;i<floors;i++)
            {
                float sill=i==0?0:ground+(i-1)*step;
                V level=face+Y*(sill+1.55f);
                bool gallery=i==1 && (front ? id!=1 && id!=5 : id%3==1);
                bool arch=i>0 && i==floors-1 && (id%3==0 || id==5 || id==14);
                if(i>0 || !arcade)
                {
                    bool oriel=front && id==1 && i==1;
                    if(oriel)BayWindow(m,face+Y*sill,w*.818f);
                    for(int j=0;!oriel && j<count;j++)
                    {
                        V pos=level+X*(w-.68f)*((j+.5f)/count-.5f);
                        if(i==0 && j==(id%count))
                        {
                            m.Box(pos-Y*.27f+F*.056f,new V(1.49f,2.66f,.19f),Cream,0,Stone);
                            m.Box(pos-Y*.29f+F*.146f,new V(1.28f,2.49f,.092f),paint,0,Wood);
                            m.Box(pos+Y*.613f+F*.203f,new V(1.126f,.497f,.07f),Dark,0,Pane);
                            m.Box(pos-Y*.59f+F*.213f,new V(.049f,1.84f,.082f),Dark,0,Wood);
                            continue;
                        }
                        Window(m,pos,F,paint,11*id+3*i+j,front || i>1,arch,gallery);
                    }
                    if(gallery)Balcony(m,face+Y*sill,w*.859f,id+1);
                    if(front && !arcade && i==0)Awning(m,face+Y*2.83f,w*.73f,id);
                    if(front && i==floors-1 && !gallery && !arch && id%2==1)
                        Awning(m,level+Y*1.04f,w*.78f,id);
                }
                for(int s=-1;s<=1;s+=2)
                {
                    V corner=level+X*s*w*.5f;
                    for(int j=0;j<(front?2:1);j++)
                        Window(m,corner-F*d*(.303f+.44f*j),X*s,paint,id+i+3*j,false,false,false);
                    if(i>0 || y>8)Window(m,level-F*d+X*s*.22f*w,-F,paint,id+i,false,false,false);
                }
            }
            Roofline(m,origin+Y*h,w,d,wall,id);
            if(front || id%3==1)
            {
                int side=id%2==0?-1:1;
                HarborGrove.Vine(m,face+X*side*(w*.5f-.62f)+F*.247f+Y*(h-.21f),2.31f,1.42f,id);
            }
        }
    }
}
