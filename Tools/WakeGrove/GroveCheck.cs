using System;
using System.Collections.Generic;
using System.IO;
using ShaderLabCourse.WakeGrove;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using Process = System.Diagnostics.Process;
using ProcessStartInfo = System.Diagnostics.ProcessStartInfo;

// Copied to the test project's Editor folder by Test-WakeGrove.ps1.
public static class GroveCheck
{
    const string ScenePath = "Assets/Showcase/WakeGrove/WakeGrove.unity";
    static readonly string Output = Path.GetFullPath(Path.Combine(Application.dataPath, "../../../output/WakeGrove"));
    static readonly Vector4 AutoSeed = new Vector4(.5f, .5f, 0, 0);
    static readonly Vector4 Still = new Vector4(0, 0, 1, 1);
    static readonly Vector4 NoPulse = new Vector4(.5f, .5f, -1, 0);
    static readonly Vector4 Water = new Vector4(.65f, .17f, 1, 0);

    static string Option(string flag, string fallback = "")
    {
        var args = Environment.GetCommandLineArgs();
        int i = Array.IndexOf(args, flag);
        return i >= 0 && i + 1 < args.Length ? args[i + 1] : fallback;
    }

    public static void Run()
    {
        string mode = Option("-groveMode", "preview");
        Debug.Log($"Grove GPU {SystemInfo.graphicsDeviceName} / {SystemInfo.graphicsDeviceType} {QualitySettings.activeColorSpace}");
        var pipeline = AssetDatabase.LoadAssetAtPath<RenderPipelineAsset>("Assets/Settings/CourseURP.asset");
        if (!pipeline) throw new Exception("Missing CourseURP");
        GraphicsSettings.defaultRenderPipeline = pipeline;
        QualitySettings.renderPipeline = pipeline;
        var scene = EditorSceneManager.OpenScene(ScenePath);
        var screen = UnityEngine.Object.FindObjectOfType<GroveScreen>();
        if (!screen || screen.gameObject.scene != scene) throw new Exception("Missing GroveScreen");
        var shader = Resources.Load<Shader>("WakeGrove");
        if (!shader) throw new Exception("Missing Resources/WakeGrove");
        foreach (var name in new[] { "GroveDistance", "GroveBank", "GroveFronds" })
        {
            var texture = Resources.Load<Texture2D>(name);
            if (!texture) throw new Exception("Missing Resources/" + name);
            Debug.Log($"Grove {name} {texture.width}x{texture.height} {texture.format}");
        }
        Directory.CreateDirectory(Output);
        var failures = new List<string>();
        Capture(screen, failures);
        foreach (var m in ShaderUtil.GetShaderMessages(shader))
            Debug.Log($"Grove shader {m.severity} {m.file}:{m.line} {m.message}");
        if (!shader.isSupported || ShaderUtil.ShaderHasError(shader)) failures.Add("shader");
        if (failures.Count > 0) throw new Exception("Grove check failed for " + string.Join(", ", failures));
        if (mode == "film" || mode == "final") Film(screen, Option("-groveEncoder"));
        if (mode == "build" || mode == "final") Build();
        Debug.Log("Grove passed " + mode);
    }

    sealed class Surface : IDisposable
    {
        readonly RenderTexture target;
        readonly GroveScreen screen;
        public readonly Texture2D frame;

        public Surface(GroveScreen screen, int width, int height, bool floating = false)
        {
            this.screen = screen;
            target = RenderTexture.GetTemporary(width, height, 0,
                floating ? RenderTextureFormat.ARGBFloat : RenderTextureFormat.ARGB32,
                floating ? RenderTextureReadWrite.Linear : RenderTextureReadWrite.sRGB, 1);
            frame = new Texture2D(width, height, floating ? TextureFormat.RGBAFloat : TextureFormat.RGB24, false, true);
        }

        public void Draw(float seconds, Vector4 seed, Vector4 look, Vector4 pulse)
        {
            var previous = RenderTexture.active;
            try
            {
                screen.Draw(target, seconds, seed, look, pulse);
                RenderTexture.active = target;
                frame.ReadPixels(new Rect(0, 0, frame.width, frame.height), 0, 0, false);
            }
            finally { RenderTexture.active = previous; }
        }

