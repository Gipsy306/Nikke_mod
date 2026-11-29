using System;
using System.Collections.Generic;

namespace Nikke
{
    /// <summary>
    /// The condition language used by every JSON definition (dialogue choices,
    /// quest stages, location visibility, panel rows, ...).
    ///
    /// Primitives
    ///   always                    true
    ///   never                     false
    ///   flag:met_mira             flag is set
    ///   !flag:met_mira            negation (also "not:")
    ///   counter:salt>=10          named counter
    ///   rep:court>=30             faction standing (0..100)
    ///   heat>=40                  mod heat (0..100)
    ///   night>=3                  nights survived in this run
    ///   day>=5                    in-game day of month
    ///   quest:the_sink>=2         quest stage (-1 = not started)
    ///   stage:the_sink:2          same, with the stage as a second argument
    ///   own:nk_item>=3            units of an item in the player's inventory
    ///   owntag:NIKKE_ITEM>=5      units carrying a tag
    ///   locvisits:nk_place>=1 visits to a location
    ///   at:nk_place           currently standing in that location
    ///   outside                   player is away from the store
    ///   wounded                   the player is wounded
    ///   upgrade:nk_research        research node unlocked
    ///   mod:other_mod             another mod is running (soft compatibility)
    ///
    /// Combinators (semicolon separated, no nesting depth limit)
    ///   all:flag:a;rep:court>=10
    ///   any:flag:a;flag:b
    ///   not:flag:a
    ///
    /// A bare primitive is "true / >0". A malformed condition is false and is
    /// logged exactly once, so a typo never spams the log or blocks a save.
    /// </summary>
    internal static class Conditions
    {
        private static readonly HashSet<string> Warned = new HashSet<string>();

        public static bool All(IEnumerable<string> conditions)
        {
            if (conditions == null) return true;
            foreach (string condition in conditions)
                if (!Eval(condition)) return false;
            return true;
        }

        public static bool Any(IEnumerable<string> conditions)
        {
            if (conditions == null) return false;
            foreach (string condition in conditions)
                if (Eval(condition)) return true;
            return false;
        }

        /// <summary>True when every condition is empty or satisfied.</summary>
        public static bool Ok(string condition) => string.IsNullOrWhiteSpace(condition) || Eval(condition);

        public static bool Eval(string expression)
        {
            if (string.IsNullOrWhiteSpace(expression)) return true;
            string expr = expression.Trim();

            if (expr == "always" || expr == "*" || expr == "true") return true;
            if (expr == "never" || expr == "false") return false;

            if (StartsWith(expr, "all:")) return All(Split(expr.Substring(4), ';'));
            if (StartsWith(expr, "any:")) return Any(Split(expr.Substring(4), ';'));
            if (StartsWith(expr, "not:")) return !Eval(expr.Substring(4));
            if (expr[0] == '!') return !Eval(expr.Substring(1));

            // An un-prefixed semicolon list is the single most common authoring
            // mistake. Treat it as "all:" instead of failing the whole expression,
            // and say so once.
            if (expr.IndexOf(';') > 0)
            {
                Warn(expr, "multiple conditions should use an 'all:' or 'any:' prefix; treated as 'all:'");
                return All(Split(expr, ';'));
            }

            try
            {
                return EvalPrimitive(expr);
            }
            catch (Exception ex)
            {
                Warn(expr, ex.Message);
                return false;
            }
        }

        private static bool EvalPrimitive(string expr)
        {
            string key = expr;
            string op = null;
            int expected = 0;

            foreach (string candidate in new[] { ">=", "<=", "==", "!=", ">", "<" })
            {
                int index = expr.IndexOf(candidate, StringComparison.Ordinal);
                if (index <= 0) continue;
                key = expr.Substring(0, index).Trim();
                op = candidate;
                expected = int.Parse(expr.Substring(index + candidate.Length).Trim());
                break;
            }

            int actual;
            switch (Part(key, out string name))
            {
                case "flag":
                    return op == null ? PlayerState.Flag(name) : Compare(PlayerState.Flag(name) ? 1 : 0, op, expected);

                case "counter":
                    actual = PlayerState.Counter(name);
                    break;

                case "rep":
                    actual = PlayerState.Rep(name);
                    break;

                case "heat":
                    actual = PlayerState.Heat;
                    break;

                case "night":
                    actual = PlayerState.Night;
                    break;

                case "day":
                    actual = PlayerState.Day;
                    break;

                case "servedtoday":
                    // Customers received today (resets when the shutter opens).
                    actual = DayStats.ServedToday;
                    break;

                case "quest":
                    actual = PlayerState.QuestStage(name);
                    break;

                case "stage":
                {
                    // stage:<quest>:<n>  -> quest is at least stage n
                    int colon = name.LastIndexOf(':');
                    if (colon <= 0) { Warn(expr, "stage needs <quest>:<n>"); return false; }
                    string quest = name.Substring(0, colon).Trim();
                    int want = int.Parse(name.Substring(colon + 1).Trim());
                    return PlayerState.QuestStage(quest) >= want;
                }

                case "own":
                    actual = Inventory.Count(name);
                    break;

                case "owntag":
                    actual = Inventory.CountTag(name);
                    break;

                case "locvisits":
                    actual = PlayerState.LocationVisits(name);
                    break;

                case "at":
                    return string.Equals(Game.CurrentLocation(), name, StringComparison.OrdinalIgnoreCase);

                case "outside":
                    return Game.OutsideStore();

                case "wounded":
                    return Game.Wounded();

                case "upgrade":
                    return Game.UpgradeUnlocked(name);

                case "mod":
                    return ModHelper.IsModRunning(name);

                default:
                    Warn(expr, "unknown condition");
                    return false;
            }

            if (op == null) return actual > 0;
            return Compare(actual, op, expected);
        }

        private static bool Compare(int actual, string op, int expected)
        {
            switch (op)
            {
                case ">=": return actual >= expected;
                case "<=": return actual <= expected;
                case "==": return actual == expected;
                case "!=": return actual != expected;
                case ">": return actual > expected;
                default: return actual < expected;
            }
        }

        private static bool StartsWith(string text, string prefix) =>
            text.StartsWith(prefix, StringComparison.OrdinalIgnoreCase);

        private static string Part(string key, out string name)
        {
            int colon = key.IndexOf(':');
            if (colon < 0)
            {
                name = "";
                return key.Trim().ToLowerInvariant();
            }
            name = key.Substring(colon + 1).Trim();
            return key.Substring(0, colon).Trim().ToLowerInvariant();
        }

        private static List<string> Split(string text, char separator)
        {
            var list = new List<string>();
            if (string.IsNullOrEmpty(text)) return list;
            foreach (string part in text.Split(separator))
                if (!string.IsNullOrWhiteSpace(part)) list.Add(part.Trim());
            return list;
        }

        private static void Warn(string expr, string why)
        {
            if (!Warned.Add(expr + "|" + why)) return;
            Log.Warn("condition '" + expr + "': " + why);
        }
    }
}