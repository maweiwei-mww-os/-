# Kobe Studio 球鞋材质实验

在 Unity 2022.3 中打开 `Assets/ShaderLabCourse/Showcase/KobeStudio/KobeStudio.unity`，进入 Play 并点一下 Game 窗口。场景单独运行，不更改《追风号》的章节、存档或启动场景。Windows 版从 `output/KobeStudio/KobeStudio.exe` 启动。

| 按键 | 鞋款与实物参考 | 建议观察的部位 |
| --- | --- | --- |
| 4 | [Kobe 4 Protro Philly，FQ3545-400](https://www.nike.com/sg/launch/t/kobe-4-protro-philly-basketball-shoes-na) | 蓝色漆皮后跟、24 压印、红白鞋带、星纹鞋领、红蓝白外底 |
| 5 | [Kobe 5 Protro Caitlin Clark Indiana Fever，IM3207-400](https://www.nicekicks.com/caitlin-clark-nike-kobe-5-pe-indiana-fever-im3207-400/) | 窄足弓、渐变勾边、金红后跟、前掌内侧红色橡胶 |
| 6 | [Kobe 6 Protro Reverse Grinch，FV4921-600](https://www.nike.com/id/launch/t/kobe-6-protro-reverse) | 鳞片、后跟双凹窗、网状外底、绿色后掌标志 |

左键拖动旋转，右键左右拖动移动主灯，滚轮缩放，空格开关匀速旋转。方向键切款，B 切换背景，R 复位，H 隐藏提示，Esc 退出 Windows 版。切款时保留当前视角和灯光。

| 按键 | 1 | 2 | 3 | 7 | 8 | 9 | 0 |
| --- | --- | --- | --- | --- | --- | --- | --- |
| 视角 | 外侧 | 内侧 | 俯视 | 外底 | 后跟 | 正面 | 斜视 |

## 还原方式和局限

- `Planform.cs` 每隔鞋长的 2% 记录一次外底两条边线，插值得到偏心量和宽度。`Shoe.cs` 沿鞋长生成截面，鞋领内衬与开口共用边界。
- `Sole.cs` 分开描述内外侧起翘与足弓。`Resources/Outsole.hlsl` 在顶点阶段改变底面高度，在片元阶段表现细纹。`Heel.cs` 和 `Lacing.cs` 生成后跟护片、回边、鞋眼、鞋舌与交错鞋带。
- `SampleMaps.cs` 从每款五张商品图提取内外侧面、俯视、后跟和外底材质。运行时使用固定在网格上的贴图与 HLSL 着色。照明、投影、接触暗部和高光会随视角或灯位改变。原照片的一部分光影也会保留在贴图中。
- 每款单鞋做了一个可旋转模型。原图没有提供实物扫描、鞋厂版型或逐点深度。鞋楦截面、鞋舌厚度、鞋内结构、签名位置和沟槽深度仍为估算。正面和斜视图仅供检查造型。

## 从源码还原本地材质

商品图和从中采样的贴图仅保存在本地，仓库包含几何、着色器、采样工具和来源。未准备贴图时场景会提示并使用简化程序材质。准备好贴图的 Windows 版可以直接离线运行。

在 Windows 仓库根目录执行以下命令。第一行读取对应商品图集并生成 12 个本地材质文件，第二行在隔离工程内用 Unity 实际绘制。已有本地商品图时可去掉第一行中的 `-FetchReference`，只执行本地采样。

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

`-Mode preview` 仅输出截图与对照页。`-Mode build` 额外构建 Windows 版。验证工具在 `tmp/KobeTestStudio` 内运行，检查各款切换、相机旋转、灯位、缩放、重复渲染和七个固定视角的画面是否有效。像素检查无法判断与实物的相似程度。

打开 `output/KobeStudio/Compare.html`，按 4、5、6 切款，左右键切换角度。使用“滑动对照”检查轮廓差异。商品图和渲染的机位、焦距与照明有差别。`Study4.png`、`Study5.png`、`Study6.png` 各有七个实机视角，`Details.png` 按代数排列外底、后跟和正面图。
