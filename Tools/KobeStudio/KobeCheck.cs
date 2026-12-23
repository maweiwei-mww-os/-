using System;
using System.IO;
using KobeStudio;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

// Editor-only smoke test. Test-KobeStudio.ps1 copies this file to an isolated project.
public static class KobeCheck
{
    const int W = 1600, H = 800;
    const string ScenePath = "Assets/Showcase/KobeStudio/KobeStudio.unity";
    static readonly string Output = Path.GetFullPath(Path.Combine(Application.dataPath, "../../../output/KobeStudio"));

    public static void Run()
    {
        var args = Environment.GetCommandLineArgs();
        int i = Array.IndexOf(args, "-kobeMode");
        string mode = i >= 0 && i + 1 < args.Length ? args[i + 1] : "preview";
        Debug.Log($"Kobe GPU {SystemInfo.graphicsDeviceName} / {SystemInfo.graphicsDeviceType} {QualitySettings.activeColorSpace}");
        var pipeline = AssetDatabase.LoadAssetAtPath<RenderPipelineAsset>("Assets/Settings/CourseURP.asset");
        if (!pipeline) throw new Exception("Missing CourseURP");
        GraphicsSettings.defaultRenderPipeline = pipeline;
        QualitySettings.renderPipeline = pipeline;
        var scene = EditorSceneManager.OpenScene(ScenePath);
        var gallery = UnityEngine.Object.FindObjectOfType<SneakerGallery>();
        if (!gallery || gallery.gameObject.scene != scene) throw new Exception("Missing SneakerGallery");
        if (!Resources.Load<Shader>("KobeForm")) throw new Exception("Missing KobeForm");
        Directory.CreateDirectory(Output);
        Capture(gallery);
        CheckShaders();
        if (mode == "build") Build();
        Debug.Log("Kobe passed " + mode);
    }

    static void CheckShaders()
    {
        foreach (string guid in AssetDatabase.FindAssets("t:Shader", new[] { "Assets/Showcase/KobeStudio" }))
        {
            var shader = AssetDatabase.LoadAssetAtPath<Shader>(AssetDatabase.GUIDToAssetPath(guid));
            if (!shader) throw new Exception($"Could not load shader {guid}");
            foreach (var m in ShaderUtil.GetShaderMessages(shader))
                Debug.Log($"Kobe shader {m.severity} {m.file}:{m.line} {m.message}");
            if (!shader.isSupported || ShaderUtil.ShaderHasError(shader))
                throw new Exception($"Kobe shader failed: {shader.name}");
        }
    }

