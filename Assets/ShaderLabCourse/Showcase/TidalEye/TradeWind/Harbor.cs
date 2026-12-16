using UnityEngine;
using static UnityEngine.Mathf;

namespace ShaderLabCourse.Showcase.TradeWind
{
    // All bearings are relative to the channel. The town faces the south quay (-Z).
    public static class Harbor
    {
        const float Glass=-1.25f,Tiles=-1.1f,Foliage=-.8f;
        const string Ink = "253649", Slate = "3F6270", Milk = "ECD2A5", Red = "CB4339",
                     Gold = "FFBA49", Jade = "20847E", Tile = "AB4732", Clay = "9D4737",
                     Oak = "885943", Wall = "A36651", Leaf = "28705A", Lime = "7C9A52";
        static readonly string[] Stucco = { "D7A567", "D8B994", "C57052", "E3C19A", "60988C", "CB884F", "A7654E", "97766C" };
        static readonly string[] Stone = { "AC735D", "895657", "BC8055", "73505B", "C78D67" };
        static readonly string[] Shrub = { "548F4E", "77A644", "2B7255", "9AB542" };

        static Vector3 P(float x, float y, float z) => new Vector3(x, y, z);
        static Vector3 R(float angle) => P(Cos(angle), 0, Sin(angle));
        static void Block(InkMesh m, float x, float y, float z, float w, float h, float d, string c)
            => m.Box(P(x, y, z), P(w,h,d), c);
        // Flat painted features keep the distant village readable without a mesh per window pane.
        static void Paint(InkMesh m, float x, float y, float z, float w, float h, string c, float tag=0)
        {
            float l = x-w*.5f, r = x+w*.5f, b = y-h*.5f, t = y+h*.5f;
            m.Quad(P(l,b,z), P(l,t,z), P(r,t,z), P(r,b,z), c,tag);
        }

        public static void Build(InkMesh m)
        {
            Town(m);
            Cape(m);
            SeaArch(m);
        }

        // Slanted, stepped beds of rock, with a narrow ochre cornice and a turf cap.
        static void Bluff(InkMesh m, float x, float z, float w, float d, float height, int seed, int n = 13)
        {
            var rng = new System.Random(seed);
            var a = new Vector3[n];
            var b = new Vector3[n];
            var edge = new Vector3[n];
            for (int i = 0; i < n; i++)
            {
                var v = R((i + .16f * (float)rng.NextDouble()) * PI * 2 / n);
                edge[i] = P(w*v.x,0,d*v.z) * (.91f + .18f * (float)rng.NextDouble());
                a[i] = edge[i]*1.16f + P(x,-2,z);
            }
            float[] widths = { 1.09f, .96f, 1.01f, .91f, .96f, .93f };
            float[] levels = { .19f, .42f, .48f, .88f, .945f, 1 };
            for (int k=0; k<levels.Length; k++)
            {
                for (int i = 0; i < n; i++)
                {
                    float dy = k==5 ? 0 : ((float)rng.NextDouble()-.5f) * (k<4?.16f:.055f);
                    b[i] = P(x, height*(levels[k]+dy), z) + edge[i]*widths[k];
                }
                for (int i = 0; i < n; i++)
                {
                    int j=(i+1)%n;
                    string c = k==5 ? "6D963E" : k==4 ? "F1BE79" : k==2 ? "8F5354" :
                               k==0 ? "69505A" : Stone[rng.Next(Stone.Length)];
                    m.Tri(a[i], b[i], a[j], c);
                    m.Tri(a[j], b[i], b[j], k==3 && i%3==0 ? "A06153" : c);
                    if (k==5) m.Tri(P(x,height,z), b[j], b[i], Lime);
                }
                var swap = a; a=b; b=swap;
            }
        }

        static void Rocks(InkMesh m, float x, float z, float r, int count)
        {
            for (int i=0;i<count;i++)
            {
                float s = r*(1-i*.76f/count);
                float offset = i%2==0 ? i : -i;
                m.Gem(P(x+offset*r*.65f, -.08f*s, z+Sin(i*5.7f)*r), P(s,.71f*s,.79f*s),
                      i%3==0 ? "805659" : i%3==1 ? "BD785C" : "645361", 5);
            }
        }

