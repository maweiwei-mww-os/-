#if UNITY_EDITOR
using UnityEngine;
using UnityEngine.Rendering;
using UnityEditor;
using UnityEditor.SceneManagement;
using System.IO;
using static UnityEngine.Mathf;

namespace ShaderLabCourse.Showcase
{
    public sealed partial class TidalEye
    {
        public static void RecordChronicles()
        {
            EditorSceneManager.OpenScene("Assets/Showcase/TidalEye/TidalEye.unity");
            var stage=FindObjectOfType<TidalEye>();
            GraphicsSettings.defaultRenderPipeline=stage.coursePipeline;
            QualitySettings.renderPipeline=stage.coursePipeline;
            if(!stage.OpenCard())throw new System.Exception("Missing Starfoil");
            try{new Chronicles(stage).Record();}
            finally{stage.CloseCard();}
        }

        sealed class Chronicles
        {
            readonly bool steady=Option("-take","").StartsWith("steady");
            readonly int FPS,Width,Height;
            static readonly int[] cues={0,9,18,24,30,36,45,54,60,66,72,78,87,96};
            static readonly int[] deck={1,5,6,3,7,2,4,8,9,11,12,10,1};
            static readonly float[] blends={.42f,.52f,.54f,.32f,.35f,.20f,.32f,.14f,.32f,.12f,.24f,.59f,0};
            readonly TidalEye game;
            readonly RenderTexture[] rolls=new RenderTexture[13];
            static readonly float[] turns={26.8f,39.1f,48,73.23f,88.9f};
            readonly Texture2D[] lettering=new Texture2D[3];
            readonly CommandBuffer cmd=new CommandBuffer{name="Chronicles / film"};
            Material glass;
            struct Shot
            {
                public int card;
                public float x,y,zoom,yaw,pitch,roll,heat,clock,phase;
                public Vector4 touch;
            }
            public Chronicles(TidalEye director)
            {
                game=director;
                FPS=steady?60:30;
                Width=steady?2560:1920;
                Height=steady?1440:1080;
            }
            static float S(float v,float a,float b)=>SmoothStep(0,1,(v-a)/(b-a));
            static float Pulse(float t,float a,float b,float c,float d)=>S(t,a,b)*(1-S(t,c,d));

