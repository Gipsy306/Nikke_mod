# Nikke · 项目状态与交接

> **这份文件是唯一的「当前事实」。** 新会话接手时先读它，再读 `README.md` 与 `Docs/`。
> 任何结构性改动（新增系统、改 schema、改存档键）都要回来更新这里。
>
> 最后更新：0.7.0 · 2026-12-01 · 状态：**机器模块完成 + 内容清理**

---

## 1. 一句话现状

一个给《Probably Stolen》用的**内容框架**（内核 + 系统 + 纯 JSON 内容 + 自定义 UI + 工具链），
外加**第一批真实内容**：7 个物品、1 台数据驱动的模组工厂、5 位白天访客（iDoll海 / 士兵OW / 引导者 / 金）、
外缘区电梯与地面拾荒、金的名片 / 电话 / 科技树。
线上版本 **0.7.0**：机器模块完成——`Content/machines/nk_module_factory.json` 定义的
多配方工厂（电力 / 模块质量 / 失败率 / 断电惩罚 / 三态贴图 / 说明书 / 模式锁定），产物玩家所有；
旧 `nk_tech` 面板删除，科技统一走 `TechWindow`。先前被撤销的 0.7 类型行实验与本版本无关。

不改游戏本体；主 DLL 不声明任何能力（不弹信任框）；可上创意工坊。

---

## 2. 版本与验证

