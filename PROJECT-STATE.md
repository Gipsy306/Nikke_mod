# Nikke · 项目状态与交接

> **这份文件是唯一的「当前事实」。** 新会话接手时先读它，再读 `README.md` 与 `Docs/`。
> 任何结构性改动（新增系统、改 schema、改存档键）都要回来更新这里。
>
> 最后更新：0.9.0 · 2026-12-05 02:20 · 状态：**科技布局 JSON 化**

---

## 1. 一句话现状

一个给《Probably Stolen》用的**内容框架**（内核 + 系统 + 纯 JSON 内容 + 自定义 UI + 工具链），
外加**第一批真实内容**：42 个物品、3 台数据驱动机器（模组工厂 / 芯尘精炼机 / 模组化熔炉）、7 位白天角色
（iDoll海 / 士兵OW / 引导者 / 金 / 首领的话事人 / 补给妮姬）、4 段 NPC 对话、2 个势力（妮姬 / 黑道女王部队）、
2 个 archetype（妮姬 / 黑道女王）、外缘区电梯与地面拾荒、金的名片 / 电话 / 科技树。
线上版本 **0.9.0**：**科技面板布局 JSON 化**（`tabs` / `sections` 控制标签页、通栏 / 紧凑、列数、
节点列表或 category、tint；标签条可点击切换；未引用节点进「其他」）；0.8.8 的原版构图
（左侧详情 + 底部钱包 / 通栏解锁按钮、卡片下沿 42×16 价格牌、深紫配色、去掉左下角关闭）仍在；
0.8.6 的**代码手册转译器**（`nk_module_translator`，1×2，
按相邻代码手册叠加性能 / 效率 / 品质）仍在；5 张代码手册（水冷 / 电击 / 燃烧 / 铁甲 / 风压）
改为可进模组舱的 0 属性通用模块。0.8.5 的**模组箱子**（`nk_module_box`，STORAGE 16×10，
收 `nk_module` 或原版 `MODULE_TAG`）仍在；11 张「妮姬模组」手册——爆裂 / 技能手册 3–1 级，
水冷 / 电击 / 燃烧 / 铁甲 / 风压代码手册（2×2）；访客携带物品支持概率 / 数量区间 / 一次性 /
好感·到店次数·卖货收入修正；
每日「补给妮姬」低概率蓝水晶（每来一次涨概率、卖出一次后永久消失）；
职业「模组手册编译师」两挡（2500 / 7500，第二挡需黑道女王部队信任 ≥ 30），解锁送设备包到后柜台；
首领的话事人一人买卖（`trade`），只收 `nk_module`，原版 MODULE 拒收。
模组化熔炉配套完善（三态正式贴图、神镉矿石 / 锭 / 矿渣正式素材、催化剂可取出、冰晶石、
矿石成分分析仪单目标检测、工具箱 1-9）。
熔炉本身只显示重量 / 温度 / 进度，成分要靠分析仪。
神镉矿石 / 矿渣 / 锭 / 废料是**可变质量与纯度**的物品（组成存物品标签）。
芯尘精炼机仍是提取/合成双模式、200→500 储量；模组工厂仍是 `modes` 数据驱动。
旧 `nk_tech` 面板删除，科技统一走 `TechWindow`。先前被撤销的 0.7 类型行实验与本版本无关。

不改游戏本体；主 DLL 不声明任何能力（不弹信任框）；可上创意工坊。

---

## 2. 版本与验证

| 版本 | 内容 | 验证状态 |
| --- | --- | --- |
| 0.9.0 | 科技布局 JSON 化：`tabs` → `sections`，通栏/紧凑、列数、category/节点列表、tint 全部可配 | 构建 + 解析通过（63 条）；待实机 |
| 0.8.8 | 科技面板按原版构图重做：左详情 + 底部钱包/通栏按钮、右侧标签条、通栏+紧凑分类面板、42×16 价格牌 | 已被 0.9.0 取代 |
| 0.8.7 | 科技面板 UI：分区底色 / 竖分隔线 / 37.5 图标 / 90×36 价格框 / 去掉左下角关闭 | 已被 0.8.8 取代 |
| 0.8.6 | 代码手册转译器（1×2，相邻代码手册叠加）+ 5 张代码手册改为 0 属性通用模块 | 构建 + 解析通过（63 条）；待实机 |
| 0.8.5 | 模组箱子（`nk_module_box`，16×10，收妮姬模组 + 原版 `MODULE_TAG`） | 构建 + 解析通过（62 条）；已被 0.8.6 取代 |
| 0.8.4 | 11 张妮姬模组手册 / 代码手册（2×2，属性暂统一） | 构建 + 解析通过（61 条）；已被 0.8.6 取代 |
| 0.8.3 | 携带概率 / 数量区间 / 一次性库存 / 好感·到店·收入修正；每日补给妮姬 + 蓝水晶 | 构建 + 解析通过（50 条）；已被 0.8.4 取代 |
| 0.7.14 | 分析仪正式贴图 + 居中读数界面（三列，仅占比右对齐）+ 工具箱 1-9 热键兼容 | 构建 + 解析通过（45 条）；已部署；待实机 |
| 0.7.13 | 内容文本改稿：活性中和剂 /【锈蚀虫】改名，晶石 20 次 / 锈蚀虫 10 次 / 电极 50 次，神镉与珠宝文案 | 构建 + 解析通过（45 条）；已部署；待实机 |
| 0.7.12 | 熔炉三态 + 神镉矿石 / 锭 / 矿渣正式贴图（3×2–1×1） | 构建 + 解析通过（45 条）；已部署；贴图占格校验通过；待实机 |
| 0.7.11 | 分析仪单目标检测（拖放 / 选中后点目标）+ 独立两列读数窗口 | 构建 + 解析通过（45 条）；已部署；待实机 |
| 0.7.10 | 催化剂可取出 + 冰晶石（降耗电）+ 矿石成分分析仪（2×3）；熔炉窗口只留重量/温度/进度 | 构建 + 解析通过（45 条）；已部署；待实机 |
| 0.7.9 | 模组化熔炉（3×4、6×6 输入 / 6×10 输出 / 4×6 催化剂）+ 神镉矿石 / 矿渣 / 锭 / 废料 + 4 种催化剂 | 构建 + 解析通过（43 条）；已部署；待实机 |
| 0.7.8 | 新增 3 款 3×3 通用主机（nk_chips）与 3 款 2×2 珠宝（nk_jewel） | 构建 + 解析通过；已部署（12-01 18:31）；贴图占格校验通过；待实机 |
| 0.7.7 | 清理 CSV：内容文本全部内联 JSON，CSV 只留 ui.* / type_* / client.* | 构建 + 解析通过；待实机 |
| 0.7.6 | 修 `Types` 重复 `STORAGE` 键（静态构造抛异常，所有 mod 物品变占位图） | 构建 + 解析通过；待实机 |
| 0.7.5 | 储物容器（芯尘盒 8×6 / 数据盒 10×6）+ 数据芯片（战斗数据辑 / 自定密钥） | 构建 + 解析通过；待实机 |
| 0.7.4 | 按产物区分进度（增强器 5 晚、腿部 6 晚）；新增莱彻肢体 2×4 | 构建 + 解析通过；待实机 |
| 0.7.3 | 精炼机开工锁定模式与模组舱；开工立即推进第一个周期 | 构建 + 解析通过；待实机 |
| 0.7.2 | 芯尘精炼机：提取/合成双模式、200→500 储量、金属锭升级、6×12 输入、纵向储量条 | 构建 + 解析通过；待实机 |
| 0.7.1 | 物品与贴图按 material/doc/module/machine/portrait 分类；构建扁平化 | 构建 + 解析通过 |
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

完整逐版记录在 `CHANGELOG.md`（868 行）；上表只留里程碑。

**最后一次实机日志：0.7.7，12-01 18:08**（`Player.log`）：

```
[Nikke]: Nikke 0.7.7 initializing
[Nikke]: content: 12 items, 2 machines, 4 npcs, 5 visitors, 1 locations, ..., 1 factions, 1 archetypes, 1 tech trees
[Nikke]: content validation: 0 error(s), 6 warning(s)
[Nikke]: 5 daytime visitors registered
[Nikke]: localization override: zh-Hans (57 entries)
[Nikke]: 12 items registered
[Nikke]: 2 machines registered
[Nikke]: save loaded (day 0, night 0)
[Nikke]: visitor queued: nk_soldier_ow (day 1, first in line)
```

净结果：版本号 0.7.7 正确；12 个物品、2 台机器、5 位访客全部注册；
6 条 warning 都是预期的（`metal_ingot` 是原版 id、同名 `intro` 是条件变体）。
0.7.8 的 18 个物品 / 6 个新图标还没进过游戏，见下面待实机清单第 1 条。

