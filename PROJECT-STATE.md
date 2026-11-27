# Nikke · 项目状态与交接

> **这份文件是唯一的「当前事实」。** 新会话接手时先读它，再读 `README.md` 与 `Docs/`。
> 任何结构性改动（新增系统、改 schema、改存档键）都要回来更新这里。
>
> 最后更新：0.6.0 · 2026-11-27 · 状态：**实机可用**（夜间背景、UI 缩放、中文对话已加入）

---

## 1. 一句话现状

一个给《Probably Stolen》用的**内容框架**：内核 + 系统 + 纯 JSON 内容 + 自定义 UI + 工具链，附带一个可玩示例章节「下层（The Undercroft）」，并且已经支持**白天到店的顾客**（自定义外观 + 到店对话 + 队首到达）。

不改游戏本体；主 DLL 不声明任何能力（不弹信任框）；可上创意工坊。

---

## 2. 版本与验证

| 版本 | 内容 | 验证状态 |
| --- | --- | --- |
| 0.1.0 | 框架 + 示例章节（夜间） | 编译/解析通过 |
| 0.1.1 | 修复内容 0 条（资源前缀 + 单字符串条件） | **实机确认** |
| 0.2.0 | 白天访客系统 | 编译/解析通过 |
| 0.2.1 | 自定义立绘 + `firstOfDay` | 访客到达确认，立绘失败 |
| 0.2.2 | 修复立绘注册分支 | **实机确认** |
| 0.3.0 | 夜间背景 + UI 缩放/分段 + 全量中文对话 | 编译/解析通过 |
| 0.3.1 | 修复 zh 语言代码导致的英文回退 + 语言选项 | 编译/解析通过 |
| 0.3.2 | 白天顾客分普通/特殊；录音机记录特殊对话 | 编译/解析通过 |
| 0.6.0 | 第一条内容：芯尘 + iDoll海（供应商）+ 一折货架；框架支持原版物品 id、按夜晚排期、台词结束效果 | 构建/解析通过 |
| 0.5.1 | 移除旧示例内容与专属代码；只保留框架，Content 为空 | 构建/解析通过 |
| 0.5.0 | **改名 Nikke**：id `nikke`、程序集 `Nikke.dll`、前缀 `nk_`、部署 `Mods\Nikke`；框架与示例内容不变 | 构建/解析通过 |
| 0.4.3 | 夜间背景按相机 contain 适配；前往卡片缩略图 | 实机确认 |
| 0.4.2 | 字号可调（Text size）+ 夜间面板放大与滚动 | 实机确认 |
| 0.4.1 | 顾客立绘实测 143×273、pivot 选项、探针 | 实机确认 |
| 0.4.0 | **框架 / 示例内容分离**；-NoSample 纯框架构建；工具内置 | 双模式构建通过 |

未验证项：**研究树节点**是否真的出现在游戏网络面板（`AddNetworkUpgrade` 曾在 Init 阶段抛空引用，现改为多阶段重试；日志应出现 `4 / 4 research upgrades registered`）。

---

## 3. 目录与职责

**当前只有框架**：`Content/` 为空，游戏里不会出现任何新内容；旧示例章节（Undercroft）
及其专属代码（StorySystem、LedgerWindow、潮汐页、示例调试按钮）都已删除。

```
Nikke_mod\
  PROJECT-STATE.md        ← 本文件
  README.md               总览 + 快速上手
  manifest.xml            模组清单（id=nikke，版本需与 .csproj 同步）
  Nikke.csproj            netstandard2.1；可选示例按 IncludeSample 条件嵌入（当前无）
  Source\
    NikkeMod.cs           入口：Init / OnModItemDirectoryInit / OnModAssetsLoaded
                          / OnNewGameStarted / OnGameLoadedLate / OnNightlyServices
    Kernel\               与游戏解耦：Ids, Log, Loc/Text, JsonLoader(+StringListConverter),
                          Defs(数据模型), ContentDb(+ContentValidator), Conditions,
                          Effects, PlayerState, Inventory, Game, ModSettings, Types
    Systems\              ItemFactory, MachineFactory, LocationSystem, VisitorFactory,
                          VisitorSystem, QuestSystem(+LootSystem), EventSystem,
                          UpgradeSystem(+ScenarioSystem+FactionSystem)
    UI\                   UiKit, UiTheme, DialogueWindow, JournalWindow, ShopWindow,
                          Documents, PanelWindow, Recorder, Toast
    Debug\DevTools.cs     调试面板按钮（含 dump customer sprites / reset visitors）
  Content\                ★ 你的内容（当前为空；嵌入 DLL）
  Templates\              复制起点（items/locations/npcs/visitors/quests/machines/factions/shops）
  Localization\           界面文本（zh-Hans.csv 只有 ui.*；内容文本随 JSON）
  Textures\               你的 Items\ 与 Paper\
  Docs\                   01 架构 / 02 内容 / 03 UI与机器 / 04 Harmony / 05 发布
                          / 06 路线 / 07 白天访客 / 08 开始你的内容包
  Tools\                  build / verify / validate / package / archive / gen_art
                          / gen_backgrounds / ContentProbe（解析校验器，已内置）
  preview.png             工坊缩略图 512×512
  dist\                   打包产物

Patches\     可选 Harmony 伴生层（默认不安装，声明 DynamicCode）
_dev\_research\           我读游戏程序集用的工具与转储（框架不依赖）
```

