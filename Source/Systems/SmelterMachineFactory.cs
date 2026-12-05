using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using Composition = Nikke.CadmiumItems.Composition;

namespace Nikke
{
    /// <summary>
    /// 模组化熔炉 (modular smelter), built from MachineDef.Smelter.
    ///
    /// A run starts when the input grid holds a charge between MinMassG and
    /// MaxMassG (ore / slag plus optional metal ballast). Every night the machine
    /// draws the selected temperature's power, adds its progress, and runs the
    /// catalysts sitting in the 4x6 catalyst grid. When progress reaches the
    /// target the charge is judged by its cadmium share:
    ///
    ///   >= ingotMin  → cadmium ingot (grade from purity, size from mass)
    ///   >= slagMin   → cadmium slag (can be charged again)
    ///   below        → waste slag (no longer smeltable)
    ///
    /// All state lives in item tags, so a half-smelted charge survives save/load.
    /// Numbers come from Content/machines/*.json; adding a catalyst is content only.
    /// </summary>
    internal static class SmelterMachineFactory
    {
        private const string TempTag = "NK_SMELTER_TEMP_INT";
        private const string ProgressTag = "NK_SMELTER_PROGRESS_INT";
        private const string CycleDayTag = "NK_SMELTER_CYCLE_DAY_INT";
        private const string SpriteTag = "NK_SMELTER_SPRITE_INT";
        private const string PendingTag = "NK_SMELTER_PENDING_INT";

        private const string CdTag = "NK_SMELTER_CD_G_INT";
        private const string GangueTag = "NK_SMELTER_GANGUE_G_INT";
        private const string Gangue0Tag = "NK_SMELTER_GANGUE0_G_INT";
        private const string SulfideTag = "NK_SMELTER_SULFIDE_G_INT";
        private const string RadioTag = "NK_SMELTER_RADIO_G_INT";
        private const string PreciousTag = "NK_SMELTER_PRECIOUS_G_INT";
        private const string MetalTag = "NK_SMELTER_METAL_G_INT";

        private const string CatalystTag = "nk_catalyst";
        private const string UsesTag = "NK_CATALYST_USES_INT";

        private const int PendingNone = 0;
        private const int PendingIngot = 1;
        private const int PendingSlag = 2;
        private const int PendingWaste = 3;

        private const int SpriteIdle = 0;
        private const int SpriteWorking = 1;
        private const int SpriteBroken = 2;

        // ------------------------------------------------------------------
        // build
        // ------------------------------------------------------------------

