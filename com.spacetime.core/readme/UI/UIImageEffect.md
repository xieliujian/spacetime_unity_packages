# UIImageEffect UI 组合特效

[← 返回 UI 总览](UI.md)

> 适用 Unity 2022.3 + URP 14.0.11 + 内嵌 `com.unity.ugui` 1.0.0
> Shader：`SpaceTime/UI/ImageEffect`
> 命名空间：`ST.Core.UI`

---

## 一、能力概览

`UIImageEffect` 是接入到 `com.spacetime.core` 的 UGUI 图像组合特效。它由参考工程的
`AllIn1SpriteShader` 和 `UIDynamicEffectWarp` 改造而来，移除了旧工程的 `LRModify`、
`SoulEngine`、`GameWorld` 和代码生成依赖。

当前实现包含以下内容：

| 项目 | 数量或约定 |
|------|-------------|
| Shader 名 | `SpaceTime/UI/ImageEffect` |
| 效果开关 | 46 项，由 `UIImageEffect` 运行时逐项控制 |
| 材质属性 | 172 项带索引的效果属性，另有 8 项渲染与隐藏控制属性 |
| 本地关键字 | 64 个 `shader_feature_local` |
| 全局关键字 | 4 个 `shader_feature`，供图集、预乘和 Billboard 模式使用；动态材质固定启用 `ATLAS_ON` |
| UGUI 裁剪 | `UNITY_UI_CLIP_RECT` 软裁剪 |
| 顶点/片元入口 | `UIImageEffectVertex` / `UIImageEffectFragment` |
| 结构体 | `UIImageEffectAttributes` / `UIImageEffectVaryings` |
| 材质面板 | `ST.Core.Editor.UI.UIImageEffectMaterialInspector` |

Shader 名为 `SpaceTime/UI/ImageEffect`，不会和 `SpaceTime/UI/Default` 或 Unity 内置
`UI/Default` 重名。

---

## 二、目录与职责

```text
com.spacetime.core/
├── Shaders/UI/ImageEffect/
│   ├── UIImageEffect.shader
│   ├── UIImageEffectInput.hlsl
│   ├── UIImageEffectForwardPass.hlsl
│   └── UIImageEffectFunctions.hlsl
├── Textures/UI/ImageEffect/
│   ├── seamlessNoise.png
│   ├── fire2.png
│   ├── rainbow.png
│   └── palette-downwell.png
├── Runtime/Scripts/UI/Effect/ImageEffect/
│   ├── UIImageEffect.cs
│   ├── UIImageEffect_Config.cs
│   ├── UIImageEffect_Override.cs
│   ├── UIImageEffectMaterialPool.cs
│   ├── UIImageEffectAtlasUv.cs
│   └── UIImageEffectRandomSeed.cs
└── Editor/Scripts/UI/ImageEffect/
    ├── UIImageEffectMaterialInspector.cs
    ├── UIImageEffectMaterialInspector_Effects.cs
    └── UIImageEffectGradientDrawer.cs

project/
└── Assets/Shaders/UI/
    ├── ShaderContainer.prefab
    └── UIImageEffectVariants.shadervariants
```

| 文件 | 职责 |
|------|------|
| `UIImageEffect.shader` | 声明材质属性、关键字、单 Pass 和自定义 Inspector |
| `UIImageEffectInput.hlsl` | 按关键字声明参数、贴图、UGUI 裁剪参数和实例化随机种子 |
| `UIImageEffectForwardPass.hlsl` | 实现顶点变换、UV 处理、像素效果链和 UGUI 裁剪 |
| `UIImageEffectFunctions.hlsl` | 模糊、随机数、范围映射等公共 HLSL 函数 |
| `project/Assets/Shaders/UI/UIImageEffectVariants.shadervariants` | 工程侧变体集合，收集 46 项单效果、常用组合和运行时图集归一化变体 |
| `UIImageEffect.cs` | 生命周期、`IMaterialModifier`、动态材质切换、Shader 注册与公开接口 |
| `UIImageEffect_Config.cs` | 46 项效果的序列化字段、公开属性、关键字和属性 ID |
| `UIImageEffect_Override.cs` | 把已启用效果写入动态材质 |
| `UIImageEffectMaterialPool.cs` | 按模板恢复并复用动态材质，最多缓存 32 个实例 |
| `UIImageEffectAtlasUv.cs` | 为 SpriteRenderer 或手动材质写入图集 UV 范围 |
| `UIImageEffectRandomSeed.cs` | 为相同 Shader 的不同节点写入独立随机相位 |
| `UIImageEffectMaterialInspector*.cs` | 在材质 Inspector 中绘制 172 项效果属性 |
| `UIImageEffectGradientDrawer.cs` | 编辑并保存 `[UIImageEffectGradient]` 渐变贴图 |