**嵌入路径**：`Content/items/x.json` 的资源名是 `Nikke.Content.items.x.json`；
`JsonLoader` 以 `.Content.` 为锚点映射成 `items/x.json`。
若以后需要多内容包，可把资源放在 `<pack>/Content/` 下，同样会映射到 `items/x.json` 并一起注册。

---

## 4. 设计约束（不要破坏）

1. **不改游戏本体**：只用官方 `IMod` / `ModHook` / `ModHelper` / `CustomUIBuilder`。
2. **主 DLL 零能力**：内容嵌入 DLL，运行时零文件 IO；Harmony 一律放伴生 DLL。
3. **失败降级**：每个子系统入口包 `Log.Guard`；一条坏内容只失效自己。
4. **id 永久**：`lt_` 前缀；发布后不改 id、不改存档键、任务阶段只追加。
5. **数据优先**：能用 JSON + 条件/效果 DSL 表达的，不写 C#。
6. **本地化惰性**：`Init` 阶段本地化还没加载，任何玩家可见文本必须在闭包里取（`Loc.Or(...)` 放进 lambda）。

---

## 5. 日常工作流

```powershell
# 改完内容/代码后（编译 + 真实解析校验 + 部署）
powershell -ExecutionPolicy Bypass -File Nikke_mod\Tools\build.ps1

# 只校验内容（JSON/重复 id/本地化/贴图）
powershell -ExecutionPolicy Bypass -File Nikke_mod\Tools\validate.ps1

# 用 Mod 自己的加载器解析构建产物，打印各注册表数量
powershell -ExecutionPolicy Bypass -File Nikke_mod\Tools\verify.ps1

# 打包工坊产物
powershell -ExecutionPolicy Bypass -File Nikke_mod\Tools\package.ps1

# 归档当前工作快照（源码+内容+文档）
powershell -ExecutionPolicy Bypass -File Nikke_mod\Tools\archive.ps1
```

`build.ps1` 已内置 `verify`：内容解析失败 = 构建失败（`-SkipVerify` 可跳过）。
**本机没有 PowerShell 7**，用 `powershell -ExecutionPolicy Bypass -File ...`。

游戏内验证：启用 Nikke → 读档 → 看 `Player.log` 里 `[Nikke]` 行。
日志路径：`%USERPROFILE%\AppData\LocalLow\Questing Goose Studio\Probably Stolen\Player.log`

---

## 6. 内容清单

当前 3 条定义：

| 类别 | id | 说明 |
| --- | --- | --- |
| items | `nk_core_dust` | 芯尘，莱彻零件，价值 200，2×2 |
| shops | `nk_idoll_shop` | iDoll海的货架，markup 0.1（一折），固定供应芯尘 + `bandage_small` |
| visitors | `nk_idoll_ocean` | iDoll海，普通顾客/供应商；第 2 天起每 2 天到店；`stock` 把芯尘×3、`bandage_small`×4 以 0.1 倍价摆到外部柜台，走原版议价 |

加第一条内容时：从 `Templates/` 复制，id 用 `nk_` 前缀，放 `Content/<类别>/`，
然后 `Tools\build.ps1`（会做解析校验）→ 重启游戏。

---

## 7. 存档键（发布后不可改）

所有键都在 `ModHelper` 的 mod data 下，前缀 `state.`：

```
state.flag.<name>            旗标
state.counter.<name>         计数
state.rep.<faction>          关系 0..100
state.quest.<questId>        阶段（-1 未开始）
state.text.<name>            字符串
state.heat / state.night     热度 / 夜数
state.loc.<locId>.visits     到访
visitor.<visitorId>.met      白天访客来过
visitor.<visitorId>.day      上次到访日（存 day+1，0 = 从未）
visitor.<visitorId>.visits   到访次数
```

---

## 8. 已踩过的坑（别再踩）

