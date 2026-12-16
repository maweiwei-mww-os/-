using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

using ShaderLabCourse.Showcase.TradeWind;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector3;

namespace ShaderLabCourse.Showcase
{
    /// <summary>Trade Wind. The original camera and Quad present the printed, depth-outlined frame.</summary>
    [ExecuteAlways, RequireComponent(typeof(MeshRenderer))]
    public sealed class TidalEye : MonoBehaviour
    {
        public Camera view;
        public Shader skyShader;
        // Keep the original film mix dormant. Runtime music uses the synchronized chamber score.
        [HideInInspector] public AudioClip soundtrack;
        public UniversalRenderPipelineAsset coursePipeline;
        [Range(512,3072)] public int skyResolution=1920;
        [Range(0,2)] public float speed=1;
        [Range(0,24)] public float stillTime=2;

        RenderPipelineAsset previous;
        bool ownsPipeline;
        Material sky;
        RenderTexture page, reflection, shadows;
        MaterialPropertyBlock uniforms, pass;
        MeshRenderer canvas;
        Texture2D noise;
        CommandBuffer cmd;
        Mesh harbor, clipper, gull, ocean, buoys, spray, quad, islands, mill, rose, sparks;
        MarineLife marine;
        Voyage voyage;
        TideJourney journey;
        TideScore score;
        SeaSound surf;
        RescueScene rescueScene;
        WindGarden garden;
        Mesh waystone;
        SailingPanel panel;
        float distance, orbit, elevation, dusk, night;
        int cameraMode, daylight;
        bool paused, hideHud, chart, uiDrag;
        V pointer;
        readonly System.Collections.Generic.List<(Mesh mesh,Matrix4x4 transform)> fauna =
            new System.Collections.Generic.List<(Mesh,Matrix4x4)>(32);
        System.Action<Mesh,Matrix4x4> putAnimal;

        void OnEnable()
        {
            voyage=new Voyage(Application.IsPlaying(gameObject));
            journey=new TideJourney(Application.IsPlaying(gameObject));
            if(Application.IsPlaying(gameObject)) score=new TideScore(transform);
            if(Application.IsPlaying(gameObject)) surf=new SeaSound(transform);
            panel=new SailingPanel();
            putAnimal=(mesh,matrix)=>fauna.Add((mesh,matrix));
            SetView(0);
            paused=hideHud=chart=false;
            dusk=night=daylight=0;
            if(Application.IsPlaying(gameObject) && coursePipeline)
            {
                previous=QualitySettings.renderPipeline;
                QualitySettings.renderPipeline=coursePipeline;
                ownsPipeline=true;
            }
        }

        void SetView(int mode)
        {
            cameraMode=mode;
            orbit=mode==0?43:0;
            elevation=mode==0?4.5f:mode==1?16:72;
            distance=mode==0?35.5f:mode==1?37:88;
        }

        // A repeatable lattice is generated once. No imported art, frames or look-up tables.
        void Init()
        {
            if (!canvas) canvas = GetComponent<MeshRenderer>();
            if (uniforms == null) uniforms = new MaterialPropertyBlock();
            if (!sky) sky = new Material(skyShader) { hideFlags = HideFlags.HideAndDontSave };
            if (noise) return;
            cmd=new CommandBuffer{name="Trade Wind / shadow, mirror, inks"};
            pass=new MaterialPropertyBlock();
            quad=GetComponent<MeshFilter>().sharedMesh;
            var builder=new InkMesh(); Harbor.Build(builder); harbor=builder.Bake("Port Ember");
            builder=new InkMesh(); Clipper.Build(builder); clipper=builder.Bake("The Swallow");
            ocean=SeaLife.Ocean(); gull=SeaLife.Gull(); buoys=SeaLife.Buoys(); spray=SeaLife.Spray();
            builder=new InkMesh(); Archipelago.Build(builder); islands=builder.Bake("Windward Isles");
            mill=Archipelago.MillSails();
            rose=WindRose.Create();
            waystone=TideProps.Waystone();
            sparks=WindRose.Sparks();
            marine=new MarineLife();
            rescueScene=new RescueScene();
            noise = new Texture2D(256, 256, TextureFormat.RGBA32, false, true)
            {
                name = "Tidal Eye / random lattice", hideFlags = HideFlags.HideAndDontSave,
                filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Repeat
            };
            var rng = new System.Random(739931);
            var data = new byte[256 * 256 * 4];
            rng.NextBytes(data);
            noise.LoadRawTextureData(data);
            noise.Apply(false, true);
        }


