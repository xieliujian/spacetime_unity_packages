# 资源热更运行时设计

> 状态：协议、本地状态、更新计划、`FileMgr` 清单策略、入口与清单下载、单文件安装、并发下载与串行提交编排、
> 磁盘预检、有限自动重试、状态快照、LaunchModule.Update、FileMgr 驱动的 Bundle/配表路径、最小 ReloadRes、Android/iOS/微信小游戏运行提供器、APK/FileManager/微信容量适配、逐帧 Shader 预热及 LaunchShell 资源更新面板已实现。2026-12-20 已在 Mac mini 与 iPhone 真机完成 iOS version_1 的空逻辑基线完整下载验收；微信侧已完成平台适配代码、桥接模拟测试与 WebGL 编译验证，正式小游戏出包和真机验收尚未完成；PSO 采集、正式 CDN 与其余故障注入场景仍待完成。

本组文档用于统一客户端资源热更的协议、启动流程、本地文件状态、资源覆盖加载和故障处理。
工具侧的资源构建、GitHub 发布、比较基线和本地补丁服务器同步见
`spacetime_unity_tools/spacetime_unity_tool_build/readme/resource_hotupdate/`。

## 文档目录

1. [运行时架构设计](00_运行时架构设计.md)
   - 说明模块边界、职责划分、启动节点接入、平台范围和依赖约束。
2. [启动更新与清单设计](01_启动更新与清单设计.md)
   - 说明版本入口、三份文件列表、差异计算、下载校验和更新完成后的生效流程。
3. [本地资源与故障处理设计](02_本地资源与故障处理设计.md)
   - 说明外存路径、文件级恢复、资源解析优先级、重载范围和验收排查方法。
4. [LaunchShell 热更面板设计](03_LaunchShell热更面板设计.md)
   - 说明启动阶段进度、状态、失败重试和 LoginFormalPanel 版号的纯展示边界。

## 当前范围

- 做 Android、iOS 和微信小游戏的资源热更，运行时全部放入 `com.spacetime.core`，不新增独立 UPM 包。
- Android、iOS 只有一种移动端产品形态，即 CDN 资源热更包，正常在内网通过
  `localpatchserver` 测试，正式环境切换到 CDN。
- 微信小游戏复用同一协议、差异规划、校验和外存清单事务，仅替换为 `wx.downloadFile`、微信用户文件系统与公开 HTTPS 资源入口；Android、iOS 的平台实现和行为保持不变。
- Windows 只构建或拉取本地 `BuildRes`，不进入资源热更和上传链路。
- 热更内容包括独立 AssetBundle、配置表、纹理、音频、Shader 和资源依赖数据库。首版不启用 VFS Redirect。
- 不包含 Lua、XLua、Struct、Android Bin、Windows Bin 等代码或原生补丁。
- 不做完整内置离线包、低清变体、提审包、新手包、智能包、子包、静默下载或按场景后台下载。
- 六字段清单继续保留 `FileSubpackID` 字段，当前所有记录固定写 `0`。

## Windows 程序更新模式参考（单 exe 更新与启动器更新）

当前阶段 Windows 只构建或拉取本地 `BuildRes`，不进入资源热更和上传链路。程序本体（exe、dll、UnityPlayer.dll、game_Data 等）更新不属于 Core 运行时资源热更职责，必须由外部启动器或独立 updater 进程在游戏退出后完成。以下记录 Windows 文件锁约束及两种常见参考模式，供后续扩展参考，当前尚未实现。

### Windows 文件锁约束

- 正在运行的 exe 不能删除、不能原地覆盖，但可以在同目录内重命名。
- 已加载的 dll 同样不能删除或覆盖，但可以在同目录内重命名；未加载的 dll 可以直接替换。
- `game.exe`、`UnityPlayer.dll`、CEF 相关文件（如 `CEFSubProcess.exe`、`libcef.dll`）只能“先下载校验，退出后替换，重启生效”，不能在运行中原地热替换。

### 单 exe 更新（改名法）