        static void Cypress(InkMesh m, float x, float y, float z, float h)
        {
            m.Rod(P(x,y-.45f,z),P(x,y+.6f*h,z),.043f*h,Oak,5);
            m.Gem(P(x,y+.52f*h,z),P(.125f*h,.42f*h,.125f*h),Leaf,6);
            m.Gem(P(x+.015f*h,y+.71f*h,z),P(.10f*h,.32f*h,.10f*h),"46874B",5);
        }

        static void Pine(InkMesh m, float x, float y, float z, float h)
        {
            var p = P(x,y,z);
            m.Rod(p - Vector3.up*.5f, p + P(-.14f,.87f,0)*h, h*.047f, Oak, 6, h*.018f);
            for (int k=0;k<4;k++)
            {
                var tip=p+P(-.1f+.38f*Cos(k*2), .78f+.15f*Sin(k*2.2f), .27f*Sin(k*2))*h;
                m.Rod(p+P(-.065f,.43f,0)*h, tip, h*.022f, Oak, 5);
                Crown(m,tip, P(.43f,.23f,.34f)*h, Shrub[k]);
            }
        }

        // Wind-shaped crowns, with a darker underside and a few larger, sunlit leaf masses.
        static void Crown(InkMesh m,Vector3 p,Vector3 size,string pigment,int n=7)
        {
            Vector3 Rim(int k,float lift)
            {
                int i=k%n;
                float a=i*2*PI/n+lift*.43f;
                float r=(.95f+.14f*Sin(i*2.4f+p.x))*(lift<0?.89f:1);
                return p+Vector3.Scale(size,P(Cos(a)*r,lift+.15f*Sin(i*4+p.z),Sin(a)*r));
            }
            for(int j=0;j<n;j++)
            {
                var a=Rim(j,-.47f);var b=Rim(j+1,-.47f);
                var c=Rim(j+1,.29f);var d=Rim(j,.29f);
                m.Tri(a,b,p-Vector3.up*size.y,"275448",Foliage);
                m.Quad(a,b,c,d,pigment,Foliage);
                m.Tri(c,d,p+P(.22f*size.x,size.y,0),pigment,Foliage);
            }
        }

        // Face the bay, the alley or the uphill street with the same layered shutter pattern.
        static void Window(InkMesh m,Vector3 foot,Vector3 n,float half,string paint,int id,bool close)
        {
            Vector3 u=Vector3.Cross(n,Vector3.up);
            Vector3 At(float a,float b,float depth)=>foot+u*a+Vector3.up*b+n*depth;
            void Panel(float left,float bottom,float right,float top,float depth,string c,float tag=0)
                =>m.Quad(At(left,bottom,depth),At(left,top,depth),At(right,top,depth),At(right,bottom,depth),c,tag);
            Panel(-half-.13f,-.86f,half+.13f,.93f,.028f,"DAB78A");
            Panel(-half,-.82f,half,.78f,.054f,"2B4A59",Glass);
            Panel(-half,.2f,half,.27f,.068f,Milk);
            Panel(-.043f,-.8f,.043f,.78f,.077f,"C29872");
            if(id%5!=0)
            {
                float left=id%7==1?-.36f:.04f;
                Panel(-half-.41f,-.82f,-half-left,.82f,.095f,paint);
                Panel(half+.04f,-.82f,half+.43f,.82f,.095f,paint);
            }
            else Panel(-half,-.82f,0,.82f,.095f,paint);
            float span=half*2+.42f;
            if(!close){Panel(-span/2,-1,span/2,-.8f,.09f,Milk);return;}
            float yaw=Abs(n.x)>.5f?90:0;
            m.Box(At(0,-.9f,.14f),P(span,.18f,.44f),Milk,yaw);
            if(id%4==0 || id%5==1)
            {
                var leaf=At(.1f,-.68f,.34f);
                m.Box(At(0,-.74f,.29f),P(span-.23f,.24f,.31f),Clay,yaw);
                Crown(m,leaf,P(.72f,.32f,.72f),Leaf,5);
                m.Gem(At(-.21f,-.48f,.67f),P(.28f,.22f,.28f),id%3==2?"EA8464":"B72E55",5);
            }
        }

