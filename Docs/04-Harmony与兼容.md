# 04 · Harmony 与兼容

## 先回答一个问题：真的需要吗？

《Probably Stolen》给了 Mod 作者一套**异常完整**的官方接口：注册物品、机器、夜间地点、事件、研究、开局、掉落表、商店、文件、面板、调试按钮，甚至跨 Mod 通信（`ModHelper.Expose/Lookup/SendMessage`）。

下面这些需求**不需要** Harmony：

| 想做的事 | 用官方接口 |
| --- | --- |
| 新物品 / 新机器 | `ModItemDirectory` + `ItemFactory` / `MachineFactory` |
| 新夜间地点 / 新 NPC / 新对话 | `ModHelper.AddAfterhourLocation` + `CustomUIBuilder` |
| 新任务、剧情、文本 | 本框架的 `quests` / `docs` / `codex` |
| 新商店、价格、库存 | 本框架的 `shops` + `AfterhourEvent` 修正值 |
| 新研究节点 | `ModHelper.AddNetworkUpgrade` |
| 新开局 / 天赋 / 难度 | `ModHelper.AddStartingScenario` / `AddStartingPerk` / `AddDifficulty` |
| 新掉落 | `ModHelper.RegisterLootTable` / `AddLootEntry` |
| 往原版界面加提示 | `ModHook.OnCreateTooltipLate` |
| 改顾客生成 | `ModHook.OnGenerateCustomer*` |
| 改难度规则 | `ModHelper.ModifyDifficulty` |
| 读游戏内部字段（只读） | `ModReflect.Get/GetStatic`（等价于反射，需注意能力声明） |

**需要 Harmony 的典型场景**（无法通过"加内容"实现，只能"改已有行为"）：

- 修改原版方法的中间逻辑（比如让所有顾客多付 10%）；
- 在某个原版动作前后插入副作用（进入地点时记日志、卖出物品时拦截）；
- 给原版类加字段/属性（`[HarmonyPatch]` + `AccessTools`）；
- 替换原版 UI 的某段构建逻辑。

判断标准很简单：**"我是想加一个新东西，还是想让旧东西 behave differently？"** 前者用官方接口，后者才上 Harmony。

---

## 能力（Capabilities）与信任机制

游戏对每个 Mod 做静态扫描，要求作者**声明**它用到的能力。声明了高风险能力，玩家在启用时会看到一次信任确认框；没声明却被扫描到，会被拒绝加载。

常见能力：

| 能力 id | 触发 | 后果 |
| --- | --- | --- |
| `dynamic-code` | 引用/调用 Harmony | 信任确认 |
| `files` | `System.IO` 读写 | 信任确认 |
| `network` | `System.Net` | 信任确认 |
| `threads` | `System.Threading` | 信任确认 |
| `reflection-external` | 反射进游戏/引擎程序集内部 | 信任确认，部分构建直接拒绝 |
| `process` / `native` | 起子进程 / 原生库 | 信任确认（部分构建直接拒绝） |
| `steam` / `steam-auth` | Steamworks 调用 | 信任确认 |

> **id 必须小写、连字符**。写成 `DynamicCode` 会被判成未知能力，加载器会跳过整个
> Mod 文件夹——控制台只有一行 `declares an unknown capability 'dynamiccode' ... skipping`，
> MODS 列表里根本看不到这个 Mod。

Nikke 主 DLL 的 `<Capabilities />` 是**空的**：它只读自己的嵌入资源（`Assembly.GetManifestResourceStream`），不碰文件、网络、线程、进程、原生库。

> 这也是为什么内容要编进 DLL 而不是放 `Content/` 目录读盘：一旦读盘就要声明 `Files`，每个玩家都要多点一次确认。

---

## 伴生 DLL 模板（推荐做法）

Harmony 补丁**不要**放进主 DLL。正确结构是主 DLL + 一个可选的补丁 DLL：

```
Mods\
  Nikke\                  ← 主 Mod，无能力，静默加载
    Nikke.dll
    manifest.xml
  nikke_patches\          ← 可选的补丁层，声明 dynamic-code
    Nikke.Patches.dll
    manifest.xml
```

`Patches` 就是可编译的伴生层（ID `nikke_patches`，构建脚本部署到 `Mods\nikke_patches`），
目前包含三个补丁：

- **`LocHelper.Get` Postfix**：当原版 `Mechanic` 表里缺 `type_*` 键时，从主 Mod 自己的 CSV 取文本，
  让议价面板「感兴趣的商品」和提示框能显示自定义类别（如「莱彻零件」）。不写共享本地化表。
