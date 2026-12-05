# Nikke

《Probably Stolen》的 **Mod 内容框架**：一套数据驱动的骨架 + 工具链，让你用 JSON 写世界观、人物、物品、机器、夜间地点、白天顾客、剧情，而不用为每一段内容写 C#。

- **不碰游戏本体**：只用官方 `IMod` / `ModHook` / `ModHelper`；主 DLL 零能力声明，加载不弹信任框。
- **已有首批内容**：42 个物品（莱彻素材、笔记本 / 名片、模组部件、11 张妮姬模组手册 / 代码手册、代码手册转译器、数据芯片、通用主机、珠宝、储物盒（芯尘 / 数据 / 模组）、神镉矿石 / 矿渣 / 锭 / 废料、5 种熔炉催化剂、矿石成分分析仪、蓝色水晶）+ **7 位白天角色**（iDoll海、士兵OW、引导者、金、首领的话事人、补给妮姬）+ 夜间外缘区电梯与地面拾荒 + 3 台 JSON 机器 + 2 个势力；`Content/` 为空时游戏里不会出现任何新内容。
- **自带校验**：构建时用 Mod 自己的加载器解析一遍，字段写错直接构建失败。
- **自带工具**：部署、校验、打包、归档、占位图生成。

当前版本 **0.9.0**：框架可用，**mod 自己的研究树**（电话 → 金 → 科技页面；分类面板 + 带框图标格，点图标选中、黄框标示；电梯两节点 1000 / 5000 解锁海边与岩浆地带；新增「职业」分类「模组手册编译师」两挡 2500 / 7500，第二挡需黑道女王部队信任 ≥ 30，解锁送模组工厂设备包到后柜台，恩惠独立）；**三台 JSON 机器**：模组工厂（电池 + 通用模组舱，植入材料 + 金属锭 → 推进器 / 高级增强器，模块质量降低失败率，断电暂停）、芯尘精炼机（2×4，提取莱彻零件为芯尘源质，储罐 200→500，金属锭升级，40 源质 + 可塑性材料 → 芯尘）与**模组化熔炉**（3×4，三态正式美术；神镉矿石 / 矿渣 + 配重金属 5–10kg，高/中/低温决定耗电与进度，4×6 催化剂格去脉石 / 硫化物 / 配重金属 / 杂质，按最终纯度出神镉锭、矿渣或废料；催化剂可中途取出，冰晶石降低耗电，炉内成分用**矿石成分分析仪**单目标读取——拖到矿石 / 熔炉上、选中后点击目标，或放进工具箱用 1-9 装备后点击目标）；**首领的话事人**每周来一次（`trade` 意图，同一人买卖），卖柜台现货，收 `nk_module` 模组（原版 MODULE 拒收）并涨黑道女王部队信任；**补给妮姬**每天来，携带概率/数量随机，蓝水晶每来一次概率 +5%、卖出一次后不再出现；新增 11 张妮姬模组手册 / 代码手册（2×2；5 张代码手册可进模组舱）、「黑道女王」archetype 与「妮姬模组」物品类别（tooltip 显示 `[妮姬模组]`）；电话修复与首次/服务页；地面受伤按原版健康状态判定、玩家自己用药；另有名片窗口（310×186、可拖动、X/Esc）、电话联系人 666666、外置正文、外缘区电梯与地面拾荒、气泡对话；**代码手册转译器**（1×2，按相邻代码手册叠加性能 / 效率 / 品质，5 张代码手册可进模组舱）；**科技面板按原版构图重做**（左详情 + 底部钱包 / 通栏按钮、右侧标签条、通栏 / 紧凑分类面板、卡片下沿价格牌、深紫配色、去掉左下角关闭）；**布局 JSON 化**（`tabs` / `sections` 控制标签页、分类、列数、节点列表或 category、tint）。

> 接手开发先读 [PROJECT-STATE.md](PROJECT-STATE.md)；开始写第一条内容读 [Docs/08-开始你的内容包.md](Docs/08-开始你的内容包.md)。

---

## 目录

