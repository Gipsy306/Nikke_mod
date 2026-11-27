using System;

namespace Nikke
{
    /// <summary>
    /// Player-facing mod options (shown in the game's mod options panel) plus
    /// the framework's own switches. Everything is optional: if ModConfig is
    /// unavailable in this build, defaults are used and nothing throws.
    /// </summary>
    internal static class ModSettings
    {
        public static bool DebugTools = true;
        public static bool VerboseLog;

        /// <summary>"auto" follows the game locale; otherwise a locale file code.</summary>
        public static string Language = "auto";

        public static void Init()
        {
            try
            {
                ModConfig config = ModConfig.For(Ids.ModId);
                if (config == null) return;

                ConfigEntry<bool> debug = config.Define(
                    "debug_tools", true, "General",
                    () => "Developer tools",
                    () => "Adds grant / teleport / content-dump helpers to the modding debug panel.",
                    false);
                if (debug != null) DebugTools = debug.Value;

                ConfigEntry<bool> verbose = config.Define(
                    "verbose_log", false, "General",
                    () => "Verbose log",
                    () => "Logs every content registration and DSL evaluation while authoring.",
                    false);
                if (verbose != null) VerboseLog = verbose.Value;

                // ---- interface -------------------------------------------------
                ConfigEntry<float> scale = config.Define(
                    "ui_scale", UiTheme.Scale, "Interface",
                    () => "Window scale",
                    0.8f, 1.8f,
                    () => "Grows every window. Raise it if text wraps into the next row; lower it if windows do not fit the screen.",
                    false);
                if (scale != null)
                {
                    UiTheme.Scale = scale.Value;
                    scale.OnChanged += value =>
                    {
                        UiTheme.Scale = value;
                        UiTheme.Clamp();
                        Log.Info("ui scale -> " + UiTheme.Scale.ToString("0.00"));
                    };
                }

                ConfigEntry<float> font = config.Define(
                    "ui_font_scale", UiTheme.FontScale, "Interface",
                    () => "Text size",
                    0.8f, 2.2f,
                    () => "Scales every label and button text. Raise it if text is hard to read; lower it if text clips.",
                    false);
                if (font != null)
                {
                    UiTheme.FontScale = font.Value;
                    font.OnChanged += value =>
                    {
                        UiTheme.FontScale = value;
                        UiTheme.Clamp();
                        Log.Info("ui text size -> " + UiTheme.FontScale.ToString("0.00"));
                    };
                }

                ConfigEntry<int> chunk = config.Define(
                    "ui_text_chunk", UiTheme.TextChunk, "Interface",
                    () => "Paragraph length",
                    120, 800,
                    () => "Long text is split into labels of this many characters. Lower it if paragraphs still overlap.",
                    false);
                if (chunk != null)
                {
                    UiTheme.TextChunk = chunk.Value;
                    chunk.OnChanged += value =>
                    {
                        UiTheme.TextChunk = value;
                        UiTheme.Clamp();
                    };
                }

                UiTheme.Clamp();

                // ---- language ---------------------------------------------------
                // The game selects a locale by its own code: a Chinese install often
                // reports "zh", while translations are usually authored as "zh-Hans".
                // Ship both, and let the player force one here.
                ConfigEntry<string> language = config.Define(
                    "language", "auto", "Interface",
                    () => "Language",
                    new[] { "auto", "en", "zh", "zh-Hans" },
                    () => "auto follows the game language. Set zh explicitly if dialogue stays English.",
                    false);
                if (language != null)
                {
                    Language = language.Value;
                    language.OnChanged += value =>
                    {
                        Language = value;
                        Log.Info("language -> " + value);
                        Loc.ApplyLanguage(value);
                    };
                }

                Loc.ApplyLanguage(Language);
            }
            catch (Exception ex)
            {
                Log.Warn("mod config unavailable: " + ex.Message);
                // No config surface: still follow the game locale.
                Loc.ApplyLanguage("auto");
            }
        }
    }
}