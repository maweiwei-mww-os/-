using UnityEngine;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector3;

namespace ShaderLabCourse.Showcase.TradeWind
{
    // A flower holds the young ray in its ovary. Both the underside and the back
    // bear the same two constellations, visible first from the deck, then above.
    internal sealed class StarManta
    {
        // UV0.x selects pigment and local-space deformation in Illustration.
        const int Lacquer=0, Soft=90, Hot=91, Skin=92, Pearl=93, Flame=94;
        const string Deep="121C4B", Sea="155490", Tide="1BB4CD", Mint="82FFEB",
            Violet="5933B3", Orchid="E089EE", Honey="FFB45A", Gold="FFE189", White="F9FFF1";
        static readonly V X=V.right,Y=V.up,Z=V.forward;
        const float Tau=2*PI;
        readonly Mesh manta,outer,inner,heart,orbits,pollen,shower;

        public StarManta(System.Func<Mesh,Mesh> own)
        {
            manta=own(Ray());
            outer=own(Petal(false));
            inner=own(Petal(true));
            heart=own(Bud());
            orbits=own(Orrery());
            pollen=own(Spores(false));
            shower=own(Spores(true));
        }

        static V Ring(float theta) => X*Cos(theta)+Z*Sin(theta);
        static float Ease(float v,float from,float to)=>SmoothStep(0,1,InverseLerp(from,to,v));

        // Open-ended at the joints. The same vertex tag runs through the tube
        // and its filigree so even the very tip of the wing stays sewn together.
        static void Stem(InkMesh m,V a,V b,float r,float end,string c,int tag,int sides=5)
        {
            V w=(b-a).normalized;
            if(w.sqrMagnitude<.5f)return;
            V u=V.Cross(w,Abs(w.y)>.88f?Z:Y).normalized, v=V.Cross(w,u);
            V p=u;
            for(int i=1;i<=sides;i++)
            {
                float angle=Tau*i/sides;
                V q=Cos(angle)*u+Sin(angle)*v;
                if(end<.001f)m.Tri(a+r*p,b,a+r*q,c,tag);
                else m.Quad(a+r*p,b+end*p,b+end*q,a+r*q,c,tag);
                p=q;
            }
        }
        static void Bead(InkMesh m,V p,V r,string c,int tag,int sides=7)
        {
            V top=p+Y*r.y,bottom=p-Y*r.y;
            V a=p+X*r.x;
            for(int j=1;j<=sides;j++)
            {
                V b=p+V.Scale(Ring(Tau*j/sides),r);
                m.Tri(top,a,b,c,tag);
                m.Tri(bottom,b,a,c,tag);
                a=b;
            }
        }
        static void Star(InkMesh m,V p,V u,V v,string c,int tag)
        {
            V normal=V.Cross(u,v).normalized*(u.magnitude*.22f);
            for(int s=-1;s<=1;s+=2)
            for(int k=-1;k<=1;k+=2)
            {
                V d=p+(s*u+k*v)*.20f;
                m.Quad(p+normal,p+s*u,d,p+k*v,c,tag);
                m.Quad(p-normal,p+s*u,d,p+k*v,c,tag);
            }
        }

