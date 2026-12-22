using System;
using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.Rendering;

namespace ShaderLabCourse.FuelTank
{
    [DisallowMultipleComponent]
    public sealed class TankDemo : MonoBehaviour
    {
        public RenderPipelineAsset pipeline;
        [Range(.05f,1)] public float initialFill = .615f;
        [Range(1,4)] public int resolutionScale = 3;
        public bool showMeter = true;
        public const float CapacityLitres = TankSph.CapacityLitres;
        public const float UnitLitres = TankSph.UnitLitres;
        const int Transfer = (TankSph.Capacity+10)/20;

        TankRenderer view;
        TankSph solver;
        TankGauge gauge;
        Camera screen;
        Transform display;
        RenderPipelineAsset previous;
        int oldTarget;
        bool automatic = true, paused, dirty, dragging, capturing;
        float clock, accumulated, nextMeter, ax;
        int frame;
        readonly float[] bays = new float[4];
        Vector3 mouse;
        Rect meter;
        TankGauge.Action pending;

        void OnEnable()
        {
            previous = QualitySettings.renderPipeline;
            oldTarget = Application.targetFrameRate;
            if (pipeline) QualitySettings.renderPipeline = pipeline;
            Application.targetFrameRate = 60;
            view = new TankRenderer(resolutionScale);
            gauge = new TankGauge();
            var cam = new GameObject("Comparison camera",typeof(Camera));
            cam.transform.SetParent(transform,false);
            screen = cam.GetComponent<Camera>();
            screen.orthographic = true;
            screen.orthographicSize = 1;
            screen.clearFlags = CameraClearFlags.SolidColor;
            screen.backgroundColor = new Color(.048f,.06f,.078f);
            screen.transform.localPosition = new Vector3(0,0,-2);
            screen.allowHDR = screen.allowMSAA = false;

            var quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
            Destroy(quad.GetComponent<Collider>());
            quad.name = "SPH comparison";
            quad.GetComponent<MeshRenderer>().sharedMaterial = view.Display;
            display = quad.transform;
            display.SetParent(transform,false);
            ResetTank();
            Layout();
            var args=Environment.GetCommandLineArgs();
            int captureArg=Array.IndexOf(args,"-tank-capture");
            capturing = captureArg>=0 && captureArg+1<args.Length;
            if (capturing) StartCoroutine(Record(args[captureArg+1]));
            int previewArg=Array.IndexOf(args,"-tank-preview");
            if (!capturing && previewArg>=0 && previewArg+1<args.Length)
                StartCoroutine(Preview(args[previewArg+1]));
        }

        void Layout()
        {
            int w=Screen.width,h=Screen.height;
            float side = showMeter ? Mathf.Min(w*.37f,h*(320f/720)) : 0;
            meter = new Rect(w-side,0,side,h);
            float aspect = view.Mode==0 ? 400f/293 : view.Mode==1 ? 400f/134 : 400f/157;
            float width = Mathf.Min((w-side)/h,aspect);
            display.localPosition = new Vector3(-side/h,0,0);
            display.localScale = new Vector3(width*2,width*2/aspect,1);
        }

        public static void Preload(TankSph fuel)
        {
            // Relax the discretised free surface under the initial sustained side load.
            for (int i=0; i<30; i++) fuel.Step(TankSph.FixedStep, Flight(0));
        }

        void ResetTank(bool banked=true)
        {
            solver?.Dispose();
            solver = new TankSph(initialFill,banked);
            if (banked) Preload(solver);
            clock = accumulated = 0;
            ax = banked ? Flight(0).x : 0;
            automatic = banked;
            paused = false;
            view.Pitch = view.Yaw = 0;
            view.Zoom = 1;
            view.Mode = 0;
            Dirty();
        }

        void Dirty()
        {
            dirty = true;
            nextMeter = -1;
        }

        public static Vector3 Flight(float t)
        {
            // The prescribed input is the tank-frame body force, never the liquid pose.
            float u = Mathf.Max(t-.38f,0);
            float roll = .941f*Mathf.Cos(u*1.42f);
            float pitch = .093f*Mathf.Cos(u*2.87f);
            return 9.81f*new Vector3(Mathf.Sin(roll)*Mathf.Cos(pitch),
                -Mathf.Cos(roll)*Mathf.Cos(pitch), Mathf.Sin(pitch));
        }

        void TransferFuel(bool remove)
        {
            if (remove) solver.Drain(Transfer);
            else solver.Refill(Transfer);
            Dirty();
        }

