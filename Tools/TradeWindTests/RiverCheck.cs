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
            var dest=Path.GetFullPath("../../output/TradeWind/Orchard");
            Directory.CreateDirectory(dest);
            game.SetRiver(true);
            if(!game.riverCrags || game.riverCrags.vertexCount<100 || game.village.houses.vertexCount<100
                || game.village.wheel.vertexCount<100 || game.garden.vertexCount<100
                || game.wildlife.lilies.vertexCount<100 || game.wildlife.swan.vertexCount<100)
                throw new Exception("Missing riverbank meshes");
            foreach(string cueName in new[]{"Catch","Lift"})
                for(int k=1;k<=6;k++)
                {
                    var sample=Resources.Load<AudioClip>("TradeWindOars/"+cueName+k);
                    if(!sample || sample.length<.12f)throw new Exception("River foley missing "+cueName+k);
                }
            foreach(var shader in new[]{Resources.Load<Shader>("TradeWind/HighRiver"),game.GetComponent<MeshRenderer>().sharedMaterial.shader})
            {
                foreach(var msg in ShaderUtil.GetShaderMessages(shader))
                    Debug.Log("RiverCheck "+msg.severity+" "+msg.file+" "+msg.line+" "+msg.message);
                if(ShaderUtil.ShaderHasError(shader))throw new Exception("Shader error in "+shader.name);
            }
            if(game.valley==null)throw new Exception("Missing river");
            game.WriteRiverFrames(dest);
            if(Array.IndexOf(args,"-makePlayer")<0)return;
            var cue=Resources.Load<AudioClip>("TradeWindScore/Orchard");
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
            SetRiverLens(1);orbitYaw=-25;clearing=0;Frame("Rain");SetRiverLens(0);clearing=1;
            for(int j=0;j<12;j++)SailRiver(1/24f,1,0,false);
            Frame("FirstPull");
            if(pass.GetFloat("_CutActive")<.5f)throw new Exception("Stroke has no wake");
            for(int j=0;j<170;j++)SailRiver(1/24f,0,0,false);
            Frame("Still");
            if(pass.GetFloat("_CutActive")>.5f)throw new Exception("Idle blade still kicking");
            RiverStart();
            for(int j=0;j<285;j++)SailRiver(.033f,1,0,false);
            SetRiverLens(1);orbitYaw=36;Frame("Mill");SetRiverLens(0);
            for(int j=0;j<215;j++)SailRiver(.033f,1,0,false);
            Frame("Bend");
            SetRiverLens(1);orbitYaw=62;clearing=.95f;
            for(int j=0;j<70 && RiverSkiffClear();j++)SailRiver(.033f,1,0,false);
            Frame("Near");
            for(int j=0;j<4;j++)SailRiver(.025f,1,0,false);
            Frame("Drive");
            for(int j=0;j<17;j++)SailRiver(.025f,1,0,false);
            Frame("Recovery");
            orbitYaw=159;Frame("Traveller");
            SetRiverLens(2);clearing=1;Frame("Orchard");
            for(int j=0;j<185;j++)SailRiver(.033f,1,0,false);
            SetRiverLens(1);orbitYaw=115;Frame("Landing");
            for(int j=0;j<545;j++)SailRiver(.033f,1,0,false);
            SetRiverLens(2);orbitYaw=32;Frame("Crossing");
            SetRiverLens(0);Frame("Reach");
            for(int j=0;j<1000;j++)SailRiver(.033f,1,0,true);
            SetRiverLens(2);orbitYaw=76;Frame("Stair");
            SetRiverLens(0);
            for(int j=0;j<2800;j++)SailRiver(.033f,1,0,true);
            Frame("Source");
            for(int j=0;j<680;j++)SailRiver(.033f,1,0,true);
            if(boat.z!=TradeWind.RiverValley.End)throw new Exception("Navigation failed");
            for(int j=0;j<170;j++)SailRiver(.033f,0,1,false);
            Frame("Return");
            if(heading<80 || riverSpeed!=0)throw new Exception("Failed to turn in place");
            RiverStart();
            for(int j=0;j<360;j++)SailRiver(.033f,-1,-.2f,false);
            if(boat.z>=0 || riverSpeed>=0 || heading>=0)throw new Exception("Reverse steering failed");
            riverWeather=1;
            for(int j=0;j<500;j++)SailRiver(.033f,0,0,false);
            if(clearing>.01 || riverSpeed!=0)throw new Exception("Overcast or idle failed");
            riverWeather=2;
            for(int j=0;j<100;j++)SailRiver(.033f,0,0,false);
            if(clearing<.99f)throw new Exception("Clearing failed");
            Debug.Log("RiverCheck cruise, bank, turn, reverse and sky passed");
            RiverStart();
            Object.DestroyImmediate(image);Object.DestroyImmediate(camera);
        }
        bool RiverSkiffClear()=>TradeWind.RiverShip.Blade(rowPhase,pull).y>-.187f;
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
            const int w=1600,h=900;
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
            // Verify the actual player loads the recorded river bed and starts
            // the two one-shots. The deterministic camera take then runs paused.
            RiverStart();
            riverQuiet=false;
            session.RiverSound(.04f,true,0,orbitYaw,zoom);
            for(int j=0;j<5;j++)SailRiver(1/24f,1,0,false);
            int playingOars=0;
            bool flow=false;
            foreach(var voice in GetComponentsInChildren<AudioSource>(true))
            {
                if(!voice.isPlaying)continue;
                if(voice.clip && voice.clip.name=="Current")flow=true;
                if(!voice.clip && !voice.loop)playingOars++;
            }
            Debug.Log("River foley current "+flow+", active blade voices "+playingOars);
            riverHidden=true;riverPaused=true;
            var target=new RenderTexture(w,h,0,RenderTextureFormat.ARGB32,RenderTextureReadWrite.Linear);
            var image=new Texture2D(w,h,TextureFormat.RGB24,false,true);
            string dir=Path.GetFullPath(Path.Combine(Application.dataPath,"../../../../tmp/CloudStudio/OrchardFrames"));
            Directory.CreateDirectory(dir);
            skyResolution=w;
            // Deterministic steering at 24 Hz. Render and read back the live player passes.
            RiverStart();
            riverHidden=true;riverPaused=true;
            for(int k=0;k<576;k++)
            {
                float u=k/575f;
                SailRiver(1/24f,1,0,false);
                float dolly=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.045f,.935f,u));
                clearing=1-.14f*Mathf.Pow(Mathf.Sin(u*3.141593f),4);
                orbitYaw=11.2f+21*dolly+82*Mathf.SmoothStep(0,1,Mathf.InverseLerp(.395f,1.04f,u));
                pitch=4.8f-.62f*dolly;
                zoom=10.07f-1.83f*dolly;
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
