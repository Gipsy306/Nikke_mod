using System;
using System.Collections.Generic;

namespace Nikke
{
    /// <summary>
    /// Generic production machine: battery slot + module bay + input grid + output
    /// grid, driven entirely by a MachineDef (inputs, outputs, power, speed,
    /// progress). This is the vanilla progress-machine pattern, parameterised: a
    /// new machine is one JSON block plus one PNG, and no new C#.
    ///
    /// Need behaviour JSON cannot express (a chance to jam, a random output, a
    /// quest flag on completion)? Put it in MachineDef.OnCraft as effects, or
    /// write a dedicated factory in your content project and register it with
    /// MachineFactory.RegisterCustom.
    /// </summary>
    internal static class MachineFactory
    {
        public static GameItem Build(MachineDef def)
        {
            if (def == null) return null;

            // Machines with an internal essence tank get the custom builder.
            if (def.Essence != null)
                return EssenceMachineFactory.Build(def);

            // Modular smelters (ore composition, temperature, catalysts).
            if (def.Smelter != null)
                return SmelterMachineFactory.Build(def);

            // Multi-recipe definitions are handled by the mode machine factory.
            if (def.Modes != null && def.Modes.Count > 0)
                return ModeMachineFactory.Build(def);

            // ---- window layout ------------------------------------------------
            var window = new PixelWindow(true);
            var mainGrid = new GridPixelElement(5, 2, true);

            var batterySlot = new GameSlotInventory();
            var moduleGrid = new GameGridInventory(
                MachineHelper.DEFAULT_MODULE_BAY_CONFIG, MachineHelper.DEFAULT_MODULE_BAY_WIDTH);
            var inputGrid = new GameGridInventory(def.InputWidth, def.InputHeight);
            var outputGrid = new GameGridInventory(def.OutputWidth, def.OutputHeight);

            inputGrid.mayInventoryAddItemFunc = (item, _) =>
                GeneralHelper.IsItemOwned(item) && IsInput(def, item);

            outputGrid.mayInventoryAddItemFunc = (item, _) => IsOutput(def, item);

            var batteryLabel = new TagElement().SetText(Loc.Ui("machine.battery", "Power"));
            var moduleLabel = new TagElement().SetText(Loc.Ui("machine.modules", "Modules"));
            var inputLabel = new TagElement().SetText(Loc.Ui("machine.input", "Input"));
            var outputLabel = new TagElement().SetText(Loc.Ui("machine.output", "Output"));

            mainGrid.Attach(batteryLabel, 0, 0, minimumHeight: 20, minimumWidth: 20);
            mainGrid.Attach(moduleLabel, 1, 0, minimumHeight: 20, minimumWidth: 20);
            mainGrid.Attach(inputLabel, 2, 0, minimumHeight: 20, minimumWidth: 40);
            mainGrid.Attach(outputLabel, 3, 0, minimumHeight: 20, minimumWidth: 40);

            mainGrid.Attach(batterySlot, 0, 1, minimumHeight: 50, minimumWidth: 20);
            mainGrid.Attach(moduleGrid, 1, 1, minimumHeight: 50, minimumWidth: 20);
            mainGrid.Attach(inputGrid, 2, 1, minimumHeight: 50, minimumWidth: 40);
            mainGrid.Attach(outputGrid, 3, 1, minimumHeight: 100, minimumWidth: 40);
            window.Attach(mainGrid);

            // ---- machine item -------------------------------------------------
            GameItem machine = ItemDirectory.CreateEmptyItem()
                .SetContentWindow(window)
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

            MachineHelper.SetupBatterySlot(batterySlot, machine);
            MachineryHelper.InitMachinery(machine, def.Power);
            MachineProgressHelper.InitProgressTypeMachine(machine, def.Speed, useDefaultTooltip: false);
            machine.ModifyTag(MachineHelper.MACHINE_PERFORMANCE_RATIO_INT, state => state.Enable().SetInt(1));

            // ---- module bay ---------------------------------------------------
            if (def.Modules)
            {
                string[] allowedModules = { ModuleHelper.MODULE_TYPE_UNIVERSAL };
                ContainerHelper.AllowOnlyTaggedItemsOr(moduleGrid, allowedModules, true);

                moduleGrid.onSlotAddItemEndFunc = (addedItem, unusedInventory, unusedSlot) =>
                {
                    TranslatorModule.RecomputeAll(moduleGrid);
                    ModuleEffectHelper.OnAddedModuleToGrid(addedItem, machine, moduleGrid.childItems);
                    if (addedItem.IsTag(ModuleHelper.MODULE_TAG))
                    {
                        ModuleHelper.ComputeModuleEffect(moduleGrid, addedItem, machine);
                        ModuleHelper.ApplyBasicModuleEffect(moduleGrid, addedItem, machine);
                    }
                    MachineryHelper.UpdatePowerUsageProcessTypeMachine(machine);
                };

                moduleGrid.onSlotRemoveItemEndFunc = (removedItem, unusedInventory, unusedSlot) =>
                {
                    TranslatorModule.RecomputeAll(moduleGrid);
                    TranslatorModule.ClearIfTranslator(removedItem);
                    ModuleEffectHelper.OnRemovedModuleFromGrid(removedItem, machine, moduleGrid.childItems);
                    if (removedItem.IsTag(ModuleHelper.MODULE_TAG))
                    {
                        ModuleHelper.ComputeModuleEffect(moduleGrid, removedItem, machine);
                        ModuleHelper.ApplyBasicModuleEffect(moduleGrid, removedItem, machine);
                    }
                    MachineryHelper.UpdatePowerUsageProcessTypeMachine(machine);
                };
            }

            // ---- production cycle ---------------------------------------------
            machine.onCycleEndSlotItemFunc = (item, _, _) =>
            {
                Log.Guard("machine cycle " + def.Id, () =>
                {
                    TranslatorModule.RecomputeAll(moduleGrid);
                    int energyUsage = MachineryHelper.GetMachinePowerUsage(item);
                    if (!MachineHelper.CanPower(item, batterySlot)) return;
                    if (!CanAcceptOutputs(def, outputGrid)) return;

                    string state = MachineProgressHelper.GetMachineState(item);

                    if (state == MachineProgressHelper.STATE_READY)
                    {
                        if (!HasInputs(def, inputGrid)) return;

                        PowerHelper.DrawPowerSource(batterySlot.childItem, energyUsage);

                        item.ModifyTag(MachineProgressHelper.MACHINE_STATE_TAG,
                            s => s.Enable().SetString(MachineProgressHelper.STATE_WORKING));
                        item.ModifyTag(MachineProgressHelper.MACHINE_PROGRESS_CURRENT_TAG,
                            s => s.Enable().SetInt(0));
                        item.ModifyTag(MachineProgressHelper.MACHINE_PROGRESS_TARGET_TAG,
                            s => s.Enable().SetInt(def.Progress));

                        MachineProgressHelper.ContinueProgressTypeMachine(item);
                        MachineHelper.OnMachineActioned(machine, moduleGrid);

                        if (MachineProgressHelper.IsProgressTypeMachineFinished(item))
                            Finish(item, def, inputGrid, outputGrid);
                    }
                    else if (state == MachineProgressHelper.STATE_WORKING)
                    {
                        PowerHelper.DrawPowerSource(batterySlot.childItem, energyUsage);

                        MachineProgressHelper.ContinueProgressTypeMachine(item);
                        MachineHelper.OnMachineActioned(machine, moduleGrid);

                        if (MachineProgressHelper.IsProgressTypeMachineFinished(item))
                        {
                            if (!HasInputs(def, inputGrid))
                            {
                                MachineProgressHelper.FinishProgressTypeMachine(item);
                                return;
                            }
                            Finish(item, def, inputGrid, outputGrid);
                        }
                    }
                });
            };

            ModHelper.SetSource(machine, Ids.ModId, Ids.DisplayName);
            return machine;
        }

