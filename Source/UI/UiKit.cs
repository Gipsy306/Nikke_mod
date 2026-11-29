using System;
using UnityEngine;

namespace Nikke
{
    /// <summary>
    /// Small helpers around CustomUIBuilder.
    ///
    /// Every helper is defensive: a null CustomUIManager (main menu, loading,
    /// cutscene) must never throw, because windows can be opened from effects
    /// that run at any point in the game's lifecycle.
    /// </summary>
    internal static class UiKit
    {
        public static string LayerFront => CustomUIManager.LAYER_FRONT;

        public static bool Available
        {
            get
            {
                try { return CustomUIManager.Instance != null; }
                catch { return false; }
            }
        }

        public static CustomUIBuilder Open(string id, string title, float width, float height)
        {
            if (!Available) return null;
            try
            {
                UiTheme.Clamp();
                Close(id);
                CustomUIBuilder builder = CustomUIManager.Window(id, title, LayerFront);
                if (builder == null) return null;
                builder.SetSize(UiTheme.W(width), UiTheme.H(height));
                builder.Center();
                return builder;
            }
            catch (Exception ex)
            {
                Log.Error("open window " + id + ": " + ex.Message);
                return null;
            }
        }

        public static void Close(string id)
        {
            if (!Available || string.IsNullOrEmpty(id)) return;
            try { CustomUIManager.Instance.CloseWindow(id); }
            catch (Exception ex) { Log.Warn("close window " + id + ": " + ex.Message); }
        }

        public static bool IsOpen(string id)
        {
            if (!Available || string.IsNullOrEmpty(id)) return false;
            try { return CustomUIManager.Instance.IsOpen(id); }
            catch { return false; }
        }

        /// <summary>
        /// Removes the window's own X (and Escape) so the only way out is a button the
        /// content provides. The after-hours location panel needs this: closing it
        /// leaves the player standing at the location with no way back to the store.
        /// </summary>
        public static void HideCloseButton(CustomUIBuilder builder, string id = null)
        {
            if (builder == null) return;

            try
            {
                builder.SetCloseOnEscape(false);

                if (builder.Handle == null) return;
                UnityEngine.RectTransform root = builder.Handle.Rect;
                if (root == null) return;

                CustomUIWindowFrame frame = root.GetComponent<CustomUIWindowFrame>();
                if (frame == null) frame = root.GetComponentInChildren<CustomUIWindowFrame>(true);
                if (frame == null || frame.closeButton == null) return;

                frame.closeButton.gameObject.SetActive(false);
                Log.Debug("window close button hidden" + (string.IsNullOrEmpty(id) ? "" : ": " + id));
            }
            catch (Exception ex)
            {
                Log.Warn("hide close button: " + ex.Message);
            }
        }

        /// <summary>Clear and rebuild a window in place (after a purchase, a dialogue step, ...).</summary>
        public static void Rebuild(CustomUIBuilder builder, Action<CustomUIBuilder> build)
        {
            if (builder == null || builder.Handle == null || build == null) return;
            try
            {
                RectTransform root = builder.Handle.ContentRoot;
                if (root == null) return;

                CustomUIBuilder.ClearContainer(root);
                var next = new CustomUIBuilder(CustomUIManager.Instance, builder.Handle, root);
                build(next);
                CustomUIBuilder.RebuildLayout(root);
            }
            catch (Exception ex)
            {
                Log.Error("rebuild window: " + ex.Message);
            }
        }