---

## 三、46 项效果

| 效果 | 中文说明 | 效果 | 中文说明 |
|------|----------|------|----------|
| Glow | 发光与辉光叠加 | Fade | 溶解淡出与燃烧边缘 |
| Outline | 外描边 | Alpha Outline | 基于透明度的外发光 |
| Inner Outline | 内描边 | Gradient & Radial Gradient | 四色渐变与径向渐变 |
| Color Swap | 按遮罩图替换颜色通道 | Hue Shift | HSV 色相、饱和度与亮度调整 |
| Change 1 Color | 按容差替换指定颜色 | Color Ramp | 按亮度映射色带 |
| Hit Effect | 受击发光 | Negative | 反色 |
| Pixelate | 像素化 | GreyScale | 灰度与着色 |
| Posterize | 色调分离 | Blur | 3×3 或 16×16 模糊 |
| Motion Blur | 方向动态模糊 | Ghost | 残影与透明化 |
| Hologram | 全息扫描条纹 | Chromatic Aberration | RGB 色散 |
| Glitch | 故障横向切片 | Flicker | 透明度闪烁 |
| Shadow | 投影 | Shine | 斜向扫光 |
| Contrast & Brightness | 对比度与亮度 | Overlay Texture | 叠加滚动贴图 |
| Alpha Cutoff | 透明度硬裁切 | Alpha Round | 按透明度阈值进行硬边裁剪 |
| Hand Drawn | 手绘抖动 | Grass Movement / Wind | 草摆与风动 |
| Wave | 方向正弦波动 | Round Wave | 中心扩散波纹 |
| Rect Size | 缩放矩形采样范围 | Offset UV | UV 偏移 |
| Clipping / Fill Amount | 四边裁剪与填充 | Radial Clipping | 扇形裁剪与径向填充 |
| Texture Scroll | 主贴图滚动 | Zoom | UV 缩放 |
| Distortion | 噪声 UV 扰动 | Warp Distortion | 周期波 UV 扭曲 |
| Twist | 中心扭转 | Rotate | UV 旋转 |
| Polar Coordinates | 极坐标映射 | Fish Eye | 鱼眼折射 |
| Pinch | 中心挤压 | Shake | 周期 UV 抖动 |

Shader 同时保留 `CHANGECOLOR2_ON`、`CHANGECOLOR3_ON`、`OUTBASE8DIR_ON`、
`OUTBASEPIXELPERF_ON`、`GRADIENT2COL_ON`、`RADIALGRADIENT_ON` 等子模式关键字，供材质资源或
`ShaderVariantCollection` 组合使用。

---

## 四、打包与运行时注册

```text
ShaderBuilder 扫描 core 包与 project 容器目录
  → 收集 core Shader 与 project ShaderVariantCollection
    → 更新 project/Assets/Shaders/UI/ShaderContainer.prefab
      → 打入 depend/shader_ui.assetbundle

UIModule.DoInit()
  → UIDefaultShader.Register(m_ResourceLoad)
    → ShaderContainer.FindShader("SpaceTime/UI/Default")
      → Graphic.SetDefaultGraphicShader(...)
    → ShaderContainer.FindShader("SpaceTime/UI/ImageEffect")
      → UIImageEffect.RegisterShader(...)

UIImageEffect.RefreshEffect()
  → UGUI 调用 GetModifiedMaterial(baseMaterial)
    → 从 Image 原材质或 baseMaterial 选择模板
      → 从材质池获取动态 Material 并恢复模板属性
    → 固定启用 ATLAS_ON，归一化 UGUI 图集 Sprite UV
    → 按 46 项开关写入关键字与参数
```

