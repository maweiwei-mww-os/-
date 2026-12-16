using ShaderLabCourse.Showcase.TradeWind;
using System;
using static UnityEngine.Mathf;

public static class SunTests
{
    static void Expect(bool ok,string desc){if(!ok)throw new Exception(desc);}

    // Measure a shallow part of the trail after acceleration. Integrate true
    // horizontal travel because the path curves away from the world Z axis.
    static void Stride(int fps,bool sprint)
    {
        float d=1f/fps;
        var r=new SunRun{Z=62};
        r.ToggleBoard();
        void Move()=>r.Advance(d,1,0,false,false,sprint,false);
        void Check(bool ok,string desc)=>Expect(ok,(sprint?"run ":"walk ")+desc+" @ "+fps+"fps");
        for(int i=0;i<fps;i++)Move();
        float expectedSpeed=sprint?5.9f:2.25f;
        float expectedSteps=sprint?3.4f:2.2f;
        int previous=-1,plants=0;
        float lastContact=0;
        for(int window=0;window<2;window++)
        {
            float distance=0,steps=0;
            for(int i=0;i<fps;i++)
            {
                float x=r.X,z=r.Z,phase=r.StridePhase;
                float left=r.Steps[0].z,right=r.Steps[1].z;
                Move();
                float dx=r.X-x,dz=r.Z-z;
                distance+=Sqrt(dx*dx+dz*dz);
                steps+=DeltaAngle(phase*Rad2Deg,r.StridePhase*Rad2Deg)/180f;
                Check(r.StridePower>.25f && r.StridePower<=1 && !r.Air,"steady ground contact");
                bool a=r.Steps[0].z>left,b=r.Steps[1].z>right;
                if(!a && !b)continue;
                int boot=a?0:1;
                Check(a!=b && boot!=previous,"alternating boots");
                float stamp=r.Steps[boot].z;
                if(previous>=0)
                    Check(Abs(stamp-lastContact-1/expectedSteps)<.05f+d,"uneven footfall interval "+(stamp-lastContact));
                previous=boot;lastContact=stamp;plants++;
            }
            Check(Abs(distance-expectedSpeed)<(sprint?.3f:.15f),"speed "+distance+" m/s");
            Check(Abs(steps-expectedSteps)<(sprint?.22f:.15f),"cadence "+steps+" steps/s");
        }
        Check(Abs(plants-2*expectedSteps)<1,"contact count "+plants);

        // A released input can ease out, but stationary boots cannot emit
        // fresh contacts, slide across the floor or keep cycling the gait.
        void Rest()=>r.Advance(d,0,0,false,false,false,false);
        for(int i=0;i<fps;i++)Rest();
        float endX=r.X,endZ=r.Z,endPhase=r.StridePhase;
        float first=r.Steps[0].z,second=r.Steps[1].z;
        for(int i=0;i<fps/2;i++)Rest();
        Check(r.StridePower<.01f && Abs(r.X-endX)+Abs(r.Z-endZ)<.005f,"drifts after stop");
        Check(Abs(r.StridePhase-endPhase)<.01f && r.Steps[0].z==first && r.Steps[1].z==second,"steps after stop");
    }

    static void TurnOnFoot(int fps)
    {
        float d=1f/fps;
        var r=new SunRun{Z=42};
        r.ToggleBoard();
        for(int i=0;i<fps;i++)r.Advance(d,1,0,false,false,false,false);
        float heading=r.WalkYaw,start=r.Lane,travelYaw=heading;
        for(int i=0;i<fps*2 && r.Lane-start<1.7f;i++)
        {
            float yaw=r.WalkYaw,x=r.X,z=r.Z;
            r.Advance(d,0,1,false,false,false,false);
            Expect(Abs(DeltaAngle(yaw,r.WalkYaw))<1000*d,"instant turn @ "+fps);
            travelYaw=Atan2(r.X-x,r.Z-z)*Rad2Deg;
        }
        float turn=DeltaAngle(heading,r.WalkYaw);
        Expect(r.Lane-start>=1.7f && turn>73 && turn<108,"right turn on foot @ "+fps);
        Expect(Abs(DeltaAngle(r.WalkYaw,travelYaw))<10 && r.StridePower>.25f,"facing follows movement @ "+fps);
    }

