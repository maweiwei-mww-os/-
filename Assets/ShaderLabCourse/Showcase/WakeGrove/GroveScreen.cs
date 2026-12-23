using UnityEngine;
using UnityEngine.Rendering;

namespace ShaderLabCourse.WakeGrove
{
    [DisallowMultipleComponent]
    public sealed class GroveScreen : MonoBehaviour
    {
        const int MaxWidth = 1920;
        const float Aspect = 16f / 9f;
        static readonly int Frame = Shader.PropertyToID("_Frame");
        static readonly int Seed = Shader.PropertyToID("_Seed");
        static readonly int Look = Shader.PropertyToID("_Look");
        static readonly int Pulse = Shader.PropertyToID("_Pulse");
        static readonly int History = Shader.PropertyToID("_History");
        readonly Vector4[] history = new Vector4[12];
        float lastSample = -1, lastSeconds = -1;
        int cursor;
        static readonly Vector4 AutoSeed = new Vector4(.5f, .5f, 0, 0);
        static readonly Vector4 RestLook = new Vector4(0, 0, 1, 1);
        static readonly Vector4 NoPulse = new Vector4(.5f, .5f, -1, 0);

        Material material;
        CommandBuffer commands;
        RenderTexture world, water, glow, soft, preview;
        Camera backdrop;
        Vector4 seed = AutoSeed, look = RestLook, desiredLook = RestLook, pulse = NoPulse;
        Vector4 lastSeed, lastLook, lastPulse;
        Vector2 lastMouse;
        float time, lastTime;
        bool paused, help, draggingSeed, draggingView;
        GUIStyle heading, controls;

