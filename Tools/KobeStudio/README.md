# Kobe Studio 球鞋材质实验

在 Unity 打开 `Assets/ShaderLabCourse/Showcase/KobeStudio/KobeStudio.unity`，进入 Play 并点一下 Game 窗口。场景单独运行，不修改《追风号》的章节、存档和启动场景。

| 快捷键 | 鞋款和实物参考 | 本次重点 |
| --- | --- | --- |
| 4 | [Kobe 4 Protro Philly，FQ3545-400](https://www.nike.com/my/launch/t/kobe-4-protro-philly-basketball-shoes-na) | 蓝色分区、红白鞋带、星纹鞋领和白色飞线 |
| 5 | [Kobe 5 Protro Caitlin Clark Indiana Fever，IM3207-400](https://www.nicekicks.com/caitlin-clark-nike-kobe-5-pe-indiana-fever-im3207-400/) | 午夜蓝拼接、红色鞋带、黄红渐变勾边和后跟 |
| 6 | [Kobe 6 Protro Reverse Grinch，FV4921-600](https://www.nike.com/tw/launch/t/kobe-6-protro-reverse) | 亮红鳞片、黑勾、电光绿鞋带 |

左键拖动旋转鞋子，上下拖到极限可以俯视或查看外底。右键左右拖动改变灯光方向。滚轮缩放，空格开关匀速旋转，方向键切款，R 复位，H 隐藏操作提示。Windows 版按 Esc 退出。三款沿用相同视角和灯光，便于切换比较。

## 按图做材质

概念图是造型和灯光参考。程序运行时用数学曲线构建网格和材质，不加载参考照片。鞋楦宽度、领口、内侧和底纹由侧视资料估算，后跟签名等细节未复原。这里没有实物扫描或鞋厂版型数据。

1. 在 `Shoe.cs` 中把总长归一化为 1，从鞋头到后跟采样截面。鞋底沿 `Rim` 贴合，鞋带沿 `Upper` 找到两侧鞋眼。转到顶视角可以看清鞋带在交叉处的高低差。
2. `Insignia.cs` 用三次贝塞尔曲线描述勾形轮廓，在运行时生成距离场。5 代只给边缘着色，6 代先计算鳞片，再让同一套凹凸跨过黑勾。试着只转动右键灯光，观察勾内和勾外的亮点。
3. `Resources/Surface.hlsl` 的 `snake` 给每个鳞片单元一个中心偏移和边缘坡度。`emboss` 根据屏幕相邻像素的位置差、高度差求表面斜率，用它扰动法线。改变 `crimson` 里的高度系数会改变反光，鞋的最外轮廓仍由网格决定。
4. `Resources/KobeForm.shader` 分别从灯光和观察者方向绘制深度，再计算阴影、局部接触暗部和柔光箱反射。地面阴影用足迹近似。停止自动旋转后，视角和光照不变时复用已渲染的画面。

## 后台验证

在仓库根目录使用 PowerShell 调用本机安装的编辑器。将下方路径换成实际路径可在其他电脑运行。

```powershell
& ./Tools/KobeStudio/Test-KobeStudio.ps1 -Editor 'D:/unityeditor2/2022.3.60f1c1/Editor/Unity.exe' -Mode preview
```

测试使用 `tmp/KobeTestStudio` 临时工程，将 Unity GPU 输出写入 `output/KobeStudio`。三款使用统一灯位，保存侧面图、斜视图和检查视图。程序分别改变角度、灯光、缩放并检测像素差，再回到原始参数检查稳定性。`-Mode build` 通过检查后额外构建 Windows 版。
