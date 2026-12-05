using System;
using System.Collections;
using System.Collections.Generic;
using System.Text;
using UnityEngine;

namespace Nikke
{
    /// <summary>
    /// Developer helpers wired into the game's own modding debug panel
    /// (ModHelper.AddDebugFunction). They exist so testing a large chapter does
    /// not require replaying the first three nights every time.
    ///
    /// Turn them off in ModConfig ("Developer tools") before publishing; they are
    /// harmless but clutter the panel.
    /// </summary>
    internal static class DevTools
    {
        public static void Register()
        {
            Debug("+500 credits", () => Game.Earn(500));
            Debug("+100 favor", () =>
            {
                TechSystem.AddFavor(100);
                Toast.Show("favor = " + TechSystem.Favor());
            });
            Debug("open tech tree", () => TechWindow.Open("nk_tech_tree"));
            Debug("reset tech tree", () =>
            {
                TechSystem.ResetForTesting();
                Toast.Show("tech nodes reset");
            });
            Debug("reset jin phone", () =>
            {
                PhoneSystem.ResetForTesting();
                Toast.Show("jin phone reset (intro will play again)");
            });
            Debug("reveal all locations", RevealAll);
            Debug("reset daytime visitors", () =>
            {
                PlayerState.ClearVisitorState();
                Toast.Show("Visitor state cleared - sleep a day to re-test");
            });
            Debug("reset mod state", () =>
            {
                PlayerState.ResetAll();
                FactionSystem.InitRun();
                Toast.Show("Nikke state reset");
            });
            Debug("spawn readable items", SpawnReadables);
            Debug("spawn image items", () =>
            {
                int count = 0;
                foreach (ItemDef item in ContentDb.Items)
                {
                    if (string.IsNullOrEmpty(item.ShowImage)) continue;
                    Inventory.Give(item.Id, 1);
                    count++;
                }
                Toast.Show(count + " image item(s) added");
            });
            Debug("reset surface scavenge", () =>
            {
                SurfaceScavenging.ResetForTesting();
                Toast.Show("surface scavenge reset");
            });
            Debug("injure self (test)", () =>
            {
                SurfaceScavenging.InjureForTesting();
                Toast.Show("minor wound applied");
            });
            Debug("give 3 bandages", GiveBandages);
            Debug("give module factory", () =>
            {
                GameItem machine = ModHelper.SpawnItem("nk_module_factory");
                if (machine == null)
                {
                    Toast.Show("factory spawn failed");
                    return;
                }
                ModHelper.SetItemOwnerShip(machine, true);
                ModHelper.MoveItemToInventory(machine);
                Toast.Show("module factory added");
            });
            Debug("give essence refinery", () =>
            {
                GameItem machine = ModHelper.SpawnItem("nk_essence_refinery");
                if (machine == null)
                {
                    Toast.Show("refinery spawn failed");
                    return;
                }
                ModHelper.SetItemOwnerShip(machine, true);
                ModHelper.MoveItemToInventory(machine);
                Toast.Show("essence refinery added");
            });
            Debug("give refinery inputs", () =>
            {
                Inventory.Give("nk_broken_core", 4);
                Inventory.Give("nk_rapture_leg", 2);
                Inventory.Give("nk_implant_material", 6);
                Inventory.Give("metal_ingot", 4);
                Toast.Show("broken core x4 + leg x2 + implant x6 + ingot x4");
            });
            Debug("give storage boxes", () =>
            {
                Inventory.Give("nk_dust_box", 1);
                Inventory.Give("nk_data_box", 1);
                Inventory.Give("nk_module_box", 1);
                Inventory.Give("nk_core_dust", 2);
                Inventory.Give("nk_combat_chip", 2);
                Inventory.Give("nk_custom_key", 2);
                Inventory.Give("nk_manual_burst_3", 1);
                Inventory.Give("nk_module_thruster", 1);
                Toast.Show("dust/data/module box + samples");
            });
            Debug("give chips & jewels", () =>
            {
                Inventory.Give("nk_mainframe_firepower", 1);
                Inventory.Give("nk_mainframe_defense", 1);
                Inventory.Give("nk_mainframe_support", 1);
                Inventory.Give("nk_jewel_heart", 1);
                Inventory.Give("nk_jewel_purple", 1);
                Inventory.Give("nk_jewel_blue", 1);
                Toast.Show("3 mainframes + 3 jewels");
            });
            Debug("give translator module", () =>
            {
                Inventory.Give("nk_module_translator", 1);
                Inventory.Give("nk_manual_cooling", 1);
                Inventory.Give("nk_manual_electric", 1);
                Inventory.Give("nk_manual_burn", 1);
                Inventory.Give("nk_manual_armor", 1);
                Inventory.Give("nk_manual_wind", 1);
                Toast.Show("translator + 5 code manuals");
            });
            Debug("give factory inputs", () =>
            {
                Inventory.Give("nk_implant_material", 6);
                Inventory.Give("metal_ingot", 6);
                Toast.Show("implant x6 + metal ingot x6");
            });
            Debug("give modular smelter", () =>
            {
                GameItem machine = ModHelper.SpawnItem("nk_modular_smelter");
                if (machine == null)
                {
                    Toast.Show("smelter spawn failed");
                    return;
                }
                ModHelper.SetItemOwnerShip(machine, true);
                ModHelper.MoveItemToInventory(machine);
                Toast.Show("modular smelter added");
            });
            Debug("give cadmium ore x4", () =>
            {
                int count = GiveCadmiumOre(false);
                Toast.Show(count == 0 ? "ore spawn failed" : count + " cadmium ore (random)");
            });
            Debug("give rich cadmium ore x2", () =>
            {
                int count = GiveCadmiumOre(true);
                Toast.Show(count == 0 ? "ore spawn failed" : count + " rich cadmium ore");
            });
            Debug("give smelter catalysts", () =>
            {
                Inventory.Give("nk_cat_crystal", 1);
                Inventory.Give("nk_cat_dung", 1);
                Inventory.Give("nk_cat_worm", 1);
                Inventory.Give("nk_cat_electrode", 1);
                Inventory.Give("nk_cat_cryolite", 1);
                Toast.Show("5 furnace catalysts added");
            });
            Debug("give ore analyzer", () =>
            {
                if (Inventory.Give("nk_ore_analyzer", 1)) Toast.Show("ore analyzer added");
                else Toast.Show("analyzer spawn failed");
            });
            Debug("give smelter ballast", () =>
            {
                Inventory.Give("metal_ingot", 8);
                Toast.Show("metal ingot x8");
            });
            Debug("give battery (100)", () =>
            {
                string[] ids =
                {
                    "battery100", "battery80", "battery60", "battery40", "battery20", "battery0",
                    "battery_ext100", "battery_ext80", "battery",
                };
                foreach (string id in ids)
                {
                    bool exists;
                    try { exists = DirectoryMaster.Has<GameItem>(id); }
                    catch { exists = false; }
                    if (!exists) continue;
                    if (Inventory.Give(id, 1))
                    {
                        Toast.Show(id + " added");
                        return;
                    }
                }
                Toast.Show("no known battery id found");
            });
            Debug("reset served today", () =>
            {
                DayStats.SetServedToday(0);
                Toast.Show("served today = 0");
            });
            Debug("simulate 7 customers today", () =>
            {
                DayStats.SetServedToday(7);
                Toast.Show("served today = 7");
            });
            Debug("dump content", DumpContent, tall: true);
            Debug("dump customer sprites", DumpCustomerSprites, tall: true);
            Debug("check item ids", CheckItemIds, tall: true);
            Debug("test vanilla stock", StockProbe.Run, tall: true);
            Debug("dump vanilla item ids", ItemIdProbe.Dump, tall: true);
            Debug("dump item names (id=中文)", ItemIdProbe.DumpAllNames, tall: true);
            Debug("grid / shape probe", ShapeProbe.Run, tall: true);
        }

