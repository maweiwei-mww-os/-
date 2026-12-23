using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using ShaderLabCourse.Dewloom;

// Compiled only in the temporary project prepared by Test-Dewloom.ps1.
public static class DewloomCheck
{
    const string ScenePath = "Assets/Showcase/Dewloom/Dewloom.unity";
    static readonly string Output = Path.GetFullPath("../../output/Dewloom");

    public static void Run()
    {
        string[] args = Environment.GetCommandLineArgs();
        int option = Array.IndexOf(args, "-dewloomMode");
        string mode = option >= 0 && option + 1 < args.Length ? args[option + 1] : "preview";
        Debug.Log($"Dewloom GPU {SystemInfo.graphicsDeviceName} / {SystemInfo.graphicsDeviceType}");
        var scene = EditorSceneManager.OpenScene(ScenePath);
        if (scene.rootCount != 1 || !scene.GetRootGameObjects()[0].GetComponent<DewloomScreen>())
            throw new Exception("Expected one scene root with a DewloomScreen");
        var pipeline = AssetDatabase.LoadAssetAtPath<RenderPipelineAsset>("Assets/Settings/CourseURP.asset");
        if (!pipeline) throw new Exception("Missing CourseURP");
        GraphicsSettings.defaultRenderPipeline = pipeline;
        QualitySettings.renderPipeline = pipeline;
        var shader = Resources.Load<Shader>("Dewloom");
        if (!shader || !shader.isSupported) throw new Exception("Missing or unsupported Dewloom shader");
        Directory.CreateDirectory(Output);
        Capture(shader, 1920, 1080, false);
        if (mode == "film" || mode == "final") Capture(shader, 1600, 900, true);
        if (mode == "build" || mode == "final") Build();
        Debug.Log("Dewloom passed " + mode);
    }

    static void Build()
    {
        PlayerSettings.companyName = "ShaderLabCourse";
        PlayerSettings.productName = "Dewloom";
        PlayerSettings.defaultScreenWidth = 1280;
        PlayerSettings.defaultScreenHeight = 720;
        PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
        PlayerSettings.resizableWindow = true;
        PlayerSettings.runInBackground = false;
        PlayerSettings.SetGraphicsAPIs(BuildTarget.StandaloneWindows64, new[] { GraphicsDeviceType.Direct3D11 });
        AssetDatabase.SaveAssets();
        var report = BuildPipeline.BuildPlayer(new[] { ScenePath }, Path.Combine(Output, "Dewloom.exe"),
            BuildTarget.StandaloneWindows64, BuildOptions.None);
        Debug.Log($"Dewloom build {report.summary.result} errors={report.summary.totalErrors}");
        if (report.summary.result != BuildResult.Succeeded) throw new Exception("Dewloom build failed");
    }

    static void Capture(Shader shader, int width, int height, bool film)
    {
        var previous = RenderTexture.active;
        var target = RenderTexture.GetTemporary(width, height, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
        var upright = RenderTexture.GetTemporary(target.descriptor);
        var pixels = new Texture2D(width, height, TextureFormat.RGB24, false, true);
        var material = new Material(shader);
        using var commands = new CommandBuffer { name = "Dewloom capture" };
        try
        {
            void Draw(float t, Vector4 pointer)
            {
                material.SetVector("_Frame", new Vector4(width, height, t, 0));
                material.SetVector("_Pointer", pointer);
                commands.Clear();
                commands.SetRenderTarget(target);
                commands.ClearRenderTarget(false, true, Color.black);
                commands.DrawProcedural(Matrix4x4.identity, material, 0, MeshTopology.Triangles, 3);
                Graphics.ExecuteCommandBuffer(commands);
                if (SystemInfo.graphicsUVStartsAtTop)
                {
                    // Match the D3D player backbuffer without changing the shader's input coordinates.
                    Graphics.Blit(target, upright, new Vector2(1, -1), new Vector2(0, 1));
                    RenderTexture.active = upright;
                }
                else RenderTexture.active = target;
                pixels.ReadPixels(new Rect(0, 0, width, height), 0, 0, false);
                RenderTexture.active = previous;
            }

            if (film)
            {
                Directory.CreateDirectory("Frames");
                for (int i = 0; i < 360; i++)
                {
                    float t = i / 30f;
                    Draw(t, Gesture(t));
                    File.WriteAllBytes($"Frames/{i:D4}.jpg", pixels.EncodeToJPG(97));
                    if (i % 60 == 59) Debug.Log($"Dewloom captured {i+1}/360 frames");
                }
                return;
            }

            // Compare with one fixed exposure. Each probe varies only one input.
            const float time = 1.25f;
            var centre = new Vector4(.5f, .5f, 0, 20);
            Draw(time, centre);
            foreach (var message in ShaderUtil.GetShaderMessages(shader))
                Debug.Log($"Dewloom shader {message.severity} {message.file} {message.line} {message.message}");
            if (ShaderUtil.ShaderHasError(shader)) throw new Exception("Dewloom shader errors");
            File.WriteAllBytes(Path.Combine(Output, "Dewloom.png"), pixels.EncodeToPNG());
            byte[] reference = pixels.GetRawTextureData();
            double Difference(float seconds, Vector4 pointer, string file = null)
            {
                Draw(seconds, pointer);
                if (file != null) File.WriteAllBytes(Path.Combine(Output, file), pixels.EncodeToPNG());
                var now = pixels.GetRawTextureData<byte>();
                long diff = 0;
                for (int i = 0; i < reference.Length; i++) diff += Math.Abs(reference[i] - now[i]);
                return (double)diff / reference.Length;
            }
            double repeat = Difference(time, centre);
            double motion = Difference(time + 2.6f, centre);
            double angle = Difference(time, new Vector4(.77f, .65f, 0, 20), "Angle.png");
            double bud = Difference(time, new Vector4(.5f, .5f, 1, 20), "Bud.png");
            double release = Difference(time, new Vector4(.5f, .5f, 0, .65f), "Bloom.png");
            Debug.Log($"Dewloom render check repeat={repeat:F5} motion={motion:F5} angle={angle:F5} bud={bud:F5} release={release:F5}");
            if (repeat > .001 || motion < .1 || angle < .1 || bud < .1 || release < .005)
                throw new Exception("Dewloom motion, gesture or deterministic rendering check failed");
        }
        finally
        {
            RenderTexture.active = previous;
            RenderTexture.ReleaseTemporary(upright);
            RenderTexture.ReleaseTemporary(target);
            UnityEngine.Object.DestroyImmediate(pixels);
            UnityEngine.Object.DestroyImmediate(material);
        }
    }

    // Exactly one press and release. The clock is independent of render cost.
    static Vector4 Gesture(float t)
    {
        float Ease(float a, float b) => Mathf.SmoothStep(0, 1, Mathf.InverseLerp(a, b, t));
        float x = .5f + .28f * Ease(.85f, 3.45f) - .5f * Ease(3.6f, 8.75f) + .22f * Ease(8.95f, 11.55f);
        float y = .5f + .16f * Ease(1.1f, 3.8f) - .24f * Ease(4.1f, 8.2f) + .08f * Ease(8.5f, 11.1f);
        // Match DewloomScreen's fold and unfold durations.
        const float press = 4.25f, release = 6.2f;
        float held = Ease(press, press + .86f) * (1 - Ease(release, release + .52f));
        return new Vector4(x, y, held, t < release ? 20 : t - release);
    }
}
