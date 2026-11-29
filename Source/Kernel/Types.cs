using System;
using System.Collections.Generic;

namespace Nikke
{
    /// <summary>
    /// Maps the type names used in JSON onto the game's TypeHelper constants.
    /// A content author writes "MATERIAL" or "WATER"; a typo falls back to
    /// MATERIAL and is logged once, so a data file can never throw.
    /// </summary>
    internal static class Types
    {
        private static readonly Dictionary<string, string> Map =
            new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
            {
                { "FOOD", TypeHelper.FOOD },
                { "MEDICAL", TypeHelper.MEDICAL },
                { "MATERIAL", TypeHelper.MATERIAL },
                { "HOUSEHOLD_GOOD", TypeHelper.HOUSEHOLD_GOOD },
                { "SUBSTANCE", TypeHelper.SUBSTANCE },
                { "WEAPON", TypeHelper.WEAPON },
                { "TOOL", TypeHelper.TOOL },
                { "CONTRABAND", TypeHelper.CONTRABAND },
                { "RESTRICTED_1", TypeHelper.RESTRICTED_1 },
                { "RESTRICTED_2", TypeHelper.RESTRICTED_2 },
                { "RESTRICTED_3", TypeHelper.RESTRICTED_3 },
                { "MAKESHIFT", TypeHelper.MAKESHIFT },
                { "LOWTECH", TypeHelper.LOWTECH },
                { "MIDLINE", TypeHelper.MIDLINE },
                { "HIGHEND", TypeHelper.HIGHEND },
                { "JUNK", TypeHelper.JUNK },
                { "RARE", TypeHelper.RARE },
                { "LUXURY_ITEM", TypeHelper.LUXURY_ITEM },
                { "ART", TypeHelper.ART },
                { "WATER", TypeHelper.WATER },
                { "WATER_RATION", TypeHelper.WATER_RATION },
                { "FARMING_SUPPLIES", TypeHelper.FARMING_SUPPLIES },
                { "CHEMICAL_SUPPLIES", TypeHelper.CHEMICAL_SUPPLIES },
                { "FRESH_FOOD", TypeHelper.FRESH_FOOD },
                { "PROCESSED_FOOD", TypeHelper.PROCESSED_FOOD },
                { "TREAT", TypeHelper.TREAT },
                { "BREVAGE", TypeHelper.BREVAGE },
                { "DOCUMENT", TypeHelper.DOCUMENT },
                { "ACCESS_CARD", TypeHelper.ACCESS_CARD },
                { "SEED", TypeHelper.SEED },
                { "MODIFIED_SEED", TypeHelper.MODIFIED_SEED },
                { "BASIC_MATERIAL", TypeHelper.BASIC_MATERIAL },
                { "REFINED_MATERIAL", TypeHelper.REFINED_MATERIAL },
                { "ENERGY_CELL", TypeHelper.ENERGY_CELL },
                { "NARCOTIC", TypeHelper.NARCOTIC },
                { "POISON", TypeHelper.POISON },
                { "STORAGE", TypeHelper.STORAGE },
                { "WATER_PURIFICATION_SUPPLY", TypeHelper.WATER_PURIFICATION_SUPPLY },
                { "OXYGEN_SUPPLY", TypeHelper.OXYGEN_SUPPLY },
                { "ALCOHOL", TypeHelper.ALCOHOL },
                { "MODULE", TypeHelper.MODULE },
                { "MACHINE", TypeHelper.MACHINE },
                { "NOT_FOR_RESALE", TypeHelper.NOT_FOR_RESALE },
            };

        private static readonly HashSet<string> Warned = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        /// <summary>
        /// Exposes the mod's custom categories to the vanilla UI.
        ///
        /// The negotiation tablet lists "interesting goods" by taking the client's
        /// buying tags and keeping only the ones in TypeHelper.ALL_TYPES_LIST; the
        /// label then comes from TypeHelper.GetTypeDisplayName("type_" + tag), which
        /// reads the vanilla Mechanic table. A content tag such as nk_rapture_part is
        /// therefore invisible until it is in that list. The label itself is supplied
        /// by the optional companion layer (it looks the key up in this mod's CSV),
        /// so this method only touches the list - never the shared localization table.
        /// </summary>
        public static void RegisterDisplayTypes()
        {
            try
            {
                List<string> tags = Loc.TypeTags();
                if (tags.Count == 0) return;

                if (TypeHelper.ALL_TYPES_LIST == null)
                {
                    Log.Warn("custom types: TypeHelper.ALL_TYPES_LIST is null");
                    return;
                }

                foreach (string tag in tags)
                {
                    if (string.IsNullOrEmpty(tag)) continue;
                    if (TypeHelper.ALL_TYPES_LIST.Contains(tag)) continue;

                    TypeHelper.ALL_TYPES_LIST.Add(tag);
                    Log.Info("custom type registered: " + tag);
                }
            }
            catch (Exception ex)
            {
                Log.Warn("custom types: " + ex.Message);
            }
        }

        public static bool Exists(string name) => !string.IsNullOrEmpty(name) && Map.ContainsKey(name);

        public static string Get(string name)
        {
            if (!string.IsNullOrEmpty(name) && Map.TryGetValue(name, out string value)) return value;

            if (Warned.Add(name ?? ""))
                Log.Warn("unknown item type '" + name + "' -> MATERIAL");

            return TypeHelper.MATERIAL;
        }
    }
}