        public static GameItem Build(MachineDef def)
        {
            if (def == null || def.Smelter == null) return null;
            SmelterDef cfg = def.Smelter;

            var batterySlot = new GameSlotInventory();
            var inputGrid = new GameGridInventory(Math.Max(2, def.InputWidth), Math.Max(2, def.InputHeight));
            var catalystGrid = new GameGridInventory(
                Math.Max(1, cfg.CatalystWidth), Math.Max(1, cfg.CatalystHeight));
            var outputGrid = new GameGridInventory(Math.Max(2, def.OutputWidth), Math.Max(2, def.OutputHeight));
            var noteSlot = new GameSlotInventory();

            inputGrid.mayInventoryAddItemFunc = (item, _) =>
                GeneralHelper.IsItemOwned(item) && IsCharge(cfg, item);

            catalystGrid.mayInventoryAddItemFunc = (item, _) =>
                GeneralHelper.IsItemOwned(item) && IsCatalyst(item);

            outputGrid.mayInventoryAddItemFunc = (item, _) => IsResult(cfg, item);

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

            // Only initialise when absent: a save-loaded furnace keeps its run.
            if (IntTag(machine, TempTag, -1) < 0)
                machine.ModifyTag(TempTag, s => s.Enable().SetInt(DefaultTemp(cfg)));
            if (IntTag(machine, ProgressTag, -1) < 0)
                machine.ModifyTag(ProgressTag, s => s.Enable().SetInt(0));
            if (IntTag(machine, PendingTag, -1) < 0)
                machine.ModifyTag(PendingTag, s => s.Enable().SetInt(PendingNone));
            if (IntTag(machine, SpriteTag, -1) < 0)
                machine.ModifyTag(SpriteTag, s => s.Enable().SetInt(SpriteIdle));

            // ---- window ---------------------------------------------------
            var progressBar = new MachineryProgressBar(0f, 120);
            var status = MachineryText.Status("状态", "空闲");

            var chargeText = new MachineryText("", 14, HorizontalAlignmentOptions.Left, false);
            chargeText.SetMinHeight(46);

            var captions = new List<string>();
            foreach (SmelterTempDef temp in cfg.Temps)
            {
                if (temp == null) { captions.Add(""); continue; }
                captions.Add(Label(def, temp) + " · 电" + temp.Power + " · 进度+" + temp.Progress);
            }

            MachineryRadioList tempList = null;
            tempList = new MachineryRadioList(captions, TempIndex(machine, def),
                index => OnTempChanged(machine, def, tempList, index, catalystGrid, status,
                    chargeText, progressBar));

            var control = MachineryStack.Vertical(new PixelElement[]
            {
                tempList,
                progressBar,
                status,
                chargeText,
            });

            PixelWindow window = MachineHelper.CreateMachineryWindow(true, new[]
            {
                MachineHelper.PowerPanel(batterySlot),
                MachineHelper.Panel(Loc.Ui("machine.input", "输入"), inputGrid, "input", true),
                MachineHelper.Panel(Loc.Ui("machine.catalyst", "催化剂"), catalystGrid, "catalyst", true),
                MachineHelper.Panel(Loc.Ui("machine.output", "输出"), outputGrid, "output", true),
                MachineHelper.NotePanel(noteSlot),
                MachineHelper.Panel(Loc.Ui("machine.control", "控制"), control, "control", false),
            });

            machine.SetContentWindow(window);
            MachineHelper.SetupBatterySlot(batterySlot, machine);
            MachineHelper.SetupManualSlot(noteSlot);

            MachineryHelper.InitMachinery(machine, Math.Max(1, def.Power));
            MachineProgressHelper.InitProgressTypeMachine(machine, Math.Max(1, def.Speed), useDefaultTooltip: false);
            ApplyTemperaturePower(machine, def, catalystGrid);

            // ---- callbacks ------------------------------------------------
            Action refresh = () => UpdateAll(machine, def, batterySlot, inputGrid, catalystGrid,
                outputGrid, status, chargeText, progressBar);

            window.openCallback = () =>
            {
                EnsureManual(def, noteSlot);
                if (Pending(machine) > 0) TryPlacePending(machine, def, outputGrid, status);
                refresh();
            };

            inputGrid.onSlotAddItemEndFunc = (item, _, _) => { if (!busy) refresh(); };
            inputGrid.onSlotRemoveItemEndFunc = (item, _, _) => { if (!busy) refresh(); };

            catalystGrid.onSlotAddItemEndFunc = (item, _, _) =>
            {
                RefreshCatalystText(item, def.Smelter, IntTag(item, UsesTag, -1));
                ApplyTemperaturePower(machine, def, catalystGrid);
                if (!busy) refresh();
            };
            catalystGrid.onSlotRemoveItemEndFunc = (item, _, _) =>
            {
                // Catalysts may be pulled out mid-run: the power bonus (and any
                // future catalyst effect) stops applying from that moment.
                ApplyTemperaturePower(machine, def, catalystGrid);
                if (!busy) refresh();
            };

            outputGrid.onSlotRemoveItemEndFunc = (item, _, _) =>
            {
                if (busy) return;
                if (Pending(machine) > 0) TryPlacePending(machine, def, outputGrid, status);
                refresh();
            };

            machine.onCycleEndSlotItemFunc = (item, _, _) =>
                Cycle(item, machine, def, batterySlot, inputGrid, catalystGrid,
                    outputGrid, status, chargeText, progressBar);

            bool working = MachineProgressHelper.GetMachineState(machine) == MachineProgressHelper.STATE_WORKING;
            ApplyLockState(inputGrid, working);
            SetStateSprite(machine, def, working ? SpriteWorking : SpriteIdle, true);

            refresh();
            ModHelper.SetSource(machine, Ids.ModId, Ids.DisplayName);
            return machine;
        }

        // ------------------------------------------------------------------
        // nightly cycle
        // ------------------------------------------------------------------

        private static bool busy;

