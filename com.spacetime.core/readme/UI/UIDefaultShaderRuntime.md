# UI 默认 Shader 接入

[← 返回 UI 总览](UI.md)

> HTML 阅读版：[UIDefaultShaderRuntime.html](UIDefaultShaderRuntime.html)
> 适用 Unity 2022.3 + URP 14.0.11 + 内嵌 `com.unity.ugui` 1.0.0
> Shader：`SpaceTime/UI/Default`

---

## 一、当前约定

UI 默认 Shader 不创建 `UIDefault.mat`，也不修改 prefab 的材质引用。UI prefab 保持：

```yaml
m_Material: {fileID: 0}
```

默认 Shader 的接入链路如下：

```text
Shader 打包
  → 按大类刷新 project/Assets/Shaders/<大类>/ShaderContainer.prefab
    → 生成 depend/shader_<大类>.assetbundle

UI 运行
  → UIModule.DoInit()
    → 从 depend/shader_ui.assetbundle 加载 UI/ShaderContainer
      → FindShader("SpaceTime/UI/Default")
        → Graphic.SetDefaultGraphicShader(shader)
```

---

## 二、ShaderContainer

project 工程按四个大类分别维护一个 `ShaderContainer.prefab`：

| 大类 | 容器路径 | Bundle |
|------|------|------|
| Character | `Assets/Shaders/Character/ShaderContainer.prefab` | `depend/shader_character.assetbundle` |
| Particle | `Assets/Shaders/Particle/ShaderContainer.prefab` | `depend/shader_particle.assetbundle` |
| Scene | `Assets/Shaders/Scene/ShaderContainer.prefab` | `depend/shader_scene.assetbundle` |
| UI | `Assets/Shaders/UI/ShaderContainer.prefab` | `depend/shader_ui.assetbundle` |

每个容器保存本大类的 `Shader[]` 与 `ComputeShader[]`。容器 prefab 与 `ShaderVariantCollection` 由 project 工程持有，保存在模板仓库的 `client/project/Assets/Shaders/`，core 包只保留 Shader 源码。

`ShaderBuilder.Prepare()` 从 `SHADER_CONTAINER_OUTPUT_ROOT` 读取 project 容器根目录，默认 `Assets/Shaders`，再调用 `ShaderContainerBuilder.RefreshAll()`：

1. 扫描 core 包中每个大类目录下的 Shader 与 ComputeShader。
2. 更新 project 对应 `Assets/Shaders/<大类>/ShaderContainer.prefab` 的序列化数组。
3. 保留已有 prefab 根节点与组件 ID，避免无意义差异。
4. ShaderBuilder 将容器、Shader 与 project 中的 `ShaderVariantCollection` 放入同一大类 Bundle。

---

## 三、运行时注册

`UIModule.DoInit()` 调用：

```csharp
UIDefaultShader.Register(m_ResourceLoad);
```

注册器执行：

```text
LoadResourceSync(
  "depend/shader_ui.assetbundle",
  "ShaderContainer",
  ResourceType.GameObject)
→ ShaderContainer.FindShader("SpaceTime/UI/Default")
→ Graphic.SetDefaultGraphicShader(shader)
```

`Graphic.defaultGraphicMaterial` 是 UGUI 静态共享材质，因此每个 Shader 加载生命周期只需要成功执行一次。后续创建的所有默认 Graphic 会共享更新后的 Shader。

`UIModule.DoClose()` 调用 `UIDefaultShader.Reset()`，在 Shader Bundle 卸载前恢复原默认 Shader。

---

## 四、编辑器预览

`UIDefaultShaderEditor` 在编辑器加载后：

1. 使用 `AssetDatabase.LoadAssetAtPath<Shader>()` 加载 core Shader。
2. 调用 `UIDefaultShader.RegisterShader()`。
3. 刷新 Canvas 与 SceneView。

编辑器脚本只用于预览，不进入播放器运行时。

---

## 五、生效范围

运行时注册影响所有未指定 `Material` 的 UGUI `Graphic`：

- `Image`
- `RawImage`
- `Text`
- `InputField` 光标
- `RaycastArea` 等自定义 Graphic

`TextMeshProUGUI` 使用字体资源材质，不经过 UGUI 默认材质替换。

显式指定其他材质的组件保持自身材质。

---

## 六、Always Included Shaders

禁止把 `SpaceTime/UI/Default` 加入 `ProjectSettings/GraphicsSettings.asset` 的 `m_AlwaysIncludedShaders`。

Shader 通过 `ShaderContainer` 与对应大类 Bundle 正常加载，避免扩大包体和常驻内存。

---

## 七、Windows 资源验证

Windows 资源构建按顺序执行：

1. `spacetime_template_Windows_Res_Shader`
2. `spacetime_template_Windows_Res_UI`

Shader 阶段输出应包含四个大类 Bundle。UI 的 `builds.txt` 应包含：

```text
depend/shader_character.assetbundle
  ShaderContainer.prefab

depend/shader_particle.assetbundle
  ShaderContainer.prefab

depend/shader_scene.assetbundle
  ShaderContainer.prefab

depend/shader_ui.assetbundle
  UIDefault.shader
  UIImageEffect.shader
  UIImageEffectVariants.shadervariants
  ShaderContainer.prefab
```

---

## 八、验证清单

| 场景 | 期望结果 |
|------|------|
| 工程材质 | 不包含 `UIDefault.mat` |
| UI prefab | `m_Material: {fileID: 0}` |
| ShaderContainer | 每个大类一个 prefab，位于 project 的 `Assets/Shaders/` |
| core 包 | 不包含 `ShaderContainer.prefab` 生成物 |
| 打包准备 | 自动刷新容器并保持 ID 稳定 |
| 运行时 | 从 UI ShaderContainer 找到 `SpaceTime/UI/Default` |
| 注册次数 | Shader 加载生命周期内一次 |
| 关闭模块 | 恢复注册前默认 Shader |
| TMP 文本 | 使用字体资源材质 |
| Always Included Shaders | 不包含 `SpaceTime/UI/Default` |

---

[← 返回 UI 总览](UI.md)
