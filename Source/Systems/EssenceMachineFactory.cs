using System;
using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEngine;

namespace Nikke
{
    /// <summary>
    /// Internal-tank machine (芯尘精炼机): extract essence from rapture parts into a
    /// capped tank, synthesize core dust from tank essence + plastic material, and
    /// upgrade the tank by dropping ingots into the input grid.
    ///
    /// Driven by MachineDef.Essence; the window has two modes, a vertical red tank
    /// gauge (segmented text, so it needs no custom prefab), the usual production
    /// progress bar and a note slot. The tank and capacity live in item tags, so
    /// they persist with the machine.
    /// </summary>
    internal static class EssenceMachineFactory
    {
        private const string EssenceTag = "NK_ESSENCE_INT";
        private const string CapacityTag = "NK_ESSENCE_CAP_INT";
        private const string ModeTag = "NK_ESSENCE_MODE_INT";
        private const string RunModeTag = "NK_ESSENCE_RUN_MODE_INT";
        private const string PendingTag = "NK_ESSENCE_PENDING_INT";
        private const string SpriteTag = "NK_ESSENCE_SPRITE_INT";
        private const string CycleDayTag = "NK_ESSENCE_CYCLE_DAY_INT";

        private const int ModeExtract = 0;
        private const int ModeSynthesize = 1;