        private static void Cycle(GameItem item, GameItem machine, MachineDef def,
            GameSlotInventory batterySlot, GameGridInventory inputGrid, GameGridInventory catalystGrid,
            GameGridInventory outputGrid, MachineryText status, MachineryText chargeText,
            MachineryProgressBar progressBar)
        {
            Log.Guard("smelter cycle " + def.Id, () =>
            {
                busy = true;
                try
                {
                    SmelterDef cfg = def.Smelter;

                    // A finished-but-unplaced result blocks the furnace until the
                    // output grid has room; retry every night and on window open.
                    if (Pending(machine) > 0)
                    {
                        if (!TryPlacePending(machine, def, outputGrid, status))
                        {
                            SetStatus(status, "出炉受阻：输出区已满");
                            return;
                        }
                        UpdateAll(machine, def, batterySlot, inputGrid, catalystGrid,
                            outputGrid, status, chargeText, progressBar);
                        return;
                    }

                    // Catalysts can be swapped between nights: recompute the power
                    // draw (cryolite) before the battery check.
                    ApplyTemperaturePower(machine, def, catalystGrid);
                    string state = MachineProgressHelper.GetMachineState(item);

                    if (state == MachineProgressHelper.STATE_READY)
                    {
                        if (CycledToday(machine)) return;

                        Composition comp;
                        int itemCount;
                        GatherCharge(cfg, inputGrid, out comp, out itemCount);

                        if (itemCount == 0)
                        {
                            SetStatus(status, "待机：把神镉矿石或矿渣放进输入区");
                            return;
                        }
                        if (comp.Cd <= 0)
                        {
                            SetStatus(status, "待机：炉料里没有神镉");
                            return;
                        }
                        if (comp.Total < cfg.MinMassG)
                        {
                            SetStatus(status, "待机：炉料不足（" + CadmiumItems.Kg(comp.Total)
                                                + " / 最少 " + CadmiumItems.Kg(cfg.MinMassG) + "）");
                            return;
                        }
                        if (comp.Total > cfg.MaxMassG)
                        {
                            SetStatus(status, "待机：炉料超重（" + CadmiumItems.Kg(comp.Total)
                                                + " / 最多 " + CadmiumItems.Kg(cfg.MaxMassG) + "）");
                            return;
                        }
                        if (!MachineHelper.CanPower(item, batterySlot))
                        {
                            SmelterTempDef need = Temp(def, machine);
                            SetStatus(status, "待机：电力不足（需要 "
                                              + EffectivePower(machine, def, catalystGrid) + "）");
                            return;
                        }

                        ConsumeCharge(inputGrid);
                        WriteCharge(machine, comp);
                        SetInt(machine, Gangue0Tag, comp.Gangue);
                        SetInt(machine, ProgressTag, 0);

                        item.ModifyTag(MachineProgressHelper.MACHINE_STATE_TAG,
                            s => s.Enable().SetString(MachineProgressHelper.STATE_WORKING));
                        item.ModifyTag(MachineProgressHelper.MACHINE_PROGRESS_CURRENT_TAG,
                            s => s.Enable().SetInt(0));
                        item.ModifyTag(MachineProgressHelper.MACHINE_PROGRESS_TARGET_TAG,
                            s => s.Enable().SetInt(Math.Max(1, cfg.ProgressTarget)));

                        ApplyLockState(inputGrid, true);
                        SetStateSprite(machine, def, SpriteWorking);
                        MarkCycleDay(machine);

                        if (!MachineHelper.TryDrawCyclePower(item, batterySlot))
                        {
                            SetStatus(status, "待机：电力不足");
                            return;
                        }

                        Log.Info("smelter " + def.Id + ": charge " + comp.Total + "g cd=" + comp.Cd
                                 + "g gangue=" + comp.Gangue + "g");

                        ProcessNight(item, machine, def, inputGrid, catalystGrid, outputGrid, status, progressBar);
                    }
                    else if (state == MachineProgressHelper.STATE_WORKING)
                    {
                        if (CycledToday(machine)) return;

                        if (!MachineHelper.CanPower(item, batterySlot))
                        {
                            MarkCycleDay(machine);
                            int refund = RefundGangue(machine, def);
                            SetStateSprite(machine, def, SpriteBroken);
                            SetStatus(status, "断电：熔炼中断" + (refund > 0 ? "（脉石回流 " + refund + "g）" : ""));
                            Log.Info("smelter " + def.Id + ": blackout, gangue refund " + refund + "g");
                            return;
                        }

                        MarkCycleDay(machine);
                        MachineHelper.TryDrawCyclePower(item, batterySlot);
                        SetStateSprite(machine, def, SpriteWorking);
                        ProcessNight(item, machine, def, inputGrid, catalystGrid, outputGrid, status, progressBar);
                    }
                }
                finally
                {
                    busy = false;
                }
            });
        }

        // ------------------------------------------------------------------
        // read-only inspection (used by the ore analyzer)
        // ------------------------------------------------------------------

        /// <summary>A snapshot of what is currently inside a furnace.</summary>
        internal sealed class FurnaceReport
        {
            public bool Running;
            public bool Pending;
            public int Progress;
            public int Target;
            public string TempLabel;
            public CadmiumItems.Composition Composition;
        }

        /// <summary>
        /// Reads a furnace's run state and in-furnace composition. The analyzer
        /// item uses this; the furnace's own window deliberately does not show
        /// impurities.
        /// </summary>
        internal static FurnaceReport Inspect(GameItem furnace, MachineDef def)
        {
            if (furnace == null || def == null || def.Smelter == null) return null;
            if (!furnace.IsID(def.Id)) return null;

            try
            {
                return new FurnaceReport
                {
                    Running = MachineProgressHelper.GetMachineState(furnace)
                              == MachineProgressHelper.STATE_WORKING,
                    Pending = Pending(furnace) > 0,
                    Progress = Progress(furnace),
                    Target = Math.Max(1, def.Smelter.ProgressTarget),
                    TempLabel = Label(def, Temp(def, furnace)),
                    Composition = ReadCharge(furnace),
                };
            }
            catch (Exception ex)
            {
                Log.Debug("smelter inspect: " + ex.Message);
                return null;
            }
        }