    static void Capture(SneakerGallery gallery)
    {
        var previous = RenderTexture.active;
        var desc = new RenderTextureDescriptor(W, H, RenderTextureFormat.ARGB32, 24)
            { msaaSamples = 4, sRGB = true };
        desc.msaaSamples = SystemInfo.GetRenderTextureSupportedMSAASampleCount(desc);
        Debug.Log($"Kobe {W}x{H} {desc.msaaSamples}x MSAA");
        var target = RenderTexture.GetTemporary(desc);
        var resolved = RenderTexture.GetTemporary(W, H, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
        var frame = new Texture2D(W, H, TextureFormat.RGB24, false, true);
        var sheet = new Texture2D(W, H * 3, TextureFormat.RGBA32, false, true);
        try
        {
            // Make both surfaces resident before issuing the first D3D11 resolve.
            RenderTexture.active = resolved;
            RenderTexture.active = target;
            RenderTexture.active = previous;
            void Read(int model, float yaw, float pitch, float zoom, float light)
            {
                gallery.Draw(target, model, yaw, pitch, zoom, light);
                if (target.antiAliasing > 1) target.ResolveAntiAliasedSurface(resolved);
                RenderTexture.active = target.antiAliasing > 1 ? resolved : target;
                frame.ReadPixels(new Rect(0, 0, W, H), 0, 0, false);
                RenderTexture.active = previous;
            }
            Color32[] Draw(int model, float yaw, float pitch, float zoom = 1, float light = 0)
            {
                Read(model,yaw,pitch,zoom,light);
                return frame.GetPixels32();
            }

            // Rows use Unity's bottom-left pixel origin, so the 4 is placed on top.
            void Row(int model, Color32[] pixels) => sheet.SetPixels32(0, (6 - model) * H, W, H, pixels);
            void Save(Texture2D tex, string name) => File.WriteAllBytes(Path.Combine(Output, name + ".png"), tex.EncodeToPNG());
            var profile = new Color32[3][];
            // Discard the import-time warm-up draw. All assertions below use the final material.
            Draw(4, 0, 0);
            for (int model = 4; model <= 6; model++)
            {
                var pixels = profile[model - 4] = Draw(model, -6, 4);
                Save(frame, model.ToString());
                Row(model, pixels);
            }
            Save(sheet, "Unity");
            CheckShaders();
            for (int model = 4; model <= 6; model++)
            {
                var pixels = Draw(model, -35, 18);
                Row(model, pixels);
                var normal = profile[model - 4];
                double angle = Difference(normal, pixels);
                double relight = Difference(normal, Draw(model, -6, 4, 1, 58));
                double zoom = Difference(normal, Draw(model, -6, 4, 1.25f));
                double repeat = Difference(normal, Draw(model, -6, 4));
                double contrast = Contrast(normal);
                Debug.Log($"Kobe {model} contrast={contrast:F2} angle={angle:F2} light={relight:F2} zoom={zoom:F2} repeat={repeat:F4}");
                if (contrast < 3 || angle < .2 || relight < .02 || zoom < .2 || repeat > .1)
                    throw new Exception($"Render or interaction check failed for model {model}");
            }
            Save(sheet, "Angle");
            if (Difference(profile[0], profile[1]) < 1 || Difference(profile[1], profile[2]) < 1 ||
                Difference(profile[0], profile[2]) < 1) throw new Exception("Model switch did not change the render");
            Row(4, Draw(4, 125, 12));
            Row(5, Draw(5, 0, 86));
            Row(6, Draw(6, 0, -86));
            Save(sheet, "Inspect");
            var study = new Texture2D(2 * W, H * 3, TextureFormat.RGBA32, false, true);
            var pairs = new Texture2D(2 * H, H * 3, TextureFormat.RGBA32, false, true);
            var details = new Texture2D(2 * W, H * 3, TextureFormat.RGBA32, false, true);
            try
            {
                Color32[] Center(Color32[] source)
                {
                    var square = new Color32[H * H];
                    for (int y = 0; y < H; ++y)
                        Array.Copy(source, y * W + (W - H) / 2, square, y * H, H);
                    return square;
                }

                for (int model = 4; model <= 6; model++)
                {
                    Color32[] View(float yaw, float pitch)
                    {
                        var pixels = Draw(model, yaw, pitch);
                        if (Contrast(pixels) < 3) throw new Exception($"Empty view {model} {yaw} {pitch}");
                        return pixels;
                    }
                    study.SetPixels32(0, 2 * H, W, H, View(0, 0));
                    study.SetPixels32(W, 2 * H, W, H, View(180, 0));
                    study.SetPixels32(0, H, W, H, View(0, 90));
                    var sole = View(0, -90);
                    study.SetPixels32(W, H, W, H, sole);
                    study.SetPixels32(0, 0, W, H, View(-40, 20));
                    var back = Center(View(90, 0));
                    var toe = Center(View(-90, 0));
                    study.SetPixels32(W, 0, H, H, back);
                    study.SetPixels32(W + H, 0, H, H, toe);
                    Save(study, "Study" + model);
                    pairs.SetPixels32(0, (6 - model) * H, H, H, Center(View(-89, 34)));
                    pairs.SetPixels32(H, (6 - model) * H, H, H, Center(View(97, 32)));
                    details.SetPixels32(0, (6 - model) * H, W, H, sole);
                    details.SetPixels32(W, (6 - model) * H, H, H, back);
                    details.SetPixels32(W + H, (6 - model) * H, H, H, toe);
                }
                Save(details, "Details");
                Save(pairs, "Fit");
                var args = Environment.GetCommandLineArgs();
                int index=Array.IndexOf(args,"-kobeEncoder");
                if(index>=0 && index+1<args.Length)
                    Turntable(args[index+1],(model,yaw,pitch,light)=>Read(model,yaw,pitch,.992f,light),frame);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(study);
                UnityEngine.Object.DestroyImmediate(details);
                UnityEngine.Object.DestroyImmediate(pairs);
            }
        }
        finally
        {
            RenderTexture.active = previous;
            UnityEngine.Object.DestroyImmediate(frame);
            UnityEngine.Object.DestroyImmediate(sheet);
            RenderTexture.ReleaseTemporary(resolved);
            RenderTexture.ReleaseTemporary(target);
        }
    }

    static double Contrast(Color32[] pixels)
    {
        double sum = 0, squares = 0;
        foreach (var pixel in pixels)
        {
            double value = .299 * pixel.r + .587 * pixel.g + .114 * pixel.b;
            sum += value;
            squares += value * value;
        }
        double mean = sum / pixels.Length;
        return Math.Sqrt(Math.Max(0, squares / pixels.Length - mean * mean));
    }

    static double Difference(Color32[] a, Color32[] b)
    {
        long diff = 0;
        for (int i = 0; i < a.Length; i++)
            diff += Math.Abs(a[i].r - b[i].r) + Math.Abs(a[i].g - b[i].g) + Math.Abs(a[i].b - b[i].b);
        return (double)diff / (a.Length * 3);
    }

    // All rows use the same pose, focal length and key light on each frame.
    // Encode the GPU readback directly so the camera can be audited in motion.
    static void Turntable(string encoder, Action<int,float,float,float> render, Texture2D readback)
    {
        string destination = Path.Combine(Output, "Turntable.mp4");
        var info = new System.Diagnostics.ProcessStartInfo
        {
            FileName=encoder, UseShellExecute=false, CreateNoWindow=true, RedirectStandardInput=true,
            Arguments=$"-hide_banner -loglevel error -f rawvideo -pix_fmt rgb24 -s {W}x{3*H} -r 24 -i pipe:0 " +
                "-an -vf vflip,scale=1280:1920:flags=lanczos -threads 4 -c:v libx264 -preset veryfast " +
                $"-crf 16 -pix_fmt yuv420p -movflags +faststart -y \"{destination}\""
        };
        using (var process=System.Diagnostics.Process.Start(info))
        {
            var bytes=new byte[W*H*3];
            using (var pipe=process.StandardInput.BaseStream)
            {
                for(int i=0;i<432;++i)
                {
                    float time=i/24f;
                    float angle=-30*Mathf.Min(12,time);
                    float phase=angle*Mathf.Deg2Rad;
                    float pitch=time<12 ? 5+27*Mathf.Pow(Mathf.Sin(phase),2) :
                        5*Mathf.Clamp01(1-(time-12)*3)+89.9f*Mathf.Sin((time-12)*Mathf.PI/3);
                    float light=34*Mathf.Sin(time*Mathf.PI/4.5f);
                    for(int model=6;model>=4;--model)
                    {
                        render(model,angle,pitch,light);
                        readback.GetRawTextureData<byte>().CopyTo(bytes);
                        pipe.Write(bytes,0,bytes.Length);
                    }
                    if(i%72==0) Debug.Log($"Kobe movie {i}/432");
                }
            }
            process.WaitForExit();
            if(process.ExitCode!=0) throw new Exception("Turntable encoding failed");
            Debug.Log("Kobe movie 432/432");
        }
    }

    static void Build()
    {
        PlayerSettings.companyName = "ShaderLabCourse";
        PlayerSettings.productName = "KobeStudio";
        PlayerSettings.defaultScreenWidth = 1440;
        PlayerSettings.defaultScreenHeight = 800;
        PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
        PlayerSettings.resizableWindow = true;
        PlayerSettings.runInBackground = false;
        PlayerSettings.SetGraphicsAPIs(BuildTarget.StandaloneWindows64, new[] { GraphicsDeviceType.Direct3D11 });
        AssetDatabase.SaveAssets();
        var report = BuildPipeline.BuildPlayer(new[] { ScenePath }, Path.Combine(Output, "KobeStudio.exe"),
            BuildTarget.StandaloneWindows64, BuildOptions.None);
        Debug.Log($"Kobe build {report.summary.result} errors={report.summary.totalErrors}");
        if (report.summary.result != BuildResult.Succeeded) throw new Exception("KobeStudio build failed");
    }
}
