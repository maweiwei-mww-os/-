using UnityEngine;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector3;

namespace ShaderLabCourse.Showcase.TradeWind
{
    // The post boat, balloons and terns fly fixed world routes, including when
    // viewed from the clifftop. The screw is the only separate part on the ship.
    internal sealed class SkyDrifters : System.IDisposable
    {
        const string Ink="1B263D", Sea="114D62", Teal="147D85", Brass="F7A52B",
            Sun="FFD45B", Coral="E84331", Orange="FF802D", Wine="942C39",
            Canvas="FFF1CC", Paper="FFFCE7", Glow="FFE889", Wood="9D5539";
        const float Lamp=-1.5f,Tau=2*PI;
        static readonly V X=V.right,Y=V.up,Z=V.forward;
        static readonly V ScrewAxis=new V(-5.38f,-5.62f,0);
        readonly Mesh mail=PostBoat(),screw=Screw();
        readonly Mesh[] balloons={Balloon(Coral,Orange),Balloon(Teal,Sea),Balloon("93415F","DD5855")};
        readonly Mesh[] birds={Formation(7),Formation(5)};

        // Each station is x, height of the centre line, radius. The forebody
        // stays broad like a pilot whale. A raised, slender tail carries the fins.
        static readonly V[] Stations={
            new V(-9,.92f,.36f),new V(-7.5f,.66f,1.07f),new V(-6.7f,.42f,1.61f),
            new V(-5.3f,.22f,2.5f),new V(-4.4f,.12f,2.96f),new V(-3.94f,.09f,3.14f),
            new V(-2.65f,.025f,3.57f),new V(-2.4f,0,3.63f),new V(-.25f,0,3.84f),
            new V(1.9f,0,3.81f),new V(2.15f,0,3.78f),new V(3.58f,0,3.62f),
            new V(4.06f,0,3.54f),new V(5.4f,0,3.29f),new V(6.85f,0,2.84f),
            new V(7.92f,-.04f,2.1f),new V(8.64f,-.15f,1.16f),new V(8.95f,-.18f,.44f)
        };
        static readonly string[] Bands={Teal,Brass,Coral,Orange,Canvas,Coral,Sun,Orange,
            Orange,Sun,Coral,Canvas,Orange,Coral,Coral,Orange,Brass};
        static V Ring(int k,int i)
        {
            V p=Stations[k];
            float a=i*Tau/20;
            return new V(p.x,p.y+p.z*Sin(a),p.z*.86f*Cos(a));
        }

