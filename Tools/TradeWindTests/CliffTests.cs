using System;
using UnityEngine;
using ShaderLabCourse.Showcase.TradeWind;
using static UnityEngine.Mathf;

// pwsh -NoProfile -File Tools/TradeWindTests/RunCliff.ps1
// Keys only. Distances are observed from the character, never written.
public static class CliffTests
{
    static void Check(bool ok,string why)
    {
        if(!ok) throw new Exception(why);
    }
    static int Key(float distance) => distance>.75f?1:distance<-.75f?-1:0;

    static void Controls()
    {
        var c=new CliffRun();
        c.Begin();
        var start=c.Position;
        c.ViewYaw=90;
        for(int i=0;i<30;i++) c.Tick(1/60f,Vector2.up,false,false,false);
        Check(c.Position.x>start.x+3 && Abs(c.Position.y-start.y)<.1f,"camera-relative movement");
        c.Tick(1/60f,Vector2.up,false,false,true);
        var source=c.Source;
        Check(c.TakeSound()==1 && c.Lock>1,"pulse start");
        c.Tick(1/60f,Vector2.up,false,false,true);
        Check(c.TakeSound()==0 && c.Source==source,"pulse cooldown");
        c.Begin();
        for(int i=0;i<120 && c.Ground>=0;i++) c.Tick(1/60f,Vector2.right,false,false,false);
        Check(c.Ground<0 && c.Vertical<0,"walk off ledge");
        c.Tick(.05f,Vector2.right,false,false,false);
        c.Tick(1/60f,Vector2.right,true,true,false);
        Check(c.Ground<0 && c.Vertical>9,"late jump grace");

        c.Begin();
        bool jumped=false;
        for(int i=0;i<240 && c.Checkpoint==0;i++)
        {
            bool press=!jumped && c.Position.y-CliffRun.Center(0).y>7.4f;
            jumped|=press;
            c.Tick(1/60f,Vector2.up,press,jumped,false);
        }
        Check(c.Checkpoint==1 && c.Falls==0,"first landing");
        for(int i=0;i<240 && c.Falls==0;i++) c.Tick(1/60f,Vector2.right,false,false,false);
        var respawn=CliffRun.Center(1)-Vector2.up;
        Check(c.Falls==1 && c.Checkpoint==1 && c.Ground==1 && c.TakeSound()==3 &&
            c.Lives==3 && Vector2.Distance(c.Position,respawn)<.1f,"checkpoint recovery");
    }

    static CliffRun Traverse(int hz,bool counter)
    {
        var c=new CliffRun();
        c.Begin();
        Check(c.Active && c.TakeSound()==5 && c.TakeSound()==0,"start cue");
        bool climbed=false,glided=false,lift=false,warning=false;
        int jumps=0,bursts=0,visited=0;
        float dt=1f/hz;
        var previous=c.Position;
        for(int frame=0;frame<hz*55 && !c.Ended;frame++)
        {
            var island=CliffRun.Center(c.Checkpoint);
            var target=CliffRun.Center(c.Combat?c.Checkpoint:c.Next);
            var travel=(c.Position-previous)/dt;
            var offset=target-c.Position-travel*(c.Ground>=0?.09f:.21f);
            var keys=new Vector2(Key(offset.x),Key(offset.y));
            var along=Vector2.Dot(c.Position-island,(target-island).normalized);
            bool jump=c.Ground==c.Checkpoint && !c.Combat && c.Next!=c.Checkpoint &&
                along>CliffRun.Isles[c.Checkpoint].z-1.6f;
            bool hold=jump || c.Ground<0;
            bool burst=counter && c.Combat && c.Lock<=0 && Vector2.Distance(c.Position,island)<3;
            if(jump) ++jumps;
            if(burst) ++bursts;
            previous=c.Position;
            c.Tick(dt,keys,jump,hold,burst);
            if(c.Checkpoint!=visited)
            {
                Check(c.Checkpoint==visited+1,"skipped an island");
                visited=c.Checkpoint;
            }
            climbed|=c.Climbing;
            glided|=c.Gliding;
            lift|=c.Boost>0 && c.Vertical>0;
            warning|=c.Telegraph>=0;
        }
        Console.WriteLine($"{hz} Hz | island {c.Checkpoint} | {c.Age:F2}s | jumps {jumps} | falls {c.Falls} | E {bursts} | HP {c.Lives} | defeated {c.Defeats}");
        if(!counter)
        {
            Check(warning && c.Ended && !c.Won && c.Lives==0 && c.Checkpoint==2,"unanswered attack");
            return c;
        }
        Check(c.Won && c.Ended && visited==CliffRun.Isles.Length-1,"summit");
        Check(climbed && glided && lift && c.Falls==0,"traversal skills");
        Check(c.Defeats==2 && bursts==3 && c.Lives==3 && c.TakeSound()==4,"duels");
        float finish=c.FinishTime;
        var place=c.Foot;
        c.Tick(.1f,Vector2.right,true,true,true);
        Check(finish==c.FinishTime && place==c.Foot,"movement after win");
        return c;
    }

    public static void Run()
    {
        Controls();
        foreach(int hz in new[]{10,24,30,60,120,144}) Traverse(hz,true);
        var c=Traverse(60,false);
        c.Begin();
        Check(c.Lives==3 && !c.Ended && c.Checkpoint==0 && c.Falls==0 && c.GuardHP==0,"retry");
        var start=c.Foot;
        c.Tick(0,Vector2.right,true,true,true);
        Check(c.Age==0 && c.Foot==start && c.Lock==0,"pause");
        for(int i=0;i<180 && c.Falls==0;i++) c.Tick(1f/60,Vector2.left,false,false,false);
        Check(c.Falls==1 && c.Ground==0 && (c.Foot-start).magnitude<.1f && c.Lives==3,"fall recovery");
        c.Exit();
        float age=c.Age;
        c.Tick(.1f,Vector2.up,true,true,true);
        Check(!c.Active && c.Age==age,"exit");
        Console.WriteLine("PASS. Seven islands, ledges, gliding, updraft, combat, defeat, retry and fall recovery.");
    }
}
