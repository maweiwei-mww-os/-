using UnityEngine;
using static UnityEngine.Mathf;
using V = UnityEngine.Vector3;

namespace ShaderLabCourse.Showcase.TradeWind
{
    // Local +Z is through the sluice. Nothing in the fixed arch intrudes into
    // the ship's 4.6 m channel below y=7.7 m. The shutter has its own pivot.
    internal static class TideArchitecture
    {
        const string Gold="F6AA32", Brass="BD5B24", Sun="FFF2A1", Ink="24304D";
        const string White="FFF2D7", Coral="ED4845", Aqua="2FD9CB", Plum="A77BEE";
        const float Tau=PI*2f;
        static readonly V X=V.right, Y=V.up, Z=V.forward;
        static V P(float x,float y,float z) => new V(x,y,z);
        static V Around(float a) => X*Cos(a)+Z*Sin(a);
        static string Stone(int c) => c==0?"FFE9BC":c==1?"FFC781":"AFB8EE";
        static string Shadow(int c) => c==0?"B77863":c==1?"C46344":"53446D";
        static string Tile(int c) => c==0?"158B80":c==1?"147387":"443C85";
        static string Light(int c) => c==0?"55D4AF":c==1?Aqua:"A487F8";
        static string Flag(int c) => c==0?Coral:c==1?"FB873D":"E559B2";
        static void Tier(InkMesh m,V p,float y,float height,float r,string paint,float end=-1,int sides=12)
            => m.Rod(p+Y*y,p+Y*(y+height),r,paint,sides,end);

        // Disks in a plane tipped toward the viewer. Elliptical orbits and
        // round halos share the same stroke width regardless of the angle.
        static void Orbit(InkMesh m,V p,V u,V v,float thickness,string paint)
        {
            V a=p+u;
            for(int i=1;i<=36;i++)
            {
                float angle=i*Tau/36;
                V b=p+Cos(angle)*u+Sin(angle)*v;
                m.Rod(a,b,thickness,paint,5);
                a=b;
            }
        }

        static void Star(InkMesh m,V p,V u,V v,string paint)
        {
            V a=p+u;
            for(int i=1;i<=8;i++)
            {
                float angle=i*Tau/8;
                V b=p+(Cos(angle)*u+Sin(angle)*v)*(i%2==0?1:.36f);
                m.Tri(a,b,p,i%2==0?Sun:paint);
                a=b;
            }
        }

        static void Crest(InkMesh m,V p,float r,bool moon)
        {
            V u=X*r, v=(Y*.84f+Z*.54f)*r;
            V front=V.Cross(v,u).normalized;
            Orbit(m,p,u,v,.066f*r,Gold);
            if(moon)
            {
                // Two arcs with coincident tips, leaving a crescent-shaped silhouette.
                V a=p+v*.9f,b=a;
                for(int i=1;i<=18;i++)
                {
                    float t=PI*i/18;
                    V c=p+.9f*(Cos(t)*v-Sin(t)*u);
                    V d=p+.9f*Cos(t)*v-.32f*Sin(t)*u;
                    if(i==1) m.Tri(a,d,c,Sun);
                    else if(i==18) m.Tri(a,b,d,Gold);
                    else m.Quad(a,b,d,c,i<11?Sun:Gold);
                    a=c;b=d;
                }
                Star(m,p+.29f*u,.36f*u,.59f*v,Gold);
                for(int i=0;i<4;i++)
                    m.Gem(p+u*Cos(i*PI*.5f)+v*Sin(i*PI*.5f),V.one*r*.105f,White,5);
                return;
            }
            m.Rod(p-front*.15f*r,p+front*.11f*r,.59f*r,Brass,20);
            m.Rod(p+front*.11f*r,p+front*.17f*r,.51f*r,Gold,20);
            m.Rod(p+front*.17f*r,p+front*.19f*r,.38f*r,Sun,20);
            for(int i=0;i<16;i++)
            {
                float a=i*Tau/16;
                V tip=u*Cos(a)+v*Sin(a), side=(-u*Sin(a)+v*Cos(a))*.153f;
                V mid=p+tip*.66f;
                m.Tri(mid-side,mid+side,p+tip*(i%2==0?1.35f:.89f),i%2==0?Gold:Sun);
            }
        }

