using System;
using System.Collections.Generic;
using System.IO;
using ShaderLabCourse.GlintStudio;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using Process = System.Diagnostics.Process;
using ProcessStartInfo = System.Diagnostics.ProcessStartInfo;

// Copied to the test project's Editor folder by Test-GlintStudio.ps1.
public static class GlintCheck
{
    const string ScenePath = "Assets/Showcase/GlintStudio/GlintStudio.unity";
    static readonly string Output = Path.GetFullPath(Path.Combine(Application.dataPath, "../../../output/GlintStudio"));
    static readonly string[] Names = { "Glitter", "Dunes", "Snow", "Pearl" };
    static readonly Vector4 Pointer = new Vector4(.5f, .5f, 0, 0);
    static readonly Vector4 Lens = new Vector4(.51f, 1, 1, 1);

    static string Option(string flag, string fallback = "")
    {
        var args = Environment.GetCommandLineArgs();
        int i = Array.IndexOf(args, flag);
        return i >= 0 && i + 1 < args.Length ? args[i + 1] : fallback;
    }

    public static void Run()
    {
        string mode = Option("-glintMode", "preview");
        Debug.Log($"Glint GPU {SystemInfo.graphicsDeviceName} / {SystemInfo.graphicsDeviceType} {QualitySettings.activeColorSpace}");
        var pipeline = AssetDatabase.LoadAssetAtPath<RenderPipelineAsset>("Assets/Settings/CourseURP.asset");
        if (!pipeline) throw new Exception("Missing CourseURP");
        GraphicsSettings.defaultRenderPipeline = pipeline;
        QualitySettings.renderPipeline = pipeline;
        var scene = EditorSceneManager.OpenScene(ScenePath);
        var screen = UnityEngine.Object.FindObjectOfType<GlintScreen>();
        if (!screen || screen.gameObject.scene != scene) throw new Exception("Missing GlintScreen");
        var shader = Resources.Load<Shader>("GlintStudio");
        if (!shader) throw new Exception("Missing Resources/GlintStudio");
        Directory.CreateDirectory(Output);
        var failures = new List<string>();
        Capture(screen, failures);
        foreach (var m in ShaderUtil.GetShaderMessages(shader))
            Debug.Log($"Glint shader {m.severity} {m.file}:{m.line} {m.message}");
        if (!shader.isSupported || ShaderUtil.ShaderHasError(shader)) failures.Add("shader");
        if (failures.Count > 0) throw new Exception("Glint check failed for " + string.Join(", ", failures));
        if (mode == "film" || mode == "final") Film(screen, Option("-glintEncoder"));
        if (mode == "build" || mode == "final") Build();
        Debug.Log("Glint passed " + mode);
    }

    sealed class Surface : IDisposable
    {
        readonly RenderTexture target;
        readonly GlintScreen screen;
        public readonly Texture2D frame;

        public Surface(GlintScreen screen, int width, int height, bool floating = false)
        {
            this.screen = screen;
            target = RenderTexture.GetTemporary(width, height, 0,
                floating ? RenderTextureFormat.ARGBFloat : RenderTextureFormat.ARGB32,
                floating ? RenderTextureReadWrite.Linear : RenderTextureReadWrite.sRGB, 1);
            frame = new Texture2D(width, height, floating ? TextureFormat.RGBAFloat : TextureFormat.RGB24, false, true);
        }