        // A continuous chord from nose to whip, swept tips, and a much slimmer
        // section at the trailing edge. s is signed span in metres, v is chord.
        static V Mantle(float s,float v,int face,float lift=0)
        {
            float x=Abs(s),u=x/21;
            float front=-7+.023f*x*x+.35f*Cos(Min(x,PI));
            float chord=17.45f*(1-u*u)/(1+.074f*x);
            float thickness=(2.37f/(1+.103f*x*x)+.42f)*(1-u*u);
            float y=1.78f*u*u-.82f*Sin(PI*u)+.34f*Sin(PI*v)*(1-u);
            float h=Sqrt(Max(0,4*v*(1-v)))*(1.27f-.70f*v);
            return new V(s,y+face*(thickness*h+lift),front+v*chord);
        }
        static Mesh Ray()
        {
            var m=new InkMesh();
            float[] stops={0,.022f,.058f,.127f,.195f,.27f,.38f,.5f,.64f,.77f,.87f,.927f,.964f,.989f,1};
            string[] back ={Gold,Deep,Tide,Sea,"253685","2C3992","252C70","222668","282873","4144A0",Violet,Deep,Tide,Mint};
            string[] belly={Gold,Deep,"228DB5","258BB8","4BB7C8","68CECB","91DCDF","76BDDD","6799CF","5263B6","37429E",Deep,Tide,Mint};
            for(int side=-1;side<=1;side+=2)
            {
                for(int face=-1;face<=1;face+=2)
                {
                    V At(float x,float v,float offset=.064f)=>Mantle(side*x,v,face,offset);
                    for(int i=0;i<42;i++)
                    for(int j=0;j<stops.Length-1;j++)
                    {
                        float a=i*.5f,b=a+.5f,k=stops[j],l=stops[j+1];
                        string c=(face==1?back:belly)[j];
                        int tag=(j==0 || j==13)?Flame:(j==2 || j==12)?Pearl:Skin;
                        m.Quad(At(a,k,0),At(b,k,0),At(b,l,0),At(a,l,0),c,tag);
                    }

                    // Branching crescents grow out of the shoulder and trail off
                    // into a speckled train that bends with the flexible edge.
                    for(int i=0;i<16;i++)
                    {
                        float x=3.72f+.99f*i,w=1-i/18f;
                        float v=.22f+.031f*Cos(i*.77f);
                        V a=At(x,v),b=At(x+.44f,v+.104f),d=At(x-.73f*w,v+.14f*w);
                        m.Tri(a,b,d,i%4==0?Gold:Mint,Pearl);
                        for(int j=0;j<3;j++)
                        {
                            float f=.725f+.068f*j+.028f*Cos(i*1.71f+j);
                            Bead(m,At(x-.24f*j*w,f),V.one*((.175f-j*.034f)*w+.038f),
                                i%4==1?Gold:Mint,j==0?Flame:Pearl,5);
                        }
                    }
                    // Two star charts. A wider dark seam behind every light
                    // keeps the pattern readable on the turquoise underside.
                    V last=V.zero;
                    float[] xs={1.1f,3.45f,5.2f,8.3f,9.6f,12.7f,14.1f,17,19.2f};
                    float[] vs={.58f,.375f,.53f,.43f,.62f,.435f,.535f,.41f,.57f};
                    for(int i=0;i<xs.Length;i++)
                    {
                        V p=At(xs[i],vs[i],.15f);
                        if(i>0)
                        {
                            Stem(m,last,p,.13f,.13f,Deep,Skin,4);
                            V off=Y*(face*.11f);
                            Stem(m,last+off,p+off,.066f,.066f,Gold,Flame,4);
                        }
                        float r=(i==2 || i==5)?.81f:i==0?.61f:.37f;
                        Bead(m,p,V.one*(r*.53f),Deep,Skin);
                        Star(m,p+Y*(face*.24f),X*r,Z*r*1.43f,White,Flame);
                        last=p;
                    }
                    // Collar and ventral gills.
                    if(face<0)
                    for(int i=0;i<5;i++)
                    {
                        float v=.222f+.045f*i;
                        for(int j=0;j<6;j++)
                        {
                            float x=1.1f+j*.37f;
                            m.Quad(At(x,v),At(x+.37f,v),At(x+.37f,v+.014f),At(x,v+.014f),Deep,Skin);
                        }
                    }
                }

                // Rolled cephalic lobes frame the oral slit in a front view.
                V Horn(float u)=>new V(side*(2.41f+1.37f*Sin(u*PI*.8f)),
                    -.06f+.48f*Sin(2*PI*u)+1.64f*u*u,-5.48f-5.22f*u);
                for(int i=0;i<13;i++)
                {
                    float u=i/13f,v=(i+1)/13f;
                    float w=.99f-.91f*u;
                    V a=Horn(u),b=Horn(v);
                    Stem(m,a,b,w,w-.07f,i<7?Sea:i<11?Tide:Gold,i<7?Skin:Pearl,9);
                    Stem(m,a+w*Y,b+(w-.07f)*Y,.102f,.084f,Gold,Flame);
                    m.Quad(a,b,b-X*(side*1.46f*(1-v)),a-X*(side*1.46f*(1-u)),Mint,Pearl);
                }
                V eye=new V(side*4.53f,.43f,-6.80f);
                Bead(m,eye,new V(1.04f,.77f,.78f),Deep,Skin,12);
                Bead(m,eye-Z*.43f,new V(.73f,.60f,.53f),Honey,Pearl,12);
                Bead(m,eye-Z*.7f,new V(.49f,.44f,.38f),"080F39",Skin,12);
                Bead(m,eye-Z*.99f+Y*.18f+X*.13f,V.one*.15f,White,Flame);
                V jaw=new V(side*2.5f,.045f,-7.22f);
                Stem(m,jaw,new V(0,-.14f,-6.73f),.16f,.31f,Deep,Skin);
                Stem(m,jaw-Y*.15f,new V(0,-.44f,-6.73f),.13f,.11f,Mint,Pearl);
            }
            // A forked streamer, fins and a glowing teardrop at the tail.
            V Tail(float u)=>new V(0,1.25f*Sin(PI*u)-u,6.15f+24*u);
            for(int i=0;i<28;i++)
            {
                float u=i/28f,v=(i+1)/28f;
                float Radius(float f)=>.086f+.78f*Pow(1-f,4);
                V a=Tail(u),b=Tail(v);
                Stem(m,a,b,Radius(u),Radius(v),i<12?Deep:Mint,i<12?Skin:Pearl,7);
                if(i%3==1)Bead(m,a,V.one*(Radius(u)+.10f),Gold,Flame);
                for(int side=-1;side<=1;side+=2)
                {
                    V Tip(float f)=>X*side*(.25f+.96f*Sin(PI*f)+1.3f*f*f)+Y*(.61f*Sin(f*PI*3));
                    m.Quad(a+Tip(u),b+Tip(v),b+Tip(v)*.74f,a+Tip(u)*.74f,
                        i<13?Violet:Orchid,Pearl);
                }
            }
            Star(m,Tail(1),X*1.09f,Z*2.61f,Gold,Flame);
            return m.Bake("Astral ray / tide atlas");
        }

