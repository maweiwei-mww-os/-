# ShaderToy Case Study Standard

这个目录以后新增 ShaderToy 案例时，统一按下面准则落地。

## 目录结构

每个案例使用独立目录，命名格式：

```text
Assets/ShaderToyCases/YYYY-MM-DD_CaseName/
```

每个案例至少包含：

```text
README.md
TECHNICAL_NOTES.md
Shaders/
Materials/
Scenes/
Scripts/
Preview/
```

## 必交付内容

- Unity shader：优先使用 URP full-screen unlit pass。
- Unity material：参数默认值必须能直接看到效果。
- Demo scene：打开场景后可以直接进入 Play Mode 查看。
- Preview image：放在 `Preview/`，方便 Project 窗口快速识别效果。
- README：记录原始 ShaderToy 链接、标题、目标、使用方式。
- Technical notes：总结技术点、函数拆解、参数含义、学习重点和迁移注意事项。

## 技术文档结构

`TECHNICAL_NOTES.md` 建议包含：

1. 案例定位：原作链接、标题、是否为源码移植或参考重现。
2. 效果拆解：画面由哪些层组成。
3. 核心函数：列出 shader 中最值得学习的函数。
4. 数学/图形技术点：例如 SDF、FBM、raymarching、reaction-diffusion、极坐标、后处理等。
5. Unity 迁移点：`iTime`、`iResolution`、`iMouse`、`iChannel` 如何替换。
6. 可调参数：材质参数的作用和建议观察方式。
7. 学习重点：这一天最值得记住的 3-5 个结论。
8. 局限和后续改进：说明哪些地方不是原作源码级还原。

## 验收准则

- 场景、材质、脚本 GUID 引用正确。
- Shader 中保留原始 ShaderToy 链接。
- `git diff --check` 不应有空白错误。
- 只提交本案例相关文件，不混入无关工作区改动。
- 如果无法访问原 ShaderToy 源码，必须在 README 和技术文档里明确写成“参考重现”。
