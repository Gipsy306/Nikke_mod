using UnityEngine;

namespace Nikke
{
    /// <summary>
    /// One place for every UI size. Tune it here (or from the in-game mod options)
    /// instead of hunting magic numbers across the windows.
    ///
    /// Why scaling exists: the game's CustomUIBuilder lays elements out with fixed
    /// row heights, so long localized text (especially Chinese) can wrap into the
    /// next row and look "overlapped". Two knobs fix that:
    ///
    ///   Scale      - grows every window, which gives wrapped text more width.
    ///   TextChunk  - splits a long paragraph into several labels, so one huge
    ///                string cannot overflow a single fixed-height row.
    ///
    /// Both are exposed as mod options ("Interface" section) and can be changed
    /// without restarting; reopen the window to see the effect.
    /// </summary>
    internal static class UiTheme
    {
        /// <summary>Multiplier applied to every window width/height.</summary>
        public static float Scale = 1.2f;

        /// <summary>
        /// Multiplier applied to every TMP font size inside a window.
        ///
        /// Window scale alone does not make text bigger - it only gives it more room.
        /// Text legibility is controlled here, applied once per build by
        /// UiKit.ApplyFontScale.
        /// </summary>
        public static float FontScale = 1.25f;

        /// <summary>Maximum characters per generated paragraph label.</summary>
        public static int TextChunk = 320;

        /// <summary>Extra vertical gap inserted between content blocks.</summary>
        public static float BlockGap = 6f;

        public static float W(float width) => Mathf.Max(320f, width * Scale);

        public static float H(float height) => Mathf.Max(240f, height * Scale);

        /// <summary>Gap used by UiKit.Block and paragraph spacing.</summary>
        public static float Gap => BlockGap * Scale;

        public static void Clamp()
        {
            Scale = Mathf.Clamp(Scale, 0.8f, 1.8f);
            FontScale = Mathf.Clamp(FontScale, 0.8f, 2.2f);
            TextChunk = Mathf.Clamp(TextChunk, 120, 800);
            BlockGap = Mathf.Clamp(BlockGap, 0f, 24f);
        }
    }
}