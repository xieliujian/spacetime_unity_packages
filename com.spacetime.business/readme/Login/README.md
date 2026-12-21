# 登录模块

`LoginModule` 负责登录界面、区服选择、账号与协议状态，以及登录结果通知。

## 区服配表

登录区服源表固定为 `design/table/login_server.xlsx`，包含以下客户端字段：

| 字段 | 类型 | 说明 |
| --- | --- | --- |
| `Id` | `int` | 区服主键 |
| `Name` | `string` | 界面显示名称 |
| `Ip` | `string` | 连接地址 |
| `Port` | `int` | 连接端口 |
| `LoadState` | `int` | `0` 流畅、`1` 繁忙、`2` 维护 |
| `IsNew` | `bool` | 是否显示新服标记 |

配置打包流程生成 `BuildRes/config/login_server.txt` 与 `.bytes`，代码生成流程生成 `ST.Table.TD_LoginServer` 与 `ST.Table.TD_LoginServerTable`。

## 注册与加载

`LoginModule.DoInit()` 早于启动节点的 `TableLoadNode` 执行，因此只初始化默认区服并恢复本地持久化状态。工程启动器创建表适配器后注册 `login_server`：

```csharp
TableModule tableModule = TableModule.S;
LoginServerTableAdapter.Register(tableModule);
```

`LoginServerTableAdapter` 位于模板工程侧，负责把生成表转换成 `LoginServerInfo` 并调用 `LoginModule.ReplaceServers`。区服表属于登录必需配置，按非可选表注册；文件缺失或解析失败会阻止启动流程继续。

区服表加载成功后，登录模块会复制数据、为空名称补默认值并校正当前选中区服。资源热更成功后，`TableModule.ReloadAll()` 会再次触发同一解析回调，因此无需在 UI Bundle 中维护另一份区服配置。
