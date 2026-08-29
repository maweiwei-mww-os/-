# Soft-Body Metaball Slime Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Build a directly runnable Unity URP case that combines a CPU PBD soft-body simulation with a GPU metaball raymarch shader to reproduce the approved translucent cyan slime.

**Architecture:** A pure C# simulation owns particles, constraints, collisions, impulses, and drag state. A single camera component advances the simulation and sends fixed-size particle and scene data to a full-screen URP shader, which raymarches the slime, eyes, floor, and analytic obstacles in one coherent coordinate system.

**Tech Stack:** Unity 2022.3.60f1c1, C# 9, URP 14.0.12, HLSL ShaderLab, Unity Test Framework, NUnit.

**Spec:** `docs/superpowers/specs/2026-08-28-soft-body-metaball-slime-design.md`

## Global Constraints

- Target Windows PC in Unity `2022.3.60f1c1`, URP 14, at 1920x1080.
- Add runtime assets only under `Assets/ShaderToyCases/2026-08-28_SoftBodyMetaballSlime/`.
- Do not change existing ShaderToy cases or project-level render settings.
- Do not include the existing unrelated `Packages/manifest.json` and `Packages/packages-lock.json` edits in feature commits.
- Keep the simulation deterministic and fixed at `32` particles so the shader can use a fixed uniform array.
- Prefer `Material.SetVectorArray` over ComputeBuffer for this case.
- Every behavior-bearing C# change follows red-green-refactor.

---

## File Map

- `Scripts/SoftBodyMetaballSlime.Runtime.asmdef`: isolates the case runtime code for EditMode tests.
- `Scripts/SoftSlimeSimulation.cs`: pure simulation state, constraints, collisions, drag, recovery, and query API.
- `Scripts/SoftBodyMetaballSlimeDemo.cs`: Unity camera adapter, fixed-step loop, automatic impulses, mouse input, and material upload.
- `Shaders/SoftBodyMetaballSlime.shader`: full-screen virtual camera, analytic environment, metaball raymarch, lighting, translucency, and eyes.
- `Editor/SoftBodyMetaballSlimeSceneBuilder.cs`: deterministic material and demo-scene generation.
- `Tests/Editor/SoftBodyMetaballSlime.Tests.asmdef`: EditMode test assembly.
- `Tests/Editor/SoftSlimeSimulationTests.cs`: simulation behavior tests.
- `Tests/Editor/SoftBodyMetaballShaderTests.cs`: shader/property/material/scene reference tests.
- `Materials/SoftBodyMetaballSlime.mat`: ready-to-run defaults.
- `Scenes/SoftBodyMetaballSlime_Demo.unity`: camera and configured demo component.
- `Preview/SoftBodyMetaballSlime_Preview.png`: actual Game View capture, not the concept mockup.
- `README.md` and `TECHNICAL_NOTES.md`: usage, reference, implementation notes, parameters, and limitations.

---

### Task 1: Simulation Assembly, Integration, and Ground Collision

**Files:**
- Create: `Assets/ShaderToyCases/2026-08-28_SoftBodyMetaballSlime/Scripts/SoftBodyMetaballSlime.Runtime.asmdef`
- Create: `Assets/ShaderToyCases/2026-08-28_SoftBodyMetaballSlime/Scripts/SoftSlimeSimulation.cs`
- Create: `Assets/ShaderToyCases/2026-08-28_SoftBodyMetaballSlime/Tests/Editor/SoftBodyMetaballSlime.Tests.asmdef`
- Create: `Assets/ShaderToyCases/2026-08-28_SoftBodyMetaballSlime/Tests/Editor/SoftSlimeSimulationTests.cs`

