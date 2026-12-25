# SceneObjLit 运行时关键字配置设计

## 背景

`SceneObjLit.shader` 的 ForwardLit Pass 直接保留了 URP 14 Lit 的完整管线关键字集合。材质关键字与管线关键字相乘后，编辑器和构建阶段需要处理大量 Shader 变体。

项目已有 `LR_SHADER_RUNTIME` 的历史方案：打包前把注释形式的宏临时启用，在运行时分支中用固定宏替代部分 `multi_compile`。`SceneObjLit` 采用相同思想，但使用包自己的宏名 `ST_SHADER_RUNTIME`，且不依赖旧打包器。

## 目标

- 编辑器和运行时统一使用 Forward+ 与同一套能力集，避免场景预览与真机表现不一致。
- 打包 Shader 时由外部打包逻辑启用 `ST_SHADER_RUNTIME`。
- 运行时固定使用 Forward+，降低 ForwardLit 的管线变体数量。
- 支持 Android、iOS 和 Windows，并为移动端与桌面端选择不同的阴影和 SH 配置。
- 保留材质级功能差异，并使用 SRP Batcher，不保留 GPU Instancing 或 DOTS Instancing 变体。

## 非目标

- 本次不实现或修改 Shader 打包器。
- 本次不优化 ShadowCaster、DepthOnly、DepthNormals、GBuffer、Meta 或 Universal2D Pass。
- 本次不把法线、Alpha Clip、自发光等材质关键字改成全局固定宏。
- 本次不迁移参考工程的自定义 LOD CrossFade，继续保留 URP 原生 `LOD_FADE_CROSSFADE`。
- 本次不支持运行时 Light Cookies、DOTS Instancing、SSAO、DBuffer Decal 或 Light Layers。

## 宏入口

在 ForwardLit 的 HLSLPROGRAM 中保留如下标记：

```hlsl
//#define ST_SHADER_RUNTIME 1
```

编辑器中该行保持注释，走完整 URP `multi_compile` 分支。打包器后续负责把它临时替换为：

```hlsl
#define ST_SHADER_RUNTIME 1
```

## ForwardLit 运行时配置

运行时统一定义：

```hlsl
#define _FORWARD_PLUS 1
```

URP 14 的 `Core.hlsl` 会在 `_FORWARD_PLUS` 开启时自动定义 `_ADDITIONAL_LIGHTS` 并禁用 `_ADDITIONAL_LIGHTS_VERTEX`，因此不重复定义 `_ADDITIONAL_LIGHTS`。

Android 和 iOS 使用移动端配置：

```hlsl
#define _MAIN_LIGHT_SHADOWS 1
#define _SHADOWS_SOFT 1
#define _SHADOWS_SOFT_LOW 1
#define EVALUATE_SH_VERTEX 1
```

移动端不定义 `_ADDITIONAL_LIGHT_SHADOWS`。

Windows 使用桌面端配置：

```hlsl
#define _MAIN_LIGHT_SHADOWS_CASCADE 1
#define _ADDITIONAL_LIGHT_SHADOWS 1
#define _SHADOWS_SOFT 1
#define _SHADOWS_SOFT_MEDIUM 1
```

URP 14 的 `Shadows.hlsl` 会根据 `_ADDITIONAL_LIGHT_SHADOWS` 自动定义 `ADDITIONAL_LIGHT_CALCULATE_SHADOWS`，无需重复定义内部宏。Windows 不定义 SH 关键字，使用逐像素 SH。

### Unity defined keywords

运行时沿用参考工程 `LingRen/Scene/SceneObjBaseLit` 的静态场景光照配置，固定定义：

```hlsl
#define DIRLIGHTMAP_COMBINED 1
#define LIGHTMAP_ON 1
#define SHADOWS_SHADOWMASK 1
```

因此 `LIGHTMAP_SHADOW_MIXING`、`SHADOWS_SHADOWMASK`、`DIRLIGHTMAP_COMBINED`、`LIGHTMAP_ON` 这 4 组二进制光照关键字不再参与运行时变体组合，由 16 种收口为 1 种。

项目统一使用全局雾渲染，`SceneObjLit` 的 ForwardLit 不再声明 `multi_compile_fog`，也不保留 `FOG_LINEAR`、`FOG_EXP`、`FOG_EXP2` 材质雾变体。URP 的 `ComputeFogFactor` 与 `MixFog` 在未定义任何雾关键字时编译为无雾计算，不影响全局雾渲染链路。

当前模板仍启用 URP 原生 LOD CrossFade，运行时继续保留 `multi_compile_fragment _ LOD_FADE_CROSSFADE`；只有在项目迁移到参考工程的自定义 CrossFade 链路后，才能移除该变体。

## 编辑器与运行时移除的变体

`ST_SHADER_RUNTIME` 分支不声明以下 ForwardLit 变体；编辑器 `#else` 分支也不再声明其中运行时未支持的能力：

