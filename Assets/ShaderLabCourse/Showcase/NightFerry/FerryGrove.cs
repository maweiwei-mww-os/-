using UnityEngine;
using static UnityEngine.Mathf;
using V = UnityEngine.Vector3;

namespace NightFerry
{
    // One static mesh. The shader receives a different bend weight on every
    // joint of a blade; water plants and bamboo stay anchored at their bases.
    internal static class FerryGrove
    {
        public static void Build(InkMesh mesh)
        {
            var g = new Garden(mesh);
            g.Maple();
            g.Banks();
            g.Hills();
        }

        sealed class Garden
        {
            readonly InkMesh m;
            System.Random rng;
            static readonly V Up = V.up;
            static readonly int[] Ink = {0x302a31,0x42353a,0x48363a,0x261f2a,0x563e3c};
            static readonly int[] Red = {0x8e2533,0xba3038,0xc73131,0xe04436,0xe65439,0xf16a3d,0xf78e49};
            static readonly int[] Green = {0x355d50,0x597e5f,0x638365,0x7d9967,0x759076};
            static readonly int[] Moss = {0x394f40,0x44583e,0x526847,0x657853,0x799063};
            static readonly int[] Slate = {0x344653,0x47535d,0x516165,0x3e4e53,0x293d47};
            static readonly int[] Pine = {0x182e33,0x173b40,0x204949,0x305956,0x426965,0x5b7972};
            public Garden(InkMesh mesh) { m = mesh; }
            float R(float a,float b) => a+(b-a)*(float)rng.NextDouble();
            int C(int[] palette) => palette[rng.Next(palette.Length)];
            static V Radial(float angle) => new V(Cos(angle),0,Sin(angle));

            // Sweep a tapering section around the bend instead of joining
            // cylinders. Fixed seams give the dark longitudinal bark strokes.
            void Limb(float radius,float tip,int sides,params V[] line)
            {
                V axis=V.forward;
                var ring=new V[sides];
                var prev=new V[sides];
                int tone=C(Ink);
                for(int k=0;k<line.Length;k++)
                {
                    V tangent=(line[Min(k+1,line.Length-1)]-line[Max(0,k-1)]).normalized;
                    V across=V.Cross(tangent,axis);
                    if(across.sqrMagnitude<.001f)across=V.Cross(tangent,V.right);
                    across.Normalize();
                    axis=V.Cross(across,tangent);
                    float r=Lerp(radius,tip,k/(line.Length-1f));
                    for(int i=0;i<sides;i++)
                    {
                        float a=i*PI*2/sides+.27f*k;
                        ring[i]=line[k]+r*(1+.11f*Sin(25*i+2*k))*(Cos(a)*across+Sin(a)*axis);
                    }
                    if(k>0)for(int i=0;i<sides;i++)
                    {
                        int j=(i+1)%sides;
                        m.Quad(prev[i],prev[j],ring[j],ring[i],i%4==0?0x29232c:tone);
                        if(r<.061f)continue;
                        V p=V.Lerp(prev[i],prev[j],.18f);
                        V q=V.Lerp(ring[i],ring[j],.25f);
                        V o=((p+q)-(line[k-1]+line[k])).normalized*.004f;
                        m.Tri(p+o,V.Lerp(p,prev[j],R(.06f,.34f))+o,q+o,i%2==0?0x745144:0x211f28);
                    }
                    var scratch=prev;prev=ring;ring=scratch;
                }
            }

            static V Spline(V a,V b,V c,V d,float t)
            {
                return b+.5f*t*((c-a)+t*((2*a-5*b+4*c-d)+t*(3*(b-c)+d-a)));
            }