        public static GameItem Build(MachineDef def)
        {
            if (def == null || def.Essence == null) return null;
            EssenceDef cfg = def.Essence;

            var batterySlot = new GameSlotInventory();
            var moduleGrid = new GameGridInventory(
                MachineHelper.DEFAULT_MODULE_BAY_CONFIG, MachineHelper.DEFAULT_MODULE_BAY_WIDTH);
            var inputGrid = new GameGridInventory(Math.Max(2, def.InputWidth), Math.Max(2, def.InputHeight));
            var outputGrid = new GameGridInventory(Math.Max(2, def.OutputWidth), Math.Max(2, def.OutputHeight));
            var noteSlot = new GameSlotInventory();

            GameItem machine = ItemDirectory.CreateEmptyItem()
                .SetSpriteAndShapeFromMod(Ids.ModId,
                    string.IsNullOrEmpty(def.Sprite) ? def.Id : def.Sprite);

            machine.name = Loc.MachineName(def.Id, def.Name);
            machine.shortDescription = Loc.MachineDesc(def.Id, def.Desc);
            machine.flavorText = Loc.ItemFlavor(def.Id, def.Flavor ?? def.Desc);
            machine.unitValue = def.Value;

            machine.SetGameItemType(TypeHelper.MACHINE);
            machine.EnableTag(ContainerHelper.CONTAINER_TAG);
            machine.EnableTag("manufacture");
            machine.EnableTag(MachineHelper.STANDARD_MACHINE_TAG);
            machine.EnableTag(Ids.TagItem);
            machine.EnableTag(Ids.TagMachine);

            machine.ModifyTag(MachineHelper.MACHINE_PERFORMANCE_RATIO_INT, s => s.Enable().SetInt(1));
            machine.ModifyTag(MachineHelper.MACHIME_QUALITY_RATIO_INT, s => s.Enable().SetInt(1));

            // Only initialise runtime tags when absent: a save-loaded machine must
            // keep its current mode / essence / upgraded capacity.
            if (IntTag(machine, ModeTag, -1) < 0)
                machine.ModifyTag(ModeTag, s => s.Enable().SetInt(ModeExtract));
            if (IntTag(machine, EssenceTag, -1) < 0)
                machine.ModifyTag(EssenceTag, s => s.Enable().SetInt(0));
            if (IntTag(machine, CapacityTag, 0) <= 0)
                machine.ModifyTag(CapacityTag, s => s.Enable().SetInt(Math.Max(1, cfg.Capacity)));

            inputGrid.mayInventoryAddItemFunc = (item, _) =>
                GeneralHelper.IsItemOwned(item)
                && (IsExtractable(def, item)
                    || item.IsID(cfg.SynthesizeMaterial)
                    || (item.IsID(cfg.UpgradeItem) && Capacity(machine, def) < MaxCapacity(def)));

            outputGrid.mayInventoryAddItemFunc = (item, _) =>
                item != null && !string.IsNullOrEmpty(cfg.SynthesizeOutput) && item.IsID(cfg.SynthesizeOutput);

            // ---- window ---------------------------------------------------
            var progressBar = new MachineryProgressBar(0f, 120);
            var status = MachineryText.Status("状态", "空闲");
            var storageBar = new MachineryText("", 18, HorizontalAlignmentOptions.Center, false);
            storageBar.SetMinHeight(180);
            var storageInfo = MachineryText.Status("储量", "0/0");

            var captions = new List<string>
            {
                string.IsNullOrEmpty(cfg.LabelExtract) ? "提取" : cfg.LabelExtract,
                string.IsNullOrEmpty(cfg.LabelSynthesize) ? "合成" : cfg.LabelSynthesize,
            };

            MachineryRadioList modeList = null;
            modeList = new MachineryRadioList(captions, Mode(machine),
                index => OnModeChanged(machine, def, modeList, index, status));

            var control = MachineryStack.Vertical(new PixelElement[]
            {
                modeList,
                progressBar,
                storageBar,
                storageInfo,
                status,
            });

            PixelWindow window = MachineHelper.CreateMachineryWindow(true, new[]
            {
                MachineHelper.PowerPanel(batterySlot),
                MachineHelper.Panel(Loc.Ui("machine.modules", "模块"), moduleGrid, "module", true),
                MachineHelper.Panel(Loc.Ui("machine.input", "输入"), inputGrid, "input", true),
                MachineHelper.Panel(Loc.Ui("machine.output", "输出"), outputGrid, "output", true),
                MachineHelper.NotePanel(noteSlot),
                MachineHelper.Panel(Loc.Ui("machine.control", "控制"), control, "control", false),
            });

            machine.SetContentWindow(window);
            MachineHelper.SetupBatterySlot(batterySlot, machine);
            MachineHelper.SetupManualSlot(noteSlot);

            Action refreshStorage = () => UpdateStorage(machine, def, storageBar, storageInfo);
            window.openCallback = () =>
            {
                EnsureManual(def, noteSlot);
                refreshStorage();
            };

            MachineryHelper.InitMachinery(machine, Math.Max(0, def.Power));
            MachineProgressHelper.InitProgressTypeMachine(machine, Math.Max(1, def.Speed), useDefaultTooltip: false);

            if (def.Modules)
            {
                MachineHelper.SetupModuleBay(moduleGrid, machine,
                    () => UpdateStatus(machine, def, batterySlot, inputGrid, status, progressBar),
                    new[] { ModuleHelper.MODULE_TYPE_UNIVERSAL });

                moduleGrid.onSlotAddItemEndFunc =
                    TranslatorModule.Wrap(moduleGrid, moduleGrid.onSlotAddItemEndFunc);
                moduleGrid.onSlotRemoveItemEndFunc =
                    TranslatorModule.WrapRemove(moduleGrid, moduleGrid.onSlotRemoveItemEndFunc);
            }

            // Ingots dropped into the input grid upgrade the tank immediately.
            inputGrid.onSlotAddItemEndFunc = (item, _, _) =>
            {
                if (item == null || !item.IsID(cfg.UpgradeItem)) return;
                int capacity = Capacity(machine, def);
                int max = MaxCapacity(def);
                if (capacity >= max) return;

                int add = Math.Min(Math.Max(1, cfg.UpgradePerItem), max - capacity);
                item.Destroy();
                machine.ModifyTag(CapacityTag, s => s.Enable().SetInt(capacity + add));
                Log.Info("machine " + def.Id + ": capacity +" + add + " -> " + (capacity + add));
                refreshStorage();
            };

            machine.onCycleEndSlotItemFunc = (item, _, _) =>
                Cycle(item, machine, def, batterySlot, moduleGrid, inputGrid, outputGrid,
                    progressBar, status, storageBar, storageInfo);

            UpdateStorage(machine, def, storageBar, storageInfo);
            UpdateStatus(machine, def, batterySlot, inputGrid, status, progressBar);
            ModHelper.SetSource(machine, Ids.ModId, Ids.DisplayName);
            return machine;
        }

        // ------------------------------------------------------------------
        // cycle
        // ------------------------------------------------------------------

