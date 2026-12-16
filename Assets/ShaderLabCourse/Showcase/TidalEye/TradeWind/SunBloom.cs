using System;
using UnityEngine;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector3;
using Q=UnityEngine.Quaternion;

namespace ShaderLabCourse.Showcase.TradeWind
{
    // Bell lilies. The distant bud and the individual hinged petals are
    // stamped from the same patches. No mesh writes during the performance.
    internal sealed class SunBloom
    {
        const int Petal=22, Foliage=7;
        const int Outer=6, Inner=5;
        const float Tau=2*PI;
        static readonly V X=V.right,Y=V.up,Z=V.forward;
        static readonly V Cup=new V(.056f,.94f,0);
        readonly Mesh roots,bud,outer,inner,heart;
        readonly Mesh[] pollen=new Mesh[3];
        static V Axis(float angle)=>X*Cos(angle)+Z*Sin(angle);
        static Q Bearing(int j,bool inside)=>Q.AngleAxis((inside?26:0)+j*360f/(inside?Inner:Outer),Y);

        public SunBloom(Func<Mesh,Mesh> own)
        {
            var stalk=new SunTailor();
            Leaves(stalk);
            roots=own(stalk.Bake("bell lily / jade bracts"));
            var sealedBud=new SunTailor();
            Leaves(sealedBud);
            for(int row=0;row<2;row++)
            {
                bool inside=row!=0;
                for(int j=0;j<(inside?Inner:Outer);j++)
                    Blade(sealedBud,inside,Cup,Bearing(j,inside));
            }
            bud=own(sealedBud.Bake("bell lily / sleeping"));
            var a=new SunTailor();
            Blade(a,false,V.zero,Q.identity);
            outer=own(a.Bake("bell lily / vermilion"));
            var b=new SunTailor();
            Blade(b,true,V.zero,Q.identity);
            inner=own(b.Bake("bell lily / honey"));
            var stamens=new SunTailor();
            Filaments(stamens);
            heart=own(stamens.Bake("bell lily / chimes"));
            for(int j=0;j<pollen.Length;j++)pollen[j]=own(Plume(j));
        }

        // A rolled double lip and narrow pinstripes sit on the actual curved
        // surface, so opening the corolla reveals a different ink pattern.
        static void Blade(SunTailor m,bool inside,V origin,Q q)
        {
            float h=inside?1.23f:1.46f;
            int red=inside?0xD1331C:0x971738;
            int rim=inside?0xFFDC64:0xFF752B;
            V Skin(float u,float v)
            {
                float a=2*u-1;
                float arch=Max(0,Sin(PI*v));
                float w=(inside?.252f:.336f)*(.075f+Pow(arch,.67f)*(1.23f-.41f*v));
                float turn=(inside?-.072f:.11f)*arch;
                float x=(inside?.063f:.127f)+(inside?.178f:.318f)*arch;
                x-=a*a*w*.45f+v*v*v*(inside?.039f:.105f);
                x+=.049f*arch*Cos(PI*a)+.018f*Sin(16*v+2*a)*a*a;
                float y=h*v+.057f*a*arch-.026f*a*a*arch+.046f*Sin(5*a)*v*v*v;
                return origin+q*new V(x,y,w*a+turn);
            }
            m.Patch(red,Petal,12,18,Skin,false,rim,
                (u,v)=>Clamp01(.12f+v*.89f+.21f*Cos(PI*(u*2-1))-.08f*Sin(12*v+4*u)));
            for(int j=-1;j<=1;j++)
            {
                int lane=j;
                int color=lane==0?0xFFB342:0xFFD47C;
                m.Thread(color,Petal,16,lane==0?.014f:.008f,
                    t=>Skin(.5f+lane*.497f,t),.0045f,4);
            }
            for(int k=0;k<4;k++)
            {
                float side=k%2==0?1:-1;
                float v0=k<2?.18f:.46f;
                m.Thread(inside?0xFFDF89:0xFF9F47,Petal,7,.007f,
                    t=>Skin(.5f+side*.398f*t,v0+.285f*Sin(1.27f*t)),.0019f,4);
            }
        }

        static void Leaves(SunTailor m)
        {
            V Stem(float t)=>new V(.056f*t-.103f*Sin(t*PI),Lerp(-.28f,Cup.y,t),.058f*Sin(2*t*PI));
            m.Thread(0x15654F,Foliage,12,.156f,Stem,.086f,9);
            m.Oval(Cup-Y*.07f,new V(.274f,.206f,.274f),0x166253,Foliage,13);
            for(int k=0;k<14;k++)
            {
                bool calyx=k>=8;
                V d=Axis(2.4f*k),right=V.Cross(d,Y);
                V basePoint=calyx?Cup-Y*.137f:Stem(.267f+.068f*Sin(k));
                float span=calyx?.54f:.77f+.24f*Sin(3.8f*k);
                float lift=calyx?.59f:.32f+.16f*Cos(2.84f*k);
                float w=calyx?.157f:.207f;
                V Leaf(float u,float v)
                {
                    float x=u*2-1,arching=Max(.01f,Sin(v*PI));
                    float edge=w*Pow(arching,.68f);
                    float rise=lift*v+(calyx?.097f:.31f)*arching-.43f*x*x*edge;
                    return basePoint+d*(span*(.78f*v+.22f*arching))+
                        Y*rise+right*(x*edge+.072f*Sin(v*3+k)*arching);
                }
                m.Patch(0x093F44,Foliage,6,10,Leaf,false,calyx?0x60D185:0x24A881);
                m.Thread(0x9ED35B,Foliage,9,.013f,t=>Leaf(.5f,t),.002f,4);
            }
        }

