using UnityEditor;
using UnityEngine;
using System;
using UnityEngine.Rendering;
using UnityEditor.Build.Reporting;
using System.IO;
using ShaderLabCourse.Showcase;
public static class MedusaBayCheck
{
    public static void Run()
    {
        const string path="Assets/Showcase/TidalEye/TidalEye.unity";
        var args=Environment.GetCommandLineArgs();
        string mode=args[Array.IndexOf(args,"-bayMode")+1];
        bool lod=mode=="lod" || mode=="lodbuild";
        bool scope=mode=="scope" || mode=="scopebuild" || lod;
        bool profile=mode=="coast" || mode=="coastbuild" || scope;
        bool port=mode=="port" || mode=="portbuild" || profile;
        bool quiet=mode=="quiet" || mode=="quietbuild";
        bool realms=mode=="realms" || mode=="realmsbuild";
        bool ring=realms || mode=="ring" || mode=="ringbuild";
        bool card=ring || mode=="card" || mode=="cardbuild";
        string folder=realms?"TheFellowship":ring?"Ring":card?"Card":quiet?"Quiet":lod?"Detail":scope?"Scope":profile?"Coast":port?"Harbor":"Medusa";
        string dest=Path.GetFullPath("../../output/TradeWind/"+folder);
        Directory.CreateDirectory(dest);
        var scene=UnityEditor.SceneManagement.EditorSceneManager.OpenScene(path);
        var eye=UnityEngine.Object.FindObjectOfType<TidalEye>();
        GraphicsSettings.defaultRenderPipeline=eye.coursePipeline;
        QualitySettings.renderPipeline=eye.coursePipeline;
        if(card)eye.PreviewCard(dest,ring,realms);
        else if(quiet)eye.CheckMusic();
        else eye.PreviewBells(dest,mode=="film" || mode=="final",port,profile);
        foreach(var shader in new[]{eye.skyShader,eye.GetComponent<MeshRenderer>().sharedMaterial.shader}){
            foreach(var msg in ShaderUtil.GetShaderMessages(shader))
                Debug.Log("MedusaBayCheck: "+msg.severity+" "+msg.file+" "+msg.line+" "+msg.message);
            if(ShaderUtil.ShaderHasError(shader))throw new Exception("Reef shader error");
        }
        if(mode!="build" && mode!="final" && mode!="portbuild" && mode!="coastbuild" && mode!="scopebuild" && mode!="lodbuild" && mode!="quietbuild" && mode!="cardbuild" && mode!="ringbuild" && mode!="realmsbuild")return;
        PlayerSettings.companyName="TradeWind";PlayerSettings.productName="Trade Wind";
        PlayerSettings.runInBackground=false;
        PlayerSettings.defaultScreenWidth=1600;PlayerSettings.defaultScreenHeight=900;
        PlayerSettings.fullScreenMode=FullScreenMode.Windowed;PlayerSettings.resizableWindow=true;
        PlayerSettings.SetGraphicsAPIs(BuildTarget.StandaloneWindows64,new[]{GraphicsDeviceType.Direct3D11});
        AssetDatabase.SaveAssets();
        var options=new BuildPlayerOptions{scenes=new[]{path},target=BuildTarget.StandaloneWindows64,locationPathName=Path.Combine(dest,"TradeWind.exe")};
        if(ring)options.extraScriptingDefines=new[]{"TRADEWIND_RING_PLAYER"};
        var b=BuildPipeline.BuildPlayer(options);
        Debug.Log("MedusaBayCheck: player "+b.summary.result+" errors "+b.summary.totalErrors);
        if(b.summary.result!=BuildResult.Succeeded)throw new Exception("Player failed");
    }
}