**0.6.19 实机确认清单（11-28，用户实测）**：

- 物品占格：芯尘 2×2、破碎核心 3×3；图标观感正常（不糊、不偏）。
- iDoll海 立绘位置与大小正常（`scale 0.48` / `pivotY 0.88`）。
- 一折批发价格正确（`wholesaleDiscount: -90`）。
- 提示框末尾有「莱彻零件」一行。

**0.8.0 / 0.8.1 待实机（优先）**：

1. **职业解锁**：电话 → 金 → 科技页面 → 「职业」分类，买「模组手册编译师」2500：
   后柜台应直接出现模组工厂 ×1、`energy_credit` ×1、可塑性植入材料 ×3、金属锭 ×2；
   后柜台满时多余物品应退回背包，不能凭空消失。
2. **柜台现货**：解锁后每 7 天来一次「首领的话事人」，柜台上应摆出**有限的 1 台模组工厂 + 5 可塑性植入材料 + 3 金属锭**；
   点她的货应切到卖货界面，买完/离开后剩余货应被清掉，下周重新补齐。
3. **同一人收模组**：把自己柜台上带 `nk_module` 的模组（推进器 / 增强器）点一下，应切到收货界面并能成交；
   放上**原版 MODULE** 应弹「太低级」并锁住这笔交易。
4. **信任**：收货成交应弹「黑道女王部队信任 +N」，状态页势力条上涨（150 信用点 = 1 点）。
5. **第二挡**：信任 < 30 时 7500 的按钮应显示「黑道女王部队信任 ≥ 30」且不可点；信任 ≥ 30 后可花 7500 解锁，并再拿一套设备。
6. **energy_credit**：确认这个 id 真的是电池；若后柜台没有出现它，说明 id 不对，需要换成本机实际电池 id。
7. **买卖切换**：如果点自己的模组没有切到收货界面，说明 `trade`（底层 `SELLNBUY`）的动态模式没按预期走，
   需要改成两个访客定义（卖方 / 买方）或给 `StoreClient.clientIntent` 打补丁。

**0.9.0 待实机（科技布局 JSON）**：

1. 科技页面：右侧顶部应有可点击的标签按钮（当前只有「基础」）；点击切换页面。
2. 基础页按 JSON：推荐（通栏，2 个节点 + 空槽）、电梯（2 列）、职业（2 列）依次排列。
3. 把 `nk_tech.json` 的 `tabs` 改成两个 tab（电梯 / 职业）各带 sections，重进游戏应出现两个标签按钮，切换正常。
4. 不写 `tabs` 的旧 JSON 应回退成「基础」+ 每个 category 一个 section（第一个通栏、其余 3 列）。
5. 把某个节点从所有 section 移除，应出现在第一个标签的「其他」section，并看到一条 warning。
6. 给 section 写 `"tint": "#2a2438"` 应改变该面板底色。

**0.8.6 待实机（代码手册转译器）**：

1. F9 → `give translator module`：拿到 1 个转译器（1×2）+ 5 张代码手册（各 2×2）。
2. 打开模组工厂 / 芯尘精炼机的模组舱：转译器和 5 张代码手册都应能放下（手册现在是通用模块）。
3. 把 1 张代码手册贴着转译器放：转译器 tooltip 应出现对应属性（如燃烧 → 性能 +4%），机器总加成上涨。
4. 再贴第 2 / 3 / 4 张：数值应逐张叠加；把手册拿走应回落。
5. 同一张 2×2 手册贴住 1×2 转译器的两条边：只应算一次。
6. 生产一晚，确认速度 / 耗电 / 质量按叠加后的数值生效；读档后数值仍在。
7. 把转译器放进**原版机器**的模组舱：应能放下，但保持 0（已知限制，见第 10 节第 23 条）。

**0.8.5 待实机（模组箱子）**：

1. F9 → `give storage boxes`：背包里应出现 1 只模组箱子（3×3）和样品（手册 3 级 + 模组推进器）。
2. 双击箱子打开 16×10 内容窗口；把推进器 / 高级增强器 / 妮姬模组手册拖进去应能放下。
3. 从背包或柜台拖一个**原版模组**（带 `MODULE_TAG`）进去应能放下；拖普通材料应被拒绝。
4. 关闭再读档，箱内物品应还在（`storage` 内容随箱子存档）。
5. 箱子本身不带 `nk_module`：确认话事人不会把它当成「妮姬模组」收购。

**待实机清单**（按优先级）：

1. **0.7.9 / 0.7.10 模组化熔炉**：F9 → `give modular smelter` / `give cadmium ore x4` / `give smelter catalysts` /
   `give smelter ballast` / `give ore analyzer`，然后：
   - 炉料 5–10kg 才开炉；高温 +3、中温 +2、低温 +1，满 10 出炉；
   - 高/中/低温耗电 60/45/30，断电那晚不涨进度并提示脉石回流；
   - 三种结果：≥85% 神镉锭（按纯度分纯 / 战略 / 工业 / 民用）、25–85% 矿渣、<25% 废料；
   - 矿石 / 矿渣 / 锭的占格随质量变化（1×1 / 2×1 / 2×2 / 3×2）；输出区满时结果暂存；
   - 催化剂按温度生效、次数递减、用尽消失；锈蚀虫只低温吃配重金属；
   - **冰晶石**放进去后耗电 −25%（状态行显示实际耗电），多块叠加；**运行中把催化剂拿进拿出**应立即改变当晚耗电；
   - **矿石成分分析仪**：拖到矿石上、或选中分析仪后点矿石，应只弹出这一份样品的成分表；
     拖到基地里的熔炉上（或选中后点熔炉）应读炉内成分与进度；双击分析仪只显示用法说明；
     **放进工具箱 1-9 栏位后按快捷键装备，再点目标**也要能弹窗；
     界面：标题 / 状态 / 成分名 / 克数居中，只有占比列靠右；底部只有居中的「重新检测」，
     关闭只能用右上角 X；长中文名不换行错位；
   - 熔炉窗口本身**不再出现**杂质 / 催化剂摘要，只显示重量、温度、进度、耗电。
2. **0.7.8 通用主机与珠宝**：F9 → `give chips & jewels`，确认
   - 火力型 / 防御型 / 辅助型通用主机各占 **3×3**，能放进初级数据盒（20×10、`nk_chips` 标签）；
   - 心型 / 紫色 / 蓝色珠宝各占 **2×2**；
   - 图标不糊、不偏、不顶边，三种主机能一眼区分。
3. **0.6.40 研究树**：电话 → 金 → 「进入科技页面」→ 应打开「外缘区科技」窗口：
   左边节点详情，右边「电梯」两张卡片（海岸路线 1000 / 岩浆地带 5000），左下角显示信用点和外缘区恩惠；
   用调试面板 **+500 credits** 凑钱，解锁海岸路线后电梯应能去「海边」，再解锁岩浆地带后能去「岩浆地带」。
4. **0.6.39 名片窗口拖动**：双击名片 → 310×186 小窗；按住图片拖动应跟手、拖到屏幕边缘会停住；
   右上角 X / Esc 正常关闭。
5. **研究树接入仍未验证**：本 mod 的树已经接到窗口，但原版 `Content/upgrades/*.json` 仍是 0 节点；
   以后要接原版网络时再确认节点出现在研究页。
6. 气泡对话 / 自定义类别 / 可阅读物品已在 0.6.21–0.6.34 的实机轮次里确认过；
   以后再改这几个系统时需要回归。

