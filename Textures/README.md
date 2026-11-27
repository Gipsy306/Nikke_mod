# 你的美术

```
Textures/
  Items/<id>.png    物品、机器、白天顾客立绘（加载器把这里每张 PNG 变成 Sprite）
  Paper/<id>.jpg    夜间地点背景（1920×1080，或放 .png）
```

- 物品图以 id 命名即可自动对上；32×32 起步。
- 顾客立绘建议 1:2（128×256、256×512），文件名与 `sprite` 字段一致。
- 地点背景在 JSON 里写 `"background": "<key>"`，文件为 `<key>.jpg`。
- 示例美术在 `../Samples/Undercroft/Textures/`，可整目录删除。

生成占位图：`python Tools/gen_art.py`、`python Tools/gen_backgrounds.py`（输出到示例包，
改 `ROOT` 常量即可指向你自己的目录）。