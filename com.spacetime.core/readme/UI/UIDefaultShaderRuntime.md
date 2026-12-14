# UI 默认 Shader 运行时接入

[← 返回 UI 总览](UI.md)

> HTML 阅读版：[UIDefaultShaderRuntime.html](UIDefaultShaderRuntime.html)

> 适用 Unity 2022.3 + URP 14.0.11 + 内嵌 `com.unity.ugui` 1.0.0
> Shader：`SpaceTime/UI/Default`

---

## 一、当前约定

`com.spacetime.core` 只提供 UI 默认 Shader，不再提供 `UIDefault.mat`。默认 Shader 通过运行时修改 UGUI 共享默认材质完成接入，调用链如下：

```text
UIModule.DoInit()
  → UIDefaultShader.Register()
    → Shader.Find("SpaceTime/UI/Default")
      → Graphic.SetDefaultGraphicShader(shader)
        → Graphic.defaultGraphicMaterial
```

| 资源或入口 | 职责 |
|------|------|
| `Shaders/UI/Default/UIDefault.shader` | 提供 `SpaceTime/UI/Default` 实现 |
| `Runtime/Scripts/UI/UIDefaultShader.cs` | 查找 Shader 并调用 `Graphic.SetDefaultGraphicShader` |
| `Runtime/Scripts/UI/Module/UIModule.cs` | 在 `DoInit()` 中注册默认 UI Shader |
| `Editor/Scripts/UI/UIDefaultShaderEditor.cs` | 编辑器加载后延迟注册并刷新 Graphic，使 Scene 与 Game 视图和运行时一致 |
| `com.unity.ugui/Runtime/UI/Core/Graphic.cs` | 保存自定义默认 Shader，并按需创建或更新共享默认材质 |

参考工程 `F:\proj_se\develop\client\project` 同样通过修改 UGUI 默认材质使用的 Shader 接入，不维护独立的默认材质资源。当前包已将这一步收口到 `UIDefaultShader.Register()` 和 `Graphic.SetDefaultGraphicShader`，工程侧不再需要 `CommonResHolder.InitUIDefaultMat()` 一类入口。

---

## 二、材质与 prefab 约定

- `UIDefault.mat` 不属于 core 包，工程侧也不需要创建替代材质。
- UGUI 预制体中 `Image`、`RawImage`、`Text` 等组件的 `m_Material` 保持 `{fileID: 0}`，由默认 Shader 注册统一决定实际 Shader。
- 运行时创建的默认 UI 图元同样不需要额外设置 `material`。
- `TextMeshPro` 继续使用字体资源自带的材质，不参与默认 UI Shader 替换。
- `UIBuilder` 只负责按图集名称重绑 Sprite，不再加载或写入 `UIDefault.mat`。
- 禁止把 `SpaceTime/UI/Default` 加入 `ProjectSettings/GraphicsSettings.asset` 的 `m_AlwaysIncludedShaders`。Always Included Shader 会扩大所有包的包体并增加常驻内存；默认 Shader 应通过正常资源依赖加载。

---

## 三、注册与生命周期

`UIDefaultShader.Register()` 查找 `SpaceTime/UI/Default`，找到后调用：

```csharp
Graphic.SetDefaultGraphicShader(uiShader);
```

UGUI 的共享默认材质按以下规则更新：

1. 注册时尚未创建 `Graphic.defaultGraphicMaterial`，则记录目标 Shader，首次访问默认材质时直接创建。
2. 注册时已经创建内置默认材质，则替换为使用目标 Shader 的自定义材质。
3. 已经使用自定义默认材质时，直接更新其 `shader`。

运行时应在创建 UI 前完成 `UIModule` 初始化。编辑器通过 `[InitializeOnLoadMethod]` 延迟注册，并对当前 Graphic 调用 `SetMaterialDirty()`，保证非运行状态预览一致。

如果 `Shader.Find` 返回 `null`，`UIDefaultShader.Register()` 会记录警告并保留当前默认 Shader。此时应检查 `SpaceTime/UI/Default` 是否被正常加载，不能通过 Always Included Shaders 规避问题。

---

## 四、生效范围

默认 Shader 替换会影响 `m_Material` 为空且继承 `Graphic` 的 UI 组件，包括：

- `Image`
- `RawImage`
- `Text`
- `InputField` 的光标
- 继承 `Graphic` 且未指定独立材质的自定义图形组件

已经显式指定 `Material` 的组件保持自己的材质。`RectMask2D`、`Mask` 若在替换后创建裁剪材质，会复制更新后的默认材质。

---

## 五、验证清单

| 场景 | 期望结果 |
|------|------|
| core 包目录 | 不包含 `UIDefault.mat` 及其 `.meta` |
| UI prefab | 默认图元 `m_Material` 为空，不引用 `UIDefault.mat` |
| `UIBuilder.Prepare` | 日志不再出现“UI 默认材质缺失”，只重绑图集 Sprite |
| 编辑器进入 Play 模式 | `Graphic.defaultGraphicMaterial.shader.name` 为 `SpaceTime/UI/Default` |
| 运行时默认 `Image` | 使用 `SpaceTime/UI/Default`，不回落 `UI/Default` |
| `TextMeshPro` | 继续使用字体资源材质，显示正常 |
| `ProjectSettings/GraphicsSettings.asset` | `m_AlwaysIncludedShaders` 中没有 `SpaceTime/UI/Default` |

---

## 六、常见问题

**为什么删除 `UIDefault.mat`，只改默认 Shader 就够了吗**

UGUI 会为未指定材质的图元共享 `Graphic.defaultGraphicMaterial`。运行时把它的 Shader 替换为 `SpaceTime/UI/Default` 后，所有默认图元都会使用新 Shader，不需要每个 prefab 再引用独立材质。

**为什么不能把 Shader 加入 Always Included Shaders**

Always Included 会让 Shader 无条件进入所有包，并增加包体与常驻内存。默认 Shader 应沿用项目正常的 Shader/资源 Bundle 依赖。

**prefab 已经显式指定了其他材质怎么办**

显式材质优先于默认材质，不受 `UIDefaultShader.Register()` 影响。只有需要单独调节属性或使用其他 Shader 的组件才应配置独立材质。

---

[← 返回 UI 总览](UI.md)