**0.7 回退记录（2026-11-28）**：0.7.0/0.7.1（可选伴生层把 `RAPTURE_PART` 译成「莱彻零件」类型行）
从未进过游戏，属于未经验证的实验，已整体撤销：代码回到 0.6.18 提交 `1fedba8`，删除了
`Source/Kernel/Compat.cs` 和 `Patches/NikkePatchesMod.cs` 里的类型行补丁。回退前的完整快照在
`_dev\_archive\_removed-0.7\`（`Nikke-0.7.1-...-pre-rollback-snapshot.zip` + 两条 0.7 归档），
要恢复就解压覆盖回 `Nikke_mod\` 再跑 `Tools\build.ps1`。`dist\` 里的 0.7.0/0.7.1 压缩包已删除。

**仓库**：`main` → `https://github.com/Gipsy306/Nikke_mod.git`。
`origin/main` 已到 `22061ae`（0.6.39 + 本地化修正，2026-11-30 01:39 由用户推送）；
**本地从 0.6.40 起未提交**（0.6.40–0.7.9 全部改动都在工作区，最新本地提交是 `b20f41c 0.7.0:机器工厂`）。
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
    Systems\              ItemFactory, MachineFactory(+ModeMachineFactory 多配方
                          +EssenceMachineFactory 精炼机 +SmelterMachineFactory 熔炉),
                          CadmiumItems(神镉物品的组成/尺寸/生成),
                          LocationSystem, SurfaceScavenging,
                          VisitorFactory, VisitorSystem, BubbleDialogue(白天顾客气泡对话),
                          SaleRefusal(拒收), PhoneSystem(电话), TechSystem(自己的研究树),
                          QuestSystem(+LootSystem), EventSystem,
                          UpgradeSystem(+ScenarioSystem+FactionSystem), TooltipSystem
    UI\                   UiKit, UiTheme, DialogueWindow, JournalWindow, ShopWindow,
                          Documents, ImageViewerWindow(图片/名片查看器), PanelWindow,
                          SurfaceWindow(地面搜索), TechWindow(科技树), AnalyzerWindow(矿石成分分析仪),
                          Recorder, Toast
    Debug\                DevTools(调试面板) + ItemIdProbe / ShapeProbe / StockProbe
  Content\                ★ 你的内容：items(42) + machines(3) + docs(1) + visitors(7) + npcs(4)
                          + locations(1) + tech(1 树 / 4 节点) + archetypes(2) + factions(2) + shops(0)，共 63 条，嵌入 DLL
                          子目录只是分类（items/nk_material、items/nk_tool、visitors/Nikke…），id 仍全局唯一
  Templates\              复制起点：items/locations/npcs/visitors/quests/machines/
                          factions/shops + visitor-soldier-ow
  Textures\Items\         69 张，按分类分子目录（nk_material / nk_tool / nk_doc / nk_module / nk_machine /
                          nk_portrait / nk_container / nk_chip / nk_jewel）；游戏只扫顶层，`build.ps1` 部署时扁平化
  Textures\Paper\         15 张：电梯 / 荒漠 / 工业区 / 海边 / 岩浆的舞台背景 + 5 张缩略图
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

当前 **63 条定义**（`verify.ps1` 应输出 `Machines = 3` / `RESULT OK (total 63)`）：

| 类别 | id | 说明 |
| --- | --- | --- |
| items | `nk_core_dust` | 芯尘，JUNK + RARE，价值 200，2×2，图标 32×32 |
| items | `nk_broken_core` | 破碎核心，MATERIAL + RARE，价值 120，3×3，图标 48×48 |
| items | `nk_notebook` | 笔记本，DOCUMENT，价值 60，2×2，图标 32×32；`read: "nk_notebook"` → 双击**不消耗**、打开阅读窗口 |
| items | `nk_jin_card` | 黑金名片，DOCUMENT，价值 0，2×1；`showImage: "nk_jin_card_big"` → 双击打开 310×186 图片窗口（可拖动、X/Esc 关） |
| items | `nk_implant_material` | 可塑性植入材料，MATERIAL，价值 120，2×2；模组工厂的输入 |
| items | `nk_rapture_leg` | 莱彻肢体（腿部），MATERIAL，价值 180，2×4；精炼机提取 30 源质 / 600 进度（6 晚）；贴图为占位图 |
| items | `nk_combat_chip` | 战斗数据辑，MATERIAL，价值 220，2×1；标签 `nk_chips` |
| items | `nk_custom_key` | 自定密钥，MATERIAL，价值 480，2×2；标签 `nk_chips` |
| items | `nk_mainframe_firepower` | 火力型通用主机，MATERIAL，价值 800，3×3；标签 `nk_chips` |
| items | `nk_mainframe_defense` | 防御型通用主机，MATERIAL，价值 800，3×3；标签 `nk_chips` |
| items | `nk_mainframe_support` | 辅助型通用主机，MATERIAL，价值 800，3×3；标签 `nk_chips` |
| items | `nk_jewel_heart` | 心型珠宝，LUXURY_ITEM，价值 1200，2×2；标签 `nk_jewel` |
| items | `nk_jewel_purple` | 紫色珠宝，LUXURY_ITEM，价值 900，2×2；标签 `nk_jewel` |
| items | `nk_jewel_blue` | 蓝色珠宝，LUXURY_ITEM，价值 900，2×2；标签 `nk_jewel` |
| items | `nk_blue_crystal` | 蓝色水晶，LUXURY_ITEM，价值 2000，2×2；标签 `nk_jewel` + `nk_blue_crystal`；补给妮姬的低概率一次性货 |
| items | `nk_dust_box` | 初级芯尘盒，STORAGE，价值 600，3×3；`storage` 20×10，只收 `nk_core_dust` |
| items | `nk_data_box` | 初级数据盒，STORAGE，价值 750，3×3；`storage` 20×10，只收 `nk_chips` 标签 |
| items | `nk_module_box` | 模组箱子，STORAGE，价值 1200，3×3；`storage` 16×10，收 `nk_module` 或原版 `MODULE_TAG`（妮姬模组 + 原版模组） |
| items | `nk_module_thruster` | 模组推进器，MODULE，价值 260，2×1（32×16）；`module`：通用 / 性能 +10 / 效率 +5 / 品级 1；标签 `nk_module`（类别「妮姬模组」） |
| items | `nk_module_enhancer` | 模组高级增强器，MODULE，价值 650，2×2；`module`：通用 / 性能 +20 / 效率 +10 / 质量 +5 / 品级 2；标签 `nk_module`（类别「妮姬模组」） |
| items | `nk_module_translator` | 代码手册转译器，MODULE，价值 1800，**1×2（16×32）**；`module` 全 0，`translator: true`；相邻代码手册的 `translatorSource` 叠加为性能 / 效率 / 品质；标签 `nk_module` |
| items | `nk_manual_cooling` / `_electric` / `_burn` / `_armor` / `_wind` | 5 张代码手册，MODULE，2×2，价值 500，叠 1，`module` 全 0；标签 `nk_module` + `nk_manual`；`translatorSource`：水冷 效率 +3 / 品质 +1、电击 性能 +3 / 效率 +1、燃烧 性能 +4、铁甲 品质 +3、风压 性能 +2 / 效率 +2 |
| items | `nk_manual_burst_*` / `nk_manual_skill_*`（6 张） | 爆裂 / 技能手册 3–1 级，MATERIAL，2×2，价值 500，叠 1；标签 `nk_module` + `nk_manual`；不是代码手册，暂不能进模组舱（属占位） |
| items | `nk_cadmium_ore` | 神镉矿石，MATERIAL，价值按含镉量算，**可变质量 1 / 2 / 4 / 6kg → 1×1 / 2×1 / 2×2 / 3×2**；含量 5–75%，品质「优质 / 准优质 / 良品 / 低劣」（含量需后续检测工具） |
| items | `nk_cadmium_slag` | 神镉矿渣，MATERIAL，可回炉；质量 / 纯度存物品标签，尺寸随质量 |
| items | `nk_cadmium_ingot` | 神镉锭，MATERIAL，纯度 ≥85% 才出；等级「纯 / 战略级 / 工业级 / 民用级」，尺寸随质量 |
| items | `nk_cadmium_waste` | 熔渣废料，JUNK，价值 2，2×2；不能再熔炼 |
| items | `nk_cat_crystal` | 粉碎生长晶石，TOOL，2×2；催化剂 `nk_cat_crystal`，去脉石 20%/晚，**20 次** |
| items | `nk_cat_dung` | **活性中和剂**（id 仍是 `nk_cat_dung`），TOOL，2×2；去硫化物，10 次，中温最佳 |
| items | `nk_cat_worm` | **【锈蚀虫】**，TOOL，2×2；低温吃掉配重金属，**10 次** |
| items | `nk_cat_electrode` | 熔融电极，TOOL，2×2；按比例清所有杂质，**50 次** |
| items | `nk_cat_cryolite` | 冰晶石，TOOL，**2×3**；催化剂 `nk_cat_cryolite`，每晚耗电 −25%，不限次 |
| items | `nk_ore_analyzer` | 矿石成分分析仪，TOOL，**2×3**；`analyzer: true` → 拖到目标上或选中后点目标，只读这一份样品 / 这一台熔炉 |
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
| archetypes | `nk_black_queen` | 自定义顾客身份「黑道女王」：基线 `blackmarket`，`faction: FACTION_BLACK_QUEEN`，标签 `BLACK_QUEEN` + `SPEAKS_FORMAL`，默认收 `nk_module`；话事人基于它 |
| factions | `nk_nikke` | 框架自己的势力「妮姬」（日志 → 状态页显示关系条），用 `rep:nk_nikke` 读写；与上面的 `FACTION_NIKKE` 是两套 |
| factions | `nk_black_queen` | 势力「黑道女王部队」，`start: 0`；首领的话事人收模组时按成交额提升，科技第二挡需要 ≥ 30 |
| tech | `nk_tech_tree` | mod 自己的研究树「外缘区科技」（`Content/tech/nk_tech.json`），窗口 `TechWindow`；节点解锁存 `state.flag.tech.<id>`；电梯共用 `nk_icon_elevator`、职业共用 `nk_icon_manual_compiler` 图标 |
| tech | `nk_tech_coast` | 电梯 · 第一期「海岸路线」，1000，解锁后电梯可去海边（`flag:nk_unlock_coast`） |
| tech | `nk_tech_lava` | 电梯 · 第二期「岩浆地带」，5000，需先解锁 `nk_tech_coast`；解锁岩浆地带（`flag:nk_unlock_lava`） |
| tech | `nk_tech_manual1` | 职业 · 第一挡「模组手册编译师」，2500；`back:` 发放模组工厂 / energy_credit / 植入材料×3 / 金属锭×2 |
| tech | `nk_tech_manual2` | 职业 · 第二挡「模组手册编译师 · 高阶」，7500，需 `nk_tech_manual1` + `rep:nk_black_queen>=30`；再发一套设备 |
| visitors | `nk_bq_envoy` | 首领的话事人，`basedOn: nk_black_queen`，**常规 `trade` 意图（同时买卖）、无对话**；`if: flag:tech.nk_tech_manual1`，`minDay 1` + `cooldownDays 7`、`firstOfDay`；`stock`：模组工厂 ×1 / 可塑性植入材料 ×5 / 金属锭 ×3（外部柜台）；`buyTags: nk_module` + 两个模组 id；`refuseSaleTypes: MODULE` + `refuseSaleUnlessTags/Ids` 拒原版模组；`repFaction: nk_black_queen`（150 信用点 = 1 信任） |
| visitors | `nk_supply_nikke` | 补给妮姬（每日测试顾客）：`basedOn: nk_nikke`，`trade`，每天来；蓝水晶 5% + 5%/次、`once`；植入材料 1–3 个 / 45% / `chancePerEarned`；金属锭 1–2 个 / 60% + 妮姬好感 ≥ 10 时 +20%；她买东西会涨妮姬好感（200 信用点 = 1） |
| machines | `nk_module_factory` | **JSON 数据驱动**的多配方工厂（`Content/machines/nk_module_factory.json`），由 `ModeMachineFactory` 构建；3×3，电池 + 通用模组舱 + 8×4 输入 / 6×4 输出；双产物见下 |
| machines | `nk_essence_refinery` | **JSON 数据驱动**的芯尘精炼机（`Content/machines/nk_essence_refinery.json`），由 `EssenceMachineFactory` 构建；2×4，电池 + 模组舱 + 6×12 输入 / 6×4 输出 + 内部源质储罐 |
| machines | `nk_modular_smelter` | **JSON 数据驱动**的模组化熔炉（`Content/machines/nk_modular_smelter.json`），由 `SmelterMachineFactory` 构建；3×4，电池 + 6×6 输入 / 4×6 催化剂 / 6×10 输出 + 温度与炉料状态 |