**Interfaces:**
- Produces: `SoftSlimeSimulation(Vector3 origin, SoftSlimeSettings settings)`.
- Produces: `IReadOnlyList<Vector3> Positions`, `Vector3 Center`, `Vector3 AverageVelocity`, `float MeanRadius`, `bool IsFinite`.
- Produces: `void Step(float deltaTime, float groundHeight, IReadOnlyList<SlimeSphereObstacle> spheres, IReadOnlyList<SlimeBoxObstacle> boxes)`.
- Produces: `void AddImpulse(Vector3 impulse)`.
- Produces: `SoftSlimeSettings.CreateDefault()`.

- [ ] **Step 1: Add test assemblies and write failing integration tests**

Create the runtime asmdef:

```json
{
  "name": "SoftBodyMetaballSlime.Runtime",
  "rootNamespace": "ShaderToyCases.SoftBodyMetaballSlime",
  "references": [],
  "includePlatforms": [],
  "excludePlatforms": [],
  "allowUnsafeCode": false,
  "overrideReferences": false,
  "precompiledReferences": [],
  "autoReferenced": true,
  "defineConstraints": [],
  "versionDefines": [],
  "noEngineReferences": false
}
```

Create the test asmdef referencing `SoftBodyMetaballSlime.Runtime`, with `optionalUnityReferences: ["TestAssemblies"]` and `includePlatforms: ["Editor"]`.

Start `SoftSlimeSimulationTests.cs` with these behaviors:

```csharp
[Test]
public void AddImpulse_MovesCenterInImpulseDirection()
{
    var simulation = CreateSimulation(new Vector3(0f, 2f, 0f));
    float initialX = simulation.Center.x;

    simulation.AddImpulse(new Vector3(3f, 0f, 0f));
    Step(simulation, 20);

    Assert.That(simulation.Center.x, Is.GreaterThan(initialX + 0.05f));
}

[Test]
public void GravityAndGround_NeverLeaveParticlesBelowGround()
{
    var simulation = CreateSimulation(new Vector3(0f, 2.5f, 0f));
    Step(simulation, 360);

    float minimumY = simulation.Positions.Min(position => position.y);
    Assert.That(minimumY, Is.GreaterThanOrEqualTo(-0.0001f));
}
```

The helper `Step` advances `1f / 120f` with empty obstacle arrays.

- [ ] **Step 2: Run EditMode tests and verify RED**

Run:

```powershell
& 'D:\unityeditor2\2022.3.60f1c1\Editor\Unity.exe' -batchmode -projectPath 'D:\unityshader\Unity_Shaders_Book-master' -runTests -testPlatform EditMode -testFilter 'ShaderToyCases.SoftBodyMetaballSlime.Tests.SoftSlimeSimulationTests' -testResults 'Temp\SoftSlime-Task1.xml' -logFile 'Temp\SoftSlime-Task1.log' -quit
```

Expected: FAIL because `SoftSlimeSimulation` and related types do not exist.

- [ ] **Step 3: Implement the minimal particle integrator and ground projection**

Use namespace `ShaderToyCases.SoftBodyMetaballSlime`. Define:

```csharp
[Serializable]
public sealed class SoftSlimeSettings
{
    public int particleCount = 32;
    public float bodyRadius = 0.9f;
    public float particleRadius = 0.16f;
    public float gravity = 9.81f;
    public float damping = 0.995f;
    public int solverIterations = 6;

    public static SoftSlimeSettings CreateDefault() => new SoftSlimeSettings();
}

public readonly struct SlimeSphereObstacle
{
    public SlimeSphereObstacle(Vector3 center, float radius) { Center = center; Radius = radius; }
    public Vector3 Center { get; }
    public float Radius { get; }
}

public readonly struct SlimeBoxObstacle
{
    public SlimeBoxObstacle(Vector3 center, Vector3 halfExtents) { Center = center; HalfExtents = halfExtents; }
    public Vector3 Center { get; }
    public Vector3 HalfExtents { get; }
}
```

Initialize exactly 32 deterministic positions from concentric Fibonacci shells. Integrate velocity, project `position.y >= groundHeight + particleRadius`, apply friction to horizontal velocity on contact, and recompute center/average velocity after each step.

