using System;
using UnityEngine;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector3;
using Q=UnityEngine.Quaternion;
using M=UnityEngine.Matrix4x4;

namespace ShaderLabCourse.Showcase.TradeWind
{
    // Pale-backed sun falcon. The wrist leads the primaries on the recovery stroke.
    internal sealed class SunFalcon
    {
        const string Night="101940",Blue="17498A",Teal="058C9E",Ice="56FFED",
            Dawn="FFF2C0",Gold="FFCD48",Orange="FF7B25";
        static readonly V X=V.right,Y=V.up,Z=V.forward;
        static readonly V Wrist=new V(1.55f,.15f,.32f);
        readonly Mesh body,arm,hand,streamer,fan;

        public SunFalcon(Func<Mesh,Mesh> own)
        {
            Mesh Build(string name,Action<InkMesh> paint)
            {
                var b=new InkMesh();
                paint(b);
                return own(b.Bake("Solar falcon / "+name));
            }
            body=Build("Mantle",Body);
            arm=Build("Secondaries",Arm);
            hand=Build("Primaries",Hand);
            streamer=Build("Train",Train);
            fan=Build("Eye",Tip);
        }

        // Two arched vanes around a raised quill. The bright trailing stripe bends
        // slightly nearer the tip on its leading side for a chevron in silhouette.
        static void Feather(InkMesh m,V root,V tip,V width,string baseInk,string shaft,string flame)
        {
            V mid=V.Lerp(root,tip,.48f)+.071f*Y;
            V ridge=mid+.085f*Y;
            for(int s=-1;s<=1;s+=2)
            {
                V p=mid+s*width;
                V a=V.Lerp(p,tip,.44f+s*.115f),b=V.Lerp(ridge,tip,.23f);
                V c=V.Lerp(p,tip,.68f+s*.086f),d=V.Lerp(ridge,tip,.54f);
                m.Tri(root,p,ridge,s<0?shaft:baseInk);
                m.Quad(p,a,b,ridge,baseInk);
                m.Quad(a,c,d,b,s>0?Night:Blue);
                m.Tri(c,d,tip,flame,1);
            }
            m.Rod(ridge,V.Lerp(tip,ridge,.04f),.014f,shaft,4,.004f);
        }

        static void Body(InkMesh m)
        {
            m.Gem(V.zero,new V(.482f,.419f,1.066f),Night,12);
            m.Gem(new V(0,-.079f,.266f),new V(.436f,.364f,.824f),Dawn,10);
            m.Gem(new V(0,.178f,.611f),new V(.425f,.368f,.544f),Gold,10);
            m.Gem(new V(0,.263f,.842f),new V(.339f,.347f,.502f),Dawn,11);
            m.Gem(new V(0,.249f,1.008f),new V(.359f,.174f,.337f),Night,9);
            m.Rod(new V(0,.202f,1.229f),new V(0,.122f,1.56f),.164f,Gold,7,.047f);
            m.Rod(new V(0,.133f,1.536f),new V(0,-.005f,1.541f),.063f,Orange,6,.003f);
            for(int s=-1;s<=1;s+=2)
            {
                m.Gem(new V(.299f*s,.264f,1.086f),new V(.054f,.062f,.111f),Ice);
                V crown=new V(.119f*s,.472f,.974f);
                Feather(m,crown,crown+new V(.432f*s,.456f,-.922f),X*.151f,Gold,Dawn,Ice);
                Feather(m,crown,crown+new V(.241f*s,.573f,-.741f),X*.105f,Orange,Gold,Dawn);
                for(int i=0;i<3;i++)
                {
                    V p=new V(.294f*s,.365f,.687f-.323f*i);
                    Feather(m,p,p+new V((.183f-.048f*i)*s,-.066f,-.864f),X*.184f,Teal,Ice,Dawn);
                }
                for(int i=0;i<4;i++)
                {
                    V tip=new V(s*(.184f+.267f*i),-.34f+.07f*i,-2.41f+.251f*i);
                    Feather(m,-.37f*Z,tip,.243f*X,i%2==0?Teal:Blue,Gold,i==0?Gold:Ice);
                }
            }
            // The gold disc and four turquoise rays remain visible in a rear view.
            V o=new V(0,.25f,-.674f);
            m.Rod(o+.406f*Z,o,.333f,Night,12,.294f);
            m.Rod(o,o-.056f*Z,.266f,Orange,12,.231f);
            m.Rod(o-.054f*Z,o-.094f*Z,.232f,Gold,12,.189f);
            m.Rod(o-.092f*Z,o-.102f*Z,.168f,Teal,10);
            o-=.115f*Z;
            for(int s=-1;s<=1;s+=2)
            for(int k=-1;k<=1;k+=2)
                m.Quad(o-Z*.057f,o+X*s*.22f,o+X*s*.057f+Y*k*.073f,o+Y*k*.319f,Ice,1);
        }

