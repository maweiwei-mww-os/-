# Soft-Body Metaball Slime Design

## 目标

在 `Assets/ShaderToyCases/2026-08-28_SoftBodyMetaballSlime/` 中新增一个可直接运行的 Unity URP 案例，参考 B 站视频《【技术美术】史莱姆原理（unity）》最终展示效果：半透明青色软体史莱姆、黄色发光眼睛、落地压扁、拉伸回弹和障碍物碰撞。

案例使用 CPU PBD 粒子模拟驱动 GPU Metaball Raymarch。打开演示场景并进入 Play Mode 后自动演示，同时支持鼠标拖拽和点击冲击。

目标运行环境：Windows PC、Unity `2022.3.60f1c1`、URP 14、1920x1080。

## 范围

包含：

- 单个 3D 软体史莱姆。
- 重力、地面、球形障碍和方块障碍碰撞。
- 自动弹跳演示。
- 鼠标拖拽史莱姆和点击施加冲击力。
- 青色半透明、吸收、折射近似、Fresnel 边缘光和镜面高光。
- 两只随史莱姆整体朝向移动的黄色发光椭圆眼睛。
- 简化的灰蓝色测试场景，由同一全屏 Shader 绘制。
- 可直接运行的场景、材质、预览图、README 和技术说明。

不包含：

- 复刻视频中的房间、树、苹果、滚轮和墙面装饰。
- 联机、角色控制器、音效或 UI 系统。
- 运行时分裂成两个独立史莱姆。
- 修改现有 ShaderToy 案例或项目级渲染配置。

## 技术方案

### 1. 软体模拟

`SoftSlimeSimulation` 是不依赖 `MonoBehaviour` 的纯 C# 模拟核心，保存粒子位置、上一帧位置、速度等状态。默认使用约 32 个粒子构成一个体积簇。

模拟采用固定时间步和多个约束迭代：

1. Verlet/PBD 积分重力和外部冲量。
2. 邻接距离约束保持局部弹性。
3. 径向和体积约束保持整体尺寸，允许短时压扁和拉伸。
4. 地面、球体和轴对齐方块约束解决穿透。
5. 速度阻尼和接触摩擦抑制数值发散。

模拟以 `1/120` 秒子步推进，渲染帧较慢时限制最大追帧次数，避免一次性迭代过多导致卡顿。参数默认值优先保证稳定和明显的软体感，不追求材料物理单位精确。

### 2. 演示控制

`SoftBodyMetaballSlimeDemo` 负责 Unity 生命周期和输入适配：

- 初始化模拟粒子和材质参数。
- 在 `Update` 中累积时间并推进固定子步。
- 定时施加向上和侧向冲量，形成自动演示循环。
- 将鼠标射线投影到史莱姆附近的交互平面；按住左键拖拽，短点击施加冲击。
- 每帧把粒子位置、史莱姆中心、朝向、障碍物和相机参数传给材质。

粒子数量固定且较小，使用 `Material.SetVectorArray` 传输，避免为单案例引入 ComputeBuffer 生命周期和平台兼容复杂度。

### 3. Metaball 渲染

`SoftBodyMetaballSlime.shader` 是 URP 全屏 Unlit Pass。它从相机生成世界空间射线，并执行以下步骤：

1. 先与史莱姆包围球求交，未命中的像素直接跳过粒子密度采样。
2. 在包围范围内 Raymarch 粒子密度场，使用平滑阈值重建 Metaball 表面。
3. 用密度场梯度计算法线。
4. 根据光线在物体内的近似厚度计算青色吸收和透射。
5. 叠加 Fresnel 边缘光、主光镜面、环境反射近似和接触阴影。
6. 在史莱姆局部正面计算两只椭圆眼睛，并叠加黄色发光。
7. 使用解析 SDF 绘制地面、球体和方块障碍，使可见场景与模拟碰撞参数一致。

Raymarch 默认不超过 64 步，并使用最大距离、包围体和表面阈值提前退出。材质暴露软硬度、弹性、主体颜色、吸收、Fresnel、眼睛颜色和动画强度等少量关键参数。

### 4. 眼睛朝向

史莱姆整体朝向由水平速度决定；速度接近零时保持上一帧朝向。眼睛位置定义在以史莱姆中心为原点的局部前向平面上，并依据当前平均横向/纵向尺寸做轻微缩放，使压扁时眼睛随身体移动但保持可读性。

## 数据流

```text
鼠标输入 / 自动冲量
        |
        v
SoftBodyMetaballSlimeDemo
        |
        v
SoftSlimeSimulation -- 固定步长推进、约束、碰撞
        |
        v
粒子位置 + 中心/朝向 + 障碍参数
        |
        v
SoftBodyMetaballSlime.shader -- Raymarch、材质、场景
        |
        v
Game View
```

## 失败处理

- 材质或 Shader 缺失时，组件只记录一次明确错误并停止提交渲染数据。
- 粒子位置出现非有限数时，模拟恢复到最近一次有效初始状态。
- 窗口失焦或鼠标离开有效交互区域时结束拖拽，避免粒子持续被锁定。
- 低帧率时限制模拟追帧次数；允许轻微慢动作，不允许约束爆炸。

## 文件结构

```text
Assets/ShaderToyCases/2026-08-28_SoftBodyMetaballSlime/
  README.md
  TECHNICAL_NOTES.md
  Shaders/SoftBodyMetaballSlime.shader
  Materials/SoftBodyMetaballSlime.mat
  Scripts/SoftSlimeSimulation.cs
  Scripts/SoftBodyMetaballSlimeDemo.cs
  Scenes/SoftBodyMetaballSlime_Demo.unity
  Tests/Editor/SoftSlimeSimulationTests.cs
  Preview/SoftBodyMetaballSlime_Preview.png
```

Unity `.meta` 文件随上述资源一并提交。目录外不新增运行时代码。

## 测试与验证

### EditMode 自动测试

- 静止模拟在重力下不会穿过地面。
- 施加冲量后质心向预期方向移动。
- 压缩粒子簇后，在限定时间内恢复到目标平均半径附近。
- 多次障碍碰撞后所有粒子位置仍为有限值。
- 拖拽约束释放后不再锁定目标粒子。

测试先失败，再实现最小代码使其通过。

### Unity 验证

- Unity BatchMode 导入项目并确认无 C# 与 Shader 编译错误。
- 运行 EditMode 测试并要求零失败。
- 打开 Demo Scene 进入 Play Mode，验证自动弹跳、碰撞、拖拽和点击冲击。
- 在 1920x1080 下采集站立、落地压扁和受冲击拉伸三个实际截图。
- 检查截图非空、眼睛可见、主体完整、无明显穿透或画面重叠。
- 记录 Game View 性能；目标为测试机器上接近或达到 60 FPS，若未达到则优先减少 Raymarch 步数或粒子数，不改变架构。
- 运行 `git diff --check`，并确认改动只覆盖本案例、设计/计划文档和必要测试。

## 验收标准

- 打开 `SoftBodyMetaballSlime_Demo.unity` 并进入 Play Mode 即可看到成品。
- 史莱姆外观与已确认目标图一致：青色半透明、光滑 Metaball 轮廓、黄色发光眼睛。
- 史莱姆能够落地压扁、弹起拉伸、碰撞障碍并恢复形状。
- 自动演示无需输入即可持续展示效果。
- 鼠标拖拽和点击冲击均可用。
- 自动测试、Unity 编译检查和资源引用检查通过。
- 不修改现有 ShaderToy 案例，不纳入当前 `Packages` 的无关工作区改动。

