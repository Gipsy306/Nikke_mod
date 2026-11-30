# Changelog

> 旧 0.7.0 / 0.7.1 的「莱彻零件」类型行实验已整体撤销（从未实机验证），与当前 0.7.0 机器模块版本无关。
> 当前发布线是 **0.7.0**（机器模块里程碑）。
> 回退经过与快照位置见 `PROJECT-STATE.md` 第 2 节「0.7 回退记录」。

## 0.7.0

> 这是「机器模块」的里程碑版本，与已撤销的 0.7 类型行实验无关。

- 机器模块完成：`Content/machines/*.json` 的 `modes` 数据驱动多配方机器，
  包含电池、模块质量、失败率、断电惩罚、三态贴图、说明书与生产中的模式锁定。
- 新内容：可塑性植入材料、模组推进器（2×1）、模组高级增强器；产物玩家所有，失败提示走本地化物品名。
- 清理：删除旧的 `nk_tech` 只读面板及其 CSV，科技统一走 `TechWindow`。
- 内容共 22 条；`verify` 输出 `Machines = 1` / `RESULT OK (total 22)`。
- 归档 `0.7.0` 快照。

## 0.6.55

- 工厂产物改为**玩家所有**（`SetItemOwnerShip(one, true)`），从输出格拿走时不再显示「未拥有」。
- 失败提示改用游戏生成物品的本地化名（`GameItem.name`），不再显示 `scrap_metal` 这种 id。
- 工厂相关贴图统一在四周留白：机器 48×48 留 4px，材料/增强器 32×32 留 3px，推进器 32×16 留 2px；
  alpha=1 垫底保留，占格不变。

## 0.6.54

- 补齐工厂相关贴图：可塑性植入材料（2×2）、模组高级增强器（2×2）、模组推进器（改为 **2×1 横向**，32×16）、
  以及机器的三种状态：`nk_module_factory`（待机）/ `nk_module_factory_on`（运行）/ `nk_module_factory_broken`（断电中断）。
- 机器现在会按状态切换自身贴图：开工/运行显示蓝光版，断电显示红灯版，完成或待机回到普通版；
  三张图同为 48×48，占格始终是 3×3。
- 机器 JSON 新增 `sprite` / `spriteWorking` / `spriteBroken`，默认分别是 `<id>`、`<id>_on`、`<id>_broken`。

## 0.6.53

- 模组工厂的说明书文本移入 `Content/machines/nk_module_factory.json` 的 `manualName` / `manualText`；
  同时删掉 CSV 里的同名覆盖项，现在直接改 JSON 就能改说明书。
- `Loc` 的优先级仍然是 CSV > JSON 回退；想让某台机器只用 JSON 文案，就不要在 CSV 里写同名键。

## 0.6.52

- 模组工厂改成 `Content/machines/nk_module_factory.json` **数据驱动**：配方、产物数量、失败率、
  断电惩罚、输入/输出格尺寸、说明书全部写在 JSON 的 `modes` 里；代码只剩通用的
  `ModeMachineFactory`，以后加同类型机器只需复制一份 JSON。
- `MachineDef` 新增 `modes` / `failOutput` / `blackoutPenalty` / `blackoutPenaltyMax` /
  `maxFailChance` / `manualName` / `manualText`；每个 mode 支持
  `inputs` / `outputs` / `baseFailChance` / `minFailChance` / `qualityReduction` / `failOutput`。
- 机器现在计入 `ContentDb.Machines`：`verify` 输出 `Machines = 1`、`RESULT OK (total 23)`。
- 失败的产物、断电惩罚、模组锁定、模式快照等行为保持不变。

## 0.6.51

- **真正原因**：`GraphUtils.TryAcceptAll` 返回的是**未放下的数量**（0 = 全部放下），
  不是「放下了多少」。之前把 0 当成失败，紧跟着 Destroy 了刚放进去的产物/便签，
  所以日志永远是 `x0`、格子里也永远没有东西。
- 输出格和便签现在按 `remaining` 判断：`0` 表示成功；只有 `>0` 才走 `UncheckedAccept` 兜底或报错。
- 日志字段从 `accepted=` 改为 `remaining=`，避免再误读。

## 0.6.50

- 输出/便签仍卡在 `TryAcceptAll`（日志 `unit=1 owned=False locked=False canAccept=True accepted=0`）：
  槽位搜索在机器窗口的 UI 尚未布局（生产完成时窗口可能已关闭）时找不到落点。
  现在 `TryAcceptAll` 失败后对**空网格**直接 `UncheckedAccept` 兜底，产物与便签都能真正放进去；
  日志会多一行 `unchecked accept ...`。
- 这是兜底路径：网格为空时安全；以后若输出格已有物品，仍优先走 `TryAcceptAll`。

## 0.6.49

- 修输出格/便签格 `TryAcceptAll` 永远 accepted=0：`ModHelper.SpawnItem` 出来的新物品
  `unitCount` 可能是 0，`MaxNumRemove()` 随之返回 0，槽位判定直接拒绝。
  产物和说明书在放进去之前先 `SetUnitCount(1)`，推进器现在能真正放 2 个。
- 便签仍用原版 postit，并在窗口 `openCallback` 里补放；这次 unitCount 修正后应能显示并悬停查看。

## 0.6.48

- 修工厂产物不落地（日志 `reward=nk_module_thruster x0`）：`DirectoryMaster.Item` 不解析 mod 物品，
  拿到的是 dummy，输出格按 id 过滤时被拒。改用 `ModHelper.SpawnItem` 后推进器/增强器/废金属都能正常放进输出格。
- 修 Note 格没有便签：手动槽的过滤器是**精确匹配 `postit`**，而且必须在窗口真正打开后放；
  现在改成窗口 `openCallback` 里放入原版 postit 说明书（悬停显示配方与规则），不再用自定义物品。
- 输出区/输入区仍是 0.6.47 的 6×4 / 8×4；开工锁模组舱的逻辑不变。

## 0.6.47

- 模组工厂：输入区扩到 **8×4**、输出区扩到 **6×4**（原来是 5×3 / 4×3）。
- 新增**便签说明书**：窗口多了 Note 面板，里面放着一张「模组工厂 · 说明书」，
  悬停即可看到电力、双配方、切换限制、模组质量、断电与失败规则。
- 修「推进器只出 1 个」：`GraphUtils.TryAcceptAll(..., 2)` 对 stack=1 的模组只会放一件；
  改成逐件生成、逐件放进输出格，现在稳定 2 个。
- 开工后 `MachineHelper.LockModuleInv` 锁住模组舱，完成时解锁；读档时若仍在生产中也会重新锁住，
  不能中途取出或换入模组。

## 0.6.46

- 新增自定义工厂机器「模组工厂」（`nk_module_factory`，3×3，`ModuleFactoryMachine.cs`）：
  - 电池供电；模块舱接受原版通用模组，质量越高失败率越低；
  - 输入 1 可塑性植入材料 + 1 金属锭 → 2 模组推进器（低失败率）；
    输入 2 可塑性植入材料 + 1 金属锭 → 1 模组高级增强器（高失败率）；
  - 失败产出 1 废金属；失败率 = 基础值 − 模组质量加成（增强器 ×2）+ 断电惩罚，
    增强器最低 10%、推进器最低 0%，上限 95%；
  - 窗口里有「模组推进器 / 高级增强器」单选，生产中锁定、不能切换；
    断电时进度冻结并累计惩罚；
  - 配方与质量在开工时快照进机器标签，中途拔插模组不影响当前这一炉。
