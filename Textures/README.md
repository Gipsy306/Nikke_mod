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

当前 `Items/` 与 `Paper/` 都是空的，等内容加进来再放图。
`Tools/gen_art.py` / `Tools/gen_backgrounds.py` 是占位图生成器，改里面的 `OUT` 常量即可
指向你想要的目录。