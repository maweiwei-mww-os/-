using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Object = UnityEngine.Object;

namespace ShaderToyCases.EndfieldCharacter.Editor
{
    public static partial class CharacterStudyBuilder
    {
        public const string Root = "Assets/ShaderToyCases/2026-09-22_EndfieldCharacter";
        public const string ScenePath = Root + "/Scenes/EndfieldCharacter_Demo.unity";
        private static Transform model, outlineRoot;
        private static Material outline, face, skin, hair, hairDark, white, dark, teal, metal, orange, ink, eyeWhite, iris;
        private static Texture2D ramp, sdf;
        private static int meshIndex;

        [MenuItem("ShaderToy Cases/Endfield Character/Generate Demo")]
        public static void Generate()
        {
            foreach (string folder in new[] { "Materials", "Textures", "Meshes", "Scenes", "Settings", "Prefabs", "Preview" })
                Directory.CreateDirectory(Root + "/" + folder);
            AssetDatabase.Refresh();
            meshIndex = 0;
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            CreateTextures();
            CreateMaterials();
            var renderer = Asset<UniversalRendererData>("Settings/CharacterRenderer.asset", () => ScriptableObject.CreateInstance<UniversalRendererData>());
            var aoType = typeof(UniversalRenderPipelineAsset).Assembly.GetType("UnityEngine.Rendering.Universal.ScreenSpaceAmbientOcclusion", true);
            ScriptableRendererFeature ao = null;
            foreach (var feature in renderer.rendererFeatures) if (feature != null && feature.GetType() == aoType) ao = feature;
            if (ao == null)
            {
                ao = (ScriptableRendererFeature)ScriptableObject.CreateInstance(aoType);
                ao.name = "Character SSAO";
                AssetDatabase.AddObjectToAsset(ao, renderer);
                renderer.rendererFeatures.Add(ao);
            }
            var settings = new SerializedObject(ao);
            settings.FindProperty("m_Settings.AOMethod").enumValueIndex = 1;
            settings.FindProperty("m_Settings.Source").enumValueIndex = 0;
            settings.FindProperty("m_Settings.Intensity").floatValue = 0.6f;
            settings.FindProperty("m_Settings.Radius").floatValue = 0.04f;
            settings.FindProperty("m_Settings.DirectLightingStrength").floatValue = 0.15f;
            settings.ApplyModifiedPropertiesWithoutUndo();
            ao.Create();
            EditorUtility.SetDirty(renderer);
            var pipeline = Asset<UniversalRenderPipelineAsset>("Settings/CharacterPipeline.asset", () => UniversalRenderPipelineAsset.Create(renderer));
            pipeline.supportsHDR = true;
            pipeline.msaaSampleCount = 4;
            pipeline.supportsCameraDepthTexture = true;
            pipeline.shadowDistance = 12;
            pipeline.shadowCascadeCount = 2;
            var pipelineSO = new SerializedObject(pipeline);
            pipelineSO.FindProperty("m_MainLightShadowmapResolution").intValue = 2048;
            pipelineSO.FindProperty("m_SoftShadowsSupported").boolValue = true;
            pipelineSO.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(pipeline);

            model = new GameObject("ASTER - Original Procedural Character").transform;
            outlineRoot = new GameObject("Outlines").transform;
            outlineRoot.SetParent(model, false);
            CreateCharacter();
            PrefabUtility.SaveAsPrefabAsset(model.gameObject, Root + "/Prefabs/Aster.prefab");
            var stage = new GameObject("Studio").transform;
            var floor = Asset<Material>("Materials/StudioFloor.mat", () => new Material(Shader.Find("ShaderToy/EndfieldStudy/Studio")));
            floor.SetColor("_BaseColor", new Color(0.89f, 0.905f, 0.92f));
            EditorUtility.SetDirty(floor);
            Primitive("Seamless studio floor", PrimitiveType.Plane, stage, Vector3.zero, new Vector3(100, 1, 100), floor);
            var camera = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener)).GetComponent<Camera>();
            camera.tag = "MainCamera";
            camera.fieldOfView = 32;
            camera.nearClipPlane = 0.03f;
            camera.farClipPlane = 40;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.89f, 0.905f, 0.92f);
            camera.GetUniversalAdditionalCameraData().renderPostProcessing = true;
            camera.GetUniversalAdditionalCameraData().antialiasing = AntialiasingMode.FastApproximateAntialiasing;
            var key = new GameObject("Key - Rotate to Inspect Face SDF", typeof(Light)).GetComponent<Light>();
            key.type = LightType.Directional;
            key.color = new Color(1, 0.98f, 0.965f);
            key.intensity = 1.05f;
            key.shadows = LightShadows.Soft;
            key.shadowBias = 0.015f;
            key.shadowNormalBias = 0.08f;
            RenderSettings.sun = key;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.55f, 0.64f, 0.7f);
            RenderSettings.ambientEquatorColor = new Color(0.32f, 0.36f, 0.41f);
            RenderSettings.ambientGroundColor = new Color(0.19f, 0.17f, 0.21f);
            RenderSettings.skybox = null;
            RenderSettings.fog = false;
            CreateEnvironmentReflection();
            var profile = Asset<VolumeProfile>("Settings/CharacterPost.asset", () => ScriptableObject.CreateInstance<VolumeProfile>());
            if (!profile.TryGet<ColorAdjustments>(out var grading))
            {
                grading = profile.Add<ColorAdjustments>();
                AssetDatabase.AddObjectToAsset(grading, profile);
            }
            grading.contrast.Override(3);
            grading.saturation.Override(-3);
            grading.postExposure.Override(0);
            if (!profile.TryGet<Tonemapping>(out var tone))
            {
                tone = profile.Add<Tonemapping>();
                AssetDatabase.AddObjectToAsset(tone, profile);
            }
            tone.mode.Override(TonemappingMode.Neutral);
            EditorUtility.SetDirty(profile);
            var volume = new GameObject("Color Grading", typeof(Volume)).GetComponent<Volume>();
            volume.isGlobal = true;
            volume.sharedProfile = profile;
            var host = new GameObject("Character Study Controls");
            host.SetActive(false);
            var demo = host.AddComponent<CharacterStudy>();
            demo.pipeline = pipeline;
            demo.character = model;
            demo.viewCamera = camera;
            demo.keyLight = key;
            demo.volume = volume;
            demo.outlines = outlineRoot.gameObject;
            demo.ambientOcclusion = ao;
            host.SetActive(true);
            EditorSceneManager.SaveScene(scene, ScenePath);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Validate();
            Debug.Log("CHARACTER_GENERATED " + ScenePath);
            if (Application.isBatchMode)
            {
                EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                AssetDatabase.SaveAssets();
            }
        }

        private static void CreateTextures()
        {
            ramp = Texture("LightingRamp", 256, 8, (u, v) =>
            {
                float s = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0.32f, 0.6f, u));
                return new Color(s, s, s, 1);
            }, true);
            sdf = Texture("FaceSDF", 256, 256, (u, v) =>
            {
                float cheek = Mathf.Sin(v * Mathf.PI) * 0.09f;
                float nose = Mathf.Exp(-Mathf.Pow((v - 0.47f) * 15, 2)) * 0.09f;
                float field = Mathf.Clamp01(u + cheek - nose * Mathf.Exp(-Mathf.Pow((u - 0.5f) * 6, 2)));
                return new Color(field, field, field, 1);
            }, true);
        }

        private static Texture2D Texture(string name, int width, int height, Func<float, float, Color> sample, bool linear)
        {
            var t = new Texture2D(width, height, TextureFormat.RGBA32, false, linear);
            var pixels = new Color[width * height];
            for (int y = 0; y < height; y++) for (int x = 0; x < width; x++) pixels[y * width + x] = sample((x + 0.5f) / width, (y + 0.5f) / height);
            t.SetPixels(pixels);
            t.Apply();
            string path = Root + "/Textures/" + name + ".png";
            File.WriteAllBytes(path, t.EncodeToPNG());
            Object.DestroyImmediate(t);
            AssetDatabase.ImportAsset(path);
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.sRGBTexture = !linear;
            importer.mipmapEnabled = false;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        private static Material Material(string name, Color color, int surface, float roughness = 0.5f)
        {
            var m = Asset<Material>("Materials/" + name + ".mat", () => new Material(Shader.Find("ShaderToy/EndfieldStudy/Character")));
            m.SetColor("_BaseColor", color);
            m.SetColor("_ShadowColor", surface == 1 || surface == 4 ? new Color(0.82f, 0.71f, 0.73f) : new Color(0.52f, 0.56f, 0.66f));
            m.SetTexture("_Ramp", ramp);
            m.SetTexture("_FaceSDF", sdf);
            m.SetFloat("_Surface", surface);
            m.SetFloat("_Roughness", roughness);
            m.SetFloat("_Metallic", surface == 3 ? 0.8f : 0);
            m.SetFloat("_Specular", surface == 1 ? 0.04f : surface == 2 ? 0.45f : 0.25f);
            m.SetFloat("_Rim", surface == 1 ? 0.08f : 0.16f);
            EditorUtility.SetDirty(m);
            return m;
        }

        private static void CreateMaterials()
        {
            face = Material("Face - SDF", Color.white, 1);
            face.SetTexture("_BaseMap", Texture("FaceAlbedo", 1024, 1024, PaintFace, false));
            skin = Material("Skin - Warm ramp", new Color(0.99f, 0.89f, 0.86f), 4);
            hair = Material("Hair - Silver anisotropic", new Color(0.82f, 0.83f, 0.87f), 2);
            hairDark = Material("Hair - Teal underlayer", new Color(0.39f, 0.46f, 0.5f), 2);
            white = Material("Jacket - Porcelain", new Color(0.81f, 0.84f, 0.81f), 0, 0.7f);
            dark = Material("Fabric - Graphite", new Color(0.075f, 0.095f, 0.12f), 0, 0.8f);
            teal = Material("Accent - Jade", new Color(0.14f, 0.36f, 0.36f), 0);
            metal = Material("Hardware - Titanium", new Color(0.51f, 0.6f, 0.63f), 3, 0.22f);
            orange = Material("Accent - Vermilion", new Color(0.73f, 0.6f, 0.31f), 3, 0.3f);
            ink = Material("Lashes and seams", new Color(0.047f, 0.026f, 0.046f), 0);
            ink.SetFloat("_Specular", 0);
            eyeWhite = Material("Eye - Sclera", new Color(1, 0.94f, 0.91f), 4);
            iris = Material("Eye - Jade iris", Color.white, 0, 0.12f);
            iris.SetTexture("_BaseMap", Texture("Iris", 256, 256, (u, v) =>
            {
                float x = (u - 0.5f) * 2, y = (v - 0.5f) * 2;
                float r = Mathf.Sqrt(x * x + y * y);
                float fiber = 0.5f + 0.5f * Mathf.Sin(Mathf.Atan2(y, x) * 59 + r * 19);
                Color c = Color.Lerp(new Color(0.025f, 0.14f, 0.2f), new Color(0.2f, 0.91f, 0.72f), Mathf.Clamp01(1 - y) * 0.7f + fiber * 0.15f);
                if (r < 0.38f || r > 0.88f) c = new Color(0.02f, 0.065f, 0.09f);
                if (Vector2.Distance(new Vector2(x, y), new Vector2(-0.32f, 0.4f)) < 0.16f) c = Color.white;
                return c;
            }, false));
            iris.SetColor("_Emission", new Color(0.02f, 0.07f, 0.06f));
            outline = Asset<Material>("Materials/Outline.mat", () => new Material(Shader.Find("ShaderToy/EndfieldStudy/Outline")));
            outline.SetFloat("_Width", 0.00055f);
            outline.SetColor("_Color", new Color(0.15f, 0.13f, 0.18f));
            EditorUtility.SetDirty(outline);
        }

        private static void CreateCharacter()
        {
            CreateSculptedHead();
            Profile("Undersuit", new[] { 0.94f, 1.02f, 1.16f, 1.32f, 1.43f, 1.49f }, new[] { 0.16f, 0.18f, 0.145f, 0.195f, 0.235f, 0.07f }, new[] { 0.105f, 0.11f, 0.09f, 0.115f, 0.09f, 0.065f }, dark);
            Profile("Cropped jacket", new[] { 1.16f, 1.22f, 1.34f, 1.42f, 1.475f }, new[] { 0.17f, 0.178f, 0.22f, 0.247f, 0.08f }, new[] { 0.11f, 0.118f, 0.145f, 0.11f, 0.075f }, white);
            Box("Center zip", new Vector3(0, 1.324f, 0.145f), new Vector3(0.012f, 0.26f, 0.012f), dark);
            Box("Zip pull", new Vector3(0, 1.39f, 0.16f), new Vector3(0.018f, 0.033f, 0.008f), metal);
            Profile("Collar", new[] { 1.44f, 1.51f }, new[] { 0.084f, 0.08f }, new[] { 0.08f, 0.073f }, dark);
            Profile("Waist belt", new[] { 1.085f, 1.135f }, new[] { 0.161f, 0.158f }, new[] { 0.105f, 0.105f }, teal);
            Box("Buckle", new Vector3(0, 1.11f, 0.117f), new Vector3(0.055f, 0.047f, 0.022f), metal);
            Box("Buckle inset", new Vector3(0, 1.11f, 0.131f), new Vector3(0.029f, 0.023f, 0.004f), dark);
            Box("Chest badge", new Vector3(-0.12f, 1.355f, 0.149f), new Vector3(0.065f, 0.035f, 0.009f), teal, new Vector3(0, -10, -5));
            for (int i = 0; i < 3; i++) Box("Badge stripe", new Vector3(-0.14f + i * 0.017f, 1.355f, 0.157f), new Vector3(0.005f, 0.022f, 0.005f), white);
            for (int sign = -1; sign <= 1; sign += 2)
            {
                var shoulder = new Vector3(sign * 0.23f, 1.403f, 0);
                var elbow = new Vector3(sign * 0.285f, 1.19f, 0.015f);
                var wrist = new Vector3(sign * 0.32f, 0.982f, 0.07f);
                Tube("Continuous sleeve", new[] { shoulder, Vector3.Lerp(shoulder, elbow, 0.4f), elbow, Vector3.Lerp(elbow, wrist, 0.65f), wrist }, new[] { 0.082f, 0.083f, 0.065f, 0.053f, 0.044f }, white, 1);
                Limb("Cuff", Vector3.Lerp(elbow, wrist, 0.82f), wrist, 0.054f, 0.052f, dark);
                Limb("Sleeve band", Vector3.Lerp(shoulder, elbow, 0.3f), Vector3.Lerp(shoulder, elbow, 0.43f), 0.097f, 0.091f, sign < 0 ? orange : teal);
                Ellipsoid("Palm", wrist + new Vector3(sign * 0.013f, -0.06f, 0.005f), new Vector3(0.036f, 0.055f, 0.025f), skin);
                for (int i = 0; i < 4; i++)
                {
                    var start = wrist + new Vector3(sign * (-0.013f + i * 0.017f), -0.09f, 0.007f);
                    Limb("Finger", start, start + new Vector3(sign * 0.006f, -0.047f + Mathf.Abs(i - 1.5f) * 0.009f, 0.009f), 0.008f, 0.004f, skin);
                }
                Limb("Thumb", wrist + new Vector3(-sign * 0.028f, -0.04f, 0.01f), wrist + new Vector3(-sign * 0.045f, -0.087f, 0.025f), 0.011f, 0.006f, skin);
                Limb("Thigh", new Vector3(sign * 0.105f, 1.0f, 0), new Vector3(sign * 0.122f, 0.63f, 0.014f), 0.097f, 0.064f, dark);
                Limb("Shin", new Vector3(sign * 0.122f, 0.65f, 0.014f), new Vector3(sign * 0.135f, 0.17f, 0), 0.065f, 0.045f, dark);
                Limb("Boot shaft", new Vector3(sign * 0.135f, 0.43f, 0), new Vector3(sign * 0.135f, 0.11f, 0), 0.071f, 0.058f, white);
                Limb("Boot top", new Vector3(sign * 0.135f, 0.44f, 0), new Vector3(sign * 0.135f, 0.405f, 0), 0.075f, 0.075f, teal);
                Ellipsoid("Boot", new Vector3(sign * 0.135f, 0.09f, 0.052f), new Vector3(0.07f, 0.065f, 0.131f), dark);
                Box("Sole", new Vector3(sign * 0.135f, 0.039f, 0.05f), new Vector3(0.136f, 0.033f, 0.225f), dark);
                Box("Boot clasp", new Vector3(sign * 0.135f, 0.3f, 0.068f), new Vector3(0.07f, 0.03f, 0.015f), metal);
                CoatPanel(sign);
            }
            Box("Utility pouch", new Vector3(0.191f, 1.033f, 0.055f), new Vector3(0.092f, 0.125f, 0.065f), dark, new Vector3(0, -12, -9));
            Box("Pouch tab", new Vector3(0.195f, 1.05f, 0.094f), new Vector3(0.026f, 0.05f, 0.01f), orange);
            Box("Thigh strap", new Vector3(-0.112f, 0.84f, 0.086f), new Vector3(0.163f, 0.035f, 0.018f), teal, new Vector3(0, 0, 8));
        }

        private static void Eye(int sign)
        {
            float cx = sign * 0.097f;
            var points = new List<Vector3> { new Vector3(cx, 1.785f, 0.157f) };
            var uv = new List<Vector2> { new Vector2(0.5f, 0.5f) };
            var triangles = new List<int>();
            for (int j = 0; j <= 48; j++)
            {
                float a = j * Mathf.PI * 2 / 48;
                float x = Mathf.Cos(a) * 0.061f;
                float y = Mathf.Sin(a) * (Mathf.Sin(a) > 0 ? 0.027f : 0.021f);
                points.Add(new Vector3(cx + x, 1.785f + y + sign * x * 0.11f, 0.157f - x * x * 1.2f));
                uv.Add(new Vector2(x / 0.122f + 0.5f, y / 0.06f + 0.5f));
                if (j < 48) { triangles.Add(0); triangles.Add(j + 1); triangles.Add(j + 2); }
            }
            MeshObject("Eye white", MakeMesh(points, uv, triangles), eyeWhite, false);
            Ellipsoid("Iris", new Vector3(cx, 1.785f, 0.162f), new Vector3(0.022f, 0.027f, 0.004f), iris, false, true);
            var upper = new Vector3[17];
            var lower = new Vector3[17];
            for (int j = 0; j < 17; j++)
            {
                float a = j * Mathf.PI / 16;
                float x = Mathf.Cos(a) * 0.062f;
                upper[j] = new Vector3(cx + x, 1.785f + Mathf.Sin(a) * 0.028f + sign * x * 0.11f, 0.163f - x * x);
                lower[j] = new Vector3(cx + x, 1.785f - Mathf.Sin(a) * 0.022f + sign * x * 0.11f, 0.16f - x * x);
            }
            Stroke("Upper lashes", upper, 0.0042f, ink);
            Stroke("Lower lashes", lower, 0.0016f, ink);
            Stroke("Wing lash", new[] { new Vector3(cx + sign * 0.05f, 1.8f, 0.163f), new Vector3(cx + sign * 0.076f, 1.805f, 0.15f) }, 0.003f, ink);
        }

        private static void HairCap()
        {
            var p = new List<Vector3>(); var uv = new List<Vector2>(); var t = new List<int>();
            const int rings = 32, sides = 96;
            for (int y = 0; y <= rings; y++) for (int x = 0; x <= sides; x++)
            {
                float a = x * Mathf.PI * 2 / sides;
                float end = Mathf.Lerp(2.2f, 1.17f, Mathf.Pow(Mathf.Max(0, Mathf.Cos(a)), 4));
                float b = 0.005f + y / (float)rings * end;
                p.Add(new Vector3(Mathf.Sin(a) * Mathf.Sin(b) * 0.18f, 1.802f + Mathf.Cos(b) * 0.21f, Mathf.Cos(a) * Mathf.Sin(b) * 0.151f - 0.008f));
                uv.Add(new Vector2(x / (float)sides, y / (float)rings));
                if (y < rings && x < sides) Quad(t, y * (sides + 1) + x, sides + 1, true);
            }
            MeshObject("Hair cap", MakeMesh(p, uv, t), hair);
        }

        private static void CoatPanel(int sign)
        {
            Vector3 a = new Vector3(sign * 0.15f, 1.16f, 0.09f), b = new Vector3(sign * 0.2f, 1.15f, -0.095f);
            Vector3 c = new Vector3(sign * 0.275f, 0.76f, -0.065f), d = new Vector3(sign * 0.245f, 0.78f, 0.09f);
            var p = new List<Vector3> { a, b, c, d, a + Vector3.left * sign * 0.012f, b + Vector3.left * sign * 0.012f, c + Vector3.left * sign * 0.012f, d + Vector3.left * sign * 0.012f };
            var t = new List<int> { 0, 1, 2, 0, 2, 3, 4, 6, 5, 4, 7, 6, 0, 4, 5, 0, 5, 1, 3, 2, 6, 3, 6, 7, 0, 3, 7, 0, 7, 4, 1, 5, 6, 1, 6, 2 };
            if (sign < 0) t.Reverse();
            MeshObject("Jacket tail", MakeMesh(p, new List<Vector2> { Vector2.zero, Vector2.right, Vector2.one, Vector2.up, Vector2.zero, Vector2.right, Vector2.one, Vector2.up }, t), white);
            Stroke("Tail piping", new[] { a + Vector3.forward * 0.004f, d + Vector3.forward * 0.004f, c }, 0.006f, teal);
        }

        private static void Profile(string name, float[] y, float[] rx, float[] rz, Material material, bool isFace = false)
        {
            var p = new List<Vector3>(); var uv = new List<Vector2>(); var t = new List<int>();
            const int sides = 64;
            for (int j = 0; j < y.Length; j++) for (int i = 0; i <= sides; i++)
            {
                float a = i * Mathf.PI * 2 / sides;
                float z = Mathf.Cos(a);
                if (isFace && z > 0) z = Mathf.Pow(z, 0.3f);
                Vector3 v = new Vector3(Mathf.Sin(a) * rx[j], y[j], z * rz[j]);
                p.Add(v);
                uv.Add(isFace ? new Vector2(v.x / 0.39f + 0.5f, (v.y - 1.54f) / 0.48f) : new Vector2(i / (float)sides, j / (float)(y.Length - 1)));
                if (j < y.Length - 1 && i < sides) Quad(t, j * (sides + 1) + i, sides + 1, false);
            }
            int bottom = p.Count; p.Add(new Vector3(0, y[0], 0)); uv.Add(Vector2.zero);
            int top = p.Count; p.Add(new Vector3(0, y[y.Length - 1], 0)); uv.Add(Vector2.one);
            for (int i = 0; i < sides; i++)
            {
                t.Add(bottom); t.Add(i + 1); t.Add(i);
                t.Add(top); t.Add((y.Length - 1) * (sides + 1) + i); t.Add((y.Length - 1) * (sides + 1) + i + 1);
            }
            MeshObject(name, MakeMesh(p, uv, t), material);
        }

        private static void Ellipsoid(string name, Vector3 center, Vector3 scale, Material material, bool outlined = true, bool planarUV = false)
        {
            var p = new List<Vector3>(); var uv = new List<Vector2>(); var t = new List<int>();
            const int rings = 24, sides = 40;
            for (int y = 0; y <= rings; y++) for (int x = 0; x <= sides; x++)
            {
                float a = x * Mathf.PI * 2 / sides, b = y * Mathf.PI / rings;
                var v = new Vector3(Mathf.Sin(b) * Mathf.Sin(a), Mathf.Cos(b), Mathf.Sin(b) * Mathf.Cos(a));
                p.Add(center + Vector3.Scale(v, scale));
                uv.Add(planarUV ? new Vector2(v.x * 0.5f + 0.5f, v.y * 0.5f + 0.5f) : new Vector2(x / (float)sides, y / (float)rings));
                if (y < rings && x < sides) Quad(t, y * (sides + 1) + x, sides + 1, true);
            }
            MeshObject(name, MakeMesh(p, uv, t), material, outlined);
        }

        private static void Limb(string name, Vector3 start, Vector3 end, float r0, float r1, Material mat)
        {
            var points = new Vector3[9]; var widths = new float[9];
            for (int i = 0; i < 9; i++)
            {
                float f = i / 8f;
                points[i] = Vector3.Lerp(start, end, f);
                widths[i] = Mathf.Lerp(r0, r1, f) * (i == 0 || i == 8 ? 0.8f : 1);
            }
            Tube(name, points, widths, mat, 1);
        }

        private static void Strand(string name, Vector3 a, Vector3 b, Vector3 c, Vector3 d, float width, Material mat)
        {
            var points = new Vector3[36]; var widths = new float[36];
            for (int i = 0; i < 36; i++)
            {
                float f = i / 35f, g = 1 - f;
                points[i] = g * g * g * a + 3 * g * g * f * b + 3 * g * f * f * c + f * f * f * d;
                widths[i] = width * Mathf.Max(0.002f, (0.65f + 0.35f * Mathf.Sin(f * Mathf.PI)) * Mathf.Pow(1 - f, 0.38f));
            }
            Tube(name, points, widths, mat, 0.10f, false);
        }

        private static void Stroke(string name, Vector3[] points, float width, Material material)
        {
            var widths = new float[points.Length];
            for (int i = 0; i < widths.Length; i++) widths[i] = width;
            Tube(name, points, widths, material, 1, false);
        }

        private static void Tube(string name, Vector3[] points, float[] widths, Material mat, float depth, bool outlined = true)
        {
            const int sides = 24;
            var p = new List<Vector3>(); var uv = new List<Vector2>(); var t = new List<int>();
            for (int j = 0; j < points.Length; j++)
            {
                Vector3 dir = (points[Mathf.Min(j + 1, points.Length - 1)] - points[Mathf.Max(0, j - 1)]).normalized;
                Vector3 right = Vector3.Cross(dir, Vector3.forward).normalized;
                if (right.sqrMagnitude < 0.1f) right = Vector3.right;
                Vector3 forward = Vector3.Cross(right, dir).normalized;
                for (int i = 0; i <= sides; i++)
                {
                    float a = i * Mathf.PI * 2 / sides;
                    p.Add(points[j] + widths[j] * (Mathf.Cos(a) * right + Mathf.Sin(a) * forward * depth));
                    uv.Add(new Vector2(i / (float)sides, j / (float)(points.Length - 1)));
                    if (j < points.Length - 1 && i < sides) Quad(t, j * (sides + 1) + i, sides + 1, true);
                }
            }
            int first = p.Count; p.Add(points[0]); uv.Add(Vector2.zero);
            int last = p.Count; p.Add(points[points.Length - 1]); uv.Add(Vector2.one);
            for (int i = 0; i < sides; i++)
            {
                t.Add(first); t.Add(i); t.Add(i + 1);
                t.Add(last); t.Add((points.Length - 1) * (sides + 1) + i + 1); t.Add((points.Length - 1) * (sides + 1) + i);
            }
            MeshObject(name, MakeMesh(p, uv, t), mat, outlined);
        }

        private static void Box(string name, Vector3 position, Vector3 scale, Material mat, Vector3 euler = default)
        {
            var obj = Primitive(name, PrimitiveType.Cube, model, position, scale, mat);
            obj.transform.localRotation = Quaternion.Euler(euler);
        }

        private static GameObject Primitive(string name, PrimitiveType type, Transform parent, Vector3 position, Vector3 scale, Material mat)
        {
            var obj = GameObject.CreatePrimitive(type);
            obj.name = name;
            obj.transform.SetParent(parent, false);
            obj.transform.localPosition = position;
            obj.transform.localScale = scale;
            obj.GetComponent<MeshRenderer>().sharedMaterial = mat;
            Object.DestroyImmediate(obj.GetComponent<Collider>());
            return obj;
        }

        private static void Quad(List<int> t, int a, int row, bool reverse)
        {
            if (reverse) { t.Add(a); t.Add(a + row); t.Add(a + 1); t.Add(a + 1); t.Add(a + row); t.Add(a + row + 1); }
            else { t.Add(a); t.Add(a + 1); t.Add(a + row); t.Add(a + 1); t.Add(a + row + 1); t.Add(a + row); }
        }

        private static Mesh MakeMesh(List<Vector3> p, List<Vector2> uv, List<int> triangles)
        {
            var mesh = new Mesh();
            mesh.SetVertices(p); mesh.SetUVs(0, uv); mesh.SetTriangles(triangles, 0);
            mesh.RecalculateNormals(); mesh.RecalculateTangents(); mesh.RecalculateBounds();
            return mesh;
        }

        private static void MeshObject(string name, Mesh mesh, Material mat, bool outlined = true)
        {
            string path = Root + "/Meshes/" + (meshIndex++).ToString("D3") + ".asset";
            mesh.name = name;
            var existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (existing != null) { EditorUtility.CopySerialized(mesh, existing); Object.DestroyImmediate(mesh); mesh = existing; }
            else AssetDatabase.CreateAsset(mesh, path);
            var obj = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
            obj.transform.SetParent(model, false);
            obj.GetComponent<MeshFilter>().sharedMesh = mesh;
            obj.GetComponent<MeshRenderer>().sharedMaterial = mat;
            if (!outlined) obj.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
            if (outlined)
            {
                var edge = new GameObject(name + " outline", typeof(MeshFilter), typeof(MeshRenderer));
                edge.transform.SetParent(outlineRoot, false);
                edge.GetComponent<MeshFilter>().sharedMesh = mesh;
                edge.GetComponent<MeshRenderer>().sharedMaterial = outline;
                edge.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
            }
        }

        private static void CreateEnvironmentReflection()
        {
            var cube = Asset<Cubemap>("Textures/StudioReflection.asset", () => new Cubemap(32, TextureFormat.RGBA32, true));
            for (int faceIndex = 0; faceIndex < 6; faceIndex++)
            {
                var pixels = new Color[32 * 32];
                for (int y = 0; y < 32; y++) for (int x = 0; x < 32; x++)
                {
                    float f = faceIndex == 2 ? 1 : faceIndex == 3 ? 0 : y / 31f;
                    pixels[y * 32 + x] = Color.Lerp(new Color(0.14f, 0.17f, 0.22f), new Color(0.7f, 0.79f, 0.84f), f);
                }
                cube.SetPixels(pixels, (CubemapFace)faceIndex);
            }
            cube.Apply(true);
            EditorUtility.SetDirty(cube);
            RenderSettings.defaultReflectionMode = DefaultReflectionMode.Custom;
            RenderSettings.customReflectionTexture = cube;
        }

        private static T Asset<T>(string relative, Func<T> create) where T : Object
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(Root + "/" + relative);
            if (asset != null) return asset;
            asset = create();
            AssetDatabase.CreateAsset(asset, Root + "/" + relative);
            return asset;
        }

        [MenuItem("ShaderToy Cases/Endfield Character/Open Demo")]
        public static void Open() { EditorSceneManager.OpenScene(ScenePath); }

        public static void OpenAndValidate()
        {
            var original = QualitySettings.renderPipeline;
            Open();
            Validate();
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            if (QualitySettings.renderPipeline != original) throw new Exception("Scene changed the editor pipeline");
            Debug.Log("CHARACTER_PIPELINE_RESTORE_OK");
        }

        public static void Validate()
        {
            var demo = Object.FindObjectOfType<CharacterStudy>();
            if (demo == null || demo.pipeline == null || demo.viewCamera == null) throw new Exception("Missing demo setup");
            int vertices = 0;
            foreach (var mesh in demo.character.GetComponentsInChildren<MeshFilter>())
            {
                if (mesh.sharedMesh == null) throw new Exception("Missing mesh: " + mesh.name);
                foreach (var point in mesh.sharedMesh.vertices)
                    if (float.IsNaN(point.x) || float.IsNaN(point.y) || float.IsNaN(point.z)) throw new Exception("Invalid mesh coordinates");
                vertices += mesh.sharedMesh.vertexCount;
            }
            foreach (string shaderName in new[] { "ShaderToy/EndfieldStudy/Character", "ShaderToy/EndfieldStudy/Outline" })
            {
                var shader = Shader.Find(shaderName);
                if (shader == null || ShaderUtil.ShaderHasError(shader)) throw new Exception("Shader failed: " + shaderName);
            }
            Debug.Log("CHARACTER_VALIDATION_OK vertices=" + vertices);
        }

        [MenuItem("ShaderToy Cases/Endfield Character/Build Windows Player")]
        public static void BuildPlayer()
        {
            Open();
            Validate();
            var demo = Object.FindObjectOfType<CharacterStudy>();
            var oldPipeline = GraphicsSettings.defaultRenderPipeline;
            try
            {
                // Build-time pipeline assignment keeps the correct URP shader variants.
                GraphicsSettings.defaultRenderPipeline = demo.pipeline;
                string output = Path.GetFullPath("Builds/EndfieldCharacter/AsterCharacterStudy.exe");
                var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
                {
                    scenes = new[] { ScenePath }, locationPathName = output,
                    target = BuildTarget.StandaloneWindows64, options = BuildOptions.None
                });
                if (report.summary.result != BuildResult.Succeeded) throw new Exception("Player build failed: " + report.summary.result);
                Debug.Log("CHARACTER_BUILD_OK " + output);
            }
            finally
            {
                GraphicsSettings.defaultRenderPipeline = oldPipeline;
                if (Application.isBatchMode) EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                AssetDatabase.SaveAssets();
            }
        }

        public static void GenerateAndBuild() { Generate(); BuildPlayer(); }
    }
}
