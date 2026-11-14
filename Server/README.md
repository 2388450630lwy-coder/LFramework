# 账号与基础玩家存档

## 本地运行

1. 启动 MongoDB，默认地址为 `127.0.0.1:27017`。
2. 运行 `Server/StartServer.bat`，启动 TCP Gate，端口为 `20000`。
3. Unity 编辑器进入 Play 模式，在 LoginGUI 中输入账号并点击「进入游戏」。
4. 账号不存在时自动创建并落库，已存在时读取原存档，无需单独注册。
5. 断线后需重新登录。玩家 ID 和已保存的昵称在重启服务器后保持不变。

连接配置统一位于 `Server/Fantasy.config`。本地默认数据库为 `fantasy_main`，集合为 `Accounts`。
账号和基础玩家存档保存在同一文档，不保存密码或密码派生字段，账号唯一索引为 `NormalizedAccount_Unique`。

## 行为约定

- 账号：去掉首尾空格后为 3–32 位 ASCII 字母、数字或下划线，登录与唯一性比较不区分大小写。
- LoginGUI 的账号直登区只在 Unity 编辑器显示；服务端必须使用 Debug 构建（`StartServer.bat` 默认如此）。
- 登录与创建账号共用查找或创建逻辑：不存在则创建，已存在则返回原账号，不重置存档；并发请求只生成一条记录。创建账号接口仅返回玩家 ID，登录接口还会建立 Session 身份。
- SDK 登录与服务端验票尚未接入，非测试登录暂不开放；Release 拒绝账号直登与创建请求。正式客户端使用渠道登录界面，后续需接入 SDK 验票，再使用已验证的身份查找或创建账号。
- 服务启动时移除旧文档中的 `PasswordSalt`、`PasswordHash`、`PasswordIterations`，保留账号 ID、昵称、等级、经验及时间字段。
- 昵称：去掉首尾空格后为 1–24 个字符，不允许控制字符。
- 新玩家初始等级为 1、经验为 0。客户端仅能修改昵称，等级和经验由服务器维护。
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
