using System;
using System.Collections.Generic;
using UnityEngine;

namespace Nikke
{
    /// <summary>
    /// Surface scavenging rules: stamina, danger and loot. The UI lives in
    /// SurfaceWindow (one panel per destination); this class only decides what a
    /// search does and returns the line to show.
    ///
    /// The shape follows the vanilla dumping grounds, but the loot tables, texts and
    /// danger numbers are content (LocationDef.Scavenge).
    /// </summary>
    internal static class SurfaceScavenging
    {
        private const string UsedPrefix = "scav_used.";
        private const string DayKey = "scav_day";
        private const string ElevatorKey = "elevator_used_day";

        /// <summary>
        /// Runs one search. Returns the line to display ("在荒漠发现了芯尘×1",
        /// "你受伤了…"), and mutates stamina / injury / the after-hours stash.
        /// </summary>
        public static string Search(LocationDef def, ScavengeDestinationDef destination)
        {
            if (def == null || def.Scavenge == null) return "";
            if (destination == null) return "先在电梯里选一个目的地。";

            ScavengeDef scav = def.Scavenge;
            int day = Day();

            if (Wounded) return "你身上有伤，先用背包里的药品处理一下再继续搜索。";

            int used = Used(def, day);
            if (used >= Math.Max(1, scav.Attempts)) return "你累得抬不起手了，今天没法再搜。";

            MarkUsed(def, day, used + 1);

            int injuryChance = scav.InjuryChance + scav.InjuryChancePerUse * used;
            if (injuryChance > 0 && UnityEngine.Random.Range(0, 100) < injuryChance)
            {
                bool major = UnityEngine.Random.Range(0, 100) < Mathf.Clamp(scav.MajorInjuryShare, 0, 100);
                try
                {
                    if (major) HealthData.ReceiveMajorWound();
                    else HealthData.ReceiveMinorWound();
                }
                catch (Exception ex)
                {
                    Log.Warn("scavenge wound: " + ex.Message);
                }

                return major
                    ? "你在搜索中受了重伤，只能先回店里。"
                    : "你在搜索中受伤了，只能先回店里。";
            }

            if (UnityEngine.Random.Range(0, 100) < Mathf.Clamp(destination.NothingChance, 0, 100))
                return Expand(destination.NothingText, destination, null, 0);

            ScavengeLootDef loot = Roll(destination.Loot);
            if (loot == null)
                return Expand(destination.NothingText, destination, null, 0);

            int wanted = UnityEngine.Random.Range(
                Math.Max(1, loot.Min),
                Math.Max(Math.Max(1, loot.Min), loot.Max) + 1);

            // Spawn one item per unit. Loot stays UNOWNED like vanilla scavenging:
            // the after-hours stash rejects player-owned items, and the game hands
            // the stash over to the player when leaving.
            int obtained = 0;
            string displayName = null;

            for (int i = 0; i < wanted; i++)
            {
                GameItem item = ModHelper.SpawnItem(loot.Item);
                if (item == null || ItemIdProbe.IsPlaceholder(item, loot.Item))
                {
                    Log.Warn("scavenge: unknown item '" + loot.Item + "'");
                    break;
                }

                item.SetUnitCount(1);
                if (displayName == null && !string.IsNullOrEmpty(item.name)) displayName = item.name;

                try
                {
                    EmporiumEntry entry = EmporiumEntry.Instance;
                    if (entry != null && entry.afterhourInventory != null)
                        GraphUtils.TryAcceptAll(entry.afterhourInventory, item, -1);
                }
                catch (Exception ex)
                {
                    Log.Warn("scavenge stash: " + ex.Message);
                }

                // Fallback only when the stash refused the item (full grid).
                if (item.parentInventory == null)
                {
                    ModHelper.SetItemOwnerShip(item, true);
                    ModHelper.MoveItemToInventory(item);
                }

                if (item.parentInventory == null)
                {
                    Log.Warn("scavenge: no room for '" + loot.Item + "'");
                    break;
                }

                obtained++;
            }

            if (obtained <= 0) return Expand(destination.NothingText, destination, null, 0);

            Log.Info("scavenge " + destination.Id + ": " + loot.Item + " x" + obtained
                     + " (" + displayName + ")");
            if (string.IsNullOrEmpty(displayName)) displayName = Loc.ItemDisplayName(loot.Item);
            return Expand(destination.FindText, destination, displayName, obtained);
        }

