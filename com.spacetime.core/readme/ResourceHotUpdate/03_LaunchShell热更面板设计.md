# LaunchShell 热更面板设计

> 状态：Core 状态快照、Update 节点订阅转发与重试入口、配置表重载与 Shader 预热阶段，以及 LaunchShell 静态展示面板已实现。面板脚本和 prefab 位于模板工程，`art/ui` 保留静态来源与构建器；Editor、Windows 和未启用热更的启动不创建面板。

## 定位

资源更新发生在进入登录面板之前。启动流程中资源检查、下载、校验、重载和失败重试的状态由 `LaunchShell` 阶段的热更面板统一展示。

下载面板和 `LoginFormalPanel` 左下角使用同一版本文本，格式为 `v<客户端版本>  r<包内版本>-<当前生效版本>`，例如包内 `13`、当前生效 `14` 时显示 `v0.0.53  r13-14`。服务器发布新版本、入口解析出目标版本后临时追加 ` sr:<目标版本>`，例如目标 `15` 时显示 `v0.0.53  r13-14 sr:15`；更新完成生效版本变成 `15` 后恢复为 `v0.0.53  r13-15`。全部使用整数，不显示参考工程的小数后缀、`sb:` 与 `hr:` 字段；未启用热更的 Editor、Windows 和普通 WebGL 只显示 `v<客户端版本>`。文本保持常驻可见，不绑定点击事件，不弹出热更面板，也不复制参考工程“连续点击 20 次切换内部列表并重置内核”的调试逻辑。

## 启用范围

- LaunchShell 热更流程覆盖 Android、iOS 与微信小游戏正式启动链路：移动端由 `InstallMobile` 注入提供器，微信由 `InstallWeChat` 在 `UNITY_WEBGL && !UNITY_EDITOR` 且检测到微信环境时注入提供器。
- Unity Editor、Windows 本地程序和以编辑器资源方式启动的测试工具不初始化远端资源入口，不执行资源比对、下载、重载节点，也不创建或打开热更面板。
- 本地工具启动前由同步脚本、打包工具或人工流程把所需 `BuildRes` 更新到最新，直接按正常的编辑器资源或本地 `BuildRes` 路径加载。本地工具中的“最新资源”来自启动前的外部同步，不来自运行时热更。
- 是否启用不能只依赖可被本地工具读取的普通配置值。应由编译平台、构建类型和项目资源策略共同决定，Windows 与 Editor 始终关闭。
- Android、iOS 真机和微信小游戏只要成功注入启用的提供器，都进入 LaunchShell 更新检查。需要跳过时使用明确的测试构建策略，不在普通运行配置中自动降级；普通浏览器 WebGL 不满足微信环境检查，保持关闭。

## 分层职责

| 层 | 职责 |
| --- | --- |
| `com.spacetime.core` | `ResourceUpdateModule` 维护状态机、进度、错误、版本和重试入口，不引用业务 UI 或预制体 |
| `com.spacetime.core` 启动展示入口 | `SplashModule` 按固定 `Resources` 路径实例化独立面板并管理隐藏和销毁；`ReloadResNode`、`CompileShaderNode` 转发启动阶段，Core 不引用项目面板类型 |
| `com.spacetime.core` 启动面板 | `ResourceUpdatePanel` 位于 `Module/Launch/View` 并按 `partial` 拆分，订阅 `LaunchModule` 快照和重试入口，刷新静态 prefab 上的 TMP 文本与进度节点，不执行下载或文件操作 |
| 项目 UI 资源 | prefab 中直接制作面板节点、布局、按钮和文本，序列化绑定脚本字段；面板随 APK、IPA 内置，不进入热更清单 |
| 模板工程与 `art/ui` | 模板工程注入 Android 运行提供器；`art/ui` 保存静态 prefab 来源和构建器，模板工程 `Resources` 保存运行副本 |

Core 通过明确的状态快照和事件与展示层通信。展示层不直接读取临时文件、服务端清单或网络错误对象。

