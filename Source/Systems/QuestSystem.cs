using System;
using System.Collections.Generic;

namespace Nikke
{
    /// <summary>
    /// Data-driven quests.
    ///
    /// A quest is a list of stages. Stage N becomes active when stage N-1's
    /// completion condition ("if") is true, so the author describes the shape of
    /// the story and the framework advances it from any trigger: nightfall, a
    /// dialogue, a panel button.
    ///
    /// Everything is stored as one int per quest, so saves survive content edits
    /// as long as you APPEND stages instead of reordering them. That is the only
    /// hard rule of the quest format.
    /// </summary>
    internal static class QuestSystem
    {
        private static int _depth;

        public static int Stage(string questId) => PlayerState.QuestStage(questId);

        public static bool Started(string questId) => Stage(questId) >= 0;

        public static bool Complete(string questId)
        {
            QuestDef quest = ContentDb.Quest(questId);
            return quest != null && Stage(questId) >= quest.Stages.Count;
        }

        public static void Start(string questId) => SetStage(questId, 0);

        public static void SetStage(string questId, int stage)
        {
            QuestDef quest = ContentDb.Quest(questId);
            if (quest == null)
            {
                Log.Warn("quest: unknown '" + questId + "'");
                return;
            }

            int clamped = Math.Max(-1, Math.Min(stage, quest.Stages.Count));
            PlayerState.SetQuestStage(questId, clamped);

            if (clamped >= 0 && clamped < quest.Stages.Count)
            {
                Log.Info("quest " + questId + " -> stage " + clamped);
                Effects.Run(quest.Stages[clamped].OnEnter);
            }
            else if (clamped >= quest.Stages.Count)
            {
                Log.Info("quest " + questId + " complete");
                Toast.Show(Loc.Ui("quest.complete", "Quest complete: ") + Title(quest));
            }
        }

        public static void Advance(string questId)
        {
            if (_depth > 8)
            {
                Log.Warn("quest advance recursion guard for " + questId);
                return;
            }

            _depth++;
            try
            {
                int stage = Stage(questId);
                if (stage < 0) SetStage(questId, 0);
                else SetStage(questId, stage + 1);
            }
            finally
            {
                _depth--;
            }
        }

        /// <summary>
        /// Check every started quest for an automatic transition. Cheap enough to
        /// call on nightfall, after dialogue, and when the journal opens.
        /// </summary>
        public static void Tick()
        {
            if (_depth > 8) return;
            _depth++;
            try
            {
                foreach (QuestDef quest in ContentDb.Quests)
                {
                    int stage = Stage(quest.Id);
                    if (stage < 0) continue;

                    int next = stage + 1;
                    if (next >= quest.Stages.Count) continue;

                    string condition = quest.Stages[next].If;
                    if (string.IsNullOrEmpty(condition)) continue;
                    if (!Conditions.Ok(condition)) continue;

                    SetStage(quest.Id, next);
                }
            }
            catch (Exception ex)
            {
                Log.Error("quest tick: " + ex.Message);
            }
            finally
            {
                _depth--;
            }
        }

        // ---- presentation helpers --------------------------------------------

        public static string Title(QuestDef quest) => Loc.Or("quest." + quest.Id + ".title", quest.Title);

        public static string StageText(QuestDef quest, int stage)
        {
            if (stage < 0 || stage >= quest.Stages.Count) return "";
            QuestStageDef def = quest.Stages[stage];
            return Text.Expand(Loc.Or("quest." + quest.Id + ".stage." + stage, def.Text));
        }
    }

    /// <summary>Weighted loot tables defined in Content/loot/*.json.</summary>
    internal static class LootSystem
    {
        public static string Roll(string tableId)
        {
            LootDef table = ContentDb.LootTable(tableId);
            if (table == null || table.Entries.Count == 0)
            {
                Log.Warn("loot: unknown or empty table '" + tableId + "'");
                return null;
            }

            float total = 0f;
            foreach (LootEntryDef entry in table.Entries)
                if (entry != null && entry.Weight > 0f) total += entry.Weight;

            if (total <= 0f) return null;

            float pick = UnityEngine.Random.Range(0f, total);
            foreach (LootEntryDef entry in table.Entries)
            {
                if (entry == null || entry.Weight <= 0f) continue;
                pick -= entry.Weight;
                if (pick <= 0f) return entry.Item;
            }
            return table.Entries[table.Entries.Count - 1].Item;
        }

        public static bool Spawn(string tableId)
        {
            string itemId = Roll(tableId);
            if (string.IsNullOrEmpty(itemId)) return false;

            int count = 1;
            LootDef table = ContentDb.LootTable(tableId);
            if (table != null)
                foreach (LootEntryDef entry in table.Entries)
                    if (entry != null && string.Equals(entry.Item, itemId, StringComparison.OrdinalIgnoreCase))
                        count = Math.Max(1, entry.Count);

            return Inventory.Give(itemId, count);
        }
    }
}