# 朝露 · 一朵由方程生成的睡莲

在 `Assets/ShaderLabCourse/Showcase/Dewloom/Dewloom.unity` 中按 Play。场景里只放了一个挂有 `DewloomScreen` 的空对象。运行时创建相机，向全屏画一个三角形。C# 提供时间、画面尺寸和输入，花瓣、露珠、花粉、叶子和水面全部由 HLSL 计算。没有花朵网格、外部纹理、视频贴片或噪声表。

| 操作 | 看哪里 |
| --- | --- |
| 鼠标左右移动 | 观察前后两排花瓣的遮挡变化 |
| 鼠标上下移动 | 从低角度看花托，再从上方看花蕊 |
| 按住左键约一秒 | 36 片花瓣和 7 片绿萼沿各自的方向合拢 |
| 松开或轻点左键 | 花瓣舒展，花粉散开，波纹掠过水面 |
| 空格 | 暂停或继续时间和交互 |
| R | 回到初始视角和时间 |
| Esc | 退出 Windows 独立版 |

## 从一片花瓣读懂整个画面

打开 [Dewloom.hlsl](../../Assets/ShaderLabCourse/Showcase/Dewloom/Resources/Dewloom.hlsl)，按下面的顺序阅读。

1. `PS` 从屏幕坐标构造透视射线。光线原点选在对焦平面上，所以靠镜头的一侧可以有负的交点参数。
2. `castPetal` 为每个花瓣构造横向、纵向和法向三个方向。把射线转到这组局部坐标后，每片花瓣的表面都可以写成同一个方程。

   `z = ax·x² + ay·y·(y−L) + twist·x·y + cant·x`

   横向二次项控制卷边，纵向二次项控制弧度，交叉项控制扭转。代入 `P(t) = O + tD`，得到关于 t 的一元二次方程。求出两根后，用长度和轮廓宽度剔掉花瓣以外的点。最近交点提供颜色和法线，第二近的交点用于近似花瓣相接处的阴影。
3. `silk` 用曲面偏导求出法线，在花瓣局部坐标里生成主脉、细纹与薄边透光。`dewLens` 把水珠的高光、暗缘和聚光画在这组坐标里，使水珠随花瓣一起转动。
4. `pollenCrown` 计算射线与花丝线段的最短距离，并与花瓣深度比较。`shower` 用松开后的时间计算各颗花粉的初速度、上浮和下落。
5. `pond` 让没有击中花朵的射线落到水平面，按世界坐标生成叶片和波纹。同一个释放计时器驱动水波与花粉。水面用波形和光照近似，露珠用局部高光近似，未做流体求解或多次光线反射。

### 一分钟实验

在 `castPetal` 中临时设置 `twist = 0`，观察卷边与扭转的区别。然后恢复原值，把 `silk` 的输出临时换成 `return hit.n * .5 + .5;`，移动鼠标，看同一片花瓣上的颜色如何反映法线方向。实验后恢复代码。

## 复现验证

在项目根目录使用 PowerShell。脚本把本作品复制到 `tmp/DewloomStudio`，不会切换原工程的场景和渲染设置。同名测试输出会被刷新。

~~~powershell
& ./Tools/Dewloom/Test-Dewloom.ps1 -Editor 'D:/unityeditor2/2022.3.60f1c1/Editor/Unity.exe' -Mode final
~~~

`preview` 输出四张静帧并检查同输入重绘、时变、改视角、收拢和释放。`film` 还会导出 360 帧，`build` 生成 Windows 试玩程序，`final` 同时执行。预览使用与游戏相同的 Shader，以固定时间步长驱动鼠标位置和按住状态。视频为静音，30 帧每秒是编码帧率。

若 FFmpeg 在 PATH 中，可用以下命令生成短片。

~~~powershell
ffmpeg -framerate 30 -i tmp/DewloomStudio/Frames/%04d.jpg -frames:v 360 -vf 'scale=in_range=pc:out_range=tv:out_color_matrix=bt709,format=yuv420p' -c:v libx264 -preset veryfast -crf 15 -g 60 -color_primaries bt709 -color_trc bt709 -colorspace bt709 -an -movflags +faststart output/Dewloom/Dewloom.mp4
~~~

### 独立播放器自检

普通启动直接打开 `output/Dewloom/Dewloom.exe`。自检时，给单独的测试进程传入 `-dewloom-shot` 和目标 PNG 的绝对路径。在批处理模式下，Unity 可能跳过常规相机绘制，自检会显式请求一次 URP 相机渲染，从离屏目标读取像素，并检查暖色花瓣和冷色水面是否都出现。仅此测试进程会在截图后自行退出。

~~~powershell
$outDir=(Resolve-Path output/Dewloom).Path
$argsLine='-batchmode -nologos -force-d3d11 -noaudio -dewloom-shot "'+$outDir+'/Player.png" -logFile "'+$outDir+'/Player.log"'
$p=Start-Process -FilePath "$outDir/Dewloom.exe" -WorkingDirectory $outDir -ArgumentList $argsLine -WindowStyle Hidden -Wait -PassThru
if ($p.ExitCode) { throw '请检查 Player.log 中的相机输出' }
~~~
