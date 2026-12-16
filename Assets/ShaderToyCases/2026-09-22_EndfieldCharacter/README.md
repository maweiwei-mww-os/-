# ASTER / Endfield Character Study

参考文章：[明日方舟：终末地角色渲染（Unity URP）](https://zhuanlan.zhihu.com/p/2010357453523530486)。

这是使用原创程序化角色资产的技术参考重现。角色 ASTER 的网格、虹膜贴图、脸部阴影控制图、光照 Ramp 和环境反射均由本案例生成，不依赖下载模型。它不是游戏官方角色或原作的像素级复刻。

## 运行

- Unity 2022.3.60f1c1，URP 14.0.12，与现有工程一致。
- 打开 `Scenes/EndfieldCharacter_Demo.unity`，点击 Play。
- 菜单 `ShaderToy Cases > Endfield Character > Open Demo` 也可以打开场景。
- Windows 成品位于工程根目录 `Builds/EndfieldCharacter/AsterCharacterStudy.exe`。
- 点击 Play 时，场景脚本启用本案例的 URP 配置；退出 Play 时恢复此前的质量级渲染管线。编辑状态的旧 Built-in 管线不会显示此 URP 材质，最终效果以 Game 运行视图与 Preview 图片为准。不要删除场景中的 `Character Study Controls` 对象。

## 操作

- 拖动空白区域：旋转镜头；滚轮：缩放。
- `F`：全身 / 近景；`Space`：自动旋转主光；`Tab`：隐藏面板；`Esc`：退出成品。
- 右侧面板可以调光源角度、查看基础色 / SDF 光照 / 法线 / 高光，切换描边、SSAO 与调色。

## 内容

- 新版原创全身角色：平滑脸部曲面与一体鼻唇、贴合脸型的眼睛、非对称薄发片、夹克、手指、靴子和配饰。
- 中文查看器：固定侧栏、全身/半身分段切换、光源滑杆、渲染开关和材质分解菜单。支持 1440 x 1080 与 960 x 720 窗口布局。
- 脸部 SDF 阴影、暖色皮肤 Ramp、头发各向异性高光、服装分段漫反射和风格化 GGX 高光。
- 倒壳描边、主光实时阴影、URP SSAO、SH 环境光、环境反射和颜色调整。
- 已保存的角色 Prefab、材质、贴图、网格、渲染配置和示例场景。
- `Editor/CharacterStudyBuilder.cs` 可重新生成所有资产，`Editor/CharacterArt.cs` 定义脸部与发型，`Scripts/CharacterStudy.cs` 提供场景控制，`Scripts/CharacterViewerUI.cs` 创建查看器。

生成菜单会重建并覆盖本案例的生成资产；修改生成参数请编辑 Builder，手工美术调整请复制 Prefab / 材质后操作。

## 边界

这是可交互的静态角色渲染学习案例，没有骨骼蒙皮、动作或布料模拟。脸部控制图为程序化阈值场；头发为实心发束，未实现透明刘海、眼睛多层折射和文章推测的 PRTGI。环境光采用 SH 与手工生成环境反射，不声称复现游戏内部 GI 系统。

详细算法、参数和迁移说明见 [TECHNICAL_NOTES.md](TECHNICAL_NOTES.md)。

## 已执行的验证

- Unity 2022.3.60f1c1 / Windows x64 成品构建成功。
- 成品在 NVIDIA RTX 3050 / D3D11 上执行相机离屏渲染，保存九张截图，包括完整界面及小窗口布局；所有画面通过非空白和粉色错误材质检查。
- 自动触发界面的全身/半身按钮、光照滑杆、材质菜单和 SSAO 开关，验证回调确实改变场景状态。
- 检查已保存网格、场景引用与 Shader 编译结果。新版场景角色总顶点数 107,308（包括描边重复绘制）。
- 工程原有的三个资源检查工具使用 UnityEditor API，额外添加了 `Assets/Scripts/Check/AssetChecks.Editor.asmdef`，使它们只在编辑器中编译，解决 Windows 构建阻塞。
