using System;
using System.Collections.Generic;
using UnityEngine;

namespace Nikke
{
    /// <summary>
    /// Multi-recipe "mode" machine, driven entirely by a MachineDef from
    /// Content/machines/*.json.
    ///
    /// A definition becomes a mode machine by declaring a non-empty "modes" array:
    /// each mode has its own inputs, outputs, base/min failure chance and quality
    /// factor. The window gets a mode selector, a progress bar, a status line and a
    /// note slot; the module bay boosts speed/efficiency/quality like any machine.
    ///
    /// Rules (all data-driven):
    ///   * a run snapshots the chosen mode and the module quality when it starts, so
    ///     changing the selector or swapping modules mid-run cannot change the result;
    ///   * the module bay is locked while the machine is working;
    ///   * no power freezes progress and adds MachineDef.BlackoutPenalty to this
    ///     run's failure chance (capped at BlackoutPenaltyMax);
    ///   * a failed run produces the mode's FailOutput (or MachineDef.FailOutput);
    ///   * success runs MachineDef.OnCraft.
    /// </summary>
    internal static class ModeMachineFactory
    {
        private const string ModeTag = "NK_FACTORY_MODE_INT";
        private const string RunModeTag = "NK_FACTORY_RUN_MODE_INT";
        private const string RunQualityTag = "NK_FACTORY_RUN_QUALITY_INT";
        private const string BlackoutTag = "NK_FACTORY_BLACKOUT_INT";
        private const string CycleDayTag = "NK_FACTORY_CYCLE_DAY_INT";
        private const string SpriteTag = "NK_FACTORY_SPRITE_INT";

        private const int SpriteIdle = 0;
        private const int SpriteWorking = 1;
        private const int SpriteBroken = 2;