    // The gesture clips advance in seconds, independently of stride distance.
    // Sample at the nearest frame without reading their private animation keys.
    static void MotionClips(int fps)
    {
        var r=new SunRun();
        float d=1f/fps;
        bool Weight(float w)=>w>=0 && w<=1;
        void Check(bool ok,string desc)=>Expect(ok,desc+" @ "+fps+"fps");
        void Play(float seconds,float forward=0,bool sprint=false)
        {
            int frames=RoundToInt(seconds*fps);
            for(int i=0;i<frames;i++)
            {
                r.Advance(d,forward,0,false,false,sprint,false);
                Check(Weight(r.Motion.Start) && Weight(r.Motion.Brake) &&
                      Weight(r.Motion.Pivot) && Weight(r.Motion.Idle),"animation weights out of range");
            }
        }
        void Freeze()
        {
            float start=r.Motion.Start,brake=r.Motion.Brake,pivot=r.Motion.Pivot,idle=r.Motion.Idle;
            r.Paused=true;
            Play(.5f,-1,true);
            Check(r.Motion.Start==start && r.Motion.Brake==brake &&
                  r.Motion.Pivot==pivot && r.Motion.Idle==idle,"paused gesture advanced");
            r.Paused=false;
        }
        void Clear()
        {
            r.Reset();
            Check(r.Motion.Start==0 && r.Motion.Brake==0 &&
                  r.Motion.Pivot==0 && r.Motion.Idle==0,"gesture survived reset");
        }

        r.ToggleBoard();
        Play(.5f);
        Play(.08f,1);
        Check(r.Motion.Start>.2f,"missing W start");
        Freeze();
        Clear();

        r.ToggleBoard();
        Play(1.2f,1,true);
        Check(r.Motion.Start<.02f && r.Motion.Brake<.02f,"unsettled sprint");
        Play(.15f);
        Check(r.Motion.Brake>.2f,"missing sprint brake");
        Freeze();
        Clear();

        r.ToggleBoard();
        Play(1.2f,1);
        Check(r.Motion.Pivot<.02f,"unexpected pivot while walking straight");
        Play(.12f,-1);
        Check(r.Motion.Pivot>.2f,"missing W to S turn");
        Freeze();
        Clear();

        r.ToggleBoard();
        Play(1.2f,1,true);
        float oldYaw=r.WalkYaw,angle=0;
        for(int i=0;i<fps*.6f;i++)
        {
            Play(d,-1,true);
            float next=Abs(DeltaAngle(oldYaw,r.WalkYaw));
            Check(next>angle-3,"sprint pivot turned back into old velocity");
            angle=next;
        }
        Check(angle>170,"incomplete sprint reversal");
        Clear();

        r.ToggleBoard();
        Play(4.1f);
        Check(r.Motion.Idle>.2f,"missing idle gesture");
        Freeze();
        Play(.35f,1);
        Check(r.Motion.Idle<.02f,"movement did not interrupt idle");
        Play(4.1f);
        Check(r.Motion.Idle>.2f,"idle did not resume after stopping");
        Clear();
    }

