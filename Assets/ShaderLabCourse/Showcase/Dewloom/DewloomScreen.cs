using System;
using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.Rendering;

namespace ShaderLabCourse.Dewloom
{
    [DisallowMultipleComponent]
    public sealed class DewloomScreen : MonoBehaviour
    {
        static readonly int Frame = Shader.PropertyToID("_Frame");
        static readonly int Pointer = Shader.PropertyToID("_Pointer");
        const float NoRelease = 20f;

        Camera screen;
        Material pass;
        CommandBuffer draw;
        int oldFrameRate;
        bool builtIn, paused, pressing, ignoreMouseDelta, capturing;
        float seconds, fold, releaseAge;
        Vector2 pointer, target, lastMouse;

        void OnEnable()
        {
            oldFrameRate = Application.targetFrameRate;
            var shader = Resources.Load<Shader>("Dewloom");
            if (!shader || !shader.isSupported)
            {
                Debug.LogError("Dewloom shader is missing or unsupported.", this);
                enabled = false;
                return;
            }

            Application.targetFrameRate = 60;
            screen = new GameObject("Dewloom Camera").AddComponent<Camera>();
            screen.transform.SetParent(transform, false);
            screen.cullingMask = 0;
            screen.useOcclusionCulling = screen.allowMSAA = screen.allowHDR = false;
            screen.clearFlags = CameraClearFlags.SolidColor;
            screen.backgroundColor = Color.black;

            pass = new Material(shader) { hideFlags = HideFlags.HideAndDontSave };
            capturing = false;
            ResetView();
            draw = new CommandBuffer { name = "Dewloom" };
            RecordDraw(BuiltinRenderTextureType.CameraTarget);
            builtIn = !GraphicsSettings.currentRenderPipeline;
            if (builtIn) screen.AddCommandBuffer(CameraEvent.AfterEverything, draw);
            else RenderPipelineManager.endCameraRendering += DrawAfterCamera;

#if UNITY_STANDALONE && !UNITY_EDITOR
            string[] args = Environment.GetCommandLineArgs();
            int arg = Array.IndexOf(args, "-dewloom-shot");
            if (arg >= 0 && arg + 1 < args.Length && Path.IsPathRooted(args[arg + 1]) &&
                string.Equals(Path.GetExtension(args[arg + 1]), ".png", StringComparison.OrdinalIgnoreCase))
            {
                // Deterministic first frame for a separate, unattended test player.
                Application.runInBackground = true;
                capturing = true;
                StartCoroutine(Capture(args[arg + 1]));
            }
#endif
        }

        void RecordDraw(RenderTargetIdentifier targetSurface)
        {
            draw.Clear();
            draw.SetRenderTarget(targetSurface);
            draw.DrawProcedural(Matrix4x4.identity, pass, 0, MeshTopology.Triangles, 3);
        }

        void DrawAfterCamera(ScriptableRenderContext context, Camera rendered)
        {
            if (rendered != screen) return;
            context.ExecuteCommandBuffer(draw);
            context.Submit();
            if (capturing) Debug.Log("Dewloom submitted camera frame " + Time.frameCount);
        }

        void ResetView()
        {
            seconds = fold = 0;
            releaseAge = NoRelease;
            paused = pressing = false;
            target = pointer = new Vector2(.5f, .5f);
            ignoreMouseDelta = true;
            SetInputs();
        }

        void OnApplicationFocus(bool focused)
        {
            // Re-entering the window must not count as a drag or release.
            ignoreMouseDelta = true;
            if (!focused) pressing = false;
        }

        void Update()
        {
            if (capturing || !Application.isFocused)
            {
                // The backbuffer can resize even while input and time are frozen.
                SetInputs();
                return;
            }
#if UNITY_STANDALONE && !UNITY_EDITOR
            if (Input.GetKeyDown(KeyCode.Escape)) Application.Quit();
#endif
            if (Input.GetKeyDown(KeyCode.R))
            {
                ResetView();
                return;
            }
            if (Input.GetKeyDown(KeyCode.Space)) paused = !paused;
            if (paused)
            {
                ignoreMouseDelta = true;
                SetInputs();
                return;
            }

            float dt = Mathf.Min(Time.unscaledDeltaTime, .05f);
            seconds += dt;
            Vector2 mouse = Input.mousePosition;
            bool inside = Input.mousePresent && screen.pixelRect.Contains(mouse);
            if (inside && Input.GetMouseButtonDown(0)) pressing = true;
            if (inside && !ignoreMouseDelta && mouse != lastMouse)
                target = Rect.PointToNormalized(screen.pixelRect, mouse);
            lastMouse = mouse;
            ignoreMouseDelta = false;
            pointer = Vector2.Lerp(pointer, target, 1 - Mathf.Exp(-8 * dt));

            // A tap can start and finish between two rendered frames.
            if (pressing && (Input.GetMouseButtonUp(0) || !Input.GetMouseButton(0)))
            {
                pressing = false;
                releaseAge = 0;
            }
            else releaseAge = pressing ? NoRelease : Mathf.Min(NoRelease, releaseAge + dt);
            fold = Mathf.MoveTowards(fold, pressing ? 1 : 0, dt / (pressing ? .86f : .52f));
            SetInputs();
        }