```
Source/          框架代码
Content/         你的内容：items/<category>/ + visitors/（嵌入 DLL）
Localization/    界面文本（zh-Hans.csv 只有 ui.* / type_* / client.*；内容文本随内容 JSON 走）
Textures/        你的美术（Items/<category>/ 图标与立绘；Paper/ 舞台背景与缩略图）
Templates/       复制起点：items/locations/npcs/visitors/quests…
Docs/            01 架构 … 09 内容组织
Tools/           build / verify / validate / package / archive / ContentProbe
```

---

## 快速开始

```powershell
# 构建 + 解析校验 + 部署（内容为空也能通过，会提示 framework only）
powershell -ExecutionPolicy Bypass -File Nikke_mod\Tools\build.ps1

# 文件级校验：JSON、重复 id、本地化覆盖、缺失贴图
powershell -ExecutionPolicy Bypass -File Nikke_mod\Tools\validate.ps1

# 真实解析校验：加载构建产物，打印每个注册表拿到多少条
powershell -ExecutionPolicy Bypass -File Nikke_mod\Tools\verify.ps1

# 打包工坊产物（从实际部署的 Mods\Nikke 组装）
powershell -ExecutionPolicy Bypass -File Nikke_mod\Tools\package.ps1

# 归档快照
powershell -ExecutionPolicy Bypass -File Nikke_mod\Tools\archive.ps1 -Note "before-chapter-2"
```

构建会做三件事：编译 → **解析校验**（内容为空也通过）→ 组装部署到 `Mods\Nikke`。

---

## 目录

```
Nikke_mod\
  PROJECT-STATE.md        交接文档（状态、存档键、坑、待办）
  README.md               本文件
  manifest.xml            清单（id=nikke；与 csproj 版本保持一致）
  Nikke.csproj          netstandard2.1；内容按通配嵌入
  Source\
    NikkeMod.cs         入口与钩子
    Kernel\               Ids / Log / Loc / JsonLoader / Defs / ContentDb / Conditions
                          / Effects / PlayerState / Inventory / Game / ModSettings / Types
    Systems\              ItemFactory / MachineFactory / LocationSystem / VisitorFactory
                          / VisitorSystem / QuestSystem / EventSystem / UpgradeSystem
    UI\                   UiKit / UiTheme / DialogueWindow / JournalWindow / ShopWindow
                          / Documents / PanelWindow / Recorder / Toast
    Debug\DevTools.cs     F9 调试面板
  Content\                ★ 你的内容（JSON，编进 DLL；当前 63 条定义）
                          items/ 下分 nk_material / nk_doc / nk_module / nk_food / nk_tool
  Templates\              复制起点：items/locations/npcs/visitors/quests…
  Localization\           界面 CSV（`ui.*` + `type_*` / `client.*` 游戏侧键；内容文本在 JSON）
  Textures\               你的美术（Items/<category>/ 图标与立绘，构建时扁平化；Paper/ 舞台背景与缩略图）
  Docs\                   01 架构 02 内容 03 UI与机器 04 Harmony 05 构建发布
                          06 扩展路线 07 白天访客 08 开始你的内容包 09 内容组织
  Tools\                  build / verify / validate / package / archive
                          / make_portrait / ContentProbe（解析校验器）
  preview.png             工坊缩略图
  dist\                   打包产物
```

`_dev` 里其他目录与框架的关系见 [`_dev/README.md`](../README.md)：
只有 `Patches`（可选 Harmony 层）与 `_research`（调研工具）相关，其余是历史遗留。

---

## 能写什么

| 类别 | 文件 | 一句话 |
| --- | --- | --- |
| 物品 / 机器 | `Content/items/<category>`、`machines` | 物品按 material/doc/module/chip/container/jewel/food/tool 分类；机器支持单配方与 `modes` 多配方 |
| 夜间地点 | `Content/locations` | 5 种动作（商店/对话/文件/面板/效果）+ 背景图 |
| 夜间 NPC | `Content/npcs` | 节点式对话，支持条件、价格、一次性 |
| 白天顾客 | `Content/visitors` | 普通（单向台词，进录音机）/ 特殊（分支对话） |
| 任务 | `Content/quests` | 条件推进或显式推进，阶段只追加 |
| 势力 / 商店 / 事件 / 研究 / 开局 / 天赋 | 同名目录 | 与游戏既有系统对接 |
| 档案 / 文件 / 面板 | `codex`、`docs`、`panels` | 世界观与零 C# 的只读窗口 |
| 新窗口 / 新系统 | `Source/UI`、`Source/Systems` | 需要 C#，照 `SurfaceWindow` / `ImageViewerWindow` 写 |