        /// <summary>
        /// Drops one of every readable item (Content/items/*.json with "read") into
        /// the inventory, so testing a document does not require a shop or a drop.
        /// </summary>
        private static void SpawnReadables()
        {
            int count = 0;
            foreach (ItemDef item in ContentDb.Items)
            {
                if (string.IsNullOrEmpty(item.Read)) continue;
                Inventory.Give(item.Id, 1);
                count++;
            }

            Toast.Show(count + " readable item(s) added");
        }

        /// <summary>
        /// Drops a few of the first medical item id the game actually knows, so the
        /// surface-wound flow can be tested without waiting for a drop.
        /// </summary>
        private static void GiveBandages()
        {
            string[] ids =
            {
                "bandage_small", "bandage_stop_light_bleed", "bandage_stop_bleed",
                "topical_bandage_small", "hemostatic_bandage_small", "bandage_fish",
                "bandage", "med_box", "antitoxin",
            };

            foreach (string id in ids)
            {
                bool exists;
                try { exists = DirectoryMaster.Has<GameItem>(id); }
                catch { exists = false; }
                if (!exists) continue;

                if (Inventory.Give(id, 3))
                {
                    Toast.Show(id + " x3 added");
                    return;
                }
            }

            Toast.Show("no known medical id found");
        }