        private static void Cycle(GameItem item, GameItem machine, MachineDef def,
            GameSlotInventory batterySlot, GameGridInventory moduleGrid,
            GameGridInventory inputGrid, GameGridInventory outputGrid,
            MachineryProgressBar progressBar, MachineryText status,
            MachineryText storageBar, MachineryText storageInfo)
        {
            Log.Guard("essence machine cycle " + def.Id, () =>
            {
                TranslatorModule.RecomputeAll(moduleGrid);
                string state = MachineProgressHelper.GetMachineState(item);
                int energyUsage = MachineryHelper.GetMachinePowerUsage(item);
                EssenceDef cfg = def.Essence;

                if (state == MachineProgressHelper.STATE_READY)
                {
                    int mode = Mode(machine);
                    if (mode == ModeExtract)
                    {
                        GameItem part = FindExtractable(def, inputGrid);
                        if (part == null)
                        {
                            SetStatus(status, "待机：没有莱彻零件");
                            return;
                        }
                        if (CycledToday(machine))
                        {
                            SetStatus(status, "今天已经运转过");
                            return;
                        }
                        if (!MachineHelper.CanPower(item, batterySlot))
                        {
                            SetStatus(status, "待机：没有电力");
                            return;
                        }
                        if (!PowerHelper.DrawPowerSource(batterySlot.childItem, energyUsage))
                        {
                            SetStatus(status, "待机：没有电力");
                            return;
                        }

                        MarkCycleDay(machine);
                        int baseAmount = ExtractAmount(def, part);
                        EssenceExtractDef entry = ExtractEntry(def, part);
                        int target = entry != null && entry.Progress > 0 ? entry.Progress : def.Progress;
                        int quality = MachineryHelper.GetCurrentQualityBonus(machine);
                        int yield = baseAmount + Math.Max(0, baseAmount * quality / Math.Max(1, cfg.QualityScale));
                        string partName = ItemName(part.identifier);

                        ConsumeOne(part);
                        machine.ModifyTag(PendingTag, s => s.Enable().SetInt(yield));
                        machine.ModifyTag(RunModeTag, s => s.Enable().SetInt(ModeExtract));

                        Log.Info("essence " + def.Id + ": extract start target=" + target
                                 + " base=" + baseAmount + " quality=" + quality + " yield=" + yield);
                        StartProgress(item, machine, def, target, yield);
                        SetStateSprite(machine, def, true);
                        SetStatus(status, "提取中：" + partName + " → " + yield + " 源质");
                        AdvanceFirstCycle(item, machine, def, moduleGrid, outputGrid,
                            progressBar, status, storageBar, storageInfo);
                        LogProgress(def, item, "extract-first");
                    }
                    else
                    {
                        int essence = Essence(machine);
                        if (essence < Math.Max(1, cfg.SynthesizeCost))
                        {
                            SetStatus(status, "待机：源质不足");
                            return;
                        }
                        if (Count(inputGrid, cfg.SynthesizeMaterial) < 1)
                        {
                            SetStatus(status, "待机：缺少可塑性材料");
                            return;
                        }
                        if (!CanAccept(outputGrid, cfg.SynthesizeOutput))
                        {
                            SetStatus(status, "待机：输出区已满");
                            return;
                        }
                        if (CycledToday(machine))
                        {
                            SetStatus(status, "今天已经运转过");
                            return;
                        }
                        if (!MachineHelper.CanPower(item, batterySlot)
                            || !PowerHelper.DrawPowerSource(batterySlot.childItem, energyUsage))
                        {
                            SetStatus(status, "待机：没有电力");
                            return;
                        }

                        MarkCycleDay(machine);
                        AddEssence(machine, def, -Math.Max(1, cfg.SynthesizeCost));
                        Remove(inputGrid, cfg.SynthesizeMaterial, 1);
                        machine.ModifyTag(RunModeTag, s => s.Enable().SetInt(ModeSynthesize));
                        int synthTarget = cfg.SynthesizeProgress > 0 ? cfg.SynthesizeProgress : def.Progress;
                        Log.Info("essence " + def.Id + ": synth start target=" + synthTarget);
                        StartProgress(item, machine, def, synthTarget, 0);
                        SetStateSprite(machine, def, true);
                        SetStatus(status, "合成中：芯尘");
                        AdvanceFirstCycle(item, machine, def, moduleGrid, outputGrid,
                            progressBar, status, storageBar, storageInfo);
                        LogProgress(def, item, "synth-first");
                    }

                    UpdateStorage(machine, def, storageBar, storageInfo);
                    UpdateProgress(item, progressBar);
                }
                else if (state == MachineProgressHelper.STATE_WORKING)
                {
                    if (CycledToday(machine)) return;

                    if (!MachineHelper.CanPower(item, batterySlot)
                        || !PowerHelper.DrawPowerSource(batterySlot.childItem, energyUsage))
                    {
                        SetStatus(status, "断电：生产暂停");
                        return;
                    }

                    MarkCycleDay(machine);
                    MachineHelper.LockModuleInv(machine);
                    MachineProgressHelper.ContinueProgressTypeMachine(item);
                    MachineHelper.OnMachineActioned(machine, moduleGrid);
                    UpdateProgress(item, progressBar);

                    if (MachineProgressHelper.IsProgressTypeMachineFinished(item))
                        CompleteOperation(item, machine, def, outputGrid, progressBar, status, storageBar, storageInfo);
                }
            });
        }

