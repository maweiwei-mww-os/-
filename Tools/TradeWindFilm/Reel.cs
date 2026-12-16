using System;
using System.IO;
using System.Collections;
using UnityEngine;
using static UnityEngine.Mathf;
using ShaderLabCourse.Showcase.TradeWind;
using GUI=FilmCanvas;

// This driver is compiled only in the detached film player. The shipping game uses UnityEngine.Input.
internal static class ReelInput
{
    internal static float Clock;
    internal static int down=-1,held=-1,up=-1;
    internal static KeyCode tap;
    internal static Vector3 mousePosition=new Vector3(-500,-500,0);
    internal static Vector2 mouseScrollDelta;
    public static bool GetKey(KeyCode key)=>tap==key;
    public static bool GetKeyDown(KeyCode key)=>tap==key;
    public static bool GetMouseButton(int id)=>id==held;
    public static bool GetMouseButtonDown(int id)=>id==down;
    public static bool GetMouseButtonUp(int id)=>id==up;
    public static void Begin()
    {
        up=held;
        down=held=-1;
        tap=KeyCode.None;
        mouseScrollDelta=Vector2.zero;
    }
    public static void Press(int id)
    {
        if(up!=id) down=id;
        held=id;
        up=-1;
    }
    public static void Aim(Vector2 pt)
    {
        float s=TideOverlay.Scale;
        mousePosition=new Vector3(pt.x*s,Screen.height-pt.y*s,0);
    }
}

namespace ShaderLabCourse.Showcase
{
    public sealed partial class TidalEye
    {
        const int fps=30, duration=128*fps;
        int frame=-12,first,count=duration;
        float sec, cursorAlpha;
        bool running,check,includeFrame;
        readonly FilmEpilogue outro=new FilmEpilogue();
        Vector2 touch=new Vector2(1310,658),from;
        string root;
        Texture2D pixels;
        RenderTexture plate;
        Stream feed;
        System.Diagnostics.Process encoder;
        static readonly float[] turns0={28.7f,30.2f,31.8f};
        static readonly float[] turns1={51.1f,52.6f,54.1f,55.6f,57.2f};
        static readonly float[] turns2={74.5f,75.6f,76.7f,77.8f,78.9f,80f,81.1f,82.2f,83.3f,84.4f,85.5f,86.6f,87.7f,88.8f,89.9f};
        static string Option(string key,string fallback)
        {
            var a=Environment.GetCommandLineArgs();
            int i=Array.IndexOf(a,key);
            return i>=0 && i+1<a.Length?a[i+1]:fallback;
        }
        static float Ease(float a,float b,float t)=>SmoothStep(0,1,InverseLerp(a,b,t));
        bool At(float time)=>frame==RoundToInt(time*fps);

        void Start()
        {
            if(!Application.isPlaying) return;
            Application.runInBackground=true;
            QualitySettings.vSyncCount=0;
            Application.targetFrameRate=-1;
            Time.captureFramerate=fps;
            skyResolution=1920;
            root=Path.GetFullPath(Path.Combine(Application.dataPath,"../../Shots"));
            Directory.CreateDirectory(root);
            check=Option("-take","preview")=="preview";
            first=int.Parse(Option("-firstFrame","0"));
            count=int.Parse(Option("-frameCount",duration.ToString()));
            Screen.SetResolution(1920,1080,FullScreenMode.Windowed);
            running=true;
            StartCoroutine(PrintFrames());
        }