        void SetInputs()
        {
            pass.SetVector(Frame, new Vector4(Mathf.Max(1, screen.pixelWidth), Mathf.Max(1, screen.pixelHeight), seconds, 0));
            pass.SetVector(Pointer, new Vector4(pointer.x, pointer.y, Mathf.SmoothStep(0, 1, fold), releaseAge));
        }

#if UNITY_STANDALONE && !UNITY_EDITOR
        IEnumerator Capture(string path)
        {
            // A batch player has no presented swap chain. Use the same
            // camera, render callback and material with an explicit target.
            RenderTexture surface = null, flipped = null;
            if (Application.isBatchMode)
            {
                surface = new RenderTexture(1280, 720, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
                screen.targetTexture = surface;
                RecordDraw(surface);
                SetInputs();
            }
            for (int i = 0; i < 6; i++) yield return null;
            yield return new WaitForEndOfFrame();
            var previous = RenderTexture.active;
            Texture2D image = null;
            int result = 1;
            try
            {
                if (surface)
                {
                    // In batch mode Unity may skip the automatic player loop
                    // render entirely. Request one full render, including URP
                    // endCameraRendering, before reading the camera's target.
                    if (builtIn) screen.Render();
                    else RenderPipeline.SubmitRenderRequest(screen,
                        new RenderPipeline.StandardRequest { destination = surface });
                    if (SystemInfo.graphicsUVStartsAtTop)
                    {
                        flipped = RenderTexture.GetTemporary(surface.descriptor);
                        Graphics.Blit(surface, flipped, new Vector2(1, -1), new Vector2(0, 1));
                    }
                    RenderTexture.active = flipped ? flipped : surface;
                    image = new Texture2D(surface.width, surface.height, TextureFormat.RGB24, false, true);
                    image.ReadPixels(new Rect(0, 0, surface.width, surface.height), 0, 0, false);
                }
                else image = ScreenCapture.CaptureScreenshotAsTexture();
                var data = image.GetPixels32();
                int warm = 0, cool = 0;
                foreach (var p in data)
                {
                    if (p.r > 140 && p.r > p.b + 50) warm++;
                    if (p.g > p.r + 10 && p.b > p.r) cool++;
                }
                Debug.Log($"Dewloom player builtIn={builtIn} warm={warm} cool={cool} size={image.width}x{image.height}");
                if (warm < data.Length / 100 || cool < data.Length / 100)
                    throw new InvalidOperationException("Dewloom camera output not detected.");
                File.WriteAllBytes(path, image.EncodeToPNG());
                Debug.Log("Dewloom capture saved to " + path);
                result = 0;
            }
            catch (Exception e) { Debug.LogException(e); }
            finally
            {
                RenderTexture.active = previous;
                if (flipped) RenderTexture.ReleaseTemporary(flipped);
                if (surface)
                {
                    screen.targetTexture = null;
                    RecordDraw(BuiltinRenderTextureType.CameraTarget);
                    Destroy(surface);
                }
                if (image) Destroy(image);
                Application.Quit(result);
            }
        }
#endif

        void OnDisable()
        {
            StopAllCoroutines();
            RenderPipelineManager.endCameraRendering -= DrawAfterCamera;
            if (screen)
            {
                screen.enabled = false;
                if (builtIn && draw != null) screen.RemoveCommandBuffer(CameraEvent.AfterEverything, draw);
                Destroy(screen.gameObject);
            }
            draw?.Release();
            draw = null;
            if (pass) Destroy(pass);
            Application.targetFrameRate = oldFrameRate;
        }
    }
}
