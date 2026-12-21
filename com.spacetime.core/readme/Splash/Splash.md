# Splash 闪屏模块

## 目标

Splash 是启动流程里的首屏画面，负责在 AppInit 之后按顺序播放健康游戏忠告与发行商 logo。模块只做显示与时序，不参与资源下载或文件替换。正式移动端启用资源热更时，它同时在下方准备启动加载背景与进度面板，但进度面板在 Update 节点开始前保持隐藏。

## 组成

~~~text
Runtime/Scripts/Module/Splash/
  SplashDefine.cs             预制体路径、贴图目录、默认节奏
  SplashPanel.cs              预制体上的面板组件，负责解码贴图与播放
  SplashModule.cs             模块入口，负责加载预制体与状态查询
Runtime/Scripts/Module/Launch/Nodes/
  OpenLaunchShellNode.cs      打开闪屏并等待播完
  CloseLaunchShellNode.cs     首屏组完成后触发淡出
Editor/Scripts/UI/
  SplashPanelPrefabBuilder.cs 重建预制体
~~~

工程侧资源：

~~~text
Assets/Resources/Internal/Splash/SplashPanel.prefab      面板预制体
Assets/Resources/Internal/Launch/LaunchShellBackgroundPanel.prefab 热更启动背景（模板工程提供）
Assets/Resources/Internal/Launch/launch_background.png 启动背景运行时贴图
Assets/Resources/Internal/Launch/ResourceUpdatePanel.prefab 资源更新面板（模板工程提供）
Assets/Resources/Internal/Launch/dr_btn_08.png 与 dr_btn_09.png 进度条运行时 Sprite
Assets/Resources/Internal/Launch/Font/fzhjt.ttf 进度面板运行时中文字体
Assets/UI/BuildAsset/Splash/lingren_sdk_logo_cg2.png     第一张源图（健康游戏忠告）
Assets/UI/BuildAsset/Splash/lingren_base_splash_icon.png 第二张源图（发行商 logo）
Assets/StreamingAssets/                                  构建同步产物，不进版本库
~~~

本地 project 工程里的 Assets/UI 是指向 client/art/ui/Assets/UI 的 junction，但 Jenkins 干净工作区没有这个 junction。运行在 Resources 下的启动背景、进度条 Sprite 与字体必须同时存放在 client/project/Assets/Resources/Internal/Launch，禁止只保留外部 GUID；否则干净构建会丢失纹理引用并使 RawImage 画成白色。

## 启动流程位置

~~~text
AppInit
  ↓
Splash 并行组
  ├─ OpenLaunchShell        打开两段闪屏、服务端启动背景和进度面板
  ├─ SplashGlobalResLoad    首屏全局资源
  └─ DownloadServerConfig   服务器配置
  ↓
两段闪屏播放完成 → 隐藏 SplashPanel，露出 LaunchShellBackgroundPanel
  ↓
TableLoad 节点开始 → ResourceUpdatePanel 显示配表解析数量和当前表名
  ↓
Update 节点开始 → ResourceUpdatePanel 显示检查、下载、重载和预热进度
  ↓
OpenLoginPanel 确认登录界面显示 → CloseLaunchShell 隐藏并销毁启动壳
~~~

OpenLaunchShell 等待两张闪屏播放完成，随后在完成节点中调用 SplashModule.OpenLoadingShell()：隐藏 SplashPanel，激活 sortingOrder 30000 的 Startup 背景与 sortingOrder 31000 的 ResourceUpdatePanel。背景和进度面板在闪屏播放期间保持非激活，既不会从两侧漏出背景，也不会让进度层提前覆盖闪屏。TableLoad、Update、ReloadRes 和 CompileShader 节点发布非 Idle 快照后，进度面板才设置 CanvasGroup 可见。OpenLoginPanel 等待登录界面真正显示后再执行 CloseLaunchShell，避免关闭启动壳时露出黑屏。

## 预制体

根节点 SplashPanel 带 Canvas，sortingOrder 为 30000，覆盖在最上层。Background 用拉伸锚点铺满父节点，Logo 用中心锚点加 pivot 0.5，播放时按贴图实际尺寸 SetNativeSize，所以不管贴图多大都居中显示。

~~~text
SplashPanel（Canvas，1920×1080 设计尺寸）
  ├─ Background（RawImage，白色铺底）
  └─ Logo（RawImage，启动时立即显示首张闪屏贴图）
~~~

面板组件上的序列化字段：

| 字段 | 含义 |
| --- | --- |
| m_RawImageBg | 背景 RawImage |
| m_RawImageLogo | 前景 RawImage |
| m_LogoPaths | 贴图文件名数组，按播放顺序 |
| m_LogoTimes | 每张贴图的停留时长 |

默认配置第一张是 lingren_sdk_logo_cg2.png（健康游戏忠告），启动时直接显示并停留 3.5 秒；随后切换到 lingren_base_splash_icon.png（发行商 logo），停留 2.5 秒。首张不从透明淡入，后续切换与整体关闭各淡入淡出 0.25 秒。