        /// <summary>
        /// Finishes the current extraction/synthesis: bank the pending yield (clamped
        /// to the tank) or spawn the synthesized item, then unlock modules and go idle.
        /// </summary>
        private static void CompleteOperation(GameItem item, GameItem machine, MachineDef def,
            GameGridInventory outputGrid, MachineryProgressBar progressBar, MachineryText status,
            MachineryText storageBar, MachineryText storageInfo)
        {
            int runMode = IntTag(machine, RunModeTag, ModeExtract);
            MachineProgressHelper.FinishProgressTypeMachine(item);
            MachineHelper.UnlockModuleInv(machine);
            SetStateSprite(machine, def, false);

            if (runMode == ModeExtract)
            {
                int yield = IntTag(machine, PendingTag, 0);
                int capacity = Capacity(machine, def);
                int before = Essence(machine);
                int after = Math.Min(capacity, before + yield);
                machine.ModifyTag(EssenceTag, s => s.Enable().SetInt(after));
                int lost = Math.Max(0, before + yield - after);
                Log.Info("machine " + def.Id + ": extract +" + (after - before)
                         + " essence (" + after + "/" + capacity + ")"
                         + (lost > 0 ? ", lost " + lost : ""));
                SetStatus(status, lost > 0
                    ? "提取完成：+" + (after - before) + "，溢出 " + lost
                    : "提取完成：+" + (after - before));
            }
            else
            {
                int count = Math.Max(1, def.Essence.SynthesizeCount);
                int placed = Spawn(outputGrid, def.Essence.SynthesizeOutput, count);
                SetStatus(status, "合成完成：芯尘 ×" + placed);
            }

            machine.ModifyTag(PendingTag, s => s.Enable().SetInt(0));
            if (progressBar != null) progressBar.SetValue(0f);
            UpdateStorage(machine, def, storageBar, storageInfo);
        }

        /// <summary>
        /// Adds the first cycle of progress immediately when a run starts, so the
        /// night the player pressed start is not a wasted zero-progress night.
        /// </summary>
        private static void AdvanceFirstCycle(GameItem item, GameItem machine, MachineDef def,
            GameGridInventory moduleGrid, GameGridInventory outputGrid, MachineryProgressBar progressBar,
            MachineryText status, MachineryText storageBar, MachineryText storageInfo)
        {
            MachineProgressHelper.ContinueProgressTypeMachine(item);
            MachineHelper.OnMachineActioned(machine, moduleGrid);
            UpdateProgress(item, progressBar);

            if (MachineProgressHelper.IsProgressTypeMachineFinished(item))
                CompleteOperation(item, machine, def, outputGrid, progressBar, status, storageBar, storageInfo);
        }

        private static void StartProgress(GameItem item, GameItem machine, MachineDef def,
            int targetProgress, int pending)
        {
            item.ModifyTag(MachineProgressHelper.MACHINE_STATE_TAG,
                s => s.Enable().SetString(MachineProgressHelper.STATE_WORKING));
            item.ModifyTag(MachineProgressHelper.MACHINE_PROGRESS_CURRENT_TAG,
                s => s.Enable().SetInt(0));
            item.ModifyTag(MachineProgressHelper.MACHINE_PROGRESS_TARGET_TAG,
                s => s.Enable().SetInt(Math.Max(1, targetProgress)));
            if (pending != 0) machine.ModifyTag(PendingTag, s => s.Enable().SetInt(pending));
            MachineHelper.LockModuleInv(machine);
        }

        private static void LogProgress(MachineDef def, GameItem item, string phase)
        {
            try
            {
                var progress = MachineProgressHelper.GetProgress(item);
                Log.Info("essence " + def.Id + ": " + phase + " " + progress.Item1 + "/" + progress.Item2
                         + " finished=" + MachineProgressHelper.IsProgressTypeMachineFinished(item));
            }
            catch (Exception ex)
            {
                Log.Debug("essence progress log: " + ex.Message);
            }
        }