## 展示时机

1. `OpenLaunchShell` 先播放两张闪屏。
2. 资源热更启用时，`SplashModule` 同时实例化启动加载背景和进度面板，但两者在闪屏播放期间保持非激活，避免背景从闪屏两侧漏出或进度层提前覆盖闪屏。
3. 两段闪屏播放完成后，`OpenLaunchShell` 调用 `SplashModule.OpenLoadingShell()`：隐藏 `SplashPanel`，激活 `LaunchShellBackgroundPanel` 与 `ResourceUpdatePanel`；更新阶段为 `Idle` 时进度面板保持透明且不阻挡交互，资源入口检查开始后首次进入非 `Idle` 阶段并锁定下层交互。
4. 更新进入校验、安装和收尾阶段时继续显示当前阶段。
5. 资源更新成功后继续显示配置表重载和 Shader 预热阶段；全部启动资源准备完成后隐藏面板并进入登录界面流程。
6. 更新失败时面板保持打开，显示明确错误；只有快照允许重试时显示“重试”按钮。
7. 登录界面显示前，关闭启动壳会隐藏并随后销毁面板；正常流程不提供热更面板入口。

## 状态与文案

面板按当前 `ResourceHotUpdatePhase` 显示以下状态：

- 检查更新
- 正在比较、清理、下载、校验或安装资源
- 等待自动重试
- 正在完成资源更新
- 正在重载资源与配置表
- 正在预热着色器
- 更新失败或启动准备失败

展示数据来自 Core 的统一状态快照，建议包含：

```text
state
packageVersion          包内 FileListNo
activeVersion           当前生效 FileListNo
targetVersion           服务端目标 FileListNo
completedFiles / totalFiles
completedBytes / totalBytes
downloadSpeed
currentTip
errorTitle
errorDetail
canRetry
```

当前 `ResourceHotUpdateSnapshot` 已提供 `phase`、`outcome`、`packageVersion`、`activeVersion`、
`targetVersion`、`completedFiles / totalFiles`、`completedBytes / totalBytes`、`currentFileBytes`（所有活动文件已传输字节之和）、`activeFileCount`、
`downloadSpeed`、`elapsedSeconds`、`currentFileName`、`retryCount`、`error`、`canRetry` 和 `hasChanges`。
`activeVersion` 在资源成功整理后原子写入外存根目录的 `hotupdate_active_version.txt`，下次进程启动时在存在有效外存清单且持久化版本不低于安装包基线时恢复；缺失、损坏、低于包内基线或外存清单不存在时回落 `packageVersion`。`targetVersion` 仅在当前启动周期使用，不持久化。

`LaunchModule.resourceUpdateSnapshotChangedEvent` 转发 Update、ReloadRes 和 CompileShader 阶段快照，
`LaunchModule.RetryResourceHotUpdate()` 可在 `Update` 节点等待失败重试时重新启动编排器。面板只订阅快照事件、读取最近快照并调用这个重试入口，不根据启动根节点状态猜测错误来源，也不直接访问编排器内部状态。更新配置恢复、编排器缺失、协程异常、配置表重载失败和 Shader 预热失败都会发布 `Failed` 快照；只有 Update 编排允许自动恢复的失败才带有 `canRetry=true`。

进度百分比按下载总字节计算。文件只有下载、解压和 MD5 校验全部成功后才计入完成字节。没有需要下载的文件时仍继续配置表重载和 Shader 预热阶段，全部完成后进入 `Completed` 并隐藏面板，不应显示虚假下载进度。

启动阶段进度必须连续覆盖三个部分：资源下载显示文件数、字节数和速度；配表解析显示已处理/总表数与当前表名；Shader 预热按四个 ShaderBundle 加一次全量预热跨帧推进步骤。下载结束时不得把统计带入配表或 Shader 阶段导致 `0 / 0` 长期停留。配表与 Shader 进度来自 `ResourceHotUpdateSnapshot.stageProgress`、`completedSteps/totalSteps` 和 `currentStepName`；阶段状态文案按语言表 key 查询，缺 key 才回退中文兜底。

