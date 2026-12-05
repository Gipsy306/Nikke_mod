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
        private const float PanelHeight = 600f;
        private const float ScrollHeight = 520f;

        // The vanilla network cards are big squares with a small price plate
        // clipped onto the bottom edge. The slot is 75 wide; the 42x16 plate is
        // centred under it.
        private const float IconSize = 75f;
        private const float SlotWidth = IconSize;
        private const float PricePlateWidth = 42f;
        private const float PricePlateHeight = 16f;
        private const float SlotOverlap = 4f;
        private const float DividerWidth = 3f;
        private const float DividerHeight = PanelHeight;
        private const float TabWidth = 190f;
        private const float TabHeight = 40f;
        private const float SlotSpacing = 18f;
        private const float CategoryGap = 14f;
        private const float RightWidth = 730f;
        private const int PanelColumns = 3;

        // Vanilla-ish palette: dark purple window, slightly lighter panels,
        // teal selected tab, gold headers, cream/red price plates.
        private static readonly Color InfoTint = new Color(0.18f, 0.17f, 0.24f, 0.96f);
        private static readonly Color GridTint = new Color(0.14f, 0.13f, 0.19f, 0.96f);
        private static readonly Color WalletTint = new Color(0.09f, 0.09f, 0.14f, 0.98f);
        private static readonly Color TabTint = new Color(0.16f, 0.32f, 0.36f, 0.98f);
        private static readonly Color TabIdleTint = new Color(0.12f, 0.12f, 0.18f, 0.98f);
        private static readonly Color DividerTint = new Color(0.55f, 0.53f, 0.60f, 0.95f);
        private static readonly Color HeaderColor = new Color(0.93f, 0.80f, 0.45f);
        private static readonly Color TitleColor = new Color(0.95f, 0.94f, 0.96f);
        private static readonly Color SubtitleColor = new Color(0.68f, 0.70f, 0.78f);
        private static readonly Color BodyColor = new Color(0.86f, 0.87f, 0.91f);
        private static readonly Color MetaColor = new Color(0.70f, 0.72f, 0.80f);
        private static readonly Color MoneyColor = new Color(0.95f, 0.84f, 0.55f);
        private static readonly Color TabTextColor = new Color(0.92f, 0.95f, 0.97f);
        private static readonly Color TabIdleTextColor = new Color(0.62f, 0.64f, 0.72f);
        private static readonly Color EmptyTint = new Color(0.16f, 0.15f, 0.21f, 0.92f);
        private static readonly Color PlateCream = new Color(0.87f, 0.83f, 0.72f, 0.98f);
        private static readonly Color PlateRed = new Color(0.66f, 0.20f, 0.20f, 0.98f);
        private static readonly Color PlateTextDark = new Color(0.16f, 0.14f, 0.11f);
        private static readonly Color PlateTextLight = new Color(1f, 0.94f, 0.90f);

        private static readonly Color[] CategoryTints =
        {
            new Color(0.19f, 0.18f, 0.25f, 0.96f),
            new Color(0.17f, 0.17f, 0.24f, 0.96f),
            new Color(0.20f, 0.17f, 0.24f, 0.96f),
            new Color(0.18f, 0.17f, 0.23f, 0.96f),
            new Color(0.19f, 0.19f, 0.25f, 0.96f),
        };

        private static string _selected;
        private static string _selectedTab;
        private static string _message;

        private static readonly HashSet<string> _warnedSectionNodes = new HashSet<string>();
        private static readonly HashSet<string> _warnedUnreferenced = new HashSet<string>();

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

            List<TechTabDef> tabs = Tabs(tree);
            TechTabDef tab = ActiveTab(tabs);
            if (tab != null) _selectedTab = tab.Id;

            builder.BeginRow(12f, TextAnchor.UpperLeft);
            BuildInfo(builder, tree);
            BuildDivider(builder);
            BuildNodes(builder, tree, tabs, tab);
            builder.End();

            // The window frame already has a top-right X; the old bottom-left
            // close button is intentionally gone.
            builder.ShowScaled();
        }

        private static void BuildDivider(CustomUIBuilder builder)
        {
            // A plain white sprite keeps the line crisp; the rounded panel
            // prefab would clip a 3 px wide strip at its corners.
            Sprite white = Sprite("nk_ui_white");
            if (white != null)
            {
                builder.AddImage(white, DividerWidth, DividerHeight, "tech_divider");
                if (builder.Last != null) builder.Last.SetImageColor(DividerTint);
                return;
            }

            builder.BeginPanel(DividerWidth, DividerHeight, TextAnchor.UpperCenter, 0f, 0f, "tech_divider");
            Tint(builder, DividerTint);
            builder.End();
        }

        private static void BuildInfo(CustomUIBuilder builder, TechDef tree)
        {
            TechNodeDef node = Selected(tree);

            builder.BeginPanel(InfoWidth, PanelHeight, TextAnchor.UpperLeft, 10f, 8f, "tech_info");
            Tint(builder, InfoTint);

            if (node == null)
            {
                builder.AddLabel(Loc.Ui("tech.pick", "在右边选择一个节点。"), "tech_info_empty");
                TextColor(builder, SubtitleColor);
                builder.End();
                return;
            }

            builder.AddHeader(TechSystem.Title(node), "tech_info_title");
            TextColor(builder, TitleColor);
            ScaleFont(builder, 1.2f);

            // The vanilla detail pane uses the category as the subtitle.
            string category = Loc.Or("tech.category." + node.Category, node.Category);
            builder.AddLabel(category, "tech_info_subtitle");
            TextColor(builder, SubtitleColor);
            Align(builder, TMPro.TextAlignmentOptions.Center);

            Body(builder, TechSystem.Description(node), "tech_info_desc");

            // Only surface a requirement when it actually blocks the node.
            TechNodeDef missing = TechSystem.FirstMissing(tree, node);
            string requirement = null;
            if (missing != null)
            {
                requirement = string.Format(Loc.Ui("tech.requirements", "需求: {0}"),
                    TechSystem.Title(missing));
            }
            else if (!string.IsNullOrEmpty(node.RequireIf) && !Conditions.Ok(node.RequireIf))
            {
                requirement = string.Format(Loc.Ui("tech.requirements", "需求: {0}"),
                    node.RequireText ?? Loc.Ui("tech.blocked", "条件未满足。"));
            }
            if (!string.IsNullOrEmpty(requirement))
            {
                builder.AddLabel(requirement, "tech_info_req");
                TextColor(builder, MetaColor);
            }

            if (!string.IsNullOrEmpty(_message))
                builder.AddWarning(_message, "tech_info_message");

            builder.AddFlexibleSpace();

            // Wallet plate at the bottom, then the wide unlock button - the
            // order used by the vanilla network window.
            builder.BeginPanel(0f, 76f, TextAnchor.UpperLeft, 4f, 8f, "tech_info_wallet");
            Tint(builder, WalletTint);
            builder.AddLabel(Loc.Ui("tech.credits", "可用信用点") + "   " + Game.Cash(), "tech_info_cash");
            TextColor(builder, MoneyColor);
            builder.AddLabel(Loc.Ui("tech.favor", "外缘区恩惠") + "   " + TechSystem.Favor(), "tech_info_favor");
            TextColor(builder, MoneyColor);
            builder.End();

            builder.AddSpace(6f);

            bool unlocked = TechSystem.Unlocked(node);
            bool canBuy = TechSystem.CanBuy(tree, node, out string reason);
            string label = unlocked
                ? Loc.Ui("tech.state.unlocked", "已解锁")
                : canBuy
                    ? Loc.Ui("tech.buy", "解锁") + "   |   " + Math.Max(0, node.Cost)
                    : reason;

            builder.AddButton(label, () => Buy(tree, node), "tech_info_buy");
            TextColor(builder, unlocked
                ? new Color(0.55f, 0.85f, 0.55f)
                : canBuy ? MoneyColor : new Color(0.85f, 0.55f, 0.55f));
            if (builder.Last != null)
            {
                builder.Last.SetPreferredSize(InfoWidth - 24f, 44f);
                builder.Last.SetInteractable(!unlocked && canBuy);
            }

            builder.End();
        }

        private static void BuildNodes(CustomUIBuilder builder, TechDef tree,
            List<TechTabDef> tabs, TechTabDef tab)
        {
            builder.BeginPanel(0f, PanelHeight, TextAnchor.UpperLeft, 6f, 6f, "tech_grid");
            Tint(builder, GridTint);
            BuildTabBar(builder, tree, tabs, tab);
            builder.BeginScrollFlexible(ScrollHeight);
            BuildSections(builder, tree, tab);
            builder.End();   // scroll
            builder.End();   // panel
        }

        private static void BuildTabBar(CustomUIBuilder builder, TechDef tree,
            List<TechTabDef> tabs, TechTabDef active)
        {
            builder.BeginRow(4f, TextAnchor.MiddleLeft);
            foreach (TechTabDef tab in tabs)
            {
                if (tab == null) continue;
                bool selected = active != null &&
                    string.Equals(tab.Id, active.Id, StringComparison.OrdinalIgnoreCase);

                builder.AddButton(TabTitle(tab), () => SelectTab(tree, tab.Id),
                    "tech_tab_" + Sanitize(tab.Id));
                if (builder.Last != null)
                {
                    builder.Last.SetPreferredSize(TabWidth, TabHeight);
                    builder.Last.SetImageColor(selected ? TabTint : TabIdleTint);
                    TextColor(builder, selected ? TabTextColor : TabIdleTextColor);
                }
            }
            builder.End();

            builder.AddSeparator("tech_tab_line", 2);
        }

        private static void BuildSections(CustomUIBuilder builder, TechDef tree, TechTabDef tab)
        {
            if (tab == null || tab.Sections == null || tab.Sections.Count == 0) return;

            bool rowOpen = false;
            float used = 0f;
            int sectionIndex = 0;

            foreach (TechSectionDef section in tab.Sections)
            {
                if (section == null) continue;
                List<TechNodeDef> nodes = SectionNodes(tree, section);
                if (nodes.Count == 0) continue;

                bool featured = IsFeatured(section);
                int columns = SectionColumns(section, featured);

                if (featured)
                {
                    if (rowOpen)
                    {
                        builder.End();
                        rowOpen = false;
                        used = 0f;
                    }
                    BuildSectionPanel(builder, tree, section, sectionIndex, nodes, columns, 0f);
                }
                else
                {
                    float width = CategoryPanelWidth(columns);
                    if (!rowOpen)
                    {
                        builder.BeginRow(CategoryGap, TextAnchor.UpperLeft);
                        rowOpen = true;
                        used = 0f;
                    }
                    else if (used + width > RightWidth)
                    {
                        builder.End();
                        builder.BeginRow(CategoryGap, TextAnchor.UpperLeft);
                        used = 0f;
                    }

                    BuildSectionPanel(builder, tree, section, sectionIndex, nodes, columns, width);
                    used += width + CategoryGap;
                }
                sectionIndex++;
            }

            if (rowOpen) builder.End();
        }

        private static void BuildSectionPanel(CustomUIBuilder builder, TechDef tree,
            TechSectionDef section, int index, List<TechNodeDef> nodes, int columns, float width)
        {
            int rows = Math.Max(1, (nodes.Count + columns - 1) / columns);
            float height = 34f + rows * (IconSize + PricePlateHeight - SlotOverlap + 10f) + 16f;

            string sectionId = SectionId(section, index);
            string elementId = "tech_section_" + Sanitize(sectionId);

            builder.BeginPanel(width, height, TextAnchor.UpperCenter, 6f, 8f, elementId);
            Tint(builder, SectionTint(section, index));

            builder.AddHeader(SectionTitle(section, index), elementId + "_title");
            TextColor(builder, HeaderColor);
            Align(builder, TMPro.TextAlignmentOptions.Center);

            for (int row = 0; row < rows; row++)
            {
                builder.BeginRow(SlotSpacing, TextAnchor.UpperLeft);
                for (int col = 0; col < columns; col++)
                {
                    int nodeIndex = row * columns + col;
                    if (nodeIndex < nodes.Count) BuildSlot(builder, tree, nodes[nodeIndex]);
                    else BuildEmptySlot(builder, sectionId, nodeIndex);
                }
                builder.End();
            }

            builder.End();
        }

        private static float CategoryPanelWidth(int columns)
        {
            return columns * (SlotWidth + SlotSpacing) + 24f;
        }

        private static void BuildEmptySlot(CustomUIBuilder builder, string category, int index)
        {
            builder.BeginPanel(SlotWidth, IconSize + PricePlateHeight - SlotOverlap,
                TextAnchor.MiddleCenter, 0f, 0f,
                "tech_empty_" + Sanitize(category) + "_" + index);
            Tint(builder, EmptyTint);
            builder.End();
        }

        private static void BuildSlot(CustomUIBuilder builder, TechDef tree, TechNodeDef node)
        {
            bool selected = string.Equals(_selected, node.Id, StringComparison.OrdinalIgnoreCase);

            builder.BeginColumn(-SlotOverlap, TextAnchor.UpperCenter);

            // Same icon for every node in a branch; the frame itself carries the
            // selection state (yellow border), exactly like the vanilla slots.
            Sprite sprite = Sprite(selected ? node.Icon + "_sel" : node.Icon);
            if (sprite == null && selected) sprite = Sprite(node.Icon);

            if (sprite != null)
            {
                builder.AddIconButton(sprite, IconSize, () => Select(tree, node.Id), null,
                    "tech_icon_" + Sanitize(node.Id));
                builder.WithTooltip(TechSystem.Title(node));
            }
            else
            {
                builder.AddButton(TechSystem.Title(node), () => Select(tree, node.Id),
                    "tech_icon_missing_" + Sanitize(node.Id));
            }

            // The vanilla price tag is a small plate clipped under the card; it
            // changes from cream (affordable/unlocked) to red (blocked).
            builder.BeginPanel(PricePlateWidth, PricePlateHeight, TextAnchor.MiddleCenter, 0f, 1f,
                "tech_price_" + Sanitize(node.Id));
            Tint(builder, PricePlateColor(tree, node));
            builder.AddLabel(PriceLabel(tree, node), "tech_price_label_" + Sanitize(node.Id));
            TextColor(builder, PricePlateTextColor(tree, node));
            ScaleFont(builder, 0.45f);
            Align(builder, TMPro.TextAlignmentOptions.Center);
            builder.End();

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

        private static void SelectTab(TechDef tree, string tabId)
        {
            _selectedTab = tabId;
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

        // ------------------------------------------------------------------
        // JSON layout: tabs -> sections -> nodes
        // ------------------------------------------------------------------

        private static List<TechTabDef> Tabs(TechDef tree)
        {
            var tabs = new List<TechTabDef>();

            if (tree != null && tree.Tabs != null && tree.Tabs.Count > 0)
            {
                foreach (TechTabDef source in tree.Tabs)
                {
                    if (source == null) continue;
                    TechTabDef tab = NormalizeTab(source, tabs.Count);
                    if (tab != null) tabs.Add(tab);
                }
            }

            if (tabs.Count == 0) tabs.Add(LegacyTab(tree));
            AppendUnreferenced(tree, tabs);
            return tabs;
        }

        private static TechTabDef NormalizeTab(TechTabDef source, int index)
        {
            var tab = new TechTabDef
            {
                Id = !string.IsNullOrEmpty(source.Id) ? source.Id : "tab_" + index,
                Title = source.Title,
            };

            if (source.Sections != null)
            {
                foreach (TechSectionDef section in source.Sections)
                    if (section != null) tab.Sections.Add(NormalizeSection(section, tab.Sections.Count));
            }

            // A tab with no sections uses its title as a category filter, so
            // { "title": "电梯" } is a valid shorthand for one featured plate.
            if (tab.Sections.Count == 0)
            {
                tab.Sections.Add(new TechSectionDef
                {
                    Id = tab.Id + "_default",
                    Title = tab.Title,
                    Category = !string.IsNullOrEmpty(tab.Title) ? tab.Title : null,
                    Style = "featured",
                    Columns = 0,
                });
            }

            return tab;
        }

        private static TechSectionDef NormalizeSection(TechSectionDef source, int index)
        {
            return new TechSectionDef
            {
                Id = !string.IsNullOrEmpty(source.Id) ? source.Id : "section_" + index,
                Title = source.Title,
                Style = string.IsNullOrEmpty(source.Style) ? "compact" : source.Style,
                Columns = source.Columns,
                Category = source.Category,
                Tint = source.Tint,
                Nodes = source.Nodes != null ? new List<string>(source.Nodes) : new List<string>(),
            };
        }

        private static TechTabDef LegacyTab(TechDef tree)
        {
            var tab = new TechTabDef { Id = "base", Title = Loc.Ui("tech.tab.base", "基础") };
            int index = 0;
            foreach (string category in Categories(tree))
            {
                tab.Sections.Add(new TechSectionDef
                {
                    Id = "category_" + index,
                    Title = Loc.Or("tech.category." + category, category),
                    Category = category,
                    Style = index == 0 ? "featured" : "compact",
                    Columns = index == 0 ? 0 : PanelColumns,
                });
                index++;
            }
            return tab;
        }

        private static void AppendUnreferenced(TechDef tree, List<TechTabDef> tabs)
        {
            if (tree == null || tabs == null || tabs.Count == 0) return;

            var referenced = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (TechTabDef tab in tabs)
            {
                if (tab == null || tab.Sections == null) continue;
                foreach (TechSectionDef section in tab.Sections)
                {
                    if (section == null) continue;
                    if (section.Nodes != null && section.Nodes.Count > 0)
                    {
                        foreach (string id in section.Nodes)
                            if (!string.IsNullOrEmpty(id)) referenced.Add(id);
                    }
                    else if (!string.IsNullOrEmpty(section.Category))
                    {
                        foreach (TechNodeDef node in InCategory(tree, section.Category))
                            if (node != null) referenced.Add(node.Id);
                    }
                }
            }

            var missing = new List<string>();
            foreach (TechNodeDef node in Nodes(tree))
                if (node != null && !referenced.Contains(node.Id)) missing.Add(node.Id);

            if (missing.Count == 0) return;

            if (tabs[0].Sections == null) tabs[0].Sections = new List<TechSectionDef>();
            tabs[0].Sections.Add(new TechSectionDef
            {
                Id = "unreferenced",
                Title = Loc.Ui("tech.section.other", "其他"),
                Style = "compact",
                Columns = PanelColumns,
                Nodes = missing,
            });

            if (_warnedUnreferenced.Add(tree.Id))
                Log.Warn("tech " + tree.Id + ": " + missing.Count
                    + " node(s) not referenced by any tab section; added to 其他");
        }

        private static TechTabDef ActiveTab(List<TechTabDef> tabs)
        {
            if (tabs == null || tabs.Count == 0) return null;
            foreach (TechTabDef tab in tabs)
                if (tab != null && string.Equals(tab.Id, _selectedTab, StringComparison.OrdinalIgnoreCase))
                    return tab;
            return tabs[0];
        }

        private static string TabTitle(TechTabDef tab)
        {
            if (tab == null) return Loc.Ui("tech.tab.base", "基础");
            if (!string.IsNullOrEmpty(tab.Title)) return tab.Title;
            if (!string.IsNullOrEmpty(tab.Id)) return tab.Id;
            return Loc.Ui("tech.tab.base", "基础");
        }

        private static List<TechNodeDef> SectionNodes(TechDef tree, TechSectionDef section)
        {
            var result = new List<TechNodeDef>();
            if (tree == null || section == null) return result;

            if (section.Nodes != null && section.Nodes.Count > 0)
            {
                var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                foreach (string id in section.Nodes)
                {
                    if (string.IsNullOrEmpty(id) || !seen.Add(id)) continue;
                    TechNodeDef node = TechSystem.Node(tree, id);
                    if (node == null)
                    {
                        WarnUnknownSectionNode(tree, id);
                        continue;
                    }
                    result.Add(node);
                }
                return result;
            }

            if (!string.IsNullOrEmpty(section.Category))
                return InCategory(tree, section.Category);

            return result;
        }

        private static string SectionTitle(TechSectionDef section, int index)
        {
            if (section != null && !string.IsNullOrEmpty(section.Title)) return section.Title;
            if (section != null && !string.IsNullOrEmpty(section.Category))
                return Loc.Or("tech.category." + section.Category, section.Category);
            if (section != null && !string.IsNullOrEmpty(section.Id)) return section.Id;
            return Loc.Ui("tech.section.default", "分类");
        }

        private static string SectionId(TechSectionDef section, int index)
        {
            if (section != null && !string.IsNullOrEmpty(section.Id)) return section.Id;
            return "section_" + index;
        }

        private static Color SectionTint(TechSectionDef section, int index)
        {
            Color fallback = CategoryTint(index);
            if (section == null || string.IsNullOrEmpty(section.Tint)) return fallback;
            return UiKit.Color(section.Tint, fallback);
        }

        private static bool IsFeatured(TechSectionDef section)
        {
            return section != null &&
                string.Equals(section.Style, "featured", StringComparison.OrdinalIgnoreCase);
        }

        private static int SectionColumns(TechSectionDef section, bool featured)
        {
            int columns = section != null ? section.Columns : 0;
            if (columns <= 0) columns = featured ? AutoColumns() : PanelColumns;
            return Mathf.Clamp(columns, 1, 12);
        }

        private static int AutoColumns()
        {
            int fit = (int)((RightWidth - 24f) / (SlotWidth + SlotSpacing));
            return Mathf.Clamp(fit, 1, 12);
        }

        private static void WarnUnknownSectionNode(TechDef tree, string id)
        {
            string key = (tree != null ? tree.Id : "?") + "/" + id;
            if (_warnedSectionNodes.Add(key))
                Log.Warn("tech " + (tree != null ? tree.Id : "?")
                    + ": unknown section node '" + id + "'");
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

        private static Color PricePlateColor(TechDef tree, TechNodeDef node)
        {
            if (TechSystem.Unlocked(node)) return PlateCream;
            TechNodeDef missing = TechSystem.FirstMissing(tree, node);
            if (missing != null) return PlateRed;
            bool affordable = TechSystem.Favor() + Game.Cash() >= Math.Max(0, node.Cost);
            return affordable ? PlateCream : PlateRed;
        }

        private static Color PricePlateTextColor(TechDef tree, TechNodeDef node)
        {
            if (TechSystem.Unlocked(node)) return PlateTextDark;
            TechNodeDef missing = TechSystem.FirstMissing(tree, node);
            if (missing != null) return PlateTextLight;
            bool affordable = TechSystem.Favor() + Game.Cash() >= Math.Max(0, node.Cost);
            return affordable ? PlateTextDark : PlateTextLight;
        }

        private static Color CategoryTint(int index)
        {
            return CategoryTints[Mathf.Abs(index) % CategoryTints.Length];
        }

        /// <summary>
        /// Tints a panel's background. Panels can be built from more than one
        /// Image (fill + border/shadow), so every image present before content is
        /// tinted; if the prefab has none, a plain one is added on the root, so
        /// the region never silently stays transparent.
        /// </summary>
        private static void Tint(CustomUIBuilder builder, Color color)
        {
            if (builder == null || builder.Last == null || builder.Last.Rect == null) return;
            try
            {
                UnityEngine.UI.Image[] images =
                    builder.Last.Rect.GetComponentsInChildren<UnityEngine.UI.Image>(true);
                if (images == null || images.Length == 0)
                {
                    UnityEngine.UI.Image added =
                        builder.Last.Rect.gameObject.AddComponent<UnityEngine.UI.Image>();
                    added.raycastTarget = false;
                    added.color = color;
                    return;
                }

                for (int i = 0; i < images.Length; i++)
                {
                    if (images[i] == null) continue;
                    images[i].color = color;
                }
            }
            catch (Exception ex)
            {
                Log.Warn("tech tint: " + ex.Message);
            }
        }

        private static void TextColor(CustomUIBuilder builder, Color color)
        {
            if (builder == null || builder.Last == null) return;
            builder.Last.SetTextColor(color);
        }

        /// <summary>Centres a label/header; the builder has no alignment parameter.</summary>
        private static void Align(CustomUIBuilder builder, TMPro.TextAlignmentOptions alignment)
        {
            if (builder == null || builder.Last == null || builder.Last.Rect == null) return;
            TMPro.TextMeshProUGUI text =
                builder.Last.Rect.GetComponentInChildren<TMPro.TextMeshProUGUI>(true);
            if (text != null) text.alignment = alignment;
        }

        /// <summary>The builder has no font-size parameter; scale the TMP text after spawning.</summary>
        private static void ScaleFont(CustomUIBuilder builder, float factor)
        {
            if (builder == null || builder.Last == null || builder.Last.Rect == null) return;
            TMPro.TextMeshProUGUI text =
                builder.Last.Rect.GetComponentInChildren<TMPro.TextMeshProUGUI>(true);
            if (text == null) return;

            if (text.enableAutoSizing)
            {
                text.fontSizeMin *= factor;
                text.fontSizeMax *= factor;
            }
            else
            {
                text.fontSize *= factor;
            }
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
                if (part.Length > 0)
                {
                    builder.AddLabel(part, id + "_" + index++);
                    TextColor(builder, BodyColor);
                }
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