        public static GameItem Build(MachineDef def)
        {
            if (def == null || def.Modes == null || def.Modes.Count == 0) return null;

            var batterySlot = new GameSlotInventory();
            var moduleGrid = new GameGridInventory(
                MachineHelper.DEFAULT_MODULE_BAY_CONFIG, MachineHelper.DEFAULT_MODULE_BAY_WIDTH);
            var inputGrid = new GameGridInventory(Math.Max(2, def.InputWidth), Math.Max(2, def.InputHeight));
            var outputGrid = new GameGridInventory(Math.Max(2, def.OutputWidth), Math.Max(2, def.OutputHeight));
            var noteSlot = new GameSlotInventory();

            inputGrid.mayInventoryAddItemFunc = (item, _) =>
                GeneralHelper.IsItemOwned(item) && IsInput(def, item);

            outputGrid.mayInventoryAddItemFunc = (item, _) => IsOutput(def, item);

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
            if (IntTag(machine, ModeTag, -1) < 0)
                machine.ModifyTag(ModeTag, s => s.Enable().SetInt(0));
            if (IntTag(machine, BlackoutTag, -1) < 0)
                machine.ModifyTag(BlackoutTag, s => s.Enable().SetInt(0));

            // ---- window ---------------------------------------------------
            var progressBar = new MachineryProgressBar(0f, 120);
            var status = MachineryText.Status("状态", "空闲");

            var captions = new List<string>();
            foreach (MachineModeDef mode in def.Modes)
                captions.Add(ModeLabel(def, mode));

            MachineryRadioList modeList = null;
            modeList = new MachineryRadioList(captions, ModeIndex(machine, def),
                index => OnModeChanged(machine, def, modeList, index, status));

            var control = MachineryStack.Vertical(new PixelElement[]
            {
                modeList,
                progressBar,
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
            window.openCallback = () => EnsureManual(def, noteSlot);

            MachineryHelper.InitMachinery(machine, Math.Max(0, def.Power));
            MachineProgressHelper.InitProgressTypeMachine(machine, Math.Max(1, def.Speed), useDefaultTooltip: false);

            if (def.Modules)
            {
                MachineHelper.SetupModuleBay(moduleGrid, machine,
                    () => UpdateStatus(machine, def, batterySlot, inputGrid, status, progressBar),
                    new[] { ModuleHelper.MODULE_TYPE_UNIVERSAL });

                // The translator's bonuses depend on its neighbours, so refresh
                // them before SetupModuleBay's handlers recompute module totals.
                moduleGrid.onSlotAddItemEndFunc =
                    TranslatorModule.Wrap(moduleGrid, moduleGrid.onSlotAddItemEndFunc);
                moduleGrid.onSlotRemoveItemEndFunc =
                    TranslatorModule.WrapRemove(moduleGrid, moduleGrid.onSlotRemoveItemEndFunc);
            }

            machine.onCycleEndSlotItemFunc = (item, _, _) =>
                Cycle(item, machine, def, batterySlot, moduleGrid, inputGrid, outputGrid, progressBar, status);

            if (MachineProgressHelper.GetMachineState(machine) == MachineProgressHelper.STATE_WORKING)
                MachineHelper.LockModuleInv(machine);
            else
                MachineHelper.UnlockModuleInv(machine);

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
            MachineryProgressBar progressBar, MachineryText status)
        {
            Log.Guard("machine cycle " + def.Id, () =>
            {
                TranslatorModule.RecomputeAll(moduleGrid);
                string state = MachineProgressHelper.GetMachineState(item);
                int energyUsage = MachineryHelper.GetMachinePowerUsage(item);

                if (state == MachineProgressHelper.STATE_READY)
                {
                    int index = ModeIndex(machine, def);
                    MachineModeDef mode = def.Modes[index];

                    if (!HasInputs(mode, inputGrid))
                    {
                        SetStatus(status, "待机：缺少材料");
                        return;
                    }
                    if (!MachineHelper.CanPower(item, batterySlot))
                    {
                        SetStatus(status, "待机：没有电力");
                        return;
                    }
                    if (!HasOutputRoom(def, mode, outputGrid))
                    {
                        SetStatus(status, "待机：输出区已满");
                        return;
                    }
                    if (CycledToday(machine))
                    {
                        SetStatus(status, "今天已经运转过");
                        return;
                    }
                    if (!PowerHelper.DrawPowerSource(batterySlot.childItem, energyUsage))
                    {
                        SetStatus(status, "待机：没有电力");
                        return;
                    }

                    MarkCycleDay(machine);
                    ConsumeInputs(mode, inputGrid);

                    machine.ModifyTag(RunModeTag, s => s.Enable().SetInt(index));
                    machine.ModifyTag(RunQualityTag,
                        s => s.Enable().SetInt(MachineryHelper.GetCurrentQualityBonus(machine)));
                    machine.ModifyTag(BlackoutTag, s => s.Enable().SetInt(0));

                    item.ModifyTag(MachineProgressHelper.MACHINE_STATE_TAG,
                        s => s.Enable().SetString(MachineProgressHelper.STATE_WORKING));
                    item.ModifyTag(MachineProgressHelper.MACHINE_PROGRESS_CURRENT_TAG,
                        s => s.Enable().SetInt(0));
                    item.ModifyTag(MachineProgressHelper.MACHINE_PROGRESS_TARGET_TAG,
                        s => s.Enable().SetInt(ModeProgress(def, mode)));

                    MachineHelper.LockModuleInv(machine);
                    SetStateSprite(machine, def, SpriteWorking);
                    MachineProgressHelper.ContinueProgressTypeMachine(item);
                    MachineHelper.OnMachineActioned(machine, moduleGrid);
                    UpdateProgress(item, progressBar);

                    if (MachineProgressHelper.IsProgressTypeMachineFinished(item))
                        Finish(item, machine, def, outputGrid, progressBar, status);
                    else
                        SetStatus(status, "生产中");
                }
                else if (state == MachineProgressHelper.STATE_WORKING)
                {
                    if (CycledToday(machine)) return;

                    if (!MachineHelper.CanPower(item, batterySlot)
                        || !PowerHelper.DrawPowerSource(batterySlot.childItem, energyUsage))
                    {
                        AddBlackout(machine, def);
                        SetStateSprite(machine, def, SpriteBroken);
                        SetStatus(status, "断电：生产暂停");
                        return;
                    }

                    MarkCycleDay(machine);
                    MachineHelper.LockModuleInv(machine);
                    SetStateSprite(machine, def, SpriteWorking);
                    MachineProgressHelper.ContinueProgressTypeMachine(item);
                    MachineHelper.OnMachineActioned(machine, moduleGrid);
                    UpdateProgress(item, progressBar);

                    if (MachineProgressHelper.IsProgressTypeMachineFinished(item))
                        Finish(item, machine, def, outputGrid, progressBar, status);
                    else
                        SetStatus(status, "生产中");
                }
            });
        }

        private static void Finish(GameItem item, GameItem machine, MachineDef def,
            GameGridInventory outputGrid, MachineryProgressBar progressBar, MachineryText status)
        {
            int index = Mathf.Clamp(IntTag(machine, RunModeTag, ModeIndex(machine, def)), 0, def.Modes.Count - 1);
            MachineModeDef mode = def.Modes[index];
            int quality = IntTag(machine, RunQualityTag, 0);
            int blackouts = IntTag(machine, BlackoutTag, 0);

            MachineProgressHelper.FinishProgressTypeMachine(item);
            MachineHelper.UnlockModuleInv(machine);
            SetStateSprite(machine, def, SpriteIdle);

            int chance = FailureChance(def, mode, quality, blackouts);
            bool failed = UnityEngine.Random.Range(0, 100) < chance;

            ItemStackDef fail = mode.FailOutput ?? def.FailOutput;
            int placed = 0;

            if (failed && fail != null)
            {
                placed += SpawnStack(outputGrid, fail.Item, fail.Count);
            }
            else
            {
                foreach (ItemStackDef stack in mode.Outputs)
                    placed += SpawnStack(outputGrid, stack.Item, stack.Count);

                Effects.Run(def.OnCraft);
            }

            machine.ModifyTag(RunModeTag, s => s.Enable().SetInt(-1));
            machine.ModifyTag(RunQualityTag, s => s.Enable().SetInt(0));
            machine.ModifyTag(BlackoutTag, s => s.Enable().SetInt(0));

            if (progressBar != null) progressBar.SetValue(0f);

            Log.Info("machine " + def.Id + ": " + (failed ? "FAILED" : "OK")
                     + " mode=" + mode.Id + " quality=" + quality
                     + " blackouts=" + blackouts + " chance=" + chance
                     + "% placed=" + placed);

            if (failed)
                SetStatus(status, "生产失败：只得到 " + ItemName(fail == null ? "" : fail.Item)
                                 + "（失败率 " + chance + "%）");
            else
                SetStatus(status, "完成（失败率 " + chance + "%）");
        }

        private static int SpawnStack(GameGridInventory grid, string itemId, int count)
        {
            if (string.IsNullOrEmpty(itemId) || count <= 0) return 0;

            int placed = 0;
            for (int i = 0; i < count; i++)
            {
                GameItem one = ModHelper.SpawnItem(itemId);
                if (one == null || ItemIdProbe.IsPlaceholder(one, itemId))
                {
                    Log.Warn("machine output: cannot spawn '" + itemId + "'");
                    if (one != null) one.Destroy();
                    break;
                }

                one.SetUnitCount(1);
                // The player takes finished goods straight out of the output grid,
                // so they must already be player-owned.
                ModHelper.SetItemOwnerShip(one, true);

                // TryAcceptAll returns the number of units NOT placed (0 = success).
                int remaining = GraphUtils.TryAcceptAll(grid, one, 1);
                if (remaining > 0)
                {
                    if (grid.UncheckedAccept(one))
                    {
                        Log.Info("machine output: unchecked accept " + itemId);
                    }
                    else
                    {
                        Log.Warn("machine output: could not place " + itemId);
                        one.Destroy();
                        break;
                    }
                }
                placed++;
            }
            return placed;
        }

        // ------------------------------------------------------------------
        // ui / state
        // ------------------------------------------------------------------

        private static void OnModeChanged(GameItem machine, MachineDef def, MachineryRadioList list,
            int index, MachineryText status)
        {
            if (MachineProgressHelper.GetMachineState(machine) == MachineProgressHelper.STATE_WORKING)
            {
                int run = Mathf.Clamp(IntTag(machine, RunModeTag, ModeIndex(machine, def)), 0, def.Modes.Count - 1);
                if (list != null) list.Select(run, false);
                SetStatus(status, "生产中：无法切换产物");
                return;
            }

            machine.ModifyTag(ModeTag, s => s.Enable().SetInt(Mathf.Clamp(index, 0, def.Modes.Count - 1)));

            MachineModeDef mode = def.Modes[ModeIndex(machine, def)];
            int chance = FailureChance(def, mode, MachineryHelper.GetCurrentQualityBonus(machine), 0);
            SetStatus(status, "空闲 · 预计失败率 " + chance + "%");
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

            MachineModeDef mode = def.Modes[ModeIndex(machine, def)];
            int chance = FailureChance(def, mode, MachineryHelper.GetCurrentQualityBonus(machine), 0);
            SetStatus(status, (HasInputs(mode, inputGrid) ? "空闲" : "空闲（把材料放进输入区）")
                             + " · 预计失败率 " + chance + "%");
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
                Log.Debug("machine progress: " + ex.Message);
            }
        }

        private static void SetStatus(MachineryText status, string text)
        {
            try
            {
                if (status != null) status.SetStatus("状态", text);
            }
            catch (Exception ex)
            {
                Log.Debug("machine status: " + ex.Message);
            }
        }

        private static void AddBlackout(GameItem machine, MachineDef def)
        {
            int count = Math.Min(99, IntTag(machine, BlackoutTag, 0) + 1);
            machine.ModifyTag(BlackoutTag, s => s.Enable().SetInt(count));
            Log.Info("machine " + def.Id + ": blackout " + count + " (failure penalty +"
                     + Math.Min(def.BlackoutPenaltyMax, count * def.BlackoutPenalty) + "%)");
        }

        private static string SpriteKey(MachineDef def, int state)
        {
            switch (state)
            {
                case SpriteWorking:
                    return string.IsNullOrEmpty(def.SpriteWorking) ? def.Id + "_on" : def.SpriteWorking;
                case SpriteBroken:
                    return string.IsNullOrEmpty(def.SpriteBroken) ? def.Id + "_broken" : def.SpriteBroken;
                default:
                    return string.IsNullOrEmpty(def.Sprite) ? def.Id : def.Sprite;
            }
        }

        /// <summary>
        /// Swaps the machine's own sprite between idle / working / broken. All three
        /// images must share the same footprint (they are three 48x48 PNGs here), so
        /// the item does not change shape while placed.
        /// </summary>
        private static void SetStateSprite(GameItem machine, MachineDef def, int state, bool force = false)
        {
            if (machine == null) return;

            string key = SpriteKey(def, state);
            if (string.IsNullOrEmpty(key)) return;
            if (!force && IntTag(machine, SpriteTag, -1) == state) return;

            try
            {
                CustomUIManager ui = CustomUIManager.Instance;
                if (ui == null) return;

                Sprite sprite = ui.GetModSprite(Ids.ModId, key, false);
                if (sprite == null)
                {
                    Log.Debug("machine " + def.Id + ": sprite '" + key + "' not found");
                    return;
                }

                machine.SetSpriteAndShapeFromMod(Ids.ModId, key);
                machine.ModifyTag(SpriteTag, s => s.Enable().SetInt(state));
            }
            catch (Exception ex)
            {
                Log.Warn("machine " + def.Id + " sprite: " + ex.Message);
            }
        }

        private static int ModeIndex(GameItem machine, MachineDef def)
        {
            return Mathf.Clamp(IntTag(machine, ModeTag, 0), 0, Math.Max(0, def.Modes.Count - 1));
        }

        private static int IntTag(GameItem item, string tag, int fallback)
        {
            try
            {
                TagState state = item.GetTagReadonly(tag);
                return state == null ? fallback : state.GetInt();
            }
            catch
            {
                return fallback;
            }
        }

        private static int Today()
        {
            try { return StoreStation.GetDayCounter(); }
            catch { return 0; }
        }

        private static bool CycledToday(GameItem machine)
        {
            return IntTag(machine, CycleDayTag, -1) == Today();
        }

        private static void MarkCycleDay(GameItem machine)
        {
            machine.ModifyTag(CycleDayTag, s => s.Enable().SetInt(Today()));
        }

        // ------------------------------------------------------------------
        // failure / recipes
        // ------------------------------------------------------------------

        private static int ModeProgress(MachineDef def, MachineModeDef mode)
        {
            return Math.Max(1, mode != null && mode.Progress > 0 ? mode.Progress : def.Progress);
        }

        private static int FailureChance(MachineDef def, MachineModeDef mode, int quality, int blackouts)
        {
            int penalty = Math.Min(def.BlackoutPenaltyMax,
                Math.Max(0, blackouts) * Math.Max(0, def.BlackoutPenalty));
            int chance = mode.BaseFailChance
                         - quality * Math.Max(0, mode.QualityReduction)
                         + penalty;

            return Mathf.Clamp(chance, Math.Max(0, mode.MinFailChance), Math.Max(1, def.MaxFailChance));
        }

        private static bool IsInput(MachineDef def, GameItem item)
        {
            if (item == null) return false;
            foreach (MachineModeDef mode in def.Modes)
                foreach (ItemStackDef stack in mode.Inputs)
                    if (item.IsID(stack.Item)) return true;
            return false;
        }

        private static bool IsOutput(MachineDef def, GameItem item)
        {
            if (item == null) return false;

            foreach (MachineModeDef mode in def.Modes)
            {
                foreach (ItemStackDef stack in mode.Outputs)
                    if (item.IsID(stack.Item)) return true;
                if (mode.FailOutput != null && item.IsID(mode.FailOutput.Item)) return true;
            }

            return def.FailOutput != null && item.IsID(def.FailOutput.Item);
        }

        private static bool HasInputs(MachineModeDef mode, GameGridInventory grid)
        {
            if (mode == null || grid == null) return false;
            foreach (ItemStackDef stack in mode.Inputs)
                if (Count(grid, stack.Item) < Math.Max(1, stack.Count)) return false;
            return mode.Inputs.Count > 0;
        }

        private static void ConsumeInputs(MachineModeDef mode, GameGridInventory grid)
        {
            foreach (ItemStackDef stack in mode.Inputs)
                Remove(grid, stack.Item, Math.Max(1, stack.Count));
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

        private static bool HasOutputRoom(MachineDef def, MachineModeDef mode, GameGridInventory grid)
        {
            foreach (ItemStackDef stack in mode.Outputs)
                if (!CanAccept(grid, stack.Item)) return false;

            ItemStackDef fail = mode.FailOutput ?? def.FailOutput;
            return fail == null || CanAccept(grid, fail.Item);
        }

        private static bool CanAccept(GameGridInventory grid, string itemId)
        {
            try
            {
                GameItem probe = ModHelper.SpawnItem(itemId);
                if (probe == null || ItemIdProbe.IsPlaceholder(probe, itemId)) return false;
                bool room = GraphUtils.CanAccept(grid, probe);
                probe.Destroy();
                return room;
            }
            catch
            {
                return false;
            }
        }

        // ------------------------------------------------------------------
        // manual
        // ------------------------------------------------------------------

        private static void EnsureManual(MachineDef def, GameSlotInventory noteSlot)
        {
            try
            {
                if (noteSlot == null || noteSlot.childItem != null) return;
                try { noteSlot.Validate(); } catch { }

                GameItem manual = BuildManual(def);
                if (manual == null) return;

                int remaining = GraphUtils.TryAcceptAll(noteSlot, manual, 1);
                if (remaining > 0)
                {
                    if (noteSlot.UncheckedAccept(manual))
                    {
                        Log.Info("machine " + def.Id + ": manual unchecked accept");
                    }
                    else
                    {
                        Log.Warn("machine " + def.Id + ": manual rejected by the note slot");
                        manual.Destroy();
                    }
                }
            }
            catch (Exception ex)
            {
                Log.Warn("machine manual " + def.Id + ": " + ex.Message);
            }
        }

        private static GameItem BuildManual(MachineDef def)
        {
            try
            {
                // MachineHelper.SetupManualSlot only accepts the vanilla postit.
                GameItem manual = ModHelper.SpawnItem("postit");
                if (manual == null) manual = DirectoryMaster.Item("postit", true);
                if (manual == null)
                {
                    Log.Warn("machine " + def.Id + ": vanilla 'postit' not found");
                    return null;
                }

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
                return manual;
            }
            catch (Exception ex)
            {
                Log.Warn("machine manual " + def.Id + ": " + ex.Message);
                return null;
            }
        }

        private static string GenerateManualText(MachineDef def)
        {
            var lines = new List<string>();
            lines.Add("电源：把电池放进电源格。");
            foreach (MachineModeDef mode in def.Modes)
            {
                string input = DescribeStacks(mode.Inputs);
                string output = DescribeStacks(mode.Outputs);
                lines.Add(ModeLabel(def, mode) + "：" + input + " → " + output
                          + "（失败率 " + mode.BaseFailChance + "%）");
            }
            lines.Add("在控制格选择产物；开工后不能切换。");
            lines.Add("模组质量越高，失败率越低；断电会暂停生产并提高本次失败率。");
            if (def.FailOutput != null)
                lines.Add("失败时只得到 " + ItemName(def.FailOutput.Item) + "。");
            return string.Join("\n", lines.ToArray());
        }

        private static string DescribeStacks(List<ItemStackDef> stacks)
        {
            if (stacks == null || stacks.Count == 0) return "无";

            var parts = new List<string>();
            foreach (ItemStackDef stack in stacks)
                parts.Add(ItemName(stack.Item) + "×" + Math.Max(1, stack.Count));
            return string.Join(" + ", parts.ToArray());
        }

        private static string ModeLabel(MachineDef def, MachineModeDef mode)
        {
            string fallback = mode == null ? "" : (string.IsNullOrEmpty(mode.Label) ? mode.Id : mode.Label);
            if (mode == null || string.IsNullOrEmpty(mode.Id)) return fallback;
            return Loc.Or("machine." + def.Id + ".mode." + mode.Id, fallback);
        }

        private static string ItemName(string itemId)
        {
            if (string.IsNullOrEmpty(itemId)) return "";

            // The game fills GameItem.name with the localized name on spawn; the
            // CSV/LocHelper path can fall through to the raw id for vanilla items.
            try
            {
                GameItem probe = ModHelper.SpawnItem(itemId);
                if (probe != null)
                {
                    string name = probe.name;
                    probe.Destroy();
                    if (!string.IsNullOrEmpty(name) && !name.Equals(itemId, StringComparison.Ordinal))
                        return name;
                }
            }
            catch (Exception ex)
            {
                Log.Debug("machine item name " + itemId + ": " + ex.Message);
            }

            return Loc.ItemDisplayName(itemId);
        }
    }
}