using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
using V = UnityEngine.Vector3;

namespace ShaderLabCourse.Showcase.TradeWind
{
    // The star whale is a small articulated model. All of its meshes belong to
    // the room and are reused by the sun, reflection and pigment passes.
    internal sealed class TideCetacean
    {
        const string Deep="2C2961", Blue="3253A3", Iris="595BD5", Teal="2ECADC";
        const string Pearl="FFF0CB", Brass="E78425", Gold="FFD350", Light="FFF398";
        static readonly V X=V.right,Y=V.up,Z=V.forward;
        static readonly V Hip=new V(-2.46f,.22f,0), Joint=new V(-1.46f,.12f,0);
        static readonly V Right=new V(.83867f,0,.54464f), Far=new V(-.54464f,0,.83867f);
        static readonly Vector4 Lustre=new Vector4(0,.49f,0,0);
        readonly Mesh body, nearFin, farFin, peduncle, flukes, star;

        public TideCetacean(System.Func<Mesh,Mesh> own)
        {
            body=own(Whale());
            nearFin=own(Pectoral(1));
            farFin=own(Pectoral(-1));
            peduncle=own(Tail());
            flukes=own(Flukes());
            var m=new InkMesh();
            for(int s=-1;s<=1;s+=2)
            {
                m.Rod(V.zero,Y*s,.235f,Light,5,.006f);
                m.Rod(V.zero,X*(s*.71f),.214f,Gold,5,.006f);
                m.Rod(V.zero,Z*(s*.52f),.203f,Pearl,5,.006f);
            }
            star=own(m.Bake("Cetacea / nova"));
        }

        static Mesh Whale()
        {
            var m=new InkMesh();
            // Longitudinal stations from the tail stock to the rounded rostrum.
            float[] x={-2.61f,-2.12f,-1.47f,-.73f,.09f,.91f,1.7f,2.42f,3.11f,3.65f,4.08f,4.28f};
            float[] h={.24f,.21f,.15f,.11f,.07f,.09f,.13f,.14f,.09f,.014f,-.065f,-.085f};
            float[] radius={.38f,.61f,.89f,1.18f,1.42f,1.57f,1.62f,1.51f,1.29f,.99f,.56f,.082f};
            V Skin(int i,float a,int side,float offset=0)
            {
                float r=radius[i]+offset;
                return new V(x[i],h[i]+r*Sin(a),side*r*1.09f*Cos(a));
            }
            const int rings=12;
            for(int s=-1;s<=1;s+=2)
            {
                for(int i=0;i<x.Length-1;i++)
                for(int j=0;j<rings;j++)
                {
                    float a=PI*(j/(float)rings-.5f),b=a+PI/rings;
                    int jaw=i>7?6:5;
                    string c=j<jaw ? (j%2==0?"ADBCEA":Pearl) :
                        j==jaw?Deep:j<8?Blue:j<10?Iris:Teal;
                    m.Quad(Skin(i,a,s),Skin(i+1,a,s),Skin(i+1,b,s),Skin(i,b,s),c);
                    if(j==jaw) m.Rod(Skin(i,a,s,.015f),Skin(i+1,a,s,.015f),.038f,Deep,5);
                }
                // Gold setting and bright pinpoint in each eye, just behind the jaw hinge.
                V eye=Skin(7,.02f,s);
                m.Gem(eye,new V(.31f,.262f,.13f),Gold,9);
                m.Gem(eye+Z*(s*.087f),new V(.248f,.217f,.115f),"111135",9);
                m.Gem(eye+.071f*(X+Y)+Z*(s*.195f),V.one*.078f,Pearl);
                float[] constellation={.39f,.74f,.35f,.48f,.92f,.55f,.81f,.47f,.69f,.47f};
                V previous=V.zero;
                for(int i=0;i<constellation.Length;i++)
                {
                    float angle=constellation[i];
                    V p=Skin(i,angle,s,.058f);
                    if(i>0) m.Rod(previous,p,.032f,Gold,5);
                    m.Gem(p,V.one*(i%3==1?.16f:.088f),Light,7);
                    if(i==4 || i==7)
                    {
                        V tangent=(Y*Cos(angle)-s*Z*Sin(angle)).normalized;
                        for(int j=-1;j<=1;j+=2)
                        {
                            m.Rod(p,p+tangent*(j*.404f),.129f,Light,5,0);
                            m.Rod(p,p+X*(j*.323f),.119f,Gold,5,0);
                        }
                    }
                    previous=p;
                }
                for(int i=2;i<7;i++)
                    m.Gem(Skin(i,.104f+.05f*Sin(i*2.45f),s,.021f),V.one*.058f,Teal,5);
                V root=new V(-.68f,1.13f,.215f*s), crest=new V(-1.78f,1.99f,0);
                m.Tri(root,crest,new V(.09f,1.38f,0),Teal);
                m.Tri(root,crest,new V(-1.36f,.91f,0),Blue);
            }
            m.Rod(new V(.09f,1.38f,0),new V(-1.78f,1.99f,0),.073f,Gold,5,.022f);
            m.Gem(new V(4.25f,-.085f,0),V.one*.11f,Deep);
            return m.Bake("Cetacea / gilded star chart");
        }