**模组工厂（`Content/machines/nk_module_factory.json` + `ModeMachineFactory.cs`）**

| 项 | 值 |
| --- | --- |
| 电力 | 基础 10 / 周期，模块效率可降低；电池放电源格 |
| 区域 | 输入 8×4、输出 6×4；另有电源格、模块舱、便签格 |
| 速度 | 基础 100；推进器 300（3 晚），增强器 500（5 晚）；模块性能加成 |
| 推进器配方 | 1 可塑性植入材料 + 1 金属锭 → 2 模组推进器（逐件生成） |
| 增强器配方 | 2 可塑性植入材料 + 1 金属锭 → 1 模组高级增强器 |
| 失败产物 | 1 废金属（`scrap_metal`） |
| 失败率 | 推进器基础 20% − 质量；增强器基础 55% − 质量×2；上限 95%，下限 0 / 10% |
| 断电 | 进度冻结，每次断电 +15% 失败率（本次生产累计，上限 +60%）；恢复供电后继续 |
| 切换 | 窗口单选；生产中锁定，切回开工时的产物；配方/质量在开工时快照进 `NK_FACTORY_RUN_*` 标签 |
| 模块锁定 | 开工后 `LockModuleInv` 锁住模组舱，完成时解锁；读档时若仍在生产会重新锁 |
| 说明书 | Note 面板里的原版 postit（窗口打开时放入），悬停显示电力/配方/切换/质量/断电/失败规则 |
| 存档标签 | `NK_FACTORY_MODE_INT` / `NK_FACTORY_RUN_MODE_INT` / `NK_FACTORY_RUN_QUALITY_INT` / `NK_FACTORY_BLACKOUT_INT` |

**芯尘精炼机（`Content/machines/nk_essence_refinery.json` + `EssenceMachineFactory.cs`）**

| 项 | 值 |
| --- | --- |
| 电力 / 速度 | 30 / 周期（高耗电）；基础速度 100；破碎核心/芯尘 200（2 晚），腿部 600（6 晚），合成 200（2 晚） |
| 输入 / 输出 | 6×12 / 6×4；另有电源格、模块舱、便签格 |
| 储量 | 初始 200；每个金属锭自动 +100（放入即消耗），上限 500；溢出直接损失 |
| 提取 | 破碎核心 → 50 源质（2 晚）；芯尘 → 25 源质（2 晚）；莱彻肢体 → 30 源质（6 晚）；质量加成 `amount × quality / 400`（100 质量 ≈ +25%） |
| 合成 | 40 源质 + 1 可塑性植入材料 → 1 芯尘（2 晚） |
| 模式 | 提取 / 合成两个单选；运行中的这一轮按开工时的模式结算 |
| 存档标签 | `NK_ESSENCE_INT` / `NK_ESSENCE_CAP_INT` / `NK_ESSENCE_MODE_INT` / `NK_ESSENCE_RUN_MODE_INT` / `NK_ESSENCE_PENDING_INT` |
| 贴图 | 2×4（32×64）：`nk_essence_refinery` 待机、`nk_essence_refinery_on` 运行/暂停 |

**模组化熔炉（`Content/machines/nk_modular_smelter.json` + `SmelterMachineFactory.cs`）**

| 项 | 值 |
| --- | --- |
| 尺寸 / 区域 | 机器 3×4；输入 6×6、催化剂 4×6、输出 6×10；另有电源格、便签格；**无模组舱** |
| 炉料 | 神镉矿石 / 神镉矿渣（`smeltable`）+ 金属锭配重（`ballast`，每锭 1kg）；一炉 **5–10kg**，够重且有电当晚自动开炉；**开炉后只锁输入区** |
| 温度 | 高温 60 电 / 进度 +3 / 去脉石 25%；中温 45 / +2 / 15%；低温 30 / +1 / 8%；白天在控制格选，决定当晚 |
| 进度 | 炉料质量达标后累计到 10 自动出炉；断电那晚不涨进度，并把已去脉石的 20% 回流 |
| 催化剂 | **运行中可取出/换入**，当晚只结算炉里现有的。粉碎生长晶石（脉石 −20%/晚，温度无关，20 次）、活性中和剂（硫化物 −25/40/15%，10 次）、【锈蚀虫】（低温把配重金属清零，10 次）、熔融电极（所有杂质按 20/12/6% 等比清除，50 次）、**冰晶石（耗电 −25%/块，叠加上限 −75%，不限次）** |
| 结算 | 神镉占比 ≥85% → 神镉锭（纯 ≥96 / 战略级 ≥92 / 工业级 ≥88 / 民用级 ≥85）；25–85% → 神镉矿渣（可再炼）；<25% → 熔渣废料 |
| 尺寸 | 矿石按 1×1 / 2×1 / 2×2 / 3×2 = 1 / 2 / 4 / 6kg；锭与矿渣按质量 ≤1.5 / ≤2.5 / ≤4.5 / ≤10kg 取 1×1–3×2；废料固定 2×2 |
| 窗口 | 只显示温度 / 进度 / 炉内重量 / 实际耗电；**不显示杂质与催化剂摘要**，成分要用分析仪读 |
| 输出 | 输出区满时结果暂存炉内（`NK_SMELTER_PENDING_INT`），取出后自动落料 |
| 存档标签 | 机器：`NK_SMELTER_TEMP_INT` / `NK_SMELTER_PROGRESS_INT` / `NK_SMELTER_PENDING_INT` / `NK_SMELTER_CD_G_INT` / `NK_SMELTER_GANGUE_G_INT` / `NK_SMELTER_GANGUE0_G_INT` / `NK_SMELTER_SULFIDE_G_INT` / `NK_SMELTER_RADIO_G_INT` / `NK_SMELTER_PRECIOUS_G_INT` / `NK_SMELTER_METAL_G_INT` / `NK_SMELTER_SPRITE_INT` / `NK_SMELTER_CYCLE_DAY_INT` |
| 物品标签 | 神镉类物品：`NK_CD_CD_G_INT` / `NK_CD_GANGUE_G_INT` / `NK_CD_SULFIDE_G_INT` / `NK_CD_RADIO_G_INT` / `NK_CD_PRECIOUS_G_INT` / `NK_CD_METAL_G_INT` / `NK_CD_MASS_G_INT` / `NK_CD_PURITY_INT`；催化剂：`nk_catalyst` + `nk_cat_*` + `NK_CATALYST_USES_INT`（-1 = 不限次） |
| 贴图 | 3×4（48×64）三态**正式素材**：`nk_modular_smelter` 待机 / `_on` 运行（绿灯高亮）/ `_broken` 断电（红灯）；矿石 / 矿渣 / 锭各有 1×1 / 2×1 / 2×2 / 3×2 四张**正式素材**（矿渣用一张图派生）；分析仪 **2×3（32×48）正式素材**；废料 32×32、5 种催化剂仍是占位图 |