面板实例化后在 Awake 里会把自身 RectTransform 强制铺满父节点，避免预制体挂在根 Canvas 下被驱动成 0 尺寸。

## 贴图读取

贴图不进图集，运行时按路径读原始 png 字节，再用 Texture2D.LoadImage 解码，面板销毁时统一释放。

解析顺序如下。

1. `Application.streamingAssetsPath/<文件名>`
2. `FilePath.streamingAssetsPath/<文件名>`，即安装目录或工程目录旁的 BuildRes

第一条对应打包后的正常读取，第二条对应资源包兜底，贴图被误删时还能从 BuildRes 里读到。

编辑器环境不播放闪屏。SplashModule.Open 在编辑器里直接返回，不加载预制体也不解码贴图，避免每次进入 Play 都多等几秒，这一点和参考工程的 `#if !UNITY_EDITOR` 行为一致。

## 资源更新面板挂载

`SplashModule.Open` 先按固定路径播放 `Internal/Splash/SplashPanel` 的两段闪屏。检查 `LaunchModule.S.isResourceHotUpdateEnabled` 后，热更启用时还会创建 `Internal/Launch/LaunchShellBackgroundPanel` 与 `Internal/Launch/ResourceUpdatePanel`，二者位于闪屏下方或进度层级，待两段闪屏播完后才露出背景。背景或进度预制体缺失时分别记录警告，不阻断启动。

`LaunchShellBackgroundPanel` 复制参考工程 `ShellPanelNew` 的 `frame0.png`，只有一个全屏 `RawImage` 和一个 `AspectRatioFitter`。根节点使用全屏拉伸锚点并挂 `UIBreakSafeArea`，允许向刘海和挖孔两侧扩展；背景原始比例 `2340:1080`，`EnvelopeParent` 让任意屏幕比例都能铺满并裁切。Canvas sortingOrder 为 30000，闪屏为 30500，进度面板为 31000。当前不接入 `login.mp4`、VideoPlayer 或本地视频服务。

Core 只保存通用 `GameObject`，不引用模板工程的面板脚本类型。背景与进度面板在闪屏播放期间保持非激活，`OpenLaunchShell` 节点确认两张闪屏播放完成后调用 `OpenLoadingShell()` 统一切换。面板脚本订阅 `LaunchModule` 快照：更新阶段为 `Idle` 时保持透明且不阻挡交互，进入检查或下载后显示，完成后隐藏，失败时保留遮罩和可重试入口。`SplashModule.Close` 先隐藏面板，`DestroyPanel` 再销毁实例，避免退出启动壳后残留遮罩。

Editor 在 `Open` 开始处直接返回，不会创建背景或资源更新面板。Windows 和其他未注入启用提供器的启动继续使用默认 `SplashPanel`，因此本地程序不访问远端入口、不显示热更状态。

## 构建期同步

PlayerBuilder.BuildWindows 在 BuildPlayer 之前，把 Assets/UI/BuildAsset/Splash 下清单内的 png 复制到 Assets/StreamingAssets 根目录，Unity 会把这些文件原样带进 game_Data/StreamingAssets。复制清单来自 SplashDefine.s_TextureFiles，和预制体上的 m_LogoPaths 共用同一份配置。

同一次构建还会关闭 Unity 内置闪屏，日志里可以看到 Splash=False。

client/project/Assets/StreamingAssets/ 是产物目录，已加入 .gitignore。

## 兜底行为

- 预制体缺失，记录警告并跳过闪屏，启动流程继续。
- 编辑器环境，模块直接跳过，两个启动节点立即完成。
- 单张贴图缺失或解码失败，记录警告并跳过该张，其余照常播放。
- 贴图全部不可用，面板直接标记为已完成，节点立即完成。
- 没有注册 SplashModule 的场景，两个节点都立即完成，单元测试不需要真实内核。

## 替换与重建

替换贴图时改 Assets/UI/BuildAsset/Splash 下的同名 png 即可，文件名要和预制体里的 m_LogoPaths 对应。

调整张数或时长有两种方式。

- 直接在预制体 Inspector 里改 m_LogoPaths 与 m_LogoTimes。
- 改 SplashDefine.s_TextureFiles 与 SplashPanelPrefabBuilder 的时长数组，再执行菜单 ST/工具/重建闪屏预制体。

批处理重建：

~~~text
Unity.exe -batchmode -quit ^
  -projectPath <工程路径> ^
  -executeMethod ST.Core.SplashPanelPrefabBuilder.Create ^
  -logFile <日志路径>
~~~

已发出的 PC 包也可以直接替换 game_Data/StreamingAssets 下的 png，不需要重新出包。

## 尚未覆盖

- 除资源热更外的首屏节点没有独立进度界面；当前只展示 Core 资源更新状态。