- 新增物品：可塑性植入材料（2×2）、模组推进器（1×2，真实模组：性能 +10 / 效率 +5 / 品级 1）、
  模组高级增强器（2×2，性能 +20 / 效率 +10 / 质量 +5 / 品级 2）。贴图暂为占位图。
- `ItemDef` 新增 `module` 块（`type/performance/efficiency/quality/tier`），ItemFactory 调用
  `ModuleHelper.InitModuleItem`，所以产物是能插进任何机器模块舱的真模组。
- 调试面板新增：`give module factory`、`give factory inputs`、`give battery (100)`。

## 0.6.45

- 地面搜索的受伤判定改为**读玩家健康状态**（`HealthData.isWoundedFresh`，和原版拾荒
  `ScavHelper.CanScavenge` 是同一个判断）：受伤后搜索会被拦住；玩家自己在背包里用绷带/药品治疗，
  游戏会清掉该标记，回来点「搜索」即可继续。
- 去掉上一版「自动扫描仓库/背包并提示使用医疗用品」的逻辑与按钮：不再自动找药、不再替玩家扣药，
  治疗完全由玩家在游戏物品界面完成。
- 调试面板的 `reset surface scavenge` 现在会顺手把伤治好（`Game.Heal`），方便重测。

## 0.6.44

- 笔记本物品图标换成新的线圈本素材：**32×32（2×2 占格）**，裁掉透明边后等比放大、居中，
  并垫 alpha=1 的底，保证四个格子中心都不透明（旋转的本子四角本来是透明的）。
- 原始 1024 素材留在 `_dev/art/nk_notebook_source.png`，裁切脚本 `_dev/art/make_notebook_icon.py`。

## 0.6.43

- 金的电话对白**全部收进 `nk_jin_phone`**：入口 `intro` 做成两个条件变体——
  `flag:nk_jin_called` 为真时是服务页（「打开科技树」`open:tech,nk_tech_tree` / 「先挂了。」结束通话），
  为假时是首次介绍（→ `tech`）。首次介绍显示时由 `onEnter` 置位 `nk_jin_called`，之后自动走服务页。
- 修 0.6.42 的服务台词只有一句、没有任何可点选项的问题（现在选项气泡由电话对话 UI 正常显示）。

## 0.6.42

- 修「读档后直接拨打 666666 弹出 *[BUG] If you are seeing this, then there is a bug*」：
  联系人的 `dialogFuncId` 映射只存在 `PhoneClientList.DialogFuncs`（进程级、**不随存档保存**），
  读档后联系人在、映射没了，原版 `GetCallDialog` 就回退成 `PhoneDialogList.BugDialog`。
  现在 `EnsureDialogFunc()` 在 Init / 资源加载 / 读档 / 开店 / 生成顾客时都会补注册，且不依赖 `PlayerStore` 是否就绪。
- 电话服务改为「第一次介绍，之后直接开面板」：首次拨打走原来的对话树（名片 → 进入科技页面）；
  之后再拨只显示一句台词并直接打开科技树。不再要求金当天在店里，也不重复走 NPC 对话。
- 读档时顺手修复联系人字段：`dialogFuncId` / `locID` / `displayName` 为空或过期会在原位补齐。
- 电话对白使用「金」作为说话人（原来空标题是给店里气泡用的），并新增存档旗标 `nk_jin_called`。

## 0.6.41

- 科技界面按原版格式重排：分类是一整块面板，节点是**带边框的图标格**，点图标即选中（选中框变黄）；
  同一分支的节点共用一张图标（电梯 = `nk_icon_elevator`，选中态 = `nk_icon_elevator_sel`），
  价格标在图标下方；左侧详情、需求、购买按钮不变。
- 新增两张 160×160 的科技图标：灰框 `nk_icon_elevator.png`、黄框 `nk_icon_elevator_sel.png`。
  选中态按 `<icon>_sel` 命名自动切换，内容里只写基础 `icon`。
- 地面搜索：受伤不再只能等第二天。背包里有医疗用品（绷带 / 急用品 / 医疗包，按原版
  `ITEM_MEDICAL_TAG` 识别，另带 id 关键词兜底）时，搜索窗口会出现「使用 ×N」按钮；
  用掉一件后伤口缓解、当天可以继续搜索（`woundState -2`，0 时视为稳定）。
- 没有医疗用品时仍会提示「背包里没有可用的医疗用品」。

## 0.6.40

- 新增 **mod 自己的研究树**（`Content/tech/*.json` + `TechWindow`），与王尔德的人脉网络完全分开：
  - 电话 → 金 → 「进入科技页面」打开；左侧是选中节点的标题 / 说明 / 分类 / 需求 / 价格，
    右侧按分类排图标卡片，左下角显示**可用信用点**与**外缘区恩惠**；
  - 点卡片切换左侧详情，点「解锁」购买；已解锁 / 前置未解锁 / 钱不够都会在按钮上写明；
  - 价格**先扣恩惠、再扣信用点**（`state.counter.favor`）；解锁状态存 `state.flag.tech.<节点id>`，
    购买时执行节点自带的 `effects`；
  - 首批内容「电梯」：`海岸路线` 1000（解锁海边）、`岩浆地带` 5000（需先解锁海岸路线）。
- 外缘区电梯的「海边 / 岩浆地带」从写死 `locked` 改为 `unlockIf`（`flag:nk_unlock_coast` / `flag:nk_unlock_lava`），
  研究完成后即可进入；未解锁时仍显示「未解锁」。
- 效果新增 `favor:+N` / `favor:N` 与 `open:tech,<树id>`；调试面板新增 **+100 恩惠 / 打开科技树 / 重置科技树**。
- 恩惠的获取渠道尚未定稿：目前只能由内容用 `favor:+N` 发放（暂定）。

## 0.6.39

- 名片/图片窗口支持**拖动**：按住图片即可移动，边界限制在屏幕内，不会被拖出画面；
  右上角 X 与 Esc 关闭逻辑不变，尺寸仍是 310×186。

## 0.6.38

- 名片查看窗口缩到原来的 1/4：**310×186**（5:3），右上角 X 同步缩小（22×22），仍然只读、固定、不可拖动，Esc 关闭。
- 名片缩略图不再铺满 2×1：美术缩进 28×14 的框内（实际 23×14），四周留出边距，同时 alpha=1 垫底保证仍占 2×1。

## 0.6.37

- 修柜台上的物品双击打不开：有些格子（柜台）不走 `DoubleClickAction`，每次都是单击处理器。
  伴生层 0.1.6 对 `nk_double_activate` 物品加时间判定：同一物品 0.35 秒内第二次点击视为双击并放行；
  上下文菜单仍然直接可用。
- 名片查看改为**窗口大小的图片**（620×372，5:3，按 CanvasScaler 适配），不再是全屏；
  X 放在图片**右上角内部**，Esc 仍可关；图片本身即窗口，背后仍是游戏画面。

## 0.6.36

- 名片改为**整张图片作为窗口**：用 `showImage` 直接全屏显示名片原图（无边框、无标题、无其它控件），
  图片占屏约 96%×94%，右上角 X / Esc 关闭；移除上一版自行拼的卡片面板代码与王冠素材。

