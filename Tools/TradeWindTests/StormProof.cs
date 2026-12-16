using System;
using System.Collections;
using System.IO;
using UnityEngine;
using ShaderLabCourse.Showcase.TradeWind;
using static UnityEngine.Mathf;

namespace ShaderLabCourse.Showcase
{
    // Snapshot the real URP plates without capturing the desktop. Only the QA build includes this driver.
    public sealed partial class TidalEye
    {
        Texture2D export;
        RenderTexture reviewPlate;
        string folder;
        void Snap(string name)
        {
            var t=journey.Trail;
            RenderAt(t.Active?t.Age:voyage.Clock,16/9f);
            // Prime newly encountered glyphs before using the dynamic font UVs this frame.
            cmd.Clear();
            FilmCanvas.Begin(cmd);
            panel.Draw(voyage,paused,chart,hideHud,journey,score);
            FilmCanvas.Flush();
            var previous=RenderTexture.active;
            cmd.Clear();
            cmd.SetRenderTarget(reviewPlate);
            cmd.ClearRenderTarget(false,true,Color.black);
            cmd.DrawMesh(quad,Matrix4x4.identity,canvas.sharedMaterial,0,0,uniforms);
            FilmCanvas.Begin(cmd);
            panel.Draw(voyage,paused,chart,hideHud,journey,score);
            FilmCanvas.Flush();
            Graphics.ExecuteCommandBuffer(cmd);
            RenderTexture.active=reviewPlate;
            export.ReadPixels(new Rect(0,0,1920,1080),0,0,false);
            RenderTexture.active=previous;
            File.WriteAllBytes(Path.Combine(folder,name+".jpg"),export.EncodeToJPG(96));
            Debug.Log("SNAP "+name+" "+t.Foot+" ground "+t.Ground+" "+voyage.Rescue.Phase);
        }
        IEnumerator Start()
        {
            Application.runInBackground=true;
            if(!Application.isPlaying)yield break;
            Screen.SetResolution(1920,1080,FullScreenMode.Windowed);
            folder=Path.GetFullPath(Path.Combine(Application.dataPath,"../../Shots"));
            Directory.CreateDirectory(folder);
            for(int i=0;i<12;i++)yield return null;
            export=new Texture2D(1920,1080,TextureFormat.RGBA32,false);
            reviewPlate=new RenderTexture(1920,1080,0,RenderTextureFormat.ARGB32);
            reviewPlate.Create();
            voyage=new Voyage(false);
            journey=new TideJourney(false);
            voyage.Advance(2,0,0,false);
            Snap("Port");
            var c=journey.Trail;
            c.Begin();
            Snap("Isles");
            c.ViewYaw=161;c.Pitch=8;c.Distance=7;
            Snap("Courier");c.ResetView();
            int Key(float d)=>d>.75f?1:d<-.75f?-1:0;
            var prev=c.Position;
            bool climbed=false,glide=false,guard=false,spell=false;
            for(int i=0;i<1800 && !c.Ended;i++)
            {
                var center=CliffRun.Center(c.Checkpoint);
                var next=CliffRun.Center(c.Combat?c.Checkpoint:c.Next);
                var rel=next-c.Position-(c.Position-prev)*60*(c.Ground>=0?.09f:.21f);
                bool jump=c.Ground==c.Checkpoint && !c.Combat && c.Next!=c.Checkpoint &&
                    Vector2.Dot(c.Position-center,(next-center).normalized)>CliffRun.Isles[c.Checkpoint].z-1.6f;
                bool pulse=c.Combat && c.Lock<=0 && Vector2.Distance(c.Position,center)<3;
                prev=c.Position;
                c.Tick(1f/60,new Vector2(Key(rel.x),Key(rel.y)),jump,jump || c.Ground<0,pulse);
                if(i==41)Snap("Run");
                if(!climbed && c.Climbing && c.Foot.y>11){Snap("Climb");climbed=true;}
                if(!guard && c.Combat && c.Checkpoint==2 && c.Pulse>1){Snap("Encounter");guard=true;}
                if(!spell && c.Pulse>.11f && c.Pulse<.14f){Snap("Pulse");spell=true;}
                if(!glide && c.Gliding && c.Position.y>149 && c.Position.y<155)
                {Snap("Updraft");glide=true;}
                if(glide && c.Gliding && c.Position.y>155 && c.Position.y<155.21f)Snap("Glide");
                if(i%200==0)yield return null;
            }
            Snap("Crown");
            c.Exit();
            voyage.Weather.Cycle();
            voyage.Advance(4,1,0,false);
            Snap("Sun");
            voyage.Weather.Cycle();
            voyage.Advance(4,0,0,false);
            Snap("Fog");
            voyage.Weather.Cycle();
            voyage.Weather.Cycle();
            voyage.Advance(4,0,0,false);Snap("Storm");
            for(int j=0;j<640 && voyage.Weather.Flash<.92f;j++)voyage.Advance(1/60f,0,0,false);
            Snap("Lightning");
            yield return null;
            voyage=new Voyage(false);
            SetView(1);elevation=22;distance=44;
            voyage.AnswerCall();
            var r=voyage.Rescue;
            r.Ping(voyage.Position);
            int lastWheel=0,lastTrim=0;bool attack=false,arrival=false,swirl=false;
            for(int i=0;i<3000 && !r.Ended;i++)
            {
                bool docked=r.Phase==RescueStep.Guard;
                int trim=docked?0:1,wheel=0;
                if(r.Phase==RescueStep.Home)
                {
                    var to=r.Goal-voyage.Position;
                    float d=DeltaAngle(voyage.Heading*Rad2Deg,Atan2(to.y,to.x)*Rad2Deg)-voyage.Rudder*Abs(voyage.Rudder)*6;
                    if(Abs(d)>2) wheel=d>0?1:-1;
                }
                if(r.Windup>.3f && r.Cool<=0)r.Ping(voyage.Position);
                if(!docked)voyage.Nudge(trim==lastTrim?0:trim,wheel==lastWheel?0:wheel);
                voyage.Advance(1/60f,trim,wheel,false);lastTrim=trim;lastWheel=wheel;
                if(i==258)Snap("Echo");
                if(!swirl && r.Phase==RescueStep.Home && r.Age>2.48f){Snap("Eddies");swirl=true;}
                if(!attack && r.Windup>.22f){Snap("Hunter");attack=true;}
                if(!arrival && docked && r.Windup>.24f){Snap("Guard");arrival=true;}
                if(i%250==0)yield return null;
            }
            voyage.Advance(2.03f,0,0,false);
            Snap("Whale");
            Debug.Log("STORM RESULT summit="+c.Won+" rescue="+r.Won+" deflect="+r.Deflected);
            Application.Quit(c.Won && r.Won?0:1);
        }
    }
}
