# 追风号 · 中土诸族

## 固定镜头慢翻版

本次交付使用 `-take steady`。横版 `Starfoil.mp4` 为 2560 × 1440，竖版 `Starfoil-Vertical.mp4` 为 1080 × 1440，两者均为 60 fps、96 秒。竖版从横版中间固定取 1080 列。没有推拉、标题或叠卡，卡面使用游戏中的星鲸流光。每帧都会计算卡片的八个外框角投影，任何一个越过两种画幅的安全边距都会停止录制。

卡面正对相机时角速度约为每秒 11 度，纸边朝向相机时平滑过渡到每秒 79 度。每轮正面 5 秒，背面 3 秒。片头从戒指正面开始，绕完 12 张后回到同一张卡。切换时只有背景交叠。

按下方重新录制命令准备项目，将 `$take` 设为 `'steady'`。无需执行标题和两条 Node 命令。Unity 退出后，执行 `& "$dir/Steady.ps1" -Encoder $ff` 即可生成两种画幅及 `Music-Credit.txt`。检查样帧可改为 `'steady-contact'`。

音乐使用 Scott Buckley 的 [A Kind Of Hope](https://www.scottbuckley.com.au/library/a-kind-of-hope/)，根据 [CC BY 4.0](https://creativecommons.org/licenses/by/4.0/) 许可截取、淡入淡出并调整电平。录制前将作者页面的完整 MP3 存在 `tmp/LanternStudio/AKindOfHope.mp3`，音频文件不在版本库中。发布时将 `Music-Credit.txt` 的内容一并放进视频简介，参见[作者的使用说明](https://www.scottbuckley.com.au/library/using-this-music/)。

## 原分镜版

96 秒，1920 × 1080，30 fps。影片按 13 个段落展示 12 张卡，开场和结尾都用至尊魔戒。原声《烬与绿门》用 32 小节写成，每小节 3 秒。成片和单独音乐保存在 `output/TradeWind/Chronicles` 下。

- `Chronicles.mp4` 包含 13 个章节、H.264 画面和 48 kHz AAC 立体声。封面取自片头第 5.7 秒。
- `Score.wav` 是独立配乐，`Foley.wav` 是拟音，`Mix.wav` 是二者的 24 位混音。
- `Picture.mp4` 是没有声音的中间画面。只调整配乐或拟音时，重跑相应的 Node 脚本与 `Finish.ps1` 即可。

## 分镜与材质

`Chronicles.cs` 在编辑器中直接驱动 TidalEye 的选卡、角度、触点、长按和流光。五个快速翻面镜头以四个时间点计算半帧曝光，卡组展开时每张卡单独计算视角。每帧都由 Unity 输出，录制不读取桌面、麦克风或应用声音。

`Stage.ps1` 将项目资源复制到 `tmp/LanternStudio`。它在临时副本中从 Starfoil 生成一份录制用材质，增加构图偏移、卡片轮廓遮罩和运行时铭文绑定。原有游戏场景、Shader 和 F1 交互都保留原样。`FilmGlass.shader` 合成卡组、景深背景、标题和高光。`Titles.ps1` 需要本机安装华文中宋及 Baskerville Old Face 字体。

## 重新录制

在 Windows 的项目根目录使用 PowerShell 7。需要 Unity 2022.3.60f1c1、D3D11、Node.js、Windows GM 音色库和包含 libx264 的 FFmpeg。可按本机安装路径调整下方两个程序位置。默认覆盖同名输出。

~~~powershell
$ErrorActionPreference='Stop'
$dir='./Tools/TradeWindFilm/Chronicles'
$unity='D:/unityeditor2/2022.3.60f1c1/Editor/Unity.exe'
$ff=Join-Path $env:APPDATA 'Python/Python312/site-packages/imageio_ffmpeg/binaries/ffmpeg-win-x86_64-v7.1.exe'
& "$dir/Titles.ps1"
& "$dir/Stage.ps1"
$work=(Resolve-Path tmp/LanternStudio).Path
$take='feature'
$argLine='-batchmode -quit -projectPath "'+$work+'" -buildTarget Win64 -force-d3d11 -logFile "'+$work+'/film-'+$take+'.log" -executeMethod ShaderLabCourse.Showcase.TidalEye.RecordChronicles -take '+$take+' -encoder "'+$ff+'"'
$p=Start-Process -FilePath $unity -ArgumentList $argLine -WindowStyle Hidden -Wait -PassThru
if ($p.ExitCode) {throw "检查 $work/film-$take.log"}
node Tools/TradeWindScore/chronicles.cjs
if ($LASTEXITCODE) {throw '配乐生成失败'}
node Tools/TradeWindScore/chronicles-fx.cjs
if ($LASTEXITCODE) {throw '拟音生成失败'}
& "$dir/Finish.ps1" -Encoder $ff
~~~

只检查分镜时，把 `$take` 设为 `'contact'`，运行到 Unity 退出即可。在 `tmp/LanternStudio/Contact` 查看 35 张全尺寸样帧。