三种内容的最小样例都在 [`Templates/`](Templates/)，字段全表在 [Docs/02](Docs/02-内容编写.md)。

---

## 夜间背景怎么换

1. 画一张 **1920×1080** 的图（对应游戏 19.2×10.8 单位的视口）；
2. 存为 `Textures/Paper/<key>.jpg`（或 `.png`）；
3. 地点 JSON 写 `"background": "<key>"`。

框架自动解析成 `nikke:<key>`（游戏 `GetSprite` 支持 `modId:spriteKey`），并在进入地点时按相机视口做 **contain 适配**，所以整张图都能看到。
前往卡片的缩略图用 `"image": "nk_thumb_xxx"`（留空回退用背景图），否则卡片显示 `IMAGE PLACEHOLDER`。
不写就是原来的纯黑舞台。图放 `Textures/Paper/`。

---

## 白天顾客的立绘规格

原版顾客立绘是 **全身行走图**，实测：

| 项目 | 值 |
| --- | --- |
| 尺寸 | **143 × 273 px** |
| PPU | 100（世界高度 2.73） |
| 宽高比 | ≈ 1 : 1.91 |
| 构图 | 全身、站立、脚底贴近画布底边、透明背景 |

Mod 贴图统一按 PPU=100 生成，所以**像素高度就是世界高度**：保持 273 px 高才和原版同高。
需要「脚踩地」就在访客 JSON 里写 `"pivot": "bottom"`（默认 `center`）。
确认真实数值：F9 → MODDING → **dump customer sprites**，日志会打印尺寸、PPU 与 pivot。

---

## UI 大小与字号怎么调

MODS → Nikke → 选项 → **Interface**：

| 选项 | 作用 | 建议 |
| --- | --- | --- |
| **Window scale** | 所有窗口整体缩放 0.8–1.8 | 内容挤 → 1.25–1.4；超出屏幕 → 1.0 |
| **Text size** | 所有文字字号缩放 0.8–2.2 | 字太小 → 1.25–1.4；文字被裁 → 1.0 |
| **Paragraph length** | 长文本按多少字拆成多段 | 仍重叠 → 200–260 |
| **Language** | `auto` / `en` / `zh` / `zh-Hans` | 中文没生效时手动选 `zh` |

夜间地点面板会自动放大到 640×640 并把动作区做成可滚动；其他窗口用 `ShowScaled()` 应用字号。
默认值在 `Source/UI/UiTheme.cs`（`Scale` / `FontScale` / `TextChunk` / `BlockGap`），
各窗口基础尺寸写在对应窗口文件里，最终尺寸 = 基础值 × `Scale`。

---

## 中文与本地化

中文系统里游戏语言代码是 `zh`，翻译文件常写 `zh-Hans`——构建会自动再生成 `zh.csv`，
两种代码都能命中；`Language=auto` 会在资源加载后按当前语言再探测一次。

内容文本直接写在 JSON 里（中文优先），界面文本在 `Localization/zh-Hans.csv`；
需要英文时再补 `en.csv`，缺键会回退到 JSON 原文。

对话键：`dlg.<npc>.<node>`、选项 `dlg.<npc>.<node>.c<序号>`；同名变体用 `.v2` / `.v3`。

---

## 分类行

带 `nk_rapture_part` 标签的物品，物品类型仍是原版的 JUNK / MATERIAL，分类显示分两种情况：

- **只装主 Mod**：在提示框末尾追加一行 `[莱彻零件]`（零能力、静默加载）；
- **装了伴生层 `nikke_patches`**：补丁把标签作为**额外的类型词条**画在类型行里，
  变成 `[材料] [稀有] [莱彻零件]`，主 Mod 会自动不再追加那一行，避免重复。

伴生层是可选的；不装也能正常玩，只是分类显示方式不同。

---

## 排错

