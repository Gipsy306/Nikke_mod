using System;
using System.Collections.Generic;
using UnityEngine;

namespace Nikke
{
    /// <summary>
    /// One window, four pages: active jobs, unlocked codex entries, the player's
    /// standing, and the chapter's own progression (the tide table). Everything
    /// is read from content definitions, so this screen grows with the mod.
    /// </summary>
    internal static class JournalWindow
    {
        public const int PAGE_JOURNAL = 0;
        public const int PAGE_CODEX = 1;
        public const int PAGE_STATUS = 2;

        private static int _page = PAGE_JOURNAL;

        public static void Open(int page)
        {
            _page = page;
            Render();
        }

        public static void Open() => Render();

        public static void Close() => UiKit.Close(Ids.WindowJournal);

        // ------------------------------------------------------------------

        private static void Render()
        {
            if (!UiKit.Available) return;
            QuestSystem.Tick();
            Build();
        }

        private static void Build()
        {
            string title = Loc.Ui("journal.title", "Lantern ledger");
            CustomUIBuilder builder = UiKit.Open(Ids.WindowJournal, title, 760f, 680f);
            if (builder == null) return;

            builder.AddHeader(title, "journal_header");

            builder.BeginRow(6f, TextAnchor.MiddleCenter);
            Tab(builder, PAGE_JOURNAL, "journal.page.journal", "Jobs", "journal_tab_0");
            Tab(builder, PAGE_CODEX, "journal.page.codex", "Codex", "journal_tab_1");
            Tab(builder, PAGE_STATUS, "journal.page.status", "Standing", "journal_tab_2");
            builder.End();
            builder.AddSeparator("journal_sep", 6);

            builder.BeginScrollFlexible(UiTheme.H(410f));
            switch (_page)
            {
                case PAGE_CODEX: BuildCodex(builder); break;
                case PAGE_STATUS: BuildStatus(builder); break;
                default: BuildJournal(builder); break;
            }
            builder.End();

            builder.AddSeparator("journal_sep2", 6);
            builder.AddCloseButton(Close, "journal_close");
            builder.ShowScaled();
        }

        private static void Tab(CustomUIBuilder builder, int page, string locKey, string fallback, string id)
        {
            string label = Loc.Ui(locKey, fallback);
            if (_page == page) label = "[ " + label + " ]";
            builder.AddButton(label, () => Open(page), id);
        }

        // ------------------------------------------------------------------

        private static void BuildJournal(CustomUIBuilder builder)
        {
            List<QuestDef> quests = ContentDb.ActiveQuests();

            if (quests.Count == 0)
            {
                builder.AddLabel(Loc.Ui("journal.no_jobs", "No active jobs."), "journal_empty");
                return;
            }

            foreach (QuestDef quest in quests)
            {
                int stage = QuestSystem.Stage(quest.Id);
                builder.AddHeader(QuestSystem.Title(quest), "journal_quest_" + quest.Id);

                if (stage >= 0 && stage < quest.Stages.Count)
                {
                    builder.AddLabel(QuestSystem.StageText(quest, stage), "journal_stage_" + quest.Id);

                    foreach (string objective in quest.Stages[stage].Objectives)
                        builder.AddLabel("- " + Text.Expand(objective), "journal_obj_" + quest.Id);
                }

                int total = quest.Stages.Count;
                if (total > 0) builder.Meter(Loc.Ui("journal.progress", "Progress"), (stage + 1f) / total, "journal_bar_" + quest.Id);

                builder.AddSeparator("journal_sep_" + quest.Id, 4);
            }
        }

        private static void BuildCodex(CustomUIBuilder builder)
        {
            var byCategory = new List<KeyValuePair<string, List<CodexDef>>>();
            var lookup = new Dictionary<string, List<CodexDef>>(StringComparer.OrdinalIgnoreCase);
            int hidden = 0;

            foreach (CodexDef entry in ContentDb.Codex)
            {
                if (!Conditions.Ok(entry.Unlock)) { hidden++; continue; }

                if (!lookup.TryGetValue(entry.Category ?? "World", out List<CodexDef> list))
                {
                    list = new List<CodexDef>();
                    lookup[entry.Category ?? "World"] = list;
                    byCategory.Add(new KeyValuePair<string, List<CodexDef>>(entry.Category ?? "World", list));
                }
                list.Add(entry);
            }

            if (byCategory.Count == 0)
                builder.AddLabel(Loc.Ui("codex.empty", "Nothing recorded yet."), "codex_empty");

            foreach (KeyValuePair<string, List<CodexDef>> pair in byCategory)
            {
                builder.AddHeader(Loc.Or("codex.category." + pair.Key, pair.Key), "codex_cat_" + pair.Key);
                foreach (CodexDef entry in pair.Value)
                {
                    builder.AddHeader(Loc.Or("codex." + entry.Id + ".title", entry.Title), "codex_title_" + entry.Id);
                    builder.Paragraph(Text.Expand(Loc.Or("codex." + entry.Id + ".body", entry.Body)), "codex_body_" + entry.Id);
                    builder.AddSeparator("codex_sep_" + entry.Id, 4);
                }
            }

            if (hidden > 0)
                builder.AddLabel(Loc.Ui("codex.locked", "Unrecorded entries") + ": " + hidden, "codex_locked");
        }

        private static void BuildStatus(CustomUIBuilder builder)
        {
            builder.AddLabel(Loc.Ui("status.day", "Day") + ": " + PlayerState.Day
                             + "    " + Loc.Ui("status.night", "Nights") + ": " + PlayerState.Night, "status_time");
            builder.AddLabel(Loc.Ui("common.credits", "Credits") + ": " + Game.Cash(), "status_cash");
            builder.AddSeparator("status_sep", 6);

            builder.Meter(Loc.Ui("common.heat", "Heat"), PlayerState.Heat / 100f, "status_heat");

            if (ContentDb.Factions.Count == 0)
            {
                builder.AddLabel(Loc.Ui("status.no_factions", "No factions defined."), "status_no_factions");
                return;
            }

            builder.AddSeparator("status_sep2", 6);
            foreach (FactionDef faction in ContentDb.Factions)
            {
                int value = PlayerState.Rep(faction.Id);
                string name = Loc.Or("faction." + faction.Id + ".name", faction.Name);
                string desc = Loc.Or("faction." + faction.Id + ".desc", faction.Desc);
                builder.Meter(name, value / 100f, "status_rep_" + faction.Id);
                if (!string.IsNullOrEmpty(desc)) builder.AddLabel(desc, "status_rep_desc_" + faction.Id);
            }
        }
    }
}