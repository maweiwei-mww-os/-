using UnityEngine;
using UnityEngine.Rendering;
using System.IO;
using System;
using Object=UnityEngine.Object;
#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.Build.Reporting;
#endif
namespace ShaderLabCourse.Showcase
{
    public sealed partial class TidalEye
    {
        void WriteImage(RenderTexture target,Texture2D image,string file)
        {
            var before=RenderTexture.active;
            uniforms.SetFloat("_Postcard",1);
            cmd.Clear();cmd.SetRenderTarget(target);
            cmd.DrawMesh(quad,Matrix4x4.identity,canvas.sharedMaterial,0,0,uniforms);
            Graphics.ExecuteCommandBuffer(cmd);RenderTexture.active=target;
            image.ReadPixels(new Rect(0,0,target.width,target.height),0,0,false);
            RenderTexture.active=before;
            File.WriteAllBytes(file,image.EncodeToJPG(96));
        }
#if UNITY_EDITOR
        public static void RiverCheck()
        {
            const string path="Assets/Showcase/TidalEye/TidalEye.unity";
            UnityEditor.SceneManagement.EditorSceneManager.OpenScene(path);
            var game=Object.FindObjectOfType<TidalEye>();
            GraphicsSettings.defaultRenderPipeline=game.coursePipeline;
            QualitySettings.renderPipeline=game.coursePipeline;
            var args=Environment.GetCommandLineArgs();
            var dest=Path.GetFullPath("../../output/TradeWind/HighRiver");
            Directory.CreateDirectory(dest);
            game.SetRiver(true);
            foreach(var shader in new[]{Resources.Load<Shader>("TradeWind/HighRiver"),game.GetComponent<MeshRenderer>().sharedMaterial.shader})
            {
                foreach(var msg in ShaderUtil.GetShaderMessages(shader))
                    Debug.Log("RiverCheck "+msg.severity+" "+msg.file+" "+msg.line+" "+msg.message);
                if(ShaderUtil.ShaderHasError(shader))throw new Exception("Shader error in "+shader.name);
            }
            if(game.valley==null)throw new Exception("Missing river");
            game.WriteRiverFrames(dest);
            if(Array.IndexOf(args,"-makePlayer")<0)return;
            var cue=Resources.Load<AudioClip>("TradeWindScore/HighRiver");
            if(!cue || cue.length<40)throw new Exception("River cue not ready");
            Debug.Log("RiverCheck score seconds "+cue.length);
            PlayerSettings.companyName="TradeWind"; PlayerSettings.productName="Trade Wind";
            PlayerSettings.defaultScreenWidth=1600;PlayerSettings.defaultScreenHeight=900;
            PlayerSettings.fullScreenMode=FullScreenMode.Windowed;PlayerSettings.resizableWindow=true;
            PlayerSettings.runInBackground=false;
            PlayerSettings.SetGraphicsAPIs(BuildTarget.StandaloneWindows64,new[]{GraphicsDeviceType.Direct3D11});
            AssetDatabase.SaveAssets();
            var report=BuildPipeline.BuildPlayer(new BuildPlayerOptions{
                scenes=new[]{path},target=BuildTarget.StandaloneWindows64,locationPathName=Path.Combine(dest,"TradeWind.exe")});
            Debug.Log("RiverCheck player "+report.summary.result+" errors "+report.summary.totalErrors);
            if(report.summary.result!=BuildResult.Succeeded || report.summary.totalErrors!=0)throw new Exception("Player failed");
        }
        void WriteRiverFrames(string dest)
        {
            const int w=1600,h=900;
            skyResolution=w;
            var camera=new RenderTexture(w,h,0,RenderTextureFormat.ARGB32,RenderTextureReadWrite.Linear);
            var image=new Texture2D(w,h,TextureFormat.RGB24,false,true);
            void Frame(string name)
            {
                DrawRiver(w/(float)h);
                WriteImage(camera,image,Path.Combine(dest,name+".jpg"));
                Debug.Log("RiverCheck "+name+" "+boat);
            }
            Frame("Departure");
            for(int j=0;j<500;j++)SailRiver(.033f,1,0,false);
            Frame("Bend");
            SetRiverLens(1);orbitYaw=28;Frame("Abbey");
            for(int j=0;j<730;j++)SailRiver(.033f,1,0,false);
            SetRiverLens(2);orbitYaw=70;Frame("Crossing");
            SetRiverLens(0);Frame("Reach");
            for(int j=0;j<1600;j++)SailRiver(.033f,1,0,true);
            Frame("Source");
            for(int j=0;j<400;j++)SailRiver(.033f,1,0,true);
            if(boat.z>TradeWind.RiverValley.End || boat.z<1300)throw new Exception("Navigation failed");
            for(int j=0;j<170;j++)SailRiver(.033f,0,1,false);
            Frame("Return");
            RiverStart();
            Object.DestroyImmediate(image);Object.DestroyImmediate(camera);
        }
#else
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void RiverProof()
        {
            if(Array.IndexOf(Environment.GetCommandLineArgs(),"-river-proof")<0)return;
            Application.runInBackground=true;
            var eye=Object.FindObjectOfType<TidalEye>();
            eye.StartCoroutine(eye.TestRiver());
        }
        System.Collections.IEnumerator TestRiver()
        {
            const int w=1280,h=720;
            yield return null;
            yield return null;
            if(!onRiver || !riverScore || !riverScore.clip || !riverScore.loop || !riverFrame)
            {
                Debug.LogError("River startup failed");Application.Quit(3);yield break;
            }
            Debug.Log("River score loaded "+riverScore.clip.length+"s, playing "+riverScore.isPlaying);
            SetRiver(false);
            yield return null;
            yield return null;
            if(onRiver || uniforms.GetFloat("_HighRiver")>.5f)
            {
                Debug.LogError("Classic coast did not resume");Application.Quit(4);yield break;
            }
            SetRiver(true);
            yield return null;
            Debug.Log("River resumed "+onRiver+", score "+riverScore.isPlaying);
            riverHidden=true;riverPaused=true;
            var target=new RenderTexture(w,h,0,RenderTextureFormat.ARGB32,RenderTextureReadWrite.Linear);
            var image=new Texture2D(w,h,TextureFormat.RGB24,false,true);
            string dir=Path.GetFullPath(Path.Combine(Application.dataPath,"../../../../tmp/CloudStudio/RiverFrames"));
            Directory.CreateDirectory(dir);
            skyResolution=w;
            // Deterministic steering at 24 Hz. Render and read back the live player passes.
            riverTime=0;
            for(int k=0;k<576;k++)
            {
                float u=k/575f;
                SailRiver(1/24f,1,0,false);
                float dolly=Mathf.SmoothStep(0,1,u);
                orbitYaw=2+24*dolly;
                pitch=8-4.1f*dolly;
                zoom=20-6*dolly;
                yield return null;
                WriteImage(target,image,Path.Combine(dir,k.ToString("D4")+".jpg"));
                if(k%96==0)Debug.Log("River proof frame "+k+" at "+boat);
            }
            Debug.Log("River proof complete "+boat);
            Application.Quit(0);
        }
#endif
    }
}