## 0.6.35

- 名片双击后改成**名片样式的面板**（参考原版乔·王尔德名片）：深色底、金色细边框与角饰、
  顶部王冠、姓名「金」、短句、号码 666666，右上角 X / Esc 关闭；不再显示原图。
- `ItemDef` 新增 `card` 块（`name` / `tagline` / `number` / `crown`），名片内容可纯 JSON 配置；
  王冠是从名片原图里抠出来的透明素材 `Textures/Paper/nk_jin_crown.png`。
- 名片仍是双击打开（沿用 `nk_double_activate` 机制）。

## 0.6.34

- 文档/图片类物品改为**只能双击打开**：物品打上 `nk_double_activate` 标签，伴生层 0.1.5 在
  `GameItem.ActivateSlotItem` 前置里挡掉「单击」来源（`ItemDefaultActivateHandler` / `OnEventRelease`），
  右键菜单与双击不受影响。
- 图片查看器重写为**无边框全屏层**：只有一个居中的大图和右上角 X（自绘，不依赖字体），
  点 X 或按 **Esc** 关闭；不再用 CustomUI 窗口。
- 笔记本等文档窗口支持 **Esc 关闭**（仍只有右上角 X，没有左下角按钮）。

## 0.6.33

- 名片美术换成清理后的版本，物品占格改为 **2×1（32×16 图标）**；大图仍为 `nk_jin_card_big.jpg`（1920×1152）。
- 图片查看器精简：不再有标题/说明/底部按钮，整窗就是图，**右上角 X** 关闭；笔记本阅读窗也去掉了左下角「关闭」按钮。
- 名片改为**摆到前台柜台**（`place:nk_jin_card`），不再直接进背包。
- 修电话/顾客名字显示 `Translation Error ... in ClientName`：原版电话用 `StorePhoneClient.locID` 查
  `ClientName` 表；现在设 `locID = nk_client_jin`，由伴生层 0.1.4 把 `ClientName` 的 `nk_*` 键回落到主 Mod 的 CSV
  （`client.nk_client_jin = 金`）。

## 0.6.32

- 新增引导者「金」：第三天到店（`minDay: 2`，第三天），一次性，说完给玩家一张名片后离开。
- 新物品 `nk_jin_card`（金的名片）：1×2 图标，双击打开大图（`showImage` → `ImageViewerWindow`），
  名片正面就是号码 666666。
- 新效果 `phone:nk_jin`：把「金」注册进游戏的电话簿（`PlayerStore.PhoneClientDict` + `PhoneClientList.DialogFuncs`）。
  未拨打前不显示在电话簿，拨过 666666 之后才出现，之后直接点联系人即可再打。
- 电话对话 `nk_jin_phone`：接通后一段对话，选项「进入科技页面」会打开新的 `nk_tech` 面板
  （`Content/panels/nk_tech.json`，可继续往里加内容）。
- 新增 `ItemDef.showImage` 与 `ImageViewerWindow`（图片按 5:3 缩放显示，关闭按钮）。
- 调试项 `spawn image items`：直接发一张名片方便测试。

## 0.6.31

- 文档正文的 `.md` 改为**自动查找**：与 JSON 同目录、同名的 `.md` 会被直接使用
  （`nk_notebook.json` → `nk_notebook.md`），多个 doc 共用一个 JSON 时再按 `<doc id>.md` 找；
  `bodyFile` 变成可选的显式覆盖。笔记本 JSON 已去掉该字段。
- 找不到 `.md` 时静默回退 `body`（显式写了 `bodyFile` 才会报错）。

## 0.6.30

- 文档新增 `bodyFile`：正文可以放在与 JSON 同目录的 `.md` 里，构建时随 `Content/**/*.md` 嵌入 DLL，
  运行时无需读盘；短文本继续用 `body`。`bodyFile` 覆盖 `body`，但 CSV 的 `doc.<id>.body` 仍最优先。
- 笔记本正文已迁到 `Content/docs/nk_notebook.md`，JSON 只保留标题/副标题/落款。
- 缺少 body 文件会记 `doc ... bodyFile ... not found`；`verify.ps1` 现在会打印每个 doc 的字符数，
  方便确认 `.md` 真的被载入。
- 新增模板 `Templates/doc-body.md`。

## 0.6.29

- 电梯界面重做：每个目的地是一张**缩略图 + 名称**的卡片，鼠标悬停显示简介；
  新增「海边」「岩浆地带」两个**未解锁**目的地（`locked: true`），点它们只会提示尚未解锁。
- 电梯改为**一晚一趟**：选定目的地即记下当天已用，之后同一晚再进电梯只显示提示，不再提供目的地。
- 地面搜索完成后「返回外缘区」：直接走游戏的离开流程（`ModHelper.ReturnFromAfterhour`），
  不再回到电梯面板；地面暂存格的物品照常结算。
- 游戏自带的返回按钮统一停靠到窗口**右下角**（插到内容之外的窗口根节点，layout 不会再改它）。
- 目的地字段新增 `thumb`（卡片缩略图）、`desc`（悬停简介）、`locked` / `unlockIf`（未解锁）。

## 0.6.28

- 修战利品不进地面暂存格：战利品保持**非玩家所有**（和原版拾荒一致），再 `TryAcceptAll` 进
  `afterhourInventory`；只有暂存格真的放不下才退回背包。日志会打印 `scavenge <地点>: <id> xN (<名称>)`。
- 修物品名：显示优先用游戏生成的 `GameItem.name`（已本地化），不再回退到代码 id；
  未知/占位 id 会被跳过并记警告。
- 修 UI 流程：点目的地后**隐藏**电梯面板（`afterhour_location` 窗口），打开搜索窗口；
  搜索窗口的「返回电梯」会关闭自己并重新显示电梯面板——返回键始终保留。
- 修搜索窗口里受伤提示重复、标题重复。
- 调试项 `dump item names (id=中文)` 可导出全部原版物品 id 与中文名。

## 0.6.27

- 电梯改为纯入口：面板只列「荒漠 / 废弃工业区」，选完打开**独立的搜索窗口**（`SurfaceWindow`），
  搜索、体力、结果都在这扇窗里；电梯面板本身不再重建，游戏自带的返回键不会再消失。
- 修战利品数量：改成「一个单位生成一件」放进地面暂存格，显示 ×2 就真的两件，×1 也不会凭空消失。
- 修物品名显示：奖励行改用游戏自己的本地化物品名（`LocHelper.GetLocalizedItem`），
  不再显示 `scrap_metal` 这种代码 id；新增调试项 **dump item names (id=中文)**，
  可把全部原版 id 和中文名写进日志，供做对照表。
- 所有场所动作不再重建游戏面板（`Rebuild` 会连返回键一起清掉），避免点了按钮后卡住；
  搜索窗口自带「返回电梯」，电梯面板自带游戏返回键。

## 0.6.26

- 外缘区电梯变成地面行动的入口：面板居中选择「荒漠 / 废弃工业区」，选完直接换舞台背景。
- 新增地面拾荒（`LocationDef.scavenge`）：
  - 每天可搜索次数（默认 6）、每次体力递减、受伤概率随次数上升、按天重置；
  - 「搜索」按目的地掉落表抽物品，结果显示在我们自己的面板上（「在荒漠发现了芯尘×1」），
    物品进入游戏原本的**地面暂存格**（`EmporiumEntry.afterhourInventory`），放不下才回背包；
  - 受伤会调用原版 `HealthData` 的轻/重伤，并锁定当天剩余搜索。
