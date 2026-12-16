using UnityEngine;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector3;
using Q=UnityEngine.Quaternion;

namespace ShaderLabCourse.Showcase.TradeWind
{
    // Rui, the post runner. All joints are rigid ink stamps. Y is up, Z is forward.
    internal sealed class Wayfarer : System.IDisposable
    {
        const string Ink="131934",Indigo="24356C",Blue="275DA1",Cyan="32CBCD",White="FFF0CF",
            Gold="FFBD42",Brass="BD5B21",Skin="F39259",Light="FFC088",Shadow="AC4832",
            Hide="6F322B",Leather="AA4C2B",Red="EE3322",Wine="921D32",Orange="FF7025",
            Ice="BFEBEB",Silver="F7F3D3",Slate="527894",Steel="284369";
        static readonly V X=V.right,Y=V.up,Z=V.forward;
        readonly System.Collections.Generic.List<Mesh> owned=new System.Collections.Generic.List<Mesh>(18);
        readonly Mesh coat,head,thigh,shin,shoe,sleeve,glove,tail,tip,kite;
        float air,grab,fly,previous=-1;

        public Wayfarer()
        {
            coat=Make(Uniform); head=Make(Portrait); thigh=Make(Trousers); shin=Make(Boot);
            shoe=Make(Shoe); sleeve=Make(Sleeve); glove=Make(Glove);
            tail=Make(m=>Ribbon(m,false)); tip=Make(m=>Ribbon(m,true)); kite=Make(Kite);
        }
        Mesh Make(System.Action<InkMesh> paint)
        {
            var m=new InkMesh();
            paint(m);
            var result=m.Bake("Wayfarer / "+paint.Method.Name);
            owned.Add(result);
            return result;
        }
        public void Dispose()
        {
            foreach(var m in owned)
            {
                if(!m) continue;
                if(Application.isPlaying) Object.Destroy(m); else Object.DestroyImmediate(m);
            }
            owned.Clear();
        }

        // Tailored oval rings. Each station stores half-width, height, half-depth.
        static void Band(InkMesh m,V bottom,V top,string pigment,float lower=0,float upper=0,int sides=12)
        {
            V Point(int i,V p,float z)
            {
                float a=2*PI*(i+.5f)/sides;
                return new V(Sin(a)*p.x,p.y,Cos(a)*p.z+z);
            }
            for(int i=0;i<sides;i++)
            {
                var a=Point(i,bottom,lower); var b=Point(i+1,bottom,lower);
                var c=Point(i+1,top,upper); var d=Point(i,top,upper);
                m.Quad(a,b,c,d,pigment);
                if(bottom.x>0) m.Tri(a,b,bottom.y*Y+lower*Z,pigment);
                if(top.x>0) m.Tri(c,d,top.y*Y+upper*Z,pigment);
            }
        }

