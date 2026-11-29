using System;
using UnityEngine;

namespace Nikke
{
    /// <summary>
    /// Adds content-specific category labels to item tooltips.
    ///
    /// Why not a real item type: the type row is rendered from the vanilla
    /// "Mechanic" localization table, and writing into that shared table at runtime
    /// is what broke the game earlier. This hook only appends a line to the tooltip
    /// being built, so it cannot touch any global state.
    /// </summary>
    internal static class TooltipSystem
    {
        private const string RapturePartTag = "nk_rapture_part";
        private const string CategoryKey = "ui.tooltip.rapture_part";
        private const string CompanionId = "nikke_patches";

        public static void Register()
        {
            ModHook.OnCreateTooltipLate += OnTooltip;
            Log.Info("tooltip category line registered");
        }

        private static void OnTooltip(RichTextBuilder builder, GameItem item)
        {
            if (builder == null || item == null) return;

            try
            {
                if (!item.IsTag(RapturePartTag)) return;

                // With the companion layer installed the category is drawn as one
                // more chip on the type row ("[材料] [稀有] [莱彻零件]"); adding the
                // separate line as well would show it twice.
                if (ModHelper.IsModRunning(CompanionId)) return;

                string label = Loc.Or(CategoryKey, "莱彻零件");
                builder.AddLine("[" + label + "]",
                    false,
                    RenderHandler.ColorPalette.LightTurquoise,
                    false, false, false, false,
                    RenderHandler.ColorPalette.None,
                    RenderHandler.ColorPalette.None,
                    RenderHandler.ColorPalette.None);
            }
            catch (Exception ex)
            {
                Log.Debug("tooltip category: " + ex.Message);
            }
        }
    }
}