- [ ] **Step 4: Run tests and verify GREEN**

Run the Task 1 command again. Expected: both tests PASS and the Unity process exits `0`.

- [ ] **Step 5: Commit Task 1**

```powershell
git add -- 'Assets/ShaderToyCases/2026-08-28_SoftBodyMetaballSlime/Scripts' 'Assets/ShaderToyCases/2026-08-28_SoftBodyMetaballSlime/Tests'
git commit -m 'feat: add deterministic slime particle simulation'
```

---

### Task 2: Elastic Constraints, Obstacles, Drag, and Recovery

**Files:**
- Modify: `Assets/ShaderToyCases/2026-08-28_SoftBodyMetaballSlime/Scripts/SoftSlimeSimulation.cs`
- Modify: `Assets/ShaderToyCases/2026-08-28_SoftBodyMetaballSlime/Tests/Editor/SoftSlimeSimulationTests.cs`

**Interfaces:**
- Consumes: Task 1 simulation and obstacle types.
- Produces: `void BeginDrag(Vector3 worldPoint)`, `void UpdateDrag(Vector3 worldPoint)`, `void EndDrag()`, `bool IsDragging`.
- Produces: stable neighbor constraints, shape recovery, sphere collision, and box collision.

- [ ] **Step 1: Add failing elasticity and collision tests**

Add:

```csharp
[Test]
public void DraggedParticle_ReturnsTowardRestShapeAfterRelease()
{
    var simulation = CreateSimulation(new Vector3(0f, 1.2f, 0f));
    float restRadius = simulation.MeanRadius;
    Vector3 grab = simulation.Center + Vector3.right * restRadius;

    simulation.BeginDrag(grab);
    simulation.UpdateDrag(grab + Vector3.right * 1.2f);
    Step(simulation, 24);
    float stretchedRadius = simulation.MeanRadius;
    simulation.EndDrag();
    Step(simulation, 360);

    Assert.That(stretchedRadius, Is.GreaterThan(restRadius * 1.08f));
    Assert.That(Mathf.Abs(simulation.MeanRadius - restRadius), Is.LessThan(stretchedRadius - restRadius));
    Assert.That(simulation.IsDragging, Is.False);
}

[Test]
public void RepeatedObstacleCollisions_KeepAllParticlesFinite()
{
    var simulation = CreateSimulation(new Vector3(-2f, 2f, 0f));
    var spheres = new[] { new SlimeSphereObstacle(new Vector3(0f, 0.65f, 0f), 0.65f) };
    var boxes = new[] { new SlimeBoxObstacle(new Vector3(2f, 0.5f, 0f), new Vector3(0.5f)) };
    simulation.AddImpulse(new Vector3(6f, 2f, 0f));

    Step(simulation, 720, spheres, boxes);

    Assert.That(simulation.IsFinite, Is.True);
}
```

- [ ] **Step 2: Run tests and verify RED**

Expected: drag members are missing and the recovery/collision assertions fail.

- [ ] **Step 3: Implement constraints and interaction**

At initialization, build rest-length edges to each particle's four nearest neighbors. In every solver iteration:

1. Satisfy neighbor distance constraints with compliance derived from `distanceStiffness`.
2. Pull each particle's radial distance toward `bodyRadius` using `shapeStiffness`.
3. Preserve mean radius with a global pressure correction.
4. Project against ground, spheres, and boxes.
5. If dragging, pin the nearest selected particle toward the current drag target using `dragStiffness`.

Add non-finite recovery by keeping a copy of the most recent valid positions and resetting velocities when any component becomes NaN or Infinity.

- [ ] **Step 4: Run the entire simulation fixture and verify GREEN**

Run the Task 1 Unity command. Expected: all simulation tests PASS.

- [ ] **Step 5: Commit Task 2**

