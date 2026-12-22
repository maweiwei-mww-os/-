using UnityEngine;
using static UnityEngine.Mathf;

namespace ShaderLabCourse.Showcase.TradeWind
{
    // Chart coordinates are east and north in metres (Unity XZ).
    internal sealed class Voyage
    {
        public const float Limit = 570;
        public readonly SeaWeather Weather=new SeaWeather();
        public readonly Lifeline Rescue;
        public static readonly string[] Names = { "灯塔湾", "鲨牙拱门", "翠瀑岛", "风车岬", "熔岩海角" };
        public readonly Vector4[] Stamps = {
            new Vector4(-18,0,0,0), new Vector4(-151,-42,0,0), new Vector4(12,-108,0,0),
            new Vector4(137,-66,0,0), new Vector4(177,52,0,0)
        };
        public readonly Vector4[] Wake = new Vector4[16]; // XZ, strength, time of passage
        const float Stern=3.05f, Bow=3.95f, BeamRadius=1.93f;
        static readonly Vector3[] Coast = {
            // Port Ember, north wall, piers and the outlying rocks
            new Vector3(-69,67,21), new Vector3(-55,66,25), new Vector3(-29,67,29),
            new Vector3(-10,67,27), new Vector3(7,66,21), new Vector3(-70,44,8),
            new Vector3(-84,49,7), new Vector3(17,43,6), new Vector3(-60,47,10),
            new Vector3(-45,48,12), new Vector3(-20,48,12), new Vector3(3,48,12),
            new Vector3(-48,32,5.6f), new Vector3(-25,32,5.6f), new Vector3(-2,32,5.6f),
            // Headland and the two pillars of the eastern sea arch
            new Vector3(30,50,13), new Vector3(45,52,19), new Vector3(57,51,14),
            new Vector3(67,45,7), new Vector3(46,34,5), new Vector3(26,40,5),
            new Vector3(86,60,13), new Vector3(119,57,12), new Vector3(82,47,6),
            new Vector3(120,44,7),
            // The two drums under the Meridian arch. The centre lane at x=-115
            // clears the 13.4 m mast even when the ship is riding a swell.
            new Vector3(-130.68f,38,4.15f), new Vector3(-99.32f,38,4.15f),
            // Only the first two undersides of HangingGardens reach mast height.
            new Vector3(-130,80,9), new Vector3(-148,99,4.5f)
        };

        public Vector2 Position { get; private set; }
        public bool InCurrent;
        public Vector2 Stream;
        public void CastOff(Vector2 goal,float trim)
        {
            Anchor();
            Heading=Atan2(goal.y-Position.y,goal.x-Position.x);
            Canvas=trim;
            Departed=trim>0;
        }
        public Vector2 Forward => new Vector2(Cos(Heading),Sin(Heading));
        public Vector2 Wind { get; private set; }
        public float Heading { get; private set; }
        public float Rudder { get; private set; }
        public float Canvas { get; private set; }
        public float Speed { get; private set; }
        public float Charge { get; private set; }
        public float Boost { get; private set; }
        public int Count { get; private set; }
        public int Last { get; private set; }
        public Vector4 Contact {get;private set;}
        public float Torrent {get;private set;}
        public Vector2[] CascadeFeet {get;set;}
        public float Impact { get; private set; }
        public float Clock { get; private set; }
        public bool Departed { get; private set; }
        public bool AtEdge => Position.sqrMagnitude > (Limit-20)*(Limit-20);
        public float TimeSinceStamp => Last<0 ? 100 : Clock-Stamps[Last].w;
        public int Nearest
        {
            get
            {
                float best=float.MaxValue;
                int id=-1;
                for(int i=0;i<Stamps.Length;i++)
                {
                    if(Stamps[i].z>0) continue;
                    float d=(Position-(Vector2)Stamps[i]).sqrMagnitude;
                    if(d<best){best=d;id=i;}
                }
                return id;
            }
        }

