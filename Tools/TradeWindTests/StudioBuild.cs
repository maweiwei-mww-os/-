using System.IO;
using UnityEngine;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine.Rendering;
using ShaderLabCourse.Showcase;

public static class StudioBuild
{
    public static void Build()
    {
        const string scene="Assets/Showcase/TidalEye/TidalEye.unity";
        UnityEditor.SceneManagement.EditorSceneManager.OpenScene(scene);
        var game=Object.FindObjectOfType<TidalEye>();
        if(!game || !game.view || !game.coursePipeline || !game.skyShader)
            throw new System.Exception("Missing the view or URP asset");
        PlayerSettings.companyName="TradeWind";
        PlayerSettings.productName="Trade Wind";
        PlayerSettings.defaultScreenWidth=1440;
        PlayerSettings.defaultScreenHeight=810;
        PlayerSettings.fullScreenMode=FullScreenMode.Windowed;
        PlayerSettings.resizableWindow=true;
        PlayerSettings.runInBackground=false;
        PlayerSettings.SetGraphicsAPIs(BuildTarget.StandaloneWindows64,new[]{GraphicsDeviceType.Direct3D11});
        GraphicsSettings.defaultRenderPipeline=game.coursePipeline;
        QualitySettings.renderPipeline=game.coursePipeline;
        AssetDatabase.SaveAssets();
        bool staging=System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-tradeWindCandidate")>=0;
        var cfg=new BuildPlayerOptions{scenes=new[]{scene},target=BuildTarget.StandaloneWindows64,
            locationPathName=Path.GetFullPath(staging?"Candidate/TradeWind.exe":"../../output/TradeWind/StormIsles/TradeWind.exe"),options=BuildOptions.None};
        var report=BuildPipeline.BuildPlayer(cfg);
        Debug.Log("ATLAS BUILD "+report.summary.result+" errors="+report.summary.totalErrors);
        if(report.summary.result!=BuildResult.Succeeded)throw new System.Exception("Build failed");
    }
}
