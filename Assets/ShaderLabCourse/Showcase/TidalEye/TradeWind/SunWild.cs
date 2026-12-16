using UnityEngine;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector3;

namespace ShaderLabCourse.Showcase.TradeWind
{
    // The courier and the board use the same metres, surface and checkpoint.
    // Time drives the forest; only the racing clock and storm stop on foot.
    internal sealed partial class SunRun
    {
        static V Site(float z,float lane,float lift=0)
        {
            float x=Center(z)+lane;
            return new V(x,Ground(x,z)+lift,z);
        }
        public static readonly V[] Blooms={
            Site(5.2f,-3.1f),Site(72,3.6f),Site(157,-3.5f),Site(250,3.7f),Site(303,-3.6f),
            Site(365,3.5f),Site(438,-3.6f),Site(522,3.5f),Site(641,-3.8f),Site(750,3.4f),
            Site(838,-3.6f),Site(941,3.8f),Site(979,-3.4f),Site(1043,3.4f),Site(1164,-3.7f),
            Site(1241,3.6f),Site(1342,-3.6f),Site(1389,3.7f),Site(1464,-3.7f),
            Site(1546,3.6f),Site(1674,-3.6f),Site(1725,3.7f),Site(1797,-3.4f),Site(1851,3.6f)};
        public static readonly V[] Swifts={
            Site(41,-1.5f,9.3f),Site(88,2,8.3f),Site(127,2,9.8f),Site(216,2,8.8f),
            Site(285,2,9.2f),Site(333,-1,7),Site(402,1,9),Site(556,-3,8),
            Site(674,-3,9),Site(715,2,8),Site(788,2,8.2f),Site(882,-3,9.1f),
            Site(1008,-3,7.9f),Site(1102,0,9),Site(1202,-2,9),Site(1283,2,9),
            Site(1378,0,9),Site(1421,2,7.7f),Site(1502,-2,8.7f),Site(1586,2,9),
            Site(1709,-2,8.2f),Site(1754,2,7),Site(1834,-2,9),Site(1928,0,8.6f)};
        readonly float[] opened=new float[Blooms.Length];
        readonly float[] ridden=new float[Swifts.Length];
        public readonly Vector4[] Steps=new Vector4[2]; // planted XZ, time, step strength
        public readonly CourierMotion Motion=new CourierMotion();
        readonly float[] plantYaw=new float[2];
        const float WalkSpeed=2.25f, RunSpeed=5.9f;
        public float TurnBank { get; private set; }
        public float Push { get; private set; }
        public float GaitWeight { get; private set; }
        public float Running=>SmoothStep(0,1,InverseLerp(WalkSpeed/RunSpeed,1,StridePower));
        // A full stride is two steps. Progress advances by measured ground travel,
        // so the foot cycle slows down with the actor at a cliff or obstacle.
        public float StrideLength=>Lerp(2.04f,3.47f,Running);
        public float Support=>Lerp(.58f,.315f,Running);
        public float PlantReach=>StrideLength*Support*.45f;
        public float StanceWidth=>Lerp(.116f,.083f,Running);
        public bool OnFoot {get; private set;}
        public bool LandingRequested {get; private set;}
        public float FootBlend, WalkYaw, StridePhase, StridePower;
        public float Orbit, OrbitPitch;
        public V CallCenter, BurstCenter, LaunchCenter;
        public float CallAge=>Time-call;
        public float GaleAge=>Time-gale;
        public float LaunchAge=>Time-launch;
        public float RideAge=>Time-ride;
        public bool BloomBurst {get; private set;}
        public int WindLinks {get; private set;}
        public int NearestBloom {get; private set;}
        public bool Charged=>charge>=0;
        public float CallPose=>OnFoot?SmoothStep(0,1,CallAge*6)*SmoothStep(0,1,(1.01f-CallAge)*2.2f):0;
        public float Gale=>Air && !OnFoot?SmoothStep(0,1,GaleAge*17)*SmoothStep(0,1,(.79f-GaleAge)*2.4f):0;
        public bool GaleReady=>Air && !OnFoot && !spent && GaleAge>.46f && Retry<=0 && !Won;
        public float BloomAge(int i)=>Time-opened[i];
        public float RideSince(int i)=>Time-ridden[i];
        public bool SelectedBloom(int i)=>OnFoot && !Air && i==NearestBloom;
        public float BloomOpen(int i)
        {
            float age=BloomAge(i);
            return SmoothStep(0,1,age*2.15f)*(charge==i?1:SmoothStep(0,1,(5.1f-age)*.76f));
        }
        float call,gale,launch,ride,walkX,walkZ;
        int charge,bankLinks;
        bool spent;
        public float NextBird
        {
            get{for(int i=0;i<Swifts.Length;i++)if(Swifts[i].z>=Z && ridden[i]<0)return Swifts[i].z-Z;return 999;}
        }
        void ClearWild()
        {
            Motion.Reset();
            OnFoot=LandingRequested=BloomBurst=spent=false;
            FootBlend=StridePower=StridePhase=Orbit=OrbitPitch=WalkYaw=walkX=walkZ=TurnBank=Push=GaitWeight=0;
            charge=NearestBloom=-1;
            call=gale=ride=launch=-999;
            Steps[0]=Steps[1]=new Vector4(0,0,-999,0);
            WindLinks=bankLinks;
            for(int i=0;i<opened.Length;i++)opened[i]=-999;
            for(int i=0;i<ridden.Length;i++)ridden[i]=-999;
        }
        void SetWalking(bool active)
        {
            Motion.Reset();
            if(active)
            {
                WalkYaw=Atan((Center(Z+1)-Center(Z-1))*.5f)*Rad2Deg;
                StridePhase=.46f*PI;
                Steps[0]=Steps[1]=new Vector4(0,0,-999,0);
            }
            TurnBank=Push=GaitWeight=0;
            OnFoot=active;
            LandingRequested=Air=Started=false;
            Boost=Wing=Roll=Lean=Speed=Vx=Vy=walkX=walkZ=StridePower=0;
            spin=stun=thrust=queued=coyote=0;
            Flight=Draft=0;turns=0;
            charge=NearestBloom=-1;
            Y=Ground(X,Z);
            Notice=0;Cue=0;
            System.Array.Clear(Track,0,Track.Length);
            Track[FloorToInt(Z/StepLength)&31]=new Vector4(X,Y,Time,0);
            if(active)FindFlower();
        }
        public void ToggleBoard()
        {
            if(Won || Paused || Retry>0)return;
            if(Air)
            {
                if(!OnFoot)LandingRequested=!LandingRequested;
                return;
            }
            SetWalking(!OnFoot);
        }
        void FindFlower()
        {
            NearestBloom=-1;
            float best=4.35f*4.35f;
            for(int i=0;i<Blooms.Length;i++)
            {
                V p=Blooms[i];float dz=p.z-Z;
                if(Abs(dz)>4.35f)continue;
                float d=dz*dz+(p.x-X)*(p.x-X);
                if(d<best){NearestBloom=i;best=d;}
            }
        }
        void Chime()
        {
            if(Air || CallAge<.68f)return;
            call=Time; BloomBurst=NearestBloom>=0;
            CallCenter=new V(X,Y,Z);
            if(BloomBurst)
            {
                if(BloomOpen(NearestBloom)<.01f)opened[NearestBloom]=Time;
                else opened[NearestBloom]=Time-.48f;
                charge=NearestBloom;
                V delta=Blooms[charge]-CallCenter;
                if(delta.sqrMagnitude>.01f)callYaw=Atan2(delta.x,delta.z)*Rad2Deg;
                else callYaw=WalkYaw;
                Energy=1;
                Tell("风铃花苏醒    ·    空格  借风起飞",0);
            }
            else Tell("林间回声    ·    靠近红金花苞唤醒风铃花",0);
        }
        void LeapFromFlower()
        {
            LaunchCenter=new V(X,Y,Z);
            launch=Time;
            SetWalking(false);
            Started=Air=true; Speed=24;Vy=23.4f;Wing=.25f;
            spent=false;Flare=Glow=1;thrust=.51f;
            Tell("借风升空    ·    朝金色燕群滑翔",0);
        }
        float callYaw;
        void AdvanceGait(float d,float dx,float dz)
        {
            float travel=Sqrt(dx*dx+dz*dz);
            float speed=Clamp01(travel/(RunSpeed*d));
            float before=StridePower;
            StridePower=MoveTowards(StridePower,speed,d*4.8f);
            GaitWeight=MoveTowards(GaitWeight,Clamp01(speed*RunSpeed/WalkSpeed),d*(speed>before?6:4.65f));
            Push=Lerp(Push,Clamp((StridePower-before)/d*.29f,-1,1),1-Exp(-d*14));
            float facing=WalkYaw;
            if(BloomBurst && CallAge<.34f)facing=callYaw;
            else if(Motion.Turning)facing=Motion.TargetYaw;
            else if(travel>.0001f)facing=Atan2(dx,dz)*Rad2Deg;
            float turn=DeltaAngle(WalkYaw,facing);
            float delta=Clamp(turn*(1-Exp(-d*24)),-680*d,680*d);
            WalkYaw+=delta;
            TurnBank=Lerp(TurnBank,Clamp(delta/(d*385),-1,1),1-Exp(-d*13));
            if(Air || travel<.00001f)return;
            int previous=FloorToInt(StridePhase/PI);
            StridePhase+=travel*2*PI/StrideLength;
            int plant=FloorToInt(StridePhase/PI);
            if(plant==previous)return;
            int slot=plant&1;
            float offset=slot==0?StanceWidth:-StanceWidth;
            float reach=PlantReach-Repeat(StridePhase,PI)*StrideLength/(2*PI);
            float a=WalkYaw*Deg2Rad;
            plantYaw[slot]=WalkYaw;
            Steps[slot]=new Vector4(X+reach*Sin(a)+offset*Cos(a),Z+reach*Cos(a)-offset*Sin(a),Time,StridePower);
        }