            // A fluted, twisting cross section follows the grain. The cambium
            // thickens at the root collar and at the shoulder of the first fork.
            void OldWood(float radius,float tip,int sides,params V[] path)
            {
                int count=(path.Length-1)*5;
                var ring=new V[sides];
                var prev=new V[sides];
                V forward=V.forward;
                V last=path[0];
                int[] bark={0x635259,0x82685f,0x725c5e,0x604d4b,0x6a595d,0x54454c,0x725c50};
                for(int k=0;k<=count;k++)
                {
                    int n=Min(k/5,path.Length-2);
                    V a=path[Max(n-1,0)], b=path[n], c=path[n+1], d=path[Min(n+2,path.Length-1)];
                    float s=k/5f-n,t=(float)k/count;
                    V center=Spline(a,b,c,d,s);
                    V tangent=(Spline(a,b,c,d,s+.01f)-Spline(a,b,c,d,s-.01f)).normalized;
                    V side=V.Cross(tangent,forward).normalized;
                    if(side.sqrMagnitude<.01f)side=V.Cross(tangent,V.right).normalized;
                    forward=V.Cross(side,tangent).normalized;
                    float r=Lerp(radius,tip,t)*(1+.23f*Exp(-14*t)+.07f*Cos(11*t)+.035f*Sin(31*t));
                    for(int i=0;i<sides;i++)
                    {
                        float ang=2*PI*i/sides;
                        float angle=ang+.85f*t+.16f*Sin(7*t+ang)+.062f*Sin(16*t+ang);
                        float bulge=.12f*Cos(ang*3-2*t)+.077f*Sin(5*ang+9*t)+.043f*Cos(9*ang);
                        float r1=r*(1+bulge+R(-.026f,.026f));
                        ring[i]=center+(side*Cos(angle)+forward*Sin(angle))*r1;
                    }
                    if(k>0)for(int i=0;i<sides;i++)
                    {
                        int j=(i+1)%sides;
                        int tone=bark[(i*5+k/7+(int)(1.8f*Cos(k*.51f+i*.53f))+2)%bark.Length];
                        m.Quad(prev[i],prev[j],ring[j],ring[i],tone);
                        V outward=(prev[i]-last+ring[i]-center).normalized;
                        V start=prev[i]+outward*.003f, end=ring[i]+outward*.003f;
                        if(r>.052f && rng.Next(5)!=0)
                        {
                            V width=(prev[j]-prev[i])*R(.08f,.29f);
                            m.Tri(start,start+width,end,i%3==0?0xaa8268:0x352c36);
                            if(r>.125f && outward.z<.25f)
                            {
                                V a1=V.Lerp(start,prev[j]+outward*.006f,.53f);
                                V b1=V.Lerp(end,ring[j]+outward*.006f,.68f);
                                V split=V.Lerp(a1,b1,.42f);
                                m.Tri(a1,split+width*.59f,b1,0x3d353a);
                                m.Tri(b1-width*.54f,b1,split,0x957562);
                            }
                        }
                        if(outward.z<.2f && r>.11f && rng.Next(5)==0)
                        {
                            V origin=V.Lerp(start,end,R(.1f,.82f));
                            Cushion(origin,outward,R(.03f,.077f));
                        }
                    }
                    var swap=prev;prev=ring;ring=swap;
                    last=center;
                }
            }

            // Painted, torn-edged patches of lichen relief. Avoid smooth
            // spheres on bark and break up the rim of each river boulder.
            void Cushion(V p,V n,float size)
            {
                V a=V.Cross(n,Abs(n.y)>.85f?V.forward:Up).normalized*size;
                V b=V.Cross(n,a)*.79f;
                V mid=p+n*(size*.52f),prev=p+a;
                int dark=C(Moss);
                for(int j=1;j<=7;j++)
                {
                    float angle=j*2*PI/7;
                    V edge=j==7?p+a:p+(a*Cos(angle)+b*Sin(angle))*R(.71f,1.17f);
                    V nib=V.Lerp(edge,prev,.53f)+n*(size*R(.36f,.69f));
                    m.Tri(mid,prev,edge,dark);
                    m.Tri(prev,nib,edge,C(Green));
                    prev=edge;
                }
            }

            void Bracket(V p,float size)
            {
                V prev=p+V.right*size;
                for(int j=1;j<=12;j++)
                {
                    float angle=j*PI/12;
                    V edge=p+new V(Cos(angle),.25f+.08f*Sin(5*angle),-Sin(angle))*size*R(.9f,1.1f);
                    V strip=V.Lerp(p,edge,.82f),last=V.Lerp(p,prev,.82f);
                    m.Tri(p,last,strip,j%4==1?0xb57b54:0x96634a);
                    m.Quad(strip,last,prev,edge,0xd4aa74);
                    m.Tri(p-Up*.33f*size,edge,prev,0x795548);
                    prev=edge;
                }
            }

            // The stem sways with its petioles. Forks and curling, folded
            // tips give the hanging vine an uneven, frayed silhouette.
            void Vine(V p,float length,float drift)
            {
                V prev=p;
                float phase=R(0,6.28f),sway=0;
                int count=CeilToInt(length*16);
                for(int j=1;j<=count;j++)
                {
                    float t=(float)j/count,w=.7f*t*t;
                    V node=p+new V(drift*t+.042f*(Sin(7*t+phase)-Sin(phase)),-t*length,.03f*Sin(9*t));
                    V stroke=V.right*Lerp(.008f,.0025f,t);
                    m.Face(prev-stroke,prev+stroke,node+stroke,node-stroke,0x72734d,0,sway,sway,w,w);
                    if(rng.Next(6)!=0)
                    {
                        float k=R(.072f,.149f)*(1-.46f*t);
                        V dir=Radial(j*2.4f+phase);
                        V mid=prev+(dir*.54f-Up*.13f)*k;
                        V q=mid+dir*(k*.33f)-Up*k*.82f;
                        V cross=(V.Cross(Up,dir)*.37f+Up*.14f)*k;
                        V keel=mid+dir*.16f*k+Up*.14f*k;
                        int tint=C(Green);
                        m.Quad(prev,mid+cross,q,keel,tint,0,sway);
                        m.Quad(prev,keel,q,mid-cross,C(Moss),0,sway);
                    }
                    prev=node;sway=w;
                }
            }

