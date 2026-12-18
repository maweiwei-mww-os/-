using System;
using UnityEngine;
using static UnityEngine.Mathf;
using V = UnityEngine.Vector3;

namespace NightFerry
{
    // The ferryman's guard. Local +Z points into the lane. The moving pins are
    // welded in parameter space so that the brocade stays on the cloth in a gust.
    internal static class FerryHero
    {
        const float Tau = 2 * PI;
        const int Ink = 0x121825, Hair = 0x202335, HairLight = 0x383c51,
            Navy = 0x1e3046, Shadow = 0x152139, Sea = 0x215467, Pine = 0x256c74,
            Silk = 0xa2d3cb, White = 0xe9efe2, Blue = 0x578e93, Jade = 0x60efda,
            Amber = 0xc98b47, Gold = 0xffcd76, Bronze = 0x895334, Red = 0xe53532,
            Ruby = 0x931c2e, Rose = 0xff6742, Skin = 0xffccad, Chestnut = 0x452a28;
        static readonly V X = V.right, Y = V.up, Z = V.forward;

        static void SilkPatch(InkMesh m, int n, int rows, Func<float,float,V> stitch,
            int color, float wind = 0, float glow = 0, Func<float,float,int> shade = null,
            Func<float,float,float> weight = null)
        {
            float W(float x, float y) => weight != null ? weight(x,y) : wind * y * y;
            for (int i = 0; i < rows; ++i)
            {
                float t = (float)i / rows, v = (i + 1f) / rows;
                V a = stitch(0,t), d = stitch(0,v);
                for (int j = 0; j < n; ++j)
                {
                    float s = (float)j / n, u = (j + 1f) / n;
                    V b = stitch(u,t), c = stitch(u,v);
                    int col = shade == null ? color : shade(.5f*(s+u),.5f*(t+v));
                    if (wind == 0 && weight == null) m.Quad(a,b,c,d,col,glow);
                    else m.Face(a,b,c,d,col,glow,W(s,t),W(u,t),W(u,v),W(s,v));
                    a = b; d = c;
                }
            }
        }

        static void Thread(InkMesh m, Func<float,V> line, float width, int color, int steps, float glow = 0)
        {
            V a = line(0);
            for (int i = 1; i <= steps; i++)
            {
                V b = line((float)i / steps);
                m.Tube(a,b,width,width,5,color,glow);
                a = b;
            }
        }

        static V Bend(V a,V b,V c,V d,float t)
        {
            float u = 1-t;
            return (a*u + 3*b*t)*u*u + (3*c*u + d*t)*t*t;
        }

        static V Oval(float angle,float w,float h) => new V(w*Sin(angle),0,-h*Cos(angle));
        static V Turn(V p,float radians) => new V(p.x*Cos(radians)+p.z*Sin(radians),p.y,p.z*Cos(radians)-p.x*Sin(radians));

        static int Tone(int a,int b,float t)
        {
            t=Clamp01(t);
            int Byte(int bits) => RoundToInt(Lerp((a>>bits)&255,(b>>bits)&255,t));
            return (Byte(16)<<16)|(Byte(8)<<8)|Byte(0);
        }

        // Jacquard plum blossom: stitch directly into the garment's parameter
        // space so that it takes the same wind and joint weights as the sleeve.
        static void Blossom(InkMesh m,Func<float,float,V> cloth,Func<float,float,float> wind,
            float u,float t,float w,float h,float turn,int color)
        {
            for(int i=0;i<6;i++)
            {
                float angle=i*Tau/5+turn;
                float reach=.88f+.12f*Cos(i*3.9f);
                Vector2 Petal(float a,float b)
                {
                    float q=(a-.5f)*Sin(PI*Pow(b,1.29f))*.84f;
                    float v=b*reach*(1-.092f*Pow(1-Abs(2*a-1),2));
                    if(i==5){v=.18f*Cos(Tau*a)*b; q=.18f*Sin(Tau*a)*b;}
                    return new Vector2(u+w*(Sin(angle)*v+Cos(angle)*q),t+h*(Cos(angle)*v-Sin(angle)*q));
                }
                V Stitched(float a,float b)
                {
                    Vector2 p=Petal(a,b);
                    return cloth(p.x,p.y);
                }
                float Loose(float a,float b)
                {
                    Vector2 p=Petal(a,b);
                    return wind(p.x,p.y);
                }
                SilkPatch(m,i==5?9:4,i==5?1:6,Stitched,color,glow:.05f,
                    shade:(a,b)=>i==5?Gold:Tone(Sea,color,.4f+.6f*b),weight:Loose);
            }
        }

