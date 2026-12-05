using System;
using System.Collections.Generic;

namespace Nikke
{
    /// <summary>
    /// The effect language used everywhere in content JSON.
    ///
    ///   flag:met_mira               set a flag            (flag:x=false clears)
    ///   counter:salt,+1             add to a counter      (counter:salt=5 sets)
    ///   rep:court,+5                change faction standing
    ///   heat:+10                    change mod heat
    ///   credit:+50                  add (or subtract) credits
    ///   favor:+5                    add (or subtract) the mod's research favor
    ///   night:+1                    advance the mod counter of survived nights
    ///   give:nk_item,3              spawn items into the inventory
    ///   take:nk_item,3              remove items (silently does nothing if short)
    ///   place:nk_item,1             spawn items the player OWNS onto the counter
    ///   back:nk_item,1              spawn owned items into the BACK counter (inside)
    ///   text:ow_last,A              store a string, readable as {text:ow_last}
    ///   loot:nk_loot           spawn one weighted roll of a loot table
    ///   quest:the_sink,+1           advance a quest         (quest:x=2 sets stage)
    ///   start:the_sink              start a quest at stage 0
    ///   heal                        clear the player's wounds
    ///   notice:ui.some.key          short toast (localized, {tokens} expanded)
    ///   doc:nk_note            open a readable document
    ///   open:dialogue,mira          open a dialogue window
    ///   open:journal|codex|status   open the journal on a page
    ///   open:shop,nk_shop      open a shop window
    ///   open:panel,some_panel       open a JSON-defined panel
    ///   open:tech,nk_tech_tree      open the mod's own research tree
    ///   sound:bell                  play Sounds/bell.* shipped with the mod
    ///   unlock:nk_place      reveal a night location
    ///   choose:<id>                 set a pending choice token (story bookkeeping)
    ///
    /// Effects run in order. A failing effect is logged and skipped, so one bad
    /// line in a dialogue node never blocks the rest of the node.
    /// </summary>
    internal static class Effects
    {
        public static void Run(IEnumerable<string> effects)
        {
            if (effects == null) return;
            foreach (string effect in effects) RunOne(effect);
        }