- **`PlayerStore.DismissCurrentClient` Prefix**：顾客离店时，如果这场接待有过交易或对话
  （`isBusinessComplete` / `isMainDialogueStarted` / `isIntroduced` / `acceptDealDialoguePlayed`），
  把主 Mod 存档里的 `served_today` 计数 +1，供 `servedtoday` 条件与夜间地点进门判定使用。- **`CommonTooltipHelper.CreateItemTypeTooltip` Prefix**：物品带 `nk_rapture_part` 标签时，把标签临时
  加进 `GameItem.GetGameItemType()` 的列表、调用原版渲染、再移除——于是提示框类型行变成
  `[材料] [稀有] [莱彻零件]`，物品的持久类型没有被改。带递归保护（`_renderingTypeRow`）。

它只声明 `dynamic-code`；不读写文件，所以**不会**要 `files` 权限。

### 伴生清单要点

```xml
<Manifest>
  <ID>nikke_patches</ID>
  <Prerequisites>
    <ID>nikke</ID>          <!-- 保证主 Mod 先初始化 -->
  </Prerequisites>
  <Assemblies>
    <Assembly>Nikke.Patches.dll</Assembly>
  </Assemblies>
  <Capabilities>
    <Capability>dynamic-code</Capability>
  </Capabilities>
</Manifest>
```

构建（会编译并部署到 `Mods\nikke_patches`，`-NoDeploy` 只编译）：

```powershell
powershell -ExecutionPolicy Bypass -File Nikke_mod\Patches\build.ps1
```

（不装也能用主 Mod；装了游戏会为这个 Mod 单独弹一次信任框。）

---

## 补丁的三条工程纪律

### 1. 私有 Harmony ID，退出时 Unpatch

```csharp
private const string HarmonyId = "nikke.patches";   // 用你的 mod id，别用 "harmony"
_harmony = new Harmony(HarmonyId);
_harmony.PatchAll(typeof(Patches).Assembly);

public void OnDisable() => _harmony?.UnpatchAll(HarmonyId);
```

否则玩家在游戏里禁用 Mod，补丁还挂着，行为"关不掉"。

### 2. 每个补丁体 try/catch

```csharp
[HarmonyPostfix]
[HarmonyPatch(typeof(AfterhourLocation), nameof(AfterhourLocation.Arrive))]
private static void Arrive_Postfix(AfterhourLocation __instance)
{
    try { /* ... */ }
    catch (Exception ex) { Debug.LogWarning("[Patches] " + ex.Message); }
}
```

原版一次更新改了一个字段名，`__instance.foo` 就会抛 `MissingFieldException`——没有 try/catch 的话，整个方法连同原版逻辑一起崩。

### 3. 用 `nameof` + 明确的参数签名，不用字符串

```csharp
// 好：编译期检查，重构时跟着改
[HarmonyPatch(typeof(PlayerStore), nameof(PlayerStore.TryAddDirectSellingItemToTable))]

// 差：改名后静默失效，或更糟——匹配到同名重载
[HarmonyPatch("PlayerStore", "TryAddDirectSellingItemToTable")]
```

重载多的时候显式写 `new[] { typeof(string), typeof(bool) }`。

---

## 与其他 Mod 共存

### 软依赖（推荐）

不要硬依赖另一个 Mod，用条件检测：

```json
{ "text": "Ask about the shipment.", "next": "shipment", "if": "mod:some_other_mod" }
```

代码里：

```csharp
bool present = ModHelper.IsModRunning("some_other_mod");
```

### 跨 Mod 通信

不引用对方程序集也能调用：

```csharp
ModHelper.Expose(Ids.ModId, "water_price", new Func<int>(() => CurrentPrice()));
var other = ModHelper.Lookup<Func<int>>("other_mod", "water_price");
```

事件总线：

```csharp
ModHelper.OnMessage(Ids.ModId, "nk_pressure", (sender, payload) => { /* ... */ });
ModHelper.SendMessage(Ids.ModId, "nk_pressure", 15);
```

### 数据兼容

- 只**追加**存档键，不改语义；旗标名一旦发布就别改。
- 任务阶段只追加，不重排。
- 物品/地点/NPC id 永久稳定。
- 如果你的补丁要改原版方法，考虑用 `ModHook` 提供的 Late/Early 钩子代替——它们本来就是给 Mod 留的缝。

---

## 什么时候该放弃 Harmony

如果发现自己在补丁里做以下事情，先停下来想想：

- **大量 transpiler** 改原版方法体：原版一更新就全碎，且极难排查。
- **反射写私有字段**：触发 `ReflectionExternal`，且是崩溃高发区。
- **替换整个 UI 控制器**：不如用 `CustomUIBuilder` 自己开一个窗口。

经验法则：**能通过"加内容 + 官方钩子"实现的，永远优先；Harmony 只用于"必须改旧行为"的那 5%。**