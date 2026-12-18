using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace NightFerry.Editor
{
    public static class FerryWorkshop
    {
        const string Root="Assets/ShaderLabCourse/Showcase/NightFerry/";
        const string PathToScene=Root+"NightFerry.unity";

        [MenuItem("ShaderLab Course/Night Ferry/Open")]
        public static void Open()
        {
            if(!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())return;
            EditorSceneManager.OpenScene(PathToScene);
        }
        static NightFerryScene Compose()
        {
            var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
            var go=new GameObject("Ferry | View",typeof(Camera),typeof(AudioListener));
            var cam=go.GetComponent<Camera>();
            cam.tag="MainCamera";
            cam.orthographic=true;cam.orthographicSize=.5f;cam.transform.position=new Vector3(0,0,-2);
            cam.clearFlags=CameraClearFlags.SolidColor;cam.backgroundColor=Color.black;
            cam.allowMSAA=false;cam.allowHDR=false;
            var page=GameObject.CreatePrimitive(PrimitiveType.Quad);
            page.name="夜渡 | Night Ferry";
            UnityEngine.Object.DestroyImmediate(page.GetComponent<Collider>());
            page.transform.localScale=new Vector3(2,1,1);
            var mesh=page.GetComponent<MeshRenderer>();
            mesh.shadowCastingMode=ShadowCastingMode.Off;mesh.receiveShadows=false;
            var art=page.AddComponent<NightFerryScene>();
            art.ink=AssetDatabase.LoadAssetAtPath<Shader>(Root+"NightFerry.shader");
            art.view=cam;
            art.pipeline=AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>("Assets/ShaderLabCourse/Settings/CourseURP.asset");
            if(!art.pipeline||!art.ink||!EditorSceneManager.SaveScene(scene,PathToScene))
                throw new InvalidOperationException("Missing pipeline, shader or scene");
            return art;
        }

        // A batch entry point for a disposable studio. Never replace a user's saved scene.
        public static void Capture()
        {
            var args=Environment.GetCommandLineArgs();
            int dir=Array.IndexOf(args,"-ferryOut");
            if(!Application.isBatchMode || dir<0 || !Application.dataPath.EndsWith("/NightFerryStudio/Assets"))
                throw new InvalidOperationException("Run in temporary NightFerryStudio with -ferryOut");
            string path=args[dir+1];
            Directory.CreateDirectory(path);
            var art=Compose();
            GraphicsSettings.defaultRenderPipeline=art.pipeline;
            QualitySettings.renderPipeline=art.pipeline;
            var rt=new RenderTexture(1920,1080,0,RenderTextureFormat.ARGB32,RenderTextureReadWrite.Linear);
            var pic=new Texture2D(rt.width,rt.height,TextureFormat.RGB24,false,true);
            void Shot(string name,float at,float phase,float wet=.72f,float turn=0,float tilt=0,float zoom=0)
            {
                art.RenderAt(at,phase,(float)rt.width/rt.height,wet,turn,tilt,zoom,rt);
                var last=RenderTexture.active;
                RenderTexture.active=rt;
                pic.ReadPixels(new Rect(0,0,rt.width,rt.height),0,0,false);
                RenderTexture.active=last;
                File.WriteAllBytes(Path.Combine(path,name+".png"),pic.EncodeToPNG());
                Debug.Log("NightFerry: captured "+name);
            }
            Shot("Moon",4,-1);
            Shot("Cast",4.64f,.64f);
            Shot("Close",5.52f,-1,.48f,40,3,.56f);
            Shot("Wave",5.12f,1.12f,1,26,2,-.09f);
            foreach(var message in ShaderUtil.GetShaderMessages(art.ink)){
                Debug.Log("NightFerry: "+message.severity+" "+message.file+":"+message.line+" "+message.message);
            }
            if(ShaderUtil.ShaderHasError(art.ink))throw new Exception("Shader failed to compile");
            UnityEngine.Object.DestroyImmediate(pic);UnityEngine.Object.DestroyImmediate(rt);
            if(Array.IndexOf(args,"-reel")>=0)Reel(art);
            if(Array.IndexOf(args,"-makePlayer")<0)return;
            PlayerSettings.companyName="ShaderLabCourse";PlayerSettings.productName="Night Ferry";
            PlayerSettings.defaultScreenWidth=1600;PlayerSettings.defaultScreenHeight=900;
            PlayerSettings.fullScreenMode=FullScreenMode.Windowed;PlayerSettings.resizableWindow=true;
            PlayerSettings.SetGraphicsAPIs(BuildTarget.StandaloneWindows64,new[]{GraphicsDeviceType.Direct3D11});
            AssetDatabase.SaveAssets();
            var report=BuildPipeline.BuildPlayer(new BuildPlayerOptions{
                scenes=new[]{PathToScene},locationPathName=Path.Combine(path,"NightFerry.exe"),
                target=BuildTarget.StandaloneWindows64, options=BuildOptions.None
            });
            Debug.Log("NightFerry: build "+report.summary.result+" errors "+report.summary.totalErrors);
            if(report.summary.result!=BuildResult.Succeeded) throw new Exception("Player build failed");
        }
        static void Reel(NightFerryScene art)
        {
            const int fps=30,seconds=9,rate=48000;
            var rt=new RenderTexture(1600,900,0,RenderTextureFormat.ARGB32,RenderTextureReadWrite.Linear);
            var pic=new Texture2D(rt.width,rt.height,TextureFormat.RGB24,false,true);
            Directory.CreateDirectory("Frames");
            for(int i=0;i<fps*seconds;i++){
                float sec=i/(float)fps,age=sec-2.1f;
                float ease=Mathf.SmoothStep(0,1,sec/seconds);
                art.RenderAt(2+sec,age<0||age>NightFerryScene.Duration?-1:age,16/9f,.72f,
                    -3+39*ease,1+3*ease,-.09f+.64f*ease,rt);
                var last=RenderTexture.active;
                RenderTexture.active=rt;
                pic.ReadPixels(new Rect(0,0,rt.width,rt.height),0,0,false);
                RenderTexture.active=last;
                File.WriteAllBytes("Frames/"+i.ToString("0000")+".jpg",pic.EncodeToJPG(98));
            }
            float[] score=FerrySound.Score(rate,rate*seconds,.72f,2.1f);
            var raw=new byte[score.Length*4];
            Buffer.BlockCopy(score,0,raw,0,raw.Length);
            File.WriteAllBytes("Frames/sound.f32",raw);
            UnityEngine.Object.DestroyImmediate(pic);UnityEngine.Object.DestroyImmediate(rt);
            Debug.Log("NightFerry: reel complete");
        }
    }
}