        // The moving point is in the very same 900-unit coordinate system as the game controls.
        bool Move(float start,float stop,Vector2 target)
        {
            if(frame<RoundToInt(start*fps)||frame>RoundToInt(stop*fps))return false;
            if(At(start)) from=touch;
            float progress=Ease(start,stop,sec);
            touch=Vector2.Lerp(from,target,progress)-Vector2.up*(Sin(PI*progress)*26);
            cursorAlpha=Max(cursorAlpha,Ease(start,start+.24f,sec));
            return true;
        }
        void Button(float when,TideAction key,bool sea=false)
        {
            var r=TideOverlay.Area(key,Screen.width/TideOverlay.Scale,Screen.height/TideOverlay.Scale,sea);
            var target=r.center;
            if(key!=TideAction.Next)target.y-=8;
            Move(when-.83f,when-.15f,target);
            if(At(when)) ReelInput.Press(0);
        }
        void Turn(float when)
        {
            var b=journey.Board;
            if(b==null || b.Solved || journey.Phase!=TidePhase.Turn || sec<when-.88f || sec>when+.01f) return;
            int cell=b.Hint();
            if(cell<0) return;
            Move(when-.78f,when-.14f,journey.Stage.ScreenPoint(cell));
            if(At(when)) ReelInput.Press(b.HintTurn(cell)<0?1:0);
        }
        void Block()
        {
            ReelInput.Begin();
            if(sec<18.4f)
            {
                hideHud=sec<6.95f;
                if(sec<5.66f)
                {
                    float f=sec/5.66f;
                    orbit=82-32*f;elevation=32-22*f;distance=105-55*f;
                }
                else if(sec<13.53f)
                {
                    float f=Ease(5.66f,14.0f,sec);
                    orbit=31+17*f;elevation=2.6f+4*f;distance=28.8f+10*f;
                }
                else
                {
                    float f=Ease(13.53f,18.3f,sec);
                    orbit=-6*f;elevation=16+28*f;distance=37+11*f;
                }
                Button(8.5f,TideAction.Map,true);
                if(sec>=9.2f && sec<11.16f) Move(9.2f,10.45f,new Vector2(317,317));
                Button(12,TideAction.Map,true);
                Button(13.53f,TideAction.Camera,true);
                if(At(15.3f)) ReelInput.tap=KeyCode.Space;
                if(At(18.1f) && !journey.Active) ReelInput.tap=KeyCode.Return;
                if(sec>13.85f)cursorAlpha=1-Ease(13.85f,14.4f,sec);
            }
            else if(sec<104)
            {
                if(journey.Phase==TidePhase.Turn)
                {
                    if(journey.Chapter==0)
                    {
                        Button(23.8f,TideAction.Hint);
                        var tile=journey.Stage.ScreenPoint(6);
                        Move(24.04f,24.8f,tile);
                        if(sec>=24.9f && sec<26.7f)
                        {
                            ReelInput.Press(0);
                            touch=tile+Vector2.right*(-84*Ease(25.08f,25.52f,sec)+178*Ease(25.78f,26.34f,sec));
                        }
                        Button(27.7f,TideAction.Undo);
                        foreach(var t in turns0)Turn(t);
                    }
                    if(journey.Chapter==1)
                    {
                        Button(48.2f,TideAction.Flood);Button(49.55f,TideAction.Ebb);
                        foreach(var t in turns1)Turn(t);
                    }
                    if(journey.Chapter==2) foreach(var t in turns2)Turn(t);
                }
                else if(journey.Phase==TidePhase.Clear)
                {
                    Button(journey.Chapter==0?42:journey.Chapter==1?68:103.3f,TideAction.Next);
                }
                else
                {
                    cursorAlpha=Max(0,cursorAlpha-1f/8);
                    if(cursorAlpha<=0)touch=new Vector2(1270,700);
                }
            }
            ReelInput.Aim(touch);
        }
        void LateUpdate()
        {
            if(!running) return;
            sec=Max(0,frame/(float)fps);
            ReelInput.Clock=sec+5;
            includeFrame=frame>=first && frame<first+count && (!check || frame%30==0 || At(25.5f) || At(26.5f) || At(23.9f) || At(48.3f) || At(31.9f) || At(74.6f) || At(121.6f));
            if(frame<0) return;
            if(frame==0) Debug.Log("TIDE BEGIN "+Screen.width+"x"+Screen.height+" "+SystemInfo.graphicsDeviceName+" "+QualitySettings.activeColorSpace+" "+UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline);
            var old=journey.Phase;
            if(sec<104)
            {
                Block();
                AdvanceGame();
            }
            else
            {
                cursorAlpha=0;
                ReelInput.Begin();
                journey.Update(1f/fps,view.aspect,TideAction.None);
                outro.Frame(sec-104,1f/fps,voyage,out orbit,out elevation,out distance,out dusk,out night,out bool hud);
                hideHud=!hud;
                RenderAt(voyage.Clock,view.aspect);
            }
            if(old!=journey.Phase || frame%120==0 || ReelInput.down>=0 || ReelInput.up>=0)
                Debug.Log($"TIDE {frame} {sec:0.00} phase {journey.Phase} room {journey.Chapter} steps {journey.Board?.Moves} wet {journey.Board?.WetCount} stars {voyage.Count} map {chart} helm {journey.Helm.Open}");
        }
        void FilmOverlay()
        {
            if(!running || frame<0 || !includeFrame) return;
            panel.Draw(voyage,paused,chart,hideHud,journey,score);
            panel.Frontispiece(sec,touch,cursorAlpha,journey);
        }

        void OpenStream()
        {
            var start=new System.Diagnostics.ProcessStartInfo {
                FileName=Option("-encoder","ffmpeg"),
                WorkingDirectory=root,
                Arguments="-hide_banner -loglevel error -y -f rawvideo -pix_fmt rgba -s "+Screen.width+"x"+Screen.height+
                    " -framerate 30 -i pipe:0 -vf vflip,scale=1920:1080:flags=lanczos:out_color_matrix=bt709,format=yuv420p"+
                    " -an -c:v libx264 -preset veryfast -crf 13 -threads 6 -color_primaries bt709 -color_trc bt709 -colorspace bt709 "+
                    " -g 60 -movflags +faststart Reel"+first+".mp4",
                CreateNoWindow=true,WindowStyle=System.Diagnostics.ProcessWindowStyle.Hidden,
                UseShellExecute=false,RedirectStandardInput=true
            };
            encoder=System.Diagnostics.Process.Start(start);
            feed=encoder.StandardInput.BaseStream;
        }