            void Understory()
            {
                V crook=new V(3.85f,2.40f,1.55f);
                V spur=new V(3.51f,2.84f,1.86f);
                V twig=new V(3.01f,3.05f,1.74f);
                OldWood(.132f,.011f,10,new V(4.31f,2.02f,1.71f),crook,
                    new V(3.67f,2.69f,1.67f),spur,twig,new V(2.79f,3.03f,1.81f));
                Limb(.039f,.004f,5,spur,new V(3.33f,3.27f,1.73f),new V(3.05f,3.25f,1.67f));
                Limb(.021f,.003f,4,twig,new V(2.73f,2.78f,1.69f),new V(2.56f,2.74f,1.62f));
                Canopy(twig,new V(2.82f,2.99f,1.82f),.39f,.14f,.31f,51);
                Canopy(spur,new V(3.26f,3.13f,1.85f),.38f,.17f,.29f,42);
                Canopy(crook,new V(3.92f,2.78f,1.55f),.32f,.18f,.32f,47);
                Canopy(new V(4.83f,3.13f,1.53f),new V(4.82f,3.27f,1.41f),.46f,.16f,.38f,62);
                for(int i=0;i<5;i++)
                {
                    Vine(V.Lerp(crook,spur,i*.17f),R(.35f,1.12f),R(-.21f,.09f));
                    Vine(new V(4.76f+i*.14f,3.14f+i*.105f,1.57f),R(.38f,1.34f),R(-.09f,.085f));
                }
                Vine(new V(2.85f,2.99f,1.79f),.44f,-.03f);
                for(int i=0;i<7;i++)
                {
                    float h=R(.78f,1.33f);
                    V p=new V(3.77f+(h-.81f)*.43f+R(-.18f,.06f),h,1.26f);
                    Bracket(p,R(.10f,.19f));
                }
                V overhang=new V(5.20f,2.31f,1.37f);
                Limb(.062f,.006f,6,new V(4.18f,2.17f,1.67f),new V(4.82f,2.56f,1.58f),
                    new V(5.14f,2.44f,1.61f),overhang,new V(5.43f,2.04f,1.46f));
                Canopy(overhang,new V(5.42f,2.18f,1.41f),.37f,.21f,.33f,46);
                Vine(overhang,.98f,.19f);
                Vine(new V(5.34f,2.16f,1.43f),.64f,.13f);
                Vine(new V(5.02f,2.47f,1.60f),.45f,-.07f);
                OldWood(.176f,.024f,10,new V(3.83f,.92f,1.51f),new V(3.62f,.51f,1.36f),
                    new V(3.28f,.35f,1.22f),new V(3.04f,.14f,1.01f),new V(2.78f,-.39f,1.04f));
                OldWood(.149f,.017f,8,new V(3.77f,.67f,1.56f),new V(4.13f,.36f,1.22f),
                    new V(4.22f,.29f,.85f),new V(4.53f,-.28f,.54f));
                // A small ivy runner winds across the front of the old root.
                V[] runner={new V(3.36f,.27f,1.12f),new V(3.67f,.61f,1.09f),
                    new V(3.92f,.89f,1.18f),new V(4.17f,1.29f,1.31f),
                    new V(4.19f,1.48f,1.26f),new V(4.06f,1.79f,1.32f),new V(4.02f,2.10f,1.41f)};
                Limb(.027f,.006f,5,runner);
                for(int j=1;j<runner.Length;j++)for(int k=0;k<8;k++)
                {
                    V node=V.Lerp(runner[j-1],runner[j],k*.125f);
                    V d=Radial(2.4f*k)*.5f-V.forward*.47f-Up*R(.19f,.8f);
                    Blade(node,d*R(.095f,.204f),R(.022f,.068f),R(.028f,.046f),C(Green),.12f);
                }
                for(int j=0;j<7;j++)
                {
                    V p=new V(3.69f+R(-.31f,.38f),R(.33f,.47f),R(1.14f,1.31f));
                    Fern(p,R(.40f,.76f));
                }
            }

            // Seven points laid along a forked maple blade, folded around
            // the central vein to catch the grazing light from the river.
            void Leaf(V p,V aim,V normal,float length,int color,float sway)
            {
                V right=V.Cross(aim,normal).normalized*length;
                V f=aim.normalized*length;
                V joint=p+.32f*f+.10f*length*normal;
                V end=p+f;
                for(int side=-1;side<=1;side+=2)
                {
                    V edge=right*side;
                    V a=p+f*.52f+edge*.135f;
                    V b=p+f*.78f+edge*.50f;
                    V c=p+f*.36f+edge*.31f;
                    V d=p+f*.30f+edge*.66f;
                    m.Tri(joint,end,a,color,0,sway);
                    m.Quad(joint,a,b,c,color,0,sway);
                    m.Quad(joint,c,d,p,color,0,sway);
                }
            }

            void Canopy(V stem,V center,float width,float height,float depth,int count)
            {
                V delta=center-stem;
                Limb(.058f,.014f,5,stem,stem+.58f*delta+new V(-.1f,.14f,0),center);
                for(int i=0;i<8;i++)
                {
                    float a=PI*.25f*i+R(-.15f,.15f);
                    V twig=center+new V(width*Cos(a),height*R(-.8f,.55f),depth*Sin(a))*R(.7f,1);
                    V fork=V.Lerp(stem,center,R(.68f,.95f));
                    V mid=V.Lerp(fork,twig,.45f)+Up*R(.015f,.16f);
                    Limb(.022f,.005f,3,fork,mid,twig);
                    Limb(.012f,.002f,3,mid,twig+new V(R(-.13f,.13f),R(-.27f,.12f),R(-.15f,.15f)));
                }
                for(int i=0;i<count;i++)
                {
                    float a=R(0,2*PI);
                    float radius=Sqrt(R(0,1.05f));
                    float y=R(-1,1)*Sqrt(Max(0,1-radius*radius))-.42f*radius+.15f;
                    V at=center+new V(width*radius*Cos(a),height*y,depth*radius*Sin(a));
                    float bend=R(-1.28f,.42f);
                    V direction=Radial(a)*Cos(bend)+Up*Sin(bend);
                    V n=(Up+new V(R(-.6f,.6f),0,R(-1.7f,.42f))).normalized;
                    int grade=Clamp(FloorToInt(2.4f+y*2.7f+R(-1.9f,2.4f)),0,6);
                    Leaf(at,direction,n,R(.095f,.19f),Red[grade],.32f+radius*.42f);
                }
            }

