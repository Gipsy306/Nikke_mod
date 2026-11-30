using System;
using System.Collections.Generic;
using UnityEngine;

namespace Nikke
{
    /// <summary>
    /// The mod's own research window (Content/tech/*.json).
    ///
    /// Layout follows the vanilla 王尔德 network closely enough to feel native:
    /// categories on the right as a grid of icon cards with price tags, the
    /// selected node's title / description / requirements on the left, and the
    /// two currencies (credits + our own favor) at the bottom left.
    ///
    /// It is a separate window on purpose: the vanilla one is hard-wired to
    /// 王尔德's favor and its own tabs, which would leak the wrong setting into
    /// our chapter.
    /// </summary>
    internal static class TechWindow
    {
        private const float WindowWidth = 1180f;
        private const float WindowHeight = 740f;
        private const float InfoWidth = 400f;
        private const float ScrollHeight = 490f;

        private static string _selected;
        private static string _message;

        public static void Open(string treeId)
        {
            TechDef tree = ContentDb.TechTree(string.IsNullOrEmpty(treeId) ? "nk_tech_tree" : treeId);
            if (tree == null)
            {
                Log.Warn("tech window: unknown tree '" + treeId + "'");
                Toast.Show(Loc.Ui("tech.no_tree", "还没有可用的科技树。"));
                return;
            }

            _message = null;

            if (Nodes(tree).Count == 0)
            {
                Log.Warn("tech " + tree.Id + ": no nodes");
                return;
            }

            if (string.IsNullOrEmpty(_selected) || TechSystem.Node(tree, _selected) == null)
                _selected = Nodes(tree)[0].Id;

            Render(tree);
        }

        // ------------------------------------------------------------------
        // layout
        // ------------------------------------------------------------------

        private static void Render(TechDef tree)
        {
            if (!UiKit.Available) return;

            string title = Loc.Or("tech." + tree.Id + ".title", tree.Title ?? tree.Id);
            CustomUIBuilder builder = UiKit.Open(Ids.WindowTech, title, WindowWidth, WindowHeight);
            if (builder == null) return;

            builder.AddHeader(title, "tech_header");

            string subtitle = Loc.Or("tech." + tree.Id + ".subtitle", tree.Subtitle);
            if (!string.IsNullOrEmpty(subtitle))
                builder.AddLabel(Text.Expand(subtitle), "tech_subtitle");

            builder.BeginRow(12f, TextAnchor.UpperLeft);
            BuildInfo(builder, tree);
            BuildNodes(builder, tree);
            builder.End();

            builder.AddSeparator("tech_footer_sep", 6);
            builder.AddCloseButton(() => UiKit.Close(Ids.WindowTech), "tech_close");
            builder.ShowScaled();
        }

        private static void BuildInfo(CustomUIBuilder builder, TechDef tree)
        {
            TechNodeDef node = Selected(tree);

            builder.BeginPanel(InfoWidth, 520f, TextAnchor.UpperLeft, 10f, 8f, "tech_info");

            if (node == null)
            {
                builder.AddLabel(Loc.Ui("tech.pick", "在右边选择一个节点。"), "tech_info_empty");
                builder.End();
                return;
            }

            builder.AddHeader(TechSystem.Title(node), "tech_info_title");

            string subtitle = Loc.Or("tech." + node.Id + ".subtitle", node.Subtitle);
            if (!string.IsNullOrEmpty(subtitle))
                builder.AddLabel(Text.Expand(subtitle), "tech_info_subtitle");

            Body(builder, TechSystem.Description(node), "tech_info_desc");
            builder.AddSeparator("tech_info_sep", 4);

            string category = Loc.Or("tech.category." + node.Category, node.Category);
            builder.AddLabel(Loc.Ui("tech.category", "分类") + ": " + category, "tech_info_cat");
            builder.AddLabel(Loc.Ui("tech.price", "价格") + ": " + Math.Max(0, node.Cost), "tech_info_price");

            TechNodeDef missing = TechSystem.FirstMissing(tree, node);
            builder.AddLabel(
                missing == null
                    ? Loc.Ui("tech.requirements.none", "需求: 无")
                    : string.Format(Loc.Ui("tech.requirements", "需求: {0}"), TechSystem.Title(missing)),
                "tech_info_req");

            bool unlocked = TechSystem.Unlocked(node);
            bool canBuy = TechSystem.CanBuy(tree, node, out string reason);

            string label = unlocked
                ? Loc.Ui("tech.state.unlocked", "已解锁")
                : canBuy
                    ? Loc.Ui("tech.buy", "解锁") + "   " + Math.Max(0, node.Cost)
                    : reason;

            builder.AddButton(label, () => Buy(tree, node), "tech_info_buy");
            if (builder.Last != null) builder.Last.SetInteractable(!unlocked && canBuy);

            if (!string.IsNullOrEmpty(_message))
                builder.AddWarning(_message, "tech_info_message");

            builder.AddFlexibleSpace();
            builder.AddSeparator("tech_info_sep2", 4);
            builder.AddLabel(Loc.Ui("tech.credits", "可用信用点") + ": " + Game.Cash(), "tech_info_cash");
            builder.AddLabel(Loc.Ui("tech.favor", "外缘区恩惠") + ": " + TechSystem.Favor(), "tech_info_favor");

            builder.End();
        }

