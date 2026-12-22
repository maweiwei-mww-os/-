using UnityEngine;
using static UnityEngine.Mathf;
using V = UnityEngine.Vector3;

namespace ShaderLabCourse.Showcase.TradeWind
{
    internal static class HarborGrove
    {
        const float Wind = -.8f, FixedLeaf = -.14f;
        const string Bark = "734C39", Shade = "204C43";
        static readonly V Up = V.up, Sea = V.back;
        static readonly string[] Olive = { "3C714F", "2F6351", "537848", "46794B", "386A4D" };
        static readonly string[] Tips = { "679452", "628C56", "77974F", "759956", "709456" };

        static V Radial(float a) => new V(Cos(a), 0, Sin(a));

        // A closed taper with staggered, upward swept sprays. The sprays
        // share their root vertices with the canopy even under wind shear.
        public static void Cypress(InkMesh m, float x, float y, float z, float h)
        {
            const int sides = 8, levels = 11;
            var root = new V(x,y,z);
            float phase = .97f*x + .39f*z;
            float width = h*(.091f + .015f*Sin(phase));
            V Spine(float t) => root + h*(Up*t + V.right*(.029f*t*t*Cos(phase) + .009f*Sin(6*t+phase)));
            m.Rod(root-Up*.24f,Spine(.52f),.027f*h,Bark,6,.012f*h);
            V Point(int j,int k)
            {
                if(j==0)return Spine(.105f);
                if(j==levels)return Spine(1);
                float t=j/(float)levels;
                float angle=k*2*PI/sides+.14f*Sin(j+.57f*k)+phase;
                float envelope=Pow(Sin(PI*t),.46f)*(1.36f-.85f*t);
                float radius=width*envelope*(1+.13f*Sin(7*k+phase+2.1f*j)+.078f*Cos(4*k-1.3f*j));
                return Spine(.105f+.88f*t+.019f*Cos(k*4.37f+j))+Radial(angle)*radius;
            }
            // All rings in a crown change together at a sector boundary.
            using var crown=m.Group(root+Up*(.5f*h));
            using(m.Detail(2,2))
            for(int k=0;k<sides;k+=2)
            {
                int next=(k+2)%sides;
                m.Tri(Point(0,k),Point(3,k),Point(3,next),Shade,Wind);
                m.Quad(Point(3,k),Point(8,k),Point(8,next),Point(3,next),"31664B",Wind);
                m.Tri(Point(8,k),Point(levels,k),Point(8,next),"48774D",Wind);
            }
            using(m.Detail(1))
            for(int j=0;j<levels;j++)
            for(int k=0;k<sides;k++)
            {
                int next=(k+1)%sides;
                V a=Point(j,k),b=Point(j+1,k),c=Point(j+1,next),d=Point(j,next);
                string tone=j<2?Shade:j>9?"48774D":k%3==0?"265742":"31664B";
                if(j<levels-1)m.Tri(a,b,c,tone,Wind);
                if(j>0)m.Tri(a,c,d,tone,Wind);
                if(j==0||j>=levels-1||(k+j)%3!=0)continue;
                using var spray=m.Detail(0);
                V lean=Radial(phase+(k+.5f)*2*PI/sides);
                float s=width*(1-j*.044f);
                V bud=(a+d)*.5f+s*lean*.38f;
                V end=bud+Up*(s*(1.2f+.39f*Cos(j+k*2)))+lean*(s*.092f);
                m.Tri(a,bud,d,Shade,Wind);
                m.Tri(a,end,bud,"386F45",Wind);
                m.Tri(bud,end,d,(k+j*3)%5<2?"57844B":"417746",Wind);
                m.Tri(b,end,c,"497449",Wind);
                m.Tri(a,b,end,tone,Wind);
                m.Tri(d,end,c,tone,Wind);
            }
        }

        // One umbrella lobe has a low dark shelf, a ragged skirt and a domed,
        // olive-lit crown. All three bands use the same outline in plan.
        static void Bough(InkMesh m,V origin,float radius,float height,float phase,int pigment)
        {
            const int sides=9;
            using var crown=m.Group(origin);
            V Edge(int k,float scale,float lift)
            {
                float a=k*2*PI/sides+phase;
                float spread=1+.224f*Sin(3*a+phase)+.128f*Sin(5*a);
                V offset=Radial(a)*radius*scale*spread;
                offset.z*=.83f;
                offset.y=height*(lift+.21f*Cos(4*a-phase)+.18f*Sin(a));
                return origin+offset;
            }
            for(int k=0;k<sides;k++)
            {
                int next=(k+1)%sides;
                V a=Edge(k,.68f,-.58f), b=Edge(next,.68f,-.58f);
                V c=Edge(k,1,-.1f), d=Edge(next,1,-.1f);
                V e=Edge(k,.67f,.59f), f=Edge(next,.67f,.59f);
                using(m.Detail(2,2))
                {
                    m.Tri(origin-Up*height*.71f,c,d,Shade,Wind);
                    m.Tri(c,origin+Up*height*.86f,d,k%3==0?Tips[pigment]:Olive[pigment],Wind);
                }
                using var shell=m.Detail(1);
                m.Tri(origin-Up*height*.71f,a,b,Shade,Wind);
                m.Quad(a,c,d,b,"315E44",Wind);
                m.Quad(c,e,f,d,Olive[pigment],Wind);
                m.Tri(e,origin+Up*height*.86f,f,Tips[pigment],Wind);
                if(k%2==0)
                {
                    using var tipDetail=m.Detail(0);
                    V tip=(c+d)*.5f+Up*height*.35f+Radial(phase+(k+.5f)*2*PI/sides)*(.2f*radius);
                    m.Tri(c,tip,d,Olive[pigment],Wind);
                    m.Tri(c,e,tip,Tips[pigment],Wind);
                    m.Tri(e,f,tip,Olive[pigment],Wind);
                    m.Tri(f,d,tip,Tips[pigment],Wind);
                }
            }
        }