        static void Portrait(InkMesh m)
        {
            // Broad cheeks taper into a short chin. Leave a flat centre facet for the mouth.
            Band(m,new V(.114f,-.365f,.109f),new V(.343f,-.214f,.3f),Skin,.115f,.064f);
            Band(m,new V(.343f,-.214f,.3f),new V(.391f,.049f,.355f),Light,.064f,.05f);
            Band(m,new V(.391f,.049f,.355f),new V(.3f,.345f,.317f),Light,.05f,.02f);
            m.Gem(new V(0,-.117f,.385f),new V(.039f,.038f,.039f),Skin);
            m.Rod(new V(-.068f,-.19f,.362f),new V(.034f,-.196f,.361f),.011f,Shadow);
            m.Rod(new V(.034f,-.196f,.361f),new V(.1f,-.164f,.363f),.012f,Shadow,5,.005f);
            // Layered swept silver hair over dark blue undercut.
            m.Gem(new V(0,.097f,-.087f),new V(.503f,.484f,.462f),Steel,12);
            m.Gem(new V(0,.237f,-.051f),new V(.502f,.36f,.465f),Ice,12);
            for(int i=-3;i<=3;i++)
            {
                float a=i*.43f;
                var root=new V(Sin(a)*.311f,.24f,-Cos(a)*.34f);
                m.Rod(root,root+new V(.07f+Sin(a)*.053f,-.507f+.024f*Cos(i*2f),-.122f),.163f,Slate,6,.014f);
                m.Rod(root+.087f*Y,root+new V(.126f,-.354f+.059f*Sin(i*3.5f),-.225f),.153f,i%2==0?Ice:"87BACB",6,0);
            }
            for(int s=-1;s<=1;s+=2)
            {
                V ear=new V(s*.389f,-.09f,.012f);
                m.Gem(ear,new V(.074f,.115f,.082f),Skin);
                m.Gem(ear+new V(s*.036f,-.088f,.029f),V.one*.042f,Gold);
                if(s<0)m.Rod(ear-.098f*Y,ear-.203f*Y,.036f,Cyan,5,.002f);
                var eye=new V(.151f*s,-.065f,.356f);
                m.Gem(eye,new V(.104f,.106f,.045f),Ink,10);
                m.Gem(eye+new V(0,-.012f,.012f),new V(.101f,.087f,.047f),"FFF9EF",10);
                V iris=eye+new V(-.009f*s,-.006f,.055f);
                m.Gem(iris,new V(.059f,.079f,.022f),Ink,9);
                m.Gem(iris+new V(0,-.03f,.014f),new V(.046f,.041f,.016f),"D87C28");
                m.Gem(iris+new V(-.014f,.022f,.022f),V.one*.021f,White);
                m.Rod(eye+new V(-s*.067f,.112f,.036f),eye+new V(.104f*s,.154f,-.03f),.024f,Steel,5,.012f);
                for(int j=0;j<3;j++)
                    m.Gem(eye+new V(s*(.054f+.028f*j),-.085f+.011f*(j%2),-.031f-.016f*j),V.one*.011f,Shadow,5);
                m.Rod(new V(.358f*s,.182f,.191f),new V(s*.4f,-.137f,.182f),.115f,Slate,5,.012f);
                m.Rod(new V(.294f*s,.278f,.214f),new V(s*.365f,.018f,.259f),.13f,Ice,5,.021f);
            }
            // Swept forelock and a windward cowlick.
            m.Rod(new V(.16f,.299f,.295f),new V(-.255f,.037f,.41f),.169f,Ice,7,.003f);
            m.Rod(new V(.149f,.321f,.348f),new V(-.06f,.086f,.426f),.112f,Silver,6,.012f);
            m.Rod(new V(-.137f,.389f,.076f),new V(.316f,.581f,-.192f),.134f,Silver,7,.008f);
            m.Rod(new V(-.074f,.399f,-.054f),new V(.164f,.61f,-.296f),.093f,Ice,6,.001f);
            // Leather goggle band and two faceted, sunlit green lenses.
            Band(m,new V(.485f,.203f,.493f),new V(.467f,.291f,.48f),Hide,-.056f,-.066f);
            m.Rod(new V(-.135f,.295f,.46f),new V(.135f,.295f,.46f),.041f,Brass);
            for(int s=-1;s<=1;s+=2)
            {
                var c=new V(.191f*s,.298f,.387f);
                var n=new V(.246f*s,.34f,.913f);
                m.Rod(c-.12f*n,c+.012f*n,.194f,Ink,12,.185f);
                m.Rod(c,c+.053f*n,.179f,Gold,12,.177f);
                m.Rod(c+.052f*n,c+.067f*n,.146f,Ink,12,.144f);
                m.Rod(c+.066f*n,c+.079f*n,.129f,"16668A",12,.124f);
                m.Rod(c+.086f*n-X*.086f-Y*.041f,c+.086f*n+X*.038f+Y*.083f,.022f,"67EAE2",5,.012f);
                m.Gem(c+.089f*n+new V(-.043f,.063f,0),V.one*.026f,White);
                m.Gem(new V(.473f*s,.23f,.035f),V.one*.051f,Gold);
            }
        }