        static void Legs(InkMesh m, int side)
        {
            int start=m.VertexCount;
            V toe = new V(.152f*side,.052f,.192f*side);
            V ankle = toe+.045f*Y;
            V knee = new V(.119f*side,.51f,.12f*side+.056f);
            V hip = new V(.086f*side,.926f,0);
            float yaw = side>0?.51f:-.27f;
            V Boot(float a,float t)
            {
                float front = .5f-.5f*Cos(a);
                float rise = t*t;
                V p = Oval(a,.058f*(1-.41f*rise),.143f*(1-.58f*rise));
                p.z += .074f*(1-rise);
                p.y = -.049f+.148f*t*(1-.53f*front)+.021f*Pow(front,8);
                return toe+Turn(p,yaw);
            }
            SilkPatch(m,16,5,(u,t)=>Boot(Tau*u,t),Ink,shade:(a,t)=>t<.22f ? Chestnut : Ink);
            SilkPatch(m,16,1,(u,t)=>toe+Turn(Oval(Tau*u,.059f,.144f)+Z*.074f,yaw)
                +Y*(-.045f+t*.012f+.021f*Pow(.5f-.5f*Cos(Tau*u),8)),Amber);
            m.Tube(ankle,knee,.045f,.084f,12,Shadow);
            m.Tube(knee,hip,.091f,.1f,12,Navy);
            for(int i=0;i<5;i++)
            {
                float t = .052f+i*.119f;
                V p = V.Lerp(ankle,knee,t);
                float r = .049f+t*.039f;
                m.Tube(p,p+.017f*Y,r,r+.001f,12,i==4?Amber:Chestnut);
            }
            m.Ball(knee,new V(.091f,.098f,.088f),10,5,Navy);
            if(side>0)
                m.Bind(start,p=>new Vector4(0,0,0,Clamp01((.912f-p.y)/.75f)));
        }

