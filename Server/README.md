# 账号与基础玩家存档

## 本地运行

1. 启动 MongoDB，默认地址为 `127.0.0.1:27017`。
2. Windows 运行 `Server/StartServer.bat`，Mac 运行 `bash Server/StartServer.sh`，启动 TCP Gate，端口为 `20000`。
3. Unity 编辑器进入 Play 模式，在 LoginGUI 中输入账号并点击「进入游戏」。
4. 账号不存在时自动创建并落库，已存在时读取原存档，无需单独注册。
5. 大厅断线后，客户端会自动重连并重新认证同一账号。玩家快照同步完成后恢复操作。玩家 ID 和已保存的昵称在重启服务器后保持不变。

停止服务器：Windows 运行 `Server/StopServer.bat`，Mac 运行 `bash Server/StopServer.sh`。
Unity「游戏框架/服务器/服务器工具」会自动选择当前平台的脚本；Mac 启动时在终端显示构建和运行日志。
Mac 脚本使用本机已安装的 .NET SDK 构建，需要安装 .NET 10 SDK。

连接配置统一位于 `Server/Fantasy.config`。本地默认数据库为 `fantasy_main`，集合为 `Accounts`。
账号和基础玩家存档保存在同一文档，不保存密码或密码派生字段，账号唯一索引为 `NormalizedAccount_Unique`。

## 行为约定

- 账号：去掉首尾空格后为 3–32 位 ASCII 字母、数字或下划线，登录与唯一性比较不区分大小写。
- LoginGUI 的账号直登区只在 Unity 编辑器显示；服务端必须使用 Debug 构建（`StartServer.bat` 默认如此）。
- 登录与创建账号共用查找或创建逻辑：不存在则创建，已存在则返回原账号，不重置存档；并发请求只生成一条记录。创建账号接口仅返回玩家 ID，登录接口还会建立 Session 身份。
- SDK 登录与服务端验票尚未接入，非测试登录暂不开放；Release 拒绝账号直登与创建请求。正式客户端使用渠道登录界面，后续需接入 SDK 验票，再使用已验证的身份查找或创建账号。
- 昵称：去掉首尾空格后为 1–24 个字符，不允许控制字符。
- 新玩家初始等级为 1、经验为 0。等级和经验由服务器维护，客户端可修改昵称和装备外观。
- 新玩家物品由 `GlobalData.DefaultPlayerRewardId` 指向的奖励组初始化：金币 100、钻石 10、默认头像和头像框各 1；装备由 `DefaultPlayerAvatarId`、`DefaultPlayerAvatarFrameId` 指定。
- 默认物品仅在创建账号并落库时写入。重复登录不会重置数量；旧账号不补发，缺省物品列表为空、外观 ID 为 0。
- 玩家物品和装备保存在同一 Accounts 文档中。登录、拉取玩家、修改昵称和设置外观均返回完整快照。物品数量使用 Int64。
- `Items` 保存背包库存，`Appearances` 保存已解锁外观和到期时间。开发期更换存档结构时，由开发者手动清理旧账号数据。
- 服务端发放奖励时合并同一物品 ID 的数量，超过 `MaxStack` 时整组发放失败。使用外观券时按数量扣券，每张增加配表指定的有效期。永久权益拒绝重复使用。
- `C2G_SetAppearance` 按物品类型和外观表 ID 修改一个装备位，服务端只接受已解锁且有效的外观。
- 执行 `Tables/Excel/gen.bat` 同步导出两端配表；服务端构建/发布复制 JSON 到 `Config/Tables`。配表缺失或默认奖励/装备配置无效时启动失败。
- 登录身份绑定当前 Session。Token 仅属于该连接，不提供跨连接免密恢复；断线会清除客户端身份和玩家模型。
- 保存昵称采用原子字段更新，数据库确认后才返回成功，不依赖下线或停服时再写入。
- 数据库和唯一索引初始化失败时，Gate 启动失败。停服时拒绝新的账号业务，并等待在途请求完成。

## 验证

在仓库根目录执行：

```powershell
dotnet build Server/Server.sln -c Debug -p:RestoreLockedMode=true
dotnet build Server/Server.sln -c Release -p:RestoreLockedMode=true
dotnet run --project Server/Tests/Server.Checks.csproj -c Release -- ./Server
```

检查程序使用真实 MongoDB、随机端口和独立的 `fantasy_checks_` 数据库，结束后删除测试数据库。
通过环境变量 `FANTASY_TEST_MONGO_URI` 可指定测试 MongoDB 地址。
