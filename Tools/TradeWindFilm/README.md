# 追风号 · 潮汐之门

全片 128 秒，1920 × 1080，30 fps。分镜和点击时序在 Reel.cs，最后 24 秒的机位与入镜航线在 FilmEpilogue.cs。片尾每个镜头在不同地点起航，保留实际航行物理与罗盘星收集判定。章节表在 chapters.ffmeta。

## 重新录制

在项目根目录用 PowerShell 7 运行。需要已导入原工程的 Unity 2022.3.60f1c1、Win64 构建支持、D3D11、Node.js 和带 libx264 的 FFmpeg。下方为本机路径。Stage.ps1 从原工程复制场景、游戏脚本和 URP 配置，引用原工程现有的 Library/PackageCache。临时项目在 tmp\TideReel，录制版禁用了游戏进度存取。重新执行会覆盖同名录制文件，请先保留需要的版本。

~~~powershell
$ErrorActionPreference = 'Stop'
$unity = 'D:\unityeditor2\2022.3.60f1c1\Editor\Unity.exe'
$ff = Join-Path $env:APPDATA 'Python\Python312\site-packages\imageio_ffmpeg\binaries\ffmpeg-win-x86_64-v7.1.exe'
$stage = Join-Path $PWD 'tmp\TideReel'
& .\Tools\TradeWindFilm\Stage.ps1
$p = Start-Process -FilePath $unity -ArgumentList "-batchmode -quit -projectPath ""$stage"" -buildTarget Win64 -force-d3d11 -executeMethod BuildFilm.Capture -logFile ""$stage\editor.log""" -WindowStyle Hidden -Wait -PassThru
if ($p.ExitCode) { throw "检查 $stage\editor.log" }
$take = 'master'
$p = Start-Process -FilePath "$stage\Player\TideReel.exe" -WorkingDirectory "$stage\Player" -ArgumentList "-batchmode -force-d3d11 -screen-fullscreen 0 -screen-width 1920 -screen-height 1080 -nologos -take $take -encoder ""$ff"" -logFile ""$stage\$take.log""" -WindowStyle Hidden -Wait -PassThru
if ($p.ExitCode) { throw "检查 $stage\$take.log" }
node .\Tools\TradeWindScore\film.cjs
if ($LASTEXITCODE) { throw '音轨生成失败' }
& .\Tools\TradeWindFilm\Finish.ps1 -Encoder $ff -Compact
~~~

仅检查分镜时把 $take 改成 'preview'，执行到播放器退出即可，在 tmp\TideReel\Shots 查看抽帧。修改关卡或水道布局后，先确认提示、拖舵、撤销、涨退潮以及三个结算镜头。正式录制以 master.log 最后一条 TIDE END 的 3840 帧、三关通关、五颗星和编码成功为准。

成片在 output\TradeWind\Film。TradeWind-TideGates.mp4 保留首次编码画质，TradeWind-1080p.mp4 用较低码率保留同一音轨和章节。TideVoyage.wav 包含配乐和拟音，生成时读取游戏分轨与本机 GM 音色库，可用 TIDE_DLS 指定兼容音色库。
