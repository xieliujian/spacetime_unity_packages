# LaunchShell 热更面板设计

> 状态：Core 状态快照、Update 节点订阅转发与重试入口已实现，展示面板仍规划中。当前仓库尚未新增预制体和业务展示脚本。

## 定位

资源更新发生在进入登录面板之前。启动流程中资源检查、下载、校验、重载和失败重试的状态由 `LaunchShell` 阶段的热更面板统一展示。

`LoginFormalPanel` 左下角已有版号文本，继续作为静态信息显示。版号不绑定点击事件，不弹出热更面板，也不复制参考工程“连续点击 20 次切换内部列表并重置内核”的调试逻辑。

## 启用范围

- LaunchShell 热更流程只属于 Android、iOS 正式启动链路，运行时代码必须同时满足移动端目标且不是 Unity Editor。
- Unity Editor、Windows 本地程序和以编辑器资源方式启动的测试工具不初始化远端资源入口，不执行资源比对、下载、重载节点，也不创建或打开热更面板。
- 本地工具启动前由同步脚本、打包工具或人工流程把所需 `BuildRes` 更新到最新，直接按正常的编辑器资源或本地 `BuildRes` 路径加载。本地工具中的“最新资源”来自启动前的外部同步，不来自运行时热更。
- 是否启用不能只依赖可被本地工具读取的普通配置值。应由编译平台、构建类型和项目资源策略共同决定，Engine 与 Editor 始终关闭。
- Android、iOS 模拟器或真机只要执行正式启动流程，都进入 LaunchShell 更新检查。需要跳过时使用明确的测试构建策略，不在普通运行配置中自动降级。

## 分层职责

| 层 | 职责 |
| --- | --- |
| `com.spacetime.core` | `ResourceUpdateModule` 维护状态机、进度、错误、版本和重试入口，不引用业务 UI 或预制体 |
| `com.spacetime.business` | `LaunchShell` 展示器订阅 Core 状态，打开、刷新和关闭热更面板，不执行下载或文件操作 |
| 项目 UI 资源 | prefab 中直接制作面板节点、布局、按钮和文本，序列化绑定脚本字段 |
| 模板工程 | 注册热更展示器或业务面板数据，提供入口配置和最终启动编排 |

Core 通过明确的状态快照和事件与展示层通信。展示层不直接读取临时文件、服务端清单或网络错误对象。

## 展示时机

1. `OpenLaunchShell` 打开启动背景或闪屏。
2. 资源入口检查开始后，启动壳打开热更面板并锁定下层交互。
3. 更新完成并进入重载阶段时继续显示当前阶段。
4. 启动更新成功后关闭热更面板，继续显示启动壳到登录界面切换。
5. 更新失败时面板保持打开，显示明确错误和“重试”操作。
6. 登录界面显示后，正常流程不提供热更面板入口。

## 状态与文案

面板至少支持以下状态：

- 检查更新
- 正在下载
- 正在校验
- 正在重载资源
- 已是最新版本
- 更新完成
- 更新失败
- 等待重试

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
`activeVersion` 目前仅代表当前进程认可的包内基线或成功后目标版本，尚未新增持久化成功版本文件。

`LaunchModule.resourceUpdateSnapshotChangedEvent` 已转发 Update 节点快照，
`LaunchModule.RetryResourceHotUpdate()` 可在 `Update` 节点等待失败重试时重新启动编排器。面板实现后只订阅这两个入口，不直接访问编排器内部状态。

进度百分比按下载总字节计算。文件只有下载、解压和 MD5 校验全部成功后才计入完成字节。没有需要下载的文件时应快速进入“已是最新版本”或完成状态，不应显示虚假下载进度。

## Prefab 结构

面板必须作为静态 prefab 维护，禁止在运行时代码中使用 `new GameObject`、`AddComponent` 或等价方式创建节点。建议节点：

```text
ResourceUpdatePanel
  Canvas
  CanvasGroup
  GraphicRaycaster
  Overlay
  Container
    TitleText
    StatusText
    ProgressBar
    ProgressText
    SizeText
    SpeedText
    ErrorRoot
      ErrorTitle
      ErrorText
    RetryButton
      RetryButtonText
    DetailRoot（测试构建可选）
      DetailToggle
      DetailText
```

脚本只序列化引用这些节点并刷新数据。刷新文本时继续使用项目登录界面的运行时 TMP 字体，同时设置 `font` 和 `fontSharedMaterial`，避免采样到默认字体图集。

预制体由 UI 工程制作并同步到项目资源。若预制体绑定真实业务脚本，按项目规则在 `client/art/ui/Assets/EmptyScript` 维护同名、同命名空间、同 GUID 的占位脚本。

## 交互

- 面板打开后阻止下层按钮、登录和服务选择交互。
- 下载和校验过程中不提供暂停、取消或切换资源版本。
- 失败时显示错误摘要与重试按钮。重试调用 Core 的 `Retry` 入口，从当前未完成文件继续。
- 测试构建可以提供明确“显示详情”按钮，展示失败路径、错误码、已下载文件数和重试次数。不得使用隐藏多次点击触发。
- 成功状态只短暂展示或不额外停留，避免延长正常启动时间。

## 与 LoginFormalPanel 的关系

- `LoginFormalPanel.VersionText` 继续显示应用版本，可扩展为同时显示当前资源版本，例如 `v0.1.0 · 资源 2770`，但保持纯展示。
- 不在版号上添加 `Button`、透明点击区域或连续点击计数。
- 不从登录面板重新触发资源检查。需要再次更新时，下一次启动重新进入 `LaunchShell` 流程，或由后续独立测试工具设计显式测试入口。

## 参考资料边界

参考工程的 `ShellProgressPanel` 提供进度条、提示、百分比和错误文本布局参考，`LaunchShellModule` 负责将更新状态推送给启动壳。新实现复用这些信息组织思路，不复制以下内容：

- `SoulEngine`、`SoulMonoBehaviour` 和旧 UI 框架。
- `Awake` 中运行时添加 `GraphicRaycaster`。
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
| 重载失败 | 显示已下载但重载失败的信息，保留磁盘结果并提示重启 |
| 用户退出应用 | 按已有文件级恢复逻辑处理，下次启动继续未完成更新 |

## 验收

- Editor、Windows 本地工具启动时没有远端入口请求、更新状态和热更面板，直接使用启动前已拉取的最新资源。
- Android、iOS 正式启动必然经过 LaunchShell 更新检查和面板生命周期。
- 首次更新、无更新和增量更新均能在 LaunchShell 正确显示阶段。
- 进度单调递增，校验失败的文件不计入完成进度。
- 成功后面板关闭且不残留遮罩。
- 失败时下层不可点击，重试成功后可以继续启动。
- 横竖屏和项目支持的分辨率下节点不溢出。
- 正式包和测试包均不提供版号点击入口。