        // ------------------------------------------------------------------
        // storage / UI
        // ------------------------------------------------------------------

        private static void UpdateStorage(GameItem machine, MachineDef def,
            MachineryText bar, MachineryText info)
        {
            int essence = Essence(machine);
            int capacity = Capacity(machine, def);

            if (bar != null)
            {
                const int segments = 8;
                int filled = capacity <= 0 ? 0 : Mathf.Clamp(Mathf.RoundToInt(essence * segments / (float)capacity), 0, segments);
                var sb = new StringBuilder();
                for (int i = segments - 1; i >= 0; i--)
                {
                    sb.Append(i < filled
                        ? "<color=#FF3B30>\u2588\u2588\u2588\u2588</color>"
                        : "<color=#3A3A3A>\u2588\u2588\u2588\u2588</color>");
                    if (i > 0) sb.Append('\n');
                }
                bar.SetText(sb.ToString());
            }

            if (info != null)
            {
                string text = essence + "/" + capacity;
                info.SetStatus("储量", text);
                info.WithInfoLink("essence", () => text);
            }
        }

        private static void UpdateStatus(GameItem machine, MachineDef def, GameSlotInventory batterySlot,
            GameGridInventory inputGrid, MachineryText status, MachineryProgressBar progressBar)
        {
            if (machine == null) return;
            UpdateProgress(machine, progressBar);

            string state = MachineProgressHelper.GetMachineState(machine);
            if (state == MachineProgressHelper.STATE_WORKING)
            {
                SetStatus(status, MachineHelper.CanPower(machine, batterySlot)
                    ? "生产中"
                    : "断电：生产暂停");
                return;
            }

            int mode = Mode(machine);
            string hint;
            if (mode == ModeExtract)
                hint = FindExtractable(def, inputGrid) == null ? "空闲（放入莱彻零件）" : "空闲";
            else
                hint = Essence(machine) < Math.Max(1, def.Essence.SynthesizeCost)
                    ? "空闲（源质不足）"
                    : (Count(inputGrid, def.Essence.SynthesizeMaterial) < 1
                        ? "空闲（缺少可塑性材料）"
                        : "空闲");

            SetStatus(status, hint + " · 储量 " + Essence(machine) + "/" + Capacity(machine, def));
        }

        private static void OnModeChanged(GameItem machine, MachineDef def, MachineryRadioList list,
            int index, MachineryText status)
        {
            if (MachineProgressHelper.GetMachineState(machine) == MachineProgressHelper.STATE_WORKING)
            {
                // Once extraction/synthesis starts, the recipe is locked until it
                // finishes. Snap the radio back to the run mode.
                int runMode = IntTag(machine, RunModeTag, Mode(machine));
                if (list != null) list.Select(runMode, false);
                SetStatus(status, "生产中：无法切换模式");
                return;
            }

            machine.ModifyTag(ModeTag, s => s.Enable().SetInt(index == ModeSynthesize ? ModeSynthesize : ModeExtract));
            SetStatus(status, Mode(machine) == ModeSynthesize ? "合成模式" : "提取模式");
        }

        private static void UpdateProgress(GameItem machine, MachineryProgressBar bar)
        {
            if (bar == null || machine == null) return;
            try
            {
                var progress = MachineProgressHelper.GetProgress(machine);
                int target = Math.Max(1, progress.Item2);
                bar.SetValue(Mathf.Clamp01((float)progress.Item1 / target));
            }
            catch (Exception ex)
            {
                Log.Debug("essence machine progress: " + ex.Message);
            }
        }

        private static void SetStatus(MachineryText status, string text)
        {
            try { if (status != null) status.SetStatus("状态", text); }
            catch (Exception ex) { Log.Debug("essence machine status: " + ex.Message); }
        }

        // ------------------------------------------------------------------
        // values
        // ------------------------------------------------------------------

        private static int Essence(GameItem machine) => IntTag(machine, EssenceTag, 0);

        private static int Today()
        {
            try { return StoreStation.GetDayCounter(); }
            catch { return 0; }
        }

        /// <summary>True when this machine already advanced on the current day.</summary>
        private static bool CycledToday(GameItem machine)
        {
            return IntTag(machine, CycleDayTag, -1) == Today();
        }

