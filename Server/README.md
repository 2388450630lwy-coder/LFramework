# 账号与基础玩家存档

## 本地运行

1. 启动 MongoDB，默认地址为 `127.0.0.1:27017`。
2. 运行 `Server/StartServer.bat`，启动 TCP Gate，端口为 `20000`。
3. Unity 进入 Play 模式，打开「游戏框架 → 服务器 → 服务器工具」。
4. 输入账号、密码，先点「注册」，再点「登录」。
5. 修改昵称，点「保存昵称」；可通过「读存档」重新读取数据库中的结果。
6. 点击「断开」后需重新登录。玩家 ID 和已保存的昵称在重启服务器后保持不变。

连接配置统一位于 `Server/Fantasy.config`。本地默认数据库为 `fantasy_main`，集合为 `Accounts`。
账号、密码派生结果和基础玩家存档保存在同一文档，注册采用一次插入，账号唯一索引为 `NormalizedAccount_Unique`。

## 行为约定

- 账号：去掉首尾空格后为 3–32 位 ASCII 字母、数字或下划线，登录与唯一性比较不区分大小写。
- LoginGUI 的测试账号区只需输入已注册账号，点击「进入游戏」即可免密登录并读取原存档。该区只在编辑器或 Development Build 显示；服务端必须使用 Debug 构建（`StartServer.bat` 默认如此），Release 构建拒绝此入口。测试登录不会自动注册，也不会修改原密码。
- 密码：8–128 位，使用随机盐和 PBKDF2-HMAC-SHA256 保存派生结果，不保存明文。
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

Unity Play 模式还可运行「游戏框架 → 服务器 → 校验账号与存档」，直接验证客户端服务、模型及断线重连流程。
此命令会在当前连接的开发数据库中创建 `unity_checks_` 开头的测试账号。
