# Kobe Studio 球鞋材质实验

在 Unity 2022.3 中打开 `Assets/ShaderLabCourse/Showcase/KobeStudio/KobeStudio.unity`，进入 Play 并点一下 Game 窗口。场景单独运行，不更改《追风号》的章节、存档或启动场景。Windows 版从 `output/KobeStudio/KobeStudio.exe` 启动。

| 按键 | 鞋款与实物参考 | 建议观察的部位 |
| --- | --- | --- |
| 4 | [Kobe 4 Protro Philly，FQ3545-400](https://www.nike.com/sg/launch/t/kobe-4-protro-philly-basketball-shoes-na) | 蓝色漆皮后跟、24 压印、红白鞋带、星纹鞋领、红蓝白外底 |
| 5 | [Kobe 5 Protro Caitlin Clark Indiana Fever，IM3207-400](https://www.nicekicks.com/caitlin-clark-nike-kobe-5-pe-indiana-fever-im3207-400/) | 窄足弓、渐变勾边、金红后跟、前掌内侧红色橡胶 |
| 6 | [Kobe 6 Protro Reverse Grinch，FV4921-600](https://www.nike.com/id/launch/t/kobe-6-protro-reverse) | 鳞片、后跟双凹窗、网状外底、绿色后掌标志 |

左键拖动旋转，右键左右拖动移动主灯，滚轮缩放，空格开关匀速旋转。方向键切款，B 切换背景，R 复位，H 隐藏提示，Esc 退出 Windows 版。切款时保留当前视角和灯光。按 F 看鞋头斜俯视，按 G 看后跟斜俯视。

| 按键 | 1 | 2 | 3 | 7 | 8 | 9 | 0 |
| --- | --- | --- | --- | --- | --- | --- | --- |
| 视角 | 外侧 | 内侧 | 俯视 | 外底 | 后跟 | 正面 | 斜视 |

## 还原方式和局限

- `Planform.cs` 每隔鞋长的 2% 记录一次外底两条边线，插值得到偏心量和宽度。`Shoe.cs` 按款式指定前掌截面、内侧中底高度、足弓上方的鞋面宽度和后跟倾角。鞋领内衬与开口共用边界。
- `Sole.cs` 分开描述内外侧起翘与足弓。`Resources/Outsole.hlsl` 在顶点阶段改变底面高度，在片元阶段表现细纹。`Heel.cs` 和 `Lacing.cs` 生成后跟护片、回边、鞋眼、鞋舌与交错鞋带。
- `Scutes.cs` 沿 6 代鞋面弧长排列独立凸片。每片有圆角、凸缘和缓坡，`Surface.hlsl` 用同一层黑色印刷遮罩给底布和凸片着色。4、5 代使用连续的鞋头包边，分别计算孔径、间距和表面光泽。
- `SampleMaps.cs` 从每款五张商品图提取内外侧面、俯视、后跟、侧墙和外底材质。运行时使用固定在网格上的贴图与 HLSL 着色。照明、投影、接触暗部和高光会随视角或灯位改变。原照片的一部分光影也会保留在贴图中。
- 每款单鞋做了一个可旋转模型。原图没有提供实物扫描、鞋厂版型或逐点深度。鞋楦截面、鞋舌厚度、鞋内结构、签名位置和沟槽深度仍为估算。正面和斜视图仅供检查造型。

## 从源码还原本地材质

商品图和从中采样的贴图仅保存在本地，仓库包含几何、着色器、采样工具和来源。未准备贴图时场景会提示并使用简化程序材质。准备好贴图的 Windows 版可以直接离线运行。

在 Windows 仓库根目录执行以下命令。第一行读取对应商品图集并生成 15 个本地材质文件，第二行在隔离工程内用 Unity 实际绘制。已有本地商品图时可去掉第一行中的 `-FetchReference`，只执行本地采样。

```powershell
& ./Tools/KobeStudio/Prepare-Study.ps1 -FetchReference
& ./Tools/KobeStudio/Test-KobeStudio.ps1 -Editor 'D:/unityeditor2/2022.3.60f1c1/Editor/Unity.exe' -Mode build
```

也可以通过 `-ReferenceRoot` 指定对应的本地图集目录。网页对照使用默认的 `tmp/KobeReferences/views`。图片按下表命名，保存为方形 JPG。采样坐标与表中的原图尺寸和裁切一致。

| 款式 | 外侧 | 内侧 | 俯视 | 外底 | 后跟 | 边长 |
| --- | --- | --- | --- | --- | --- | --- |
| 4 | 4-0.jpg | 4-2.jpg | 4-3.jpg | 4-1.jpg | 4-4.jpg | 1440 |
| 5 | 5-1.jpg | 5-2.jpg | 5-3.jpg | 5-7.jpg | 5-5.jpg | 1080 |
| 6 | 6-0.jpg | 6-2.jpg | 6-3.jpg | 6-1.jpg | 6-4.jpg | 1440 |

## 查看结果

`-Mode preview` 仅输出截图与对照页。`-Mode build` 额外构建 Windows 版。验证工具在 `tmp/KobeTestStudio` 内运行，检查各款切换、相机旋转、灯位、缩放、重复渲染和九个固定视角的画面是否有效。像素检查无法判断与实物的相似程度。

打开 `output/KobeStudio/Compare.html`，按 4、5、6 切款，左右键切换角度。使用“滑动对照”检查轮廓差异。商品图和渲染的机位、焦距与照明有差别。`Study4.png`、`Study5.png`、`Study6.png` 各有七个实机视角，`Details.png` 按代数排列外底、后跟和正面图。

`Fit.png` 的左列为 F 视角，右列为 G 视角。对照页支持同时查看三款。生成同角度、同灯位的 18 秒无声视频时，在上面的测试命令末尾加 `-Encoder` 和本机支持 libx264 的 FFmpeg 可执行文件路径。输出的 `Turntable.mp4` 为 1280 × 1920、24 帧每秒。前 12 秒环绕一周，后 6 秒查看鞋面和鞋底。

## 轮廓复核

保持素材、镜头与输出尺寸一致，运行下列命令。可向测量工具传入保存了另一版 `Study4.png` 到 `Study6.png` 的目录，或追加 `--samples` 检查每个采样点。

```powershell
& "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /r:System.Drawing.dll /optimize+ /out:tmp\MeasureKobeViews.exe Tools\KobeStudio\MeasureViews.cs
& ./tmp/MeasureKobeViews.exe
```

`MeasureViews.cs` 使用图像边缘的颜色阈值提取轮廓，输出平均绝对偏差和最大有符号偏差，单位是鞋长的千分之一。内外侧各比较鞋面顶部和前掌下沿，俯视比较鞋宽，后视比较不同高度的宽度。每款共 350 个位置。高光、地面阴影、软质鞋舌姿态、镜头透视以及照片里的左右脚选择都会影响读数。数据适用于比较各版几何的投影变化，不代表材质相似度或真实毫米尺寸。

实拍视频入口收录了 [4 代费城与 6 代反转青蜂侠同场对比](https://www.youtube.com/watch?v=qkts2ClkqyM&t=53s) 和 [5 代克拉克评测](https://www.youtube.com/watch?v=ZKM7GLOanAQ&t=96s)。视频由原网站提供，离线渲染不读取视频。
