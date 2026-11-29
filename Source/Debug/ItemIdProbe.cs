using System;
using System.Collections.Generic;
using System.Text;

namespace Nikke
{
    /// <summary>
    /// Diagnostics for vanilla item ids.
    ///
    /// ModHelper.SpawnItem("bad_id") does not return null - the game builds an
    /// "unknown" placeholder item instead, so a wrong id looks like a real item that
    /// simply refuses to behave. This dumps the real identifiers from the game's item
    /// directories, filtered by keyword, and flags placeholders in the stock probe.
    /// </summary>
    internal static class ItemIdProbe
    {
        private static readonly string[] Keywords =
        {
            "bandage", "med", "health", "stim", "antiseptic", "pain", "kit",
            "drug", "chems", "syringe", "injector", "heal",
        };

        public static void Dump()
        {
            var sb = new StringBuilder();
            sb.AppendLine("VANILLA ITEM IDS (filtered)");

            try
            {
                List<string> classes = DirectoryMaster.GetDictionaryClassNameList<GameItem>();
                if (classes == null || classes.Count == 0)
                {
                    sb.AppendLine("  no directories reported");
                }
                else
                {
                    foreach (string className in classes)
                    {
                        List<string> ids = DirectoryMaster.GetIdentifierList<GameItem>(className);
                        if (ids == null || ids.Count == 0) continue;

                        foreach (string id in ids)
                        {
                            if (string.IsNullOrEmpty(id)) continue;
                            if (!Matches(id)) continue;
                            sb.AppendLine("  " + className + "  " + id);
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                sb.AppendLine("  failed: " + ex.Message);
            }

            Log.Info(sb.ToString());
            Toast.Show("Item id list written to the log");
        }

        private static bool Matches(string id)
        {
            string lower = id.ToLowerInvariant();
            foreach (string keyword in Keywords)
                if (lower.Contains(keyword)) return true;
            return false;
        }

        /// <summary>
        /// Dumps every vanilla item id with the game's own localized name
        /// ("scrap_metal = 废金属"), i.e. the id → 中文 table used by our panels.
        /// </summary>
        public static void DumpAllNames()
        {
            var sb = new StringBuilder();
            sb.AppendLine("VANILLA ITEM IDS + LOCALIZED NAMES");

            int count = 0;
            try
            {
                List<string> classes = DirectoryMaster.GetDictionaryClassNameList<GameItem>();
                if (classes != null)
                {
                    foreach (string className in classes)
                    {
                        List<string> ids = DirectoryMaster.GetIdentifierList<GameItem>(className);
                        if (ids == null) continue;

                        foreach (string id in ids)
                        {
                            if (string.IsNullOrEmpty(id)) continue;
                            string name = "";
                            try { name = LocHelper.GetLocalizedItem(id, null); }
                            catch { }
                            sb.AppendLine("  " + id + " = " + name);
                            count++;
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                sb.AppendLine("  failed: " + ex.Message);
            }

            sb.AppendLine("  total: " + count);
            Log.Info(sb.ToString());
            Toast.Show("Item id/name table written to the log (" + count + ")");
        }

        /// <summary>True when SpawnItem produced the game's "unknown" placeholder.</summary>
        public static bool IsPlaceholder(GameItem item, string requestedId)
        {
            if (item == null) return true;
            try
            {
                if (!string.IsNullOrEmpty(item.identifier) &&
                    !string.Equals(item.identifier, requestedId, StringComparison.OrdinalIgnoreCase))
                    return true;

                string name = item.name ?? "";
                return name.IndexOf("unknown", StringComparison.OrdinalIgnoreCase) >= 0
                       || name.IndexOf("未知", StringComparison.OrdinalIgnoreCase) >= 0;
            }
            catch
            {
                return false;
            }
        }
    }
}