using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector3;

namespace NightFerry
{
    // A small forward renderer. The meshes are generated once, all animation happens in HLSL.
    [ExecuteAlways,RequireComponent(typeof(MeshRenderer),typeof(MeshFilter))]
    public sealed class NightFerryScene : MonoBehaviour
    {
        public Camera view;
        public Shader ink;
        public UniversalRenderPipelineAsset pipeline;
        [Range(0,1)] public float rain=.72f;
        [Range(720,2880)] public int maxWidth=1920;
        [Range(0,30)] public float previewTime=4;
        [Range(-1,5)] public float previewCast=-1;
        public const float Duration=3.2f;
        Mesh town,hero,deck,river,strokes,air,quad;
        MeshRenderer canvas;
        Material mat,original;
        RenderPipelineAsset previous;
        bool ownsPipeline;
        RenderTexture moon,mirror,page,bloom,haze;
        MaterialPropertyBlock pass;
        CommandBuffer cmd;
        Texture2D grain;
        float t,cast=-1,yaw,tilt,zoom,wet;
        bool paused,shadowInMotion;
        FerrySound sound;

        void OnEnable()
        {
            wet=rain;
            if(!Application.IsPlaying(gameObject))return;
            if(pipeline && QualitySettings.renderPipeline!=pipeline){
                previous=QualitySettings.renderPipeline;
                QualitySettings.renderPipeline=pipeline;
                ownsPipeline=true;
            }
            sound=gameObject.AddComponent<FerrySound>();
            sound.Wet=rain;
            if(!Application.isEditor)Application.targetFrameRate=60;
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
            if(Application.isBatchMode&&System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-ferryCheck")>=0)
                StartCoroutine(CheckPlayer());
#endif
        }
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
        // Batch mode does not guarantee a swap chain. Inspect the camera after URP's last pass.
        System.Collections.IEnumerator CheckPlayer()
        {
            var surface=new RenderTexture(1600,900,24,RenderTextureFormat.ARGB32);
            view.targetTexture=surface;
            for(int i=0;i<16;i++)yield return null;
            yield return new WaitForEndOfFrame();
            // Headless standalone can skip camera submission even when a GPU is present.
            view.Render();
            var photo=new Texture2D(1600,900,TextureFormat.RGB24,false);
            var previousRT=RenderTexture.active;
            RenderTexture.active=surface;
            photo.ReadPixels(new Rect(0,0,1600,900),0,0,false);
            string path=System.IO.Path.Combine(Application.temporaryCachePath,"FerryCheck.png");
            System.IO.File.WriteAllBytes(path,photo.EncodeToPNG());
            Debug.Log("NightFerry: URP "+GraphicsSettings.currentRenderPipeline+" screen "+photo.GetPixel(850,580)+" canvas "+canvas.isVisible+" shader "+mat.shader.name);
            RenderTexture.active=page;
            photo.ReadPixels(new Rect(0,0,1600,900),0,0,false);
            Debug.Log("NightFerry: raw "+photo.GetPixel(850,580));
            RenderTexture.active=previousRT;
            view.targetTexture=null;
            Debug.Log("NightFerry: backbuffer "+path);
            Destroy(photo);
            Destroy(surface);
            Application.Quit();
        }
#endif
        void LateUpdate()
        {
            if(!view||!ink) return;
            if(!Application.IsPlaying(gameObject)){
                RenderAt(previewTime,previewCast,view.aspect,rain,0,0,0);
                return;
            }
            float dt=Min(.1f,Time.unscaledDeltaTime);
            if(Input.GetKeyDown(KeyCode.P))paused=!paused;
            if(!paused){ t+=dt; if(cast>=0)cast=cast+dt>Duration?-1:cast+dt; }
            if(Input.GetKeyDown(KeyCode.Space)||Input.GetMouseButtonDown(0)){
                paused=false; cast=0; if(sound)sound.Cast();
            }
            if(Input.GetKeyDown(KeyCode.R))rain=rain<.2f?.72f:rain<.9f?1:0;
            wet=MoveTowards(wet,rain,dt*.58f); if(sound)sound.Wet=wet;
            if(Input.GetMouseButton(1)){
                yaw=Clamp(yaw+Input.GetAxisRaw("Mouse X")*2.4f,-15,56);
                tilt=Clamp(tilt-Input.GetAxisRaw("Mouse Y")*1.7f,-7,20);
            }
            zoom=Clamp(zoom+Input.mouseScrollDelta.y*.085f,-.42f,.69f);
            if(Input.GetKeyDown(KeyCode.F))yaw=tilt=zoom=0;
            RenderAt(t,cast,view.aspect,wet,yaw,tilt,zoom);
        }
        void Init()
        {
            if(mat)return;
            canvas=GetComponent<MeshRenderer>(); quad=GetComponent<MeshFilter>().sharedMesh;
            original=canvas.sharedMaterial;
            mat=new Material(ink){hideFlags=HideFlags.HideAndDontSave};
            canvas.sharedMaterial=mat;
            cmd=new CommandBuffer{name="Night Ferry / Moon, water and seal"};
            pass=new MaterialPropertyBlock();
            var geometry=new InkMesh();
            var road=new InkMesh();
            FerryTown.Build(geometry); FerryBridge.Build(road,geometry); FerryGrove.Build(geometry);
            mat.SetVectorArray("_Lamps",geometry.lamps); mat.SetVectorArray("_Hues",geometry.hues);
            mat.SetInt("_Count",geometry.count);
            town=geometry.Bake("Town and red maple");
            deck=road.Bake("Slate");
            FerryHero.Build(geometry); hero=geometry.Bake("Wandering swordswoman");
            geometry.Quad(new V(-75,-.52f,-21),new V(75,-.52f,-21),new V(75,-.52f,88),new V(-75,-.52f,88),0x195264);
            river=geometry.Bake("Canal");
            strokes=FerryWind.Strips(); air=FerryWind.Drifts();
            grain=new Texture2D(256,256,TextureFormat.RGBA32,true,true){
                hideFlags=HideFlags.HideAndDontSave,wrapMode=TextureWrapMode.Repeat,filterMode=FilterMode.Trilinear};
            byte[] cells=new byte[256*256*4]; new System.Random(459).NextBytes(cells);
            grain.SetPixelData(cells,0);grain.Apply(true,true);mat.SetTexture("_Grain",grain);
        }
        static RenderTexture Surface(string name,int w,int h,int depth=0,RenderTextureFormat fmt=RenderTextureFormat.ARGBHalf)
        {
            var rt=new RenderTexture(w,h,depth,fmt,RenderTextureReadWrite.Linear){
                hideFlags=HideFlags.HideAndDontSave,name=name,wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Bilinear};
            rt.Create();return rt;
        }
        void Allocate(int w,int h)
        {
            if(page&&page.width==w&&page.height==h&&page.IsCreated())return;
            Free(page);Free(mirror);Free(bloom);Free(haze);
            page=Surface("Lacquer",w,h,24);mirror=Surface("Mirror",w/2,h/2,24);
            bloom=Surface("Bloom",w/4,h/4);haze=Surface("Mist",w/4,h/4);
        }

        // Photo export uses this same path, with a fixed time and orbit.
        public void RenderAt(float time,float age,float aspect,float weather,float turn,float pitch,float close,RenderTexture output=null)
        {
            Init();
            aspect=Clamp(aspect,.55f,3.6f);
            int width=output?output.width:Clamp(view.pixelWidth,Min(1060,maxWidth),maxWidth);
            int height=output?output.height:Min(1800,RoundToInt(width/aspect));
            Allocate(width,height);
            close+=.286f;
            turn-=26;
            pitch-=5.6f;
            float impact=age<0?0:Exp(-7*Abs(age-.315f));
            V pivot=new V(-1,1.15f,0);
            V eye=V.LerpUnclamped(new V(-.46f,1.63f,-6.47f),new V(-.32f,1.49f,-2.72f),close);
            V target=V.LerpUnclamped(new V(.81f,2.52f,9),new V(-.67f,1.22f,1.15f),close);
            var orbit=Quaternion.Euler(pitch,turn,0);
            eye=pivot+orbit*(eye-pivot); target=pivot+orbit*(target-pivot);
            eye.y=Max(.32f,eye.y+.012f*Sin(time*.77f));
            target+=new V(.01f*Sin(time*.6f),.014f*Sin(time*.81f),0)
                +new V(.041f*Sin(age*103),.055f*Cos(age*92),0)*impact;
            var aim=Quaternion.LookRotation(target-eye);
            float fov=43+impact*2.6f;
            mat.SetVector("_Eye",eye);
            mat.SetVector("_Right",aim*V.right);mat.SetVector("_Up",aim*V.up);mat.SetVector("_Forward",aim*V.forward);
            mat.SetVector("_Lens",new Vector4(Tan(fov*Deg2Rad*.5f),aspect,1f/width,1f/height));
            mat.SetVector("_Clock",new Vector4(time,age,weather,impact));

            cmd.Clear();pass.Clear();
            void Draw(Mesh mesh,int stage,float family=0,float reflect=0)
            {
                pass.SetFloat("_Family",family);pass.SetFloat("_Reflect",reflect);
                cmd.DrawMesh(mesh,Matrix4x4.identity,mat,0,stage,pass);
            }
            void Begin(RenderTexture rt){
                cmd.SetRenderTarget(rt);cmd.ClearRenderTarget(true,true,Color.clear);
            }
            bool redraw=!moon||!moon.IsCreated();
            if(redraw){
                Free(moon);moon=Surface("Moon shadow",2048,2048,24,RenderTextureFormat.RHalf);
            }
            bool moving=age>=0&&age<=2;
            if(redraw||shadowInMotion||moving){
                Begin(moon); Draw(town,1);Draw(hero,1,1);Draw(deck,1,2);
            }
            shadowInMotion=moving;
            pass.SetTexture("_ShadowSheet",moon);
            Begin(mirror);
            Draw(quad,2,0,1);Draw(town,3,0,1);Draw(hero,3,1,1);
            if(age>=0)Draw(strokes,4,0,1);
            pass.SetTexture("_Mirror",mirror);
            Begin(page);
            Draw(quad,2);Draw(town,3);Draw(hero,3,1);Draw(deck,3,2);Draw(river,3,3);
            if(age>=0)Draw(strokes,4);
            Draw(air,5);
            pass.SetTexture("_Page",page);
            cmd.SetRenderTarget(haze);Draw(quad,6);
            pass.SetTexture("_Filter",haze);
            cmd.SetRenderTarget(bloom);Draw(quad,7);
            pass.SetTexture("_Filter",bloom);
            cmd.SetRenderTarget(haze);Draw(quad,8);
            pass.SetTexture("_Veil",haze);
            if(output){
                cmd.SetRenderTarget(output);pass.SetFloat("_Photo",1);
                Draw(quad,0);
            }
            Graphics.ExecuteCommandBuffer(cmd);
            pass.SetFloat("_Photo",0);canvas.SetPropertyBlock(pass);
        }

        static void Free(Object o)
        {
            if(!o)return;
            if(Application.isPlaying)Destroy(o);else DestroyImmediate(o);
        }
        void OnDisable()
        {
            if(canvas){canvas.SetPropertyBlock(null);canvas.sharedMaterial=original;}
            if(ownsPipeline&&QualitySettings.renderPipeline==pipeline)QualitySettings.renderPipeline=previous;
            ownsPipeline=false;cmd?.Release();cmd=null;
            Free(sound); Free(grain);Free(mat);Free(moon);Free(mirror);Free(page);Free(bloom);Free(haze);
            Free(town);Free(hero);Free(deck);Free(river);Free(strokes);Free(air);
            mat=null;page=moon=null;
        }
    }
}