        // Petals grow along +Z, and hinge at the calyx. The reverse side is
        // indigo so the bud reads in silhouette even with a low sun behind it.
        static Mesh Petal(bool inner)
        {
            var m=new InkMesh();
            V Pt(float u,float s)
            {
                float bow=Sin(PI*u);
                float r=(.23f*(1-u)+Pow(Clamp01(bow),.74f))*(inner?3.04f:3.48f);
                float y=1.43f*u*u*u-1.04f*bow+.73f*s*s*bow;
                return new V(s*r+.64f*bow*u,y,12.5f*u);
            }
            for(int i=0;i<13;i++)
            {
                float u=i/13f,v=(i+1)/13f;
                for(int j=0;j<8;j++)
                {
                    float s=j*.25f-1,h=s+.25f;
                    bool rim=j==0 || j==7,mid=j==3 || j==4;
                    bool fleck=(i+j+(j<4?0:1))%3==0;
                    string c;
                    if(inner)c=i<3?"75237D":i<9?(mid?"E761B5":fleck?"BB50BB":"953AC5"):i<11?Orchid:"FFBDDF";
                    else c=i<3?"113564":i<9?(mid?"1689B2":fleck?"195CAF":"3C49A8"):i<11?"4A8AE7":Mint;
                    if(rim)c=inner?"EB86EF":"4E9DEA";
                    m.Quad(Pt(u,s),Pt(u,h),Pt(v,h),Pt(v,s),c,i>=10 || rim?Soft:Lacquer);
                }
                Stem(m,Pt(u,0),Pt(v,0),.061f,.06f,inner?Gold:Mint,Hot);
                for(int s=-1;s<=1;s+=2)
                {
                    Stem(m,Pt(u,s),Pt(v,s),.072f,.071f,inner?Honey:Mint,Hot);
                    if(i>2 && i<10 && i%2==0)
                    {
                        V p=Pt(v,.49f*s)+Y*.08f;
                        Bead(m,p,V.one*.15f,inner?Gold:Mint,Hot,5);
                        m.Tri(Pt(u-.06f,0)+Y*.05f,p,Pt(u+.03f,0)+Y*.05f,inner?Honey:Tide,Soft);
                    }
                }
            }
            Star(m,Pt(.85f,0)+Y*.14f,.59f*X,1.01f*Z,inner?Gold:White,Hot);
            return m.Bake(inner?"Tide lotus / corolla":"Tide lotus / sepals");
        }
        static Mesh Bud()
        {
            var m=new InkMesh();
            for(int i=0;i<12;i++)
            {
                float a=Tau*i/12f,b=a+Tau/12;
                V p=Ring(a)*2.4f,q=Ring(b)*2.4f;
                V u=p*.62f-Y*1.45f,v=q*.62f-Y*1.45f;
                m.Tri(Y*4,p,q,i%2==0?"72EDEA":"41BBFF",Soft);
                m.Quad(p,q,v,u,i%2==1?Violet:Orchid,Lacquer);
                m.Tri(u,v,-Y*3.27f,i%2==0?"A843E4":"7733C8",Soft);
                if(i%2==0)
                {
                    Stem(m,p,Y*4,.081f,.023f,Gold,Hot);
                    Stem(m,p,u,.081f,.081f,Gold,Hot);
                    Stem(m,u,-Y*3.27f,.081f,.021f,Gold,Hot);
                    Bead(m,p,V.one*.27f,White,Hot);
                }
            }
            Bead(m,Y*4.72f,V.one*.27f,Gold,Hot);
            Star(m,Y*5.62f,X*.61f,Y*1.02f,White,Hot);
            return m.Bake("Tide lotus / chalice");
        }
        static Mesh Orrery()
        {
            var m=new InkMesh();
            for(int i=0;i<60;i++)
            {
                V a=Ring(Tau*i/60),b=Ring(Tau*(i+1)/60);
                Stem(m,a*4.51f,b*4.51f,.066f,.066f,Honey,Soft);
                if(i%15<10)Stem(m,a*4.78f,b*4.78f,.036f,.036f,Gold,Hot,4);
                if(i%5!=0)continue;
                Bead(m,a*4.52f,V.one*(i%15==0?.26f:.12f),Gold,Hot);
                if(i%15==0)
                    Star(m,a*5.07f,V.Cross(a,Y)*.38f,a*.63f,White,Hot);
            }
            return m.Bake("Tide lotus / astrolabe");
        }
        static Mesh Spores(bool rising)
        {
            var m=new InkMesh();
            var random=new System.Random(828615);
            float U()=>(float)random.NextDouble();
            for(int i=0;i<(rising?109:52);i++)
            {
                float theta=Tau*U();
                V p=Ring(theta)*(rising?3+10*U():5+11*U());
                p.y=rising?U()*18:U()*5;
                float r=.055f+.14f*U();
                string c=i%5==0?Orchid:i%3==0?Mint:Gold;
                if(i%9==0)Star(m,p,V.Cross(Ring(theta),Y)*r*1.82f,Y*r*2.66f,c,Hot);
                else Bead(m,p,new V(r,r*(rising?2.05f:1.26f),r),c,Hot,4);
            }
            return m.Bake(rising?"Tide lotus / afterglow":"Tide lotus / fireflies");
        }