**神镉矿石的组成模型**（`CadmiumItems`）：每块矿按质量与含量算出克数，剩余质量按 `gangue 70 / sulfide 20 / radio 3 / precious 7`
拆成杂质，全部存进物品标签。冶炼时脉石由炉温与晶石去除，硫化物靠活性中和剂，放射性 / 贵金属只有熔融电极能清，
配重金属由【锈蚀虫】在低温清除——这是「先配重凑够 5kg，再低温放虫、高温提纯」这条玩法的来源。

**矿石成分分析仪**（`nk_ore_analyzer` + `AnalyzerWindow.cs`）：单目标工具，双击本身只显示用法。
- 交互：把分析仪**拖到**神镉矿石 / 矿渣 / 锭 / 废料或 `nk_modular_smelter` 上，
  或**选中分析仪后再点击**目标，或**放进工具箱用 1-9 装备后点击**目标；
  三条路径都走游戏的 item-target 回调
  （`mayThisTargetItemFunc` / `canThisTargetItemFunc` / `onThisTargetItemFunc`，见 `ItemFactory.WireActivation`）。
  分析仪是 `TOOL` 类型并带 `TOOLBOX_ITEM_TAG`，所以原版工具箱热键可以直接装备它；
  另设 `canUseOutsideCombat` + `CAN_USE_ON_NON_OWNED_TAG`，基地里已放置的熔炉也能当目标。
- 读取：样品用 `CadmiumItems.Read`，熔炉用 `SmelterMachineFactory.Inspect`；
  窗口是独立读数界面，三列：成分（居中）/ 克数（居中）/ 占比（右对齐），
  标题、目标名、状态、汇总行都居中；底部只有居中的「重新检测」，关闭靠窗口右上角 X。
  矿石显示品质、锭显示等级、熔炉显示状态 / 温度 / 进度与炉内成分；只读，不消耗分析仪、不改动目标。

**冰晶石**（`nk_cat_cryolite`）：`smelter.catalysts` 里 `mode: "power"`，
`values` 按温度给减耗百分比（现在三档都是 25）；`EffectivePower` 每晚把炉内所有 power 催化剂的百分比相加（上限 75%），
再改写机器的 `machinery_drawn_power`，所以电池扣除、状态行与工具提示都按实际耗电走。运行中取出冰晶石，下一晚立即恢复全价。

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
| `Textures\Items\nk_material\nk_core_dust.png` | 物品图标（2×2 占格） |
| `Textures\Items\nk_material\nk_broken_core.png` | 物品图标（3×3 占格） |
| `Textures\Items\nk_portrait\nk_idoll_ocean_portrait.png` | iDoll海立绘 1024×1024，`scale 0.48` / `pivotY 0.88` |
| `Textures\Items\nk_portrait\nk_soldier_ow_portrait.png` | 士兵 OW 立绘 1024×1024，`scale 0.48` / `pivotY 0.88` |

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
state.flag.tech.nk_tech_manual1 / _manual2   职业两挡（NPC 排期也读它）
state.rep.nk_black_queen     黑道女王部队信任（0..100，第二挡门槛 30）
state.flag.nk_jin_card       已拿到金的名片（电话联系人会出现）
state.flag.nk_jin_called     金的首次电话介绍已播放（之后直开科技树）
visitor.<visitorId>.met      白天访客来过
visitor.<visitorId>.day      上次到访日（存 day+1，0 = 从未）
visitor.<visitorId>.visits   到访次数
visitor.<visitorId>.earned   顾客卖货累计收入（chancePerEarned 用）
visitor.<visitorId>.stock.<itemId>.sold  一次性库存已售出（once）
```

机器物品自己的标签（随物品存档，不在 `state.` 下）：

```
NK_FACTORY_MODE_INT          窗口选中的产物（0 推进器 / 1 增强器）
NK_FACTORY_RUN_MODE_INT      本次生产锁定的产物（开工时快照）
NK_FACTORY_RUN_QUALITY_INT   本次生产的模组质量快照
NK_FACTORY_BLACKOUT_INT      本次生产累计的断电次数
NK_ESSENCE_INT               精炼机储罐当前源质
NK_ESSENCE_CAP_INT           精炼机储罐容量（金属锭升级后）
NK_ESSENCE_MODE_INT          精炼机窗口模式（0 提取 / 1 合成）
NK_ESSENCE_RUN_MODE_INT      本炉锁定的模式
NK_ESSENCE_PENDING_INT       本炉待入库的源质
NK_SMELTER_TEMP_INT          熔炉当前温度（0 高温 / 1 中温 / 2 低温）
NK_SMELTER_PROGRESS_INT      熔炉进度 0..10
NK_SMELTER_PENDING_INT       待落料结果（0 无 / 1 锭 / 2 矿渣 / 3 废料）
NK_SMELTER_*_G_INT           炉内各成分的克数（CD / 脉石 / 脉石初始 / 硫化物 / 放射性 / 贵金属 / 配重金属）
NK_SMELTER_CYCLE_DAY_INT     最后一次推进的绝对天数
NK_CD_*_G_INT                神镉物品自身的组成（矿石 / 矿渣 / 锭都带）
NK_CATALYST_USES_INT         催化剂剩余次数（-1 不限次）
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
| 38 | 游戏里版本号/文档还是旧版 | 先跑 `build.ps1` 再跑改版本号的脚本（`release_0xx.py`），`Mods\Nikke\manifest.xml` 停在上一版 | **改完版本号/README 后再跑一次 `build.ps1`**；部署不看时间戳，只照脚本顺序覆盖 |
| 39 | 熔炉不开工 / 一晚上推进两次 | 炉料 <5kg 或没电时本来就不该开；同一晚重复推进会把进度和催化剂次数吃掉 | 开工条件 = 炉料 5–10kg + `MachineHelper.CanPower`；每个 `onCycleEnd` 都用 `NK_SMELTER_CYCLE_DAY_INT` 挡当天第二次 |
| 40 | 熔炉结果出不来 | 输出区满时结果先存 `NK_SMELTER_PENDING_INT`，不是丢弃；但窗口不开就没人重试 | 窗口 `openCallback`、输出格移除回调、每晚 cycle 都会重试落料；改代码时别删这三处 |
| 41 | 读档后熔炉的输入区没锁 | 锁是运行期状态，`LockInv` 不随存档恢复 | `Build()` 里按 `MACHINE_STATE_TAG` 重新 `ApplyLockState`；运行中读档也要锁住输入区（催化剂格**不要**锁，玩家要能中途取） |
| 42 | 分析仪只看到背包里的矿、看不到基地里的熔炉 | 基地里的机器不在 `EmporiumEntry` 的背包列表里 | 用 `GameMaster.current.raidManager.GetAllGameItemExcludeOnShip()` 再按 id 过滤，和背包列表合并去重 |
| 43 | 职业设备包发到背包而不是柜台 | `give:` / `place:` 走背包或前台 | 用 `back:`（`ModHelper.MoveItemToBackCounter`）；满时自动回背包 |
| 44 | 老存档里的模组新访客不收 | 给物品新增的 `nk_module` 标签只影响新生成的实例 | 访客同时写 `buyIds`（推进器 / 增强器），标签只作为未来模组的兜底 |
| 45 | 科技节点信任够了却买不了 | 只写了 `requireIf`，没检查 `requireText`，或门槛写成了不存在的势力 | `requireIf` 用 `rep:<faction> >= N`；`ContentDb` 会检查 `RequireIf` 必须配 `RequireText` |

---

## 9. 扩展配方（复制即可）

