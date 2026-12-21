# GM 模块

`GMModule` 提供 GM 命令注册、执行、输出、历史、收藏和 GMBoxPanel 面板。

## 注册模块

在游戏启动器的业务模块列表中加入 `GMModule`，并在核心 `TableModule` 创建后登记 GM 表解析回调。

```csharp
protected override void CollectBusinessModules(List<ILogicModule> modules)
{
    GMTableAdapter.Register(TableModule.S);

    GMModule gmModule = new GMModule();
    modules.Add(gmModule);
}
```

`GMTableAdapter` 放在工程侧，负责把生成的 `TD_GmListTable` 转成 `GMCommandPreset`。

## 面板路径

默认编辑器面板路径为 `Resources/PanelUI/Debug/`，对应 `Assets/Resources/PanelUI/Debug/GMBoxPanel.prefab`；运行时 Bundle 路径仍为 `ui/prefab/`。如果工程的 `IResourceConfig.editorPathPrefix` 不同，在启动时覆盖：

```csharp
GMModule.S.ConfigurePanel("UI/prefab/", "GMBoxPanel");
```

预制体源文件位于 `client/art/ui/Assets/Resources/PanelUI/Debug/GMBoxPanel.prefab`，运行时由 `UIBuilder` 按文件名打包为 `ui/prefab/gmboxpanel`。

## 表加载

表文件固定为 `BuildRes/config/gm_list.txt` 和 `BuildRes/config/gm_list.bytes`。

```csharp
#if USE_TABLE_BYTES || FORCE_TABLE_BYTES_FILE
    // 读取 gm_list.bytes
#else
    // 读取 gm_list.txt
#endif
```

`TableModule` 由核心 `TableLoadNode` 驱动，按帧预算加载已登记表。GM 表按可选表处理，读取失败只记录警告。

## 内置命令

`help`、`clear`、`echo`、`info`、`fps`、`timescale`、`quality`、`resolution`、`vsync`、`targetfps`、`reloadscene`、`openpanel`、`closepanel`、`reloadtable`、`pref`、`screenshot`、`quit`、`gm`。

业务命令通过 `RegisterCommand` 追加。

```csharp
GMModule.S.RegisterCommand("mycmd", OnMyCommand, "我的命令", "命令说明");
```
