# Tables

Luban 配表与工具统一目录（与 `client` 同级，例如 `trunk/Tables`）。

- `Excel/`：Excel 源表与 `luban.conf` / `gen.bat`
- `Excel/Data/`：业务 Excel（编辑器扫描此目录）
- `Excel/Defines/`：类型定义
- `Tools/Luban/`：Luban 导表工具（`Luban.dll`）

基础业务表、字段语义和校验规则见 [Excel/BasicTables.md](Excel/BasicTables.md)。

Unity 菜单：`游戏框架/Luban/配表编辑器`

生成输出（写入 Unity 工程 `client`）：
- 代码 → `client/Assets/Scripts/HotPatch/Tables`
- 数据 → `client/Assets/GameRes/Table`