| # | 现象 | 根因 | 正确做法 |
| --- | --- | --- | --- |
| 1 | `content: 0 items`，贴图/本地化却正常 | `JsonLoader` 资源名映射多算了 `Content/` 前缀；`Content.items.x.json` 被解析成 `items/x.json` | 文件夹匹配用 `folder + "/"`；资源名所有 `.` 转 `/` 以支持子目录 |
| 2 | 整份 NPC 文件消失 | `if` 写成字符串，字段是 `List<string>` → 整文件反序列化失败 | `StringListConverter` 让单字符串/数组等价；并改为**逐条解析** |
| 3 | 任务阶段乱跳 | 阶段条件与显式 `quest:+1` 同时生效 | 阶段推进**只走一条路**：要么条件（`if`），要么效果（`quest:`），不要混 |
| 4 | 研究节点全不出现 | `AddNetworkUpgrade` 在 `Init` 阶段抛空引用 | `UpgradeSystem.RegisterOnce()` 在 Init/资源加载/读档多处重试，成功才置位 |
| 5 | 自定义立绘变随机拾荒者 | `spriteName` 只赋名，没写进 `SpriteDict` | `EnsurePortrait()`：`GetModSprite` → `SpriteDict.spriteDictionary[key]=sprite` → 再赋 `spriteName`；到店时再注册一次 |
| 6 | 访客不出现 / 一天来两次 | 冷却比较用了 `day`，而默认计数 0 与 day 0 冲突 | 存 `day + 1`，`0` 表示从未；同一天去重 |
| 7 | 文案显示 key | `Init` 阶段就取本地化（此时还没加载） | 一切文本放进 lambda 惰性取 |
| 8 | 举报“Mod 没生效”但日志有加载 | 旧游戏进程仍持旧 DLL，日志被旧会话写入 | 测试前确认 `Probably Stolen.exe` 已完全退出 |
| 9 | 进入夜间地点纯黑 | `AddAfterhourLocation` 的 `backgroundKey` 传空 | 地点写 `background`，框架转成 `nikke:<key>`；图放 `Textures/Paper/`，1920×1080 |
| 10 | 对话中文只显示其中一种版本 | 同名变体节点共用 `dlg.<npc>.<node>` 键，CSV 后写覆盖前写 | 变体用 `.v2` / `.v3` 后缀（`DialogueWindow` 已按变体序号生成键） |
| 11 | UI 文字重叠 | 行高固定，长文本换行挤进下一行 | `UiTheme.Scale` 放大窗口 + `Paragraph()` 按句切段；两者都在 Interface 选项里 |
| 12 | 部署报 “user-mapped section open” | 游戏运行中，Windows 锁住已加载 DLL | 完全退出游戏再 `build.ps1`；脚本现在会提示并跳过部署，打包不受影响 |
| 13 | 生成的背景几乎全黑 | 光晕用「向黑色混合」实现，等于整体压暗 | 用加色（additive）光晕；绘制期间不要重新赋值 `image`（`draw` 还指向旧图） |
| 14 | 中文系统里对话仍是英文 | 游戏语言代码是 `zh`，而文件叫 `zh-Hans.csv`；查不到就回退 `en`，最后退回 JSON 原文 | 构建时由 `zh-Hans.csv` 生成 `zh.csv`；`Loc.ApplyLanguage` 自读覆盖表；Interface → Language 可强制 |
| 15 | 用了 `-NoSample` 后内容突然全空 | 示例内容不再嵌入，而 `Content/` 还是空的 | 这是预期行为；先按 `Templates/` 放一条内容，或不要 `-NoSample` |
| 16 | 自己的 id 与示例撞车，后者被丢 | 两个内容根合并注册，duplicate id 只保留第一个 | 自己的前缀不要用 `lt_`；`validate.ps1` 会跨两个根检查重复 id |
| 17 | 打包报 “deploy was skipped” | 游戏运行中，DLL 被占用，build 跳过了部署，而 package 从部署目录组装 | 完全退出游戏再打包；脚本会比较 bin 与 Mods 的 DLL 哈希 |
| 18 | PowerShell 传参报 “positional parameter cannot be found” | 用数组 splat 传命名参数（`@('-Dll', $x)`）会被当成位置参数 | 命名参数用哈希表 splat，或直接写 `-Dll $x` |

---

## 9. 扩展配方（复制即可）