        private static void ProcessNight(GameItem item, GameItem machine, MachineDef def,
            GameGridInventory inputGrid, GameGridInventory catalystGrid, GameGridInventory outputGrid,
            MachineryText status, MachineryProgressBar progressBar)
        {
            SmelterDef cfg = def.Smelter;
            SmelterTempDef temp = Temp(def, machine);
            Composition comp = ReadCharge(machine);

            // 1) heat removes gangue (how much depends on the temperature)
            if (temp != null) comp.Gangue = RemovePercent(comp.Gangue, temp.Gangue);

            // 2) catalysts act in slot order, each consumes one charge
            ProcessCatalysts(cfg, catalystGrid, temp, comp);

            // 3) progress
            int progress = Progress(machine) + Math.Max(1, temp == null ? 1 : temp.Progress);
            WriteCharge(machine, comp);
            SetInt(machine, ProgressTag, progress);
            item.ModifyTag(MachineProgressHelper.MACHINE_PROGRESS_CURRENT_TAG,
                s => s.Enable().SetInt(progress));
            UpdateProgress(machine, cfg, progressBar);

            if (progress >= Math.Max(1, cfg.ProgressTarget))
            {
                Finish(item, machine, def, inputGrid, outputGrid, status, progressBar);
                return;
            }

            SetStatus(status, "熔炼中：" + (temp == null ? "" : Label(def, temp))
                              + " · 进度 " + progress + "/" + cfg.ProgressTarget
                              + " · 炉料 " + CadmiumItems.Kg(comp.Total));
            Log.Info("smelter " + def.Id + ": night " + progress + "/" + cfg.ProgressTarget
                     + " cd=" + comp.Cd + "g gangue=" + comp.Gangue + "g sulfide=" + comp.Sulfide
                     + "g radio=" + comp.Radio + "g precious=" + comp.Precious + "g metal=" + comp.Metal + "g");
        }

        private static void ProcessCatalysts(SmelterDef cfg, GameGridInventory grid,
            SmelterTempDef temp, Composition comp)
        {
            List<GameItem> items = grid == null ? null : grid.childItems;
            if (items == null || items.Count == 0) return;

            int tempIndex = temp == null ? 0 : TempIndex(cfg, temp);
            var snapshot = new List<GameItem>(items);

            foreach (GameItem catalyst in snapshot)
            {
                if (catalyst == null) continue;

                SmelterCatalystDef cdef = FindCatalyst(cfg, catalyst);
                if (cdef == null) continue;

                int value = cdef.ValueAt(tempIndex);
                if (value <= 0) continue;

                switch ((cdef.Mode ?? "").ToLowerInvariant())
                {
                    case "gangue":
                        comp.Gangue = RemovePercent(comp.Gangue, value);
                        break;
                    case "sulfide":
                        comp.Sulfide = RemovePercent(comp.Sulfide, value);
                        break;
                    case "metal":
                        comp.Metal = RemovePercent(comp.Metal, value);
                        break;
                    case "purity":
                        comp.Gangue = RemovePercent(comp.Gangue, value);
                        comp.Sulfide = RemovePercent(comp.Sulfide, value);
                        comp.Radio = RemovePercent(comp.Radio, value);
                        comp.Precious = RemovePercent(comp.Precious, value);
                        comp.Metal = RemovePercent(comp.Metal, value);
                        break;
                }

                int uses = IntTag(catalyst, UsesTag, -1);
                if (uses > 0)
                {
                    uses--;
                    SetInt(catalyst, UsesTag, uses);
                    RefreshCatalystText(catalyst, cfg, uses);
                    if (uses <= 0)
                    {
                        Log.Info("smelter: catalyst '" + cdef.Tag + "' used up");
                        catalyst.Destroy();
                    }
                }
                else if (uses == 0)
                {
                    catalyst.Destroy();
                }
            }
        }

        private static void Finish(GameItem item, GameItem machine, MachineDef def,
            GameGridInventory inputGrid, GameGridInventory outputGrid,
            MachineryText status, MachineryProgressBar progressBar)
        {
            SmelterDef cfg = def.Smelter;
            Composition comp = ReadCharge(machine);
            int purity = comp.Purity;

            int kind;
            if (purity >= cfg.Result.IngotMin) kind = PendingIngot;
            else if (purity >= cfg.Result.SlagMin) kind = PendingSlag;
            else kind = PendingWaste;

            SetInt(machine, PendingTag, kind);

            MachineProgressHelper.FinishProgressTypeMachine(item);
            SetInt(machine, ProgressTag, 0);
            ApplyLockState(inputGrid, false);
            SetStateSprite(machine, def, SpriteIdle);
            if (progressBar != null) progressBar.SetValue(0f);

            bool placed = TryPlacePending(machine, def, outputGrid, status);
            Log.Info("smelter " + def.Id + ": done purity=" + purity + "% kind=" + kind
                     + " placed=" + placed + " cd=" + comp.Cd + "g total=" + comp.Total + "g");

            if (!placed)
            {
                SetStatus(status, "出炉受阻：输出区已满（取出后自动落料）");
                return;
            }

            string grade;
            if (kind == PendingIngot)
                grade = CadmiumItems.Label(cfg.Result.Grades, purity) + "神镉锭";
            else if (kind == PendingSlag)
                grade = "神镉矿渣";
            else
                grade = "熔渣废料";

            SetStatus(status, "完成：" + grade + " · 纯度 " + purity + "% · "
                              + CadmiumItems.Kg(comp.Total));
        }

