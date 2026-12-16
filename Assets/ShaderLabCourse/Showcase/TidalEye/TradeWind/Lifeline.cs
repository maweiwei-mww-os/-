using UnityEngine;
using static UnityEngine.Mathf;

namespace ShaderLabCourse.Showcase.TradeWind
{
    internal enum RescueStep { Off, Listen, Home, Guard, Safe, Lost }

    // Coordinates are in the same metre chart as the hull. No rendering or input dependency.
    internal sealed class Lifeline
    {
        public static readonly Vector2 Refuge=new Vector2(99,19);
        public const float Range=18, PulseSpeed=62, Cooldown=3.25f, Warning=2.65f, Core=5.3f;
        public RescueStep Phase {get; private set;}
        public bool Active => Phase!=RescueStep.Off;
        public bool Won => Phase==RescueStep.Safe;
        public bool Ended => Won || Phase==RescueStep.Lost;
        public bool Fighting => Phase==RescueStep.Guard || Phase==RescueStep.Home;
        public bool Located {get; private set;}
        public Vector2 Calf {get; private set;}
        public Vector2 Nose {get; private set;}
        public Vector2 Origin {get; private set;}
        public Vector2 Ray {get; private set;}
        public Vector2 Aim {get; private set;}
        public Vector2 Goal => Phase==RescueStep.Listen?Calf:Refuge;
        public Vector2 EddyA {get; private set;}
        public Vector2 EddyB {get; private set;}
        public int Lives {get; private set;}
        public int Deflected {get; private set;}
        public int Escapes {get; private set;}
        public float Age {get; private set;}
        public float Time {get; private set;}
        public float Hurt {get; private set;}
        public float Repel {get; private set;}
        public float Scan {get; private set;}
        public float Cool => Max(0,Cooldown-Scan);
        public float Radius => Scan<3?Scan*PulseSpeed:-1;
        public float Windup => attack>=0 && attack<Warning && Fighting?attack/Warning:-1;
        public float Leap => Fighting && attack>=Warning?Clamp01((attack-Warning)/1.25f):0;
        public Vector2 Flight {get; private set;}
        public Vector2 Current {get; private set;}
        public string Notice {get; private set;}
        public float NoticeLeft {get; private set;}
        public bool TooFar {get; private set;}
        public int Cue {get; private set;}
        public bool Record {get; private set;}
        public float Best {get; private set;}
        const string BestKey="ShaderLabCourse.TradeWind.Rescue.v1";
        float attack;
        int run, side;
        readonly bool persistent;
        Vector2 lost, course, retreat;
        bool hit;
        public Lifeline(bool save)
        {
            persistent=save;
            if(save) Best=PlayerPrefs.GetFloat(BestKey,0);
        }
        // A resident pod lives in the bay. No modal mission, teleport or second camera.
        public bool Resident {get;private set;}
        public float EddyEase {get;private set;}
        public Vector4 Wave => !Resident || Radius<0 ? new Vector4(0,0,-1,0) :
            new Vector4(Origin.x,Origin.y,Radius,1-SmoothStep(0,1,InverseLerp(119,186,Radius)));
        float slack;
        public void OpenBay()
        {
            Resident=true;
            Phase=RescueStep.Listen;
            lost=new Vector2(-4,-14);
            Calf=lost;Nose=Vector2.right;
            Origin=Vector2.zero;Current=Vector2.zero;
            Ray=Aim=new Vector2(900,900);Flight=Vector2.right;
            Age=Time=Hurt=Repel=NoticeLeft=slack=EddyEase=0;
            Located=TooFar=Record=false;Cue=0;
            Lives=3;CoolStart();
            course=(Refuge-lost).normalized;
            SetCurrents();
        }

