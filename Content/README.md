# 你的内容放这里

这个目录默认是空的。你写的 JSON 放在这里，构建时会编进 DLL。

```
Content/
  items/        物品
  machines/     机器
  npcs/         人物与对话（夜间 NPC、白天特殊顾客的对话树）
  locations/    夜间地点
  visitors/     白天访客（普通顾客 / 特殊顾客）
  archetypes/   自定义顾客身份（阵营/收购规则/标签）
  quests/       任务
  shops/        商店
  loot/         掉落表
  events/       夜幕事件
  upgrades/     研究节点
  scenarios/    开局场景
  perks/        天赋
  factions/     势力
  codex/        档案
  docs/         可读文件
  panels/       声明式面板
```

## 子目录：只是整理，不影响 id

`visitors/`、`npcs/` 等目录**可以随便分子目录**，任意深度都行：

```
Content/
  visitors/
    Nikke/nk_idoll_ocean.json
    OuterRims/nk_guide_1.json
  npcs/
    Nikke/nk_soldier_ow.json
    OuterRims/nk_guide_1.json
```

加载器按 `Content/<folder>/` 前缀递归匹配，所以子目录只是给人看的分类；
**id 仍然是全局唯一的**，和文件放在哪一层无关。规则：

- 文件名里**不要带额外的点**（资源名会把点当路径分隔符），`nk_x.json` 可以，`nk_x.v2.json` 不行；
- 移动文件不会改 id，已经发出去的存档不受影响；
- 同类内容用同一套目录语言（建议 ASCII：`Nikke`、`OuterRims`），别一半中文一半英文。

详细约定见 [`../Docs/09-内容组织.md`](../Docs/09-内容组织.md)。

最少的一步：复制 `../Templates/` 里对应文件，改 `id` 和文案，统一用 `nk_` 前缀
（发布后 id 不能改）。

- 全部字段说明：`../Docs/02-内容编写.md`
- 从零开始一个内容包：`../Docs/08-开始你的内容包.md`