        static bool Down(KeyCode primary,KeyCode alternate)
            => Input.GetKey(primary) || Input.GetKey(alternate);
        static bool Tap(KeyCode primary,KeyCode alternate)
            => Input.GetKeyDown(primary) || Input.GetKeyDown(alternate);

        void LateUpdate()
        {
            if(!view || !skyShader) return;
            bool playing=Application.IsPlaying(gameObject);
            if(playing)
            {
                float dt=Min(.12f,Time.deltaTime)*speed;
                var action=Input.GetMouseButtonDown(0)?TideOverlay.Hit(journey,voyage,paused,chart,hideHud):TideAction.None;
                panel.Respond(action,journey,chart);
                journey.Update(dt,view.aspect,action);
                score?.Mix(journey,voyage,paused || chart,Time.unscaledDeltaTime,action);
                var weather=voyage.Weather;
                var mission=voyage.Rescue;
                if(journey.Trail.Active)
                    surf?.Mix(Time.unscaledDeltaTime,!paused && !score.Muted,journey.Trail.Gliding?.47f:.1f,0,0,0);
                else surf?.Mix(Time.unscaledDeltaTime,!paused && !chart && !journey.Active && !score.Muted,
                    weather.Storm,weather.Rain,voyage.Speed,weather.Flash);
                if(journey.Active)
                {
                    RenderAt(journey.InRoom?journey.Clock:voyage.Clock,view.aspect);
                    return;
                }
                if(Input.GetKeyDown(KeyCode.P) || action==TideAction.Resume) paused=!paused;
                if(Input.GetKeyDown(KeyCode.T)) daylight=(daylight+1)%3;
                if(Input.GetKeyDown(KeyCode.H)){hideHud=!hideHud;chart=false;}
                var trail=journey.Trail;
                if(!trail.Active && !mission.Active && !paused && !chart && (Input.GetKeyDown(KeyCode.L) || action==TideAction.Land))
                {
                    trail.Begin();
                    hideHud=false;
                }
                if(trail.Active)
                {
                    if(action==TideAction.Leave || Input.GetKeyDown(KeyCode.B) || Input.GetKeyDown(KeyCode.Escape))
                    {
                        trail.Exit();
                        paused=hideHud=false;
                        RenderAt(voyage.Clock,view.aspect);
                    }
                    else
                    {
                        Walk(trail,action,dt);
                        RenderAt(trail.Age,view.aspect);
                    }
                    return;
                }
                if(Input.GetKeyDown(KeyCode.M) || action==TideAction.Map || (chart && Input.GetKeyDown(KeyCode.Escape)))
                {chart=!chart;hideHud=false;}
                if(action>=TideAction.Chapter1 && action<=TideAction.Chapter3) chart=paused=false;
                if(Input.GetKeyDown(KeyCode.C) || action==TideAction.Camera) SetView((cameraMode+1)%3);
                if(Input.GetKeyDown(KeyCode.F)) SetView(1);
                if(!paused && !chart && !mission.Active && (Input.GetKeyDown(KeyCode.Y) || action==TideAction.Weather))
                    weather.Cycle();
                bool retry=mission.Active && (Input.GetKeyDown(KeyCode.R) || action==TideAction.Again);
                if(!paused && !chart && (retry || (!mission.Active && (action==TideAction.Rescue || Input.GetKeyDown(KeyCode.J)))))
                {
                    voyage.AnswerCall();
                    SetView(1); elevation=22;distance=44;hideHud=false;
                }
                else if((!mission.Active && Input.GetKeyDown(KeyCode.R)) || action==TideAction.Leave ||
                    (mission.Active && !chart && Input.GetKeyDown(KeyCode.B)))
                {
                    voyage.ReturnToPort(!mission.Active && Down(KeyCode.LeftShift,KeyCode.RightShift));
                    SetView(0);
                    paused=chart=hideHud=false;
                }
                if(Input.GetMouseButtonDown(0) || Input.GetMouseButtonDown(1))
                {pointer=Input.mousePosition;uiDrag=action!=TideAction.None;}
                if(!chart && !uiDrag && (Input.GetMouseButton(0) || Input.GetMouseButton(1)))
                {
                    var delta=(Input.mousePosition-pointer)/Max(1,Screen.height);
                    orbit-=155*delta.x;
                    elevation=Clamp(elevation-100*delta.y,-13,86);
                    pointer=Input.mousePosition;
                }
                if(!chart) distance=Clamp(distance*Exp(-.096f*Input.mouseScrollDelta.y),13,113);
                dusk=MoveTowards(dusk,daylight==1?1:0,dt*.56f);
                night=MoveTowards(night,daylight==2?1:0,dt*.56f);
                if(!paused && !chart)
                {
                    int wheel=(Down(KeyCode.A,KeyCode.LeftArrow)?1:0)-(Down(KeyCode.D,KeyCode.RightArrow)?1:0);
                    int trim=(Down(KeyCode.W,KeyCode.UpArrow)?1:0)-(Down(KeyCode.S,KeyCode.DownArrow)?1:0);
                    int trimTap=(Tap(KeyCode.W,KeyCode.UpArrow)?1:0)-(Tap(KeyCode.S,KeyCode.DownArrow)?1:0);
                    int wheelTap=(Tap(KeyCode.A,KeyCode.LeftArrow)?1:0)-(Tap(KeyCode.D,KeyCode.RightArrow)?1:0);
                    if(!mission.Ended && mission.Phase!=RescueStep.Guard) voyage.Nudge(trimTap,wheelTap);
                    if(action==TideAction.Ping || Input.GetKeyDown(KeyCode.E))mission.Ping(voyage.Position);
                    var previousPhase=mission.Phase;
                    voyage.Advance(dt,trim,wheel,Input.GetKeyDown(KeyCode.Space));
                    int cue=mission.TakeCue();
                    if(cue>0)surf?.Cue(cue);
                    if(!mission.Active) journey.CheckSea(voyage,action);
                    else if(previousPhase!=mission.Phase && mission.Phase==RescueStep.Guard)
                    {
                        SetView(1); elevation=26; distance=49;
                    }
                    if(mission.Ended) hideHud=false;
                    if(journey.Active) hideHud=false;
                }
            }
            RenderAt(playing?voyage.Clock:stillTime,view.aspect);
        }