        public static void RunOne(string effect)
        {
            if (string.IsNullOrWhiteSpace(effect)) return;

            string verb = effect.Trim();
            string rest = "";
            int colon = verb.IndexOf(':');
            if (colon >= 0)
            {
                verb = effect.Substring(0, colon).Trim();
                rest = effect.Substring(colon + 1).Trim();
            }

            try
            {
                switch (verb.ToLowerInvariant())
                {
                    case "phone":
                    {
                        // Register a content phone contact. Only "nk_jin" for now;
                        // the contact answers but stays out of the phone book until
                        // the player calls it once.
                        string who = (rest ?? "").Trim();
                        if (who.Equals("nk_jin", StringComparison.OrdinalIgnoreCase)) PhoneSystem.EnsureJin();
                        else Log.Warn("effect: unknown phone contact '" + who + "'");
                        break;
                    }

                    case "flag":
                    {
                        string name = rest;
                        bool value = true;
                        int eq = rest.IndexOf('=');
                        if (eq >= 0)
                        {
                            name = rest.Substring(0, eq).Trim();
                            value = !rest.Substring(eq + 1).Trim().Equals("false", StringComparison.OrdinalIgnoreCase);
                        }
                        PlayerState.SetFlag(name, value);
                        break;
                    }

                    case "counter":
                    {
                        SplitAssign(rest, out string name, out string op, out int value);
                        if (op == "+") PlayerState.AddCounter(name, value);
                        else PlayerState.SetCounter(name, value);
                        break;
                    }

                    case "rep":
                    {
                        SplitAssign(rest, out string faction, out string op, out int value);
                        if (op == "+") PlayerState.AddRep(faction, value);
                        else PlayerState.SetRep(faction, value);
                        break;
                    }

                    case "heat":
                    {
                        SplitDelta(rest, out string op, out int value);
                        if (op == "+") PlayerState.AddHeat(value);
                        else PlayerState.SetHeat(value);
                        break;
                    }

                    case "credit":
                    {
                        SplitDelta(rest, out string op, out int value);
                        if (op == "+") Game.Earn(value);
                        else
                        {
                            // "=" means "make the balance exactly N": pay the difference.
                            int delta = value - Game.Cash();
                            if (delta > 0) Game.Earn(delta);
                            else Game.Spend(-delta);
                        }
                        break;
                    }

                    case "favor":
                    {
                        // Mod-owned research currency (state.counter.favor). Paid
                        // before credits when unlocking a tech node.
                        SplitDelta(rest, out string op, out int value);
                        TechSystem.AddFavor(op == "+" ? value : value - TechSystem.Favor());
                        break;
                    }

                    case "night":
                    {
                        // +N or =N both mean "advance by N"; the mod counter only
                        // ever counts up, so a negative value would be meaningless.
                        SplitDelta(rest, out string op, out int value);
                        int times = Math.Max(1, value);
                        for (int i = 0; i < times; i++) PlayerState.AddNight();
                        break;
                    }

                    case "give":
                    {
                        string[] parts = Args(rest);
                        if (parts.Length == 0) break;
                        Inventory.Give(parts[0], parts.Length > 1 ? ParseInt(parts[1], 1) : 1);
                        break;
                    }

                    case "take":
                    {
                        string[] parts = Args(rest);
                        if (parts.Length == 0) break;
                        Inventory.Remove(parts[0], parts.Length > 1 ? ParseInt(parts[1], 1) : 1);
                        break;
                    }

                    case "place":
                    {
                        // Spawn items the PLAYER already owns onto the counter: the
                        // reward you can simply pick up, no purchase involved.
                        string[] parts = Args(rest);
                        if (parts.Length == 0) break;
                        int count = Math.Max(1, parts.Length > 1 ? ParseInt(parts[1], 1) : 1);
                        for (int i = 0; i < count; i++) PlaceOwnedOnCounter(parts[0].Trim());
                        break;
                    }

                    case "back":
                    {
                        // Same as place:, but straight into the back counter (inside
                        // the shop) - used by profession unlocks that hand over a
                        // machine kit instead of a counter display.
                        string[] parts = Args(rest);
                        if (parts.Length == 0) break;
                        int count = Math.Max(1, parts.Length > 1 ? ParseInt(parts[1], 1) : 1);
                        for (int i = 0; i < count; i++) PlaceOwnedOnBackCounter(parts[0].Trim());
                        break;
                    }

                    case "text":
                    {
                        // String state, readable from content with {text:<name>}.
                        int comma = rest.IndexOf(',');
                        if (comma <= 0)
                        {
                            Log.Warn("effect: text needs <name>,<value> in \"" + effect + "\"");
                            break;
                        }
                        PlayerState.SetText(rest.Substring(0, comma).Trim(), rest.Substring(comma + 1).Trim());
                        break;
                    }

                    case "loot":
                        LootSystem.Spawn(rest);
                        break;

                    case "quest":
                    {
                        string questSpec = rest.Trim();
                        if (questSpec.Length == 0) break;

                        SplitAssign(questSpec, out string quest, out string op, out int value);
                        if (op == "+") QuestSystem.Advance(quest);
                        else QuestSystem.SetStage(quest, value);
                        break;
                    }

                    case "start":
                        QuestSystem.Start(rest);
                        break;

                    case "heal":
                        Game.Heal();
                        break;

                    case "notice":
                    {
                        // "notice:key,arg1" keeps the effect compact; the text is
                        // localized with {0}, {1}, ...
                        string[] parts = Args(rest);
                        string key = parts.Length > 0 ? parts[0] : rest;
                        var args = new List<object>();
                        for (int i = 1; i < parts.Length; i++) args.Add(parts[i]);
                        Toast.Show(args.Count == 0 ? Loc.Get(key) : Loc.Get(key, args.ToArray()));
                        break;
                    }

                    case "doc":
                        Documents.Open(rest);
                        break;

                    case "arc":
                        // A story beat that is only a line of narration: cheap way
                        // to make a panel or a location feel authored.
                        Toast.Show(Loc.Get(rest));
                        break;

                    case "open":
                        Open(rest);
                        break;

                    case "sound":
                        ModHelper.PlaySound(Ids.ModId, rest);
                        break;

                    case "unlock":
                        PlayerState.SetFlag("discovered." + rest, true);
                        break;

                    case "choose":
                        PlayerState.SetText("choice", rest);
                        break;

                    default:
                        Log.Warn("effect: unknown verb '" + verb + "' in \"" + effect + "\"");
                        break;
                }
            }
            catch (Exception ex)
            {
                Log.Error("effect \"" + effect + "\": " + ex.Message);
            }
        }

