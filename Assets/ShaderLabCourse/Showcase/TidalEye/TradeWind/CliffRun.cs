using UnityEngine;
using static UnityEngine.Mathf;

namespace ShaderLabCourse.Showcase.TradeWind
{
    // One continuous course in world coordinates. The same discs define art and collision.
    internal sealed class CliffRun
    {
        public static readonly Vector4[] Isles={
            new Vector4(-155,90,9,7), new Vector4(-155,108,6,8.3f),
            new Vector4(-149,123,7,15), new Vector4(-158,139,6.4f,16.4f),
            new Vector4(-161,166,7.6f,20), new Vector4(-154,183,7,25),
            new Vector4(-151,204,9,26)
        };
        public static readonly Vector2 Thermal=new Vector2(-159.5f,149.5f);
        public static Vector2 Center(int i)=>new Vector2(Isles[i].x,Isles[i].y);
        public static Vector3 Point(Vector2 p,float y)=>new Vector3(p.x,y,p.y);
        public Vector3 Foot=>Point(pos,height);
        public float Yaw {get;private set;}
        public float ViewYaw;
        public float Pitch;
        public float Distance;
        public float Stride {get;private set;}
        public float Speed=>velocity.magnitude;
        public float Vertical {get;private set;}
        public float Age {get;private set;}
        public float FinishTime {get;private set;}
        public int Checkpoint {get;private set;}
        public int Ground {get;private set;}
        public int Lives {get;private set;}
        public int Falls {get;private set;}
        public bool Active {get;private set;}
        public bool Climbing=>ledge>=0;
        public bool Gliding {get;private set;}
        public bool Won=>FinishTime>0;
        public bool Ended=>Won || Lives==0;
        public bool Combat=>Active && !Ended && (Checkpoint==2 || Checkpoint==5) && GuardHP>0;
        public int GuardHP {get;private set;}
        public int Defeats {get;private set;}
        public float Lock {get;private set;}
        public float Pulse {get;private set;}
        public float Hurt {get;private set;}
        public float Boost {get;private set;}
        public Vector3 Source {get;private set;}
        public Vector3 Enemy {get;private set;}
        public Vector2 Aim {get;private set;}
        public float Telegraph => Combat && cycle>1.6f && cycle<3.65f?(cycle-1.6f)/2.05f:-1;
        public int Sound {get;private set;}
        public int Next=>Min(Checkpoint+1,Isles.Length-1);
        public string Line {get;private set;}
        public float Notice {get;private set;}
        public float Floor=>Isles[Checkpoint].w;
        public Vector2 Position=>pos;
        Vector2 pos,velocity,start,top;
        float height,coyote,jumpBuffer,cycle,climbStart,climbAge,climbTime;
        int ledge=-1;
        bool hit,locked;
        public void Begin()
        {
            Active=true; Lives=3; Falls=Checkpoint=Defeats=GuardHP=0;
            FinishTime=Age=Hurt=Notice=Lock=Boost=Stride=0; Pulse=8; Sound=5;
            Place(); ResetView();
        }
        public void Exit(){Active=false;Sound=0;}
        public void ResetView(){ViewYaw=0;Pitch=17;Distance=11.8f;}
        public int TakeSound(){int s=Sound;Sound=0;return s;}
        void Place()
        {
            ledge=-1;Ground=Checkpoint;
            pos=Center(Checkpoint)-Vector2.up*(Checkpoint==0?2f:1);
            height=Floor;Yaw=Vertical=jumpBuffer=0;
            Gliding=false;coyote=.12f;velocity=Vector2.zero;cycle=0;locked=false;
        }
        void Say(string text,float span,int cue){Line=text;Notice=span;Sound=cue;}
        void Injury(bool drowned)
        {
            if(Ended)return;
            if(drowned)
            {
                ++Falls;Place();ResetView();
                Say("风把你送回了最近的落脚点",1.6f,3);
            }
            else
            {
                --Lives;Hurt=.8f; Say("跃出红圈，或用 E 震散风灵",1.4f,3);
            }
        }
        public void Tick(float dt,Vector2 stick,bool jump,bool hold,bool burst)
        {
            if(!Active || dt<=0)return;
            if(jump)jumpBuffer=.16f;
            if(burst && Lock<=0 && !Ended)
            {
                Source=Foot+Vector3.up*1.2f;
                Sound=1;Pulse=0;Lock=1.52f;hit=false;
            }
            int sub=CeilToInt(dt*90);
            for(int j=0;j<sub;j++) Step(dt/sub,stick,hold);
        }
        void Step(float dt,Vector2 axis,bool hold)
        {
            if(Ended)return;
            Age+=dt; Notice=Max(0,Notice-dt); Lock=Max(0,Lock-dt); Hurt=Max(0,Hurt-dt);
            jumpBuffer=Max(0,jumpBuffer-dt);Pulse+=dt;Boost=Max(0,Boost-dt);
            if(Combat) Duel(dt);
            if(Ended)return;
            if(Climbing)
            {
                climbAge+=dt;
                float u=Clamp01(climbAge/climbTime);
                float ease=SmoothStep(0,1,InverseLerp(.59f,1,u));
                height=Lerp(climbStart,Isles[ledge].w+.25f,SmoothStep(0,1,u))-.25f*ease;
                pos=Vector2.Lerp(start,top,ease);Stride+=dt*4;
                if(u>=1)Land(ledge);
                return;
            }
            float theta=ViewYaw*Deg2Rad;
            Vector2 input=Vector2.ClampMagnitude(axis,1);
            Vector2 move=new Vector2(Cos(theta)*input.x+Sin(theta)*input.y,Cos(theta)*input.y-Sin(theta)*input.x);
            if(move.sqrMagnitude>.02f)
                Yaw=MoveTowardsAngle(Yaw,Atan2(move.x,move.y)*Rad2Deg,dt*610);
            if(Ground>=0)coyote=.13f;
            else coyote=Max(0,coyote-dt);
            if(jumpBuffer>0 && coyote>0)
            {
                jumpBuffer=coyote=0;Ground=-1;Vertical=11.3f;
            }
            bool updraft=Vector2.Distance(pos,Thermal)<5.7f && height>7 && height<26;
            if(updraft && hold && Ground<0)
            {
                if(Boost==0)Say("乘上升气流，按住空格滑向金灯",1.7f,2);
                Boost=.8f; Vertical=MoveTowards(Vertical,10,dt*61);
            }
            Gliding=hold && Ground<0 && (Vertical<.15f || Boost>0);
            velocity=Vector2.MoveTowards(velocity,move*(Gliding?12.6f:9.2f),dt*(Ground>=0?50:26));
            Vector2 proposed=pos+velocity*dt;
            if(Combat && (proposed-Center(Checkpoint)).magnitude>Isles[Checkpoint].z-.3f)
                proposed=Center(Checkpoint)+(proposed-Center(Checkpoint)).normalized*(Isles[Checkpoint].z-.3f);
            if(Ground>=0)
            {
                Stride+=velocity.magnitude*dt;
                if(Vector2.Distance(proposed,Center(Ground))>Isles[Ground].z-.14f)Ground=-1;
            }
            float previous=height;
            if(Ground<0)
            {
                if(!updraft || !hold)
                    Vertical=Gliding?MoveTowards(Vertical,-2.38f,dt*15):Max(-28,Vertical-24*dt);
                height+=Vertical*dt;
            }
            pos=proposed;
            for(int k=0;k<Isles.Length;k++)
            {
                var island=Isles[k];var center=Center(k);
                float gap=Vector2.Distance(pos,center)-island.z;
                if(gap>.74f)continue;
                if(Ground<0 && previous>=island.w-.04f && height<=island.w && Vertical<=0 && gap<.04f)
                {
                    Land(k); break;
                }
                if(height>=island.w-.05f || height<island.w-9.5f)continue;
                Vector2 inward=(center-pos).normalized;
                if(Ground<0 && k==Next && Vector2.Dot(inward,move)>.23f && Vertical> -14)
                {
                    ledge=k;climbAge=0;climbStart=height;
                    climbTime=.36f+.13f*(island.w-height);
                    Yaw=Atan2(inward.x,inward.y)*Rad2Deg;
                    start=center-inward*(island.z+.43f);top=center-inward*(island.z-1.24f);
                    velocity=Vector2.zero;Vertical=0;Gliding=false;
                    return;
                }
                if(gap<.3f)pos=center-inward*(island.z+.32f);
            }
            if(height<Max(1.4f,Floor-10))Injury(true);
            if(Checkpoint==Isles.Length-1 && Ground==Checkpoint && Vector2.Distance(pos,Center(Checkpoint))<3.4f)
            {
                FinishTime=Age; velocity=Vector2.zero;Sound=4;
            }
        }
        void Land(int k)
        {
            Ground=k;ledge=-1;Vertical=0;height=Isles[k].w;Gliding=false;Boost=0;
            if(k!=Next || k==Checkpoint)return;
            Checkpoint=k;cycle=0;locked=false;
            GuardHP=k==2?1:k==5?2:0;
            if(Combat)Say("风灵封住了出口，靠近后按 E",1.7f,2);
            else if(k==3)Say("跳进青色风柱，按住空格",1.7f,2);
            else Sound=2;
        }
        void Duel(float dt)
        {
            cycle+=dt;
            Vector2 centre=Center(Checkpoint);
            Vector2 circle=centre+new Vector2(Sin(Age*1.4f),Cos(Age*1.4f))*3.84f;
            if(cycle>=1.6f && !locked){Aim=pos;locked=true;}
            float attack=SmoothStep(0,1,InverseLerp(2.84f,3.77f,cycle))*(1-SmoothStep(0,1,InverseLerp(3.8f,4.5f,cycle)));
            Enemy=Point(Vector2.Lerp(circle,Aim,attack),Floor+3.48f+.42f*Sin(4*Age)-1.77f*attack);
            if(!hit && Pulse<.49f && Abs(Vector3.Distance(Enemy,Source)-Pulse*23)<1.66f)
            {
                --GuardHP; hit=true; cycle=0;locked=false;
                if(GuardHP==0){++Defeats;Say("封印解除  ·  继续向山顶进发",1.55f,2);}
                else Say("风灵失衡，再来一次",1.2f,2);
                return;
            }
            if(cycle>=3.65f && cycle-dt<3.65f && Vector2.Distance(pos,Aim)<3.3f && height<Floor+1.45f) Injury(false);
            if(cycle>4.6f){cycle=0;locked=false;}
        }
    }
}
