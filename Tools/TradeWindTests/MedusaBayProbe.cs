#if UNITY_EDITOR
using UnityEngine;
using UnityEngine.Rendering;
using ShaderLabCourse.Showcase.TradeWind;
using System.IO;
namespace ShaderLabCourse.Showcase
{
    public sealed partial class TidalEye
    {
        public void CheckMusic()
        {
            float volume=AudioListener.volume;
            var holder=new GameObject("Quiet startup check");
            AudioListener.volume=0;
            try
            {
                using(var score=new TideScore(holder.transform))
                using(var whale=new WhaleSong(holder.transform))
                {
                    var idle=holder.GetComponentsInChildren<AudioSource>();
                    if(idle.Length!=2 || score.Playing)throw new System.Exception("Unexpected score on startup");
                    foreach(var source in idle)
                        if(source.isPlaying || source.loop || source.playOnAwake)
                            throw new System.Exception("Automatic audio playback");
                    score.ToggleMusic();
                    int stems=0;
                    foreach(var source in holder.GetComponentsInChildren<AudioSource>())
                    {
                        if(source.loop || source.playOnAwake)throw new System.Exception("Looping track");
                        if(source.clip)stems++;
                    }
                    if(stems!=3 || !score.Playing)throw new System.Exception("Music was not scheduled");
                    score.ToggleMusic();
                    if(score.Playing || score.Muted)throw new System.Exception("Music stop affected other audio");
                    var voyage=new Voyage(false);
                    score.Mix(null,voyage,false,.02f,TideAction.Sound);
                    score.Mix(null,voyage,false,.02f,TideAction.Sound);
                    if(score.Playing || score.Muted)throw new System.Exception("Unmute restarted music");
                    if(!whale.Toggle(0))throw new System.Exception("Whale music could not start");
                    whale.Tick(21,.1f,false);
                    if(!whale.Toggle(22))throw new System.Exception("Whale music still armed past end");
                    Debug.Log("QuietAudio passed: silent startup, 3 non-looping stems, stop, unmute, whale expiry.");
                }
            }
            finally{Object.DestroyImmediate(holder);AudioListener.volume=volume;}
        }

