#if UNITY_EDITOR
using UnityEngine;
using UnityEngine.Rendering;
using ShaderLabCourse.Showcase.TradeWind;
using System.IO;
namespace ShaderLabCourse.Showcase
{
    public sealed partial class TidalEye
    {
        public void PreviewCard(string dest,bool ring=false,bool realms=false)
        {
            const int w=1500,h=1000;
            var original=GetComponent<MeshRenderer>().sharedMaterial;
            var audio=new GameObject("Card audio check");
            audio.transform.SetParent(transform,false);
            var audible=audio.AddComponent<AudioSource>();
            var silent=audio.AddComponent<AudioSource>();
            silent.mute=true;
            var before=RenderTexture.active;
            var target=new RenderTexture(w,h,0,RenderTextureFormat.ARGB32);
            var image=new Texture2D(w,h,TextureFormat.RGBA32,false);
            using var capture=new CommandBuffer{name="Trade Wind / card probe"};
            // Capture the changed faces from the same render target and pose
            // as the tests. Each cell retains the in-game frame and shadow.
            const int cellWidth=672,cellHeight=902;
            var collection=realms?new Texture2D(cellWidth*3,cellHeight*3,TextureFormat.RGB24,false):null;
            void Collect(int slot)
            {
                RenderTexture.active=target;
                collection.ReadPixels(new Rect((w-cellWidth)/2,64,cellWidth,cellHeight),
                                      cellWidth*(slot%3),cellHeight*(2-slot/3),false);
                RenderTexture.active=before;
            }
            Color32[] Frame(string name,float yaw,float pitch,bool foil=true,float time=1.25f,float zoom=1)
            {
                SetCardPose(yaw,pitch,zoom,(float)w/h,time,foil,true);
                capture.Clear();
                capture.SetRenderTarget(target);
                capture.ClearRenderTarget(false,true,Color.black);
                capture.DrawMesh(quad,Matrix4x4.identity,canvas.sharedMaterial,0,0);
                Graphics.ExecuteCommandBuffer(capture);
                RenderTexture.active=target;
                image.ReadPixels(new Rect(0,0,w,h),0,0,false);
                RenderTexture.active=before;
                if(name!=null)File.WriteAllBytes(Path.Combine(dest,name+".png"),image.EncodeToPNG());
                var pixels=image.GetPixels32();
                // Sample only the card interior so a lit background cannot pass the check.
                int low=765,high=0;
                for(int y=300;y<700;y+=3)
                for(int x=620;x<880;x+=3)
                {
                    var p=pixels[y*w+x];
                    int value=p.r+p.g+p.b;
                    low=Mathf.Min(low,value);high=Mathf.Max(high,value);
                }
                if(high-low<60)throw new System.Exception("Blank card face: "+name);
                return pixels;
            }
            int Different(Color32[] a,Color32[] b,int threshold,int x0=0,int x1=w,int y0=0,int y1=h)
            {
                int count=0;
                for(int y=y0;y<y1;y++)
                for(int i=y*w+x0;i<y*w+x1;i++)
                    if(Mathf.Abs(a[i].r-b[i].r)+Mathf.Abs(a[i].g-b[i].g)+Mathf.Abs(a[i].b-b[i].b)>threshold)count++;
                return count;
            }
            void InMotion(string name,Color32[] first,float yaw)
            {
                // Straight-on at zoom 1, the card spans x=452..1048. Ignore
                // its rim and shadow so moving scenery cannot hide a frozen face.
                // Lock the coat at the first frame's phase. The illustration
                // itself still has to move to satisfy this check.
                Color32[] later;
                try
                {
                    cardMaterial.SetFloat("_GlintOffset",-2f/cardMaterial.GetFloat("_GlintPeriod"));
                    later=Frame(null,yaw,0,time:3.25f);
                }
                finally{cardMaterial.SetFloat("_GlintOffset",0);}
                int face=Different(first,later,9,540,960,280,820);
                int left=Different(first,later,9,40,370,100,900);
                int right=Different(first,later,9,1130,1460,100,900);
                Debug.Log($"MedusaBayCheck: {name} motion face={face} left={left} right={right}");
                if(face<250 || left<250 || right<250)
                    throw new System.Exception("Static card or scenery: "+name);
            }
            int glintFaces=0,minBody=w*h,minRim=w*h;
            void CheckGlint(string name,Color32[] first,float yaw,bool checkMatte=false)
            {
                // Same pose, clock, print and scene. Only the foil sweep advances.
                var matteBase=checkMatte?Frame(null,yaw,0,false):null;
                try
                {
                    cardMaterial.SetFloat("_GlintOffset",.32f);
                    var shifted=Frame(null,yaw,0);
                    int body=Different(first,shifted,9,540,960,280,820);
                    // Measure the outer 16 pixels separately from the illustration.
                    int rim=Different(first,shifted,9,452,1048,99,931)
                           -Different(first,shifted,9,468,1032,115,915);
                    int background=Different(first,shifted,0,0,444)+Different(first,shifted,0,1056,w)
                                  +Different(first,shifted,0,444,1056,0,91)+Different(first,shifted,0,444,1056,939,h);
                    if(body<200 || rim<32 || background!=0)
                        throw new System.Exception($"Glint isolation failed on {name}: body={body} rim={rim} background={background}");
                    if(checkMatte && Different(matteBase,Frame(null,yaw,0,false),0)!=0)
                        throw new System.Exception("Glint visible on matte print: "+name);
                    glintFaces++;
                    minBody=Mathf.Min(minBody,body);
                    minRim=Mathf.Min(minRim,rim);
                }
                finally{cardMaterial.SetFloat("_GlintOffset",0);}
            }
            void Hover(string name,Color32[] idle,float yaw=0)
            {
                // Keep pose, exposure and time fixed. Only the pointer enters the card.
                var previous=cardMaterial.GetVector("_CardTouch");
                try
                {
                    // At t=1.25 the Elven seal has an open centre. Hover its top stone.
                    var point=name=="Elf"?new Vector4(.104f,.532f,1,0):new Vector4(0,.22f,1,0);
                    if(name=="DwarfRelic")point=new Vector4(.106f,.23f,1,0);
                    if(name=="HumanRelic")point=new Vector4(-.07f,-.044f,1,0);
                    if(name=="Dragons")point=new Vector4(.19f,.28f,1,0);
                    cardMaterial.SetVector("_CardTouch",point);
                    int face=Different(idle,Frame(name+"Hover",yaw,0),9,540,960,280,820);
                    Debug.Log($"MedusaBayCheck: {name} hover face={face}");
                    if(face<250)throw new System.Exception("No visible hover response: "+name);
                }
                finally{cardMaterial.SetVector("_CardTouch",previous);}
            }
            // Optional motion proof. Keep the camera fixed across all three
            // views so that an automated orbit cannot stand in for a moving foil.
            void GlintFrames()
            {
                const int width=480,height=672;
                var prints=new[]{1,5,2};
                var path=Path.GetFullPath("Frames");
                Directory.CreateDirectory(path);
                var view=RenderTexture.GetTemporary(width,height,0,RenderTextureFormat.ARGB32);
                var strip=new Texture2D(width*prints.Length,height,TextureFormat.RGB24,false);
                try
                {
                    for(int i=0;i<120;i++)
                    {
                        for(int k=0;k<prints.Length;k++)
                        {
                            if(!SelectPrint(prints[k]))throw new System.Exception("Missing print for foil capture");
                            SetCardPose(k==2?180:0,0,1.14f,(float)width/height,i/24f,true,true);
                            capture.Clear();
                            capture.SetRenderTarget(view);
                            capture.DrawMesh(quad,Matrix4x4.identity,cardMaterial,0,0);
                            Graphics.ExecuteCommandBuffer(capture);
                            RenderTexture.active=view;
                            strip.ReadPixels(new Rect(0,0,width,height),k*width,0,false);
                            RenderTexture.active=before;
                        }
                        File.WriteAllBytes(Path.Combine(path,$"Glint_{i:D3}.jpg"),strip.EncodeToJPG(98));
                    }
                    Debug.Log("MedusaBayCheck: 120 foil frames saved in "+path);
                }
                finally
                {
                    RenderTexture.active=before;
                    RenderTexture.ReleaseTemporary(view);
                    DestroyImmediate(strip);
                }
            }
            void Realm(int index,string name)
            {
                if(!SelectPrint(index))throw new System.Exception("Missing print: "+name);
                var rings=Frame(name,0,0);
                if(index==5)Collect(2);
                if(index>=7)Collect(index-4);
                var relic=Frame(name+"Relic",180,0);
                if(index==2 || index==4)Collect(index==2?0:1);
                canvas.sharedMaterial.SetFloat("_Kindle",1);
                var charged=Frame(name+"Power",0,0);
                var awake=Frame(name+"Awake",180,0);
                canvas.sharedMaterial.SetFloat("_Kindle",0);
                if(Different(rings,relic,24,540,960,280,820)<20000)
                    throw new System.Exception("Rings and relic look identical: "+name);
                if(Different(rings,charged,15,540,960,280,820)<1000)
                    throw new System.Exception("Rings did not activate: "+name);
                if(Different(relic,awake,15,540,960,280,820)<1000)
                    throw new System.Exception("Relic did not activate: "+name);
                InMotion(name,rings,0);
                InMotion(name+"Relic",relic,180);
                CheckGlint(name,rings,0);
                CheckGlint(name+"Relic",relic,180);
                Hover(name,rings);
                if(index==2 || index==4)Hover(name+"Relic",relic,180);
                if(index==5)
                {
                    cardMaterial.SetFloat("_Kindle",.56f);
                    Frame("Threshold",-12,4,zoom:1.48f);
                    cardMaterial.SetFloat("_Kindle",0);
                }
            }
            try
            {
                if(!OpenCard())
                {
                    var failed=Resources.Load<Shader>("TradeWind/Starfoil");
                    if(failed)Report(failed);
                    throw new System.Exception("Could not open the card");
                }
                int changed=0,moved=0;
                try
                {
                    if(!audible.mute || !silent.mute)throw new System.Exception("Card did not silence the scene");
                    var shader=canvas.sharedMaterial.shader;
                    if(!SelectPrint(ring?1:0))throw new System.Exception("Missing initial card");
                    var front=Frame("Front",0,0);
                    var foil=Frame("Tilt",23,-11);
                    var later=Frame(realms?null:"Flow",23,-11,true,3.25f);
                    var matte=Frame(realms?null:"Matte",23,-11,false);
                    var back=Frame("Back",180,0);
                    if(ring)
                    {
                        Frame("Left",-21,9);
                        Frame("Side",59,15);
                        Frame("Close",-7,4,zoom:1.85f);
                        canvas.sharedMaterial.SetFloat("_Kindle",1f);
                        var kindled=Frame("Kindle",0,0);
                        canvas.sharedMaterial.SetFloat("_Kindle",0f);
                        int heated=Different(front,kindled,24);
                        if(heated<1000)throw new System.Exception("Kindle had no visible effect");
                        if(Different(front,back,24)<50000)throw new System.Exception("Card flip failed");
                        if(realms)
                        {
                            InMotion("Ring",front,0);
                            InMotion("Tree",back,180);
                            CheckGlint("Ring",front,0,true);
                            CheckGlint("Tree",back,180);
                            cardMaterial.SetFloat("_Read",1);
                            cardMaterial.SetFloat("_Kindle",1);
                            Frame("Inscription",0,0,zoom:1.72f);
                            cardMaterial.SetFloat("_Read",0);
                            cardMaterial.SetFloat("_Kindle",0);
                            Hover("Ring",front);
                            // Independent expectations for the numeric order of the R tour.
                            var prints=new[]{"Ring","Human","Elf","Dwarf","Hobbits","Ents","Eagles",
                                             "Orcs","Trolls","Dragons","Wargs","Spiders"};
                            for(int card=2;card<=prints.Length;card++)Realm(card,prints[card-1]);
                            Debug.Log($"MedusaBayCheck: glint faces={glintFaces} minBody={minBody} minRim={minRim} background=0 matte=0");
                            File.WriteAllBytes(Path.Combine(dest,"Nine.jpg"),collection.EncodeToJPG(96));
                            if(System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-glint-proof")>=0)
                                GlintFrames();
                            if(!SelectPrint(1))throw new System.Exception("Missing tour opener");
                            reelClock=0;
                            for(int card=1;card<=prints.Length;card++)
                            {
                                bool litFront=false,seenBack=false,litBack=false;
                                for(int step=0;step<250 && !turning;step++)
                                {
                                    ProjectReel(.05f);
                                    float facing=Mathf.Cos(cardAngle.x*Mathf.Deg2Rad);
                                    litFront|=facing>.9f && cardHeat>.95f;
                                    seenBack|=facing<-.9f;
                                    litBack|=facing<-.9f && cardHeat>.95f;
                                }
                                if(!turning || Mathf.Abs(reelClock-12f)>.051f || !litFront || !seenBack || (card!=1 && !litBack))
                                    throw new System.Exception("Incomplete tour pose on "+card);
                                for(int step=0;step<25 && turning;step++)AdvanceTurn(.05f);
                                if(turning || printIndex!=card%prints.Length+1 || cardMaterial.GetFloat("_Passage")>.001f)
                                    throw new System.Exception("Tour turn failed after "+card);
                            }
                            Debug.Log($"MedusaBayCheck: {prints.Length}-print tour flipped, activated and returned to the ring.");
                        }
                        if(!SelectPrint(0))throw new System.Exception("Could not select whale card");
                        int swapped=Different(front,Frame(realms?null:"Whale",0,0),24);
                        if(swapped<50000)throw new System.Exception("Switching prints did not change the image");
                        if(!SelectPrint(1) || Different(front,Frame(realms?null:"Restored",0,0),12)>1000)
                            throw new System.Exception("Could not restore the ring print");
                        Debug.Log($"MedusaBayCheck: ring kindle changed {heated} pixels, whale changed {swapped}, print restored.");
                    }
                    Report(shader);
                    changed=Different(foil,matte,12);
                    moved=Different(foil,later,24);
                    if(changed<1000)throw new System.Exception("Foil did not change the rendered card");
                    if(moved<1000)throw new System.Exception("The light pools did not move with the card held still");
                }
                finally{CloseCard();}
                if(canvas.sharedMaterial!=original || audible.mute || !silent.mute)
                    throw new System.Exception("Card did not restore material or mute states");
                Debug.Log($"MedusaBayCheck: passed card, foil changed {changed} pixels, flow changed {moved}, material and audio restored.");
            }
            finally
            {
                RenderTexture.active=before;
                Object.DestroyImmediate(target);
                Object.DestroyImmediate(image);
                if(collection)Object.DestroyImmediate(collection);
                Object.DestroyImmediate(audio);
            }
            void Report(Shader shader)
            {
                foreach(var msg in UnityEditor.ShaderUtil.GetShaderMessages(shader))
                    Debug.Log("MedusaBayCheck: "+msg.severity+" "+msg.file+" "+msg.line+" "+msg.message);
                if(!shader.isSupported || UnityEditor.ShaderUtil.ShaderHasError(shader))
                    throw new System.Exception("Card shader error");
            }
        }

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
            var args=System.Environment.GetCommandLineArgs();
            bool card=System.Array.IndexOf(args,"-card-shot")>=0;
            bool capture=card || System.Array.IndexOf(args,"-scope-shot")>=0;
#if !TRADEWIND_RING_PLAYER
            if(!capture)return;
#endif
            var scene=Object.FindObjectOfType<TidalEye>();
            if(!scene)return;
#if TRADEWIND_RING_PLAYER
            if(!scene.OpenCard()){Debug.LogError("Could not open the ring card at startup");return;}
            int at=System.Array.IndexOf(args,"-print");
            if(at>=0 && at+1<args.Length && int.TryParse(args[at+1],out int index) && index>=1 && index<=CollectionSize)
            {
                if(!scene.SelectPrint(index))Debug.LogError("Missing print "+index);
            }
#endif
            if(capture)scene.StartCoroutine(scene.InspectionFrame(card));
        }
        System.Collections.IEnumerator InspectionFrame(bool card)
        {
            for(int i=0;i<(card?15:12);i++)yield return null;
            yield return new WaitForEndOfFrame();
            if(card ? !cardMaterial : !views.Inspect)yield break;
            var image=ScreenCapture.CaptureScreenshotAsTexture();
            string file=card?"CardPlayer.png":"Inspection.png";
            System.IO.File.WriteAllBytes(System.IO.Path.Combine(Application.dataPath,"..",file),image.EncodeToPNG());
            Object.Destroy(image);
            Debug.Log(card?"CardPlayer captured":$"CoastInspection groups={views.Count} hidden={views.Hidden} outside={views.Outside}");
        }
    }
}
#endif
