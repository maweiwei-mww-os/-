using System;
using UnityEngine;
using static UnityEngine.Mathf;
using V = UnityEngine.Vector3;

namespace ShaderLabCourse.Showcase.TradeWind
{
    // +X points to the nose. UV0.x is the free-edge weight of the fins.
    internal static class ReefFish
    {
        const string Pearl="F0F6E6", Gold="F9B82C", Ebony="17283B", Ink="0D1B2A";
        static readonly V X=V.right, Y=V.up, Z=V.forward;
        static readonly string[] Labels={"Yellowtail scad","Butterflyfish","Clownfish","Blue-spotted eagle ray"};

        // Sections run from the caudal peduncle to the mouth. The last two
        // coordinates are half-height and breadth of the elliptical section.
        static readonly V[][] Profiles={
            new[]{
                new V(-.351f,.023f,.011f),new V(-.304f,.034f,.017f),
                new V(-.25f,.041f,.022f),new V(-.19f,.061f,.029f),
                new V(-.133f,.087f,.039f),new V(-.068f,.112f,.053f),
                new V(.005f,.134f,.064f),new V(.08f,.144f,.073f),
                new V(.154f,.149f,.079f),new V(.219f,.142f,.077f),
                new V(.272f,.13f,.073f),new V(.287f,.126f,.072f),
                new V(.336f,.113f,.065f),new V(.398f,.087f,.049f),
                new V(.456f,.051f,.029f),new V(.488f,.024f,.016f),new V(.5f,0,0)},
            new[]{
                new V(-.34f,.052f,.019f),new V(-.29f,.067f,.022f),
                new V(-.253f,.125f,.035f),new V(-.198f,.202f,.049f),
                new V(-.158f,.236f,.056f),new V(-.12f,.259f,.06f),
                new V(-.045f,.293f,.072f),new V(.026f,.307f,.081f),
                new V(.096f,.299f,.085f),new V(.16f,.28f,.082f),
                new V(.207f,.247f,.076f),new V(.226f,.233f,.074f),
                new V(.279f,.192f,.067f),new V(.347f,.135f,.053f),
                new V(.41f,.081f,.032f),new V(.467f,.036f,.022f),new V(.5f,0,0)},
            new[]{
                new V(-.336f,.069f,.032f),new V(-.29f,.08f,.038f),
                new V(-.264f,.092f,.043f),new V(-.207f,.122f,.056f),
                new V(-.181f,.134f,.062f),new V(-.124f,.153f,.076f),
                new V(-.085f,.169f,.085f),new V(-.054f,.18f,.092f),
                new V(.067f,.205f,.104f),new V(.095f,.211f,.108f),
                new V(.182f,.207f,.108f),new V(.207f,.203f,.106f),
                new V(.288f,.187f,.098f),new V(.318f,.176f,.095f),
                new V(.404f,.138f,.079f),new V(.47f,.078f,.05f),new V(.5f,0,0)}
        };

        static V Section(int species,int i,float t,int side)
        {
            V p=Profiles[species][i];
            float a=PI*(t-.5f);
            float h=Sin(a), w=Cos(a);
            float x=p.x;
            if(species==2 && i>0 && i<14)
                x+=i>=6 && i<=9 ? -.064f*Exp(-12*h*h)+.029f*h : .027f*h*h;
            if(species==1 && i>1 && i<14)
                x+=.05f*h-.086f*h*h*Sin(i*.21f);
            if(species==0 && i>7 && i<14)x+=.042f*h*h;
            float center=species==1 ? .017f-.1f*Pow(Max(0,2*p.x),3) :
                species==2 ? -.018f*Max(0,2*p.x) : -.012f;
            return new V(x,center+p.y*h,side*p.z*w);
        }