            public void Maple()
            {
                rng=new System.Random(2719);
                V root=new V(3.92f,.01f,1.74f);
                Stone(root-Up*.63f,new V(1.37f,1.05f,1.48f),15,true);
                for(int i=0;i<12;i++)
                {
                    V d=Radial(i*2.4f);
                    V rock=root+d*R(1.03f,1.58f)-Up*.69f;
                    Stone(rock,new V(R(.29f,.7f),R(.25f,.76f),R(.38f,.76f)),9,true);
                    if(i%2==0)Limb(.16f,.027f,6,root+Up*.44f,root+d*.45f+Up*.33f,
                        root+d*.79f+Up*.18f,rock+Up*.38f);
                }
                V fork=new V(4.29f,2.73f,1.84f);
                V arm=new V(3.81f,4.55f,1.78f);
                V elbow=new V(3.17f,5.17f,1.27f);
                V tip=new V(1.78f,5.56f,1.67f);
                OldWood(.418f,.122f,24,root,new V(3.77f,.72f,1.56f),new V(3.89f,1.2f,1.57f),
                    new V(4.27f,1.88f,1.61f),fork,new V(4.03f,3.83f,1.99f),arm,elbow);
                OldWood(.144f,.015f,14,arm,elbow,new V(2.53f,5.25f,1.3f),tip,
                    new V(1.18f,5.77f,2.1f),new V(.39f,5.83f,2.29f));
                V rightFork=new V(5.41f,3.58f,1.44f);
                OldWood(.186f,.025f,16,fork,new V(4.86f,3.21f,1.61f),rightFork,
                    new V(5.83f,4.36f,.88f),new V(6.32f,5.35f,.83f));
                OldWood(.123f,.012f,11,arm,new V(4.29f,4.84f,1.7f),new V(4.9f,5.63f,1.48f),
                    new V(5.57f,5.84f,1.89f));
                Limb(.083f,.007f,5,elbow,new V(2.98f,5.71f,1.19f),new V(2.18f,6.42f,1.41f));
                V low=new V(5.35f,2.88f,2.3f);
                OldWood(.071f,.007f,8,rightFork,low,new V(6.36f,3.09f,2.42f));
                OldWood(.046f,.004f,7,new V(3.91f,4.29f,1.87f),new V(3.63f,4.16f,1.93f),
                    new V(3.51f,3.98f,1.84f),new V(3.33f,3.87f,1.54f));
                V hanging=new V(2.03f,4.89f,2.62f);
                OldWood(.039f,.006f,7,tip,new V(1.71f,5.13f,2.27f),hanging,new V(1.43f,4.63f,2.54f));
                Canopy(hanging,new V(1.78f,4.79f,2.39f),.35f,.21f,.32f,68);
                Canopy(hanging,new V(2.27f,5.01f,2.68f),.39f,.24f,.37f,51);
                Canopy(tip,new V(.58f,5.77f,2.4f),.72f,.25f,.40f,118);
                Canopy(tip,new V(1.3f,5.96f,1.96f),.95f,.44f,.56f,176);
                Canopy(tip,new V(2.32f,5.59f,1.48f),.67f,.33f,.51f,102);
                Canopy(elbow,new V(2.95f,5.59f,1.87f),.76f,.31f,.45f,108);
                Canopy(arm,new V(3.86f,5.22f,1.66f),.83f,.46f,.58f,158);
                Canopy(arm,new V(4.94f,5.48f,1.76f),1.25f,.61f,.69f,213);
                Canopy(rightFork,new V(5.67f,4.42f,1.5f),.9f,.46f,.7f,149);
                Canopy(rightFork,new V(4.95f,3.95f,1.13f),.64f,.28f,.46f,92);
                Canopy(low,new V(5.55f,2.96f,2.39f),.64f,.27f,.51f,81);
                Canopy(low,new V(6.39f,3.29f,2.4f),.54f,.24f,.45f,63);
                Canopy(new V(3.61f,4.15f,1.91f),new V(3.58f,4.08f,1.48f),.35f,.23f,.29f,37);
                Understory();
            }