```powershell
git add -- 'Assets/ShaderToyCases/2026-08-28_SoftBodyMetaballSlime/Scripts/SoftSlimeSimulation.cs' 'Assets/ShaderToyCases/2026-08-28_SoftBodyMetaballSlime/Tests/Editor/SoftSlimeSimulationTests.cs'
git commit -m 'feat: add elastic constraints and slime collisions'
```

---

### Task 3: Full-Screen Metaball Shader and Shader Contract Tests

**Files:**
- Create: `Assets/ShaderToyCases/2026-08-28_SoftBodyMetaballSlime/Shaders/SoftBodyMetaballSlime.shader`
- Create: `Assets/ShaderToyCases/2026-08-28_SoftBodyMetaballSlime/Tests/Editor/SoftBodyMetaballShaderTests.cs`

**Interfaces:**
- Consumes: a fixed `_ParticlePositions[32]` vector array and `_ParticleCount`.
- Consumes: `_SlimeCenter`, `_SlimeForward`, `_SlimeRight`, `_CameraWorldPosition`, `_CameraForward`, `_CameraRight`, `_CameraUp`, `_TanHalfFov`, `_Aspect`.
- Consumes: `_SphereObstacle0` and `_BoxObstacle0` analytic scene values.
- Produces: Shader name `ShaderToy/2026-08-28/SoftBodyMetaballSlime`.

- [ ] **Step 1: Write failing shader contract tests**

Use `UnityEditor.ShaderUtil` to assert:

```csharp
[Test]
public void Shader_ExposesRequiredMaterialProperties()
{
    Shader shader = Shader.Find("ShaderToy/2026-08-28/SoftBodyMetaballSlime");
    Assert.That(shader, Is.Not.Null);
    Assert.That(shader.isSupported, Is.True);

    string[] names = Enumerable.Range(0, ShaderUtil.GetPropertyCount(shader))
        .Select(index => ShaderUtil.GetPropertyName(shader, index))
        .ToArray();

    CollectionAssert.IsSupersetOf(names, new[]
    {
        "_BodyColor", "_Absorption", "_MetaballRadius", "_DensityThreshold",
        "_FresnelPower", "_EyeColor", "_EyeGlow", "_RaySteps"
    });
}
```

- [ ] **Step 2: Run shader tests and verify RED**

Run EditMode tests filtered to `SoftBodyMetaballShaderTests`. Expected: FAIL because `Shader.Find` returns null.

- [ ] **Step 3: Implement the URP shader**

Create an unlit `UniversalForward` pass with `Cull Off`, `ZWrite Off`, and `ZTest Always`. Use these fixed limits:

```hlsl
#define PARTICLE_COUNT 32
#define MAX_RAY_STEPS 64
float4 _ParticlePositions[PARTICLE_COUNT];
```

Implement:

- `BuildCameraRay(float2 uv)` from the virtual camera uniforms.
- `MapEnvironment(float3 p)` for tiled floor, one sphere, and one rounded box.
- `MetaballDensity(float3 p)` using compact-support kernels so distant particles contribute zero.
- `MapSlime(float3 p)` as `_DensityThreshold - density` with a conservative step scale.
- `EstimateSlimeNormal(float3 p)` from central density differences.
- bounded raymarch using a center/radius sphere intersection before density sampling.
- a second short march through the interior to approximate thickness.
- cyan absorption, refracted environment lookup, Fresnel rim, key-light specular, and contact shadow.
- front-facing local eye masks from `_SlimeForward`, `_SlimeRight`, and world up; render two warm-yellow ellipses with controlled bloom.

Return a complete scene color from the fragment shader so the case does not require a renderer feature or project setting change.

- [ ] **Step 4: Run shader tests and inspect the import log**

Expected: shader contract test PASS and no `Shader error` line in `Temp/SoftSlime-Task3.log`.

- [ ] **Step 5: Commit Task 3**

```powershell
git add -- 'Assets/ShaderToyCases/2026-08-28_SoftBodyMetaballSlime/Shaders' 'Assets/ShaderToyCases/2026-08-28_SoftBodyMetaballSlime/Tests/Editor/SoftBodyMetaballShaderTests.cs'
git commit -m 'feat: render soft slime as raymarched metaballs'
```