        /// <summary>
        /// Tries to spawn the pending result into the output grid. Returns false
        /// when the result could not be placed; the composition stays in the
        /// machine tags so a later attempt can still produce it.
        /// </summary>
        private static bool TryPlacePending(GameItem machine, MachineDef def,
            GameGridInventory outputGrid, MachineryText status)
        {
            int kind = Pending(machine);
            if (kind == PendingNone) return true;

            SmelterDef cfg = def.Smelter;
            Composition comp = ReadCharge(machine);
            if (comp.Total <= 0)
            {
                // Something cleared the charge; drop the pending marker.
                SetInt(machine, PendingTag, PendingNone);
                return true;
            }

            GameItem result;
            if (kind == PendingIngot) result = CadmiumItems.SpawnIngot(cfg, comp);
            else if (kind == PendingSlag) result = CadmiumItems.SpawnSlag(cfg, comp);
            else result = CadmiumItems.SpawnWaste(cfg, comp);

            if (result == null) return false;

            int remaining = GraphUtils.TryAcceptAll(outputGrid, result, 1);
            if (remaining > 0 && !outputGrid.UncheckedAccept(result))
            {
                result.Destroy();
                return false;
            }

            SetInt(machine, PendingTag, PendingNone);
            ClearCharge(machine);
            return true;
        }

        // ------------------------------------------------------------------
        // charge
        // ------------------------------------------------------------------

        private static void GatherCharge(SmelterDef cfg, GameGridInventory grid,
            out CadmiumItems.Composition comp, out int itemCount)
        {
            comp = new CadmiumItems.Composition();
            itemCount = 0;

            List<GameItem> items = grid == null ? null : grid.childItems;
            if (items == null) return;

            foreach (GameItem item in items)
            {
                if (item == null) continue;

                if (IsSmeltable(cfg, item))
                {
                    comp.Add(CadmiumItems.Read(item, cfg));
                    itemCount++;
                    continue;
                }

                int ballast = BallastMass(cfg, item);
                if (ballast > 0)
                {
                    comp.Metal += ballast;
                    itemCount++;
                }
            }
        }

        private static void ConsumeCharge(GameGridInventory grid)
        {
            List<GameItem> items = grid == null ? null : grid.childItems;
            if (items == null) return;

            foreach (GameItem item in new List<GameItem>(items))
                if (item != null) item.Destroy();
        }

        private static int BallastMass(SmelterDef cfg, GameItem item)
        {
            if (item == null || cfg.Ballast == null) return 0;
            foreach (SmelterBallastDef ballast in cfg.Ballast)
            {
                if (ballast == null || string.IsNullOrEmpty(ballast.Item)) continue;
                if (!item.IsID(ballast.Item)) continue;
                return Math.Max(1, ballast.MassG) * Math.Max(1, item.unitCount);
            }
            return 0;
        }

        private static bool IsSmeltable(SmelterDef cfg, GameItem item)
        {
            if (item == null || cfg.Smeltable == null) return false;
            foreach (string id in cfg.Smeltable)
                if (!string.IsNullOrEmpty(id) && item.IsID(id)) return true;
            return false;
        }

        private static bool IsCharge(SmelterDef cfg, GameItem item)
        {
            return IsSmeltable(cfg, item) || BallastMass(cfg, item) > 0;
        }

        private static bool IsCatalyst(GameItem item)
        {
            return item != null && item.IsTag(CatalystTag);
        }

        private static bool IsResult(SmelterDef cfg, GameItem item)
        {
            if (item == null || cfg.Result == null) return false;
            return item.IsID(cfg.Result.Ingot) || item.IsID(cfg.Result.Slag) || item.IsID(cfg.Result.Waste);
        }

        private static SmelterCatalystDef FindCatalyst(SmelterDef cfg, GameItem item)
        {
            if (cfg.Catalysts == null || item == null) return null;
            foreach (SmelterCatalystDef catalyst in cfg.Catalysts)
            {
                if (catalyst == null || string.IsNullOrEmpty(catalyst.Tag)) continue;
                if (item.IsTag(catalyst.Tag)) return catalyst;
            }
            return null;
        }

        private static void WriteCharge(GameItem machine, CadmiumItems.Composition comp)
        {
            SetInt(machine, CdTag, comp.Cd);
            SetInt(machine, GangueTag, comp.Gangue);
            SetInt(machine, SulfideTag, comp.Sulfide);
            SetInt(machine, RadioTag, comp.Radio);
            SetInt(machine, PreciousTag, comp.Precious);
            SetInt(machine, MetalTag, comp.Metal);
        }