            // Scatter in triangle coordinates, so every leaf and patch
            // touches the actual slope and follows the fractured stone.
            void Carpet(V top,V[] lip)
            {
                for(int i=0;i<lip.Length;i++)
                {
                    V left=lip[i],right=lip[(i+1)%lip.Length];
                    V n=V.Cross(right-top,left-top).normalized;
                    V along=(right-left).normalized;
                    for(int j=0;j<2;j++)
                    {
                        V q=V.Lerp(top,V.Lerp(left,right,R(.14f,.89f)),R(.43f,.93f));
                        float r=R(.04f,.11f);
                        Cushion(q-n*.009f,n,r);
                        if(i%3==0 && j==0)
                            Leaf(q+n*(r*.32f),along,n,R(.062f,.115f),C(Red),-1);
                        if((i+j)%4==0)Grass(q-Up*.036f,R(.42f,.67f));
                    }
                }
            }

            // Craggy rocks, with broken ribbons of moss along the upper edge.
            void Stone(V p,V size,int n,bool moss)
            {
                V drift=Radial(R(0,6.28f))*R(.07f,.26f);
                V top=p+V.Scale(Up+drift,size);
                var low=new V[n];
                var high=new V[n];
                var lip=new V[n];
                float phase=R(0,6.28f);
                for(int i=0;i<n;i++)
                {
                    V dir=Radial(phase+(i+R(-.26f,.26f))*2*PI/n);
                    low[i]=p+V.Scale(dir*R(.87f,1.16f),size);
                    high[i]=p+V.Scale(dir*R(.74f,1.08f)+Up*R(.36f,.81f)+drift*.48f,size);
                    lip[i]=top+V.Scale(dir*R(.49f,.79f)-Up*R(.01f,.16f),size);
                }
                if(moss && p.x>2 && p.z<4 && size.x>.31f)Carpet(top,lip);
                int color=C(Slate);
                for(int i=0;i<n;i++)
                {
                    int j=(i+1)%n;
                    int face=R(0,1)<.47f?C(Slate):color;
                    m.Quad(low[i],high[i],high[j],low[j],face);
                    m.Quad(high[i],lip[i],lip[j],high[j],R(0,1)<.6f?face:C(Slate));
                    m.Tri(top,lip[j],lip[i],moss?C(Moss):color);
                    if(!moss || rng.Next(4)==0)continue;
                    V o=(lip[i]+lip[j]-2*p).normalized*.004f;
                    m.Tri(lip[i]+o,lip[j]+o,V.Lerp(lip[i],high[i],R(.15f,.93f))+o,C(Moss));
                    for(int k=0;k<4;k++)
                    {
                        V a=V.Lerp(lip[i],lip[j],R(.02f,.95f));
                        V d=V.Lerp(a,top,.06f);
                        m.Tri(a,d,a+Up*R(.01f,.05f)+o,C(Green),0,.05f);
                    }
                }
            }

            void Blade(V p,V delta,float curve,float width,int color,float sway)
            {
                V edge=V.Cross(Up,delta).normalized*width;
                V q=p+delta*.37f+Up*curve;
                V r=p+delta*.74f+Up*curve*.84f;
                V t=p+delta;
                m.Face(p-edge*.35f,p+edge*.35f,q+edge,q-edge,color,0,0,0,sway*.19f,sway*.19f);
                m.Face(q-edge,q+edge,r+edge*.68f,r-edge*.68f,color,0,sway*.19f,sway*.19f,sway*.63f,sway*.63f);
                m.Face(r-edge*.68f,r+edge*.68f,t+edge*.012f,t-edge*.012f,color,0,sway*.63f,sway*.63f,sway,sway);
            }

            void Grass(V p,float size)
            {
                for(int i=0;i<15;i++)
                {
                    V d=Radial(R(0,2*PI));
                    float spread=R(.075f,.46f);
                    Blade(p+d*R(0,.1f)*size,(d*spread+Up*(.57f-spread)*R(.62f,1.4f))*size,
                        spread*.36f*size,R(.011f,.027f)*size,C(Green),size*.55f);
                }
                if(rng.Next(3)!=0)return;
                for(int i=0;i<4;i++)
                {
                    V q=p+size*(Radial(i*2.4f)*R(.05f,.24f)+Up*R(.45f,.79f));
                    V edge=V.right*(.006f*size);
                    m.Quad(p-edge,p+edge,q+edge*.6f,q-edge*.6f,0x80905e);
                    V end=q+(q-p)*.33f;
                    for(int k=0;k<9;k++)
                    {
                        V node=V.Lerp(q,end,k/9f);
                        V tip=node+size*(Up*R(.03f,.085f)+Radial(k*2.4f)*.032f);
                        m.Tri(node,tip,node+Up*.04f*size,k%2==0?0xcfb681:0xe6d7ac,.08f,.13f);
                    }
                }
            }

            void Fern(V p,float s)
            {
                for(int i=0;i<6;i++)
                {
                    V d=Radial(2.4f*i);
                    V lateral=V.Cross(Up,d);
                    V delta=s*(d*R(.32f,.65f)+Up*R(.04f,.28f));
                    float arch=R(.4f,.91f)*s;
                    V last=p;
                    for(int k=1;k<=8;k++)
                    {
                        float t=k/8f;
                        V q=p+t*delta+Up*(arch*t*(1-t));
                        V edge=lateral*(.005f*s);
                        m.Quad(last-edge,last+edge,q+edge,q-edge,0x758860);
                        if(k>1)for(int j=-1;j<=1;j+=2)
                            Blade(last,(q-last)*.92f+lateral*(j*.12f*s*Sin((t-.1f)*PI)),.014f*s,.017f*s,
                                  C(Green),.17f*s);
                        last=q;
                    }
                }
            }

