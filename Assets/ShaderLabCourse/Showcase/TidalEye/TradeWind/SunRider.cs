using System;
using UnityEngine;
using UnityEngine.Rendering;
using static UnityEngine.Mathf;
using static ShaderLabCourse.Showcase.TradeWind.SunTailor;
using V=UnityEngine.Vector3;
using Q=UnityEngine.Quaternion;
using M=UnityEngine.Matrix4x4;
using S=UnityEngine.Vector4;

namespace ShaderLabCourse.Showcase.TradeWind
{
    // A cloud-forest courier in lacquered hide, woven saffron and copper filigree.
    // Dimensions in metres. Z is the nose of the board, Y is up. All joints are local.
    internal sealed class SunRider
    {
        const int Hot=1,Silk=10,Metal=11,Leather=12,Membrane=13,Skin=14;
        const int Ink=0x131324, Plum=0x422039, Midnight=0x151F38, Sea=0x106C77, Pine=0x095059,
            Jade=0x13B7AA, Mint=0x5DFFED, Pearl=0xFFF2CA, Bronze=0xA04C21, Sun=0xE68A27,
            Gold=0xFFCB67, Honey=0xFFAB39, Hide=0x50212A, Chestnut=0x853925, Light=0xD47746,
            Scarlet=0xE52024, Ruby=0x8C132E, Orange=0xFF5218, Saffron=0xFF8421;
        const float ThighLength=.56f, CalfLength=.548f;
        static readonly V X=V.right,Y=V.up,Z=V.forward;
        static readonly V Knot=new V(-.206f,.739f,-.188f),Jet=new V(.272f,.154f,-1.438f),
            Pivot=new V(.348f,.173f,.714f),Elbow=new V(1.396f,.583f,-.313f);
        readonly Mesh deck,thrust,wing,primaries,coat,sash,helmet,thigh,boot,shoe,sleeve,gauntlet,palm,silk;
        readonly Mesh[] braid=new Mesh[3];
        const int Steps=36, Rails=13, Count=2*(Steps+1)*Rails;
        readonly V[] cloth=new V[Count], normals=new V[Count];

        public SunRider(Func<Mesh,Mesh> own)
        {
            Mesh Make(string label,Action<SunTailor> draw)
            {
                var m=new SunTailor();
                draw(m);
                return own(m.Bake(label));
            }
            deck=Make("Moonseed",Deck);thrust=Make("Firefly",Plume);
            wing=Make("Petiole",Sail);primaries=Make("Silkwing",Feathers);
            coat=Make("Mantle",Tunic);helmet=Make("Sunbird",Portrait);
            sash=Make("Belt and coat tails",Sash);
            for(int i=0;i<braid.Length;i++)
                braid[i]=Make("Braided crest "+i,m=>Braid(m,i));
            thigh=Make("Riding leathers",Trousers);boot=Make("Greaves",Boot);
            shoe=Make("Bindings",Shoe);sleeve=Make("Mantle feathers",Shoulder);
            gauntlet=Make("Gauntlet",Glove);
            palm=Make("Fingers",Hand);
            silk=own(Scarf());
        }

        static S R(float y,float width,float depth,float z=0)=>new S(width,y,depth,z);
        static V Arc(V a,V b,V c,float t)=>V.Lerp(V.Lerp(a,b,t),V.Lerp(b,c,t),t);
        static void Feather(SunTailor m,V root,V bend,V end,V width,int color,int edge,int vein)
        {
            V n=V.Cross(width,end-root).normalized*width.magnitude*.206f;
            V Shaft(float t)=>Arc(root,bend,end,t);
            V Point(float u,float t)
            {
                float x=2*u-1,taper=Sqrt(Max(.0001f,Sin(PI*t)))*(1.28f-.62f*t);
                return Shaft(t)+taper*(width*x-n*Abs(x))+(bend-end)*.104f*taper*Abs(x);
            }
            m.Patch(color,Membrane,4,10,Point,false,edge,(u,t)=>t*t*.89f+Abs(u-.5f)*.49f);
            m.Thread(vein,Hot,10,.009f,Shaft,.002f,4);
            for(int i=1;i<5;i++)
            {
                float t=.125f*i;
                for(int s=0;s<=1;s++)
                    m.Thread(vein,Hot,3,.004f,q=>Point(.5f+(s-.5f)*q*.86f,t+.236f*q),.001f,3);
            }
        }

        static void Portrait(SunTailor m)
        {
            // Sculpted jaw and brow. An etched flight mask covers the bridge of the nose.
            m.Loft(Light,Skin,20,R(-.164f,.028f,.034f,.082f),R(-.148f,.064f,.069f,.065f),
                R(-.097f,.11f,.104f,.033f),R(-.033f,.132f,.135f,.016f),
                R(.081f,.134f,.147f,.007f),R(.144f,.091f,.118f),R(.171f,.003f,.003f));
            m.Oval(new V(0,.056f,-.035f),new V(.148f,.155f,.159f),Ink,Leather,20);
            m.Loft(Ruby,Silk,20,R(-.181f,.093f,.095f,.035f),R(-.147f,.126f,.141f,.021f),
                R(-.073f,.139f,.169f,.014f),R(-.038f,.134f,.164f,.012f));
            m.Patch(Chestnut,Leather,32,8,(u,t)=>
            {
                float a=Tau*u;
                return new V(.161f*Sin(a),-.055f+.113f*t+.015f*Cos(4*a),.188f*Cos(a)-.012f);
            },true);
            for(int s=-1;s<=1;s+=2)
            {
                Visor(m,s);
                V ear=new V(.153f*s,-.033f,-.016f);
                m.Oval(ear,new V(.028f,.076f,.055f),Bronze,Metal);
                m.Ring(ear+.026f*s*X,.056f*Y,.047f*Z,.009f,Gold,Metal,16);
                m.Oval(ear+.028f*s*X,new V(.014f,.038f,.025f),Jade,Hot);
                m.Ring(ear-.082f*Y,.026f*X,.054f*Y,.006f,Gold,Metal,14);
                m.Oval(ear-.142f*Y,new V(.015f,.032f,.015f),Honey,Hot,7);
                // Swept winglets frame the silhouette without obscuring the face.
                for(int i=0;i<3;i++)
                {
                    V p=ear+Y*(.035f+.042f*i);
                    V tip=p+new V(s*(.154f-.039f*i),.083f+.081f*i,-.331f+.048f*i);
                    Feather(m,p,V.Lerp(p,tip,.52f)+Y*.031f,tip,new V(.033f*s,.037f,.009f),
                        i==1?Sun:Pine,i==1?Pearl:Jade,i==1?Honey:Mint);
                }
            }
            // Narrow stacked folds spiral towards the crown, interrupted by a copper diadem.
            m.Oval(new V(0,.119f,-.026f),new V(.155f,.101f,.192f),Saffron,Silk,24);
            for(int i=0;i<4;i++)
            {
                float r=.163f-.005f*i-.012f*Max(0,i-2);
                V Fold(float a,float t)
                {
                    float d=r+.011f*Sin(PI*t);
                    return new V(d*Sin(a),.038f+.035f*i+.071f*t+.035f*Sin(a+.932f*i),
                        -.024f+(d+.028f)*Cos(a));
                }
                m.Patch(i==0?Bronze:i%2==1?Orange:Saffron,i==0?Metal:Silk,28,6,
                    (u,t)=>Fold(u*Tau,t),true,i==0?Gold:Honey);
                m.Thread(Gold,Metal,30,.005f,t=>Fold(t*Tau,.271f));
            }
            m.Oval(new V(0,.084f,.182f),new V(.042f,.062f,.025f),Bronze,Metal);
            m.Ring(new V(0,.084f,.201f),X*.03f,Y*.051f,.006f,Gold,Metal,20);
            m.Oval(new V(0,.084f,.205f),new V(.019f,.037f,.014f),Jade,Hot);
            // The ridged nose guard continues the setting of the brow stone.
            V Keel(float u,float t)
            {
                float x=2*u-1;
                float w=.004f+.034f*(1-t)+.022f*Sin(PI*t);
                return new V(x*w,.065f-.198f*t+.018f*Abs(x)*Sin(PI*t),
                    .204f+.047f*Sin(t*PI*.901f)-.044f*Abs(x)*(1-t*t));
            }
            m.Patch(Gold,Metal,10,15,Keel,false,Bronze,(u,t)=>.28f*t+1.25f*Abs(u-.44f));
            m.Thread(Pearl,Metal,16,.005f,t=>Keel(.5f,t),.001f);
            for(int side=0;side<=1;side++)
            {
                m.Thread(Bronze,Metal,14,.007f,t=>Keel(side,t),.002f);
                for(int j=0;j<3;j++)
                {
                    float y=.416f+j*.119f;
                    m.Thread(Hide,Leather,5,.0036f,t=>Keel(.5f+(side-.5f)*(.32f+.59f*t),y+.089f*t)+.002f*Z,.001f);
                }
            }
            m.Oval(new V(0,.156f,-.159f),new V(.089f,.101f,.092f),Plum,Leather,14);
            m.Ring(new V(0,.169f,-.211f),.092f*X,.084f*Y,.018f,Gold,Metal);
        }

