using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;
using UnityEngine.Rendering;
using ShaderLabCourse.Showcase;
using System.IO;

// Build only in the detached project created by Stage.ps1 -Storm.
public static class BuildStorm
{
    public static void Build()
    {
        const string scene="Assets/Showcase/TidalEye/TidalEye.unity";
        UnityEditor.SceneManagement.EditorSceneManager.OpenScene(scene);
        var game=Object.FindObjectOfType<TidalEye>();
        if(!game || !game.view || !game.coursePipeline || !game.skyShader)
            throw new System.Exception("Missing the view or URP asset");
        bool review=File.Exists("Assets/StormProof.cs");
        PlayerSettings.companyName="TradeWind";
        PlayerSettings.productName=review?"Storm Proof":"Trade Wind";
        PlayerSettings.defaultScreenWidth=review?1920:1440;
        PlayerSettings.defaultScreenHeight=review?1080:810;
        PlayerSettings.fullScreenMode=FullScreenMode.Windowed;
        PlayerSettings.resizableWindow=true;
        PlayerSettings.runInBackground=review;
        PlayerSettings.SetGraphicsAPIs(BuildTarget.StandaloneWindows64,new[]{GraphicsDeviceType.Direct3D11});
        GraphicsSettings.defaultRenderPipeline=game.coursePipeline;
        QualitySettings.renderPipeline=game.coursePipeline;
        AssetDatabase.SaveAssets();
        var path=review?"Proof/Proof.exe":"../../output/TradeWind/StormIsles/TradeWind.exe";
        var cfg=new BuildPlayerOptions{scenes=new[]{scene},target=BuildTarget.StandaloneWindows64,
            locationPathName=Path.GetFullPath(path),options=BuildOptions.None};
        var report=BuildPipeline.BuildPlayer(cfg);
        Debug.Log("STORM BUILD "+report.summary.result+" errors="+report.summary.totalErrors);
        if(report.summary.result!=BuildResult.Succeeded)throw new System.Exception("Build failed");
    }
}
