using UnityEngine;
using UnityEngine.Rendering;
using ShaderLabCourse.Showcase.TradeWind;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector3;

namespace ShaderLabCourse.Showcase
{
    public sealed partial class TidalEye
    {
        [Header("Trade Wind / High river")]
        public bool startOnRiver=true;
        bool onRiver, riverPaused, riverQuiet, riverHidden;
        RiverValley valley;
        Mesh riverShip,riverHold;
        Material riverLight;
        RenderTexture riverShadow,riverSky,riverFrame,riverClose;
        AudioSource riverScore;
        float riverTime,riverSpeed,rudder,heading,orbitYaw,pitch,zoom,riverHint;
        V boat,riverPointer;
        int riverLens;
        bool bakedSun;

        void SetRiver(bool enter)
        {
            if(enter && valley==null)
            {
                var shader=Resources.Load<Shader>("TradeWind/HighRiver");
                if(!shader || !shader.isSupported)
                {
                    Debug.LogWarning("High River shader unavailable. Using previous coast.");
                    return;
                }
                riverLight=new Material(shader){hideFlags=HideFlags.HideAndDontSave};
                valley=new RiverValley();
                riverShip=RiverShip.Build();
                riverHold=RiverHold.Build();
                RiverStart();
            }
            onRiver=enter;
            if(!Application.IsPlaying(gameObject))return;
            session.score.Suspend(enter);
            session.RiverSound(0,false,0);
            if(!enter)
            {
                if(riverScore)riverScore.Pause();
                return;
            }
            if(!riverScore)
            {
                riverScore=gameObject.AddComponent<AudioSource>();
                riverScore.hideFlags=HideFlags.HideAndDontSave;
                riverScore.playOnAwake=false;riverScore.loop=true;riverScore.spatialBlend=0;
                riverScore.clip=Resources.Load<AudioClip>("TradeWindScore/HighRiver");
                riverScore.volume=0;
                if(riverScore.clip)riverScore.Play();
                else Debug.LogWarning("High River / soundtrack not found");
                riverQuiet=session.score.Muted;
            }
            else riverScore.UnPause();
            riverHint=7;
        }
        void RiverStart()
        {
            boat=V.zero;
            riverTime=riverSpeed=rudder=heading=0;
            riverPaused=false;riverHint=6;
            SetRiverLens(0);
        }
        void SetRiverLens(int lens)
        {
            riverLens=lens;
            orbitYaw=lens==0?4:lens==1?-26:0;
            zoom=lens==0?19.5f:lens==1?12.7f:25;
            pitch=lens==0?8:lens==1?3.9f:12;
        }
        void SailRiver(float dt,float thrust,float steering,bool fast)
        {
            riverTime+=dt;
            float target=thrust>0?(fast?18:10):thrust*4.8f;
            riverSpeed=MoveTowards(riverSpeed,target,dt*(thrust==0?1.48f:4.3f));
            rudder=Lerp(rudder,steering,1-Exp(-4.5f*dt));
            heading+=rudder*dt*Lerp(20,37,Clamp01(Abs(riverSpeed)/6));
            boat+=Quaternion.Euler(0,heading,0)*V.forward*(riverSpeed*dt);
            float z=Clamp(boat.z,RiverValley.Start,RiverValley.End);
            float x=RiverValley.Axis(z),limit=RiverValley.Width(z)-24;
            float bank=Clamp(boat.x,x-limit,x+limit);
            // Glance along the bank instead of braking away all forward motion.
            if(bank!=boat.x)
                riverSpeed*=Exp(-dt*(.24f+1.43f*Abs(Sin(heading*Deg2Rad))));
            if(z!=boat.z)riverSpeed=MoveTowards(riverSpeed,0,dt*14);
            boat=new V(bank,0,z);
        }
        bool UpdateRiver(float dt)
        {
            if(!onRiver)
            {
                if(!Input.GetKeyDown(KeyCode.F8) || !session.CanTour || touring)return false;
                SetRiver(true);
                if(!onRiver)return false;
            }
            else if(Input.GetKeyDown(KeyCode.F8) || Input.GetKeyDown(KeyCode.B) || Input.GetKeyDown(KeyCode.J)
                || Input.GetKeyDown(KeyCode.N) || Input.GetKeyDown(KeyCode.V))
            {
                SetRiver(false);
                return false;
            }
            if(Input.GetKeyDown(KeyCode.R))RiverStart();
            if(Input.GetKeyDown(KeyCode.H)){riverHidden=!riverHidden;riverHint=7;}
            if(Input.GetKeyDown(KeyCode.P) || Input.GetKeyDown(KeyCode.Escape))riverPaused=!riverPaused;
            if(Input.GetKeyDown(KeyCode.K))riverQuiet=!riverQuiet;
            if(Input.GetKeyDown(KeyCode.C))SetRiverLens((riverLens+1)%3);
            if(Input.GetMouseButtonDown(0) || Input.GetMouseButtonDown(1))riverPointer=Input.mousePosition;
            if(Input.GetMouseButton(0) || Input.GetMouseButton(1))
            {
                var d=(Input.mousePosition-riverPointer)/Max(Screen.height,1);
                orbitYaw+=152*d.x;
                pitch=Clamp(pitch-92*d.y,2,27);
                riverPointer=Input.mousePosition;
            }
            zoom=Clamp(zoom*Exp(-.105f*Input.mouseScrollDelta.y),8.7f,27);
            if(!riverPaused)
            {
                int Key(KeyCode main,KeyCode alt)=>Input.GetKey(main) || Input.GetKey(alt)?1:0;
                SailRiver(dt*speed,Key(KeyCode.W,KeyCode.UpArrow)-Key(KeyCode.S,KeyCode.DownArrow),
                    Key(KeyCode.D,KeyCode.RightArrow)-Key(KeyCode.A,KeyCode.LeftArrow),Input.GetKey(KeyCode.LeftShift));
                riverHint-=dt;
            }
            riverScore.volume=MoveTowards(riverScore.volume,riverQuiet?0:music*(riverPaused?.28f:1.5f),dt*.72f);
            session.RiverSound(dt,!riverPaused && !riverQuiet,riverSpeed);
            DrawRiver(view.aspect);
            return true;
        }
        void RiverHint()
        {
            if(Event.current.type!=EventType.Repaint || riverHidden || (!riverPaused && riverHint<=0))return;
            var style=new GUIStyle(GUI.skin.label){alignment=TextAnchor.MiddleCenter,fontSize=Clamp(Screen.width/101,12,18)};
            Rect band=new Rect(0,Screen.height*.913f,Screen.width,38);
            string msg=riverPaused?"PAUSED     /     P   RESUME        R   RESET        F8   COAST":
                "W S   SAIL     A D   TURN     SHIFT   SPEED     C   CAMERA     K   SOUND     P   PAUSE     H   HIDE     F8   COAST";
            float a=riverPaused?1:Clamp01(riverHint);
            style.normal.textColor=new Color(0,0,0,a);GUI.Label(band,msg,style);
            band.y-=1;style.normal.textColor=new Color(1,.938f,.796f,a);GUI.Label(band,msg,style);
        }