- 预下载：将新版下载为 `game.exe.new` / `*.dll.new`，完成大小、哈希与代码签名校验后写入 `pending` 标记。
- 旧进程替换：运行中将 `game.exe` 改名为 `game.exe.old`（同目录改名允许），将 `game.exe.new` 放回原位为 `game.exe`，再用 `CreateProcess` 拉起 `game.exe --post-update`，随后旧进程退出。
- 新进程收尾：删除 `*.old`；删除失败则下次启动再删，然后正常进入游戏。
- 回滚：替换或拉起失败时把 `.old` 改回原名即可回滚；部分旧包也会附带类似 `del /a /f /q *.old` 的清理脚本。

### 启动器更新（独立启动器 / 临时 updater）

更稳妥的做法是让未处于被替换文件集合中的外部进程执行替换：

- 独立启动器：由固定的 `Launcher.exe` 作为入口，检查版本并下载新版本到暂存目录（如 `update\`），校验哈希与签名；确认游戏主进程及子进程（如 `CEFSubProcess.exe`）全部退出后，备份并替换 `game.exe`、`UnityPlayer.dll`、dll 和 `game_Data` 等文件，再拉起游戏；新版本成功启动一次后清理备份，失败则按备份回滚。该模式还便于安装、修复、完整性校验和多产品统一入口。
- 临时 updater（新版 exe 当 updater）：旧 exe 先把新版下载到 `update\` 或 `game_new.exe`，等待子进程退出后启动 `game_new.exe --apply-update <安装目录>`（或把一个小更新器复制到 `%TEMP%` 运行），随后旧 exe 退出；更新器等待旧进程真正结束后再替换 `game.exe` 和各个 dll，替换前备份，成功启动一次后清理，失败就回滚。
- 启动器自身需要更新时，同样采用上述单 exe 改名法，或在外层保留一个极小的引导器。

## 核心原则

- 工具生产协议，UPM 消费协议。客户端不依赖 Jenkins、SVN、GitHub 或具体发布实现。
- 包内资源与热更资源使用同一逻辑路径，外存清单中的有效文件优先，包内文件兜底。
- 服务端清单始终是完整资源索引，单个文件仅在本轮缺失或 MD5 变化时下载。
- 下载文件必须完成大小与 MD5 校验，未完成文件不得被资源加载器当作有效外部资源。
- 热更失败不能破坏已经验证通过的资源。下一轮启动或重试只补未完成和仍不一致的文件。
- 启动失败、资源损坏和重载失败都必须输出可定位的日志，不能静默继续使用错误资源。

## 当前实现

代码位于 `Runtime/Scripts/Module/ResourceHotUpdate/`：

- `ResourceHotUpdateProtocol`：严格解析 `VersionEntry`、六字段完整清单、包内清单、外存追加日志和 `file_list.txt.zip`；拒绝重复字段、重复对象位置、非法路径、非零分包、错误 MD5 和错误 URL。
- `ParamReader`：位于 `Core/IO/Text/` 的通用值类型参数读取器，以分段、`ReadOnlySpan<char>` 和数值直接解析避免临时字符串及 `Split` 分配；只有显式 `ReadString` 或记录需要长期保存文本时才创建字符串。热更完整清单按源文本区间解析行和数值字段。
- `ResourceUpdatePlanner`：根据包内、外存和服务端提示生成下载、清理和保留计划，使用传入的 `ResourceUpdatePlan` 复用容器。
- `ResourceExternalFileStore`：管理外存清单追加、稳定整理、单文件 `WritingBin.txt` 事务和启动恢复。
- `ResourceHotUpdateResolvePolicy`：接入 `FileMgr`，只允许当前有效外存清单中的文件覆盖包内资源，并在正式文件缺失时回退。
- `ResourceHotUpdateOptions`：接收项目层注入的有序入口列表（首个为 `entryUrl`，备用入口进入 `fallbackEntryUrls`）、资源根、临时根、请求总超时和解压上限；Core 不写死内网 IP。
- `ResourceHotUpdateBootstrap`：按候选顺序下载并严格解析 `VersionEntry`，本地入口失败后继续尝试下一个候选，选中后固定其基础地址再下载 `version_N/file_list.txt.zip`；失败时清理临时文件并返回稳定错误。
- `IResourceHotUpdateDownloader`、`UnityWebRequestResourceHotUpdateDownloader`：以 `UnityWebRequest` 和 `DownloadHandlerFile` 流式落盘，监控下载上限并把初始化、网络和释放异常收敛为操作结果。
- `ResourceHotUpdateFileInstaller`：执行传输大小与原始 MD5 校验、单成员 ZIP 解压、目标目录暂存、`WritingBin.txt` 事务提交、失败恢复和清理计划；测试覆盖替换失败取消标记及追加日志失败后的立即恢复。
- `ResourceHotUpdateOrchestrator`：在单一主线程调度器中按 `maxConcurrentDownloads` 并行推进多个下载中的安装枚举器，每个文件下载完成后同步完成校验、暂存和 `WritingBin` 串行提交；发布值类型阶段快照，完成字节只在文件完整提交后增加。任一文件致命失败会中止并释放其它活动下载。
- `ResourceHotUpdateSnapshot`、`ResourceHotUpdatePhase`、`ResourceHotUpdateOutcome`：向启动展示层提供阶段、版本、文件/字节进度、当前文件、速度、经过时间、重试次数、错误和可否重试，不依赖 UI 类型。
- `LaunchModule`、`SplashModule`：启动模块向展示层报告当前是否启用热更，转发快照并提供唯一重试入口；正式启动先播放 `Resources/Internal/Splash/SplashPanel` 两段闪屏，热更启用时同步在下方准备 `Resources/Internal/Launch/LaunchShellBackgroundPanel` 与 `Resources/Internal/Launch/ResourceUpdatePanel`。两段闪屏播放完成后再露出启动背景，Update 节点发布的进度状态覆盖下载、配置表重载和 Shader 预热阶段，失败时保留错误；未启用、Editor 和 Windows 本地启动不创建背景或进度面板。Core 不引用模板工程 UI 类型。
- `ResourceHotUpdateOptions` 扩展资源基线版本、单文件自动重试次数、重试间隔和最大并发下载数；仅网络、大小、MD5 和 ZIP 校验类事务前错误自动重试，`InstallFailed` 必须进入失败终态后通过 `Retry` 重新恢复与规划。
- `IResourceHotUpdateClock`、`IResourceHotUpdateDiskSpace`：速度/重试使用可注入时钟，容量检查独立注入；`SystemResourceHotUpdateDiskSpace` 用于 Editor/Windows，Android 使用 `AndroidResourceHotUpdateDiskSpace` 调用 StatFs，iOS 使用 `IOSResourceHotUpdateDiskSpace` 经 Unity 原生桥接调用 FileManager 查询可用空间；微信使用 `WeChatResourceHotUpdateDiskSpace`，因微信未提供同步剩余空间接口，跳过精确预检并把配额失败交给实际下载与写入 API 返回。
- `IResourceHotUpdateRuntimeProvider`、`UpdateNode`：项目启动层通过 `ConfigureLaunchModule` 或 `GameWorld` 在模块初始化前注入提供器并建立权威 `FileMgr` 策略，节点创建时会再次确认状态，保证首屏 TableLoad 和首次资源读取不命中未校验残留。提供器的 `hasInternalResourceBaseline` 声明包内是否有可立即读取的资源基线；Android/iOS 为 `true`，微信 Pkg 为 `false`，供共享启动流程决定是否延迟资源初始化而不复制平台专用资源模块。首个 Update 失败时保留已验证策略并保持 Running，成功后切换到新版本清单并继续启动树；恢复失败、未注入或禁用时都注入空权威策略，前两者明确失败、禁用时立即完成且不会命中本地残留。
- `ResourceHotUpdateRuntimeFactory`、`ResourceHotUpdateRuntimeProvider`：严格读取 `hotupdate.json` 和最终包内 `internal_file_list.txt`，普通模式校验正资源基线；仅当 Debug 包显式设置 `allowEmptyBaselineForDebug=true` 时允许 `packageVersion=0` 和零行清单，用于完整下载测试。Release 始终拒绝该模式，配置或清单失败会把具体 `error` 传递到 Update 节点终态。
- 微信 Pkg 不把物理 BuildRes 放入代码包：构建器把 `hotupdate.json` 和零字节 `internal_file_list.txt` 写入 `Resources/Internal/Launch/HotUpdate/`，`InstallWeChat` 通过 `Resources.Load<TextAsset>` 读取，并只对微信显式允许零字节包内清单；`packageVersion` 仍绑定当前已发布资源版本，首启规划把全部资源下载到微信用户目录。Android/iOS 仍要求实际包内清单，不受该豁免影响。由于包内没有 `assetbundledb`、`shader_ui` 和配表，`GameWorld` 在 `hasInternalResourceBaseline=false` 时只登记延迟初始化；`UIModule` 跳过提前的 Shader 注册，初始 `TableLoadNode` 跳过，Update 成功后由 `ReloadResNode` 初始化资源模块并首次加载配表（UpToDate 也要完成首次初始化），`CompileShaderNode` 补注册 UI 默认 Shader。包内只保留 `Resources/Internal/Launch` 与 `Resources/Internal/Splash` 等启动壳资源。
- 微信资源发布链：`spacetime_template_WeChat_Res_Config`、`Res_Shader`、`Res_UI` 成功提交并推送 `BuildRes_wechat` 后，由 `run_res.py` 自动触发 `spacetime_template_WeChat_Res_Upload`，固定上传当前完整资源提交并写入微信独立版本序列；Upload 再同步 Git CDN、发布状态与 COS。Pkg 只读取已发布日期快照，因此运行 Pkg 前应确认本次资源构建对应的自动 Upload 已成功，不再依赖 Artifact 构建时临时查询或把未发布 BuildRes HEAD 混入代码包。`UPLOAD_WECHAT` 仅控制 Pkg 上传微信开发版，与资源 Upload 是两条独立链路。
- 微信 Debug 调试面板：`BUILD_DEBUG=true` 时打包工具与其他平台一致临时定义 `DEBUG_MODE`，Release 临时移除并在构建后恢复 `csc.rsp`；GM 命令、调试信息面板和调试日志只在 Debug 启用。微信 Pkg 首次启动延迟初始化 `ResourceModule`，`GMModule` 必须等到资源模块就绪后再打开 `ShellDebugInfoPanel`，成功后输出 `[GM] 调试信息面板已打开`，避免首次请求被未初始化的资源加载器忽略并永久标记为已打开。
- `ResourceHotUpdateRuntimeInstaller`：保留 `InstallMobile` 原样服务 Android/iOS；新增 `InstallWeChat`，仅在 `UNITY_WEBGL && !UNITY_EDITOR` 且运行时确认存在 `wx.env.USER_DATA_PATH` 时注入微信文件系统、磁盘空间与下载适配器。模板 `ProjectGameLauncher.ConfigureLaunchModule` 只转发调用，Editor、普通浏览器 WebGL 与 Windows 保持禁用并由 `GameWorld` 注入空权威策略。
- `FilePathHelper`、`AssetBundleLoad`：Bundle 文件与依赖数据库都先经 `FileMgr` 解析，外存命中时读取热更对象，否则回退包内路径；依赖数据库不存在、为空或解析失败时返回明确失败，不再只写日志后继续。
- `TableModule`、`ResourceModule`、`ReloadResNode`：配表路径经 `FileMgr` 解析并新增 `ReloadAll()`；`ReloadRes` 在快照结论为 Updated 时重建 ResourceModule，并在微信 Pkg 首次外部资源引导的 UpToDate 结论下完成一次延迟初始化，先检查数据库初始化错误，再分帧重载已登记配表，任一初始化或配表加载失败都停留在节点错误状态。Android/iOS 的 UpToDate 仍直接跳过，不重复初始化。`ResourceModule` 在延迟状态下对同步/异步加载返回未就绪结果，不访问空的 Bundle 加载器。
- 登录区服列表通过 `config/login_server` 配表加载并由工程侧 `LoginServerTableAdapter` 刷新 `LoginModule`，资源热更后随 `TableModule.ReloadAll()` 自动重载；不得再作为 UI JSON 或 `ui/internal/login/login_servers` Bundle 随 UI 打包。
- `ShaderWarmupRunner`、`CompileShaderNode`：热更正式启动成功后加载 character、particle、scene、ui 四个 ShaderBundle，再调用 `Shader.WarmupAllShaders`。`hotupdate.json.enableShaderVariantCollectionWarmup` 控制是否对 Bundle 内的 `ShaderVariantCollection` 执行 WarmUp，字段缺省和打包器默认值均为 `false`；资源更新卸载旧 Bundle 后会重新绑定 UGUI 默认和 ImageEffect Shader，微信 Pkg 的 UpToDate 首次外部资源引导也会补注册此前延迟的 UI 默认 Shader。
- `AndroidPlatformFileProvider`、`SystemResourceHotUpdateFileSystem`：Android 包内资源通过 `AssetFileHandler` 同步读取，调用方缓冲区直接读入且复制到外存走原生流式接口，外存继续使用 System.IO 原子替换；Android Debug 包显式允许内网 HTTP，Release 包保持只允许 HTTPS。微信通过 `WeChatNative`、`SpacetimeWeChatNative.jslib`、`WeChatResourceHotUpdateFileSystem`、`WeChatResourceHotUpdateDownloader` 和 `WeChatResourceHotUpdateDownloadOperation` 把虚拟根 `/spacetime-wechat/` 映射到 `wx.env.USER_DATA_PATH`；外存 Bundle、配表和依赖数据库经 `ResourceFileReader` 同步读取后交给内存流加载，Android APK 和 iOS 仍走原分支。

对应测试位于 `Tests/Editor/ResourceHotUpdate/` 与 `Tests/Editor/ParamReaderTest.cs`，包含运行配置与包内清单组装、具体错误传播、Android 适配器非目标平台闭环失败、禁用时残留隔离、模块初始化前策略准备与安全回退、Bundle/配表外存路径、依赖数据库初始化失败、ShaderBundle 加载与变体预热、配表重载与阶段快照、ReloadRes、Update 节点同步/跨帧推进、展示层启用状态、失败重试、协程异常释放、并发上限与活动字节、延迟重试防死锁、失败中止清理、零分配数值解析断言、本机临时 HTTP 服务以及编排重试/恢复/双根目录容量测试，并驱动真实 `UnityWebRequest` 的成功、超限和 404 场景。

2026-12-25 新增 `ResourceHotUpdateWeChatAdapterTest` 验证虚拟根下压缩资源安装、微信适配器非目标平台失败关闭；该测试通过。本轮 `ResourceHotUpdate` 过滤运行 93 项，91 项通过，2 项依赖本地 `client/project/BuildRes` 不存在的数据库失败用例因当前工作副本存在该资源目录而失败，与本次微信适配改动无关。新增延迟初始化、TableLoad 跳过、UpToDate 首次引导和 Android/iOS 保持立即初始化的回归用例均已通过。

2026-12-20 iOS 空逻辑基线真机验收：Debug IPA 保留物理资源作为启动兜底，但 `packageVersion=0`、`internal_file_list.txt` 为零字节。首次启动从 `localpatchserver` 请求入口、完整清单和 38 个资源对象，全部返回 200；第二次启动只重新获取入口与完整清单，资源对象请求数为 0，证明完整下载、校验落盘、外存覆盖与重启复用链路成立。

## 微信小游戏启动联调记录

2026-12-25 微信开发者工具联调确认并修复以下启动问题，后续排查按这些边界检查：

- 微信环境识别：`SpacetimeWeChatNative.jslib` 中 `$SPWXBridge` 只用于 Emscripten 库符号声明，生成物会变为 `var SPWXBridge`，函数体必须引用 `SPWXBridge`。误写为 `$SPWXBridge` 会抛 `ReferenceError`，`WeChatNative.isSupported` 返回 `false`，导致 `InstallWeChat` 未安装提供器，并连锁出现 `assetbundledb`、UI Shader 和配表缺失错误。
- 微信默认启动封面：橙色背景、Unity Logo、绿色进度条和阶段文案来自转换 SDK 的 `wx-game-kit/config.json` 的 `loadingPage`，不是 `PlayerSettings.SplashScreen`。2026-12-26 起保留 SDK 默认文本（首次加载请耐心等待、正在加载资源、编译中、初始化中、开始游戏）和默认绿色进度条动画，仅将 `iconConfig.visible` 设为 `false` 隐藏 Unity Logo。启动封面背景使用 `Assets/UI/Internal/Splash/wechat_loading_background.jpg` 专用构建输入（1920×886、约 348 KB，位于不参与 UI 打包的闪屏源图目录，不进入 Resources 或 AssetBundle）；`PlayerBuilder_WeChat` 只原样复制为包内 `wx-game-kit/images/loading_background.jpg`，并把 `loadingPage.materialConfig.backgroundImage` 指向该文件。保持 `loadingPage.using=true` 与 `visible=true`，不能改成 `using=false`（插件初始化不完整会报 `i is not a function`），也不能只设 `visible=false`（引擎加载阶段会露出黑屏）。SDK 进度条是按阶段文案和 `totalLaunchTime` 推进的时间动画，不是下载字节百分比。
- 微信客户端原生启动层：带游戏图标、名称、“小游戏”和健康游戏忠告的深色启动页由微信客户端展示，游戏代码不能关闭；它不属于转换 SDK 的 `loadingPage`，也不要用修改配置或注入 `wx.hideLoading` 的方式尝试关闭。
- 开发者工具的灰色“正在加载”：它是叠在 SDK `loadingPage` 上方的平台提示，不属于 `textConfig`，也不是游戏 UI 或 Shader。2026-12-25 的第 8 版实测在纯白过渡阶段仍能看到该灰色圆角条，并会短暂覆盖到 Unity 第一张闪屏淡入阶段。随后用不改仓库的临时探针，把 `wx.hideLoading` 放到 `game.js` 最先导入的模块里并每 16 ms 调用一次：15 秒内调用 804 次（之前单次调用的回调为 `errMsg=hideLoading:ok`），纯白阶段和第一张闪屏淡入阶段的灰色条仍存在，最后由平台自行消失。因此回调成功不代表提示被游戏隐藏，项目侧没有可控制它的配置入口；不要把 `wx.hideLoading` 注入或修改 SDK 生成物作为正式修复。开发者工具不能证明真机一定显示这条灰色提示，最终以微信平台开发版的真机预览为准。
- 游戏内两段闪屏：微信小游戏包不包含可通过 `System.IO` 同步读取的 `StreamingAssets`。`PlayerBuilder_WeChat` 构建完成后把两张源图写入 `minigame/wx-game-kit/images/`；WebGL 下 `SplashPanel` 通过 `WeChatNative.ReadPackageFile` → jslib `SPWX_ReadPackageFile` 同步读取包内 PNG 字节并解码。该方式不修改通用 `SplashPanel.prefab`、不向 `Resources` 注入临时资源，Android/iOS/Windows 继续按原逻辑读取 `StreamingAssets`，不影响其预制体和包体。
- UI 默认 Shader：`SpaceTime/UI/Default` 的 `#pragma target 4.5` 在 WebGL 目标下会生成 `#version 310 es`，而 WebGL2 / 微信小游戏仅支持 GLSL ES 3.00（`#version 300 es`），运行时会报该 Shader 不受支持并导致界面变成洋红色。已改为 `#pragma target 3.0`；它不是微信专用限制，Android、iOS、Windows 同样支持 SM3.0，且本 Shader 未使用 4.5 专属能力，不要改回 4.5。修改 Shader 源后必须重新执行微信 Shader 资源任务并上传新的资源版本，再重新构建微信 Pkg。
- 微信 `Shader warmup`：WebGL 下 `Shader.WarmupAllShaders()` 在主线程同步执行，开发者工具实测阻塞 48.9 秒，进度面板会一直停在“正在预热着色器”。`CompileShaderNode` 对 WebGL 只保留首屏必需的 `UIDefaultShader.Reset/Register`（Updated 后重置，微信 UpToDate 首次引导也补注册），跳过四个 ShaderBundle 预加载、变体集合预热和全量预热；日志输出“微信小游戏跳过 Shader warmup，仅注册 UI Shader”。Android/iOS 的既有预热链路保持不变。跳过意味着部分非首屏 Shader 的首次实际使用可能承担编译成本，后续应通过真实变体集合按需优化，不能把该 WebGL 分支当作移动端结论。
- 阶段计时日志：环境检测、配置读取、提供器组装、资源模块初始化、`Update`、`ReloadRes`、Shader 注册、两段闪屏播放/淡出和切换到加载背景均输出毫秒耗时及 `Unity运行`（`Time.realtimeSinceStartupAsDouble`）。排查启动总耗时按同一次运行的日志顺序对齐；SDK 自身的 `[PLUGIN TIME LOG]` 使用其内部时钟，不与 Unity 运行时间混加。`SplashPanel` 另输出两张包内贴图读取字节数和实际显示文件名，用于确认读取的是游戏闪屏而非 SDK 默认封面。
- 定位日志：微信环境检测会输出 `Supported`/`LaunchModule`，提供器输出组装状态、配置与空清单字节数，`ResourceModule` 输出延迟/完成状态，`ReloadResNode` 输出 Updated 与首次外部引导标记，`UpdateNode` 输出最终版本、文件、字节统计与耗时，`UIDefaultShader` 输出 Shader 是否找到及 `isSupported`，`SplashPanel` 输出微信包内/外部贴图载入数量、文件名和播放耗时，`PlayerBuilder` 输出闪屏包内写入、微信启动封面背景复制与默认启动封面配置结果。
- 微信官方“预下载/资源预热”只缓存 UnityLoader 网络层请求（建议约 3–5 MB、10 个文件内），不会写入热更外存清单或 `/spacetime-wechat/Res`，不能替代“Update 下载完成后再初始化资源模块、配表和 Shader”的启动顺序修复。