        public static void Pine(InkMesh m,float x,float y,float z,float h)
        {
            V root=new V(x,y,z);
            float phase=x*.87f+z*.32f;
            float spread=h*Lerp(.85f,1,InverseLerp(5.4f,9,h));
            V elbow=root+h*(Up*.35f+V.right*.047f*Cos(phase));
            V fork=elbow+h*(Up*.22f+V.left*.059f);
            V leader=fork+h*(Up*.291f+V.left*.064f);
            m.Rod(root-Up*.22f,elbow,.039f*h,Bark,7,.028f*h);
            m.Rod(elbow,fork,.031f*h,Bark,6,.022f*h);
            m.Rod(fork,leader,.023f*h,Bark,5,.012f*h);
            for(int i=0;i<5;i++)
            {
                V outward=Radial(phase+i*2*PI/5);
                V hub=fork+outward*(spread*(.293f+.059f*Sin(2*i+phase)))+
                      h*(Up*(.174f+.107f*Cos(4*i+phase))+V.left*.058f);
                V knot=V.Lerp(fork,hub,.62f)-Up*h*.046f;
                m.Rod(fork,knot,.019f*h,Bark,4,.013f*h);
                m.Rod(knot,hub,.014f*h,Bark,4,.007f*h);
                Bough(m,hub,spread*(.253f+.064f*Sin(i+phase)),h*.171f,phase+i,i);
            }
            Bough(m,leader,spread*.33f,h*.15f,phase,2);
        }

        // Bougainvillea trained along a seaward sill, spilling over one end.
        // Clusters remain fixed to the masonry even during a gale.
        public static void Vine(InkMesh m,V p,float width,float drop,int seed)
        {
            float phase=seed*2.394f;
            bool pink=seed%3!=1;
            string shade=pink?"A63554":"C85347", mid=pink?"D94271":"F28063", light=pink?"FF96A2":"FFC79C";
            float grow=Clamp(width*.29f,.28f,1);
            V front=Sea*grow;
            void Cluster(V centre,float radius,int index)
            {
                using var group=m.Group(centre);
                V Pt(int k)
                {
                    float a=k*2*PI/6+index;
                    return centre+radius*(V.right*Cos(a)+Up*.81f*Sin(a))*(1+.18f*Cos(a*3+phase));
                }
                V bud=centre+front*.14f;
                // The entire flower compresses to a single coloured fleck.
                using(m.Detail(1,1))
                    m.Quad(Pt(0)+front*.11f,Pt(1)+front*.11f,Pt(3)+front*.11f,
                        Pt(4)+front*.11f,(index+seed)%4==0?"367246":mid,FixedLeaf);
                using var petals=m.Detail(0);
                for(int k=0;k<6;k++)
                {
                    V a=Pt(k),b=Pt((k+1)%6);
                    m.Tri(a,bud,b,k%2==0?"367246":"56883E",FixedLeaf);
                    if(k%2==0)
                    {
                        V tip=V.LerpUnclamped(centre,(a+b)*.5f,1.47f)+front*.089f;
                        m.Tri(a,tip,bud,"739043",FixedLeaf);
                        m.Tri(bud,tip,b,"497438",FixedLeaf);
                    }
                }
                if((index+seed)%4==0)return;
                V heart=bud+front*.078f;
                for(int k=0;k<6;k++)
                {
                    V a=V.Lerp(centre,Pt(k),.79f)+front*.128f;
                    V b=V.Lerp(centre,Pt((k+1)%6),.79f)+front*.128f;
                    m.Tri(a,heart,b,k%3==0?light:k%2==0?mid:shade,FixedLeaf);
                }
            }
            int count=Clamp(CeilToInt(width/.52f),4,7);
            for(int i=0;i<count;i++)
            {
                float t=(i+.5f)/count;
                V node=p+V.right*(width*(t-.5f))+front*.06f-Up*(.1f+.1f*Sin(i+phase))*grow;
                Cluster(node,width/count*(.58f+.086f*Cos(i+phase)),i);
            }
            float offset=(seed%2==0?.33f:-.33f)*width;
            for(int k=0;k<5;k++)
            {
                float t=(k+1)*.18f;
                V node=p+V.right*(offset+.094f*Sin(7*t+phase)*grow)-Up*t*drop+front*.096f;
                Cluster(node,(.37f-.21f*t)*grow,k+count);
            }
        }
    }
}