        // The lens, leather seal and both metal eyelids all follow one swept profile.
        static void Visor(SunTailor m,int s)
        {
            V Lens(float u,float t)
            {
                float y=2*u-1;
                float h=Pow(Max(.001f,Sin(t*PI)),.759f);
                return new V(s*(.012f+.143f*t),-.019f+.057f*t+.044f*h*y,
                    .21f-.114f*t*t+.024f*h*(1-y*y));
            }
            m.Patch(Sea,Metal,10,18,Lens,false,Midnight,(u,t)=>1.07f*u+.21f*t);
            for(int edge=0;edge<=1;edge++)
            {
                V Rim(float t)=>Lens(edge,t);
                m.Thread(Hide,Leather,17,.02f,t=>Rim(t)-.013f*Z,.014f,8);
                m.Thread(edge==1?Gold:Bronze,Metal,17,.012f,Rim,.009f,8);
                m.Thread(edge==1?Pearl:Sun,Metal,17,.003f,t=>Rim(t)+.01f*Z,.002f);
            }
            m.Thread(Jade,Hot,14,.006f,t=>Lens(.491f+.115f*Sin(PI*t),.135f+.674f*t),.002f);
            m.Oval(Lens(.548f,.349f),new V(.008f,.014f,.008f),Mint,Hot,10);
            V wing=Lens(1,1), tip=new V(s*.188f,.091f,-.051f);
            m.Thread(Sun,Metal,10,.013f,t=>Arc(wing,new V(s*.186f,.041f,.03f),tip,t),.002f);
            m.Thread(Bronze,Metal,8,.011f,t=>Arc(wing,new V(s*.177f,-.051f,.064f),
                new V(.161f*s,-.055f,-.023f),t));
            for(int i=0;i<3;i++)
            {
                float d=.027f*i;
                V root=new V(s*(.14f-.013f*i),.014f-d,.107f);
                V bend=new V(s*(.13f-.033f*i),-.094f-d*.47f,.19f+.009f*i);
                V end=new V(s*(.067f-.026f*i),-.132f-d*.58f,.177f+.006f*i);
                // Engraved flight feathers follow the jaw to the point of the veil.
                V Scale(float u,float t)
                {
                    float w=(2*u-1)*.021f*Sin(PI*t);
                    return Arc(root,bend,end,t)+new V(.79f*w*s,-.612f*w,-.38f*Abs(w));
                }
                m.Patch(i==1?Pine:Bronze,Metal,6,10,Scale,false,i==1?Sea:Gold);
                m.Thread(Gold,Metal,10,.005f,t=>Scale(.5f,t),.002f);
            }
            for(int i=0;i<2;i++)
            {
                float h=.019f*i;
                m.Thread(i==0?Gold:Bronze,Metal,13,.005f,t=>Arc(
                    new V(s*.002f,-.177f+h,.156f+h),
                    new V(s*.145f,-.144f+h,.184f),new V(s*.143f,-.084f+h,.039f),t));
            }
        }

        // Place hinges inside the brass ferrules so that the sections overlap.
        static readonly float[] Knots={0,.335f,.761f,1};
        static V BraidPoint(float t)=>new V(.096f*Sin(t*4),-.55f*t*t-.088f*t,-.776f*t);
        static void Braid(SunTailor m,int section)
        {
            float start=Knots[section],end=Knots[section+1];
            V Axis(float t)=>BraidPoint(t)-BraidPoint(start);
            for(int i=0;i<3;i++)
                m.Thread(i==1?Hide:Ink,Leather,CeilToInt(54*(end-start)),Lerp(.034f,.017f,start),v=>
                {
                    float t=Lerp(start,end,v);
                    float a=Tau*(t*5+i/3f);
                    return Axis(t)+(.031f-.017f*t)*(X*Sin(a)+.62f*Y*Sin(2*a)-Z*.33f*Sin(2*a));
                },Lerp(.034f,.017f,end),6);
            for(int i=0;i<5;i++)
            {
                float t=.098f+i*.213f;
                if(t<start || t>=end)continue;
                m.Link(Axis(t),Axis(t+.049f),.069f-.038f*t,i==2?Jade:Gold,i==2?Hot:Metal,-1,10);
                m.Link(Axis(t+.02f),Axis(t+.031f),.071f-.038f*t,Bronze,Metal,-1,10);
            }
            if(section==2)Feather(m,Axis(1),Axis(1)+new V(.067f,-.21f,-.094f),Axis(1)+new V(.049f,-.322f,-.28f),
                .063f*X,Ruby,Orange,Honey);
        }

        static void Talisman(SunTailor m)
        {
            V hub=new V(0,.449f,-.212f);
            m.Oval(hub,new V(.204f,.221f,.078f),Hide,Leather,24);
            m.Ring(hub-.041f*Z,.191f*X,.204f*Y,.013f,Sun,Metal,32);
            V o=hub-.072f*Z;
            m.Oval(o,new V(.174f,.19f,.032f),Pine,Metal,24);
            for(int i=0;i<12;i++)
            {
                float a=i*Tau/12;
                V outward=X*Sin(a)+Y*Cos(a), side=X*Cos(a)-Y*Sin(a);
                V petal=o-.027f*Z;
                for(int s=-1;s<=1;s+=2)
                    m.Thread(i%2==0?Gold:Bronze,Metal,7,.009f,t=>petal+
                        outward*(.058f+t*(i%2==0?.115f:.088f))+
                        side*(.031f*s*Sin(PI*t)+.018f*t*t),.004f);
                m.Oval(petal+.181f*outward,new V(.01f,.01f,.011f),i%3==0?Mint:Honey,Hot,7);
            }
            V c=o-.046f*Z;
            m.Ring(c,.081f*X,.124f*Y,.015f,Gold,Metal);
            m.Oval(c,new V(.076f,.119f,.043f),Ink,Metal,18);
            m.Oval(c-.018f*Z,new V(.057f,.099f,.046f),Jade,Hot,18);
            m.Oval(c-.054f*Z,new V(.024f,.081f,.022f),Pearl,Hot,14);
        }

