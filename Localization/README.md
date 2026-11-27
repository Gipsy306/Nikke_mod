# 你的本地化

`en.csv` / `zh-Hans.csv` 放这里。构建时会与示例包的 CSV **合并**后再部署
（示例在前、你的在后，重复 key 以你的为准）。

规则：

- 文件名 = Unity 语言代码。中文安装常见 `zh`，翻译通常写 `zh-Hans`；
  构建时会自动生成 `zh.csv`（由 `zh-Hans.csv` 复制），两种代码都能命中。
- 一行一个 `key,"value"`；`#` 开头是注释；值里不要出现半角双引号（用 `「」`）。
- 查询顺序：语言选项覆盖表 → `<语言>.csv` → `en.csv` → JSON 原文 → key。

常用键：

```
item.<id>.name/.desc/.flavor
machine.<id>.name/.desc
npc.<id>.name/.title
loc.<id>.name/.header/.desc
loc.<id>.action.<索引，从0开始>
dlg.<npc>.<node>            对话正文（变体用 .v2/.v3）
dlg.<npc>.<node>.c<序号>     选项（从1开始）
quest.<id>.title / .stage.<n>
shop.<id>.title/.desc
faction.<id>.name/.desc
ui.*                        界面文本
```