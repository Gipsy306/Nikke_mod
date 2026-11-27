using System;
using System.Collections.Generic;

namespace Nikke
{
    /// <summary>
    /// Turns an ItemDef into a real GameItem. One factory for every item in the
    /// mod, so behaviour is consistent and adding content never touches code.
    ///
    /// Sprite convention: Textures/Items/&lt;id&gt;.png, loaded by the game's mod
    /// loader. A missing PNG is not fatal - the item simply uses the default
    /// sprite - which keeps code and art decoupled while you are prototyping.
    /// </summary>
    internal static class ItemFactory
    {
        public static GameItem Build(ItemDef def)
        {
            if (def == null) return null;

            GameItem item = ItemDirectory.CreateEmptyItem()
                .SetName(Loc.ItemName(def.Id, def.Name))
                .SetSpriteAndShapeFromMod(Ids.ModId, def.Id);

            item.shortDescription = Loc.ItemDesc(def.Id, def.Desc);
            item.flavorText = Loc.ItemFlavor(def.Id, def.Flavor);
            item.unitValue = def.Value;

            item.SetGameItemType(Types.Get(def.Type));
            foreach (string extra in def.ExtraTypes) item.SetGameItemType(Types.Get(extra));

            // Chapter-specific categories: the tag below is not a vanilla TypeHelper
            // constant, so the type is registered in the Mechanic table by TypeRegistry.
            if (def.Tags.Contains("nk_rapture_part"))
                item.SetGameItemType(TypeRegistry.RapturePart);

            if (def.NotForResale) item.SetGameItemType(TypeHelper.NOT_FOR_RESALE);
            if (def.Important) item.EnableTag(GeneralHelper.IMPORTANT_TAG);
            if (def.Stack > 1) item.SetStack(def.Stack);
            if (def.Contraband > 0) ContrabandHelper.InitContrabandItem(item, def.Contraband);

            item.EnableTag(Ids.TagItem);
            foreach (string tag in def.Tags)
                if (!string.IsNullOrEmpty(tag)) item.EnableTag(tag);

            if (def.Unique)
                Log.Guard("unique " + def.Id, () => UniqueItemHelper.SetUniqueItemId(item, def.Id));

            WireActivation(item, def);
            ModHelper.SetSource(item, Ids.ModId, Ids.DisplayName);
            return item;
        }

        private static void WireActivation(GameItem item, ItemDef def)
        {
            bool healing = def.Healing;
            List<string> effects = def.OnUse;
            if (!healing && (effects == null || effects.Count == 0)) return;

            item.mayActivateSlotItemFunc = (it, _, _) =>
            {
                if (!GeneralHelper.IsItemOwned(it)) return false;
                if (healing && !Game.Wounded()) return false;
                return true;
            };

            item.onActivateSlotItemFunc = (it, _, _) =>
            {
                if (healing)
                {
                    Game.Heal();
                    if (it != null) it.Destroy();
                    return;
                }

                if (effects == null || effects.Count == 0) return;
                Effects.Run(effects);
                if (it != null) it.Destroy();
            };
        }

        public static void Register(ModItemDirectory directory)
        {
            if (directory == null) return;

            foreach (ItemDef def in ContentDb.Items)
            {
                ItemDef captured = def;
                try
                {
                    directory.Add(captured.Id, () => Build(captured));
                }
                catch (Exception ex)
                {
                    Log.Error("register item " + captured.Id + ": " + ex.Message);
                }
            }

            Log.Info(ContentDb.Items.Count + " items registered");
        }
    }
}