using System;
using System.Collections.Generic;

namespace Nikke
{
    /// <summary>
    /// Code-manual translator module.
    ///
    /// The translator has no fixed stats. Its performance / efficiency / quality
    /// bonuses are the sum of every code manual touching it in the same module
    /// bay, so more adjacent manuals = higher bonuses. Each manual counts once
    /// no matter how many sides it shares with the translator.
    ///
    /// How it hooks into the vanilla module system without Harmony:
    ///   1. a manual carries its contribution as item tags
    ///      (NK_TRANSLATOR_*_INT), written once at item creation;
    ///   2. before the machine recomputes module totals, RecomputeAll() scans
    ///      the translator's neighbours and rewrites its BONUS_PERCENTAGE_* tags;
    ///   3. ModuleEffectHelper.ResetAllTempStat copies BONUS -> TEMP and
    ///      ModuleHelper.ComputeModuleEffect sums TEMP across the bay, so the
    ///      machine's speed / power / quality follow automatically.
    ///
    /// The mod's machine factories call RecomputeAll() from their module-bay
    /// add/remove callbacks and once per production cycle. Vanilla machines use
    /// the game's own callbacks, so a translator placed there stays at 0 until
    /// this mod's machines touch it; see Docs/03.
    /// </summary>
    internal static class TranslatorModule
    {
        /// <summary>Marks the module that does the summing.</summary>
        public const string TranslatorTag = "nk_module_translator";

        /// <summary>Per-manual contribution tags (percentage points).</summary>
        public const string SourcePerformanceTag = "NK_TRANSLATOR_PERFORMANCE_INT";
        public const string SourceEfficiencyTag = "NK_TRANSLATOR_EFFICIENCY_INT";
        public const string SourceQualityTag = "NK_TRANSLATOR_QUALITY_INT";

        private const string BonusPerformance = "BONUS_PERCENTAGE_PERFORMANCE_INT";
        private const string BonusEfficiency = "BONUS_PERCENTAGE_EFFICIENCY_INT";
        private const string BonusQuality = "BONUS_PERCENTAGE_QUALITY_INT";
        private const string TempPerformance = "TEMP_PERCENTAGE_PERFORMANCE_INT";
        private const string TempEfficiency = "TEMP_PERCENTAGE_EFFICIENCY_INT";
        private const string TempQuality = "TEMP_PERCENTAGE_QUALITY_INT";

        /// <summary>Marks an item as a translator (checked by RecomputeAll).</summary>
        public static void Init(GameItem item)
        {
            if (item == null) return;
            item.EnableTag(TranslatorTag);
        }

        /// <summary>
        /// Marks an item as a code manual: writes the values the translator reads
        /// and adds a tooltip line so the card explains what it contributes.
        /// </summary>
        public static void InitSource(GameItem item, TranslatorSourceDef spec)
        {
            if (item == null || spec == null) return;

            SetInt(item, SourcePerformanceTag, spec.Performance);
            SetInt(item, SourceEfficiencyTag, spec.Efficiency);
            SetInt(item, SourceQualityTag, spec.Quality);

            string text = SourceText(spec);
            if (!string.IsNullOrEmpty(text))
                item.ModifyTag(ModuleHelper.ADDITIONAL_EFFECT_STRING,
                    state => state.Enable().SetString(text));
        }

        /// <summary>
        /// Rewrites every translator in the grid from its current neighbours.
        /// Call this before ModuleEffectHelper.OnAdded/RemovedModuleFromGrid and
        /// before MachineHelper.OnMachineActioned.
        /// </summary>
        public static void RecomputeAll(GameInventory grid)
        {
            List<GameItem> items = grid == null ? null : grid.childItems;
            if (items == null) return;

            for (int i = 0; i < items.Count; i++)
            {
                GameItem item = items[i];
                if (item == null || !item.IsTag(TranslatorTag)) continue;
                Log.Guard("translator module", () => Recompute(item));
            }
        }

        /// <summary>
        /// Wraps a module-grid slot callback so translator bonuses are refreshed
        /// before the game recomputes the machine's module totals.
        /// </summary>
        public static Action<GameItem, GameInventory, SlotMarker> Wrap(
            GameInventory grid, Action<GameItem, GameInventory, SlotMarker> inner)
        {
            return (item, inventory, slot) =>
            {
                RecomputeAll(grid);
                if (inner != null) inner(item, inventory, slot);
            };
        }

        /// <summary>
        /// Remove-side wrapper: also zero the translator being taken out, so it
        /// cannot carry stale bonuses into the player's bag or a vanilla machine.
        /// </summary>
        public static Action<GameItem, GameInventory, SlotMarker> WrapRemove(
            GameInventory grid, Action<GameItem, GameInventory, SlotMarker> inner)
        {
            return (item, inventory, slot) =>
            {
                RecomputeAll(grid);
                ClearIfTranslator(item);
                if (inner != null) inner(item, inventory, slot);
            };
        }

        /// <summary>Zeros a translator's bonuses when it leaves a module bay.</summary>
        public static void ClearIfTranslator(GameItem item)
        {
            if (item == null || !item.IsTag(TranslatorTag)) return;
            SetInt(item, BonusPerformance, 0);
            SetInt(item, BonusEfficiency, 0);
            SetInt(item, BonusQuality, 0);
            SetInt(item, TempPerformance, 0);
            SetInt(item, TempEfficiency, 0);
            SetInt(item, TempQuality, 0);
        }

        private static void Recompute(GameItem translator)
        {
            int performance = 0;
            int efficiency = 0;
            int quality = 0;

            var adjacent = translator.GetAdjacentGameItemsWithTouchingSides();
            if (adjacent != null)
            {
                foreach (var pair in adjacent)
                {
                    GameItem source = pair.Item1;
                    if (source == null || source == translator) continue;

                    performance += Int(source, SourcePerformanceTag);
                    efficiency += Int(source, SourceEfficiencyTag);
                    quality += Int(source, SourceQualityTag);
                }
            }

            SetInt(translator, BonusPerformance, performance);
            SetInt(translator, BonusEfficiency, efficiency);
            SetInt(translator, BonusQuality, quality);

            // Keep TEMP in step too: a cycle that bails out early (no power /
            // no input) never reaches ComputeAllModuleTempStat, and the tooltip
            // would otherwise show a stale "current" value.
            SetInt(translator, TempPerformance, performance);
            SetInt(translator, TempEfficiency, efficiency);
            SetInt(translator, TempQuality, quality);
        }

        private static string SourceText(TranslatorSourceDef spec)
        {
            var parts = new List<string>();
            if (spec.Performance != 0) parts.Add("性能 +" + spec.Performance + "%");
            if (spec.Efficiency != 0) parts.Add("效率 +" + spec.Efficiency + "%");
            if (spec.Quality != 0) parts.Add("品质 +" + spec.Quality + "%");
            if (parts.Count == 0) return "";
            return "代码手册：" + string.Join(" / ", parts.ToArray());
        }

        private static int Int(GameItem item, string tag)
        {
            return item.IsTag(tag) ? item.GetTagReadonly(tag).GetInt() : 0;
        }

        private static void SetInt(GameItem item, string tag, int value)
        {
            item.ModifyTag(tag, state => state.Enable().SetInt(value));
        }
    }
}