        private static void Open(string spec)
        {
            string[] parts = Args(spec);
            if (parts.Length == 0) return;

            string what = parts[0].ToLowerInvariant();
            string arg = parts.Length > 1 ? parts[1] : "";

            switch (what)
            {
                case "dialogue": DialogueWindow.Open(arg); break;
                case "journal": JournalWindow.Open(JournalWindow.PAGE_JOURNAL); break;
                case "codex": JournalWindow.Open(JournalWindow.PAGE_CODEX); break;
                case "status": JournalWindow.Open(JournalWindow.PAGE_STATUS); break;
                case "shop": ShopWindow.Open(arg); break;
                case "panel": PanelWindow.Open(arg); break;
                case "tech": TechWindow.Open(arg); break;
                default: Log.Warn("open: unknown target '" + spec + "'"); break;
            }
        }

        private static string[] Args(string text) =>
            string.IsNullOrEmpty(text) ? Array.Empty<string>() : text.Split(',');

        /// <summary>
        /// Spawns an item marked as the player's own and puts it on the counter.
        /// Owned items on the counter are yours: picking one up costs nothing, which
        /// is how a dialogue hands out a reward in place instead of silently dropping
        /// it into the inventory. Falls back to the back counter when the front grid
        /// is full, and is destroyed rather than orphaned when neither accepts it.
        /// </summary>
        private static void PlaceOwnedOnCounter(string itemId)
        {
            if (string.IsNullOrEmpty(itemId)) return;

            GameItem item = ModHelper.SpawnItem(itemId);
            if (item == null)
            {
                Log.Warn("effect place: unknown item '" + itemId + "'");
                return;
            }

            item.SetUnitCount(1);
            ModHelper.SetItemOwnerShip(item, true);
            ModHelper.MoveItemToFrontCounter(item);

            if (item.parentInventory == null)
            {
                ModHelper.MoveItemToBackCounter(item);
                if (item.parentInventory != null)
                {
                    Log.Info("effect place: '" + itemId + "' went to the back counter");
                    return;
                }
            }

            if (item.parentInventory == null)
            {
                Log.Warn("effect place: no room on either counter for '" + itemId + "'");
                item.Destroy();
            }
        }

        /// <summary>
        /// Spawns a player-owned item straight into the back counter (the shop's
        /// inside storage), so a profession unlock can hand over a machine kit
        /// without it landing in the backpack. Falls back to the inventory when the
        /// back counter is full; never silently loses the item.
        /// </summary>
        private static void PlaceOwnedOnBackCounter(string itemId)
        {
            if (string.IsNullOrEmpty(itemId)) return;

            GameItem item = ModHelper.SpawnItem(itemId);
            if (item == null)
            {
                Log.Warn("effect back: unknown item '" + itemId + "'");
                return;
            }

            item.SetUnitCount(1);
            ModHelper.SetItemOwnerShip(item, true);
            ModHelper.MoveItemToBackCounter(item);

            if (item.parentInventory == null)
            {
                ModHelper.MoveItemToInventory(item);
                if (item.parentInventory != null)
                {
                    Log.Info("effect back: '" + itemId + "' went to the inventory (back counter full)");
                    return;
                }
            }

            if (item.parentInventory == null)
            {
                Log.Warn("effect back: no room for '" + itemId + "'");
                item.Destroy();
            }
        }

        private static void SplitAssign(string text, out string name, out string op, out int value)
        {
            name = text;
            op = "+";
            value = 0;

            int plus = text.IndexOf('+');
            int equals = text.IndexOf('=');

            if (equals >= 0)
            {
                name = text.Substring(0, equals).Trim();
                op = "=";
                value = ParseInt(text.Substring(equals + 1).Trim(), 0);
            }
            else if (plus >= 0)
            {
                name = text.Substring(0, plus).Trim();
                value = ParseInt(text.Substring(plus + 1).Trim(), 0);
            }
            else
            {
                name = text.Trim();
            }
        }

        private static void SplitDelta(string text, out string op, out int value)
        {
            text = (text ?? "").Trim();
            if (text.StartsWith("+") || text.StartsWith("-"))
            {
                op = "+";
                value = ParseInt(text, 0);
            }
            else
            {
                op = "=";
                value = ParseInt(text, 0);
            }
        }

        private static int ParseInt(string text, int fallback) =>
            int.TryParse((text ?? "").Trim(), out int value) ? value : fallback;
    }
}