        IEnumerator PrintFrames()
        {
            var eof=new WaitForEndOfFrame();
            byte[] buffer=null;
            int result=0;
            for(;frame<Min(duration,first+count);)
            {
                yield return eof;
                if(includeFrame && frame>=0)
                {
                    try
                    {
                        if(!pixels)
                        {
                            pixels=new Texture2D(Screen.width,Screen.height,TextureFormat.RGBA32,false);
                            if(!check) { OpenStream();buffer=new byte[Screen.width*Screen.height*4]; }
                        }
                        if(!plate)
                        {
                            plate=new RenderTexture(Screen.width,Screen.height,0,RenderTextureFormat.ARGB32);
                            plate.Create();
                            Debug.Log("PRINT "+canvas.sharedMaterial.shader.name+" "+sky.shader.name);
                        }
                        var before=RenderTexture.active;
                        cmd.Clear();
                        cmd.SetRenderTarget(plate);
                        cmd.ClearRenderTarget(false,true,Color.black);
                        cmd.DrawMesh(quad,Matrix4x4.identity,canvas.sharedMaterial,0,0,uniforms);
                        FilmCanvas.Begin(cmd);
                        FilmOverlay();
                        FilmCanvas.Flush();
                        Graphics.ExecuteCommandBuffer(cmd);
                        RenderTexture.active=plate;
                        pixels.ReadPixels(new Rect(0,0,Screen.width,Screen.height),0,0,false);
                        RenderTexture.active=before;
                        if(check) File.WriteAllBytes(Path.Combine(root,frame.ToString("0000")+".jpg"),pixels.EncodeToJPG(96));
                        else
                        {
                            pixels.GetRawTextureData<byte>().CopyTo(buffer);
                            feed.Write(buffer,0,buffer.Length);
                        }
                    }
                    catch(Exception e) { Debug.LogException(e);result=2;break; }
                }
                ++frame;
            }
            running=false;
            if(feed!=null)
            {
                feed.Close();
                encoder.WaitForExit();
                result=Max(result,encoder.ExitCode);
            }
            Debug.Log("TIDE END frames="+frame+" result="+result+" rooms="+journey.Log.Cleared+" stars="+voyage.Count);
            Application.Quit(result);
        }
    }
}

namespace ShaderLabCourse.Showcase.TradeWind
{
    internal sealed partial class SailingPanel
    {
        public void Frontispiece(float t,Vector2 point,float a,TideJourney game)
        {
            if(type==null) Prepare();
            scale=TideOverlay.Scale;
            width=Screen.width/scale;height=Screen.height/scale;
            now=t;
            alpha=1;
            var previous=GUI.color;
            float cx=width/2;
            wash=Ink;
            if(t<5.7f)
            {
                alpha=SmoothStep(0,1,(t-.42f)/1.07f)*(1-SmoothStep(0,1,(t-4.46f)/1.13f));
                float x=width*.215f,y=height*.41f;
                Shadow(0,0,1004,1870,.96f);Shadow(0,height,965,-1679,.91f);
                Portrait(x,y-93,169+4*t,0);
                Text(x,y+52,"追  风  号",82,Cream,title);
                Rule(x,y+122,338);
                Text(x,y+172,"T R A D E     W I N D",23,Gold,number);
            }
            if(t>=124)
            {
                alpha=SmoothStep(0,1,(t-124.05f)/1.04f);
                Shadow(cx,0,-1100,1330,.95f);Shadow(cx,0,1100,1330,.95f);
                float y=height*.341f+12*(1-alpha);
                Text(cx,y-80,"T R A D E    W I N D",24,Gold,number);
                Text(cx,y,"潮 汐 之 门",77,Cream,title);
                Rule(cx,y+74,372);
            }
            if(a>0 && game.Curtain<.12f)
            {
                alpha=a;
                float x=point.x,y=point.y;
                Symbol(x,y,12,39,Ink,10);
                Symbol(x,y,12,27,Cream,10);
                Symbol(x,y,13,10,Gold);
                Stamp(x,y,49,49,1536,1280,512,512,Gold,t*96);
            }
            alpha=1;
            float blind=Max(1-SmoothStep(0,1,t/.73f),SmoothStep(0,1,(t-127.05f)/.87f));
            if(blind>0)
            {
                GUI.color=new Color(.006f,.018f,.046f,blind);
                GUI.DrawTexture(new Rect(0,0,Screen.width,Screen.height),Texture2D.whiteTexture);
            }
            GUI.color=previous;
        }
    }
}
