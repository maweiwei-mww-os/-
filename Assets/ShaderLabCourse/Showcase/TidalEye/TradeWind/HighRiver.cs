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
        Mesh riverShip,riverCrags,garden;
        RiverVillage village;
        RiverWildlife wildlife;
        // Terrain and forest are surveyed in bank coordinates. Village,
        // garden and swimmers are authored directly in sailing coordinates.
        static readonly Matrix4x4 RiverSite=Matrix4x4.Scale(new V(-1,1,1));
        static float Channel(float z)=>-RiverValley.Axis(z);
        Material riverLight;
        RenderTexture riverShadow,riverSky,riverFrame,riverClose,wheelShadow;
        AudioSource riverScore;
        float riverTime,riverSpeed,rudder,heading,orbitYaw,pitch,zoom,riverHint;
        float rowPhase,pull,clearing;
        readonly RiverContact riverContact=new RiverContact();
        int riverWeather;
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
                foreach(string map in new[]{"Schist","SchistN","Moor","MoorN","Scree","ScreeN","Oak","Weather",
                    "Masonry","MasonryN","Wool","WoolN"})
                {
                    var texture=Resources.Load<Texture2D>("TradeWind/River"+map);
                    if(!texture)Debug.LogError("Missing river map "+map);
                    riverLight.SetTexture("_"+map,texture);
                }
                valley=new RiverValley();
                riverShip=RiverShip.Build();
                village=new RiverVillage();
                garden=RiverGarden.Build();
                wildlife=new RiverWildlife();
                riverCrags=RiverOutcrops.Build();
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
                riverScore.clip=Resources.Load<AudioClip>("TradeWindScore/Orchard");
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
            rowPhase=.98f;pull=.12f;clearing=1;riverWeather=0;
            riverContact.Reset();
            riverPaused=false;riverHint=6;
            SetRiverLens(0);
        }
        void SetRiverLens(int lens)
        {
            riverLens=lens;
            orbitYaw=lens==0?11.2f:lens==1?32:16;
            zoom=lens==0?10.07f:lens==1?8.24f:16.4f;
            pitch=lens==0?4.8f:lens==1?4f:6;
        }
        // The exact matrix used by the vertex shader, including roll and heave.
        Matrix4x4 RiverPose()
        {
            float t=riverTime,heel=Sin(t*1.35f);
            return Matrix4x4.TRS(boat+V.up*(.021f*heel+.014f*Sin(t*2.04f)-.012f*Sin(rowPhase)*pull),
                Quaternion.Euler(.41f*Sin(t*1.72f)+.61f*pull*Cos(rowPhase),heading,1.1f*heel-4*rudder*Clamp01(riverSpeed/6)),V.one);
        }
        void SailRiver(float dt,float thrust,float steering,bool fast)
        {
            riverTime+=dt;
            float effort=Clamp01(Abs(thrust)+Abs(steering)*.4f);
            pull=Lerp(pull,.12f+effort*.88f,1-Exp(-dt*4.7f));
            rowPhase=Mathf.Repeat(rowPhase+dt*Lerp(1.13f,fast?5.1f:3.6f,pull)*(thrust<0?-1:1),2*PI);
            float target=thrust>0?(fast?8.6f:5.1f):thrust*2.9f;
            riverSpeed=MoveTowards(riverSpeed,target,dt*(thrust==0?1.14f:2.7f));
            rudder=Lerp(rudder,steering,1-Exp(-4.5f*dt));
            heading+=rudder*dt*Lerp(20,37,Clamp01(Abs(riverSpeed)/6));
            var rotation=Quaternion.Euler(0,heading,0);
            boat+=rotation*V.forward*(riverSpeed*dt*(1-.038f*Cos(2*rowPhase)*pull));
            float z=Clamp(boat.z,RiverValley.Start,RiverValley.End);
            float x=Channel(z),limit=RiverValley.Width(z)-RiverValley.Clearance(z);
            float bank=Clamp(boat.x,x-limit,x+limit);
            // Glance along the bank instead of braking away all forward motion.
            if(bank!=boat.x)
                riverSpeed*=Exp(-dt*(.24f+1.43f*Abs(Sin(heading*Deg2Rad))));
            if(z!=boat.z)riverSpeed=MoveTowards(riverSpeed,0,dt*14);
            boat=new V(bank,0,z);
            riverContact.Step(riverTime,dt,RiverPose(),RiverShip.Blade(rowPhase,pull),pull,
                thrust<0,riverQuiet || riverPaused ? null : session);
            float breaks=riverWeather==0?.58f+.42f*Cos(.0051f*z+.022f*riverTime):riverWeather==1?0:1;
            clearing=MoveTowards(clearing,breaks,dt*.39f);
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
            if(Input.GetKeyDown(KeyCode.Y))riverWeather=(riverWeather+1)%3;
            if(Input.GetMouseButtonDown(0) || Input.GetMouseButtonDown(1))riverPointer=Input.mousePosition;
            if(Input.GetMouseButton(0) || Input.GetMouseButton(1))
            {
                var d=(Input.mousePosition-riverPointer)/Max(Screen.height,1);
                orbitYaw+=152*d.x;
                pitch=Clamp(pitch-92*d.y,2,27);
                riverPointer=Input.mousePosition;
            }
            zoom=Clamp(zoom*Exp(-.105f*Input.mouseScrollDelta.y),6.8f,25);
            if(!riverPaused)
            {
                int Key(KeyCode main,KeyCode alt)=>Input.GetKey(main) || Input.GetKey(alt)?1:0;
                SailRiver(dt*speed,Key(KeyCode.W,KeyCode.UpArrow)-Key(KeyCode.S,KeyCode.DownArrow),
                    Key(KeyCode.D,KeyCode.RightArrow)-Key(KeyCode.A,KeyCode.LeftArrow),Input.GetKey(KeyCode.LeftShift));
                riverHint-=dt;
            }
            riverScore.volume=MoveTowards(riverScore.volume,riverQuiet?0:music*(riverPaused?.28f:1.5f),dt*.72f);
            session.RiverSound(dt,!riverPaused && !riverQuiet,riverSpeed,orbitYaw,zoom);
            DrawRiver(view.aspect);
            return true;
        }
        void RiverHint()
        {
            if(Event.current.type!=EventType.Repaint || riverHidden || (!riverPaused && riverHint<=0))return;
            var style=new GUIStyle(GUI.skin.label){alignment=TextAnchor.MiddleCenter,fontSize=Clamp(Screen.width/101,12,18)};
            Rect band=new Rect(0,Screen.height*.913f,Screen.width,38);
            string msg=riverPaused?"PAUSED     /     P   RESUME        R   RESET        F8   COAST":
                "W S   ROW     A D   TURN     SHIFT   SPEED     C   CAMERA     Y   SKY     K   SOUND     P   PAUSE     F8   COAST";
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
            Target(ref reflection,w*3/4,h*3/4,hdr,"river / mirror");
            Target(ref riverSky,w/2,h/2,hdr,"river / sky",0);
            Target(ref riverFrame,w,h,RenderTextureFormat.ARGB32,"river / print",0);
            if(!riverShadow || !riverShadow.IsCreated())bakedSun=false;
            Target(ref riverShadow,4096,4096,RenderTextureFormat.RFloat,"river / mountains");
            Target(ref riverClose,768,768,RenderTextureFormat.RFloat,"river / rigging");
            Target(ref wheelShadow,512,512,RenderTextureFormat.RFloat,"river / water wheel");
            float t=riverTime,heel=Sin(t*1.35f);
            var vessel=RiverPose();
            var azimuth=Quaternion.Euler(0,heading+orbitYaw,0);
            float arm=Min(zoom,Max(9,RiverValley.Width(boat.z)-Abs(boat.x-Channel(boat.z))-9));
            V eye=boat+azimuth*new V(0,.55f+arm*Tan(pitch*Deg2Rad)+.027f*heel,-arm);
            float lens=Clamp((riverLens==2?31:38)*Max(1,1.57f/aspect),29,78);
            float down=pitch-(riverLens==1?7.3f:riverLens==2?9.9f:7.9f);
            down=Max(down,Atan2(eye.y,arm-3.16f)*Rad2Deg-.431f*lens);
            float offset=riverLens==1?-6:riverLens==0?-6.05f:4;
            var aim=azimuth*Quaternion.Euler(down,offset,.14f*Sin(t*.64f));
            var vp=MakeVP(Matrix4x4.Perspective(lens,aspect,.19f,8200),eye,aim);
            V sun=new V(-.74f,.82f,-.46f).normalized;
            Matrix4x4 Shadow(V center,float radius,float length)=>MakeVP(Matrix4x4.Ortho(-radius,radius,-radius,radius,.1f,length*2),
                center+sun*length,Quaternion.LookRotation(-sun));
            var light=Shadow(new V(0,60,148),305,1500);
            var close=Shadow(boat,7,26);
            var id=Matrix4x4.identity;
            float tan=Tan(lens*.5f*Deg2Rad);
            pass.Clear();
            pass.SetMatrix("_Film",vp);pass.SetMatrix("_HighSun",light);pass.SetMatrix("_NearSun",close);
            pass.SetMatrix("_MillSun",Shadow(village.axle,6,22));
            pass.SetVector("_RiverEye",eye);pass.SetVector("_Sun",sun);
            pass.SetVector("_Across",aim*V.right*tan*aspect);pass.SetVector("_High",aim*V.up*tan);
            pass.SetVector("_Ahead",aim*V.forward);
            pass.SetVector("_Sailing",new Vector4(t,riverSpeed,Sin(heading*Deg2Rad),Cos(heading*Deg2Rad)));
            pass.SetFloat("_Turn",rudder);
            pass.SetVector("_Row",new Vector4(rowPhase,pull,clearing,0));
            riverContact.Bind(pass,t);
            pass.SetVector("_Hull",boat);
            wildlife.Swim(t,boat);
            pass.SetVectorArray("_Brood",wildlife.track);
            pass.SetVector("_Mill",village.axle);
            pass.SetVector("_Axle",village.axis);
            var wheelPose=Matrix4x4.TRS(village.axle,Quaternion.AngleAxis(-22*t,village.axis),V.one);
            pass.SetVector("_Texel",new Vector4(1f/w,1f/h,w,h));
            pass.SetTexture("_Lattice",noise);pass.SetTexture("_Pines",valley.leaves);
            pass.SetTexture("_ChannelEdges",valley.channelEdges);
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
                Stamp(valley.ground,RiverSite,0,index);Stamp(valley.stones,RiverSite,1,index);
                Stamp(riverCrags,RiverSite,1,index);
                Stamp(valley.trees,RiverSite,3,index);
                Stamp(village.houses,id,7,index);
                Stamp(garden,id,8,index);
                Stamp(wildlife.lilies,id,9,index);
                Stamp(valley.bank,RiverSite,6,index);
            }
            if(!bakedSun)
            {
                cmd.SetRenderTarget(riverShadow);cmd.ClearRenderTarget(true,true,empty);
                Land(0);bakedSun=true;
            }
            cmd.SetRenderTarget(riverClose);cmd.ClearRenderTarget(true,true,empty);
            Stamp(riverShip,vessel,4,0);
            cmd.SetRenderTarget(wheelShadow);cmd.ClearRenderTarget(true,true,empty);
            Stamp(village.wheel,wheelPose,11,0);
            pass.SetTexture("_WheelDepth",wheelShadow);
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
                Stamp(village.wheel,wheelPose,7,3);
                for(int j=0;j<wildlife.track.Length;j++)
                    Stamp(j==0?wildlife.swan:wildlife.young,wildlife.Pose(j,t),10,3);
                Stamp(riverShip,vessel,4,3);
                Stamp(valley.birds,id,5,3);
            }
            pass.SetTexture("_Bank",page);pass.SetTexture("_Reflection",reflection);
            cmd.SetRenderTarget(riverFrame);
            Stamp(quad,id,0,4);
            riverContact.Draw(cmd,riverLight,pass,t);
            if((eye-village.axle).sqrMagnitude<160*160)
                cmd.DrawProcedural(id,riverLight,6,MeshTopology.Triangles,6*864,1,pass);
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
                Free(valley.ground);Free(valley.stones);Free(valley.birds);Free(valley.trees);Free(valley.leaves);Free(valley.bank);
                Free(valley.channelEdges);
                valley=null;
            }
            if(village!=null){Free(village.houses);Free(village.wheel);village=null;}
            if(wildlife!=null){Free(wildlife.swan);Free(wildlife.young);Free(wildlife.lilies);wildlife=null;}
            Free(garden);Free(riverCrags);Free(riverShip);Free(riverScore);Free(riverLight);
            Free(riverSky);Free(riverFrame);Free(riverShadow);Free(riverClose);Free(wheelShadow);
            riverSky=riverFrame=riverShadow=riverClose=null;
        }
    }
}