        public void Draw(int preset, float seconds, Vector4 pointer, Vector4 lens)
        {
            var previous = RenderTexture.active;
            try
            {
                screen.Draw(target, preset, seconds, pointer, lens);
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

    static void Capture(GlintScreen screen, List<string> failures)
    {
        using (var surface = new Surface(screen, 1920, 1080))
        // UNorm targets clamp invalid values. Also inspect a small floating-point render.
        using (var probe = new Surface(screen, 320, 180, true))
        {
            byte[] Shot(string name, int preset, float t, Vector4 pointer, Vector4 lens, bool save = true)
            {
                surface.Draw(preset, t, pointer, lens);
                if (save) File.WriteAllBytes(Path.Combine(Output, name + ".png"), surface.frame.EncodeToPNG());
                byte[] rgb = surface.frame.GetRawTextureData();
                double contrast = Contrast(rgb);
                probe.Draw(preset, t, pointer, lens);
                var values = probe.frame.GetRawTextureData<float>();
                int invalid = 0;
                for (int i = 0; i < values.Length; i++)
                    if (float.IsNaN(values[i]) || float.IsInfinity(values[i])) invalid++;
                Debug.Log($"Glint {name} contrast={contrast:F3} nonfinite={invalid}");
                if (contrast < 2 || invalid > 0) failures.Add(name + " image");
                return rgb;
            }

            void Compare(string name, byte[] a, byte[] b, bool repeat = false)
            {
                long diff = 0;
                for (int i = 0; i < a.Length; i++) diff += Math.Abs(a[i] - b[i]);
                double mean = (double)diff / a.Length;
                Debug.Log($"Glint {name} mean RGB difference={mean:F5}");
                if (repeat ? mean > .05 : mean < .1) failures.Add(name);
            }

            surface.Draw(0, 0, Pointer, Lens); // Warm up the first shader variant.
            var presets = new byte[Names.Length][];
            for (int i = 0; i < Names.Length; i++)
            {
                presets[i] = Shot(Names[i], i, 0, Pointer, Lens);
                for (int j = 0; j < i; j++) Compare(Names[j] + " / " + Names[i], presets[j], presets[i]);
            }
            Compare("FullFocus", presets[0], Shot("FullFocus", 0, 0, Pointer, new Vector4(.51f, 0, 1, 1)));
            Compare("Stir", presets[0], Shot("Stir", 0, 0, new Vector4(.55f, .51f, 1, 0), Lens));
            Compare("Orbit", presets[0], Shot("Orbit", 0, 0, new Vector4(.5f, .5f, 0, .72f), Lens));
            Compare("Rack", presets[0], Shot("Rack", 0, 0, Pointer, new Vector4(.32f, 1, 1, 1)));
            Compare("Time", presets[0], Shot("Time", 0, 1.5f, Pointer, Lens, false));
            Compare("Repeat", presets[0], Shot("Repeat", 0, 0, Pointer, Lens, false), true);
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

    // Keep the camera steady and carry the light's trajectory through the three match cuts.
    static void Film(GlintScreen screen, string encoder)
    {
        const int w = 1280, h = 720, fps = 30, frames = 16 * fps;
        string path = Path.Combine(Output, "GlintStudio.mp4");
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
                    int preset = t < 8 ? 0 : t < 11 ? 1 : t < 13.5f ? 2 : 3;
                    float sweep = Ease(1, 5.1f, t);
                    float press = Ease(1.2f, 2, t) * (1 - Ease(4, 5, t));
                    var pointer = new Vector4(.31f + .38f * sweep, .51f + .061f * Mathf.Sin(2 * Mathf.PI * sweep),
                        press, .29f * Mathf.Sin(.74f * t));
                    var lens = Lens;
                    lens.x -= .19f * Ease(4.6f, 6, t) * (1 - Ease(6.25f, 7.9f, t));
                    if (preset != 0) lens.x += .045f * Mathf.Sin(1.6f * (t - 8));
                    surface.Draw(preset, t, pointer, lens);
                    surface.frame.GetRawTextureData<byte>().CopyTo(bytes);
                    input.Write(bytes, 0, bytes.Length);
                    if ((i + 1) % (2 * fps) == 0) Debug.Log($"Glint film {i + 1}/{frames}");
                }
            }
            finally
            {
                encoderProcess.StandardInput.Close();
                encoderProcess.WaitForExit();
                if (encoderProcess.ExitCode != 0) Debug.LogError("Glint encoder " + errors.Result);
            }
            if (encoderProcess.ExitCode != 0 || !File.Exists(path) || new FileInfo(path).Length == 0)
                throw new Exception("GlintStudio film failed");
        }
    }

    static void Build()
    {
        PlayerSettings.companyName = "ShaderLabCourse";
        PlayerSettings.productName = "GlintStudio";
        PlayerSettings.defaultScreenWidth = 1440;
        PlayerSettings.defaultScreenHeight = 810;
        PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
        PlayerSettings.resizableWindow = true;
        PlayerSettings.runInBackground = false;
        PlayerSettings.SetGraphicsAPIs(BuildTarget.StandaloneWindows64, new[] { GraphicsDeviceType.Direct3D11 });
        AssetDatabase.SaveAssets();
        var report = BuildPipeline.BuildPlayer(new[] { ScenePath }, Path.Combine(Output, "GlintStudio.exe"),
            BuildTarget.StandaloneWindows64, BuildOptions.None);
        Debug.Log($"Glint build {report.summary.result} errors={report.summary.totalErrors}");
        if (report.summary.result != BuildResult.Succeeded) throw new Exception("GlintStudio build failed");
    }
}
