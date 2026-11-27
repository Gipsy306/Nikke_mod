using System;
using UnityEngine.Localization.Settings;
using UnityEngine.Localization.Tables;

namespace Nikke
{
    /// <summary>
    /// Registers custom item categories with the game's type system.
    ///
    /// The tooltip's "[Junk] [Rare]" labels come from TypeHelper.GetTypeDisplayName,
    /// which looks up "type_&lt;name&gt;" in the vanilla "Mechanic" localization table.
    /// A mod-defined type therefore needs its table entry; adding it at runtime is
    /// enough for the tooltip to render a proper Chinese label.
    /// </summary>
    internal static class TypeRegistry
    {
        public const string RapturePart = "RAPTURE_PART";

        private const string MechanicTable = "Mechanic";
        private const string RapturePartKey = "type_rapture_part";

        public static void Register()
        {
            try
            {
                LocalizedStringDatabase database = LocalizationSettings.StringDatabase;
                if (database == null)
                {
                    Log.Warn("type registry: no StringDatabase yet");
                    return;
                }

                StringTable table = database.GetTable(MechanicTable);
                if (table == null)
                {
                    Log.Warn("type registry: Mechanic table not found");
                    return;
                }

                if (table.GetEntry(RapturePartKey) == null)
                {
                    table.AddEntry(RapturePartKey, "莱彻零件");
                    Log.Info("type registry: added '" + RapturePartKey + "'");
                }
            }
            catch (Exception ex)
            {
                Log.Warn("type registry failed: " + ex.Message);
            }
        }
    }
}