        static string Pigment(int species,int band,int row)
        {
            if(species==0)
            {
                if(band==10 && row>=2 && row<7)return "29566C";
                if(band==11 && row==5)return Ink;
                if(band>13 && row==3)return "55747B";
                if(row==7)return "135678";
                if(row==6)return band%2==0?"1B8196":"24788F";
                if(row==5)return "43C8C3";
                if(row==4)return band<12?"E6CE5A":"A1DAD0";
                if(row==3)return "C4EAF3";
                return row==2?Pearl:"D0E0DF";
            }
            if(species==1)
            {
                if(band==3||band==4||band==12)return row==7?"283345":Ink;
                if(band==8||band==9)return row==0?"CA8221":Ebony;
                if(band==1||band==5||band==11)return Gold;
                if(band<3||band>12||row>=7)return row<2?"EF9222":"FFCA33";
                return row<2?"FFE5A5":Pearl;
            }
            if(band==1||band==3||band==6||band==8||band==10||band==12)return "432A28";
            if(band==2||band==7||band==11)return row<2?"F2D5AE":"FFF8E7";
            if(row<2)return "FFAA46";
            if(row==2||row==3)return "FF7531";
            return row>=7?"B13728":row==6?"DF4225":"FF5521";
        }

        static void Body(InkMesh m,int species,int side)
        {
            for(int i=0;i<16;i++)
            for(int j=0;j<8;j++)
            {
                float t=j*.125f;
                V a=Section(species,i,t,side), b=Section(species,i+1,t,side);
                V c=Section(species,i+1,t+.125f,side), d=Section(species,i,t+.125f,side);
                string color=Pigment(species,i,j);
                if(i==15)
                {
                    if(side>0)m.Tri(a,b,d,color);else m.Tri(a,d,b,color);
                }
                else if(side>0)m.Quad(a,b,c,d,color);else m.Quad(d,c,b,a,color);
            }
            V origin=Section(species,0,.5f,side);
            origin.z=0;
            for(int j=0;j<8;j++)
            {
                V a=Section(species,0,j*.125f,side), b=Section(species,0,(j+1)*.125f,side);
                if(side>0)m.Tri(origin,a,b,Gold);else m.Tri(origin,b,a,Gold);
            }
            V normal=new V(.36f,.13f,side).normalized;
            V eye=species==0 ? new V(.384f,.014f,.054f*side) :
                species==1 ? new V(.333f,.015f,.057f*side) : new V(.39f,.036f,.079f*side);
            Eye(m,eye,normal,species==0?.035f:.04f,species==2?"FDC661":"F9E3AB");
            if(species==1)
            {
                // The false eye wraps around the flank instead of floating
                // above the body as a flat disc when seen from overhead.
                V Spot(int k,float r)
                {
                    float a=k*PI*side/7;
                    float index=4.14f+1.26f*r*Cos(a);
                    int j=FloorToInt(index);
                    float t=.644f+.098f*r*Sin(a);
                    V p=V.Lerp(Section(1,j,t,side),Section(1,j+1,t,side),index-j);
                    return p+Z*(side*.002f);
                }
                for(int k=0;k<14;k++)
                {
                    m.Quad(Spot(k,1),Spot(k+1,1),Spot(k+1,.80f),Spot(k,.80f),Pearl);
                    m.Tri(Spot(k,.80f),Spot(k+1,.80f),Spot(k,0),Ink);
                }
            }
            if(species==0)
            {
                for(int j=2;j<10;j++)
                for(int k=0;k<3;k++)
                {
                    float t=.64f+k*.071f;
                    V p=Section(0,j,t,side)+.0015f*side*Z;
                    V d=Section(0,j+1,t,side)-Section(0,j,t,side);
                    V v=Section(0,j,t+.034f,side)-Section(0,j,t,side);
                    m.Tri(p,p+d*.53f,p+v*side,k==2?"70B6BE":"A2D9CC");
                }
            }

            V lip=Section(species,16,.5f,side);
            V jaw=Section(species,14,.5f,side)+new V(.005f,-.013f,.002f*side);
            V corner=Section(species,15,.5f,side)+new V(.004f,-.009f,.003f*side);
            V offset=Y*.007f;
            if(side>0)m.Quad(jaw,corner,corner+offset,jaw+offset,Ink);
            else m.Quad(jaw+offset,corner+offset,corner,jaw,Ink);
            if(side>0)m.Tri(corner,lip,corner+offset,Ink);else m.Tri(corner+offset,lip,corner,Ink);
        }