        static void Coat(InkMesh m)
        {
            // Open-front satin coat and its longer indigo lining.
            V Skirt(float a,float t,int layer,float bias)
            {
                float back = .5f+.5f*Cos(a);
                float creases = .009f*Sin(9*a+.52f*t) + .014f*Cos(13*a-.4f*t);
                float fold = creases*t + (bias+layer*.018f)*SmoothStep(0,1,6*t);
                float train = t*t;
                float lift = layer==0?.173f : layer==1?.335f : .522f;
                float hem = lift + .112f*Sin(2*a+.41f) + .043f*Cos(4*a+layer*.73f) + .09f*(1-back);
                float w = .118f+.208f*t+.092f*train+fold;
                float d = .096f+.169f*t+.137f*train+fold;
                V p = Oval(a,w,d);
                p.x -= train*(.24f+.156f*back+.052f*layer);
                p.z -= .145f*train*back;
                p.y = Lerp(1.012f,Max(.095f,hem),t);
                return Turn(p,.238f-.29f*train);
            }
            for(int layer=0;layer<3;layer++)
            {
                float arc = layer==0 ? 2.71f : layer==1 ? 2.01f : 1.33f;
                int strips = layer==0?84:layer==1?68:58;
                float angle(float u) => (2*u-1)*arc-.129f;
                float wind = .52f+layer*.17f;
                V Cloth(float s,float t) => Skirt(angle(s),t,layer,0);
                int Shade(float u,float t)
                {
                    float a = angle(u);
                    float ridge = .45f+.29f*Sin(a*12-.42f*t)+.22f*Cos(a*3.3f+t*6);
                    if(layer==0)return Tone(Shadow,Navy,ridge);
                    if(layer==1)return Tone(0x193e54,Sea,ridge);
                    return Tone(0x224757,0x387679,ridge);
                }
                SilkPatch(m,strips,16,Cloth,Ink,wind,shade:Shade);
                void Hem(float start,float end,int color)
                {
                    SilkPatch(m,strips,1,(s,t)=>Skirt(angle(s),Lerp(start,end,t),layer,.002f),
                        color,wind,weight:(s,t)=>wind*Pow(Lerp(start,end,t),2));
                }
                Hem(.918f,.987f,layer==2?Sea:Ink);
                Hem(.986f,1,layer==2?Gold:Amber);
                Hem(.901f,.914f,layer==1?Silk:Amber);
                if(layer==2)
                {
                    V Brocade(float u,float v) => Skirt(angle(u),v,layer,.018f)-.004f*Z;
                    float Pull(float u,float v) => wind*v*v;
                    Blossom(m,Brocade,Pull,.62f,.738f,.049f,.051f,.44f,0xd5ac72);
                    Blossom(m,Brocade,Pull,.69f,.692f,.03f,.037f,.09f,0xb89763);
                    Blossom(m,Brocade,Pull,.735f,.761f,.018f,.022f,.51f,0xc4c4a9);
                    // Wind-swept embroidery. Every wing is pinned to the coat's wind field.
                    void Feather(float u0,float t0,float u1,float t1,float u2,float t2,int tint)
                    {
                        float U(float s) => (1-s)*(1-s)*u0+2*s*(1-s)*u1+s*s*u2;
                        float T(float s,float v) => (1-s)*(1-s)*t0+2*s*(1-s)*t1+s*s*t2+v*.077f*Sin(PI*s);
                        SilkPatch(m,1,8,(v,s)=>Skirt(angle(U(s)),T(s,v),layer,.013f)-.007f*Z,tint,
                            glow:.18f,weight:(v,s)=>wind*Pow(T(s,v),2));
                    }
                    Feather(.465f,.735f,.51f,.595f,.708f,.476f,White);
                    Feather(.465f,.742f,.56f,.664f,.647f,.594f,Silk);
                    Feather(.495f,.72f,.386f,.705f,.276f,.656f,White);
                    Feather(.451f,.726f,.50f,.738f,.571f,.84f,Gold);
                    Feather(.432f,.72f,.52f,.761f,.622f,.786f,Amber);
                }
                for(int s=-1;s<=1;s+=2)
                    SilkPatch(m,1,16,(u,t)=>Skirt(s*(arc-.047f*u)-.129f,t,layer,.003f),layer==2?Gold:Blue,wind);
            }
            // Contrasting long split panels, cut on the bias.
            for(int k=-1;k<=1;k+=2)
            {
                float ang = k*.72f;
                V Side(float u,float t)
                {
                    float a=ang+k*(.74f*u-.23f*t);
                    V p=Skirt(a,t,2,.014f);
                    p.y-=t*(.19f+.15f*Sin(u*PI));
                    p.x+=t*t*(k*.052f-.056f);
                    p.z-=.051f*t;
                    return p;
                }
                SilkPatch(m,18,16,Side,Navy,.88f,shade:(u,t)=>u<.1f || u>.9f ? Blue : u<.6f ? Navy:Shadow);
                SilkPatch(m,18,1,(u,t)=>Side(u,.98f+.02f*t)-.003f*Z,Gold,weight:(u,t)=>.88f*Pow(.98f+.02f*t,2));
            }
        }