        /// <summary>The elevator takes the player to the surface once per night.</summary>
        public static bool ElevatorUsedToday
        {
            get
            {
                try { return PlayerState.Counter(ElevatorKey) == Day(); }
                catch { return false; }
            }
        }

        public static void MarkElevatorUsed()
        {
            PlayerState.SetCounter(ElevatorKey, Day());
        }

        /// <summary>Locked: either hard-locked, or its UnlockIf condition is not met.</summary>
        public static bool IsLocked(ScavengeDestinationDef destination)
        {
            if (destination == null) return true;
            if (destination.Locked) return true;
            return !string.IsNullOrEmpty(destination.UnlockIf) && !Conditions.Ok(destination.UnlockIf);
        }

        public static int UsedToday(LocationDef def)
        {
            if (def == null || def.Scavenge == null) return 0;
            return Used(def, Day());
        }

        /// <summary>
        /// The game's own "fresh wound" state. Using a healing item from the
        /// backpack clears it (HealthData.OnHealingItemUsed), which is exactly the
        /// check the vanilla dumping grounds uses - so treatment stays the player's
        /// action instead of this mod scanning the inventory for medicine.
        /// </summary>
        public static bool Wounded
        {
            get
            {
                try
                {
                    PlayerStore store = PlayerStore.Instance;
                    return store != null && store.healthData != null && store.healthData.isWoundedFresh;
                }
                catch
                {
                    return false;
                }
            }
        }

        /// <summary>Debug: clear today's stamina/injury so the loop can be re-tested.</summary>
        public static void ResetForTesting()
        {
            PlayerState.SetCounter(DayKey, -1);
            try { Game.Heal(); }
            catch (Exception ex) { Log.Warn("test heal: " + ex.Message); }
        }

        /// <summary>Debug: take a minor wound (isWoundedFresh = true), which blocks searching.</summary>
        public static void InjureForTesting()
        {
            try { HealthData.ReceiveMinorWound(); }
            catch (Exception ex) { Log.Warn("test wound: " + ex.Message); }
        }

        // ------------------------------------------------------------------

        private static ScavengeLootDef Roll(List<ScavengeLootDef> loot)
        {
            if (loot == null || loot.Count == 0) return null;

            int total = 0;
            foreach (ScavengeLootDef entry in loot)
                if (entry != null && !string.IsNullOrEmpty(entry.Item) && entry.Weight > 0) total += entry.Weight;
            if (total <= 0) return null;

            int roll = UnityEngine.Random.Range(0, total);
            foreach (ScavengeLootDef entry in loot)
            {
                if (entry == null || string.IsNullOrEmpty(entry.Item) || entry.Weight <= 0) continue;
                roll -= entry.Weight;
                if (roll < 0) return entry;
            }

            return null;
        }

        private static string Expand(string template, ScavengeDestinationDef destination,
                                     string itemName, int count)
        {
            if (string.IsNullOrEmpty(template)) return "";
            return template
                .Replace("{where}", destination == null ? "" : destination.Label)
                .Replace("{item}", itemName ?? "")
                .Replace("{count}", count.ToString());
        }

        private static int Day()
        {
            try { return StoreStation.GetDayCounter(); }
            catch { return 0; }
        }

        private static int Used(LocationDef def, int day)
        {
            if (PlayerState.Counter(DayKey) != day) return 0;
            return PlayerState.Counter(UsedPrefix + def.Id);
        }

        private static void MarkUsed(LocationDef def, int day, int used)
        {
            PlayerState.SetCounter(DayKey, day);
            PlayerState.SetCounter(UsedPrefix + def.Id, used);
        }

    }
}