第 5 步调用 `Shader.WarmupAllShaders()` 时是 Unity 主线程同步原生调用；首次 Metal 管线编译期间界面线程被占用，进度会停留在第 5 步且无法刷新或响应交互。这是当前实现的已知启动阻塞，不应误判为节点死锁。两个包当前未提供有效 `ShaderVariantCollection`（日志 `Collections=0`），`enableShaderVariantCollectionWarmup` 默认关闭，待打包真实变体集合后再显式开启跨帧预热，详见本目录 README 的 `Shader.WarmupAllShaders()` 说明。

## Prefab 结构

面板必须作为静态 prefab 维护，禁止在运行时代码中使用 `new GameObject`、`AddComponent` 或等价方式创建节点。运行副本固定在：

```text
client/project/Assets/Resources/Internal/Launch/ResourceUpdatePanel.prefab
```

`SplashModule` 使用资源键 `Internal/Launch/ResourceUpdatePanel` 加载。运行时唯一 Prefab 保存为 `client/project/Assets/Resources/Internal/Launch/ResourceUpdatePanel.prefab`，直接引用 Core 中 `ResourceUpdatePanel` 的稳定脚本 GUID；`client/art/ui` 不保留重复 Prefab、运行时贴图副本或对应静态构建器。

Android 热更启用时，`SplashModule` 在闪屏下方准备独立的 `Resources/Internal/Launch/LaunchShellBackgroundPanel` 静态全屏面板，并创建进度面板。该面板的全屏背景 `RawImage` 绑定项目内置的 `Assets/Resources/Internal/Launch/launch_background.png`，作为 IPA 内置 `Resources` 依赖随包打入，不依赖 BuildRes 或 CDN 下载；根节点保留全屏拉伸与 `UIBreakSafeArea`。闪屏 sortingOrder 为 30500，背景面板为 30000，进度面板为 31000。当前不接入 `login.mp4`、VideoPlayer 或本地视频服务。

`LaunchShellBackgroundPanel` 与 `ResourceUpdatePanel` 必须引用 `Assets/Resources/Internal/Launch` 下的 `launch_background.png`、`dr_btn_08.png`、`dr_btn_09.png` 运行时副本；三张贴图及其 `.meta` 是唯一副本并随模板工程提交，Unity 生成 IPA 时会把它们作为内置 `Resources` 依赖序列化进包，不进入 BuildRes 或 CDN。`client/art/ui` 不保留这三张贴图或静态构建器，Jenkins 干净工作区不需要依赖美术工程 junction；中文字体同样单独存放在 `Resources/Internal/Launch/Font`，同时提交 `fzhjt.ttf` 及其 `.meta`。`PlayerBuilder.ValidateLaunchShellResourceDependencies` 在打包前校验三张贴图和预制体引用，缺失或引用为空时直接中止构建。

实际节点：

```text
ResourceUpdatePanel
  Canvas
  CanvasGroup
  GraphicRaycaster
  Overlay
  Container
    StatusRow
      StatusText
      PercentText
    ProgressBar
      Track
      ProgressFill
    ProgressText
    SpeedText
    VersionText
    ErrorRoot
      ErrorText
      RetryButton
        RetryButtonText
```

根节点带有 `Canvas`、`CanvasGroup` 和 `GraphicRaycaster`。`Overlay` 是透明全屏射线层，不绘制全屏背景图。底部进度条保留参考工程的 `Track`、`ProgressFill` 节点与布局；`Track` 与 `ErrorRoot` 引用 `dr_btn_08.png`，`ProgressFill` 与 `RetryButton` 引用 `dr_btn_09.png`，贴图引用不得为空。文本带 2 像素黑色描边，统一使用 TMP；模板工程 `Resources/Internal/Launch/Font` 内置 `fzhjt.ttf`，运行时从该真实中文源字体创建动态 TMP 字体并同时设置 `font` 和 `fontSharedMaterial`。

