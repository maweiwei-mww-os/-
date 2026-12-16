# 第 1 课 · 从纯色到渐变

今天只改 [Lesson01_UVGradient.shader](Lesson01_UVGradient.shader) 中的 `frag`。目标是能看着代码，预测同一个 Quad 上任意位置的颜色。

## 先动手，再验证

1. 打开 [Lesson01_UVGradient.unity](Lesson01_UVGradient.unity)，在 Game 窗口看黑色到红色的水平渐变。场景里只有正交相机和一个使用课程材质的 Quad。
2. 点 Play，移动鼠标查看 U、V。用底部按钮在纯色、当前材质和配色实验之间切换。按 H 隐藏或显示界面。预设只覆盖颜色，不改写材质文件。
3. 退出播放后，选中 [Lesson01_UVGradient.mat](Lesson01_UVGradient.mat)，改变 Color A 和 Color B，观察两个端点。把两端调回黑与红。
4. 回到 Shader，每轮替换一次 `frag` 的函数体，保存后切回 Unity。建议使用「材质渐变」模式。自己写死返回值后，预设按钮无法改变该返回值，这是正常的。
5. 需要随时对照时，在浏览器打开工程根目录的 [ShaderLab_01.html](../../../../ShaderLab_01.html)，使用 Gamma 模式与这份工程比较。页面可以记录每天的进度。

## 60 分钟练习

| 时间 | 任务 |
| --- | --- |
| 0–5 分钟 | 从 C# 逐像素循环想到片元函数，尝试解释一次调用负责什么。 |
| 5–15 分钟 | 找到顶点输入、输出和片元输入中的 UV。找出谁传递 UV、谁在三角形内部插值。 |
| 15–45 分钟 | 分别尝试纯色、把 U 直接写进红通道、用 U 在两个可调颜色间插值。 |
| 45–55 分钟 | 把 `IN.uv.x` 换成 `IN.uv.y`，再换成 `1.0 - IN.uv.x`。每次先预测再验证。 |
| 55–60 分钟 | 回答下面的问题。还原初始代码，完成第一次打卡。 |

每次练习只保留一个有效的 return。初始片元函数如下。

```hlsl
float4 frag(Varyings IN) : SV_Target
{
    float t = IN.uv.x;
    return lerp(_ColorA, _ColorB, t);
}
```

`lerp(A, B, t)` 等于 `A * (1 - t) + B * t`。例如 A 是黑色、B 是红色、U 为 0.25 时，红通道为 0.25。HLSL 的 `lerp` 允许 t 超出 0～1，和 C# 的 `Color.LerpUnclamped` 一样。需要限制范围时可以写 `saturate(t)`。

## 先预测，再点「验证课堂题」

```hlsl
return float4(0, IN.uv.x, 0, 1);
```

左边、中心、右边的 RGB 分别是多少？如果取样点只上下移动，颜色会随之改变吗？为什么？

## 工程说明

原书工程默认使用内置渲染管线。Shader 的两个 Pass 共用同一份顶点与片元代码。编辑时使用内置预览，播放时相机上的 `Lesson01Lab` 临时启用课程目录下的 URP 设置，退出时恢复。页面、演示脚本和预设都是学习辅助，渐变本身只需要 Shader、材质和网格。
