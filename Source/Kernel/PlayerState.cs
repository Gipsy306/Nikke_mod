using System;
using System.Collections.Generic;

namespace Nikke
{
    /// <summary>
    /// All persistent mod state. Written through ModHelper.SetModData*, which the
    /// game serialises into the save file, so no save-format changes are needed.
    ///
    /// Key layout (all under mod id "lantern"):
    ///   state.flag.&lt;name&gt;          bool
    ///   state.counter.&lt;name&gt;       int
    ///   state.rep.&lt;faction&gt;        int   (0..100)
    ///   state.quest.&lt;id&gt;           int   (-1 = not started, N = stage N)
    ///   state.text.&lt;name&gt;          string
    ///   state.heat                  int   (0..100)
    ///   state.night                 int   (nights survived with this mod)
    ///   state.loc.&lt;id&gt;.visits      int
    ///
    /// Every accessor tolerates a missing key, so adding content never needs a
    /// migration: an unknown flag is simply false.
    /// </summary>
    internal static class PlayerState
    {
        // ---- lifecycle --------------------------------------------------------

        /// <summary>Wipe every key this mod owns (new run).</summary>
        public static void ResetAll()
        {
            Log.Guard("reset mod data", () =>
            {
                List<string> keys = ModHelper.GetModDataKeys(Ids.ModId);
                if (keys == null) return;

                foreach (string key in keys.ToArray())
                {
                    // Only touch our own namespace: the same dictionary can hold
                    // bookkeeping the loader itself wrote.
                    if (string.IsNullOrEmpty(key) || !key.StartsWith("state.", StringComparison.Ordinal)) continue;
                    try { ModHelper.RemoveModData(Ids.ModId, key); } catch { }
                }
            });
        }

        /// <summary>
        /// Forget every daytime-visitor bookkeeping key (met flags, last day, visits).
        /// Used by the debug panel so a once-only test visitor can be re-run without
        /// starting a new save.
        /// </summary>
        public static void ClearVisitorState()
        {
            Log.Guard("clear visitor state", () =>
            {
                List<string> keys = ModHelper.GetModDataKeys(Ids.ModId);
                if (keys == null) return;

                foreach (string key in keys.ToArray())
                {
                    if (string.IsNullOrEmpty(key) || !key.StartsWith("visitor.", StringComparison.Ordinal)) continue;
                    try { ModHelper.RemoveModData(Ids.ModId, key); } catch { }
                }
            });
        }

        // ---- flags ------------------------------------------------------------

        public static bool Flag(string name)
        {
            if (string.IsNullOrEmpty(name)) return false;
            return ModHelper.GetModDataBool(Ids.ModId, Ids.KeyFlag + name, false);
        }

        public static void SetFlag(string name, bool value)
        {
            if (string.IsNullOrEmpty(name)) return;
            ModHelper.SetModDataBool(Ids.ModId, Ids.KeyFlag + name, value);
            Log.Debug("flag " + name + " = " + value);
        }

        // ---- counters ---------------------------------------------------------

        public static int Counter(string name)
        {
            if (string.IsNullOrEmpty(name)) return 0;
            return ModHelper.GetModDataInt(Ids.ModId, Ids.KeyCounter + name, 0);
        }

        public static void SetCounter(string name, int value)
        {
            if (string.IsNullOrEmpty(name)) return;
            ModHelper.SetModDataInt(Ids.ModId, Ids.KeyCounter + name, value);
        }

        public static void AddCounter(string name, int delta) => SetCounter(name, Counter(name) + delta);

        // ---- faction standing -------------------------------------------------

        public static int Rep(string faction) => Clamp(ModHelper.GetModDataInt(Ids.ModId, Ids.KeyRep + faction, 0), 0, 100);

        public static void SetRep(string faction, int value)
        {
            if (string.IsNullOrEmpty(faction)) return;
            ModHelper.SetModDataInt(Ids.ModId, Ids.KeyRep + faction, Clamp(value, 0, 100));
        }

        public static void AddRep(string faction, int delta) => SetRep(faction, Rep(faction) + delta);

        // ---- heat / calendar --------------------------------------------------

        public static int Heat => Clamp(ModHelper.GetModDataInt(Ids.ModId, Ids.KeyHeat, 0), 0, 100);
        public static void SetHeat(int value) => ModHelper.SetModDataInt(Ids.ModId, Ids.KeyHeat, Clamp(value, 0, 100));
        public static void AddHeat(int delta) => SetHeat(Heat + delta);

        public static int Night => ModHelper.GetModDataInt(Ids.ModId, Ids.KeyNight, 0);
        public static void AddNight() => ModHelper.SetModDataInt(Ids.ModId, Ids.KeyNight, Night + 1);

        public static int Day => Game.Day();

        // ---- quests -----------------------------------------------------------

        public static int QuestStage(string questId)
        {
            if (string.IsNullOrEmpty(questId)) return -1;
            return ModHelper.GetModDataInt(Ids.ModId, Ids.KeyQuest + questId, -1);
        }

        public static void SetQuestStage(string questId, int stage)
        {
            if (string.IsNullOrEmpty(questId)) return;
            ModHelper.SetModDataInt(Ids.ModId, Ids.KeyQuest + questId, stage);
        }

        // ---- strings ----------------------------------------------------------

        public static string Text(string name)
        {
            if (string.IsNullOrEmpty(name)) return "";
            return ModHelper.GetModData(Ids.ModId, Ids.KeyText + name, "");
        }

        public static void SetText(string name, string value)
        {
            if (string.IsNullOrEmpty(name)) return;
            ModHelper.SetModData(Ids.ModId, Ids.KeyText + name, value ?? "");
        }

        // ---- locations --------------------------------------------------------

        public static int LocationVisits(string locationId)
        {
            if (string.IsNullOrEmpty(locationId)) return 0;
            return ModHelper.GetModDataInt(Ids.ModId, Ids.KeyLocVisits + locationId + ".visits", 0);
        }

        public static void AddLocationVisit(string locationId)
        {
            if (string.IsNullOrEmpty(locationId)) return;
            ModHelper.SetModDataInt(Ids.ModId, Ids.KeyLocVisits + locationId + ".visits",
                LocationVisits(locationId) + 1);
        }

        // ---- helpers ----------------------------------------------------------

        public static int Clamp(int value, int lo, int hi) => value < lo ? lo : (value > hi ? hi : value);
    }
}