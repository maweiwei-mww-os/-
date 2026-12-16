using System;
using UnityEngine;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector3;
using Q=UnityEngine.Quaternion;

namespace ShaderLabCourse.Showcase.TradeWind
{
    // Printed in successive poses like animation cels. Each bird, including its
    // flexing tail and both wings, is a single draw shared by the two passes.
    internal sealed class SunSwifts
    {
        const int Poses=32,Count=7;
        const int Plumage=22,Flash=1;
        const int Ink=0x261635,Red=0xDC2926,Flame=0xFF5F17,Gold=0xFFB929,Ivory=0xFFF0B9;
        const float Tau=2*PI;
        static readonly V Y=V.up,Z=V.forward;
        readonly Mesh[] beat=new Mesh[Poses];

        public SunSwifts(Func<Mesh,Mesh> own)
        {
            for(int i=0;i<Poses;i++)
            {
                float phase=Tau*i/Poses;
                var m=new SunTailor();
                Body(m);
                for(int side=-1;side<=1;side+=2)
                {
                    Wing(m,side,phase);
                    Fork(m,side,phase);
                }
                beat[i]=own(m.Bake("ember swift / "+i));
            }
        }

        static void Body(SunTailor m)
        {
            // Teardrop mantle, creamy breast, black cap and a short triangular bill.
            m.Patch(0x62143A,Plumage,12,11,(u,v)=>
            {
                float r=.016f+.146f*Pow(Max(0,Sin(v*PI)),.72f)*(.69f+.51f*v);
                return new V(r*Sin(Tau*u),r*Cos(Tau*u)+.034f*v,.78f*v-.421f);
            },true,Flame);
            m.Oval(new V(0,-.052f,.091f),new V(.125f,.101f,.236f),Ivory,Plumage,9);
            m.Oval(new V(0,.068f,.315f),new V(.132f,.129f,.173f),Ink,Plumage,10);
            m.Link(new V(0,.05f,.428f),new V(0,.034f,.588f),.065f,Gold,Plumage,.002f,5);
            for(int s=-1;s<=1;s+=2)
            {
                m.Oval(new V(.117f*s,.079f,.365f),new V(.016f,.023f,.028f),Ivory,Flash,6);
                m.Thread(Gold,Plumage,7,.027f,t=>new V(s*(.12f-.082f*t),
                    .116f+.026f*Sin(t*PI),.33f-.32f*t),.004f,4);
            }
        }

        // The wrist lags the shoulder on the upstroke. Integrating the arc past
        // the wrist keeps the span constant while the long primaries bend.
        static void Wing(SunTailor m,int side,float phase)
        {
            float elevation=.13f+.59f*Sin(phase);
            float curl=-.07f+.54f*Sin(phase-1.19f);
            float twist=.17f*Cos(phase);
            const float wrist=.39f;
            V Edge(float s,float w)
            {
                float first=Min(wrist,s),last=Max(0,s-wrist);
                float a=last*curl/(1-wrist);
                float arc=last*(1-a*a/24);
                float reach=first*Cos(elevation)+arc*Cos(elevation+a*.5f);
                float height=first*Sin(elevation)+arc*Sin(elevation+a*.5f);
                float lead=.231f+.231f*Sin(s*PI)-.793f*s*s;
                float notch=.061f*SmoothStep(0,1,(s-.23f)*4)*Max(0,Sin(10*PI*s));
                float chord=.016f+(.59f+.48f*s-notch)*Pow(1-s,.714f);
                float camber=chord*(.106f*Sin(w*PI)+(.5f-w)*twist);
                return new V(side*(.051f+1.17f*reach),.048f+1.17f*height+camber,lead-w*chord);
            }
            // Bands share their seam vertices spatially, including the underside.
            void Band(Func<float,float> start,Func<float,float> end,int pigment,int tip,int tag)
                =>m.Patch(pigment,tag,20,2,(u,v)=>Edge(u,Lerp(start(u),end(u),v)),
                    false,tip,(u,v)=>u);
            float Rim(float s)=>.061f+.046f*Sin(s*PI);
            float Mark(float s)=>.49f+.17f*Sin(s*PI*1.45f);
            float Tip(float s)=>Mark(s)+.101f;
            float Hem(float s)=>.91f+.038f*Cos(6*PI*s);
            Band(s=>0,Rim,Gold,Ivory,Flash);
            Band(Rim,Mark,Red,Gold,Plumage);
            Band(Mark,Tip,Ivory,Gold,Plumage);
            Band(Tip,Hem,Ink,Red,Plumage);
            Band(Hem,s=>1,Red,Flame,Plumage);
        }

