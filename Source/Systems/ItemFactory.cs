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


            if (def.NotForResale) item.SetGameItemType(TypeHelper.NOT_FOR_RESALE);
            if (def.Important) item.EnableTag(GeneralHelper.IMPORTANT_TAG);
            if (def.Stack > 1) item.SetStack(def.Stack);
            if (def.Contraband > 0) ContrabandHelper.InitContrabandItem(item, def.Contraband);

            item.EnableTag(Ids.TagItem);
            foreach (string tag in def.Tags)
                if (!string.IsNullOrEmpty(tag)) item.EnableTag(tag);

            if (def.Module != null) InitModule(item, def.Module);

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
            string readable = def.Read;
            string image = def.ShowImage;
            bool hasRead = !string.IsNullOrEmpty(readable);
            bool hasImage = !string.IsNullOrEmpty(image);

            if (!healing && !hasRead && !hasImage && (effects == null || effects.Count == 0)) return;

            // Read/image items open on a DOUBLE click only. activateDefault keeps
            // the double-click path working under every option combination; the
            // companion layer filters out the single-click handlers via the tag.
            if (hasRead || hasImage)
            {
                item.activateDefault = true;
                item.EnableTag("nk_double_activate");
            }

            item.mayActivateSlotItemFunc = (it, _, _) =>
            {
                if (!GeneralHelper.IsItemOwned(it)) return false;
                if (healing && !Game.Wounded()) return false;
                return true;
            };

            // CanActivateSlotItem() ANDs the may/can chains and returns false when
            // the "can" chain is empty, so an item that only sets may + on can never
            // be activated. Vanilla item directories always set all three.
            item.canActivateSlotItemFunc = (it, _, _) => GeneralHelper.IsItemOwned(it);

            item.onActivateSlotItemFunc = (it, _, _) =>
            {
                // Readable/image items stay in the inventory: you can look again.
                if (hasRead)
                {
                    Log.Debug("readable item activated: " + (it == null ? "?" : it.identifier)
                              + " -> doc " + readable);
                    Documents.Open(readable);
                    if (effects != null && effects.Count > 0) Effects.Run(effects);
                    return;
                }

                if (hasImage)
                {
                    Log.Debug("image item activated: " + (it == null ? "?" : it.identifier)
                              + " -> " + image);
                    ImageViewerWindow.Open(image, it == null ? "" : it.name);
                    if (effects != null && effects.Count > 0) Effects.Run(effects);
                    return;
                }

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

        /// <summary>
        /// Makes a content item a real module: module tag + type tag + the three
        /// bonus percentages the machinery code reads. Without this an item only
        /// looks like a module and cannot be inserted into a module bay.
        /// </summary>
        private static void InitModule(GameItem item, ModuleSpecDef spec)
        {
            string type = ModuleType(spec.Type);
            ModuleHelper.InitModuleItem(item, type, spec.Performance, spec.Efficiency,
                spec.Quality, false, "", Math.Max(1, spec.Tier));
        }

        private static string ModuleType(string type)
        {
            switch ((type ?? "").ToUpperInvariant())
            {
                case "HYDROPONIC": return ModuleHelper.MODULE_TYPE_HYDROPONIC;
                case "ALARM": return ModuleHelper.MODULE_TYPE_ALARM;
                case "FURNACE": return ModuleHelper.MODULE_TYPE_FURNACE;
                case "NAVIGATION": return ModuleHelper.MODULE_TYPE_NAVIGATION;
                case "HULL": return ModuleHelper.MODULE_TYPE_HULL;
                case "PRINTER": return ModuleHelper.MODULE_TYPE_PRINTER;
                case "CHEM": return ModuleHelper.MODULE_TYPE_CHEM;
                case "EVAPORATOR": return ModuleHelper.MODULE_TYPE_EVAPORATOR;
                case "SCAV_SCANNER": return ModuleHelper.MODULE_TYPE_SCAV_SCANNER;
                case "DNA_MANIPULATOR": return ModuleHelper.MODULE_TYPE_DNA_MANIPULATOR;
                default: return ModuleHelper.MODULE_TYPE_UNIVERSAL;
            }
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