        // Alternating glazed ribs over the onion dome, topped by a gilded needle.
        static void Dome(InkMesh m,V p,int c,float r)
        {
            Tier(m,p,-.21f*r,.23f*r,r,Gold);
            float[] radii={.92f,1.045f,.93f,.58f,.105f};
            float[] heights={0,.34f,.73f,1.05f,1.38f};
            V Band(int i,int j) => p+r*(Around(i*Tau/16)*radii[j]+Y*heights[j]);
            for(int i=0;i<16;i++)
            for(int j=0;j<4;j++)
            {
                string color=i%2==0?Tile(c):Light(c);
                m.Quad(Band(i,j),Band(i+1,j),Band(i+1,j+1),Band(i,j+1),color);
                if(i%4==0) m.Rod(Band(i,j),Band(i,j+1),r*.027f,Sun,4);
            }
            Tier(m,p,1.38f*r,.69f*r,.108f*r,Gold,.008f*r,7);
            m.Gem(p+Y*1.57f*r,V.one*.137f*r,Sun,8);
        }

        static void Lantern(InkMesh m,V p,int c,float r)
        {
            Tier(m,p,0,.31f*r,.65f*r,Ink,.81f*r,6);
            Tier(m,p,.31f*r,1.46f*r,.54f*r,Sun,.71f*r,6);
            Tier(m,p,1.77f*r,.68f*r,.99f*r,Tile(c),.25f*r,6);
            Tier(m,p,2.45f*r,.38f*r,.19f*r,Gold,.027f*r,5);
        }

        // Tangent is the horizontal axis in the arch's local plane.
        static void Vault(InkMesh m,V center,V tangent,float span,float rise,float wall,float depth,int c)
        {
            V front=V.Cross(Y,tangent);
            V Arc(int i,bool outer,int face)
            {
                float a=PI*i/18;
                float rim=outer?wall:0;
                return center+tangent*(Cos(a)*(span+rim))+Y*(Sin(a)*(rise+rim))+front*(face*depth);
            }
            for(int i=0;i<18;i++)
            {
                for(int s=-1;s<=1;s+=2)
                {
                    V a=Arc(i,false,s), b=Arc(i+1,false,s), d=Arc(i,true,s), e=Arc(i+1,true,s);
                    m.Quad(a,b,e,d,i==8||i==9?Gold:i%3==0?White:Stone(c));
                    m.Rod(a,b,.095f,Gold,5);
                    m.Rod(d,e,.092f,Tile(c),5);
                }
                m.Quad(Arc(i,false,-1),Arc(i,false,1),Arc(i+1,false,1),Arc(i+1,false,-1),Shadow(c));
                m.Quad(Arc(i,true,-1),Arc(i,true,1),Arc(i+1,true,1),Arc(i+1,true,-1),Light(c));
            }
        }

        public static Mesh Gateway(int chapter)
        {
            int c=chapter;
            var m=new InkMesh();
            // Two machined piers with enamel bands frame the traversable gap.
            for(int s=-1;s<=1;s+=2)
            {
                V p=X*(s*3.67f);
                m.Box(p+Y*.54f,P(3.22f,3.86f,5.45f),Shadow(c));
                m.Box(p+Y*2.65f,P(3.27f,.53f,5.54f),Tile(c));
                m.Box(p+Y*2.98f,P(3.23f,.15f,5.49f),Gold);
                m.Box(p+Y*4.8f,P(2.6f,3.51f,4.38f),Stone(c));
                m.Box(p+Y*6.55f,P(2.69f,.39f,4.51f),Gold);
                m.Box(p+Y*6.91f,P(2.67f,.4f,4.49f),White);
                for(int side=-1;side<=1;side+=2)
                {
                    V f=p+Z*(side*2.23f);
                    m.Box(f+Y*4.75f,P(1.28f,3.32f,.1f),Tile(c));
                    Star(m,f+Y*4.81f+Z*(side*.08f),X*.52f,Y*1.21f,Gold);
                    foreach(float y in new[]{3.41f,6.08f})
                        m.Gem(f+Y*y+Z*(side*.075f),V.one*.124f,Gold,5);
                    for(int j=-1;j<=1;j+=2)
                    {
                        V q=f+X*(j*.98f);
                        Tier(m,q,3.14f,3.19f,.215f,White,.183f,7);
                        Tier(m,q,6.16f,.24f,.292f,Gold);
                    }
                }
                V top=p+Y*7.07f;
                if(c==0)
                {
                    Tier(m,top,0,.67f,1.51f,Tile(c),1.03f,8);
                    Tier(m,top,.65f,.34f,1.09f,Gold,1.18f,8);
                    Tier(m,top,.99f,1.62f,1.18f,Light(c),.12f,8);
                    m.Gem(top+Y*2.68f,V.one*.23f,Sun,6);
                }
                else if(c==1)
                {
                    Tier(m,top,0,2.45f,1.05f,Stone(c),.79f,8);
                    Tier(m,top,1.23f,.23f,1.18f,Gold);
                    Dome(m,top+Y*2.51f,c,1.26f);
                }
                else
                {
                    Crystal(m,top,1.24f,s<0?3.63f:4.68f,s);
                    Crystal(m,top+X*s*.87f-Z*.82f,.61f,2.27f,s);
                }
                Lantern(m,p+X*(s*1.52f)+Y*3.05f-Z*1.8f,c,.55f);
            }
            Vault(m,Y*6.22f,X,2.35f,2.12f,.94f,1.76f,c);
            if(c==1)
            {
                Tier(m,V.zero,9.07f,.33f,1.68f,Stone(c));
                Dome(m,Y*9.57f,c,1.82f);
            }
            else
            {
                Tier(m,V.zero,9.07f,.34f,1.12f,Gold,.81f,8);
                Crest(m,Y*11.15f,1.99f,c==2);
            }
            return m.Bake("Tide Court / open gate");
        }

