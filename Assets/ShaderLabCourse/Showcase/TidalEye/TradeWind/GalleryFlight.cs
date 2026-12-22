using UnityEngine;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector3;

namespace ShaderLabCourse.Showcase.TradeWind
{
    // A closed, time-parametrised dolly and an independent focus rail. The sea and
    // the gardens never change coordinate systems. Even at the seam velocity is continuous.
    internal sealed class GalleryFlight
    {
        const float Period=120;
        readonly struct Key
        {
            public readonly float Time, Lens;
            public readonly V Eye,Aim;
            public Key(float t,float x,float y,float z,float a,float b,float c,float fov)
            { Time=t; Eye=new V(x,y,z); Aim=new V(a,b,c); Lens=fov; }
        }
        static readonly Key[] Rail={
            new Key(0, -101,9,-65, -116,12,1, 44),
            new Key(6, -109,6,-34, -116,13,17, 47),
            new Key(12, -115,5,4, -115,11,38, 51),
            new Key(17, -115,7,32, -115,11,63, 54),
            new Key(21, -115,11,51, -121,17,78, 49),
            new Key(25, -118,17,66, -124,17.5f,75, 42),
            new Key(28, -119,17.36f,68, -124,16.89f,75, 39),
            new Key(31, -115,22,74, -128,17.65f,80, 47),
            new Key(36, -113,33,89, -142,23,104, 48),
            new Key(40, -118,40,104, -132,37,132, 52),
            new Key(44, -119,44,123, -117,53,159, 55),
            new Key(48, -135,46,137, -117,51,166, 54),
            new Key(51, -146,49,154, -121,46,165, 51),
            new Key(54, -140,55,176, -115,41,155, 51),
            new Key(58, -114,67,181, -111,33,116, 53),
            new Key(64, -95,82,117, -114,14,43, 53),
            new Key(68, -97,71,68, -65,21,30, 56),
            new Key(73, -65,45,21, -24,16,48, 52),
            new Key(80, -14,19,8, 40,16,47, 46),
            new Key(85, 26,19,1, 51,17,47, 52),
            new Key(89, 60,13,-19, 98,10,22, 49),
            new Key(94, 91,10,-18, 97,8,18, 48),
            new Key(97, 96,8,-26, 70,7,8, 44),
            new Key(101, 65,7,-34, 35,7,-1, 43),
            new Key(107, 14,6,-52, -28,8,-16, 43),
            new Key(114, -51,10,-72, -95,11,-35, 46),
            new Key(118, -94,10,-65, -118,11,-5, 43)
        };
        // The ship sails the canal under its grand arch, rounds the gardens,
        // then reaches back across open water. Keel and wake sample the same curve.
        static readonly Key[] Course={
            Hull(0,-115,-27), Hull(7,-115,8), Hull(14,-115,43),Hull(18,-115,61),
            Hull(23,-120,69), Hull(30,-153,68),Hull(39,-188,48),Hull(48,-193,-18),
            Hull(58,-123,-91),Hull(67,-28,-64),Hull(78,72,-38),Hull(86,106,-2),
            Hull(92,105,18),Hull(97,74,5),Hull(105,-6,-12),Hull(112,-72,-31),
            Hull(116,-103,-40)
        };
        static Key Hull(float t,float x,float z)=>new Key(t,x,0,z,0,0,0,0);
        static Key Sample(Key[] keys,float time)
        {
            float t=Repeat(time,Period);
            int n=keys.Length,i=0;
            while(i+1<n && keys[i+1].Time<=t)++i;
            var a=keys[(i+n-1)%n];var b=keys[i];var c=keys[(i+1)%n];var d=keys[(i+2)%n];
            float ta=a.Time-(i==0?Period:0),tc=c.Time+(i+1>=n?Period:0),td=d.Time+(i+2>=n?Period:0);
            float span=tc-b.Time,u=(t-b.Time)/span;
            float l=u*(1-u)*(1-u)*span/(tc-ta),r=u*u*(u-1)*span/(td-b.Time);
            float blend=u*u*(3-2*u);
            V Curve(V p,V q,V s,V e)=>q+(s-q)*blend+(s-p)*l+(e-q)*r;
            V eye=Curve(a.Eye,b.Eye,c.Eye,d.Eye), aim=Curve(a.Aim,b.Aim,c.Aim,d.Aim);
            return new Key(t,eye.x,eye.y,eye.z,aim.x,aim.y,aim.z,Lerp(b.Lens,c.Lens,blend));
        }
        public static V Ship(float t)=>Sample(Course,t).Eye;
        public readonly Vector4[] Wake=new Vector4[16];
        public static V Velocity(float t)=>(Ship(t+.06f)-Ship(t-.06f))/.12f;
        public void Trail(float t)
        {
            float time=t;
            for(int i=0;i<Wake.Length;i++)
            {
                V p=Ship(time);
                float knots=Velocity(time).magnitude;
                Wake[i]=new Vector4(p.x,p.z,Clamp01(knots/7),time);
                time-=Min(.47f,2.4f/Max(knots,.1f));
            }
        }