2026-12-25 Jenkins `spacetime_template_WeChat_Pkg #8`（代码 `0.0.8`、资源 `r3`、Debug 包）的旧纯白过渡方案记录：包内 `loadingPage.using=true`、`materialConfig.backgroundImage` 为 `wx-game-kit/images/splash_white.png`，提示文字为空、`iconConfig.visible=false`、进度条轨道透明。开发者工具刷新时观察到旧画面结束后短暂黑屏，接着纯白约 2.3–2.5 秒，再切换到 Unity 第一张闪屏；白底上没有 Unity Logo、文字、进度条，但开发者工具的灰色“正在加载”仍存在。该方案导致玩家看不到真实加载阶段和进度动画，已于 2026-12-26 被“微信专用背景 + SDK 默认文案/进度条、仅隐藏 Logo”方案替换。

## `Shader.WarmupAllShaders()` 首次启动阻塞说明

2026-12-20 的 iOS 真机验收中，更新完成后启动进度停留在第 5 个 Shader 预热步骤，看起来像卡死。设备控制台证明调用最终正常返回并进入登录界面，本次不是异常死锁：

```text
UnityEngine.Shader:WarmupAllShaders()
Shader warmup: 62 shaders 1990 combinations 0.195s
[ResourceHotUpdate] Shader 预热完成 Bundles=4，Collections=0
[Login] 登录界面已打开
```