        // All passes use the same dynamic pose and wind clock. A static atlas covers
        // the basin; the boat casts a separate centimetre-scale moving shadow.
        void DrawRiver(float aspect)
        {
            Init(false);
            int w=Clamp(skyResolution,720,2560),h=Min(2560,RoundToInt(w/aspect));
            w=Min(w,RoundToInt(h*aspect));
            const RenderTextureFormat hdr=RenderTextureFormat.ARGBHalf;
            Target(ref page,w,h,hdr,"river / terrain");
            Target(ref reflection,w*2/3,h*2/3,hdr,"river / mirror");
            Target(ref riverSky,w/2,h/2,hdr,"river / sky",0);
            Target(ref riverFrame,w,h,RenderTextureFormat.ARGB32,"river / print",0);
            if(!riverShadow || !riverShadow.IsCreated())bakedSun=false;
            Target(ref riverShadow,4096,4096,RenderTextureFormat.RFloat,"river / mountains");
            Target(ref riverClose,768,768,RenderTextureFormat.RFloat,"river / rigging");
            float t=riverTime,heel=Sin(t*1.35f);
            var vessel=Matrix4x4.TRS(boat+V.up*(.035f*heel+.023f*Sin(t*2.04f)),
                Quaternion.Euler(.51f*Sin(t*1.72f),heading,1.3f*heel-5*rudder*Clamp01(riverSpeed/6)),V.one);
            var azimuth=Quaternion.Euler(0,heading+orbitYaw,0);
            float arm=Min(zoom,Max(10,RiverValley.Width(boat.z)-Abs(boat.x-RiverValley.Axis(boat.z))-9));
            V eye=boat+azimuth*new V(0,1.32f+arm*Tan(pitch*Deg2Rad)+.027f*heel,-arm);
            float lens=Clamp((riverLens==2?39:riverLens==1?49:46)*Max(1,1.52f/aspect),28,83);
            float down=pitch-(riverLens==1?7:riverLens==2?9:10);
            // Keep even the near tip of the hull inside the gate when orbiting.
            down=Max(down,Atan2(eye.y,arm-4.15f)*Rad2Deg-.407f*lens);
            var aim=azimuth*Quaternion.Euler(down,0,.09f*Sin(t*.64f));
            var vp=MakeVP(Matrix4x4.Perspective(lens,aspect,.19f,8200),eye,aim);
            V sun=new V(-.41f,.336f,.86f).normalized;
            Matrix4x4 Shadow(V center,float radius,float length)=>MakeVP(Matrix4x4.Ortho(-radius,radius,-radius,radius,.1f,length*2),
                center+sun*length,Quaternion.LookRotation(-sun));
            var light=Shadow(new V(0,160,690),1410,4600);
            var close=Shadow(boat,7,26);
            var id=Matrix4x4.identity;
            float tan=Tan(lens*.5f*Deg2Rad);
            pass.Clear();
            pass.SetMatrix("_Film",vp);pass.SetMatrix("_HighSun",light);pass.SetMatrix("_NearSun",close);
            pass.SetVector("_RiverEye",eye);pass.SetVector("_Sun",sun);
            pass.SetVector("_Across",aim*V.right*tan*aspect);pass.SetVector("_High",aim*V.up*tan);
            pass.SetVector("_Ahead",aim*V.forward);
            pass.SetVector("_Sailing",new Vector4(t,riverSpeed,Sin(heading*Deg2Rad),Cos(heading*Deg2Rad)));
            pass.SetFloat("_Turn",rudder);
            pass.SetVector("_Hull",boat);
            pass.SetVector("_Texel",new Vector4(1f/w,1f/h,w,h));
            pass.SetTexture("_Lattice",noise);pass.SetTexture("_Pines",valley.needles);
            if(volumetricClouds && BakeAtmosphere())
            {
                pass.SetTexture("_Vapour",weatherNoise);pass.SetFloat("_Overcast",1);
            }
            cmd.Clear();
            var empty=SystemInfo.usesReversedZBuffer?Color.black:Color.white;
            void Stamp(Mesh mesh,Matrix4x4 transform,int kind,int index)
            {
                pass.SetFloat("_Kind",kind);pass.SetMatrix("_Pose",transform);
                cmd.DrawMesh(mesh,id,riverLight,0,index,pass);
            }
            void Land(int index)
            {
                Stamp(valley.ground,id,0,index);Stamp(valley.stones,id,1,index);
                Stamp(riverHold,valley.keep,2,index);Stamp(valley.firs,id,3,index);
            }
            if(!bakedSun)
            {
                cmd.SetRenderTarget(riverShadow);cmd.ClearRenderTarget(true,true,empty);
                Land(0);bakedSun=true;
            }
            cmd.SetRenderTarget(riverClose);cmd.ClearRenderTarget(true,true,empty);
            Stamp(riverShip,vessel,4,0);
            pass.SetTexture("_MountainDepth",riverShadow);pass.SetTexture("_ShipDepth",riverClose);
            cmd.SetRenderTarget(riverSky);Stamp(quad,id,0,1);
            pass.SetTexture("_Atmosphere",riverSky);
            for(int i=1;i>=0;i--)
            {
                pass.SetFloat("_InMirror",i);
                cmd.SetRenderTarget(i==1?reflection:page);
                cmd.ClearRenderTarget(true,true,Color.clear);
                Stamp(quad,id,0,2);
                Land(3);
                Stamp(riverShip,vessel,4,3);
                Stamp(valley.birds,id,5,3);
            }
            pass.SetTexture("_Bank",page);pass.SetTexture("_Reflection",reflection);
            cmd.SetRenderTarget(riverFrame);
            Stamp(quad,id,0,4);
            var prev=RenderTexture.active;
            Graphics.ExecuteCommandBuffer(cmd);
            RenderTexture.active=prev;
            uniforms.Clear();
            uniforms.SetTexture("_Page",riverFrame);
            uniforms.SetVector("_Pixel",new Vector4(1f/w,1f/h,w,h));
            uniforms.SetFloat("_HighRiver",1);
            canvas.SetPropertyBlock(uniforms);
        }

        void ReleaseRiver()
        {
            onRiver=false;bakedSun=false;
            if(valley!=null)
            {
                Free(valley.ground);Free(valley.stones);Free(valley.birds);Free(valley.firs);Free(valley.needles);
                valley=null;
            }
            Free(riverHold);Free(riverShip);Free(riverScore);Free(riverLight);
            Free(riverSky);Free(riverFrame);Free(riverShadow);Free(riverClose);
            riverSky=riverFrame=riverShadow=riverClose=null;
        }
    }
}
