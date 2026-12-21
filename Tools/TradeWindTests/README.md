# 追风号 · 同一场景的构建与测试

## 花溪渡

在根目录运行 `Tools/TradeWindFilm/Stage.ps1 -Unified`，然后将 `Tools/TradeWindTests/RiverCheck.cs` 复制到 `tmp/HorizonStudio/Assets`。测试与主场景的 `TidalEye` 共享同一程序集。用工程版本的 Unity 指定这个临时工程，传入 `-batchmode -quit -buildTarget Win64 -force-d3d11 -executeMethod ShaderLabCourse.Showcase.TidalEye.RiverCheck`。保留显卡渲染，不要传入 `-nographics`。

检查会验证 Shader 编译、河岸、村庄、花树和游禽网格、桨声音频、起桨与停桨后余波、航程边界、原地转向、倒船和天气过渡，在 `output/TradeWind/Orchard` 写出实机截图。重点对照 `FirstPull`、`Drive` 和 `Recovery` 的桨叶位置，用 `Mill`、`Near` 和 `Traveller` 检查近岸和人物。附加 `-makePlayer` 会检查乐曲长度，并在同一目录构建 Windows 试玩版。用 `-batchmode -force-d3d11 -river-proof` 启动这份试玩版可检查开场、原章节切换和桨声播放，再按每秒 24 帧输出 576 帧至 `tmp/CloudStudio/OrchardFrames`。该开关不采集声音，正常试玩不自动航行。

## 原章节

夜航鲸歌检查会从裂谷切入，验证跳过天空点击、接受水面点击，截取 `Song-Arc`、`Song-Near` 和 `Song-Impact` 三个机位。海湾再次进入后截取 `Song-Harbour`，切到观云再返回，检查原航程、船位、光照和天气。无声回归不检查音频播放。

在 D3D11 试玩版中，`-voyage-check` 先从裂谷进入观云视角，检查三维噪声和云层渲染目标是否就绪，截取 `Clouds-Harbour`、`Clouds-Inside`、`Clouds-Above`。回到海湾后再切入雷雨，截取 `Clouds-Squall`。两次返回均校验航程时钟、原来的时段和天气设置。

海湾回归检查会在靠港时下潜，保存 `30-Reef.jpg`，调整观察角度和深度，然后暂停并上浮，保存 `31-Ascent.jpg`。测试断言船位保持不变、暂停时航行时钟冻结、镜头回到海面时水下状态归零。

运行 `RunSun.ps1` 可检查 20、30、60、144 fps 下的步速、步频、刹步、急转、待机打断、暂停和重置。用 `BuildAtlas.ps1 -Candidate -Check` 构建后，可另以 `-batchmode -force-d3d11 -noaudio -voyage-check -stride-check` 启动临时目录的 Candidate/TradeWind.exe。此检查以 30 fps 生成 456 帧，写入临时工程的 `Shots/Stride`，供对照后视步行、侧面奔跑、急转和正面待机。日志成功标记为 `STRIDE CHECK PASSED`。

月光雨林的构建检查包含人物观察镜头。预览图 `28-Rider.jpg` 给出全身构图，`29-Regalia.jpg` 检查面具和衣料，`19-Dawn.jpg`、`21-Falcon.jpg`、`23-SkyFort.jpg` 分别检查起点、展翼和追隼。

第五章的输入测试可单独运行 `pwsh -NoProfile -File Tools/TradeWindTests/RunSun.ps1`，检查不同帧率下的完整通关、重试、风暴追赶、松沙和冲刺。Unity 的 `-Check` 会从裂谷出发，依次截取起跑、飞行、跨崖和终点，再回到海湾完成原有流程，最后核对从第四章自动进入第五章。测试关闭成绩写入。

先在 Unity 中打开一次主工程，让包缓存就绪。退出正在运行的独立程序，在工程根目录运行下面的命令。它更新原来的 `output/TradeWind/StormIsles/TradeWind.exe`，产品名沿用 Trade Wind，主场景和 Unity Play 使用同一个 TidalEye。

```powershell
pwsh -NoProfile -File Tools/TradeWindTests/BuildAtlas.ps1 -Check
```