            // 32 measures of four dotted beats. Each motion uses a fixed sample
            // time, including the pointer, film gate, heat, foil and flip.
            static Shot Camera(int n,float time)
            {
                int id=deck[n];
                float t=time-cues[n],u=Clamp01(t/(cues[n+1]-cues[n]));
                float side=n%2==0?1:-1;
                float z=1.04f,x=0,y=.006f,roll=0,heat=0;
                float yaw=side*Lerp(-15,14,u),pitch=5*Cos(u*3.8f);
                float px=.24f*Sin(1.94f*t),py=.22f+.09f*Cos(t*1.86f);
                float hover=Pulse(u,.05f,.27f,.76f,.99f);
                switch(n)
                {
                    case 0: // Pull off the hot lettering into the opening title.
                    {
                        float r=S(t,.28f,4.24f);
                        z=Lerp(3.81f,1.034f,r)+.06f*Sin(1.4f*t)*(1-r);
                        y=Lerp(-.269f,.005f,r);
                        x=Lerp(.31f-.21f*t,.385f,r);
                        yaw=-26+29*r+6*Sin(t*.83f);pitch=12-15*r;
                        roll=-11*(1-r);
                        heat=Pulse(t,4.45f,5.62f,7.25f,8.9f);
                        break;
                    }
                    case 1: // Walk up to the knob and hold the hinged door open.
                    {
                        float r=Pulse(t,1.35f,4.8f,5.55f,8.79f);
                        z=1.025f+1.79f*r;
                        y-=.112f*r; x=.048f*r;
                        yaw=-12+20*S(t,0,6.7f);pitch=5-8*u;
                        heat=Pulse(t,3.1f,4.7f,6.24f,8.47f);
                        px=-.036f;py=.10f;hover=Pulse(t,2,3.15f,6.18f,7.81f);
                        break;
                    }
                    case 2: // A seed, then the first pair of leaves.
                        heat=Pulse(t,.82f,2.63f,4.8f,6.24f);
                        z=1.02f+.68f*S(t,2.62f,6.35f);y-=.12f*S(t,2.6f,6.32f);
                        roll=2*Sin(u*PI);px=.25f*Sin(1.33f*t);break;
                    case 3: // A half-turn on the chime.
                        yaw=-10+18*u+180*S(t,2.1f,3.5f);
                        z=1.034f-.12f*Sin(PI*S(t,2.1f,3.5f))+.48f*S(t,4,6.1f);
                        y-=.118f*S(t,4,6.1f);
                        heat=Pulse(t,.1f,1.35f,2,2.7f)+Pulse(t,3.4f,4.4f,5.25f,6.2f);
                        py=.34f;break;
                    case 4: // The camera banks with the eagle's wings.
                    {
                        float flight=S(t,0,3.54f);
                        z=Lerp(3.52f,1.036f,flight);y-=.267f*(1-flight);
                        x=.21f*(1-flight);roll=Lerp(14,-2,flight);
                        heat=Pulse(t,.3f,1.7f,4.1f,5.63f);break;
                    }
                    case 5: case 6: // The Nine and Seven answer one another.
                    {
                        bool nine=n==5;
                        float turn=nine?3.1f:3f;
                        float f=S(t,turn-.76f,turn+.76f);
                        float punch=Pulse(t,4.29f,6.49f,6.74f,8.85f);
                        float direction=nine?1:-1;
                        x=direction*(nine?-.381f*(1-S(t,2.2f,3.86f)):0);
                        yaw=direction*(-10+21*u+180*f);
                        pitch=direction*4*Cos(u*PI);roll=direction*Sin(f*PI)*5f;
                        z=1.025f-.117f*Sin(f*PI)+(nine?1.67f:1.35f)*punch;
                        y-=(nine?.076f:.23f)*punch;
                        heat=Pulse(t,.15f,1.85f,2.45f,3.5f)+Pulse(t,5.5f,6.59f,7.78f,9.2f);
                        px=Lerp(px,nine?-.07f:.106f,f);py=Lerp(py,nine?-.044f:.23f,f);break;
                    }
                    case 7:
                        x=.38f*(1-S(t,2.94f,5.3f));
                        z=1.03f+.41f*S(t,4,6.2f);
                        heat=Pulse(t,1.36f,2.72f,4.38f,5.96f);py=.01f;break;
                    case 8:
                        yaw=19-32*u;roll=-3+5*u;z=1.03f+.75f*(1-S(t,0,2.24f));
                        y-=.16f*(1-S(t,0,2.24f));
                        heat=Pulse(t,1.02f,2.75f,4.27f,6);break;
                    case 9:
                        heat=Pulse(t,.48f,2.21f,4.85f,6.3f);
                        z=1.036f+2.42f*S(t,2.57f,6.31f);
                        y-=.286f*S(t,2.57f,6.31f); x=.132f*S(t,3,6.4f);
                        yaw=13-17*u;pitch=2*Cos(t);py=.195f;break;
                    case 10: // Show a working astrolabe on the reverse.
                        yaw=188-17*u-180*S(t,.54f,1.92f);z=1.02f+.37f*S(t,4.1f,6);
                        heat=Pulse(t,1.79f,3.35f,4.55f,5.95f);py=.24f;break;
                    case 11: // Track the pupil, then plunge into the reflected fire.
                    {
                        float r=S(t,2.65f,7.65f);
                        z=1.018f+3.06f*r;
                        x=-.124f*r;y-=.31f*r;
                        yaw=Lerp(-18,5,S(t,0,5.36f));roll=-4*r;
                        pitch=3.5f-7*u;
                        px=.134f+.32f*Sin(1.42f*t);py=.27f;
                        heat=Pulse(t,3.93f,4.94f,7.09f,8.97f);break;
                    }
                    case 12:
                        yaw=-187+180*S(t,1.19f,2.61f)+11*S(t,2.58f,8.95f);
                        z=1.047f-.117f*Sin(PI*S(t,1.19f,2.61f))-.044f*u;
                        pitch=3-6*u;
                        heat=Pulse(t,3.8f,5.4f,6.1f,8.8f);
                        break;
                }
                return new Shot{card=id,zoom=z,x=x,y=y,yaw=yaw,pitch=pitch,roll=roll,heat=heat,
                    touch=new Vector4(px,py,hover,heat),clock=time+1.37f,phase=.18f*n};
            }