        static void Uniform(InkMesh m)
        {
            m.Gem(V.zero,new V(.386f,.236f,.254f),Ink,10);
            Band(m,new V(.431f,-.076f,.323f),new V(.307f,.207f,.241f),Indigo);
            Band(m,new V(.431f,-.082f,.324f),new V(.425f,-.037f,.317f),Gold);
            Band(m,new V(.322f,.14f,.249f),new V(.44f,.672f,.294f),Blue);
            Band(m,new V(.44f,.67f,.294f),new V(.273f,.875f,.22f),Indigo);
            Band(m,new V(.364f,.07f,.29f),new V(.338f,.208f,.266f),Hide);
            m.Box(new V(0,.14f,.278f),new V(.188f,.123f,.042f),Gold);
            m.Box(new V(0,.14f,.306f),new V(.106f,.062f,.022f),Hide);
            for(int s=-1;s<=1;s+=2)
            {
                m.Tri(new V(.39f*s,.764f,.147f),new V(.198f*s,.832f,.218f),new V(0,.355f,.29f),White);
                m.Rod(new V(.377f*s,.759f,.166f),new V(0,.348f,.293f),.023f,Cyan);
                for(int j=0;j<3;j++)
                    m.Gem(new V(.129f*s,.297f+.116f*j,.248f+.012f*j),V.one*.034f,Gold);
            }
            m.Rod(new V(-.31f,.793f,.207f),new V(.29f,.122f,.244f),.065f,Hide,7);
            m.Box(new V(.031f,.423f,.303f),new V(.093f,.111f,.034f),Brass);
            // Brass compass on the waxed mailbag. The rolled chart catches the light from behind.
            var bag=new V(-.088f,.401f,-.299f);
            m.Box(bag,new V(.559f,.521f,.262f),Hide);
            m.Box(bag-.046f*Z,new V(.513f,.475f,.218f),Leather);
            m.Box(bag+.138f*Y-.138f*Z,new V(.574f,.228f,.071f),"D7762C");
            for(int s=-1;s<=1;s+=2)
                m.Box(bag+.205f*s*X-.151f*Z,new V(.057f,.436f,.073f),Hide);
            var pin=bag-.185f*Z;
            m.Rod(pin,pin-.036f*Z,.139f,Gold,10);
            m.Rod(pin-.031f*Z,pin-.051f*Z,.109f,Indigo,10);
            for(int i=0;i<4;i++)
            {
                Q r=Q.Euler(0,0,90*i+21);
                V o=pin-.057f*Z;
                m.Tri(o+r*X*.036f,o-r*X*.036f,o+r*Y*(i%2==0?.102f:.074f),i==0?Orange:White);
            }
            m.Rod(bag+new V(-.39f,.302f,0),bag+new V(.29f,.302f,0),.088f,White,8);
            for(int s=-1;s<=1;s+=2)m.Rod(bag+new V(.168f*s,.302f,0),bag+new V(.221f*s,.302f,0),.101f,Leather,8);
            m.Box(new V(.401f,.097f,.024f),new V(.21f,.264f,.307f),Hide,-13);
            m.Box(new V(.418f,.167f,.022f),new V(.229f,.134f,.32f),Leather,-13);
            m.Gem(new V(.516f,.142f,.062f),V.one*.047f,Gold);
            m.Rod(.776f*Y,1.122f*Y,.173f,Skin);
            Band(m,new V(.344f,.733f,.278f),new V(.469f,.846f,.405f),Wine,.006f,0);
            Band(m,new V(.47f,.844f,.406f),new V(.372f,1.007f,.337f),Red);
            Band(m,new V(.454f,.884f,.399f),new V(.439f,.925f,.376f),Orange);
            m.Gem(new V(.325f,.852f,-.276f),new V(.174f,.169f,.175f),Red);
            m.Tri(new V(-.347f,.885f,.274f),new V(.333f,.892f,.318f),new V(.117f,.56f,.343f),Red);
        }
        static void Trousers(InkMesh m)
        {
            m.Rod(V.zero,-.51f*Y,.184f,Indigo,9,.167f);
            m.Gem(new V(0,-.293f,0),new V(.208f,.313f,.201f),Indigo,9);
            m.Rod(-.445f*Y,-.517f*Y,.169f,Ink,9,.162f);
            m.Gem(-.547f*Y,V.one*.149f,Ink);
            m.Gem(new V(0,-.544f,.114f),new V(.143f,.134f,.07f),Steel);
        }
        static void Boot(InkMesh m)
        {
            m.Rod(V.zero,-.56f*Y,.141f,Ink,9,.097f);
            m.Rod(-.101f*Y,-.547f*Y,.176f,Hide,9,.119f);
            m.Rod(-.099f*Y,-.174f*Y,.191f,Leather,9,.183f);
            m.Rod(-.16f*Y,-.191f*Y,.19f,Gold,9,.189f);
            m.Rod(-.376f*Y,-.444f*Y,.156f,Leather,8,.15f);
            m.Box(new V(0,-.412f,.146f),new V(.105f,.079f,.024f),Gold);
            m.Gem(-.545f*Y,V.one*.133f,Hide);
        }
        static void Shoe(InkMesh m)
        {
            Band(m,new V(.166f,-.19f,.277f),new V(.179f,-.128f,.286f),Ink,.091f,.087f,10);
            Band(m,new V(.178f,-.129f,.286f),new V(.151f,-.024f,.262f),Hide,.087f,.082f,10);
            Band(m,new V(.151f,-.024f,.262f),new V(.12f,.066f,.148f),Leather,.082f,-.002f,10);
            m.Rod(new V(-.134f,.015f,.171f),new V(.134f,.015f,.171f),.025f,Gold);
            m.Gem(new V(0,-.067f,.284f),new V(.151f,.085f,.117f),Hide,9);
        }
        static void Sleeve(InkMesh m)
        {
            m.Gem(V.zero,new V(.214f,.186f,.216f),Indigo,9);
            m.Rod(V.zero,-.425f*Y,.19f,Blue,9,.131f);
            m.Rod(-.035f*Y,-.067f*Y,.204f,Gold,9);
            m.Rod(-.175f*Y,-.207f*Y,.181f,White,9,.172f);
            m.Rod(-.236f*Y,-.273f*Y,.172f,White,9,.169f);
            m.Rod(-.314f*Y,-.398f*Y,.175f,Indigo,9,.16f);
            m.Gem(-.432f*Y,V.one*.142f,Skin);
        }
        static void Glove(InkMesh m)
        {
            m.Rod(V.zero,-.381f*Y,.126f,Light,9,.086f);
            m.Rod(-.166f*Y,-.324f*Y,.135f,Hide,9,.113f);
            m.Rod(-.18f*Y,-.214f*Y,.142f,Gold,9,.138f);
            m.Gem(-.39f*Y,new V(.12f,.151f,.128f),Ink,9);
            m.Gem(new V(0,-.455f,-.011f),new V(.107f,.119f,.122f),Leather,9);
            m.Gem(new V(-.052f,-.397f,.092f),new V(.074f,.099f,.067f),Hide);
        }
        static void Ribbon(InkMesh m,bool fork)
        {
            V Edge(float u,int s)=>new V(s*(.152f-u*.034f),.036f*s,-.472f*u);
            void Strip(float a,float b,string ink)
            {
                m.Quad(Edge(a,-1),Edge(b,-1),Edge(b,1),Edge(a,1),ink);
                V p=Edge(a,1),q=Edge(b,1);
                m.Quad(p,q,q+.022f*Y-.021f*X,p+.022f*Y-.021f*X,Orange);
            }
            if(!fork) { Strip(-.068f,1.067f,Red);return; }
            Strip(-.059f,.37f,Red);
            Strip(.37f,.49f,White);
            Strip(.49f,.592f,Orange);
            Strip(.592f,.659f,Gold);
            for(int s=-1;s<=1;s+=2)
                m.Tri(Edge(.659f,s),Edge(s>0?1.21f:1f,s),-.311f*Z,Red);
        }

