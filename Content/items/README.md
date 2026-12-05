# 物品内容（Content/items）

按用途分子目录；**子目录只是分类，id 仍然全局唯一**，移动文件不会改 id，也不会影响存档。

```
items/
  nk_material/   材料（芯尘、破碎核心、可塑性植入材料）
  nk_doc/        文件类（笔记本、名片）
  nk_module/     模组部件 / 代码手册 / 转译器（推进器、高级增强器、11 张手册、代码手册转译器）
  nk_chip/       数据芯片 / 通用主机（战斗数据辑、自定密钥、火力/防御/辅助型主机）
  nk_container/  储物容器（初级芯尘盒、初级数据盒、模组箱子）
  nk_jewel/      珠宝（心型 / 紫色 / 蓝色）
  nk_tool/       工具 / 熔炉催化剂 / 分析仪（生长晶石、活性中和剂、【锈蚀虫】、熔融电极、冰晶石、矿石成分分析仪）
  nk_food/       食物（预留）
```

规则：

- 文件名不要带额外的点（资源名会把点当路径分隔符）；
- 物品 id 以 `nk_` 开头，发布后不改；
- 贴图放在 `Textures/Items/<category>/<id>.png`，构建时会扁平化到 `Mods/Nikke/Textures/Items/`；
- 新增类别时同步建 `Content/items/<category>/` 和 `Textures/Items/<category>/`。