        void Walk(CliffRun trail,TideAction action,float dt)
        {
            if(paused)return;
            if(Input.GetKeyDown(KeyCode.R) || action==TideAction.Again)trail.Begin();
            if(Input.GetKeyDown(KeyCode.F))trail.ResetView();
            if(Input.GetMouseButtonDown(0) || Input.GetMouseButtonDown(1))
            {pointer=Input.mousePosition;uiDrag=action!=TideAction.None;}
            if(!uiDrag && (Input.GetMouseButton(0) || Input.GetMouseButton(1)))
            {
                var delta=(Input.mousePosition-pointer)/Max(1,Screen.height);
                trail.ViewYaw+=delta.x*176;
                trail.Pitch=Clamp(trail.Pitch+delta.y*105,-6,68);
                pointer=Input.mousePosition;
            }
            trail.Distance=Clamp(trail.Distance*Exp(-.095f*Input.mouseScrollDelta.y),6,24);
            int x=(Down(KeyCode.D,KeyCode.RightArrow)?1:0)-(Down(KeyCode.A,KeyCode.LeftArrow)?1:0);
            int z=(Down(KeyCode.W,KeyCode.UpArrow)?1:0)-(Down(KeyCode.S,KeyCode.DownArrow)?1:0);
            trail.Tick(dt,new Vector2(x,z),Input.GetKeyDown(KeyCode.Space),Input.GetKey(KeyCode.Space),
                Input.GetKeyDown(KeyCode.E) || action==TideAction.Ping);
            var cue=trail.TakeSound();
            if(cue>0)surf?.Cue(cue);
            if(trail.Ended)hideHud=false;
            night=MoveTowards(night,daylight==2?1:0,dt*.56f);
            dusk=MoveTowards(dusk,daylight==1?1:0,dt*.56f);
        }