---

### Task 4: Demo Component, Material, and Deterministic Scene Builder

**Files:**
- Create: `Assets/ShaderToyCases/2026-08-28_SoftBodyMetaballSlime/Scripts/SoftBodyMetaballSlimeDemo.cs`
- Create: `Assets/ShaderToyCases/2026-08-28_SoftBodyMetaballSlime/Editor/SoftBodyMetaballSlimeSceneBuilder.cs`
- Modify: `Assets/ShaderToyCases/2026-08-28_SoftBodyMetaballSlime/Tests/Editor/SoftBodyMetaballShaderTests.cs`
- Generate: `Assets/ShaderToyCases/2026-08-28_SoftBodyMetaballSlime/Materials/SoftBodyMetaballSlime.mat`
- Generate: `Assets/ShaderToyCases/2026-08-28_SoftBodyMetaballSlime/Scenes/SoftBodyMetaballSlime_Demo.unity`

**Interfaces:**
- Consumes: Task 2 simulation and Task 3 shader uniform contract.
- Produces: `[ExecuteAlways] SoftBodyMetaballSlimeDemo : MonoBehaviour` on the demo camera.
- Produces: menu/CLI method `SoftBodyMetaballSlimeSceneBuilder.Build()`.

- [ ] **Step 1: Add failing material and scene reference tests**

Assert that:

```csharp
const string ScenePath = "Assets/ShaderToyCases/2026-08-28_SoftBodyMetaballSlime/Scenes/SoftBodyMetaballSlime_Demo.unity";
const string MaterialPath = "Assets/ShaderToyCases/2026-08-28_SoftBodyMetaballSlime/Materials/SoftBodyMetaballSlime.mat";

[Test]
public void DemoScene_HasConfiguredCameraAndMaterial()
{
    Material material = AssetDatabase.LoadAssetAtPath<Material>(MaterialPath);
    Assert.That(material, Is.Not.Null);
    Assert.That(material.shader.name, Is.EqualTo("ShaderToy/2026-08-28/SoftBodyMetaballSlime"));

    Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
    var demo = scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<SoftBodyMetaballSlimeDemo>()).Single();
    Assert.That(demo.DisplayMaterial, Is.SameAs(material));
    Assert.That(demo.GetComponent<Camera>(), Is.Not.Null);
}
```

- [ ] **Step 2: Run scene tests and verify RED**

Expected: material/scene are missing.

- [ ] **Step 3: Implement the camera adapter**

The component must:

- require a `Camera` and expose a read-only `DisplayMaterial` property.
- maintain a `1/120` second accumulator with at most eight substeps per frame.
- apply an automatic impulse every `3.5` seconds when auto demo is enabled.
- derive stable horizontal facing from `AverageVelocity`.
- compute virtual perspective rays for mouse interaction even though the display camera renders an orthographic full-screen quad.
- create/reuse one child quad named `Soft Body Metaball Slime Fullscreen Quad`.
- end drag on mouse-up or focus loss.
- upload exactly 32 positions and every property listed in Task 3.
- log a missing-material error only once and otherwise avoid per-frame allocations.

- [ ] **Step 4: Implement and run the scene builder**

`Build()` creates required directories, creates/updates the material with the approved cyan/yellow defaults, creates a camera at `(0, 2.25, -6.5)` looking toward `(0, 0.9, 0)`, attaches/configures the demo, saves the scene, and calls `AssetDatabase.SaveAssets()`.

Run:

```powershell
& 'D:\unityeditor2\2022.3.60f1c1\Editor\Unity.exe' -batchmode -projectPath 'D:\unityshader\Unity_Shaders_Book-master' -executeMethod 'ShaderToyCases.SoftBodyMetaballSlime.Editor.SoftBodyMetaballSlimeSceneBuilder.Build' -logFile 'Temp\SoftSlime-BuildScene.log' -quit
```