        void InputControls()
        {
            var action = pending;
            pending = TankGauge.Action.None;
            if (Input.GetKeyDown(KeyCode.Space) || action==TankGauge.Action.TogglePause) paused=!paused;
            if (Input.GetKeyDown(KeyCode.Tab)) showMeter=!showMeter;
            if (Input.GetKeyDown(KeyCode.R)) ResetTank();
            if (Input.GetKeyDown(KeyCode.L)) ResetTank(false);
            if (Input.GetKeyDown(KeyCode.T) || action==TankGauge.Action.ToggleAuto) automatic=!automatic;
            if (Input.GetKeyDown(KeyCode.Minus) || action==TankGauge.Action.Drain) TransferFuel(true);
            if (Input.GetKeyDown(KeyCode.Equals) || action==TankGauge.Action.Refill) TransferFuel(false);
            if (Input.GetKeyDown(KeyCode.Alpha1)) { view.Mode=0; dirty=true; }
            if (Input.GetKeyDown(KeyCode.Alpha2)) { view.Mode=1; dirty=true; }
            if (Input.GetKeyDown(KeyCode.Alpha3)) { view.Mode=2; dirty=true; }
            bool inView = Input.mousePosition.x < meter.x;
            if (Input.GetMouseButtonDown(0)) dragging = inView;
            if (Input.GetMouseButtonUp(0)) dragging = false;
            if (dragging && Input.GetMouseButton(0))
            {
                var delta = Input.mousePosition-mouse;
                view.Yaw -= delta.x*.21f;
                view.Pitch = Mathf.Clamp(view.Pitch+delta.y*.18f,-8,63);
                dirty=true;
            }
            mouse=Input.mousePosition;
            if (inView && Input.mouseScrollDelta.y!=0)
            {
                view.Zoom=Mathf.Clamp(view.Zoom*Mathf.Pow(1.09f,Input.mouseScrollDelta.y),.5f,2.6f);
                dirty=true;
            }
        }

        void Update()
        {
            if (!capturing) InputControls();
            else
            {
                // Rehearse the same controls as the interactive demonstrator.
                if(frame==150 || frame==180) TransferFuel(true);
                if(frame==255) TransferFuel(false);
            }
            Layout();
            int x=0,z=0;
            if (!capturing)
            {
                x=(Input.GetKey(KeyCode.D)?1:0)-(Input.GetKey(KeyCode.A)?1:0);
                z=(Input.GetKey(KeyCode.W)?1:0)-(Input.GetKey(KeyCode.S)?1:0);
            }
            if (!paused)
            {
                accumulated += capturing ? 1f/30 : Mathf.Min(Time.unscaledDeltaTime,.05f);
                bool steering=x!=0 || z!=0;
                while (accumulated+1e-7f >= TankSph.FixedStep)
                {
                    accumulated -= TankSph.FixedStep;
                    clock += TankSph.FixedStep;
                    Vector3 g = steering || !automatic ? new Vector3(x*16,-9.81f,z*8) : Flight(clock);
                    ax = g.x;
                    solver.Step(TankSph.FixedStep,g);
                    dirty=true;
                }
            }
            if (!dirty) return;
            view.Render(solver);
            if (clock>=nextMeter)
            {
                view.Measure(solver,UnitLitres,bays);
                nextMeter=clock+.08f;
            }
            dirty=false;
        }

        void OnGUI()
        {
            if (!showMeter || solver==null) return;
            var action = gauge.Draw(meter,solver.Count*UnitLitres,CapacityLitres,bays,view.WetFraction,ax,paused,automatic);
            if (action!=TankGauge.Action.None) pending=action;
        }

        IEnumerator Preview(string path)
        {
            for (int i=0;i<6;i++) yield return null;
            ScreenCapture.CaptureScreenshot(path);
        }

        IEnumerator Record(string folder)
        {
            Directory.CreateDirectory(folder);
            // The scientific comparison is always available on the GPU, even
            // when Windows does not allocate a backbuffer for the hidden player.
            var image=new Texture2D(view.Image.width,view.Image.height,TextureFormat.RGB24,false,true);
            while (frame<330)
            {
                yield return null;
                var previousTarget = RenderTexture.active;
                RenderTexture.active = view.Image;
                image.ReadPixels(new Rect(0,0,image.width,image.height),0,0,false);
                RenderTexture.active = previousTarget;
                File.WriteAllBytes(Path.Combine(folder,frame.ToString("D4")+".jpg"),image.EncodeToJPG(96));
                if (frame%30==0) Debug.Log($"Tank capture {frame} {image.width}x{image.height} n={solver.Count} L={solver.Count*UnitLitres:F1}");
                frame++;
            }
            Destroy(image);
            Application.Quit();
        }

        void OnDisable()
        {
            StopAllCoroutines();
            if (display) Destroy(display.gameObject);
            if (screen) Destroy(screen.gameObject);
            gauge?.Dispose();
            view?.Dispose();
            solver?.Dispose();
            solver=null;
            if (QualitySettings.renderPipeline==pipeline) QualitySettings.renderPipeline=previous;
            Application.targetFrameRate=oldTarget;
        }
    }
}