    // Use the input edges consumed by the controller, with no direct changes
    // to charge, flight, flower, score or checkpoint state.
    static void ExploreAndFly(int fps)
    {
        float d=1f/fps;
        var r=new SunRun();
        void Frame(float throttle=0,bool jump=false,bool hold=false,bool interact=false,bool dive=false)
            =>r.Advance(d,throttle,0,jump,hold,false,interact,dive);
        void Check(bool ok,string desc)=>Expect(ok,desc+" @ "+fps+"fps z="+r.Z+" alt="+r.Alt);

        for(int i=0;i<fps/5;i++)Frame(1);
        float clock=r.Seconds,lead=r.Lead,world=r.Time;
        Check(clock>0 && r.Speed>0,"moving before F");
        r.ToggleBoard();
        Check(r.OnFoot && !r.Started && r.Speed==0 && !r.Air,"F dismount");
        Frame(interact:true);
        Check(!r.Charged && !r.BloomBurst && r.NearestBloom<0,"E outside flower radius");
        for(int i=0;i<fps;i++)Frame();
        Check(r.FootBlend==1 && r.Time>world+.9f && r.Seconds==clock && r.Lead==lead,"forest ticks, race and storm wait");
        r.Paused=true;
        world=r.Time;
        r.ToggleBoard();
        Frame(1,jump:true,interact:true);
        Check(r.Time==world && r.OnFoot && !r.Air,"pause blocks foot controls");
        r.Paused=false;
        for(int i=0;i<fps*4 && r.Z<3.9f;i++)Frame(1);
        Check(r.Z>=3.9f && r.SelectedBloom(0) && r.StridePhase>0 && r.StridePower>.25f,"walk to first flower");
        for(int i=0;i<fps && r.StridePower>.01f;i++)Frame();
        Frame(interact:true);
        Check(r.Charged && r.BloomBurst && r.Energy==1 && r.BloomAge(0)<.06f,"E primes flower");
        Frame(interact:true);
        Check(r.BloomAge(0)>.5f*d,"E cooldown");
        for(int i=0;i<fps*2/5;i++)Frame();
        Check(r.BloomOpen(0)>.93f && r.BloomOpen(1)==0 && r.CallPose>.8f,"local bloom and reaching pose");
        Check(r.Seconds==clock && r.Lead==lead,"walking does not consume race time");

        float launch=r.Z;
        Frame(1,jump:true,hold:true);
        Check(r.Air && r.Started && !r.OnFoot && !r.Charged && r.Vy>19 && r.LaunchCenter.z==launch,"Space consumes flower charge");
        for(int i=0;i<fps && r.LaunchAge<.42f;i++)Frame(1,hold:true);
        Check(r.GaleReady && r.Wing>.8f && r.Alt>2 && r.Seconds>clock,"launch unfolds glider");
        Frame(1,hold:true,dive:true);
        Check(!r.GaleReady && r.GaleAge<.06f && r.Speed>39,"Q starts gale");
        Frame(1,hold:true,dive:true);
        Check(r.GaleAge>1.5f*d,"cannot repeat a spent gale");
        for(int i=0;i<fps*2 && r.WindLinks==0 && r.Air;i++)Frame(1,hold:true);
        Check(r.WindLinks==1 && r.RideSince(0)<.06f && r.Vy>8 && r.Score>=145,"pass through first flock");
        for(int i=0;i<fps/5 && !r.GaleReady;i++)Frame(1,hold:true);
        Check(r.GaleReady && r.WindLinks==1,"flock recharges gale once");
        Frame(1,hold:true,dive:true);
        Check(!r.GaleReady && r.GaleAge<.06f,"second gale after lift");
        r.ToggleBoard();
        Check(r.LandingRequested && r.Air && !r.OnFoot,"F queues dismount");
        r.ToggleBoard();
        Check(!r.LandingRequested && r.Air && !r.OnFoot,"F cancels pending dismount");
        r.ToggleBoard();
        for(int i=0;i<fps*4 && !r.OnFoot;i++)Frame(1,hold:true);
        Check(r.OnFoot && !r.Air && !r.LandingRequested && Abs(r.Alt)<.001f && r.Drops==0,"queued dismount lands on solid ground");
        Check(r.WindLinks==1,"pending dismount suppresses further lifts");
        float stop=r.Z;
        r.ToggleBoard();
        for(int i=0;i<fps/2;i++)Frame();
        Check(!r.OnFoot && !r.Started && r.FootBlend==0 && r.Z==stop,"remount waits for W");
        for(int i=0;i<fps/4;i++)Frame(1);
        Check(r.Started && r.Z>stop,"remount resumes on W");
        r.Reset();
        Check(!r.OnFoot && !r.LandingRequested && !r.Charged && r.WindLinks==0 && r.FootBlend==0 &&
            r.StridePhase==0 && r.BloomOpen(0)==0 && r.NextBird==SunRun.Swifts[0].z && r.Seconds==0,"reset clears exploration progress");
    }

