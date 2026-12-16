using System;
using UnityEngine;
using ShaderLabCourse.Showcase.TradeWind;
using static UnityEngine.Mathf;

// The offshore mesh initializer calls native Quaternion.Euler. These checks exercise
// the port and lagoon constraints in Voyage, leaving the offshore mesh out of scope.
namespace ShaderLabCourse.Showcase.TradeWind
{
    internal static class Archipelago { public static readonly Vector3[] Reefs=Array.Empty<Vector3>(); }
}

// pwsh -NoProfile -File Tools/TradeWindTests/RunRescue.ps1
// All motion passes through the same key edges and physics substeps as the game.
public static class RescueTests
{
    static void Check(bool ok,string label)
    {
        if(!ok) throw new Exception(label);
    }

    static void Weather()
    {
        var v=new Voyage();
        var w=v.Weather;
        w.Look=1f;
        w.Cycle(); v.Advance(4,0,0,false);
        Check(w.Mode==1 && w.Rain==0 && w.Mist==0 && w.Storm<.1f,"clear");
        w.Cycle(); v.Advance(4,0,0,false);
        Check(w.Mist>.9f && w.Storm<.2f,"fog");
        w.Cycle(); v.Advance(4,0,0,false);
        Check(w.Rain>.8f && w.Mist<.25f,"rain");
        w.Cycle();
        bool flash=false;
        for(int i=0;i<600;i++)
        {
            v.Advance(1/60f,0,0,false);
            if(w.Flash>.9f) flash=true;
        }
        Check(w.Storm>.99f && w.Rain>.99f && flash && Abs(w.Bolt-w.Look)>.2f,"lightning");
        Check(v.Position==new Vector2(-60,0) && v.Speed==0,"stationary hull drift");
        w.Cycle(); v.ReturnToPort(true);
        Check(w.Mode==0 && w.Rain==0 && w.Flash==0 && w.Gust==0,"weather reset");
        float maxRain=0,maxFog=0;
        for(int i=0;i<130;i++)
        {
            v.Advance(1,0,0,false);
            maxRain=Max(maxRain,w.Rain);
            maxFog=Max(maxFog,w.Mist);
        }
        Check(maxRain>.9f && maxFog>.7f,"moving front");

        // Match helm and trim in calm and storm. Wind and current must change the voyage.
        var calm=new Voyage(); var squall=new Voyage();
        calm.Weather.Cycle();
        for(int i=0;i<4;i++) squall.Weather.Cycle();
        calm.Advance(4,0,0,false);
        squall.Advance(4,0,0,false);
        calm.Advance(3,1,0,false);
        squall.Advance(3,1,0,false);
        Check(Vector2.Distance(calm.Position,squall.Position)>1,"weather changed only the sky");
    }

    static void Scan()
    {
        var v=new Voyage();
        var r=v.Rescue;
        r.Ping(v.Position);
        Check(!r.Active && r.TakeCue()==0,"inactive scan");
        v.AnswerCall();
        Check(r.TakeCue()==5 && r.TakeCue()==0,"cue consumption");
        r.Ping(v.Position);
        v.Advance(.35f,1,0,false);
        Check(!r.Located && r.Radius>20 && r.Cool>2,"pulse travel");
        var origin=r.Origin;
        r.Ping(v.Position);
        Check(r.Origin==origin && r.Radius>20,"cooldown");
        float time=r.Time;
        v.Advance(0,1,1,true);
        Check(r.Time==time && v.Boost==0,"pause");
        v.Advance(1.3f,0,0,false);
        Check(r.Located && r.Phase==RescueStep.Listen,"received echo");
        v.ReturnToPort();
        Check(!r.Active && r.Current==Vector2.zero && v.Speed==0,"exit during rescue");
        v.AnswerCall();
        float nearest=float.MaxValue;
        for(int i=0;i<720;i++)
        {
            v.Advance(1/60f,1,0,false);
            nearest=Min(nearest,Vector2.Distance(v.Position,r.Calf));
        }
        Check(nearest<14 && !r.Located && r.Phase==RescueStep.Listen,"pickup bypassed echo");
    }

