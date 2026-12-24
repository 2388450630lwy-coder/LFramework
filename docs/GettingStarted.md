# LFramework 开发指南

[返回项目首页](../README.md) · [快速开始](#快速开始) · [项目结构](#项目结构) · [界面绑定](#界面绑定) · [配表与协议](#配表与协议) · [构建与发布](#构建与发布) · [验证与排查](#验证与排查)

## 快速开始

本地联调的目标是从 Unity 编辑器登录 Gate，创建一个测试账号，再次登录时能读到同一份存档。

| 环境 | 要求 |
| --- | --- |
| Unity | 用 [6000.4.2f1](../client/ProjectSettings/ProjectVersion.txt) 打开 `client/` |
| .NET | 安装 .NET 10 SDK，版本和前滚策略见 [global.json](../global.json) |
| MongoDB | 默认监听 `127.0.0.1:27017`，开发数据库为 `fantasy_main` |

### 1. 获取完整仓库

```powershell
git clone https://github.com/2388450630lwy-coder/LFramework.git
cd LFramework
dotnet --version
```

下面的命令都从仓库根目录执行。[Server/Entity](../Server/Entity/Entity.csproj) 编译时会引用客户端内的 Luban 源码，请保留各目录的相对位置。仓库已包含生成的协议代码和配表数据，首次启动可以直接使用。

### 2. 启动 Gate

先启动本机 MongoDB，再在 PowerShell 中运行以下命令。

```powershell
.\Server\StartServer.bat
```

脚本会编译 Debug 版本并在前台启动 Gate。确认 TCP `20000` 已开始监听后，保留这个窗口。结束联调时，在另一个终端运行 `.\Server\StopServer.bat`。

macOS 使用 `bash Server/StartServer.sh` 和 `bash Server/StopServer.sh`。也可以在 Unity 的 **游戏框架 → 服务器 → 服务器工具** 中启停服务。

### 3. 运行客户端并登录

1. 用 Unity Hub 打开 `client/`，等待依赖导入和脚本编译完成。确认 [PatchSettings](../client/Assets/Resources/PatchSettings/PatchSettings.asset) 的服务器类型为 `Editor`，使用本地模拟资源，无需部署 CDN。
2. 日常联调可点工具栏的 **开始游戏** 直接进入 [GameApp](../client/Assets/GameRes/Art/Scenes/GameApp.unity)。要检查完整的启动和资源加载流程，打开 [Launcher](../client/Assets/Resources/Scene/Launcher.unity) 后按 Play。
3. 在登录界面输入 `dev_001`。首次登录会自动建档。通过 **游戏框架 → 服务器 → 数据库浏览器** 连接本机 MongoDB，记下 `fantasy_main.Accounts` 中对应文档的 `_id`。用同一账号再次登录，应读到原记录。

> **账号直登仅供本地调试。** 该入口只在 Unity Editor 中显示，要求 Gate 使用 Debug 构建。账号不需要密码，Release 会拒绝直登。当前尚未接入 SDK 验票，请勿将调试网关暴露到公网。

## 项目结构

| 目录 | 职责与入口 |
| --- | --- |
| [client](../client/README.md) | Unity 客户端。[Patch](../client/Assets/Scripts/Patch) 负责启动和热更新，[HotPatch](../client/Assets/Scripts/HotPatch) 包含框架和游戏业务 |
| [Server](../Server/README.md) | [Main](../Server/Main) 启动进程，[Entity](../Server/Entity) 定义实体和生成类型，[Hotfix](../Server/Hotfix/Network) 处理登录、玩家资料和外观请求 |
| [Tables](../Tables/README.md) | Excel 源表、Luban 定义、双端导出和数据校验 |
| [Tools](../Tools) | [网络协议](../Tools/NetworkProtocol)、导出工具和 [MongoDB 数据库浏览器](../Tools/DatabaseBrowser/README.md) |
| [Fmod](../Fmod/client/client.fspro) | 独立的 FMOD Studio 工程，目前尚未接入 Unity 客户端 |

完整启动时，`Launcher` 依次准备 `Res`、`Table` 和 `DLL` 三个包，再从 `Res` 进入 `GameApp`。启用 HybridCLR 的 Player 会在进入场景前加载热更程序集。编辑器直接使用已编译的程序集。[GameInit](../client/Assets/Scripts/HotPatch/Core/Common/GameInit.cs) 创建 `GameCenter`，由 [GameContext](../client/Assets/Scripts/HotPatch/Core/Common/GameContext.cs) 注册管理器。

界面由 [UIManager](../client/Assets/Scripts/HotPatch/Core/UI/UIManager.cs) 统一管理。View 转发交互事件，UIModule 将操作交给 Model，Model 处理业务并调用 Service。跨界面的流程可参考 [LogoutController](../client/Assets/Scripts/HotPatch/GamePlay/Controller/LogoutController.cs)。

### Unity 编辑器工具

| 场景 | 工具入口 |
| --- | --- |
| 检查资源引用和实例回收 | [资源调试](../client/Assets/Scripts/Editor/Resource/ResourceDebugWindow.cs) · [对象池调试](../client/Assets/Scripts/Editor/ObjectPool/ObjectPoolDebugWindow.cs) |
| 排查界面刷新和定时任务 | [事件调试](../client/Assets/Scripts/Editor/Event/EventManagerDebugWindow.cs) · [计时器调试](../client/Assets/Scripts/Editor/Timer/TimerManagerDebugWindow.cs) |
| 编辑配置和检查多语言文本 | [配表编辑器](../client/Assets/Scripts/Editor/Luban/LubanEditorWindow.cs) · [本地化调试](../client/Assets/Scripts/Editor/Localization/LocalizationDebugWindow.cs) |
| 本地联调 | [服务器工具](../client/Assets/Scripts/Editor/Server/FantasyServerEditorWindow.cs) · [数据库浏览器](../Tools/DatabaseBrowser/README.md) |

## 界面绑定

以 [ClanGUI.prefab](../client/Assets/GameRes/Art/Prefabs/UI/GUI/ClanGUI.prefab) 和 [ClanGUI.cs](../client/Assets/Scripts/HotPatch/GamePlay/UI/GUI/ClanGUI.cs) 为例。预制体上的 [GUIBinding](../client/Assets/Scripts/HotPatch/Core/UI/View/GUIBinding.cs) 在编辑器中保存对象引用，运行时由 GUI 类的 `FindComponents()` 获取组件。节点名无需添加 `[Button]`、`[GameObject]` 等前缀。

### 在 ClanGUI 中查看一次绑定

打开预制体根节点的 `GUIBinding`，展开 `BtnSearch`。节点是 `Search`，组件是继承自 `Button` 的 [UIButton](../client/Assets/Scripts/ThirdParty/UIComponents/UI/UIButton.cs)。生成器保留兼容的已有字段类型，因此 `ClanGUI.cs` 中的字段仍为 `Button`。

![ClanGUI 中展开的 BtnSearch 绑定](images/clan-gui-binding.png)

### 给界面增加一个 Image 字段

1. 打开预制体，在根节点找到 `GUIBinding`。新界面可通过 **Add Component → UI → GUIBinding** 添加，并将 **GUI 类** 设为已有的 `BaseGUI` 子类名。
2. 假设界面下有一个 `Main/Bg` 节点。点击 **+ 添加组件**，拖入 `Bg`，从下拉列表选择该节点上的 `Image`，将 **名称** 设为 `ImgBg`。如果需要节点本身，选择 `GameObject`。
3. 保存预制体，或点击 **生成绑定** 立即生成并校验。检查对应 GUI 类的字段和 `FindComponents()`，业务逻辑写在生成区域之外。

上例会生成 `ImgBg` 字段，并在 `FindComponents()` 中通过 `Transform.FindComponent<Image>("Main/Bg")` 赋值。生成器只更新已有类中由 `auto-generated fields` 和 `auto-generated find` 标记的两个区域。新建 GUI 类时可参照 `ClanGUI.cs` 保留这两对标记。

下面两行来自 `ClanGUI.cs`，分别绑定返回和搜索按钮。

```csharp
BtnBack = Transform.FindComponent<Button>("Main/Back");
BtnSearch = Transform.FindComponent<Button>("Main/Middle/Search");
```

**移动节点后无需手改路径。** 在 Prefab 模式下保存、自动保存或将实例改动应用到预制体时，[生成器](../client/Assets/Scripts/Editor/UI/Gui/GuiIndexBindingGenerator.cs) 会根据引用重新计算相对路径。只有生成内容变化才会写入脚本。调整颜色、尺寸等属性不会触发脚本重写。

如果节点被删除后重新创建，请重新拖入新节点并选择组件。多个预制体共用一个 GUI 类时，绑定路径和组件必须一致。遇到引用丢失、重名字段或路径歧义时，查看 Console 中的 `[GUIBinding]` 提示，修复后再次生成。

### 检查路径同步和打包结果

1. 在可撤销的本地改动中，将 `Search` 从 `Main/Middle` 移到 `Main` 下并保存预制体。在 `ClanGUI.cs` 中检查 `BtnSearch` 的路径是否变成 `Main/Search`，字段和业务代码应保持原样。
2. 只调整节点尺寸后保存，确认 C# 文件没有新增差异。将节点和尺寸恢复原状，再次保存并确认路径恢复。
3. 使用 YooAsset 的 Scriptable Build Pipeline 构建目标平台的 `Res`。从实际构建产物加载 UI 预制体，递归检查所有子节点，包括非激活节点。分别统计 `GUIBinding` 组件和丢失的脚本引用。最后打开界面，确认绑定字段能找到对应组件。

如果要验证完整发布流程，还需在目标平台的 Player 中加载配套的 `Res` 和 `DLL`。编辑器加载真实 AssetBundle 只能验证资源包这一环。

## 配表与协议

| 修改内容 | Windows PowerShell | macOS |
| --- | --- | --- |
| [Excel 源表](../Tables/Excel/Data) 或 [类型定义](../Tables/Excel/Defines) | `.\Tables\Excel\gen.bat` | `bash Tables/Excel/gen.sh` |
| [外网协议](../Tools/NetworkProtocol/Outer/OuterMessage.proto) 或 [内网协议](../Tools/NetworkProtocol/Inner/InnerMessage.proto) | `.\Tools\export-protocol.bat` | `bash Tools/export-protocol.sh` |

### 导出配表

双端共用的规则字段使用 `c,s` 分组，仅客户端展示的字段使用 `c`。导表脚本生成两端的 C# 和 JSON，校验基础表，生成错误码并回写 Excel 下拉选项。

| 输出 | 客户端 | 服务端 |
| --- | --- | --- |
| 配表类型 | [HotPatch/Tables](../client/Assets/Scripts/HotPatch/Tables) | [Entity/Generate/Tables](../Server/Entity/Generate/Tables) |
| 配表数据 | [GameRes/Table](../client/Assets/GameRes/Table) | [Config/Tables](../Server/Config/Tables) |
| 协议代码 | [Network/Generate/NetworkProtocol](../client/Assets/Scripts/HotPatch/Network/Generate/NetworkProtocol) | [Entity/Generate/NetworkProtocol](../Server/Entity/Generate/NetworkProtocol) |

修改表结构、`GlobalData` 的键名或类型时，使用 **游戏框架 → Luban → 配表编辑器 → 一键打表**。Unity 会额外更新 [ConfigDataManager.g.cs](../client/Assets/Scripts/HotPatch/Core/Config/ConfigDataManager.g.cs) 和 [GlobalData.g.cs](../client/Assets/Scripts/HotPatch/Core/Config/GlobalData.g.cs)，命令行脚本不执行这两步。

### 导出协议

也可以在 **游戏框架 → 服务器 → 服务器工具** 中点击 **导出协议**。修改 `.proto` 后，一起提交源文件、[OpCode.Cache](../Tools/NetworkProtocol/OpCode.Cache) 和双端生成结果，避免操作码不一致。生成目录由 [ExporterSettings.json](../Tools/ProtocolExportTool/ExporterSettings.json) 指定，请勿手改生成代码。

## 构建与发布

YooAsset 的 [资源收集配置](../client/Assets/Resources/PatchSettings/AssetBundleCollectorSetting.asset) 将客户端内容分为 `Res`、`Table`、`DLL` 三个包。根据实际改动选择构建目标。

| 改动 | 发布时需要更新 |
| --- | --- |
| 美术资源、预制体样式或场景 | `Res` |
| GUI 绑定、节点路径发生变化，且生成的 C# 已更新 | **同时发布 `Res` 和 `DLL`**，确保预制体层级与查找路径一致 |
| `HotPatch` 业务代码 | 重新生成热更程序集并发布 `DLL` |
| `Patch` 启动代码或其他 AOT 代码 | 重新构建 Player 母包 |
| 配表 | 导表后发布受影响的 `Table` 和服务端 JSON。若生成代码变化，还要重建对应端的代码 |
| 网络协议 | 导出后重新构建服务端，客户端协议变化时同步发布 `DLL` |
| 服务端业务或 [Fantasy.config](../Server/Fantasy.config) | 重新构建并重启 Gate |

在 Unity 选择 **HybridCLR → Build → BuildAssets And Copy ToAssemblyTextAssetPath**，将热更程序集和 AOT 元数据复制到 [GameRes/DLL](../client/Assets/GameRes/DLL)，再构建 `DLL` 包。首次构建若缺少 AOT 元数据，先为目标平台构建一次 Player。

`GUIBinding` 仅在 `UNITY_EDITOR` 下编译。构建 Player 前会校验绑定，使用 Scriptable Build Pipeline 构建 AssetBundle 时还会剔除绑定组件和对应的脚本引用。绑定过期会中止构建，请先在相关预制体上重新生成并保存。

## 验证与排查

### 服务端检查

[Server.Checks](../Server/Tests/Program.cs) 会分别启动 Debug 和 Release 产物，因此需要先构建两个版本。若本地 Gate 正在运行，请先停服，避免构建时 DLL 被占用。

测试使用真实 MongoDB 和随机端口，结束后清理 `fantasy_checks_` 开头的临时数据库。可用环境变量 `FANTASY_TEST_MONGO_URI` 指定测试实例。

```powershell
dotnet build Server/Server.sln -c Debug -p:RestoreLockedMode=true
dotnet build Server/Server.sln -c Release -p:RestoreLockedMode=true
dotnet run --project Server/Tests/Server.Checks.csproj -c Release -- ./Server
```

### 常见问题

| 现象 | 检查方法 |
| --- | --- |
| Gate 无法启动 | 检查 MongoDB、TCP `20000` 是否被占用，以及 [服务端配表](../Server/Config/Tables) 是否齐全。默认奖励或外观配置无效也会中断启动 |
| 编辑器无法登录 | 对照 [NetworkGateSettings](../client/Assets/Scripts/HotPatch/Core/Network/NetworkGateSettings.cs) 和 [Fantasy.config](../Server/Fantasy.config)，确认连接 `127.0.0.1:20000` 且 Gate 为 Debug 构建 |
| 编辑器正常，打包后找不到控件 | 核对发布的 `Res` 与 `DLL` 是否来自同一次绑定变更。用实际构建的资源包加载并实例化预制体，检查包括非激活子节点在内的完整层级，确认无 `GUIBinding` 残留或 `Missing Script` |