        // A folding flying-fish wing. Every baton goes back to the brass nose.
        static void Kite(InkMesh m)
        {
            var nose=new V(0,.134f,1.262f);
            var spur=new V(0,-.133f,-1.134f);
            m.Rod(spur,nose,.063f,Hide,8,.054f);
            m.Gem(nose,V.one*.123f,Gold);
            for(int s=-1;s<=1;s+=2)
            {
                V Point(int i)=>i switch
                {
                    0=>spur,
                    1=>new V(.69f*s,.076f,-1.507f),
                    2=>new V(1.33f*s,.255f,-.875f),
                    3=>new V(2.071f*s,.323f,-.937f),
                    4=>new V(2.761f*s,.252f,-.651f),
                    _=>new V(3.36f*s,.042f,-.877f)
                };
                for(int j=0;j<5;j++)
                {
                    var a=Point(j);var b=Point(j+1);
                    void Sail(float lo,float hi,string c)
                    {
                        m.Quad(V.Lerp(nose,a,lo),V.Lerp(nose,a,hi),V.Lerp(nose,b,hi),V.Lerp(nose,b,lo),c);
                    }
                    m.Tri(nose,V.Lerp(nose,a,.47f),V.Lerp(nose,b,.47f),j<1?Orange:White);
                    Sail(.47f,.605f,j<2?White:Gold);
                    Sail(.605f,.746f,j==4?Red:j<2?Orange:White);
                    Sail(.746f,.814f,Cyan);
                    Sail(.814f,.933f,j==0||j==4?Red:Blue);
                    Sail(.933f,1,Indigo);
                    m.Rod(a,b,.024f,Gold,5);
                    m.Rod(nose,b,j==4?.049f:.024f,Hide,6,.022f);
                }
                V grip=new V(.796f*s,-1.229f,.465f);
                m.Rod(grip,Point(3),.026f,Ink,5);
                m.Rod(grip,nose,.037f,Hide);
                m.Rod(grip,grip-.29f*Z,.051f,Gold);
                m.Rod(grip,spur,.021f,Ink,5);
                var fin=new V(1.09f*s,-.024f,-2.073f);
                m.Tri(spur,Point(1),fin,Orange);
                m.Rod(Point(1),fin,.026f,Gold);
            }
        }

