# 追风号 · 同一场景的构建与测试

## 配乐

启动时仅保留环境声与交互音效。按字母 **I** 点播一次配乐，再按停止。夜航鲸歌演出中按 **I** 点播鲸歌。**K** 切换全部声音，解除静音后配乐不会自动重启。

下方构建命令使用 `-bayMode quietbuild` 可在静音测试进程中验证初始状态、单次点播、停止、总静音恢复和鲸歌结束逻辑，并生成 `output/TradeWind/Quiet/TradeWind.exe`。单独运行这些检查可用 `-bayMode quiet`。

## 看同一座钟楼的近、中、远景

在海湾按 **L** 或运行 `TradeWind.exe -lod`。连续按 **L** 切换 46、155、335 米三处观察位置，滚轮沿同一条视线推拉相机。**F4** 在这个示例中只切换自动分级和最高细节，保留视锥及遮挡判断。**Esc** 回船。**F5** 进入下方的遮挡示例。

面板上方是钟楼的实际档位，以及可见港镇在当前档和最高档的三角形数。下方只统计主相机经过可见性检查的分组。先按最高细节划分视锥外、完全被挡和可见三类，再统计可见分组因细节分级节省的三角形。镜头拉远后会看到更多岛屿，全景提交总数可能增加。比较分级效果时应在同一位置切换 **F4**。

每栋港镇房屋和钟楼分别判断。街区外的静态景物按区块或单岛判断。每组预生成三个档位，主画面、阴影和倒影共享同一选择。根据物体包围盒到相机的最近距离、垂直视角和渲染高度估算每米占用的像素数。拉近和拉远使用不同的切换阈值，减少临界位置反复跳档。屋顶、窗户主体、主峰和岩拱保留，远景省去细小装饰并简化树冠与次级岩礁。

下方命令使用 `-bayMode lod` 比较三个距离的自动档和最高档，检查滚轮推拉、近景恢复、切换阈值和遮挡一致性。使用 `lodbuild` 还会生成 Windows 试玩版。输出目录是 `output/TradeWind/Detail`。

## 在试玩版里检查遮挡

运行 `TradeWind.exe -occlusion` 会打开钟楼示例。也可以在海湾按 **F2** 打开或关闭观测窗，按 **F5** 切换钟楼、临港广景和外岛岩拱。钟楼会挡住一些远处的物体，广景和拱洞允许看到更远的地方，遮挡计数可以为零。橙色菱形标注完全被遮挡的分组中心，画面上的色点仅在检查时出现。

1. **F3** 固定当前主相机的可见范围，从侧面观察。此时可以用原有观景操作移动镜头，缺口显示原视角跳过的几何，有些在视野外，有些被遮住。再次按 **F3** 回到锁定前的视角。
2. **F4** 在实际剔除与恢复全部受检分组之间切换，也会恢复双面绘制。全量时图内色点表示恢复剔除后预计的分组状态。主相机面板单列遮挡省下的三角形，顶部的分组数字不包括倒影和太阳投影。
3. **F2** 关闭检查并恢复实时剔除。示例和侧视中按 **Esc** 返回航行。

静态建筑采集略微内缩的实体盒，山体按单个封闭岩柱的下段拟合内部遮挡盒。目标包围盒的八个角都被同一实体面覆盖时才跳过提交。近裁面穿过的遮挡体，以及可能被镜头到帆船之间的透明处理穿透的墙面都会排除。影子、倒影有独立的可见性判断。

下方测试命令用 `-bayMode scope` 可在 9 个机位单独开关遮挡并逐一比对 PNG，验证提交统计、锁定侧视和全量切换。`scopebuild` 额外在 `output/TradeWind/Scope` 生成 Windows 试玩版。用该测试版的 `-occlusion -scope-shot` 可把含观测窗的游戏画面保存为程序旁的 `Inspection.png`。

## 外海和可见性

在海湾按 **M** 查看海图，航行边界半径为 570 米。外圈共 8 组 24 座岛。船体采用圆形礁岸与龙骨胶囊的碰撞近似，岸边的石缝和拱洞供观赏。**F10** 依次俯瞰双鲸岬、白礁群岛、雪鹭峰与主港。观景中可用鼠标拖动，**WASD** 移动，**Q / E** 降低或升高，按住 **Shift** 加速。按 **Esc** 或 **F9** 回到观景前的位置。**N** 单独看云层，**J** 进入带极光的演出。

将下方 Unity 测试命令的 `-bayMode preview` 换成 `-bayMode coast`，或用 `coastbuild` 同时生成 Windows 试玩版。文件在 `output/TradeWind/Coast`。测试会从西码头南侧出港抵达边界，再从主港驶向暮潮群山检查撞岸距离。航行测试使用独立的船只状态，不存档。