        static void Sash(SunTailor m)
        {
            // Flared, folded panels with asymmetrical points to clear the legs in a crouch.
            V Skirt(float u,float t)
            {
                float a=Tau*u;
                float pleat=.013f*Sin(11*a+1.9f*t);
                float r=.226f+t*(.087f+pleat);
                return new V(r*Sin(a),.103f-t*(.191f+.11f*Abs(Sin(a))+.056f*Sin(3*a)),
                    (.182f+.055f*t+t*pleat)*Cos(a)-.071f*t);
            }
            m.Patch(Ruby,Silk,54,10,Skirt,true,Scarlet);
            for(int i=0;i<2;i++)m.Thread(i==0?Sun:Gold,Metal,60,i==0?.012f:.006f,t=>Skirt(t,.987f-i*.076f));
            // Belt with contrasting piping, buckle and small side pouch.
            m.Loft(Hide,Leather,24,R(.056f,.236f,.186f,-.013f),R(.104f,.228f,.184f,-.013f),
                R(.167f,.208f,.166f,-.009f),R(.182f,.203f,.163f,-.009f));
            m.Ring(new V(0,.166f,-.011f),.211f*X,.167f*Z,.012f,Sun,Metal);
            m.Ring(new V(0,.074f,-.014f),.235f*X,.188f*Z,.007f,Gold,Metal);
            m.Ring(new V(.041f,.121f,.183f),.068f*X,.056f*Y,.014f,Gold,Metal);
            m.Oval(new V(.195f,.064f,-.105f),new V(.079f,.111f,.127f),Chestnut,Leather,14);
            m.Oval(new V(.221f,.113f,-.104f),new V(.068f,.076f,.129f),Hide,Leather,12);
            m.Oval(new V(.254f,.078f,-.202f),V.one*.025f,Sun,Metal);
        }

        static void Tunic(SunTailor m)
        {
            m.Loft(Plum,Leather,24,R(-.118f,.137f,.107f),R(-.059f,.217f,.175f,-.016f),
                R(.071f,.226f,.166f,-.013f),R(.198f,.169f,.132f),
                R(.33f,.183f,.143f),R(.521f,.255f,.186f,.012f),
                R(.639f,.285f,.164f),R(.711f,.218f,.121f),R(.757f,.1f,.096f));
            m.Loft(Light,Skin,14,R(.671f,.111f,.117f),R(.839f,.087f,.092f),R(.994f,.111f,.12f,.032f));
            for(int s=-1;s<=1;s+=2)
            {
                for(int j=0;j<2;j++)
                {
                    float side=j==0?-1:1;
                    V Strap(float t)=>Arc(new V(.248f*s,.673f,side*.078f),
                        new V(.202f*s,.47f,side*.246f),new V(-.083f*s,.113f,side*.165f),t);
                    m.Thread(Chestnut,Leather,13,.038f,Strap,.03f,8);
                    m.Thread(Gold,Metal,13,.006f,t=>Strap(t)+side*Z*(.038f-.009f*t));
                }
                // Copper pectoral petals flanking the sternum.
                V tip=new V(.037f*s,.291f,.161f);
                Feather(m,new V(s*.244f,.666f,.101f),new V(.152f*s,.575f,.285f),tip,
                    new V(.074f*s,-.022f,0),Bronze,Gold,Honey);
                for(int j=0;j<3;j++)
                {
                    float x=.082f+j*.044f;
                    m.Oval(new V(s*x,.469f+.043f*j,.207f-.005f*j),V.one*.015f,Sun,Metal,7);
                }
            }
            // High layered cape collar. Bias-cut seams wrap diagonally across the back.
            for(int i=0;i<3;i++)
            {
                V Cowl(float a,float t)
                {
                    float r=.322f-.043f*i-.061f*t+.029f*Sin(PI*t);
                    return new V(r*Sin(a),.585f+.064f*i+.148f*t+.061f*Sin(a+i*1.41f)
                        +.023f*Cos(3*a+.623f*i),(.8f*r+.016f)*Cos(a)-.016f);
                }
                m.Patch(i==0?Ruby:Scarlet,Silk,34,7,(u,t)=>Cowl(u*Tau,t),true,i==2?Saffron:Orange);
                m.Thread(i==1?Honey:Sun,Metal,40,.008f,t=>Cowl(t*Tau,.152f));
            }
            m.Oval(Knot,new V(.101f,.092f,.114f),Orange,Silk);
            m.Ring(Knot-.081f*Z,.067f*X,.074f*Y,.01f,Gold,Metal);
            Talisman(m);
        }

        // A common cuff profile follows the boot, bracer or bicep. Slightly turned lips
        // catch the moving key light even on the side facing away from the sun.
        static void Cuff(SunTailor m,float y,float r,float h,int color,int tag,float z=0)
        {
            S At(float t,float k)=>R(y+t*h,r*k,r*k,z);
            m.Loft(color,tag,14,At(-.5f,.91f),At(-.42f,1),At(.38f,1.018f),At(.5f,.94f));
        }

        static void Trousers(SunTailor m)
        {
            m.Loft(Midnight,Silk,18,R(.054f,.101f,.123f),R(-.063f,.127f,.151f,-.009f),
                R(-.176f,.124f,.14f),R(-.306f,.103f,.123f,.016f),
                R(-.408f,.095f,.093f,.009f),R(-.492f,.082f,.094f),
                R(-.54f,.088f,.093f),R(-.604f,.066f,.061f));
            Cuff(m,-.321f,.132f,.061f,Chestnut,Leather,.011f);
            Cuff(m,-.343f,.135f,.01f,Gold,Metal,.011f);
            // Overlapping coat skirts follow each leg rather than stretching across a turn.
            V Panel(float u,float t)
            {
                float a=u*Tau;
                float fold=.009f*Cos(a*7+t*.633f);
                float depth=.153f+fold+.023f*t;
                return new V((.139f+fold+.016f*t)*Sin(a),
                    .042f-t*(.274f+.112f*Sin(a)*Sin(a)+.021f*Cos(5*a)),depth*Cos(a));
            }
            m.Patch(Ruby,Silk,36,10,Panel,true,Orange,(u,t)=>.71f*t+.21f*Cos(8*PI*u));
            m.Thread(Gold,Metal,40,.009f,t=>Panel(t,.999f));
            m.Thread(Bronze,Metal,40,.006f,t=>Panel(t,.891f));
            for(int j=0;j<4;j++)
            {
                float a=.25f*j;
                V Side(float u,float t)=>Panel(a+.089f*(u*2-1)*(1-t*t),t*.969f) +
                    .011f*(Sin(a*Tau)*X+Cos(a*Tau)*Z);
                m.Patch(Plum,Leather,8,9,Side,false,Chestnut);
                for(int k=0;k<=1;k++)m.Thread(Sun,Metal,10,.005f,t=>Side(k,t),.002f);
            }
            m.Oval(-ThighLength*Y,new V(.091f,.096f,.099f),Hide,Leather,14);
            m.Oval(new V(0,-.538f,.078f),new V(.102f,.122f,.068f),Bronze,Metal,16);
            m.Oval(new V(0,-.532f,.103f),new V(.078f,.104f,.053f),Pine,Leather,14);
            m.Thread(Gold,Metal,10,.009f,t=>new V(0,-.41f-t*.203f,.108f+.046f*Sin(PI*t)));
        }