        public void Begin()
        {
            Resident=false;
            Phase=RescueStep.Listen;
            ++run;
            // Different rescue routes keep the exit channel between the reefs navigable.
            lost=run%3==1?new Vector2(-2,-45):run%3==2?new Vector2(8,-72):new Vector2(-31,-64);
            Calf=lost;
            Nose=Vector2.right;
            Origin=Ray=Aim=Vector2.zero;
            Flight=Vector2.right;
            Current=Vector2.zero;
            Time=Age=Hurt=Repel=0;
            NoticeLeft=0;
            CoolStart();
            Lives=3;Deflected=Escapes=0;
            Located=Record=TooFar=false;
            side=1; Cue=5;
            course=(Refuge-lost).normalized;
            SetCurrents();
        }
        void CoolStart(){Scan=10;attack=-3.1f;hit=false;}
        public void Exit()
        {
            Resident=false;EddyEase=0;Phase=RescueStep.Off;
            Current=Vector2.zero; Cue=0; Hurt=0; NoticeLeft=0;
        }
        public int TakeCue(){int c=Cue; Cue=0;return c;}
        void Say(string text,float duration,int cue)
        {
            Notice=text;
            NoticeLeft=duration;
            if(cue>0) Cue=cue;
        }
        public void Ping(Vector2 p)
        {
            if(!Active || (Ended && !Resident) || Cool>0)return;
            Scan=0; Origin=p; Cue=1;
        }
        void Damage(string cause)
        {
            if(Hurt>0 || Ended)return;
            Hurt=2.35f;
            --Lives;
            Say(cause,1.64f,3);
            if(Lives==0)
            {
                Phase=RescueStep.Lost; Age=0; Current=Vector2.zero;
            }
        }
        void SetCurrents()
        {
            Vector2 cross=new Vector2(-course.y,course.x);
            EddyA=Vector2.Lerp(lost,Refuge,.30f)+cross*(6+6*Sin(Time*.55f));
            EddyB=Vector2.Lerp(lost,Refuge,.65f)-cross*(6+5*Cos(Time*.49f));
        }
        Vector2 Suction(Vector2 p,Vector2 center,float rotation)
        {
            var d=center-p;
            float r=d.magnitude;
            if(r>=23) return Vector2.zero;
            if(r<Core && !Resident) Damage("卷入涡心，借风冲出去");
            var v=d/Max(.01f,r);
            return (v*2.3f+new Vector2(v.y,-v.x)*rotation*4.2f)*(1-SmoothStep(0,1,InverseLerp(3,23,r)));
        }
        void Finish()
        {
            Phase=RescueStep.Safe; Age=0; Cue=4;
            Current=Vector2.zero;
            Record=Best<=0 || Time<Best;
            if(!Record) return;
            Best=Time;
            if(persistent) {PlayerPrefs.SetFloat(BestKey,Best);PlayerPrefs.Save();}
        }
        public void Update(float dt,Voyage v)
        {
            if(!Active || dt<=0)return;
            Age+=dt; Hurt=Max(0,Hurt-dt); Repel=Max(0,Repel-dt);
            Scan+=dt; NoticeLeft=Max(0,NoticeLeft-dt);
            if(Resident)
            {
                UpdateBay(dt,v);
                return;
            }
            if(Ended)return;
            Time+=dt;
            var p=v.Position;
            SetCurrents();
            if(Phase==RescueStep.Listen)
            {
                Calf=lost+new Vector2(3*Sin(Time*.33f),2*Cos(Time*.36f));
                if(!Located && Radius>=Vector2.Distance(Origin,Calf))
                {
                    Located=true; Say("回声确认  ·  靠近幼鲸",2.3f,2);
                }
                if(Located && Vector2.Distance(p,Calf)<14)
                {
                    Phase=RescueStep.Home; Age=0;
                    CoolStart();
                    Say("幼鲸跟上了，带它驶向金色灯标",2.5f,2);
                    Ray=p+v.Forward*24;
                }
                return;
            }
            if(Phase==RescueStep.Home)
            {
                Current=Suction(p,EddyA,1)+Suction(p,EddyB,-1);
                if(Ended){Current=Vector2.zero;return;}
                var tether=p-Calf;
                float range=tether.magnitude;
                TooFar=range>23;
                if(range>8.5f)
                {
                    Nose=Vector2.Lerp(Nose,tether.normalized,1-Exp(-dt*4)).normalized;
                    Calf=Vector2.MoveTowards(Calf,p,Min(range-8.5f,dt*(TooFar?16:12.8f)));
                }
                if(Vector2.Distance(p,Refuge)<Range && Vector2.Distance(Calf,Refuge)<Range+10)
                {
                    Phase=RescueStep.Guard; Age=0;
                    Current=Vector2.zero; CoolStart();attack=-2.1f;
                    v.Anchor();
                    Say("灯标已系泊  ·  红圈收紧时按 E",2.05f,2);
                }
            }
            if(Phase==RescueStep.Guard)
            {
                float angle=Time*.55f;
                var circle=Refuge+new Vector2(Cos(angle),Sin(angle))*8.6f;
                Calf=Vector2.MoveTowards(Calf,circle,dt*8);
                Nose=new Vector2(-Sin(angle),Cos(angle));
            }
            Hunter(dt,v);
        }
        void UpdateBay(float dt,Voyage v)
        {
            Vector2 p=v.Position;
            if(Won)
            {
                float a=Age*.36f;
                Calf=Vector2.MoveTowards(Calf,Refuge+new Vector2(10*Cos(a),6*Sin(a)),dt*7);
                Nose=new Vector2(-Sin(a),Cos(a));
                return;
            }
            if(Phase==RescueStep.Listen)
            {
                Calf=lost+new Vector2(4*Sin(Age*.47f),3*Cos(Age*.31f));
                Nose=new Vector2(Cos(Age*.47f),-.49f*Sin(Age*.31f)).normalized;
                float d=Vector2.Distance(p,Calf);
                if(!Located && (d<16 || Radius>=Vector2.Distance(Origin,Calf)))
                {
                    Located=true;
                    Say("听到回应了，靠近蓝光",2.1f,2);
                }
                if(!Located || d>13)return;
                Phase=RescueStep.Home;Age=0;Time=0;
                Say("幼鲸跟上来了，带它游向灯塔下的金色水域",3,2);
            }
            Time+=dt;
            SetCurrents();
            float edge=Min(Vector2.Distance(Origin,EddyA),Vector2.Distance(Origin,EddyB))-Radius;
            if(Radius>=0 && Abs(edge)<2.1f && slack<2.1f)
            {
                slack=2.65f;
                Say("涡流减弱了，顺势通过",1.6f,2);
            }
            slack=Max(0,slack-dt);
            EddyEase=MoveTowards(EddyEase,slack>0?1:0,dt*(slack>0?5:1.9f));
            Current=(Suction(p,EddyA,1)+Suction(p,EddyB,-1))*(1-.85f*EddyEase);
            Vector2 gap=p-Calf;
            float dist=gap.magnitude;
            TooFar=dist>26;
            if(dist>7.5f)
            {
                Nose=Vector2.Lerp(Nose,gap.normalized,1-Exp(-dt*3.4f)).normalized;
                Calf=Vector2.MoveTowards(Calf,p,Min(dist-7.5f,dt*(TooFar?16:12)));
            }
            if(Vector2.Distance(p,Refuge)<Range && Vector2.Distance(Calf,Refuge)<Range+9)
            {
                Current=Vector2.zero;EddyEase=0;
                Phase=RescueStep.Safe;Age=0;
                Say("幼鲸归群了，听见水下的歌声了吗",4.8f,4);
            }
        }