        private static CadmiumItems.Composition ReadCharge(GameItem machine)
        {
            return new CadmiumItems.Composition
            {
                Cd = IntTag(machine, CdTag, 0),
                Gangue = IntTag(machine, GangueTag, 0),
                Sulfide = IntTag(machine, SulfideTag, 0),
                Radio = IntTag(machine, RadioTag, 0),
                Precious = IntTag(machine, PreciousTag, 0),
                Metal = IntTag(machine, MetalTag, 0),
            };
        }

        private static void ClearCharge(GameItem machine)
        {
            SetInt(machine, CdTag, 0);
            SetInt(machine, GangueTag, 0);
            SetInt(machine, SulfideTag, 0);
            SetInt(machine, RadioTag, 0);
            SetInt(machine, PreciousTag, 0);
            SetInt(machine, MetalTag, 0);
            SetInt(machine, Gangue0Tag, 0);
        }

        private static int RefundGangue(GameItem machine, MachineDef def)
        {
            int initial = IntTag(machine, Gangue0Tag, 0);
            int current = IntTag(machine, GangueTag, 0);
            int removed = Math.Max(0, initial - current);
            if (removed <= 0) return 0;

            int refund = removed * Math.Max(0, def.Smelter.BlackoutGangueRefund) / 100;
            if (refund <= 0) refund = 1;

            int next = Math.Min(initial, current + refund);
            refund = next - current;
            SetInt(machine, GangueTag, next);
            return refund;
        }

        private static int RemovePercent(int amount, int percent)
        {
            if (amount <= 0 || percent <= 0) return Math.Max(0, amount);
            int cut = Math.Max(1, amount * percent / 100);
            return Math.Max(0, amount - cut);
        }

        // ------------------------------------------------------------------
        // temperature
        // ------------------------------------------------------------------

        private static int DefaultTemp(SmelterDef cfg)
        {
            int count = cfg.Temps == null ? 0 : cfg.Temps.Count;
            if (count == 0) return 0;
            return Math.Min(count - 1, 1); // middle setting when present
        }

        private static int TempIndex(GameItem machine, MachineDef def)
        {
            int count = def.Smelter.Temps == null ? 0 : def.Smelter.Temps.Count;
            if (count == 0) return 0;
            return Mathf.Clamp(IntTag(machine, TempTag, DefaultTemp(def.Smelter)), 0, count - 1);
        }

        private static SmelterTempDef Temp(MachineDef def, GameItem machine)
        {
            List<SmelterTempDef> temps = def.Smelter.Temps;
            if (temps == null || temps.Count == 0) return null;
            return temps[TempIndex(machine, def)];
        }

        private static int TempIndex(SmelterDef cfg, SmelterTempDef temp)
        {
            if (cfg.Temps == null || temp == null) return 0;
            return Mathf.Clamp(cfg.Temps.IndexOf(temp), 0, Math.Max(0, cfg.Temps.Count - 1));
        }

        private static void OnTempChanged(GameItem machine, MachineDef def, MachineryRadioList list,
            int index, GameGridInventory catalystGrid, MachineryText status, MachineryText chargeText,
            MachineryProgressBar progressBar)
        {
            int count = def.Smelter.Temps == null ? 0 : def.Smelter.Temps.Count;
            if (count == 0) return;

            int clamped = Mathf.Clamp(index, 0, count - 1);
            SetInt(machine, TempTag, clamped);
            ApplyTemperaturePower(machine, def, catalystGrid);

            SmelterTempDef temp = def.Smelter.Temps[clamped];
            string message = "今晚温度：" + Label(def, temp)
                             + "（耗电 " + EffectivePower(machine, def, catalystGrid)
                             + "，进度 +" + temp.Progress + "）";
            SetStatus(status, message);
            Log.Info("smelter " + def.Id + ": temperature -> " + temp.Id
                     + " (power " + EffectivePower(machine, def, catalystGrid) + ")");
        }

        /// <summary>
        /// Keeps the machine's drawn-power tags aligned with the selected
        /// temperature minus any cryolite-style power catalysts, so both the
        /// nightly draw and the tooltip use the real number.
        /// </summary>
        private static void ApplyTemperaturePower(GameItem machine, MachineDef def,
            GameGridInventory catalystGrid)
        {
            int power = EffectivePower(machine, def, catalystGrid);
            SetInt(machine, MachineryHelper.MACHINERY_DRAWN_POWER, power);
            SetInt(machine, MachineryHelper.MACHINERY_DRAWN_POWER_BASE, power);
        }

        /// <summary>Temperature power after power-catalyst reductions (capped at 75%).</summary>
        private static int EffectivePower(GameItem machine, MachineDef def, GameGridInventory catalystGrid)
        {
            SmelterTempDef temp = Temp(def, machine);
            int power = temp == null ? Math.Max(1, def.Power) : Math.Max(1, temp.Power);

            int reduction = PowerReduction(def, machine, catalystGrid);
            if (reduction <= 0) return power;

            reduction = Mathf.Clamp(reduction, 0, 75);
            return Math.Max(1, power * (100 - reduction) / 100);
        }