        static void Torso(InkMesh m)
        {
            V Back(float a,float y,float slack=0)
            {
                float t = Clamp01((y-.9f)/.58f);
                float dip = Exp(-Pow((t-.29f)*5.45f,2));
                float bust = Exp(-Pow((t-.76f)*5.02f,2));
                float w = .149f-.038f*dip+.022f*bust+.017f*t;
                float r = .115f-.027f*dip+.027f*bust;
                float folds = .004f*Sin(a*13+t*3);
                V p = Oval(a,w+slack+folds,r+slack+folds);
                p.y=y;
                p.z+=.029f*t;
                return Turn(p,.225f+t*.12f);
            }
            SilkPatch(m,32,14,(s,t)=>Back(s*Tau,.9f+t*.575f),Navy,
                shade:(s,t)=>t<.36f?Shadow:Sin(s*Tau*6+2*t)>.38f?Sea:Navy);
            // Wraps and obi. Gold clasp and jade pendants are deliberately on
            // the back so they can be read in the default follow shot.
            for(int s=-1;s<=1;s+=2)
                SilkPatch(m,16,4,(u,t)=>Back((u-.5f)*3.54f,1.298f+.225f*s*(u-.5f)+.067f*t,.012f+(s+1)*.005f),
                    Sea,shade:(u,t)=>t<.25f?Blue:Sea);
            void Belt(float y,float height,float outer,int color,float twist)
            {
                SilkPatch(m,32,2,(u,t)=>Back(u*Tau,y+height*t+twist*Sin(u*Tau+.38f),outer),color);
            }
            Belt(.964f,.139f,.024f,Chestnut,.012f);
            Belt(.978f,.114f,.028f,Ink,.011f);
            Belt(.966f,.011f,.034f,Amber,.013f);
            Belt(1.093f,.01f,.031f,Gold,.013f);
            Belt(1.029f,.038f,.034f,Ruby,.023f);
            Belt(1.041f,.022f,.036f,Red,-.018f);
            for(int k=-2;k<=2;k++)
            {
                V p=Back(k*.54f,1.036f,.043f);
                bool center=k==0;
                V size=center?new V(.044f,.054f,.022f):new V(.016f,.031f,.014f);
                m.Ball(p,size,8,4,Gold);
                m.Ball(p-.011f*Z,size*.69f,8,4,center?Jade:Sea,center?.66f:0);
            }

            // Celadon shoulder guard with a scalloped collar.
            V Cape(float a,float t,float extra)
            {
                float drop=.169f+.094f*Cos(a)*Cos(a)+.045f*Cos(4*a);
                float puff=SmoothStep(0,1,Pow(t,.42f))+.042f*t*Sin(a*9+1.4f*t);
                V p=Oval(a,.094f+.146f*puff+extra,.098f+.068f*puff+extra);
                p.y=1.547f-drop*t+.012f*Sin(a*8+2*t)*t;
                p.z+=.025f;
                return Turn(p,.33f);
            }
            SilkPatch(m,72,15,(u,t)=>Cape(u*Tau,t,0),Silk,
                shade:(u,t)=>t>.845f?Sea:t<.16f?0xd1dfcc:Tone(0x6f9b9e,0xb0ccbc,.48f+.34f*Cos(8*Tau*u+1.67f*t)));
            foreach(float t in new[]{.81f,.991f})
                SilkPatch(m,72,1,(u,v)=>Cape(Tau*u,t+v*.035f,.002f),Gold);
            for(int i=0;i<12;i++)
            {
                float Theta(float s) => (i+s)*Tau/12;
                SilkPatch(m,1,14,(u,v)=>Cape(Theta(v),.775f-.208f*Sin(PI*v)+.022f*u,.006f),0xe2b470);
                SilkPatch(m,1,9,(u,v)=>Cape(Theta(.29f+.42f*v),.742f-.069f*Sin(PI*v)+.019f*u,.007f),0x45676f);
            }
            m.Tube(new V(.009f,1.442f,.022f),new V(.014f,1.619f,.025f),.074f,.06f,14,Skin);
            m.Tube(new V(.006f,1.478f,.022f),new V(.008f,1.563f,.028f),.115f,.096f,18,Ruby);
            m.Tube(new V(.006f,1.51f,.02f),new V(.008f,1.558f,.025f),.122f,.111f,20,Red);
        }