        static void Arm(InkMesh m)
        {
            V Leading(float u)=>Wrist*u+Z*(.41f-.18f*u);
            V Trailing(float u)=>Wrist*u-Z*(1.034f+.14f*u)-Y*.308f;
            for(int i=0;i<7;i++)
            {
                float a=i/7f,b=(i+1)/7f;
                V p=Leading(a),q=Leading(b);
                m.Quad(p,q,Trailing(b),Trailing(a),Night);
                m.Rod(p,q,.143f,Gold,7,.132f);
                V tail=Trailing(b)+new V(.179f,-.067f,-.524f+.25f*b);
                Feather(m,p,tail,.222f*X,i%2==1?Blue:Teal,Ice,i%2==1?Gold:Ice);
                Feather(m,p+.115f*Y,V.Lerp(q,tail,.552f)+.11f*Y,.196f*X,Dawn,Gold,Gold);
            }
        }

        static void Hand(InkMesh m)
        {
            // Long, separated tips are staggered behind the wrist, like a raptor braking.
            V last=.236f*Z;
            for(int i=0;i<7;i++)
            {
                float t=i/6f;
                V root=new V(-.11f,-t*.31f,.228f-t*1.45f);
                V end=new V(2.312f-1.983f*t*t,.506f-.919f*t,-.337f-1.778f*t);
                V bend=V.Lerp(root,end,.586f);
                m.Quad(last,bend,root,root+Z*.281f,Night);
                last=bend;
                var width=new V(.141f*t,-.108f,-.229f+.061f*t);
                Feather(m,root,end,width,i%2==0?Teal:Blue,Dawn,i<2?Gold:Ice);
                Feather(m,root+.084f*Y,bend+.096f*Y,width*.89f,Gold,Dawn,Dawn);
            }
        }

        static void Train(InkMesh m)
        {
            for(int s=-1;s<=1;s+=2)
            {
                V a=X*(s*.113f)+.102f*Z;
                V b=X*(s*.113f)-.723f*Z;
                m.Quad(a,b,-.718f*Z+.046f*Y,.108f*Z+.046f*Y,s==1?Ice:Teal,s>0?1:0);
                m.Rod(a,b,.017f,Gold,4);
            }
        }
        static void Tip(InkMesh m)
        {
            Feather(m,Z*.075f,-1.294f*Z+.041f*Y,X*.203f,Gold,Ice,Ice);
            m.Gem(-.543f*Z+.154f*Y,new V(.117f,.072f,.192f),Night);
            m.Gem(-.543f*Z+.205f*Y,new V(.069f,.048f,.116f),Ice);
        }

        public void Draw(float t,V origin,float yaw,float bank,Action<Mesh,M> append)
        {
            float phase=t*5.94f+.322f*Sin(t*2.7f);
            float stroke=SmoothStep(.113f,1,.5f+.5f*Sin(t*1.574f));
            var pose=M.TRS(origin,Q.Euler(-3+3*stroke*Sin(phase),yaw,bank),V.one);
            append(body,pose);
            for(int s=-1;s<=1;s+=2)
            {
                M side=pose*M.Scale(new V(s,1,1));
                float lift=14+3*Sin(phase*.473f)+stroke*Sin(phase)*27-.088f*s*bank;
                float flex=-9+stroke*(26*Sin(phase-1.15f)-12*Cos(phase));
                M inner=side*M.TRS(new V(.173f,.112f,0),Q.Euler(3*Cos(phase),0,lift),V.one);
                append(arm,inner);
                append(hand,inner*M.TRS(Wrist,Q.Euler(stroke*11*Cos(phase),4+stroke*11*Cos(phase),flex),V.one));
                V p=new V(.163f,-.04f,-.733f);
                for(int i=0;i<4;i++)
                {
                    float w=t*4.9f-i*.944f+s*.73f;
                    var rot=Q.Euler(-9+18*Sin(w),-19+11*Cos(w)-s*.26f*bank,s*18*Cos(w));
                    append(i==3?fan:streamer,side*M.TRS(p,rot,V.one));
                    p-=rot*Z*.653f;
                }
            }
        }
    }
}