- 夜间地点面板现在居中（`builder.Center()`）；仍然没有关闭键，只能返回。
- 调试面板新增 `reset surface scavenge`（清空今日体力/受伤状态）。

## 0.6.25
- MOD 封面换成 `game.png`（实际是 256×256 的 ICO，转成 PNG、黑底补角、放大到 512×512 后覆盖 `preview.png`）。
- 外缘区电梯配上美术：`Textures/Paper/nk_elevator_bg.png`（1920×1080，进入后的舞台背景）
  与 `nk_thumb_elevator.png`（480×270，夜间地图「前往」卡片缩略图）。
- 夜间场所面板**隐藏右上角关闭按钮并禁用 Esc**（`UiKit.HideCloseButton`）：
  以前关掉面板会卡在场所里，既不能操作也不能回店；现在只能通过游戏自带的返回键离开。
- 该改动对所有 `Content/locations` 生效，不只电梯。

## 0.6.24

- 修「队列里超过 6 人就进不了电梯」：`servedtoday` 不再用 `RunStats.customersServed` 做差
  （那个数字在客人被叫到柜台前就已经加了），改由伴生层在 `PlayerStore.DismissCurrentClient`
  前统计：只有**交易过或对话过之后离开**的客人才 +1，队列长度不再影响判定。
- 计数存在主 Mod 的存档键里（`state.counter.served_today` / `served_day`），开店时清零；
  未安装伴生层时计数保持 0，带 `servedtoday` 判定的地点会放行。
- 伴生层升到 0.1.3（第三个补丁：离店计数）。

## 0.6.23

- 第一个夜间场所 `nk_outer_elevator`（外缘区电梯，通往地面）：`enterIf: "servedtoday<=6"`。
  接待顾客数超过 6 时仍会到门口，但面板只显示「你来的太迟了，错过了最后一班前往地面的电梯。」
  和返回键；判定通过时只保留标题/描述与返回（没有动作和 NPC）。
- 新增 `servedtoday` 条件与 `DayStats`：用 `RunStats.customersServed` 在开店时的基线做差，
  每天开店自动清零，不依赖伴生层。
- `LocationDef` 新增 `enterIf` / `enterBlockedText`；进门失败不跑 `onArrive`、不记到访。
- 修笔记本误触：去掉 `activateDefault = true`，单击/拖动不再打开；改用游戏自带的右键菜单「打开」，
  关掉「单击激活」选项时双击仍可打开。
- 空场所（无 NPC、无动作）不再显示日志按钮，面板只留返回。

## 0.6.22

- 新增一次性引导者 `nk_guide_1`（外缘区）：`firstOfDay` + `once`，五段气泡对话，
  最后一段 `leave: true` 自动离店，`onLeave` 把一本**玩家所有**的笔记本放到柜台上。
- `Content/` 支持子目录分类（加载器本来就是递归匹配）：现有内容按阵营整理为
  `visitors/Nikke|OuterRims`、`npcs/Nikke|OuterRims`；id 不变，存档不受影响。
- 新增 `Docs/09-内容组织.md`：子目录规则、阵营分类、剧情 NPC 的切分方式。
- 清理 `zh-Hans.csv` 里被编辑器插入的成片空行。
## 0.6.21

特殊顾客改用**游戏原生的气泡对话**；新增士兵 OW 的完整示例（选择 → 奖励 → 次日回顾 + 预算采购）。

- 新增访客字段 `ui`：`bubbles`（special 的**默认值**）把 `NpcDef` 编成游戏自己的 `Dialogue` 图，
  赋给 `client.mainDialogue` 由 `DialogUIManager` 播放——顾客台词在头顶气泡里，选项是气泡下方的
  小气泡，**不再用 720×600 的大窗口**，立绘、柜台和桌面上的货都不会被挡住；写 `"ui": "window"` 可退回旧窗口。
- 选项语义按原版 API 走：选项气泡的文本就是「点下去之后玩家自己说的那句」，随后顾客气泡接 `next` 节点。
- 新效果 `place:<item>[,n]`：按「玩家所有」生成物品并摆到前台柜台（前台满了退后柜台，两边都满则销毁），
  用来做「免费获得，不用买」。
- 新效果 `text:<name>,<value>` 与新占位符 `{text:<name>}`：把选择写进存档，次日台词可以复述。
- 新内容 `nk_soldier_ow`（士兵 OW，`intent: buy`，预算 300–600，每天队首到店）：
  第一次「测试：请选择A还是B」；选 A → 破碎核心以玩家所有身份摆上柜台，选 B → 什么都没有；
  第二天复述「你昨天选择了 A/B」，并以预算正常收购玩家的货。
- 气泡模式下节点变体（同 id 多节点 + `if`）照常工作；选项 `if` 不成立或已 `once` 时气泡**不出现**，
  `price` 买不起时气泡**变灰不可点**。
- 士兵 OW 第三次起转成「日常补给」班次：新定义 `nk_soldier_ow_supply`（`if: counter:visitor.nk_soldier_ow.visits>=2`，
  `minDay 3` + `cooldownDays 2`，即第 3、5、7… 天来一次），只说「我又来补给了。」，不再复述选择或昨天的事；
  前两次仍是 A/B 提问与次日回顾。立绘参数按用户调整后的 `scale 0.48` / `pivotY 0.88` 为准。
- 新增访客字段 `refuseSaleIds` / `refuseSaleTags` / `refuseSaleText`：玩家把指定物品放上售卖柜台时，
  顾客在气泡里拒绝（士兵 OW 拒绝买回自己送出的破碎核心），并**锁住整笔交易**——顾客的收购清单被暂时清空、
  `isRegularSellDisable` 置位，什么都卖不出去；把物品拿回柜子后自动恢复。
  检测走游戏的 `StoreClient.onItemAddedToCounters` / `onItemRemovedToCounters`，只在「玩家所有 + 售卖台」时生效。
- 拒收只在 `refuseSaleIf` 成立时触发（OW 是 `flag:nk_ow_picked_a`）：选 B 不会拒收，日常补给班次也完全不拒收。
- 拒收台词改为**强制**开始的对话（`StartDialogue(..., true)`）：议价时若有别的气泡正等着玩家点击，
  旧写法会被优先级挡掉，导致「确实拒收了但没说出原因」。
- 第二天/第三天的回顾节点去掉了选项，改成一句台词后自动结束：以前留一个「好。」选项，
  点完还要再点一次玩家气泡才能关掉，看起来像卡住；现在不会再出现 `{text:ow_last}` 这类占位符。
- `{token}` 解析失败时会在日志里说明原因，同时占位符仍原样显示（方便发现写错）。
- 对话节点新增 `"leave": true`：终点节点（没有 `choices`）的台词念完后，顾客自己离开，
  不用玩家按铃请走。走的是原版剧情对话的收尾（`DismissCurrentClient(false, true, true)`），
  离店动画、`onLeave`、非玩家所有物品清理都照常；士兵 OW 第一次见面给完东西后即用此离店。
- 新增 `Content/archetypes/*.json`：不用 C# 就能写自己的顾客身份。字段 `basedOn`（原版基线）、
  `faction`（可自造，如 `FACTION_NIKKE`）、`tags`、`buyTags`/`buyIds`、价格修正、气泡色；
  访客用 `"basedOn": "<archetype id>"` 引用。