        private static void MarkCycleDay(GameItem machine)
        {
            machine.ModifyTag(CycleDayTag, s => s.Enable().SetInt(Today()));
        }

        private static int Capacity(GameItem machine, MachineDef def)
        {
            int stored = IntTag(machine, CapacityTag, 0);
            if (stored > 0) return Math.Min(stored, MaxCapacity(def));
            return Math.Max(1, def.Essence.Capacity);
        }

        private static int MaxCapacity(MachineDef def) =>
            Math.Max(def.Essence.Capacity, def.Essence.MaxCapacity);

        private static void AddEssence(GameItem machine, MachineDef def, int delta)
        {
            int capacity = Capacity(machine, def);
            int value = Mathf.Clamp(Essence(machine) + delta, 0, capacity);
            machine.ModifyTag(EssenceTag, s => s.Enable().SetInt(value));
        }

        private static int Mode(GameItem machine) =>
            IntTag(machine, ModeTag, ModeExtract) == ModeSynthesize ? ModeSynthesize : ModeExtract;

        private static int IntTag(GameItem item, string tag, int fallback)
        {
            try
            {
                TagState state = item.GetTagReadonly(tag);
                return state == null ? fallback : state.GetInt();
            }
            catch { return fallback; }
        }

        private static bool IsExtractable(MachineDef def, GameItem item)
        {
            return item != null && ExtractAmount(def, item) > 0;
        }

        private static int ExtractAmount(MachineDef def, GameItem item)
        {
            EssenceExtractDef entry = ExtractEntry(def, item);
            return entry == null ? 0 : Math.Max(1, entry.Amount);
        }

        private static EssenceExtractDef ExtractEntry(MachineDef def, GameItem item)
        {
            if (def == null || def.Essence == null || item == null) return null;
            foreach (EssenceExtractDef entry in def.Essence.Extract)
                if (entry != null && item.IsID(entry.Item)) return entry;
            return null;
        }

        private static GameItem FindExtractable(MachineDef def, GameGridInventory grid)
        {
            List<GameItem> items = grid == null ? null : grid.childItems;
            if (items == null) return null;
            foreach (GameItem item in items)
                if (IsExtractable(def, item)) return item;
            return null;
        }

        private static int Count(GameGridInventory grid, string itemId)
        {
            List<GameItem> items = grid == null ? null : grid.childItems;
            if (items == null) return 0;
            int total = 0;
            foreach (GameItem item in items)
                if (item != null && item.IsID(itemId)) total += Math.Max(1, item.unitCount);
            return total;
        }

        private static void Remove(GameGridInventory grid, string itemId, int count)
        {
            int remaining = count;
            List<GameItem> items = grid == null ? null : grid.childItems;
            if (items == null) return;

            for (int i = items.Count - 1; i >= 0 && remaining > 0; i--)
            {
                GameItem item = items[i];
                if (item == null || !item.IsID(itemId)) continue;
                int units = Math.Max(1, item.unitCount);
                if (units <= remaining)
                {
                    remaining -= units;
                    item.Destroy();
                }
                else
                {
                    item.SetUnitCount(units - remaining);
                    remaining = 0;
                }
            }
        }

        private static void ConsumeOne(GameItem item)
        {
            if (item == null) return;
            int units = Math.Max(1, item.unitCount);
            if (units <= 1) item.Destroy();
            else item.SetUnitCount(units - 1);
        }

        private static bool CanAccept(GameGridInventory grid, string itemId)
        {
            if (string.IsNullOrEmpty(itemId)) return false;
            try
            {
                GameItem probe = ModHelper.SpawnItem(itemId);
                if (probe == null || ItemIdProbe.IsPlaceholder(probe, itemId)) return false;
                bool room = GraphUtils.CanAccept(grid, probe);
                probe.Destroy();
                return room;
            }
            catch { return false; }
        }

        private static int Spawn(GameGridInventory grid, string itemId, int count)
        {
            if (string.IsNullOrEmpty(itemId) || count <= 0) return 0;
            int placed = 0;
            for (int i = 0; i < count; i++)
            {
                GameItem one = ModHelper.SpawnItem(itemId);
                if (one == null || ItemIdProbe.IsPlaceholder(one, itemId))
                {
                    if (one != null) one.Destroy();
                    break;
                }
                one.SetUnitCount(1);
                ModHelper.SetItemOwnerShip(one, true);
                int remaining = GraphUtils.TryAcceptAll(grid, one, 1);
                if (remaining > 0 && !grid.UncheckedAccept(one))
                {
                    one.Destroy();
                    break;
                }
                placed++;
            }
            return placed;
        }

