using UnityEngine;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using System.IO;
using ShaderLabCourse.Showcase;

public static class BuildFilm
{
    public static void Capture()
    {
        const string scene="Assets/Showcase/TidalEye/TidalEye.unity";
        var world=UnityEditor.SceneManagement.EditorSceneManager.OpenScene(scene);
        var source=Object.FindObjectOfType<TidalEye>();
        if(!source || !source.view || !source.skyShader || !source.coursePipeline)
            throw new System.Exception("Missing source camera or course pipeline");
        PlayerSettings.companyName="TradeWind";
        PlayerSettings.productName="TideReel";
        PlayerSettings.defaultScreenWidth=1920;
        PlayerSettings.defaultScreenHeight=1080;
        PlayerSettings.runInBackground=true;
        PlayerSettings.fullScreenMode=FullScreenMode.Windowed;
        PlayerSettings.resizableWindow=false;
        PlayerSettings.usePlayerLog=true;
        PlayerSettings.SetGraphicsAPIs(BuildTarget.StandaloneWindows64,new[]{GraphicsDeviceType.Direct3D11});
        // Keep the real in-scene pipeline active in the isolated Windows player.
        GraphicsSettings.defaultRenderPipeline=source.coursePipeline;
        QualitySettings.renderPipeline=source.coursePipeline;
        AssetDatabase.SaveAssets();
        var config=new BuildPlayerOptions{
            scenes=new[]{scene},target=BuildTarget.StandaloneWindows64,
            locationPathName=Path.GetFullPath("Player/TideReel.exe"),options=BuildOptions.None
        };
        var report=BuildPipeline.BuildPlayer(config);
        Debug.Log("TideReel build "+report.summary.result+" / "+report.summary.totalErrors);
        if(report.summary.result!=BuildResult.Succeeded) throw new System.Exception("TideReel build failed");
    }
}