- 第一个身份「妮姬」（`nk_nikke`）：基线 `lower`，`FACTION_NIKKE`，标签 `NIKKE` + `SPEAKS_INFORMAL`；
  士兵 OW 与 iDoll海 都改用它。自定义阵营会让原版物品检视规则落到「通用」，框架已把基线的规则补回。
- 新增势力 `nk_nikke`（「妮姬」）：日志 → 状态页会显示这条关系，用 `rep:nk_nikke` 读写，
  与引擎阵营 `FACTION_NIKKE` 分开。

- 自定义类别进入原版「感兴趣的商品」：议价面板只显示 `TypeHelper.ALL_TYPES_LIST` 里的标签，文字取 Mechanic 表
  `type_<tag>`。主 Mod 现在把 CSV 里所有 `type_*` 键注册进该列表；伴生层 `nikke_patches` 0.1.1（只有一个补丁：
  `LocHelper.Get` 后置，缺键时回落到主 Mod 的 CSV）负责显示「莱彻零件」。**不写共享本地化表**。
  已部署 `Mods\nikke_patches`：能力只声明 `dynamic-code`，首次加载会弹一次信任框。
- 修 `nikke_patches` 不被加载：manifest 里写的是 `DynamicCode`，而加载器只认 `dynamic-code`
  （小写连字符），未知能力会**整包跳过**——MODS 列表里看不到它，控制台只有一行 skipping。
- 修「双击物品没反应」：`CanActivateSlotItem()` 要求 `may` / `can` / `on` 三个回调都有值，
  之前只设了 may + on，can 链为空使门槛恒为 false；同时可阅读物品补 `activateDefault = true`，
  避免「单击激活」选项把双击当成普通选中。实机已验证（11-28 21:05 弹出阅读窗口、物品不消耗）。- 新增可阅读物品 `nk_notebook`（笔记本）：`ItemDef` 增加 `read` 字段，双击物品打开
  `Content/docs/<id>.json` 的阅读窗口，且**不消耗物品**（`onUse` 仍执行但不再删除）。
  内容文件：`Content/items/nk_notebook.json` + `Content/docs/nk_notebook.json`，图标用 `Textures/Items/nk_notebook.png`（2×2）。- 分类显示统一：伴生层新增 `CommonTooltipHelper.CreateItemTypeTooltip` Prefix，把 `nk_rapture_part`
  临时作为类型词条渲染，提示框变成 `[材料] [稀有] [莱彻零件]`（物品持久类型不变，带递归保护）。
  主 Mod 检测到 `nikke_patches` 在跑就不再追加末尾那行，避免重复；没装伴生层时仍走旧的一行。- 修类别标签显示成 `Translation Error 'type_...' in Mechanic`：Unity 缺词条时不一定返回 key，
  也可能返回这句错误文本；补丁现在只要主 Mod 的 CSV 有该键就覆盖。

## 0.6.20

只改日志噪音与验证记录，不改内容、不改存档键、不改任何 id。

- 研究树：`Content/upgrades/` 为空时不再在 Init / 资源加载 / 读档三个钩子上重复打印
  `0 / 0 research upgrades registered` 和 `not accepted yet; will retry`——没有节点就直接跳过注册尝试，
  只留一条 Debug 行（`VerboseLog` 打开时才可见）。
- 研究注册失败的警告只打印一次，之后的重试降到 Debug。
- 立绘注册日志打印**真正生效的 pivot**：自定义 `pivotY` 显示 `pivot=0.88`，另有 `pivot=bottom` / `pivot=center`；
  以前无论怎么调都显示 `pivot=center`，调头位只能靠猜。
- 把 0.6.19 的实机验证结果补进 `PROJECT-STATE.md`：版本号、`2 items / 1 visitors`、单层 `[Nikke]` 前缀，
  以及物品占格 2×2 / 3×3、图标观感、iDoll海 立绘位置与大小、一折批发价、提示框「莱彻零件」行全部确认。

## 0.6.19

清掉旧名字留下的文本，不改内容、不改存档键。

- 日志不再自带 `[Lantern] ` 前缀（`ModLog` 已经加 `[Nikke]`），`[Nikke]: [Lantern] ...` 消失。
- 研究标签、记录窗口标题、调试面板提示里的 Lantern 全部改为 Nikke。
- `manifest.xml` 描述去掉「optional sample chapter (the Undercroft)」，改成当前真实内容。
- 删掉示例章节时代的死代码/参数：`-NoSample`、`Samples\Undercroft` 内容根、`p:IncludeSample`、
  `undercroft.pressure` 夜间计数、未使用的 `Ids.TagContraband`。
