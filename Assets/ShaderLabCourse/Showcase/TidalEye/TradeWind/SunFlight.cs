using UnityEngine;
using UnityEngine.Rendering;
using ShaderLabCourse.Showcase.TradeWind;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector3;

namespace ShaderLabCourse.Showcase
{
    public sealed partial class TidalEye
    {
        internal SunRun Run {get;private set;}
        internal bool OnLand {get;private set;}
        internal bool PreviewRun {get;set;}
        const string SunKey="ShaderLabCourse.TradeWind.Dawn.best.v1";
        int recordSun;
        float sunrise;
        bool crossed;
        SunStage land;
        RenderTexture relief,halo;
        internal bool PortraitView {get;private set;}
        float portraitYaw,portraitHeight,portraitDistance;
        V dragStart;
        internal void SetPortrait(bool enable,float angle=157,float zoom=4.7f)
        {
            PortraitView=enable;
            portraitYaw=angle;portraitHeight=.27f;portraitDistance=zoom;
        }
        void StartDawn()
        {
            Run=new SunRun();
            SetPortrait(false);
            OnLand=true;crossed=false;PreviewRun=false;sunrise=0;
            recordSun=PlayerPrefs.GetInt(SunKey,0);
        }
        internal void ChangeCoast()
        {
            session.reef.Surface(true);
            session.LookAtPort(false);
            OnLand=!OnLand;
            SetPortrait(false);
            if(!OnLand)
            {
                crossed=session.passage.Released;
                if((Run.Started || Run.OnFoot) && !Run.Won)Run.Paused=true;
            }
        }
        internal void EnterReef()
        {
            // Only a direct first launch starts in sunlight. Returning from the
            // cliffs later keeps the existing sea clock and any lighting override.
            if(session.Clock<=.001f)session.reef.MorningStart=true;
            ChangeCoast();
        }
        bool UpdateDawn(float dt)
        {
            var passage=session.passage;
            if(!OnLand && !passage.Released)crossed=false;
            if(!OnLand && passage.Released && !passage.InShot && !crossed && session.CanTour)
            {
                crossed=true;
                ChangeCoast();Run.Reset();sunrise=1;
            }
            else if(OnLand && (Input.GetKeyDown(KeyCode.V) || Input.GetKeyDown(KeyCode.G) || Input.GetKeyDown(KeyCode.O)) && session.CanTour)EnterReef();
            else if(Input.GetKeyDown(KeyCode.B) && (OnLand || session.CanTour))ChangeCoast();
            if(!OnLand)return false;
            sunrise=MoveTowards(sunrise,0,dt*1.4f);
            if(!PreviewRun)
            {
                bool Key(KeyCode key,KeyCode alt)=>Input.GetKey(key) || Input.GetKey(alt);
                if(Input.GetKeyDown(KeyCode.H))Run.Hidden=!Run.Hidden;
                if(Input.GetKeyDown(KeyCode.C) && (!Run.Started || Run.Paused || Run.Won))SetPortrait(!PortraitView);
                if(PortraitView)
                {
                    if(Input.GetMouseButtonDown(0))dragStart=Input.mousePosition;
                    if(Input.GetMouseButton(0))
                    {
                        V offset=(Input.mousePosition-dragStart)/Max(1,Screen.height);
                        portraitYaw+=offset.x*210;
                        portraitHeight=Clamp(portraitHeight+offset.y*5,-.89f,3.8f);
                        dragStart=Input.mousePosition;
                    }
                    portraitDistance=Clamp(portraitDistance*Exp(-Input.mouseScrollDelta.y*.105f),1.44f,6.7f);
                    if(Key(KeyCode.W,KeyCode.UpArrow) || Input.GetKeyDown(KeyCode.R) ||
                        Input.GetKeyDown(KeyCode.P) || Input.GetKeyDown(KeyCode.Escape))SetPortrait(false);
                }
                if(Input.GetKeyDown(KeyCode.P) || Input.GetKeyDown(KeyCode.Escape))Run.Paused=!Run.Paused;
                if(Input.GetKeyDown(KeyCode.R))Run.Reset();
                if(!PortraitView && Input.GetKeyDown(KeyCode.F))Run.ToggleBoard();
                if(Run.OnFoot && !Run.Paused && !PortraitView)
                {
                    if(Input.GetMouseButtonDown(1))dragStart=Input.mousePosition;
                    if(Input.GetMouseButton(1))
                    {
                        V drag=(Input.mousePosition-dragStart)/Max(1,Screen.height);
                        Run.Orbit=DeltaAngle(0,Run.Orbit+drag.x*202);
                        Run.OrbitPitch=Clamp(Run.OrbitPitch-drag.y*101,-17,35);
                        dragStart=Input.mousePosition;
                    }
                }
                float turn=(Key(KeyCode.D,KeyCode.RightArrow)?1:0)-(Key(KeyCode.A,KeyCode.LeftArrow)?1:0);
                float gas=(Key(KeyCode.W,KeyCode.UpArrow)?1:0)-(Key(KeyCode.S,KeyCode.DownArrow)?1:0);
                bool finished=Run.Won;
                if(PortraitView)Run.Advance(dt*speed,0,0,false,false,false,false);
                else Run.Advance(dt*speed,gas,turn,Input.GetKeyDown(KeyCode.Space),Input.GetKey(KeyCode.Space),
                    Key(KeyCode.LeftShift,KeyCode.RightShift),Input.GetKeyDown(KeyCode.E),Input.GetKeyDown(KeyCode.Q));
                if(!finished && Run.Won && Run.Score>recordSun)
                {
                    recordSun=Run.Score;
                    PlayerPrefs.SetInt(SunKey,recordSun);
                    PlayerPrefs.Save();
                }
            }
            session.CanyonSound(dt,Run);
            DrawLand(Run);
            return true;
        }
        void DrawLand(SunRun r)
        {
            Init(false);
            if(land==null)land=new SunStage();
            land.Arrange(r);
            float aspect=Clamp(view.aspect,.3f,4);
            int w=Clamp(skyResolution,512,3072);
            int h=Min(3072,RoundToInt(w/aspect));w=Min(w,RoundToInt(h*aspect));
            Target(ref page,w,h,RenderTextureFormat.ARGBHalf,"moon grove");
            Target(ref shadows,2048,2048,RenderTextureFormat.RFloat,"sun");
            Target(ref veil,w/4,h/4,RenderTextureFormat.ARGBHalf,"pollen",0);
            Target(ref scratch,w/4,h/4,RenderTextureFormat.ARGBHalf,"blur",0);
            Target(ref halo,w/8,h/8,RenderTextureFormat.ARGBHalf,"halation",0);
            bool bake=!relief || !relief.IsCreated();
            if(bake)
            {
                Free(relief);
                relief=new RenderTexture(1024,1024,0,RenderTextureFormat.ARGB32,RenderTextureReadWrite.Linear)
                {
                    hideFlags=HideFlags.HideAndDontSave,name="Trade Wind / fracture normals",
                    wrapMode=TextureWrapMode.Repeat,filterMode=FilterMode.Trilinear,
                    anisoLevel=4,useMipMap=true,autoGenerateMips=false
                };
                relief.Create();
            }
            float z=r.Z,t=r.Time,air=SmoothStep(0,1,Max(0,r.Alt)/8);
            float pace=r.Speed/41,win=SmoothStep(0,1,r.FinishAge*.37f);
            float dir=(SunRun.Center(z+11)-SunRun.Center(z-5))/16;
            V foot=new V(r.X,r.Y,z);
            float walk=SmoothStep(0,1,r.FootBlend);
            float roll=-(2.9f+2.2f*r.Gale)*r.Lean+1.45f*r.Impact*Cos(41*t);
            float path=Atan((SunRun.Center(z+1)-SunRun.Center(z-1))*.5f)*Rad2Deg;
            var bearing=Quaternion.Euler(0,Lerp(Atan(dir)*Rad2Deg,path,walk)+r.Orbit,0);
            float d=7.8f+1.15f*pace+.81f*air;
            var eye=foot+bearing*new V(-r.Lean*1.03f-.6f*(1-pace),3.04f+1.55f*pace+air,-d);
            eye.y-=.21f*r.Thump*Sin(17*r.LandingAge);
            eye.y=Max(eye.y,SunRun.Ground(eye.x,eye.z)+2.12f);
            if(r.Won)eye=foot+bearing*Quaternion.Euler(0,win*127,0)*new V(-1.5f,4,-9);
            float slope=(SunRun.Ground(SunRun.Center(z+19)+r.Lane,z+19)-SunRun.Ground(r.X,z))*.014f;
            var target=foot+bearing*new V(.23f*r.Lean,2.35f-.85f*air-.95f*win+slope,.5f);
            if(walk>0)
            {
                float bob=-.014f*Cos(2*r.StridePhase-.57f)*r.StridePower;
                var pivot=foot+V.up*(1.65f+bob);
                V offset=new V(.38f,1.15f,-5.38f+.55f*r.CallPose-.59f*r.Running);
                V look=pivot+bearing*Quaternion.Euler(r.OrbitPitch,0,0)*offset;
                look.y=Max(look.y,SunRun.Ground(look.x,look.z)+.61f);
                eye=V.Lerp(eye,look,walk);
                target=V.Lerp(target,pivot+bearing*new V(.35f,.04f,0),walk);
                if(r.BloomBurst && r.NearestBloom>=0 && r.CallPose>0)
                    target=V.Lerp(target,SunRun.Blooms[r.NearestBloom]+V.up*1.6f,.38f*r.CallPose);
            }
            var aim=Quaternion.LookRotation(target-eye)*Quaternion.Euler(0,0,roll);
            float fov=Clamp((53+pace*8+5*r.Boost+7*r.Gale-4*win-5*walk)*Max(1,1.24f/aspect),48,96);
            if(PortraitView)
            {
                target=foot+V.up*Lerp(2.47f,1.63f,InverseLerp(1.44f,4.7f,portraitDistance));
                eye=target+bearing*Quaternion.Euler(0,portraitYaw,0)*new V(0,portraitHeight,-portraitDistance);
                eye.y=Max(eye.y,SunRun.Ground(eye.x,eye.z)+.29f);
                aim=Quaternion.LookRotation(target-eye);
                fov=39*Max(1,1.25f/aspect);
            }
            float half=Tan(fov*.5f*Deg2Rad);
            var projection=Matrix4x4.Perspective(fov,aspect,.17f,630);
            var vp=MakeVP(projection,eye,aim);
            V sun=new V(-.416f,.66f,.638f).normalized;
            V disk=new V(-.13f,.215f,1).normalized;
            var light=Quaternion.LookRotation(-sun);
            var focus=Quaternion.Inverse(light)*(foot+V.forward*31);
            focus.x=Round(focus.x*16)/16;focus.y=Round(focus.y*16)/16;
            var shadowProjection=Matrix4x4.Ortho(-64,64,-64,64,.1f,320);
            var lightVP=MakeVP(shadowProjection,light*focus+sun*160,light);
            views.Set(projection*CoastVisibility.CameraSpace(eye,aim),
                shadowProjection*CoastVisibility.CameraSpace(light*focus+sun*160,light));
            var wind=new Vector4(t,pace,r.Lean,0);
            var rush=new Vector4(1,r.Boost,r.Danger,r.Impact);
            pass.Clear();pass.SetVector("_Eye",eye);pass.SetVector("_Wind",wind);
            pass.SetVector("_Right",aim*V.right*half*aspect);pass.SetVector("_Up",aim*V.up*half);
            pass.SetVector("_Forward",aim*V.forward);pass.SetVector("_Disk",disk);pass.SetVector("_Sun",sun);
            pass.SetVector("_Stride",new Vector4(foot.x,foot.y,z,r.Won?1:0));
            pass.SetVector("_Walk",new Vector4(walk,r.StridePower,r.Gale,r.Wing));
            var board=land.BoardCenter;
            pass.SetVector("_CourierFlash",new Vector4(board.x,board.y,board.z,r.Motion.Flash));
            pass.SetVector("_BellCall",new Vector4(r.CallCenter.x,r.CallCenter.y,r.CallCenter.z,r.CallAge));
            pass.SetVector("_BloomLaunch",new Vector4(r.LaunchCenter.x,r.LaunchCenter.y,r.LaunchCenter.z,r.LaunchAge));
            pass.SetVector("_SwiftBurst",new Vector4(r.BurstCenter.x,r.BurstCenter.y,r.BurstCenter.z,r.RideAge));
            pass.SetVector("_SkyDash",new Vector4(r.GaleAge,r.BloomBurst?1:0,r.Roll*Deg2Rad,r.Charged?1:0));
            pass.SetVector("_Trace",new Vector4(r.Flare,r.Glow,dir,r.Alt));
            pass.SetVector("_Draft",new Vector4(r.Flight,r.Draft/36,0,0));
            pass.SetVectorArray("_Ruts",r.Track);
            pass.SetVectorArray("_Tips",land.Tips);
            pass.SetVectorArray("_Soles",land.Soles);
            pass.SetVectorArray("_Steps",r.Steps);
            pass.SetVector("_Touchdown",r.Touchdown);
            pass.SetVector("_BriarHit",r.Strike);
            pass.SetVector("_Skate",new Vector4(SunRun.StepLength,r.Air?0:1,r.Vx/17,r.Vy));
            pass.SetVector("_Rush",rush);pass.SetTexture("_GrainTex",noise);
            pass.SetMatrix("_Film",vp);pass.SetMatrix("_LightFilm",lightVP);
            cmd.Clear();
            float twilight=SmoothStep(0,1,InverseLerp(520,910,z))-.66f*SmoothStep(0,1,InverseLerp(1370,1740,z));
            pass.SetVector("_Vista",new Vector4(.72f*twilight,.72f-.51f*twilight,1-twilight,0));
            pass.SetVector("_Breeze",new Vector4(.93f,.37f,0,0));
            PaintClouds(w,h,eye,t,0,true);
            if(bake)
            {
                cmd.SetRenderTarget(relief);
                cmd.DrawMesh(quad,Matrix4x4.identity,sky,0,10,pass);
                cmd.GenerateMips(relief);
            }
            pass.SetTexture("_Relief",relief);
            void Solids(int slot)
            {
                pass.SetFloat("_Hero",0);
                pass.SetFloat("_TerrainLayer",1);
                for(int i=0;i<land.items.Count;i++)
                {
                    if(i==land.RockEnd)pass.SetFloat("_TerrainLayer",0);
                    if(i==land.RiderStart)pass.SetFloat("_Hero",1);
                    var item=land.items[i];
                    if(!views.Visible(CoastVisibility.Transform(item.shape.bounds,item.pose,4),slot==7?0:3))continue;
                    cmd.DrawMesh(item.shape,item.pose,sky,0,slot,pass);
                }
            }
            cmd.SetRenderTarget(shadows);
            cmd.ClearRenderTarget(true,true,SystemInfo.usesReversedZBuffer?Color.black:Color.white);
            Solids(7);pass.SetTexture("_Shade",shadows);
            cmd.SetRenderTarget(page);cmd.ClearRenderTarget(true,true,Color.black);
            cmd.DrawMesh(quad,Matrix4x4.identity,sky,0,8,pass);Solids(9);
            cmd.DrawMesh(land.spores,Matrix4x4.identity,sky,0,12,pass);
            if(r.Started && !r.Won)cmd.DrawMesh(land.spores,Matrix4x4.identity,sky,0,13,pass);
            if(!r.Won && (r.Wing>.01f || r.Gale>0 || r.CallAge<1.8f || r.LaunchAge<1.6f || r.RideAge<1.6f || r.Charged || r.Motion.Flash>.001f))
                cmd.DrawMesh(land.quills,Matrix4x4.identity,sky,0,14,pass);
            filter.Clear();filter.SetVector("_Eye",eye);filter.SetVector("_Sun",sun);
            filter.SetMatrix("_LightFilm",lightVP);filter.SetTexture("_Shade",shadows);
            filter.SetVector("_Right",aim*V.right*half*aspect);filter.SetVector("_Up",aim*V.up*half);
            filter.SetVector("_Forward",aim*V.forward);filter.SetVector("_Wind",wind);filter.SetTexture("_GrainTex",noise);
            void Blur(RenderTexture src,RenderTexture dst,int slot,float x,float y)
            {
                filter.SetVector("_SampleStep",new Vector4(x/veil.width,y/veil.height,0,0));
                filter.SetTexture("_Source",src);cmd.SetRenderTarget(dst);
                cmd.DrawMesh(quad,Matrix4x4.identity,sky,0,slot,filter);
            }
            Blur(page,veil,11,1,1);Blur(veil,scratch,6,1.17f,0);Blur(scratch,veil,6,0,1.17f);
            Blur(veil,scratch,6,5.32f,0);Blur(scratch,halo,6,0,5.32f);
            var before=RenderTexture.active;
            Graphics.ExecuteCommandBuffer(cmd);RenderTexture.active=before;
            uniforms.Clear();
            uniforms.SetVector("_Wind",wind);uniforms.SetVector("_Rush",rush);
            uniforms.SetVector("_WildInk",new Vector4(r.Gale,r.RideAge,r.LaunchAge,r.GaleAge));
            uniforms.SetVector("_Eye",eye);
            uniforms.SetVector("_Right",aim*V.right*half*aspect);uniforms.SetVector("_Up",aim*V.up*half);
            uniforms.SetVector("_Forward",aim*V.forward);
            uniforms.SetTexture("_Relief",relief);
            uniforms.SetVector("_Touchdown",r.Touchdown);
            uniforms.SetFloat("_DawnFade",SmoothStep(0,1,sunrise));
            uniforms.SetTexture("_GrainTex",noise);
            uniforms.SetTexture("_Page",page);uniforms.SetTexture("_Veil",veil);
            uniforms.SetTexture("_Halo",halo);uniforms.SetFloat("_CloseLens",PortraitView?portraitDistance:0);
            uniforms.SetVector("_Pixel",new Vector4(1f/w,1f/h,w,h));
            uniforms.SetFloat("_Iris",r.Retry>0?SmoothStep(0,1,1.21f-r.Retry):0);
            canvas.SetPropertyBlock(uniforms);
        }
    }
}