        void OnGUI()
        {
            if(!Application.IsPlaying(gameObject) || panel==null || Event.current.type!=EventType.Repaint) return;
            panel.Draw(voyage,paused,chart,hideHud,journey,score);
        }

        // Reference height for calm water. The hull below samples the current sea state.
        public static float Swell(float x,float z,float t)
            => SeaSwell.Height(x,z,t,0);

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
            if(voyage.Rescue.Phase==RescueStep.Guard || voyage.Rescue.Won)
            {
                float f=voyage.Rescue.Won?1:SmoothStep(0,1,Clamp01(voyage.Rescue.Age/1.2f));
                var centre=Lifeline.Refuge;
                V focus=new V(centre.x,3,centre.y);
                float angle=voyage.Heading+orbit*Deg2Rad+1.07f+.32f*Sin(.48f*voyage.Clock);
                float lift=voyage.Rescue.Won?Lerp(26,11,SmoothStep(0,1,voyage.Rescue.Age/1.6f)):26;
                var radial=new V(Cos(angle),0,Sin(angle));
                eye=V.Lerp(eye,focus-radial*Clamp(distance,40,78)+V.up*lift,f);
                target=V.Lerp(target,focus,f);
            }
            aim=Quaternion.LookRotation(target-eye,V.up);
            fov=Clamp(39.5f*Max(1,1.22f/aspect)+SmoothStep(0,1,voyage.Boost)*3,32,98);
        }

        static void Target(ref RenderTexture rt,int w,int h,RenderTextureFormat fmt,string label)
        {
            if(rt && rt.width==w && rt.height==h)return;
            Free(rt);
            rt=new RenderTexture(w,h,24,fmt,RenderTextureReadWrite.Linear)
            {
                hideFlags=HideFlags.HideAndDontSave, name="Trade Wind / "+label,
                wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Bilinear
            };
            rt.Create();
        }

