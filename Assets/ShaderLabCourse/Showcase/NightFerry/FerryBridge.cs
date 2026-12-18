using UnityEngine;
using static UnityEngine.Mathf;
using V = UnityEngine.Vector3;

namespace NightFerry
{
    internal static class FerryBridge
    {
        static float Deck(float z)=>.65f*Sin(PI*Clamp01((z-5)/7));
        static float Width(float z)=>z<5||z>12?2.54f:1.75f+.58f*Pow(Abs(z-8.5f)/3.5f,3);
        static V P(float x,float y,float z)=>new V(x,Deck(z)+y,z);
        static void Beam(InkMesh m,V a,V b,float width,float height,int color)
        {
            m.Box((a+b)*.5f,new V(width,height,(b-a).magnitude+.016f),Quaternion.LookRotation(b-a),color);
        }
        // Split each course at the centre joints, with small clipped, chamfered corners.
        public static void Build(InkMesh wet,InkMesh stone)
        {
            var rng=new System.Random(437);
            float F(float min,float max)=>Lerp(min,max,(float)rng.NextDouble());
            int[] tones={0x556374,0x405569,0x4d6378,0x485763,0x475c6b,0x667888,0x475665,0x485d69};
            wet.Box(new V(0,-.235f,-3.5f),new V(5.1f,.42f,17),0x212e3f);
            wet.Box(new V(0,-.235f,24),new V(5.1f,.42f,24),0x212e3f);
            for(float z=-12;z<36;){
                bool bridge=z>=5&&z<12;
                float end=bridge?Min(z+.5f,12):Min(z+F(.37f,.73f),z<5?5:36);
                int n=bridge?4:rng.Next(4,8);
                float left=-1;
                for(int i=1;i<=n;i++){
                    float right=i==n?1:-1+2f*(i+F(-.23f,.23f))/n;
                    int c=tones[rng.Next(tones.Length)];
                    float h=F(-.006f,.002f),dz=F(.022f,.062f),dx=F(.017f,.066f);
                    V A(float u,float v)=>P(Lerp(left,right,u)*Width(Lerp(z,end,v)),h,Lerp(z,end,v));
                    V[] edge={A(dx,0),A(1-dx,0),A(1,dz),A(1,1-dz),A(1-dx,1),A(dx,1),A(0,1-dz),A(0,dz)};
                    V center=A(.5f,.5f);
                    for(int j=0;j<8;j++){
                        V a=edge[j],b=edge[(j+1)%8];
                        V s=V.Lerp(a,center,.028f),t=V.Lerp(b,center,.028f);
                        wet.Tri(s,t,center,c);
                        wet.Quad(s,t,b-V.up*.016f,a-V.up*.016f,0x434e58);
                        wet.Quad(a-V.up*.016f,b-V.up*.016f,b-V.up*.18f,a-V.up*.18f,0x1e2b37);
                    }
                    left=right;
                }
                z=end;
            }
            foreach(int sign in new[]{-1,1}){
                V Side(float z,float h)=>P((Width(z)-.12f)*sign,h,z);
                for(float z=5;z<12;z+=.5f){
                    Beam(stone,Side(z,-.18f),Side(z+.5f,-.18f),.35f,.48f,0x3e4c57);
                    Beam(stone,Side(z,.105f),Side(z+.5f,.105f),.32f,.11f,0x899495);
                    Beam(stone,Side(z,.74f),Side(z+.5f,.74f),.14f,.105f,0x693726);
                    Beam(stone,Side(z,.67f),Side(z+.5f,.67f),.095f,.04f,0xaf7946);
                    Beam(stone,Side(z,.32f),Side(z+.5f,.32f),.1f,.075f,0x532c24);
                    for(int i=0;i<2;i++){
                        float n=z+i*.25f;
                        stone.Box(Side(n,.49f),new V(.057f,.36f,.059f),0x653323);
                    }
                }
                for(int j=0;j<=6;j++){
                    float z=5+j*7/6f;
                    stone.Box(Side(z,.47f),new V(.205f,.94f,.205f),0x693728);
                    stone.Box(Side(z,.22f),new V(.26f,.26f,.26f),0x59626c);
                    stone.Box(Side(z,.9f),new V(.24f,.09f,.24f),0xb58450);
                    stone.Tube(Side(z,.93f),Side(z,1.04f),.112f,.07f,8,0x374855);
                    stone.Ball(Side(z,1.055f),V.one*.076f,8,4,0xc7974f);
                }
                for(float z=-10;z<5;z+=.75f)
                    Beam(stone,Side(z,.052f),Side(z+.75f,.052f),.24f,F(.12f,.18f),tones[rng.Next(8)]);
                foreach(float z in new[]{4.64f,12.32f}){
                    V o=P(sign*2.18f,0,z);
                    void Box(float y,float d,float h,int c,float e=0)=>stone.Box(o+V.up*y,new V(d,h,d),c,e);
                    Box(.14f,.56f,.28f,0x46525b); Box(.32f,.48f,.12f,0x828885);
                    Box(.56f,.295f,.45f,0x53626c); Box(.79f,.46f,.1f,0x89918a);
                    Box(.88f,.58f,.1f,0x425057);
                    bool dim=sign<0&&z<6;
                    // One wick is going out. Soot at the vent, a brass ring over each pane.
                    for(int i=0;i<10;i++){
                        float t=i/9f;
                        int rice=dim?0xb57438:t<.2f?0xe46b26:t<.58f?0xffab56:t<.83f?0xf99038:0xc05f26;
                        Box(.95f+i*.04f,.365f,.0401f,rice,(dim?.54f:1.22f)*(1-.31f*t));
                    }
                    for(int i=-1;i<=1;i+=2)for(int k=-1;k<=1;k+=2)
                        stone.Box(o+new V(i*.19f,1.13f,k*.19f),new V(.036f,.43f,.036f),0x42261d);
                    for(int i=0;i<4;i++){
                        Quaternion q=Quaternion.Euler(0,90*i,0);
                        V Pane(float u,float h)=>o+q*new V(u,h,-.189f);
                        void Bar(V a,V b)=>stone.Tube(a,b,.008f,.008f,5,0x392621);
                        foreach(float h in new[]{.981f,1.282f})Bar(Pane(-.18f,h),Pane(.18f,h));
                        V Ring(float a)=>Pane(.102f*Cos(a),1.13f+.102f*Sin(a));
                        for(int j=0;j<16;j++)Bar(Ring(j*PI/8),Ring((j+1)*PI/8));
                        Bar(Pane(0,.97f),Pane(0,1.03f));Bar(Pane(0,1.23f),Pane(0,1.29f));
                        for(int j=-1;j<=1;j+=2)Bar(Pane(j*.129f,.974f),Pane(j*.129f,1.293f));
                    }
                    Box(1.318f,.464f,.051f,0x50311e);
                    Box(1.35f,.628f,.048f,0x675744);
                    V Peak(float y)=>o+V.up*y;
                    for(int j=0;j<4;j++){
                        float t=j*.25f;
                        float Y(float v)=>1.375f+.212f*v*(.4f+.6f*v);
                        stone.Tube(Peak(Y(t)),Peak(Y(t+.25f)),.433f-.33f*t,.433f-.33f*(t+.25f),8,j==0?0x485361:0x303c48);
                    }
                    stone.Tube(Peak(1.576f),Peak(1.604f),.138f,.106f,8,0x717165);
                    stone.Ball(Peak(1.653f),new V(.067f,.081f,.067f),12,7,0x867452);
                    stone.Tube(Peak(1.72f),Peak(1.774f),.042f,.006f,8,0x958361);
                    stone.Light(Peak(1.1f),3.7f,0xff8939,dim?.38f:1.48f);
                }
            }

            // Leaf litter collects near the kerbs. The shader lifts the tips on the wavefront.
            int[] leaves={0xdb3c19,0xb32c18,0xed602b,0xcb701d,0x9d2217};
            for(int j=0;j<490;j++){
                float z=F(-6,13),x=Sign(F(-1,1))*(Width(z)-.24f)*(1-Pow(F(0,1),2.6f));
                float a=F(0,PI*2),r=F(.027f,.091f);
                V p=P(x,.013f,z);
                for(int k=-2;k<=2;k++){
                    float b=a+k*.65f;
                    V side=new V(.22f*r*Cos(b),0,-.22f*r*Sin(b)),tip=new V(Sin(b),.105f,Cos(b))*(r*(1-Abs(k)*.18f));
                    stone.Tri(p-side,p+tip,p+side,leaves[j%5],.17f,-1);
                }
            }
        }
    }
}
