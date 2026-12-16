using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using UnityEditor;
using UnityEditor.Rendering;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

internal static class GoldenMeadowBuilder
{
    private const string DirectoryPath = "Assets/GoldenMeadow";
    private const string ScenePath = DirectoryPath + "/Scenes/GoldenMeadow.unity";
    private const string Generated = DirectoryPath + "/Generated";
    private static readonly int PreviewClock = Shader.PropertyToID("_GoldenMeadowPreviewClock");

    public static void BuildAndVerify()
    {
        EditorSettings.serializationMode = SerializationMode.ForceText;
        PlayerSettings.companyName = "Golden Meadow";
        PlayerSettings.productName = "Golden Meadow";
        PlayerSettings.colorSpace = ColorSpace.Linear;
        Directory.CreateDirectory(Generated);
        AssetDatabase.Refresh();
        ConfigurePipeline();

        Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        CreateLightingAndCamera();
        var terrain = new GameObject("Landscape");
        GoldenMeadowTerrain.Build(terrain.transform,
            MaterialFor("Golden Meadow/Painted Terrain", "Painted hills and path"),
            MaterialFor("Golden Meadow/Painted River", "Jade shallows"));

        var grasses = new GameObject("Golden grass patches");
        Material grass = MaterialFor("Golden Meadow/Wind Grass", "Golden meadow blades");
        grass.SetFloat("_WindStrength", 0.64f);
        GoldenMeadowGrass.Build(grasses.transform, grass, GoldenMeadowTerrain.Height, GoldenMeadowTerrain.FieldMask);
        GoldenMeadowProps.Build(new GameObject("Field granary and autumn trees").transform, GoldenMeadowTerrain.Height);

        BakeSceneAssets(scene);
        if (!EditorSceneManager.SaveScene(scene, ScenePath))
            throw new InvalidOperationException("The scene could not be saved.");

        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
        AssetDatabase.SaveAssets();
        VerifySavedSceneAndRender();
    }

    private static void ConfigurePipeline()
    {
        string rendererPath = Generated + "/MeadowRenderer.asset";
        UniversalRendererData renderer = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(rendererPath);
        if (renderer == null)
        {
            renderer = ScriptableObject.CreateInstance<UniversalRendererData>();
            AssetDatabase.CreateAsset(renderer, rendererPath);
            ResourceReloader.ReloadAllNullIn(renderer, "Packages/com.unity.render-pipelines.universal");
            EditorUtility.SetDirty(renderer);
        }

        string pipelinePath = Generated + "/MeadowURP.asset";
        UniversalRenderPipelineAsset pipeline = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(pipelinePath);
        if (pipeline == null)
        {
            pipeline = UniversalRenderPipelineAsset.Create(renderer);
            AssetDatabase.CreateAsset(pipeline, pipelinePath);
        }

        pipeline.msaaSampleCount = 4;
        pipeline.shadowDistance = 66f;
        pipeline.useSRPBatcher = false;
        var pipelineSettings = new SerializedObject(pipeline);
        pipelineSettings.FindProperty("m_MainLightShadowmapResolution").intValue = 2048;
        pipelineSettings.FindProperty("m_SoftShadowsSupported").boolValue = true;
        pipelineSettings.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(pipeline);
        GraphicsSettings.defaultRenderPipeline = pipeline;
        QualitySettings.renderPipeline = null;
    }

    private static void CreateLightingAndCamera()
    {
        RenderSettings.ambientMode = AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = new Color(0.69f, 0.74f, 0.72f);
        RenderSettings.ambientEquatorColor = new Color(0.45f, 0.51f, 0.43f);
        RenderSettings.ambientGroundColor = new Color(0.28f, 0.33f, 0.28f);

        Light sunlight = new GameObject("Warm afternoon light").AddComponent<Light>();
        sunlight.type = LightType.Directional;
        sunlight.transform.rotation = Quaternion.Euler(47f, -31f, 0f);
        sunlight.color = new Color(1f, 0.92f, 0.79f);
        sunlight.intensity = 1.28f;
        sunlight.shadows = LightShadows.Soft;
        sunlight.shadowStrength = 0.70f;
        RenderSettings.sun = sunlight;

        Camera camera = new GameObject("Meadow Camera").AddComponent<Camera>();
        camera.tag = "MainCamera";
        camera.transform.position = new Vector3(13.1f, 20.8f, -29f);
        camera.transform.LookAt(new Vector3(0.0f, 0.1f, 6.4f));
        camera.orthographic = true;
        camera.orthographicSize = 10.1f;
        camera.nearClipPlane = 0.1f;
        camera.farClipPlane = 100f;
        camera.clearFlags = CameraClearFlags.SolidColor;
        camera.backgroundColor = new Color(0.66f, 0.75f, 0.55f);
        camera.allowHDR = false;
    }

    private static Material MaterialFor(string shaderName, string name)
    {
        Shader shader = Shader.Find(shaderName);
        if (shader == null)
            throw new InvalidOperationException("Required shader is missing: " + shaderName);
        return new Material(shader) { name = name };
    }