| 想加 | 去哪里 | 必需 | 记得 |
| --- | --- | --- | --- |
| 物品 | `Content/items/*.json` | `id` `type` | 贴图 `Textures/Items/<id>.png`；CSV `item.<id>.name` |
| 机器 | `Content/machines/*.json` | `inputs` `outputs` | 输入输出不要同 id；`onCraft` 可跑效果 |
| 夜间地点 | `Content/locations/*.json` | `id` `name` | `actions` 五选一（shop/dialogue/doc/panel/effects）；`background` 决定舞台图 |
| **夜间背景** | `Textures/Paper/<key>.jpg` | 1920×1080 | 地点写 `"background": "<key>"`；不写 = 纯黑 |
| 夜间 NPC | `Content/npcs/*.json` + `location` | `location` `entry` | 同名节点 = 条件变体（按顺序取第一个满足 `if` 的） |
| **白天访客** | `Content/visitors/*.json` | `basedOn` | 对话 NPC 的 `location` 必须为 `""` |
| **顾客外观** | `Textures/Items/<id>.png` | 1:2 比例 | 或 `"sprite": "别的文件名"` |
| 势力 | `Content/factions/*.json` | `id` `start` | 用 `rep:` 读写；顾客本体仍挂原版原型 |
| 任务 | `Content/quests/*.json` | `stages` | 阶段只追加，不重排 |
| 商店 | `Content/shops/*.json` | `items` | `stock:-1` 无限；`buysTags` 决定收什么 |
| 事件 | `Content/events/*.json` | `location` | 只提供修正值，行为在代码里读 |
| 面板 | `Content/panels/*.json` | `rows` | 零 C# 的只读/开关窗口 |
| **UI 尺寸** | `Source/UI/UiTheme.cs` | — | `Scale` / `TextChunk` / `BlockGap`，也在 Interface 选项里 |
| 新窗口 | `Source/UI/` 照 `DialogueWindow.cs` | — | 需要 C#，别复制原版预制体 |
| 新效果/条件 | `Effects.cs` / `Conditions.cs` | — | 命名 snake_case，参数逗号分隔 |

**白天访客最小样例**（三条数据缺一不可）：

```jsonc
// visitors/day.json
{ "id": "lt_visitor_x", "basedOn": "lower", "intent": "buy",
  "dialogue": "lt_x", "firstOfDay": true, "if": "always", "chance": 100, "once": true }

// npcs/day.json   ← location 必须空
{ "id": "lt_x", "name": "X", "location": "", "entry": "intro",
  "nodes": [ { "id": "intro", "text": "...", "choices": [ { "text": "再见", "next": "" } ] } ] }
```

---

## 10. 待办与已知限制

1. **研究树未实机确认**：进游戏后搜 `research upgrades registered`，若为 `0 / 4` 需继续排查（候选：`NetworkUpgradeList` 静态容器时机）。
2. **无任何美术资源**：`Textures/Items` 与 `Textures/Paper` 为空；`Tools/gen_art.py` / `gen_backgrounds.py` 可生成占位图。
3. **夜间地点背景**：5 张 1920×1080 占位背景；`imageKey`（地图缩略图）仍为空。
4. **`dialogue` 意图的访客不会自动离开**：需要玩家请走（`dismissable`），后续可接"对话结束即离店"。
5. **交易结算钩子**：目前没有"成交后加势力关系"；`StoreClient.onDealAccepted` 可用，但未接。
6. **当前没有任何内容**：`Content/` 为空是预期状态；加内容前游戏里不会出现新地点/NPC。
7. **动态日替代**：`day` 用 `StoreStation.GetDayCounter()`（绝对天数），不是日历日期；写条件时注意区分 `day:` 条件（日历）与访客 `minDay`（绝对）。
8. **改名做自己的 Mod**：`ModId` 必须在发布前定好（存档按 ID 隔离）；步骤见 `Docs/08`。

---

## 11. 新会话接手清单

1. 读本文件 → `README.md` → 需要写内容时读 `Docs/08`，写系统时读 `Docs/03`。
2. `powershell -File Tools\verify.ps1` 确认示例内容 64 条、`RESULT OK`；
   若要确认纯框架，跑 `Tools\build.ps1 -NoSample -NoDeploy`（应输出 framework only）。
3. `Tools\build.ps1` 确认可编译可部署（会顺带 verify）。
4. 改动前先看第 4 节的设计约束；改完更新本文件第 2、6、8、10 节。
5. 需要实机验证时，提醒用户**完全退出游戏**再启动，并让他贴 `[Nikke]` 日志行。
6. 破坏性操作（删内容、改存档键、改 id）必须先向用户确认。
7. **不要把示例剧情当需求**：用户之后会自己设计世界观；框架改动要与 `lt_` 示例解耦。

---

## 12. 归档

`Tools\archive.ps1` 会把 `Nikke_mod`（Source / Content / Templates /
Localization / Textures / Docs / Tools / 清单 / 文档）与 `Patches` 一起，
按 `<版本>-<时间戳>` 打成 zip 放到 `_dev\_archive\`，排除 `bin/obj/dist`。
发布前或大改前跑一次，就有可回滚的快照。