| 想加 | 去哪里 | 必需 | 记得 |
| --- | --- | --- | --- |
| 物品 | `Content/items/<category>/*.json` | `id` `type` | 分类：`nk_material` / `nk_doc` / `nk_module` / `nk_food` / `nk_tool`；贴图 `Textures/Items/<category>/<id>.png`（构建扁平化）；CSV `item.<id>.name` |
| 机器 | `Content/machines/*.json` | `inputs` `outputs` | 输入输出不要同 id；`onCraft` 可跑效果 |
| **多配方机器** | `Content/machines/*.json` | `modes` | 每个 mode 写 `inputs`/`outputs`/`baseFailChance`/`minFailChance`/`qualityReduction`/`failOutput`；窗口、断电、模组锁定由 `ModeMachineFactory` 统一处理 |
| **熔炉催化剂** | `Content/items/nk_tool/*.json` | `catalyst: {kind, uses}` | 物品带 `nk_catalyst` + `kind` 标签；机器 `smelter.catalysts` 用同一个 `tag` 配 `mode`（gangue / sulfide / metal / purity / power）与 `values`（按 temp 顺序）；运行中可取出 |
| **分析仪类工具** | `Content/items/nk_tool/*.json` | `"analyzer": true` | 双击只显示用法；拖到目标 / 选中后点目标 → `AnalyzerWindow.OpenTarget`。目标类型判断在 `AnalyzerWindow.CanAnalyze`，新增可检测目标改那里 |
| **新的神镉类物品** | `Content/items/nk_material/*.json` | `id` `type` | 组成用 `CadmiumItems.Write` 存标签；尺寸取 `nk_<id>_<w>x<h>.png`（1×1 用 `nk_<id>.png`） |
| 手写机器 | `Source/Systems/YourMachine.cs` + `MachineFactory.RegisterCustom` | — | 只有 JSON 表达不了的行为才写 C# |
| 夜间地点 | `Content/locations/*.json` | `id` `name` | `actions` 五选一；`background` 决定舞台图 |
| **夜间背景** | `Textures/Paper/<key>.jpg` | 1920×1080 | 地点写 `"background": "<key>"`；不写 = 纯黑 |
| 夜间 NPC | `Content/npcs/*.json` + `location` | `location` `entry` | 同名节点 = 条件变体（按顺序取第一个满足 `if` 的） |
| **白天访客** | `Content/visitors/*.json` | `basedOn` | 对话 NPC 的 `location` 必须为 `""`；`intent: "trade"` = 同时买卖（底层 `SELLNBUY`），`sellNoBuy` 真不买 |
| **自定义身份** | `Content/archetypes/*.json` | `id` `basedOn` | `basedOn` 必须是原版十种原型之一；访客写 `"basedOn": "<archetype id>"`；`faction` 可自造，声望系统会忽略未知阵营 |
| **物品类别标签** | 物品 `tags` + CSV `type_<tag>` | — | 例：`nk_rapture_part` → 「莱彻零件」、`nk_module` → 「妮姬模组」；有伴生层走类型 chip，无伴生层由 `TooltipSystem` 追加一行 |
| **特殊顾客对话** | `Content/npcs/*.json` + `"dialogue"` | `kind: special` | 默认 `ui: "bubbles"`：顾客气泡 + 下方选项气泡；`"ui": "window"` 回退大窗口 |
| **选项写法** | 上者 `choices` | `text` `next` | 选项文本 = 点下去玩家自己说的那句；`next` 是顾客的回应节点；`if` 不成立/`once` 已选就不出现 |
| **免费给货** | 对话节点 | `onEnter: ["place:nk_broken_core"]` | 物品按「玩家所有」摆上柜台，直接拿不用买 |
| **免费给到柜台内部** | 科技/对话 effects | `back:nk_item,3` | 玩家所有物品直接进**后柜台**；后柜台满则退回背包，不会消失（职业设备包用的就是这个） |
| **职业/信任门槛** | 科技节点 JSON | `requireIf` + `requireText` | 例如 `"requireIf": "rep:nk_black_queen>=30"`；条件不满足时按钮显示 `requireText` 且不可点 |
| **携带概率/数量** | 访客 `stock[]` | `chance` `countMin` `countMax` | 概率 0–100；`chancePerVisit` / `chancePerRep` / `chancePerEarned` / `chanceIf`+`chanceBonus` 叠加，`maxChance` 封顶；`once` 卖出一次后永久消失 |
| **卖货涨信任** | 访客 JSON | `repFaction` + `repPerValue` | 访客收玩家东西时按成交额加势力信任（200 = 每 200 信用点 +1）；成交时弹 Toast |
| **记住选择** | 选项 `effects` | `text:ow_last,A` | 台词里用 `{text:ow_last}` 复述（0.6.21 起） |
| **可阅读物品** | `Content/items/<category>/*.json` | `"read": "<docId>"` | 双击打开 `Content/docs/<docId>.json` 的阅读窗口，**不消耗**物品；`onUse` 仍会执行但不删除 |
| **拒收某件货** | 访客 JSON | `refuseSaleIds` / `refuseSaleTags` + `refuseSaleText` | 玩家把它放上售卖柜台就锁交易并弹顾客气泡；拿回去自动恢复 |
| **说完就走** | 对话节点 | `"leave": true` | 只对没有 `choices` 的终点节点生效；走原版 `DismissCurrentClient(false,true,true)`，玩家所有物品会留下 |
| **顾客外观** | `Textures/Items/nk_portrait/<id>.png` | 1:2 比例 | 或 `"sprite": "别的文件名"`；`scale` / `pivotY` 调大小与头位 |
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
4. **0.6.39–0.7.8 基本都待实机**：名片拖动、研究树、电话修复、受伤判定、笔记本图标、两台机器、
   储物盒 / 数据芯片、通用主机与珠宝都只过了构建与解析（实机只确认到 0.7.7 的注册日志）。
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
11. **内容规模**：7 位访客 / 4 段 NPC 对话 / 42 个物品 / 3 台 JSON 机器 / 1 个地点 / 1 棵科技树（4 节点）；
    士兵 OW 的台词仍带「测试」字样，等世界观定稿再替换。
12. **`day` 语义**：`day:` 条件是日历日；访客 `minDay` / `startNight` 是绝对天数
    （`StoreStation.GetDayCounter()`），写条件时别混。
