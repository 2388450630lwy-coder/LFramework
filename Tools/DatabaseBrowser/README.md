# MongoDB 编辑器查询工具

Unity 菜单：`游戏框架/服务器/数据库浏览器`。

- 默认从 `Server/Fantasy.config` 的第一个 MongoDB 配置读取 URI 和数据库名，不自动连接。
- 点击「连接」列出数据库并加载当前数据库的集合。权限不允许列出数据库时，直接填写数据库名并点击「刷新集合」。
- 点击左侧集合即可查询文档，支持 Filter、Sort、Projection、每页 1–100 条、上一页、下一页和复制 JSON。
- 查询字段接受 MongoDB JSON / Extended JSON，不执行 JavaScript。默认按照 `_id` 升序分页；自定义排序时建议包含 `_id` 保持顺序稳定。
- 示例 Filter：`{"Level":{"$gte":10}}`；Sort：`{"Level":-1,"_id":1}`；Projection：`{"PasswordHash":0}`。
- 「一键删档」会在确认后删除当前数据库 `Accounts` 集合中的全部存档，不删除数据库或其他集合，也不执行任意命令。

需要 .NET 10 SDK。Unity 通过标准输入向此独立进程传入请求，URI 不写入命令行或 EditorPrefs。
窗口左侧可填写 `dotnet` 的绝对路径；首次查询会自动还原 NuGet 包并编译，需能访问 NuGet。
工具从系统临时目录启动，独立发现本机 SDK，不受服务端 `global.json` 固定版本影响。

单次数据库请求最长约 15 秒，包含首次还原/编译的整个进程最多等待两分钟。关闭窗口取消当前请求。
页面通过额外读取一条记录判断是否存在下一页，不扫描整个集合计数。

手动构建时，在仓库目录之外执行（避免服务端 SDK 固定版本）：

```sh
cd /tmp
dotnet build /absolute/path/UnityFramework/Tools/DatabaseBrowser/DatabaseBrowser.csproj -c Release
```