            // A centered turntable. The front gets five seconds and the
            // reverse three. Angular velocity is continuous across both cuts.
            const float Dwell=11,EdgeSpeed=79;
            static float Turn(float t,float duration)
            {
                float w=2*t/duration-1;
                float arc=180-Dwell*duration;
                float power=(EdgeSpeed-Dwell)*duration/arc;
                return .5f*(w*Dwell*duration+Sign(w)*arc*Pow(Abs(w),power));
            }
            float minMargin=1;
            int SteadyFrame(float time)
            {
                // Begin and finish on the same ring. Exchange prints exactly
                // edge-on. Only the background crossfades around the exchange.
                float clock=time+2;
                int n=FloorToInt(clock/8)%12;
                float t=clock%8;
                float yaw=t<5?Turn(t,5):180+Turn(t-5,3);
                float pitch=3.7f*Sin(.93f*time)*Abs(Cos(yaw*Deg2Rad));
                float heat=Pulse(t,1,2.65f,3.62f,4.88f)+Pulse(t,5.14f,6.23f,6.93f,7.87f);
                if(n==0)heat*=S(time,0,1.84f);
                float px=.247f*Sin(t*1.26f),py=.207f+.107f*Cos(t*1.64f);
                int id=deck[n];
                if(id==5){px=-.036f;py=.10f;}
                if(id==10){px=.13f+.29f*Sin(1.52f*t);py=.27f;}
                if(id==2 && t>5){px=-.07f;py=-.044f;}
                if(id==4 && t>5){px=.106f;py=.23f;}
                var hero=new Shot{card=id,x=0,y=0,zoom=.946f,yaw=yaw,pitch=pitch,
                    clock=time+1.37f,heat=heat,touch=new Vector4(px,py,heat,heat)};
                var rot=Quaternion.AngleAxis(pitch,Vector3.right)*Quaternion.AngleAxis(yaw,Vector3.up);
                // Assert safety for both the master and the 3:4 portrait cut.
                for(int k=0;k<8;k++)
                {
                    var v=rot*new Vector3((k&1)==0?-5f/7:5f/7,(k&2)==0?-1:1,(k&4)==0?-.0055f:.0055f);
                    float scale=hero.zoom*4.4f/(2.4f*(4.4f-v.z));
                    float margin=.5f-scale*Max(Abs(v.x)/.75f,Abs(v.y));
                    minMargin=Min(margin,minMargin);
                    if(margin<.02f)throw new System.Exception($"Clipped card {id} at {time} ({margin})");
                }
                Plate(hero,0);
                float blend=0;
                if(t<.64f || t>7.36f)
                {
                    bool early=t<.64f;
                    hero.card=deck[(n+(early?11:1))%12];
                    hero.touch=Vector4.zero;hero.heat=0;
                    Plate(hero,1);
                    blend=S(early?t:8-t,.64f,-.64f);
                }
                glass.SetVector("_Edit",new Vector4(time,blend,Pulse(time,0,.72f,95.08f,96),0));
                glass.SetTexture("_Main",rolls[0]);
                Draw(6,glass,4);
                return 6;
            }

