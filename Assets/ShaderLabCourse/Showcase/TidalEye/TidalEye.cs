using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using ShaderLabCourse.Showcase.TradeWind;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector3;

namespace ShaderLabCourse.Showcase
{
    // The bay and the optional fly-through share geometry, water, shadows and reflections.
    [ExecuteAlways,RequireComponent(typeof(MeshRenderer))]
    public sealed partial class TidalEye : MonoBehaviour
    {
        public Camera view;
        public Shader skyShader;
        [HideInInspector] public AudioClip soundtrack;
        public UniversalRenderPipelineAsset coursePipeline;
        [Range(512,3072)] public int skyResolution=1920;
        [Range(0,2)] public float speed=1;
        [Range(0,120)] public float stillTime=2;
        public enum LightSetting { Cycle,Noon,Sunset,Night }
        public enum WeatherSetting { Cycle,Clear,Mist,Rain,Thunder }
        public LightSetting lighting;
        public WeatherSetting weather;
        [Range(0,1)] public float music=.35f;

        RenderPipelineAsset previous;
        bool ownsPipeline,touring,hold;
        Material sky;
        Mesh quad;
        RenderTexture page,reflection,shadows,veil,scratch;
        RenderTexture waterColour,harborShade;
        readonly CoastVisibility views=new CoastVisibility();
        ReefWorld reef;
        MaterialPropertyBlock uniforms,pass,filter;
        MeshRenderer canvas;
        Texture2D noise;
        CommandBuffer cmd;
        GalleryFlight flight;
        int coastView;
        GalleryWorld world;
        GallerySky atmosphere;
        SailingSession session;
        float clock;
        int lastWeather;

        void OnEnable()
        {
            flight=new GalleryFlight();
            flight.Shot(0,1);
            atmosphere=new GallerySky();
            clock=0;touring=hold=false;
            watch=Watch.None;
            views.ResetInspection();
            sampleIndex=0;
            bool live=Application.IsPlaying(gameObject);
            session=new SailingSession(transform,live);
            if(!live)return;
            StartDawn();
            if(coursePipeline)
            {
                previous=QualitySettings.renderPipeline;
                QualitySettings.renderPipeline=coursePipeline;
                ownsPipeline=true;
            }
            lastWeather=(int)weather;
            session.voyage.Weather.Select(lastWeather);
            var args=System.Environment.GetCommandLineArgs();
            if(System.Array.IndexOf(args,"-card")>=0)OpenCard();
            else if(System.Array.IndexOf(args,"-lod")>=0)
            {
                EnterReef();
                ShowDetail();
            }
            else if(System.Array.IndexOf(args,"-occlusion")>=0)
            {
                EnterReef();
                ShowSample();
            }
            else if(System.Array.IndexOf(args,"-whalesong")>=0)ToggleSong();
            else if(System.Array.IndexOf(args,"-harbor")>=0)
            {
                EnterReef();
                session.LookAtPort();
            }
            else if(System.Array.IndexOf(args,"-medusa")>=0)
            {
                EnterReef();
                session.reef.Follow(session.voyage.Position,true);
            }
        }

        void Init(bool ocean=true)
        {
            if(!canvas)canvas=GetComponent<MeshRenderer>();
            if(ocean && world==null)world=new GalleryWorld();
            if(sky && sky.shader==skyShader && noise)return;
            if(sky)Free(sky);
            sky=new Material(skyShader){hideFlags=HideFlags.HideAndDontSave};
            if(noise)return;
            uniforms=new MaterialPropertyBlock();pass=new MaterialPropertyBlock();filter=new MaterialPropertyBlock();
            cmd=new CommandBuffer{name="Trade Wind / single sea"};
            quad=GetComponent<MeshFilter>().sharedMesh;
            noise=new Texture2D(256,256,TextureFormat.RGBA32,false,true){
                name="Trade Wind / random lattice",hideFlags=HideFlags.HideAndDontSave,
                wrapMode=TextureWrapMode.Repeat,filterMode=FilterMode.Bilinear};
            var data=new byte[256*256*4];new System.Random(739931).NextBytes(data);
            noise.LoadRawTextureData(data);noise.Apply(false,true);
        }