        static Mesh PostBoat()
        {
            var m=new InkMesh();
            for(int k=0;k<Bands.Length;k++)
            for(int j=0;j<20;j++)
            {
                string cloth=j<10?Bands[k]:j==10 || j==19?Sea:
                    j==11 || j==18?Brass:Canvas;
                if(j==4 || j==5)cloth=k<2?Sea:Coral;
                m.Quad(Ring(k,j),Ring(k,j+1),Ring(k+1,j+1),Ring(k+1,j),cloth);
                if(k==0)m.Tri(Ring(k,j),Ring(k,j+1),new V(-9.2f,.94f,0),Sea);
                if(k==Bands.Length-1)m.Tri(Ring(k+1,j),Ring(k+1,j+1),new V(9.02f,-.18f,0),Brass);
            }
            // Fin keels catch the sun on one side and cast a triangular shade on the other.
            void Fin(V root,V heel,V elbow,V tip,V keel)
            {
                m.Tri(root,elbow,keel,Teal);
                m.Tri(root,keel,heel,Sea);
                m.Tri(elbow,tip,keel,Sea);
                m.Tri(tip,heel,keel,Ink);
                m.Tri(root,heel,elbow,Sea);
                m.Tri(elbow,heel,tip,Teal);
                m.Rod(elbow,tip,.088f,Sun,4,.044f);
            }
            Fin(new V(.6f,3.5f,0),new V(-3.1f,3.18f,0),new V(-1.7f,4.8f,0),
                new V(-3.57f,5.14f,0),new V(-1.5f,4,.32f));
            for(int s=-1;s<=1;s+=2)
            {
                // A forked caudal rudder and swept, gilt-tipped flippers.
                V tail=new V(-8,.84f,0);
                Fin(tail+X*.81f,tail-X*1.65f,tail+new V(-2,2.23f*s,0),
                    tail+new V(-4.55f,3.14f*s,0),tail+new V(-1.42f,1.21f*s,.44f));
                Fin(new V(1.32f,-1.47f,s*2.62f),new V(-1.42f,-1.44f,s*2.65f),
                    new V(-1.34f,-1.16f,s*5.24f),new V(-4.56f,-.67f,s*6.56f),
                    new V(-1.5f,-.86f,s*4));
                // Enamel eyes and the coach service's winged letter roundel.
                V eye=new V(6.16f,.42f,2.59f*s);
                m.Gem(eye,new V(.63f,.63f,.21f),Sun,10);
                m.Gem(eye+Z*(s*.106f),new V(.48f,.48f,.2f),Ink,10);
                m.Gem(eye+Z*(s*.31f)+X*.11f+Y*.12f,V.one*.142f,Paper,6);
                V hub=new V(-.25f,.53f,s*3.25f);
                V front=hub+Z*(s*.135f);
                m.Rod(hub-Z*(s*.31f),front,1.46f,Brass,18);
                m.Rod(front,front+Z*(s*.046f),1.3f,Sea,18);
                V envelope=front+Z*(s*.082f);
                V a=envelope-X*.94f,b=envelope+X*.94f;
                m.Quad(a-Y*.56f,b-Y*.56f,b+Y*.56f,a+Y*.56f,Paper);
                m.Tri(a+Y*.56f+Z*(s*.03f),b+Y*.56f+Z*(s*.03f),
                    envelope-Y*.27f+Z*(s*.03f),Coral);
                m.Tri(a+Y*.56f+Z*(s*.055f),b+Y*.56f+Z*(s*.055f),
                    envelope-Y*.033f+Z*(s*.055f),Sun);
                // Cables from the envelope's hard points to the varnished deck.
                for(int k=0;k<4;k++)
                {
                    V anchor=new V(-2.72f+k*1.84f,-5.01f,s*1.12f);
                    V canopy=Ring(6+2*k,s>0?18:12);
                    m.Rod(anchor,canopy,.047f,Ink,4);
                    if(k==0 || k==3)m.Rod(anchor,Ring(k==0?3:14,s>0?18:12),.057f,Ink,4);
                }
            }
            Cabin(m);
            return m.Bake("Cloud post / the tangerine whale");
        }