            // Near bamboo uses tapered, folded blades, each carried by a
            // smaller articulated branch instead of a comb along the culm.
            void BambooLeaf(V p,V aim,float length,float arch,float span,int color)
            {
                V spine=aim.normalized*length;
                V side=V.Cross(Up,aim).normalized;
                side=(side+Up*R(-.82f,.82f)).normalized;
                float twist=R(-.18f,.08f);
                V prev=p, left=p-side*.003f, right=p+side*.003f;
                float w=0;
                for(int j=1;j<=5;j++)
                {
                    float t=j*.2f;
                    V mid=p+spine*t+4*t*(1-t)*length*(Up*arch+side*twist);
                    float width=span*(.015f+Sin(PI*t)*(1.28f-.64f*t));
                    V edge=side*width,fold=Up*width*.38f;
                    V a=mid-edge-fold, b=mid+edge-fold;
                    float wind=t*t*.57f;
                    m.Face(left,prev,mid,a,color,0,w,w,wind,wind);
                    m.Face(prev,right,b,mid,color,0,w,w,wind,wind);
                    left=a;right=b;prev=mid;w=wind;
                }
            }

            void Spray(V p,V direction,float size)
            {
                V d=direction.normalized;
                V a=p+size*(.23f*d+Up*.13f);
                V b=p+size*(.48f*d+Up*.17f);
                V tip=p+size*(.69f*d+Up*.12f);
                Limb(.013f*size,.0028f*size,4,p,a,b,tip);
                for(int j=0;j<4;j++)
                {
                    V node=j<2?a:b;
                    V fan=(d*.84f+V.Cross(d,Up)*(j%2==0?.62f:-.62f)).normalized;
                    V joint=node+size*(fan*R(.12f,.24f)+Up*R(-.12f,.095f));
                    m.Tube(node,joint,.006f*size,.003f*size,3,0x586851);
                    int color=C(Green);
                    int leaves=rng.Next(3,6);
                    for(int k=0;k<leaves;k++)
                    {
                        V aim=fan+Radial(2.4f*k)*.74f-Up*R(.09f,1.7f);
                        BambooLeaf(joint,aim,R(.17f,.4f)*size,R(.085f,.22f),R(.016f,.032f)*size,
                                   k%2==0?color:C(Green));
                    }
                }
                BambooLeaf(tip,d-Up*.81f,size*.36f,.13f,.025f*size,C(Green));
            }

            void Culm(V p,V bend,float h,float thickness)
            {
                int n=CeilToInt(h/.385f);
                V prev=p;
                float r=thickness;
                int color=C(Green);
                for(int j=1;j<=n;j++)
                {
                    float t=(float)j/n;
                    V node=p+Up*(h*t)+bend*(t*t)+V.right*(.04f*Sin(6*t));
                    V dir=(node-prev).normalized;
                    float next=thickness*(1-.76f*t);
                    m.Tube(prev,node-dir*.019f,r,next,8,color);
                    m.Tube(node-dir*.019f,node-dir*.006f,next*1.24f,next*1.16f,8,0x587052);
                    m.Tube(node-dir*.006f,node,next*1.16f,next*1.25f,8,0xb2ad71);
                    V rim=node+V.right*next-V.forward*(.2f*next);
                    m.Tri(rim,rim-V.right*.012f,rim+Up*.053f+V.right*.018f,0x908453);
                    if(j>1 && rng.Next(4)!=0)
                    {
                        V d=Radial(j*2.31f+.61f);
                        Spray(node,d,R(.53f,1.05f));
                    }
                    prev=node;r=next;
                }
            }

            void Bamboo(V p,float h,int count)
            {
                for(int i=0;i<count;i++)
                {
                    V origin=p+Radial(i*2.4f)*R(.06f,.46f);
                    V lean=Radial(i*2.4f)*R(.06f,.22f);
                    float height=h*R(.68f,1.11f);
                    V prev=origin;
                    int color=C(Green);
                    int n=CeilToInt(height/.38f);
                    float root=R(.026f,.046f);
                    for(int k=1;k<=n;k++)
                    {
                        float t=k/(float)n;
                        V node=origin+(Up+lean*t)*height*t;
                        float r=root*(1-t*.76f);
                        m.Tube(prev,node,r*1.04f,r,5,color);
                        m.Tube(node-Up*.01f,node+Up*.012f,r*1.29f,r*1.19f,5,0xa5ad79);
                        prev=node;
                        if(t<.23f || rng.Next(3)==0)continue;
                        V dir=Radial(2.4f*k+i);
                        if(k==n || k==n-2)Spray(node,dir,.76f);
                        V tip=node+dir*R(.26f,.63f)+Up*R(.13f,.46f);
                        m.Tube(node,tip,.012f,.004f,3,0x426751);
                        for(int j=0;j<11;j++)
                        {
                            V twig=V.Lerp(node,tip,R(.45f,1.1f));
                            V fan=(dir+Radial(2.4f*j)*.83f).normalized;
                            Blade(twig,fan*R(.13f,.42f)-Up*R(-.16f,.31f),R(.03f,.10f),
                                  R(.015f,.033f),C(Green),.78f);
                        }
                    }
                }
            }