        void OnGUI()
        {
            if(!Application.IsPlaying(gameObject) || session==null)return;
            if(cardMaterial)
            {
                if(!cardHide && !screening && Event.current.type==EventType.Repaint)
                    session.panel.CardGuide(printIndex,reading,Cos(cardAngle.x*Deg2Rad)<0,cardFoil);
                return;
            }
            if(touring && Event.current.type==EventType.Repaint && session.score.Notice>0)
                session.panel.TourAudioNotice(session.score.Message);
            if(views.Inspect && !OnLand && watch==Watch.None && (touring || session.CanTour))
            {
                if(touring)flight.PointerEvent(Event.current);
                if(Event.current.type==EventType.Repaint)
                    session.panel.Scope(views,touring && flight.Free,views.Frozen,touring?flight.DetailRange:0);
                return;
            }
            if(OnLand && watch==Watch.None)
            {
                if(Event.current.type==EventType.Repaint)session.panel.DrawSun(Run,recordSun,session.score,PortraitView);
                return;
            }
            if(touring)
            {
                flight.PointerEvent(Event.current);
                if(Event.current.type==EventType.Repaint && (watch!=Watch.None?!hideCloudKeys:clock<4))
                    session.panel.TourHint(watchingClouds,WatchingSong,hold);
                return;
            }
            if(Event.current.type!=EventType.Repaint)return;
            var puzzle=session.journey;
            if(puzzle.Active)session.panel.Draw(session.voyage,false,false,false,puzzle,session.score);
            else if(puzzle.Curtain<=.12f)
                session.panel.DrawBay(session.voyage,session.paused,session.chart,session.hideHud,session.score,puzzle,session.passage,session.reef.Engaged,session.reef.Following,session.ViewingPort);
        }

        internal void SwitchCamera()
        {
            if(!touring && !session.CanTour)return;
            touring=!touring;
            if(!touring)views.ResetInspection();
            hold=false;
            if(touring)
            {
                clock=0;
                flight=new GalleryFlight();
                flight.Shot(0,1);
            }
            atmosphere=new GallerySky();
            Draw(touring?clock:session.Clock,view.aspect,0,true,touring);
        }

        int sampleIndex;
        int detailIndex;
        void ShowDetail()
        {
            if(!touring || flight.DetailRange<=0)detailIndex=0;
            views.ResetInspection();
            views.Inspect=true;
            if(!touring)SwitchCamera();
            flight.DetailView(detailIndex++,false);
        }
        V lockedEye;
        Quaternion lockedAim;
        float lockedLens;
        void ShowSample()
        {
            views.ResetInspection();
            views.Inspect=true;
            if(!touring)SwitchCamera();
            flight.OcclusionView(sampleIndex++);
        }

        void InspectInput()
        {
            if(watch!=Watch.None || (!touring && !session.CanTour))
            {
                views.ResetInspection();
                return;
            }
            if(Input.GetKeyDown(KeyCode.L))
            {
                if(OnLand)EnterReef();
                ShowDetail();
                return;
            }
            if(Input.GetKeyDown(KeyCode.F5))
            {
                if(OnLand)EnterReef();
                ShowSample();
                return;
            }
            if(OnLand){views.ResetInspection();return;}
            if(Input.GetKeyDown(KeyCode.F2))
            {
                if(views.Inspect)views.ResetInspection();
                else views.Inspect=true;
            }
            if(Input.GetKeyDown(KeyCode.F4))
            {
                views.Inspect=true;
                if(touring && flight.DetailRange>0)views.FullDetail=!views.FullDetail;
                else views.Reference=!views.Reference;
            }
            if(!Input.GetKeyDown(KeyCode.F3))return;
            views.Inspect=true;
            views.Reference=views.FullDetail=false;
            if(views.Frozen)
            {
                views.Frozen=false;
                flight.Place(lockedEye,lockedAim.eulerAngles.y,DeltaAngle(0,lockedAim.eulerAngles.x),lockedLens);
                return;
            }
            // Keep the original main frustum and its occluders. Only the
            // observer moves. Shadows and mirror follow the current lens.
            V origin=flight.Eye;
            Quaternion direction=flight.Look;
            float fov=flight.Lens;
            if(!touring)
            {
                session.Camera(view.aspect,out origin,out direction,out fov);
                fov/=Max(1,1.21f/view.aspect);
                SwitchCamera();
            }
            var forward=direction*V.forward;
            flight.Place(origin,Atan2(forward.x,forward.z)*Rad2Deg,
                -Asin(Clamp(forward.y,-1,1))*Rad2Deg,fov);
            Draw(clock,view.aspect,0,true,true);
            views.Frozen=true;
            lockedEye=origin;lockedAim=direction;lockedLens=fov;
            flight.SideView(origin,direction);
        }

