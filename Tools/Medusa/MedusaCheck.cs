using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.Build.Reporting;
using UnityEngine;
using UnityEngine.Rendering;
using ShaderLabCourse.Medusa;

// Run from a disposable test project in tmp/MedusaTest. Does not change
// the main project's bootstrap scene or render pipeline.
public static class MedusaCheck
{
    const string Scene = "Assets/Showcase/Medusa/Medusa.unity";
    static string Dir => Path.GetFullPath("../../output/Medusa");

    public static void Run()
    {
        string[] args=Environment.GetCommandLineArgs();
        string mode=args[Array.IndexOf(args,"-medusaMode")+1];
        Debug.Log("Medusa GPU "+SystemInfo.graphicsDeviceName);
        Directory.CreateDirectory(Dir);
        if (!File.Exists(Scene))
        {
            var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
            new GameObject("Medusa").AddComponent<MedusaScreen>();
            if (!EditorSceneManager.SaveScene(scene,Scene)) throw new Exception("Could not save Medusa scene");
        }
        var loaded=EditorSceneManager.OpenScene(Scene);
        if(loaded.rootCount!=1 || loaded.GetRootGameObjects()[0].GetComponent<MedusaScreen>()==null)
            throw new Exception("Expected a single MedusaScreen");
        var shader=Resources.Load<Shader>("Medusa");
        if(!shader || !shader.isSupported) throw new Exception("Missing or unsupported Medusa shader");
        CheckRender(shader,mode=="film");
        foreach(var message in ShaderUtil.GetShaderMessages(shader))
        {
            Debug.Log($"Medusa {message.severity} {message.line} {message.message}");
            if (message.severity.ToString()=="Error") throw new Exception(message.message);
        }
        if(mode!="build") return;
        PlayerSettings.productName="Medusa";
        PlayerSettings.companyName="ShaderLabCourse";
        PlayerSettings.defaultScreenWidth=1280;
        PlayerSettings.defaultScreenHeight=720;
        PlayerSettings.fullScreenMode=FullScreenMode.Windowed;
        PlayerSettings.resizableWindow=true;
        PlayerSettings.runInBackground=false;
        var pipe=AssetDatabase.LoadAssetAtPath<RenderPipelineAsset>("Assets/Settings/CourseURP.asset");
        if (!pipe) throw new Exception("Missing URP");
        GraphicsSettings.defaultRenderPipeline=pipe;
        QualitySettings.renderPipeline=pipe;
        var result=BuildPipeline.BuildPlayer(new [] {Scene},Path.Combine(Dir,"Medusa.exe"),
            BuildTarget.StandaloneWindows64,BuildOptions.None);
        Debug.Log("Medusa build "+result.summary.result);
        if(result.summary.result!=BuildResult.Succeeded) throw new Exception("Medusa build failed");
    }

    static void CheckRender(Shader shader,bool film)
    {
        const int w=1920, h=1080;
        var mat=new Material(shader);
        var rt=RenderTexture.GetTemporary(w,h,0,RenderTextureFormat.ARGB32,RenderTextureReadWrite.sRGB);
        var export=RenderTexture.GetTemporary(rt.descriptor);
        var cpu=new Texture2D(w,h,TextureFormat.RGB24,false,true);
        var prev=RenderTexture.active;
        var cmd=new CommandBuffer();
        try
        {
            void Draw(float time,Vector4 pointer)
            {
                mat.SetVector("_Frame",new Vector4(w,h,time,0));
                mat.SetVector("_Pointer",pointer);
                cmd.Clear();
                cmd.SetRenderTarget(rt);
                cmd.ClearRenderTarget(false,true,Color.black);
                cmd.DrawProcedural(Matrix4x4.identity,mat,0,MeshTopology.Triangles,3);
                Graphics.ExecuteCommandBuffer(cmd);
                // D3D offscreen readback runs in the opposite row order from
                // the player backbuffer. Copy vertically for the encoder only.
                if (SystemInfo.graphicsUVStartsAtTop)
                {
                    Graphics.Blit(rt,export,new Vector2(1,-1),new Vector2(0,1));
                    RenderTexture.active=export;
                }
                else RenderTexture.active=rt;
                cpu.ReadPixels(new Rect(0,0,w,h),0,0,false);
            }
            var centre=new Vector4(.5f,.5f,0,0);
            Draw(0,centre);
            byte[] image=cpu.GetRawTextureData();
            if (cpu.GetPixel(w/4,9*h/10).g <= cpu.GetPixel(w/4,h/10).g)
                throw new Exception("Expected lit water above the dark ocean");
            File.WriteAllBytes(Path.Combine(Dir,"Medusa.png"),cpu.EncodeToPNG());
            double Delta(byte[] reference)
            {
                byte[] now=cpu.GetRawTextureData();
                double change=0;
                for(int i=0;i<reference.Length;i+=29) change+=Math.Abs(now[i]-reference[i]);
                return change*29/reference.Length;
            }
            Draw(3.6f,centre);
            double motion=Delta(image);
            image=cpu.GetRawTextureData();
            Draw(3.6f,new Vector4(.50f,.50f,1,0));
            double click=Delta(image);
            image=cpu.GetRawTextureData();
            Draw(3.6f,new Vector4(.50f,.50f,1,0));
            double paused=Delta(image);
            Debug.Log($"Medusa render check motion={motion:F4} click={click:F4} repeat={paused:F4}");
            if(motion<1 || click<.1 || paused>.001) throw new Exception("Shader regression: movement, click or pause");
            if(!film) return;
            const string dir="Frames";
            Directory.CreateDirectory(dir);
            for (int index=0;index<360;index++)
            {
                float time=index/30f;
                float turn=Mathf.SmoothStep(0,1,Mathf.InverseLerp(3,6,time))*
                    Mathf.SmoothStep(0,1,Mathf.InverseLerp(11,8,time));
                float touch=Mathf.SmoothStep(0,1,Mathf.InverseLerp(5.5f,6,time))*
                    Mathf.SmoothStep(0,1,Mathf.InverseLerp(8.9f,8.2f,time));
                Draw(time,new Vector4(.5f+.22f*turn*Mathf.Sin(1.3f*time),.5f+.12f*turn*Mathf.Cos(1.65f*time),touch,0));
                File.WriteAllBytes(Path.Combine(dir,index.ToString("D4")+".jpg"),cpu.EncodeToJPG(97));
                if(index%60==0) Debug.Log($"Medusa capture {index}");
            }
            Debug.Log("Medusa captured 360 frames");
        }
        finally
        {
            RenderTexture.active=prev;
            RenderTexture.ReleaseTemporary(rt);
            RenderTexture.ReleaseTemporary(export);
            cmd.Release();
            UnityEngine.Object.DestroyImmediate(cpu);
            UnityEngine.Object.DestroyImmediate(mat);
        }
    }
}
