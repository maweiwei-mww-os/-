using UnityEngine;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector3;

namespace ShaderLabCourse.Showcase.TradeWind
{
    // The bell, tide, escort and boat all advance on the same clock.
    internal sealed class SailingSession : System.IDisposable
    {
        public readonly Voyage voyage;
        public readonly TideJourney journey;
        public readonly StarPassage passage;
        public readonly SailingPanel panel=new SailingPanel();
        public readonly TideScore score;
        readonly SeaSound surf;
        public readonly ReefView reef=new ReefView();
        float distance,orbit,elevation;
        int cameraMode;
        bool uiDrag,followDoor;
        public bool ViewingPort {get;private set;}
        float portYaw,portPitch,portLens;
        V pointer;
        public bool paused,hideHud,chart;
        public bool CanTour => !chart && !paused && !journey.Active && !passage.InShot && journey.Curtain<=.12f;
        public float Clock => voyage.Clock;
        public SailingSession(Transform parent,bool playing,bool record=true)
        {
            voyage=new Voyage(playing && record){ CascadeFeet=SeaSwell.Outfalls };
            voyage.Rescue.OpenBay();
            journey=new TideJourney(playing && record){Linked=true};
            passage=new StarPassage(journey.Log.Cleared,playing && record);
            if(playing)
            {
                score=new TideScore(parent);
                surf=new SeaSound(parent);
            }
            SetView(0);
        }

        public void CanyonSound(float dt,SunRun run)
        {
            score.Mix(null,voyage,run.Paused,dt,TideAction.None,run);
            surf.Canyon(dt,!score.Muted && !run.Paused,run);
            run.Cue=0;
        }

        public void TourSound(float dt,Vector4 air,float knots,bool hold)
        {
            score.Mix(null,voyage,hold,dt,TideAction.None);
            surf.Mix(dt,!score.Muted && !hold,air.x,air.y,knots,air.w);
        }

        void SetView(int mode)
        {
            ViewingPort=false;
            reef.Surface();
            cameraMode=mode;
            followDoor=mode==0;
            orbit=mode==0?25:0;
            elevation=mode==0?3.6f:mode==1?16:72;
            distance=mode==0?32.4f:mode==1?37:88;
        }

        // Look from the bow towards the town without moving the boat or
        // editing its course. Any sailing input returns control to the helm.
        public void LookAtPort(bool enable=true)
        {
            ViewingPort=enable;
            if(!enable)return;
            reef.Surface(true);
            portLens=42;
            portPitch=portYaw=0;
        }

        static bool Down(KeyCode primary,KeyCode alternate)
            => Input.GetKey(primary) || Input.GetKey(alternate);
        static bool Tap(KeyCode primary,KeyCode alternate)
            => Input.GetKeyDown(primary) || Input.GetKeyDown(alternate);


        public void Tick(float dt,float aspect)
        {
            var action=TideAction.None;
            if(Input.GetMouseButtonDown(0) && journey.Curtain<=.12f)
                action=journey.Active?TideOverlay.Hit(journey,voyage,false,false,false):
                    TideOverlay.BayHit(paused,chart,hideHud || ((ViewingPort || reef.Engaged) && !chart),journey.Log.Current,passage);
            Step(dt,aspect,action);
        }