        /// <summary>
        /// Drops cadmium ore for testing: one of every size class, or two rich
        /// 3x2 lumps when <paramref name="rich"/> is set. The ore carries its own
        /// mass / quality tags, so it can go straight into the smelter.
        /// </summary>
        private static int GiveCadmiumOre(bool rich)
        {
            try
            {
                MachineDef def = ContentDb.Machine("nk_modular_smelter");
                if (def == null || def.Smelter == null) return 0;

                SmelterDef cfg = def.Smelter;
                int count = 0;

                if (rich)
                {
                    int content = Math.Max(cfg.Ore.ContentMin, cfg.Ore.ContentMax - 2);
                    for (int i = 0; i < 2; i++)
                    {
                        GameItem ore = CadmiumItems.SpawnOre(cfg, cfg.Ore.Sizes.Count - 1, content);
                        if (ore == null) continue;
                        ModHelper.MoveItemToInventory(ore);
                        count++;
                    }
                    return count;
                }

                for (int size = 0; size < cfg.Ore.Sizes.Count; size++)
                {
                    int content = UnityEngine.Random.Range(cfg.Ore.ContentMin, cfg.Ore.ContentMax + 1);
                    GameItem ore = CadmiumItems.SpawnOre(cfg, size, content);
                    if (ore == null) continue;
                    ModHelper.MoveItemToInventory(ore);
                    count++;
                }
                return count;
            }
            catch (Exception ex)
            {
                Log.Warn("give cadmium ore: " + ex.Message);
                return 0;
            }
        }

        /// <summary>
        /// Confirms that ids used by content actually exist in the game. Shop and loot
        /// tables may legitimately reference vanilla items, so this is the quick way to
        /// tell "vanilla id typo" from "framework did not register it".
        /// </summary>
        private static void CheckItemIds()
        {
            var sb = new StringBuilder();
            sb.AppendLine("ITEM ID CHECK");

            foreach (ItemDef item in ContentDb.Items)
                sb.AppendLine("  mod      " + item.Id + " -> DirectoryMaster.Has=" + DirectoryMaster.Has<GameItem>(item.Id));

            string[] vanilla = { "bandage_small", "bandage_stop_bleed", "antitoxin", "med_box" };
            foreach (string id in vanilla)
                sb.AppendLine("  vanilla  " + id + " -> DirectoryMaster.Has=" + DirectoryMaster.Has<GameItem>(id));

            Log.Info(sb.ToString());
            Toast.Show("Item id check written to the log");
        }

        private static void Debug(string name, Action action, bool tall = false)
        {
            try
            {
                ModHelper.AddDebugFunction(Ids.ModId, ModHelper.DEBUG_CATEGORY_MODDING,
                    name, () => Log.Guard("debug " + name, action), tall);
            }
            catch (Exception ex)
            {
                Log.Warn("debug function '" + name + "': " + ex.Message);
            }
        }

        private static void RevealAll()
        {
            foreach (LocationDef location in ContentDb.Locations)
                PlayerState.SetFlag("discovered." + location.Id, true);
            Toast.Show("All Nikke locations revealed");
        }

