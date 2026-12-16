using System;
using UnityEngine;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector3;

namespace ShaderLabCourse.Showcase.TradeWind
{
    // All geometry is baked once. Only the poses of the moving parts are
    // advanced, so their reflections and shadows follow the same animation.
    internal sealed class LoomGrove
    {
        const string Gold="F6B967",Milk="FFF4BD",Jade="53F6D8",Shell="FC96C3";
        static readonly V X=V.right,Y=V.up,Z=V.forward;
        static V Dial(float a)=>new V(0,Sin(a),Cos(a));
        static V Radial(float a)=>new V(Cos(a),0,Sin(a));
        readonly Mesh arch,crown,halo,orchid,medusa;
        static readonly float[] Azimuth={0,63,6,-18};
        // The river bends sharply. Reserve at least 18 m perpendicular
        // clearance to the spline and 45 m around the central blossom.
        static readonly Vector2[] Beds={
            new Vector2(20,-32),new Vector2(26,31),new Vector2(37,-42),new Vector2(48,25),
            new Vector2(54,-57),new Vector2(71,13),new Vector2(80,-82),new Vector2(89,-3)
        };
        static void Jewel(InkMesh m,V p,float r,string c,float h=1.7f)
        {
            for(int i=0;i<4;i++)
            {
                V a=p+Radial(i*PI/2)*r,b=p+Radial((i+1)*PI/2)*r;
                m.Tri(a,b,p+Y*r*h,c,91);
                m.Tri(b,a,p-Y*r*h,c,90);
            }
        }
        static void Band(InkMesh m,float r,float width,float depth,float start,float arc,string c,float flag)
        {
            int n=CeilToInt(arc*11);
            V q=X*depth;
            for(int i=0;i<n;i++)
            {
                V a=Dial(start+arc*i/n),b=Dial(start+arc*(i+1)/n);
                V p=a*r,s=b*r,l=p+a*width,h=s+b*width;
                m.Quad(p-q,l-q,h-q,s-q,c,flag);
                m.Quad(p+q,l+q,h+q,s+q,c,flag);
                m.Quad(l-q,l+q,h+q,h-q,"A2605B");
                m.Quad(p-q,p+q,s+q,s-q,"173254");
            }
        }
        static void Petal(InkMesh m,V p,V d,float rise,float radius,float width,string dark,string mid,string rim)
        {
            V cross=V.Cross(Y,d),tip=p+d*radius+Y*rise;
            V rib=p+d*radius*.53f+Y*(rise*.32f+width*.49f);
            for(int s=-1;s<=1;s+=2)
            {
                V edge=rib+s*cross*width-Y*(width*.67f);
                m.Tri(p,edge,rib,dark);
                m.Tri(rib,edge,tip,mid,90);
                m.Tri(V.Lerp(rib,edge,.84f),edge,tip,rim,91);
            }
        }
        static Mesh Arch()
        {
            var m=new InkMesh();
            Band(m,13.1f,.93f,.55f,-.21f,PI+.42f,"204465",0);
            Band(m,13.1f,.17f,.62f,-.21f,PI+.42f,Gold,90);
            Band(m,13.8f,.25f,.64f,-.21f,PI+.42f,Milk,90);
            Band(m,12.69f,.095f,.11f,-.26f,PI+.52f,Jade,91);
            Band(m,15.2f,.13f,.12f,.15f,PI-.30f,Gold,90);
            for(int i=0;i<=36;i++)
            {
                float a=PI*i/36;
                V d=Dial(a),f=Dial(a+PI*.5f),root=d*14;
                float h=i%6==0?3.9f:i%3==0?2.14f:.84f;
                V center=root+d*h*.42f,side=f*Min(.68f,h*.28f);
                for(int j=-1;j<=1;j+=2)
                {
                    V ridge=center+X*j*.49f;
                    m.Tri(root,ridge,center+side,"245876");
                    m.Tri(root,ridge,center-side,"129991",90);
                    m.Tri(center+side,ridge,root+d*h,Gold,90);
                    m.Tri(center-side,ridge,root+d*h,Milk,90);
                }
                if(i%3==0)Jewel(m,root+d*(h+.51f),.23f,Jade);
                if(i%2==1)Jewel(m,13.55f*d,.21f,Jade);
            }
            for(int j=-1;j<=1;j+=2)
            {
                V p=Z*(j*14.2f)-Y*5;
                m.Gem(p+Y*1.7f,new V(1.52f,2.6f,1.25f),"204560");
                for(int i=0;i<7;i++)
                    Petal(m,p,Radial(i*2.4f),3+1.24f*Sin(i*4),1.85f,.68f,"172457","2C9B9C",Gold);
                Jewel(m,p-Y*.48f,.63f,Milk,2.5f);
            }
            return m.Bake("Selenite / tide gate");
        }
        static Mesh Sun(bool outer)
        {
            var m=new InkMesh();
            if(outer)
            {
                Band(m,3.68f,.165f,.125f,0,2*PI,Gold,90);
                for(int i=0;i<16;i++)
                {
                    float a=i*PI/8;
                    V d=Dial(a);
                    m.Tri(d*3.81f-.28f*Dial(a+PI*.5f),d*3.81f+.28f*Dial(a+PI*.5f),d*(i%4==0?5.7f:4.41f),Milk,91);
                    if(i%2==0)Jewel(m,d*3.76f,.36f,Jade);
                }
            }
            else
            {
                Band(m,1.44f,.16f,.12f,0,PI*2,Milk,91);
                Band(m,2.88f,.14f,.13f,-.72f,PI*1.65f,Jade,91);
                Jewel(m,V.zero,1.17f,Milk,1.13f);
                for(int i=0;i<7;i++)
                {
                    float a=i*PI*2/7;
                    m.Tri(Dial(a-.34f)*1.56f,Dial(a+.34f)*1.56f,Dial(a+.15f)*2.76f,Gold,90);
                }
            }
            return m.Bake(outer?"Selenite / epicycle":"Selenite / sunstone");
        }
        static Mesh Garden(bool large)
        {
            var m=new InkMesh();
            if(large)
            {
                m.Gem(V.zero,new V(2.6f,1.65f,2.6f),"2C2855",11);
                for(int i=0;i<21;i++)
                {
                    bool high=i>=12;
                    Petal(m,V.zero,Radial(i*2.4f),high?6+2*Sin(i):1.3f+1.7f*Sin(i*4),
                        high?4.7f:8+.74f*Cos(i*6),high?1.41f:1.94f,high?"502263":"143161",
                        high?"A0439F":"117888",high?Shell:Jade);
                }
                Jewel(m,Y*4.1f,1.61f,Milk,2.34f);
            }
            else
            {
                for(int i=0;i<14;i++)
                {
                    V a=Radial(i*PI/7),b=Radial((i+1)*PI/7);
                    V p=a*1.6f+Y*.74f,q=b*1.6f+Y*.74f;
                    m.Tri(p,q,Y*1.52f,i%2==0?"F8B6CF":"87F1ED",90);
                    m.Quad(p,q,b*1.87f,a*1.87f,i%2==0?"725BC9":"4973B8",90);
                    m.Tri(a*1.87f,b*1.87f,(a+b)*.77f-Y*.41f,Jade,91);
                }
                Jewel(m,-Y*.25f,.78f,Shell,1.05f);
            }
            int count=large?19:7;
            for(int i=0;i<count;i++)
            {
                float a=i*PI*2/count;
                float drop=(large?14:4.3f)*(.76f+.24f*Sin(i*3.8f));
                V d=Radial(a),side=V.Cross(d,Y);
                V root=d*(large?3.55f:1.24f);
                V prev=root;
                for(int j=1;j<=8;j++)
                {
                    float u=j*.125f;
                    V pt=root+drop*u*(side*.084f*Sin(i+7*u)-Y-.16f*d);
                    V w=(large?.073f:.041f)*side;
                    m.Quad(prev-w,prev+w,pt+w,pt-w,i%3==1?"BA81DF":"46B7CD",90);
                    if(j==8 || (large && j%3==0)) Jewel(m,pt,large?.156f:.087f,i%3==0?Shell:Jade);
                    prev=pt;
                }
            }
            return m.Bake(large?"Sky orchid / chandelier":"Jelly / rose comb");
        }
        public LoomGrove(Func<Mesh,Mesh> own)
        {
            arch=own(Arch());crown=own(Sun(false));halo=own(Sun(true));
            orchid=own(Garden(true));medusa=own(Garden(false));
        }
        public void Draw(float t,float light,float endTime,Vector2 gate,int destination,Action<Mesh,Matrix4x4> append)
        {
            if(destination>=0)
            {
                // As the stern clears the sill the arch climbs overhead.
                float lift=SmoothStep(0,1,InverseLerp(.18f,1,light));
                V p=new V(gate.x,6.84f+.37f*Sin(1.47f*t)+42*lift,gate.y);
                var yaw=Quaternion.Euler(0,Azimuth[destination]+44*lift,0);
                append(arch,Matrix4x4.TRS(p,yaw,V.one));
                V hub=p+Y*16.13f;
                append(halo,Matrix4x4.TRS(hub,yaw*Quaternion.Euler(9*t,17,0),V.one));
                append(crown,Matrix4x4.TRS(hub,yaw*Quaternion.Euler(-21*t,0,0),V.one));
            }
            if(light<.001f)return;
            for(int i=0;i<Beds.Length;i++)
            {
                float side=i%2==0?-1:1,x=Beds[i].x,z=Beds[i].y;
                float u=SmoothStep(0,1,Clamp01(light*1.45f-.052f*i));
                if(u<.001f)continue;
                float phase=t*.77f+i*3.75f;
                float scale=(.95f+.34f*Cos(i*2.89f))*u;
                V p=new V(x,u*(18+4*Sin(i*1.7f)+1.27f*Sin(phase)),z);
                append(orchid,Matrix4x4.TRS(p,Quaternion.Euler(5*Sin(phase),i*111+t*3,4*Cos(phase)),V.one*scale));
                for(int j=0;j<2;j++)
                {
                    float v=phase*1.3f+j*3.43f;
                    float pulse=Sin(v*2);
                    float release=SmoothStep(0,1,Clamp01((endTime-i*.19f)/4));
                    V q=new V(x+4*Cos(v*.44f),u*(6+5*j+1.65f*Sin(v)+release*(9+3*j)),z-side*(5+2*Cos(v)));
                    V size=new V(1-.1f*pulse,1+.21f*pulse,1-.1f*pulse)*u*(.75f+.26f*Sin(i+j*7));
                    append(medusa,Matrix4x4.TRS(q,Quaternion.Euler(12*Cos(v),v*15,9*Sin(v)),size));
                }
            }
        }
    }
}