        static void Boot(SunTailor m)
        {
            m.Loft(Hide,Leather,18,R(-.013f,.077f,.079f),R(-.081f,.087f,.097f),
                R(-.153f,.097f,.113f,-.016f),R(-.241f,.093f,.109f,-.016f),
                R(-.434f,.059f,.071f),R(-.518f,.066f,.076f),R(-.572f,.071f,.077f));
            Cuff(m,-.124f,.118f,.091f,Bronze,Leather,-.015f);
            Cuff(m,-.09f,.124f,.022f,Gold,Metal,-.015f);
            Cuff(m,-.177f,.119f,.015f,Sun,Metal,-.015f);
            Cuff(m,-.459f,.083f,.052f,Chestnut,Leather);
            Cuff(m,-.49f,.087f,.018f,Sun,Metal);
            for(int s=-1;s<=1;s+=2)
            {
                m.Thread(Chestnut,Leather,16,.017f,t=>
                {
                    float r=.114f-.045f*t;
                    return new V(r*Sin(Tau*t*s),-.19f-.261f*t,r*Cos(Tau*t)-.013f*(1-t));
                });
                m.Thread(Gold,Metal,12,.008f,t=>new V(s*(.105f-.039f*t),-.165f-.29f*t,
                    -.058f+.048f*t));
            }
            m.Oval(-CalfLength*Y,new V(.074f,.083f,.082f),Hide,Leather,12);
        }

        static void Shoe(SunTailor m)
        {
            m.Patch(Ink,Leather,18,2,(u,v)=>new V(.084f*v*Sin(u*Tau),-.133f,.081f+.191f*v*Cos(u*Tau)),true);
            m.Loft(Ink,Leather,18,R(-.133f,.084f,.191f,.081f),R(-.122f,.099f,.209f,.081f),
                R(-.095f,.103f,.218f,.085f),R(-.084f,.098f,.212f,.083f));
            m.Loft(Chestnut,Leather,18,R(-.093f,.099f,.209f,.082f),R(-.063f,.1f,.212f,.084f),
                R(-.014f,.094f,.172f,.058f),R(.03f,.08f,.114f,.009f),R(.08f,.074f,.087f,-.008f));
            m.Oval(new V(0,-.068f,.225f),new V(.095f,.053f,.088f),Bronze,Metal,16);
            for(int j=0;j<3;j++)
            {
                int i=j;
                m.Thread(i==1?Gold:Hide,i==1?Metal:Leather,9,.013f,t=>
                    new V(.097f*Cos(t*PI),-.069f+(.121f-i*.023f)*Sin(t*PI),.066f+.053f*i));
            }
        }

        static void Shoulder(SunTailor m)
        {
            m.Loft(Pine,Silk,18,R(.106f,.027f,.029f),R(.075f,.096f,.09f),R(.005f,.12f,.111f),
                R(-.096f,.102f,.101f),R(-.21f,.089f,.098f,.011f),R(-.313f,.069f,.074f),
                R(-.401f,.062f,.067f));
            m.Oval(-.394f*Y,V.one*.076f,Hide,Leather,14);
            Cuff(m,-.353f,.087f,.103f,Hide,Leather);
            Cuff(m,-.311f,.092f,.019f,Sun,Metal);
            Cuff(m,-.209f,.102f,.036f,Saffron,Silk,.011f);
            m.Oval(new V(0,.004f,-.012f),new V(.143f,.116f,.138f),Bronze,Metal,16);
            m.Oval(new V(0,-.027f,.054f),new V(.128f,.104f,.095f),Hide,Leather,16);
            for(int j=0;j<3;j++)
            {
                float d=.036f*j;
                m.Thread(j==1?Bronze:Gold,Metal,16,.009f,t=>new V(
                    .131f*Cos(PI*t),.021f-d-.043f*Sin(t*PI),.02f+.134f*Sin(t*PI)),.007f);
            }
            m.Oval(new V(0,-.055f,.158f),new V(.037f,.052f,.021f),Gold,Metal);
            m.Oval(new V(0,-.055f,.174f),new V(.023f,.037f,.012f),Jade,Hot);
            for(int j=-2;j<=2;j++)
            {
                float a=j*.683f;
                V outside=new V(Sin(a),0,-Cos(a)), across=new V(Cos(a),0,Sin(a));
                Feather(m,Y*.086f+outside*.069f,outside*.189f-Y*.072f,
                    outside*.141f-Y*(.257f-.035f*Abs(j)),across*.065f,
                    j%2==0?Bronze:Ruby,j%2==0?Honey:Orange,Gold);
            }
        }

        static void Glove(SunTailor m)
        {
            m.Loft(Light,Skin,14,R(.008f,.061f,.063f),R(-.086f,.074f,.076f),
                R(-.176f,.061f,.064f),R(-.318f,.042f,.046f),R(-.358f,.049f,.048f));
            m.Loft(Hide,Leather,16,R(.011f,.072f,.073f),R(-.091f,.081f,.083f),R(-.161f,.074f,.076f),
                R(-.295f,.055f,.061f),R(-.344f,.061f,.058f));
            Cuff(m,-.067f,.086f,.018f,Bronze,Metal);
            Cuff(m,-.108f,.089f,.041f,Sun,Metal);
            Cuff(m,-.298f,.067f,.048f,Bronze,Metal);
            Cuff(m,-.266f,.07f,.018f,Jade,Hot);
            m.Thread(Gold,Metal,14,.009f,t=>new V(.075f*Sin(t*Tau),-.122f-.149f*t,
                (.076f-.011f*t)*Cos(t*Tau)));
        }

        static void Hand(SunTailor m)
        {
            // Palm, then four individually curled digits and an opposed thumb.
            m.Oval(-.392f*Y,new V(.044f,.084f,.066f),Hide,Leather,12);
            for(int j=0;j<4;j++)
            {
                float z=.043f-.029f*j;
                float l=j==1?.111f:j==3?.078f:.098f;
                V a=new V(0,-.437f,z), b=a+new V(-.009f,-l*.54f,.102f*z),
                    c=a+new V(-.045f,-l,.226f*z);
                m.Link(a,b,.016f,Chestnut,Leather,.014f);
                m.Link(b,c,.014f,Light,Skin,.01f);
                m.Oval(c,V.one*.011f,Light,Skin,6);
            }
            m.Thread(Chestnut,Leather,7,.025f,t=>Arc(new V(-.012f,-.369f,.038f),
                new V(-.054f,-.407f,.081f),new V(-.082f,-.453f,.064f),t),.014f,7);
        }