        static void Arms(InkMesh m,int s)
        {
            int forearmStart=m.VertexCount;
            V shoulder = new V(s*.172f,1.416f,.023f-.061f*s);
            V elbow = new V(s*.279f,1.185f,-.076f-.063f*s);
            V hand = new V(s*.392f,.94f,.065f-.057f*s);
            V wrist = V.Lerp(hand,elbow,.19f);
            V fore = (hand-elbow).normalized;
            m.Tube(V.Lerp(elbow,wrist,.31f),wrist,.054f,.044f,12,Navy);
            for(int i=0;i<4;i++)
            {
                V p = V.Lerp(elbow,wrist,.47f+i*.155f);
                float r = .061f-.004f*i;
                m.Tube(p,p+.014f*fore,r,r-.001f,12,i==0||i==3 ? Gold:Sea);
            }

            if(s>0)m.Bind(forearmStart,p=>new Vector4(1,1,0,0));
            int sleeveStart=m.VertexCount;

            // The outer edge of the split cuff hangs past the elbow. Pleats
            // open in the wind while the wrist remains pinned to the sword.
            V Cuff(float u,float t)
            {
                float a = Tau*u;
                float back = .5f+.5f*Cos(a);
                float drape = back*back;
                float crease = Sin(8*a+.93f*t)*.006f+Cos(5*a-2*t)*.008f+.003f*Sin(14*a+t*4);
                V q = Bend(shoulder+.056f*Y,shoulder+.166f*s*X-.188f*Y,elbow-.02f*Y,
                    wrist+.06f*Y-.068f*s*X,t);
                q.x += s*.04f*Sin(PI*t);
                float r = .048f+.051f*Sin(PI*t)+.079f*t+crease;
                q += Oval(a,r,.032f+.13f*t+crease);
                q.y -= .328f*drape*t*t+.014f*Sin(8*a+3*t)*t;
                q.z -= .274f*back*t*t;
                q.x -= .127f*back*t*t;
                return q;
            }
            int Embroider(float u,float t)
            {
                float light=.55f+.17f*Cos(8*Tau*u+.93f*t)+.19f*Sin(Tau*u*4+t*5);
                if(t>.965f)return 0xd3a667;
                if(t>.79f)return Tone(0x194552,0x386d70,light);
                if(t>.746f)return 0xb18351;
                return Tone(0x679393,0xdae6d2,light+.25f-.54f*t);
            }
            float Flutter(float u,float t) => (.5f+.5f*Cos(Tau*u))*t*t*.33f;
            SilkPatch(m,56,28,Cuff,Silk,shade:Embroider,weight:Flutter);
            V Brocade(float u,float t) => Cuff(u,t)+Oval(Tau*u,.005f,.007f);
            Blossom(m,Brocade,Flutter,.005f,.56f,.086f,.091f,.78f,0xe1d6ad);
            Blossom(m,Brocade,Flutter,.093f,.45f,.044f,.052f,.11f,0xcba965);
            Blossom(m,Brocade,Flutter,-.118f,.65f,.066f,.062f,1,0xe5c79a);
            for(int i=0;i<14;i++)
            {
                float U(float t) => (t+i)/14f;
                float T(float t,float v) => .908f-.059f*Sin(PI*t)+v*.008f;
                SilkPatch(m,1,8,(v,t)=>Brocade(U(t),T(t,v)),0xd1a877,
                    weight:(v,t)=>Flutter(U(t),T(t,v)));
            }
            SilkPatch(m,56,2,(u,t)=>V.Lerp(Cuff(u,1),wrist,t),Shadow,
                weight:(u,t)=>(1-t)*Flutter(u,1));
            if(s>0)
                m.Bind(sleeveStart,p=>new Vector4(SmoothStep(0,1,(1.408f-p.y)/.168f),
                    SmoothStep(0,1,(1.223f-p.y)/.192f),0,0));

            // XYZ are nested shoulder, elbow, wrist rotations in the bind pose.
            // The hilt, fingers and blade always receive identical transforms.
            int gripStart=m.VertexCount;
            V dir = new V(s*.91f,s>0?-.44f:-.63f,s>0?-.33f:-.64f).normalized;
            V up = (Y-V.Dot(Y,dir)*dir).normalized;
            V outwards = V.Cross(up,dir);
            V P(float length) => hand+dir*length;
            m.Tube(wrist,hand,.041f,.043f,10,Ink);
            m.Ball(hand,new V(.052f,.047f,.045f),10,6,Ink);
            for(int j=0;j<4;j++)
            {
                V k = P((j-1.42f)*.021f);
                V knuckle = k+.034f*outwards-.018f*up;
                V tip = k-.01f*outwards-.038f*up;
                m.Tube(k+.023f*outwards+.015f*up,knuckle,.013f,.012f,6,Chestnut);
                m.Tube(knuckle,tip,.012f,.008f,6,Skin);
                m.Ball(knuckle,new V(.012f,.012f,.012f),6,3,Skin);
            }
            m.Tube(hand-.027f*outwards+.028f*up,P(.043f)-.025f*outwards,.019f,.012f,8,Skin);
            if(s<0)
            {
                m.Tube(P(-.082f),P(.992f),.036f,.023f,10,Ink);
                for(int j=0;j<6;j++)
                {
                    float d = j<3 ? -.084f+j*.018f : .91f+(j-3)*.035f;
                    float r = j<3?.039f:.027f;
                    m.Tube(P(d),P(d+.012f),r,r,10,j==1?Red:Gold);
                }
                m.Tube(P(.99f),P(1.02f),.026f,.013f,10,Bronze);
                m.Tube(P(.34f),P(.39f),.036f,.034f,12,Sea);
                m.Tube(P(.34f),P(.35f),.037f,.037f,12,Gold);
                m.Tube(P(.389f),P(.397f),.035f,.035f,12,Amber);
                m.Tube(P(.397f)-outwards*.031f,P(.902f)-outwards*.024f,.004f,.001f,5,Amber);
                return;
            }

            // Cord-wrapped grip, crescent quillons and diamond-section jian.
            m.Tube(P(-.196f),P(.147f),.023f,.02f,10,Ruby);
            for(int j=0;j<13;j++)
            {
                float d=-.186f+j*.026f;
                m.Tube(P(d),P(d+.014f),.024f,.024f,10,j%4==0?Amber:Ink);
            }
            m.Tube(P(-.204f),P(-.163f),.032f,.037f,10,Gold);
            m.Tube(P(.12f),P(.166f),.047f,.035f,10,Amber);
            m.Ball(P(.138f)+outwards*.034f,new V(.017f,.018f,.018f),8,4,Jade,.74f);
            V basePoint = P(.167f);
            V mid = P(1.146f), tipPoint = P(1.286f);
            for(int e=-1;e<=1;e+=2)
            {
                V axis = up*e;
                V hook = P(.081f)+.109f*axis;
                m.Tube(P(.134f),P(.131f)+.084f*axis,.027f,.017f,8,Bronze);
                m.Tube(P(.131f)+.078f*axis,hook,.021f,.005f,8,Gold);
                V a=basePoint+axis*.026f,b=mid+axis*.017f;
                V near=basePoint+outwards*.011f,far=mid+outwards*.007f;
                int steel=e<0?0xc6f8ef:0x5796ae;
                m.Quad(a,b,far,near,steel,.31f);
                m.Tri(b,tipPoint,far,steel,.47f);
                m.Quad(a,b,mid-.007f*outwards,basePoint-.011f*outwards,steel,.2f);
                m.Tri(b,tipPoint,mid-.007f*outwards,steel,.25f);
                m.Quad(a,b,b-.004f*axis+.004f*outwards,a-.005f*axis+.004f*outwards,White,1.45f);
            }
            m.Tube(P(.175f)+outwards*.011f,P(.875f)+outwards*.009f,.004f,.001f,5,Jade,1.1f);
            Tassel(m,P(-.201f),.209f);
            m.Bind(gripStart,p=>new Vector4(1,1,1,0));
        }