    static void FootBoundaries(int fps)
    {
        float d=1f/fps;
        // Isolate both banks of every gap, even ones late in the course.
        for(int j=0;j<SunRun.Lips.Length;j++)
        for(int sign=-1;sign<=1;sign+=2)
        {
            float edge=SunRun.Lips[j]+(sign<0?SunRun.Widths[j]:0);
            var r=new SunRun{Z=edge-sign*3};
            r.ToggleBoard();
            r.Advance(d,sign,0,true,false,true,false);
            Expect(r.Air && r.OnFoot,"uncharged Space hops on foot");
            r.ToggleBoard();
            Expect(r.OnFoot && !r.LandingRequested,"no mid-hop mount");
            for(int i=0;i<fps*2;i++)
            {
                r.Advance(d,sign,0,false,false,true,false);
                Expect(!SunRun.Gap(r.Z) && r.OnFoot && !r.Started && r.Drops==0,"foot cliff guard "+j+" @ "+fps);
            }
            Expect(!r.Air && Abs(r.Alt)<.001f && Abs(edge-r.Z)>.7f && Abs(edge-r.Z)<1.2f,"stops at bank "+j);
            if(sign<0)continue;
            r.ToggleBoard();
            for(int i=0;i<fps*2 && r.Z<=edge+SunRun.Widths[j];i++)r.Advance(d,1,0,i==0,true,false,false);
            Expect(!r.OnFoot && r.Drops==0 && r.Z>edge+SunRun.Widths[j],"board relaunch at edge "+j);
        }
        var walker=new SunRun{Z=20};
        walker.ToggleBoard();
        for(int i=0;i<fps*4 && walker.Z<24;i++)walker.Advance(d,1,0,false,false,false,false);
        Expect(walker.Z>=24 && walker.Feathers==1 && walker.Taken[0],"collect while walking");
        for(int i=0;i<fps*4 && walker.Z>21;i++)walker.Advance(d,-1,0,false,false,false,false);
        Expect(walker.Z<=21,"walk back past collected feather");
        walker.ToggleBoard();
        for(int i=0;i<fps*2 && walker.Z<=24;i++)walker.Advance(d,1,0,false,false,false,false);
        Expect(walker.Z>24 && walker.Feathers==1 && walker.Score==55,"walking and board share pickup history");
        var backtrack=new SunRun{Z=28,Lane=0};
        backtrack.Taken[0]=true;
        backtrack.ToggleBoard();
        for(int i=0;i<fps*5 && backtrack.Z>22;i++)backtrack.Advance(d,-1,0,false,false,false,false);
        Expect(backtrack.Z<=22 && backtrack.Feathers==1 && backtrack.HitAt[0]>0,"walk back for a missed feather");
        Expect(backtrack.Steps[0].w>.05f && backtrack.Steps[1].w>.05f,"both boots plant on the ground");
        backtrack.Reset();
        Expect(backtrack.Steps[0].w==0 && backtrack.Steps[1].w==0,"no stale footsteps after reset");
    }