        /// <summary>
        /// Applies the font-size multiplier to every TMP text in the window.
        ///
        /// The builder API has no font-size parameter, so this walks the instantiated
        /// hierarchy once, after the content is built. Call it exactly once per build
        /// (ShowScaled does, and LocationSystem does for the game-owned panel).
        /// </summary>
        public static void ApplyFontScale(CustomUIBuilder builder)
        {
            if (builder == null || builder.Handle == null) return;

            float scale = Mathf.Clamp(UiTheme.FontScale, 0.8f, 2.2f);
            if (Mathf.Approximately(scale, 1f)) return;

            try
            {
                RectTransform root = builder.Handle.ContentRoot;
                if (root == null) return;

                foreach (TMPro.TextMeshProUGUI text in root.GetComponentsInChildren<TMPro.TextMeshProUGUI>(true))
                {
                    if (text == null) continue;

                    if (text.enableAutoSizing)
                    {
                        text.fontSizeMin *= scale;
                        text.fontSizeMax *= scale;
                    }
                    else
                    {
                        text.fontSize *= scale;
                    }
                }
            }
            catch (Exception ex)
            {
                Log.Warn("font scale: " + ex.Message);
            }
        }

        /// <summary>Apply the font scale, then show. Use instead of builder.Show().</summary>
        public static CustomUIWindow ShowScaled(this CustomUIBuilder builder)
        {
            if (builder == null) return null;
            ApplyFontScale(builder);
            return builder.Show();   // the builder's own method, not this extension
        }

        // ---- content helpers --------------------------------------------------

        public static CustomUIBuilder Separator(this CustomUIBuilder builder, string id)
        {
            builder.AddSeparator(id, 6);
            return builder;
        }

        /// <summary>Header + body + separator, the shape of every content block.</summary>
        public static CustomUIBuilder Block(this CustomUIBuilder builder, string header, string body, string id)
        {
            if (!string.IsNullOrEmpty(header)) builder.AddHeader(header, id + "_h");
            if (!string.IsNullOrEmpty(body)) Paragraph(builder, body, id + "_b");
            builder.AddSeparator(id + "_sep", 4);
            return builder;
        }

        /// <summary>
        /// Splits a long paragraph into several labels.
        ///
        /// The game's rows have fixed heights, so a single very long label can
        /// overflow into the next element and read as overlapping text. Chunking at
        /// sentence boundaries keeps each label small enough to wrap cleanly.
        /// Punctuation is kept, and the chunk size is tunable from mod options.
        /// </summary>
        public static CustomUIBuilder Paragraph(this CustomUIBuilder builder, string text, string id)
        {
            if (builder == null || string.IsNullOrEmpty(text)) return builder;

            int limit = Mathf.Clamp(UiTheme.TextChunk, 120, 800);
            if (text.Length <= limit)
            {
                builder.AddLabel(text, id);
                return builder;
            }

            string rest = text;
            int index = 0;
            while (rest.Length > 0)
            {
                int take = Mathf.Min(limit, rest.Length);

                if (take < rest.Length)
                {
                    // Prefer a sentence end, then a clause separator, then a space.
                    int cut = rest.LastIndexOfAny(new[] { '。', '！', '？', '.', '!', '?' }, take - 1, take);
                    if (cut <= limit / 5)
                        cut = rest.LastIndexOfAny(new[] { '；', '，', ';', ',' }, take - 1, take);
                    if (cut <= limit / 5)
                        cut = rest.LastIndexOf(' ', take - 1, take);

                    take = cut > limit / 5 ? cut + 1 : take;
                }

                string part = rest.Substring(0, take).Trim();
                if (part.Length > 0) builder.AddLabel(part, id + "_" + index++);
                rest = rest.Substring(take).TrimStart();
            }

            return builder;
        }

        /// <summary>A labelled 0..1 bar with the numeric value appended.</summary>
        public static CustomUIBuilder Meter(this CustomUIBuilder builder, string label, float value, string id)
        {
            float clamped = Mathf.Clamp01(value);
            builder.AddLabel(label + "   " + Mathf.RoundToInt(clamped * 100f) + "%", id + "_label");
            builder.AddProgressBar(clamped, id + "_bar");
            return builder;
        }

        public static Color Color(string hex, Color fallback)
        {
            if (string.IsNullOrEmpty(hex)) return fallback;
            try
            {
                string value = hex.Trim();
                if (!value.StartsWith("#")) value = "#" + value;
                return ColorUtility.TryParseHtmlString(value, out Color parsed) ? parsed : fallback;
            }
            catch
            {
                return fallback;
            }
        }
    }
}