        // A single seed pod forms the keel. Inlaid vein patterns share the same
        // rocker function as the deck, including the raised leading point.
        static void Deck(SunTailor m)
        {
            V Hull(float u,float v)
            {
                float z=-1.623f+3.591f*v;
                float width=(.441f+.046f*Cos(v*Tau*2))*Pow(Max(.0001f,Sin(PI*v)),.421f);
                float rise=.33f*Pow(Max(0,(v-.721f)/.279f),2)+.07f*Pow(1-v,5);
                float depth=(.077f+.019f*Sin(v*PI))*(1-.43f*Pow(v,6));
                return new V(width*Sin(u*Tau),.095f+rise+depth*Cos(u*Tau),z);
            }
            m.Patch(Midnight,Leather,32,44,Hull,true,Sea,(u,t)=>.72f*Abs(Cos(Tau*u))+.15f*Sin(9*t));
            for(int s=-1;s<=1;s+=2)
            {
                m.Thread(Gold,Metal,39,.021f,t=>Hull(.229f*s,t),.012f,7);
                m.Thread(Mint,Hot,39,.011f,t=>Hull(.312f*s,t),.015f);
                m.Thread(Bronze,Metal,34,.014f,t=>Hull(.144f*s,t));
                for(int i=0;i<8;i++)
                {
                    float v=.029f+i*.109f;
                    m.Thread(i%2==0?Gold:Sun,Metal,9,.009f,
                        t=>Hull(s*(.012f+.112f*Sin(PI*t*.48f)),v+.174f*t*t),.004f);
                }
                V j=new V(s*Jet.x,Jet.y,Jet.z);
                V Thruster(float u,float t)
                {
                    float r=.117f*Pow(1-t,.48f)+.023f+.019f*Sin(PI*2*t);
                    return j+new V(r*Sin(u*Tau)-s*.061f*t,r*Cos(u*Tau),t*.782f);
                }
                m.Patch(Bronze,Metal,18,14,Thruster,true,Ink);
                for(int k=0;k<6;k++)
                {
                    float v=k/6f;
                    m.Thread(k%2==0?Sun:Gold,Metal,7,.012f,t=>Thruster(v+t*.21f,t),.004f);
                }
                m.Ring(j,.139f*X,.139f*Y,.023f,Gold,Metal);
                m.Ring(j-.018f*Z,.112f*X,.112f*Y,.012f,Mint,Hot);
                m.Oval(j,new V(.115f,.115f,.036f),Pine,Metal,16);
                Feather(m,j+.471f*Z,j+new V(.227f*s,.05f,.018f),
                    j+new V(.206f*s,.202f,-.382f),new V(.061f*s,-.071f,0),Bronze,Gold,Mint);
            }
            V pin=Hull(0,.159f);
            m.Ring(pin,.137f*X,.252f*Z,.011f,Sun,Metal);
            m.Oval(pin,new V(.085f,.035f,.161f),Jade,Hot,16);
        }

        static void Plume(SunTailor m)
        {
            for(int j=0;j<3;j++)
            {
                float phase=j*Tau/3;
                m.Patch(Mint,Hot,6,13,(u,t)=>
                {
                    float a=phase+2.53f*t+1.58f*u;
                    float radius=(.092f-.047f*t)*Sqrt(1-t);
                    return new V(radius*Sin(a),radius*Cos(a),-.028f-t*(.64f+.34f*Sin(PI*u)));
                },false,Jade);
            }
            m.Oval(new V(0,0,-.192f),new V(.057f,.057f,.196f),Pearl,Hot,14);
        }

        static void Sail(SunTailor m)
        {
            V Point(float u,float v)
            {
                float width=1.794f+.394f*Sin(PI*u)+.104f*Sin(u*PI*6);
                return Elbow*u-Z*(v*width)+Y*(.192f*Sin(PI*v)-v*.339f*u+.142f*Sin(PI*u)
                    +.034f*Sin(u*Tau*6)*Sin(PI*v));
            }
            m.Patch(Orange,Membrane,36,16,Point,false,Honey,(u,v)=>.63f*v+.31f*Sin(14*u+7*v));
            m.Thread(Chestnut,Leather,26,.06f,t=>Point(t,0),.035f,8);
            m.Thread(Gold,Metal,26,.025f,t=>Point(t,0)+.041f*Y,.013f);
            m.Thread(Gold,Metal,38,.021f,t=>Point(t,1),.01f);
            for(int i=0;i<6;i++)
            {
                float start=i/6f;
                m.Thread(Bronze,Metal,14,.019f,t=>Point(start+.151f*Sin(t*PI/2),t),.008f);
                for(int j=1;j<5;j++)
                {
                    float offset=j*.187f;
                    m.Thread(Pearl,Hot,7,.006f,t=>Point(start+.151f*Sin((offset+t*.316f)*PI/2)
                        +.122f*t,offset+.184f*t),.001f,4);
                }
            }
            m.Ring(Elbow,.136f*X,.135f*Z,.027f,Gold,Metal);
            m.Oval(Elbow,new V(.118f,.084f,.118f),Jade,Hot,16);
        }

        // Use the same feather geometry for the visible vanes and their wind trails.
        public readonly Vector4[] Tips=new Vector4[8];
        public readonly Vector4[] Soles=new Vector4[2];
        public V BoardCenter {get;private set;}
        static V Tip(float t)=>new V(1.867f-1.455f*t*t,.639f-1.344f*t,-.382f-2.184f*t);
        static void Feathers(SunTailor m)
        {
            // Overlapping scythe-shaped vanes follow the wrist on take-off.
            for(int i=7;i>=0;i--)
            {
                float t=i/7f;
                V root=new V(-.123f,-.34f*t,-1.731f*t);
                V end=Tip(t);
                V bend=V.Lerp(root,end,.526f)+new V(.236f,.224f,.191f);
                V width=new V(.131f*t,-.101f,-.274f+.074f*t);
                Feather(m,root,bend,end,width,i%2==0?Sun:Orange,i%2==0?Pearl:Honey,i%3==0?Mint:Gold);
                Feather(m,root+.047f*Y,V.Lerp(root,bend,.684f)+Y*.112f,
                    Arc(root,bend,end,.616f)+.063f*Y,width*.874f,Pine,Jade,Honey);
            }
        }

        Mesh Scarf()
        {
            var mesh=new Mesh {name="Sun courier / Vermilion",hideFlags=HideFlags.HideAndDontSave};
            mesh.MarkDynamic();
            var triangles=new int[2*Steps*(Rails-1)*6];
            var colors=new Color32[Count];
            var uv=new Vector2[Count];
            var red=Dye(Scarlet);
            var gold=new Color32(255,212,77,255);
            var coral=new Color32(255,81,37,255);
            var shadow=new Color32(170,10,49,255);
            int k=0;
            for(int tail=0;tail<2;tail++)
            for(int i=0;i<=Steps;i++)
            for(int j=0;j<Rails;j++)
            {
                int a=(tail*(Steps+1)+i)*Rails+j;
                float t=i/(float)Steps;
                float u=j/(float)(Rails-1);
                float edge=Abs(2*u-1);
                bool trim=j==0 || j==Rails-1 || i==Steps-6 || i==Steps-2 ||
                    (i==Steps-11+(int)(edge*3) && j%2==0);
                colors[a]=trim?gold:Color32.Lerp(Color32.Lerp(red,coral,t),shadow,edge*.61f);
                uv[a]=new Vector2(Silk,t);
                if(i==Steps || j==Rails-1)continue;
                int b=a+Rails;
                triangles[k++]=a;triangles[k++]=a+1;triangles[k++]=b;
                triangles[k++]=b;triangles[k++]=a+1;triangles[k++]=b+1;
            }
            mesh.vertices=cloth;
            mesh.normals=normals;
            mesh.colors32=colors;
            mesh.uv=uv;
            mesh.triangles=triangles;
            mesh.bounds=new Bounds(-Z,V.one*6);
            return mesh;
        }