        public void PreviewBells(string dest,bool movie,bool portViews=false,bool profile=false)
        {
            session?.Dispose();
            session=new SailingSession(transform,false,false);
            atmosphere=new GallerySky();
            reef?.Dispose();reef=null;
            int w=profile?1440:portViews?1920:movie?1600:1440,h=w*9/16;
            var camera=new RenderTexture(w,h,0,RenderTextureFormat.ARGB32,RenderTextureReadWrite.Linear);
            var image=new Texture2D(w,h,TextureFormat.RGB24,false,true);
            skyResolution=w;
            var boat=session.voyage;
            session.hideHud=true;
            var lens=session.reef;
            lighting=LightSetting.Noon;boat.Weather.Select(1);lens.MorningStart=true;
            void Render(bool probe=false,bool tour=false)
            {
                Draw(boat.Clock,16f/9,1f/30,true,tour);
                var before=RenderTexture.active;
                uniforms.SetFloat("_Postcard",1);
                cmd.Clear();cmd.SetRenderTarget(camera);
                cmd.DrawMesh(quad,Matrix4x4.identity,canvas.sharedMaterial,0,0,uniforms);
                Graphics.ExecuteCommandBuffer(cmd);RenderTexture.active=camera;
                image.ReadPixels(new Rect(0,0,probe?1:w,probe?1:h),0,0,false);
                RenderTexture.active=before;
            }
            void Frame(string name,bool jpeg=false)
            {
                Render();
                if(jpeg)File.WriteAllBytes("Frames/"+name+".jpg",image.EncodeToJPG(96));
                else {
                    File.WriteAllBytes(Path.Combine(dest,name+".png"),image.EncodeToPNG());
                    Debug.Log("MedusaBayCheck: "+name+" t="+boat.Clock+" wet="+lens.Wet+" speed="+boat.Speed);
                }
                if(profile && (name=="Harbor" || name=="Bay" || name=="Bell" || name=="Reverse"))
                {
                    // CPU submission plus GPU completion at a fixed pose. Excludes
                    // file I/O and shader warm-up, includes a one-pixel readback.
                    var watch=new System.Diagnostics.Stopwatch();
                    const int samples=30;
                    var on=new double[samples];
                    var off=new double[samples];
                    int submitted=views.Submitted,single=views.SingleSided,draws=views.Draws;
                    for(int j=-6;j<samples;j++)
                    {
                        for(int k=0;k<2;k++)
                        {
                            views.Reference=((j+k)&1)!=0;
                            watch.Restart(); Render(true); watch.Stop();
                            if(j>=0)(views.Reference?off:on)[j]=watch.Elapsed.TotalMilliseconds;
                        }
                    }
                    System.Array.Sort(on);System.Array.Sort(off);
                    Debug.Log($"CoastTiming {name} on={(on[14]+on[15])*.5:F2}ms off={(off[14]+off[15])*.5:F2}ms on95={on[28]:F2}ms off95={off[28]:F2}ms");
                    views.Reference=true;
                    Render();
                    Debug.Log($"CoastDraw {name} in={views.Submitted} out={submitted} single={single} sections={draws}/{views.Draws}");
                    File.WriteAllBytes(Path.Combine(dest,name+"Full.png"),image.EncodeToPNG());
                    views.Reference=false;
                    if(submitted<=0 || submitted>=views.Submitted)
                        throw new System.Exception("Unexpected visibility counters at "+name);
                }
            }
            void Step(float trim=0,float wheel=0,bool boost=false){
                lens.Advance(1f/30); boat.Advance(1f/30,trim,wheel,boost);
            }

            var port=boat.Position;
            if(movie)
            {
                Directory.CreateDirectory("Frames");
                lens.Follow(port,true);
                for(int index=0;index<360;index++)
                {
                    float u=index/359f;
                    lens.OrbitYaw=7+360*(u-Mathf.Sin(2*Mathf.PI*u)*.082f);
                    lens.OrbitPitch=-7+29*Mathf.Sin(u*Mathf.PI*2);
                    lens.Radius=3.78f+.39f*Mathf.Sin(4*u*Mathf.PI);
                    if(index==237)boat.Rescue.Ping(boat.Position);
                    Step();
                    Frame(index.ToString("0000"),true);
                    if(lens.Wet<.96f)throw new System.Exception("Orbit breached the surface on frame "+index);
                    if(index%60==0)Debug.Log("MedusaBayCheck: film "+index);
                }
                Debug.Log("MedusaBayCheck: orbit complete");
                boat.ReturnToPort(true);
                lens.Surface(true);
                reef?.Dispose();reef=null;
                boat.Weather.Select(1);
            }
            Frame("Bay");
            if(portViews)
            {
                session.LookAtPort();
                Frame("Harbor");
                lighting=LightSetting.Sunset;
                Frame("Sunset");
                lighting=LightSetting.Night;
                Frame("Lanterns");
                lighting=LightSetting.Noon;
                if((boat.Position-port).sqrMagnitude>.001f)throw new System.Exception("Port camera moved the ship");
                session.LookAtPort(false);
            }
            lens.Follow(port,true);
            for(int j=0;j<17;j++)Step();
            Frame("Bell");
            if(lens.Wet<.96f)throw new System.Exception("Camera did not submerge");
            session.Camera(16f/9,out var first,out var direction,out _);
            lens.Aim(new Vector3(180f/204f,0,0),0);
            session.Camera(16f/9,out var reverse,out var facing,out _);
            if(Vector3.Distance(first,reverse)<5 || Vector3.Dot(direction*Vector3.forward,facing*Vector3.forward)>-.75f)
                throw new System.Exception("Camera did not orbit");
            Frame("Reverse");
            lens.OrbitYaw=83;lens.OrbitPitch=32;lens.Radius=3.7f;
            Frame("Top");
            if(lens.Wet<.96f)throw new System.Exception("Top view breached the surface");
            lens.OrbitYaw=236;lens.OrbitPitch=-23;lens.Radius=2.19f;
            Frame("Under");
            lens.OrbitYaw=-16;lens.OrbitPitch=-9;lens.Radius=3.14f;
            lighting=LightSetting.Night;
            Frame("Night");
            boat.Rescue.Ping(boat.Position);
            for(int j=0;j<22;j++)Step();
            Frame("Echo");
            lighting=LightSetting.Noon;
            lens.Surface(true);
            lens.Toggle();
            for(int j=0;j<83;j++)Step();
            Frame("Dive");
            lens.Elevation=33;
            Frame("Ceiling");
            lens.Surface();
            for(int j=0;j<80;j++)Step();
            Frame("Return");
            if(lens.Engaged || lens.Wet!=0 || (boat.Position-port).sqrMagnitude>.01f)
                throw new System.Exception("Surfacing changed the voyage");
            if(profile)
            {
                void Scenic(string name,int index)
                {
                    flight.CoastView(index);
                    Render(false,true);
                    File.WriteAllBytes(Path.Combine(dest,name+".png"),image.EncodeToPNG());
                }
                Scenic("West",0);Scenic("East",1);Scenic("North",2);Scenic("Above",3);
                lighting=LightSetting.Sunset;
                Scenic("WestDusk",0);Scenic("EastDusk",1);
                lighting=LightSetting.Noon;
                views.Inspect=true;
                int hiddenTotal=0;
                for(int s=0;s<9;s++)
                {
                    flight.OcclusionView(s);
                    if(s==3)flight.Place(new Vector3(-36.6f,17.9f,51.3f),12,-5,70);
                    if(s==4)flight.Place(new Vector3(-30.1f,18.1f,50.8f),-12,-2,67);
                    if(s==5)flight.Place(new Vector3(-32.6f,17.5f,47),-12,4,68);
                    if(s==6)flight.Place(new Vector3(-39.2f,16.4f,54),34,-2,71);
                    if(s==7)flight.Place(new Vector3(-39.2f,14f,62),93,5,72);
                    if(s==8)flight.Place(new Vector3(-37.2f,18.1f,49),18,-3,62);
                    Render(false,true);
                    var actual=image.EncodeToPNG();
                    File.WriteAllBytes(Path.Combine(dest,"Sample"+s+".png"),actual);
                    int hidden=views.Hidden,submitted=views.MainSubmitted,expected=views.HiddenTriangles;
                    hiddenTotal+=hidden;
                    views.SkipBlockers=true;
                    Render(false,true);
                    var reference=image.EncodeToPNG();
                    File.WriteAllBytes(Path.Combine(dest,"Sample"+s+"Clear.png"),reference);
                    views.SkipBlockers=false;
                    int saved=views.MainSubmitted-submitted;
                    bool match=actual.Length==reference.Length;
                    for(int i=0;match && i<actual.Length;i++)match=actual[i]==reference[i];
                    Debug.Log($"CoastOcclusion sample={s} hidden={hidden} saved={saved} identical={match} outside={views.Outside} groups={views.Count}");
                    if(!match)throw new System.Exception("Occlusion changed the rendered image in sample "+s);
                    if(saved!=expected || views.Hidden!=0 || (hidden>0 && saved==0) || (s==0 && hidden==0))
                        throw new System.Exception("Invalid occlusion counters");
                }
                if(hiddenTotal==0)throw new System.Exception("No geometry occluded in any sample");
                flight.OcclusionView(0);
                Render(false,true);
                var origin=views.TestEye;
                views.Frozen=true;
                flight.SideView(flight.Eye,flight.Look);
                Render(false,true);
                if(views.TestEye!=origin || views.Eye==origin)throw new System.Exception("Inspection moved the frustum");
                File.WriteAllBytes(Path.Combine(dest,"Frozen.png"),image.EncodeToPNG());
                views.Reference=true;
                Render(false,true);
                if(views.MainTotal!=views.MainSubmitted)throw new System.Exception("Inspection bypass left groups culled");
                File.WriteAllBytes(Path.Combine(dest,"Full.png"),image.EncodeToPNG());
                views.ResetInspection();
                views.Inspect=true;
                int closest=0;
                for(int j=0;j<=3;j++)
                {
                    int distance=j%3;
                    flight.DetailView(distance,j==0);
                    for(int frame=0;frame<75;frame++)flight.Dolly(0,1f/30);
                    Render(false,true);
                    int submitted=views.MainSubmitted,saved=views.DetailSaved;
                    int harbor=views.HarborSubmitted,level=views.HarborLevel,high=views.HarborOriginal;
                    int outside=views.OutsideFull,hidden=views.HiddenFull;
                    File.WriteAllBytes(Path.Combine(dest,"Lod"+j+".png"),image.EncodeToPNG());
                    views.FullDetail=true;
                    Render(false,true);
                    File.WriteAllBytes(Path.Combine(dest,"Lod"+j+"Max.png"),image.EncodeToPNG());
                    Debug.Log($"CoastLOD {j} range={flight.DetailRange} level={level} town={harbor}/{views.HarborSubmitted} submitted={submitted}/{views.MainSubmitted} saved={saved} outside={outside} hidden={hidden}");
                    if(views.MainSubmitted-submitted!=saved || views.DetailSaved!=0 || saved<0 || high!=views.HarborSubmitted ||
                        views.OutsideFull!=outside || views.HiddenFull!=hidden)
                        throw new System.Exception("LOD and culling counters mixed at "+j);
                    if(level!=distance || (distance==2 && harbor>=views.HarborSubmitted))
                        throw new System.Exception("Incorrect town LOD at "+j);
                    if(j==0)closest=harbor;
                    if(j==3 && closest!=harbor)throw new System.Exception("Close view did not return to full quality");
                    views.FullDetail=false;
                }
                flight.Dolly(-19,3);
                Render(false,true);
                int wide=views.HarborLevel;
                flight.Dolly(19,3);
                Render(false,true);
                if(wide!=2 || views.HarborLevel!=0)throw new System.Exception("Scroll-wheel LOD did not recover");
                // Hysteresis must not switch back and forth near either boundary.
                var cameraCheck=new CoastVisibility();
                cameraCheck.Set(Matrix4x4.identity,Matrix4x4.identity,focal:700);
                var nearBand=new Bounds(Vector3.forward*56,Vector3.zero);
                var farBand=new Bounds(Vector3.forward*125,Vector3.zero);
                if(cameraCheck.SelectLevel(nearBand,0)!=0 || cameraCheck.SelectLevel(nearBand,1)!=1 ||
                   cameraCheck.SelectLevel(farBand,1)!=1 || cameraCheck.SelectLevel(farBand,2)!=2)
                    throw new System.Exception("Missing LOD hysteresis");
                Debug.Log("CoastLOD scroll and threshold checks passed");
                views.ResetInspection();
                if((boat.Position-port).sqrMagnitude>.01f)
                    throw new System.Exception("Coast views moved the boat");
                // Exercise the game solver with real offshore discs. Standalone
                // math tests stub out Archipelago and cannot cover this route.
                var check=new Voyage(false);
                check.Weather.Select(1);
                // Clear the south end of the western quay before heading out.
                check.CastOff(new Vector2(-700,-42),1);
                for(int j=0;j<60*95;j++)
                {
                    check.Advance(1f/60,1,0,false);
                    if(check.Position.magnitude>Voyage.Limit+.02f)
                        throw new System.Exception("Crossed chart limit");
                }
                if(!check.AtEdge)throw new System.Exception("Western passage blocked at "+check.Position);
                float radial=check.Position.magnitude;
                check.ReturnToPort(true);
                check.Weather.Select(1);
                var target=new Vector2(-105,-383);
                check.CastOff(target,1);
                for(int j=0;j<60*62 && check.Impact<=0;j++)check.Advance(1f/60,1,0,false);
                var group=Archipelago.NearbyGroup(check.Position,out float gap);
                if(check.Impact<=0 || gap<1.8f || gap>6.1f || group!="暮潮群山")
                    throw new System.Exception("Southern coast collision failed at "+check.Position+" gap="+gap);
                Debug.Log($"CoastRoute edge={radial:F1}m group={group} clearance={gap:F2}m");
            }
            Object.DestroyImmediate(image);Object.DestroyImmediate(camera);
            Debug.Log("MedusaBayCheck: passed");
        }
    }
}
#elif UNITY_STANDALONE_WIN
// Optional player check: only the game backbuffer, including its own IMGUI.
// No editor windows or desktop pixels are involved.
using UnityEngine;
namespace ShaderLabCourse.Showcase
{
    public sealed partial class TidalEye
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void CaptureInspection()
        {
            if(System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-scope-shot")<0)return;
            var scene=Object.FindObjectOfType<TidalEye>();
            if(scene)scene.StartCoroutine(scene.InspectionFrame());
        }
        System.Collections.IEnumerator InspectionFrame()
        {
            for(int i=0;i<12;i++)yield return null;
            yield return new WaitForEndOfFrame();
            if(!views.Inspect)yield break;
            var image=ScreenCapture.CaptureScreenshotAsTexture();
            System.IO.File.WriteAllBytes(System.IO.Path.Combine(Application.dataPath,"..","Inspection.png"),image.EncodeToPNG());
            Object.Destroy(image);
            Debug.Log($"CoastInspection groups={views.Count} hidden={views.Hidden} outside={views.Outside}");
        }
    }
}
#endif