        public float Pulse=8,Hurt=0;
        static Q Angle(float x=0,float y=0,float z=0)=>Q.Euler(x,y,z);
        static float Ease(float x)=>SmoothStep(0,1,Clamp01(x));
        // A circular two-link solve keeps the heel on the floor through the
        // support phase. The elbow pole points aft, the knee pole forwards.
        static void Limb(V root,V end,V pole,float a,float b,out V joint,out V reach)
        {
            V direction=end-root;
            float d=Clamp(direction.magnitude,.085f,a+b-.0001f);
            direction=direction.sqrMagnitude<.000001f?-Y:direction.normalized;
            float along=(d*d+a*a-b*b)/(2*d);
            V bend=V.ProjectOnPlane(pole,direction);
            if(bend.sqrMagnitude<.0001f)bend=V.Cross(direction,Y);
            joint=root+direction*along+bend.normalized*Sqrt(Max(0,a*a-along*along));
            reach=root+direction*d;
        }
        static V Step(float phase,out float toe)
        {
            // Heel strike, toe off, folded recovery, then extend for contact.
            toe=0;
            if(phase<.25f)return new V(0,.191f,.545f-4.36f*phase);
            float u=(phase-.25f)/.75f;
            float rise=Ease(4*u);
            float sweep=Ease((u-.25f)/.55f);
            float land=Ease((u-.79f)/.21f);
            toe=rise*(66-77*sweep)+11*land;
            return new V(0,.191f+rise*(.667f-.385f*sweep-.282f*land),
                -.545f-.153f*rise+1.312f*sweep-.069f*land);
        }

