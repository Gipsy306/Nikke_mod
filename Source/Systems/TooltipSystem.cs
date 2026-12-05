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
    ///
    /// Two categories today:
    ///   nk_rapture_part -> [莱彻零件]
    ///   nk_module       -> [妮姬模组]
    /// </summary>
    internal static class TooltipSystem
    {
        private const string CompanionId = "nikke_patches";

        private struct Category
        {
            public string Tag;
            public string Key;
            public string Fallback;
        }

        private static readonly Category[] Categories =
        {
            new Category { Tag = "nk_rapture_part", Key = "ui.tooltip.rapture_part", Fallback = "莱彻零件" },
            new Category { Tag = "nk_module", Key = "ui.tooltip.nk_module", Fallback = "妮姬模组" },
        };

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
                // With the companion layer installed the category is drawn as one
                // more chip on the type row ("[材料] [稀有] [莱彻零件]"); adding the
                // separate line as well would show it twice.
                if (ModHelper.IsModRunning(CompanionId)) return;

                foreach (Category category in Categories)
                {
                    if (!item.IsTag(category.Tag)) continue;

                    string label = Loc.Or(category.Key, category.Fallback);
                    builder.AddLine("[" + label + "]",
                        false,
                        RenderHandler.ColorPalette.LightTurquoise,
                        false, false, false, false,
                        RenderHandler.ColorPalette.None,
                        RenderHandler.ColorPalette.None,
                        RenderHandler.ColorPalette.None);
                    return;
                }
            }
            catch (Exception ex)
            {
                Log.Debug("tooltip category: " + ex.Message);
            }
        }
    }
}