        static void Gallery(InkMesh m,float x,float y,float z,float w)
        {
            Block(m,x,y,z-.58f,w,.19f,1.19f,"AB684B");
            Block(m,x,y+.12f,z-.61f,w+.12f,.085f,1.25f,"EDC592");
            Block(m,x,y+1.08f,z-1.15f,w,.09f,.11f,Ink);
            Block(m,x,y+.46f,z-1.15f,w,.065f,.08f,Ink);
            int posts=FloorToInt(w/.46f);
            for(int k=0;k<=posts;k++)
            {
                float u=x+w*(k/(float)posts-.5f);
                Block(m,u,y+.62f,z-1.15f,.066f,.94f,.066f,Ink);
                if(k==0 || k==posts || k==posts/2)
                {
                    m.Rod(P(u,y-.78f,z),P(u,y-.08f,z-1.13f),.09f,Oak,4);
                    Block(m,u,y+1.08f,z-.58f,.11f,.09f,1.16f,Ink);
                }
            }
        }

        // Rooflines alternate between ridge tiles, a hip with dormer and a working terrace.
        static void Roof(InkMesh m,float x,float y,float z,float w,float d,int id,string c,string tile)
        {
            float l=x-w*.5f-.32f,r=x+w*.5f+.32f,span=d*.5f+.42f;
            Block(m,x,y-.19f,z,w+.32f,.39f,d+.35f,"865045");
            Block(m,x,y,z,w+.72f,.16f,d+.88f,Clay);
            if(id%6==2)
            {
                Block(m,x,y+.11f,z,w+.54f,.13f,d+.68f,"C3815A");
                for(int side=-1;side<=1;side+=2)
                {
                    Block(m,x,y+.59f,z+side*d*.5f,w+.32f,.95f,.3f,c);
                    Block(m,x+side*w*.5f,y+.59f,z,.32f,.95f,d,c);
                    Block(m,x,y+1.06f,z+side*d*.5f,w+.54f,.13f,.47f,Milk);
                    foreach(float u in new[]{x-2.7f,x+1.56f})
                        Block(m,u,y+1.67f,z+side*1.45f,.13f,3.13f,.14f,Oak);
                }
                for(int j=0;j<7;j++)
                {
                    float u=x-2.97f+j*.69f;
                    m.Face(P(u,y+2.97f,z-1.88f),P(u+.7f,y+2.97f,z-1.88f),P(u,y+3.36f,z+1.8f),j%2==1?Jade:Milk,.47f,.47f,0);
                    m.Face(P(u+.7f,y+2.97f,z-1.88f),P(u+.7f,y+3.36f,z+1.8f),P(u,y+3.36f,z+1.8f),j%2==1?Jade:Milk,.47f,0,0);
                }
                Crown(m,P(x+2.2f,y+1.29f,z-.8f),P(1.64f,1.26f,1.36f),Leaf);
                return;
            }
            float inset=id%3==0?Min(2.08f,w*.29f):0;
            float ridge=y+1.48f+.49f*Cos(id*7.6f);
            for(int side=-1;side<=1;side+=2)
            {
                float u=side<0?l:r;
                float e=z+span*side;
                m.Tri(P(u,y,z-span),P(u-inset*side,ridge,z),P(u,y,z+span),inset>0?tile:c,inset>0?Tiles:0);
                m.Quad(P(l,y,e),P(l+inset,ridge,z),P(r-inset,ridge,z),P(r,y,e),tile,Tiles);
                Block(m,x,y-.21f,e,w+.75f,.13f,.15f,Ink);
            }
            Block(m,x,ridge,z,w+.84f-2*inset,.19f,.27f,"CB724A");
            if(id%4!=0)
            {
                Block(m,l+1.95f,ridge+.24f,z+.64f,.76f,2.09f,.81f,"D4A884");
                Block(m,l+1.95f,ridge+1.17f,z+.64f,.92f,.24f,.99f,Clay);
                Block(m,l+1.95f,ridge+1.38f,z+.64f,.58f,.24f,.65f,Ink);
            }
            if(id%3==1 || id==0)
            {
                float u=x+.85f,v=z-1.8f;
                Block(m,u,ridge-.19f,v,1.94f,1.35f,1.61f,c);
                Paint(m,u,ridge-.15f,v-.834f,1.2f,.86f,Ink,Glass);
                m.Tri(P(u-1.02f,ridge+.45f,v-.82f),P(u+1.02f,ridge+.45f,v-.82f),P(u,ridge+1.32f,v-.82f),c);
                for(int side=-1;side<=1;side+=2)
                    m.Quad(P(u,ridge+1.35f,v-1),P(u+side*1.23f,ridge+.32f,v-1),P(u+side*1.23f,ridge+.32f,v+1.3f),P(u,ridge+1.35f,v+1.3f),"366D6A",Tiles);
            }
        }