        // Narrow outer streamers diverge beyond a shallow fan. The empty V is
        // part of the silhouette, not a marking painted on a solid tail.
        static void Fork(SunTailor m,int side,float phase)
        {
            for(int j=0;j<3;j++)
            {
                float length=j==2?.84f:.34f+j*.123f;
                float fan=j==2?.384f:.022f+j*.107f;
                V Tail(float u,float v)
                {
                    float width=(.061f+.037f*Sin(v*PI))*(1-.936f*v*v);
                    float x=.024f+j*.029f+fan*v*v+width*(2*u-1);
                    float y=-.014f+.088f*v*Sin(v*2-phase)+.063f*v*v;
                    return new V(side*x,y+.016f*Sin(PI*u),-.239f-length*v);
                }
                m.Patch(Ink,Plumage,4,9,Tail,false,j==2?Flame:Red);
                if(j==2)m.Thread(Ivory,Flash,9,.016f,t=>Tail(.72f,t),.005f,4);
            }
        }

        public void Draw(SunRun r,Action<Mesh,Matrix4x4> append)
        {
            const float curtain=2.34f;
            float slope=(SunRun.Center(r.Z+9)-SunRun.Center(r.Z-3))/12;
            var heading=Q.Euler(0,Atan(slope)*Rad2Deg,0);
            V rider=new V(r.X,r.Y,r.Z);
            var localToCourse=Q.Inverse(heading);
            for(int i=0;i<SunRun.Swifts.Length;i++)
            {
                V nest=SunRun.Swifts[i];
                float age=r.RideSince(i),ahead=nest.z-r.Z;
                bool lifted=age<=r.Time;
                if(lifted?age>=curtain:ahead< -4 || ahead>=118)continue;
                float t=lifted?age:0;
                float part=SmoothStep(0,1,t*4.4f);
                float peel=SmoothStep(0,1,(t-1.18f)/1.16f);
                float scatter=Sin(PI*Min(1,t/.67f));
                float visible=lifted?1-SmoothStep(0,1,(t-1.76f)/.58f):
                    SmoothStep(0,1,(118-ahead)/19)*SmoothStep(0,1,(ahead+4)/4);
                // A newer lift takes the two escort lanes. Release the previous
                // flock early rather than stacking two escorts on the same path.
                if(lifted && age>r.RideAge+.01f)
                {
                    float pass=SmoothStep(0,1,r.RideAge/.63f);
                    peel=Max(peel,pass);
                    visible*=1-pass;
                }
                if(visible<.018f)continue;
                for(int j=0;j<Count;j++)
                {
                    int row=(j+1)/2;
                    int side=((j+i)&1)==0?1:-1;
                    float bias=j*2.392f+i*.81f;
                    float phase=1.87f*r.Time+bias;
                    float wing=r.Time*(16.48f+1.37f*Sin(bias))+bias+.38f*Sin(phase);
                    int pose=RoundToInt(wing*Poses/Tau)&(Poses-1);
                    float bob=.46f*Sin(phase)+.081f*Sin(wing-.84f);
                    V loiter=nest+new V(side*row*1.53f+.49f*Cos(phase*.68f),
                        1.12f-row*.51f+bob,3.79f-1.48f*row+.61f*Sin(phase*.73f));
                    // Birds closest to the lens yield the central corridor even
                    // on a near miss. This also keeps them in front of the camera.
                    float near=1-SmoothStep(0,1,(loiter.z-r.Z-1)/8);
                    near*=1-SmoothStep(0,1,(Abs(loiter.y-r.Y-1.68f)-1)/3);
                    V local=localToCourse*(loiter-rider);
                    local.x=Lerp(local.x,side*Max(3.57f+.24f*row,Abs(local.x)),near);
                    local.z=Max(.32f,local.z);
                    local.y+=near*.53f;
                    float spread=4.02f+row*.94f+scatter*1.33f+peel*(4.9f+row);
                    float height=2.51f+.61f*row+bob+scatter*1.53f+peel*(5.4f+row);
                    float lead=1.6f+row*2.49f+Cos(phase*.71f)+peel*17;
                    V escort=new V(side*spread,height,lead);
                    V position=rider+heading*V.Lerp(local,escort,part);
                    float bank=18*Sin(phase)+side*(scatter*34+peel*24);
                    float yaw=11*Cos(phase*.68f)+side*(29*scatter+18*peel);
                    float pitch=-9-6*Cos(phase)-scatter*17-peel*16;
                    float size=visible*(j==0?1.12f:.78f+.076f*Cos(bias));
                    append(beat[pose],Matrix4x4.TRS(position,heading*Q.Euler(pitch,yaw,bank),V.one*size));
                }
            }
        }
    }
}