`CompileShaderNode` 的前四步分别加载 character、particle、scene、ui 四个 ShaderBundle，第 5 步执行一次 `Shader.WarmupAllShaders()`。该 Unity API 只能在主线程同步执行，首次启动时 Metal 需要编译 62 个 Shader 的 1990 个组合；原生调用结束前 Unity 无法继续渲染或处理输入，因此界面会一直停在第 5 步，且完成前没有 Core 侧开始日志。上述 `0.195s` 是已经存在 Metal 管线缓存后的再次启动耗时，不代表首次冷启动耗时。

同时，四个 ShaderBundle 当前没有实际加载到 `ShaderVariantCollection`，日志中的 `Collections=0` 说明前四步只完成了 Bundle 加载，没有通过变体集合分流预热；全部工作都集中在第 5 步的全量调用中。运行配置新增 `enableShaderVariantCollectionWarmup`，默认关闭；关闭时即使以后 Bundle 中出现变体集合，也只统计发现数量并跳过 `ShaderVariantCollection.WarmUp()`，仍保留第 5 步全量预热。

当前行为与限制：

- 保留第 5 步全量预热，避免把 Metal 管线首次编译延迟到登录或战斗渲染时产生运行时卡顿。
- `ShaderVariantCollection.WarmUp()` 通过 `enableShaderVariantCollectionWarmup` 暂时关闭，待正式接入变体集合产物后再显式开启。
- `Shader.WarmupAllShaders()` 是同步原生调用，不能拆帧、后台执行或通过取消令牌中止；异常捕获只能处理托管异常，不能让阻塞中的原生编译提前返回。
- 排查时应同时查看等待时间、设备控制台是否最终输出 `Shader warmup: ...` 和 `[ResourceHotUpdate] Shader 预热完成`；只有原生调用持续不返回且无完成日志时才按卡死处理。

后续性能优化方向是把真实有效的 Shader 变体集合打进四个 ShaderBundle，由 `ShaderWarmupRunner` 跨帧逐个调用 `ShaderVariantCollection.WarmUp()`，再评估是否还需要全量预热。完成该优化前，不以缩短进度或直接删除第 5 步来掩盖首次 Metal 编译成本。