        // Integrate a travelling tangent wave. Length stays constant through the turn.
        void Streamers(float time,float lean,float boost,float glide,float slack,float walk,float stride,float rhythm,float turn)
        {
            for(int tail=0;tail<2;tail++)
            {
                V p=V.zero;
                float length=tail==0?2.635f:1.867f;
                for(int i=0;i<=Steps;i++)
                {
                    float t=i/(float)Steps;
                    float w=6*time-9.6f*t+1.66f*tail;
                    float vertical=.194f-.31f*tail-.469f*t+.392f*Sin(w)+.171f*boost+.108f*glide
                        -slack*(.41f+.59f*t+.145f*Sin(w));
                    float horizontal=-.989f+.492f*tail-.625f*lean*t+.339f*Cos(.72f*w)+.137f*Sin(2.4f*time);
                    // The motion of the shoulder takes time to travel down the cloth.
                    float ripple=stride-4.9f*t+tail*.79f;
                    horizontal+=walk*(.29f+.46f*turn*t)+.21f*rhythm*Sin(ripple);
                    vertical+=.146f*rhythm*Cos(2*ripple-.4f)-.24f*slack;
                    V dir=new V(horizontal,vertical,-1).normalized;
                    if(i!=0)p+=dir*(length/Steps);
                    float tilt=.758f+.845f*Sin(w*.675f+.49f)+.155f*tail;
                    V across=V.ProjectOnPlane(new V(Cos(tilt),Sin(tilt),0),dir).normalized;
                    V n=V.Cross(across,dir);
                    for(int j=0;j<Rails;j++)
                    {
                        int a=(tail*(Steps+1)+i)*Rails+j;
                        float r=2*j/(float)(Rails-1)-1;
                        float edge=Max(0,(i-Steps+5)*.2f)*(-.199f*(1-Abs(r))+.082f*r);
                        float width=(tail==0?.167f:.103f)*(.67f+.42f*Sin(2.71f*t));
                        float ridge=.061f*Sin(6*r+w);
                        cloth[a]=p+edge*dir+width*(across*r*(1-.27f*t)+n*((1-r*r)*.223f+ridge));
                        normals[a]=(n+across*(r*.45f-.366f*Cos(6*r+w))).normalized;
                    }
                }
            }
            silk.SetVertices(cloth,0,Count,UnityEngine.Rendering.MeshUpdateFlags.DontRecalculateBounds);
            silk.SetNormals(normals);
        }

        static V Knee(V hip,V ankle,V direction)
        {
            V axis=ankle-hip;
            float d=Max(.0001f,axis.magnitude);
            axis/=d;
            float u=(d*d+ThighLength*ThighLength-CalfLength*CalfLength)/(2*d);
            float h=Sqrt(Max(0,ThighLength*ThighLength-u*u));
            return hip+axis*u+V.ProjectOnPlane(direction,axis).normalized*h;
        }

        readonly struct Footfall
        {
            public readonly V ankle;
            public readonly Q shoe;
            public Footfall(V ankle,Q shoe)
            {this.ankle=ankle;this.shoe=shoe;}
        }

        // A phase cycle is two steps. During stance the ankle travels backwards
        // by exactly the rider's progress. The cubic swing restores the distance
        // with matching velocity at both heel strike and toe-off.
        static Footfall Step(SunRun run,int side,float running,float motion,float air)
        {
            float u=Repeat(run.StridePhase/Tau+(side>0?0:.5f),1);
            float support=run.Support;
            float contact=Clamp01(u/support);
            float recovery=InverseLerp(support,1,u);
            float travel=run.PlantReach+run.StrideLength*(SmoothStep(0,1,recovery)-u);
            float swing=Sin(PI*recovery);
            float lift=swing*swing*Lerp(.047f,.208f,running)*(1+.58f*Cos(PI*recovery));
            float heelAngle=Lerp(-13,-5,running);
            float heel=heelAngle*(1-SmoothStep(0,1,contact*3.8f));
            float toeAngle=21+19*running;
            float toe=toeAngle*SmoothStep(0,1,(contact-.41f)/.59f);
            float pitch=motion*(recovery==0?heel+toe:
                Lerp(toeAngle,heelAngle,SmoothStep(0,1,recovery))+
                (16+15*running)*(1+.68f*Cos(PI*recovery))*swing*swing);
            V anchor=new V(side*(run.StanceWidth+.031f*swing),0,travel);
            run.PlantedFoot(side,recovery,ref anchor,out float toeYaw);
            anchor=V.Lerp(new V(.163f*side,0,.087f*side),anchor,motion);
            var act=run.Motion;
            float brake=act.Brake*(1-air),pivot=act.Pivot*(1-air);
            bool lead=side==act.Lead;
            float turnSide=side*act.Side;
            anchor=V.Lerp(anchor,new V(.217f*side,0,lead?.38f:-.304f),brake);
            anchor=V.Lerp(anchor,new V(.269f*side,0,-.21f*turnSide),pivot*.89f);
            float pickUp=lead?0:act.Recovery*(1-air);
            float turningToe=pivot*Max(0,turnSide);
            pitch=Lerp(pitch,lead?-3:18,brake);
            pitch=Lerp(pitch,turnSide>0?26:2,pivot);
            toeYaw+=act.Side*pivot*13;
            Q compass=Q.Euler(0,run.WalkYaw,0);
            Q turn=Q.Euler(0,side*(10-6*motion)+toeYaw*motion,0);
            V world=new V(run.X,run.Y,run.Z)+compass*anchor;
            V forward=compass*(turn*Z),across=compass*(turn*X);
            float Floor(V p)=>SunRun.Ground(p.x,p.z);
            // Tangent plane under a boot, including the lateral camber when
            // looking across the trail. Pivot at the outsole, not the ankle.
            float incline=Atan2(Floor(world+forward*.28f)-Floor(world-forward*.11f),.39f);
            float bank=Atan2(Floor(world+across*.10f)-Floor(world-across*.10f),.20f);
            Q slope=turn*Q.Euler(-incline*Rad2Deg,0,bank*Rad2Deg);
            Q boot=slope*Q.Euler(pitch,0,0);
            float edge=pitch>0?.272f:-.110f;
            anchor.y=Floor(world)-run.Y+.009f+lift*motion*(1-Max(brake,pivot))+.089f*pickUp+.092f*turningToe;
            V ankle=anchor+slope*(Z*edge)-boot*new V(0,-.133f,edge);
            if(air>0)
            {
                // A leading knee comes forward while the trailing foot curls
                // under the tunic. Blend back onto the slope before touchdown.
                float takeoff=SmoothStep(0,1,(run.Vy+6)*.096f);
                V tucked=side>0?new V(.171f,.43f+.16f*takeoff,.26f):
                    new V(-.191f,.32f+.079f*takeoff,-.47f);
                ankle=V.Lerp(ankle,tucked,air);
                boot=Q.Slerp(boot,Q.Euler(side>0?8:44,side*9,0),air);
            }
            return new Footfall(ankle,boot);
        }

        // Limit pelvis height instead of stretching a shin or allowing a heel
        // to hover on a bank. Both lower limbs retain their original lengths.
        static float PelvisLimit(V hip,V ankle)
        {
            float dx=hip.x-ankle.x,dz=hip.z-ankle.z;
            const float reach=ThighLength+CalfLength-.005f;
            return ankle.y+Sqrt(Max(0,reach*reach-dx*dx-dz*dz));
        }

