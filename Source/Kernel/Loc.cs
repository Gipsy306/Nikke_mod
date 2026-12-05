using System;
using System.Collections.Generic;

namespace Nikke
{
    /// <summary>
    /// Localization.
    ///
    /// Lookup order for every player-visible string:
    ///   1. the mod's own override table (see ApplyLanguage), when one is active
    ///   2. Localization/&lt;locale&gt;.csv  shipped next to the DLL (zh, zh-Hans, en, ...)
    ///   3. Localization/en.csv            game-side fallback
    ///   4. the text embedded in the content JSON (authoring fallback)
    ///   5. the key itself                 (makes gaps obvious in game)
    ///
    /// Why step 1 exists: the game selects a locale by its own code (`zh`, not
    /// `zh-Hans`, on a Chinese install). If the mod only ships `zh-Hans.csv`, every
    /// lookup for `zh` falls through to English even though the translation is right
    /// there. ApplyLanguage loads the matching file itself, so the mod reads Chinese
    /// regardless of which code the game picked, and the player can also force a
    /// language from the mod options.
    /// </summary>
    internal static class Loc
    {
        private static readonly Dictionary<string, string> Override =
            new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        /// <summary>Locale code currently loaded as an override, or null.</summary>
        public static string ActiveOverride { get; private set; }

        /// <summary>
        /// Loads Localization/&lt;code&gt;.csv into the override table.
        /// "auto" (or empty) picks a file that matches the game's current locale:
        /// zh* → zh-Hans (then zh), en* → none (English lives in the JSON), otherwise
        /// the exact code when a file exists.
        /// </summary>
        public static void ApplyLanguage(string code)
        {
            Override.Clear();
            ActiveOverride = null;

            try
            {
                string resolved = Resolve(code);
                if (string.IsNullOrEmpty(resolved)) return;

                string text = ModHelper.ReadModFileText(Ids.ModId, "Localization/" + resolved + ".csv");
                if (string.IsNullOrEmpty(text))
                {
                    Log.Warn("localization: no Localization/" + resolved + ".csv shipped");
                    return;
                }

                int count = Parse(text);
                ActiveOverride = resolved;
                Log.Info("localization override: " + resolved + " (" + count + " entries)");
            }
            catch (Exception ex)
            {
                Log.Warn("localization override failed: " + ex.Message);
            }
        }

        private static string Resolve(string code)
        {
            string wanted = (code ?? "auto").Trim();

            if (!wanted.Equals("auto", StringComparison.OrdinalIgnoreCase))
                return wanted;

            string current = null;
            try
            {
                var locale = ModHelper.GetCurrentLocale();
                if (locale != null) current = locale.Identifier.Code;
            }
            catch (Exception ex)
            {
                Log.Warn("localization: cannot read the game locale: " + ex.Message);
            }

            if (string.IsNullOrEmpty(current)) return null;

            // Chinese installs report "zh"; some report zh-Hans / zh-CN. Prefer the
            // richest file we ship, then the short code.
            if (current.StartsWith("zh", StringComparison.OrdinalIgnoreCase))
            {
                if (HasFile("zh-Hans")) return "zh-Hans";
                if (HasFile("zh")) return "zh";
                return null;
            }

            if (current.StartsWith("en", StringComparison.OrdinalIgnoreCase)) return null;

            return HasFile(current) ? current : null;
        }

        private static bool HasFile(string code)
        {
            try { return ModHelper.ModFileExists(Ids.ModId, "Localization/" + code + ".csv"); }
            catch { return false; }
        }

        private static int Parse(string text)
        {
            int count = 0;
            foreach (string raw in text.Split('\n'))
            {
                string line = raw.Trim().TrimEnd('\r');
                if (line.Length == 0 || line[0] == '#') continue;

                int comma = line.IndexOf(',');
                if (comma <= 0) continue;

                string key = line.Substring(0, comma).Trim();
                string value = line.Substring(comma + 1).Trim();

                if (value.Length >= 2 && value[0] == '"' && value[value.Length - 1] == '"')
                    value = value.Substring(1, value.Length - 2);

                value = value.Replace("\"\"", "\"").Replace("\\n", "\n");
                if (key.Length == 0) continue;

                Override[key] = value;
                count++;
            }
            return count;
        }

        /// <summary>
        /// Suffixes of every "type_&lt;tag&gt;" entry in the loaded override table.
        /// The companion Harmony layer turns these into the vanilla Mechanic labels;
        /// the main mod uses them to expose the tags to the negotiation UI.
        /// </summary>
        public static List<string> TypeTags()
        {
            var tags = new List<string>();
            if (ActiveOverride == null) return tags;

            foreach (KeyValuePair<string, string> pair in Override)
            {
                if (string.IsNullOrEmpty(pair.Value)) continue;
                if (!pair.Key.StartsWith("type_", StringComparison.OrdinalIgnoreCase)) continue;
                if (pair.Key.Length <= 5) continue;
                if (pair.Value == pair.Key) continue;
                tags.Add(pair.Key.Substring(5));
            }

            return tags;
        }

        public static string Get(string key)
        {
            if (string.IsNullOrEmpty(key)) return "";

            if (ActiveOverride != null && Override.TryGetValue(key, out string translated))
                return translated;

            try
            {
                string value = ModHelper.GetLocalized(Ids.ModId, key, null);
                return string.IsNullOrEmpty(value) ? key : value;
            }
            catch
            {
                return key;
            }
        }

