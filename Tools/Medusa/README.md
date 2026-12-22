# 每日 Shader 01 · 深海浮灯

在 Unity 打开 `Assets/ShaderLabCourse/Showcase/Medusa/Medusa.unity` 后进入 Play。鼠标移动产生视差，按住左键产生局部水波，空格暂停或恢复时间，R 从头播放，Esc 退出 Windows 版。暂停时依然可以移动鼠标。

## 这幅画如何从空屏幕生成

场景只保存一个挂有 `MedusaScreen` 的空物体。运行时宿主创建相机和临时材质，传入分辨率、时间和鼠标，提交一次全屏绘制。顶点着色器从三个顶点编号生成覆盖屏幕的三角形。没有导入网格、贴图、天空盒、动画片段或粒子资源。

画面的数学部分都在 `Resources/Medusa.hlsl`。可以单独编译它的 `PS` 入口，用 `b0` 的两个向量传入宽、高、时间、零和鼠标横坐标、纵坐标、按下程度、零。鼠标归一化到 0 至 1，原点在左下角。

1. `water` 将视线投到一个起伏的水面，用不同尺度的程序噪声生成水纹和明暗光束。
2. `mantle` 求视线与椭球相交的两个根。先着色后壁，再叠加内层和触须，最后着色近侧薄膜。用方位角、弧长和视线夹角生成放射纹、褶边与边缘高光。
3. `streamers` 和 `arms` 用相位随长度延迟的曲线生成触须与口腕，再用像素宽度调整细线覆盖率。它们是解析动画，未模拟流体力学或生物肌肉。
4. `PS` 按远近依次合成七只水母。鼠标视差、环状扰动和漂浮微粒也在同一个像素着色器里完成。

## 验证

`Test-Medusa.ps1` 把此场景和项目的 URP 设置复制到仓库下的临时测试工程，保留原项目启动场景。使用带 Windows 构建模块的 Unity 2022.3，在仓库根目录执行以下命令。

```powershell
./Tools/Medusa/Test-Medusa.ps1 -Editor 'D:/unityeditor2/2022.3.60f1c1/Editor/Unity.exe' -Mode build
```

可把 `build` 换成 `preview` 做静帧和交互检查，或换成 `film` 输出 12 秒逐帧渲染，包含一段模拟鼠标输入。程序和静帧在 `output/Medusa`，视频帧在 `tmp/MedusaTest/Frames`。