        public void Dispose()
        {
            UnityEngine.Object.DestroyImmediate(frame);
            RenderTexture.ReleaseTemporary(target);
        }
    }

    static void Capture(GroveScreen screen, List<string> failures)
    {
        using (var surface = new Surface(screen, 1920, 1080))
        // UNorm targets clamp invalid values. Also inspect a small floating-point render.
        using (var probe = new Surface(screen, 320, 180, true))
        {
            byte[] Shot(string name, float t, Vector4 seed, Vector4 look, Vector4 pulse, bool save = true)
            {
                surface.Draw(t, seed, look, pulse);
                if (save) File.WriteAllBytes(Path.Combine(Output, name + ".png"), surface.frame.EncodeToPNG());
                byte[] rgb = surface.frame.GetRawTextureData();
                double contrast = Contrast(rgb);
                probe.Draw(t, seed, look, pulse);
                var values = probe.frame.GetRawTextureData<float>();
                int invalid = 0;
                for (int i = 0; i < values.Length; i++)
                    if (float.IsNaN(values[i]) || float.IsInfinity(values[i])) invalid++;
                Debug.Log($"Grove {name} contrast={contrast:F3} nonfinite={invalid}");
                if (contrast < 2 || invalid > 0) failures.Add(name + " image");
                return rgb;
            }

            void Compare(string name, byte[] a, byte[] b, bool repeat = false)
            {
                long diff = 0;
                int changes = 0;
                for (int i = 0; i < a.Length; i++)
                {
                    int d = Math.Abs(a[i] - b[i]);
                    diff += d;
                    if (d >= 2) changes++;
                }
                double mean = (double)diff / a.Length;
                Debug.Log($"Grove {name} mean RGB difference={mean:F5} changed channels={changes}");
                // A local ripple may cover very little of a Full HD frame.
                if (repeat ? mean > .05 : changes < 120) failures.Add(name);
            }

            surface.Draw(0, AutoSeed, Still, NoPulse);
            byte[] before = Shot("Before", 0, AutoSeed, Still, NoPulse);
            byte[] wake = Shot("Wake", 3, AutoSeed, Still, NoPulse);
            byte[] grove = Shot("Grove", 6, AutoSeed, Still, NoPulse);
            Compare("First light", before, wake);
            Compare("Opening", wake, grove);
            Compare("Seed", grove, Shot("Seed", 6, Water, Still, NoPulse));
            var pulse = new Vector4(Water.x, Water.y, .38f, 0);
            Compare("Ripple", grove, Shot("Ripple", 6, AutoSeed, Still, pulse));
            Compare("Parallax", grove, Shot("Parallax", 6, AutoSeed, new Vector4(.68f, -.21f, 1, 1), NoPulse));
            Compare("Zoom", grove, Shot("Zoom", 6, AutoSeed, new Vector4(0, 0, 1.24f, 1), NoPulse, false));
            Compare("Light", grove, Shot("Light", 6, AutoSeed, new Vector4(0, 0, 1, 0), NoPulse));
            Compare("Repeat", grove, Shot("Repeat", 6, AutoSeed, Still, NoPulse, false), true);
            // Compare the same frame with and without recently passing a flower.
            var untouched = Shot("Untouched", 7.2f, AutoSeed, Still, NoPulse, false);
            var faded = Shot("Idle", 8.7f, AutoSeed, Still, NoPulse, false);
            Shot("Contact", 7f, new Vector4(.273f, .36f, 1, 0), Still, NoPulse, false);
            Compare("Afterglow", untouched, Shot("Afterglow", 7.2f, AutoSeed, Still, NoPulse, false));
            Compare("Decay", faded, Shot("Decay", 8.7f, AutoSeed, Still, NoPulse, false), true);
        }
    }

    static double Contrast(byte[] rgb)
    {
        double sum = 0, squares = 0;
        for (int i = 0; i < rgb.Length; i += 3)
        {
            double value = .299 * rgb[i] + .587 * rgb[i + 1] + .114 * rgb[i + 2];
            sum += value;
            squares += value * value;
        }
        int count = rgb.Length / 3;
        double mean = sum / count;
        return Math.Sqrt(Math.Max(0, squares / count - mean * mean));
    }