        // ------------------------------------------------------------------
        // inputs / outputs
        // ------------------------------------------------------------------

        private static bool IsInput(MachineDef def, GameItem item)
        {
            foreach (ItemStackDef stack in def.Inputs)
                if (item.IsID(stack.Item)) return true;
            return false;
        }

        private static bool IsOutput(MachineDef def, GameItem item)
        {
            foreach (ItemStackDef stack in def.Outputs)
                if (item.IsID(stack.Item)) return true;
            return false;
        }

        private static int CountIn(GameGridInventory grid, string itemId)
        {
            List<GameItem> items = grid == null ? null : grid.childItems;
            if (items == null) return 0;

            int total = 0;
            foreach (GameItem item in items)
            {
                if (item == null || !item.IsID(itemId)) continue;
                total += Math.Max(1, item.unitCount);
            }
            return total;
        }

        private static bool HasInputs(MachineDef def, GameGridInventory grid)
        {
            foreach (ItemStackDef stack in def.Inputs)
                if (CountIn(grid, stack.Item) < Math.Max(1, stack.Count)) return false;
            return true;
        }

        private static void Consume(MachineDef def, GameGridInventory grid)
        {
            foreach (ItemStackDef stack in def.Inputs)
                ConsumeOne(grid, stack.Item, Math.Max(1, stack.Count));
        }

        private static void ConsumeOne(GameGridInventory grid, string itemId, int count)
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

        private static bool CanAcceptOutputs(MachineDef def, GameGridInventory outputGrid)
        {
            foreach (ItemStackDef stack in def.Outputs)
            {
                GameItem probe = DirectoryMaster.Item(stack.Item);
                if (probe == null) return false;
                bool room = GraphUtils.CanAccept(outputGrid, probe);
                probe.Destroy();
                if (!room) return false;
            }
            return true;
        }

        private static void Finish(GameItem machine, MachineDef def,
            GameGridInventory inputGrid, GameGridInventory outputGrid)
        {
            MachineProgressHelper.FinishProgressTypeMachine(machine);
            Consume(def, inputGrid);

            foreach (ItemStackDef stack in def.Outputs)
            {
                int count = Math.Max(1, stack.Count);
                for (int i = 0; i < count; i++)
                {
                    GameItem output = DirectoryMaster.Item(stack.Item);
                    if (output == null) continue;
                    GraphUtils.TryAcceptAll(outputGrid, output, count);
                }
            }

            Effects.Run(def.OnCraft);
        }

        // ------------------------------------------------------------------
        // registration
        // ------------------------------------------------------------------

        public static void Register(ModItemDirectory directory)
        {
            if (directory == null) return;

            foreach (MachineDef def in ContentDb.Machines)
            {
                MachineDef captured = def;
                try
                {
                    directory.Add(captured.Id, () => Build(captured));
                }
                catch (Exception ex)
                {
                    Log.Error("register machine " + captured.Id + ": " + ex.Message);
                }
            }

            Log.Info(ContentDb.Machines.Count + " machines registered");
        }

        /// <summary>
        /// Escape hatch for a hand-written machine: the factory owns the item, the
        /// framework owns the id, the save and the localization convention.
        /// </summary>
        public static void RegisterCustom(ModItemDirectory directory, string id, Func<GameItem> factory)
        {
            if (directory == null || string.IsNullOrEmpty(id) || factory == null) return;
            try
            {
                directory.Add(id, factory);
                Log.Info("custom machine registered: " + id);
            }
            catch (Exception ex)
            {
                Log.Error("register custom machine " + id + ": " + ex.Message);
            }
        }
    }
}