        static void Tassel(InkMesh m,V a,float length)
        {
            V bead = a-Y*.044f;
            m.Tube(a,bead,.004f,.004f,6,Gold);
            m.Ball(bead,new V(.015f,.023f,.015f),8,4,Jade,.6f);
            m.Tube(bead-.016f*Y,bead-.037f*Y,.009f,.016f,8,Gold);
            for(int i=0;i<7;i++)
            {
                float f=(i-3)*.0055f;
                V Fringe(float u,float t)
                {
                    float x=.045f*t+.061f*t*t+.024f*Sin(7*t+i*.27f)*t;
                    V p=bead-Y*(.032f+t*(length+.021f*Sin(i*7)))-X*x-Z*(.113f*t);
                    p.x+=f*(.51f+2*t);
                    p.y+=f*Sin(6*t);
                    return p+Oval(u*Tau,.0038f,.004f)*(1-.65f*t*t);
                }
                SilkPatch(m,4,10,Fringe,i%2==0?Ruby:Red,.38f+i*.025f);
            }
        }

        static void Hat(InkMesh m)
        {
            V center = new V(.014f,1.732f,.031f);
            Quaternion tilt = Quaternion.Euler(8,27,-4);
            V Straw(float a,float t,float bias)
            {
                float radius=.016f+.387f*t;
                V q=Oval(a,radius,radius);
                q.y=.211f*(1-t)*(1-t*.27f)+.008f*Sin(3*a)*t*t+bias;
                return center + tilt*q;
            }
            int Fiber(float u,float t)
            {
                int strip=(int)(u*72);
                if(t<.12f) return Bronze;
                if(t>.94f) return Chestnut;
                if(strip%6==0) return 0x816046;
                if((strip+(int)(t*18))%2==0)return 0xaa8562;
                return 0xb48e6b;
            }
            SilkPatch(m,72,18,(u,t)=>Straw(Tau*u,t,0),Bronze,shade:Fiber);
            SilkPatch(m,72,4,(u,t)=>Straw(Tau*u,t,-.009f),Chestnut,
                shade:(u,t)=>t>.72f?0x613b35:Ink);
            SilkPatch(m,72,1,(u,t)=>Straw(Tau*u,1,-.01f*t),Ink);
            for(int i=0;i<36;i++)
            {
                float a=i*Tau/36;
                SilkPatch(m,1,7,(u,t)=>Straw(a+.014f*u,t,.0012f),i%3==0?Bronze:0x997054);
            }
            foreach (float t in new[]{.16f,.46f,.78f,.915f,.974f})
                SilkPatch(m,72,1,(u,v)=>Straw(Tau*u,t+.014f*v,.002f),t>.9f?Gold:Bronze);
            Thread(m,u=>Straw(Tau*u,1,0),.004f,Amber,72);
            // Broken highlights on the plaited brim and the cord above it.
            SilkPatch(m,144,1,(u,t)=>Straw(u*Tau,.925f+t*.016f+.008f*Cos(72*Tau*u),.003f),
                Bronze,shade:(u,t)=>Sin(72*Tau*u)>0?0xbf9255:0x623f28);
            SilkPatch(m,72,4,(u,t)=>Straw(u*Tau,.114f+.091f*t,.005f),Ruby,
                shade:(u,t)=>t>.73f?0xcb9c65:t<.25f?Bronze:0x923529);
            V tip = center+tilt*(Y*.21f);
            m.Tube(tip-.012f*Y,tip+.019f*Y,.049f,.018f,14,Chestnut);
            m.Tube(tip+.015f*Y,tip+.021f*Y,.03f,.027f,14,Gold);
            m.Ball(tip+.026f*Y,new V(.017f,.016f,.017f),10,4,Jade,.54f);
            V ring = Straw(1.55f,.963f,-.008f);
            m.Ball(ring,new V(.021f,.017f,.019f),8,4,Gold);
            Tassel(m,ring,.134f);
        }

