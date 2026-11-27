using System;
using UnityEngine;

namespace Nikke
{
    /// <summary>
    /// Renders a JSON-defined PanelDef (Content/panels/*.json).
    ///
    /// This is the "no C# required" UI path: price boards, dossiers, status
    /// readouts. A row is one of:
    ///   header / label / warning    static or {token} text
    ///   separator
    ///   button                      runs an effect string on click
    ///   bar                         Value (0..1) or a Condition evaluated as a ratio
    ///   item                        shows an item's name, value and description
    ///
    /// Every row may carry an If condition. Panels rebuild in place after a
    /// button runs, so a panel can act as a tiny shop or a switchboard.
    /// </summary>
    internal static class PanelWindow
    {
        public static void Open(string panelId)
        {
            PanelDef panel = ContentDb.Panel(panelId);
            if (panel == null)
            {
                Log.Warn("panel: unknown panel '" + panelId + "'");
                return;
            }

            if (!Conditions.Ok(panel.If))
            {
                Log.Debug("panel " + panelId + " hidden by its If condition");
                return;
            }

            Render(panel);
        }

        private static void Render(PanelDef panel)
        {
            if (!UiKit.Available) return;

            string title = Loc.Or("panel." + panel.Id + ".title", panel.Title ?? panel.Id);
            string subtitle = Loc.Or("panel." + panel.Id + ".subtitle", panel.Subtitle);

            CustomUIBuilder builder = UiKit.Open(Ids.WindowToast + "_panel_" + panel.Id, title,
                panel.Width <= 0f ? 620f : panel.Width,
                panel.Height <= 0f ? 520f : panel.Height);
            if (builder == null) return;

            builder.AddHeader(title, "panel_header");
            if (!string.IsNullOrEmpty(subtitle)) builder.AddLabel(Text.Expand(subtitle), "panel_subtitle");
            builder.AddSeparator("panel_sep", 6);

            builder.BeginScrollFlexible(Mathf.Max(200f, (panel.Height <= 0f ? 520f : panel.Height) - 140f));

            int index = 0;
            foreach (PanelRowDef row in panel.Rows)
            {
                if (row == null || !Conditions.Ok(row.If)) continue;
                string id = "panel_row_" + index;

                switch ((row.Kind ?? "label").ToLowerInvariant())
                {
                    case "header":
                        builder.AddHeader(Expand(row.Text), id);
                        break;

                    case "warning":
                        builder.AddWarning(Expand(row.Text), id);
                        break;

                    case "separator":
                        builder.AddSeparator(id, 6);
                        break;

                    case "button":
                    {
                        string effect = row.Effect;
                        builder.AddButton(Expand(row.Text), () =>
                        {
                            Effects.RunOne(effect);
                            Render(panel);
                        }, id);
                        break;
                    }

                    case "bar":
                    {
                        float value = row.Value;
                        if (value < 0f && !string.IsNullOrEmpty(row.Condition))
                            value = Conditions.Ok(row.Condition) ? 1f : 0f;

                        builder.AddLabel(Expand(row.Text), id + "_label");
                        builder.AddProgressBar(Mathf.Clamp01(value), id + "_bar");
                        break;
                    }

                    case "item":
                    {
                        ItemDef item = ContentDb.Item(row.Item);
                        if (item == null) break;
                        builder.AddLabel(Loc.ItemName(item.Id, item.Name) + "   " + item.Value, id + "_name");
                        builder.Paragraph(Text.Expand(Loc.ItemDesc(item.Id, item.Desc)), id + "_desc");
                        builder.AddSeparator(id + "_sep", 4);
                        break;
                    }

                    default:
                        builder.AddLabel(Expand(row.Text), id);
                        break;
                }

                index++;
            }

            builder.End();
            builder.AddSeparator("panel_sep2", 6);
            builder.AddCloseButton(() => UiKit.Close(Ids.WindowToast + "_panel_" + panel.Id), "panel_close");
            builder.ShowScaled();
        }

        private static string Expand(string text) => Text.Expand(text ?? "");
    }
}