        static void House(InkMesh m,float x,float y,float z,float w,float d,int floors,int id,bool shop=false)
        {
            float h=floors*2.85f+.48f, top=y+h, f=z-d*.5f, l=x-w*.5f, r=x+w*.5f;
            string c=Stucco[id%Stucco.Length];
            string roof=id%5==2?"754550":id%5==1?"CB6844":id%6==4?"417771":Tile;
            string paint=id%3==0?"2E646B":id%3==1?"39485C":"24786C";
            Block(m,x,y+h*.5f-.2f,z,w,h+.4f,d,c);
            Block(m,x,y+.33f,z,w+.19f,.86f,d+.13f,"84605B");
            if(floors>2)Block(m,x,y+3.02f,z,w+.24f,.17f,d+.33f,Milk);
            Roof(m,x,top,z,w,d,id,c,roof);
            for(int i=0;i<floors;i++)
            {
                float h0=y+1.75f+i*2.85f;
                for(int side=-1;side<=1;side+=2)
                {
                    var n=Vector3.right*side;
                    Window(m,P(side<0?l:r,h0,z-1.29f),n,.48f,paint,id+i,false);
                    Window(m,P(side<0?l:r,h0,z+1.22f),n,.48f,paint,id+i+1,false);
                    Window(m,P(x+side*w*.23f,h0,z+d*.5f),Vector3.forward,.54f,paint,id+i+1,false);
                }
            }
            if(floors>=2 && (shop || id%3==1))
                Gallery(m,x,y+3.43f,f-.26f,w*.81f);
            int columns = Max(2,FloorToInt(w/2.48f));
            for (int i=0;i<floors;i++)
            for (int j=0;j<columns;j++)
            {
                float u=l+w*(j+.5f)/columns, v=y+1.71f+i*2.85f;
                if (i==0 && (shop || j==0))
                {
                    Paint(m,u,y+1.23f,f-.03f,1.52f,2.43f,Ink,Glass);
                    Paint(m,u,y+1.05f,f-.055f,1.23f,2.04f,paint);
                    Paint(m,u,y+1.31f,f-.085f,.90f,.91f,"3A6574",Glass);
                    continue;
                }
                Window(m,P(u,v,f),Vector3.back,.55f,paint,id+i+j,true);
            }
            if (!shop) return;
            int strips=Max(7,RoundToInt(w/.77f) | 1);
            for(int j=0;j<strips;j++)
            {
                string color=j%2==1?Milk:(id%2==1?Red:Jade);
                float u=l+j*w/strips,t=u+w/strips;
                m.Quad(P(u,y+3,f-.04f),P(t,y+3,f-.04f),P(t,y+2.35f,f-1.51f),P(u,y+2.35f,f-1.51f),color);
                Paint(m,(u+t)*.5f,y+2.17f,f-1.51f,t-u,.36f,color);
            }
        }

