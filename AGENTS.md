# 项目规则

## 文档输出规范

- 后续新生成或重写的说明、设计、方案、验收、排查、调研等文档统一输出为自包含的 HTML 文件（`.html`），不再新增 Markdown 文档。
- 仓库规则文件 `AGENTS.md` 保持现有格式；已有 Markdown 文档仅在原文件做必要维护，除非任务明确要求，否则不批量迁移。

## Git 提交规范

- 所有 git 提交信息使用简体中文，标题和正文都使用中文。
- 标题统一使用 `[模块] 说明` 格式，例如 `[GM] 新增 GM 模块和面板`、`[UGUI] 同步参考工程顶点颜色处理`。
- 不再使用 `feat(...)`、`fix(...)`、`chore(...)` 这类 Conventional Commits 前缀。
- 代码标识符、文件路径、命令和日志原文可以保持原样。
- 不使用英文句子作为提交标题。

## Shader 属性组织规范

- Shader（包括 `SceneObjLit.shader`）的 LWGUI `Properties` 按 `[Main(...)]` 功能组组织。
- 每组只在组前写一条总注释，说明该组共同职责。
- 组内每个参数默认将属性标签与参数声明合并在同一行，并在行尾写 `//` 注释；仅当单行过长影响阅读时才拆行，注释仍放在最终参数声明行尾。
- 同组参数连续排列，不在参数之间留空行；不同组之间保留一行空行。

## Unity 编辑器菜单规范

- spacetime 代码新增的 Unity 顶部菜单项只能挂在 `SpaceTime/` 顶级菜单下，禁止新增 `ST`、`ST.Core`、`Tools`、`MHT` 等其他顶级菜单，也不得挂到 `Assets/...`、`GameObject/...` 等非 `SpaceTime` 菜单路径。
- 当前项目只保留一个顶部菜单入口：`SpaceTime/ResTools/ResRulePanel`（规则工具）；其余项目自定义顶部菜单保持注释状态，不删除原处理方法。
- 编辑器面板内部使用的 `CONTEXT/...` 上下文菜单不属于顶部菜单，不受此限。

## 类拆分与常量规范

- 新增或改写的类如果过长或职责较多（如资源构建器 `ResourceBuilderBase` 的子类），必须使用 `partial` 类声明（`public partial class Xxx : Base`），按职责拆分为多个 `Xxx_职责.cs` 文件，保持单文件短小易读。
- 类中使用的常量（路径前缀、目录名、Bundle 名尾段、扩展名集合、命令行参数、日志模板等）统一在 Define 类（`BuildDefine`）等常量定义类中定义，不得在业务类内重复声明。

## 代码注释规范

- 生成或新写的代码必须带注释：每个类型、枚举、枚举值、成员变量、常量、属性、方法、关键分支、状态转换和非直观操作都要写注释，说明职责、意图或原因。
- 公共 API 使用 XML 文档注释（`<summary>`，需要时补 `<param>` / `<returns>`）；内部成员与逻辑使用简明的单行或行尾注释。
- 修改既有代码时，为新引入或实质改动的代码块补注释，并保留与本次改动无关的原有注释。
- 注释只说明职责、意图与原因，不要写无信息量的复述（例如“给变量赋值”）。

## 独立仓库提交

- 本目录即 `spacetime_unity_packages` 独立仓库，对应模板仓库的 `client/spacetime_unity_packages` 子模块。
- 源码、配置和文档改动一律在本目录执行 `git add`、`git commit` 和 `git push origin main`。
- 不要从模板仓库的 `client/spacetime_unity_packages` 检出目录编辑子模块文件，也不要把子模块内的文件路径写进模板仓库的 `git add`。
- 独立仓库推送完成后，才回模板仓库执行 `git submodule update --remote -- client/spacetime_unity_packages`，再 `git add client/spacetime_unity_packages`，提交 `[子模块] 更新子模块指针` 并推送。
- 子模块停在 detached HEAD 时先切到 `main` 再提交；远端有新提交先拉取对齐，不使用强推覆盖远端历史。

## 资源热更新运行时规则