`UIModule.DoClose()` 调用 `UIDefaultShader.Reset()` 时，会同时调用
`UIImageEffect.ResetRegisteredShader()`，避免卸载 UI Shader Bundle 后残留旧引用。

编辑器模式和未经过 `ShaderContainer` 注册的场景会由 `Shader.Find` 回退查找
`SpaceTime/UI/ImageEffect`。正式 Bundle 运行时应由上述注册流程注入引用。

`UIImageEffectVariants.shadervariants` 保存在 project 工程的
`Assets/Shaders/UI/`，不随 core 包维护。`ShaderBuilder` 从 project 容器目录收集
`ShaderVariantCollection` 并打入 UI Bundle。当前集合收集 46 项单效果、运行时图集归一化
组合和若干常用叠加组合，并覆盖运行时字段控制的 8 个子关键字。新增效果组合时，应把组合
加入 project 中的集合，或保存带有关键字的材质资源，确保对应变体进入包体。

---

## 五、接入 UGUI Image

在 Prefab 的 `Image` 节点上预挂 `UIImageEffect`。组件不会在运行时创建节点或组件，符合 UI
预制体静态结构规则。

```csharp
using ST.Core.UI;
using UnityEngine;

public sealed class UIImageEffectExample : MonoBehaviour
{
    [SerializeField] UIImageEffect m_ImageEffect;

    public void PlayHitEffect()
    {
        m_ImageEffect.hitEffectEnabled = true;
        m_ImageEffect.hitEffectColor = Color.white;
        m_ImageEffect.hitEffectGlow = 5f;
        m_ImageEffect.hitEffectBlend = 1f;
        m_ImageEffect.RefreshEffect();
    }
}
```

组件在 `Update` 中自动刷新已启用效果。动画代码改动开关或参数后，可以立即调用
`RefreshEffect()`。关闭全部效果或禁用组件后会归还动态材质，Image 的序列化材质始终保持
原值，UGUI 绘制时通过 `IMaterialModifier` 返回原材质或动态效果材质。

常用接口：

| 接口 | 用途 |
|------|------|
| `RegisterShader(Shader)` | 注入从 Bundle 加载的 ImageEffect Shader |
| `ResetRegisteredShader()` | 清理静态 Shader 引用 |
| `GetModifiedMaterial(Material)` | 向 UGUI 返回当前使用的动态材质或传入材质 |
| `SetRandomSeed(float)` | 暂存节点随机相位，并在动态材质创建或重建后恢复 |
| `RefreshEffect()` | 立即同步当前开关与参数 |
| `AnyKeywordEnabled()` | 判断是否至少启用一项效果 |
| `GetEnabledKeywords(List<string>)` | 获取当前启用的关键字，写入调用方容器 |
| `GetShaderKeyword(string)` | 把旧版字段名映射为 Shader 关键字 |
| `effectMaterial` | 读取当前动态材质，供调试或动画代码查看 |

动态材质优先复制 `Image.material` 或 UGUI 传入的基础材质，再补齐组件当前启用的效果参数。
因此模板材质上的混合模式、深度、剔除和高级子模式配置会被保留。以下运行字段会同步其对应
子关键字：`glowTex`、`onlyInnerOutline`、`gradIsRadial`、`colorRampOutline`、
`greyscaleOutline`、`posterizeOutline`、`blurHD` 和 `grassManualToggle`。

`UIImageEffectAtlasUv` 用于 SpriteRenderer 或不由 `UIImageEffect` 管理的手动材质。挂有
`UIImageEffect` 时会由 `OverrideCom()` 自动写入当前 Sprite 的 `_MinXUV`、`_MaxXUV`、
`_MinYUV` 和 `_MaxYUV`；独立的 `UIImageEffectAtlasUv` 单次刷新会延后到 `LateUpdate`，
确保动态材质已经创建。

两条图集 UV 路径统一使用 `UnityEngine.Sprites.DataUtility.GetOuterUV`，可兼容打包 Sprite
Atlas，并避免直接访问 tightly packed Sprite 的 `textureRect`。

