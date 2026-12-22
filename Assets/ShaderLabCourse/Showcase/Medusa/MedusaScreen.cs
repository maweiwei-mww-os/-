using System;
using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.Rendering;

namespace ShaderLabCourse.Medusa
{
    [DisallowMultipleComponent]
    public sealed class MedusaScreen : MonoBehaviour
    {
        static readonly int Frame = Shader.PropertyToID("_Frame");
        static readonly int Pointer = Shader.PropertyToID("_Pointer");
        Camera screen;
        Material pass;
        CommandBuffer draw;
        int oldFrameRate;
        bool builtIn, paused;
        float seconds;
        Vector2 pointer, target, lastMouse;

        void OnEnable()
        {
            oldFrameRate = Application.targetFrameRate;
            var shader = Resources.Load<Shader>("Medusa");
            if (!shader || !shader.isSupported)
            {
                Debug.LogError("Medusa shader is missing or unsupported.", this);
                enabled = false;
                return;
            }

            Application.targetFrameRate = 60;
            screen = gameObject.AddComponent<Camera>();
            screen.cullingMask = 0;
            screen.useOcclusionCulling = screen.allowMSAA = screen.allowHDR = false;
            screen.clearFlags = CameraClearFlags.SolidColor;
            screen.backgroundColor = Color.black;

            seconds = 0;
            paused = false;
            pointer = target = new Vector2(.5f, .5f);
            lastMouse = Input.mousePosition;
            pass = new Material(shader) { hideFlags = HideFlags.HideAndDontSave };
            SetInputs(false);
            draw = new CommandBuffer { name = "Medusa" };
            draw.SetRenderTarget(BuiltinRenderTextureType.CameraTarget);
            draw.DrawProcedural(Matrix4x4.identity, pass, 0, MeshTopology.Triangles, 3);

            builtIn = !GraphicsSettings.currentRenderPipeline;
            if (builtIn) screen.AddCommandBuffer(CameraEvent.AfterEverything, draw);
            else RenderPipelineManager.endCameraRendering += DrawAfterCamera;

            string[] args = Environment.GetCommandLineArgs();
            int arg = Array.IndexOf(args, "-medusa-shot");
            if (arg >= 0 && arg + 1 < args.Length && Path.IsPathRooted(args[arg + 1]))
                StartCoroutine(Capture(args[arg + 1]));
        }

        void DrawAfterCamera(ScriptableRenderContext context, Camera rendered)
        {
            if (rendered != screen) return;
            // URP has already submitted the camera's own passes at this point.
            context.ExecuteCommandBuffer(draw);
            context.Submit();
        }

        void Update()
        {
            if (Input.GetKeyDown(KeyCode.Escape)) Application.Quit();
            if (Input.GetKeyDown(KeyCode.Space)) paused = !paused;
            float dt = Time.unscaledDeltaTime;
            if (Input.GetKeyDown(KeyCode.R)) seconds = 0;
            else if (!paused) seconds += dt;

            Vector2 mouse = Input.mousePosition;
            bool inside = Application.isFocused && Input.mousePresent && screen.pixelRect.Contains(mouse);
            bool held = inside && Input.GetMouseButton(0);
            if (!inside) target = new Vector2(.5f, .5f);
            else if (held || mouse != lastMouse) target = Rect.PointToNormalized(screen.pixelRect, mouse);
            lastMouse = mouse;
            pointer = Vector2.Lerp(pointer, target, 1 - Mathf.Exp(-8 * dt));
            SetInputs(held);
        }

        void SetInputs(bool held)
        {
            pass.SetVector(Frame, new Vector4(screen.pixelWidth, screen.pixelHeight, seconds, 0));
            pass.SetVector(Pointer, new Vector4(pointer.x, pointer.y, held ? 1 : 0, 0));
        }

        static IEnumerator Capture(string path)
        {
            for (int i = 0; i < 6; i++) yield return null;
            ScreenCapture.CaptureScreenshot(path);
        }

        void OnDisable()
        {
            StopAllCoroutines();
            RenderPipelineManager.endCameraRendering -= DrawAfterCamera;
            if (screen)
            {
                screen.enabled = false;
                if (builtIn && draw != null) screen.RemoveCommandBuffer(CameraEvent.AfterEverything, draw);
                Destroy(screen);
            }
            draw?.Release();
            draw = null;
            if (pass) Destroy(pass);
            Application.targetFrameRate = oldFrameRate;
        }
    }
}
