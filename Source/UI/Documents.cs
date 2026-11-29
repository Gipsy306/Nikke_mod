using System;

namespace Nikke
{
    /// <summary>
    /// Readable documents (Content/docs/*.json): notes, ledgers, contracts.
    /// A document is a lootable item's payload and a story device at the same
    /// time, which makes it the cheapest way to add lore to a big mod.
    ///
    /// Localization overrides: doc.&lt;id&gt;.title / .subtitle / .body / .footer
    /// </summary>
    internal static class Documents
    {
        public static void Open(string id)
        {
            DocDef doc = ContentDb.Doc(id);
            if (doc == null)
            {
                Log.Warn("doc: unknown document '" + id + "'");
                return;
            }

            string title = Loc.Or("doc." + id + ".title", doc.Title ?? id);
            string subtitle = Loc.Or("doc." + id + ".subtitle", doc.Subtitle);
            string body = Loc.Or("doc." + id + ".body", doc.Body);
            string footer = Loc.Or("doc." + id + ".footer", doc.Footer);

            CustomUIBuilder builder = UiKit.Open(Ids.WindowDocument, title, 700f, 620f);
            if (builder == null)
            {
                Log.Warn("document '" + id + "': no CustomUIManager, window not created");
                return;
            }

            Log.Debug("document opened: " + id);

            builder.AddHeader(title, "doc_title");
            if (!string.IsNullOrEmpty(subtitle))
                builder.AddLabel(subtitle, "doc_subtitle");
            builder.AddSeparator("doc_sep", 6);

            builder.BeginScrollFlexible(UiTheme.H(360f));
            builder.Paragraph(Text.Expand(body), "doc_body");
            builder.End();

            if (!string.IsNullOrEmpty(footer))
            {
                builder.AddSeparator("doc_sep2", 4);
                builder.AddLabel(footer, "doc_footer");
            }

            // The frame's X (top right) is the only way out; no bottom-left button.
            // Escape closes the document too.
            builder.SetCloseOnEscape(true);
            builder.ShowScaled();
        }

        public static void Close() => UiKit.Close(Ids.WindowDocument);
    }
}