            void Lotus(V p,float r,bool flower)
            {
                int color=C(Green);
                float phase=R(0,PI*2);
                V prev=p;
                for(int i=0;i<=18;i++)
                {
                    float angle=phase+i*.326f;
                    V dir=Radial(angle);
                    V edge=p+(dir*R(.93f,1.03f)+Up*(.11f+.055f*Cos(angle*4)))*r;
                    if(i>0)
                    {
                        m.Tri(p,edge,prev,i%5==1?0x527f63:color);
                        m.Tri(p+Up*.002f,edge+Up*.002f,V.Lerp(edge,prev,.06f)+Up*.002f,0x94a775);
                    }
                    prev=edge;
                }
                if(!flower)return;
                V flowerBase=p+new V(-.055f,.19f,.044f);
                m.Tube(p,flowerBase,.008f,.006f,4,0x657853);
                for(int j=0;j<16;j++)
                {
                    V d=Radial(j*2.4f);
                    V side=V.Cross(d,Up)*.028f;
                    V mid=flowerBase+d*(.029f+.0025f*j)+Up*.043f;
                    V end=flowerBase+d*(.032f+.005f*j)+Up*(.13f-.004f*j);
                    m.Tri(flowerBase,mid-side,mid+side,0xda8991,.18f);
                    m.Tri(mid-side,end,mid+side,0xffded8,.3f);
                }
            }

            public void Banks()
            {
                rng=new System.Random(4888);
                for(int side=-1;side<=1;side+=2)
                {
                    for(int i=0;i<26;i++)
                    {
                        float z=R(-4,4.95f);
                        V p=new V(side*R(2.59f,2.88f),-.68f,z);
                        Stone(p,new V(R(.12f,.29f),R(.26f,.74f),R(.14f,.38f)),6,true);
                        Grass(new V(side*R(2.34f,2.51f),-.05f,z),R(.34f,.78f));
                        if(i%6==0)Fern(new V(side*2.45f,-.04f,z),R(.57f,.87f));
                    }
                    for(int i=0;i<30;i++)
                    {
                        V p=new V(side*R(2.36f,3.8f),-.75f,R(11.9f,15.2f));
                        Stone(p,new V(R(.26f,.58f),R(.6f,1.04f),R(.27f,.72f)),6,true);
                        Grass(p+Up*.62f,R(.45f,.92f));
                    }
                    for(int i=0;i<6;i++)
                    {
                        V p=new V(side*R(2.84f,4.75f),-.50f,R(6.6f,11.38f));
                        for(int j=0;j<6;j++)
                            Lotus(p+Radial(j*2.4f)*(.14f*j)-Up*R(0,.013f),R(.095f,.27f),j==2 && i%4==0);
                    }
                    for(int i=0;i<10;i++)
                        Lotus(new V(side*R(2.88f,3.65f),-.50f,R(-1.06f,.48f)),R(.083f,.183f),i==0);
                    Bamboo(new V(side*3.43f,-.19f,12.63f),3.07f,3);
                }
                Stone(new V(-3.16f,-.7f,-2.16f),new V(.83f,.92f,.77f),8,true);
                Culm(new V(-2.95f,-.15f,-2.01f),new V(.71f,0,-.22f),4.41f,.036f);
                Culm(new V(-3.19f,-.14f,-1.91f),new V(-.55f,0,.46f),4.7f,.052f);
                Culm(new V(-3.27f,-.14f,-1.76f),new V(.79f,0,.47f),3.21f,.022f);
                Spray(new V(-2.89f,1.02f,-2.03f),new V(.91f,.04f,.55f),.86f);
                Spray(new V(-2.67f,2.69f,-2.10f),new V(1,.22f,.2f),.87f);
                Spray(new V(-2.60f,3.08f,-2.13f),new V(1,-.06f,.14f),1.02f);
                Spray(new V(-2.60f,3.08f,-2.13f),new V(.31f,.02f,1),.83f);
                Spray(new V(-2.90f,1.86f,-1.58f),new V(-.78f,.34f,.04f),.92f);
                Bamboo(new V(-3.21f,-.48f,5.92f),3.05f,3);
                for(int i=0;i<11;i++)
                {
                    V p=new V(3.92f,-.04f,1.74f)+Radial(2.4f*i)*R(.74f,1.06f);
                    Grass(p,R(.64f,1.18f));
                    if(i%3==0)Fern(p,R(.68f,1.09f));
                }
            }

            // Keep the core inside a broken corona of short fan-shaped
            // boughs. Individual needles catch the cold rim against the sky.
            void PineSpray(V p,float size,V outward,int tone)
            {
                V side=V.Cross(Up,outward);
                V axis=(outward+Up*R(.28f,.92f))*size;
                V span=side*size*.95f;
                V peak=p+axis;
                V left=p-span+.54f*axis,right=p+span+.54f*axis;
                m.Tri(p,left,peak,Pine[tone]);
                m.Tri(p,peak,right,Pine[tone+1]);
                for(int j=0;j<6;j++)
                {
                    float t=R(-1,1);
                    V offset=t*span;
                    V tip=p+offset*1.22f+axis*R(.79f,1.34f)+Up*size*R(-.25f,.46f);
                    V root=p+offset*.43f;
                    m.Tri(root-span*.29f,tip,root+span*.29f,Pine[tone+rng.Next(2)],0,.12f);
                }
            }