        public Voyage(bool save=false)
        {
            Rescue=new Lifeline(save);
            ReturnToPort(true);
        }
        public void AnswerCall()
        {
            ReturnToPort();
            Rescue.Begin();
            Vector2 bearing=Rescue.Calf-Position;
            Heading=Atan2(bearing.y,bearing.x);
            UpdateWind();
        }
        public void Anchor()
        {
            Speed=Canvas=Boost=Rudder=Impact=0;
            Charge=1;
            Departed=false;
            Last=-1;
            for(int i=0;i<Wake.Length;i++) Wake[i]=new Vector4(Position.x,Position.y,0,Clock);
        }
        public void ReturnToPort(bool restart=false)
        {
            InCurrent=false; Stream=Vector2.zero;
            bool coastal=Rescue.Resident;
            Rescue.Exit();
            Contact=Vector4.zero;Torrent=0;
            if(coastal)Rescue.OpenBay();
            Position=new Vector2(-60,0);
            Heading=Rudder=Speed=Canvas=Boost=Impact=0;
            Charge=1;
            Last=-1;
            Departed=false;
            if(restart)
            {
                Count=0;
                Clock=0;
                Weather.Reset();
                for(int i=0;i<Stamps.Length;i++) Stamps[i].z=Stamps[i].w=0;
            }
            UpdateWind();
            for(int i=0;i<Wake.Length;i++) Wake[i]=new Vector4(Position.x,Position.y,0,Clock);
        }

        void UpdateWind()
        {
            float bearing=.27f+.75f*Sin(.115f*Clock)+.42f*Sin(.039f*Clock+Position.y*.017f)+Weather.DirectionOffset;
            Wind=new Vector2(Cos(bearing),Sin(bearing));
        }

        // Keep taps that began and ended between rendered frames.
        public void Nudge(int trim,int wheel)
        {
            if(trim<0) Boost=0;
            Canvas=Clamp01(Canvas+.2f*trim);
            if(wheel!=0) Rudder=Clamp(Rudder+.34f*wheel,-1,1);
        }

        public void Advance(float dt,float trim,float wheel,bool gust)
        {
            if(dt<=0) return;
            // Small steps keep the bow inside the coast constraints even on a slow frame.
            int steps=CeilToInt(dt*90);
            for(int i=0;i<steps;i++) Step(dt/steps,trim,wheel,gust && i==0);
        }
        void Step(float dt,float trim,float wheel,bool gust)
        {
            Clock+=dt;
            Impact=Max(0,Impact-dt);
            if(Contact.w>0)
            {
                var c=Contact;
                c.z+=dt;
                if(c.z>2.8f)c.w=0;
                Contact=c;
            }
            Weather.Step(dt,Clock,Position,Rescue,InCurrent);
            UpdateWind();
            if(!InCurrent)Rescue.Update(dt,this);
            if(Rescue.Phase==RescueStep.Guard || (Rescue.Ended && !Rescue.Resident))
            {
                Canvas=Boost=Speed=Rudder=0;
                return;
            }
            if(gust && Charge>=.999f)
            {
                Charge=0;
                Boost=2.5f;
                Canvas=1;
            }
            if(trim<0) Boost=0;
            Boost=Max(0,Boost-dt);
            if(Boost<=0) Charge=Min(1,Charge+dt*.14f);
            Canvas=Clamp01(Canvas+trim*dt*(trim<0?1.25f:.85f));
            Departed|=Canvas>.001f;
            Rudder=MoveTowards(Rudder,wheel,dt*(wheel==0?4.2f:2.9f));
            Heading+=Rudder*dt*Lerp(1.12f,.64f,Speed/19);
            var dir=Forward;
            float reach=.5f+.5f*Vector2.Dot(dir,Wind);
            float target=Canvas*(6.3f+reach*6.7f+6*SmoothStep(0,1,Boost*2));
            target*=1+Weather.Gust*(.47f*reach-.25f);
            float radial=Position.magnitude;
            if(radial>Limit-18 && Vector2.Dot(dir,Position)>0)
                target*=Clamp01((Limit-radial)/18);
            Speed=MoveTowards(Speed,target,dt*(Speed>target?5.5f:Boost>0?14:4.6f));
            var drift=Wind*(Weather.Storm*Weather.Gust*Clamp01(Speed/5)*1.84f);
            Vector2 flow=Vector2.zero;
            Torrent=0;
            if(CascadeFeet!=null)
            {
                foreach(var foot in CascadeFeet)
                {
                    Vector2 r=Position-foot;
                    if(r.sqrMagnitude>=100)continue;
                    float push=1-SmoothStep(0,1,InverseLerp(1,10,r.magnitude));
                    flow+=r.normalized*(push*(2.25f+Weather.Storm*1.6f));
                    Torrent=Max(Torrent,push);
                }
            }
            Position+=(dir*Speed+drift+(InCurrent?Stream:Rescue.Current)+flow)*dt;
            if(Position.sqrMagnitude>Limit*Limit) Position=Position.normalized*Limit;
            Constrain(Coast,dir);
            Constrain(Archipelago.Reefs,dir);
            if(InCurrent)Constrain(StarPassage.Petals,dir);
            // The side arcades have low lintels. Keep the full hull out of
            // both banks without closing the navigable north-south canal.
            if(Position.x < 16 && Position.x > -157 && Position.y > -5 && Position.y < 79)
            {
                Quay(dir,-150,-128,1.5f,54);
                Quay(dir,-102,-82.5f,1.5f,54);
                Quay(dir,-85,10,37.1f,41.6f); // harbour stair and market
                Quay(dir,-131.8f,-126.8f,53,72); // low flight of garden stairs
                Quay(dir,-135,-125,51,55); // north landing
            }

            for(int i=0;!Rescue.Active && i<Stamps.Length;i++)
            {
                if(Stamps[i].z>0 || (Position-(Vector2)Stamps[i]).sqrMagnitude>7*7) continue;
                Stamps[i].z=1;
                Stamps[i].w=Clock;
                Last=i;
                Count++;
                Charge=1;
            }
            // A stationary turn must not write a fictitious spiral into the foam.
            if((Position-(Vector2)Wake[1]).sqrMagnitude>=2.7f*2.7f)
            {
                System.Array.Copy(Wake,1,Wake,2,Wake.Length-2);
                Wake[1]=new Vector4(Position.x,Position.y,Clamp01(Speed/7),Clock);
            }
            Wake[0]=new Vector4(Position.x,Position.y,Clamp01(Speed/7),Clock);
        }