        internal void Step(float dt,float aspect,TideAction action)
        {
            // The room has its own clock. Do not move the boat, pulse the bell,
            // advance weather or run the escort timer until we have returned.
            bool inJourney=journey.Active;
            journey.Update(dt,aspect,action);
            if(inJourney && !journey.Active)
            {
                if(journey.PassageTo>=0)
                {
                    passage.SailTo(journey.PassageTo);
                    voyage.InCurrent=false;
                    voyage.CastOff(passage.Gate,.63f);
                    SetView(1);
                }
                else passage.ClearGate(voyage.Position);
            }
            if(!inJourney && !paused && !passage.InShot)journey.CheckSea(voyage,action);
            if(inJourney || journey.Active)
            {
                reef.Surface(true);
                ViewingPort=chart=hideHud=false;
                uiDrag=true;
                panel.Respond(action,journey,false);
                score?.Mix(journey,voyage,false,Time.unscaledDeltaTime,action);
                surf?.Mix(Time.unscaledDeltaTime,false,0,0,0,0);
                return;
            }
            if(!chart && (Input.GetKeyDown(KeyCode.P) || action==TideAction.Resume))paused=!paused;
            if(Input.GetKeyDown(KeyCode.H)){hideHud=!hideHud;chart=false;}
            if(!paused && (Input.GetKeyDown(KeyCode.M) || action==TideAction.Map || (chart && Input.GetKeyDown(KeyCode.Escape))))
            {chart=!chart;hideHud=false;}
            panel.Respond(action,null,chart);
            score?.Mix(null,voyage,paused || chart,Time.unscaledDeltaTime,action);
            var weather=voyage.Weather;
            surf?.Mix(Time.unscaledDeltaTime,!paused && !chart && !score.Muted,
                weather.Storm,weather.Rain,voyage.Speed+voyage.Torrent*5,weather.Flash,reef.Wet);
            if(chart || paused)return;
            if(passage.InShot || Input.GetKeyDown(KeyCode.V) || Input.GetKeyDown(KeyCode.G))ViewingPort=false;
            if(!passage.InShot && Input.GetKeyDown(KeyCode.O))
            {
                LookAtPort(!ViewingPort);
            }
            if(passage.InShot)reef.Surface(true);
            if(!passage.InShot && Input.GetKeyDown(KeyCode.G))
            {
                if(reef.Following && reef.Diving)reef.Surface();
                else reef.Follow(voyage.Position);
            }
            if(!paused && !passage.InShot && Input.GetKeyDown(KeyCode.V))reef.Toggle();
            if(Input.GetKeyDown(KeyCode.C) || action==TideAction.Camera)SetView((cameraMode+1)%3);
            if(Input.GetKeyDown(KeyCode.F))SetView(1);
            if(!paused && (action==TideAction.Weather || Input.GetKeyDown(KeyCode.Y)))weather.Cycle();
            if(!paused && Input.GetKeyDown(KeyCode.R))
            {
                voyage.ReturnToPort();
                passage.SailTo(journey.Log.Cleared);
                SetView(0);hideHud=false;
                return;
            }
            if(Input.GetMouseButtonDown(0) || Input.GetMouseButtonDown(1))
            {pointer=Input.mousePosition;uiDrag=action!=TideAction.None;}
            if(!uiDrag && (Input.GetMouseButton(0) || Input.GetMouseButton(1)))
            {
                var delta=(Input.mousePosition-pointer)/Max(1,Screen.height);
                if(delta.sqrMagnitude>0)followDoor=false;
                if(ViewingPort)
                {
                    portYaw+=delta.x*84;
                    portPitch=Clamp(portPitch+delta.y*62,-55,58);
                }
                else if(reef.Engaged)reef.Aim(delta,0);
                else {
                    orbit-=155*delta.x;
                    elevation=Clamp(elevation-100*delta.y,-13,86);
                }
                pointer=Input.mousePosition;
            }
            if(ViewingPort)portLens=Clamp(portLens*Exp(-.115f*Input.mouseScrollDelta.y),13,75);
            else if(reef.Engaged)reef.Aim(V.zero,Input.mouseScrollDelta.y);
            else distance=Clamp(distance*Exp(-.096f*Input.mouseScrollDelta.y),13,113);
            int wheel=(Down(KeyCode.A,KeyCode.LeftArrow)?1:0)-(Down(KeyCode.D,KeyCode.RightArrow)?1:0);
            int trim=(Down(KeyCode.W,KeyCode.UpArrow)?1:0)-(Down(KeyCode.S,KeyCode.DownArrow)?1:0);
            int trimTap=(Tap(KeyCode.W,KeyCode.UpArrow)?1:0)-(Tap(KeyCode.S,KeyCode.DownArrow)?1:0);
            int wheelTap=(Tap(KeyCode.A,KeyCode.LeftArrow)?1:0)-(Tap(KeyCode.D,KeyCode.RightArrow)?1:0);
            if(reef.Following && (wheel!=0 || trim!=0 || Input.GetKeyDown(KeyCode.Space)))
                reef.Surface();
            if(trim!=0 || wheel!=0 || Input.GetKeyDown(KeyCode.Space))ViewingPort=false;
            if(!passage.InShot)voyage.Nudge(trimTap,wheelTap);
            if(action==TideAction.Ping || Input.GetKeyDown(KeyCode.E))
            {
                if(passage.Active)passage.Sound(voyage.Position);
                else
                {
                    if(!voyage.Rescue.Won)passage.FollowWhale();
                    voyage.Rescue.Ping(voyage.Position);
                }
            }
            Sail(dt,trim,wheel,Input.GetKeyDown(KeyCode.Space));
        }

        // Shared by human input and the headless voyage regression.
        internal void Sail(float dt,float trim,float wheel,bool gust)
        {
            if(journey.Active || paused || chart || dt<=0)return;
            reef.Advance(dt);
            Vector2 old=voyage.Position;
            if(followDoor && passage.Seeking && voyage.Speed>.3f &&
               !Input.GetMouseButton(0) && !Input.GetMouseButton(1))
            {
                orbit=MoveTowards(orbit,0,dt*12);
                elevation=MoveTowards(elevation,14,dt*5);
            }
            bool wasReleased=passage.Released;
            if(passage.Active && followDoor && !reef.Engaged)
            {
                orbit=MoveTowards(orbit,0,dt*25);
                elevation=MoveTowards(elevation,16,dt*10);
                distance=MoveTowards(distance,37,dt*7);
                if(orbit==0 && elevation==16 && distance==37)SetView(1);
            }
            voyage.Stream=passage.Flow(old,voyage.Speed);
            if(!passage.InShot)voyage.Advance(dt,trim,passage.Rudder(voyage,wheel),gust);
            else voyage.Advance(dt,0,0,false);
            if(passage.Arrive(voyage))
            {
                if(!passage.Active)
                {
                    journey.Landfall(passage.Destination);
                    hideHud=false;
                }
            }
            passage.Track(dt,old,voyage.Position);
            if(!wasReleased && passage.Released)voyage.Anchor();
            int cue=passage.TakeCue();
            int podCue=voyage.Rescue.TakeCue();
            if(cue>0)surf?.Cue(cue);
            else if(!passage.Active && podCue>0)surf?.Cue(podCue);
        }