| 现象 | 先看 |
| --- | --- |
| 内容全空 | `Content/` 里有没有 JSON；日志 `[Nikke] content:` |
| 夜间地点全黑 | 有没有 `background`；`Textures/Paper/<key>` 是否存在 |
| 白天访客不来 | `if` / `chance` / `cooldownDays` / `once`；调试面板「reset daytime visitors」 |
| 立绘变拾荒者 | 日志有没有 `visitor portrait registered`；文件名是否等于 `sprite` |
| 文字太小 | Interface → **Text size** |
| 文字重叠 | Interface → Window scale / Paragraph length |
| 打包报「deploy was skipped」 | 游戏还开着，DLL 被占用；完全退出再打包 |

日志：`%USERPROFILE%\AppData\LocalLow\Questing Goose Studio\Probably Stolen\Player.log`，搜 `[Nikke]`。

---

## 文档

| 文档 | 内容 |
| --- | --- |
| [PROJECT-STATE.md](PROJECT-STATE.md) | **交接**：状态、存档键、踩过的坑、扩展配方、待办 |
| [Docs/08-开始你的内容包.md](Docs/08-开始你的内容包.md) | **从零开始**：改名、模板、第一条内容、发布 |
| [Docs/09-内容组织.md](Docs/09-内容组织.md) | **目录与拆分**：子目录规则、阵营分类、剧情 NPC 怎么切文件 |
| [Docs/01-架构.md](Docs/01-架构.md) | 分层、启动顺序、状态与存档 |
| [Docs/02-内容编写.md](Docs/02-内容编写.md) | 全部 JSON schema、条件/效果 DSL、本地化 |
| [Docs/03-UI与机器.md](Docs/03-UI与机器.md) | 窗口 API、声明式面板、机器、加效果/条件 |
| [Docs/04-Harmony与兼容.md](Docs/04-Harmony与兼容.md) | 何时需要 Harmony、能力与信任、伴生 DLL |
| [Docs/05-构建与发布.md](Docs/05-构建与发布.md) | 构建模式、校验、版本号、创意工坊 |
| [Docs/06-扩展路线.md](Docs/06-扩展路线.md) | 从小章节到大型 Mod 的排期与反模式 |
| [Docs/07-白天访客.md](Docs/07-白天访客.md) | 白天顾客：普通/特殊、原型、外观、队首到达 |

---

## 已知限制

- 内容现有 42 个物品（含笔记本、名片、可塑性植入材料、莱彻肢体、模组推进器/增强器、11 张妮姬模组手册 / 代码手册、代码手册转译器、战斗数据辑、自定密钥、初级芯尘盒、初级数据盒、模组箱子、3 款通用主机、3 款珠宝、神镉矿石 / 矿渣 / 锭 / 废料、5 种熔炉催化剂、矿石成分分析仪、蓝色水晶）+ **7 位白天角色** + 1 个夜间地点（外缘区电梯）+ 1 棵科技树（4 节点）+ 2 个势力 + **2 个 archetype** + 3 台 **JSON 数据驱动**机器（模组工厂 / 芯尘精炼机 / 模组化熔炉）；`Content/` 为空时游戏里不会出现任何新内容。
- 当前发布线是 **0.9.0**（科技布局 JSON 化）；0.7 类型行实验已回退移除。
- 神镉矿石目前只能从调试面板获得（掉落 / 商店 / 访客收购还没接）；矿石含量用「矿石成分分析仪」读取（拖到目标上，或选中后点击目标）。
- 研究树有两种：`Content/tech` 是本 mod 自己的窗口与恩惠；`Content/upgrades` 进原版王尔德网络，两条线别混。
- 恩惠的获取渠道还没定稿，目前只能用 `favor:+N` 效果或调试按钮发放。
- 地面搜索受伤后，搜索按原版 `HealthData.isWoundedFresh` 判定；玩家自己在背包里用药品治疗（游戏清掉标记）后即可继续。mod 不会扫描背包或自动用药。
- 模组工厂的失败率/断电惩罚/进度/配方都在 `Content/machines/nk_module_factory.json` 里；机器有三张状态图（待机/运行/断电）。
- **代码手册转译器**只在 mod 自己的三台机器里重算相邻手册；放进原版机器能放下但保持 0（全机器支持需要伴生层 Harmony）。
- `intent: dialogue` 的访客不会自动离店，需要玩家请走。
- 交易成交目前不改变势力关系（可接 `StoreClient.onDealAccepted`）。
- 改名成自己的 Mod 时，`ModId` 必须在首次发布前定好，否则会丢存档数据。