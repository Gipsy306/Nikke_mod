# 你的内容放这里

这个目录默认是空的。你写的 JSON 放在这里，构建时会编进 DLL。

```
Content/
  items/        物品
  machines/     机器
  npcs/         人物与对话（夜间 NPC、白天特殊顾客的对话树）
  locations/    夜间地点
  visitors/     白天访客（普通顾客 / 特殊顾客）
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

最少的一步：复制 `../Templates/` 里对应文件，改 `id` 和文案，把 `lt_` 前缀换成你自己的
（发布后 id 不能改）。

- 示例章节（可整目录删除）：`../Samples/Undercroft/`
- 全部字段说明：`../Docs/02-内容编写.md`
- 从零开始一个内容包：`../Docs/08-开始你的内容包.md`