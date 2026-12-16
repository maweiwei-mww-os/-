using System;
using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.EventSystems;

namespace ShaderToyCases.EndfieldCharacter
{
    [ExecuteAlways]
    public sealed class CharacterStudy : MonoBehaviour
    {
        public UniversalRenderPipelineAsset pipeline;
        public Transform character;
        public Camera viewCamera;
        public Light keyLight;
        public Volume volume;
        public GameObject outlines;
        public ScriptableRendererFeature ambientOcclusion;
        public float lightAngle = -38;
        public bool rotateLight;
        public bool closeUp = true;
        public bool showControls = true;
        private RenderPipelineAsset previousPipeline;
        private bool ownsPipeline;
        private bool originalAO;
        private float yaw = -12;
        private float pitch = 4;
        private float zoom = 1;
        private int debugView;
        private GameObject viewer;
        public int DebugView { get => debugView; set => debugView = Mathf.Clamp(value, 0, 4); }
        public void SetPortrait(bool value) { closeUp = value; zoom = 1; }
        public void ResetView() { yaw = -12; pitch = 4; zoom = 1; }

        private void OnEnable()
        {
            if (Application.isPlaying && pipeline != null && !ownsPipeline)
            {
                previousPipeline = QualitySettings.renderPipeline;
                QualitySettings.renderPipeline = pipeline;
                ownsPipeline = true;
            }
            if (ambientOcclusion != null) originalAO = ambientOcclusion.isActive;
            UpdateView();
        }

        private void OnDisable()
        {
            if (ownsPipeline && QualitySettings.renderPipeline == pipeline)
                QualitySettings.renderPipeline = previousPipeline;
            ownsPipeline = false;
            if (ambientOcclusion != null) ambientOcclusion.SetActive(originalAO);
            Shader.SetGlobalFloat("_StudyDebug", 0);
        }

        private void Start()
        {
            if (!Application.isPlaying) return;
            OnEnable();
            Application.targetFrameRate = 60;
            viewer = new GameObject("Character viewer", typeof(RectTransform), typeof(CharacterViewerUI));
            viewer.transform.SetParent(transform, false);
            viewer.GetComponent<CharacterViewerUI>().Initialize(this);
            string[] args = Environment.GetCommandLineArgs();
            int capture = Array.IndexOf(args, "--capture-dir");
            if (capture >= 0 && capture + 1 < args.Length) StartCoroutine(CaptureSuite(args[capture + 1]));
        }

        private void Update()
        {
            if (Application.isPlaying)
            {
                if (Input.GetKeyDown(KeyCode.Tab)) showControls = !showControls;
                if (Input.GetKeyDown(KeyCode.Space)) rotateLight = !rotateLight;
                if (Input.GetKeyDown(KeyCode.F)) { closeUp = !closeUp; zoom = 1; }
                if (Input.GetKeyDown(KeyCode.Escape)) Application.Quit();
                if (viewer != null) viewer.SetActive(showControls);
                bool overPanel = EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();
                if (Input.GetMouseButton(0) && !overPanel)
                {
                    yaw += Input.GetAxis("Mouse X") * 3;
                    pitch = Mathf.Clamp(pitch - Input.GetAxis("Mouse Y") * 2, -25, 40);
                }
                if (!overPanel) zoom = Mathf.Clamp(zoom - Input.mouseScrollDelta.y * 0.06f, 0.65f, 1.6f);
                if (rotateLight) lightAngle = Mathf.Repeat(lightAngle + Time.deltaTime * 24 + 180, 360) - 180;
            }
            UpdateView();
        }