    private static void BakeSceneAssets(Scene scene)
    {
        var saved = new Dictionary<UnityEngine.Object, UnityEngine.Object>();
        foreach (GameObject root in scene.GetRootGameObjects())
        {
            foreach (MeshFilter filter in root.GetComponentsInChildren<MeshFilter>())
                filter.sharedMesh = Persist(filter.sharedMesh, saved);

            foreach (Renderer renderer in root.GetComponentsInChildren<Renderer>())
            {
                Material[] materials = renderer.sharedMaterials;
                for (int slot = 0; slot < materials.Length; slot++)
                    materials[slot] = Persist(materials[slot], saved);
                renderer.sharedMaterials = materials;
            }
        }
    }

    private static T Persist<T>(T item, Dictionary<UnityEngine.Object, UnityEngine.Object> saved) where T : UnityEngine.Object
    {
        if (item == null || EditorUtility.IsPersistent(item))
            return item;
        if (saved.TryGetValue(item, out UnityEngine.Object previous))
            return (T)previous;

        string extension = item is Material ? ".mat" : ".asset";
        string path = Generated + "/" + saved.Count.ToString("D3", CultureInfo.InvariantCulture) + " " + item.name + extension;
        T existing = AssetDatabase.LoadAssetAtPath<T>(path);
        if (existing == null)
        {
            AssetDatabase.CreateAsset(item, path);
            existing = item;
        }
        else
        {
            EditorUtility.CopySerialized(item, existing);
            EditorUtility.SetDirty(existing);
        }

        saved[item] = existing;
        return existing;
    }

    private static void VerifySavedSceneAndRender()
    {
        Scene scene = EditorSceneManager.OpenScene(ScenePath);
        Camera camera = Camera.main;
        GameObject grass = GameObject.Find("Golden grass patches");
        if (scene.path != ScenePath || camera == null || grass == null || grass.GetComponentsInChildren<MeshFilter>().Length < 4)
            throw new InvalidOperationException("The saved scene is missing its camera or grass patches.");

        foreach (GameObject root in scene.GetRootGameObjects())
        foreach (MeshRenderer renderer in root.GetComponentsInChildren<MeshRenderer>())
        foreach (Material material in renderer.sharedMaterials)
        {
            if (material == null || !material.shader.isSupported || ShaderUtil.ShaderHasError(material.shader))
                throw new InvalidOperationException("A material on " + renderer.name + " could not render.");
        }

        string output = Path.GetFullPath("Preview");
        string frames = Path.Combine(output, "Frames");
        Directory.CreateDirectory(frames);
        Color32[] first = null;
        int movingPixels = 0;
        try
        {
            Render(camera, 1440, 810, 0.64f, Path.Combine(output, "GoldenMeadow.png"));
            for (int frame = 0; frame < 27; frame++)
            {
                string path = Path.Combine(frames, frame.ToString("D3", CultureInfo.InvariantCulture) + ".png");
                Color32[] image = Render(camera, 768, 432, frame * 0.115f, path);
                if (frame == 0)
                    first = image;
                if (frame == 10)
                    movingPixels = CompareGrassRegion(first, image, 768, 432);
            }
        }
        finally
        {
            Shader.SetGlobalVector(PreviewClock, Vector4.zero);
        }

        if (movingPixels < 1200)
            throw new InvalidOperationException($"Only {movingPixels} meadow pixels changed during the wind test.");

        Debug.Log($"GOLDEN_MEADOW_VERIFIED scene={scene.path} renderer={SystemInfo.graphicsDeviceType} movingGrassPixels={movingPixels}");
    }

    private static Color32[] Render(Camera camera, int width, int height, float time, string path)
    {
        Shader.SetGlobalVector(PreviewClock, new Vector4(time, 1f, 0f, 0f));
        var target = RenderTexture.GetTemporary(width, height, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Default, 4);
        var texture = new Texture2D(width, height, TextureFormat.RGB24, false);
        RenderTexture previous = RenderTexture.active;
        try
        {
            camera.targetTexture = target;
            camera.Render();
            RenderTexture.active = target;
            texture.ReadPixels(new Rect(0, 0, width, height), 0, 0);
            texture.Apply();
            File.WriteAllBytes(path, texture.EncodeToPNG());
            return texture.GetPixels32();
        }
        finally
        {
            camera.targetTexture = null;
            RenderTexture.active = previous;
            RenderTexture.ReleaseTemporary(target);
            UnityEngine.Object.DestroyImmediate(texture);
        }
    }

    private static int CompareGrassRegion(Color32[] first, Color32[] second, int width, int height)
    {
        int changed = 0;
        for (int y = height / 12; y < height * 2 / 3; y++)
        for (int x = width / 9; x < width * 4 / 9; x++)
        {
            int index = y * width + x;
            Color32 a = first[index];
            Color32 b = second[index];
            if (Math.Abs(a.r - b.r) + Math.Abs(a.g - b.g) + Math.Abs(a.b - b.b) > 24)
                changed++;
        }

        return changed;
    }
}
