using UnityEngine;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector3;

namespace ShaderLabCourse.Showcase.TradeWind
{
    // The pickup, ember thorns, and rolling seed pods keep the same collision envelopes.
    internal static class SunOrchard
    {
        const float Tau=2*PI;
        static readonly V X=V.right,Y=V.up,Z=V.forward;
        public static Mesh Quill()
        {
            var m=new SunTailor();
            V Quill(float t)=>new V(.82f*(t-.48f)+.092f*Sin(PI*t),1.77f*(t-.5f),.22f*t*t);
            m.Thread(0xFFC466,1,20,.028f,Quill,.009f);
            for(int i=0;i<2;i++)
            {
                int s=2*i-1;
                V Lobe(float v,float u)
                {
                    float h=Pow(Max(0,Sin(PI*Clamp01(v))),.77f);
                    float w=h*(.272f+s*.058f)*u;
                    float rip=.086f*Max(0,Sin(v*47))*(u*u*u);
                    return Quill(.111f+v*.876f)+new V(s*w,h*u*(.28f-.13f*s-rip),-.049f*Sin(PI*u)*h);
                }
                m.Patch(0xE37419,16,6,66,(u,v)=>Lobe(v,u),false,0xFFDF75);
                for(int j=0;j<15;j++)
                {
                    float a=(j+.5f)/15;
                    m.Thread(j%3==1?0xFFC650:0xFFDA6D,j%3==1?1:16,6,.011f,
                        t=>Lobe(a+.011f*t,t)-Z*.012f,.004f);
                }
                m.Thread(0xFFB836,1,38,.012f,t=>Lobe(t,1),.006f);
            }
            return m.Bake("filigree feather");
        }

        public static Mesh Thorn()
        {
            var m=new SunTailor();
            for(int j=0;j<11;j++)
            {
                float angle=(j-1)*Tau*.1f;
                float sx=j==0?0:Sin(angle);
                float sz=j==0?0:Cos(angle);
                float h=j==0?4.12f:1.8f+1.62f*(.5f+.5f*Sin(j*7.5f));
                V axis=V.right*sx+V.forward*sz;
                V P(float t)=>new V(1.34f*sx,h*t-.56f,.79f*sz)+axis*(.76f*t*t)+X*(.29f*Sin(4*t+j));
                float r=j==0?1.1f:.67f;
                V Skin(float u,float v)
                {
                    float a=Tau*u+v*.71f;
                    float w=(.85f+.17f*Cos(7*a))*r*(.018f+Pow(1-v,.58f))*(.91f+.09f*Sin(18*v-j));
                    return P(v)+w*(X*Cos(a)+Z*Sin(a));
                }
                m.Patch(0x231638,0,28,14,Skin,true,0xEC3152,(a,b)=>b*b);
                for(int k=0;k<7;k++)
                {
                    float phi=(k+.12f)/7f;
                    m.Thread(k%2==0?0xFE384B:0xFF7947,1,16,.021f,v=>Skin(phi,.18f+.812f*v),.008f);
                }
                m.Oval(P(.96f),new V(.059f,.136f,.076f),0xFF6827,1);
            }
            return m.Bake("ember briar");
        }
        public static Mesh Seed()
        {
            var m=new SunTailor();
            m.Oval(V.zero,new V(1.67f,1.67f,.72f),0x411736,0,32);
            m.Oval(-.67f*Z,new V(.65f,.65f,.23f),0xEF452A,1,22);
            for(int i=0;i<22;i++)
            {
                float a=Tau*i/22;
                V u=X*Cos(a)+Y*Sin(a),v=V.Cross(Z,u);
                V Spine(float t)=>u*(.42f+1.74f*t)+v*(.49f*t*t-.22f*Sin(t*PI))-.79f*Z*(1-t*t);
                m.Thread(0xB43637,0,16,.182f,Spine,.012f,9);
                m.Thread(0xFF5F39,1,16,.027f,t=>Spine(t)-Z*.185f*(1-t),.015f);
                m.Oval(Spine(.7f)-Z*.11f,.074f*V.one,0xFFBB59,1);
            }
            m.Ring(-.49f*Z,X*1.48f,Y*1.48f,.031f,0xFF3837,1,60);
            return m.Bake("rolling seed");
        }

        // A wraparound slab of persistent moon spores. Each quad orbits a world anchor.
        // Eight continuous brush strokes plus 300 loose vanes. Both use pass 14.
        // Store strip number / particle seed in POSITION. HLSL expands in world space.
        public static Mesh Quills()
        {
            const int cuts=52,loose=300;
            int start=8*(cuts+1)*2;
            var p=new V[start+loose*4];
            var coords=new Vector2[p.Length];
            var indices=new int[(8*cuts+loose)*6];
            int next=0;
            void Connect(int b)
            {
                indices[next++]=b;indices[next++]=b+1;indices[next++]=b+2;
                indices[next++]=b+2;indices[next++]=b+1;indices[next++]=b+3;
            }
            for(int j=0;j<8;j++)
            for(int k=0;k<=cuts;k++)
            {
                int i=(j*(cuts+1)+k)*2;
                p[i]=p[i+1]=new V(k/(float)cuts,j,-1);
                coords[i]=Vector2.down;coords[i+1]=Vector2.up;
                if(k<cuts)Connect(i);
            }
            var rng=new System.Random(4814);
            float Unit()=>(float)rng.NextDouble();
            for(int j=0;j<loose;j++)
            {
                int i=start+4*j;
                V seed=new V(Unit(),Unit(),Unit());
                for(int k=0;k<4;k++)
                {
                    p[i+k]=seed;
                    coords[i+k]=new Vector2((k&1)*2-1,(k>>1)*2-1);
                }
                Connect(i);
            }
            var mesh=new Mesh {name="Wind call / quills",hideFlags=HideFlags.HideAndDontSave};
            mesh.vertices=p;mesh.uv=coords;mesh.triangles=indices;
            mesh.bounds=new Bounds(Z*1000,new V(190,180,2420));
            mesh.UploadMeshData(true);return mesh;
        }
        public static Mesh Spores()
        {
            const int count=1152+196;
            var p=new V[4*count];var coords=new Vector2[p.Length];
            var indices=new int[6*count];
            var rng=new System.Random(51779);
            float Unit()=>(float)rng.NextDouble();
            for(int j=0;j<count;j++)
            {
                V origin=new V((2*Unit()-1)*17,Unit()*Unit()*12,Unit()*96);
                if(j>=1152)origin.y=-1;
                for(int k=0;k<4;k++)
                {
                    p[j*4+k]=origin;
                    coords[j*4+k]=new Vector2((k&1)*2-1,(k>>1)*2-1);
                }
                int t=j*6,b=j*4;
                indices[t]=b;indices[t+1]=indices[t+5]=b+1;
                indices[t+2]=indices[t+3]=b+2;indices[t+4]=b+3;
            }
            var cloud=new Mesh {name="Canopy / spore lights",hideFlags=HideFlags.HideAndDontSave};
            cloud.vertices=p;cloud.uv=coords;cloud.triangles=indices;
            cloud.bounds=new Bounds(V.forward*1000,new V(190,180,2420));
            cloud.UploadMeshData(true);return cloud;
        }
    }
}