        /// <summary>Sum of the power-mode catalyst values at the current temperature.</summary>
        private static int PowerReduction(MachineDef def, GameItem machine, GameGridInventory catalystGrid)
        {
            List<GameItem> items = catalystGrid == null ? null : catalystGrid.childItems;
            if (items == null || items.Count == 0) return 0;

            SmelterDef cfg = def.Smelter;
            int tempIndex = TempIndex(machine, def);
            int total = 0;
            foreach (GameItem item in items)
            {
                if (item == null || !IsCatalyst(item)) continue;
                SmelterCatalystDef cdef = FindCatalyst(cfg, item);
                if (cdef == null) continue;
                if (!string.Equals(cdef.Mode, "power", StringComparison.OrdinalIgnoreCase)) continue;
                total += Math.Max(0, cdef.ValueAt(tempIndex));
            }
            return total;
        }

        private static string Label(MachineDef def, SmelterTempDef temp)
        {
            if (temp == null) return "";
            string fallback = string.IsNullOrEmpty(temp.Label) ? (temp.Id ?? "") : temp.Label;
            if (string.IsNullOrEmpty(temp.Id)) return fallback;
            return Loc.Or("machine." + def.Id + ".temp." + temp.Id, fallback);
        }

        // ------------------------------------------------------------------
        // ui
        // ------------------------------------------------------------------

        private static void UpdateAll(GameItem machine, MachineDef def, GameSlotInventory batterySlot,
            GameGridInventory inputGrid, GameGridInventory catalystGrid, GameGridInventory outputGrid,
            MachineryText status, MachineryText chargeText, MachineryProgressBar progressBar)
        {
            if (machine == null || def == null || def.Smelter == null) return;
            SmelterDef cfg = def.Smelter;
            ApplyTemperaturePower(machine, def, catalystGrid);

            string state = MachineProgressHelper.GetMachineState(machine);
            SmelterTempDef temp = Temp(def, machine);
            int power = EffectivePower(machine, def, catalystGrid);

            if (state == MachineProgressHelper.STATE_WORKING)
            {
                CadmiumItems.Composition comp = ReadCharge(machine);
                int progress = Progress(machine);
                UpdateProgress(machine, cfg, progressBar);
                SetStatus(status, MachineHelper.CanPower(machine, batterySlot)
                    ? "熔炼中：" + Label(def, temp) + " · " + progress + "/" + cfg.ProgressTarget
                      + " · 耗电 " + power
                    : "断电：熔炼中断（恢复供电后继续）");

                // The furnace itself only reports the charge weight; composition and
                // catalyst setup are for the player to work out (use the analyzer).
                chargeText.SetText("炉内：" + CadmiumItems.Kg(comp.Total));
                return;
            }

            if (Pending(machine) > 0)
            {
                CadmiumItems.Composition comp = ReadCharge(machine);
                SetStatus(status, "出炉受阻：输出区已满");
                chargeText.SetText("待出炉：" + CadmiumItems.Kg(comp.Total));
                return;
            }

            CadmiumItems.Composition gathered;
            int count;
            GatherCharge(cfg, inputGrid, out gathered, out count);
            int mass = gathered.Total;

            if (count == 0)
                SetStatus(status, "空闲：放入神镉矿石 / 矿渣（一炉 " + CadmiumItems.Kg(cfg.MinMassG)
                                 + "–" + CadmiumItems.Kg(cfg.MaxMassG) + "）");
            else if (gathered.Cd <= 0)
                SetStatus(status, "空闲：炉料里没有神镉");
            else if (mass < cfg.MinMassG)
                SetStatus(status, "空闲：炉料不足（" + CadmiumItems.Kg(mass) + " / "
                                 + CadmiumItems.Kg(cfg.MinMassG) + "）");
            else if (mass > cfg.MaxMassG)
                SetStatus(status, "空闲：炉料超重（" + CadmiumItems.Kg(mass) + " / "
                                 + CadmiumItems.Kg(cfg.MaxMassG) + "）");
            else
                SetStatus(status, "空闲：可以开炉（" + CadmiumItems.Kg(mass) + "）");

            chargeText.SetText(count == 0
                ? "输入：" + CadmiumItems.Kg(cfg.MinMassG) + "–" + CadmiumItems.Kg(cfg.MaxMassG) + " 炉料"
                : "待熔：" + CadmiumItems.Kg(mass)
                  + (gathered.Cd > 0 ? "" : "\n（没有神镉，炼不出东西）"));
            UpdateProgress(machine, cfg, progressBar);
        }

