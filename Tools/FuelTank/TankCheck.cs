using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.Build.Reporting;
using UnityEngine;
using UnityEngine.Rendering;
using ShaderLabCourse.FuelTank;

// Entrypoint for the isolated Unity smoke project. No changes to the book's build settings.
public static class TankCheck
{
    static string Dir => Path.GetFullPath("../../output/FuelTank");

    public static void Run()
    {
        string[] args = Environment.GetCommandLineArgs();
        string mode = args[Array.IndexOf(args,"-tankMode")+1];
        Debug.Log("Tank test GPU "+SystemInfo.graphicsDeviceName);
        Directory.CreateDirectory(Dir);
        const string path = "Assets/Showcase/FuelTank/FuelTank.unity";
        if (!File.Exists(path))
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
            var demo = new GameObject("Fuel tank | SPH").AddComponent<TankDemo>();
            demo.pipeline = AssetDatabase.LoadAssetAtPath<RenderPipelineAsset>("Assets/Settings/CourseURP.asset");
            if (!demo.pipeline || !EditorSceneManager.SaveScene(scene,path)) throw new Exception("Scene creation failed");
        }
        else EditorSceneManager.OpenScene(path);
        using (var s = new TankSph(.615f,true))
        using (var r = new TankRenderer(3))
        {
            TankDemo.Preload(s);
            float[] bays = new float[4];
            int n = s.Count;
            foreach (int sample in new [] { 0, 30, 120, 240, 360, 480, 600 })
            {
                if (sample>0)
                {
                    int steps = sample==30?30:sample==120?90:120;
                    for (int j=0;j<steps;j++)
                    {
                        float time = (sample-steps+j)/120f;
                        s.Step(TankSph.FixedStep,TankDemo.Flight(time));
                    }
                }
                r.Render(s);
                r.Measure(s,1,bays);
                var p = new Vector4[n];
                s.Particles.GetData(p);
                double x=0, v=0;
                int bad=0;
                foreach (var point in p)
                {
                    x+=point.x;
                    v+=point.w;
                    if (!(Mathf.Abs(point.x)<=1.971f && Mathf.Abs(point.z)<=.971f && point.y>=.029f && point.y<=1.151f)) bad++;
                    if (Mathf.Abs(point.x-Mathf.Clamp(Mathf.Round(point.x),-1,1))<.05998f)
                    {
                        float dy=(point.y-.79f)/.184f;
                        float dz=(point.z-.62f*Mathf.Clamp(Mathf.Round(point.z/.62f),-1,1))/.148f;
                        if (!(dy*dy+dz*dz<=1.001f || point.y<=.13201f && Mathf.Abs(point.z)<=.19201f)) bad++;
                    }
                }
                Debug.Log($"Tank frame {sample} n={n} x={x/n:F3}, v={v/n:F3} bad={bad}, bins={string.Join(",",bays)} probes={string.Join(",",r.WetFraction)}");
                if (bad!=0 || s.Count!=n || bays[0]+bays[1]+bays[2]+bays[3]!=n)
                    throw new Exception("Particle conservation / bounds failure");
                var prev = RenderTexture.active;
                RenderTexture.active = r.Image;
                var tex = new Texture2D(r.Image.width,r.Image.height,TextureFormat.RGB24,false,true);
                tex.ReadPixels(new Rect(0,0,tex.width,tex.height),0,0,false);
                File.WriteAllBytes(Path.Combine(Dir,"test"+sample+".jpg"),tex.EncodeToJPG(97));
                UnityEngine.Object.DestroyImmediate(tex);
                RenderTexture.active = prev;
            }
            int removed=s.Drain(2006);
            r.Render(s);
            r.Measure(s,1,bays);
            if (removed!=2006 || bays[0]+bays[1]+bays[2]+bays[3]!=n-removed) throw new Exception("Drain");
            int added=s.Refill(removed);
            if (added!=removed || s.Count!=n) throw new Exception("Refill");
            s.Step(.1f,Vector3.down*9.81f);
            s.Drain(n);
            r.Render(s);
            r.Measure(s,1,bays);
            if(s.Count!=0 || bays[0]+bays[1]+bays[2]+bays[3]!=0 || s.Refill(2006)!=2006)
                throw new Exception("Empty tank");
            Debug.Log($"Tank capacity = {TankSph.CapacityLitres:F2} L, initial = {n*TankSph.UnitLitres:F2} L, transfer = {removed*TankSph.UnitLitres:F2} L");
        }
        using (var s = new TankSph(.615f,false))
        {
            var p = new Vector4[s.Count];
            foreach (var force in new [] { 0, -12, 12 })
            {
                for (int j=0;j<(force>0?240:120);j++)
                    s.Step(TankSph.FixedStep,new Vector3(force,-9.81f,0));
                s.Particles.GetData(p,0,0,p.Length);
                double meanX=0,v=0;
                foreach (var q in p) { meanX+=q.x; v+=q.w; }
                meanX/=p.Length;
                Debug.Log($"Tank force = {force} meanX {meanX:F4} v {v/p.Length:F4}");
                if (!(force==0 ? Math.Abs(meanX)<.02 : meanX*force>.1)) throw new Exception("Response to gravity or lateral force");
            }
        }
        Debug.Log("Tank checks passed: "+mode);
        if (mode!="build") return;
        PlayerSettings.productName="FuelTank";
        PlayerSettings.companyName="ShaderLabCourse";
        PlayerSettings.defaultScreenWidth=1280;
        PlayerSettings.defaultScreenHeight=720;
        PlayerSettings.fullScreenMode=FullScreenMode.Windowed;
        PlayerSettings.resizableWindow=true;
        PlayerSettings.runInBackground=true;
        var pipe = AssetDatabase.LoadAssetAtPath<RenderPipelineAsset>("Assets/Settings/CourseURP.asset");
        GraphicsSettings.defaultRenderPipeline=pipe;
        QualitySettings.renderPipeline=pipe;
        var report=BuildPipeline.BuildPlayer(new [] {path},Path.Combine(Dir,"FuelTank.exe"),BuildTarget.StandaloneWindows64,BuildOptions.None);
        Debug.Log("Tank build "+report.summary.result);
        if (report.summary.result!=BuildResult.Succeeded) throw new Exception("Tank build failed");
    }
}