        public V Eye {get;private set;}
        public Quaternion Look {get;private set;}
        public float Lens {get;private set;}
        public bool Free {get;private set;}
        public float DetailRange {get;private set;}
        float desiredRange;
        float yaw,pitch,ease=1,oldLens;
        V oldEye;
        Vector2 pointer,pan;
        int dragButton=-1;
        public void Place(V position,float bearing,float tilt,float field)
        {
            DetailRange=0;
            Eye=position;yaw=bearing;pitch=tilt;Lens=field;
            Look=Quaternion.Euler(pitch,yaw,0);
            Free=true;pan=Vector2.zero;dragButton=-1;
        }
        static readonly V Tower=new V(-33,13,59);
        public void DetailView(int index,bool snap)
        {
            float current=DetailRange;
            desiredRange=index%3==0?46:index%3==1?155:335;
            Place(Tower,18,6,46);
            DetailRange=snap || current<=0?desiredRange:current;
            Eye=Tower-Look*V.forward*DetailRange;
        }
        public void Dolly(float wheel,float dt)
        {
            desiredRange=Clamp(desiredRange*Exp(-wheel*.13f),24,430);
            DetailRange=Lerp(DetailRange,desiredRange,1-Exp(-dt*5));
            if(Abs(DetailRange-desiredRange)<.04f)DetailRange=desiredRange;
            Eye=Tower-Look*V.forward*DetailRange;
        }
        public void CloudView(int index)
        {
            if(index==0)Place(new V(-93,7,-67),-13,-12,56);
            else if(index==1)Place(new V(-82,124,-156),14,-3,66);
            else Place(new V(-82,191,-110),-17,11,66);
        }
        public void OcclusionView(int index)
        {
            switch(index%3)
            {
                case 0: Place(new V(-29,17,53),-33,0,74);break;
                case 1: Place(new V(-53,8,2),23,-4,46);break;
                default: Place(new V(328,14,186),27,-14,63);break;
            }
        }
        public void SideView(V origin,Quaternion direction)
        {
            if((origin-new V(-33,16,55)).sqrMagnitude<16*16)
            {
                Place(new V(-6,29,26),-46,24,69);
                return;
            }
            V eye=origin+direction*V.right*41+V.up*33;
            V ray=(origin+direction*V.forward*36-eye).normalized;
            Place(eye,Atan2(ray.x,ray.z)*Rad2Deg,-Asin(ray.y)*Rad2Deg,69);
        }
        public void CoastView(int index)
        {
            V pos,aim;
            switch(index%4)
            {
                case 0: pos=new V(-300,19,43);aim=new V(-370,31,-111);break;
                case 1: pos=new V(290,23,110);aim=new V(362,33,262);break;
                case 2: pos=new V(-236,39,259);aim=new V(-132,42,401);break;
                default: pos=new V(75,79,-177);aim=new V(-16,6,47);break;
            }
            var forward=(aim-pos).normalized;
            Place(pos,Atan2(forward.x,forward.z)*Rad2Deg,-Asin(forward.y)*Rad2Deg,46);
        }
        public void PointerEvent(Event e)
        {
            if(e.button>1)return;
            if(e.type==EventType.MouseDown)
            {
                dragButton=e.button;
                pointer=e.mousePosition;
            }
            else if(e.button==dragButton && (e.type==EventType.MouseDrag || e.type==EventType.MouseUp))
            {
                var delta=e.mousePosition-pointer;
                pan+=delta;
                pointer=e.mousePosition;
                if(e.type==EventType.MouseUp)dragButton=-1;
            }
        }
        Quaternion oldLook;
        public void Shot(float time,float dt)
        {
            if(Free)return;
            var k=Sample(Rail,time);
            ease=Min(1,ease+dt*.43f);
            float f=SmoothStep(0,1,ease);
            Eye=V.Lerp(oldEye,k.Eye,f);
            var look=Quaternion.LookRotation(k.Aim-k.Eye,V.up);
            Look=ease>=1?look:Quaternion.Slerp(oldLook,look,f);
            Lens=Lerp(oldLens,k.Lens,f);
        }
        public void Control(float time,float dt,bool clouds=false,bool tracking=false)
        {
            var turn=pan*(128f/Max(1,Screen.height));
            pan=Vector2.zero;
            if(!Application.isFocused){dragButton=-1;turn=Vector2.zero;}
            float KeyTurn(KeyCode key)=>Input.GetKeyDown(key)?1.5f:Input.GetKey(key)?dt*54:0;
            turn.x+=KeyTurn(KeyCode.RightArrow)-KeyTurn(KeyCode.LeftArrow);
            turn.y+=KeyTurn(KeyCode.DownArrow)-KeyTurn(KeyCode.UpArrow);
            int x=(Input.GetKey(KeyCode.D)?1:0)-(Input.GetKey(KeyCode.A)?1:0);
            int y=(Input.GetKey(KeyCode.E)?1:0)-(Input.GetKey(KeyCode.Q)?1:0);
            int z=(Input.GetKey(KeyCode.W)?1:0)-(Input.GetKey(KeyCode.S)?1:0);
            float wheel=Input.mouseScrollDelta.y;
            if(DetailRange>0)
            {
                if(x==0 && y==0 && z==0 && turn.sqrMagnitude==0 && !Input.GetKeyDown(KeyCode.C))
                {
                    Dolly(wheel,dt);
                    return;
                }
                DetailRange=0;
            }
            if(!clouds && Input.GetKeyDown(KeyCode.C) && Free)
            {
                Free=false;oldEye=Eye;oldLook=Look;oldLens=Lens;ease=0;
                return;
            }
            if(!Free && (x!=0 || y!=0 || z!=0 || turn.sqrMagnitude>0 || wheel!=0 || (!tracking && Input.GetKeyDown(KeyCode.C))))
            {
                Free=true;
                var forward=Look*V.forward;
                yaw=Atan2(forward.x,forward.z)*Rad2Deg;
                pitch=-Asin(Clamp(forward.y,-1,1))*Rad2Deg;
            }
            if(!Free){if(!tracking)Shot(time,dt);return;}
            yaw+=turn.x;
            pitch=Clamp(pitch+turn.y,-88,88);
            Look=Quaternion.Euler(pitch,yaw,0);
            Lens=Clamp(Lens*Exp(-wheel*.066f),20,79);
            float speed=Input.GetKey(KeyCode.LeftShift)?43:Input.GetKey(KeyCode.LeftControl)?3:13;
            if(clouds)speed*=1.74f;
            var p=Eye+V.ClampMagnitude(Look*new V(x,0,z)+V.up*y,1)*dt*speed;
            // Keep free observation in step with the larger sailing chart.
            float range=Voyage.Limit+35;
            Eye=new V(Clamp(p.x,-range,range),Clamp(p.y,2.15f,clouds?241:179),Clamp(p.z,-range,range));
        }
        public void Follow(V eye,V aim,float lens)
        {
            Eye=eye;Look=Quaternion.LookRotation(aim-eye,V.up);Lens=lens;Free=false;
        }
    }
}