        // A planted sole stays in world space through a bend. Release it on
        // toe-off or a sharp pivot, before the legs can cross or overextend.
        public void PlantedFoot(int side,float recovery,ref V local,out float yaw)
        {
            int slot=side>0?0:1;
            var pad=Steps[slot];
            yaw=0;
            if(pad.z<0 || Time-pad.z>.72f || recovery>=.4f)return;
            float dx=pad.x-X,dz=pad.y-Z,a=WalkYaw*Deg2Rad;
            float x=dx*Cos(a)-dz*Sin(a),z=dx*Sin(a)+dz*Cos(a);
            float drift=Max(Abs(local.z-z),Abs(local.x-x)*1.7f);
            float grip=(1-SmoothStep(0,1,recovery*2.5f))*(1-SmoothStep(0,1,(drift-.07f)/.29f));
            local.x=Lerp(local.x,side*Max(.052f,side*x),grip);
            local.z=Lerp(local.z,z,grip);
            yaw=Clamp(DeltaAngle(WalkYaw,plantYaw[slot]),-24,24)*grip;
        }

        void Walk(float d,float gas,float steer,bool sprint,bool tap,bool interact)
        {
            FindFlower();
            if(interact)Chime();
            if(!Air && tap)
            {
                if(Charged){LeapFromFlower();return;}
                Vy=7.63f;Air=true;
            }
            float turn=(Atan((Center(Z+1)-Center(Z-1))*.5f)*Rad2Deg+Orbit)*Deg2Rad;
            float speed=(sprint?RunSpeed:WalkSpeed)/Max(1,Sqrt(steer*steer+gas*gas));
            if(CallAge<.32f)speed=0;
            float ax=(steer*Cos(turn)+gas*Sin(turn))*speed;
            float az=(gas*Cos(turn)-steer*Sin(turn))*speed;
            Motion.Tick(d,this,ax,az,sprint);
            float change=Sqrt((ax-walkX)*(ax-walkX)+(az-walkZ)*(az-walkZ));
            float accel=ax*walkX+az*walkZ<=0?Lerp(13.4f,23,Running):sprint?16.5f:13.4f;
            if(Motion.Turning)accel=Max(accel,29);
            float fraction=Min(1,d*accel/Max(.0001f,change));
            walkX=Lerp(walkX,ax,fraction);walkZ=Lerp(walkZ,az,fraction);
            float px=X,pz=Z;
            float x=X+d*walkX,z=Clamp(Z+d*walkZ,Camps[camp],Finish-1);
            // A cliff is a hard boundary on foot. The board is required to cross.
            for(int j=0;j<Lips.Length;j++)
            {
                if(Z<=Lips[j])z=Min(z,Max(Z,Lips[j]-.87f));
                else if(Z>=Lips[j]+Widths[j])z=Max(z,Min(Z,Lips[j]+Widths[j]+.87f));
            }
            for(int i=0;i<Route.Length && Route[i].Z<z+3.5f;i++)
            {
                Mark mark=Route[i];
                if(HitAt[i]>0 || Abs(mark.Z-z)>2.1f || (mark.Type!=Kind.Rock && mark.Type!=Kind.Tooth))continue;
                float dx=x-Center(mark.Z)-mark.Offset(Time);
                if(Abs(dx)<mark.Width*.76f && Abs(mark.Z-z)<1.44f)
                {
                    if(Abs(mark.Z-pz)>=1.44f)z=pz;
                    else x=px;
                }
            }
            for(int i=0;i<Blooms.Length;i++)
            {
                float dz=z-Blooms[i].z;
                if(Abs(dz)>.94f)continue;
                float dx=x-Blooms[i].x;
                float dist=Sqrt(dx*dx+dz*dz);
                if(dist<.94f && dist>.0001f){x+=dx*(.94f/dist-1);z+=dz*(.94f/dist-1);}
            }
            Z=z;Lane=Clamp(x-Center(z),-8.35f,8.35f);
            AdvanceGait(d,X-px,Z-pz);
            float y=Ground(X,Z);
            if(Air)
            {
                Vy-=21*d;Y+=Vy*d;
                if(Y<=y){Air=false;Vy=0;Touchdown=new Vector4(X,Z,Time,.39f);}
            }
            if(!Air)Y=y;
            FindFlower();
            // The board marks even missed pickups as passed. HitAt identifies
            // which ones were actually collected when walking back to them.
            for(int i=0;i<Route.Length && Route[i].Z<Z+1.32f;i++)
            {
                Mark m=Route[i];
                if(m.Z<Camps[camp] || HitAt[i]>0 || m.Type!=Kind.Plume || Abs(m.Z-Z)>1.3f || Abs(m.Lane-Lane)>1.43f || Abs(Alt+1.42f-m.H)>1.7f)continue;
                Taken[i]=true;HitAt[i]=Time;Feathers++;Reward(55,.115f);Cue=2;
            }
        }
        void WindDive(float steer)
        {
            if(!GaleReady || Alt<.6f)return;
            gale=Time;spent=true;
            thrust=Max(thrust,.78f);Boost=1;
            Speed=Max(Speed,43);Vx=Clamp(Vx+steer*7,-19,19);
            Vy=Alt>6.8f?Min(Vy,-4.4f):Max(5,Vy*.71f);
            Tell("破风    ·    穿过燕群可再次冲刺",0);
        }
        void CatchBirds(float from)
        {
            if(!Air || Alt<2.3f || LandingRequested)return;
            for(int j=0;j<Swifts.Length;j++)
            {
                V p=Swifts[j];if(p.z>Z+1.55f)break;
                if(ridden[j]>=0 || p.z<from-1.55f || Abs(X-p.x)>4.58f || Abs(Y+1.3f-p.y)>5.36f)continue;
                ride=ridden[j]=Time;BurstCenter=p;
                spent=false;WindLinks++;
                Vy=Max(Vy,Min(12.8f,16.5f-.64f*Alt));
                thrust=Max(thrust,.72f);
                Reward(145,.23f);
                Tell("燕群托举     × "+WindLinks+"    ·    破风就绪",4);
                return;
            }
        }
    }
}