        private static void DumpContent()
        {
            var sb = new StringBuilder();
            sb.AppendLine(ContentDb.Summary());

            sb.AppendLine();
            sb.AppendLine("ITEMS");
            foreach (ItemDef item in ContentDb.Items) sb.AppendLine("  " + item.Id + "  (" + item.Type + ")");

            sb.AppendLine();
            sb.AppendLine("MACHINES");
            foreach (MachineDef machine in ContentDb.Machines) sb.AppendLine("  " + machine.Id);

            sb.AppendLine();
            sb.AppendLine("NPCS");
            foreach (NpcDef npc in ContentDb.Npcs) sb.AppendLine("  " + npc.Id + " @ " + npc.Location + "  nodes=" + npc.Nodes.Count);

            sb.AppendLine();
            sb.AppendLine("LOCATIONS");
            foreach (LocationDef location in ContentDb.Locations)
                sb.AppendLine("  " + location.Id + "  actions=" + location.Actions.Count);

            sb.AppendLine();
            sb.AppendLine("QUESTS");
            foreach (QuestDef quest in ContentDb.Quests)
                sb.AppendLine("  " + quest.Id + "  stages=" + quest.Stages.Count
                              + "  current=" + QuestSystem.Stage(quest.Id));

            Log.Info(sb.ToString());
            Toast.Show("Content dumped to the log");
        }

        /// <summary>
        /// Logs the pixel size / PPU of the vanilla customer portraits, plus the
        /// sprite of the customer currently in the store.
        ///
        /// This exists because the sprites live inside a texture atlas in the game's
        /// serialized assets, so their dimensions cannot be read from the source or
        /// from the code. One click gives exact numbers for authoring art.
        /// </summary>
        private static void DumpCustomerSprites()
        {
            var sb = new StringBuilder();
            sb.AppendLine("CUSTOMER SPRITES");

            SpriteDict dict = null;
            try { dict = SpriteDict.Instance; } catch { }

            if (dict == null)
            {
                sb.AppendLine("  SpriteDict.Instance is null (not in the store?)");
                Log.Info(sb.ToString());
                Toast.Show("SpriteDict not ready");
                return;
            }

            string[] pools =
            {
                "secMaleEntries", "secFemaleEntries", "lowerMaleEntries", "lowerFemaleEntries",
                "upperMaleEntries", "upperFemaleEntries", "bmMaleEntries", "bmFemaleEntries",
                "scavMaleEntries", "scavFemaleEntries", "specialEntries",
            };

            foreach (string pool in pools)
            {
                try
                {
                    object raw = ModReflect.Get(dict, pool);
                    if (!(raw is IList list) || list.Count == 0) continue;

                    for (int i = 0; i < Math.Min(2, list.Count); i++)
                    {
                        object entry = list[i];
                        string key = ModReflect.Get(entry, "key") as string ?? "?";
                        var sprite = ModReflect.Get(entry, "sprite") as Sprite;
                        sb.AppendLine("  " + pool + "  " + key + "  " + Describe(sprite));
                    }
                }
                catch (Exception ex)
                {
                    sb.AppendLine("  " + pool + "  <unavailable: " + ex.Message + ">");
                }
            }

            // The customer standing in the shop right now, if any.
            try
            {
                PlayerStore store = PlayerStore.Instance;
                var instance = store == null ? null : store.currentClientInstance;
                var blueprint = instance == null ? null : instance.GetClientBlueprint();
                if (blueprint != null)
                {
                    Sprite sprite = dict.GetSprite(blueprint.spriteName);
                    sb.AppendLine("  CURRENT  " + blueprint.identifier + "  sprite=" + blueprint.spriteName
                                  + "  " + Describe(sprite));
                }
                else
                {
                    sb.AppendLine("  CURRENT  <no customer in store>");
                }
            }
            catch (Exception ex)
            {
                sb.AppendLine("  CURRENT  <unavailable: " + ex.Message + ">");
            }

            Log.Info(sb.ToString());
            Toast.Show("Customer sprite info written to the log");
        }

        private static string Describe(Sprite sprite)
        {
            if (sprite == null) return "<no sprite>";
            Rect rect = sprite.rect;
            Vector2 pivot = sprite.pivot;
            return string.Format("size={0}x{1} ppu={2:0.#} world={3:0.##}x{4:0.##} pivot=({5:0.##},{6:0.##})",
                rect.width, rect.height, sprite.pixelsPerUnit,
                rect.width / sprite.pixelsPerUnit, rect.height / sprite.pixelsPerUnit,
                pivot.x / rect.width, pivot.y / rect.height);
        }
    }
}