    public static void Run()
    {
        foreach(int fps in new[]{20,30,60,144})
        {
            ExploreAndFly(fps);
            FootBoundaries(fps);
            Stride(fps,false);
            Stride(fps,true);
            TurnOnFoot(fps);
            MotionClips(fps);
            Console.WriteLine("PASS "+fps+" fps walk / sprint / cadence / start / brake / pivot / idle / flower / gale / flock / landing / five ravines");
            float d=1f/fps;
            var r=new SunRun();
            r.Advance(.1f,0,0,false,false,false,false);
            Expect(!r.Started && r.Z==0,"no autoplay");
            r.Advance(d,1,0,false,false,false,false);
            r.Paused=true;
            float at=r.Time;
            r.Advance(.1f,1,1,true,true,true,true);
            Expect(r.Time==at,"pause");
            r.Reset();
            for(int i=0;i<fps;i++)r.Advance(d,1,0,false,false,false,false);
            int column=FloorToInt(r.Z/SunRun.StepLength);
            var print=r.Track[column&31];
            Expect(print.w>0 && Abs(print.x-SunRun.Center(column*SunRun.StepLength))<.01f,"world track");
            for(int i=0;i<fps/4;i++)r.Advance(d,1,1,false,false,false,false);
            Expect(Abs(r.X-print.x)>1 && print.x==r.Track[column&31].x,"turn does not drag prints");
            r.Advance(d,1,0,true,false,false,false);
            for(int i=0;i<fps/4;i++)r.Advance(d,1,0,false,false,false,false);
            Expect(r.Air && r.Track[FloorToInt(r.Z/SunRun.StepLength)&31].w==0,"airborne leaves no cut");
            for(int i=0;i<fps*3 && r.Air;i++)r.Advance(d,1,0,false,false,false,false);
            var land=r.Touchdown;
            Expect(land.w>.5f && r.Thump>0 && Abs(r.Z-land.y)<2,"impulse");
            for(int i=0;i<fps/4;i++)r.Advance(d,1,0,false,false,false,false);
            Expect(r.Z-land.y>3 && land.y==r.Touchdown.y,"splash is world anchored");
            r.Reset();
            Expect(r.Touchdown.w==0 && r.Track[column&31].w==0,"fresh surface after retry");
            r.Advance(d,1,0,false,false,false,false);
            r.Paused=false;
            for(int i=0;i<fps*100 && !r.Won;i++)
            {
                bool leap=!r.Air && r.NextLip<10;
                r.Advance(d,1,0,leap,true,false,r.Air && r.Vy>10 && r.Roll==0);
                Expect(r.Drops==0,"failed at "+r.Z+" v="+r.Speed+" H="+r.Alt+" "+r.Caption);
            }
            Expect(r.Won && r.Tricks>=4 && r.Feathers>0,"finish");
            Console.WriteLine("PASS "+fps+" fps "+r.Seconds+" s / "+r.Score+" / "+r.Tricks+" tricks");
            r.Reset();
            for(int i=0;i<fps*45 && r.Z<955;i++)
            {
                float aim=r.Z>=740?SunRun.FalconLane(r.Z+5):0;
                float steering=Clamp((aim-r.Lane)*.43f,-1,1);
                r.Advance(d,1,steering,!r.Air && r.NextLip<10,true,false,false);
            }
            Expect(r.Z>=955 && r.Surges>=2 && r.Drops==0,"chase falcon for draft surges");
            r.Reset();
            for(int i=0;i<fps*18 && r.Drops==0;i++)r.Advance(d,1,0,false,false,false,false);
            Expect(r.Drops==1 && r.Z>315 && r.Z<345,"fall");
            for(int i=0;i<fps*2;i++)r.Advance(d,0,0,false,false,false,false);
            Expect(!r.Started && r.Z==244,"return to camp");
            r.Reset();
            r.Advance(d,1,1,false,false,true,false);
            for(int i=0;i<fps*15 && r.Drops==0;i++)r.Advance(d,-1,1,false,false,false,false);
            Expect(r.Drops==1 && r.Lead<=0 && r.Lane<=12,"storm");
            r.Reset();
            for(int i=0;i<fps*1.75f;i++)r.Advance(d,1,i<fps*.35f?-1:0,false,false,true,false);
            Expect(r.Speed>38 && r.Lane< -4 && r.Energy<.1f,"boost");
            for(int i=0;i<fps;i++)r.Advance(d,1,-1,false,false,false,false);
            Expect(r.Lane< -11 && r.Speed<21,"soft verges");
        }
    }
}
