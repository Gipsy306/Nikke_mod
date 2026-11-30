# 你的美术

```
Textures/
  Items/<id>.png    物品、机器、白天顾客立绘（加载器把这里每张 PNG 变成 Sprite）
  Paper/<id>.jpg    夜间地点背景（1920×1080，或放 .png）与前往卡片缩略图（480×270）
```

- 物品图以 id 命名即可自动对上。**占格 = 每格中心像素 alpha > 0**（不是「不透明面积」）。
  为了让图标看起来不顶边，工厂类贴图统一在四周留白：机器 48×48 留 4px、材料/增强器 32×32 留 3px、
  推进器 32×16 留 2px，并垫一层 **alpha=1** 的底，所以留白不会让占格变小。
- 顾客立绘：原版规格 **143×273、PPU 100、全身**，文件名与 `sprite` 字段一致；
  需要脚踩地就在访客 JSON 里写 `"pivot": "bottom"`。
- 地点背景在 JSON 里写 `"background": "<key>"`，文件为 `<key>.jpg`；
  缩略图写 `"image": "nk_thumb_<key>"`。

金相关素材：`Items/nk_jin_portrait.png` / `Items/nk_jin.png`（1024 立绘，兼行走图）、
`Items/nk_jin_card.png`（**32×16，2×1** 名片图标）、`Paper/nk_jin_card_big.jpg`（1920×1152 大图）。

当前 `Items/` 有 16 张图：10 张物品 / 机器图（芯尘 32×32、破碎核心 48×48、笔记本 32×32、名片 32×16、
可塑性植入材料 32×32、模组推进器 **32×16（2×1）**、模组高级增强器 32×32、
模组工厂三态 `nk_module_factory` / `nk_module_factory_on` / `nk_module_factory_broken` 各 48×48）
+ 4 位顾客立绘的 6 张文件（iDoll海、士兵OW、引导者、金；后两位各有一张 `_portrait` 别名）。
`Paper/` 现有 13 张：5 张 1920×1080 舞台（电梯 / 荒漠 / 工业区 / 海边 / 岩浆）、5 张 480×270 卡片、
名片大图 `nk_jin_card_big.jpg`，以及科技图标 `nk_icon_elevator(_sel).png`。

> 机器三态图必须**同一尺寸/同一占格**（这里都是 48×48 → 3×3）；JSON 里用 `sprite` / `spriteWorking` /
> `spriteBroken` 指向它们，运行时只换贴图、不改占格。物品图缩放时仍要垫 alpha=1 底，保证每格中心不透明。

## 笔记本图标

`Items/nk_notebook.png` 是 **32×32（2×2 占格）**：新素材（1024 线圈本）裁掉透明边后等比缩放，
居中放进 32×32，并垫一层 **alpha=1** 的底——旋转的本子四角是透明的，不垫底会少算格子。
原图留在 `_dev/art/nk_notebook_source.png`，需要重新裁切时可以跑 `_dev/art/make_notebook_icon.py`。