| 版本 | 内容 | 验证状态 |
| --- | --- | --- |
| 0.7.0 | 机器模块里程碑：数据驱动多配方工厂 + 正式美术 + 内容清理 | 构建 + 解析通过 |
| 0.6.55 | 产物改玩家所有、失败提示用本地化物品名、工厂贴图四周留白 | 构建 + 解析通过；待实机 |
| 0.6.54 | 工厂/材料/产物正式贴图；机器按待机/运行/断电切换三张 48×48 图 | 构建 + 解析通过；待实机 |
| 0.6.53 | 说明书 `manualName`/`manualText` 移入机器 JSON（删掉 CSV 覆盖） | 构建 + 解析通过；待实机 |
| 0.6.52 | 工厂改为 `Content/machines/*.json` 的 `modes` 数据驱动（配方/失败率/尺寸/说明书可配） | 构建 + 解析通过；待实机 |
| 0.6.51 | `TryAcceptAll` 返回「未放下数量」，0 被误判为失败并 Destroy 了已放下的物品；改按 remaining 判断 | 构建 + 解析通过；待实机 |
| 0.6.50 | `TryAcceptAll` 在无 UI 布局时找不到落点，空网格改走 `UncheckedAccept` 兜底 | 构建 + 解析通过；待实机 |
| 0.6.49 | 修 SpawnItem 物品 `unitCount=0` 导致 `MaxNumRemove=0`、槽位拒绝（产物与便签先 SetUnitCount(1)） | 构建 + 解析通过；待实机 |
| 0.6.48 | 修产物不落地（`DirectoryMaster` 不认 mod 物品，改 `ModHelper.SpawnItem`）与 Note 便签（窗口打开时放 postit） | 构建 + 解析通过；待实机 |
| 0.6.47 | 工厂输入 8×4 / 输出 6×4、便签说明书、模块舱生产锁定、推进器稳定 2 件 | 构建 + 解析通过；待实机 |
| 0.6.46 | 自定义模组工厂（电池 / 模块质量 / 推进器 / 增强器 / 断电惩罚）＋ 3 个新物品 | 构建 + 解析通过；待实机 |
| 0.6.45 | 地面受伤改为按 `isWoundedFresh` 判定，移除扫描/自动用医疗用品的逻辑 | 构建 + 解析通过；待实机 |
| 0.6.44 | 笔记本图标换新素材（32×32、2×2、alpha=1 垫底） | 构建 + 解析通过；待实机 |
| 0.6.43 | 电话对白全收进 `nk_jin_phone`：入口 `intro` 两个条件变体（首次介绍 / 服务页「打开科技树」「先挂了」） | 构建 + 解析通过；待实机 |
| 0.6.42 | 修读档后电话 `[BUG]`（`DialogFuncs` 不随存档保存）；金：首次介绍、之后直开科技树；电话对白带说话人 | 构建 + 解析通过；待实机 |
| 0.6.41 | 科技界面=分类面板+带框图标格（点击选中、选中框黄、同分支共用图标）；地面受伤可用医疗用品缓解继续搜 | 构建 + 解析通过；待实机 |
| 0.6.40 | mod 自己的研究树（`Content/tech` + `TechWindow`）：电梯分类两节点 1000 / 5000 顺序解锁，海边 / 岩浆改为 `unlockIf`；恩惠独立 | 构建 + 解析通过；待实机 |
| 0.6.39 | 名片窗口可拖动（`ImageViewerDragHandler`，限制在屏幕内） | 构建 + 解析通过；待实机 |
| 0.6.38 | 名片窗口 1/4（310×186，X 22×22）；缩略图 23×14 居中留边，仍占 2×1 | 构建 + 解析通过；待实机 |
| 0.6.37 | 名片=窗口大小图片（620×372，X 在图片右上角）；柜台双击兜底（伴生层 0.1.6） | 构建 + 解析通过；待实机 |
| 0.6.36 | 名片改回整图全屏查看（`showImage`，96%×94%，X/Esc） | 已调整为窗口大小 |
| 0.6.35 | 名片卡片面板（`ItemDef.card`，王冠裁切素材，X/Esc） | 已撤销，改为整图 |
| 0.6.34 | 双击限定（`nk_double_activate` + 伴生层 0.1.5）；图片全屏层（X/Esc）；文档 Esc | 构建 + 解析通过；待实机 |
| 0.6.33 | 名片 2×1 + 柜台摆放；看图窗/笔记本窗去按钮；`ClientName` 名字补丁（伴生层 0.1.4） | 构建 + 解析通过；待实机 |
| 0.6.32 | 金（第三天）＋名片（1×2、双击看大图）＋电话联系人 666666＋电话对话＋科技面板 | 实机确认（名字/占格/摆放问题，0.6.33 修） |
| 0.6.31 | 文档 .md 自动按同名 JSON 查找（无需字段）；`bodyFile` 改为可选覆盖 | 构建 + 解析通过；待实机 |
| 0.6.30 | 文档 `bodyFile`（外置 .md，嵌入 DLL）；笔记本正文迁移；verify 打印 doc 字符数 | 构建 + 解析通过；待实机 |
| 0.6.29 | 电梯卡片（缩略图/悬停简介/未解锁）＋一晚一趟；搜索返回外缘区；返回键停靠右下角 | 构建 + 解析通过；待实机 |
| 0.6.28 | 战利品改为非玩家所有后进暂存格；电梯面板隐藏/恢复；物品名用 GameItem.name；修重复提示 | 实机确认（暂存格/流程仍待观察，0.6.29 继续调整） |
| 0.6.27 | 搜索改为独立窗口；战利品逐件生成；物品名走游戏本地化；场所动作不再重建面板（返回键保留） | 实机确认（暂存格/名称/UI 流程仍有问题，0.6.28 修） |
| 0.6.26 | 地面拾荒：两处目的地、背景切换、体力/受伤、战利品进地面暂存格；面板居中 | 实机确认（发现数量/物品名/返回键问题，0.6.27 修） |
| 0.6.25 | 电梯背景 `nk_elevator_bg` + 缩略图 `nk_thumb_elevator`；场所面板隐藏关闭键并禁用 Esc | 构建 + 解析通过；待实机 |
| 0.6.24 | `servedtoday` 改为离店计数（伴生层 `DismissCurrentClient` 前置），队列长度不再影响 | 构建 + 解析通过；待实机 |
| 0.6.23 | 夜间场所 `nk_outer_elevator` + `enterIf` / `servedtoday` + `DayStats`；笔记本改右键打开；空场所只留返回 | 实机确认（发现队列误判，0.6.24 修） |
| 0.6.22 | 一次性引导者 `nk_guide_1`（五段对话 + 离店留笔记本）；`Content/` 按阵营分子目录；清理 CSV 空行 | 构建 + 解析通过；待实机 |
| 0.6.21 | 特殊顾客气泡对话（`ui: "bubbles"` 默认）+ `place:` / `text:` / `{text:...}` + 士兵 OW 内容 | 实机确认（气泡/选项/奖励/离店） |
| 0.6.20 | 日志去噪：0 个研究节点时跳过注册尝试（不再 `0 / 0` 刷屏）、失败警告只打一次、立绘日志打印真实 pivot；补记 0.6.19 实机结果 | 构建 + 解析通过；待实机 |
| 0.6.19 | 清理 Lantern / 示例章节遗留文本：日志前缀、研究标签、manifest 描述、`-NoSample` 与 Samples 路径、`undercroft.pressure` 计数；旧美术脚本移到 `_dev\_archive\_removed-sample-tools\` | 实机确认（11-28 07:12） |
| 0.6.18 | 图标恢复原始构图 + alpha=1 垫底；占格 3×3 / 2×2 | 实机确认（2×2 / 3×3、观感正常） |
| 0.6.12 | 新增破碎核心（3×3 莱彻零件） | 构建通过 |
| 0.6.11 | 统一 1024×1024 立绘，共享 `scale` / `pivotY` | 构建通过 |
| 0.6.4 | 柜台改用上半身 `sprite`；`TooltipSystem` 追加分类行 | 构建通过 |
| 0.6.0 | 第一条内容：芯尘 + iDoll海供应商 + 一折 | 构建通过 |
| 0.5.1 | 移除示例章节（Undercroft）与专属代码 | 构建通过 |
| 0.5.0 | 改名 Nikke：id `nikke`、`Nikke.dll`、`nk_`、`Mods\Nikke` | 构建通过 |
| 0.4.3 | 夜间背景按相机 contain 适配 | 实机确认 |
| 0.4.2 | 字号可调 + 夜间面板放大/滚动 | 实机确认 |
| 0.4.1 | 顾客立绘实测 143×273、pivot 选项、探针 | 实机确认 |
| 0.3.1 | 修复 `zh` 语言代码回退 + Language 选项 | 构建通过 |
| 0.3.0 | 夜间背景 + UI 缩放 + 中文对话 | 构建通过 |
| 0.2.2 | 自定义立绘注册修复 | 实机确认 |
| 0.1.1 | 内容加载修复（资源前缀 + 单字符串条件） | 实机确认 |

完整逐版记录在 `CHANGELOG.md`（411 行）；上表只留里程碑。

**最后一次实机日志：0.6.19，11-28 07:12**（`Player.log`）：

```
[Nikke]: Nikke 0.6.19 initializing
[Nikke]: content: 2 items, 0 machines, 0 npcs, 1 visitors, ...
[Nikke]: content validation: clean
[Nikke]: 1 daytime visitors registered
[Nikke]: tooltip category line registered
[Nikke]: localization override: zh-Hans (44 entries)
[Nikke]: save loaded (day 0, night 1)
[Nikke]: visitor queued: nk_idoll_ocean (day 2)
[Nikke]: visitor stock nk_idoll_ocean: nk_core_dust x3 / bandage_item x4 / placed 7
```

净结果：版本号 0.6.19 正确、`[Nikke]` 不再自带 `[Lantern]` 前缀、内容仍是 `2 items / 1 visitors`。
（0.6.20 起，上面那 3 次 `0 / 0 research upgrades` + 重试提示不会再出现。）

**0.6.19 实机确认清单（11-28，用户实测）**：

- 物品占格：芯尘 2×2、破碎核心 3×3；图标观感正常（不糊、不偏）。
- iDoll海 立绘位置与大小正常（`scale 0.48` / `pivotY 0.88`）。
- 一折批发价格正确（`wholesaleDiscount: -90`）。
- 提示框末尾有「莱彻零件」一行。

**待实机清单**（按优先级）：

1. **0.6.40 研究树**：电话 → 金 → 「进入科技页面」→ 应打开「外缘区科技」窗口：
   左边节点详情，右边「电梯」两张卡片（海岸路线 1000 / 岩浆地带 5000），左下角显示信用点和外缘区恩惠；
   用调试面板 **+500 credits** 凑钱，解锁海岸路线后电梯应能去「海边」，再解锁岩浆地带后能去「岩浆地带」。
2. **0.6.39 名片窗口拖动**：双击名片 → 310×186 小窗；按住图片拖动应跟手、拖到屏幕边缘会停住；
   右上角 X / Esc 正常关闭。
3. **研究树接入仍未验证**：本 mod 的树已经接到窗口，但原版 `Content/upgrades/*.json` 仍是 0 节点；
   以后要接原版网络时再确认节点出现在研究页。
4. 气泡对话 / 自定义类别 / 可阅读物品已在 0.6.21–0.6.34 的实机轮次里确认过；
   以后再改这几个系统时需要回归。

**0.7 回退记录（2026-11-28）**：0.7.0/0.7.1（可选伴生层把 `RAPTURE_PART` 译成「莱彻零件」类型行）
从未进过游戏，属于未经验证的实验，已整体撤销：代码回到 0.6.18 提交 `1fedba8`，删除了
`Source/Kernel/Compat.cs` 和 `Patches/NikkePatchesMod.cs` 里的类型行补丁。回退前的完整快照在
`_dev\_archive\_removed-0.7\`（`Nikke-0.7.1-...-pre-rollback-snapshot.zip` + 两条 0.7 归档），
要恢复就解压覆盖回 `Nikke_mod\` 再跑 `Tools\build.ps1`。`dist\` 里的 0.7.0/0.7.1 压缩包已删除。

**仓库**：`main` → `https://github.com/Gipsy306/Nikke_mod.git`。
`origin/main` 已到 `22061ae`（0.6.39 + 本地化修正，2026-11-30 01:39 由用户推送）；工作区干净。
**沙箱内推不了**：本机 hosts 把 GitHub 全域名指向 127.0.0.1，且 schannel 取不到 TLS 凭据——
推送要在用户自己的终端里做（挂代理后 `git push origin main`）。

---

## 3. 目录与职责

```
Nikke_mod\
  PROJECT-STATE.md        ← 本文件
  README.md               总览 + 快速上手 + 玩家侧说明
  manifest.xml            模组清单（id=nikke，版本需与 .csproj 同步）
  Nikke.csproj            netstandard2.1；内容按通配嵌入
  Source\
    NikkeMod.cs           Init / OnModItemDirectoryInit / OnModAssetsLoaded
                          / OnNewGameStarted / OnGameLoadedLate / OnNightlyServices
    Kernel\               Ids, Log, Loc/Text, JsonLoader(+StringListConverter), Defs,
                          ContentDb(+ContentValidator), Conditions, Effects, PlayerState,
                          Inventory, Game, ModSettings, Types
    Systems\              ItemFactory, MachineFactory(+ModeMachineFactory 多配方),
                          LocationSystem, SurfaceScavenging,
                          VisitorFactory, VisitorSystem, BubbleDialogue(白天顾客气泡对话),
                          SaleRefusal(拒收), PhoneSystem(电话), TechSystem(自己的研究树),
                          QuestSystem(+LootSystem), EventSystem,
                          UpgradeSystem(+ScenarioSystem+FactionSystem), TooltipSystem
    UI\                   UiKit, UiTheme, DialogueWindow, JournalWindow, ShopWindow,
                          Documents, ImageViewerWindow(图片/名片查看器), PanelWindow,
                          SurfaceWindow(地面搜索), TechWindow(科技树), Recorder, Toast
    Debug\                DevTools(调试面板) + ItemIdProbe / ShapeProbe / StockProbe
  Content\                ★ 你的内容：items(7) + machines(1) + docs(1) + visitors(5) + npcs(4)
                          + locations(1) + tech(1) + archetypes(1) + factions(1)，共 22 条，嵌入 DLL
                          子目录只是分类（visitors/Nikke、npcs/OuterRims…），id 仍全局唯一
  Templates\              复制起点：items/locations/npcs/visitors/quests/machines/
                          factions/shops + visitor-soldier-ow
  Textures\Items\         10 张：4 物品图标 + 4 位顾客立绘（iDoll海 / 士兵OW / 引导者 / 金；
                          `nk_jin`、`nk_guide_1` 另有 `_portrait` 别名）
  Textures\Paper\         13 张：电梯 / 荒漠 / 工业区 / 海边 / 岩浆的舞台背景 + 5 张缩略图
                          + 名片大图 `nk_jin_card_big.jpg` + 科技图标 `nk_icon_elevator(_sel).png`
  Docs\                   01 架构 / 02 内容 / 03 UI与机器 / 04 Harmony与兼容 /
                          05 构建发布 / 06 路线 / 07 白天访客 / 08 开始你的内容包 /
                          09 内容组织（子目录与剧情 NPC 拆分）
  Tools\                  build / verify / validate / package / archive
                          / make_portrait / ContentProbe（解析校验器，已内置）
  preview.png             工坊缩略图 512×512（由 game.png 生成；源文件其实是 ICO）
  dist\                   打包产物（dist\Nikke\ + Nikke-<版本>.zip）

Patches\     Harmony 伴生层：ID nikke_patches 0.1.6，部署到 Mods\nikke_patches；四个补丁
              （LocHelper.Get 后置：Mechanic 表里 type_* 缺键时回落到主 Mod 的 CSV；
               CreateItemTypeTooltip 前置：把 nk_rapture_part 画进类型行；
               DismissCurrentClient 前置：交易/对话后离店的顾客计入 servedtoday；
               ActivateSlotItem 前置：nk_double_activate 物品挡掉单击，0.35 秒内二次点击放行）
_dev\_research\           读游戏程序集用的工具与转储（框架不依赖）
```

**嵌入路径**：`Content/items/x.json` 的资源名是 `Nikke.Content.items.x.json`；
`JsonLoader` 以 `.Content.` 为锚点映射成 `items/x.json`。

---

## 4. 设计约束（不要破坏）

1. **不改游戏本体**：只用官方 `IMod` / `ModHook` / `ModHelper` / `CustomUIBuilder`。
2. **主 DLL 零能力**：内容嵌入 DLL，运行时零文件 IO；Harmony 一律放伴生 DLL。
3. **失败降级**：每个子系统入口包 `Log.Guard`；一条坏内容只失效自己。
4. **id 永久**：`nk_` 前缀；发布后不改 id、不改存档键、任务阶段只追加。
5. **数据优先**：能用 JSON + 条件/效果 DSL 表达的，不写 C#。
6. **本地化惰性**：`Init` 阶段本地化还没加载，任何玩家可见文本必须在闭包里取
   （`Loc.Or(...)` 放进 lambda）。

---

## 5. 日常工作流

```powershell
# 改完内容/代码后（编译 + 真实解析校验 + 部署）
powershell -ExecutionPolicy Bypass -File Nikke_mod\Tools\build.ps1

# 只校验内容（JSON/重复 id/本地化/贴图）
powershell -ExecutionPolicy Bypass -File Nikke_mod\Tools\validate.ps1

# 用 Mod 自己的加载器解析构建产物，打印各注册表数量
powershell -ExecutionPolicy Bypass -File Nikke_mod\Tools\verify.ps1

# 打包工坊产物（从实际部署的 Mods\Nikke 组装）
powershell -ExecutionPolicy Bypass -File Nikke_mod\Tools\package.ps1

# 归档当前工作快照（源码+内容+文档）
powershell -ExecutionPolicy Bypass -File Nikke_mod\Tools\archive.ps1 -Note "..."

# 伴生层（只声明 dynamic-code，首次加载弹一次信任框）
powershell -ExecutionPolicy Bypass -File Nikke_mod\Patches\build.ps1
```

`build.ps1` 已内置 `verify`：内容解析失败 = 构建失败（`-SkipVerify` 可跳过）；
`-NoDeploy` 只编译不碰 `Mods\`。

**本机只有 Windows PowerShell 5.1**（`pwsh` 也是 5.1），统一用
`powershell -ExecutionPolicy Bypass -File ...`。注意 5.1 的 `Get-Content` 默认按 ANSI 解码，
读 UTF-8 的 JSON/Markdown 会显示乱码——用 `-Encoding UTF8` 或编辑器，不代表文件坏了。

游戏内验证：启用 Nikke → 读档 → 看 `Player.log` 里 `[Nikke]` 行。
日志路径：`%USERPROFILE%\AppData\LocalLow\Questing Goose Studio\Probably Stolen\Player.log`

---

## 6. 内容清单

当前 **22 条定义**（`verify.ps1` 应输出 `Machines = 1` / `RESULT OK (total 22)`）：

| 类别 | id | 说明 |
| --- | --- | --- |
| items | `nk_core_dust` | 芯尘，JUNK + RARE，价值 200，2×2，图标 32×32 |
| items | `nk_broken_core` | 破碎核心，MATERIAL + RARE，价值 120，3×3，图标 48×48 |
| items | `nk_notebook` | 笔记本，DOCUMENT，价值 60，2×2，图标 32×32；`read: "nk_notebook"` → 双击**不消耗**、打开阅读窗口 |
| items | `nk_jin_card` | 黑金名片，DOCUMENT，价值 0，2×1；`showImage: "nk_jin_card_big"` → 双击打开 310×186 图片窗口（可拖动、X/Esc 关） |
| items | `nk_implant_material` | 可塑性植入材料，MATERIAL，价值 120，2×2；模组工厂的输入 |
| items | `nk_module_thruster` | 模组推进器，MODULE，价值 260，2×1（32×16）；`module`：通用 / 性能 +10 / 效率 +5 / 品级 1 |
| items | `nk_module_enhancer` | 模组高级增强器，MODULE，价值 650，2×2；`module`：通用 / 性能 +20 / 效率 +10 / 质量 +5 / 品级 2 |
| docs | `nk_notebook` | 笔记本正文在 `Content/docs/nk_notebook.md`（与 JSON 同名自动加载），由物品 `read` 指向 |
| visitors | `nk_idoll_ocean` | iDoll海，`basedOn: nk_nikke`，普通顾客 / `sellNoBuy`；第 1 夜起每 2 夜到店，可请走；`wholesaleDiscount: -90`（一折），`stock` 把芯尘×3、`bandage_item`×4 摆到外部柜台 |
| visitors | `nk_soldier_ow` | 士兵 OW 前两次到店，**`basedOn: nk_nikke`**，特殊顾客 / `intent: buy` / **`ui: "bubbles"`**；`firstOfDay`，`if: counter:visitor.nk_soldier_ow.visits<2`，预算 300–600；对话树见下 |
| visitors | `nk_soldier_ow_supply` | 士兵 OW 的日常班次：普通顾客，`basedOn: nk_nikke`，`if: counter:visitor.nk_soldier_ow.visits>=2`，`minDay 3` + `cooldownDays 2`（第 3、5、7… 天来），只说「我又来补给了。」，预算与收购范围同上 |
| npcs | `nk_soldier_ow` | 白天专用对话（`location: ""`），入口 `intro` 三个变体：首次 A/B 提问、选 A 后次日回顾、选 B 后次日回顾 |
| npcs | `nk_jin` | 金的三段白天对话（`intro` → `name` → `card`），末节点 `place:nk_jin_card,1` + `phone:nk_jin` + `flag:nk_jin_card`，`leave: true` |
| npcs | `nk_jin_phone` | 金的电话对白，**所有电话分支都在这一个文件**：入口 `intro` 两个条件变体——`flag:nk_jin_called` 为真时是服务页（「打开科技树」`open:tech,nk_tech_tree` / 「先挂了。」），为假时是首次介绍（→ `tech`，`onEnter` 置位该旗标） |
| locations | `nk_outer_elevator` | 外缘区电梯（通往地面）：`enterIf: "servedtoday<=6"`；面板可选荒漠 / 废弃工业区（直接可去）与海边 / 岩浆地带（`unlockIf: flag:nk_unlock_coast` / `flag:nk_unlock_lava`，研究解锁）；`scavenge` 配置每日 6 次、受伤概率递增、战利品进地面暂存格；无关闭键 |
| visitors | `nk_guide_1` | 外缘区引导者，`basedOn: lower`，特殊顾客 / `intent: dialogue` / `ui: bubbles`；`firstOfDay` + `once`，五段对话，最后一节点 `leave: true`，`onLeave: ["place:nk_notebook"]` 在柜台上留下笔记本 |
| npcs | `nk_guide_1` | 五段引导对话（`intro` → `g2` → `g3` → `g4` → `g5`，前四段各带一个「……」选项，最后一段自动离店） |
| visitors | `nk_jin` | 金，`basedOn: lower`，特殊顾客 / `intent: dialogue` / `ui: bubbles`；`firstOfDay` + `once`，`minDay 2`（第 3 天）到店，说完留名片并注册电话后离店 |
| archetypes | `nk_nikke` | 自定义顾客身份「妮姬」：基线 `lower`，`faction: FACTION_NIKKE`，标签 `NIKKE` + `SPEAKS_INFORMAL`，默认收购 FOOD / BASIC_MATERIAL / `nk_rapture_part` |
| factions | `nk_nikke` | 框架自己的势力「妮姬」（日志 → 状态页显示关系条），用 `rep:nk_nikke` 读写；与上面的 `FACTION_NIKKE` 是两套 |
| tech | `nk_tech_tree` | mod 自己的研究树「外缘区科技」（`Content/tech/nk_tech.json`），窗口 `TechWindow`；节点解锁存 `state.flag.tech.<id>`；同分支共用 `nk_icon_elevator` 图标 |
| tech | `nk_tech_coast` | 电梯 · 第一期「海岸路线」，1000，解锁后电梯可去海边（`flag:nk_unlock_coast`） |
| tech | `nk_tech_lava` | 电梯 · 第二期「岩浆地带」，5000，需先解锁 `nk_tech_coast`；解锁岩浆地带（`flag:nk_unlock_lava`） |
| machines | `nk_module_factory` | **JSON 数据驱动**的多配方工厂（`Content/machines/nk_module_factory.json`），由 `ModeMachineFactory` 构建；3×3，电池 + 通用模组舱 + 8×4 输入 / 6×4 输出；双产物见下 |

**模组工厂（`Content/machines/nk_module_factory.json` + `ModeMachineFactory.cs`）**

| 项 | 值 |
| --- | --- |
| 电力 | 基础 10 / 周期，模块效率可降低；电池放电源格 |
| 区域 | 输入 8×4、输出 6×4；另有电源格、模块舱、便签格 |
| 速度 | 基础 100，目标进度 300（3 个周期）；模块性能加成 |
| 推进器配方 | 1 可塑性植入材料 + 1 金属锭 → 2 模组推进器（逐件生成） |
| 增强器配方 | 2 可塑性植入材料 + 1 金属锭 → 1 模组高级增强器 |
| 失败产物 | 1 废金属（`scrap_metal`） |
| 失败率 | 推进器基础 20% − 质量；增强器基础 55% − 质量×2；上限 95%，下限 0 / 10% |
| 断电 | 进度冻结，每次断电 +15% 失败率（本次生产累计，上限 +60%）；恢复供电后继续 |
| 切换 | 窗口单选；生产中锁定，切回开工时的产物；配方/质量在开工时快照进 `NK_FACTORY_RUN_*` 标签 |
| 模块锁定 | 开工后 `LockModuleInv` 锁住模组舱，完成时解锁；读档时若仍在生产会重新锁 |
| 说明书 | Note 面板里的原版 postit（窗口打开时放入），悬停显示电力/配方/切换/质量/断电/失败规则 |
| 存档标签 | `NK_FACTORY_MODE_INT` / `NK_FACTORY_RUN_MODE_INT` / `NK_FACTORY_RUN_QUALITY_INT` / `NK_FACTORY_BLACKOUT_INT` |

士兵 OW 的流程（0.6.21 的气泡对话样板）：

1. 第一次到店：顾客气泡「测试：请选择A还是B。」，下方两个选项气泡；
2. 选「我选择A」→ 玩家气泡复述 → 顾客气泡「你将免费获得一个破碎核心。」
   + `place:nk_broken_core` 把一件**玩家所有**的破碎核心摆上前台柜台（直接拿，不花钱）；
   该节点带 `"leave": true`，台词念完约 2 秒后 OW **自己离店**，不用按铃；
3. 选「我选择B」→ 「很遗憾，你什么都不会获得。」，同样自动离店；
4. 第二次到店（同 id 变体 `if: flag:nk_ow_picked_a/b`）：「你昨天选择了{text:ow_last}……今天带了预算」，
   然后按 300–600 预算正常收购玩家的货；
5. 第三次起改成 `nk_soldier_ow_supply` 班次：第 3、5、7… 天（`minDay 3` + `cooldownDays 2`）来一次，
   只说「我又来补给了。」，不再提 A/B 或昨天；预算与收购范围不变。
6. **拒收**：`nk_soldier_ow` 写了 `refuseSaleIds: ["nk_broken_core"]` + `refuseSaleIf: "flag:nk_ow_picked_a"`。
   只有选过 A（真的给过核心）的存档才拒收；选 B 的线不拒收，日常补给的 `nk_soldier_ow_supply` 完全没有这条规则。
   玩家把核心放上售卖柜台时，顾客气泡**强制**弹出「这个破碎核心是我给你的，别卖回给我……」，
   交易被锁（收购清单清空 + `isRegularSellDisable`），把核心拿回柜子后自动恢复。
   检测只认「玩家所有 + 售卖台（`currentNegociatedItem` / 后柜台）」，第 0 天 `place:` 摆到前台的奖励不会被误判。

> 为什么拆成两个访客定义：`cooldownDays` / `startNight` 是**静态**排期，同一个 id 无法"前两次天天来、之后隔天来"。
> 两个定义用 `counter:visitor.<id>.visits` 互斥，玩家看到的仍是同一个士兵 OW（同名同立绘）。

两个物品都带 `nk_rapture_part` 标签。贴图：

| 文件 | 用途 |
| --- | --- |
| `Textures\Items\nk_core_dust.png` | 物品图标（2×2 占格） |
| `Textures\Items\nk_broken_core.png` | 物品图标（3×3 占格） |
| `Textures\Items\nk_idoll_ocean_portrait.png` | iDoll海立绘 1024×1024，`scale 0.48` / `pivotY 0.88` |
| `Textures\Items\nk_soldier_ow_portrait.png` | 士兵 OW 立绘 1024×1024，`scale 0.48` / `pivotY 0.88` |

`Content\` 里没有 `shops\`：iDoll海的货架由访客的 `stock` 直接摆到原版柜台，不生成自定义商店定义。

带 `nk_rapture_part` 标签的物品，物品类型仍是原版 JUNK / MATERIAL，分类显示分两种：
- 只有主 Mod：`TooltipSystem` 在提示框末尾追加一行 `[莱彻零件]`（零能力、静默加载）；
- 装了伴生层 `nikke_patches`（0.1.2）：补丁在 `CommonTooltipHelper.CreateItemTypeTooltip` 前把标签临时
  加进物品类型列表，渲染成 `[材料] [稀有] [莱彻零件]` 后立刻移除；主 Mod 检测到伴生层在跑就不再追加那行。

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
state.counter.favor          本 mod 的研究「恩惠」（先于信用点扣除）
state.flag.tech.<nodeId>     研究节点已解锁
state.flag.nk_jin_card       已拿到金的名片（电话联系人会出现）
state.flag.nk_jin_called     金的首次电话介绍已播放（之后直开科技树）
visitor.<visitorId>.met      白天访客来过
visitor.<visitorId>.day      上次到访日（存 day+1，0 = 从未）
visitor.<visitorId>.visits   到访次数
```

机器物品自己的标签（随物品存档，不在 `state.` 下）：

```
NK_FACTORY_MODE_INT          窗口选中的产物（0 推进器 / 1 增强器）
NK_FACTORY_RUN_MODE_INT      本次生产锁定的产物（开工时快照）
NK_FACTORY_RUN_QUALITY_INT   本次生产的模组质量快照
NK_FACTORY_BLACKOUT_INT      本次生产累计的断电次数
```

---

## 8. 已踩过的坑（别再踩）

| # | 现象 | 根因 | 正确做法 |
| --- | --- | --- | --- |
| 1 | `content: 0 items`，贴图/本地化却正常 | `JsonLoader` 资源名映射多算了 `Content/` 前缀 | 文件夹匹配用 `folder + "/"`；资源名所有 `.` 转 `/` 以支持子目录 |
| 2 | 整份 NPC 文件消失 | `if` 写成字符串，字段是 `List<string>` → 整文件反序列化失败 | `StringListConverter` 让单字符串/数组等价；并改为**逐条解析** |
| 3 | 任务阶段乱跳 | 阶段条件与显式 `quest:+1` 同时生效 | 阶段推进**只走一条路**：要么条件（`if`），要么效果（`quest:`） |
| 4 | 研究节点全不出现 | `AddNetworkUpgrade` 在 `Init` 阶段抛空引用 | `UpgradeSystem.RegisterOnce()` 在 Init/资源加载/读档多处重试，成功才置位 |
| 5 | 自定义立绘变随机拾荒者 | `spriteName` 只赋名，没写进 `SpriteDict` | `EnsurePortrait()`：`GetModSprite` → `SpriteDict` → 再赋 `spriteName`；到店时再注册一次 |
| 6 | 访客不出现 / 一天来两次 | 冷却比较用了 `day`，默认计数 0 与 day 0 冲突 | 存 `day + 1`，`0` 表示从未；同一天去重 |
| 7 | 文案显示 key | `Init` 阶段就取本地化 | 一切文本放进 lambda 惰性取 |
| 8 | 举报“Mod 没生效”但日志有加载 | 旧游戏进程仍持旧 DLL | 测试前确认 `Probably Stolen.exe` 已完全退出 |
| 9 | 进入夜间地点纯黑 | `AddAfterhourLocation` 的 `backgroundKey` 传空 | 地点写 `background`，框架转成 `nikke:<key>`；图放 `Textures/Paper/`，1920×1080 |
| 10 | 对话中文只显示其中一种版本 | 同名变体节点共用 `dlg.<npc>.<node>` 键，CSV 后写覆盖前写 | 变体用 `.v2` / `.v3` 后缀 |
| 11 | UI 文字重叠 | 行高固定，长文本换行挤进下一行 | `UiTheme.Scale` + `Paragraph()` 按句切段 |
| 12 | 部署报 “user-mapped section open” | 游戏运行中，Windows 锁住已加载 DLL | 完全退出游戏再 `build.ps1` |
| 13 | 生成的背景几乎全黑 | 光晕用「向黑色混合」实现 | 用加色（additive）光晕；绘制期间不要重新赋值 `image` |
| 14 | 中文系统里对话仍是英文 | 游戏语言代码是 `zh`，文件叫 `zh-Hans.csv` | 构建时生成 `zh.csv`；Interface → Language 可强制 |
| 15 | 内容全空但构建仍打印 OK | `Content/` 里没有 JSON，`verify` 走 `-AllowEmpty` | 放一条内容再构建；`content: N content file(s)` 应大于 0 |
| 16 | 自己的 id 与旧内容撞车 | 同一个 id 注册两次，只保留第一个 | 前缀统一 `nk_`；`validate.ps1` 检查重复 id |
| 17 | 打包报 “deploy was skipped” | 游戏运行中，DLL 被占用，build 跳过部署 | 完全退出游戏再打包；脚本会比较 bin 与 Mods 的 DLL 哈希 |
| 18 | PowerShell 传参报 “positional parameter cannot be found” | 用数组 splat 传命名参数 | 命名参数用哈希表 splat，或直接写 `-Dll $x` |
| 19 | 物品占格少一格/缺角 | 游戏按**每格中心像素 alpha > 0** 判占格；圆形四角透明 → 少算 | 图标下垫一层 alpha=1 的底（肉眼不可见）；所有格中心 alpha>0 |
| 20 | 立绘 `scale` 写小值没反应 | `EnsurePortrait` 曾把范围夹在 0.5–2 | 现在 0.05–4；世界高 = 像素高 / 100 × `scale` |
| 21 | 批发变成加价 | 批发折扣是**负数**百分比，`+90` = 加价 90% | 一折写 `-90`（`Mathf.Clamp(-99,-1)`） |
| 22 | 柜台人物和对话立绘不一致 | 柜台显示 `spriteName`（本意是上半身），对话用 `portrait` | 两张图分开配；`sprite` 留空默认用 `<id>.png` |
| 24 | 物品 id 拼错却“看起来存在” | 未知 id 不返回 null，而是生成「未知」占位物品 | 用 F9 → dump vanilla item ids 核对真实 id |
| 25 | 日志全是 `[Nikke]: [Lantern] ...` | `Log` 自己加前缀，而 `ModLog` 已带 `[Nikke]` | 0.6.19 起 `Log` 不再加前缀；不要再加 |
| 26 | 选项气泡的文字点完又作为「玩家台词」出现一次 | 原版 `DisplayChoice` 拿**下一个节点**的文本当气泡文字，`SelectChoice` 又切到那个节点播放 | 这不是 bug：选项文本就写玩家要说的那句（「我选择A」），`next` 写顾客的回应；不想复述就让 `next` 为空 |
| 27 | 装了气泡对话却还是弹出大窗口 | 访客写了 `"ui": "window"`，或 `kind` 不是 `special` | 留空 `ui` 即气泡；`kind` 省略时只要写了 `dialogue` 就是 special |
| 28 | 伴生层部署了却在 MODS 里看不到 | manifest 能力名写成 `DynamicCode` / `Files` 这类驼峰 | 加载器只认小写连字符：`dynamic-code`、`files` …；未知能力会整体跳过该文件夹，只在控制台留一行 skipping |
| 29 | 自定义类别显示 `Translation Error 'type_xxx' in Mechanic` | Unity 缺词条时返回的是这句错误文本，不是 key | 伴生补丁在「主 Mod 的 CSV 有该键」时无条件覆盖，不依赖返回值的内容 |
| 30 | 物品双击完全没反应，日志也没有任何输出 | 只设了 `mayActivateSlotItemFunc` + `onActivateSlotItemFunc`；`CanActivateSlotItem()` 要求 can 链非空且为真，空链直接返回 false | 三个回调一起设：`may` / `can` / `on`，原版物品目录都是三件套 |
| 31 | 开着「单击激活」时双击只选中、不激活 | `GameItem.activateDefault` 默认 false，双击被当成普通选中 | 可用/可阅读的物品设 `item.activateDefault = true` |
| 32 | 读档后打 mod 电话弹出 `[BUG] If you are seeing this...` | 联系人在存档里（`PhoneClientDict` 会序列化），但 `dialogFuncId` 的映射在 `PhoneClientList.DialogFuncs`（进程级、不存盘）；原版找不到就回退 `BugDialog` | Init / 资源加载 / 读档 / 开店 / 生成顾客都调 `PhoneSystem.EnsureDialogFunc()`；它不依赖 `PlayerStore` |
| 33 | `GraphUtils.TryAcceptAll` 明明放进去了，日志/界面却是 0 | 它返回的是**未放下数量**（0 = 成功），不是放下数量 | 按 `remaining` 判断：0 成功，>0 才走兜底 |
| 34 | `ModHelper.SpawnItem` 的产物放不进输出格 | 新物品 `unitCount` 可能为 0，`MaxNumRemove()` 随之 0；产物还需要归属正确 | `SetUnitCount(1)`；产物 `SetItemOwnerShip(true)`；显示名读 `GameItem.name` |
| 35 | 机器 Note 格放不进说明书 | `SetupManualSlot` 的过滤器是**精确 `identifier == "postit"`**，且窗口未打开时槽位没布局 | 用原版 postit，在窗口 `openCallback` 里放 |
| 36 | 切换机器贴图后占格变了 | `SetSpriteAndShapeFromMod` 会按新图重算占格 | 待机/运行/断电三张图必须同尺寸（本项目都是 48×48 → 3×3） |
| 37 | 想加第二台多配方机器又不想写 C# | 手写机器无法复用窗口/断电/锁定逻辑 | 写 `Content/machines/*.json` 的 `modes`，`ModeMachineFactory` 统一构建 |

---

## 9. 扩展配方（复制即可）

| 想加 | 去哪里 | 必需 | 记得 |
| --- | --- | --- | --- |
| 物品 | `Content/items/*.json` | `id` `type` | 贴图 `Textures/Items/<id>.png`；CSV `item.<id>.name` |
| 机器 | `Content/machines/*.json` | `inputs` `outputs` | 输入输出不要同 id；`onCraft` 可跑效果 |
| **多配方机器** | `Content/machines/*.json` | `modes` | 每个 mode 写 `inputs`/`outputs`/`baseFailChance`/`minFailChance`/`qualityReduction`/`failOutput`；窗口、断电、模组锁定由 `ModeMachineFactory` 统一处理 |
| 手写机器 | `Source/Systems/YourMachine.cs` + `MachineFactory.RegisterCustom` | — | 只有 JSON 表达不了的行为才写 C# |
| 夜间地点 | `Content/locations/*.json` | `id` `name` | `actions` 五选一；`background` 决定舞台图 |
| **夜间背景** | `Textures/Paper/<key>.jpg` | 1920×1080 | 地点写 `"background": "<key>"`；不写 = 纯黑 |
| 夜间 NPC | `Content/npcs/*.json` + `location` | `location` `entry` | 同名节点 = 条件变体（按顺序取第一个满足 `if` 的） |
| **白天访客** | `Content/visitors/*.json` | `basedOn` | 对话 NPC 的 `location` 必须为 `""` |
| **自定义身份** | `Content/archetypes/*.json` | `id` `basedOn` | `basedOn` 必须是原版十种原型之一；访客写 `"basedOn": "<archetype id>"`；`faction` 可自造，声望系统会忽略未知阵营 |
| **特殊顾客对话** | `Content/npcs/*.json` + `"dialogue"` | `kind: special` | 默认 `ui: "bubbles"`：顾客气泡 + 下方选项气泡；`"ui": "window"` 回退大窗口 |
| **选项写法** | 上者 `choices` | `text` `next` | 选项文本 = 点下去玩家自己说的那句；`next` 是顾客的回应节点；`if` 不成立/`once` 已选就不出现 |
| **免费给货** | 对话节点 | `onEnter: ["place:nk_broken_core"]` | 物品按「玩家所有」摆上柜台，直接拿不用买 |
| **记住选择** | 选项 `effects` | `text:ow_last,A` | 台词里用 `{text:ow_last}` 复述（0.6.21 起） |
| **可阅读物品** | `Content/items/*.json` | `"read": "<docId>"` | 双击打开 `Content/docs/<docId>.json` 的阅读窗口，**不消耗**物品；`onUse` 仍会执行但不删除 |
| **拒收某件货** | 访客 JSON | `refuseSaleIds` / `refuseSaleTags` + `refuseSaleText` | 玩家把它放上售卖柜台就锁交易并弹顾客气泡；拿回去自动恢复 |
| **说完就走** | 对话节点 | `"leave": true` | 只对没有 `choices` 的终点节点生效；走原版 `DismissCurrentClient(false,true,true)`，玩家所有物品会留下 |
| **顾客外观** | `Textures/Items/<id>.png` | 1:2 比例 | 或 `"sprite": "别的文件名"`；`scale` / `pivotY` 调大小与头位 |
| **排期** | 访客 JSON | — | `startNight` + `everyNights`（绝对夜数）与 `minDay` + `cooldownDays`（绝对天数）可并用，都满足才生成；排期是静态的，要让它随进度改变（前两次天天来、之后隔两天）就再写一个访客定义，用 `counter:visitor.<id>.visits` 互斥（士兵 OW 用的就是这个办法） |
| 势力 | `Content/factions/*.json` | `id` `start` | 用 `rep:` 读写；顾客本体仍挂原版原型 |
| 任务 | `Content/quests/*.json` | `stages` | 阶段只追加，不重排 |
| 商店 | `Content/shops/*.json` | `items` | `stock:-1` 无限；`buysTags` 决定收什么 |
| 事件 | `Content/events/*.json` | `location` | 只提供修正值，行为在代码里读 |
| 面板 | `Content/panels/*.json` | `rows` | 零 C# 的只读/开关窗口 |
| **研究节点（本 mod 的树）** | `Content/tech/*.json` | `id` `title` `cost` | `category` 分组、`requires` 前置、`effects` 解锁时执行；`icon` 写基础图，选中态自动用 `<icon>_sel`；`open:tech,<树id>` 打开 `TechWindow` |
| **恩惠** | 节点价格 / 效果 | — | 先扣 `state.counter.favor` 再扣信用点；`favor:+N` 发放（获取渠道待定） |
| 原版研究树 | `Content/upgrades/*.json` | `id` `cost` | 进王尔德的人脉网络、用原版恩惠；**不要**把本 mod 的节点写这里 |
| **UI 尺寸** | `Source/UI/UiTheme.cs` | — | `Scale` / `TextChunk` / `BlockGap`，也在 Interface 选项里 |
| 新窗口 | `Source/UI/` 照 `DialogueWindow.cs` | — | 需要 C#，别复制原版预制体 |
| 新效果/条件 | `Effects.cs` / `Conditions.cs` | — | 命名 snake_case，参数逗号分隔 |

**白天访客最小样例**（三条数据缺一不可）：

```jsonc
// visitors/day.json
{ "id": "nk_visitor_x", "basedOn": "lower", "intent": "buy",
  "dialogue": "nk_x", "firstOfDay": true, "if": "always", "chance": 100, "once": true }

// npcs/day.json   ← location 必须空
{ "id": "nk_x", "name": "X", "location": "", "entry": "intro",
  "nodes": [ { "id": "intro", "text": "...", "choices": [ { "text": "再见", "next": "" } ] } ] }
```

---

## 10. 待办与已知限制

1. **研究树**：现在是 **mod 自己的树**（`Content/tech` + `TechWindow`），首个树 `nk_tech_tree` 两个节点；
   原版 `Content/upgrades/` 仍 0 个节点，`RegisterOnce` 直接跳过（日志已去噪），两条线互不影响。
   0.6.41 的排版（分类面板 + 带框图标格 + 黄框选中）只做过构建，**待实机**；若图标格/面板尺寸不对，
   优先调 `TechWindow` 顶部的尺寸常量与 `nk_icon_elevator` 素材。
2. **旧 0.7 类型行实验已移除**：`_dev\_archive\_removed-0.7\` 只是那次的回退快照，不要当当前代码继续开发；
   当前 0.7.0 是机器模块版本，与那次实验无关。
3. **伴生层已安装**（用户同意）：`Mods\nikke_patches` **0.1.6**，四个补丁（`type_*` 缺键回落 CSV +
   类型行内联 chip + 离店计数 + 双击限定），能力只声明 `dynamic-code`；首次加载会弹一次信任框。
4. **0.6.39–0.6.46 都待实机**：名片拖动、研究树、电话修复、受伤判定、笔记本图标、模组工厂都只过了构建与解析。
5. **电话与金**：`StorePhoneClient` 会随存档保存，但 `PhoneClientList.DialogFuncs` 不保存——读档后必须补注册
   （0.6.42 在 Init / 资源加载 / 读档 / 开店 / 生成顾客五处都调 `PhoneSystem.EnsureDialogFunc`），
   同时读档时会把联系人的 `dialogFuncId` / `locID` / `displayName` 原位修好。
   首次拨打 666666 走 `nk_jin_phone` 的 `intro` 介绍变体；介绍显示时 `onEnter` 置位 `state.flag.nk_jin_called`，之后再拨自动走服务变体（打开科技树 / 先挂了）。
6. **地面受伤与治疗**：搜索的拦截条件是 `HealthData.isWoundedFresh`（与原版 `ScavHelper.CanScavenge` 一致），
   不是 mod 自己的日期计数。玩家在背包里使用药品后游戏会清掉该标记，回来点搜索即可继续。
   **mod 不扫描、不自动使用任何药品**；`injure self (test)` 只造成轻伤，`reset surface scavenge` 会治好伤并清空当天搜索次数。
7. **夜间内容**：只有 1 个地点 `nk_outer_elevator`；海边 / 岩浆已改成研究解锁（`unlockIf`），
   荒漠 / 废弃工业区直接可去；没有夜间 NPC / 事件 / 商店；地图缩略图 `image` 仍未用。
8. **恩惠获取渠道未定**：`state.counter.favor` 已能存、能显示、能先于信用点扣，但只能由
   `favor:+N` 或调试按钮发放；等世界观/经济定稿再接正式来源。
9. **`intent: dialogue` 的访客不会自动离店**：需要玩家请走（`dismissable`）；
   `nk_jin` / `nk_guide_1` 是对话末节点显式 `leave: true` 才走的。
10. **成交不改势力关系**：`StoreClient.onDealAccepted` 可用但未接。
11. **内容规模**：5 位访客 / 4 段 NPC 对话 / 7 个物品 / 1 台 JSON 机器 / 1 个地点 / 1 棵科技树（2 节点）；
    士兵 OW 的台词仍带「测试」字样，等世界观定稿再替换。
12. **`day` 语义**：`day:` 条件是日历日；访客 `minDay` / `startNight` 是绝对天数
    （`StoreStation.GetDayCounter()`），写条件时别混。
13. **没有 `en.csv`**：`validate.ps1` 会警告（英文回退缺失时退回 JSON 原文）。
14. **`dist\` 只到 0.6.21**：0.6.22 起没有再打包；发工坊前跑 `Tools\package.ps1`。
15. **仓库已推送**：`origin/main` = `22061ae`（0.6.39）；0.6.40–0.6.54 尚未提交。沙箱内仍不能 push（见第 2 节）。
16. **模组工厂待调**：失败率、断电惩罚、进度现在都在 `Content/machines/nk_module_factory.json` 里，直接改 JSON；
    机器三态图已换成正式美术（`nk_module_factory` / `_on` / `_broken`，均 48×48）。

---

## 11. 新会话接手清单

1. 读本文件 → `README.md` → 写内容读 `Docs/08`，写系统读 `Docs/03`。
2. `powershell -File Tools\verify.ps1` 应输出 `Machines = 1` / `total 22` / `RESULT OK`（默认路径已修）。
3. `Tools\build.ps1` 应 0 错误并部署到 `Mods\Nikke`。
4. 改动前先看第 4 节的设计约束；改完更新本文件第 2、6、8、10 节。
5. 实机验证前提醒用户**完全退出游戏**，再启动，并让他贴 `[Nikke]` 日志行。
6. 破坏性操作（删内容、改存档键、改 id）必须先向用户确认。
7. **安装伴生层属于会弹信任框的改动**，先问用户，不要默认部署。
8. 不要把已删除的旧示例当需求；框架改动要与内容解耦。

---

## 12. 归档

`Tools\archive.ps1` 会把 `Nikke_mod`（Source / Content / Templates /
Localization / Textures / Docs / Tools / 清单 / 文档）与 `Patches` 一起，
按 `<版本>-<时间戳>-<note>` 打成 zip 放到 `_dev\_archive\`，排除 `bin/obj/dist`。

**0.7.0 快照**：`_dev\_archive\Nikke-0.7.0-*-0_7_0-machine-module.zip`（归档脚本生成，约 12.5 MB）。
发布前或大改前跑一次，就有可回滚的快照。

---

## 13. 0.7.0 机器模块小结

**架构**：`Content/machines/*.json` → `MachineFactory`（发现 `modes`）→ `ModeMachineFactory`
（窗口 / 进度 / 断电 / 模块锁 / 失败判定）。

**纯 JSON 可调**：`power`、`speed`、`progress`、`inputWidth/Height`、`outputWidth/Height`、
`sprite` / `spriteWorking` / `spriteBroken`、`blackoutPenalty` / `blackoutPenaltyMax`、
`failOutput`、`manualName` / `manualText`、每个 mode 的 `inputs` / `outputs` /
`baseFailChance` / `minFailChance` / `qualityReduction` / `failOutput`。

**运行时行为**：开工快照 mode + 模块质量并锁模块舱；断电冻结进度并累计失败率；
成功产出 mode.outputs，失败产出 failOutput；完成后解锁并回到待机贴图。

**做下一台机器**：复制 `Content/machines/nk_module_factory.json`，改 `id`、配方、数值、
贴图名；物品/贴图按 `Textures/README.md` 的留白规则出图即可，不需要改 C#。

**回归测试清单**：待机/运行/断电三态贴图；模式单选与生产中锁定；推进器 2 件；
失败废金属；产物可拿起且不显示「未拥有」；说明书悬停；模块舱生产锁定/完成解锁。
