# 流麻闪粉 · Glint Studio

在 Unity 2022.3 的 URP 工程中打开 `Assets/ShaderLabCourse/Showcase/GlintStudio/GlintStudio.unity`，按 Play 后看 Game 视图。独立程序位于本地 `output/GlintStudio/GlintStudio.exe`。场景只包含这个实验，主场景和项目的启动顺序保持原样。

先按空格停住水流，按住右键缓慢左右拖动，观察同一处亮片依次接住光。再按 F 对比全清晰画面与散景，滚轮把焦点从前景推向远处。按 R 恢复初始镜头。

| 控制 | 作用 |
| --- | --- |
| 1 / 2 / 3 / 4 | 流麻闪粉、日落金沙、阳春白雪、珠光车漆 |
| 左键按住拖动 | 卷起鼠标附近的纹路，松开缓慢复位 |
| 右键左右拖动 | 改变主光方位 |
| 滚轮 / Ctrl + 滚轮 | 移动焦带 / 调整放大倍率 |
| + / − / F | 增减散焦强度 / 切换全清晰 |
| 空格 / R | 暂停时间，仍可交互 / 重置当前材质的时间、光线和镜头 |
| H / Esc | 帮助 / 退出独立程序 |

## 从哪里读源码

- `GlintScreen.cs` 接收输入并提交五次绘制。运行时长边最多 1600 像素，静帧测试直接输出 1920 × 1080。
- `Resources/Mineral.hlsl` 将视线投到倾斜的薄层上，沿网格找最近的可见微片。主材质每个单位分 500 格，每格四片，按需生成。两套微片随时间交替淡入，中心和四角估算覆盖率。粗糙反光与窄高光分开计算。
- `Resources/Landscape.hlsl` 生成日落沙丘和雪地的远景、日光和颗粒反射。`Resources/Pearl.hlsl` 用解析球面和棚灯倒影展示珠光车漆。
- `Resources/Lens.hlsl` 用带正负号的散焦半径控制模糊。先在半分辨率下取 64 个样本，再把每 4 × 4 像素里超亮部分的能量按亮度重心投成圆斑，最后做 3 × 3 加权、色散、色调映射和胶片颗粒。
- `Resources/GlintStudio.shader` 定义各通道。绘制顺序是 0 → 1 → 4 → 2 → 3，通道 4 在通道 1 的结果上做加法混合。

这是程序化微片和镜头实验。拖动由局部坐标扭转和法线偏转实现，没有求解流体力学。画面由 Shader 实时生成，没有加载参考视频帧。

## 本机复测

在项目根目录使用 PowerShell。默认 Unity 路径见脚本，可用 `-Editor` 指定本机的 Unity.exe。录制时可用 `-Encoder` 指定 FFmpeg。

```powershell
./Tools/GlintStudio/Test-GlintStudio.ps1 -Mode preview
./Tools/GlintStudio/Test-GlintStudio.ps1 -Mode final
```

测试在 `tmp/GlintTestStudio` 副本运行。preview 检查四套材质、全清晰、搅动、转灯、调焦、时间推进和重复帧，输出在 `output/GlintStudio`。final 还会导出 16 秒无声演示并构建 Windows x64。独立程序支持 `-batchmode -glintCheck`，通过后写出 `Player.png` 并自动退出。

## 参考

视觉和技术思路来自 Hankz__ 的[视频介绍及封面](https://www.bilibili.com/video/BV1jJU8zQEQ9/)与[配套实时演示](https://shader02.hkz404.com/lessons/sand-glint/)。作者介绍中提及的前作是 Tonny Espeset 的 [Diamond Dust Mk II](https://www.shadertoy.com/view/7Xy3WW)。本例独立编写 Unity HLSL 和交互，纹理、配色及散景近似会与原演示有差异。