    static float Ease(float start, float end, float t) => Mathf.SmoothStep(0, 1, Mathf.InverseLerp(start, end, t));

    // Uninterrupted awakening, followed by one sweep from the bank to the water.
    static void Film(GroveScreen screen, string encoder)
    {
        const int w = 1920, h = 1080, fps = 30, frames = 18 * fps;
        string path = Path.Combine(Output, "WakeGrove.mp4");
        var info = new ProcessStartInfo
        {
            FileName = encoder,
            Arguments = $"-hide_banner -loglevel error -y -f rawvideo -pix_fmt rgb24 -s {w}x{h} -r {fps} -i pipe:0 " +
                "-an -vf vflip,scale=out_color_matrix=bt709,format=yuv420p -colorspace bt709 -color_primaries bt709 " +
                $"-color_trc bt709 -c:v libx264 -preset veryfast -threads 4 -crf 14 -movflags +faststart \"{path}\"",
            UseShellExecute = false, CreateNoWindow = true, RedirectStandardInput = true, RedirectStandardError = true
        };
        using (var surface = new Surface(screen, w, h))
        using (var encoderProcess = Process.Start(info))
        {
            var errors = encoderProcess.StandardError.ReadToEndAsync();
            var input = encoderProcess.StandardInput.BaseStream;
            var bytes = new byte[w * h * 3];
            try
            {
                for (int i = 0; i < frames; i++)
                {
                    float t = i / (float)fps;
                    float pan = Ease(8, 15.5f, t);
                    var look = new Vector4(.38f * pan, -.10f * pan, 1 + .074f * Ease(8, 17.8f, t), 1);
                    float alongRoot = Ease(8, 9.86f, t);
                    float u = Ease(9.86f, 12, t);
                    float follow = Ease(8, 9, t) * (1 - Ease(12.4f, 14.9f, t));
                    var seed = new Vector4(Mathf.Lerp(.459f - .227f * alongRoot, Water.x, u),
                        Mathf.Lerp(.42f - .052f * alongRoot, Water.y, u) + .11f * Mathf.Sin(Mathf.PI * u), follow, 0);
                    var pulse = t < 12 ? NoPulse : new Vector4(Water.x, Water.y, t - 12, 0);
                    surface.Draw(t, t < 8 ? AutoSeed : seed, look, pulse);
                    surface.frame.GetRawTextureData<byte>().CopyTo(bytes);
                    input.Write(bytes, 0, bytes.Length);
                    if ((i + 1) % (2 * fps) == 0) Debug.Log($"Grove film {i + 1}/{frames}");
                }
            }
            finally
            {
                encoderProcess.StandardInput.Close();
                encoderProcess.WaitForExit();
                if (encoderProcess.ExitCode != 0) Debug.LogError("Grove encoder " + errors.Result);
            }
            if (encoderProcess.ExitCode != 0 || !File.Exists(path) || new FileInfo(path).Length == 0)
                throw new Exception("WakeGrove film failed");
        }
    }

    static void Build()
    {
        PlayerSettings.companyName = "ShaderLabCourse";
        PlayerSettings.productName = "WakeGrove";
        PlayerSettings.defaultScreenWidth = 1440;
        PlayerSettings.defaultScreenHeight = 810;
        PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
        PlayerSettings.resizableWindow = true;
        PlayerSettings.runInBackground = false;
        PlayerSettings.SetGraphicsAPIs(BuildTarget.StandaloneWindows64, new[] { GraphicsDeviceType.Direct3D11 });
        AssetDatabase.SaveAssets();
        var report = BuildPipeline.BuildPlayer(new[] { ScenePath }, Path.Combine(Output, "WakeGrove.exe"),
            BuildTarget.StandaloneWindows64, BuildOptions.None);
        Debug.Log($"Grove build {report.summary.result} errors={report.summary.totalErrors}");
        if (report.summary.result != BuildResult.Succeeded) throw new Exception("WakeGrove build failed");
    }
}