Expected: material and scene are generated without exceptions.

- [ ] **Step 5: Run scene tests and verify GREEN**

Run all EditMode tests for `ShaderToyCases.SoftBodyMetaballSlime.Tests`. Expected: PASS.

- [ ] **Step 6: Commit Task 4**

```powershell
git add -- 'Assets/ShaderToyCases/2026-08-28_SoftBodyMetaballSlime/Scripts/SoftBodyMetaballSlimeDemo.cs' 'Assets/ShaderToyCases/2026-08-28_SoftBodyMetaballSlime/Editor' 'Assets/ShaderToyCases/2026-08-28_SoftBodyMetaballSlime/Materials' 'Assets/ShaderToyCases/2026-08-28_SoftBodyMetaballSlime/Scenes' 'Assets/ShaderToyCases/2026-08-28_SoftBodyMetaballSlime/Tests'
git commit -m 'feat: add runnable slime demo scene'
```

---

### Task 5: Runtime Behavior, Visual Tuning, and Preview Capture

**Files:**
- Modify: `Assets/ShaderToyCases/2026-08-28_SoftBodyMetaballSlime/Scripts/SoftBodyMetaballSlimeDemo.cs`
- Modify: `Assets/ShaderToyCases/2026-08-28_SoftBodyMetaballSlime/Shaders/SoftBodyMetaballSlime.shader`
- Modify: `Assets/ShaderToyCases/2026-08-28_SoftBodyMetaballSlime/Materials/SoftBodyMetaballSlime.mat`
- Create: `Assets/ShaderToyCases/2026-08-28_SoftBodyMetaballSlime/Tests/Editor/SoftBodyMetaballRuntimeTests.cs`
- Create: `Assets/ShaderToyCases/2026-08-28_SoftBodyMetaballSlime/Preview/SoftBodyMetaballSlime_Preview.png`

**Interfaces:**
- Consumes: complete demo from Task 4.
- Produces: automatic bounce, mouse drag, click impulse, readable eyes, and actual preview image.

- [ ] **Step 1: Add failing runtime-state tests**

Add tests that instantiate the component, call its explicit testable methods `InitializeSimulation()`, `AdvanceSimulation(float deltaTime)`, `ApplyWorldImpulse(Vector3 impulse)`, and assert:

```csharp
[Test]
public void AdvanceSimulation_AutomaticDemoChangesCenterHeight()
{
    SoftBodyMetaballSlimeDemo demo = CreateDemo();
    demo.InitializeSimulation();
    float initialY = demo.SimulationCenter.y;

    for (int i = 0; i < 600; i++) demo.AdvanceSimulation(1f / 120f);

    Assert.That(Mathf.Abs(demo.SimulationCenter.y - initialY), Is.GreaterThan(0.05f));
}
```

Also assert that every uploaded particle vector is finite after 20 seconds of simulated time.

- [ ] **Step 2: Run runtime tests and verify RED**

Expected: missing explicit methods/properties or failed automatic motion assertion.

- [ ] **Step 3: Expose narrow runtime hooks and tune behavior**

Keep these methods as normal runtime API used by `Update`, not test-only branches. Tune only approved properties:

- body radius and constraints for a squat resting silhouette.
- jump impulse and damping for visible squash/stretch without instability.
- metaball radius/threshold for one connected smooth body.
- absorption/Fresnel/specular for the approved cyan glass-gel appearance.
- eye scale/offset/glow so both eyes remain readable during deformation.
- ray steps between 40 and 64; lower only if measured frame rate needs it.

- [ ] **Step 4: Run runtime tests and verify GREEN**

Expected: all case EditMode tests PASS with no log errors.

- [ ] **Step 5: Open the demo in Unity, inspect motion, and capture the actual preview**

Open `Scenes/SoftBodyMetaballSlime_Demo.unity`, enter Play Mode, and inspect at least:

