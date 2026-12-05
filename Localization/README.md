# 你的本地化

`en.csv` / `zh-Hans.csv` 放这里；构建时按语言把 CSV 部署到 `Mods\Nikke\Localization\`。

**当前 CSV 只放界面文本（`ui.*`）和两个游戏侧键**：

```
ui.*                        框架窗口/按钮/提示
type_<tag>                  伴生层把自定义类型标签翻译成文字（如 type_nk_rapture_part）
client.<id>                 游戏 ClientName / 电话联系人名字（如 client.nk_client_jin）
```

物品名、描述、访客/NPC 名字、地点、文档、科技树、说明书等**内容文本全部写在
`Content/**/*.json` 里**。CSV 里如果写了同名键，仍然会覆盖 JSON（查询顺序 CSV 优先），
但默认不重复维护。

规则：

- 文件名 = Unity 语言代码。中文安装常见 `zh`，翻译通常写 `zh-Hans`；
  构建时会自动生成 `zh.csv`（由 `zh-Hans.csv` 复制），两种代码都能命中。
- 一行一个 `key,"value"`；`#` 开头是注释；值里不要出现半角双引号（用 `「」`）。
- 查询顺序：语言选项覆盖表 → `<语言>.csv` → `en.csv` → JSON 原文 → key。