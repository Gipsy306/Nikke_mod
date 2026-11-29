# 你的美术

```
Textures/
  Items/<id>.png    物品、机器、白天顾客立绘（加载器把这里每张 PNG 变成 Sprite）
  Paper/<id>.jpg    夜间地点背景（1920×1080，或放 .png）与前往卡片缩略图（480×270）
```

- 物品图以 id 命名即可自动对上。**占格 = 不透明像素 / 16**，所以要 3×3 就出 48×48 且不透明内容必须铺满整张图（不要留透明边，否则会少算一格）。
- 顾客立绘：原版规格 **143×273、PPU 100、全身**，文件名与 `sprite` 字段一致；
  需要脚踩地就在访客 JSON 里写 `"pivot": "bottom"`。
- 地点背景在 JSON 里写 `"background": "<key>"`，文件为 `<key>.jpg`；
  缩略图写 `"image": "nk_thumb_<key>"`。

金相关素材：`Items/nk_jin_portrait.png` / `Items/nk_jin.png`（1024 立绘，兼行走图）、
`Items/nk_jin_card.png`（**32×16，2×1** 名片图标）、`Paper/nk_jin_card_big.jpg`（1920×1152 大图）。

当前 `Items/` 有 9 张图：3 个物品图标（芯尘 32×32、破碎核心 48×48、笔记本 32×32）
+ 顾客立绘（iDoll海、士兵OW、引导者 `nk_guide_1`、游荡者 `nk_wanderer`，后两位各有一张行走图副本）；
`Paper/` 现有 6 张：电梯 / 荒漠 / 废弃工业区各一张 1920×1080 舞台（`nk_elevator_bg`、`nk_desert_bg`、`nk_industry_bg`），以及对应的 480×270 卡片（`nk_thumb_*`）。

## 新增素材（仅美术，还没有内容定义）

| 文件 | 规格 | 用途 |
| --- | --- | --- |
| `Items/nk_wanderer_portrait.png` | 1024×1024 RGBA | 新顾客「游荡者」的柜台立绘 |
| `Items/nk_wanderer.png` | 同上（同一张图） | 同一角色的行走图回退，访客 id 用 `nk_wanderer` 时自动命中 |
| `Items/nk_notebook.png` | 32×32 RGBA（alpha=1 垫底） | 笔记本物品图标，占格 2×2 |

> 笔记本已经挂上内容（`items/nk_notebook.json` + `docs/nk_notebook.json`）；
> 游荡者的两张图仍未挂内容，改名时文件名与内容 id 要一起改。