        static void Eye(InkMesh m,V center,V n,float radius,string iris)
        {
            V u=V.Cross(Y,n).normalized,v=V.Cross(n,u);
            V P(int j,float r) => center+radius*(r*(u*Cos(j*PI/5)+v*Sin(j*PI/5))
                +n*(.54f-.62f*r*r));
            for(int i=0;i<10;i++)
            {
                m.Quad(P(i,1),P(i+1,1),P(i+1,.82f),P(i,.82f),Ink);
                const float outer=.82f, inner=.58f;
                m.Quad(P(i,outer),P(i+1,outer),P(i+1,inner),P(i,inner),iris);
                m.Tri(P(i,inner),P(i+1,inner),P(i,0),Ink);
            }
            V glint=center+radius*(n*.56f+v*.21f+u*.15f);
            float size=radius*.135f;
            m.Quad(glint-u*size,glint-v*size,glint+u*size,glint+v*size,"FFFFFF");
        }

        // Shallow folded fan with tapered edges. The two faces remain visible
        // when the schools turn towards the sun and back again.
        static void Fan(InkMesh m,V root,V axis,V[] edge,string[] colors,float split=.61f)
        {
            for(int side=-1;side<=1;side+=2)
            for(int j=0;j<edge.Length-1;j++)
            {
                V Pt(int k,float t) => V.Lerp(root,edge[k],t)+axis*side*((1-t)*.0045f+.005f*Sin(t*PI));
                float W(int k,float t) => t*(k==0||k==edge.Length-1?.11f:1);
                void Face(V a,V b,V c,string ink,float wa,float wb,float wc)
                {
                    if(V.Dot(V.Cross(b-a,c-a),axis)*side>0)m.Face(a,b,c,ink,wa,wb,wc);
                    else m.Face(c,b,a,ink,wc,wb,wa);
                }
                for(int k=0;k<colors.Length;k++)
                {
                    float a=k==0?0:k==1?split:.87f;
                    float b=k==colors.Length-1?1:k==0?split:.87f;
                    V p=Pt(j,a),q=Pt(j,b),r=Pt(j+1,b),s=Pt(j+1,a);
                    Face(p,q,r,colors[k],W(j,a),W(j,b),W(j+1,b));
                    if(k>0)Face(p,r,s,colors[k],W(j,a),W(j+1,b),W(j+1,a));
                }
            }
        }

