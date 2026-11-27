using System.Text;
using UnityEngine;

namespace Nikke
{
    /// <summary>
    /// Diagnostic: puts a few vanilla items on the counters as non-owned stock the
    /// same way a selling visitor does, and reports where they landed plus the
    /// counter grid sizes.
    ///
    /// This exists because "can a mod-enabled customer sell base-game items" is
    /// answered by the game code (the selling list is every non-owned item on the
    /// front/back counter) but the failure mode - a full grid or a rejected item -
    /// only shows up at runtime.
    /// </summary>
    internal static class StockProbe
    {
        public static void Run()
        {
            var sb = new StringBuilder();
            sb.AppendLine("VANILLA STOCK TEST");

            EmporiumEntry entry = EmporiumEntry.Instance;
            if (entry == null)
            {
                sb.AppendLine("  EmporiumEntry.Instance is null (not in the store)");
                Log.Info(sb.ToString());
                Toast.Show("Not in the store");
                return;
            }

            sb.AppendLine("  front grid: " + entry.frontInvinvElement.widthPixels + "x"
                          + entry.frontInvinvElement.heightPixels + " px, items="
                          + entry.frontInvinvElement.childItems.Count);
            sb.AppendLine("  back  grid: " + entry.backInvinvElement.widthPixels + "x"
                          + entry.backInvinvElement.heightPixels + " px, items="
                          + entry.backInvinvElement.childItems.Count);

            string[] ids = { "bandage_small", "med_box", "antitoxin" };
            foreach (string id in ids)
            {
                GameItem item = ModHelper.SpawnItem(id);
                if (item == null)
                {
                    sb.AppendLine("  " + id + ": spawn failed");
                    continue;
                }

                if (ItemIdProbe.IsPlaceholder(item, id))
                {
                    sb.AppendLine("  " + id + ": WRONG ID -> placeholder item");
                    item.Destroy();
                    continue;
                }

                item.SetUnitCount(1);
                ModHelper.SetItemOwnerShip(item, false);
                ModHelper.MoveItemToFrontCounter(item);

                string where = item.parentInventory == null ? "NOT PLACED" : "front";
                if (item.parentInventory == null)
                {
                    ModHelper.MoveItemToBackCounter(item);
                    if (item.parentInventory != null) where = "back";
                }

                sb.AppendLine("  " + id + ": " + where + " (" + item.name + ", value=" + item.unitValue + ")");
            }

            Log.Info(sb.ToString());
            Toast.Show("Vanilla stock test written to the log");
        }
    }
}