        static void Cabin(InkMesh m)
        {
            V deck=new V(.1f,-5.75f,0);
            m.Box(deck,new V(7.05f,1.37f,2.08f),Wood);
            m.Box(deck+Y*.69f,new V(7.7f,.18f,2.42f),Brass);
            m.Box(deck-Y*.48f,new V(7.38f,.54f,2.23f),Sea);
            m.Box(deck-Y*.81f,new V(6.1f,.17f,1.83f),Ink);
            m.Box(deck+X*2+Y*1.12f,new V(2.03f,.73f,1.56f),Teal);
            m.Box(deck+X*2+Y*1.53f,new V(2.35f,.19f,1.88f),Wine);
            for(int s=-1;s<=1;s+=2)
            {
                V rail=deck+Z*(s*1.05f);
                for(int j=0;j<6;j++)
                {
                    V p=rail+X*(j*1.052f-2.6f)+Y*.18f;
                    m.Quad(p-X*.35f-Y*.26f,p+X*.35f-Y*.26f,p+X*.35f+Y*.26f,
                           p-X*.35f+Y*.26f,j==1||j==4?Ink:Glow,Lamp);
                }
                m.Tri(rail+X*3.51f+Y*.75f,rail+X*3.51f-Y*.67f,deck+X*4.71f+Y*1.1f,Sea);
                m.Rod(rail+X*3.5f+Y*.73f,deck+X*4.71f+Y*1.1f,.098f,Sun,5);
                m.Rod(rail-X*3.43f,deck-X*4.8f+Y*.13f,.15f,Ink,5);
            }
            m.Rod(deck-X*3.34f+Y*.13f,ScrewAxis,.31f,Brass,7,.15f);
            V stack=deck-X*3.35f+Y*.7f;
            V chimney=stack+Y*1.79f-X*1.73f;
            m.Rod(stack,chimney,.37f,Wine,8,.44f);
            m.Rod(chimney-Y*.15f,chimney+Y*.22f,.53f,Brass,8);
            m.Rod(chimney+Y*.22f,chimney+Y*.24f,.4f,Ink,8);
            // Four flecks of steam. The existing streamer weights displace them
            // progressively farther from the stack without an extra draw.
            for(int k=0;k<4;k++)
            {
                V puff=chimney+Y*(.54f+k*.39f)-X*(.29f+.64f*k+.105f*k*k);
                float r=.204f+k*.117f, sway=2.19f+.78f*k;
                for(int j=0;j<6;j++)
                {
                    V A(float u)=>puff+r*(X*Cos(u)*1.33f+Y*Sin(u)*.8f);
                    V a=A(j*Tau/6),b=A((j+1)*Tau/6);
                    string steam=j<3?"FFF6DC":"D9E8E9";
                    m.Tri(a,b,puff+Z*r,steam,sway);
                    m.Tri(a,b,puff-Z*r,steam,sway);
                }
            }
            // The flag uses the same cloth weights as the mainsail.
            V mast=new V(4.64f,5.27f,0);
            m.Rod(mast-Y*2.1f,mast,.055f,Ink,4);
            m.Gem(mast,V.one*.152f,Sun,5);
            V mid=mast-X*1.4f-Y*.58f;
            m.Face(mast,mast-Y*1.04f,mid,Coral,0,0,.57f);
            m.Face(mast,mid,mast-X*2.65f,Canvas,0,.57f,1.32f);
            m.Face(mast-Y*1.04f,mid,mast-X*2.65f-Y*1.04f,Coral,0,.57f,1.32f);
        }

        static Mesh Screw()
        {
            var m=new InkMesh();
            for(int i=0;i<3;i++)
            {
                float a=i*Tau/3;
                V u=Y*Cos(a)+Z*Sin(a),v=Z*Cos(a)-Y*Sin(a);
                V blade=u*1.43f+v*.3f;
                m.Quad(-v*.118f,v*.14f,blade+v*.31f+X*.07f,blade-v*.31f-X*.07f,Sea);
                m.Quad(blade-v*.31f-X*.07f,blade+v*.31f+X*.07f,
                    blade+v*.21f+u*.39f,blade-v*.21f+u*.39f,Sun);
            }
            m.Gem(V.zero,V.one*.31f,Coral);
            return m.Bake("Cloud post / brass propeller");
        }

        static Mesh Balloon(string red,string ochre)
        {
            var m=new InkMesh();
            Vector2[] rows={new Vector2(.47f,-4.05f),new Vector2(1,-3.47f),
                new Vector2(2.63f,-1.38f),new Vector2(3.15f,-.17f),new Vector2(3.27f,.81f),
                new Vector2(2.87f,2.37f),new Vector2(1.82f,3.41f),new Vector2(.61f,3.87f)};
            V P(int k,int j)
            {
                float a=j*Tau/16;
                return Y*rows[k].y+(X*Cos(a)+Z*Sin(a))*rows[k].x;
            }
            for(int j=0;j<16;j++)
            {
                for(int k=0;k<rows.Length-1;k++)
                {
                    string color=k==0 || k==6?ochre:k==2?Brass:
                        k==3?(j%2==0?Sea:Teal):j%2==0?Canvas:red;
                    m.Quad(P(k,j),P(k,j+1),P(k+1,j+1),P(k+1,j),color);
                }
                m.Tri(P(7,j),P(7,j+1),Y*3.94f,Brass);
                if(j%4==1)m.Rod(P(1,j),P(0,j)-Y*1.51f,.05f,Ink,4);
            }
            m.Rod(-Y*6.68f,-Y*5.54f,.64f,Wood,8,.81f);
            m.Rod(-Y*5.59f,-Y*5.32f,.86f,Brass,8);
            for(int j=0;j<4;j++)m.Tri(P(0,j*4),P(0,j*4+4),-Y*5.03f,Glow,Lamp);
            return m.Bake("Fair wind / "+red);
        }

