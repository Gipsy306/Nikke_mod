using System;
using System.Collections.Generic;

namespace Nikke
{
    /// <summary>
    /// Data-driven shop (Content/shops/*.json).
    ///
    /// Buying: an item entry may set an explicit Price, otherwise it is derived
    /// from unitValue * Markup. Stock = -1 means unlimited; finite stock is kept
    /// in the save (so a run can genuinely run a merchant dry).
    ///
    /// Selling: every owned item carrying one of BuysTags is listed at
    /// unitValue * SellRate, so a chapter can be a sink for vanilla junk without
    /// hard-coding vanilla ids.
    /// </summary>
    internal static class ShopWindow
    {
        private const int PAGE_SIZE = 40;

        private static string _shopId;
        private static string _message;

        public static void Open(string shopId)
        {
            ShopDef shop = ContentDb.Shop(shopId);
            if (shop == null)
            {
                Log.Warn("shop: unknown shop '" + shopId + "'");
                return;
            }

            _shopId = shopId;
            _message = null;
            Render();
        }

        public static void Close() => UiKit.Close(Ids.WindowShop);

        // ------------------------------------------------------------------

        private static void Render()
        {
            if (!UiKit.Available) return;

            ShopDef shop = ContentDb.Shop(_shopId);
            if (shop == null) return;

            string title = Loc.Or("shop." + shop.Id + ".title", shop.Title ?? shop.Id);
            string desc = Text.Expand(Loc.Or("shop." + shop.Id + ".desc", shop.Desc));

            CustomUIBuilder builder = UiKit.Open(Ids.WindowShop, title, 740f, 640f);
            if (builder == null) return;

            builder.AddHeader(title, "shop_header");
            if (!string.IsNullOrEmpty(desc)) builder.Paragraph(desc, "shop_desc");
            builder.AddLabel(Loc.Ui("common.credits", "Credits") + ": " + Game.Cash(), "shop_credits");

            if (!string.IsNullOrEmpty(_message))
                builder.AddWarning(_message, "shop_message");

            builder.AddSeparator("shop_sep", 6);
            builder.BeginScrollFlexible(UiTheme.H(360f));

            builder.AddHeader(Loc.Ui("shop.buy", "Buy"), "shop_buy_header");
            int shown = 0;
            foreach (ShopEntryDef entry in shop.Items)
            {
                string name;
                long value;
                if (!DescribeItem(entry.Item, out name, out value))
                {
                    Log.Warn("shop " + shop.Id + ": item '" + entry.Item + "' does not exist");
                    continue;
                }

                int stock = Stock(shop, entry);
                if (stock == 0) continue;

                int price = Price(shop, entry, value);
                string label = name + "  -  " + price;
                if (stock > 0) label += "   [" + stock + "]";

                string itemId = entry.Item;
                builder.AddButton(label, () => Buy(shop, itemId, price), "shop_buy_" + shown);
                shown++;
            }

            if (shown == 0)
                builder.AddLabel(Loc.Ui("shop.empty", "Nothing in stock."), "shop_empty");

            // ---- selling ------------------------------------------------------
            if (shop.BuysTags.Count > 0)
            {
                builder.AddSeparator("shop_sell_sep", 8);
                builder.AddHeader(Loc.Ui("shop.sell", "Sell"), "shop_sell_header");

                List<GameItem> owned = OwnedForSale(shop);
                if (owned.Count == 0)
                {
                    builder.AddLabel(Loc.Ui("shop.nothing_to_sell", "You have nothing they want."), "shop_sell_empty");
                }

                int index = 0;
                foreach (GameItem item in owned)
                {
                    if (index >= PAGE_SIZE) break;
                    GameItem captured = item;
                    int value = SellPrice(shop, item);
                    string label = item.name + "  + " + value;
                    builder.AddButton(label, () => Sell(captured, value), "shop_sell_" + index);
                    index++;
                }
            }

            builder.End();

            builder.AddSeparator("shop_sep2", 6);
            builder.BeginRow(6f, UnityEngine.TextAnchor.MiddleCenter);
            builder.AddCloseButton(Close, "shop_close");
            builder.End();

            builder.ShowScaled();
        }