        static void Fins(InkMesh m,int species)
        {
            V P(float x,float y) => new V(x,y,0);
            if(species==0)
            {
                Fan(m,P(-.306f,-.012f),Z,new[]{
                    P(-.337f,.015f),P(-.414f,.092f),P(-.5f,.154f),P(-.469f,.085f),
                    P(-.42f,.028f),P(-.401f,-.012f),P(-.43f,-.06f),P(-.496f,-.165f),
                    P(-.427f,-.124f),P(-.335f,-.036f)},new[]{"F49221","FFD54B","FFE885"});
                Fan(m,P(.051f,.101f),Z,new[]{P(.204f,.117f),P(.153f,.163f),
                    P(.064f,.224f),P(.066f,.186f),P(.002f,.16f),P(-.084f,.093f)},new[]{"298C94","1C626E"});
                Fan(m,P(-.104f,.053f),Z,new[]{P(-.012f,.109f),P(-.106f,.146f),
                    P(-.165f,.112f),P(-.283f,.043f),P(-.246f,.02f)},new[]{"44A3AD","FFD76A"});
                Fan(m,P(-.117f,-.074f),Z,new[]{P(.01f,-.136f),P(-.106f,-.178f),
                    P(-.201f,-.115f),P(-.27f,-.04f)},new[]{"80BFC1","F4D063"});
            }
            else if(species==1)
            {
                Fan(m,P(-.282f,.017f),Z,new[]{P(-.321f,.065f),P(-.476f,.157f),
                    P(-.496f,.101f),P(-.5f,.037f),P(-.493f,-.072f),P(-.474f,-.132f),
                    P(-.316f,-.04f)},new[]{"FFCB2D",Ebony,Pearl});
                Fan(m,P(.005f,.222f),Z,new[]{P(.249f,.215f),P(.198f,.307f),
                    P(.124f,.374f),P(.006f,.408f),P(-.096f,.395f),P(-.199f,.34f),
                    P(-.233f,.272f),P(-.281f,.136f),P(-.252f,.077f)},new[]{"F4A625","FFD738",Ebony});
                Fan(m,P(-.04f,-.2f),Z,new[]{P(.111f,-.25f),P(-.069f,-.331f),
                    P(-.171f,-.306f),P(-.225f,-.237f),P(-.291f,-.095f),P(-.233f,-.067f)},
                    new[]{"FFE174","F2AC16",Ebony});
            }
            else
            {
                var edge=new[]{"ED5423",Ink,"FBE8CB"};
                Fan(m,P(-.287f,0),Z,new[]{P(-.329f,.061f),P(-.434f,.116f),
                    P(-.479f,.096f),P(-.5f,.037f),P(-.497f,-.048f),P(-.475f,-.097f),
                    P(-.428f,-.116f),P(-.321f,-.06f)},edge,.69f);
                Fan(m,P(.107f,.154f),Z,new[]{P(.306f,.16f),P(.23f,.237f),
                    P(.146f,.259f),P(.057f,.226f),P(-.022f,.269f),
                    P(-.115f,.257f),P(-.209f,.176f),P(-.254f,.083f)},edge,.68f);
                Fan(m,P(-.066f,-.121f),Z,new[]{P(.078f,-.194f),P(-.018f,-.245f),
                    P(-.125f,-.229f),P(-.184f,-.189f),P(-.243f,-.079f)},edge);
            }
            for(int s=-1;s<=1;s+=2)
            {
                V root=species==0 ? new V(.229f,-.026f,s*.071f) :
                    species==1 ? new V(.197f,-.056f,s*.062f) : new V(.189f,-.02f,s*.102f);
                V Rim(float x,float y,float z) => root+new V(x,y,z*s);
                string[] colors=species==0?new[]{"5FAEAC","C0E9C8"}:
                    species==1?new[]{"FFD852","F7A81B",Ebony}:new[]{"FA6629",Ebony,Pearl};
                Fan(m,root,new V(.42f,.78f,.49f*s),new[]{
                    Rim(-.011f,.027f,0),Rim(-.083f,.031f,.062f),Rim(-.162f,.006f,.105f),
                    Rim(-.185f,-.034f,.108f),Rim(-.14f,-.063f,.086f),Rim(-.081f,-.065f,.064f),
                    Rim(-.012f,-.023f,.012f)},colors,.7f);
                V pelvic=species==0?new V(.148f,-.133f,.034f*s):
                    species==1?new V(.082f,-.249f,.015f*s):new V(.156f,-.178f,.037f*s);
                Fan(m,pelvic,Z,new[]{pelvic+.031f*X,pelvic+new V(-.078f,-.077f,s*.043f),
                    pelvic+new V(-.095f,-.034f,s*.041f),pelvic-.043f*X},new[]{colors[0],colors[1]});
            }
        }