        // Target the wrist in the courier's local space. Keep a bent elbow and
        // use the pole vector to choose which way the elbow opens.
        static void AimArm(ref V upper,ref V lower,V delta,V pole,float weight)
        {
            if(weight<=0)return;
            const float a=.394f,b=.344f;
            V axis=delta.normalized;
            float d=Clamp(delta.magnitude,.16f,a+b-.012f);
            float u=(a*a+d*d-b*b)/(2*d);
            V bend=V.ProjectOnPlane(pole,axis).normalized;
            V elbow=axis*u+bend*Sqrt(Max(0,a*a-u*u));
            upper=V.Slerp(upper.normalized,elbow/a,weight);
            lower=V.Slerp(lower.normalized,(axis*d-elbow)/b,weight);
        }

        public void Draw(float time,V foot,float yaw,float lean,float pitch,float glide,float boost,
            float jump,Action<Mesh,M> append,float roll=0,SunRun run=null)
        {
            float beat=Sin(time*2.26f), bob=Sin(time*5.54f), wind=Sin(time*3.7f);
            lean=Clamp(lean,-1,1);
            float walk=run==null?0:SmoothStep(0,1,run.FootBlend);
            float pace=walk>0?Clamp01(run.StridePower):0;
            float motion=walk>0?SmoothStep(0,1,run.GaitWeight):0;
            float running=walk>0?run.Running:0;
            float stride=walk>0?run.StridePhase:0;
            float turn=walk>0?run.TurnBank:0;
            float push=walk>0?run.Push:0;
            float air=walk>0 && run.Air?SmoothStep(0,1,run.Alt/.61f):0;
            float rhythm=motion*(1-air);
            float reach=walk>0?SmoothStep(0,1,run.CallPose)*(1-air):0;
            var action=run?.Motion;
            float ground=(1-air)*(1-reach);
            float start=walk>0?action.Start*ground:0;
            float brake=walk>0?action.Brake*ground:0;
            float recover=walk>0?action.Recovery*ground:0;
            float pivot=walk>0?action.Pivot*ground:0;
            float twist=walk>0?pivot*action.Side:0;
            float catchSide=walk>0?brake*action.Lead:0;
            float watch=walk>0?action.Idle:0;
            float transfer=Sin(walk*PI);
            float tuck=Sin(.5f*roll*Deg2Rad);
            float spread=SmoothStep(0,1,glide)*(1-.73f*tuck)*(1-walk);
            Q heading=Q.Euler(-pitch,yaw,-lean*13+.8f*wind);
            Q bank=heading*Q.Euler(0,0,roll);
            // The rotation centre is inside the pelvis, not at the feet.
            V origin=foot+(heading*Y-bank*Y)*1.195f;
            if(walk>0)
            {
                origin=V.Lerp(origin,new V(run.X,run.Y,run.Z),walk);
                bank=Q.Slerp(bank,Q.Euler(0,run.WalkYaw,0),walk);
            }
            M basis=M.TRS(origin,bank,V.one);
            void Put(Mesh mesh,V at,Q rotation)
                =>append(mesh,basis*M.TRS(at,rotation,V.one));
            // Fold the board into a trailing seed, rising beside the right
            // shoulder only after the bindings have cleared both ankles.
            M board=basis;
            if(walk>0)
            {
                float slip=SmoothStep(0,1,walk/.67f);
                float dock=SmoothStep(0,1,(walk-.34f)/.55f);
                float hinge=SmoothStep(0,1,(walk-.54f)/.46f);
                float drift=Sin(2.74f*time+.92f);
                V offset=new V((1.06f+.083f*wind+.17f*rhythm+.22f*turn)*slip,
                    (.93f+.089f*drift-.22f*pace+.06f*Sin(stride-1.2f)*rhythm)*dock,
                    (-.58f-.42f*pace-.19f*push-.14f*Sin(time*1.84f))*slip);
                offset+=new V(.24f*brake+.29f*pivot,.19f*brake+.26f*pivot,.62f*brake-.47f*start-.63f*pivot);
                offset=V.Lerp(offset,new V(1.34f,1.87f,.42f),action.Float);
                var hover=Q.Euler((-63+23*pace+6*drift-10*push-17*brake)*hinge,
                    (18-23*turn+5*wind-33*twist)*slip,(-16-13*turn+7*beat+17*catchSide)*hinge);
                hover=Q.Slerp(hover,Q.Euler(-13,-29,8),action.Float);
                hover*=Q.Slerp(Q.identity,Q.Euler(0,0,-action.Spin),watch);
                board=basis*M.TRS(offset,hover,V.Lerp(V.one,new V(.42f,.46f,.31f),slip));
            }
            BoardCenter=board.MultiplyPoint3x4(V.zero);
            append(deck,board);

            float crouch=Max(boost,Max(tuck,jump*.56f));
            V waist=new V(.067f*lean,1.293f+.017f*beat-.166f*crouch-.027f*Abs(lean),
                -.051f+.034f*boost-.049f*jump);
            Q body=Q.Euler(15+2*beat+16*crouch,-22+lean*11+wind*3,-lean*13);
            Q stance=Q.Euler(0,-26,0);
            Q head=Q.Euler(2+6*boost-.55f*pitch,lean*25+6*beat,-lean*3+2*wind);
            Footfall left=default,right=default;
            if(walk>0)
            {
                left=Step(run,-1,running,motion,air);
                right=Step(run,1,running,motion,air);
                // Right heel strike at 0. Reach with that hip, counter-rotate the
                // chest, then transfer weight over the supporting foot.
                float drive=Cos(stride+.13f)*rhythm;
                float sway=Sin(stride+.43f*running)*rhythm;
                float sink=Cos(2*stride-Lerp(.28f,1.77f,running));
                float rest=1.222f+.005f*beat;
                float height=Lerp(rest,Lerp(1.168f,1.133f,running)-Lerp(.043f,.071f,running)*sink,motion);
                float idle=(1-motion)*(1-air)*(1-reach)*Sin(1.65f*time);
                V pelvis=new V(Lerp(.067f,.033f,running)*sway-.039f*reach+.022f*idle,
                    Lerp(height,1.126f,air)-.092f*run.Thump-.05f*reach-.029f*Abs(push),
                    .05f*reach-.022f*running+.021f*push);
                pelvis+=new V(-.068f*watch+.073f*twist-.066f*catchSide,
                    -.107f*start-.181f*brake-.194f*pivot-.037f*watch,
                    .038f*start-.109f*brake-.055f*pivot);
                Q hips=Q.Euler(0,-(11+3*running)*drive-6*reach-11*twist-9*catchSide-7*watch,
                    3.7f*sway+1.14f*idle-4*watch);
                V socket=hips*(.134f*X);
                float limit=Min(PelvisLimit(pelvis-socket,left.ankle),PelvisLimit(pelvis+socket,right.ankle));
                float soften=Max(0,.042f-Abs(pelvis.y-limit));
                pelvis.y=Min(pelvis.y,limit)-soften*soften/.168f;
                waist=V.Lerp(waist,pelvis,walk)+Y*(.082f*transfer);
                stance=Q.Slerp(stance,hips,walk);
                float shoulderYaw=(10+7*running)*Cos(stride-.16f)*rhythm;
                body=Q.Slerp(body,Q.Euler(2+4*motion+12*running+beat+7*air+7*reach+7*push+1.75f*sink*rhythm,
                    shoulderYaw+8*turn-22*reach+1.9f*wind,-3.7f*sway-5*reach-9*turn-1.8f*idle),walk);
                head=Q.Slerp(head,Q.Euler(1.6f+1.5f*beat+4*reach-4*air+3*running+.84f*rhythm*sink,
                    3*wind+7*reach+15*turn+1.35f*drive,1.3f*sway-4*reach-4*turn),walk);
                body*=Q.Euler(walk*(10*start+12*brake+9*pivot-5*recover-4*watch),
                    walk*(21*twist+17*catchSide+16*watch-7*action.Glove),
                    walk*(6*twist-8*catchSide-6*watch));
                head*=Q.Euler(walk*(-5*start+8*brake+13*watch-8*action.Flick),
                    walk*(27*twist+7*catchSide+46*watch),walk*(6*twist-7*watch));
            }
            Put(coat,waist,body);
            Put(sash,waist,Q.Slerp(body,stance,.76f*walk));
            V skull=waist+body*new V(0,1.034f,.048f);
            Put(helmet,skull,head);
            V crown=skull+head*new V(0,.151f,-.202f);
            float slack=walk*(1-.67f*pace-.25f*air);
            Q plait=Q.Euler(6+17*boost+7*wind-31*slack+3*Sin(2*stride-.5f)*rhythm,
                -19+24*lean+12*Sin(4.3f*time)-13*turn,9*beat+5*Sin(stride-.47f)*rhythm);
            for(int section=0;section<braid.Length;section++)
            {
                if(section>0)
                {
                    float delayed=stride-section*(.52f+.23f*running);
                    plait*=Q.Euler(4.5f*rhythm*Sin(2*delayed)-3*push,
                        -6*turn+walk*2.5f*Sin(time*3.12f-section*.64f),7*Sin(delayed)*rhythm);
                }
                Put(braid[section],crown,plait);
                crown+=plait*(BraidPoint(Knots[section+1])-BraidPoint(Knots[section]));
            }
            Streamers(time,lean,boost+.68f*brake+.66f*pivot,spread,slack,walk,stride,rhythm,turn+twist);
            Put(silk,waist+body*Knot,Q.identity);

            for(int s=-1;s<=1;s+=2)
            {
                V hip=waist+stance*(X*(.134f*s));
                V ankle=new V(.085f*s,.322f,.397f*s);
                float toe=s<0?-56:-6;
                Q shoePose=Q.Euler(0,toe,0);
                if(walk>0)
                {
                    Footfall step=s<0?left:right;
                    ankle=V.Lerp(ankle,step.ankle,walk)+Y*(transfer*(s>0?.116f:.212f));
                    shoePose=Q.Slerp(shoePose,step.shoe,walk);
                }
                V knee=Knee(hip,ankle,Q.Euler(0,Lerp(toe+lean*8+13*s,6*s,walk),0)*Z);
                Put(thigh,hip,Q.FromToRotation(-Y,knee-hip));
                Put(boot,knee,Q.FromToRotation(-Y,ankle-knee));
                Put(shoe,ankle,shoePose);
                Soles[s<0?0:1]=basis.MultiplyPoint3x4(ankle+shoePose*new V(0,-.133f,.085f));

                // Hands open out to balance the wing. Pull both elbows in for the roll.
                var shoulder=waist+body*new V(.294f*s,.641f,0);
                float hold=.58f*boost+tuck;
                float raise=.74f*spread+.264f*jump-.24f*lean*s+.062f*beat;
                V upper=new V(s*(.7f+.24f*spread-.19f*hold),-.85f+raise,-.33f+s*.38f-.46f*boost);
                V lower=new V(s*(.77f+.23f*spread-.56f*hold),-.42f+raise+.38f*hold+.093f*bob,
                    .122f+.65f*s+.772f*hold);
                if(walk>0)
                {
                    float armPhase=stride+(s<0?PI:0);
                    float swing=Cos(armPhase-.12f);
                    float angle=-.117f-.21f*running-(.43f+.32f*running)*swing*rhythm+.039f*wind;
                    float elbowFlex=.29f+(.19f+.85f*running-(.14f+.16f*running)*Cos(armPhase-.52f))*rhythm;
                    float fore=angle+elbowFlex+.065f*Sin(armPhase-.7f)*rhythm;
                    V arm=new V(s*(.225f+.29f*transfer+.05f*running),-Cos(angle),Sin(angle));
                    V hand=new V(-s*(.055f+.18f*running+.11f*Max(0,-swing)*rhythm),-Cos(fore),Sin(fore));
                    // An arm catches the braking weight. The other sweeps behind
                    // to open the silhouette, then the chest leads the recovery.
                    float brace=Clamp01(brake+pivot);
                    float lead=s*(catchSide+twist);
                    arm+=new V(.38f*s*brace,.39f*brace,-.54f*lead-.37f*start+.17f*recover);
                    hand+=new V(.27f*s*brace,.46f*brace-.23f*lead,-.63f*lead+.25f*start);
                    if(watch>0)
                    {
                        if(s>0)
                        {
                            V temple=skull+head*new V(.329f,-.073f,.19f);
                            AimArm(ref arm,ref hand,temple-shoulder,new V(.92f,-.51f,-.14f),action.Glove);
                            AimArm(ref arm,ref hand,new V(.819f,1.694f,.418f)-shoulder,new V(.43f,-1,-.55f),action.Flick);
                        }
                        else AimArm(ref arm,ref hand,waist+new V(-.304f,.119f,.027f)-shoulder,
                            new V(-1,-.28f,-.75f),watch);
                    }
                    arm=V.Lerp(arm,new V(.83f*s,-.36f-.29f*s,-.52f*s),air);
                    hand=V.Lerp(hand,new V(.47f*s,.08f-.42f*s,.51f-.33f*s),air);
                    arm=V.Lerp(arm,s>0?new V(.08f,-.39f,.93f):new V(-.62f,-.74f,-.43f),reach);
                    hand=V.Lerp(hand,s>0?new V(.09f,.34f+.04f*bob,1):new V(-.42f,-.87f,.096f),reach);
                    upper=V.Lerp(upper,arm,walk);lower=V.Lerp(lower,hand,walk);
                }
                Put(sleeve,shoulder,Q.FromToRotation(-Y,upper));
                V elbow=shoulder+upper.normalized*.394f;
                M forearm=basis*M.TRS(elbow,Q.FromToRotation(-Y,lower),new V(s,1,1));
                append(gauntlet,forearm);
                float wristBend=walk*(s*7*Sin(stride-.51f)*rhythm+(s>0?12*reach:0));
                if(s>0 && watch>0)wristBend+=23*action.Glove-31*action.Flick;
                append(palm,forearm*M.TRS(-.344f*Y,Q.Euler(wristBend,0,0),V.one)*M.Translate(.344f*Y));

                M side=board*M.Scale(new V(s,1,1));
                float flow=Lerp(.294f+boost*2.113f+.267f*spread,.152f,walk)*(1+.116f*Sin(37*time+s));
                append(thrust,side*M.TRS(Jet,Q.identity,new V(1,1,flow)));
                M open=side*M.TRS(Pivot,Q.Euler(0,0,spread*(5*wind-3*s*lean)),
                    new V(.063f+.937f*spread,.087f+.913f*spread,.625f+.375f*spread));
                append(wing,open);
                float flare=spread*(12*Sin(4.1f*time+.81f)-11*lean*s+7*boost);
                M wrist=open*M.TRS(Elbow,Q.Euler(0,0,flare),V.one);
                append(primaries,wrist);
                for(int vane=0;vane<4;vane++)
                    Tips[(s<0?0:4)+vane]=wrist.MultiplyPoint3x4(Tip(vane*2f/7));
            }
        }
    }
}