        public static Mesh Doors(int chapter)
        {
            int c=chapter;
            var m=new InkMesh();
            for(int s=-1;s<=1;s+=2)
            {
                V p=X*(s*1.19f);
                m.Box(p+Y*5.6f,P(2.36f,5.48f,.43f),Tile(c));
                m.Box(p+Y*5.59f,P(1.86f,4.98f,.51f),Light(c));
                m.Box(p+Y*5.59f,P(1.64f,4.76f,.54f),Tile(c));
                for(int j=-1;j<=1;j+=2)
                {
                    V q=p+X*j*.996f;
                    m.Box(q+Y*5.58f,P(.1f,5.38f,.59f),Gold);
                    for(int k=0;k<5;k++)
                        m.Gem(q+Y*(3.46f+k*1.065f)-Z*.27f,V.one*.105f,Sun,6);
                }
                for(int j=0;j<3;j++)
                    Star(m,p-Z*.296f+Y*(4.07f+j*1.55f),X*.49f,Y*.62f,Light(c));
            }
            m.Box(Y*5.46f,P(4.74f,.42f,.63f),Brass);
            m.Box(Y*5.46f,P(4.74f,.22f,.65f),Gold);
            V hub=Y*5.46f-Z*.31f;
            m.Rod(hub,hub-Z*.16f,1.09f,Gold,8);
            m.Rod(hub-Z*.16f,hub-Z*.21f,.91f,Ink,8);
            Star(m,hub-Z*.23f,X*.67f,Y*.77f,Gold);
            m.Gem(hub-Z*.24f,P(.25f,.25f,.18f),Flag(c),7);
            return m.Bake("Tide Court / lock");
        }

        static void Crystal(InkMesh m,V p,float radius,float h,float tilt)
        {
            V toe=p-Y*.22f;
            V tip=p+Y*h+X*tilt*h*.23f;
            V Knuckle(int i) => V.Lerp(p,tip,.68f+.09f*Sin(i*Tau/6))+radius*Around(i*Tau/6)*.77f;
            for(int i=0;i<6;i++)
            {
                V a=Knuckle(i), b=Knuckle(i+1);
                V u=toe+Around(i*Tau/6)*radius, v=toe+Around((i+1)*Tau/6)*radius;
                m.Tri(a,b,tip,i%2==0?"DBCCFF":Plum);
                m.Tri(u,a,b,i%2==0?"795AD0":"B28AF6");
                m.Tri(u,b,v,i%2==0?"9660D2":"6253AC");
            }
        }

        static void Tree(InkMesh m,V p,float size,int c)
        {
            V trunk=p+Y*size*.74f+X*.27f;
            m.Rod(p-Y*.23f,trunk,.074f*size,"794343",7,.038f*size);
            for(int i=0;i<7;i++)
            {
                float a=i*Tau/7;
                V crown=trunk+size*(Around(a)*.29f+Y*(.05f+Sin(a*3)*.14f));
                m.Rod(V.Lerp(p,trunk,.59f),crown,.036f*size,"804148",5,.018f*size);
                string leaves=c==0?(i%2==0?"F45450":"E3354F"):(i%2==0?"FFAC29":"F36A29");
                m.Gem(crown,P(.33f,.27f,.31f)*size,leaves,7);
                m.Gem(crown+Y*.15f*size,P(.22f,.17f,.22f)*size,c==0?"FF897D":"FFE06C",6);
            }
            m.Gem(trunk+Y*.26f*size,P(.31f,.32f,.28f)*size,c==0?"FF6666":"FFB731",8);
        }