        public static string Get(string key, params object[] args)
        {
            if (args == null || args.Length == 0) return Get(key);

            if (ActiveOverride != null && Override.TryGetValue(key, out string translated))
            {
                try { return string.Format(translated, args); }
                catch { return translated; }
            }

            try
            {
                string value = ModHelper.GetLocalized(Ids.ModId, key, args);
                return string.IsNullOrEmpty(value) ? key : value;
            }
            catch
            {
                return key;
            }
        }

        /// <summary>Localized value, or <paramref name="fallback"/> when the key is missing.</summary>
        public static string Or(string key, string fallback)
        {
            string value = Get(key);
            return value == key ? (fallback ?? "") : value;
        }

        public static string Or(string key, string fallback, params object[] args)
        {
            string value = Get(key, args);
            return value == key || string.IsNullOrEmpty(value)
                ? string.Format(fallback ?? "", args ?? Array.Empty<object>())
                : value;
        }

        // ---- naming conventions used by the content pipeline ------------------
        public static string ItemName(string id, string fallback = null)
        {
            if (string.IsNullOrEmpty(id)) return fallback ?? "";

            string csv = Or("item." + id + ".name", null);
            if (!string.IsNullOrEmpty(csv)) return csv;

            // Content text lives in JSON now; this keeps {item:id} tokens and
            // ItemName() callers working without a CSV entry.
            try
            {
                ItemDef def = ContentDb.Item(id);
                if (def != null && !string.IsNullOrEmpty(def.Name)) return def.Name;
            }
            catch { }

            return fallback ?? id;
        }

        /// <summary>
        /// Display name for any item id: CSV override, content JSON, then the game's
        /// own localized item name (vanilla ids), then the raw id.
        /// </summary>
        public static string ItemDisplayName(string id)
        {
            if (string.IsNullOrEmpty(id)) return "";

            string ours = Or("item." + id + ".name", null);
            if (!string.IsNullOrEmpty(ours)) return ours;

            try
            {
                ItemDef def = ContentDb.Item(id);
                if (def != null && !string.IsNullOrEmpty(def.Name)) return def.Name;
            }
            catch { }

            try
            {
                string game = LocHelper.GetLocalizedItem(id, null);
                if (!string.IsNullOrEmpty(game)) return game;
            }
            catch (Exception ex)
            {
                Log.Debug("item display name " + id + ": " + ex.Message);
            }

            return id;
        }
        public static string ItemDesc(string id, string fallback = null) => Or("item." + id + ".desc", fallback);
        public static string ItemFlavor(string id, string fallback = null) => Or("item." + id + ".flavor", fallback);
        public static string MachineName(string id, string fallback = null) => Or("machine." + id + ".name", fallback ?? id);
        public static string MachineDesc(string id, string fallback = null) => Or("machine." + id + ".desc", fallback);
        public static string NpcName(string id, string fallback = null) => Or("npc." + id + ".name", fallback ?? id);
        public static string NpcTitle(string id, string fallback = null) => Or("npc." + id + ".title", fallback ?? "");
        public static string LocationName(string id, string fallback = null) => Or("loc." + id + ".name", fallback ?? id);
        public static string LocationDesc(string id, string fallback = null) => Or("loc." + id + ".desc", fallback);
        public static string DocBody(string id, string fallback = null) => Or("doc." + id + ".body", fallback);
        public static string Ui(string key, string fallback) => Or("ui." + key, fallback);
    }

    /// <summary>
    /// {token} expansion for authored strings:
    ///   {player} {store} {cash} {day} {night} {heat} {rep:faction} {item:nk_item}
    ///   {text:name}  string stored by an effect ("text:name,value")
    /// Unknown tokens are left as-is so a typo is visible, never a crash.
    /// </summary>
    internal static class Text
    {
        public static string Expand(string input)
        {
            if (string.IsNullOrEmpty(input) || input.IndexOf('{') < 0) return input ?? "";

            var sb = new System.Text.StringBuilder(input.Length + 32);
            int i = 0;
            while (i < input.Length)
            {
                char c = input[i];
                if (c != '{')
                {
                    sb.Append(c);
                    i++;
                    continue;
                }

                int end = input.IndexOf('}', i + 1);
                if (end < 0)
                {
                    sb.Append(input, i, input.Length - i);
                    break;
                }

                sb.Append(Resolve(input.Substring(i + 1, end - i - 1).Trim()));
                i = end + 1;
            }
            return sb.ToString();
        }

        private static string Resolve(string token)
        {
            try
            {
                if (token.StartsWith("item:", StringComparison.OrdinalIgnoreCase))
                    return Loc.ItemName(token.Substring(5));

                if (token.StartsWith("rep:", StringComparison.OrdinalIgnoreCase))
                    return PlayerState.Rep(token.Substring(4)).ToString();

                if (token.StartsWith("text:", StringComparison.OrdinalIgnoreCase))
                    return PlayerState.Text(token.Substring(5));

                switch (token.ToLowerInvariant())
                {
                    case "player": return Game.PlayerName();
                    case "store": return Game.StoreName();
                    case "cash": return Game.Cash().ToString();
                    case "day": return PlayerState.Day.ToString();
                    case "night": return PlayerState.Night.ToString();
                    case "heat": return PlayerState.Heat.ToString();
                    default: return "{" + token + "}";
                }
            }
            catch (Exception ex)
            {
                // Returning the braces keeps a typo visible in game; the log line
                // says why the token could not be resolved.
                Log.Warn("text token {" + token + "}: " + ex.Message);
                return "{" + token + "}";
            }
        }
    }
}