    // E on departure, W under sail, A/D with a short rudder brake,
    // E during each visible charge. No direct heading/position writes.
    static void Sail(Voyage v,int hz,bool defend)
    {
        var r=v.Rescue;
        int prevWheel=0,prevTrim=0;
        bool fog=false,storm=false,guard=false,tide=false;
        v.AnswerCall();
        Check(r.Lives==3 && !r.Located && r.Time==0 && r.Deflected==0 && r.Cool==0,"new run");
        int stars=v.Count;
        r.Ping(v.Position);
        for(int i=0;i<80*hz && !r.Ended;i++)
        {
            bool docked=r.Phase==RescueStep.Guard;
            int trim=docked?0:1,wheel=0;
            if(r.Phase==RescueStep.Home)
            {
                Vector2 to=r.Goal-v.Position;
                float error=DeltaAngle(v.Heading*Rad2Deg,Atan2(to.y,to.x)*Rad2Deg);
                float demand=error-v.Rudder*Abs(v.Rudder)*6;
                if(Abs(demand)>2) wheel=demand>0?1:-1;
            }
            if(r.Windup>.3f && r.Cool<=0 && (!docked || defend)) r.Ping(v.Position);
            if(!docked) v.Nudge(trim==prevTrim?0:trim,wheel==prevWheel?0:wheel);
            v.Advance(1f/hz,trim,wheel,false);
            prevTrim=trim;prevWheel=wheel;
            fog|=v.Weather.Mist>.8f;
            storm|=v.Weather.Storm>.9f;
            tide|=r.Current.sqrMagnitude>.01f;
            guard|=docked;
            if(docked) Check(v.Speed==0 && v.Canvas==0,"guard drift");
        }
        Console.WriteLine($"{hz} Hz | {r.Phase} {r.Time:F2} s | HP {r.Lives} | escapes {r.Escapes} | deflections {r.Deflected}");
        Check(fog && storm && tide && guard,"incomplete rescue route");
        Check(r.Ended && r.Won==defend && r.Current==Vector2.zero && v.Count==stars,"rescue outcome");
        if(defend) Check(r.Deflected==2 && r.Lives>0 && r.Best>0 && r.TakeCue()==4,"guard victory");
        else Check(r.Lives==0 && r.Deflected==0 && r.TakeCue()==3,"unanswered guard");
        float final=r.Time;
        var end=v.Position;
        v.Advance(3,1,1,true);
        Check(r.Time==final && end==v.Position && v.Speed==0,"movement after ending");
        if(r.Won) Check(v.Weather.Rain==0,"storm cleared");
    }

    // Use sail and rudder from the actual spawn, including turns at either mouth.
    // Stop with S when the estimated stopping distance reaches the target.
    static void Approach(Voyage v,int hz,float x,float z,bool expectImpact=false)
    {
        Vector2 target=new Vector2(x,z);
        for(int i=0;i<55*hz;i++)
        {
            Vector2 to=target-v.Position;
            float remaining=to.magnitude;
            if(!expectImpact && remaining<2 && v.Speed<.3f)
            {
                v.Anchor();
                return;
            }
            float error=DeltaAngle(v.Heading*Rad2Deg,Atan2(to.y,to.x)*Rad2Deg);
            float demand=error-v.Rudder*Abs(v.Rudder)*6;
            int wheel=Abs(demand)>2?(demand>0?1:-1):0;
            bool close=remaining<v.Speed*v.Speed/11+v.Speed*.35f+1.2f;
            int trim=Abs(error)>8 || (!expectImpact && close)?-1:1;
            v.Advance(1f/hz,trim,wheel,false);
            if(v.Impact<=0)continue;
            Check(expectImpact,$"Blocked route to {target} at {v.Position}");
            Check(remaining>3.5f && v.Canvas==0,"Failed to stop before obstacle");
            return;
        }
        throw new Exception($"Navigation timed out for {target} at {v.Position}");
    }
    static void Lagoon(int hz)
    {
        var v=new Voyage();
        v.Weather.Cycle();
        Approach(v,hz,-115,-16);
        Approach(v,hz,-115,76);
        Approach(v,hz,-115,-16);
        foreach(int side in new[]{-1,1})
        {
            foreach(int z in new[]{21,38})
            {
                v.ReturnToPort();
                Approach(v,hz,-115,-16);
                Approach(v,hz,-115,z);
                Approach(v,hz,-115+side*21,z,true);
            }
        }
        v.ReturnToPort();
        Approach(v,hz,-78,20);
        Approach(v,hz,-78,49,true);
        Check(v.Position.y<32,"Sailed through market stair");
        for(int i=0;i<v.Stamps.Length;i++)
        {
            v.ReturnToPort(true);
            v.Weather.Cycle();
            if(i==4)Approach(v,hz,150,8); // pass south of the eastern headland
            Approach(v,hz,v.Stamps[i].x,v.Stamps[i].y);
            Check(v.Stamps[i].z>0,"Missed stamp "+i);
        }
        Console.WriteLine($"{hz} Hz | canal, quays, stairs, stamps");
    }