        static void Campanile(InkMesh m)
        {
            const float x=-33, z=59;
            Block(m,x,16,z,5.7f,20,5.7f,"D3A265");
            for(int i=0;i<4;i++)
            {
                float a=i*PI*.5f;
                var radial=R(a); var tangent=R(a+PI*.5f);
                for(int j=-1; j<=1; j+=2)
                {
                    if (j==1) m.Box(P(x,16,z)+(radial+tangent)*2.72f,P(.44f,20,.44f),Milk);
                    m.Box(P(x,23.85f,z)+radial*2.85f+tangent*j*1.09f,P(1.26f,2.76f,.15f),Ink,90-i*90);
                }
                var face=P(x,19,z)+radial*2.85f;
                m.Rod(face,face+radial*.17f,1.78f,Clay,16);
                m.Rod(face+radial*.17f,face+radial*.22f,1.52f,Milk,16);
                face+=radial*.28f;
                for(int k=0;k<12;k++)
                {
                    float angle=k*PI/6;
                    Vector3 tick=tangent*Cos(angle)+Vector3.up*Sin(angle);
                    m.Rod(face+tick*(k%3==0?1.09f:1.24f),face+tick*1.39f,.055f,Ink,4);
                }
                m.Rod(face,face+Vector3.up*1.26f,.088f,Ink,5);
                m.Rod(face,face+Vector3.down*.52f+tangent*.86f,.1f,Ink,5);
            }
            Block(m,x,21.52f,z,6.16f,.44f,6.16f,Milk);
            Block(m,x,26,z,6.54f,.57f,6.54f,Clay);
            Block(m,x,26.42f,z,6.28f,.31f,6.28f,Milk);
            m.Gem(P(x,26.69f,z),P(3.07f,3.8f,3.07f),Jade,10);
            m.Rod(P(x,29,z),P(x,32,z),.14f,Gold,5);
            m.Gem(P(x,31.58f,z),P(.48f,.48f,.48f),Gold,6);
        }

        static void Town(InkMesh m)
        {
            Bluff(m,-26,67,49,25,5.8f,10,21);
            Bluff(m,-26,75,31,15,11.4f,17);
            Bluff(m,-66,68,17,18,9.8f,114);
            // Retaining walls support corner houses wherever the cliff recedes.
            Block(m,-23,2.25f,58,84,6.72f,13,Wall);
            Block(m,-23,5.65f,58,84.4f,.26f,13.4f,"E2BA85");
            Block(m,-26,7.98f,73,54,6.78f,12,Wall);
            int[] upper={3,1,2,4,3,2}, middle={2,4,3,0,1,2,4,2,3}, quay={2,3,1,0,2,2,1,3};
            for(int i=0;i<6;i++)
            {
                float x=-48+i*8.73f;
                House(m,x,11.4f,73+Cos(i*7.2f)*1.72f,7.49f+.79f*Sin(i),8,upper[i],5+i);
                Cypress(m,x+4.1f,11.1f,68,7+i%3*2);
            }
            for(int i=0;i<9;i++)
            {
                float x=-60+i*9.25f;
                if (i!=3) House(m,x,5.8f,58.32f+1.92f*Sin(i*2.84f),8.1f+.88f*Cos(i*1.56f),7.5f,middle[i],13+i);
                Cypress(m,x-3.85f,5.65f,52+i%3,6+i%4*1.64f);
            }
            Campanile(m);
            Block(m,-24,.24f,46,73,3.62f,16,Wall);
            Block(m,-24,1.84f,46,73.4f,.48f,16.56f,Milk);
            Block(m,-24,.04f,37.88f,73,.55f,.32f,"765260");
            for(int i=0;i<8;i++)
            {
                float x=-55+i*8.9f;
                if(i==3)
                {
                    for(int j=0;j<15;j++) Block(m,x,2.12f+.257f*j,41+j*.67f,6,.36f,.75f,Milk);
                    continue;
                }
                House(m,x,2.08f,45.77f+.66f*Cos(i*4.64f),7.89f+.72f*Sin(i*1.8f),7,quay[i],i,i%3!=1);
                Pine(m,x+3.68f,2.1f,40.05f,3.85f+i%3*.73f);
            }
            for(int i=0;i<17;i++)
            {
                float x=-58+i*4.2f;
                Block(m,x,1.12f,37.68f,.67f,2.43f,.52f,"CB9976");
                Block(m,x,2.36f,37.68f,.89f,.34f,.72f,Milk);
            }
            for(int i=0;i<3;i++)
            {
                float x=-48+i*23;
                Block(m,x,1.05f,32.5f,3.81f,.5f,11,Oak);
                for(int j=0;j<4;j++)
                for(int k=-1;k<=1;k+=2)
                {
                    var p=P(x+k*1.86f,0,27.33f+j*3.33f);
                    m.Rod(p-Vector3.up,p+Vector3.up*2,.22f,Ink,6);
                    m.Rod(p+Vector3.up*1.82f,p+Vector3.up*2.11f,.24f,Milk,6);
                }
                Block(m,x+1,1.87f,29,1.11f,1.17f,1.41f,"D08A48");
                Block(m,x+.48f,1.83f,30.7f,1.17f,1.07f,1.28f,"BA6744");
            }
            // The crown of the old hill is still visible above gaps between roofs.
            for(int i=0;i<5;i++) Pine(m,-76+i*5,9.78f,65,6+Sin(i)*2);
            for(int i=0;i<9;i++)
            {
                float x=-50+i*5.9f;
                float z=78+1.23f*Cos(i*3.31f);
                if(i==1 || i==4 || i==7)Cypress(m,x,11.16f,z,12+2.82f*Sin(i*2.14f));
                else Pine(m,x,11.27f,z,7.3f+2.6f*Cos(i*1.83f));
            }
            Pine(m,9.42f,5.67f,68,10.27f);
            Pine(m,-64.8f,9.78f,69.2f,11.7f);
            Rocks(m,-67,44,6,8);
            Rocks(m,17,43,4,5);
            Rocks(m,-83,50,4,5);
        }

