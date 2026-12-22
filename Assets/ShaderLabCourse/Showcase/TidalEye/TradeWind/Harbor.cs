using UnityEngine;
using static UnityEngine.Mathf;
using static ShaderLabCourse.Showcase.TradeWind.HarborGrove;

namespace ShaderLabCourse.Showcase.TradeWind
{
    // All bearings are relative to the channel. The town faces the south quay (-Z).
    public static class Harbor
    {
        const float Foliage=-.8f;
        const string Ink = "253649", Slate = "3F6270", Milk = "ECD2A5", Red = "CB4339",
                     Gold = "FFBA49",
                     Oak = "885943", Wall = "A36651", Leaf = "28705A", Lime = "7C9A52";
        static readonly string[] Stone = { "AC735D", "895657", "BC8055", "73505B", "C78D67" };
        static readonly string[] Shrub = { "548F4E", "77A644", "2B7255", "9AB542" };

        static Vector3 P(float x, float y, float z) => new Vector3(x, y, z);
        static Vector3 R(float angle) => P(Cos(angle), 0, Sin(angle));
        static void Block(InkMesh m, float x, float y, float z, float w, float h, float d, string c)
            => m.Box(P(x, y, z), P(w,h,d), c);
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

        static void Town(InkMesh m)
        {
            // Keep even the widest strata behind the lower street (z=51.5).
            Bluff(m,-26,72,49,16,5.8f,10,21);
            Bluff(m,-26,78,31,10,11.4f,17);
            Bluff(m,-66,70,17,14,9.8f,114);
            // Retaining walls support corner houses wherever the cliff recedes.
            m.Box(P(-23,2.25f,58),P(84,6.72f,13),"C18A66",0,-.11f);
            m.Box(P(-23,5.65f,58),P(84.4f,.26f,13.4f),"E2BA85",0,-.11f);
            Block(m,-26,7.98f,73,54,6.78f,12,Wall);
            int[] upper={2,3,1,2,3,2}, middle={2,3,2,0,1,3,4,2,3}, quay={2,3,2,0,2,3,1,2};
            // The warehouse projects over the walk, while the inn and the
            // cloth merchant flank the stair in two small, recessed courts.
            float[] frontage={7.22f,8.76f,7.48f,0,7.31f,8.27f,6.24f,8.88f};
            float[] setback={2.53f,1.54f,3.19f,0,1.96f,3.36f,2.35f,1.89f};
            for(int i=0;i<6;i++)
            {
                float x=-48+i*8.73f;
                HarborHouses.Build(m,x,11.4f,73+Cos(i*7.2f)*1.72f,7.49f+.79f*Sin(i),8,upper[i],5+i);
                Cypress(m,x+4.1f,11.1f,68,7+i%3*2);
            }
            for(int i=0;i<9;i++)
            {
                float x=-60+i*9.25f;
                if (i!=3) HarborHouses.Build(m,x,5.8f,58.32f+1.92f*Sin(i*2.84f),8.1f+.88f*Cos(i*1.56f),7.5f,middle[i],13+i);
                if(i!=3 && i!=4)Cypress(m,x-3.85f,5.65f,52+i%3,6+i%4*1.64f);
            }
            HarborClock.Build(m);
            m.Box(P(-24,.24f,46),P(73,3.62f,16),"BB8861",0,-.11f);
            Block(m,-24,1.84f,46,73.4f,.48f,16.56f,Milk);
            Block(m,-24,.04f,37.88f,73,.55f,.32f,"765260");
            for(int i=0;i<8;i++)
            {
                float x=-55+i*8.9f;
                if(i==3)
                {
                    for(int j=0;j<15;j++)
                        m.Box(P(x,2.02f+.247f*j,41+j*.70f),P(5.95f,.36f,.75f),"E0BD91",0,-.11f);
                    for(int side=-1;side<=1;side+=2)
                    {
                        for(int j=0;j<5;j++)
                            Block(m,x+3*side,2.3f+.741f*j,41.7f+j*2.1f,.53f,1.11f,2.1f,"CD9864");
                        Vine(m,P(x+3*side,3.1f,40.6f),1.14f,.95f,i+side);
                        Vine(m,P(x+3*side,5.57f,48.9f),1.71f,1.32f,i+side+3);
                        Cypress(m,x+side*3.27f,5.75f,52.2f,side>0?6.4f:8.12f);
                        var post=P(x+side*2.79f,3.01f,40.67f);
                        m.Rod(post,post+Vector3.up*1.26f,.066f,Ink,6);
                        m.Rod(post+Vector3.up*1.24f,post+Vector3.up*1.71f,.191f,"FFCB7A",6,.266f,-1.5f);
                        m.Rod(post+Vector3.up*1.71f,post+Vector3.up*2.01f,.327f,Slate,6,.041f,-.13f);
                    }
                    continue;
                }
                HarborHouses.Build(m,x,2.08f,43.74f+setback[i],frontage[i],7,quay[i],i,i==0 || i==2 || i==6);
                if(i==1 || i==4 || i==6) Pine(m,x+4.28f,2.1f,40.74f,5.43f+.72f*Cos(i));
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
            HarborHouses.Build(m,39,11.5f,49,8.4f,6.6f,1,1);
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
