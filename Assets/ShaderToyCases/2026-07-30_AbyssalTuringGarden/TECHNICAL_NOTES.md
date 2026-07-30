# Abyssal Turing Garden - Technical Notes

## 1. 案例定位

- ShaderToy 链接：https://www.shadertoy.com/view/7fK3WD
- 标题：Abyssal Turing Garden
- Unity 实现：`Shaders/AbyssalTuringGarden.shader`
- 类型：URP full-screen unlit shader
- 还原方式：参考重现

当前环境无法稳定读取 ShaderToy 页面源码和 API，只能从已打开的 Chrome 标签确认标题。因此这个版本不是逐行移植，而是围绕标题中的 `Abyssal`、`Turing`、`Garden` 三个关键词做视觉拆解：深海背景、Turing-like 有机纹理、发光枝蔓花园、漂浮孢子和水下辉光。

## 2. 画面层次

这个 shader 按从背景到前景的顺序组织：

1. 深海背景：`_DeepColor` 和 `_AbyssColor` 做纵向渐变。
2. 边缘暗角：用屏幕中心距离压暗边缘，强化深渊感。
3. 水下光纹：用 FBM 扰动正弦波，模拟 caustic ripple。
4. Turing 纹理：多尺度 FBM 做差，形成反应扩散风格斑纹。
5. 有机枝蔓：用 capsule SDF 叠主干、分枝和花冠。
6. 孢子粒子：Hash 固定粒子位置，再按时间上浮。
7. 假 Bloom：直接叠加发光色，不依赖后处理。

## 3. 核心函数

### `Hash21`

把二维坐标映射成稳定伪随机值。它用于噪声格点、分枝长度、粒子位置等。

### `Noise`

基于 `Hash21` 的 value noise。插值使用 smooth 曲线，避免格点边界太硬。

### `Fbm`

多层噪声叠加，是本案例最基础的程序纹理工具。背景、水纹、Turing field、花冠扰动都依赖它。

### `TuringField`

核心视觉函数。它先用低频 FBM 扭曲 UV，再采样两个不同尺度的 FBM：

```hlsl
float small = Fbm(p * _PatternScale + t * 0.14);
float mid = Fbm(p * (_PatternScale * 0.53) - t * 0.08);
float reaction = abs(small - mid) * 2.25 + large * 0.32;
```

`abs(small - mid)` 会产生类似 reaction-diffusion 的边界和斑纹。这里不是物理模拟，而是视觉近似。

### `GardenBranch`

使用 `SdCapsule` 画出主干、分枝和花冠。分枝通过循环生成，左右交替，并用 hash 控制长度和粗细。

### `SporeField`

循环生成漂浮粒子。每个粒子的位置由 hash 决定，`pos.y = frac(pos.y + t * speed)` 让它持续上浮。

## 4. 关键技术点

- 多尺度噪声差值：用低成本方式模拟 Turing pattern。
- UV 扭曲：先扰动坐标，再采样图案，让纹理更像自然生长。
- SDF capsule：适合画枝条、菌丝、藤蔓这类线性有机结构。
- 极坐标花冠：`atan2` + `sin(angle * n)` 生成径向重复形状。
- 假发光：在 shader 中直接累加亮色，适合学习阶段快速获得 bloom-like 效果。
- 参数化材质：把关键视觉变量暴露成 material properties，方便观察。

## 5. Unity 迁移点

- ShaderToy `iTime`：替换为 `_Time.y * _TimeScale`。
- ShaderToy `iResolution`：替换为 `_ScreenParams.x / _ScreenParams.y` 和 mesh UV。
- ShaderToy `mainImage`：对应 Unity fragment shader `frag`。
- Shadertoy full-screen 输出：在 Unity 中通过全屏 Quad 和 `OnGUI` fallback 展示。
- 多 pass/buffer：本案例没有使用额外 RenderTexture，只做单 pass 视觉近似。

## 6. 材质参数

- `_TimeScale`：控制整体动画速度。
- `_PatternScale`：控制 Turing 纹理尺度。值越大，斑纹越密。
- `_ReactionSharpness`：控制斑纹边界锐度。
- `_GlowIntensity`：控制中心花园和纹理发光强度。
- `_BranchDensity`：控制枝蔓层贡献。
- `_SporeAmount`：控制漂浮孢子数量感。
- `_DeepColor` / `_AbyssColor`：控制深海背景。
- `_GlowColor` / `_AccentColor` / `_BranchColor`：控制发光图案、紫色斑纹和枝蔓颜色。

## 7. 学习重点

1. 不用模拟也能做出 reaction-diffusion-like 图案：多尺度噪声差值是关键。
2. 程序化图像可以按图层拆：背景、图案、主体、粒子、发光。
3. SDF capsule 是画有机线条的高性价比工具。
4. ShaderToy 到 Unity 的基础迁移重点是时间、分辨率、全屏输出和材质参数。
5. 无法拿到原源码时，必须明确标注参考重现，避免误认为是源码级移植。

## 8. 局限和后续改进

- 当前不是原作源码级移植。
- 没有使用 ShaderToy 多 buffer，因此 Turing pattern 不会像真实反应扩散模拟那样逐帧演化。
- 假 bloom 只在 shader 内加色，和真实后处理 Bloom 的光晕扩散不同。
- 后续如果能拿到原作源码，可以再按原函数结构做精确移植，并比较每个函数在 Unity URP 中的替换方式。
