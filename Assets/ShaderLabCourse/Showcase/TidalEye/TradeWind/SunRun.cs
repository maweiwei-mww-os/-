using UnityEngine;
using static UnityEngine.Mathf;

namespace ShaderLabCourse.Showcase.TradeWind
{
    // World metres. Only the course data and input are needed to replay a run.
    internal sealed partial class SunRun
    {
        public const float Finish=1980;
        public enum Kind { Plume, Lift, Rock, Tooth }
        public readonly struct Mark
        {
            public readonly Kind Type;
            public readonly float Lane,Z,H;
            public float Width=>Type==Kind.Rock?3.15f:Type==Kind.Tooth?2.25f:Type==Kind.Lift?4.45f:2.65f;
            public Mark(Kind k,float z,float lane,float h=0){Type=k;Z=z;Lane=lane;H=h;}
            public float Offset(float t)=>Lane+(Type==Kind.Tooth?5.4f*Sin(1.86f*t+Z):0);
            public Vector3 Point(float t)
            {
                float x=Center(Z)+Offset(t);
                return new Vector3(x,Ground(x,Z)+H,Z);
            }
        }
        public static readonly int[] Lips={322,704,995,1405,1740};
        public static readonly int[] Widths={17,22,24,27,30};
        static readonly float[] Camps={0,244,516,635,843,935,1158,1336,1540,1668,1845};
        public static readonly Mark[] Route=Course();
        static Mark[] Course()
        {
            var path=new System.Collections.Generic.List<Mark>();
            void Row(float z,float x,float h=1.4f,int n=3)
            {for(int j=0;j<n;j++)path.Add(new Mark(Kind.Plume,z+12*j,x,h));}
            void Boulder(float z,float x)=>path.Add(new Mark(Kind.Rock,z,x));
            void Wheel(float z,float x)=>path.Add(new Mark(Kind.Tooth,z,x));
            void Thermal(float z,float x)
            {path.Add(new Mark(Kind.Lift,z,x)); Row(z+21,x,8,2);}
            Row(23,0); Row(82,-6); Boulder(109,2); Row(147,5);
            Thermal(190,3); Boulder(217,-3);
            Row(277,0); Row(329,0,5,2);
            Boulder(408,-4); Row(394,3); Boulder(456,5); Row(462,-4);
            Thermal(539,-5); Boulder(567,2); Boulder(570,-6); Row(603,5);
            Thermal(682,6); Row(706,-3,5,2);
            Wheel(793,0); Row(777,-7); Boulder(860,-6); Row(865,1);
            Wheel(901,1); Row(937,-5); Row(1004,-5,6,2);
            Thermal(1072,0); Wheel(1100,-4); Wheel(1100,4);
            Row(1148,4); Boulder(1201,0); Row(1200,-7);
            Wheel(1265,-2); Row(1269,7);
            Thermal(1383,-6); Row(1409,3,6,2);
            Boulder(1494,5); Boulder(1494,-4); Row(1482,.5f);
            Row(1552,-5); Wheel(1598,1); Row(1620,5);
            Thermal(1719,5); Row(1748,-4,6,2);
            Wheel(1828,-3); Row(1824,6);
            Thermal(1899,0); Boulder(1927,0); Row(1953,0,4,2);
            path.Sort((a,b)=>a.Z.CompareTo(b.Z));
            return path.ToArray();
        }
        public static float Center(float z)=>15*Sin(z*.009f)+8*Sin(z*.021f);
        public static float Ground(float x,float z)
        {
            float side=x-Center(z);
            return 4.6f*Sin(.016f*z)+2.2f*Sin(.031f*z)+.43f*Sin(.075f*z+.16f*side)
                +Min(4.3f,side*side*.006f);
        }
        public static bool Gap(float z)
        {
            for(int i=0;i<Lips.Length;i++)if(z>=Lips[i] && z<Lips[i]+Widths[i])return true;
            return false;
        }
        public float NextLip
        {
            get {foreach(int z in Lips)if(z>=Z)return z-Z;return 9999;}
        }
        public bool Started,Paused,Hidden,Won,Air;
        public float Time,Seconds,Z,Lane,Vx,Y,Vy,Speed,Energy,Boost,Wing,Roll,Lean,Impact,Glow,Flare;
        public float Lead,FinishAge,Retry,Notice;
        public string Caption="";
        public int Score,Feathers,Tricks,Drops,CloseCalls,Combo,Cue;
        public float X=>Center(Z)+Lane;
        public float Alt=>Y-Ground(X,Z);
        public float Danger=>1-Clamp01(Lead/50);
        // A ring indexed by distance, not frames. The shader can interpolate two
        // neighbouring samples in O(1), even when turning or crossing a gap.
        public const float StepLength=.75f;
        public readonly Vector4[] Track=new Vector4[32]; // world X, Y, timestamp, ground speed
        public Vector4 Touchdown { get; private set; } // X, Z, time, impulse
        public Vector4 Strike { get; private set; } // X, Y, Z, time
        public float LandingAge=>Time-Touchdown.z;
        public float Thump=>Touchdown.w*Max(0,1-LandingAge*2.9f);
        void TraceStep(float prevZ,float prevX,float prevY,float dt)
        {
            int line=FloorToInt(Z/StepLength);
            float at=line*StepLength;
            if(at<=prevZ)return;
            float f=Clamp01((at-prevZ)/(Z-prevZ));
            float force=Air || Gap(at)?0:Clamp01(Speed/32);
            Track[line & 31]=new Vector4(Lerp(prevX,X,f),Lerp(prevY,Y,f),Time-dt*(1-f),force);
        }
        // Follow the living draft for 36 metres to catch a free surge.
        // The falcon never takes over the player's steering.
        public float Draft,Flight;
        public int Surges;
        public static float FalconLane(float z)=>6.8f*Sin((z-764)*.041f);
        public static float FlightPath(float z)
        {
            float edge=Max(Min(z-744,960-z),Max(Min(z-1142,1364-z),Min(z-1484,1701-z)));
            return SmoothStep(0,1,edge/26);
        }
        public int Rank=>Score>=6600 && Drops==0?3:Score>=4000?2:1;
        public readonly bool[] Taken=new bool[Route.Length];
        public readonly float[] HitAt=new float[Route.Length];
        int first,camp,turns,bank,bankFeathers,bankTricks,bankClose,bankSurges;
        float coyote,queued,spin,stun,chain,thrust;
        public SunRun(){Spawn();}
        void Spawn()
        {
            Z=Camps[camp];
            Lane=Vx=Speed=Vy=Wing=Boost=Roll=Lean=Impact=Glow=Flare=stun=spin=chain=thrust=queued=coyote=0;
            Y=Ground(X,Z); Air=false; Combo=turns=0; Lead=86; Energy=.62f;
            System.Array.Clear(Track,0,Track.Length);
            Track[FloorToInt(Z/StepLength)&31]=new Vector4(X,Y,Time,0);
            Touchdown=new Vector4(X,Z,-100,0);
            Strike=new Vector4(X,Y,Z,-100);
            Draft=Flight=0;Surges=bankSurges;
            ClearWild();
            first=0;
            while(first<Route.Length && Route[first].Z<Z)first++;
            System.Array.Clear(Taken,first,Taken.Length-first);
            System.Array.Clear(HitAt,0,HitAt.Length);
            Score=bank; Feathers=bankFeathers; Tricks=bankTricks; CloseCalls=bankClose;
        }
        public void Reset()
        {
            Started=Won=Paused=Hidden=false;Time=Seconds=Retry=FinishAge=Notice=0;
            Cue=Drops=camp=bank=bankFeathers=bankTricks=bankClose=bankSurges=bankLinks=0;
            Spawn();
        }
        void Tell(string message,int cue)
        { Caption=message;Notice=1.04f;Cue=cue; }
        void Miss(bool fall)
        {
            Drops++;Retry=1.1f;Combo=0;
            Tell(fall?"坠入裂谷  ·  返回路标":"风暴追上了你  ·  返回路标",-2);
        }
        void Reward(int value,float power)
        {
            chain=2.5f;Combo=Min(8,Combo+1);
            Score+=value+(Combo-1)*value/4;
            Energy=Min(1,Energy+power);
            Glow=1;
        }
        public void Advance(float dt,float throttle,float steer,bool tap,bool hold,bool dash,bool trick,bool dive=false)
        {
            if(Paused || dt<=0)return;
            if(!Started && !OnFoot && throttle>0)
            {
                Started=true;
                if(NextLip<16)Speed=24;
            }
            if(!OnFoot && tap && Started)queued=.17f;
            if(dive)WindDive(steer);
            int steps=Max(1,CeilToInt(dt*90));
            for(int n=0;n<steps;n++)
            {
                Step(dt/steps,throttle,steer,hold,dash,trick && n==0,tap && n==0);
            }
        }
        void Step(float d,float gas,float steer,bool hold,bool dash,bool trick,bool tap)
        {
            Time+=d;
            Notice=Max(0,Notice-d);Impact=Max(0,Impact-d*2.1f);Glow=Max(0,Glow-d*2.8f);
            Flare=Max(0,Flare-d*1.75f);
            FootBlend=MoveTowards(FootBlend,OnFoot?1:0,d*3.3f);
            if(OnFoot)
            {
                Walk(d,gas,steer,dash,tap,trick);
                return;
            }
            Orbit=MoveTowardsAngle(Orbit,0,d*328);
            if(Abs(DeltaAngle(Orbit,0))<.01f)Orbit=0;
            OrbitPitch=MoveTowards(OrbitPitch,0,d*81);
            if(!Started)return;
            if(Won){FinishAge+=d;return;}
            Seconds+=d;
            if(Retry>0)
            {
                Retry=Max(0,Retry-d);
                if(Retry<=0){Spawn();Started=false;Notice=0;}
                return;
            }
            if((chain-=d)<=0)Combo=0;
            stun=Max(0,stun-d);thrust=Max(0,thrust-d);
            bool burn=dash && Energy>.004f && stun<=0;
            Energy=Clamp01(Energy+d*(burn?-.33f:dash?0:Air?.012f:.048f));
            Boost=MoveTowards(Boost,burn || thrust>0?1:0,d*4.5f);
            float verge=Air?0:SmoothStep(0,1,(Abs(Lane)-9.3f)/2.5f);
            float target=(gas>0?28:gas<0?10:20)*(1-.48f*verge)+13*Boost;
            Speed=MoveTowards(Speed,stun>0?9:target,d*(Speed<target?23:32));
            float prevX=X,prevY=Y;
            Vx=MoveTowards(Vx,steer*(Air?14:17),d*(Air?49:72));
            Lean=Lerp(Lean,Vx/17,1-Exp(-d*9));
            Lane=Clamp(Lane+Vx*d,-12,12);
            if(Abs(Lane)>=12)Vx=0;
            float last=Z;
            Z=Min(Finish,Z+Speed*d);
            // The last wind walls accelerate as the cliffs converge.
            Lead=Min(108-64*Z/Finish,Lead+(Z-last)-d*(22.8f+3.6f*Z/Finish));
            if(Lead<=0){Miss(false);return;}
            Flight=FlightPath(Z);
            bool drafting=Flight>.1f && Abs(Lane-FalconLane(Z))<2.85f && stun<=0;
            if(Flight==0)Draft=0;
            else Draft=Max(0,Draft+(Z-last)*(drafting?1:-.69f));
            if(Draft>=36)
            {
                Surges++;Draft=0;thrust=1.55f;
                Reward(225,.35f);
                Tell("日隼共鸣    ·    顺风冲刺",4);
            }
            bool hole=Gap(Z);
            if(!Air){coyote=.145f;Air=hole;}
            if(queued>0 && coyote>0)
            {
                queued=coyote=0;Air=true;Vy=15.5f;Flare=.4f;Cue=1;
            }
            coyote-=d;queued-=d;
            if(Air)
            {
                hold|=LaunchAge<1.51f || GaleAge<.82f || RideAge<.76f;
                if(LandingRequested)hold=hole || NextLip<27;
                Vy-=d*(hold && Vy<1?11:24);
                if(hold && Vy< -4.9f)Vy=Min(-4.9f,Vy+34*d);
                Y+=Vy*d;
                if(trick && spin<=0 && (Alt>1.8f || Vy>5))
                {
                    spin=.68f;Cue=1;
                }
                if(spin>0)
                {
                    spin=Max(0,spin-d);
                    Roll=360*SmoothStep(0,1,1-spin/.68f);
                    if(spin<=0){turns++;Roll=0;}
                }
                if(!hole && Y<=Ground(X,Z))
                {
                    if(Gap(last) && Alt<-.55f){Miss(true);return;}
                    Touchdown=new Vector4(X,Z,Time,Clamp(.17f-Vy*.051f+.16f*Boost,.18f,1));
                    if(spin>0)
                    {
                        spin=Roll=0;Speed*=.55f;stun=.36f;Impact=.8f;Combo=0;
                        Tell("落地失衡",-1);
                    }
                    else if(turns>0)
                    {
                        Tricks+=turns;Reward(180*turns,.23f);thrust=.95f;
                        Tell("翻转落地   × "+turns,4);
                    }
                    else if(Wing>.4f)Cue=1;
                    Air=false;Vy=0;turns=0;Flare=1;spent=false;
                }
                if(hole && Alt<-5.5f){Miss(true);return;}
            }
            if(!Air)Y=Ground(X,Z);
            if(!Air && LandingRequested){SetWalking(true);return;}
            CatchBirds(last);
            TraceStep(last,prevX,prevY,d);
            Wing=MoveTowards(Wing,Air && hold && (Alt>1.2f || Vy>1)?1:0,d*4);
            while(first<Route.Length && Route[first].Z<Z-2)first++;
            for(int i=first;i<Route.Length && Route[i].Z<=Z+1.55f;i++)
            {
                Mark m=Route[i]; if(Taken[i])continue;
                float off=Abs(m.Offset(Time)-Lane);
                if(m.Type==Kind.Plume)
                {
                    if(off>m.Width || Abs(Alt+1-m.H)>2.9f)continue;
                    Feathers++;Reward(55,.115f);Cue=2;
                }
                else if(m.Type==Kind.Lift)
                {
                    if(off>m.Width || Alt>7)continue;
                    Reward(105,.19f);Air=true;Vy=20.8f;coyote=0;Flare=1;
                    Tell("上升气流",3);
                }
                else
                {
                    if(off<m.Width && Alt<(m.Type==Kind.Rock?3.15f:4.25f))
                    {
                        Strike=new Vector4(X,Y+1.13f,Z,Time);
                        HitAt[i]=Time;
                        Speed*=.38f;stun=.51f;Impact=1;Combo=0;thrust=0;
                        Lead-=7;Tell("撞击减速",-1);
                    }
                    else if(off<m.Width+1.95f && Alt<5.5f)
                    {
                        CloseCalls++;Reward(135,.21f);Tell("擦身掠过",4);
                    }
                }
                if(m.Type==Kind.Plume || m.Type==Kind.Lift)HitAt[i]=Time;
                Taken[i]=true;
            }
            if(camp+1<Camps.Length && Z>=Camps[camp+1])
            {
                camp++;bank=Score;bankFeathers=Feathers;bankTricks=Tricks;bankClose=CloseCalls;bankSurges=Surges;bankLinks=WindLinks;
            }
            if(Z>=Finish)
            {
                Won=true;Cue=5;Notice=0;Roll=0;
                Score+=Max(0,RoundToInt(2200-Seconds*15)-300*Drops);
            }
        }
    }
}