        private static void BuildNodes(CustomUIBuilder builder, TechDef tree)
        {
            // The panel gives the scroll a definite width/height inside the row;
            // the scroll itself only sets a min height.
            builder.BeginPanel(0f, 520f, TextAnchor.UpperLeft, 6f, 6f, "tech_grid");
            builder.BeginScrollFlexible(ScrollHeight);

            foreach (string category in Categories(tree))
            {
                string header = Loc.Or("tech.category." + category, category);
                builder.AddHeader(header, "tech_cat_" + Sanitize(category));

                // One plate per category, with its nodes as a row of framed icon
                // slots - the shape of the vanilla network cards.
                builder.BeginPanel(0f, 240f, TextAnchor.UpperLeft, 12f, 8f, "tech_cat_panel_" + Sanitize(category));

                builder.BeginRow(18f, TextAnchor.UpperLeft);
                foreach (TechNodeDef node in InCategory(tree, category))
                    BuildSlot(builder, tree, node);
                builder.End();

                builder.End();
            }

            builder.End();   // scroll
            builder.End();   // panel
        }

        private static void BuildSlot(CustomUIBuilder builder, TechDef tree, TechNodeDef node)
        {
            bool selected = string.Equals(_selected, node.Id, StringComparison.OrdinalIgnoreCase);

            builder.BeginColumn(6f, TextAnchor.UpperCenter);

            // Same icon for every node in a branch; the frame itself carries the
            // selection state (yellow border), exactly like the vanilla slots.
            Sprite sprite = Sprite(selected ? node.Icon + "_sel" : node.Icon);
            if (sprite == null && selected) sprite = Sprite(node.Icon);

            if (sprite != null)
            {
                builder.AddIconButton(sprite, 150f, () => Select(tree, node.Id), null,
                    "tech_icon_" + Sanitize(node.Id));
                builder.WithTooltip(TechSystem.Title(node));
            }
            else
            {
                builder.AddButton(TechSystem.Title(node), () => Select(tree, node.Id),
                    "tech_icon_missing_" + Sanitize(node.Id));
            }

            builder.AddLabel(PriceLabel(tree, node), "tech_price_" + Sanitize(node.Id));
            if (builder.Last != null) builder.Last.SetTextColor(PriceColor(tree, node));

            builder.End();
        }

        // ------------------------------------------------------------------
        // actions
        // ------------------------------------------------------------------

        private static void Select(TechDef tree, string nodeId)
        {
            _selected = nodeId;
            _message = null;
            Render(tree);
        }

        private static void Buy(TechDef tree, TechNodeDef node)
        {
            bool bought = TechSystem.Buy(tree, node, out string message);
            _message = message;
            if (bought)
            {
                Toast.Show(TechSystem.Title(node) + "  " + Loc.Ui("tech.state.unlocked", "已解锁"));
                Log.Info("tech window: unlocked " + node.Id);
            }
            Render(tree);
        }