- 设计以 `com.spacetime.core/readme/ResourceHotUpdate/` 为准。代码实现和文档必须同步，未完成能力继续明确标记为规划中。
- 资源热更新运行时全部放在 `com.spacetime.core`，禁止新增 `com.spacetime.hotupdate` 或其他独立热更 UPM 包。
- 当前支持 Android、iOS 的 CDN 资源热更包，以及微信小游戏 WebGL 的同一协议热更包；Windows 只使用本地 `BuildRes`。不得实现完整离线包、`OFFLINE_FULL_RESOURCES`、低清、提审、新手、智能裁剪、子包、静默下载或按场景下载。
- 当前只热更资源，包括 AssetBundle、配表、纹理、音频、视频、Shader、加载依赖库和对应清单。首版直接使用独立 AssetBundle，不启用 VFS Redirect。禁止恢复 Lua、XLua、Struct、Android Bin 或 Windows Bin 等代码与原生补丁。
- 协议层必须严格解析 `VersionEntry` 和六字段清单。当前 `schema_version = 1`，`FileSubpackID` 固定为 `0`，非零值拒绝。`FileSize` 表示最终传输大小，zip 对象记录压缩包大小；`FileMD5` 表示解压后原始文件 MD5。
- 当前入口和清单规则为 `{file_list_base_url}/version_{FileListNo}/file_list.txt.zip`。完整清单中的 `FileVersion` 是该行最后一次新增或变化时的版本，不得大于顶层 `FileListNo`；`FileUrl` 必须位于该行 `FileVersion` 对应的 `version_{FileVersion}/...`，可以继续引用历史版本目录。路径统一使用 `/`，禁止绝对路径、盘符、反斜杠逃逸、`..`、空路径段和控制字符。
- `file_list.txt.zip` 是当前版本完整资源索引，客户端每次检查当前入口时都应下载并严格解析；它不是六字段资源行，不参与资源新增、变化、未变化或删除统计。资源变化仍按普通行的 `FileName` 和原始 `FileMD5` 判断。
- 代码按协议、文件清单、状态与恢复、下载与解压、资源解析、重载协调、诊断拆分。纯协议和状态机不得引用 `SoulEngine`、`LRFileWebRequest`、`LRZip`、`Debugger`、GitHub、Jenkins 或 `localpatchserver` 类型。
- HTTP、压缩、时间、文件系统和平台路径通过窄接口或适配器注入。单元测试必须在 Editor 中通过假传输、假时钟和临时目录运行，不访问真实内网服务。
- 资源热更逻辑模块在初始化时解析依赖模块并缓存到 `m_` 字段。逐帧和下载回调不得反复调用 `m_Kernel.GetModule<T>()`。
- 所有 C# 修改同时遵守 LingRen C# 规范中的 GC、返回值局部变量、注释、命名和 UTF-8 BOM 要求。项目代码禁止使用 `??`。
- 分隔文本解析统一复用 `ST.Core.ParamReader` 值类型读取器；分段、路径、数值和 MD5 校验使用源区间与 `ReadOnlySpan<char>`，禁止为数值字段创建子字符串或调用 `Split`。只有需要长期保存或对外返回文本时才调用 `ReadString` / `ToString`，并用分配断言测试覆盖热点解析循环。
- Core 接收项目层注入的有序入口列表 `entryUrls`（首个兼容字段为 `entryUrl`）、资源根、临时根、请求总超时和解压上限，不得写死内网 IP。入口按多个本地 `localpatchserver` 到 COS 的顺序探测，下载或解析失败才尝试下一个；第一个成功入口的 `file_list_base_url` 固定用于本次版本的清单和资源地址，禁止跨入口混用版本。
- 下载文件先进入 `persistentDataPath4Temp` 的版本暂存路径，校验成功后才能原子替换到 `persistentDataPath4Res`。只写入磁盘但未写入 `external_file_list.txt` 的文件不得作为有效外存资源。
- 资源根内的 `external_file_list.txt`、`WritingBin.txt` 及两者 `.tmp` 原子写名是事务保留名称；清单逻辑路径不得占用这些名称，也不得使用 `.hotupdate.install.tmp` 暂存后缀，大小写不同同样拒绝。
- `WritingBin.txt` 是资源根级的全局单文件事务标记。开始新事务前必须确认并恢复旧标记；替换前失败取消匹配标记，替换后日志或清标记失败立即恢复。禁止把多个 `InstallFile` 作为独立 Unity 协程直接并行；只能由编排器在单一 `MoveNext` 循环内逐个推进，使下载跨帧并发，而校验、正式替换、日志追加和清标记同步串行。
- `ResourceHotUpdateOrchestrator` 按 `maxConcurrentDownloads` 调度下载，`activeFileCount` 只统计已经执行首次 `MoveNext` 的活动任务，`currentFileBytes` 是活动传输字节总和；`completedFiles` 和 `completedBytes` 只能在单文件完整校验并提交成功后增加。自动重试仅用于 `DownloadFailed`、`SizeMismatch`、`Md5Mismatch` 和 `InvalidZip`；`InstallFailed` 必须进入可手动重试终态，由 `Retry` 重新执行本地恢复、清单加载和规划。
- 有下载工作时必须在清理和下载前分别检查临时根与资源根所在存储可用空间均不少于计划传输总字节；无下载时跳过容量查询。`SystemResourceHotUpdateDiskSpace` 只用于 Editor/Windows，Android、iOS 真机必须注入 StatFs/FileManager 适配器，微信注入 `WeChatResourceHotUpdateDiskSpace`（微信无同步剩余空间接口，跳过精确预检并把配额失败交给实际下载/写入 API），不能让默认适配器误查根分区。
- 状态通过 `ResourceHotUpdateSnapshot` 值类型发布，阶段、完成字节、当前文件字节、速度、错误和 `canRetry` 由 Core 维护，展示层不得直接访问下载器、临时文件或服务端清单。当前成功版本尚未持久化，`activeVersion` 只表示本次进程认可的基线和成功目标。启动进度必须覆盖下载、配表解析和 Shader 预热三部分；配表通过 `TableModule.progress`、表数量和当前表名发布进度，Shader 按四个 ShaderBundle 加一次全量预热跨帧推进，不能同步阻塞后立即完成导致界面停在 0%。启动文案走语言表 key，新工程使用正确 key `Launch_LoadRes`，不得恢复参考工程错拼 `Luanch_LoadRes`。
- `GameWorld` 必须在逻辑模块初始化前让 `LaunchModule` 准备并注入权威外存策略。`LaunchModule.Update` 只通过 `IResourceHotUpdateRuntimeProvider` 获取项目构造的编排器。提供器未注入或禁用时直接完成，并必须先注入空权威策略，保证 Editor、Windows 和本地工具不会命中未校验外存残留；正式启用时必须验证提供器与编排器非空。提供器通过 `hasInternalResourceBaseline` 声明包内是否有可立即读取的资源基线；仅当该值为 `false`（微信 Pkg）时，`GameWorld` 在初始化模块前登记 `ResourceModule` 延迟初始化，Android/iOS 的 `true` 路径保持原启动顺序。
- Android、iOS 运行配置来自安装包内 `hotupdate.json`，包内资源集合来自最终包体生成的 `internal_file_list.txt`，启用时必须绑定正 `packageVersion` 和实际包内清单。微信 Pkg 不内置物理 BuildRes，构建器把 `hotupdate.json` 与零字节 `internal_file_list.txt` 写入 `Resources/Internal/Launch/HotUpdate/`，`InstallWeChat` 通过 `Resources.Load<TextAsset>` 读取并显式允许零字节包内清单，使首启按固定 `packageVersion` 从 COS 下载完整资源；Android/iOS 的 Factory 调用不得开启该豁免。配置或清单错误由 `ResourceHotUpdateRuntimeFactory` 记录并通过提供器 `error` 传递到 Update 节点终态。运行时不得写死内网 IP。微信包内只保留 `Resources/Internal/Launch` 与 `Resources/Internal/Splash` 等启动壳资源；`ResourceModule`、`UIModule` 默认 Shader 注册和首次 `TableLoadNode` 必须等待 Update 下载完成，不允许把 Android/iOS 的包内基线假设套到微信 Pkg。
- 移动端运行提供器保持由 Core 的 `ResourceHotUpdateRuntimeInstaller.InstallMobile` 在 `LaunchModule` 初始化前组装，统一负责平台编译判断、Android 文件提供器与磁盘适配器、包内配置和清单读取以及提供器注入；微信由独立的 `InstallWeChat` 仅在 `UNITY_WEBGL && !UNITY_EDITOR` 且检测到 `wx.env.USER_DATA_PATH` 时组装，不修改 `InstallMobile`。`ProjectGameLauncher.ConfigureLaunchModule` 只转发调用，不直接读取包内资源或拼装平台环境。
- Android APK 包内读取由 `AndroidPlatformFileProvider` 通过 `AssetFileHandler` 提供，缓冲区读取不得先分配完整临时数组，复制文件走原生接口；磁盘容量由 `AndroidResourceHotUpdateDiskSpace` 通过 StatFs 提供。微信通过 `WeChatNative`、`SpacetimeWeChatNative.jslib` 把 `/spacetime-wechat/` 虚拟根映射到 `wx.env.USER_DATA_PATH`，由 `WeChatResourceHotUpdateFileSystem` 与 `WeChatResourceHotUpdateDownloader` 负责文件操作和 `wx.downloadFile` 下载，外存 Bundle/数据库/配表读取经 `ResourceFileReader` 走微信文件接口；禁止改变 Android/iOS 的 jar、System.IO 与 `UnityWebRequest` 分支。Debug 测试包允许内网 HTTP，Release 与微信小游戏只允许 HTTPS；微信正式出包和真机端到端验收完成前不得将微信整体标记为可用。
- `UpdateNode` 必须在单一主线程以嵌套枚举器栈逐帧驱动编排器，异常和停止都要释放全部枚举器并取消快照订阅。启用提供器时必须在 TableLoad 前恢复外存状态并注入权威 `FileMgr` 策略；恢复失败只能注入空权威策略，禁止回退到未校验目录扫描。Update 成功后切换到新版本清单，失败时保留旧已验证策略并保持 Running，只由 `LaunchModule.RetryResourceHotUpdate()` 进入 Retry，不重跑前面的启动节点。
- Bundle 文件、AssetBundle 依赖数据库和配表逻辑路径必须经 `FileMgr.GetResPathInPersistentOrStream` 解析，禁止把这些运行时读取入口重新写死到 `FilePath.streamingAssetsPath`。
- `AssetBundleLoad.DoInit()` 必须返回明确的依赖数据库初始化结果，`ResourceModule` 保存 `hasInitError/initError`；数据库缺失、为空或解析失败不得只记录日志后继续。`ReloadResNode` 在更新前后都必须检查并传播该错误。
- `CompileShaderNode` 只在正式热更 Update 成功完成后执行 Shader 预热；必须加载 character、particle、scene、ui 四个 ShaderBundle，先预热 ShaderVariantCollection，再调用 `Shader.WarmupAllShaders`。Updated 后必须重置并重新注册 UGUI 默认与 ImageEffect Shader；微信 Pkg 首次外部资源引导为 UpToDate 时也必须补注册此前延迟的 UI 默认 Shader，已注册的 Android/iOS 由 `UIDefaultShader.Register` 幂等跳过。Editor、Windows 和未启用热更的启动不得加载 ShaderBundle。
- `ReloadResNode` 在资源更新结论为 `Updated` 时重载；微信 Pkg 首启处于延迟初始化状态时，UpToDate 也必须完成一次 `ResourceModule` 初始化并首次加载此前跳过的配表，之后再次启动不得重复初始化。Android/iOS 的 UpToDate 仍直接跳过。配表重载使用 `TableModule.ReloadAll()` 并等待其分帧完成，完成前不得把节点标记为成功。
- 登录区服列表由 `design/table/login_server.xlsx` 生成 `config/login_server.txt` 和 `.bytes`，在 `TableLoadNode` 通过 `TableModule` 加载并由工程侧 `LoginServerTableAdapter` 刷新 `LoginModule`；不得再作为 UI JSON 或 UI Bundle 维护。区服表为登录必需表，热更后随 `ReloadAll()` 重新解析并校正当前选中区服。
- `FileMgr`、`ResourceModule`、AssetBundle 依赖数据库、`TableModule` 和 Shader 重载必须使用同一逻辑路径与外部清单策略。当前范围只加载独立 AssetBundle；既有数据库解析能力可以保留，但热更运行时不得要求或生成 Redirect 映射。
- 热更失败不得删除或破坏已验证成功的文件。单文件恢复、磁盘写入失败、清单写入失败和重载失败都要记录明确错误，并保留可重试状态。
- 运行时代码不得以热更新为由使用 `new GameObject`、`AddComponent` 或等价方式生成静态 UI。热更状态、进度、错误和重试操作由 LaunchShell 阶段的 prefab 热更面板展示，节点和静态组件直接制作在预制体中。
- Core 通过 `ST.Core.Launch.ResourceUpdatePanel` 展示热更状态快照、事件、错误和重试入口；该面板位于 `art/ui/Assets/UI/PanelUI/LaunchShell` 的静态 prefab 由模板工程同步到 `Resources/Internal/Launch`，`art/ui` 不保留重复 prefab。`SplashModule` 只按固定 `Resources` 路径实例化和销毁通用 `GameObject`，不得让 `com.spacetime.core` 引用项目面板类型、`LoginModule` 或其他业务 UI 类型。
- `AudioModule` 位于 `com.spacetime.core/Runtime/Scripts/Module/Audio`，按主流程、定义、事件和银行加载拆分为 `partial`。Core 只依赖 `IAudioBackend`，FMOD 实现由模板工程的 `FMODAudioBackend` 注入；UI 滚动音效用 `UISoundEvent` 桥接，Core 不得直接引用 `FMODUnity` 或 `ST.Business.*`。
- 面板预制体位于 `art/ui/Assets/UI/PanelUI`，UI 扩展材质位于 `art/ui/Assets/UI/Extend/Material`，共享字体位于 `art/ui/Assets/UI/Font`，全屏背景位于 `art/ui/Assets/UI/Texture/bg`，通过现有 `project/Assets/UI` 外链供编辑器加载。`UIBuilder` 按预制体文件名生成 `ui/prefab/<小写文件名>` Bundle，扫描 `Extend` 将其中资源统一归入 `ui/extend` Bundle，字体资产通过显式 `ui/font/<字体名>` Bundle 收集；Editor 直接按 `UI/PanelUI/<模块>` 逻辑路径加载，运行时继续使用 Bundle 路径，不依赖 Unity `Resources` 目录。
- 每个图集源目录维护 `<图集名>SpritesData.asset` 与 `.meta`。`UIBuilder.Prepare` 会按当前源 PNG 自动刷新源清单，再从打包后的 Atlas PNG 生成图集版清单、写回源清单并生成 `<图集名>Atlas.prefab`，将源清单与 Atlas Prefab 一并归入 `ui/atlas/<图集名>` Bundle；构建脚本负责在打包后还原仓库里的源清单和 `.meta`。运行时通过 `SpritesData.Find` 或 `SpritesHandler.SetSprite` 按名称取得图集 Sprite 与材质。
- 资源更新面板属于 APK、IPA 内置的 LaunchShell 静态资源，固定在 `Resources/Internal/Launch/ResourceUpdatePanel`，不进入 `BuildRes`、CDN 或 `version_N` 上传。面板在更新阶段为 `Idle` 时隐藏，进入检查、下载、配置表重载或 Shader 预热后显示；只有 Update 编排阶段的失败可通过 `LaunchModule.RetryResourceHotUpdate()` 重试，后续启动阶段失败只显示具体错误。
- LaunchShell 更新面板保留参考工程 `ShellProgressPanel` 的底部进度条布局，`Track` 与 `ErrorRoot` 必须绑定项目内置的 `Assets/Resources/Internal/Launch/dr_btn_08.png`，`ProgressFill` 与 `RetryButton` 必须绑定同目录的 `dr_btn_09.png`；两张贴图及 `.meta` 随模板工程提交，由 `PlayerBuilder` 打包前校验，并作为 IPA 内置 `Resources` 依赖随包打入，不得清空引用、依赖 `client/art/ui` 外链或改由 BuildRes、CDN 下载补图。根 Canvas 保持透明，只保留透明全屏射线阻挡层，不添加全屏背景 Image；失败时再激活独立 `ErrorRoot`。
- Android、iOS 与已注入启用提供器的微信小游戏正式启动先播放 `SplashPanel` 的两张闪屏，再露出 `LaunchShellBackgroundPanel`，Update 节点开始后由 `ResourceUpdatePanel` 显示下载进度。顺序固定为闪屏 30500、加载背景 30000、进度面板 31000，未播完闪屏时不得提前露出加载背景。
- `LaunchShellBackgroundPanel` 的全屏背景 `RawImage` 必须引用项目内置的 `Assets/Resources/Internal/Launch/launch_background.png`；该贴图及 `.meta` 随模板工程提交，由 `PlayerBuilder` 打包前校验，并作为 IPA 内置 `Resources` 依赖随包打入。不得清空 `m_Texture` 引用、依赖 `client/art/ui` 外链或改由 BuildRes、CDN 下载补图。根节点继续全屏拉伸并挂 `UIBreakSafeArea`，允许向刘海和挖孔两侧扩展。当前不接入 `login.mp4`、VideoPlayer、本地视频服务或版本点击调试入口。
- 下载面板与 `LoginFormalPanel` 左下角使用同一版本格式 `v<客户端版本>  r<包内版本>-<当前生效版本>`，例如包内 `13`、当前生效 `14` 时显示 `v0.0.1  r13-14`；服务器发布新版本、入口解析出目标版本后临时追加 ` sr:<目标版本>`，如目标 `15` 时显示 `v0.0.1  r13-14 sr:15`，更新完成生效版本变成 `15` 后回到 `v0.0.1  r13-15`；未启用热更的 Editor、Windows 与普通 WebGL 只显示 `v<客户端版本>`；全部使用整数，不显示参考工程的小数后缀、`sb:` 与 `hr:` 字段。当前生效版本在成功后原子写入外存根目录的 `hotupdate_active_version.txt` 并在下次启动恢复，目标版本不持久化；文本保持纯展示，不添加点击事件或从登录界面触发资源更新。
- `ResourceUpdatePanel` 的 Core 视图按生命周期、定义、进度、进度动画、显隐与重试拆分为 `partial`，依赖 Core 的 `LanguageTextTable` 与 `TMPFontUtility`。中文字体源文件随 APK 内置在 `Resources/Internal/Launch/Font`，不得依赖工程外字体资产；修改共享 TMP 描边顶点逻辑时必须保留旧实现注释并使用正确子网格索引，避免缺字或多材质刷新时越界。
- LaunchShell 热更流程只允许 Android、iOS 和检测到微信运行环境的 WebGL 非 Editor 正式启动链路执行。Unity Editor、Windows 本地程序、普通浏览器 WebGL 和本地测试工具必须绕过远端入口、更新状态、下载与热更面板，启动前由外部工具拉取最新资源并直接加载编辑器资源或本地 `BuildRes`。
- 资源热更启用策略必须结合编译平台、构建类型和项目资源配置，不能仅凭本地工具也能读取的普通开关决定。Editor 应无条件关闭。
- 参考工程 `ShellProgressPanel` 只用于参考进度、提示、百分比和错误信息的组织方式。禁止复制 `SoulEngine`、`SoulMonoBehaviour`、运行时添加 `GraphicRaycaster` 和隐藏多次点击展开详情等实现。
- 测试放在 `com.spacetime.core/Tests/Editor/` 或测试框架既有目录，覆盖严格协议解析、清单比较、外部记录恢复、路径安全、下载校验、重载事件和独立 AssetBundle 寻址，并使用内存文件系统验证微信虚拟根安装链路；jslib 桥接测试不得连接真实微信接口或生产 CDN。真机验证单独记录 Android、iOS 明文 HTTP 和本地网络权限，以及微信公网 HTTPS 域名白名单与真机文件系统行为。