        public void RenderAt(float t,float aspect)
        {
            if (!view || !skyShader) return;
            Init();
            aspect=Clamp(aspect,.3f,4);
            int w=Clamp(skyResolution,512,3072);
            int h=Min(3072,RoundToInt(w/aspect));
            w=Min(w,RoundToInt(h*aspect));
            Target(ref page,w,h,RenderTextureFormat.ARGBHalf,"key plate");
            Target(ref reflection,w/2,h/2,RenderTextureFormat.ARGB32,"reflections");
            Target(ref shadows,2048,2048,RenderTextureFormat.RFloat,"sun");
            float x=voyage.Position.x, z=voyage.Position.y;
            float yaw=-voyage.Heading*Rad2Deg;
            var origin=new V(x,0,z);
            var dir=new V(voyage.Forward.x,0,voyage.Forward.y);
            var weather=voyage.Weather;
            var mission=voyage.Rescue;
            float Surface(float ahead,float side=0)
            {
                float sx=x+dir.x*ahead-dir.z*side,sz=z+dir.z*ahead+dir.x*side;
                return SeaSwell.Height(sx,sz,t,weather.Storm)+(mission.Phase==RescueStep.Home?
                    SeaSwell.EddyHeight(sx,sz,mission.EddyA,mission.EddyB):0);
            }
            float bow=Surface(3),stern=Surface(-3);
            var boat=new V(x,Surface(0)*.75f+(bow+stern)*.125f+.045f,z);
            float pitch=(bow-stern)*7.75f;
            float leeway=voyage.Wind.y*dir.x-voyage.Wind.x*dir.z;
            float heel=Clamp((Surface(0,-1.45f)-Surface(0,1.45f))*10.5f+
                (leeway*(6+weather.Gust*7)+voyage.Rudder*7)*Clamp01(voyage.Speed/9),-23,23);
            var rot=Quaternion.Euler(0,yaw,0)*Quaternion.Euler(heel,0,pitch);
            var hull=Matrix4x4.TRS(boat,rot,V.one);
            HelmView(origin,dir,aspect,out V eye,out Quaternion aim,out float fov);
            var trail=journey.Trail;
            bool ashore=trail.Active;
            if(ashore)
            {
                if(garden==null)garden=new WindGarden();
                origin=trail.Foot;origin.y=0;
                var aimPoint=trail.Foot+V.up*2.18f;
                float angle=trail.ViewYaw;
                var dolly=Quaternion.Euler(trail.Pitch,angle,0)*V.forward;
                eye=aimPoint-dolly*trail.Distance;
                eye.y=Max(2.6f,eye.y);
                aim=Quaternion.LookRotation(aimPoint-eye);
                fov=Clamp((trail.Gliding?56:49)*Max(1,1.24f/aspect),48,94);
            }
            var look=aim*V.forward;
            weather.Look=Atan2(look.z,look.x);
            var vp=MakeVP(Matrix4x4.Perspective(fov,aspect,.22f,630),eye,aim);
            float half=Tan(fov*.5f*Deg2Rad);
            var sun=new V(.64f,.91f-.43f*dusk,-.43f).normalized;
            V pivot=new V(Round(x/2)*2,4,Round(z/2)*2);
            if(ashore)pivot=trail.Foot;
            var stage=journey.Stage;
            bool inside=stage!=null;
            Vector4 hall=Vector4.zero;
            if(inside)
            {
                origin=pivot=V.zero;
                eye=stage.Camera.Eye;
                aim=stage.Camera.Look;
                vp=MakeVP(stage.Camera.Projection,eye,aim);
                sun=new V(-.36f,.92f,-.46f).normalized;
                hall=new Vector4(journey.Chapter+1,journey.Board.Size*3,journey.Reveal,journey.Gate);
            }
            var lightVP=MakeVP(Matrix4x4.Ortho(-61,61,-61,61,.1f,245),pivot+sun*120,Quaternion.LookRotation(-sun));
            var id=Matrix4x4.identity;
            var wind=new Vector4(t,ashore?0:voyage.Speed/12,voyage.Rudder,dusk);
            var vessel=ashore?new Vector4(trail.Position.x,trail.Position.y,0,1):new Vector4(x,z,dir.x,dir.z);
            var powers=new Vector4(voyage.Canvas,voyage.Charge,Clamp01(voyage.Boost),leeway);
            pass.Clear();
            var squall=inside || ashore?Vector4.zero:new Vector4(weather.Storm,weather.Rain,weather.Mist,weather.Flash);
            pass.SetVector("_Runner",ashore?new Vector4(trail.Foot.y,1,trail.Pulse,trail.Hurt):Vector4.zero);
            pass.SetVector("_Pounce",new Vector4(trail.Aim.x,trail.Aim.y,trail.Telegraph,trail.Floor));
            var breeze=new Vector4(voyage.Wind.x,voyage.Wind.y,weather.Gust,weather.Bolt);
            pass.SetVector("_Squall",squall);
            pass.SetVector("_Breeze",breeze);
            RescueScene.Bind(pass,mission);
            pass.SetVector("_Hall",hall);
            pass.SetVector("_Valve",Vector4.zero);
            pass.SetVector("_Wind",wind);
            pass.SetVector("_Power",powers);
            pass.SetVector("_Pickup",new Vector4(voyage.TimeSinceStamp,night,voyage.Count==5?1:0,0));
            pass.SetVectorArray("_Wake",voyage.Wake);
            pass.SetVectorArray("_Beacons",voyage.Stamps);
            pass.SetVector("_Boat",vessel);
            pass.SetVector("_Eye",eye);pass.SetVector("_Sun",sun);
            pass.SetVector("_Right",aim*V.right*half*aspect);
            pass.SetVector("_Up",aim*V.up*half);
            pass.SetVector("_Forward",aim*V.forward);
            pass.SetMatrix("_Film",vp);
            pass.SetMatrix("_LightFilm",lightVP);
            pass.SetTexture("_GrainTex",noise);
            cmd.Clear();
            void Stamp(Mesh mesh,Matrix4x4 model,int shaderPass)
            {
                cmd.DrawMesh(mesh,model,sky,0,shaderPass,pass);
            }
            var millPose=Archipelago.MillPose(t);
            fauna.Clear();
            if(ashore)garden.Populate(trail,putAnimal);
            else if(!inside && !mission.Active) marine.Draw(t,origin,dir,putAnimal);
            if(!inside && mission.Active)rescueScene.Draw(voyage,t,marine,putAnimal);
            void Solids(int shaderPass)
            {
                if(inside)
                {
                    pass.SetFloat("_OnShore",0);
                    foreach(var item in stage.Parts)
                    {
                        pass.SetVector("_Valve",item.Valve);
                        Stamp(item.Mesh,item.Model,shaderPass);
                    }
                    pass.SetVector("_Valve",Vector4.zero);
                    pass.SetFloat("_OnShore",-1);
                    Stamp(clipper,stage.Hull,shaderPass);
                    pass.SetFloat("_OnShore",0);
                    return;
                }
                pass.SetFloat("_OnShore",1);
                if(ashore)
                {
                    Stamp(garden.Ruins,id,shaderPass);
                    pass.SetFloat("_OnShore",0);
                    foreach(var piece in fauna)Stamp(piece.mesh,piece.transform,shaderPass);
                    return;
                }
                Stamp(harbor,id,shaderPass);
                Stamp(islands,id,shaderPass);
                Stamp(mill,millPose,shaderPass);
                pass.SetFloat("_OnShore",0);
                if(!mission.Active && journey.Beacon>=0)
                {
                    var b=voyage.Stamps[journey.Beacon];
                    var centre=new V(b.x,0,b.y);
                    float yawGate=journey.Beacon==0?90:journey.Beacon==2?0:58;
                    Stamp(waystone,Matrix4x4.TRS(centre,Quaternion.Euler(0,yawGate,0),V.one),shaderPass);
                }
                Stamp(buoys,id,shaderPass);
                pass.SetFloat("_OnShore",-1);
                Stamp(clipper,hull,shaderPass);
                pass.SetFloat("_OnShore",0);
                foreach(var actor in fauna) Stamp(actor.mesh,actor.transform,shaderPass);
                if(shaderPass==0 || mission.Active) return;
                for(int i=0;i<voyage.Stamps.Length;i++)
                {
                    Vector4 stamp=voyage.Stamps[i];
                    var point=new V(stamp.x,3.8f+.48f*Sin(2*t+i),stamp.y);
                    if(stamp.z>0)
                    {
                        if(i==voyage.Last && voyage.TimeSinceStamp<1.42f && shaderPass==3)
                            Stamp(sparks,Matrix4x4.Translate(point),3);
                        continue;
                    }
                    V toEye=eye-point;
                    var facing=Quaternion.LookRotation(toEye,V.up)*Quaternion.Euler(0,21*Sin(t*1.8f+i),-t*22);
                    Stamp(rose,Matrix4x4.TRS(point,facing,V.one),shaderPass);
                }
            }
            cmd.SetRenderTarget(shadows);
            cmd.ClearRenderTarget(true,true,SystemInfo.usesReversedZBuffer ? Color.black : Color.white);
            Solids(0);
            pass.SetTexture("_Shade",shadows);
            cmd.SetRenderTarget(reflection);
            cmd.ClearRenderTarget(true,true,inside?new Color(.99f,.79f,.59f,0):Color.clear);
            Solids(1);
            pass.SetTexture("_Mirror",reflection);
            cmd.SetRenderTarget(page);
            cmd.ClearRenderTarget(true,true,Color.black);
            if(!inside) Stamp(quad,id,2);
            Solids(3);
            for(int i=0;!inside && i<12-10*weather.Storm;i++)
            {
                float phase=i*23.173f;
                float a=t*(.16f+.024f*(i%4))+phase;
                float radius=15+2.8f*i;
                var flight=origin+new V(radius*Sin(a),12+i*.84f+2*Cos(.78f*t+phase),radius*Cos(a));
                var direction=Quaternion.Euler(21*Sin(phase+t),a*Rad2Deg,9*Cos(.78f*t+phase));
                Stamp(gull,Matrix4x4.TRS(flight,direction,V.one*(i<3?.91f:.72f+.25f*Sin(phase))),3);
            }
            Stamp(ocean,Matrix4x4.Translate(origin),4);
            if(!inside && !ashore && voyage.Speed>.6f) Stamp(spray,Matrix4x4.TRS(boat,Quaternion.Euler(0,yaw,0),V.one),3);
            var active=RenderTexture.active;
            Graphics.ExecuteCommandBuffer(cmd);
            RenderTexture.active=active;
            uniforms.SetTexture("_Page",page);
            uniforms.SetTexture("_GrainTex",noise);
            uniforms.SetVector("_Pixel",new Vector4(1f/w,1f/h,w,h));
            uniforms.SetVector("_Wind",wind);
            uniforms.SetVector("_Squall",squall);
            uniforms.SetVector("_Breeze",breeze);
            uniforms.SetVector("_Eye",eye);
            uniforms.SetVector("_Right",aim*V.right*half*aspect);
            uniforms.SetVector("_Up",aim*V.up*half);
            uniforms.SetVector("_Forward",look);
            RescueScene.Bind(uniforms,mission);
            uniforms.SetVector("_Hall",hall);
            uniforms.SetFloat("_Iris",journey.Curtain);
            uniforms.SetFloat("_Bars",inside?stage.Camera.Bars:0);
            uniforms.SetVector("_Vessel",vessel);
            uniforms.SetVector("_Meter",new Vector4(powers.x,powers.y,ashore?0:powers.z,
                !hideHud && !journey.Active && !ashore && Application.IsPlaying(gameObject)?1:0));
            uniforms.SetVectorArray("_Stamps",voyage.Stamps);
            uniforms.SetVector("_Compass",new Vector4(voyage.Wind.x,voyage.Wind.y,SmoothStep(0,1,panel.MapOpen),journey.Beacon));
            canvas.SetPropertyBlock(uniforms);
        }