静态 prefab 以可见状态保存并带一组 70% 的预览数据供编辑器检查，运行时 `ResourceUpdatePanel.Awake()` 先清零预览进度再隐藏，随后只由快照驱动显示。文件数、字节、百分比和速度仅在显示值变化时格式化，阶段和进度不会因重复快照无条件重建 TMP 文本。

预制体由 UI 工程制作并同步到项目资源。`ResourceUpdatePanel`、启动语言表 `LanguageTextTable` 和运行时 `TMPFontUtility` 均位于 Core，UI 工程直接引用 Core 程序集并使用稳定脚本 GUID。

## 交互

- 面板打开后阻止下层按钮、登录和服务选择交互。
- 下载和校验过程中不提供暂停、取消或切换资源版本。
- 失败时显示错误摘要；快照 `canRetry` 为真时显示重试按钮。重试调用 Core 的 `Retry` 入口，从当前未完成文件继续，并清除旧错误文本。
- 不可重试的失败只展示错误并保持遮罩，不提供无效按钮，也不使用隐藏多次点击触发。
- 成功状态只短暂展示或不额外停留，避免延长正常启动时间。

## 与 LoginFormalPanel 的关系

- `ResourceUpdatePanel.VersionText` 与 `LoginFormalPanel.VersionText` 位于左下角，共用 `v0.0.53  r2-1` 格式，只做纯展示。
- 不在版号上添加 `Button`、透明点击区域或连续点击计数。
- 不从登录面板重新触发资源检查。需要再次更新时，下一次启动重新进入 `LaunchShell` 流程，或由后续独立测试工具设计显式测试入口。

## 参考资料边界

参考工程的 `ShellProgressPanel` 提供底部 1606×25 进度槽、1600×19 进度填充、居中状态行、底部大小与速度布局和文字描边。新实现保留其布局，并绑定 `dr_btn_08.png`、`dr_btn_09.png` 两张 Sprite 作为进度槽、进度填充、错误区和重试按钮的图形；源图保留在 `Internal/Launch`，并改用 TMP 和当前项目脚本，不复制以下内容：

- `SoulEngine`、`SoulMonoBehaviour` 和旧 UI 框架。
- `Awake` 中运行时添加 `GraphicRaycaster` 或生成界面节点。
- 连续点击提示文本 20 次显示错误详情。
- `LoginFormalPanel_Debug` 中点击版号切换内部配置并重启内核的逻辑。
- 分包、静默下载、Bin 补丁和强制整包更新面板。

## 失败场景

| 场景 | 面板行为 |
| --- | --- |
| 入口或清单获取失败 | 显示网络或配置错误，提供重试 |
| 单文件重试耗尽 | 显示失败文件和错误类型，保留已完成文件 |
| MD5 或大小校验失败 | 提示资源校验失败，重试只重新下载失败文件 |
| 磁盘空间不足 | 显示所需空间和可用空间，清理后允许重试 |
| 重载或 Shader 预热失败 | 发布不可重试的 `Failed` 快照，面板保持遮罩并显示具体启动阶段错误 |
| 用户退出应用 | 按已有文件级恢复逻辑处理，下次启动继续未完成更新 |

## 验收

- Editor、Windows 本地工具启动时没有远端入口请求、更新状态和热更面板，直接使用启动前已拉取的最新资源。
- Android、iOS 和已注入启用提供器的微信小游戏正式启动都经过 LaunchShell 更新检查和面板生命周期。
- 首次更新、无更新和增量更新均能在 LaunchShell 正确显示阶段。
- 进度单调递增，校验失败的文件不计入完成进度。
- 成功完成配置表重载和 Shader 预热后面板隐藏且不残留遮罩，关闭启动壳后销毁实例。
- 失败时下层不可点击，重试成功后可以继续启动。
- 横竖屏和项目支持的分辨率下节点不溢出。
- 正式包和测试包均不提供版号点击入口。