        static Mesh Formation(int count)
        {
            var m=new InkMesh();
            for(int k=0;k<count;k++)
            {
                int row=(k+1)/2;
                int side=k%2==0?1:-1;
                V p=new V(-row*2.92f+.62f*Sin(k*4.3f),.7f*Sin(k*2.14f),side*row*3.49f);
                float r=.92f+.18f*Cos(k*1.52f);
                m.Gem(p,new V(.53f,.129f,.14f)*r,Paper,4);
                for(int sign=-1;sign<=1;sign+=2)
                {
                    V span=Z*(sign*r);
                    V wrist=p+X*.24f+Y*(.19f+.18f*Sin(k*2.64f))+span*.64f;
                    V elbow=wrist-X*.58f;
                    V tip=p-X*.37f+span*1.45f+Y*(.2f*Cos(k*2.64f));
                    float flex=5.82f+.46f*Cos(k*3.4f);
                    m.Face(p+X*.21f,wrist,elbow,Canvas,5,5.37f,5.37f);
                    m.Face(p+X*.21f,elbow,p-X*.32f,Canvas,5,5.37f,5);
                    m.Face(wrist,tip,elbow,Ink,5.37f,flex,5.37f);
                    m.Tri(p-X*.28f,p-X*.83f+span*.27f,p-X*.54f,Sea);
                }
            }
            return m.Bake("Strait terns / "+count);
        }

        public void Draw(float time,float storm,System.Action<Mesh,Matrix4x4> emit,Vector4 wave)
        {
            // Broadside over the water city during the first fifteen seconds.
            float a=.039f*time-.36f;
            var p=new V(-104+65*Sin(a),50+3.1f*Sin(.115f*time)+1.3f*Cos(.043f*time),40+27*Cos(a));
            float yaw=Atan2(27*Sin(a),65*Cos(a))*Rad2Deg;
            float bank=4*Sin(a)+storm*5*Sin(.86f*time);
            var pose=Matrix4x4.TRS(p,Quaternion.Euler(bank,yaw,2.35f*Cos(.115f*time)),V.one);
            emit(mail,pose);
            emit(screw,pose*Matrix4x4.TRS(ScrewAxis,Quaternion.Euler(515*time,0,0),V.one));
            for(int i=0;i<3;i++)
            {
                V centre=i==0?new V(-187,42,36):i==1?new V(-204,61,74):new V(-72,54,136);
                float f=time*(.078f+.009f*i)+2.3f*i;
                centre+=new V(6*Sin(f),3.2f*Sin(1.84f*f),4*Cos(f));
                var tilt=Quaternion.Euler(3*Cos(2*f),31*i+time*2,(4+storm*8)*Sin(f*3));
                emit(balloons[i],Matrix4x4.TRS(centre,tilt,V.one*(1.22f-i*.12f)));
            }
            // Both wings on every bird animate in the vertex stage. A whole V
            // costs one submission, even when the flock crosses the mirror.
            for(int i=0;i<2;i++)
            {
                float f=i==0?time*.076f-.72f:time*.067f+2.52f;
                float h=i==0?27:46;
                var centre=new V(-91+105*Sin(f),h+4*Cos(f*3)-storm*5,-44+24*Cos(f)+i*103);
                float arrival=wave.z-Vector2.Distance(new Vector2(centre.x,centre.z),new Vector2(wave.x,wave.y));
                float scatter=wave.w*SmoothStep(0,1,InverseLerp(-3,17,arrival))*
                    (1-SmoothStep(0,1,InverseLerp(20,85,arrival)));
                centre.y+=12*scatter;
                float turn=30*scatter+Atan2(24*Sin(f),105*Cos(f))*Rad2Deg;
                var rotation=Quaternion.Euler(13*Sin(f),turn,-6*Sin(f*3));
                emit(birds[i],Matrix4x4.TRS(centre,rotation,V.one));
            }
        }

        static void Free(Mesh mesh)
        {
            if(!mesh)return;
            if(Application.isPlaying) Object.Destroy(mesh); else Object.DestroyImmediate(mesh);
        }
        public void Dispose()
        {
            Free(mail); Free(screw);
            foreach(var m in balloons) Free(m);
            foreach(var m in birds) Free(m);
        }
    }
}