        static void Head(InkMesh m)
        {
            V head=new V(.013f,1.675f,.025f);
            m.Ball(head+.025f*Z,new V(.103f,.137f,.105f),18,10,Skin);
            m.Ball(head+.024f*Y-.02f*Z,new V(.126f,.153f,.131f),20,10,Hair);
            // Shadow of the brim and a folded half veil below it.
            m.Ball(head+.045f*Z+.041f*Y,new V(.116f,.067f,.117f),18,6,Ink);
            m.Tube(head-.116f*Y+.047f*Z,head-.004f*Y+.05f*Z,.079f,.117f,16,Shadow);
            for(int s=-1;s<=1;s+=2)
            {
                V root = head+.09f*s*X+.078f*Z+.043f*Y;
                SilkPatch(m,7,10,(u,t)=>Bend(root,root+.13f*Z-.156f*Y,
                    root-.478f*Y+.051f*Z,root-.48f*Y-.321f*X-.068f*Z,t)
                    + Oval(u*Tau,.028f,.014f)*(1.001f-t),Hair,.39f);
            }

            // Curved lacquered locks, fine flyaways and reflected streaks.
            V knot = new V(-.038f,1.61f,-.096f);
            for(int i=0;i<26;i++)
            {
                float f=i/25f;
                bool fine=i%2==0;
                V a=knot+new V(.09f*(f-.5f),.105f+.03f*Sin(i),.046f+.017f*Cos(i*1.6f));
                V b=a+new V(-.125f+.208f*f,-.328f-.12f*Sin(i*2),-.22f);
                V c=a+new V(-.479f-.25f*Cos(i*1.27f),-.222f-.257f*f,-.481f);
                V d=a+new V(-.86f+.5f*f+.115f*Sin(i),-.662f+.207f*Sin(i*2.5f),-.34f-.211f*f);
                float radius=fine?.0037f+.0016f*Cos(i*2.375f):.026f+.011f*Sin(i*2.11f);
                V Lock(float u,float t)
                {
                    float a0=Tau*u+.72f*Sin(i+6*t);
                    float w=radius*(.86f+.46f*Sin(t*PI))*Pow(1.001f-t,.63f);
                    V tangent= (Bend(a,b,c,d,t+.006f)-Bend(a,b,c,d,t-.006f)).normalized;
                    V normal=V.Cross(tangent,Z).normalized;
                    float loose=Sin(t*PI)*(.013f*Sin(9*t+i)+.008f*Sin(14*t-.48f*i));
                    return Bend(a,b,c,d,t)+normal*(w*Sin(a0)+loose)+V.Cross(tangent,normal)*(.76f*w*Cos(a0));
                }
                int Strand(float u,float t)
                {
                    float shine=Pow(.5f+.5f*Cos((u-.14f)*Tau+Sin(i+6*t)*.75f),6);
                    float bands=.23f+.72f*Pow(.5f+.5f*Cos(19*t+f*1.83f),6);
                    return Tone(i%3==0?0x171e2b:Hair,fine?0x48546c:0x394458,shine*bands);
                }
                SilkPatch(m,fine?4:10,30,Lock,Hair,.85f+.31f*f,shade:Strand);
            }
            m.Ball(knot,new V(.079f,.059f,.056f),12,5,Ruby);
            V pin = knot-.06f*Z+.025f*Y;
            m.Ball(pin,new V(.074f,.036f,.041f),12,5,Ruby);
            m.Ball(pin-.039f*Z,new V(.029f,.04f,.017f),8,4,Gold);
            m.Ball(pin-.047f*Z,new V(.018f,.029f,.018f),8,5,Jade,.62f);
            m.Tube(pin+.133f*X+.033f*Y,pin-.108f*X-.035f*Y,.005f,.003f,7,Gold);
            // Kingfisher inlay and gold filigree on each wing of the hair comb.
            for(int side=-1;side<=1;side+=2)
            for(int k=0;k<3;k++)
            {
                V origin=pin-.043f*Z+.02f*side*X;
                V extent=new V(side*(.073f-.011f*k),(.035f-.033f*k)+.024f*side,.014f);
                V cross=V.Cross(extent,Z).normalized;
                V Plume(float u,float v)
                {
                    float w=.012f*Sin(PI*v);
                    return origin+extent*v+cross*(u*2-1)*w+Y*(.016f*Sin(PI*v))-Z*(.003f*Sin(u*PI));
                }
                SilkPatch(m,6,9,Plume,Amber,shade:(u,v)=>u<.19f||u>.82f?Amber:u<.4f?Pine:0x57afae);
            }
            V charm=pin+.104f*X+.018f*Y;
            m.Tube(charm,charm-.069f*Y,.0025f,.0025f,5,Amber);
            m.Ball(charm-.068f*Y,new V(.007f,.015f,.007f),8,4,0x6ed4bf,.18f);
            m.Tube(knot-.037f*Y,knot-.021f*Y,.078f,.081f,12,Gold);
            m.Ball(knot-.056f*Z,new V(.025f,.023f,.015f),8,4,Jade,.81f);
        }