        static Matrix4x4 MakeVP(Matrix4x4 proj,V eye,Quaternion look)
        {
            return GL.GetGPUProjectionMatrix(proj,true)*Matrix4x4.Scale(new V(1,1,-1))*Matrix4x4.TRS(eye,look,V.one).inverse;
        }

        static void Free(Object obj)
        {
            if(!obj)return;
            if(Application.isPlaying)Destroy(obj);else DestroyImmediate(obj);
        }

        void OnDisable()
        {
            if(ownsPipeline && QualitySettings.renderPipeline==coursePipeline) QualitySettings.renderPipeline=previous;
            ownsPipeline=false;
            if(canvas)canvas.SetPropertyBlock(null);
            marine?.Dispose();marine=null;
            journey?.Dispose();journey=null;
            score?.Dispose();score=null;
            surf?.Dispose();surf=null;
            rescueScene?.Dispose();rescueScene=null;
            garden?.Dispose();garden=null;
            Free(waystone);
            panel?.Dispose();panel=null;
            fauna.Clear();
            Free(islands);Free(mill);Free(rose);Free(sparks);
            cmd?.Release();cmd=null;
            Free(sky);Free(noise);Free(page);Free(reflection);Free(shadows);
            Free(harbor);Free(clipper);Free(ocean);Free(gull);Free(buoys);Free(spray);
            page=reflection=shadows=null;sky=null;noise=null;
        }
    }
}