        private static string ItemName(string itemId)
        {
            if (string.IsNullOrEmpty(itemId)) return "";
            try
            {
                GameItem probe = ModHelper.SpawnItem(itemId);
                if (probe != null)
                {
                    string name = probe.name;
                    probe.Destroy();
                    if (!string.IsNullOrEmpty(name) && !name.Equals(itemId, StringComparison.Ordinal)) return name;
                }
            }
            catch { }
            return Loc.ItemDisplayName(itemId);
        }

        // ------------------------------------------------------------------
        // sprites / manual
        // ------------------------------------------------------------------

        private static void SetStateSprite(GameItem machine, MachineDef def, bool working)
        {
            string key = working
                ? (string.IsNullOrEmpty(def.SpriteWorking) ? def.Id + "_on" : def.SpriteWorking)
                : (string.IsNullOrEmpty(def.Sprite) ? def.Id : def.Sprite);

            int state = working ? 1 : 0;
            if (IntTag(machine, SpriteTag, -1) == state) return;

            try
            {
                CustomUIManager ui = CustomUIManager.Instance;
                if (ui == null) return;
                if (ui.GetModSprite(Ids.ModId, key, false) == null) return;
                machine.SetSpriteAndShapeFromMod(Ids.ModId, key);
                machine.ModifyTag(SpriteTag, s => s.Enable().SetInt(state));
            }
            catch (Exception ex)
            {
                Log.Warn("essence machine sprite " + def.Id + ": " + ex.Message);
            }
        }

        private static void EnsureManual(MachineDef def, GameSlotInventory noteSlot)
        {
            try
            {
                if (noteSlot == null || noteSlot.childItem != null) return;
                try { noteSlot.Validate(); } catch { }

                GameItem manual = ModHelper.SpawnItem("postit");
                if (manual == null) manual = DirectoryMaster.Item("postit", true);
                if (manual == null) return;

                ModHelper.SetItemOwnerShip(manual, true);
                manual.SetUnitCount(1);
                manual.name = Loc.Or("machine." + def.Id + ".manual.name",
                    string.IsNullOrEmpty(def.ManualName) ? "说明书" : def.ManualName);
                string text = Loc.Or("machine." + def.Id + ".manual.text",
                    string.IsNullOrEmpty(def.ManualText) ? GenerateManualText(def) : def.ManualText);
                manual.shortDescription = text;
                manual.flavorText = text;
                manual.SetGameItemType(TypeHelper.DOCUMENT);
                manual.EnableTag(GeneralHelper.IMPORTANT_TAG);
                manual.EnableTag(MachineHelper.MANUAL_TAG);
                manual.unitValue = 0;

                int remaining = GraphUtils.TryAcceptAll(noteSlot, manual, 1);
                if (remaining > 0 && !noteSlot.UncheckedAccept(manual))
                {
                    manual.Destroy();
                    Log.Warn("essence machine " + def.Id + ": manual rejected");
                }
            }
            catch (Exception ex)
            {
                Log.Warn("essence machine manual " + def.Id + ": " + ex.Message);
            }
        }

        private static string GenerateManualText(MachineDef def)
        {
            EssenceDef cfg = def.Essence;
            var lines = new List<string>
            {
                "电源：把电池放进电源格（耗电较高）。",
                "提取：莱彻零件 → 芯尘源质，存入机器储罐；超过容量会直接溢出损失。",
            };

            foreach (EssenceExtractDef entry in cfg.Extract)
                lines.Add("  " + ItemName(entry.Item) + " → " + entry.Amount + " 源质");

            lines.Add("合成：" + cfg.SynthesizeCost + " 源质 + 1 " + ItemName(cfg.SynthesizeMaterial)
                      + " → " + cfg.SynthesizeCount + " " + ItemName(cfg.SynthesizeOutput) + "。");
            lines.Add("容量：" + cfg.Capacity + "，每放 1 个" + ItemName(cfg.UpgradeItem)
                      + " 自动 +" + cfg.UpgradePerItem + "，上限 " + cfg.MaxCapacity + "。");
            lines.Add("模组质量提升提取量（100 质量 ≈ +25%）。");
            return string.Join("\n", lines.ToArray());
        }
    }
}