`UIImageEffectAtlasUv` 的 `m_UseMaterialInstanceIfPossible` 默认开启。运行时未挂
`UIImageEffect` 时，会为 SpriteRenderer 或 Image 创建私有材质实例，避免多个节点共享材质
资产而互相覆盖图集 UV；关闭该选项会直接写入当前材质。

`UIImageEffectRandomSeed` 可为 Renderer 属性块或 UGUI 最终渲染材质写入 `_RandomSeed`。
Renderer 路径会先读取并保留已有属性块内容；UGUI Image 使用默认共享材质且未启用
`UIImageEffect` 时会报错。节点种子会在启用期间缓存，组件重新启用或 ImageEffect 动态材质
重建后自动恢复，也可以通过 `RefreshRandomSeed()` 主动重写。

---

## 六、UGUI 裁剪与材质注意事项

- Shader 支持 `RectMask2D` 的 `UNITY_UI_CLIP_RECT` 软裁剪。使用遮罩时，遮罩节点和 Image
  之间不能跳过必要的 `MaskableGraphic` 层级。
- `UIImageEffect` 通过 `IMaterialModifier` 返回组件独占的动态材质，不修改 Prefab 上 Image
  的序列化材质引用，也不会把动态材质写进场景或 Prefab。
- 需要复用同一套效果的多个节点，可以在材质资产中配置相同关键字，并挂载
  `UIImageEffectRandomSeed` 打散随机动画相位。
- 材质面板 `ST.Core.Editor.UI.UIImageEffectMaterialInspector` 用于编辑共享材质；运行时组件
  面板用于控制挂载节点自己的效果开关和参数。
- 不要把 `SpaceTime/UI/ImageEffect` 加入 `GraphicsSettings.asset` 的
  `m_AlwaysIncludedShaders`，应通过 UI Shader Bundle 和资源引用加载。

---

## 七、验证清单

| 场景 | 期望结果 |
|------|----------|
| Shader 导入 | 名称为 `SpaceTime/UI/ImageEffect`，没有编译错误 |
| 灰度 | 开启灰化后只输出指定亮度与着色 |
| 描边 | 外描边、内描边和仅描边子模式正常 |
| 换色 | Change Color、HSV、Color Ramp 生效 |
| 受击与扫光 | 受击高亮和 Shine 透明区域显示正常 |
| 组合效果 | 纹理变形、模糊、像素化可叠加且可全部关闭 |
| 全部关闭 | Image 恢复原材质，动态材质归还池 |
| 动态材质复用 | 上一节点的贴图和参数被模板恢复，不串到下一节点 |
| 随机相位恢复 | 关闭再开启效果后同一节点不会与其它节点重新同步 |
| 编辑模式保存 | Prefab 中 Image 仍引用原始材质，没有 Missing 动态材质 |
| `RectMask2D` | 裁剪边缘与软裁剪过渡正常 |
| 图集 Sprite | 打包 Atlas 与 tight packing 下 `_MinXUV` 等范围正确，不采到图集外像素 |
| 私有材质实例 | 多个节点共享同一源材质时，运行时图集 UV 不互相覆盖 |
| ShaderContainer | UI 容器包含 ImageEffect Shader，运行时注册成功 |
| ShaderVariantCollection | project 的 `Assets/Shaders/UI/UIImageEffectVariants.shadervariants` 被打入 UI Bundle |
| 模块关闭 | `UIDefaultShader.Reset()` 清理静态 ImageEffect Shader 引用 |

---

## 八、来源与后续维护

Shader 行为与参数布局来自参考工程已有的 AllIn1SpriteShader 集成版本，文件名、Shader 名、
入口函数、结构体和 Editor 命名空间已统一到 SpaceTime 规范。参考工程本地包配置未提供明确
许可证字段，正式对外发布前需要补齐上游授权确认。

修改 Shader 属性顺序时，需要同步修改
`UIImageEffectMaterialInspector.cs`、`UIImageEffectMaterialInspector_Effects.cs` 和
`UIImageEffect_Config.cs` 中的索引与属性 ID。新增效果时应同时补齐运行时开关、关键字、
材质写入方法、变体和本文档。

---

[← 返回 UI 总览](UI.md)