        // ------------------------------------------------------------------
        // helpers
        // ------------------------------------------------------------------

        private static List<TechNodeDef> Nodes(TechDef tree)
        {
            var result = new List<TechNodeDef>();
            if (tree == null) return result;
            foreach (TechNodeDef node in tree.Nodes)
                if (node != null && !string.IsNullOrEmpty(node.Id)) result.Add(node);
            return result;
        }

        private static List<string> Categories(TechDef tree)
        {
            var categories = new List<string>();
            foreach (TechNodeDef node in Nodes(tree))
            {
                string category = string.IsNullOrEmpty(node.Category) ? "默认" : node.Category;
                if (!categories.Contains(category)) categories.Add(category);
            }
            return categories;
        }

        private static List<TechNodeDef> InCategory(TechDef tree, string category)
        {
            var result = new List<TechNodeDef>();
            foreach (TechNodeDef node in Nodes(tree))
            {
                string own = string.IsNullOrEmpty(node.Category) ? "默认" : node.Category;
                if (string.Equals(own, category, StringComparison.OrdinalIgnoreCase)) result.Add(node);
            }
            result.Sort((a, b) => a.Order != b.Order ? a.Order.CompareTo(b.Order) : 0);
            return result;
        }

        private static TechNodeDef Selected(TechDef tree)
        {
            return TechSystem.Node(tree, _selected) ?? (Nodes(tree).Count > 0 ? Nodes(tree)[0] : null);
        }

        private static string PriceLabel(TechDef tree, TechNodeDef node)
        {
            if (TechSystem.Unlocked(node)) return Loc.Ui("tech.state.unlocked", "已解锁");
            TechNodeDef missing = TechSystem.FirstMissing(tree, node);
            if (missing != null) return Loc.Ui("tech.state.locked", "未解锁");
            return Loc.Ui("tech.price.short", "") + Math.Max(0, node.Cost);
        }

        private static Color PriceColor(TechDef tree, TechNodeDef node)
        {
            if (TechSystem.Unlocked(node)) return new Color(0.55f, 0.85f, 0.55f);
            TechNodeDef missing = TechSystem.FirstMissing(tree, node);
            if (missing != null) return new Color(0.72f, 0.46f, 0.46f);
            bool affordable = TechSystem.Favor() + Game.Cash() >= Math.Max(0, node.Cost);
            return affordable ? new Color(0.93f, 0.78f, 0.42f) : new Color(0.80f, 0.45f, 0.45f);
        }

        /// <summary>
        /// Body text for the narrow left pane. UiKit.Paragraph is tuned for
        /// full-width windows; here the same split is done at ~36 characters so
        /// each fixed-height row stays one comfortable line or two.
        /// </summary>
        private static void Body(CustomUIBuilder builder, string text, string id)
        {
            if (string.IsNullOrEmpty(text)) return;

            const int limit = 36;
            int start = 0;
            int index = 0;

            while (start < text.Length)
            {
                int take = Math.Min(limit, text.Length - start);
                if (start + take < text.Length)
                {
                    int cut = text.LastIndexOfAny(
                        new[] { '。', '！', '？', '；', '，', '.', '!', '?', ';', ',' },
                        start + take - 1, take);
                    if (cut > start + 8) take = cut - start + 1;
                }

                string part = text.Substring(start, take).Trim();
                if (part.Length > 0) builder.AddLabel(part, id + "_" + index++);
                start += take;
            }
        }

        private static Sprite Sprite(string key)
        {
            if (string.IsNullOrEmpty(key)) return null;
            try
            {
                if (CustomUIManager.Instance == null) return null;
                return CustomUIManager.Instance.GetModSprite(Ids.ModId, key, false);
            }
            catch (Exception ex)
            {
                Log.Warn("tech sprite " + key + ": " + ex.Message);
                return null;
            }
        }

        private static string Sanitize(string id)
        {
            if (string.IsNullOrEmpty(id)) return "none";
            var chars = new char[id.Length];
            for (int i = 0; i < id.Length; i++)
                chars[i] = char.IsLetterOrDigit(id[i]) ? id[i] : '_';
            return new string(chars);
        }
    }
}