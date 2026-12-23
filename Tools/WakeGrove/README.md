# 萤醒林地 · Wake Grove

在 Unity 2022.3 的 URP 工程中打开 `Assets/ShaderLabCourse/Showcase/WakeGrove/WakeGrove.unity`，按 Play，切到 Game 视图。Windows 版本在本地 `output/WakeGrove/WakeGrove.exe`。场景独立运行，原有的启动场景和项目设置保持不变。

选取《奥日与黑暗森林》[沉没林地开头花朵亮起的瞬间](https://www.gamersky.com/handbook/201503/534389_7.shtml)作为光照和节奏的参考。原创场景以一粒会升空的光种为中心，呈现有视差的横向林地。环境画由三张[分层插画](Artwork.md)组成，角色、关卡和音轨都没有从游戏提取。用户提供的[视频链接](https://www.bilibili.com/video/BV1dZU5zzEnn/)标题是续作《奥日与萤火意志》。

## 看效果

1. 先留意左侧的树根。光种离开花心，沿树根的花朵先后开放。树冠透光增强，月蛾开始绕光飞行。
2. 左键按住光种，沿树根向左拖到几簇花上，再把光带走。停留过的花会在原地留下一段余辉。
3. 把光种拖入右下的水中，或直接点击水面。涟漪会打碎倒影。水滴沿受重力影响的弧线落回水面。
4. 按空格暂停时间，用右键拖动视角，看远处瀑布、近处树根和镜头前的蕨叶相对移动。滚轮放大。L 切换月光，R 重播苏醒，H 显示按键，Esc 退出独立程序。

## 渲染方式

- `GroveScreen.cs` 负责输入和时间，保留最近 12 个接触样本。样本用树根所在层的局部坐标，镜头移动时余辉跟着花走。绘制区域固定 16:9，最高 1920 × 1080。
- `WakeGrove.shader` 定义五个绘制通道和各层坐标换算。远林、树根、近叶在独立的深度上移动，使用独立的透明边界。
- `Clearing.hlsl` 负责林地明暗变化、树冠光束、雾带、水瀑、花粉和落叶。`Blossoms.hlsl` 定义 15 朵花的茎、叶、花瓣、花蕊及光种。`Wings.hlsl` 根据翅翼方向和拍打相位计算四只月蛾的运动。
- `Pond.hlsl` 取第一遍实时画面构造倒影，根据波面扰动改变采样位置。水面响应采用解析波包近似，水滴独立按抛物线计算。后续通道提取高光、柔化并合成近叶和颜色。

本例侧重 2.5D 横版光影交互，未实现完整平台跳跃关卡或三维流体求解。

## 本机验证和导出

在工程根目录的 PowerShell 中运行以下命令。Unity 路径可用 `-Editor` 指定，录制工具可用 `-Encoder` 指定本地 FFmpeg。

```powershell
./Tools/WakeGrove/Test-WakeGrove.ps1 -Mode preview
./Tools/WakeGrove/Test-WakeGrove.ps1 -Mode final
```

隔离测试工程位于 `tmp/GroveTestStudio`。检查内容包括苏醒前后、拖动、涟漪、视差、缩放、月光、重复帧与余辉衰减。final 会导出 18 秒、1080p、30 fps 的无声视频和 Windows x64 程序。使用 `-batchmode -groveCheck` 启动程序可在第六秒生成 `Player.png` 并自动退出。