- standing/recovery state.
- landing compression state.
- side-impact stretch state.
- mouse drag and release.

Capture a clean 16:9 Game View frame to `Preview/SoftBodyMetaballSlime_Preview.png`. The image must show the runtime output only, with no Unity editor chrome, debug wireframe, subtitles, or concept-art substitution.

- [ ] **Step 6: Commit Task 5**

```powershell
git add -- 'Assets/ShaderToyCases/2026-08-28_SoftBodyMetaballSlime/Scripts' 'Assets/ShaderToyCases/2026-08-28_SoftBodyMetaballSlime/Shaders' 'Assets/ShaderToyCases/2026-08-28_SoftBodyMetaballSlime/Materials' 'Assets/ShaderToyCases/2026-08-28_SoftBodyMetaballSlime/Tests' 'Assets/ShaderToyCases/2026-08-28_SoftBodyMetaballSlime/Preview'
git commit -m 'feat: polish soft body slime interaction and visuals'
```

---

### Task 6: Documentation and Final Verification

**Files:**
- Create: `Assets/ShaderToyCases/2026-08-28_SoftBodyMetaballSlime/README.md`
- Create: `Assets/ShaderToyCases/2026-08-28_SoftBodyMetaballSlime/TECHNICAL_NOTES.md`
- Modify: `Assets/ShaderToyCases/README.md`

**Interfaces:**
- Consumes: final scene, material, scripts, shader, tests, and preview.
- Produces: discoverable usage and learning documentation.

- [ ] **Step 1: Write README and technical notes**

README must include the B 站 reference URL, `参考重现` label, scene path, controls, Unity version, preview image, and direct-run steps.

Technical notes must explain PBD integration, neighbor constraints, global radius preservation, obstacle projection, metaball density, bounded raymarch, thickness approximation, Fresnel/refraction, eye anchoring, performance limits, and the explicit non-goal of runtime splitting.

Append one dated entry to `Assets/ShaderToyCases/README.md` pointing to the new case. Do not reformat existing content.

- [ ] **Step 2: Run complete automated verification**

Run:

```powershell
& 'D:\unityeditor2\2022.3.60f1c1\Editor\Unity.exe' -batchmode -projectPath 'D:\unityshader\Unity_Shaders_Book-master' -runTests -testPlatform EditMode -testFilter 'ShaderToyCases.SoftBodyMetaballSlime.Tests' -testResults 'Temp\SoftSlime-Final.xml' -logFile 'Temp\SoftSlime-Final.log' -quit
```

Verify XML reports zero failed tests and the log contains no C# or Shader compilation errors.

- [ ] **Step 3: Verify assets and scope**

Run:

```powershell
git diff --check HEAD~5..HEAD
git status --short
rg -n 'm_Script:|m_Shader:' 'Assets/ShaderToyCases/2026-08-28_SoftBodyMetaballSlime/Scenes/SoftBodyMetaballSlime_Demo.unity' 'Assets/ShaderToyCases/2026-08-28_SoftBodyMetaballSlime/Materials/SoftBodyMetaballSlime.mat'
```

Confirm every referenced GUID resolves to a `.meta` file, the preview is nonblank, and unrelated `Packages` edits remain uncommitted.

- [ ] **Step 4: Perform final runtime acceptance**

Open the demo scene and verify automatic bounce, ground/obstacle collision, squash/stretch recovery, mouse drag, click impulse, visible eyes, and acceptable 1920x1080 responsiveness. Record actual measured frame rate rather than assuming 60 FPS.

- [ ] **Step 5: Commit documentation**

```powershell
git add -- 'Assets/ShaderToyCases/2026-08-28_SoftBodyMetaballSlime/README.md' 'Assets/ShaderToyCases/2026-08-28_SoftBodyMetaballSlime/TECHNICAL_NOTES.md' 'Assets/ShaderToyCases/README.md'
git commit -m 'docs: document soft body metaball slime case'
```