        // Separating axes of the keel segment against a rectangular quay:
        // test the two walls and the hull normal, expanded by the beam.
        // A continuous face lets a glancing ship slide along the wall.
        void Quay(Vector2 dir,float west,float east,float south,float north)
        {
            const float half=(Stern+Bow)*.5f;
            float w=(east-west)*.5f,h=(north-south)*.5f;
            var delta=Position+dir*((Bow-Stern)*.5f)-new Vector2(west+w,south+h);
            float dx=w+Abs(dir.x)*half+BeamRadius-Abs(delta.x);
            if(dx<=0)return;
            float dz=h+Abs(dir.y)*half+BeamRadius-Abs(delta.y);
            if(dz<=0)return;
            var side=new Vector2(-dir.y,dir.x);
            float projection=Vector2.Dot(side,delta);
            float across=w*Abs(side.x)+h*Abs(side.y)+BeamRadius-Abs(projection);
            if(across<=0)return;
            if(across<dx && across<dz) Push(dir,side*Sign(projection),across);
            else if(dx<dz) Push(dir,new Vector2(Sign(delta.x),0),dx);
            else Push(dir,new Vector2(0,Sign(delta.y)),dz);
        }

        void Constrain(Vector3[] rocks,Vector2 dir)
        {
            foreach(var rock in rocks)
            {
                var center=new Vector2(rock.x,rock.y);
                Vector2 q=Position-center;
                float radius=rock.z+BeamRadius;
                if(q.sqrMagnitude>(radius+Bow)*(radius+Bow)) continue;
                // Closest point of the keel capsule, from stern to bowsprit.
                var v=q+dir*Clamp(-Vector2.Dot(q,dir),-Stern,Bow);
                if(v.sqrMagnitude>=radius*radius) continue;
                float d=v.magnitude;
                var normal=d<.001f ? -dir : v/d;
                Push(dir,normal,radius-d);
            }
        }

        void Push(Vector2 dir,Vector2 normal,float depth)
        {
            Position+=depth*normal;
            float impact=-Vector2.Dot(dir,normal);
            if(impact<=.1f)return;
            if(Speed>1.2f && Impact<.8f)
            {
                Vector2 q=Position+dir*3.5f-normal*1.65f;
                Contact=new Vector4(q.x,q.y,0,Clamp01(.24f+impact*Speed/13));
            }
            Impact=1.2f;
            Speed*=1-.62f*impact;
            if(impact>.55f) {Canvas=0;Boost=0;}
        }
    }
}