- `-Check` 检查手动开局、同机位晴雨、夜间回声、海图、开船、观景往返、涡流和幼鲸归群。还会验证航行中进入箱庭、暂停船和幼鲸、海图选章、三章渲染、提示、升桥撤销和返航。测试创建无存档会话，并实际解开三章，检查出航、驶入潮门、星鳐织海采光、绕圈和升空后的手动航行。不会写入玩家记录。状态检查和截图都通过时，日志会出现 `VOYAGE CHECK PASSED`。隐藏窗口无法读回时，Preview 截图取自绘制 UI 之前的画面。
- `-Postcards` 另行导出 F9 运镜每秒一张的画面。两项开关均可省略。通过 `-EditorPath` 指定 Unity.exe。
- 临时工程及日志在 `tmp/HorizonStudio`，Preview 和 Postcards 目录在运行程序旁。按键与鼠标点击还可通过 Unity Game 窗口验证。

# 追风群岛回归测试

## 回声海湾和历史模块测试

在工程根目录用 PowerShell 7 运行。

~~~powershell
pwsh -NoProfile -File Tools/TradeWindTests/CompileGame.ps1
pwsh -NoProfile -File Tools/TradeWindTests/RunCliff.ps1
pwsh -NoProfile -File Tools/TradeWindTests/RunRescue.ps1
~~~

RunRescue.ps1 覆盖新海湾的 30、60、120 Hz 回声引鲸及星鳐织海回归，检查顺逆两个绕行方向、跳过圆弧保护与断点续接，并按 60 Hz 采样 120 秒检查风暴与避风港的海面起伏。可为 BuildAtlas.ps1 添加 -Candidate 在 tmp/HorizonStudio/Candidate 临时构建并测试，不覆盖运行中的程序。

以下旧玩法仅用于历史回归。人物测试用离散按键模拟六次起跳、攀岩、风柱滑翔和两场风灵遭遇。救援测试用帆力、转舵和声波输入验证天气、任务分支和失败重试，独立测试省略外海礁盘，Unity 内的测试保留完整碰撞。

下面为历史脚本兼容说明。常规构建请用上面的 BuildAtlas.ps1。临时项目放在 tmp/StormTrial，可玩版放在 output/TradeWind/StormIsles。此处的 $check 测试模式读取 Classic 历史场景和截图驱动，不会读取玩家进度。

~~~powershell
$unity = 'D:\unityeditor2\2022.3.60f1c1\Editor\Unity.exe'
$stage = Join-Path $PWD 'tmp\StormTrial'
$check = $false
& .\Tools\TradeWindTests\StageStorm.ps1 -Check:$check
$p = Start-Process -FilePath $unity -ArgumentList "-batchmode -quit -projectPath ""$stage"" -buildTarget Win64 -force-d3d11 -executeMethod BuildStorm.Build -logFile ""$stage\editor.log""" -WindowStyle Hidden -PassThru -Wait
if ($p.ExitCode) { throw '请检查 editor.log' }
if ($check) {
    $p = Start-Process -FilePath "$stage\Proof\Proof.exe" -ArgumentList "-batchmode -force-d3d11 -screen-fullscreen 0 -screen-width 1920 -screen-height 1080 -logFile ""$stage\proof.log""" -WindowStyle Hidden -PassThru -Wait
    if ($p.ExitCode) { throw '请检查 proof.log' }
}
~~~

将 $check 调成 $true 可用相同的关卡、物理和着色器自动跑两条新路线，输出 1080p 抽帧到 tmp/StormTrial/Shots。测试驱动直接调用模拟更新和离屏绘制。窗口输入、音频和鼠标交互仍需人工体验。

## 水城机关

在工程根目录运行以下命令。本机用 PowerShell 7 验证，无需启动 Unity 或安装 NuGet 包。Windows PowerShell 5.1 如受脚本执行策略限制，可以直接调用已安装的 `pwsh.exe`。

```powershell
pwsh.exe -NoProfile -File .\Tools\TradeWindTests\Run.ps1
```

脚本根据 `ProjectSettings/ProjectVersion.txt` 查找本机 D 盘安装和 Unity Hub 默认安装。其他路径可通过 `-EditorPath` 指定 Unity 2022.3 的 Editor 目录或 Unity.exe 文件。

```powershell
pwsh.exe -NoProfile -File .\Tools\TradeWindTests\Run.ps1 -EditorPath 'D:\unityeditor2\2022.3.60f1c1\Editor'
```

测试使用 Unity 自带的 Mono 编译实际的 `TideBoard.cs`，临时程序随测试结束删除。通过时末行显示 `PASS. 750 seeded trials.`。编译或断言失败会抛出错误。

覆盖每章唯一解、提示收敛、出水路径、支流、闭环漏水、升降桥、反向齿轮、无效输入、撤销与重置。测试只检查机关逻辑，画面、过场与鼠标拾取仍需在 Game 视图里核对。调整关卡布局后，请同步更新 `BoardTests.cs` 内的最佳步数、格数与特殊机关索引。