        static void Streamer(InkMesh m,V a,V b,V c,V d,float width,float phase)
        {
            V Path(float u,float t)
            {
                float notch = Max(0,(t-.91f)/.09f)*(.064f-.098f*Abs(u-.5f));
                float curl = 1.56f*Sin(10*t+phase)+.51f*Sin(18*t-1.6f*phase);
                V line = Bend(a,b,c,d,t-notch);
                float w = width*(.67f+.29f*Sin(PI*t)+.05f*t+.087f*Sin(12*t+phase));
                line.y+=.045f*t*Sin(t*12+phase)+.012f*t*Sin(t*23-.34f*phase);
                line.z-=.01f*Sin(PI*u)+.075f*t*Sin(11*t+1.5f*phase);
                float ripple=Sin(PI*u)*(.063f*Sin(8*u+7*t)+.13f*Cos(15*t+phase));
                line+=(-Y*Sin(curl)+Z*Cos(curl))*ripple*w;
                return line + (Y*Cos(curl)+Z*Sin(curl))*(w*(u-.5f));
            }
            int Satin(float u,float t)
            {
                if(t>.945f&&t<.962f)return 0xd29559;
                if(u>.9f||u<.099f)return 0x982335;
                return Tone(0xa81c2c,0xe54235,.57f+.24f*Sin(8*u+7*t)+.21f*Sin(t*11+phase));
            }
            SilkPatch(m,10,54,Path,Red,1.28f,.115f,shade:Satin);
            V Fringe(float u,float t)
            {
                V line = Bend(a,b,c,d,t);
                line.y+=.08f*t*Sin(10.4f*t+phase)+.024f*Sin(15*t)*t;
                line.z-=.05f*t+.09f*t*Sin(11*t+1.5f*phase);
                return line-Y*(t*width*.56f)+(u-.5f)*Y*(.011f-.009f*t);
            }
            SilkPatch(m,1,52,Fringe,0xb7242d,1.46f,.08f);
        }

        public static void Build(InkMesh m)
        {
            Legs(m,-1);
            Legs(m,1);
            Coat(m);
            Torso(m);
            Arms(m,-1);
            Arms(m,1);
            Head(m);
            Hat(m);
            // Two scarf tails and the obi ribbon are pinned at different heights.
            V nape = new V(-.055f,1.549f,-.101f);
            Streamer(m,nape,new V(-.315f,1.274f,-.479f),new V(-.822f,1.68f,-.728f),
                new V(-1.302f,1.382f,-.56f),.09f,.7f);
            Streamer(m,nape,new V(-.49f,1.127f,-.31f),new V(-.615f,1.531f,-.694f),
                new V(-1.066f,1.223f,-.637f),.045f,.07f);
            V sash=new V(-.051f,1.047f,-.145f);
            Streamer(m,sash,new V(-.317f,.562f,-.544f),new V(-.538f,.915f,-.673f),
                new V(-.96f,.659f,-.561f),.057f,1.21f);
            Tassel(m,sash-.02f*Z,.221f);
        }
    }
}