        static void Filaments(SunTailor m)
        {
            m.Oval(Y*.16f,new V(.31f,.24f,.31f),0xAB3322,Petal,14);
            for(int k=0;k<13;k++)
            {
                V d=Axis(2.4f*k);
                V tangent=V.Cross(Y,d);
                float height=.68f+.22f*Sin(k*1.84f);
                float reach=.34f+.19f*Sin(k*2.57f);
                V Curl(float t)=>d*(.091f+reach*t*t)+Y*(.164f+height*t+.116f*Sin(t*PI))
                    +tangent*(.117f*Sin(4*t+k)*t);
                m.Thread(0xFFC153,Petal,11,.018f,Curl,.008f);
                m.Oval(Curl(1),new V(.037f,.064f,.037f),0xFFE286,k%4==1?1:Petal,7);
            }
            m.Thread(0xFF9D2C,Petal,12,.058f,t=>Y*(.29f+.84f*t)+X*.058f*Sin(t*PI),.03f);
            m.Oval(Y*1.13f,new V(.105f,.15f,.105f),0xFFCF52,1);
        }

        static Mesh Plume(int seed)
        {
            var m=new SunTailor();
            for(int j=0;j<14;j++)
            {
                float angle=2.4f*j+seed, reach=.68f+.31f*Sin(7*angle);
                V d=Axis(angle),side=V.Cross(d,Y);
                V p=d*reach+Y*(.61f*Sin(angle*7.61f));
                V tangent=Y*.22f+d*(.17f*Cos(3*angle));
                if(j%3==0)
                    m.Oval(p,new V(.016f,.028f,.016f),0xFFBC41,1,5);
                else
                    m.Patch(0xE66B14,Petal,3,5,(u,v)=>
                        p+tangent*v+Sin(PI*v)*(.06f*d+.046f*(u*2-1)*side),false,0xFFF7AE);
            }
            return m.Bake("bell lily / wind seeds "+seed);
        }

        public void Draw(SunRun r,Action<Mesh,Matrix4x4> append)
        {
            float t=r.Time;
            for(int i=0;i<SunRun.Blooms.Length;i++)
            {
                V root=SunRun.Blooms[i];
                float z=root.z-r.Z;
                if(z< -25 || z>124)continue;
                float phase=t*1.97f+root.x+root.z*.18f;
                float open=Clamp01(r.BloomOpen(i)),age=r.BloomAge(i);
                bool near=r.SelectedBloom(i);
                float impulse=age>=1.6f?0:Exp(-3.8f*age)*Sin(age*16);
                var basePose=Q.Euler(1.6f*Sin(phase*.71f),i*109,2.75f*Sin(phase)+impulse*8);
                var frame=Matrix4x4.TRS(root,basePose,V.one);
                if(open<.002f && !near && age>2.2f)
                {
                    append(bud,frame);
                    continue;
                }
                append(roots,frame);
                V origin=frame.MultiplyPoint3x4(Cup);
                for(int k=0;k<2;k++)
                {
                    bool inside=k!=0;
                    int n=inside?Inner:Outer;
                    float f=inside?SmoothStep(0,1,(open-.17f)/.83f):SmoothStep(0,1,open*1.18f);
                    for(int j=0;j<n;j++)
                    {
                        float wave=Sin(2*phase+j*2.4f);
                        float angle=f*((inside?51:78)+4*wave)+impulse*11;
                        if(near)angle+=2.6f*(1+wave);
                        Q hinge=Bearing(j,inside)*Q.AngleAxis(-angle,Z);
                        append(inside?inner:outer,Matrix4x4.TRS(origin,basePose*hinge,V.one));
                    }
                }
                if(open>.035f)
                {
                    float spread=.1f+.91f*open;
                    var sway=Q.Euler(4*Cos(phase),9*Sin(phase),5*Sin(phase*.9f));
                    append(heart,Matrix4x4.TRS(origin,basePose*sway,
                        new V(spread,.43f+.66f*open+impulse*.18f,spread)));
                }
                if(age>=2.2f)continue;
                for(int k=0;k<pollen.Length;k++)
                {
                    float u=(age-k*.116f)/(1.54f+.18f*k);
                    if(u<=0 || u>=1)continue;
                    float spread=(.27f+2.26f*u)*(1-SmoothStep(0,1,(u-.78f)/.22f));
                    if(spread<.008f)continue;
                    V center=origin+Y*(.48f+u*(10.6f-9.97f*u))+(X*.73f+Z*.28f)*u;
                    Q spin=Q.Euler(u*26,k*127+u*(k==1?-136:111),13*Cos(phase+k));
                    append(pollen[k],Matrix4x4.TRS(center,spin,new V(spread,.84f*spread,spread)));
                }
            }
        }
    }
}