        static void Ray(InkMesh m)
        {
            // Concave leading edge, arched shoulders and swept, flexible wingtips.
            V Wing(float s,float chord,int side,int top)
            {
                float root=Exp(-s*s*22);
                float span=.645f*s;
                float leading=.456f-.47f*s*s-.042f*s;
                float trailing=-.136f+.188f*Sin(PI*s)-.02f*s;
                float x=Lerp(leading,trailing,chord);
                x=Lerp(x,-.105f,Pow(s,16));
                float hump=Pow(Max(0,Sin(PI*chord)),.69f);
                float depth=(.024f+.062f*root)*hump*(1-s);
                float sweep=.041f*Sin(4.8f*s)+.117f*s*s*s+.022f*Sin(s*8)*chord*(1-s);
                return new V(x,sweep+depth*top,span*side);
            }
            float Flex(float s)=>s*s;
            for(int side=-1;side<=1;side+=2)
            {
                for(int top=-1;top<=1;top+=2)
                for(int i=0;i<12;i++)
                for(int j=0;j<11;j++)
                {
                    float s=i/12f,t=(i+1)/12f,u=j/11f,v=(j+1)/11f;
                    V a=Wing(s,u,side,top),b=Wing(t,u,side,top);
                    V c=Wing(t,v,side,top),d=Wing(s,v,side,top);
                    string color=top<0?(j==0?"70C7CA":"D2EEE1"):
                        j==0?"29A3B7":j==10?"137085":i>9?"123549":i<2?"165167":j<4?"164862":"112B45";
                    if(top*side<0) {
                        if(i<11)m.Face(a,b,c,color,Flex(s),Flex(t),Flex(t));
                        m.Face(a,c,d,color,Flex(s),Flex(t),Flex(s));
                    } else {
                        m.Face(a,d,c,color,Flex(s),Flex(s),Flex(t));
                        if(i<11)m.Face(a,c,b,color,Flex(s),Flex(t),Flex(t));
                    }
                }
                for(int k=0;k<29;k++)
                {
                    float s=.066f+.81f*Repeat(k*.618034f,1);
                    float c=.13f+.73f*Repeat(k*.41749f,1);
                    V p=Wing(s,c,side,1)+.006f*Y;
                    float size=(.009f+.01f*Repeat(k*.376f,1))*(1-.54f*s);
                    V along=(Wing(s+.01f,c,side,1)-p+.006f*Y).normalized;
                    for(int j=0;j<6;j++)
                    {
                        V Point(int l)=>p+size*(X*Sin(l*PI/3)+along*Cos(l*PI/3));
                        m.Tri(p,Point(j*side),Point((j+1)*side),k%4==0?"77F7D4":"28CEDA",Flex(s));
                    }
                }
                Eye(m,new V(.342f,.078f,.097f*side),new V(.32f,.87f,.42f*side).normalized,.029f,"FFCF66");
                V horn=new V(.389f,.01f,side*.083f);
                m.Rod(horn,new V(.48f,.019f,side*.076f),.031f,"1A637B",7,.021f);
                m.Rod(new V(.48f,.019f,side*.076f),new V(.5f,.035f,side*.049f),.021f,"62C9C1",7,.003f);
            }
            V tail=new V(-.082f,0,0);
            for(int i=1;i<=9;i++)
            {
                float t=i/9f;
                V q=new V(Lerp(-.082f,-.5f,t),-.026f*Sin(PI*t),.022f*Sin(5*t)*t);
                m.Rod(tail,q,.026f-.022f*(i-1)/9f,i==5?"6AB9BF":"163748",6,.026f-.022f*t);
                tail=q;
            }
            Fan(m,new V(-.059f,.016f,0),Z,new[]{new V(.056f,.067f,0),new V(-.043f,.125f,0),
                new V(-.088f,.063f,0),new V(-.143f,.018f,0)},new[]{"144963","31ACC5"});
        }

        public static Mesh Build(int species)
        {
            if(species<0||species>=Labels.Length)throw new ArgumentOutOfRangeException(nameof(species));
            var mesh=new InkMesh();
            if(species==3)Ray(mesh);
            else
            {
                Body(mesh,species,-1);
                Body(mesh,species,1);
                Fins(mesh,species);
            }
            return mesh.Bake(Labels[species]);
        }
    }
}