    static void EchoBay(int hz)
    {
        var v=new Voyage { CascadeFeet=SeaSwell.Outfalls };
        var r=v.Rescue;
        r.OpenBay();
        var start=v.Position;
        float dt=1f/hz;
        v.Advance(4,0,0,false);
        Check(start==v.Position && !r.Located && v.Speed==0,"Did not stay moored");
        r.Ping(start);
        v.Advance(.4f,0,0,false);
        Check(!r.Located && r.Wave.w>0,"Instantaneous signal");
        v.Advance(.85f,0,0,false);
        Check(r.Located && v.Position==start,"Lost calf");
        bool softened=false;
        for(int i=0;i<hz*38 && !r.Won;i++)
        {
            if(r.Phase==RescueStep.Home && r.Cool<=0)r.Ping(v.Position);
            var gap=r.Goal-v.Position;
            float a=DeltaAngle(v.Heading*Rad2Deg,Atan2(gap.y,gap.x)*Rad2Deg);
            v.Advance(dt,1,Clamp(a/26,-1,1),false);
            softened|=r.EddyEase>.8f;
            Check(r.Phase!=RescueStep.Guard,"Forced to anchor");
        }
        Check(softened && r.Won && v.Speed>0,"No continuous escort");
        var pos=v.Position;
        v.Advance(.38f,1,0,false);
        Check(Vector2.Distance(pos,v.Position)>1,"Stopped after release");
        v.ReturnToPort();
        Check(v.Position==start && r.Resident && !r.Located,"Broken replay");
        v.Weather.Select(4);v.Advance(2,0,0,false);
        Check(v.Weather.Storm>.97f,"Overridden weather");
        Console.WriteLine($"{hz} Hz | bell, current, calf, release and sailing");
    }
    static void WaveField()
    {
        double a=0,b=0,c=0;
        Vector4 wind=new Vector4(.93f,.37f,.8f,0);
        float Sample(float x,float z,float t,float storm)=>SeaSwell.Surface(x,z,t,storm,wind,Vector4.zero,Vector4.zero);
        for(int i=0;i<7200;i++)
        {
            float calm=Sample(-60,0,i/60f,0),storm=Sample(-60,0,i/60f,1),canal=Sample(-115,27,i/60f,1);
            a+=calm*calm;b+=storm*storm;c+=canal*canal;
        }
        Check(b>4*a && c<b*.6,"No open-water storm or windbreak");
        Console.WriteLine($"120s | surface RMS, calm {Math.Sqrt(a/7200):F3}, storm {Math.Sqrt(b/7200):F3}, canal {Math.Sqrt(c/7200):F3} m");
    }

    static void StarSea(int hz)
    {
        float dt=1f/hz;
        var v=new Voyage();
        v.Rescue.OpenBay();
        var tide=new StarPassage(3,false);
        Check(!tide.Arrive(v),"do not depart without the skipper");
        for(int j=0;j<hz*12 && !tide.Active;j++)
        {
            v.Advance(dt,1,0,false);
            tide.Arrive(v);
        }
        Check(tide.Active && v.InCurrent,"missing fourth gate");
        for(int i=0;i<82*hz && !tide.Released;i++)
        {
            Vector2 p=v.Position;
            float turn=Vector2.SignedAngle(v.Forward,tide.Aim(p)-p);
            v.Stream=tide.Flow(p,v.Speed);
            v.Advance(dt,1,tide.Rudder(v,Clamp(turn/16,-1,1)),false);
            tide.Track(dt,p,v.Position);
        }
        Console.WriteLine(hz+" Hz | star tide, phase "+tide.Phase+" after "+tide.TimeHere.ToString("F2")+" s, arc "+tide.Progress+" at "+v.Position);
        Check(tide.Released && tide.Thread==1 && tide.Complete,"star passage");
        for(int direction=-1;direction<=1;direction+=2)
        {
            tide.SailTo(3);v.ReturnToPort();
            for(int j=0;j<hz*12 && !tide.Active;j++)
            {
                v.Advance(dt,1,0,false);tide.Arrive(v);
            }
            Vector2 P(float a)=>StarPassage.Heart+30*new Vector2(Cos(a),Sin(a));
            for(int j=1;j<=140;j++)tide.Track(dt,new Vector2(j-1,StarPassage.River(j-1)),new Vector2(j,StarPassage.River(j)));
            Check(tide.Phase==2,"ring unavailable");
            float a=tide.StartAngle;
            for(int j=0;j<60;j++)
            {
                float b=a+.012f*direction;
                tide.Track(dt,P(a),P(b));a=b;
            }
            float arc=tide.Progress;
            tide.Track(dt,P(a),StarPassage.Heart);
            tide.Track(dt,StarPassage.Heart,P(a+PI));
            Check(tide.Rejoin && tide.Progress==arc,"shortcut through centre");
            tide.Track(dt,P(a+PI),P(a));
            Check(!tide.Rejoin && tide.Progress==arc,"resume from strand");
            for(int j=0;j<580 && !tide.Released;j++)
            {
                float b=a+.012f*direction;
                tide.Track(dt,P(a),P(b));a=b;
            }
            Check(tide.Released,"ring missing for "+direction);
        }
    }
    public static void Run()
    {
        WaveField();
        Weather();
        Scan();
        foreach(int hz in new[]{30,60,120})
        {
            EchoBay(hz);
            StarSea(hz);
            Lagoon(hz);
            Sail(new Voyage(),hz,true);
        }
        var v=new Voyage();
        Sail(v,60,false);
        Check(v.Rescue.Best==0,"failure recorded");
        Sail(v,60,true);
        float best=v.Rescue.Best;
        Sail(v,60,true);
        best=Min(best,v.Rescue.Time);
        Check(v.Rescue.Best==best,"best time across runs");
        v.ReturnToPort();
        Check(!v.Rescue.Active && v.Rescue.Best==best && v.Position==new Vector2(-60,0),"return to port");
        v.Advance(5,1,0,false);
        Check(v.Count==1 && v.Speed>0,"free sailing restored");
        Console.WriteLine("PASS. Weather, sailing, escort, defence, replay, star current, both winding directions and rejoin.");
    }
}