        public void Camera(float aspect,out V eye,out Quaternion aim,out float lens)
        {
            var start=voyage.Position;
            var heading=voyage.Forward;
            HelmView(new V(start.x,0,start.y),new V(heading.x,0,heading.y),aspect,out eye,out aim,out lens);
            if(ViewingPort && !passage.InShot)
            {
                eye=new V(start.x+heading.x*6.9f,7.15f+.095f*Sin(1.7f*Clock),start.y+heading.y*6.9f);
                aim=Quaternion.LookRotation(new V(-32,11.1f,50)-eye,V.up)*Quaternion.Euler(portPitch,portYaw,0);
                lens=Clamp(portLens*Max(1,1.28f/aspect),13,95);
                return;
            }
            if(reef.Engaged && !passage.InShot)
            {
                reef.Dive(voyage,aspect,passage.Active?passage.Wave:voyage.Rescue.Wave,ref eye,ref aim,ref lens);
                return;
            }
            if(!passage.Active)return;
            // Keep the whole luminous circle in frame as the player steers,
            // then descend to meet the animal. C or dragging gives the helm back.
            float range=Vector2.Distance(start,StarPassage.Heart);
            float close=SmoothStep(0,1,InverseLerp(76,43,range));
            close*=SmoothStep(0,1,InverseLerp(.84f,1,passage.Thread));
            if(passage.Rejoin)close*=1-SmoothStep(0,1,InverseLerp(43,56,range));
            float shot=passage.Finale;
            float rise=SmoothStep(0,1,shot/4.8f);
            float sweep=SmoothStep(0,1,shot/8);
            float blend=close*(1-SmoothStep(0,1,InverseLerp(7.5f,9,shot)));
            if(!passage.InShot && (cameraMode!=1 || Abs(orbit)>.5f || Abs(distance-37)>.5f))blend=0;
            if(blend<=0)return;
            var center=new V(StarPassage.Heart.x,0,StarPassage.Heart.y);
            V centerEye=center+new V(-29+44*sweep,Lerp(100,9,rise),Lerp(-44,-55,rise));
            V focus=center+V.up*(3+rise*14);
            V tracking=eye+aim*V.forward*distance;
            eye=V.Lerp(eye,centerEye,blend);
            aim=Quaternion.LookRotation(V.Lerp(tracking,focus,blend)-eye);
            lens=Lerp(lens,Clamp((53-9*rise)*Max(1,1.36f/aspect),38,98),blend);
        }

        // Look around the boat without altering the rudder or the heading.
        void HelmView(V origin,V forward,float aspect,out V eye,out Quaternion aim,out float fov)
        {
            float high=SmoothStep(0,1,InverseLerp(23,75,elevation));
            float heading=voyage.Heading+orbit*Deg2Rad;
            V ray=new V(Cos(heading),0,Sin(heading));
            V target=origin+forward*Lerp(3.25f,6,high)+V.up*Lerp(5.76f,1,high);
            float pitch=elevation*Deg2Rad;
            eye=target+distance*(V.up*Sin(pitch)-ray*Cos(pitch));
            eye.y=Max(1.5f+.72f*voyage.Weather.Storm,eye.y);
            // Lift the camera over parapets when it would otherwise enter a canal wall.
            float canal=(1-SmoothStep(0,1,InverseLerp(11,19,Abs(origin.x+115))))*
                SmoothStep(0,1,InverseLerp(-17,7,origin.z))*(1-SmoothStep(0,1,InverseLerp(51,69,origin.z)));
            float wall=SmoothStep(0,1,InverseLerp(8,16,Abs(eye.x+115)));
            eye.y=Lerp(eye.y,Max(eye.y,Max(40,distance*1.35f)),wall*canal);
            // A damped fraction of the swell, never the full ship roll.
            var sea=voyage.Weather;
            var wind=new Vector4(voyage.Wind.x,voyage.Wind.y,sea.Gust,sea.Bolt);
            float surge=SeaSwell.Surface(origin.x,origin.z,voyage.Clock,sea.Storm,wind,
                passage.Active?passage.Wave:voyage.Rescue.Wave,voyage.Contact);
            float heave=(1-high)*surge;
            target.y+=heave*.49f;
            eye.y=Max(2.1f+1.5f*sea.Storm,eye.y+heave*.24f);
            aim=Quaternion.LookRotation(target-eye,V.up)*Quaternion.Euler(0,0,
                (1-high)*(1.1f*voyage.Rudder+sea.Storm*Sin(voyage.Clock*1.45f)*1.4f));
            fov=Clamp(43.5f*Max(1,1.22f/aspect)+SmoothStep(0,1,voyage.Boost)*3,32,98);
        }

        public void Dispose()
        {
            journey.Dispose();panel.Dispose();score?.Dispose();surf?.Dispose();
        }
    }
}
