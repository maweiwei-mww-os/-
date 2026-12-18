using UnityEngine;
using UnityEngine.Rendering;
using static UnityEngine.Mathf;

namespace ShaderLabCourse.Showcase.TradeWind
{
    // XZ metres throughout. Re-centre by whole texels so camera and boat motion
    // never resample a stationary trail. The shader reads worldXZ * Map.zw + Map.xy.
    internal sealed class ReefFlow : System.IDisposable
    {
        const int Size = 256, Groups = Size / 8;
        const float Cell = .3f, InverseWidth = 1f / (Size * Cell);
        static readonly int History = Shader.PropertyToID("_History");
        static readonly int Result = Shader.PropertyToID("_Result");
        static readonly int Pose = Shader.PropertyToID("_Pose");
        static readonly int Grid = Shader.PropertyToID("_Grid");
        static readonly int Drive = Shader.PropertyToID("_Drive");
        static readonly int Delta = Shader.PropertyToID("_Delta");
        RenderTexture current, scratch;
        Texture2D empty;
        ComputeShader program;
        int transport, clear;
        bool unavailable, disposed, initialized;
        float lastTime;
        Vector2 lastPosition, lastHeading;
        Vector2Int origin;

        public Vector4 Map { get; private set; } = new Vector4(.5f, .5f, InverseWidth, InverseWidth);
        public Texture Field
        {
            get
            {
                if (disposed) return null;
                if (current != null && initialized) return current;
                // Unity's opaque black texture would read back as full turbulence.
                if (empty == null)
                {
                    empty = new Texture2D(1, 1, TextureFormat.RGBA32, false, true)
                    {
                        name = "Reef | still water", hideFlags = HideFlags.HideAndDontSave,
                        wrapMode = TextureWrapMode.Clamp
                    };
                    empty.SetPixel(0, 0, Color.clear);
                    empty.Apply(false, true);
                }
                return empty;
            }
        }

        static RenderTexture Surface(string label)
        {
            return new RenderTexture(Size, Size, 0, RenderTextureFormat.ARGBHalf, RenderTextureReadWrite.Linear)
            {
                name = label, hideFlags = HideFlags.HideAndDontSave, enableRandomWrite = true,
                wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear,
                useMipMap = false, autoGenerateMips = false
            };
        }

        bool Prepare()
        {
            if (program == null)
            {
                if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null ||
                    !SystemInfo.supportsComputeShaders ||
                    !SystemInfo.SupportsRenderTextureFormat(RenderTextureFormat.ARGBHalf) ||
                    !SystemInfo.SupportsRandomWriteOnRenderTextureFormat(RenderTextureFormat.ARGBHalf))
                    return false;
                var source = Resources.Load<ComputeShader>("TradeWind/SeabedFlow");
                if (source == null || !source.HasKernel("ClearField") || !source.HasKernel("Transport"))
                    return false;
                program = Object.Instantiate(source);
                program.hideFlags = HideFlags.HideAndDontSave;
                clear = program.FindKernel("ClearField");
                transport = program.FindKernel("Transport");
                if (!program.IsSupported(clear) || !program.IsSupported(transport)) return false;
                current = Surface("Reef | current A");
                scratch = Surface("Reef | current B");
            }
            if (current.IsCreated() && scratch.IsCreated()) return true;
            // A lost render target invalidates history, even if the clock is paused.
            initialized = false;
            return (current.IsCreated() || current.Create()) && (scratch.IsCreated() || scratch.Create());
        }

        public void Update(float time, Vector4 boat, Vector4 wind, Vector4 squall)
        {
            if (disposed || unavailable) return;
            try
            {
                if (!Prepare())
                {
                    Disable();
                    return;
                }
                Advance(time, boat, wind, squall);
            }
            catch (System.Exception ex)
            {
                Disable();
                Debug.LogWarning("Reef flow disabled on this device. " + ex.Message);
            }
        }

        void Advance(float time, Vector4 boat, Vector4 wind, Vector4 squall)
        {
            Vector2 position = new Vector2(boat.x, boat.y);
            Vector2 heading = new Vector2(boat.z, boat.w);
            heading = heading.sqrMagnitude > .001f ? heading.normalized : Vector2.up;
            float elapsed = time - lastTime;
            float distance = (position - lastPosition).magnitude;
            // Replay seeks, fast travel and returning to port must not draw a
            // line between unrelated shots. Repeated renders at one time freeze.
            if (!initialized || elapsed < 0 || elapsed > .4f || distance > 1.25f + elapsed * 32f)
            {
                Recenter(position);
                program.SetTexture(clear, Result, current);
                program.Dispatch(clear, Groups, Groups, 1);
                initialized = true;
            }
            else
            {
                if (elapsed <= 0) return;
                float observed = distance / elapsed;
                // Use the displacement for the actual swept track. Helm speed
                // alone can stay high when the keel is pressed against the dock.
                float speed = Min(observed * 1.1f, Lerp(observed, Max(0, wind.y) * 12f, .22f));
                int steps = Clamp(CeilToInt(Max(elapsed * 24f, distance / .69f)), 1, 20);
                float dt = elapsed / steps;
                program.SetFloat(Delta, dt);
                for (int i = 0; i < steps; i++)
                {
                    float t = (i + .5f) / steps;
                    Vector2 center = Vector2.Lerp(lastPosition, position, t);
                    Vector2 forward = Vector2.Lerp(lastHeading, heading, t);
                    forward = forward.sqrMagnitude > .001f ? forward.normalized : heading;
                    Vector2Int shift = Recenter(Vector2.Lerp(lastPosition, position, (i + 1f) / steps));
                    Vector2 local = center - new Vector2(origin.x * Cell, origin.y * Cell);
                    program.SetVector(Grid, new Vector4((float)shift.x / Size, (float)shift.y / Size, Cell, 1f / Size));
                    program.SetVector(Pose, new Vector4(local.x, local.y, forward.x, forward.y));
                    program.SetVector(Drive, new Vector4(Min(speed, 32f), Clamp(wind.z, -1, 1),
                        Clamp01(squall.x), lastTime + elapsed * t));
                    program.SetTexture(transport, History, current);
                    program.SetTexture(transport, Result, scratch);
                    program.Dispatch(transport, Groups, Groups, 1);
                    RenderTexture swap = current;
                    current = scratch;
                    scratch = swap;
                }
            }
            lastPosition = position;
            lastHeading = heading;
            lastTime = time;
        }

        Vector2Int Recenter(Vector2 position)
        {
            Vector2Int previous = origin;
            origin = new Vector2Int(RoundToInt(position.x / Cell), RoundToInt(position.y / Cell));
            Map = new Vector4(.5f - (float)origin.x / Size, .5f - (float)origin.y / Size,
                InverseWidth, InverseWidth);
            return origin - previous;
        }

        static void Destroy(Object obj)
        {
            if (obj == null) return;
            if (Application.isPlaying) Object.Destroy(obj);
            else Object.DestroyImmediate(obj);
        }

        void Disable()
        {
            unavailable = true;
            Destroy(program);
            if (current != null) current.Release();
            if (scratch != null) scratch.Release();
            Destroy(current);
            Destroy(scratch);
            program = null;
            current = scratch = null;
        }

        public void Dispose()
        {
            if (disposed) return;
            disposed = true;
            Disable();
            Destroy(empty);
            empty = null;
        }
    }
}