        static Mesh Pectoral(int side)
        {
            var m=new InkMesh();
            // Long, down-swept pectorals with a pale, scalloped leading edge.
            V Spine(float f) => new V(-2.49f*f*f-.46f*f,-1.19f*f-.66f*Sin(f*PI),side*2.47f*f);
            V Wing(float f,int edge) => Spine(f)+X*(edge*(.39f+f*.63f)*Sqrt(1-f));
            for(int i=0;i<9;i++)
            {
                float a=i/9f,b=(i+1)/9f;
                V l=Wing(a,1),r=Wing(b,1);
                if(i==8) m.Tri(l,r,Wing(a,-1),Teal);
                else m.Quad(l,r,Wing(b,-1),Wing(a,-1),i<4?Iris:Teal);
                m.Quad(l,r,Spine(b)+Y*.16f,Spine(a)+Y*.16f,Pearl);
                m.Quad(Wing(a,-1),Wing(b,-1),Spine(b)+Y*.16f,Spine(a)+Y*.16f,i>5?Gold:Blue);
                m.Gem(l,V.one*(.119f-.044f*a),Light,5);
            }
            return m.Bake("Cetacea / pectoral");
        }

        static Mesh Tail()
        {
            var m=new InkMesh();
            m.Gem(V.zero,V.one*.45f,Blue,10);
            m.Rod(V.zero,Joint,.451f,Blue,12,.244f);
            m.Rod(Joint*.57f,Joint*.665f,.36f,Gold,12,.337f);
            m.Gem(Joint,V.one*.265f,Teal);
            return m.Bake("Cetacea / swimming joint");
        }

        static Mesh Flukes()
        {
            var m=new InkMesh();
            for(int s=-1;s<=1;s+=2)
            {
                V At(float f,float x) => new V(-.37f-1.72f*f*f+x,.31f*Sin(PI*f)+f*.19f,s*f*2.59f);
                V Edge(float t,int side) => At(t,side*(1-t)*(.4f+1.31f*t));
                for(int i=0;i<9;i++)
                {
                    float a=i/9f,b=(i+1)/9f;
                    if(i==8)
                    {
                        m.Tri(Edge(a,1),At(b,0),At(a,0),Teal);
                        m.Tri(Edge(a,-1),At(b,0),At(a,0),Pearl);
                    }
                    else
                    {
                        m.Quad(Edge(a,1),Edge(b,1),At(b,0),At(a,0),i<6?Iris:Teal);
                        m.Quad(Edge(a,-1),Edge(b,-1),At(b,0),At(a,0),i<6?Teal:Pearl);
                    }
                    m.Rod(Edge(a,-1),Edge(b,-1),.069f,Gold,5);
                }
                // The streamers are attached to the fluke tips. The same vertex
                // program that ripples canvas animates their widening free ends.
                V Ribbon(float t,float edge) => At(1,0)+new V(-3.53f*t,
                    .76f*Sin(5*t)*s+.26f*t+edge*.119f*(1-t),
                    s*(.36f*Sin(6*t)-.83f*t)+edge*.047f);
                for(int i=0;i<18;i++)
                {
                    float a=i/18f,b=(i+1)/18f;
                    V l=Ribbon(a,-1),r=Ribbon(a,1),p=Ribbon(b,-1),q=Ribbon(b,1);
                    string c=i%7==5?Pearl:s>0?Gold:Teal;
                    float u=2+1.98f*a,v=2+1.98f*b;
                    m.Face(l,r,q,c,u,u,v);
                    m.Face(l,q,p,c,u,v,v);
                }
            }
            return m.Bake("Cetacea / silk flukes");
        }

        public void Draw(List<TideStage.Part> parts,float t,float visibility)
        {
            if(visibility<.005f) return;
            // The orbit lies entirely beyond the east corner of the board,
            // between the two planets. +X is the animal's nose, +Z the near fin.
            float orbit=t*.39f, beat=t*1.81f, depth=Cos(orbit);
            V center=new V(-.75f,9.42f+.96f*depth,.4f)
                +Right*(29.66f+1.44f*Sin(orbit))+Far*(-6.76f+1.14f*depth);
            Quaternion yaw=Quaternion.Euler(0,147+7.5f*Sin(orbit),0);
            Quaternion pose=yaw*Quaternion.Euler(-24+4.6f*Cos(beat*.5f),0,9+4*Sin(beat));
            var root=Matrix4x4.TRS(center,pose,V.one*visibility);
            Matrix4x4 Bend(V pivot,float roll,float pitch) =>
                Matrix4x4.TRS(pivot,Quaternion.Euler(roll,0,pitch),V.one);
            parts.Add(new TideStage.Part(body,root,Lustre));
            for(int s=-1;s<=1;s+=2)
            {
                var fin=root*Bend(new V(1.51f,-.36f,s*1.48f),s*11*Sin(beat-.78f),0);
                parts.Add(new TideStage.Part(s>0?nearFin:farFin,fin,Lustre));
            }
            var joint=root*Bend(Hip,0,-7+15*Sin(beat-1.07f));
            var fluke=joint*Bend(Joint,6*Cos(beat),3+13*Sin(beat-2.14f));
            parts.Add(new TideStage.Part(peduncle,joint,Lustre));
            parts.Add(new TideStage.Part(flukes,fluke,Lustre));
            for(int i=0;i<9;i++)
            {
                float age=Repeat(i/9f+t*.234f,1);
                float size=(.228f+.112f*Sin(i*8.71f+6*t))*Sin(PI*age);
                if(size<.025f) continue;
                V p=new V(-4.19f-6.18f*age,.86f*Sin(i*2.84f)+.78f*Sin(age*PI),3.32f*Cos(i*3.62f));
                var sparkle=root*Matrix4x4.TRS(p,Quaternion.Euler(0,0,26*Sin(i+2*t)),V.one*size);
                parts.Add(new TideStage.Part(star,sparkle,new Vector4(0,1,0,0)));
            }
        }
    }
}