        static void Cape(InkMesh m)
        {
            Bluff(m,45,52,18,16,11.5f,100,17);
            Bluff(m,57,51,11,13,8,102);
            Bluff(m,32,50,10,11,6.3f,118);
            House(m,39,11.5f,49,8.4f,6.6f,1,1);
            Pine(m,34,11.35f,51,5.6f);
            Pine(m,59,8,50,5.2f);
            Cypress(m,54,11.4f,51,6.5f);
            Cypress(m,55.7f,11.4f,52,5.2f);
            Rocks(m,46,34,3.4f,7);
            Rocks(m,66,45,5.2f,5);
            Rocks(m,26,40,3.3f,6);
            for (int i=0;i<16;i++)
            {
                var p=P(45,11.51f,52)+Vector3.Scale(R(i*.215f-3.24f),P(14.2f,1,12.45f));
                m.Gem(p,P(2.06f,1.13f+Sin(i*5)*.48f,1.55f),Shrub[i%4],6);
            }
            // Navigation tower, alternating red and ivory bands under an iron lantern room.
            Vector3 T(float y) => P(48,y,48);
            void Ring(float y,float h,float r,string c,float top=-1)
                => m.Rod(T(y),T(y+h),r,c,18,top);
            Ring(11.4f,1.1f,4.45f,Ink,4.18f);
            Ring(12.49f,.48f,4.22f,Milk);
            for(int i=0;i<5;i++)
            {
                float r=3.83f-.307f*i, y=12.95f+3.48f*i;
                Ring(y,3.48f,r,i%2==1?Red:Milk,r-.307f);
                var v=R(-1.8f+i*.142f);
                m.Box(T(y+1.7f)+v*(r-.17f),P(.94f,1.63f,.47f),i%2==1?Milk:"F5C276",90f+(1.8f-i*.142f)*Rad2Deg);
                m.Box(T(y+1.7f)+v*(r+.018f),P(.61f,1.28f,.30f),Ink,90f+(1.8f-i*.142f)*Rad2Deg);
            }
            Ring(30.34f,.57f,2.32f,Red,3.12f);
            Ring(30.9f,.41f,3.45f,Ink);
            Ring(31.3f,.36f,2,Red);
            Ring(31.65f,2.41f,1.78f,Gold);
            Ring(32.38f,.95f,1.805f,"FFF9AE");
            Ring(34.05f,.3f,2.33f,Ink);
            Ring(34.34f,1.61f,2.27f,Slate,.4f);
            Ring(35.92f,.34f,.42f,Ink);
            Ring(36.23f,1.75f,.089f,Ink);
            Ring(37.84f,.32f,.18f,Gold);
            for(int i=0;i<14;i++)
            {
                Vector3 a=R(i*PI/7f), b=R((i+1)*PI/7f);
                m.Rod(T(31.25f)+a*3.22f,T(32.46f)+a*3.22f,.059f,Ink,5);
                m.Rod(T(32.46f)+a*3.22f,T(32.46f)+b*3.22f,.075f,Ink,5);
                if(i%2==0) m.Rod(T(31.5f)+a*1.82f,T(34.1f)+a*1.82f,.118f,Ink,5);
            }
        }