- 主光阴影模式组合。
- 附加光 Vertex/Pixel 组合。
- SH Mixed/Vertex 组合。
- 附加光阴影开关。
- Reflection Probe Blending 和 Box Projection。
- Soft Shadow 质量组合。
- Screen Space Occlusion。
- DBuffer MRT1/MRT2/MRT3。
- Light Cookies。
- Light Layers。
- Forward/Forward+ 组合。
- Dynamic Lightmap。
- Debug Display。
- Rendering Layers 输出。
- Foveated Rendering Keywords。
- GPU Instancing（`INSTANCING_ON`）与 `instancing_options renderinglayer`。
- DOTS Instancing（`DOTS_INSTANCING_ON`）。
- `_ALPHAPREMULTIPLY_ON` 与 `_ALPHAMODULATE_ON` 透明混合关键字变体。
- `_SMOOTHNESS_TEXTURE_ALBEDO_CHANNEL_A` 基础贴图 Alpha 光滑度来源变体。
- `_SURFACE_TYPE_TRANSPARENT` 透明表面关键字变体。
- `LIGHTMAP_SHADOW_MIXING`、`SHADOWS_SHADOWMASK`、`DIRLIGHTMAP_COMBINED`、`LIGHTMAP_ON` 的运行时光照关键字组合。
- 全部材质级雾变体（`FOG_LINEAR`、`FOG_EXP`、`FOG_EXP2`）。

## 继续保留的变体

以下功能按材质、Renderer 或场景变化，运行时仍保留：

- 除 `_ALPHAPREMULTIPLY_ON`、`_ALPHAMODULATE_ON` 外的 `shader_feature_local` 材质关键字。
- `LOD_FADE_CROSSFADE`。

项目统一依赖 SRP Batcher，`SceneObjLit` 的 ForwardLit、ShadowCaster 和 DepthOnly Pass 均不声明 `multi_compile_instancing`、`instancing_options renderinglayer`，也不再引入 `DOTS.hlsl` 的 `DOTS_INSTANCING_ON` pragma。HLSL 中保留的实例宏在未启用相关关键字时编译为空操作。

## 编辑器分支

`ST_SHADER_RUNTIME` 未定义时同样固定 `_FORWARD_PLUS`，只保留平台与场景对象需要的差异关键字：主光阴影/级联、SH 顶点评估、附加光阴影、低/中软阴影、Shadowmask、方向光 Lightmap、Lightmap 和 Debug Display。SSAO、Decal、Light Cookie、Light Layers、反射探针混合/盒投影、屏幕空间主光阴影、动态 Lightmap、Foveated Rendering、Rendering Layers 与 GPU/DOTS Instancing 均不在编辑器中恢复。

## 限制

- 运行时 Renderer 必须使用 Forward+。
- 运行时使用 `SceneObjLit` 的场景对象必须具备方向光烘焙 Lightmap 与 Shadowmask 映射。
- 雾效统一由全局雾链路处理，`SceneObjLit` 不参与材质级 `RenderSettings.fog` 混合。
- 透明表面由 `_Surface` 数值控制输出 Alpha，不再生成透明表面关键字变体；混合状态由手动混合因子和渲染队列配置，不提供 Alpha 预乘或 Alpha 调制模式。
- 光滑度统一取自金属/高光贴图 Alpha 或 `_Smoothness`，不再提供基础贴图 Alpha 通道模式。
- `_SpecularSetup` 同时控制 `_SPECULAR_SETUP` 关键字与金属/高光面板显示，不再维护独立的 `_WorkflowMode` 状态。
- Shader 不再保留 Clear Coat 占位字段与旧版 Standard/Lit 废弃隐藏属性，材质统一使用 `_BaseMap`、`_BaseColor`、`_Smoothness` 等现行属性。
- 运行时不支持 Light Cookies、DOTS Instancing、SSAO、DBuffer Decal、Light Layers 和 Dynamic Lightmap。
- Android/iOS 不支持附加光阴影。
- 修改上述能力时，必须同步更新 `ST_SHADER_RUNTIME` 分支并重新构建 Shader。

## 验证

1. 宏关闭时导入 Shader，确认编辑器分支无编译错误。
2. 临时启用 `ST_SHADER_RUNTIME` 后重新导入，确认运行时分支无编译错误。
3. 检查 ForwardLit 运行时分支不再包含已移除的 `multi_compile`。
4. 确认运行时分支固定定义 `DIRLIGHTMAP_COMBINED`、`LIGHTMAP_ON`、`SHADOWS_SHADOWMASK`，并保留 LOD CrossFade；全部 Pass 不再包含 GPU/DOTS Instancing pragma。
5. 确认 ForwardLit 不再包含 `multi_compile_fog`、`FOG_EXP`、`FOG_EXP2` 或 `FOG_LINEAR` 材质雾变体。
6. 恢复注释形式的宏入口，确保提交状态默认使用编辑器分支。

