using System;
using System.Collections.Generic;

namespace Nikke
{
    /// <summary>
    /// Inventory queries and mutations, isolated here so the rest of the
    /// framework stays readable. All calls are defensive: a missing Emporium
    /// (main menu, loading screen) returns 0 / false instead of throwing.
    /// </summary>
    internal static class Inventory
    {
        public static int Count(string itemId)
        {
            if (string.IsNullOrEmpty(itemId)) return 0;
            try
            {
                EmporiumEntry entry = EmporiumEntry.Instance;
                if (entry == null) return 0;

                List<GameItem> owned = entry.GetAllOwnedItems(false, true);
                if (owned == null) return 0;

                int total = 0;
                foreach (GameItem item in owned)
                {
                    if (item == null || !item.IsID(itemId)) continue;
                    total += Math.Max(1, item.unitCount);
                }
                return total;
            }
            catch
            {
                return 0;
            }
        }

        public static int CountTag(string tag)
        {
            if (string.IsNullOrEmpty(tag)) return 0;
            try
            {
                EmporiumEntry entry = EmporiumEntry.Instance;
                if (entry == null) return 0;
                List<GameItem> owned = entry.GetAllOwnedItemsByTag(tag);
                if (owned == null) return 0;

                int total = 0;
                foreach (GameItem item in owned)
                    if (item != null) total += Math.Max(1, item.unitCount);
                return total;
            }
            catch
            {
                return 0;
            }
        }

        /// <summary>Spawn items straight into the player's inventory.</summary>
        public static bool Give(string itemId, int count = 1)
        {
            if (string.IsNullOrEmpty(itemId) || count <= 0) return false;

            // Mod items live in ContentDb; vanilla ids are still valid targets
            // (a supplier may stock bandages, a loot table may drop scrap).
            if (!ContentDb.HasItem(itemId) && !HasVanillaItem(itemId))
            {
                Log.Warn("give: unknown item '" + itemId + "'");
                return false;
            }

            bool any = false;
            for (int i = 0; i < count; i++)
            {
                GameItem item = ModHelper.SpawnItem(itemId);
                if (item == null) continue;
                ModHelper.SetItemOwnerShip(item, true);
                ModHelper.MoveItemToInventory(item);
                any = true;
            }
            return any;
        }

        private static bool HasVanillaItem(string itemId)
        {
            try { return DirectoryMaster.Has<GameItem>(itemId); }
            catch { return false; }
        }

        /// <summary>
        /// Remove up to <paramref name="count"/> units of an item. Returns true
        /// only when the full amount was removed, so callers can treat it as an
        /// atomic check-and-consume.
        /// </summary>
        public static bool Remove(string itemId, int count = 1)
        {
            if (string.IsNullOrEmpty(itemId) || count <= 0) return false;
            if (Count(itemId) < count) return false;

            try
            {
                EmporiumEntry entry = EmporiumEntry.Instance;
                if (entry == null) return false;

                int left = count;
                List<GameItem> owned = entry.GetAllOwnedItems(false, true);
                if (owned == null) return false;

                // Work on a copy: Destroy() mutates the live list.
                foreach (GameItem item in new List<GameItem>(owned))
                {
                    if (left <= 0) break;
                    if (item == null || !item.IsID(itemId)) continue;

                    int have = Math.Max(1, item.unitCount);
                    if (have <= left)
                    {
                        left -= have;
                        item.Destroy();
                    }
                    else
                    {
                        item.unitCount = have - left;
                        left = 0;
                    }
                }
                return left <= 0;
            }
            catch (Exception ex)
            {
                Log.Warn("remove " + itemId + " x" + count + ": " + ex.Message);
                return false;
            }
        }
    }
}