            void Draw(int target,Material m,int pass)
            {
                cmd.Clear();
                cmd.SetRenderTarget(rolls[target]);
                cmd.DrawMesh(game.quad,Matrix4x4.identity,m,0,pass);
                Graphics.ExecuteCommandBuffer(cmd);
            }
            void Plate(Shot s,int output)
            {
                if(game.printIndex!=s.card && !game.SelectPrint(s.card))
                    throw new System.Exception("Card "+s.card+" missing");
                var m=game.cardMaterial;
                if(s.card==1)m.SetTexture("_Script",game.ringScript);
                m.SetFloat("_Kindle",s.heat);
                m.SetVector("_CardTouch",s.touch);
                m.SetFloat("_GlintOffset",s.phase);
                m.SetVector("_Framing",new Vector4(s.x,s.y,0,0));
                game.SetCardPose(s.yaw,s.pitch,s.zoom,(float)Width/Height,s.clock,true,true);
                if(s.roll!=0)
                {
                    var view=m.GetMatrix("_ViewToCard")*Matrix4x4.Rotate(Quaternion.AngleAxis(-s.roll,Vector3.forward));
                    m.SetMatrix("_ViewToCard",view);
                }
                Draw(output,m,0);
            }
            void Spread(int left,int right,int slot,float t,float reveal,float depth)
            {
                for(int k=0;k<2;k++)
                {
                    int d=k==0?-1:1;
                    Plate(new Shot{card=k==0?left:right,x=d*(.12f+reveal*(.312f+.276f*depth)),
                        y=-.03f-depth*.049f,zoom=.87f-depth*.125f,
                        roll=-d*(7+9*depth)*reveal, yaw=-d*(31-12*reveal+4*Sin(.63f*t)),
                        pitch=-3,clock=t+1.37f,phase=k*.32f+depth*.19f},slot+k);
                }
            }
            void Film(float t)
            {
                int n=0;
                while(n+1<deck.Length && t>=cues[n+1])n++;
                float local=t-cues[n];
                var hero=Camera(n,t);
                Plate(hero,0);
                float dissolve=blends[n]>0?S(t,cues[n+1]-blends[n],cues[n+1]):0;
                if(dissolve>0)Plate(Camera(n+1,t),1);

                float near=0,far=0;
                if(n==12)
                {
                    float a=S(local,2.53f,4.8f),b=S(local,3.08f,5.55f);
                    near=S(a,.01f,.45f);far=S(b,.01f,.45f);
                    if(near>0)Spread(3,2,2,t,a,0);
                    if(far>0)Spread(5,4,4,t,b,1);
                }
                if(n==4 || n==8)
                {
                    float a=n==4?Pulse(local,2.4f,4.03f,4.71f,6):Pulse(local,1.46f,3.19f,4.58f,5.94f);
                    near=S(a,.01f,.56f);
                    if(near>0)Spread(n==4?6:8,n==4?5:11,2,t,a,0);
                }
                var words=Vector4.zero;
                int title=0;
                if(n==0)words=new Vector4(-.349f,.014f,.843f,Pulse(t,3.45f,4.87f,7.6f,8.49f));
                if(n==5){title=1;words=new Vector4(.354f,0,.808f,Pulse(local,.08f,.68f,2.33f,2.99f));}
                if(n==7){title=2;words=new Vector4(-.354f,0,.81f,Pulse(local,.06f,.78f,2.89f,3.71f));}
                float warmth=(n==0 || n==6 || n==7 || n>=11)?1:(n==1 || n==2)?.54f:.08f;
                glass.SetTexture("_Title",lettering[title]);
                glass.SetVector("_Words",words);
                glass.SetVector("_Edit",new Vector4(t,dissolve,Pulse(t,.04f,1.46f,93.58f,95.84f),warmth));
                glass.SetVector("_Fan",new Vector4(near,far,hero.x,0));
                glass.SetTexture("_Main",rolls[0]);
                Draw(6,glass,0);
                glass.SetTexture("_Main",rolls[6]);
                Draw(7,glass,1);
                Draw(8,glass,2);
            }