        private static List<GameItem> OwnedForSale(ShopDef shop)
        {
            var result = new List<GameItem>();
            try
            {
                EmporiumEntry entry = EmporiumEntry.Instance;
                if (entry == null) return result;

                List<GameItem> owned = entry.GetAllOwnedItems(false, true);
                if (owned == null) return result;

                foreach (GameItem item in owned)
                {
                    if (item == null) continue;
                    if (item.unitValue <= 0) continue;
                    if (item.IsTag(GeneralHelper.IMPORTANT_TAG)) continue;   // never sell story items
                    if (item.IsTag(TypeHelper.NOT_FOR_RESALE)) continue;

                    foreach (string tag in shop.BuysTags)
                    {
                        if (!item.IsTag(tag)) continue;
                        result.Add(item);
                        break;
                    }
                }
            }
            catch (Exception ex)
            {
                Log.Warn("shop sell list: " + ex.Message);
            }
            return result;
        }

        // ------------------------------------------------------------------

        private static int Price(ShopDef shop, ShopEntryDef entry, long value)
        {
            if (entry.Price > 0) return entry.Price;
            float markup = shop.Markup <= 0f ? 1.2f : shop.Markup;
            return Math.Max(1, (int)Math.Round(value * markup));
        }

        /// <summary>
        /// Name and base value for a shop entry. Mod items come from ContentDb;
        /// vanilla ids are probed through DirectoryMaster so a supplier can stock
        /// base-game goods (bandages, etc.).
        /// </summary>
        private static bool DescribeItem(string id, out string name, out long value)
        {
            name = id;
            value = 0;
            if (string.IsNullOrEmpty(id)) return false;

            ItemDef def = ContentDb.Item(id);
            if (def != null)
            {
                name = Loc.ItemName(def.Id, def.Name);
                value = def.Value;
                return true;
            }

            try
            {
                GameItem probe = DirectoryMaster.Item(id);
                if (probe == null) return false;
                name = probe.name;
                value = probe.unitValue;
                probe.Destroy();
                return true;
            }
            catch (Exception ex)
            {
                Log.Warn("shop item probe " + id + ": " + ex.Message);
                return false;
            }
        }

        private static int SellPrice(ShopDef shop, GameItem item)
        {
            float rate = shop.SellRate <= 0f ? 0.5f : shop.SellRate;
            return Math.Max(1, (int)Math.Round(item.unitValue * rate));
        }

        private static string StockKey(ShopDef shop, ShopEntryDef entry) =>
            "shop." + shop.Id + "." + entry.Item + ".sold";

        private static int Stock(ShopDef shop, ShopEntryDef entry)
        {
            if (entry.Stock < 0) return -1;
            return Math.Max(0, entry.Stock - PlayerState.Counter(StockKey(shop, entry)));
        }

        private static void Buy(ShopDef shop, string itemId, int price)
        {
            ShopEntryDef entry = null;
            foreach (ShopEntryDef candidate in shop.Items)
                if (string.Equals(candidate.Item, itemId, StringComparison.OrdinalIgnoreCase)) { entry = candidate; break; }

            if (entry == null) return;

            if (entry.Stock >= 0 && Stock(shop, entry) <= 0)
            {
                _message = Loc.Ui("shop.out_of_stock", "Sold out.");
                Render();
                return;
            }

            if (!Game.Spend(price))
            {
                _message = Loc.Ui("common.no_credits", "Not enough credits.");
                Render();
                return;
            }

            if (!Inventory.Give(itemId, 1))
            {
                Game.Earn(price, false); // refund
                _message = Loc.Ui("shop.failed", "Could not complete the purchase.");
                Render();
                return;
            }

            if (entry.Stock >= 0) PlayerState.AddCounter(StockKey(shop, entry), 1);

            _message = Loc.Ui("shop.bought", "Bought: ") + Loc.ItemName(itemId);
            Render();
        }

        private static void Sell(GameItem item, int price)
        {
            if (item == null) return;

            string itemId = item.identifier;
            int units = Math.Max(1, item.unitCount);

            // Sell one unit at a time so a stack is not lost to rounding.
            if (units > 1)
            {
                item.SetUnitCount(units - 1);
            }
            else
            {
                item.Destroy();
            }

            Game.Earn(price);
            _message = Loc.Ui("shop.sold", "Sold: ") + Loc.ItemName(itemId) + "  +" + price;
            Render();
        }
    }
}