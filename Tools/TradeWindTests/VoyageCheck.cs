using System;
using System.Collections;
using System.IO;
using System.Reflection;
using UnityEngine;
using UnityEngine.Rendering;
using ShaderLabCourse.Showcase;
using ShaderLabCourse.Showcase.TradeWind;

// Opt-in player check. A transient session can solve chapters without touching player saves.
public sealed class VoyageCheck : MonoBehaviour
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Check()
    {
        if(Array.IndexOf(Environment.GetCommandLineArgs(),"-voyage-check")<0)return;
        FindObjectOfType<TidalEye>().gameObject.AddComponent<VoyageCheck>();
    }
    static void Expect(bool ok,string state)
    {
        if(ok)return;
        Debug.LogError("VOYAGE CHECK FAILED "+state);
        Application.Quit(2);
        throw new InvalidOperationException(state);
    }
    string destination;
    // A hidden player can have no readable swap chain. In that case take the
    // actual composited shader output before the OS window and IMGUI layers.
    static bool HasImage(Texture2D texture)
    {
        if(!texture)return false;
        float lo=1,hi=0;
        for(int i=1;i<21;i++)for(int j=1;j<13;j++)
        {
            float value=texture.GetPixel(texture.width*i/21,texture.height*j/13).grayscale;
            lo=Mathf.Min(lo,value);hi=Mathf.Max(hi,value);
        }
        return hi-lo>.05f;
    }
    Texture2D ReadPrint(int w=1600,int h=900)
    {
        var canvas=GetComponent<MeshRenderer>();
        var print=new MaterialPropertyBlock();
        canvas.GetPropertyBlock(print);
        print.SetFloat("_Postcard",1);
        var target=RenderTexture.GetTemporary(w,h,0,RenderTextureFormat.ARGB32);
        var before=RenderTexture.active;
        var pixels=new Texture2D(w,h,TextureFormat.RGBA32,false);
        try
        {
            using(var buffer=new CommandBuffer())
            {
                buffer.SetRenderTarget(target);buffer.ClearRenderTarget(false,true,Color.black);
                buffer.DrawMesh(GetComponent<MeshFilter>().sharedMesh,Matrix4x4.identity,canvas.sharedMaterial,0,0,print);
                Graphics.ExecuteCommandBuffer(buffer);
            }
            RenderTexture.active=target;
            pixels.ReadPixels(new Rect(0,0,w,h),0,0,false);
            pixels.Apply();
        }
        finally {RenderTexture.active=before;RenderTexture.ReleaseTemporary(target);}
        return pixels;
    }
    IEnumerator Shot(string tag,int frames=4)
    {
        for(int i=0;i<frames;i++)yield return null;
        yield return new WaitForEndOfFrame();
        var pixels=ScreenCapture.CaptureScreenshotAsTexture();
        if(!HasImage(pixels))
        {
            Destroy(pixels);
            pixels=ReadPrint();
            Debug.Log("Offscreen render "+tag);
        }
        Expect(HasImage(pixels),tag+" readback");
        File.WriteAllBytes(Path.Combine(destination,tag+".jpg"),pixels.EncodeToJPG(94));
        Destroy(pixels);
        Debug.Log("VOYAGE FRAME "+tag);
    }
    // Optional gait review. The orbit changes only for rendering, keeping the
    // forward input, step timing and slope identical across camera angles.
    IEnumerator StrideCheck(SunRun sun)
    {
        var dir=Path.GetFullPath(Path.Combine(Application.dataPath,"../../Shots/Stride"));
        Directory.CreateDirectory(dir);
        sun.Z=14;
        sun.ToggleBoard();
        sun.Advance(.65f,0,0,false,false,false,false);
        bool reversed=false,checkedVisor=false,spun=false;
        for(int i=0;i<456;i++)
        {
            sun.Orbit=0;
            float forward=i>=6 && i<184 || i>=207 && i<239?1:i>=239 && i<280?-1:0;
            sun.Advance(1f/30,forward,0,false,false,i>=115 && i<184 || i>=207 && i<280,false);
            reversed|=sun.Motion.Pivot>.8f;
            checkedVisor|=sun.Motion.Glove>.9f;
            spun|=sun.Motion.Flash>.9f;
            sun.Orbit=i<62?0:Mathf.Lerp(0,81,Mathf.SmoothStep(0,1,(i-62)/30f));
            if(i>252)sun.Orbit=Mathf.Lerp(81,-18,Mathf.SmoothStep(0,1,(i-252)/59f));
            yield return null;
            yield return new WaitForEndOfFrame();
            var frame=ReadPrint(960,540);
            File.WriteAllBytes(Path.Combine(dir,i.ToString("D3")+".jpg"),frame.EncodeToJPG(95));
            Destroy(frame);
        }
        Expect(reversed && checkedVisor && spun,"pivot and idle gesture");
        Debug.Log("STRIDE CHECK PASSED");
        Application.Quit(0);
    }
    IEnumerator Start()
    {
        Application.runInBackground=true;
        Time.captureFramerate=30;
        destination=Path.GetFullPath(Path.Combine(Application.dataPath,"../Preview"));
        Directory.CreateDirectory(destination);
        int failures=0;
        Application.logMessageReceived+=(msg,trace,type)=>{
            if(type==LogType.Error || type==LogType.Exception || type==LogType.Assert)failures++;
        };
        var scene=GetComponent<TidalEye>();
        var sessionField=typeof(TidalEye).GetField("session",BindingFlags.Instance|BindingFlags.NonPublic);
        ((SailingSession)sessionField.GetValue(scene)).Dispose();
        var state=new SailingSession(scene.transform,true,false);
        sessionField.SetValue(scene,state);
        scene.PreviewRun=true;
        var sun=scene.Run;
        if(Array.IndexOf(Environment.GetCommandLineArgs(),"-stride-check")>=0)
        {
            yield return StrideCheck(sun);
            yield break;
        }
        Expect(scene.OnLand && !sun.Started,"ready on dry land");
        float landTime=sun.Time,seaTime=state.Clock;
        var savedLight=scene.lighting;
        var savedWeather=scene.weather;
        scene.ToggleSong();
        Expect(scene.WatchingSong && scene.lighting==TidalEye.LightSetting.Night,"song starts in moonlight");
        var flags=BindingFlags.Instance|BindingFlags.NonPublic;
        var song=(NightPassage)typeof(TidalEye).GetField("song",flags).GetValue(scene);
        var camera=(GalleryFlight)typeof(TidalEye).GetField("flight",flags).GetValue(scene);
        var time=typeof(TidalEye).GetField("clock",flags);
        time.SetValue(scene,7.33f);
        yield return Shot("Song-Arc",5);
        Expect(!song.Ping(camera,new Vector2(.5f,.96f),16f/9,7.5f),"skip the sky");
        Expect(song.Ping(camera,new Vector2(.5f,.12f),16f/9,7.5f),"touch the sea");
        song.ChangeLens(camera);
        yield return Shot("Song-Near",3);
        song.ChangeLens(camera);
        time.SetValue(scene,11.67f);
        yield return Shot("Song-Impact",4);
        scene.ToggleSong();
        Expect(!scene.WatchingSong && scene.OnLand && sun.Time==landTime && state.Clock==seaTime &&
            scene.lighting==savedLight && scene.weather==savedWeather,"song restores landscape");
        scene.ToggleCloudView();
        yield return Shot("Clouds-Harbour",7);
        Expect(scene.WatchingClouds && scene.CloudsReady,"volumetric cloud resources");
        scene.NextCloudView();
        yield return Shot("Clouds-Inside",4);
        scene.NextCloudView();
        yield return Shot("Clouds-Above",4);
        scene.ToggleCloudView();
        Expect(!scene.WatchingClouds && scene.OnLand && sun.Time==landTime && state.Clock==seaTime &&
            scene.lighting==savedLight && scene.weather==savedWeather,"cloud view restores landscape");
        sun.Advance(.5f,0,0,false,false,false,false);
        yield return Shot("19-Dawn");
        scene.SetPortrait(true);
        yield return Shot("28-Rider",2);
        scene.SetPortrait(true,138,2.36f);
        yield return Shot("29-Regalia",2);
        scene.SetPortrait(false);
        sun.ToggleBoard();
        for(int i=0;i<100 && sun.Z<3.48f;i++)sun.Advance(1f/30,1,0,false,false,false,false);
        Expect(sun.OnFoot && sun.SelectedBloom(0),"reach first bell lily on foot");
        yield return Shot("33-Walk",2);
        sun.Advance(.24f,0,0,false,false,false,false);
        sun.Advance(.43f,0,0,false,false,false,true);
        Expect(sun.Charged && sun.BloomOpen(0)>.92f,"unfold the bell lily");
        yield return Shot("34-Chime",2);
        sun.Advance(.42f,1,0,true,true,false,false);
        Expect(sun.GaleReady && sun.Wing>.8f,"launch from the forest floor");
        yield return Shot("35-Launch",2);
        sun.Advance(.27f,1,0,false,true,false,false,true);
        Expect(sun.Gale>.85f,"dash through the wind");
        yield return Shot("36-Gale",2);
        for(int i=0;i<60 && sun.WindLinks==0;i++)sun.Advance(1f/30,1,0,false,true,false,false);
        sun.Advance(.33f,1,0,false,true,false,false);
        Expect(sun.WindLinks==1 && sun.GaleReady,"golden swift updraft");
        yield return Shot("37-Flock",2);
        sun.ToggleBoard();
        for(int i=0;i<150 && !sun.OnFoot;i++)sun.Advance(1f/30,1,0,false,false,false,false);
        Expect(sun.OnFoot && sun.Drops==0,"dismount on landing");
        sun.Advance(.53f,0,0,false,false,false,false);
        yield return Shot("38-Return",2);
        sun.Reset();
        sun.Advance(.5f,0,0,false,false,false,false);
        for(int i=0;i<50;i++)
            sun.Advance(1f/30,1,i>=26 && i<40?-1:0,false,false,false,false);
        yield return Shot("30-Brushing",2);
        sun.Advance(1f/30,1,0,true,false,false,false);
        for(int i=0;i<85 && sun.Air;i++)
            sun.Advance(1f/30,1,i<18?1:0,false,false,false,false);
        Expect(sun.Thump>.3f,"landing impulse");
        sun.Advance(.117f,1,0,false,false,false,false);
        yield return Shot("31-Splash",2);
        sun.Reset();
        sun.Advance(.5f,0,0,false,false,false,false);
        int frame=0;
        for(int i=0;i<30*98 && !sun.Won;i++)
        {
            bool jump=!sun.Air && sun.NextLip<10;
            sun.Advance(1f/30,1,0,jump,true,false,sun.Air && sun.Vy>10 && sun.Roll==0);
            if(frame==0 && sun.Z>106){yield return Shot("20-Rush",2);frame++;}
            if(frame==1 && sun.Impact>.88f && sun.Z<115)
            {
                sun.Advance(.11f,1,0,false,true,false,false);
                yield return Shot("32-Briar",2);
            }
            if(frame==1 && sun.Z>211){yield return Shot("21-Falcon",2);frame++;}
            if(frame==2 && sun.Z>338){yield return Shot("22-Leap",2);frame++;}
            if(frame==3 && sun.Z>847){yield return Shot("23-SkyFort",2);frame++;}
            if(frame==4 && sun.Z>1423){yield return Shot("24-Corona",2);frame++;}
            if(frame==5 && sun.Z>1930){yield return Shot("25-SunGate",2);frame++;}
        }
        Expect(frame==6 && sun.Won && sun.Tricks>0 && sun.Drops==0,"canyon finish");
        sun.Advance(2.5f,0,0,false,false,false,false);
        yield return Shot("26-Finish",2);
        scene.ChangeCoast();
        Expect(!scene.OnLand && !state.journey.Active,"back to bay");
        var v=state.voyage;
        var tides=state.journey;
        int cleared=tides.Log.Cleared;
        scene.weather=TidalEye.WeatherSetting.Clear;
        float aspect=scene.view.aspect;
        void Act(TideAction action)=>state.Step(0,aspect,action);
        void Until(TidePhase phase)
        {
            for(int i=0;i<36 && tides.Phase!=phase;i++)state.Step(1f/30,aspect,TideAction.None);
            Expect(tides.Phase==phase,"transition to "+phase);
        }
        void EnterRoom(int chapter,bool preview,bool natural=false)
        {
            Until(TidePhase.Rise);
            Expect(tides.InRoom && tides.Chapter==chapter && tides.Practice==preview &&
                !state.chart && !state.CanTour,"open chapter "+chapter);
            if(natural)
            {
                for(int i=0;i<48 && tides.Phase==TidePhase.Rise;i++)state.Step(.1f,aspect,TideAction.None);
            }
            else Act(TideAction.Skip);
            Expect(tides.Phase==TidePhase.Turn,"skip rise");
            // Advance the curtain and initial flood without rendering every intermediate frame.
            for(int i=0;i<30;i++)state.Step(1f/30,aspect,TideAction.None);
        }
        void BackToBay()
        {
            Act(TideAction.Back);
            Until(TidePhase.Sea);
            Expect(!tides.InRoom && !state.chart && tides.Log.Cleared==cleared,"return without saving");
        }
        Vector2 start=v.Position;
        state.hideHud=true;
        yield return Shot("00-Arrival",8);
        scene.lighting=TidalEye.LightSetting.Noon;
        yield return Shot("01-Port",78);
        Expect(state.CanTour && v.Position==start && v.Speed==0,"manual start");
        float oldClock=state.Clock;
        scene.ToggleSong();
        yield return Shot("Song-Harbour",3);
        scene.ToggleCloudView();
        Expect(!scene.WatchingSong && scene.WatchingClouds,"change from whale to clouds");
        scene.weather=TidalEye.WeatherSetting.Thunder;
        scene.lighting=TidalEye.LightSetting.Night;
        yield return Shot("Clouds-Squall",64);
        scene.ToggleCloudView();
        Expect(!scene.OnLand && !scene.WatchingClouds && state.Clock==oldClock && v.Position==start &&
            scene.lighting==TidalEye.LightSetting.Noon && scene.weather==TidalEye.WeatherSetting.Clear,"cloud view restores voyage");
        state.reef.Toggle();
        yield return Shot("30-Reef",84);
        Expect(state.reef.Engaged && state.reef.Wet>.99f && v.Position==start,"dive without moving hull");
        state.reef.Aim(new Vector3(.08f,.16f,0),-1);
        state.paused=true;
        float reefTime=state.Clock;
        yield return null;
        Expect(reefTime==state.Clock && state.reef.Wet>.99f,"pause under water");
        state.paused=false;
        state.reef.Toggle();
        yield return Shot("31-Ascent",83);
        Expect(!state.reef.Engaged && state.reef.Wet==0 && v.Position==start,"return to helm");
        // The retired island and standalone rescue actions stay inactive.
        Act(TideAction.Land); Act(TideAction.Rescue);
        Expect(v.Position==start && v.Rescue.Resident && state.CanTour,"single bay");
        scene.weather=TidalEye.WeatherSetting.Thunder;
        yield return Shot("02-Gale",48);
        Expect(v.Weather.Storm>.92f && v.Weather.Rain>.9f && v.Position==start,"storm reaches helm");
        scene.weather=TidalEye.WeatherSetting.Clear;
        scene.lighting=TidalEye.LightSetting.Night;
        yield return Shot("03-Night",79);
        Act(TideAction.Ping);
        yield return Shot("04-Resonance",8);
        Expect(v.Rescue.Wave.w>.5f && !v.Rescue.Located,"expanding wave");
        yield return Shot("05-Answer",28);
        Expect(v.Rescue.Located,"whale heard signal");
        state.hideHud=false;
        Act(TideAction.Map);
        yield return Shot("06-Map",20);
        Expect(state.chart,"open map");
        Act(TideAction.Map);
        v.Nudge(1,0);
        for(int i=0;i<22;i++)v.Advance(.05f,1,0,false);
        yield return Shot("07-Wake",18);
        Expect(v.Position.x>start.x && v.Speed>0,"sail");
        Vector2 mooring=v.Position;
        float savedClock=v.Clock;
        scene.SwitchCamera();
        yield return Shot("08-Flight",30);
        Expect(v.Position==mooring && v.Clock==savedClock,"hold ship in tour");
        scene.SwitchCamera();
        Expect(v.Position==mooring && v.Clock==savedClock,"resume helm");
        var calf=v.Rescue.Calf;
        var rescuePhase=v.Rescue.Phase;
        float age=v.Rescue.Age,speed=v.Speed,canvas=v.Canvas;
        Act(TideAction.Enter);
        EnterRoom(tides.Log.Current,false);
        Act(TideAction.Hint);
        Expect(tides.Hints==1 && (tides.Suggested>=0 || tides.BridgeHint>0),"chapter hint");
        yield return null;
        yield return new WaitForEndOfFrame();
        BackToBay();
        Expect(v.Position==mooring && v.Clock==savedClock && v.Speed==speed && v.Canvas==canvas &&
            v.Rescue.Located && v.Rescue.Calf==calf && v.Rescue.Phase==rescuePhase &&
            v.Rescue.Age==age,"hold helm and calf in chapter");
        // Let the return fade finish before continuing the live route.
        for(int i=0;i<30;i++)state.Step(1f/30,aspect,TideAction.None);
        Expect(state.CanTour && v.Clock>savedClock,"sailing resumes after chapter");
        scene.weather=TidalEye.WeatherSetting.Cycle;
        for(int i=0;i<680 && !v.Rescue.Won;i++)
        {
            if(i%50==0 && v.Rescue.Phase==RescueStep.Home)v.Rescue.Ping(v.Position);
            var diff=v.Rescue.Goal-v.Position;
            float angle=Vector2.SignedAngle(v.Forward,diff);
            v.Advance(.044f,1,Mathf.Clamp(angle/26,-1,1),false);
            if(i==113)yield return Shot("09-Escort",2);
        }
        Expect(v.Rescue.Won,"reach sanctuary by rudder and sail");
        v.Nudge(-1,0);
        v.Advance(1.1f,-1,0,false);
        yield return Shot("10-Haven",16);
        Expect(v.Rescue.Won && state.CanTour,"continuous sailing after reunion");
        Act(TideAction.Map);
        if(tides.Log.Current<2)
        {
            Act(TideAction.Chapter3);
            Expect(!tides.Active,"locked chapter blocked");
            if(!state.chart)Act(TideAction.Map);
        }
        string[] rooms={"11-Sundial","12-Garden","13-Orrery"};
        for(int i=0;i<rooms.Length;i++)
        {
            if(i==0)Act(TideAction.Chapter1);
            else tides.Preview(i);
            EnterRoom(i,i>0);
            yield return Shot(rooms[i]);
            if(i==1)
            {
                bool raised=tides.Board.BridgeRaised(1);
                Act(TideAction.Flood);
                Expect(tides.Board.BridgeRaised(1)!=raised && tides.Board.Moves==1,"garden bridge");
                for(int j=0;j<18;j++)state.Step(1f/30,aspect,TideAction.None);
                Act(TideAction.Undo);
                Expect(tides.Board.BridgeRaised(1)==raised && tides.Board.Moves==0,"undo bridge");
            }
            BackToBay();
            for(int j=0;j<30;j++)state.Step(1f/30,aspect,TideAction.None);
            Expect(state.CanTour && v.Rescue.Won,"return from "+rooms[i]);
        }
        // Start again on the pier. Get to each room by steering, and solve
        // its authored board with normal primitive moves. No chapter actions.
        v.ReturnToPort();
        var route=state.passage;
        route.SailTo(0);
        var changed=typeof(TideJourney).GetMethod("Changed",BindingFlags.Instance|BindingFlags.NonPublic);
        for(int chapter=0;chapter<3;chapter++)
        {
            for(int j=0;j<650 && !tides.Active;j++)
            {
                float angle=Vector2.SignedAngle(v.Forward,route.Gate-v.Position);
                state.Sail(.04f,1,Mathf.Clamp(angle/26,-1,1),false);
            }
            Expect(tides.Active,"reach gate "+chapter+" at "+v.Position);
            EnterRoom(chapter,false,true);
            for(int j=0;j<42 && tides.Phase==TidePhase.Turn;j++)
            {
                var board=tides.Board;
                int bridge=board.HintBridge(),cell=board.Hint();
                Expect(bridge>0?board.ToggleBridge(bridge):cell>=0 && board.Rotate(cell,board.HintTurn(cell)),"rotate tile");
                changed.Invoke(tides,null);
                for(int n=0;n<6;n++)state.Step(.1f,aspect,TideAction.None);
            }
            Expect(tides.Phase==TidePhase.Crossing,"boat crosses room "+chapter);
            for(int j=0;j<360 && tides.Active;j++)state.Step(.1f,aspect,TideAction.None);
            Expect(!tides.Active && tides.Log.Cleared==chapter+1 && route.Destination==chapter+1 && v.Canvas>0,"auto cast off "+chapter);
            Debug.Log("LINKED CHAPTER "+chapter+" cast off at "+v.Position);
        }
        for(int j=0;j<530 && !route.Active;j++)state.Sail(.04f,1,0,false);
        Expect(route.Phase==1 && !tides.Active,"enter current from III at "+v.Position);
        v.ReturnToPort();route.SailTo(tides.Log.Cleared);
        scene.lighting=TidalEye.LightSetting.Night;scene.weather=TidalEye.WeatherSetting.Clear;
        yield return Shot("14-Gate",45);
        for(int i=0;i<300 && !route.Active;i++)state.Sail(.04f,1,0,false);
        Expect(route.Active,"straight out of saved harbour");
        for(int j=0;j<44;j++)state.Sail(.04f,1,0,false);
        yield return Shot("18-Crossing",2);
        bool river=false,arc=false;
        for(int i=0;i<2200 && !route.Released;i++)
        {
            float error=Vector2.SignedAngle(v.Forward,route.Aim(v.Position)-v.Position);
            float rudder=Mathf.Clamp(error/16,-1,1);
            state.Sail(.0333333f,v.Canvas>.77f?0:1,rudder,false);
            if(!river && route.TimeHere>5)
            {
                river=true;
                yield return Shot("15-River",2);
            }
            if(!arc && route.Progress>.55f)
            {
                arc=true;
                yield return Shot("16-GoldThread",2);
            }
            if(i%220==0)Debug.Log("LOOM "+v.Position+" phase "+route.Phase+" light "+route.Thread+" circle "+route.Progress);
        }
        Expect(route.Released && river && arc && route.Complete,"hatch at "+v.Position+" "+route.Progress);
        for(int i=0;i<58;i++)state.Sail(.1f,0,0,false);
        yield return Shot("17-FirstFlight",3);
        for(int i=0;i<42;i++)state.Sail(.1f,0,0,false);
        Expect(!route.InShot && state.CanTour,"end of release");
        Vector2 stop=v.Position;
        for(int i=0;i<45;i++)state.Sail(.04f,1,0,false);
        Expect(Vector2.Distance(v.Position,stop)>2,"manual helm after flight");
        yield return Shot("27-NextDawn",24);
        Expect(scene.OnLand && !sun.Started && sun.Z==0,"IV to V without a button");
        Expect(failures==0,"runtime");
        Debug.Log("VOYAGE CHECK PASSED");
        Application.Quit(0);
    }
}