        static void SeaArch(InkMesh m)
        {
            Bluff(m,87,60,10,13,17,411);
            Bluff(m,119,57,9,12,21,509);
            Rocks(m,83,47,4,5);
            Rocks(m,119,44,5,6);
            // Unequal voussoirs, with a darker undercut in the sea tunnel.
            Vector3 A(int i, bool top, bool rear)
            {
                float a=PI*i/14, r=top?18:10.4f+.95f*Sin(i*3.02f);
                // Allow the 13.5 m mast to clear the central passage at high tide.
                float y=top?18+.135f*i+1.65f*Sin(i*1.17f):2+14.8f*Sin(a)+.7f*Cos(i*2.5f);
                return P(103+r*Cos(a),y,rear?67:52+1.38f*Sin(i*1.8f));
            }
            for (int i=0;i<14;i++)
            {
                var a=A(i,false,false); var b=A(i+1,false,false);
                var c=A(i+1,true,false); var d=A(i,true,false);
                m.Tri(a,b,c,Stone[i%5]);
                m.Tri(a,c,d,Stone[(i+1)%5]);
                m.Quad(a,A(i,false,true),A(i+1,false,true),b,"594455");
                m.Quad(d,c,A(i+1,true,true),A(i,true,true),Lime);
                m.Quad(A(i,false,true),A(i,true,true),A(i+1,true,true),A(i+1,false,true),Wall);
            }
            // Clinging vegetation follows the stone crown on both shoulders.
            // Keep the clear arch entirely free of vines at the sailing line.
            foreach(int side in new[]{-1,1})
            {
                for(int k=0;k<8;k++)
                {
                    int i=side<0?14-k/2:k/2;
                    Vector3 tip=A(i,true,false);
                    if(k%2==1)tip=Vector3.Lerp(tip,A(i+side,true,false),.5f);
                    float scale=1.3f+.39f*Cos(k*5.21f);
                    Crown(m,tip,P(1.93f,1.43f,1.65f)*scale,k%2==0?Leaf:"497C52");
                    Vector3 v=tip-Vector3.forward*.97f;
                    for(int j=0;j<3;j++)
                    {
                        Vector3 a=v+Vector3.right*(j*.64f-.63f);
                        Vector3 b=a+P(.28f,-3.53f-1.82f*Sin(j*3.4f+k),-.56f);
                        m.Tri(a-Vector3.right*.39f,a+Vector3.right*.52f,b,Leaf,.31f);
                        m.Tri(a+Vector3.right*.23f,a+Vector3.right*.64f,Vector3.Lerp(a,b,.77f)-Vector3.forward*.17f,"718E45",.31f);
                    }
                }
            }
            Pine(m,87,17,57,6);
            Pine(m,120,21,52,8);
            Cypress(m,116,21,56,7);
            Cypress(m,114,21,56,6);
        }
    }
}