            int Expose(float t)
            {
                // A 180 degree shutter, sampled from four real poses. Restrict
                // the exposure integration to fast turns, away from edits.
                foreach(float beat in turns)
                    if(Abs(t-beat)<.68f)
                    {
                        for(int k=0;k<4;k++)
                        {
                            Film(t+(k-1.5f)/8/FPS);
                            if(k<3)Graphics.CopyTexture(rolls[8],rolls[9+k]);
                        }
                        glass.SetTexture("_Main",rolls[8]);
                        glass.SetTexture("_L",rolls[9]);
                        glass.SetTexture("_R",rolls[10]);
                        glass.SetTexture("_Next",rolls[11]);
                        Draw(12,glass,3);
                        glass.SetTexture("_L",rolls[2]);
                        glass.SetTexture("_R",rolls[3]);
                        glass.SetTexture("_Next",rolls[1]);
                        return 12;
                    }
                Film(t);
                return 8;
            }
            static string Option(string name,string fallback)
            {
                string[] args=System.Environment.GetCommandLineArgs();
                int at=System.Array.IndexOf(args,name);
                return at>=0 && at+1<args.Length?args[at+1]:fallback;
            }
            static Shader GetPass(string name)
            {
                var shader=Resources.Load<Shader>(name);
                if(!shader || !shader.isSupported || ShaderUtil.ShaderHasError(shader))
                    throw new System.Exception("Invalid shader "+name);
                return shader;
            }
            public void Record()
            {
                bool proof=Option("-take","contact").EndsWith("contact");
                var output=Path.GetFullPath("../../output/TradeWind/Chronicles");
                var before=RenderTexture.active;
                var frame=new Texture2D(Width,Height,TextureFormat.RGBA32,false);
                var bytes=new byte[Width*Height*4];
                System.Diagnostics.Process encoder=null;
                try
                {
                    if(!steady)for(int k=0;k<3;k++)
                    {
                        string path="Assets/Resources/ChronicleTitle"+k+".png";
                        var label=AssetImporter.GetAtPath(path) as TextureImporter;
                        if(!label)throw new System.Exception("Missing "+path);
                        if(!label.alphaIsTransparency || label.textureCompression!=TextureImporterCompression.Uncompressed ||
                           label.npotScale!=TextureImporterNPOTScale.None)
                        {
                            label.alphaIsTransparency=true;
                            label.textureCompression=TextureImporterCompression.Uncompressed;
                            label.npotScale=TextureImporterNPOTScale.None;
                            label.wrapMode=TextureWrapMode.Clamp;
                            label.SaveAndReimport();
                        }
                        lettering[k]=Resources.Load<Texture2D>("ChronicleTitle"+k);
                    }
                    // Import settings can invalidate material-only properties.
                    // Bind the runtime inscription to a fresh plate afterwards.
                    var original=game.cardMaterial;
                    var m=new Material(GetPass("ChroniclePlate")){hideFlags=HideFlags.HideAndDontSave};
                    game.canvas.sharedMaterial=game.cardMaterial=m;
                    DestroyImmediate(original);
                    if(!game.SelectPrint(1))throw new System.Exception("Missing opening plate");
                    m.SetFloat("_GlintPeriod",4.2f);
                    glass=new Material(GetPass("FilmGlass"));
                    for(int k=0;k<rolls.Length;k++)
                    {
                        int step=steady && k!=0 && k!=1 && k!=6 ? 64 : k==7?4:1;
                        rolls[k]=new RenderTexture(Width/step,Height/step,0,RenderTextureFormat.ARGB32,
                            k==7?RenderTextureReadWrite.Linear:RenderTextureReadWrite.Default);
                        rolls[k].wrapMode=TextureWrapMode.Clamp;
                        rolls[k].Create();
                    }
                    glass.SetTexture("_Next",rolls[1]);
                    glass.SetTexture("_L",rolls[2]);glass.SetTexture("_R",rolls[3]);
                    glass.SetTexture("_LL",rolls[4]);glass.SetTexture("_RR",rolls[5]);
                    glass.SetTexture("_Glow",rolls[7]);
                    float[] contact={1.75f,3.25f,5.6f,8.42f,10.25f,12.91f,14.55f,16.88f,19.3f,22.64f,
                        25.15f,28.88f,30.67f,34.48f,37.7f,40.91f,42.55f,46.78f,49.46f,51.71f,55.72f,58.4f,
                        60.63f,63.72f,67.53f,71.57f,72.36f,75.55f,79.33f,82.3f,85.82f,87.85f,90.52f,92.8f,94.6f};
                    if(steady)contact=new[]{1f,2.79f,4.5f,5.8f,6.05f,7f,8.63f,10.25f,12.5f,16.5f,20.5f,24.5f,28.5f,32.5f,36.5f,40.5f,44.5f,48.5f,52.5f,56.5f,60.5f,64.5f,68.5f,72.5f,76.5f,80.5f,84.5f,88.5f,92.5f,95f};
                    int count=proof?contact.Length:FPS*cues[cues.Length-1];
                    if(!proof)
                    {
                        encoder=System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo{
                            FileName=Option("-encoder","ffmpeg"),WorkingDirectory=output,
                            Arguments=$"-hide_banner -loglevel error -y -f rawvideo -pix_fmt rgba -s {Width}x{Height} -framerate {FPS} -i pipe:0 "+
                                      "-vf vflip,scale=in_range=pc:out_range=tv:out_color_matrix=bt709,format=yuv420p "+
                                      "-color_primaries bt709 -color_trc bt709 -colorspace bt709 -threads 5 -c:v libx264 -preset veryfast "+
                                      (steady?"-crf 16 -g 120 StarfoilPicture.mp4":"-crf 14 -g 60 Picture.mp4"),
                            UseShellExecute=false,CreateNoWindow=true,RedirectStandardInput=true,
                            WindowStyle=System.Diagnostics.ProcessWindowStyle.Hidden
                        });
                    }
                    for(int i=0;i<count;i++)
                    {
                        float t=proof?contact[i]:(float)i/FPS;
                        int exposure=steady?SteadyFrame(t):Expose(t);
                        RenderTexture.active=rolls[exposure];
                        frame.ReadPixels(new Rect(0,0,Width,Height),0,0,false);
                        RenderTexture.active=before;
                        if(proof)File.WriteAllBytes($"Contact/Film_{i:D2}.jpg",frame.EncodeToJPG(96));
                        else
                        {
                            frame.GetRawTextureData<byte>().CopyTo(bytes);
                            encoder.StandardInput.BaseStream.Write(bytes,0,bytes.Length);
                        }
                        if(i==0 || i%90==89 || i==count-1)
                            Debug.Log($"Chronicles: {i+1}/{count} source frames at {t:F2}s");
                    }
                    if(steady)Debug.Log($"Chronicles: minimum frame margin {minMargin:P2}");
                    if(ShaderUtil.ShaderHasError(m.shader) || ShaderUtil.ShaderHasError(glass.shader))
                        throw new System.Exception("Film shader compilation failed");
                }
                finally
                {
                    if(encoder!=null)
                    {
                        encoder.StandardInput.Close();
                        encoder.WaitForExit();
                    }
                    RenderTexture.active=before;
                    cmd.Release();
                    DestroyImmediate(glass);
                    DestroyImmediate(frame);
                    foreach(var rt in rolls)if(rt){rt.Release();DestroyImmediate(rt);}
                }
                if(encoder!=null && encoder.ExitCode!=0)throw new System.Exception("Encoder exit "+encoder.ExitCode);
                encoder?.Dispose();
            }
        }
    }
}
#endif
