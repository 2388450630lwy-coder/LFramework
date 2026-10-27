# Unity 6 迁移与验证记录

日期：2026-10-28（Asia/Shanghai）

## 结果与入口
- 源目录：D:\Fork\trunk。迁移前后对 13,328 个非缓存文件建立/比对 SHA-256 基线，内容变更数为 0；未在源目录启动 Unity、执行构建或提交 Git。
- 目标目录：E:\Trunk；Unity 工程：E:\Trunk\client。
- 编辑器：6000.4.2f1（7a4c1aeef971），D:\softWare\Unity6\Editor\Unity.exe。
- 双击 E:\Trunk\OpenUnity6.bat 打开工程，或在 Unity Hub 中添加 E:\Trunk\client。
- 服务器入口仍为 E:\Trunk\Server\StartServer.bat。联调启动的临时服务器已关闭。

## 迁移内容
- 保留 client、Server、Tables、Tools、Fmod 的同级布局以及资源 .meta/GUID。
- 不复制 .git 历史、旧 Library、Temp、obj、Logs；没有创建分支或提交。
- URP/Core 升级为 17.4.0；uGUI 升级为 2.0.0（包含 TMP），移除独立旧版 TextMeshPro 包；Test Framework 升级为 1.6.0。
- 四个 Git 包以内嵌包形式固定原版本，避免目标 exFAT 盘 Git 包解析失败：Cursor、HybridCLR 8.11.0、Luban、UniTask 2.5.10。对应原锁定提交分别为 fd8ff1fb700caf062eb5cce364c1d0a85f99ebe6、4feac30cb2e105992986c737f7f54992b8300e1a、061314200e2f03307c4d90b448e1de7b85431905、a9e27c03d411d2fca01cc7410c24c97cd77cb539。
- 修复 UIText 枚举上的无效 SerializeField 标记；为场景模块明确指定 YooAsset.SceneHandle，消除 Unity 6 新增同名类型冲突。
- 更新 GraphicsSettings、MaterialProperty/ShaderPropertyType 等编辑器 API。
- 调试器剪贴板改用 GUIUtility.systemCopyBuffer，避免静态创建 TextEditor 在 Unity 6 构建期间抛异常。
- 升级 URP 全局配置、六档管线资源、材质版本和 TMP Essential Resources；保留原默认中文字体及其他 TMP 项目配置。
- 原 Unity 2022 Bundles、旧生成的 IDE 项目文件、部分旧 HybridCLR 原生缓存已放入 MigrationBackup，不能当作 Unity 6 发布产物使用。

## 已通过验证
| 项目 | 结果 |
| --- | --- |
| 服务器 dotnet build（.NET SDK 10.0.100） | 0 警告、0 错误 |
| Luban 配表导出 | 退出码 0 |
| 网络协议导出 | 退出码 0 |
| Unity 6000.4.2f1 脚本编译 | 通过 |
| 启动场景脚本检查 | 2 个场景，无丢失脚本 |
| 项目 Shader 导入检查 | 18 个 Shader，0 错误 |
| Windows x64 Mono 开发构建 | 通过，最终批处理退出码 0 |
| 30 秒编辑器 Play 冒烟 | Launcher 进入 GameApp，无 Error/Exception/Assert |
| 本地客户端/服务器联调 | Gate 监听 127.0.0.1:20000，demo 登录成功 |
| 改动代码 diff --check | 通过（按 Windows CRLF 检查） |

E 盘为 exFAT USB 移动盘，直接首次展开包依赖非常慢。本次 Unity 编译、场景、构建及 Play 验证在本机 NTFS 临时副本进行，修复和升级资源同步回 E:\Trunk，并校验对应源文件一致性。E 盘直接首次导入未完成，已停止对应批处理；首次从目标目录打开仍需等待 Unity 生成 Library。临时验证脚本 Unity6PlaySmoke 不放入目标工程。

原始验证日志位于 E:\Trunk\MigrationReports。scene-validation.txt 为最后一次场景检查；stage-final-build.log 为最终 Mono 构建；stage-play-2.log 包含 demo 登录成功记录。

## 尚未验证 / 正式发布前必须完成
1. 本机 Unity 6 只安装了 Windows Mono 支持，没有 Windows IL2CPP 模块。本次没有验证 IL2CPP/HybridCLR 原生构建；目标项目原来的 IL2CPP 后端和 HybridCLR enable 设置已恢复，没有为了验证永久改成 Mono。
2. 在 Unity Hub 给 6000.4.2f1 安装 Windows Build Support (IL2CPP)，准备对应 C++ 工具链，再重新执行 HybridCLR Installer 和 Generate/All，验证其对 6000.4.2f1 的原生兼容性。
3. Assets/GameRes/DLL 中保留的 .dll.bytes 来自原工程，不是本次 Unity 6 发布产物。正式热更新前必须用 Unity 6 重新生成 AOT 补充元数据、热更新 DLL，以及全部 YooAsset AssetBundle/清单；不要发布 MigrationBackup 中的旧 Bundles。
4. Mono 构建只是构建链路验证，不代表完整离线发行包；资源服务器发布、热更新下载、IL2CPP、Android/iOS、长时间游戏与逐场景视觉回归尚未验证。
5. 移动盘能保存工程，但首次导入和日常增量编译明显慢于本机 NTFS SSD；请勿在 Unity 使用 E 盘时拔出移动盘。
