using UnityEngine;
using UnityEngine.Rendering;

namespace KobeStudio
{
    [DisallowMultipleComponent]
    public sealed class SneakerGallery : MonoBehaviour
    {
        const int ShadowSize=1536;
        static readonly int View=Shader.PropertyToID("_Pose");
        static readonly int LightView=Shader.PropertyToID("_Studio");
        static readonly int Window=Shader.PropertyToID("_Window");
        static readonly int Shadow=Shader.PropertyToID("_DepthAtlas");
        readonly Mesh[] forms=new Mesh[3];
        readonly Texture2D[] emblems=new Texture2D[3];
        Camera gallery;
        RenderTexture frame, shadow, relief;
        CommandBuffer commands;
        Material material;
        int current=4;
        float yaw=-6, pitch=4, zoom=1, lightAngle;
        bool autoTurn, hints=true, dirty=true;
        Vector3 previous;
        GUIStyle caption, help;
        static readonly string[] Titles={"04    /    PHILLY","05    /    INDIANA FEVER","06    /    REVERSE GRINCH"};

        void Start()
        {
            gallery=new GameObject("Product camera").AddComponent<Camera>();
            gallery.transform.SetParent(transform,false);
            gallery.clearFlags=CameraClearFlags.SolidColor;
            gallery.cullingMask=0;
            gallery.allowMSAA=gallery.allowHDR=false;
            previous=Input.mousePosition;
            string[] args=System.Environment.GetCommandLineArgs();
            int index=System.Array.IndexOf(args,"-shoe");
            if(index>=0 && index+1<args.Length && int.TryParse(args[index+1],out int id))
                current=Mathf.Clamp(id,4,6);
#if UNITY_STANDALONE && !UNITY_EDITOR
            if(Application.isBatchMode && System.Array.IndexOf(args,"-studioCheck")>=0)
            {
                Application.runInBackground=true;
                StartCoroutine(VerifyPlayer());
            }
#endif
        }
#if UNITY_STANDALONE && !UNITY_EDITOR
        System.Collections.IEnumerator VerifyPlayer()
        {
            for(int i=0;i<5;i++)yield return null;
            int exitCode=1;
            var previousTarget=RenderTexture.active;
            var resolve=RenderTexture.GetTemporary(frame.width,frame.height,0,RenderTextureFormat.ARGB32);
            var pixels=new Texture2D(frame.width,frame.height,TextureFormat.RGB24,false,true);
            try
            {
                Graphics.Blit(frame,resolve);
                RenderTexture.active=resolve;
                pixels.ReadPixels(new Rect(0,0,frame.width,frame.height),0,0);
                int blue=0,red=0;
                foreach(var c in pixels.GetPixels32())
                {
                    if(c.b>c.r+32)blue++;
                    if(c.r>c.g+42)red++;
                }
                Debug.Log($"Studio frame {current}: red={red} blue={blue}");
                if(blue+red>pixels.width*pixels.height/28)
                {
                    System.IO.File.WriteAllBytes(System.IO.Path.Combine(Application.dataPath,"../Player.png"),pixels.EncodeToPNG());
                    exitCode=0;
                }
            }
            finally
            {
                RenderTexture.active=previousTarget;
                RenderTexture.ReleaseTemporary(resolve);
                Destroy(pixels);
                Application.Quit(exitCode);
            }
        }
#endif
        void Prepare(int model)
        {
            if(!material)
            {
                Shader shader=Resources.Load<Shader>("KobeForm");
                if(!shader || !shader.isSupported) throw new System.InvalidOperationException("KobeForm is unavailable");
                material=new Material(shader){hideFlags=HideFlags.HideAndDontSave};
                commands=new CommandBuffer{name="Footwear studio"};
                shadow=new RenderTexture(ShadowSize,ShadowSize,24,RenderTextureFormat.RFloat,RenderTextureReadWrite.Linear)
                    {name="Studio depth",filterMode=FilterMode.Point,wrapMode=TextureWrapMode.Clamp};
                shadow.Create();
                relief=new RenderTexture(ShadowSize,ShadowSize,24,RenderTextureFormat.RFloat,RenderTextureReadWrite.Linear)
                    {name="Contact depth",filterMode=FilterMode.Point,wrapMode=TextureWrapMode.Clamp};
                relief.Create();
            }
            if(!forms[model-4])
            {
                forms[model-4]=new Shoe(model).Create();
                emblems[model-4]=Insignia.Draw(model);
            }
        }
        public void Draw(RenderTexture target,int model,float azimuth,float elevation,float magnification,float key)
        {
            Prepare(model);
            if(!target.IsCreated())target.Create();
            float aspect=(float)target.width/target.height;
            var orientation=Matrix4x4.Rotate(Quaternion.Euler(-elevation,0,0)*Quaternion.Euler(0,azimuth,0));
            Vector3 lamp=Quaternion.Euler(0,key,0)*new Vector3(-.55f,.94f,-.57f).normalized;
            Matrix4x4 lightBasis=Matrix4x4.Rotate(Quaternion.Inverse(Quaternion.LookRotation(-lamp,Vector3.up)));
            material.SetMatrix(View,orientation);
            material.SetMatrix(LightView,lightBasis);
            material.SetVector(Window,new Vector4(aspect,Mathf.Min(3.13f,1.59f*aspect)*magnification,model,target.height));
            material.SetTexture(Shadow,shadow);
            material.SetTexture("_Badge",emblems[model-4]);
            Mesh mesh=forms[model-4];
            commands.Clear();
            commands.SetRenderTarget(shadow);
            commands.ClearRenderTarget(true,true,Color.white);
            commands.DrawMesh(mesh,Matrix4x4.identity,material,0,0);
            material.SetTexture("_ContactAtlas",relief);
            commands.SetRenderTarget(relief);
            commands.ClearRenderTarget(true,true,Color.white);
            commands.DrawMesh(mesh,Matrix4x4.identity,material,0,3);
            commands.SetRenderTarget(target);
            commands.ClearRenderTarget(true,true,Color.black);
            commands.DrawProcedural(Matrix4x4.identity,material,1,MeshTopology.Triangles,3);
            commands.DrawMesh(mesh,Matrix4x4.identity,material,0,2);
            Graphics.ExecuteCommandBuffer(commands);
        }
        void Update()
        {
            if(Input.GetKeyDown(KeyCode.H)) hints=!hints;
            if(Input.GetKeyDown(KeyCode.Space)) autoTurn=!autoTurn;
            if(Input.GetKeyDown(KeyCode.R))
            {
                yaw=-6; pitch=4; zoom=1; lightAngle=0; autoTurn=false; dirty=true;
            }
#if UNITY_STANDALONE && !UNITY_EDITOR
            if(Input.GetKeyDown(KeyCode.Escape)) Application.Quit();
#endif
            int id=current;
            if(Input.GetKeyDown(KeyCode.LeftArrow)) id=current==4?6:current-1;
            if(Input.GetKeyDown(KeyCode.RightArrow)||Input.GetKeyDown(KeyCode.Tab)) id=current==6?4:current+1;
            if(Input.GetKeyDown(KeyCode.Alpha4)) id=4;
            if(Input.GetKeyDown(KeyCode.Alpha5)) id=5;
            if(Input.GetKeyDown(KeyCode.Alpha6)) id=6;
            dirty |= current!=id;
            current=id;
            Vector3 pos=Input.mousePosition;
            Vector3 d=pos-previous;
            previous=pos;
            if(Input.GetMouseButton(0)&&!Input.GetMouseButtonDown(0)&&d.sqrMagnitude>0)
            {
                autoTurn=false;
                yaw-=d.x*.34f;
                pitch=Mathf.Clamp(pitch-d.y*.29f,-90,90); dirty=true;
            }
            if(Input.GetMouseButton(1)&&!Input.GetMouseButtonDown(1)&&d.x!=0)
            {
                lightAngle+=d.x*.5f; dirty=true;
            }
            float wheel=Input.mouseScrollDelta.y;
            if(wheel!=0){zoom=Mathf.Clamp(zoom*Mathf.Pow(1.1f,wheel),.6f,3f);dirty=true;}
            if(autoTurn){yaw-=Mathf.Min(.05f,Time.unscaledDeltaTime)*16;dirty=true;}
            int w=Mathf.Max(Screen.width,8),h=Mathf.Max(Screen.height,8);
            if(!frame||frame.width!=w||frame.height!=h)
            {
                if(frame) Release(frame);
                var desc=new RenderTextureDescriptor(w,h,RenderTextureFormat.ARGB32,24){msaaSamples=4,sRGB=true};
                desc.msaaSamples=SystemInfo.GetRenderTextureSupportedMSAASampleCount(desc);
                frame=new RenderTexture(desc){name="Sneaker preview"};
                frame.Create();
                dirty=true;
            }
            if(dirty||!frame.IsCreated()) Draw(frame,current,yaw,pitch,zoom,lightAngle);
            dirty=Time.frameCount<3;
        }
        void OnGUI()
        {
            if(!frame||Event.current.type!=EventType.Repaint) return;
            GUI.DrawTexture(new Rect(0,0,Screen.width,Screen.height),frame);
            if(!hints) return;
            if(caption==null)
            {
                caption=new GUIStyle(GUI.skin.label){fontStyle=FontStyle.Bold,alignment=TextAnchor.LowerLeft};
                help=new GUIStyle(GUI.skin.label){alignment=TextAnchor.LowerRight};
                caption.normal.textColor=new Color(.93f,.92f,.9f);
                help.normal.textColor=new Color(.8f,.8f,.8f);
            }
            caption.fontSize=Mathf.Clamp(Screen.width/87,12,24);
            help.fontSize=Mathf.Clamp(Screen.width/113,11,17);
            GUI.Label(new Rect(24,Screen.height-58,330,40),Titles[current-4],caption);
            if(Screen.width>830) GUI.Label(new Rect(0,Screen.height-58,Screen.width-24,40),
                "4  5  6    SELECT       LMB    ORBIT       RMB    LIGHT       SPACE    TURN       R    RESET       H    HIDE",help);
        }
        static void Release(Object item)
        {
            if(!item)return;
            if(item is RenderTexture rt) rt.Release();
            if(Application.isPlaying) Destroy(item); else DestroyImmediate(item);
        }
        void OnDestroy()
        {
            commands?.Release();
            foreach(var m in forms) Release(m);
            foreach(var t in emblems) Release(t);
            Release(frame);Release(shadow);Release(relief);Release(material);
        }
    }
}