        private void UpdateView()
        {
            if (character != null)
            {
                Shader.SetGlobalVector("_StudyForward", character.forward);
                Shader.SetGlobalVector("_StudyRight", character.right);
            }
            Shader.SetGlobalFloat("_StudyDebug", debugView);
            if (keyLight != null) keyLight.transform.rotation = Quaternion.Euler(35, lightAngle + 180, 0);
            if (viewCamera != null)
            {
                Vector3 target = new Vector3(0, closeUp ? 1.56f : 1.07f, 0);
                float distance = (closeUp ? 2.2f : 4.9f) * zoom;
                float sidebar = showControls ? 280f * Screen.height / 900f : 0;
                float offset = distance * Mathf.Tan(viewCamera.fieldOfView * Mathf.Deg2Rad * 0.5f) * sidebar / Mathf.Max(1, Screen.height);
                target -= Quaternion.Euler(0, yaw, 0) * Vector3.right * offset;
                viewCamera.transform.position = target + Quaternion.Euler(-pitch, yaw, 0) * new Vector3(0, 0, distance);
                viewCamera.transform.LookAt(target);
            }
        }

        private IEnumerator CaptureSuite(string directory)
        {
            Directory.CreateDirectory(directory);
            showControls = false;
            closeUp = false;
            rotateLight = false;
            yield return new WaitForSeconds(3);
            yield return Capture(directory, "01_FullBody");
            closeUp = true;
            yield return Capture(directory, "02_Portrait");
            lightAngle = 65;
            yield return Capture(directory, "03_LightRight");
            debugView = 2;
            yield return Capture(directory, "04_FaceSDF");
            debugView = 3;
            yield return Capture(directory, "05_Normals");
            debugView = 0;
            lightAngle = -38;
            closeUp = false;
            yaw = 155;
            yield return Capture(directory, "06_BackView");
            yaw = -12;
            closeUp = true;
            if (ambientOcclusion != null) ambientOcclusion.SetActive(false);
            if (outlines != null) outlines.SetActive(false);
            yield return Capture(directory, "07_NoAO_NoOutline");
            if (ambientOcclusion != null) ambientOcclusion.SetActive(true);
            if (outlines != null) outlines.SetActive(true);
            showControls = true;
            yield return Capture(directory, "08_Viewer");
            viewer.GetComponent<CharacterViewerUI>().VerifyBindings();
            Screen.SetResolution(960, 720, false);
            yield return new WaitForSeconds(0.5f);
            yield return Capture(directory, "09_ViewerCompact", 960, 720);
            File.WriteAllText(Path.Combine(directory, "capture-complete.txt"), "Nine nonblank rendered frames and UI binding checks passed. Pipeline: " + GraphicsSettings.currentRenderPipeline.name);
            Application.Quit();
        }

        private IEnumerator Capture(string directory, string name, int width = 1440, int height = 1080)
        {
            for (int i = 0; i < 10; ++i) yield return null;
            var target = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32);
            target.Create();
            RenderPipeline.SubmitRenderRequest(viewCamera, new UniversalRenderPipeline.SingleCameraRequest { destination = target });
            var previousTarget = RenderTexture.active;
            RenderTexture.active = target;
            var image = new Texture2D(target.width, target.height, TextureFormat.RGB24, false);
            image.ReadPixels(new Rect(0, 0, target.width, target.height), 0, 0);
            image.Apply();
            RenderTexture.active = previousTarget;
            Color32[] pixels = image.GetPixels32();
            int darkest = 255, brightest = 0, magenta = 0;
            foreach (var pixel in pixels)
            {
                int value = (pixel.r + pixel.g + pixel.b) / 3;
                darkest = Mathf.Min(darkest, value);
                brightest = Mathf.Max(brightest, value);
                if (pixel.r > 240 && pixel.b > 240 && pixel.g < 15) magenta++;
            }
            if (brightest - darkest < 30 || magenta > pixels.Length / 100)
                throw new InvalidOperationException("Invalid rendered frame: " + name);
            File.WriteAllBytes(Path.Combine(directory, name + ".png"), image.EncodeToPNG());
            Debug.Log("CAPTURE_OK " + name + " range=" + darkest + ".." + brightest + " magenta=" + magenta);
            Destroy(image);
            target.Release();
            Destroy(target);
        }
    }
}