13. **没有 `en.csv`**：`validate.ps1` 会警告（英文回退缺失时退回 JSON 原文）。
14. **`dist\` 只到 0.6.21**：0.6.22 起没有再打包（含 0.7.10）；发工坊前跑 `Tools\package.ps1`。
15. **仓库已推送**：`origin/main` = `22061ae`（0.6.39）；0.6.40–0.8.6 尚未提交（用户自己提交）。沙箱内仍不能 push（见第 2 节）。
16. **模组工厂待调**：失败率、断电惩罚、进度现在都在 `Content/machines/nk_module_factory.json` 里，直接改 JSON；
    机器三态图已换成正式美术（`nk_module_factory` / `_on` / `_broken`，均 48×48）。
17. **0.7.9–0.7.11 熔炉待实机 + 待补**：
    - 熔炉的进度 / 断电 / 催化剂次数 / 可取出 / 降耗电 / 分析仪单目标检测都只过了构建与解析，**还没进过游戏**；
    - **神镉矿石目前只能调试面板发放**（掉落 / 商店 / 访客收购都还没接）；
    - 分析仪窗口用 `CustomUIBuilder` 的三列行布局，没做过实机排版（固定列宽 / 中文换行可能要在实机里调）；
    工具箱 1-9 的装备/点击也只在代码层确认过，实机要试一次；
    - 分析仪的「拖到目标 / 选中后点目标」依赖游戏 item-target 回调，实机要确认两条路径都能弹窗；
    - 熔炉暂不开放模组舱（`modules: false`），要做「模块提升熔炼」再打开并接 `quality`；
    - 数值（耗电 60/45/30、催化剂 20 / 10 / 10 / 50 次、85% 出锭、冰晶石 25%）都写在 `nk_modular_smelter.json`，先按这份跑一炉再调。
18. **可变属性物品**：矿石 / 矿渣 / 锭 / 废料的质量与组成存在**物品标签**里（`NK_CD_*`），
    名字里带品质与重量、贴图按质量切换；不要给它们加 `stack`，也不要用固定 id 代表不同品质。
19. **检测与 UI 的分工**：熔炉窗口只给重量 / 温度 / 进度 / 耗电；杂质与催化剂信息故意不给，
    由 `AnalyzerWindow` 读炉内标签（`NK_SMELTER_*_G_INT`）。改熔炉 UI 时别把杂质又显示回去。
20. **0.8.0–0.8.3 职业 / 访客待实机**：
    - 职业两挡、设备包、后柜台、话事人买卖、拒收、信任增长、第二挡门槛都只过了构建与解析，**没进过游戏**；
    - **7500 档的奖励是第二套设备**（作者没另说奖励，按「每挡一套」实现）；如果只想要一挡，删掉 `nk_tech_manual2` 的 `back:` 效果即可；
    - 信任增长：`repPerValue: 150`（每 150 信用点 +1），第二挡门槛 `rep:nk_black_queen>=30`，都在 `nk_bq_envoy.json` / `nk_tech.json` 里可调；
    - `energy_credit` 只是从游戏资源里搜索到了字符串，**没有实机确认它是电池**；设备包里没出现它的话，换成本机实际电池 id；
    - **同一人买卖**依赖 `trade` 意图（底层 `SELLNBUY` 的 `ResolveMode`）：选中她柜台上的非玩家货 → 卖货界面，选中自己柜台上她能收的模组 → 收货界面；实机若切不过去，退回「两个访客定义」方案；
    - `sellNoBuy` 现在会清空收购列表（真的不买）；要同时买卖请写 `trade`；
    - 新 archetype `nk_black_queen`（黑道女王）已建，话事人基于它；`nk_module` 现在有中文类别「妮姬模组」（CSV `type_nk_module` / `ui.tooltip.nk_module`）；
    - 拒收规则是「MODULE 类型 + 不含 `nk_module` 标签/两个模组 id」——拒的是**原版 MODULE**，现有的推进器/增强器（`nk_module`）照收；
    - 新增势力「黑道女王部队」的信任条只在状态页显示，原版讨价还价面板显示的是原版犯罪声望，两者不互通；
    - **0.8.3 携带逻辑**：`chance` / `countMin`~`countMax` / `once` / `chancePerVisit` / `chancePerRep` / `chancePerEarned` / `chanceIf` 只在构建层验证，**没进过游戏**；
      补给妮姬每天来、蓝水晶 5% 起每次 +5%、卖出一次后 `visitor.nk_supply_nikke.stock.nk_blue_crystal.sold` 置位；
      蓝水晶图标是代码占位图（`_dev/art/import_supply_nikke_art.py`）。
21. **0.8.4 手册属性是占位（0.8.6 部分落地）**：11 张手册的价值 / 叠 1 / 标签 `nk_module` + `nk_manual` 不变；
    5 张代码手册在 0.8.6 改成 MODULE + `module` 全 0，并带 `translatorSource`；爆裂 / 技能 1–3 级仍是 MATERIAL，
    没有 `read`、没有 `module` 块、也没有配方；等后续玩法再分别填阅读正文 / 用途。
    因为它们带 `nk_module`，话事人会按「妮姬模组」收购；如果不想让她收，把手册标签换成 `nk_manual` 并从她的 `buyTags` 移除。
    图标导入脚本：`_dev/art/import_module_manuals.py`，物品 JSON 生成脚本：`_dev/art/make_manual_items.py`。
22. **0.8.5 模组箱子**：`nk_module_box` 只是 `storage` 数据驱动，没有新增 C#；
    16×10、价值 1200、3×3。过滤器 `tags: ["nk_module", "MODULE_TAG"]` 按「或」匹配，所以
    妮姬模组（推进器 / 增强器 / 11 张手册）和原版模组都能放。箱子自身没有 `nk_module` 标签，
    话事人不会把它当模组收走。若以后只收真正的模组、不收手册，把 `tags` 换成两个模组 id 的 `items` 即可。
23. **0.8.6 代码手册转译器**：`nk_module_translator` 是 1×2、`module` 全 0、`translator: true`；
    相邻扫描用游戏自带的 `GameItem.GetAdjacentGameItemsWithTouchingSides()`（共用边才算，斜角不算），
    每张手册只算一次；`TranslatorModule` 把 `translatorSource` 求和后写回自身的
    `BONUS_PERCENTAGE_*` 与 `TEMP_PERCENTAGE_*`，游戏随后照常算机器总加成。
    只有本 mod 的三台机器在增删 / 生产周期前调用 `RecomputeAll`；原版机器没有这个重算点，转译器放在原版机器里
    只会保持 0（要支持就得给伴生层加 Harmony，先不做）。
    5 张代码手册的数值都在各自 JSON 的 `translatorSource` 里，改数值不需要动 C#；加第 6 种代码手册也一样。
24. **0.9.0 科技面板构图**：`TechWindow` 顶部常量控制基础布局：
    `InfoWidth`（左栏 400）、`PanelHeight`（600）、`IconSize`（75）、`SlotWidth`（=IconSize）、
    `PricePlateWidth/Height`（42/16）、`SlotOverlap`（价格牌上沿压住图标 4px）、`TabWidth`（190）、
    `PanelColumns`（3，紧凑分类默认）。
    - 左栏：标题 / 分类副标题 / 正文 → 弹性空白 → 钱包框 → 通栏按钮；
    - 右栏：`BuildTabBar`（JSON tabs 的真实按钮，选中青色）→ 滚动区 → JSON sections；
    - section：`featured` 通栏、`compact` 定宽按 `RightWidth` 横向排列；`columns` 0 = `AutoColumns`；
    - 卡片：`BuildSlot` 图标 + 价格牌；空槽 `BuildEmptySlot` 用 75×87 深色块补齐；
    - 配色：`InfoTint` / `GridTint` / `CategoryTints` / `TabTint` / `PlateCream` / `PlateRed`；
    - 价格牌状态由 `PricePlateColor` / `PricePlateTextColor` 决定；
    - `Tint` 会染面板内所有 Image（没有 Image 就补一个纯色），`Align` / `ScaleFont` 直接改 TMP；
    - 依赖线（原版卡片之间的连线）未做；要做得自己画细线或用图片拼接。
25. **0.9.0 JSON 科技布局**：`TechDef.Tabs` / `TechTabDef` / `TechSectionDef`。
    - `tabs[]`：`id` / `title` / `sections[]`；标签按钮按数组顺序，点击切页（`_selectedTab`）。
    - `sections[]`：`id` / `title` / `style`（featured|compact）/ `columns` / `category` / `nodes` / `tint`。
    - `nodes` 优先于 `category`；显式列表可重复节点、可调顺序；`category` 自动按 `order` 排序。
    - 不写 `tabs` → `LegacyTab`：一个「基础」+ 每个 category 一个 section，第一个 featured。
    - 未引用节点 → `AppendUnreferenced` 加到第一个 tab 的「其他」，并 warning。
    - 未知节点 id → `WarnUnknownSectionNode` 只警告一次；空 section 跳过。

---

## 11. 新会话接手清单

1. 读本文件 → `README.md` → 写内容读 `Docs/08`，写系统读 `Docs/03`。
2. `powershell -File Tools\verify.ps1` 应输出 `Machines = 3` / `total 63` / `RESULT OK`（默认路径已修）。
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

**0.8.4 快照**：`_dev\_archive\Nikke-0.8.4-20261202-164517-0_8_4-module-manuals.zip`（约 14.3 MB）。
之前的 `Nikke-0.8.3-*-0_8_3-stock-chance.zip` 等仍保留（脚本只修剪到最近 10 个）。
发布前或大改前跑一次，就有可回滚的快照。

---

## 13. 0.7.0 机器模块小结

**架构**：`Content/machines/*.json` → `MachineFactory`（发现 `modes`）→ `ModeMachineFactory`
（窗口 / 进度 / 断电 / 模块锁 / 失败判定）。

**纯 JSON 可调**：`power`、`speed`、`progress`、`inputWidth/Height`、`outputWidth/Height`、
`sprite` / `spriteWorking` / `spriteBroken`、`blackoutPenalty` / `blackoutPenaltyMax`、
`failOutput`、`manualName` / `manualText`、每个 mode 的 `inputs` / `outputs` /
`baseFailChance` / `minFailChance` / `qualityReduction` / `failOutput` / **`progress`**
（本模组：推进器 300 = 3 晚，增强器 500 = 5 晚）。

**运行时行为**：开工快照 mode + 模块质量并锁模块舱；断电冻结进度并累计失败率；
成功产出 mode.outputs，失败产出 failOutput；完成后解锁并回到待机贴图。

**做下一台机器**：复制 `Content/machines/nk_module_factory.json`，改 `id`、配方、数值、
贴图名；物品/贴图按 `Textures/README.md` 的留白规则出图即可，不需要改 C#。

**回归测试清单**：待机/运行/断电三态贴图；模式单选与生产中锁定；推进器 2 件；
失败废金属；产物可拿起且不显示「未拥有」；说明书悬停；模块舱生产锁定/完成解锁。

---

## 14. 0.7.2 芯尘精炼机小结

**数据**：`Content/machines/nk_essence_refinery.json` 的 `essence` 块（容量、升级、提取表、
合成消耗/产物、质量系数、模式标签）；代码在 `EssenceMachineFactory.cs`。

**运行时**：储罐/容量/模式存机器标签（`NK_ESSENCE_*`）；提取时消耗零件、开工时快照质量，
完成才入库并裁掉溢出；合成在开工时扣源质+材料，完成产出芯尘；金属锭放入输入格立即消耗并扩容。

**边界**：输入 6×12、输出 6×4；容量 200 → 500；破碎核心 50/200（2 晚）、芯尘 25/200（2 晚）、
莱彻肢体 30/600（6 晚）；合成 200（2 晚）；100 质量 ≈ +25% 提取；高耗电 30/周期。

**下一台储罐机器**：复制 JSON 改 `essence` 数值与贴图即可；只有新机制才需要动 C#。

---

## 15. 0.7.5–0.8.5 储物容器小结

**数据**：`ItemDef.storage`（`width` / `height` / `items` / `tags`），例：
`Content/items/nk_container/nk_dust_box.json`（20×10，只收 `nk_core_dust`）、
`nk_data_box.json`（20×10，只收 `nk_chips` 标签）、
`nk_module_box.json`（16×10，收 `nk_module` 或原版 `MODULE_TAG`）。
（0.7.5 初版记录为 8×6 / 10×6，当前 JSON 已调到 20×10；以 JSON 为准。）

**实现**：`ItemFactory.InitStorage` 建 `PixelWindow` + `GameGridInventory`，
再用 `ContainerHelper.InitContainerItem` 设置容器标签/过滤器；双击物品打开，内容随箱子存档。
`items` 与 `tags` 是「并集」；`tags` 可以直接写游戏自己的标签常量（`MODULE_TAG` 就是原版模组的标签），
所以内容层不用改 C# 就能和原版物品互通。

**数据芯片**：`nk_chip` 分类，标签 `nk_chips`；战斗数据辑 2×1、自定密钥 2×2。

**下一只箱子**：复制容器 JSON，改尺寸和 `items`/`tags`，贴图放 `Textures/Items/nk_container/`。

---

## 16. 0.7.9 模组化熔炉小结

**数据**：`Content/machines/nk_modular_smelter.json` 的 `smelter` 块（温度表 / 炉料质量 / 矿石含量与杂质比例 /
尺寸表 / 结果阈值与分级 / 催化剂表 / 价值系数）；物品侧 4 个 `catalyst` 块（`kind` + `uses`）。

**代码**：
- `MachineFactory` 识别 `def.Smelter` → `SmelterMachineFactory.Build`（窗口 / 温度单选 / 每晚推进 / 断电回流 /
  催化剂结算 / 结果落料 / 存档恢复 / 只读 `Inspect`）。
- `CadmiumItems`：组成的读写、矿石生成、矿渣 / 锭 / 废料的命名与尺寸、克数格式化。
- `ItemFactory.InitCatalyst`：给催化剂打 `nk_catalyst` + `kind` 标签并写次数（-1 = 无限）；
  `ItemDef.Analyzer` 走 `AnalyzerWindow`（双击打开，不改动物品）。
- `AnalyzerWindow`：`CustomUIBuilder` 文本窗口，样品来自背包、熔炉来自 `RaidManager` 的基地物品列表。

**运行时**：炉料够 5–10kg 且有电 → 当晚开工；每晚按温度去脉石、跑催化剂、加进度；
进度满 10 后按神镉占比出锭 / 矿渣 / 废料；输出区满则暂存。
催化剂格**运行中不锁**，每晚开始前用炉里现有的催化剂重算耗电（冰晶石）与杂质处理。

**加一件新催化剂**：写一个 `catalyst: { kind: "nk_cat_x", uses: N }` 的物品，
再在机器 JSON 的 `smelter.catalysts` 里加
`{ tag: "nk_cat_x", mode: "gangue|sulfide|metal|purity|power", values: [高,中,低] }`，不需要改 C#。
`power` 模式只影响耗电（多块叠加、上限 75%），不改成分。

**加一种新的可熔物 / 配重**：`smelter.smeltable` 或 `smelter.ballast` 里加 id；配重要写每单位克数。
成分不同（例如以后的钛金）时，给物品写自己的 `NK_CD_*` 标签，或在 `CadmiumItems.Read` 里加一条分支。

**数值参考**（离线模拟，`_dev/art/sim_smelter.py`，一炉 6kg、4 晚高温）：

| 炉料 | 催化剂 | 最终纯度 | 结果 |
| --- | --- | --- | --- |
| 75% 矿 | 无 | 85.2% | 民用级锭（刚好过线） |
| 60% 矿 | 晶石 + 活性中和剂 | 85.5% | 民用级锭 |
| 60% 矿 | 晶石 + 活性中和剂 + 电极 | 93.4% | 战略级锭 |
| 40% 矿 | 三种一起 | 86.4% | 民用级锭 |
| 60% 矿 + 2kg 金属锭 | 不用锈蚀虫 | 77.0% | 矿渣 |
| 60% 矿 + 2kg 金属锭 | **1 晚低温放锈蚀虫** + 3 晚高温 | 91.6% | 战略级锭 |

这组数字说明「配重要靠低温锈蚀虫清掉，再靠高温 + 电极拉纯度」是成立的；
要调难度就改 `nk_modular_smelter.json` 里的温度去脉石率、催化剂百分比、含量区间与 `ingotMin`。

---

## 17. 0.8.6 代码手册转译器小结

**数据**：`ItemDef.translator`（bool）与 `ItemDef.translatorSource`（`performance` / `efficiency` / `quality`）。
代码手册 JSON 例：

```json
"module": { "type": "UNIVERSAL", "performance": 0, "efficiency": 0, "quality": 0, "tier": 1 },
"translatorSource": { "performance": 4, "efficiency": 0, "quality": 0 }
```

**代码**：`TranslatorModule`。
- `Init` 给转译器打 `nk_module_translator` 标签；
- `InitSource` 把来源数值写成 `NK_TRANSLATOR_*_INT` 标签，并给手册加一行「代码手册：…」tooltip；
- `RecomputeAll(grid)` 遍历模组舱里的转译器，用 `GetAdjacentGameItemsWithTouchingSides()`
  找共边的来源，求和后写回 `BONUS_PERCENTAGE_*` 与 `TEMP_PERCENTAGE_*`；
- 三台机器的模组舱在 `onSlotAdd/RemoveItemEndFunc` 与生产周期开始前调用它。

**为什么是 BONUS/TEMP**：游戏 `ModuleEffectHelper.ResetAllTempStat` 会用 BONUS 重置 TEMP，
`ModuleHelper.ComputeModuleEffect` 再把所有模块的 TEMP 求和成机器加成。我们只改转译器自己的
BONUS/TEMP，就能复用整套原版结算，不需要 Harmony，也不会把自定义效果塞进游戏的随机模组池。

**加一种新代码手册**：JSON 加 `module` 块（全 0）+ `translatorSource` 数值即可，不用改 C#。
**想支持原版机器**：原版机器不会调用 `RecomputeAll`，需要伴生层 Harmony 包一层
`ModuleEffectHelper.ComputeAllModuleTempStat`；主 DLL 不做这件事。

---

## 18. 0.9.0 科技布局 JSON 小结

**数据**：`TechDef.Tabs` → `TechTabDef` → `TechSectionDef`。
最小示例：

```json
"tabs": [
  {
    "id": "elevator",
    "title": "电梯",
    "sections": [
      { "id": "routes", "title": "路线", "style": "featured",
        "nodes": ["nk_tech_coast", "nk_tech_lava"] }
    ]
  },
  {
    "id": "profession",
    "title": "职业",
    "sections": [
      { "id": "manual", "title": "模组手册编译师", "style": "compact", "columns": 2,
        "nodes": ["nk_tech_manual1", "nk_tech_manual2"] }
    ]
  }
]
```

**语义**：
- `tabs` 是右上角标签按钮；`sections` 是标签页里的分类面板。
- `featured` 通栏；`compact` 定宽、按 `RightWidth` 横向排列；`columns` 0 = 自动。
- `nodes` 优先于 `category`；显式列表可重复、可调顺序；`category` 按 `order` 排序。
- `tint` 可选，如 `#2a2438`。
- 不写 `tabs` = `LegacyTab`（一个「基础」+ 每个 category 一个 section，第一个 featured）。
- 未引用节点 = `AppendUnreferenced` 放进第一个 tab 的「其他」并 warning；未知 id 只警告一次。

**想加新分类**：在 `sections` 里加一项；**想加新标签页**：加一个 `tab`；都不用改 C#。
**限制**：标签按钮宽度固定 190，标签太多会横向溢出；卡片之间的依赖连线未做。