        // Broken, pointed karst suspended below a clean cut-stone deck.
        static void Rock(InkMesh m,V deck,float r,int c)
        {
            V Foot(int i) => deck+Around(i*Tau/12)*r;
            V Belt(int i)
            {
                float a=i*Tau/12;
                return deck+r*(Around(a)*(.77f+.1f*Sin(a*3))-Y*(.53f+.17f*Cos(a*5)));
            }
            for(int i=0;i<12;i++)
            {
                V a=Foot(i), b=Foot(i+1), d=Belt(i), e=Belt(i+1);
                V tip=deck-r*(Y*1.35f+X*.12f);
                m.Tri(a,b,d,i%3==0?Stone(c):Shadow(c));
                m.Tri(b,e,d,i%2==0?Shadow(c):Tile(c));
                m.Tri(d,e,tip,i%3==0?Ink:Shadow(c));
                if(i%3==1)
                    m.Gem(V.Lerp(tip,e,.73f),P(.15f,.43f,.13f)*r,Tile(c),6);
            }
            Tier(m,deck,-.62f,.24f,r*1.014f,Gold);
            Tier(m,deck,-.38f,.34f,r*1.07f,Stone(c));
            Tier(m,deck,-.04f,.04f,r,Light(c));
        }

        static void Waterfall(InkMesh m,V p,float width)
        {
            for(int k=0;k<10;k++)
            {
                float offset=(k-4.5f)*width/10;
                V a=p+X*offset;
                V b=a-Z*(.51f+.19f*Cos(k*3.1f))-Y*.32f;
                V d=b-Z*.61f+X*offset*.23f;
                d.y=-.46f;
                V side=X*width*.066f;
                m.Quad(a-side,a+side,b+side,b-side,"D7FFF0");
                m.Quad(b-side,b+side,d+side*1.3f,d-side*1.3f,k%3==1?"CBFFF4":"52E4E0");
                m.Tri(b-side-Z*.03f,b+side-Z*.03f,V.Lerp(b,d,.33f+.27f*Sin(k*4))-Z*.08f,White);
                m.Gem(d+Y*.68f,V.one*(.44f+.13f*Sin(k*6)),White,5);
            }
        }

        internal static void SunGarden(InkMesh m,V p,int c)
        {
            // A spiral walk, open on the side facing the player.
            Tier(m,p,0,2.54f,2.16f,Stone(c),1.85f);
            Tier(m,p,2.54f,.34f,2.54f,Tile(c));
            Tier(m,p,2.88f,.22f,2.69f,Gold);
            for(int i=0;i<21;i++)
            {
                float a=-PI*.79f+i*.153f;
                V q=p+Around(a)*2.67f;
                float h=.07f+i*.15f;
                m.Box(q+Y*(h*.5f),P(1.44f,h,.54f),i%3==0?Stone(c):White,-a*Rad2Deg);
                if(i%5==0) Lantern(m,q+Around(a)*.57f+Y*h,c,.25f);
            }
            for(int i=0;i<8;i++)
            {
                V q=p+Around(i*PI*.25f)*1.85f;
                Tier(m,q,3.1f,.22f,.37f,Brass);
                Tier(m,q,3.32f,2.97f,.226f,White,.174f,7);
                Tier(m,q,6.29f,.27f,.34f,Gold);
            }
            Tier(m,p,6.56f,.33f,2.73f,Stone(c),3.04f,8);
            Tier(m,p,6.89f,.28f,3.17f,Tile(c),3.04f,8);
            Tier(m,p,7.17f,1.22f,3.04f,Light(c),1.09f,8);
            Tier(m,p,8.39f,.26f,1.09f,Gold,.91f,8);
            Crest(m,p+Y*10.11f,1.48f,false);
            Tree(m,p-X*2.33f-Z*1.98f,3.23f,c);
            Tree(m,p+Z*2.78f+X*.49f,2.81f,c);
        }