- `Tools/gen_art.py` / `Tools/gen_backgrounds.py`（只会往已删除的 Samples 目录写 `lt_*` 图）
  移到 `_dev\_archive\_removed-sample-tools\`。
- 文档示例统一用 `nk_` 前缀；`Tools/validate.ps1` 只校验 `Content/`。

## 0.6.18

恢复图标原始构图，同时保留整格占位。

- 图标回到「裁边 → 补正方形 → 缩放」的构图，不再用 cover 裁切，美术不放大、不切边。
- 仍垫 alpha=1 底：所有格子中心 alpha>0，破碎核心保持完整 3×3、芯尘 2×2。
- 效果 = 原来的视觉比例 + 正确的占格。

## 0.6.17

修物品占格缺角。

- 游戏按**每个格子中心像素的 alpha > 0** 判定占格（`SetSpriteAndShapeFromMod` 反编译确认）。
  圆形/破碎形状的图四角透明，中心 alpha=0 → 少算格子（破碎核心显示 8 格）。
- 图标改为在美术下垫一层 **alpha=1** 的底色（肉眼不可见），使所有格子中心 alpha>0：
  破碎核心恢复完整 3×3，芯尘 2×2。
- 规则：想让透明区域也占格，画布上垫 alpha=1 即可；不需要改代码。

## 0.6.16

修物品占格：图标必须不透明铺满画布。

- 根因：图标生成时先裁边再补成正方形，左右出现透明边；形状按不透明像素算，
  48px 画布里实际只有约 45px 不透明 → 宽度算成 2 格。
- 改为 **cover 裁切**（短边铺满、居中裁切）：`nk_broken_core` 48×48、
  `nk_core_dust` 32×32，不透明区域均铺满整张图。
- 现在破碎核心为 3×3、芯尘为 2×2（gridSize=16）。
- 文档补充规则：占格 = 不透明像素 / 16，画布必须被内容铺满。

## 0.6.15

新增格子/形状探针。

- 调试动作 **grid / shape probe**：打印运行时 `UISettings.current.gridSize`，
  以及 `nk_broken_core`、`nk_core_dust` 的实际 `shape`（宽×高）和 spritePath。
- 用途：物品占格由「不透明像素 / gridSize」推导，指南示例（64）与构造默认（16）
  都不一定是运行时值，必须实测后再决定贴图尺寸。

## 0.6.14

按官方指南排查原版物品 id。

- 指南确认：未知 id 不会返回 null，而是生成「未知」占位物品——所以错误的 id 看起来像
  “物品存在但不显示”。
- 新增调试动作 **dump vanilla item ids**：从 `DirectoryMaster` 列出包含
  bandage / med / health / stim 等关键词的真实物品 id。
- **test vanilla stock** 现在会识别占位物品，打印 `WRONG ID` 而不是把它摆上柜台。

## 0.6.13

原版物品上柜台的诊断与后备摆放。

- 源码确认：顾客出售列表 = 前/后柜台上所有「非玩家所有」物品
  （`EmporiumEntry.GetAllNonOwnedItem`），不限制 Mod 物品，**原版物品可以卖**。
- `PlaceStock` 增加后备：前柜台放不下时尝试后柜台，并逐项记录成功/失败。
- 调试面板新增 **test vanilla stock**：把 `bandage_small`、`med_box`、`antitoxin`
  以非玩家所有摆上柜台，并打印两个柜台的像素尺寸与摆放结果。

## 0.6.12

新增物品「破碎核心」。

- `nk_broken_core`：材料 / 莱彻零件标签，3×3 格（48×48 贴图），价值 120，堆叠 1。
- 描述：从作战中获取的破碎的莱彻核心。
- 提示栏末尾会通过 `TooltipSystem` 追加 `[莱彻零件]`。

## 0.6.11

更换统一 1024×1024 立绘。

- iDoll海、士兵OW 均换为紧贴裁切的 1024×1024 透明立绘（头 y=0，脚 y=1023）。
- 两者共用参数：`scale 0.491`、`pivotY 0.146`
  → 世界高 5.03、头部距根节点 0.735，与旧版构图一致。
- 换算：`scale = 目标世界高 / (像素高/100)`；`pivotY = (头部y + 目标头高×100/scale) / 像素高`。

## 0.6.10

修 `scale` 无效，并改为直接用原图。

- **`scale` 无效的根因**：`EnsurePortrait` 把范围钳制在 0.5–3，写 `0.05`/`0.06` 都被改成 0.5，
  所以大小不变。现在范围改为 **0.05–4**。
- 立绘不再加透明画布，直接使用裁切后的原图：
  - iDoll海 896×1777，`scale 0.283`、`pivotY 0.854`；
  - 士兵OW 575×1805，`scale 0.279`、`pivotY 0.854`（模板）。
- 世界高 = 像素高 / 100 × `scale`；`pivotY = (画布高 − 头部y) / 画布高`。

## 0.6.9

新增素材：士兵OW 柜台立绘。

- `Textures/Items/nk_soldier_ow_portrait.png`（572×2339，4 倍像素，透明背景）。
- 该角色比 iDoll海 高，画布按同一头部基准自动加高；配套参数：
  `scale: 0.215`、`pivotY: 0.767`（世界高约 5.0，头部位置与 iDoll海 一致）。
- `Templates/visitor-soldier-ow.json` 是可直接复制的访客模板（`if: never`，不会自动出现）。

## 0.6.8

高清柜台立绘。

- 立绘改为 **4 倍像素**（572×1676），`scale` 同步改为 **0.3**，`pivotY` 保持 0.675：
  屏幕尺寸不变，贴图细节提升 4 倍。
- `Tools/make_portrait.py` 新增 `--mult` 与 `--base-scale`：按倍数输出高清图并给出对应 `scale`。
- 注意：`pivotY` 与像素倍数无关，放大 N 倍时 `scale` 除以 N 即可。

## 0.6.7

柜台立绘支持缩放与自定义锚点。

- 访客新增 `scale`：世界尺寸倍率（`1.2` = 放大 20%），同一张图直接缩放。
- 新增 `pivotY`：归一化锚点（0 底、1 顶）。放在头部所在行即可「头部不动、只向下放大」；
  iDoll海 使用 `pivotY: 0.675`（画布 419、头 136），`scale: 1.2`。
- 文档补充两个字段的换算方式。

## 0.6.6

修立绘构图与批发价符号。

- 立绘改为与走路图**同一画布（143×273）**：上半身画在顶部，下半透明，
  根节点位置与原版一致，柜台里应正确露出头与上半身。
- 批发折扣改为**负数**：游戏公式是 `总价 + 百分比`，所以 `-90` 才是“减 90%”（一折）。
  之前传 `+90` 会变成加价 90%（600→1140）。现在 3 件芯尘总价 600，批发价 60。

## 0.6.5

立绘缩放、原版批发折扣、摆货诊断。

- 柜台立绘改为 **256×256 + bottom pivot**（原来 512 中心锚点，人物过大且头部出画）。
- 新增 `wholesaleDiscount`（百分比减免，90 = 一折）：设置后走原版批发机制，
  议价面板会显示「批发优惠: 90%」并提供「接受批发」；物品单价保持原值（芯尘 200），
  一次买下三件总价 600 → 批发 60。
- 移除 `priceFactor` 的折价用法（物品不再预先改价）。
- `PlaceStock` 增加逐项日志与「柜台满」检测，便于定位绷带未摆出的原因。

## 0.6.4

柜台立绘改用 `spriteName`，分类改用工具提示钩子。

- 柜台显示的是顾客的 `spriteName`（原版客户本身就是上半身图），不是对话立绘。
  因此 iDoll海 的 `sprite` 改为上半身 `nk_idoll_ocean_portrait`（512×512）；
  走路进店暂时共用同一张，后续可拆成独立行走图。
- 新增 `TooltipSystem`：通过官方 `ModHook.OnCreateTooltipLate`，在带
  `nk_rapture_part` 标签的物品提示末尾追加 `[莱彻零件]`。
  **不再改原版本地化表**，避免再次破坏游戏本体。

## 0.6.3

回退可能导致游戏本体异常的高风险改动，并按需求简化数量。

- **移除 `TypeRegistry`**：不再向原版 `Mechanic` 本地化表写入条目。运行时改共享表
  可能影响全局文本/类型显示，是本次“本体损坏”最可能的原因。
- 移除物品的 `RAPTURE_PART` 自定义类型；提示栏暂时只显示原版类型
  （`[垃圾][稀有]`）。分类展示改用安全方案后再加。
- 芯尘 `stack` 改为 1。
- 访客 `stock.count` 现在是**实际件数**：每件单独生成（`unitCount=1`），
  写 3 就是 3 件，不再受物品堆叠上限影响。

## 0.6.2

柜台立绘、货量、物品分类三处修正。

- **柜台上半身立绘**：原版柜台显示的是对话立绘（`Dialogue.SetPortrait`），不是走路用的
  全身 Sprite。新增 `portrait`（默认 `<id>_portrait`），iDoll海配上 512×512 上半身图；
  全身图继续用于走进店里。
- **货量修正**：`SpawnItem` 对可堆叠物品返回的是**整叠**（芯尘 stack=5），之前按次生成
  导致 3 次变成 15 个。现在每个 `stock` 条目只生成一叠并 `SetUnitCount(count)`。
- **物品分类**：新增 `TypeRegistry`，在运行时向原版 `Mechanic` 本地化表注入
  `type_rapture_part = 莱彻零件`，并把带 `nk_rapture_part` 标签的物品注册为
  `RAPTURE_PART` 类型，提示栏会多出 `[莱彻零件]`。

## 0.6.1

iDoll海改用**原版柜台交易**，不再使用自定义商店窗口。

- 访客新增 `stock`：到店时把货以「非玩家所有」摆到**外部柜台**，原版议价界面
  （`intent=SELL` → Selling 模式）直接列出并结算；柜台格子有限，数量受格位限制。
- 每项支持 `priceFactor`，直接缩放到物品 `unitValue`（0.1 = 真实一折），
  不影响物品的全局价值。
- 移除 `nk_idoll_shop` 与 `onSpeechEnd` 调用；iDoll海：芯尘×3、`bandage_small`×4，均 0.1 倍。
- 玩家要卖的东西仍放**内部柜台**，由原版 Buying 流程处理，无需额外内容。

## 0.6.0

第一条内容：物品「芯尘」+ 白天供应商顾客「iDoll海」。

- 物品 `nk_core_dust`（芯尘）：莱彻零件，价值 200，2×2 格（32×32 贴图）。
- 白天顾客 `nk_idoll_ocean`（iDoll海）：普通顾客（单向台词），供应商，
  只卖不买，预算 0；第 2 天到店，之后每 2 天一次；台词结束后打开她的货架。
- 货架 `nk_idoll_shop`：`markup: 0.1` 即真实一折；固定供应芯尘与 `bandage_small`，
  `buysTags` 为空所以不收购玩家物品。
- 框架新增：`VisitorDef.startNight / everyNights`（按夜晚数排期）、
  `onSpeechEnd`（台词结束跑效果）、商店支持**原版物品 id**（`DirectoryMaster` 探测）、
  `Inventory.Give` 允许原版物品、调试动作「check item ids」。
- 校验器对非 Mod 物品改为警告（原版 id 合法）。

## 0.5.1

**只保留框架，清空全部旧内容。**

- 删除 `Samples/Undercroft`（示例章节的 JSON、本地化、贴图）。
- 删除示例专属代码：`StorySystem`（下层剧情规则）、`LedgerWindow`（账本窗口）、
  日志的「潮汐表」页、`open:ledger` 效果、示例调试按钮（spawn salt / advance main quest 等）。
- `Content/` 现在为空；构建输出 `RESULT OK (framework only, no content)`，
  进入游戏不会出现任何新地点/NPC/物品（预期状态）。
- 保留框架级中文界面：`Localization/zh-Hans.csv` 只含 `ui.*`。
- `build.ps1` 自动识别「无示例、无内容」并允许空内容通过校验。
- 文档与 `PROJECT-STATE` 同步为「只有框架」。

## 0.5.0

**项目改名为 Nikke。** 框架与示例内容保持完整，仅更换身份标识。

- Mod id：`lantern` → **`nikke`**；显示名：Nikke。
- 程序集：`Lantern.dll` → **`Nikke.dll`**；命名空间 `Lantern` → `Nikke`；
  入口类 `LanternMod` → `NikkeMod`。
- 新内容 id 前缀：`lt_` → **`nk_`**（示例章节仍用 `lt_`，作为可删的参照内容）。
- 标签：`LANTERN_ITEM/MACHINE` → `NIKKE_ITEM/MACHINE`。
- 部署目录：`Mods\Lantern` → **`Mods\Nikke`**；工坊包 `Nikke-<版本>.zip`。
- 项目目录：`_dev\Lantern` → `_dev\Nikke`；伴生层 → `_dev\Nikke.Patches`
  （程序集 `Nikke.Patches.dll`，依赖 id `nikke`）。
- 背景图片键前缀：`lantern:<key>` → `nikke:<key>`。
- 文档与工具全部同步改名。

> 改名会切换 Mod 数据命名空间（存档里的 `state.*` 按 Mod id 隔离），
> 旧 Lantern 存档的框架状态不会带过来。当前仍属开发期，可接受。

## 0.4.3

夜间背景完整显示 + 前往卡片缩略图。

- 背景被裁切：`MapUIManager.ShowStage` 只把 sprite 放在原点、scale=1，不按相机适配。
  现在进入地点时按相机视口做 **contain**（`min` 缩放）并居中，整张 1920×1080 图可见；
  离开时把 stage 的 scale/position 复位，避免影响原版地点。
- 前往卡片显示 `IMAGE PLACEHOLDER`：`imageKey` 之前传空。新增 `image` 字段，
  框架转成 `lantern:<key>`；留空回退用 `background`。
- 生成 5 张 480×270 卡片缩略图（`lt_thumb_*.jpg`），示例地点已接上。
- 文档：`Docs/02` 地点字段表补充 `background` / `image`；README 说明适配与缩略图。

## 0.4.2

字号可调 + 夜间地点面板放大。

- 新增 `UiTheme.FontScale`（默认 1.25）：`UiKit.ApplyFontScale` 在内容构建完成后
  遍历 `ContentRoot`，把每个 TMP 的 `fontSize`（或自动字号的 min/max）按倍率放大。
  之前的 `Scale` 只放大窗口，不放大文字，所以字依旧小。
- 所有窗口改用 `builder.ShowScaled()`：先应用字号再 Show。
- 夜间地点面板：`SetSize(640×640)`（游戏默认偏小），人物+动作区放进滚动区，
  避免动作多了把底部按钮顶掉；构建末尾手动应用字号。
- Interface 新增 **Text size** 选项（0.8–2.2）；默认窗口尺寸整体上调
  （对话 720×600、日志 760×680、商店 740×640、文件 700×620、账本 760×650）。
- 文档：`Docs/03` 新增「字号与窗口的三层调节」；README 增补 Text size 说明。

## 0.4.1

顾客立绘规格实测 + pivot 支持 + 诊断探针。

- 从游戏序列化资源里读出原版顾客立绘：`walker1_0..7`，**143×273 px，PPU 100**，
  世界高度 2.73，8 帧行走，**全身**构图。
- 访客新增 `pivot`：`center`（默认）或 `bottom`（脚踩地）。加载器只会生成中心
  pivot 的 Sprite，`bottom` 时框架用同一张纹理重新切一个底 pivot 的 Sprite。
- 新增调试动作 **「dump customer sprites」**（F9 → MODDING）：打印各顾客池前两个
  原版 sprite 的尺寸/PPU/pivot，以及店里当前顾客的 sprite 信息。
- 示例立绘改为 143×273（与游戏同比例、同像素高度）。
- 文档：`Docs/07` 增加「原版顾客的立绘规格」与 pivot 说明；README 增补规格表。

## 0.4.0

**框架 / 示例内容分离**，Lantern 正式定位为可复用的 Mod 框架。

- 示例章节整体迁到 `Samples/Undercroft/`（Content / Localization / Textures）；
  `Content/` 留给使用者，默认空。
- `Lantern.csproj` 增加 `IncludeSample` 条件嵌入；`build.ps1 -NoSample`
  产出零内容的纯框架，`verify` 允许空内容。
- 构建改为**组装**：贴图按「示例 → 你的」覆盖，本地化按 locale 合并
  （示例在前、你的在后），`zh.csv` 仍自动由 `zh-Hans.csv` 生成。
- `package.ps1` 改为从实际部署的 `Mods\Lantern` 组装，并校验 bin 与部署的哈希，
  避免游戏占用 DLL 时打出旧包。
- 校验器 `ContentProbe` 收进 `Tools/`，框架目录自包含；`validate.ps1` 扫描两个内容根。
- 新增 `Templates/`（物品/地点/NPC/白天顾客/任务/机器/势力/商店）与
  `Docs/08-开始你的内容包.md`。
- `_dev` 目录整理：调研工具收进 `_research/`，关系说明见 `_dev/README.md`。
- README 重写为「框架 + 可删示例」。

## 0.3.2

白天顾客分成「普通」与「特殊」两类，贴合游戏原有设计。

- `kind: "regular"`：只有单向台词（介绍货物与动机），不打开对话窗口；
  台词用原型自带的，或用 `speech` 自定义；由游戏正常播放并写入录音机。
- `kind: "special"`：启用框架的分支对话；对话内容通过
  `DialogUIManager.UpdateDialogHistory` 写入录音机，和原版对话一致。
- 省略 `kind` 时按「有 dialogue 即 special」自动判定，旧内容无需修改。
- 新增示例普通顾客 `lt_visitor_regular`（甲板工，三句台词，含中英文本）。
- 校验新增：special 必须有 dialogue；regular 写了 dialogue 会警告；regular 无台词会提示。
- 文档：`Docs/07` 增加「普通顾客 vs 特殊顾客」对照表。

## 0.3.1

修复「对话仍是英文」，并加入语言选项。

- 根因：中文系统里游戏的语言代码是 **`zh`**，而翻译文件名为 `zh-Hans.csv`；
  查 `zh` 失败后回退 `en`（`en` 没有对话键），最后退回 JSON 英文。
- 现在 `zh.csv` 由 `zh-Hans.csv` 在构建时自动生成，两种代码都能命中。
- 新增 `Loc.ApplyLanguage`：Mod 自己读 `Localization/<code>.csv` 作为覆盖表，
  不再完全依赖游戏的语言代码；"auto" 会在资源加载后按当前语言重新探测。
- MODS → Lantern → 选项 → **Interface → Language**：`auto / en / zh / zh-Hans`，
  切换后重开窗口即生效。
- 资源加载阶段会再次应用语言（Init 时 `LocalizationSettings` 可能还没就绪）。

## 0.3.0

夜间背景 + UI 可调 + 全量中文对话。

- **夜间背景**：新增 `background` 字段。地点背景走 `lantern:<key>`，
  对应 `Textures/Paper/<key>.jpg|png`；5 个地点各配一张 1920×1080 背景。
  此前 `backgroundKey` 传空，所以进入地点是纯黑。
- **UI 尺寸**：新增 `UiTheme`（窗口缩放、段落长度、段间距），并在
  MODS → Lantern → Interface 暴露为可调选项；长文本自动分段，解决文字重叠。
  默认窗口整体放大 1.15 倍，对话/日志/商店/文件/账本基础尺寸上调。
- **中文对话**：`zh-Hans.csv` 补齐 172 条对话与选项；对话变体节点使用
  `.v2` / `.v3` 后缀避免同键覆盖。
- 新增 `Tools/gen_backgrounds.py`；`Docs/` 增加背景与 UI 说明。
- README 重写。

## 0.2.2

修复自定义顾客立绘不生效。

- 根因：只有**省略** `sprite` 字段时才走注册逻辑；显式写了 `sprite` 只赋了
  `spriteName`，没有写进 `SpriteDict`，于是游戏按未知键回退成随机拾荒者。
- 现在两条路径都会注册，并在到店时再注册一次（防止 `SpriteDict` 重建丢失）。
- 注册失败会输出明确日志（`visitor portrait ... not found under Textures/Items/`），
  不再静默回退。
- 新增调试按钮「reset daytime visitors」：清除 `visitor.*` 状态，让一次性访客
  可以重复测试，无需新开档。
- 修复调试按钮「advance main quest」用了错误的 quest id（`the_sink` → `lt_the_sink`）。
- 文档/工具：新增 `PROJECT-STATE.md`（交接与状态）与 `Tools/archive.ps1`（快照归档）。

## 0.2.1

自定义顾客外观 + 保证首个到店 + 验证用访客。

- `sprite` 字段现在真的生效：框架从 Mod 贴图取 Sprite，注册进游戏的 `SpriteDict`，
  再赋给顾客。此前写任意 `spriteName` 会被游戏静默替换成随机拾荒者。
- 默认约定：`Textures/Items/<visitor id>.png`，无图则保留原型外观。
- 新增 `firstOfDay`：在顾客生成最后阶段插到队首，保证当天第一位到店。
- 非 `firstOfDay` 访客改为追加到队尾（按正常客流），不再抢占位置。
- 新增验证访客 `lt_visitor_test`：自定义立绘 + 到店对话 + 队首到达，`once` 只来一次。
- 文档：`Docs/07-白天访客.md` 增加「自定义外观」「当天第一个到店」两节。

## 0.2.0

新增**白天访客**：新 NPC 与新势力可以在营业时间走进店里。

- `Content/visitors/*.json`：数据驱动的白天顾客，可选 10 种原版顾客原型
  （scav / worker / lower / upper / security / tourist / rev / blackmarket / church / cartel）。
- 支持生成条件、每日概率、最早天数、冷却、一次性访客、预算、购买范围、意图。
- 到店自动打开框架对话窗口；离店执行效果；全部走同一套条件/效果 DSL。
- NPC 现在允许 `location: ""`，表示「白天专用」，不会出现在夜间地图。
- 新增示例：访客 Ash（自由港信使，黑市原型）+ 访客 Pell（存活后回访）+ 新势力 Freeport Couriers。
- 文档：`Docs/07-白天访客.md`。

## 0.1.1

修复「内容为 0」导致 Mod 看起来没生效的问题。**已在实机验证可用。**

- 修复 `JsonLoader` 的资源路径映射：嵌入资源 `Content.x.y.json` 少了一层前缀，
  所有内容都匹配不到（日志表现为 `content: 0 items, ...`）。
- 修复 NPC 文件整体丢弃：`if` 写成单个字符串无法转成 `List<string>`，现在
  单字符串与数组等价（新增 `StringListConverter`）。
- 解析改为**逐条**进行：一条坏数据只报错该条目及索引，其余内容照常加载。
- 空内容启动时输出明确诊断（列出识别到的内容资源名）。
- 研究节点的副标题改为惰性本地化（此前在 Init 阶段被固化成英文）。
- 新增 `Tools/verify.ps1`：加载构建产物、跑真实解析并打印各注册表数量；
  `build.ps1` 已内置该步骤，解析失败即构建失败。

## 0.1.0

首个可运行版本：框架 + 示例章节。

### 框架
- 内核：内容加载（嵌入资源）、交叉校验、条件/效果 DSL、玩家状态、本地化回退、`{token}` 文本展开、异常隔离日志。
- 系统：物品/机器工厂、夜间地点、对话图、任务、商店（买/卖/库存）、夜幕事件、研究树、开局/天赋、势力、掉落、剧情 tick。
- UI：对话、日志（委托/档案/关系/潮汐）、商店、文件、声明式面板、自定义账本窗口、提示条。
- 工具：`build.ps1`、`validate.ps1`、`package.ps1`、`gen_art.py`。
- 可选：`_dev/Lantern.Patches` Harmony 伴生模板（默认不安装）。

### 示例章节：下层
- 5 个夜间地点：泵房、骨市、继电器礼拜堂、淹没站台、旧站台。
- 5 个 NPC：米拉·维尔、佩尔、塞布尔、托克、老卡斯。
- 12 件物品、2 台机器（盐水蒸馏器、账本压印机）。
- 2 条任务线：沉没之地、小债。
- 2 个势力、4 个研究节点、2 个开局、2 个天赋、3 个夜幕事件、6 条档案、4 份文件、2 个声明式面板。
- 英文 + 简体中文本地化。