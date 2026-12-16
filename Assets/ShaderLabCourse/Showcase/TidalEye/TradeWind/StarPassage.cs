using UnityEngine;
using static UnityEngine.Mathf;

namespace ShaderLabCourse.Showcase.TradeWind
{
    // Chart, wake, steering and the shader all use the same XZ metres.
    internal sealed class StarPassage
    {
        public static readonly Vector2 Heart=new Vector2(140,-25);
        public static readonly Vector3[] Petals={new Vector3(Heart.x,Heart.y,12.1f)};
        static readonly Vector2[] Doors={
            new Vector2(-27,0),new Vector2(4,-61),new Vector2(-66,-54),Vector2.zero
        };
        public const float Radius=30, Entry=12;
        public const int Fourth=3;
        public int Destination {get;private set;}
        public Vector2 Gate=>Doors[Destination];
        public bool Escort {get;private set;}
        public bool Seeking=>!Escort && Phase==0;
        public int Phase {get;private set;} // cruising, harvest, orbit, release
        public bool Active=>Phase>0;
        public bool Released=>Phase==3;
        public float Light {get;private set;}
        public float Thread {get;private set;}
        public float StartAngle {get;private set;}
        public float Sweep {get;private set;}
        public float Progress=>Clamp01(Abs(Sweep)/(2*PI));
        public float TimeHere {get;private set;}
        public float Finale {get;private set;}
        public float Bloom=>SmoothStep(0,1,Finale*.25f);
        public float Pulse {get;private set;}
        public float Delay {get;private set;}
        public bool Aligned {get;private set;}
        public float Guide {get;private set;}
        public bool Rejoin {get;private set;}
        public bool Complete {get;private set;}
        public bool InShot=>Released && Finale<9;
        public float Letterbox=>InShot?SmoothStep(0,1,Finale)*SmoothStep(0,1,(9-Finale)*1.3f):
            SmoothStep(0,1,TimeHere*2)*SmoothStep(0,1,3-TimeHere);
        Vector2 source;
        public Vector4 Wave=>Pulse<=0?new Vector4(0,0,-1,0):new Vector4(source.x,source.y,(1-Pulse)*136,Pulse);
        public int Cue {get;private set;}
        float lastAngle;
        bool blocked,returning;
        readonly bool persist;
        const string Key="ShaderLabCourse.TradeWind.StarManta.v1";
        public StarPassage(int cleared,bool save)
        {
            persist=save;
            Complete=save && PlayerPrefs.GetInt(Key,0)>0;
            SailTo(cleared);
        }
        public void SailTo(int destination)
        {
            Destination=Clamp(destination,0,Fourth);
            Phase=Cue=0;
            Escort=blocked=Aligned=Rejoin=returning=false;
            Thread=Sweep=TimeHere=Finale=Pulse=Delay=Light=Guide=StartAngle=0;
        }
        public void FollowWhale(){if(!Active)Escort=true;}
        public void ClearGate(Vector2 p){blocked=(p-Gate).sqrMagnitude<17*17;}
        public bool Arrive(Voyage v)
        {
            if(Active)return false;
            if(Escort && v.Rescue.Won && v.Rescue.Age>5)Escort=false;
            if(Escort)return false;
            float d=(v.Position-Gate).sqrMagnitude;
            if(d>17*17)blocked=false;
            if(blocked || !v.Departed || d>Entry*Entry)return false;
            // Usually cross the sill itself. Keep the outer disc forgiving
            // for a glancing approach, with no requirement on approach angle.
            if(d>5*5 && Vector2.Dot(Gate-v.Position,v.Forward)>4.8f)return false;
            blocked=true;
            if(Destination==Fourth)
            {
                Phase=1;
                Cue=5;
                v.InCurrent=true;
            }
            return true;
        }
        public int TakeCue(){int cue=Cue;Cue=0;return cue;}
        public void Sound(Vector2 position)
        {
            if(!Active || Delay>0 || Released)return;
            source=position;Pulse=1; Delay=5; Cue=1;
        }
        // Same spline as StarCurrent.hlsl. Its endpoints are both horizontal.
        public static float River(float x)
        {
            float u=Clamp01(x/140);
            return -55*SmoothStep(0,1,u)+12*Sin(2*PI*u)*Sin(PI*u);
        }
        static Vector2 Radial(float angle)=>new Vector2(Cos(angle),Sin(angle));
        public Vector2 Aim(Vector2 p)
        {
            if(Seeking)return Gate;
            if(Phase==1)
            {
                float x=Clamp(p.x+(returning?-19:16),0,140);
                if(p.x>140 && returning)x=116;
                return new Vector2(x,River(x));
            }
            if(Rejoin)return Heart+Radius*Radial(StartAngle+Sweep);
            if(Phase==2)
            {
                Vector2 d=p-Heart;
                float direction=Abs(Sweep)>.1f?Sign(Sweep):1;
                return Heart+Radius*Radial(Atan2(d.y,d.x)+direction*.55f);
            }
            return Heart;
        }
        public Vector2 Flow(Vector2 p,float speed)
        {
            float force=Clamp01(speed*.22f);
            if(Phase==1 && p.x<143)
                return Vector2.up*Clamp((River(p.x)-p.y)*(.19f+.28f*Pulse),-4,4)*force;
            if(Phase!=2)return Vector2.zero;
            Vector2 radial=(p-Heart).normalized;
            float drift=Clamp((Radius-(p-Heart).magnitude)*(.33f+.34f*Pulse),-5,5);
            return radial*(drift*force);
        }
        // A light following current assists the rudder. Steering input always wins.
        public float Rudder(Voyage v,float wheel)
        {
            if(Abs(wheel)>.01f || !Active || Released || v.Speed<.4f)return wheel;
            Vector2 target=Aim(v.Position)-v.Position;
            if(Phase==2 && Abs(Sweep)<.1f && !Rejoin)
            {
                Vector2 d=v.Position-Heart;
                if(Vector2.Dot(v.Forward,new Vector2(-d.y,d.x))<0)
                    target=Heart+Radius*Radial(Atan2(d.y,d.x)-.55f)-v.Position;
            }
            float error=Vector2.SignedAngle(v.Forward,target);
            float grip=(Phase==1?.12f:.36f)+.48f*Pulse;
            return Clamp(error/26,-1,1)*grip;
        }
        public void Track(float dt,Vector2 old,Vector2 p)
        {
            if(!Active || dt<=0)return;
            TimeHere+=dt;
            Light=SmoothStep(0,1,TimeHere/2.25f);
            Delay=Max(0,Delay-dt); Pulse=Max(0,Pulse-dt/3.6f);
            float distance=Vector2.Distance(old,p);
            Vector2 diff=p-Heart;
            float angle=Atan2(diff.y,diff.x);
            if(Phase==1)
            {
                Aligned=p.x>=0 && p.x<=144 && Abs(River(p.x)-p.y)<=10+6*Pulse;
                if(p.x>=124 && Thread<1)returning=true;
                if(p.x<40 || Thread>=1)returning=false;
                if(Aligned)
                {
                    int beat=FloorToInt(Thread*4);
                    Thread=Clamp01(Thread+distance/78);
                    if(FloorToInt(Thread*4)>beat)Cue=2;
                }
                if(Thread>=1)returning=false;
                if(Thread>=1 && Abs(diff.magnitude-Radius)<=12 && p.x>=100)
                {
                    Phase=2;StartAngle=lastAngle=angle;Aligned=true;Cue=6;
                }
            }
            else if(Phase==2)
            {
                bool band=Abs(diff.magnitude-Radius)<=12;
                float change=DeltaAngle(lastAngle*Rad2Deg,angle*Rad2Deg)*Deg2Rad;
                if(!band && Abs(Sweep)>.13f)Rejoin=true;
                if(Rejoin && band && Abs(DeltaAngle((StartAngle+Sweep)*Rad2Deg,angle*Rad2Deg))<19)
                {
                    // The loom only resumes at the free end. Crossing the disc
                    // cannot buy progress, even when the ship cuts across the centre.
                    Rejoin=false;
                    lastAngle=angle;
                    change=0;
                    StartAngle=angle-Sweep;
                }
                Aligned=band && !Rejoin;
                if(Aligned)
                {
                    int petal=FloorToInt(Progress*8);
                    Sweep+=change;
                    if(FloorToInt(Progress*8)>petal)Cue=2;
                    if(Abs(Sweep)>=2*PI-.034f)
                    {
                        Sweep=Sign(Sweep)*2*PI;
                        Phase=3;Cue=7;
                        if(!Complete && persist){PlayerPrefs.SetInt(Key,1);PlayerPrefs.Save();}
                        Complete=true;
                    }
                }
                else if(!Rejoin){StartAngle=angle;Sweep=0;}
                lastAngle=angle;
            }
            else Finale+=dt;
            Guide=MoveTowards(Guide,Aligned?1:0,dt*3.3f);
        }
        public void Bind(MaterialPropertyBlock block,Vector2 position)
        {
            block.SetVector("_Loom",new Vector4(Light,Thread,Progress,Finale));
            block.SetVector("_Spindle",new Vector4(Heart.x,Heart.y,Radius,Sweep));
            block.SetVector("_Weft",new Vector4(StartAngle,Pulse,Guide,Phase));
            block.SetVector("_Landfall",new Vector4(Gate.x,Gate.y,Seeking?Destination+1:0,Entry));
            Vector2 aim=Aim(position);
            block.SetVector("_Needle",new Vector4(aim.x,aim.y,Rejoin?1:0,0));
        }
    }
}