            void Cloud(V p,float size)
            {
                int tone=rng.Next(1,4);
                V first=p+V.right*(.73f*size),prev=first;
                V low=p-Up*.135f*size;
                V crown=p+Up*.22f*size;
                for(int j=1;j<=10;j++)
                {
                    V dir=Radial(j*2*PI/10);
                    V rim=j==10?first:p+size*(dir*R(.53f,.84f)+Up*R(-.08f,.105f));
                    m.Tri(low,prev,rim,Pine[tone-1]);
                    m.Tri(crown,rim,prev,Pine[tone]);
                    PineSpray(V.Lerp(prev,rim,.47f),size*R(.18f,.38f),dir,tone);
                    PineSpray(V.Lerp(crown,rim,.46f),size*R(.14f,.36f),dir,tone+1);
                    prev=rim;
                }
            }

            // Pine crowns are wide asymmetric shelves, with broken scalloped
            // rims. Keep their detail at the silhouette for the distant shots.
            void Tuft(V p,float size)
            {
                if(p.z<16){ Cloud(p,size); return; }
                V top=p+Up*(size*.39f);
                V bottom=p-Up*(size*.18f);
                int tone=rng.Next(1,5);
                V first=p+V.right*size,prev=first;
                for(int i=1;i<=9;i++)
                {
                    V dir=Radial(i*2*PI/9)*R(.7f,1.18f);
                    V point=i==9?first:p+size*new V(dir.x,R(-.12f,.09f),dir.z*.76f);
                    m.Tri(top,point,prev,Pine[tone+rng.Next(2)],0,.17f);
                    m.Tri(bottom,prev,point,Pine[tone-1],0,.17f);
                    V lip=(V.Lerp(prev,point,.42f)-p)*1.14f+p-Up*(.12f*size);
                    m.Tri(prev,lip,point,Pine[tone-1],0,.17f);
                    prev=point;
                }
            }

            void OldPine(V p,float h)
            {
                V lean=Radial(R(0,6.28f))*R(.07f,.24f);
                V elbow=p+(Up*.38f+lean)*h;
                V fork=p+(Up*.74f+lean*.42f)*h;
                V crown=p+(Up*.96f+lean*.78f)*h;
                Limb(h*.046f,.024f,5,p,p+(Up*.17f+lean*.24f)*h,elbow,fork,crown);
                for(int i=0;i<6;i++)
                {
                    float t=i/5f;
                    V node=i<3?V.Lerp(elbow,fork,2*t):V.Lerp(fork,crown,2*t-1);
                    V dir=Radial(i*2.4f+lean.x*10);
                    V end=node+(dir*(1-t)*R(.26f,.45f)+Up*.07f)*h;
                    Limb(.023f*h,.009f,4,node,V.Lerp(node,end,.51f)-Up*h*.042f,end);
                    Tuft(end,h*R(.12f,.22f));
                    for(int j=0;j<(p.z<16?3:1);j++)
                    {
                        V q=end+Radial(2.4f*j+i)*h*.118f+Up*h*R(-.024f,.026f);
                        Tuft(q,h*R(.08f,.142f));
                    }
                }
            }

            public void Hills()
            {
                rng=new System.Random(8926);
                OldPine(new V(-4.83f,-.2f,13.8f),6.24f);
                OldPine(new V(5.58f,-.2f,12.82f),5.24f);
                OldPine(new V(-7.59f,-.54f,8.52f),6.3f);
                OldPine(new V(8.31f,-.54f,11.6f),7.05f);
                for(int side=-1;side<=1;side+=2)
                {
                    for(int i=0;i<8;i++)
                    {
                        V p=new V(side*R(8.5f,14.4f),-.84f,R(16.3f,31));
                        float h=R(1.7f,5.25f);
                        Stone(p,new V(R(2.1f,4.35f),h,R(2.25f,4.55f)),8,false);
                        OldPine(p+Up*h*.78f,R(3,5.76f));
                    }
                }

                // The stone platform fills the underside of the distant tower.
                V tower=new V(5.65f,-1.2f,46);
                Stone(tower,new V(7.85f,4.8f,7.2f),11,false);
                for(int i=0;i<24;i++)
                {
                    V p=tower+Radial(i*2.4f)*R(5.89f,8.8f);
                    float height=R(1.75f,4.38f);
                    Stone(p,new V(R(1.25f,3.8f),height,R(1.2f,3.23f)),7,false);
                    if(i%3==0)OldPine(p+Up*height*.73f,R(2.44f,4.82f));
                }
                for(int i=0;i<24;i++)
                {
                    V p=new V(R(-25,-8.6f),-1.08f,R(26,39));
                    float h=R(3.28f,9.24f);
                    Stone(p,new V(R(2.6f,6.4f),h,R(2.7f,4.6f)),8,false);
                    if(i%3==0)OldPine(p+Up*h*.77f,R(2.8f,5.33f));
                }
            }
        }
    }
}