        public void Draw(float t,V center,float growth,float bloom,float finale,System.Action<Mesh,Matrix4x4> append)
        {
            float lift=.27f*Sin(t*1.71f)+.084f*Sin(t*2.47f);
            V socket=center+Y*(lift+.64f);
            for(int n=0;n<2;n++)
            {
                bool inside=n==1;
                int count=inside?8:11;
                for(int i=0;i<count;i++)
                {
                    float angle=360f*i/count+19*n;
                    float drift=Sin(t*1.42f+2.22f*i+n);
                    float opening=Ease(bloom,inside?.16f:0,.89f+.1f*Sin(i*1.13f));
                    float tilt=inside?64-13*growth:34-14*growth;
                    tilt=Lerp(tilt,inside?18:2,opening)+drift*2.1f;
                    var yaw=Quaternion.Euler(0,angle,0);
                    var pose=yaw*Quaternion.Euler(-tilt,0,3.43f*drift);
                    float size=inside?.78f+.03f*drift:1+.09f*Sin(i*2.51f);
                    V root=socket+yaw*Z*(inside?.58f:1.25f);
                    append(inside?inner:outer,Matrix4x4.TRS(root,pose,V.one*size));
                }
            }
            V seed=socket+Y*(7.24f+.29f*Sin(t*1.32f)+growth*.81f+1.72f*bloom);
            float pearl=(1+.08f*Sin(t*2.51f))*(1-Ease(bloom,.07f,.66f));
            if(pearl>.001f)append(heart,Matrix4x4.TRS(seed,Quaternion.Euler(0,t*34,0),V.one*pearl));
            // The celestial rings unfold into overlapping spirals of stamens.
            for(int i=0;i<2;i++)
            {
                var pose=Quaternion.Euler(0,t*(i==0?17:-21),0)*
                         Quaternion.Euler((1-bloom)*(i==0?42:-55)+7*Sin(t+i),0,0);
                float k=1+i*.23f+.24f*growth+bloom*(.24f+.37f*i);
                V hub=V.Lerp(seed,socket+Y*(2.3f+.78f*i),bloom);
                append(orbits,Matrix4x4.TRS(hub,pose,V.one*k));
            }
            append(pollen,Matrix4x4.TRS(socket+Y*(.61f+.3f*Sin(t)),Quaternion.Euler(0,t*6,0),V.one));
            if(growth>.005f || bloom>0)
            {
                float s=.31f+.57f*growth+.15f*bloom;
                append(shower,Matrix4x4.TRS(socket,Quaternion.Euler(0,-t*19,0),V.one*s));
            }
            if(finale<.27f)return;
            // From here time is local to the hatch. Delay travel until the
            // unfolded wings clear the rim, then bank away into a slow orbit.
            float f=finale;
            float splay=Ease(f,.31f,4.55f);
            if(splay<.001f)return;
            float rise=Ease(f,1,6.2f);
            float cruise=Ease(f,6.5f,15);
            float turn=Max(0,f-7)*.225f;
            float heading=turn*Rad2Deg;
            V pos=center+Y*(8.21f+10.45f*rise+10*cruise+.96f*Sin(t*2.31f-.55f));
            pos+=new V(18*(Cos(turn)-1),2.18f*Sin(turn),-18*Sin(turn))*cruise;
            var facing=Quaternion.Euler(0,heading+7*Sin(f*.79f),0);
            var bank=Quaternion.Euler(22-9*rise-12*cruise+4.2f*Cos(1.23f*f),0,15*cruise+9*Sin(.87f*f));
            V span=new V(.5f+.5f*splay,1,1)*splay;
            append(manta,Matrix4x4.TRS(pos,facing*bank,span));
        }
    }
}