        public void Draw(V foot,float yaw,float stride,float speed,float vertical,bool grounded,
            bool climbing,bool gliding,float clock,System.Action<Mesh,Matrix4x4> draw)
        {
            float dt=previous<0 || clock<previous?1:clock-previous;
            previous=clock;
            air=MoveTowards(air,!grounded&&!climbing?1:0,dt*9);
            grab=MoveTowards(grab,climbing?1:0,dt*10);
            fly=MoveTowards(fly,gliding&&!climbing?1:0,dt*7);
            float run=Ease(speed/5f)*(1-air)*(1-grab);
            float lift=Ease((vertical+6f)/15f);
            float glide=Ease(fly);
            float phase=Repeat(stride/4.36f,1);
            float beat=phase*PI*2;
            float breath=Sin(clock*2.34f);
            float cast=(1-Ease(Pulse/.55f))*(1-grab)*(1-glide);
            float recoil=Ease((Hurt-.39f)/.41f);
            float bounce=run*(.072f*Sin(beat*2)-.076f);
            float sway=.034f*run*Sin(beat)+.04f*grab*Cos(beat*2);
            var hip=new V(sway,1.266f+bounce+.013f*breath-.126f*grab-.17f*cast-.08f*recoil,
                -.094f*grab);
            float tilt=1.5f+run*15+air*(5+6*lift)+8*grab+glide*11-14*recoil;
            Q body=Angle(tilt,13*run*Cos(beat)+cast*24+grab*8*Sin(beat*2),
                         2.9f*run*Sin(beat)+1.28f*breath-13*recoil);
            Q turn=Angle(0,yaw);
            void Put(Mesh piece,V p,Q pose,float scale=1)
                =>draw(piece,Matrix4x4.TRS(foot+turn*p,turn*pose,V.one*scale));
            Put(coat,hip,body);
            var skull=hip+body*new V(0,1.371f,.035f);
            Put(head,skull,Angle(.24f*tilt-22*grab+6*recoil,6*Sin(clock*1.56f)-cast*12,breath*2));
            var launcher=hip+new V(0,2.04f,.185f);
            Q bank=Angle(-3-Sin(clock*2)*2,0,5*Sin(clock*2.31f));
            if(glide>.005f)Put(kite,launcher,bank,glide);

            for(int s=-1;s<=1;s+=2)
            {
                float side=s<0?.5f:0;
                float f=Repeat(phase+side,1);
                float climbingCycle=(stride/2.27f+side)*PI*2;
                float hike=Cos(climbingCycle);
                float pump=Cos(beat+.04f)*s;
                V joint,tipPoint;
                // Legs. The front knee rises as the trailing foot leaves the ledge.
                var origin=hip+X*(s*.174f);
                V sole=Step(f,out float toe);
                V target=V.Lerp(new V(.239f*s,.191f,.081f*s),sole+X*(.194f*s),run);
                toe*=run;
                V jump=s<0?new V(-.25f,.554f+.355f*lift,.229f+.123f*lift):
                              new V(.26f,.459f+.129f*lift,-.46f-.18f*lift);
                target=V.Lerp(target,jump,air);
                toe=Lerp(toe,s<0?12:52,air);
                target=V.Lerp(target,new V(.259f*s,.334f+.21f*hike,.228f-.105f*Sin(climbingCycle)),grab);
                toe=Lerp(toe,38,grab);
                target=V.Lerp(target,new V(.233f*s,.564f+.102f*s,-.644f+.071f*Sin(clock*4+s)),glide);
                toe=Lerp(toe,65,glide);
                target.x+=s*.156f*cast;
                Limb(origin,target,Z+X*(.16f*s),.557f,.55f,out joint,out tipPoint);
                Put(thigh,origin,Q.FromToRotation(-Y,joint-origin));
                Put(shin,joint,Q.FromToRotation(-Y,tipPoint-joint));
                Put(shoe,tipPoint,Angle(toe,7*s));

                // Arms oppose the legs. For climbing plant each hand against the cliff,
                // and give it clearance on the return stroke.
                var shoulder=hip+body*new V(.419f*s,.669f,0);
                var arm=new V(.118f*s,-.801f,.038f*s+.048f*breath);
                arm=V.Lerp(arm,new V(.148f*s,-.371f-.155f*pump,.078f-.489f*pump),run);
                arm=V.Lerp(arm,new V(s*(.62f-.34f*lift),.184f+.294f*lift*s,.084f+.44f*s),air);
                arm=V.Lerp(arm,new V(.028f*s,.349f-.355f*hike,.34f+.08f*Sin(climbingCycle)),grab);
                V wrist=shoulder+arm;
                wrist=V.Lerp(wrist,launcher+bank*new V(.796f*s,-1.229f,.321f),glide);
                wrist=V.Lerp(wrist,shoulder+new V(.409f*s,.147f,.692f),cast);
                wrist=V.Lerp(wrist,shoulder+new V(.358f*s,-.367f,-.399f),recoil);
                Limb(shoulder,wrist,new V(s*.19f,-.96f,-.73f),.436f,.422f,out joint,out tipPoint);
                Put(sleeve,shoulder,Q.FromToRotation(-Y,joint-shoulder));
                Put(glove,joint,Q.FromToRotation(-Y,tipPoint-joint)*Angle(0,s<0?180:0));

                // The two unequal pennants follow a travelling wave away from the knot.
                float wind=Clamp01(.89f*run+.76f*air+.45f*grab+glide);
                V knot=hip+body*new V(.313f,.866f,-.348f);
                int links=s>0?4:3;
                float scale=s>0?1:.7f;
                for(int j=0;j<links;j++)
                {
                    float ripple=clock*4.7f+wind*.56f*Sin(clock*3.4f)-j*.953f+s*.87f;
                    float pitch=Lerp(-62,-6,wind)+10*Sin(ripple);
                    if(j==0)pitch=Max(-22,pitch);
                    float spread=s>0?-18:-.2f;
                    Q rotation=Angle(pitch,spread+12*Cos(.79f*ripple)-10*grab,-23*s+19*Sin(ripple));
                    Put(j==links-1?tip:tail,knot,rotation,scale);
                    knot-=rotation*Z*(.472f*scale);
                }
            }
        }
    }
}
