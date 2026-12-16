using UnityEngine;
using static UnityEngine.Mathf;
using V = UnityEngine.Vector3;

namespace ShaderLabCourse.Showcase.TradeWind
{
    // A brass mariner's compass. The two halves of each point catch light separately.
    internal static class WindRose
    {
        const string Brass="FFB426", Light="FFF5A6", Dark="B8421F", Navy="162441";

        static V Radial(float a) => new V(Cos(a),Sin(a),0);
        public static Mesh Create()
        {
            var m=new InkMesh();
            for(int i=0;i<48;i++)
            {
                V u=Radial(i*PI/24),v=Radial((i+1)*PI/24);
                V front=V.forward*.116f;
                m.Quad(u*2.1f-front,u*2.1f+front,v*2.1f+front,v*2.1f-front,Dark);
                for(int s=-1;s<=1;s+=2)
                {
                    V z=s*front;
                    m.Quad(u*1.84f+z,u*2.1f+z,v*2.1f+z,v*1.84f+z,i%3==0?Light:Brass);
                    m.Quad(u*1.78f+z,u*1.84f+z,v*1.84f+z,v*1.78f+z,Navy);
                }
            }
            for(int i=0;i<8;i++)
            {
                float a=i*PI/4;
                var tip=Radial(a)*(i%2==0?2.64f:1.56f);
                V l=Radial(a-PI/8)*.72f, r=Radial(a+PI/8)*.72f;
                for(int s=-1;s<=1;s+=2)
                {
                    V p=V.forward*(s*.51f);
                    m.Tri(l,tip,p,i%2==0?Light:"FA7934");
                    m.Tri(r,p,tip,i%2==0?Brass:Dark);
                }
            }
            m.Gem(V.zero,new V(.46f,.46f,.63f),"43F4E0",8);
            return m.Bake("Brass wind rose");
        }

        // One reusable mesh. Local vertical coordinate is the particle's ballistic energy.
        public static Mesh Sparks()
        {
            var m=new InkMesh();
            for(int i=0;i<32;i++)
            {
                var u=new V(Cos(i*2.4f),0,Sin(i*2.4f));
                var v=V.Cross(V.up,u);
                var p=u*(3.7f+3.5f*Sin(i*3.7f))+V.up*(3.8f+3.5f*Cos(i*1.4f));
                float size=.16f+.15f*Cos(i*7.55f);
                for(int j=-1;j<=1;j+=2)
                {
                    V tip=p+V.up*(2.2f*size*j);
                    string c=i%3==0?Light:i%3==1?Brass:"7FFFFF";
                    m.Tri(tip,p+v*size,p-v*size,c,7);
                    m.Tri(tip,p+u*size,p-u*size,c,7);
                }
            }
            return m.Bake("Compass sparks");
        }
    }
}