同一场景以 1440 × 810 固定相机测量出港、望港和水下正反方向。每种状态先预热 6 帧，再交替测 30 帧，逐对对调顺序。日志 `CoastTiming` 记录提交、GPU 完成和单像素同步读回的中位数及 P95，单位为毫秒，排除存图时间。实际游玩时的渲染分辨率、同步、输入和帧率上限可能不同。

`CoastDraw` 只统计通过可见性检查的几何提交，同一几何在不同通道重复计数。带 `Full` 的参考图保留同一版场景、分块及远景细节级别，关闭新增剔除并恢复双面绘制。比较时检查画面边缘、屋脊、阴影、水面倒影及触须，注意重叠表面可能有少量像素差异。

太阳、镜面和主视角分别检查包围盒。封闭网格统一绕序，使用 `TidalSky.shader` 的 33 至 35 号通道。镜面反转绕序，布帆、旗帜和单片植被保持双面。添加可变形物体时需在静态包围盒上留出最大运动量。

## 望港

在裂谷或海湾按字母 **O** 切到船头看主港，也可以用 `TradeWind.exe -harbor` 进入。鼠标拖动环视，滚轮调焦，**T** 换时段，**H** 隐藏提示。再按一次 **O** 回到原来的跟船视角。操作船帆和方向、下潜或进入水母群都会退出望港。镜头锚在船头，航行中的船会继续运动。

下面的 Unity 测试命令中把 `-bayMode preview` 改成 `-bayMode port`，可用同一机位检查白天、黄昏和夜景，接着检查下潜及返航。使用 `portbuild` 还会生成 Windows 试玩版。截图和程序位于 `output/TradeWind/Harbor`。

`Harbor.cs` 安排街区，`HarborHouses.cs`、`HarborClock.cs` 和 `HarborGrove.cs` 生成房屋、钟楼和植物的三维网格。`HarborSurface.hlsl` 使用顶点 UV.x 区分灰泥、石材、木材、铜、植物、陶瓦、百叶窗、玻璃、拱廊和织物。朝海一侧的天空遮蔽图只在首次渲染或纹理丢失时生成。变化的太阳投影和天气仍走逐帧渲染。

## 主场景水母群

在 `TidalEye.unity` 运行时从裂谷或海湾按 **G**，也可用 `TradeWind.exe -medusa` 直接从水下开始。按住鼠标左键或右键拖动镜头，滚轮调远近。**E** 发出回声，**T** 切换时段，**H** 隐藏提示。**G** 或 **V** 上浮，操帆或转舵也会回船。回到海面后按 **V** 可从船边自由下潜。

水母的伞盖、口腕、触须和内部花瓣由 `BellGarden.hlsl` 在顶点阶段生成。`BellGarden.cs` 保留世界坐标、细分级别和可见性，鱼群与镜头读取同一组位置。修改网格密度时需同时更新两处的格数。保持 `TidalSky.shader` 第 27 至 32 号绘制通道与 C# 调用顺序对应。

可在项目根目录复测。先按常规打开过原工程，让 Unity 生成本地包缓存。以下命令使用已有的临时构建流程。设置 `$EditorPath` 指向本机 Unity 2022.3.60f1c1 的 Unity.exe。

```powershell
& ./Tools/TradeWindFilm/Stage.ps1 -Unified
$stage = (Resolve-Path -LiteralPath tmp/HorizonStudio).ProviderPath
Copy-Item -LiteralPath Tools/TradeWindTests/MedusaBayProbe.cs -Destination "$stage/Assets" -Force
Copy-Item -LiteralPath Tools/TradeWindTests/MedusaBayCheck.cs -Destination "$stage/Assets/Editor" -Force
$opts = '-batchmode -quit -projectPath "{0}" -buildTarget Win64 -force-d3d11 -executeMethod MedusaBayCheck.Run -bayMode preview -logFile "{0}/test.log"' -f $stage
$run = Start-Process -FilePath $EditorPath -ArgumentList $opts -WindowStyle Hidden -Wait -PassThru
if ($run.ExitCode -ne 0) { throw "Check $stage/test.log" }
```

`preview` 检查下潜、180° 反向观察、俯视和上浮，截图输出到 `output/TradeWind/Medusa`。`film` 还会在临时工程的 `Frames` 中写出 360 帧的完整绕拍，每帧检查镜头是否仍在水下。`build` 生成截图和 Windows 试玩版，`final` 同时生成绕拍、截图和试玩版。构建前请确认目标目录的试玩版已经退出。

## 航行与陆地回归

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