        void Hunter(float dt,Voyage v)
        {
            bool guard=Phase==RescueStep.Guard;
            Vector2 p=v.Position;
            float before=attack;
            attack+=dt;
            if(attack<0)
            {
                float bearing=v.Heading+side*(.67f+.36f*Sin(Time*1.08f));
                Vector2 roam=p+new Vector2(Cos(bearing),Sin(bearing))*(guard?24:30);
                if(Repel>0) roam=retreat;
                Flight=(roam-Ray).normalized;
                Ray=Vector2.MoveTowards(Ray,roam,dt*(Repel>0?24:18));
                return;
            }
            if(before<0)
            {
                Aim=guard?Calf:v.Position+v.Forward*Min(23,v.Speed*2.23f);
                hit=false;
            }
            if(attack<Warning)
            {
                if(guard) Aim=Vector2.Lerp(Aim,Calf,dt*3.6f);
                Flight=(Aim-Ray).normalized;
                Ray=Vector2.MoveTowards(Ray,Aim,dt*Max(1,Vector2.Distance(Ray,Aim))/Max(.12f,Warning+.22f-attack));
                // The pulse must actually reach the hunter. Earlier pulses pass harmlessly.
                if(Radius>=0 && Abs(Vector2.Distance(Origin,Ray)-Radius)<4+dt*PulseSpeed)
                {
                    retreat=Ray+(Ray-p).normalized*25;
                    Repel=1.6f;attack=-3.15f;side=-side;
                    if(guard) ++Deflected; else ++Escapes;
                    Say("声波命中  ·  巨鳐退入深水",1.75f,2);
                    if(Deflected==2) Finish();
                }
                return;
            }
            Ray=Aim+Flight*((Leap-.5f)*22);
            if(!hit && Leap>=.34f)
            {
                hit=true;
                if(guard || Vector2.Distance(p,Aim)<10) Damage(guard?"幼鲸受惊，红圈出现后按 E":"巨鳐撞击！转舵离开红圈");
                else {++Escapes;Say("成功避开扑击",1.3f,2);}
            }
            if(Leap>=1){attack=-2.88f;side=-side;}
        }
    }
}