        private static void RefreshCatalystText(GameItem catalyst, SmelterDef cfg, int uses)
        {
            if (catalyst == null || cfg == null) return;
            SmelterCatalystDef cdef = FindCatalyst(cfg, catalyst);
            if (cdef == null) return;

            string text = string.IsNullOrEmpty(cdef.Text) ? "熔炉催化剂。" : cdef.Text;
            catalyst.shortDescription = text + "\n" + (uses > 0 ? "剩余 " + uses + " 次" : "不限次数");
        }

        private static void UpdateProgress(GameItem machine, SmelterDef cfg, MachineryProgressBar bar)
        {
            if (bar == null || machine == null) return;
            int target = Math.Max(1, cfg.ProgressTarget);
            bar.SetValue(Mathf.Clamp01((float)Progress(machine) / target));
        }

        private static void SetStatus(MachineryText status, string text)
        {
            try { if (status != null) status.SetStatus("状态", text); }
            catch (Exception ex) { Log.Debug("smelter status: " + ex.Message); }
        }

        private static void ApplyLockState(GameGridInventory inputGrid, bool locked)
        {
            try
            {
                if (inputGrid == null) return;
                if (locked) inputGrid.LockInv();
                else inputGrid.UnlockInv();
            }
            catch (Exception ex)
            {
                Log.Debug("smelter lock: " + ex.Message);
            }
        }

        // ------------------------------------------------------------------
        // sprite / manual
        // ------------------------------------------------------------------

        private static void SetStateSprite(GameItem machine, MachineDef def, int state, bool force = false)
        {
            if (machine == null) return;

            string key;
            switch (state)
            {
                case SpriteWorking:
                    key = string.IsNullOrEmpty(def.SpriteWorking) ? def.Id + "_on" : def.SpriteWorking;
                    break;
                case SpriteBroken:
                    key = string.IsNullOrEmpty(def.SpriteBroken) ? def.Id + "_broken" : def.SpriteBroken;
                    break;
                default:
                    key = string.IsNullOrEmpty(def.Sprite) ? def.Id : def.Sprite;
                    break;
            }

            if (string.IsNullOrEmpty(key)) return;
            if (!force && IntTag(machine, SpriteTag, -1) == state) return;

            try
            {
                CustomUIManager ui = CustomUIManager.Instance;
                if (ui == null) return;
                if (ui.GetModSprite(Ids.ModId, key, false) == null)
                {
                    Log.Debug("smelter " + def.Id + ": sprite '" + key + "' not found");
                    return;
                }

                machine.SetSpriteAndShapeFromMod(Ids.ModId, key);
                SetInt(machine, SpriteTag, state);
            }
            catch (Exception ex)
            {
                Log.Warn("smelter " + def.Id + " sprite: " + ex.Message);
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
                    Log.Warn("smelter " + def.Id + ": manual rejected");
                }
            }
            catch (Exception ex)
            {
                Log.Warn("smelter manual " + def.Id + ": " + ex.Message);
            }
        }

        private static string GenerateManualText(MachineDef def)
        {
            SmelterDef cfg = def.Smelter;
            var lines = new List<string>
            {
                "电源：电池放进电源格；温度越高耗电越多。",
                "炉料：神镉矿石 / 神镉矿渣，一炉 " + CadmiumItems.Kg(cfg.MinMassG)
                    + "–" + CadmiumItems.Kg(cfg.MaxMassG) + "，可用金属锭配重。",
                "温度：白天选择，决定当晚的耗电、进度和去脉石效率。",
            };

            foreach (SmelterTempDef temp in cfg.Temps)
            {
                if (temp == null) continue;
                lines.Add("  " + Label(def, temp) + "：电 " + temp.Power + "，进度 +" + temp.Progress
                          + "，脉石 −" + temp.Gangue + "%");
            }

            lines.Add("催化剂：放进催化剂格，每晚按温度生效并消耗次数。");
            lines.Add("结算：神镉 ≥" + cfg.Result.IngotMin + "% 出锭（按纯度分级），≥"
                      + cfg.Result.SlagMin + "% 出矿渣（可再炼），其余为废料。");
            return string.Join("\n", lines.ToArray());
        }

        // ------------------------------------------------------------------
        // tags
        // ------------------------------------------------------------------

        private static int Pending(GameItem machine) => IntTag(machine, PendingTag, PendingNone);

        private static int Progress(GameItem machine) => IntTag(machine, ProgressTag, 0);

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
            SetInt(machine, CycleDayTag, Today());
        }

        private static int IntTag(GameItem item, string tag, int fallback)
        {
            if (item == null) return fallback;
            try
            {
                TagState state = item.GetTagReadonly(tag);
                return state == null ? fallback : state.GetInt();
            }
            catch { return fallback; }
        }

        private static void SetInt(GameItem item, string tag, int value)
        {
            if (item == null || string.IsNullOrEmpty(tag)) return;
            try { item.ModifyTag(tag, s => s.Enable().SetInt(value)); }
            catch (Exception ex) { Log.Debug("smelter tag " + tag + ": " + ex.Message); }
        }
    }
}