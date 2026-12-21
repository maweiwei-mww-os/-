using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector3;

namespace ShaderLabCourse.Showcase.TradeWind
{
    // All stations are measured from the centre line of the water wheel.
    // The village uses sailing coordinates, the surveyed terrain uses -X.
    internal sealed class RiverVillage
    {
        public readonly Mesh houses,wheel;
        public readonly V axle,axis;
        readonly V lateral,bank;
        static readonly V Y=V.up;
        static readonly Color Chalk=C(0xf4dbb1,.08f), Plaster=C(0xd5b181,.08f),
            Oak=C(0x693f25,.22f), Sill=C(0x43281a,.22f), Larch=C(0xa16c40,.22f),
            Tile=C(0xb35838,.34f), Rock=C(0x917960,.48f), Glass=C(0x171f23,.62f),
            Iron=C(0x362f2b,.74f);
        static Color C(int rgb,float kind)=>new Color(((rgb>>16)&255)/255f,((rgb>>8)&255)/255f,(rgb&255)/255f,kind);
        static Color Tint(Color c,float v)=>new Color(c.r*v,c.g*v,c.b*v,c.a);

        sealed class Batch
        {
            internal readonly List<V> p=new List<V>(),n=new List<V>();
            internal readonly List<Color32> color=new List<Color32>();
            internal readonly List<Vector2> uv=new List<Vector2>();
            internal readonly List<int> tri=new List<int>();
            internal Mesh Bake(string name)
            {
                var mesh=new Mesh{name=name,hideFlags=HideFlags.HideAndDontSave,indexFormat=p.Count>65535?IndexFormat.UInt32:IndexFormat.UInt16};
                mesh.SetVertices(p);mesh.SetNormals(n);mesh.SetUVs(0,uv);mesh.SetColors(color);
                mesh.SetTriangles(tri,0);mesh.UploadMeshData(true);
                return mesh;
            }
        }
        Batch data=new Batch();
        readonly System.Random dice=new System.Random(5091);
        float R(float a,float b)=>Lerp(a,b,(float)dice.NextDouble());
        static float Height(V p)=>RiverValley.Height(-p.x,p.z);
        public RiverVillage()
        {
            axis=new V(.8660254f,0,.5f);
            lateral=V.Cross(axis,Y);
            bank=new V(RiverValley.VillageShore(99)-3.7f,0,99);
            axle=bank+Y*3.66f;
            Wheel();
            wheel=data.Bake("Linden Ford / paddle wheel");
            data=new Batch();
            Mill();
            Quay();
            BellTower();
            Cottage(84,5.15f,1.41f,9.8f,8.3f,1,4.29f,Chalk,Tile,Blue,true,true);
            Cottage(107,13.44f,.97f,10.63f,12.71f,2,6.27f,Plaster,Slate,Green);
            Cottage(116,4.94f,.99f,7.91f,9.07f,2,4.72f,Chalk,Tint(Tile,.81f),Blue,false);
            Cottage(135,3.43f,1.27f,12.66f,9.23f,2,5.62f,Chalk,Tile,Green,true,true);
            Cottage(147,7.58f,1.69f,7.97f,8.01f,1,4.29f,Plaster,Slate,Blue);
            Cottage(157,5.11f,1.22f,8.71f,10.31f,2,4.84f,Chalk,Tint(Tile,.74f),Blue);
            Cottage(174,6.77f,1.29f,10.44f,8.36f,1,5.22f,Plaster,Tile,Green,false);
            Cottage(194,8.93f,1.51f,12.37f,7.02f,1,4.31f,Chalk,Slate,Green);
            Cottage(94,23.13f,1.77f,10.27f,11.05f,2,6.16f,Plaster,Tile,Green);
            Cottage(124,21.42f,.76f,9.72f,9.91f,2,5.27f,Chalk,Tile,Blue);
            Cottage(141,22.33f,1.09f,9.81f,10.42f,2,4.94f,Plaster,Tile,Blue);
            Cottage(185,25.21f,.85f,13.88f,10.05f,1,5.19f,Plaster,Tile,Green);
            DownstreamLanding();
            houses=data.Bake("Linden Ford / mill quarter");
            data=null;
        }
        void Face(V a,V b,V c,V d,Color col,bool triangle=false)
        {
            int i=data.p.Count;
            V h=b-a,k=d-a,normal=V.Cross(h,k).normalized;
            float w=h.magnitude,t=k.magnitude;
            void Add(V p,float u,float v)
            {
                data.p.Add(p);data.uv.Add(new Vector2(u,v));data.n.Add(normal);data.color.Add(col);
            }
            Add(a,0,0);Add(b,w,0);Add(c,w,t);
            data.tri.Add(i);data.tri.Add(i+1);data.tri.Add(i+2);
            if(triangle)return;
            Add(d,0,t);
            data.tri.Add(i);data.tri.Add(i+2);data.tri.Add(i+3);
        }
        void Box(V center,V span,V height,V depth,Color c)
        {
            V p=center-(span+height+depth)*.5f;
            void Pair(V x,V y,V z)
            {
                Face(p,p+x,p+x+y,p+y,c);
                V q=p+z;
                Face(q,q+x,q+x+y,q+y,c);
            }
            Pair(span,height,depth);Pair(span,depth,height);Pair(height,depth,span);
        }
        void Beam(V a,V b,V plane,float width,float depth,Color c)
        {
            V d=b-a;
            Box((a+b)*.5f,d,V.Cross(d,plane).normalized*width,plane*depth,c);
        }
        void Rod(V a,V b,float r,Color c,int count=10)
        {
            V d=(b-a).normalized;
            V x=V.Cross(d,Abs(d.y)>.92f?V.right:Y).normalized*r;
            V y=V.Cross(d,x),p=x;
            for(int k=1;k<=count;k++)
            {
                float turn=2*PI*k/count;
                V q=Cos(turn)*x+Sin(turn)*y;
                Face(a+p,b+p,b+q,a+q,c);
                Face(b,b+p,b+q,b+q,c,true);
                Face(a,a+p,a+q,a+q,c,true);
                p=q;
            }
        }
        void Wheel()
        {
            V z=lateral,x=axis;
            Rod(-x*1.67f,x*2.6f,.32f,Sill,20);
            for(int s=-1;s<=1;s+=2)
            {
                V hub=x*(.84f*s);
                Rod(hub-x*.24f,hub+x*.24f,.55f,Oak,16);
                Rod(hub+x*(s*.22f),hub+x*(s*.285f),.546f,Iron,16);
                for(int k=0;k<12;k++)
                {
                    float a=PI*k/6;
                    V spoke=Y*Sin(a)+z*Cos(a);
                    Beam(hub+spoke*.27f,hub+spoke*3.91f,x,.176f,.176f,Oak);
                    V next=Y*Sin(a+PI/6)+z*Cos(a+PI/6);
                    Beam(hub+spoke*1.31f,hub+next*1.31f,x,.116f,.223f,Sill);
                    Beam(hub+spoke*2.93f,hub+next*2.93f,x,.137f,.223f,Oak);
                    Beam(hub+spoke*1.31f,hub+next*2.93f,x,.117f,.113f,Oak);
                    Rod(hub+spoke*2.93f,hub+spoke*2.93f+x*s*.134f,.072f,Iron,6);
                }
                for(int k=0;k<72;k++)
                {
                    float a=k*PI/36,b=(k+1)*PI/36;
                    V p=Y*Cos(a)+z*Sin(a),q=Y*Cos(b)+z*Sin(b);
                    Beam(hub+p*3.82f,hub+q*3.82f,x,.47f,.193f,Tint(Oak,R(.79f,1.12f)));
                    Beam(hub+p*4.052f,hub+q*4.052f,x,.056f,.212f,Iron);
                    if(k%2==0)Rod(hub+3.84f*p,hub+3.84f*p+s*.141f*x,.054f,Iron,6);
                }
            }
            for(int k=0;k<36;k++)
            {
                float a=k*PI/18;
                V p=Y*Cos(a)+z*Sin(a),q=z*Cos(a)-Y*Sin(a);
                Box(p*3.95f,x*2.09f,p*.59f+.167f*q,q*.081f,Tint(Larch,R(.64f,1.16f)));
                Box(p*4.21f,x*2.12f,p*.09f,q*.149f,Oak);
            }
        }
        void Shell(V p,V x,float w,float d,float eave,float rise,Color wall,Color roof)
        {
            V z=V.Cross(x,Y),top=p+Y*eave;
            Box(p+z*d*.5f+Y*eave*.5f,x*w,Y*eave,z*d,wall);
            Box(p+z*d*.5f-Y*2.45f,x*(w+.29f),Y*5.12f,z*(d+.27f),Rock);
            for(int i=0;i<=1;i++)
            {
                V center=top+z*(d*i),peak=center+Y*rise,left=center-x*w*.5f,right=center+x*w*.5f;
                Face(left,right,peak,peak,wall,true);
            }
            for(int s=-1;s<=1;s+=2)
            {
                V outboard=x*(s*w*.5f)-Y*rise;
                V ridge=top+Y*rise-z*.79f,lip=ridge+outboard+outboard.normalized*.92f;
                V length=z*(d+1.58f);
                Face(lip,lip+length,ridge+length,ridge,roof);
                Beam(lip,lip+length,Y,.2f,.26f,Oak);
                Beam(lip,ridge,z,.23f,.22f,Sill);
                Beam(lip+length,ridge+length,z,.23f,.22f,Sill);
            }
            Rod(top+Y*rise-.89f*z,top+Y*rise+(d+.89f)*z,.186f,Tint(roof,1.13f),8);
        }
        static readonly Color Blue=C(0x3a706f,.22f),Green=C(0x48613d,.22f), Slate=C(0x506374,.34f),
            Linen=C(0xf7edcb,.83f), Brick=C(0x995238,.48f), Mortar=C(0xd1ac86,.48f);
        void Chimney(V p,V x,float h)
        {
            V z=V.Cross(x,Y);
            Box(p+Y*h*.5f,x*1.25f,h*Y,z*1.03f,Brick);
            for(int i=0;i<3;i++)
            {
                float w=i==1?1.38f:1.56f;
                Box(p+(h-.44f+.18f*i)*Y,x*w,.18f*Y,z*(w-.21f),i==1?Rock:Mortar);
            }
            for(int i=-1;i<=1;i+=2)
            {
                V top=p+h*Y+i*x*.29f;
                Rod(top,top+Y*.54f,.214f,Tile,8);
                Rod(top+Y*.45f,top+Y*.56f,.257f,Sill,8);
            }
        }
        void Window(V p,V x,float w,float h,Color shutter,bool flower=false,bool details=true)
        {
            V outDir=V.Cross(Y,x);
            V center=p+Y*h*.5f;
            Box(center+outDir*.066f,x*(w+.156f),Y*(h+.143f),outDir*.17f,Sill);
            Box(center+outDir*.147f,x*(w-.065f),Y*(h-.071f),outDir*.029f,Tint(Glass,R(.6f,1.66f)));
            Box(center+outDir*.177f,x*.075f,Y*h,outDir*.07f,Larch);
            Box(center+outDir*.174f+Y*(h*.067f),x*w,Y*.073f,outDir*.06f,Larch);
            Box(p+outDir*.155f,x*(w+.38f),Y*.126f,outDir*.36f,Oak);
            Box(p+outDir*.15f+Y*(h+.083f),x*(w+.24f),Y*.126f,outDir*.263f,Oak);
            if(!details)return;
            for(int i=-1;i<=1;i+=2)
            {
                V side=i*x;
                Box(center+Y*h*.214f*i+outDir*.163f,x*.99f*w,.037f*Y,.047f*outDir,Tint(Larch,.79f));
                V hinge=center+side*(w*.5f+.13f)+outDir*.124f;
                float angle=R(.08f,1.03f);
                V wing=side*Cos(angle)+outDir*Sin(angle);
                V board=hinge+wing*w*.218f;
                Box(board,wing*w*.459f,Y*h,outDir*.084f,Tint(shutter,R(.85f,1.13f)));
                for(int j=-1;j<=1;j+=2)
                    Box(board+Y*(j*h*.31f)+outDir*.062f,wing*w*.477f,Y*.09f,outDir*.071f,Tint(shutter,.76f));
                Box(board+outDir*.042f,wing*.021f,h*.973f*Y,.017f*outDir,Tint(shutter,.43f));
            }
            if(!flower)return;
            Box(p+outDir*.315f-.079f*Y,x*(w+.31f),Y*.298f,outDir*.28f,Larch);
            for(int j=0;j<11;j++)
            {
                V pos=p+outDir*R(.18f,.48f)+x*R(-.46f,.46f)*w+Y*R(.082f,.202f);
                Box(pos,x*.176f,Y*R(.102f,.226f),outDir*.163f,Tint(Green,R(.75f,1.18f)));
                Box(pos+outDir*.08f+Y*.09f,x*.117f,Y*.119f,outDir*.119f,j%3==0?Chalk:C(0xe45339,.91f));
            }
        }
        void Gate(V p,V x,float w,float h)
        {
            V f=V.Cross(Y,x);
            Box(p+Y*h*.5f+f*.107f,x*(w+.34f),Y*(h+.09f),f*.25f,Sill);
            for(int j=0;j<9;j++)
            {
                V start=p+f*.246f+x*(j-4)*(w/9);
                Box(start+Y*h*.5f,x*w*.107f,h*Y,.063f*f,Tint(Oak,R(.73f,1.29f)));
            }
            for(int j=0;j<3;j++)
                Box(p+f*.281f+Y*h*(.11f+.391f*j),w*x,Y*.138f,f*.094f,Iron);
            Box(p+f*.19f+Y*(h+.128f),x*(w+.526f),Y*.266f,f*.377f,Larch);
            Rod(p+f*.331f+Y*(.47f*h)+x*.31f*w,p+f*.439f+Y*(.47f*h)+x*.31f*w,.092f,Larch);
        }
        void Gable(V p,V x,float w,float rise)
        {
            V f=V.Cross(Y,x),a=p+f*.1f;
            Box(a,x*w,.279f*Y,.27f*f,Sill);
            Box(a+rise*.5f*Y,.24f*x,Y*rise,.263f*f,Oak);
            for(int i=-1;i<=1;i+=2)
            {
                V side=x*i;
                Beam(a+w*.5f*side,a+Y*rise,f,.269f,.29f,Sill);
                Beam(a+w*.29f*side,a+Y*rise*.53f,f,.166f,.222f,Oak);
                for(int k=1;k<=3;k++)
                {
                    float h=rise*(1-.25f*k);
                    Box(a+side*(w*.125f*k)+Y*h*.5f,x*.154f,Y*h,.17f*f,Oak);
                }
            }
        }
        void Facade(V p,V x,float w,int floors,int bays,Color shutter,bool mill=false)
        {
            V f=V.Cross(Y,x),a=p+f*.084f;
            float bay=w/bays,floor=3.2f;
            for(int j=0;j<=floors;j++)
            {
                Box(a+j*floor*Y,x*(w+.18f),Y*(j==floors?.24f:.16f),f*.218f,Sill);
                if(j==floors)break;
                for(int i=0;i<=bays;i++)
                {
                    V post=a+x*(i*bay-.5f*w)+j*floor*Y;
                    if(j>0 || mill || i==0 || i==bays)Box(post+Y*1.6f,x*.164f,Y*3.22f,f*.2f,Oak);
                    if(i==bays)continue;
                    V center=post+.5f*bay*x;
                    if(i==0 || i==bays-1)
                    {
                        int sign=i==0?-1:1;
                        Beam(center+Y*3.2f+.16f*sign*x,center+.5f*sign*bay*x+2.19f*Y,f,.166f,.186f,Oak);
                    }
                    if(mill && Abs((i+.5f)*bay-.5f*w)<4.2f && j<2)continue;
                    if(!mill && j==0 && i==bays/2)Gate(center,x,1.49f,2.33f);
                    else if(mill && i==2 && j==2)Gate(center,x,1.77f,2.39f);
                    else Window(center+Y*.786f,x,Min(1.259f,bay*.445f),1.652f,shutter,(i+j)%2==1,
                        (j>0 || i%2==0) && !(mill && i==1));
                }
            }
        }
        // Planks run across a pair of old piles. The cap timbers carry a
        // lifting jib, a row of drying aprons and the morning's deliveries.
        void Cask(V p,float r)
        {
            const int sides=12;
            float h=r*2.68f;
            Rod(p,p+Y*h,.875f*r,Oak,sides);
            V Point(int i,float t)
            {
                float a=i*2*PI/sides;
                return p+Y*(h*t)+new V(Cos(a),0,Sin(a))*r*(.88f+.136f*Sin(PI*t));
            }
            for(int i=0;i<sides;i++)
            {
                Color stave=Tint(Larch,R(.65f,1.07f));
                for(int j=0;j<3;j++)
                {
                    float t=j/3f,v=(j+1)/3f;
                    Face(Point(i,t),Point(i,v),Point(i+1,v),Point(i+1,t),stave);
                }
            }
            for(int i=0;i<3;i++)
            {
                float t=.102f+.398f*i;
                Rod(p+Y*(h*t),p+Y*(h*t+.052f),r*(.914f+.139f*Sin(t*PI)),Iron,sides);
            }
        }
        void Clothesline(V start,V x,float width)
        {
            V f=V.Cross(Y,x);
            V BeamPoint(float s)=>start+width*x*s-Y*(.62f*Sin(s*PI));
            for(int i=0;i<=1;i++)
            {
                V post=BeamPoint(i);
                Rod(post-Y*4.5f,post+Y*.296f,.076f,Oak,7);
            }
            for(int i=0;i<18;i++)
                Rod(BeamPoint(i/18f),BeamPoint((i+1)/18f),.019f,Sill,4);
            Color[] dyes={C(0xfff5da,.995f),C(0x739baa,.995f),C(0xdd6744,.995f),C(0xd9c17c,.995f)};
            for(int i=0;i<7;i++)
            {
                float drop=R(.81f,1.66f);
                float span=R(.074f,.119f);
                float at=.042f+i*.132f;
                V Cloth(float u,float v)
                {
                    float fold=Sin(u*14+2*v+i)*.074f+v*v*.394f;
                    return BeamPoint(at+u*span)-Y*(v*drop)+fold*f;
                }
                Color dye=dyes[i%2==0?0:(i+1)/2%4];
                for(int j=0;j<10;j++)
                for(int k=0;k<4;k++)
                {
                    float u=j*.1f,v=k*.25f;
                    int first=data.p.Count;
                    Face(Cloth(u,v),Cloth(u+.1f,v),Cloth(u+.1f,v+.25f),Cloth(u,v+.25f),dye);
                    data.uv[first]=new Vector2(u,v*drop);
                    data.uv[first+1]=new Vector2(u+.1f,v*drop);
                    data.uv[first+2]=new Vector2(u+.1f,(v+.25f)*drop);
                    data.uv[first+3]=new Vector2(u,(v+.25f)*drop);
                }
            }
        }
        void Quay()
        {
            V x=new V(-.219f,0,-.976f),z=V.Cross(x,Y);
            V p=new V(RiverValley.VillageShore(85)-3.67f,1.33f,85);
            for(int j=0;j<=4;j++)
            {
                for(int i=0;i<=1;i++)
                {
                    V post=p+x*(3.22f*(j-2))+z*(i*6.67f-3.34f);
                    Rod(post-5.17f*Y,post+Y*.73f,.183f,Oak,8);
                    Rod(post+Y*.534f,post+Y*.602f,.193f,Iron,8);
                    Box(post-.321f*Y,x*2.91f,.334f*Y,.224f*z,Sill);
                    if(j==0 || j==4)
                        Beam(post-1.88f*Y,post-Y*.44f+z*(i==0?1.37f:-1.37f),x,.219f,.25f,Oak);
                }
            }
            for(int j=0;j<47;j++)
            {
                V t=p+(.286f*j-6.55f)*x;
                Box(t-.077f*Y,x*.276f,Y*.156f,z*R(7.61f,7.88f),Tint(Larch,R(.61f,1.03f)));
            }
            V mast=p-x*4.37f-z*2.39f;
            V tip=mast+Y*6.24f;
            Rod(mast,tip,.207f,Oak,8);
            for(int i=0;i<2;i++)
            {
                V cross=i==0?x:z;
                Beam(mast+.96f*cross,mast+1.45f*Y,i==0?z:x,.238f,.257f,Sill);
                Rod(tip-(.48f+i*.56f)*Y,tip-(.39f+i*.56f)*Y,.242f,Iron,8);
            }
            V jib=tip-z*3.66f-Y*.87f;
            Box(tip-z*1.07f-Y*.87f,x*.26f,Y*.237f,z*5.66f,Larch);
            Beam(tip-3.1f*Y,jib+.92f*z,x,.232f,.24f,Oak);
            Rod(jib,tip,.025f,Iron,5);
            Rod(jib-.13f*x,jib+.137f*x,.231f,Sill);
            Rod(jib,jib-Y*2.9f,.026f,Sill,5);
            Rod(jib-Y*2.85f,jib-Y*3.19f,.129f,Larch,8);
            for(int j=0;j<12;j++)
            {
                V center=p+x*R(-1.65f,4.41f)+z*R(1.6f,3.31f);
                if(j%3==0)Cask(center,R(.3f,.52f));
                else
                {
                    Box(center+.337f*Y,.96f*x,.674f*Y,.804f*z,Tint(Larch,R(.74f,1.23f)));
                    Beam(center-z*.413f-x*.46f,center-z*.413f+x*.46f+.671f*Y,z,.111f,.054f,Oak);
                }
            }
            Cask(p+3.23f*x-z*2.83f,.423f);
            Cask(p+4.17f*x-z*2.66f,.318f);
            Cask(mast+.83f*z+1.13f*x,.472f);
            Clothesline(p+Y*3.74f-x*1.91f+z*2.71f,x,8.1f);
        }
        void Awning(V p,V x,float w,float depth)
        {
            V f=V.Cross(Y,x);
            Color stripe=C(0xb2442d,.83f);
            V Canvas(float u,float v)=>p+x*((u-.5f)*w)+depth*f*v+Y*(3.39f-1.03f*v-.183f*Sin(v*PI));
            for(int k=0;k<15;k++)
            {
                float a=k/15f,b=(k+1)/15f;
                Color cloth=k%2==0?stripe:Linen;
                for(int j=0;j<6;j++)
                {
                    float u=j/6f,v=(j+1)/6f;
                    Face(Canvas(a,u),Canvas(b,u),Canvas(b,v),Canvas(a,v),cloth);
                }
                V l=Canvas(a,1),r=Canvas(b,1);
                Face(l,r,r-.224f*Y,l-.224f*Y,cloth);
                V tip=(l+r)*.5f-.368f*Y;
                Face(l-.224f*Y,r-.224f*Y,tip,tip,cloth,true);
            }
            for(int i=0;i<=1;i++)
            {
                V top=Canvas(i,1),basePt=p+x*((i-.5f)*w)+depth*f;
                Rod(basePt-Y*.39f,top+.143f*Y,.079f,Oak,8);
                Beam(basePt+Y*1.29f,top-f*1.2f,x,.111f,.126f,Oak);
            }
            Beam(Canvas(0,1),Canvas(1,1),Y,.083f,.091f,Sill);
        }
        void Cottage(float station,float inland,float phi,float w,float d,int floors,
            float rise,Color wall,Color tile,Color frames,bool gabled=true,bool shop=false,bool far=false)
        {
            V x=new V(Cos(phi),0,-Sin(phi)),z=V.Cross(x,Y);
            V p=new V(RiverValley.VillageShore(station)+inland,0,station);
            p.y=Height(p)+.18f;
            float h=3.2f*floors;
            Shell(p,x,w,d,h,rise,wall,tile);
            Gable(p+Y*h,x,w,rise);
            if(!far)
            {
                Facade(p,x,w,floors,Max(2,RoundToInt(w/3.21f)),frames);
                // The uphill elevation is simpler, with fewer shutters.
                for(int side=-1;side<=1;side+=2)
                {
                    V edge=p+side*x*(w*.5f+.07f);
                    for(int j=0;j<=floors;j++)
                    {
                        Box(edge+z*d*.5f+Y*(j*3.2f),d*z,.161f*Y,.144f*x,Oak);
                        if(j==floors)continue;
                        for(int k=0;k<3;k++)
                            Window(edge+z*(d*(k+.5f)/3f)+Y*(.8f+3.2f*j),z*side,
                                1.08f,1.48f,frames,false,j>0 && k==1);
                    }
                }
                if(shop)Awning(p,x,w*.84f,2.4f);
            }
            if(gabled)
                Window(p+Y*(h+.583f),x,1.01f,Min(1.61f,rise*.37f),frames,false,!far);
            else
            {
                Gate(p+Y*(h+.07f),x,1.38f,1.85f);
                Box(p+Y*h+x*.04f-z*.64f,2.27f*x,.211f*Y,z*1.32f,Sill);
            }
            Chimney(p+z*d*.65f+x*w*.184f+Y*(h-.74f),x,rise+R(1.13f,2.15f));
        }
        // Weather vane, bell and belfry are separate silhouettes. Open arches
        // allow the sky and distant slopes to show through the upper storey.
        void BellTower()
        {
            V x=new V(.485f,0,-.8745f),z=V.Cross(x,Y);
            V site=new V(RiverValley.VillageShore(162)+26.4f,0,162);
            site.y=Height(site);
            Color copper=C(0x47756f,.34f),brass=C(0xb68543,.74f);
            Box(site+Y*1.7f,x*7.74f,Y*10.48f,z*7.74f,Mortar);
            Box(site+Y*9.48f,x*6.91f,Y*9.17f,z*6.91f,Chalk);
            for(int j=0;j<4;j++)
            {
                V right=j==0?x:j==1?z:j==2?-x:-z;
                V f=V.Cross(Y,right);
                V face=site+f*3.452f;
                Box(site+Y*7.36f+(right+f)*3.212f,.75f*right,13.73f*Y,.746f*f,Rock);
                Box(site+Y*3.1f+(right+f)*3.42f,1.06f*right,8.47f*Y,1.06f*f,Mortar);
                Window(face+Y*9.1f,right,1.24f,2.43f,Blue,false,false);
                V arch=site+Y*17.42f+f*3.643f;
                for(int k=0;k<15;k++)
                {
                    float a=k*PI/15,b=(k+1)*PI/15;
                    V l=Y*Sin(a)+right*Cos(a),r=Y*Sin(b)+right*Cos(b);
                    V u=arch+1.8f*l,v=arch+1.8f*r;
                    Face(u,v,arch+2.53f*r,arch+2.53f*l,Tint(Mortar,R(.75f,1.29f)));
                    Face(u,v,v-f*1.66f,u-f*1.66f,Rock);
                    Face(arch+2.4f*l,arch+2.4f*r,arch+right*(r.x*right.x+r.z*right.z)*2.4f+2.56f*Y,
                        arch+right*(l.x*right.x+l.z*right.z)*2.4f+2.56f*Y,Tint(Chalk,.83f));
                }
                Box(site+Y*17.11f+(right+f)*2.679f,1.81f*right,Y*5.88f,1.81f*f,Mortar);
            }
            for(int j=0;j<3;j++)
            {
                float y=j==0?6.57f:j==1?13.84f:19.97f;
                float w=j==0?8.18f:7.78f;
                Box(site+Y*y,x*w,.39f*Y,z*w,Rock);
                Box(site+Y*(y+.266f),x*(w-.21f),.135f*Y,z*(w-.21f),Chalk);
            }
            V crown=site+Y*20.31f;
            Rod(crown-1.41f*Y,crown-4.17f*Y,.748f,brass,16);
            Rod(crown-3.83f*Y,crown-4.28f*Y,1.13f,brass,16);
            Rod(crown-4.05f*Y,crown-4.75f*Y,.166f,Iron);
            // A flared skirt joins the square tower to a folded copper roof.
            float[] levels={0,.59f,1.676f,6.82f,8.31f};
            float[] widths={4.71f,3.61f,2.68f,.408f,.13f};
            for(int j=0;j<4;j++)
            {
                V d=j==0?x:j==1?z:j==2?-x:-z;
                V f=V.Cross(Y,d);
                V Edge(int k,float u)=>crown+Y*levels[k]+(d*u+f)*widths[k];
                for(int k=0;k<4;k++)
                {
                    Face(Edge(k,-1),Edge(k,1),Edge(k+1,1),Edge(k+1,-1),Tint(copper,.89f+.032f*k));
                    Rod(Edge(k,-1),Edge(k+1,-1),.112f,Tint(copper,1.2f),6);
                    if(k==0)Beam(Edge(0,-1),Edge(0,1),Y,.18f,.21f,Oak);
                }
            }
            Rod(crown+8.12f*Y,crown+10.39f*Y,.082f,brass);
            Rod(crown+8.17f*Y,crown+8.86f*Y,.37f,brass);
            V vane=crown+9.8f*Y;
            Rod(vane+1.09f*x,vane-1.09f*x,.054f,Iron);
            Face(vane+.24f*x,vane+1.12f*x+.46f*Y,vane+.84f*x,vane+1.12f*x-.46f*Y,brass);
        }
        // Rounding the mill reveals the shaded grain entrance. Build after
        // the cottages so their seeded wood, shutters and flowers stay fixed.
        void DownstreamLanding()
        {
            V along=-axis,outward=lateral;
            V wall=bank+axis*(2.18f+5.6f)+6.9f*outward+2.17f*Y;
            Facade(wall,along,11.2f,3,3,Blue);
            V deck=wall-.104f*Y;
            for(int i=-14;i<=14;i++)
                Box(deck+along*(i*.271f)+outward*1.19f,.26f*along,.16f*Y,
                    R(2.34f,2.44f)*outward,Tint(Larch,R(.73f,1.12f)));
            Box(deck+outward*2.28f-.178f*Y,8.08f*along,.29f*Y,.23f*outward,Sill);
            for(int k=-3;k<=3;k+=2)
            {
                V post=deck+along*(1.24f*k);
                Box(post+outward*2.27f-Y*1.33f,.255f*along,Y*2.78f,.251f*outward,Oak);
                Beam(post+Y*.02f+outward*.33f,post-Y*1.57f+outward*2.27f,along,.197f,.181f,Oak);
                if(Abs(k)==3)
                {
                    Box(post+outward*2.27f+1.45f*Y,.183f*along,Y*2.98f,.192f*outward,Oak);
                    Beam(post+Y*2.21f+outward*2.27f,post+Y*3.12f+outward*1.22f,along,.147f,.15f,Larch);
                }
            }
            Box(deck+2.27f*outward+Y*2.92f,7.91f*along,.201f*Y,.19f*outward,Oak);
            Box(deck+Y*3.16f+1.28f*outward,8.32f*along,.15f*Y,2.91f*outward-.63f*Y,Slate);
            for(int k=-6;k<=6;k++)
                Box(deck+Y*3.23f+1.28f*outward+.661f*k*along,.043f*along,.084f*Y,2.93f*outward-.63f*Y,Iron);
            for(int k=0;k<5;k++)
            {
                V pos=deck+along*(k<3?-2.72f+.89f*k:1.89f+.78f*(k-3));
                Cask(pos+outward*R(.67f,1.34f)+Y*.08f,R(.31f,.41f));
            }
        }
        void Mill()
        {
            V x=-lateral,z=axis,p=bank+z*2.18f+Y*2.17f;
            Shell(p,x,13.8f,11.2f,9.6f,6.89f,Chalk,Tile);
            Facade(p,x,13.8f,3,4,Blue,true);
            Facade(p+6.9f*x+5.6f*z,z,11.2f,3,3,Green);
            Gable(p+Y*9.6f,x,13.8f,6.89f);
            Window(p+10.61f*Y-.19f*z,x,1.41f,2.14f,Blue,false,false);
            // A projecting loading gallery with a gated central hatch.
            V walk=p+Y*6.42f-z*1.03f;
            Box(walk,x*8.77f,.231f*Y,2.08f*z,Sill);
            Box(walk-z*1.02f+Y*1.12f,x*8.77f,.12f*Y,.13f*z,Larch);
            Box(walk-z*1.02f+Y*.24f,x*8.77f,.11f*Y,.14f*z,Oak);
            for(int i=-14;i<=14;i++)
            {
                V post=walk+x*(i*.308f)-z*1.02f+Y*.635f;
                Box(post,x*.081f,Y*.99f,z*.097f,Oak);
                if(i%7==0)
                {
                    Box(post,x*.183f,Y*1.22f,z*.176f,Larch);
                    Beam(post+Y*.85f,post-Y*.97f+.952f*z,x,.156f,.166f,Oak);
                }
            }
            for(int j=-1;j<=1;j+=2)
            {
                V edge=walk+j*x*4.31f+Y*1.12f;
                Box(edge,.141f*x,Y*.12f,z*2.1f,Oak);
                Beam(edge-Y*1.31f-z*.94f,edge-Y*3.15f+z*.93f,x,.23f,.24f,Sill);
            }
            V hoist=walk+1.72f*x+2.92f*Y;
            Box(hoist-z*.44f,.153f*x,.19f*Y,z*3.11f,Oak);
            Beam(hoist-z*.983f,hoist+z*1.02f+Y*1.42f,x,.129f,.154f,Sill);
            V pulley=hoist-1.85f*z;
            Rod(pulley-.123f*x,pulley+.127f*x,.259f,Sill,10);
            Rod(pulley,pulley-2.81f*Y,.024f,Oak,6);
            Rod(pulley-2.67f*Y,pulley-2.94f*Y,.117f,Iron,6);
            Awning(p+6.91f*x+5.58f*z,z,5.27f,2.62f);
            Chimney(p+6.61f*z-2.07f*x+Y*11.6f,x,6.37f);
            for(int s=-1;s<=1;s+=2)
            {
                V footing=bank+2.36f*s*x-1.42f*z;
                Box(footing+.28f*Y,.86f*x,2.95f*Y,.86f*z,Rock);
                Beam(footing+Y*1.68f,bank+Y*3.21f-1.42f*z,z,.36f,.38f,Oak);
            }
            Box(bank+Y*3.185f-1.42f*z,2.1f*x,.31f*Y,.59f*z,Oak);
            Box(bank+Y*3.66f-1.42f*z,.91f*x,.895f*Y,.39f*z,Iron);
            for(int j=0;j<2;j++)
            {
                V home=p+z*(2.37f+j*6.4f)+x*6.44f+Y*9.61f;
                Shell(home,z,2.76f,3.37f,1.67f,1.57f,Plaster,Tint(Tile,.75f));
                Window(home+Y*.208f,z,.91f,1.19f,Green,false,false);
                Gable(home+1.67f*Y,z,2.76f,1.57f);
            }
        }
    }
}
