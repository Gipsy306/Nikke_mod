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

### items 的子分类

```
Content/items/
  nk_material/   材料（芯尘、破碎核心、可塑性植入材料、神镉矿石 / 矿渣 / 锭 / 废料）
  nk_doc/        文件类（笔记本、名片）
  nk_module/     模组部件 / 代码手册 / 转译器（推进器、高级增强器、11 张手册、代码手册转译器）
  nk_chip/       数据芯片 / 通用主机（战斗数据辑、自定密钥、火力/防御/辅助型主机）
  nk_container/  储物容器（初级芯尘盒、初级数据盒、模组箱子）
  nk_jewel/      珠宝（心型 / 紫色 / 蓝色）
  nk_tool/       工具 / 熔炉催化剂 / 分析仪（生长晶石、活性中和剂、【锈蚀虫】、熔融电极、冰晶石、矿石成分分析仪）
  nk_food/       食物（预留）
```

贴图放在 `Textures/Items/<同名分类>/`；构建时扁平化到 `Mods/Nikke/Textures/Items/`。
子目录只是分类，**id 仍然全局唯一**，移动文件不影响存档。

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