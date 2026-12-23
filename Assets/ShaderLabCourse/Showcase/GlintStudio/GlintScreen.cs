using UnityEngine;
using UnityEngine.Rendering;

namespace ShaderLabCourse.GlintStudio
{
    [DisallowMultipleComponent]
    public sealed class GlintScreen : MonoBehaviour
    {
        const int MaxDimension = 1600;
        static readonly int Frame = Shader.PropertyToID("_Frame");
        static readonly int Pointer = Shader.PropertyToID("_Pointer");
        static readonly int Lens = Shader.PropertyToID("_Lens");
        static readonly Vector4 RestPointer = new Vector4(.5f, .5f, 0, 0);
        static readonly Vector4 RestLens = new Vector4(.51f, 1, 1, 1);
        static readonly string[] Titles = { "GLITTER", "SUNSET SAND", "SNOW", "PEARL" };

        Material material;
        CommandBuffer commands;
        RenderTexture scene, blur, refine, preview;
        Camera backdrop;
        Vector4 pointer = RestPointer, lens = RestLens, lensGoal = RestLens;
        Vector4 lastFrame, lastPointer, lastLens;
        float seconds, previousX;
        int preset;
        bool paused, sharp, help;
        GUIStyle heading, details;

        void OnEnable()
        {
            if (!Application.isPlaying) return;
            backdrop = new GameObject("Glint Camera").AddComponent<Camera>();
            backdrop.transform.SetParent(transform, false);
            backdrop.clearFlags = CameraClearFlags.SolidColor;
            backdrop.backgroundColor = Color.black;
            backdrop.cullingMask = 0;
            backdrop.useOcclusionCulling = backdrop.allowHDR = backdrop.allowMSAA = false;
#if UNITY_STANDALONE && !UNITY_EDITOR
            if (Application.isBatchMode && System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-glintCheck") >= 0)
            {
                Application.runInBackground = true;
                paused = true;
                seconds = 2f;
                StartCoroutine(VerifyPlayer());
            }
#endif
        }

        static RenderTexture Surface(string label, int width, int height, bool output = false)
        {
            var rt = new RenderTexture(width, height, 0,
                output ? RenderTextureFormat.ARGB32 : RenderTextureFormat.ARGBHalf,
                output ? RenderTextureReadWrite.sRGB : RenderTextureReadWrite.Linear)
            {
                name = label, hideFlags = HideFlags.HideAndDontSave,
                useMipMap = false, autoGenerateMips = false,
                wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear
            };
            if (rt.Create()) return rt;
            Release(rt);
            throw new System.InvalidOperationException("Cannot create " + label);
        }

        void Prepare(int width, int height)
        {
            if (!material)
            {
                Shader shader = Resources.Load<Shader>("GlintStudio");
                if (!shader || !shader.isSupported)
                    throw new System.InvalidOperationException("GlintStudio shader is unavailable.");
                material = new Material(shader) { hideFlags = HideFlags.HideAndDontSave };
                commands = new CommandBuffer { name = "Glint Studio" };
            }
            if (scene && scene.width == width && scene.height == height && scene.IsCreated() &&
                blur && blur.IsCreated() && refine && refine.IsCreated()) return;

            Release(scene);
            Release(blur);
            Release(refine);
            int halfWidth = (width + 1) / 2, halfHeight = (height + 1) / 2;
            scene = Surface("Glint scene", width, height);
            blur = Surface("Glint scatter", halfWidth, halfHeight);
            refine = Surface("Glint refine", halfWidth, halfHeight);
            material.SetTexture("_SceneTex", scene);
            material.SetTexture("_BlurTex", blur);
            material.SetTexture("_RefineTex", refine);
        }

        // Editor captures can call this directly, independent of playback and screen resolution.
        public void Draw(RenderTexture target, int preset, float seconds, Vector4 pointer, Vector4 lens)
        {
            int w = target.width, h = target.height;
            Prepare(w, h);
            if (!target.IsCreated() && !target.Create())
                throw new System.InvalidOperationException("Cannot create Glint Studio output.");
            material.SetVector(Frame, new Vector4(w, h, seconds, preset));
            material.SetVector(Pointer, pointer);
            material.SetVector(Lens, lens);
            commands.Clear();
            Fullscreen(scene, 0);
            Fullscreen(blur, 1);
            // Accumulate one procedural quad per 4x4 source tile into the existing half-size blur.
            int tiles = ((w + 3) / 4) * ((h + 3) / 4);
            commands.DrawProcedural(Matrix4x4.identity, material, 4, MeshTopology.Triangles, 6, tiles);
            Fullscreen(refine, 2);
            Fullscreen(target, 3);
            Graphics.ExecuteCommandBuffer(commands);
        }

        void Fullscreen(RenderTexture target, int pass)
        {
            commands.SetRenderTarget(target, RenderBufferLoadAction.DontCare, RenderBufferStoreAction.Store);
            commands.DrawProcedural(Matrix4x4.identity, material, pass, MeshTopology.Triangles, 3);
        }

        void Update()
        {
            int width = Mathf.Max(1, Screen.width), height = Mathf.Max(1, Screen.height);
            float dt = Mathf.Min(.1f, Time.unscaledDeltaTime);
            if (!Application.isBatchMode) ReadControls(width, height, dt);
            if (!paused) seconds += dt;

            float scale = Mathf.Min(1f, (float)MaxDimension / Mathf.Max(width, height));
            int w = Mathf.Max(1, Mathf.RoundToInt(width * scale));
            int h = Mathf.Max(1, Mathf.RoundToInt(height * scale));
            var frame = new Vector4(w, h, seconds, preset);
            if (!preview || preview.width != w || preview.height != h)
            {
                Release(preview);
                preview = Surface("Glint preview", w, h, true);
            }
            else if (preview.IsCreated() && frame.Equals(lastFrame) && pointer.Equals(lastPointer) && lens.Equals(lastLens))
                return;

            Draw(preview, preset, seconds, pointer, lens);
            lastFrame = frame;
            lastPointer = pointer;
            lastLens = lens;
        }

        void ReadControls(int width, int height, float dt)
        {
            for (int i = 0; i < Titles.Length; ++i)
                if (Input.GetKeyDown(KeyCode.Alpha1 + i) || Input.GetKeyDown(KeyCode.Keypad1 + i))
                    preset = i;
            if (Input.GetKeyDown(KeyCode.Space)) paused = !paused;
            if (Input.GetKeyDown(KeyCode.H)) help = !help;
            if (Input.GetKeyDown(KeyCode.F)) sharp = !sharp;
            if (Input.GetKeyDown(KeyCode.R))
            {
                seconds = 0;
                paused = sharp = false;
                lens = lensGoal = RestLens;
                pointer = RestPointer;
            }
#if UNITY_STANDALONE && !UNITY_EDITOR
            if (Input.GetKeyDown(KeyCode.Escape)) Application.Quit();
#endif
            Vector3 mouse = Input.mousePosition;
            float x = Mathf.Clamp01(mouse.x / width), y = Mathf.Clamp01(mouse.y / height);
            bool press = Input.GetMouseButton(0);
            if (press)
            {
                float follow = Input.GetMouseButtonDown(0) ? 1f : 1f - Mathf.Exp(-32f * dt);
                pointer.x = Mathf.Lerp(pointer.x, x, follow);
                pointer.y = Mathf.Lerp(pointer.y, y, follow);
            }
            pointer.z = Mathf.MoveTowards(pointer.z, press ? 1 : 0, dt * (press ? 8f : 1.65f));
            if (Input.GetMouseButton(1) && !Input.GetMouseButtonDown(1))
                pointer.w += (x - previousX) * 2f * Mathf.PI;
            previousX = x;

            float wheel = Input.mouseScrollDelta.y;
            if (Input.GetKey(KeyCode.LeftControl) || Input.GetKey(KeyCode.RightControl))
                lensGoal.z = Mathf.Clamp(lensGoal.z * Mathf.Pow(1.1f, wheel), .7f, 2.5f);
            else
                lensGoal.x = Mathf.Clamp01(lensGoal.x + wheel * .045f);
            int step = 0;
            if (Input.GetKeyDown(KeyCode.Equals) || Input.GetKeyDown(KeyCode.KeypadPlus)) step++;
            if (Input.GetKeyDown(KeyCode.Minus) || Input.GetKeyDown(KeyCode.KeypadMinus)) step--;
            if (step != 0)
            {
                sharp = false;
                lensGoal.y = Mathf.Clamp(lensGoal.y + step * .1f, 0, 1.8f);
            }
            Vector4 goal = lensGoal;
            if (sharp) goal.y = 0;
            lens = Vector4.Lerp(lens, goal, 1f - Mathf.Exp(-13f * dt));
            if ((lens - goal).sqrMagnitude < 1e-8f) lens = goal;
        }

        void OnGUI()
        {
            if (!preview || Event.current.type != EventType.Repaint) return;
            GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), preview, ScaleMode.StretchToFill, false);
            if (!help) return;
            if (heading == null)
            {
                heading = new GUIStyle(GUI.skin.label) { fontSize = 14, fontStyle = FontStyle.Bold };
                details = new GUIStyle(GUI.skin.label) { fontSize = 13 };
                heading.normal.textColor = new Color(.99f, .85f, .63f);
                details.normal.textColor = new Color(.95f, .95f, .98f);
            }
            Color color = GUI.color;
            GUI.color = new Color(.035f, .045f, .08f, .85f);
            GUI.DrawTexture(new Rect(18, 18, 296, 158), Texture2D.whiteTexture);
            GUI.color = color;
            GUI.Label(new Rect(34, 30, 268, 24), $"0{preset + 1}    /    {Titles[preset]}" + (paused ? "    PAUSED" : ""), heading);
            GUI.Label(new Rect(34, 60, 268, 106),
                "1 - 4     Material      /      Space    Pause\n" +
                "Left drag    Stir      /      Right drag    Light\n" +
                "Wheel    Focus      /      Ctrl + wheel    Zoom\n" +
                "+ / -    Aperture      /      F    Sharp\n" +
                "R    Reset      /      H    Hide      /      Esc    Exit", details);
        }

#if UNITY_STANDALONE && !UNITY_EDITOR
        System.Collections.IEnumerator VerifyPlayer()
        {
            for (int i = 0; i < 5; ++i) yield return null;
            int exitCode = 1;
            RenderTexture previous = RenderTexture.active;
            Texture2D pixels = null;
            try
            {
                if (!preview || !preview.IsCreated()) throw new System.Exception("No Glint Studio frame.");
                RenderTexture.active = preview;
                pixels = new Texture2D(preview.width, preview.height, TextureFormat.RGB24, false, true);
                pixels.ReadPixels(new Rect(0, 0, preview.width, preview.height), 0, 0, false);
                int low = 255, high = 0, lit = 0;
                foreach (Color32 c in pixels.GetPixels32())
                {
                    int luma = (54 * c.r + 183 * c.g + 19 * c.b) >> 8;
                    low = Mathf.Min(low, luma);
                    high = Mathf.Max(high, luma);
                    if (luma > 10) ++lit;
                }
                Debug.Log($"Glint Studio {pixels.width}x{pixels.height}, luminance {low}-{high}, lit pixels {lit}");
                if (high - low > 24 && lit > pixels.width * pixels.height / 100)
                {
                    string path = System.IO.Path.Combine(Application.dataPath, "..", "Player.png");
                    System.IO.File.WriteAllBytes(path, pixels.EncodeToPNG());
                    exitCode = 0;
                }
            }
            finally
            {
                RenderTexture.active = previous;
                Release(pixels);
                Application.Quit(exitCode);
            }
        }
#endif

        static void Release(Object item)
        {
            if (!item) return;
            if (item is RenderTexture surface) surface.Release();
            if (Application.isPlaying) Destroy(item);
            else DestroyImmediate(item);
        }

        void OnDisable()
        {
            if (backdrop) Release(backdrop.gameObject);
            commands?.Release();
            commands = null;
            Release(material);
            Release(preview);
            Release(scene);
            Release(blur);
            Release(refine);
            material = null;
            preview = scene = blur = refine = null;
        }
    }
}