        void LateUpdate()
        {
            if(!view || !skyShader || session==null)return;
            if(!Application.IsPlaying(gameObject)){RenderAt(stillTime,view.aspect);return;}
            float dt=Min(.1f,Time.captureDeltaTime>0?Time.captureDeltaTime:Time.unscaledDeltaTime);
            if(UpdateCard(dt))return;
            session.score.Volume=music;
            if(Input.GetKeyDown(KeyCode.I))
            {
                if(!WatchingSong || session.score.Muted)session.score.ToggleMusic();
                else session.score.Notify(song.ToggleMusic(clock)?"鲸歌播放一次    I  停止":"鲸歌已停止");
            }
            InspectInput();
            if(watch!=Watch.None && (Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.F9)))
            {
                SetWatch(Watch.None);
                return;
            }
            if(watch!=Watch.None || (!touring && session.CanTour))
            {
                if(Input.GetKeyDown(KeyCode.J)){ToggleSong();return;}
                if(Input.GetKeyDown(KeyCode.N)){ToggleCloudView();return;}
            }
            if(!touring && UpdateDawn(dt))return;
            if(watch==Watch.None && Input.GetKeyDown(KeyCode.F10) && (touring || session.CanTour))
            {
                views.Frozen=views.Reference=views.FullDetail=false;
                if(!touring)SwitchCamera();
                flight.CoastView(coastView++);
                Draw(clock,view.aspect,0,true,true);
                return;
            }
            if((Input.GetKeyDown(KeyCode.F9) && (touring || session.CanTour)) || (touring && Input.GetKeyDown(KeyCode.Escape)))
            {
                SwitchCamera();
                return;
            }
            if(!WatchingSong && !session.journey.Active && Input.GetKeyDown(KeyCode.T))
                lighting=(LightSetting)(((int)lighting+1)%4);
            if(touring)
            {
                if(Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.P))hold=!hold;
                if(!WatchingSong && Input.GetKeyDown(KeyCode.Y))weather=(WeatherSetting)(((int)weather+1)%5);
                if(!hold)clock+=dt*speed;
                if(watchingClouds && Input.GetKeyDown(KeyCode.C))NextCloudView();
                if(watch!=Watch.None && Input.GetKeyDown(KeyCode.H))hideCloudKeys=!hideCloudKeys;
                if(WatchingSong)song.Navigate(flight,ref clock,ref hold,dt,view.aspect);
                else flight.Control(clock,dt,watchingClouds);
                if(flight.DetailRange<=0)views.FullDetail=false;
                Draw(clock,view.aspect,dt,false,true);
                session.TourSound(dt,atmosphere.Squall,world.Wind.y*12,hold);
                song?.Sound(clock,session.score.Muted?0:music,hold);
                return;
            }
            var climate=session.voyage.Weather;
            if(lastWeather!=(int)weather)climate.Select((int)weather);
            session.Tick(Min(.12f,Time.deltaTime)*speed,view.aspect);
            weather=(WeatherSetting)climate.Mode;
            lastWeather=climate.Mode;
            Draw(session.Clock,view.aspect,session.paused || session.chart?0:dt,false,false);
        }

        public static float Swell(float x,float z,float t)=>GalleryWorld.Water(x,z,t,0);

        // Inspector scrubbing and the postcard exporter use the same world and render passes.
        public void RenderAt(float t,float aspect)
        {
            if(!view || !skyShader || flight==null)return;
            flight.Shot(t,1);
            Draw(t,aspect,0,true,true);
        }

        static void Target(ref RenderTexture rt,int w,int h,RenderTextureFormat fmt,string name,int depth=24)
        {
            if(rt && rt.width==w && rt.height==h && rt.IsCreated())return;
            Free(rt);
            rt=new RenderTexture(w,h,depth,fmt,RenderTextureReadWrite.Linear)
            {
                hideFlags=HideFlags.HideAndDontSave,name="Trade Wind / "+name,
                wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Bilinear
            };
            rt.Create();
        }

        void Draw(float t,float aspect,float dt,bool instant,bool tour)
        {
            Init();
            aspect=Clamp(aspect,.3f,4);
            int w=Clamp(skyResolution,512,3072);
            int h=Min(3072,RoundToInt(w/aspect));w=Min(w,RoundToInt(h*aspect));
            Target(ref page,w,h,RenderTextureFormat.ARGBHalf,"pigment");
            Target(ref reflection,w/2,h/2,RenderTextureFormat.ARGB32,"water mirror");
            Target(ref shadows,2048,2048,RenderTextureFormat.RFloat,"sun");
            Target(ref veil,w/4,h/4,RenderTextureFormat.ARGBHalf,"haze",0);
            Target(ref scratch,w/4,h/4,RenderTextureFormat.ARGBHalf,"haze scratch",0);

            var play=tour?null:session;
            var voyage=session.voyage;
            var journey=play?.journey;
            var stage=journey?.Stage;
            bool inside=stage!=null,atSea=!tour && !inside;
            var hall=inside?new Vector4(journey.Chapter+1,journey.Board.Size*3,journey.Reveal,journey.Gate):Vector4.zero;
            V eye=flight.Eye;
            Quaternion aim=flight.Look;
            float lens=Clamp(flight.Lens*Max(1,1.21f/aspect),20,100);
            if(inside) { eye=stage.Camera.Eye; aim=stage.Camera.Look; }
            else if(atSea)session.Camera(aspect,out eye,out aim,out lens);
            V look=aim*V.forward;
            atmosphere.Helm=atSea;
            atmosphere.MorningStart=session.reef.MorningStart;
            var crossing=session.passage;
            bool weaving=atSea && crossing.Active;
            atmosphere.LightMode=weaving && lighting==LightSetting.Cycle?3:(int)lighting;
            atmosphere.WeatherMode=(int)weather;
            if(!inside)atmosphere.Evaluate(t,dt,look,instant);
            if(WatchingSong)song.Pose(t,atmosphere,flight.Wake);
            else if(tour)flight.Trail(t);
            else if(atSea)
            {
                var sea=voyage.Weather;
                sea.Look=Atan2(look.z,look.x);
                atmosphere.Squall=new Vector4(sea.Storm,sea.Rain,sea.Mist,sea.Flash);
                atmosphere.Breeze=new Vector4(voyage.Wind.x,voyage.Wind.y,sea.Gust,sea.Bolt);
            }
            if(!inside)world.Arrange(t,atmosphere,play,song);
            var wind=inside?new Vector4(journey.Clock,0,0,journey.Chapter==1?1:0):world.Wind;
            float half=Tan(.5f*lens*Deg2Rad);
            bool reefVisible=atSea && !crossing.InShot && eye.y<63;
            float wet=reefVisible?session.reef.Wet:0;
            bool submerged=wet>.96f && eye.y<-.32f;
            if(reefVisible)
            {
                if(reef==null)reef=new ReefWorld();
                reef.Step(world.Vessel,wind,atmosphere.Squall,eye);
                Target(ref waterColour,w,h,RenderTextureFormat.ARGBHalf,"lagoon transmission",0);
            }
            var projection=inside?stage.Camera.Projection:Matrix4x4.Perspective(lens,aspect,reefVisible && eye.y<1.9f?.043f:.18f,710);
            var vp=MakeVP(projection,eye,aim);
            V disk=atmosphere.Disk;
            V sun=inside?new V(-.36f,.92f,-.46f).normalized:(disk+V.up*.46f).normalized;
            float span=inside?61:Clamp(58+.66f*eye.y,62,122);
            V focus=inside?V.zero:eye+look*(span*.44f);
            // Snap in the sun's local XY plane, so slow crane shots don't shimmer.
            var lightLook=Quaternion.LookRotation(-sun);
            V lightCoord=Quaternion.Inverse(lightLook)*focus;
            float step=span/1024;
            lightCoord.x=Round(lightCoord.x/step)*step;lightCoord.y=Round(lightCoord.y/step)*step;
            V pivot=lightLook*lightCoord;
            var lightProjection=Matrix4x4.Ortho(-span,span,-span,span,.1f,455);
            var lightVP=MakeVP(lightProjection,pivot+sun*225,lightLook);
            views.Set(projection*CoastVisibility.CameraSpace(eye,aim),
                lightProjection*CoastVisibility.CameraSpace(pivot+sun*225,lightLook),
                eye,look,Atan(half*aspect),inside?null:world.Walls,atSea,
                new V(world.Vessel.x,5,world.Vessel.y),h/(2*half));
            var id=Matrix4x4.identity;
            void Common(MaterialPropertyBlock target)
            {
                Archipelago.BindOuter(target);
                atmosphere.Apply(target);
                if(WatchingSong)song.Bind(target);
                else target.SetVector("_Song",Vector4.zero);
                if(inside)
                {
                    target.SetVector("_Squall",Vector4.zero);
                    target.SetVector("_Breeze",new Vector4(1,0,0,0));
                    target.SetVector("_Vista",new Vector4(journey.Chapter==2?1:0,wind.w,journey.Chapter==2?0:1,0));
                }
                target.SetVector("_Hall",hall);
                target.SetVector("_Dive",new Vector4(reefVisible?1:0,wet,1f/w,1f/h));
                if(reefVisible)
                {
                    target.SetTexture("_FlowBed",reef.Current);
                    target.SetVector("_FlowMap",reef.Map);
                    target.SetVector("_BellLight",BellGarden.Centre(BellGarden.Cell(new Vector2(eye.x,eye.z)),wind.x));
                }
                if(atSea)crossing.Bind(target,voyage.Position);
                else
                {
                    target.SetVector("_Loom",Vector4.zero);target.SetVector("_Weft",Vector4.zero);
                    target.SetVector("_Landfall",Vector4.zero);
                }
                target.SetVector("_EventWave",weaving?crossing.Wave:atSea?voyage.Rescue.Wave:new Vector4(0,0,-1,0));
                target.SetVector("_Impact",atSea?voyage.Contact:Vector4.zero);
                target.SetFloat("_EddyEase",atSea?voyage.Rescue.EddyEase:0);
                target.SetFloat("_CoastRun",1);
                target.SetFloat("_SprayFilm",atSea?voyage.Torrent:0);
                if(atSea && !weaving)RescueScene.Bind(target,voyage.Rescue);
                else target.SetVector("_Rescue",Vector4.zero);
                target.SetVector("_Eye",eye);target.SetVector("_Wind",wind);
                target.SetVector("_Right",aim*V.right*half*aspect);
                target.SetVector("_Up",aim*V.up*half);
                target.SetVector("_Forward",look);
                target.SetTexture("_GrainTex",noise);
            }
            pass.Clear();Common(pass);
            pass.SetVector("_Power",inside?new Vector4(.74f,1,0,.3f):world.Power);pass.SetVector("_Sun",sun);
            pass.SetVector("_Boat",world.Vessel);pass.SetVectorArray("_Wake",tour?flight.Wake:voyage.Wake);
            pass.SetVectorArray("_Beacons",voyage.Stamps);
            pass.SetVector("_Pickup",new Vector4(100,atmosphere.Vista.x,atSea && voyage.Rescue.Won?1:0,atSea?1:0));
            pass.SetVector("_Runner",Vector4.zero);
            pass.SetVector("_Pounce",Vector4.zero);
            pass.SetVector("_Valve",Vector4.zero);
            pass.SetMatrix("_Film",vp);pass.SetMatrix("_LightFilm",lightVP);
            cmd.Clear();
            bool inClouds=!inside && PaintClouds(w,h,eye,t,atmosphere.Squall.x,false);
            if(!inside)
            {
                // Static visibility of the bright southern sky over the bay.
                // Cache this map for both the helm and the port observation view.
                var direction=new V(-.68f,1.12f,-.81f).normalized;
                var harborVP=MakeVP(Matrix4x4.Ortho(-58,58,-46,46,.1f,205),
                    new V(-24,10,54)+direction*102,Quaternion.LookRotation(-direction));
                if(!harborShade || !harborShade.IsCreated())
                {
                    Target(ref harborShade,1536,1280,RenderTextureFormat.RFloat,"harbor skylight");
                    cmd.SetRenderTarget(harborShade);
                    cmd.ClearRenderTarget(true,true,SystemInfo.usesReversedZBuffer?Color.black:Color.white);
                    pass.SetMatrix("_LightFilm",harborVP);
                    pass.SetFloat("_OnShore",1);
                    world.BakeHarbor(cmd,sky,pass);
                    pass.SetMatrix("_LightFilm",lightVP);
                    pass.SetFloat("_OnShore",0);
                }
                pass.SetMatrix("_HarborFilm",harborVP);
                pass.SetTexture("_HarborShade",harborShade);
            }
            void Stamp(Mesh mesh,Matrix4x4 pose,int index)=>cmd.DrawMesh(mesh,pose,sky,0,index,pass);
            void Solids(int index)
            {
                if(inside)world.RenderRoom(stage,index,pass,cmd,sky);
                else world.RenderObjects(index,pass,cmd,sky,views);
                song?.DrawBody(cmd,sky,pass,index);
            }
            cmd.SetRenderTarget(shadows);
            cmd.ClearRenderTarget(true,true,SystemInfo.usesReversedZBuffer?Color.black:Color.white);
            Solids(0);
            if(reefVisible && eye.y<10)reef.Garden(cmd,sky,pass,eye,sun,19,views);
            pass.SetTexture("_Shade",shadows);
            cmd.SetRenderTarget(reflection);cmd.ClearRenderTarget(true,true,Color.clear);
            // Fully submerged viewers sample the transmitted scene, not the mirror.
            if(!submerged || views.Unculled)Solids(1);
            pass.SetTexture("_Mirror",reflection);
            cmd.SetRenderTarget(page);cmd.ClearRenderTarget(true,true,Color.black);
            Solids(3);
            if(reefVisible)reef.Render(cmd,sky,pass,eye,views);
            // Resolve the sky only on uncovered pixels. It must still precede
            // translucent bells and the refraction copy.
            if(!inside)Stamp(quad,id,2);
            if(reefVisible)
            {
                if(!submerged)reef.Bells(cmd,sky,pass,eye,look,wind.x,views);
                // Keep the solid depth attachment. Only copy the colour and signed range.
                cmd.CopyTexture(page,0,0,waterColour,0,0);
                pass.SetTexture("_Below",waterColour);
                cmd.SetRenderTarget(page);
            }
            // The adaptive ocean follows the lens. Shift its dense core towards
            // the boat in close tracking shots; the sampling stays in world space.
            V centre=new V(eye.x,0,eye.z);V hull=new V(world.Vessel.x,0,world.Vessel.y);
            centre=V.Lerp(centre,hull,.57f*(1-SmoothStep(0,1,InverseLerp(24,90,V.Distance(centre,hull)))));
            world.RenderSea(inside?id:Matrix4x4.Translate(centre),pass,cmd,sky,views,
                !inside && atmosphere.Squall.x>=.31f);
            if(!inside && world.Wind.y>.05f && wet<.98f)Stamp(world.Spray,world.Wash,3);
            if(reefVisible && eye.y<1.3f)reef.Air(cmd,sky,pass);
            song?.Spray(cmd,sky,pass);

            Vector4 sunClip=vp*new Vector4(disk.x,disk.y,disk.z,0);
            float inv=.5f/Max(.0001f,sunClip.w);
            float u=.5f+sunClip.x*inv, v=.5f+sunClip.y*inv*(SystemInfo.graphicsUVStartsAtTop?-1:1);
            float visible=Clamp01(Min(Min(u,1-u),Min(v,1-v))*6+.5f)*Clamp01(sunClip.w*3);
            visible*=1-Clamp01(atmosphere.Squall.x+.69f*atmosphere.Vista.x);
            filter.Clear();
            Common(filter);
            if(!inside && pass.GetVector("_CloudBand").y>0)
            {
                filter.SetVector("_CloudBand",pass.GetVector("_CloudBand"));
                filter.SetVector("_CloudMap",pass.GetVector("_CloudMap"));
                filter.SetTexture("_CloudShade",cloudShadows);
                filter.SetVector("_Sun",sun);
            }
            filter.SetVector("_Flare",inside?Vector4.zero:new Vector4(u,v,visible,atmosphere.Vista.x));
            void Filter(RenderTexture input,RenderTexture output,int index,float x,float y)
            {
                filter.SetVector("_SampleStep",new Vector4(x,y,0,0));
                filter.SetTexture("_Source",input);
                cmd.SetRenderTarget(output);cmd.DrawMesh(quad,id,sky,0,index,filter);
            }
            var finalPlate=page;
            if(inClouds)
            {
                Target(ref waterColour,w,h,RenderTextureFormat.ARGBHalf,"sky over sea",0);
                pass.SetTexture("_Source",page);
                cmd.SetRenderTarget(skyVolume);Stamp(quad,id,20);
                pass.SetTexture("_CloudView",skyVolume);
                cmd.SetRenderTarget(waterColour);Stamp(quad,id,22);
                finalPlate=waterColour;
            }
            else if(reefVisible && eye.y<2.3f)
            {
                filter.SetVector("_Boat",world.Vessel);filter.SetVector("_Sun",sun);
                filter.SetTexture("_Shade",shadows);filter.SetMatrix("_LightFilm",lightVP);
                Filter(page,waterColour,17,1f/w,1f/h);
                // Underwater the background and its shafts must be attenuated
                // before adding the transparent bodies. Keep the original depth
                // attachment so a ray, a rock or the hull can still occlude them.
                if(submerged)
                {
                    cmd.SetRenderTarget(waterColour,page);
                    reef.Bells(cmd,sky,pass,eye,look,wind.x,views);
                }
                finalPlate=waterColour;
            }
            Filter(finalPlate,veil,5,1f/veil.width,1f/veil.height);
            Filter(veil,scratch,6,1.28f/veil.width,0);
            Filter(scratch,veil,6,0,1.28f/veil.height);
            var before=RenderTexture.active;
            Graphics.ExecuteCommandBuffer(cmd);
            RenderTexture.active=before;
            uniforms.Clear();Common(uniforms);
            if(inClouds)
            {
                uniforms.SetFloat("_AboveDeck",1);
                uniforms.SetTexture("_CloudView",skyVolume);
            }
            if(weaving && crossing.Released && !crossed)
                uniforms.SetFloat("_DawnFade",SmoothStep(0,1,(crossing.Finale-8.34f)/.66f));
            bool cinematic=weaving && (crossing.InShot || crossing.TimeHere<3.3f) && !session.chart && !session.paused;
            bool meter=atSea && !views.Inspect && !session.hideHud && !journey.Active && !cinematic && ((!session.reef.Engaged && !session.ViewingPort) || session.chart);
            uniforms.SetFloat("_Iris",journey?.Curtain??0);
            uniforms.SetFloat("_Bars",inside?stage.Camera.Bars:cinematic?crossing.Letterbox:0);
            uniforms.SetVector("_Vessel",world.Vessel);
            uniforms.SetVector("_Meter",new Vector4(world.Power.x,world.Power.y,atSea?world.Power.z:0,meter?1:0));
            uniforms.SetVectorArray("_Stamps",voyage.Stamps);
            uniforms.SetVector("_Compass",new Vector4(voyage.Wind.x,voyage.Wind.y,
                meter?SmoothStep(0,1,session.panel.MapOpen):0,-1));
            uniforms.SetTexture("_Page",finalPlate);
            uniforms.SetTexture("_Veil",veil);
            uniforms.SetVector("_Pixel",new Vector4(1f/w,1f/h,w,h));
            canvas.SetPropertyBlock(uniforms);
        }

        static Matrix4x4 MakeVP(Matrix4x4 proj,V eye,Quaternion look)
        {
            return GL.GetGPUProjectionMatrix(proj,true)*Matrix4x4.Scale(new V(1,1,-1))*Matrix4x4.TRS(eye,look,V.one).inverse;
        }
        static void Free(Object o)
        {
            if(!o)return;
            if(Application.isPlaying)Destroy(o);else DestroyImmediate(o);
        }
        void OnDisable()
        {
            CloseCard();
            if(ownsPipeline && QualitySettings.renderPipeline==coursePipeline)QualitySettings.renderPipeline=previous;
            ownsPipeline=false;
            if(canvas)canvas.SetPropertyBlock(null);
            session?.Dispose();session=null;
            land?.Dispose();land=null;Run=null;OnLand=false;
            Free(relief);Free(halo);relief=halo=null;
            world?.Dispose();world=null;
            reef?.Dispose();reef=null;
            ReleaseClouds();
            song?.Dispose();song=null;watch=Watch.None;
            Free(waterColour);waterColour=null;
            Free(harborShade);harborShade=null;
            cmd?.Release();cmd=null;
            Free(sky);Free(noise);Free(page);Free(reflection);Free(shadows);Free(veil);Free(scratch);
            page=reflection=shadows=veil=scratch=null;sky=null;noise=null;
        }
    }
}