        internal static void Palace(InkMesh m,V p,int c)
        {
            Tier(m,p,0,.38f,2.97f,Tile(c));
            Tier(m,p,.38f,3.98f,2.43f,Stone(c));
            Tier(m,p,4.36f,.33f,2.66f,Gold);
            for(int i=0;i<12;i++)
            {
                float a=(i+.5f)*Tau/12;
                V q=p+Around(a)*2.36f;
                m.Box(q+Y*2.14f,P(.87f,2.38f,.17f),Tile(c),90-a*Rad2Deg);
                m.Gem(q+Y*3.32f,P(.46f,.65f,.46f),Tile(c),6);
                Tier(m,p+Around(i*Tau/12)*2.44f,.39f,3.91f,.14f,White);
            }
            Dome(m,p+Y*5.17f,c,2.62f);
            V tower=p-X*2.38f+Z*1.66f;
            Tier(m,tower,0,6.09f,.69f,White,.52f,8);
            Tier(m,tower,6.09f,.46f,.89f,Gold);
            Dome(m,tower+Y*6.68f,c,.84f);
            Tree(m,p+X*1.71f-Z*2.49f,2.89f,c);
            Waterfall(m,p-Z*3.35f+Y*.04f,2.09f);
        }

        internal static void Observatory(InkMesh m,V p,int c)
        {
            Tier(m,p,0,.45f,3.08f,Tile(c));
            Tier(m,p,.45f,2.05f,2.46f,Shadow(c),1.42f);
            Tier(m,p,2.5f,.37f,1.56f,Gold,2.33f);
            Tier(m,p,2.87f,.69f,2.33f,Tile(c),2.57f);
            V hub=p+Y*6.96f;
            Orbit(m,hub,X*3.61f,P(0,3.17f,1.72f),.14f,Gold);
            Orbit(m,hub,P(3.67f,1.94f,0),Z*4.12f,.102f,Sun);
            Orbit(m,hub,P(2.58f,-2.27f,0),P(1.26f,1.45f,2.69f),.114f,Gold);
            m.Gem(hub,V.one*1.69f,"8260D8",12);
            Orbit(m,hub,X*2.17f,Z*2.17f,.086f,Aqua);
            for(int i=0;i<10;i++)
            {
                float a=i*Tau/10;
                V planet=hub+P(3.67f,1.94f,0)*Cos(a)+Z*4.12f*Sin(a);
                m.Gem(planet,V.one*(i%3==0?.34f:.178f),i%2==0?Sun:Aqua,6);
                Crystal(m,p+Around(a)*2.87f,.69f,1.8f+1.18f*Cos(3*a),Cos(a));
            }
            Star(m,hub-Z*1.91f,X*.78f,Y*1.27f,Gold);
        }

        public static Mesh Landmarks(int chapter,int size)
        {
            int c=chapter;
            var m=new InkMesh();
            float edge=size*3f;
            V p=P(-edge-4.3f,c==2?4.04f:3.22f,edge-5);
            Rock(m,p,3.63f,c);
            if(c==0) SunGarden(m,p,c);
            else if(c==1) Palace(m,p,c);
            else Observatory(m,p,c);

            V annex=p-Z*9f-X*1.12f;
            Rock(m,annex,2.21f,c);
            if(c==2)
            {
                for(int k=-1;k<=1;k++)
                    Crystal(m,annex+X*k+Z*Abs(k)*.61f,.84f,k==0?4.16f:2.07f,k);
            }
            else
            {
                Tree(m,annex-X*.46f,3.59f,c);
                Lantern(m,annex+X*1.19f,c,.53f);
                if(c==1)
                {
                    V mid=(p+annex)*.5f;
                    V dir=(p-annex).normalized;
                    Vault(m,mid-Y*2.32f,dir,2.44f,1.87f,.36f,.84f,c);
                    m.Box(mid-Y*.04f,P(1.8f,.23f,5.18f),White,Atan2(dir.x,dir.z)*Rad2Deg);
                    Waterfall(m,annex-Z*1.96f,1.52f);
                }
            }
            V isle=P(-edge+5.4f,2.55f,edge+4.1f);
            Rock(m,isle,1.93f,c);
            if(c==2)
            {
                Crystal(m,isle,1.24f,4.29f,-1);
                Star(m,isle+Y*5.19f-X,X*.62f,Y*.83f,Gold);
            }
            else Tree(m,isle,3.69f,c);
            return m.Bake("Tide Court / suspended gardens");
        }
    }
}