        void OnEnable()
        {
            if (!Application.isPlaying) return;
            backdrop = new GameObject("Grove Camera").AddComponent<Camera>();
            backdrop.transform.SetParent(transform, false);
            backdrop.clearFlags = CameraClearFlags.SolidColor;
            backdrop.backgroundColor = Color.black;
            backdrop.cullingMask = 0;
            backdrop.useOcclusionCulling = backdrop.allowMSAA = backdrop.allowHDR = false;
#if UNITY_STANDALONE && !UNITY_EDITOR
            if (Application.isBatchMode && System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-groveCheck") >= 0)
            {
                Application.runInBackground = true;
                paused = true;
                time = 6f;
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
                name = label, hideFlags = HideFlags.HideAndDontSave, useMipMap = false,
                autoGenerateMips = false, wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear
            };
            if (rt.Create()) return rt;
            Release(rt);
            throw new System.InvalidOperationException("Cannot create " + label);
        }

        void Prepare(int width, int height)
        {
            if (!material)
            {
                var shader = Resources.Load<Shader>("WakeGrove");
                var distance = Resources.Load<Texture2D>("GroveDistance");
                var bank = Resources.Load<Texture2D>("GroveBank");
                var fronds = Resources.Load<Texture2D>("GroveFronds");
                if (!shader || !shader.isSupported || shader.passCount < 5)
                    throw new System.InvalidOperationException("The five-pass WakeGrove shader is unavailable.");
                if (!distance || !bank || !fronds)
                    throw new System.InvalidOperationException("Missing WakeGrove texture " +
                        (!distance ? "GroveDistance" : !bank ? "GroveBank" : "GroveFronds"));
                material = new Material(shader) { hideFlags = HideFlags.HideAndDontSave };
                material.SetTexture("_DistanceTex", distance);
                material.SetTexture("_BankTex", bank);
                material.SetTexture("_FrondsTex", fronds);
                commands = new CommandBuffer { name = "Wake Grove" };
            }
            if (world && world.width == width && world.height == height && world.IsCreated() &&
                water && water.IsCreated() && glow && glow.IsCreated() && soft && soft.IsCreated()) return;

            ReleaseTargets();
            int halfWidth = (width + 1) / 2, halfHeight = (height + 1) / 2;
            world = Surface("Grove forest", width, height);
            water = Surface("Grove reflections", width, height);
            glow = Surface("Grove glow", halfWidth, halfHeight);
            soft = Surface("Grove diffusion", halfWidth, halfHeight);
            material.SetTexture("_WorldTex", world);
            material.SetTexture("_WaterTex", water);
            material.SetTexture("_GlowTex", glow);
            material.SetTexture("_SoftTex", soft);
        }

        // Retain recent contact samples in the bank's local space. A flower's
        // afterglow stays attached to it when the camera moves or the user lets go.
        void TrackContact(float seconds, Vector4 point, Vector4 camera)
        {
            if (seconds < lastSeconds || seconds == 0)
            {
                System.Array.Clear(history, 0, history.Length);
                lastSample = -1;
                lastSeconds = -1;
                cursor = 0;
            }
            if (point.z > .12f && seconds > lastSeconds && seconds - lastSample >= .094f)
            {
                float x = (point.x - .5f) * .929f / camera.z + .509f
                         + .028f * (camera.x + .17f * Mathf.Sin(.29f * seconds));
                float y = (point.y - .5f) * .929f / camera.z + .479f
                         + .019f * (camera.y + .10f * Mathf.Sin(.44f * seconds));
                history[cursor] = new Vector4(x, y, point.z, seconds);
                cursor = (cursor + 1) % history.Length;
                lastSample = seconds;
            }
            lastSeconds = seconds;
            material.SetVectorArray(History, history);
        }

        public void Draw(RenderTexture target, float seconds, Vector4 point, Vector4 camera, Vector4 eventData)
        {
            if (!target) throw new System.ArgumentNullException(nameof(target));
            if (!target.IsCreated() && !target.Create())
                throw new System.InvalidOperationException("Cannot create Wake Grove output.");
            Prepare(target.width, target.height);
            material.SetVector(Frame, new Vector4(target.width, target.height, seconds, 0));
            material.SetVector(Seed, point);
            material.SetVector(Look, camera);
            material.SetVector(Pulse, eventData);
            TrackContact(seconds, point, camera);
            commands.Clear();
            Fullscreen(world, 0);
            Fullscreen(water, 1);
            Fullscreen(glow, 2);
            Fullscreen(soft, 3);
            Fullscreen(target, 4);
            Graphics.ExecuteCommandBuffer(commands);
        }

        void Fullscreen(RenderTexture target, int pass)
        {
            commands.SetRenderTarget(target, RenderBufferLoadAction.DontCare, RenderBufferStoreAction.Store);
            commands.DrawProcedural(Matrix4x4.identity, material, pass, MeshTopology.Triangles, 3);
        }

        // Symmetric bars put the viewport at the same offset in GUI and mouse coordinates.
        static Rect Viewport()
        {
            float w = Mathf.Max(1, Screen.width), h = Mathf.Max(1, Screen.height);
            float width = Mathf.Min(w, h * Aspect), height = width / Aspect;
            return new Rect((w - width) * .5f, (h - height) * .5f, width, height);
        }

        void Update()
        {
            Rect view = Viewport();
            if (!Application.isBatchMode)
            {
                float dt = Mathf.Min(.1f, Time.unscaledDeltaTime);
                if (!paused)
                {
                    time += dt;
                    if (pulse.z >= 0) pulse.z += dt;
                }
                ReadControls(view, dt);
            }
            int w = Mathf.Clamp(Mathf.RoundToInt(view.width), 1, MaxWidth);
            int h = Mathf.Max(1, Mathf.RoundToInt(w / Aspect));
            if (!preview || preview.width != w || preview.height != h || !preview.IsCreated())
            {
                Release(preview);
                preview = Surface("Grove display", w, h, true);
            }
            else if (time == lastTime && seed.Equals(lastSeed) && look.Equals(lastLook) && pulse.Equals(lastPulse))
                return;

            Draw(preview, time, seed, look, pulse);
            lastTime = time;
            lastSeed = seed;
            lastLook = look;
            lastPulse = pulse;
        }

        void ReadControls(Rect view, float dt)
        {
            if (Input.GetKeyDown(KeyCode.Space)) paused = !paused;
            if (Input.GetKeyDown(KeyCode.H)) help = !help;
            if (Input.GetKeyDown(KeyCode.L)) desiredLook.w = 1f - desiredLook.w;
            if (Input.GetKeyDown(KeyCode.R))
            {
                time = 0;
                paused = draggingSeed = draggingView = false;
                look = desiredLook = RestLook;
                seed = AutoSeed;
                pulse = NoPulse;
                return;
            }
#if UNITY_STANDALONE && !UNITY_EDITOR
            if (Input.GetKeyDown(KeyCode.Escape)) Application.Quit();
#endif
            Vector2 mouse = Input.mousePosition;
            bool inside = view.Contains(mouse);
            var uv = new Vector2(Mathf.Clamp01((mouse.x - view.x) / view.width),
                                 Mathf.Clamp01((mouse.y - view.y) / view.height));
            if (Input.GetMouseButtonDown(0) && inside)
            {
                draggingSeed = true;
                seed.x = uv.x;
                seed.y = uv.y;
                pulse = new Vector4(uv.x, uv.y, 0, 0);
            }
            if (!Input.GetMouseButton(0)) draggingSeed = false;
            if (draggingSeed)
            {
                float follow = 1f - Mathf.Exp(-30f * dt);
                float priorY = seed.y;
                seed.x = Mathf.Lerp(seed.x, uv.x, follow);
                seed.y = Mathf.Lerp(seed.y, uv.y, follow);
                float waterY = .5f + (-.325f - .009f * (look.y + .1f * Mathf.Sin(.44f * time))) * look.z / .965f;
                if (priorY > waterY && seed.y <= waterY)
                    pulse = new Vector4(seed.x, seed.y, 0, 0);
            }
            seed.z = Mathf.MoveTowards(seed.z, draggingSeed ? 1 : 0, dt * (draggingSeed ? 5f : 1.2f));
            if (Input.GetMouseButtonDown(1) && inside)
            {
                draggingView = true;
                lastMouse = uv;
            }
            if (!Input.GetMouseButton(1)) draggingView = false;
            if (draggingView)
            {
                Vector2 delta = (uv - lastMouse) * 3.5f;
                desiredLook.x = Mathf.Clamp(desiredLook.x + delta.x, -1, 1);
                desiredLook.y = Mathf.Clamp(desiredLook.y + delta.y, -1, 1);
                lastMouse = uv;
            }
            if (inside) desiredLook.z = Mathf.Clamp(desiredLook.z + Input.mouseScrollDelta.y * .05f, 1, 1.35f);
            look = Vector4.Lerp(look, desiredLook, 1f - Mathf.Exp(-10f * dt));
            if ((look - desiredLook).sqrMagnitude < 1e-8f) look = desiredLook;
        }

        void OnGUI()
        {
            if (!preview || Event.current.type != EventType.Repaint) return;
            Rect view = Viewport();
            GUI.DrawTexture(view, preview, ScaleMode.StretchToFill, false);
            if (!help) return;
            if (heading == null)
            {
                heading = new GUIStyle(GUI.skin.label) { fontSize = 14, fontStyle = FontStyle.Bold };
                controls = new GUIStyle(GUI.skin.label) { fontSize = 13 };
                heading.normal.textColor = new Color(.65f, 1f, .91f);
                controls.normal.textColor = new Color(.92f, .95f, .99f);
            }
            float x = view.x + 16, y = view.y + 16;
            Color old = GUI.color;
            GUI.color = new Color(.015f, .042f, .067f, .86f);
            GUI.DrawTexture(new Rect(x, y, 300, 145), Texture2D.whiteTexture);
            GUI.color = old;
            GUI.Label(new Rect(x + 15, y + 10, 270, 24), paused ? "WAKE GROVE    /    PAUSED" : "WAKE GROVE", heading);
            GUI.Label(new Rect(x + 15, y + 39, 270, 100),
                "Click    Pulse        Left drag    Guide the light\n" +
                "Right drag    Look around        Wheel    Zoom\n" +
                "L    Light        Space    Pause\n" +
                "R    Restart        H    Hide        Esc    Exit", controls);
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
                if (!preview || !preview.IsCreated()) throw new System.Exception("No Wake Grove frame.");
                RenderTexture.active = preview;
                pixels = new Texture2D(preview.width, preview.height, TextureFormat.RGB24, false, true);
                pixels.ReadPixels(new Rect(0, 0, preview.width, preview.height), 0, 0, false);
                int low = 255, high = 0, lit = 0;
                foreach (Color32 pixel in pixels.GetPixels32())
                {
                    int luma = (54 * pixel.r + 183 * pixel.g + 19 * pixel.b) >> 8;
                    low = Mathf.Min(low, luma);
                    high = Mathf.Max(high, luma);
                    if (luma > 10) ++lit;
                }
                Debug.Log($"Wake Grove {pixels.width}x{pixels.height}, luminance {low}-{high}, lit pixels {lit}");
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

        void ReleaseTargets()
        {
            Release(world);
            Release(water);
            Release(glow);
            Release(soft);
            world = water = glow = soft = null;
        }

        void OnDisable()
        {
            if (backdrop) Release(backdrop.gameObject);
            commands?.Release();
            commands = null;
            Release(material);
            Release(preview);
            ReleaseTargets();
            material = null;
            preview = null;
        }
    }
}
