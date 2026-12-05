using System;
using TMPro;
using UnityEngine;

namespace Nikke
{
    /// <summary>
    /// 矿石成分分析仪 window.
    ///
    /// The analyzer is a *targeting tool* (works by dragging it onto an ore /
    /// furnace, selecting it and clicking, or equipping it from the toolbox with
    /// 1-9 and then clicking). Each use reads exactly one target.
    ///
    /// Layout: component names and amounts are centred; only the share column
    /// (the percentage) hugs the right edge. The window's own top-right X closes
    /// it, so no extra close button is drawn; "重新检测" sits centred at the bottom.
    /// </summary>
    internal static class AnalyzerWindow
    {
        private const float WindowWidth = 560f;
        private const float WindowHeight = 560f;

        private const float NameWidth = 200f;
        private const float GramWidth = 130f;

        private const string SmelterId = "nk_modular_smelter";

        private static GameItem _target;

        // ------------------------------------------------------------------
        // entry points
        // ------------------------------------------------------------------

        /// <summary>Double-click on the analyzer: explains how to use it.</summary>
        public static void Open()
        {
            if (!UiKit.Available) return;
            _target = null;
            Render();
        }

        /// <summary>Called when the analyzer is dropped onto / clicked against a target.</summary>
        public static void OpenTarget(GameItem target)
        {
            if (!UiKit.Available) return;
            _target = target;
            Render();
        }

        /// <summary>True for the things the analyzer knows how to read.</summary>
        public static bool CanAnalyze(GameItem target)
        {
            return IsCadmium(target) || IsFurnace(target);
        }

        // ------------------------------------------------------------------
        // layout
        // ------------------------------------------------------------------

        private static void Render()
        {
            string title = "矿石成分分析仪";
            CustomUIBuilder builder = UiKit.Open(Ids.WindowAnalyzer, title, WindowWidth, WindowHeight);
            if (builder == null) return;

            builder.AddHeader(title, "analyzer_header");
            CenterLast(builder);
            builder.AddSeparator("analyzer_top", 6);

            if (_target == null)
            {
                RenderInstructions(builder);
            }
            else
            {
                try
                {
                    MachineDef smelterDef = ContentDb.Machine(SmelterId);
                    if (smelterDef == null || smelterDef.Smelter == null)
                    {
                        builder.AddWarning("找不到熔炉配置。", "analyzer_no_config");
                        CenterLast(builder);
                    }
                    else if (IsFurnace(_target))
                    {
                        RenderFurnace(builder, _target, smelterDef);
                    }
                    else
                    {
                        RenderSample(builder, _target, smelterDef.Smelter);
                    }
                }
                catch (Exception ex)
                {
                    Log.Warn("analyzer render: " + ex.Message);
                    builder.AddWarning("读取失败：目标可能已经被消耗或移除。", "analyzer_error");
                    CenterLast(builder);
                }

                // Refresh only; closing is the window's own top-right X.
                builder.AddSeparator("analyzer_footer", 6);
                builder.BeginRow(0f, TextAnchor.MiddleCenter);
                builder.AddButton("重新检测", Render, "analyzer_refresh");
                builder.End();
            }

            builder.ShowScaled();
        }

        private static void RenderInstructions(CustomUIBuilder builder)
        {
            builder.AddHeader("使用方法", "analyzer_help_header");
            CenterLast(builder);

            AddCentered(builder, "把分析仪拖到要检测的矿石、矿渣、神镉锭或模组化熔炉上。", "analyzer_help_1");
            AddCentered(builder, "也可以先选中分析仪，再点击目标物品。", "analyzer_help_2");
            AddCentered(builder, "把它放进工具箱，用 1-9 装备后点击目标，同样可以检测。", "analyzer_help_3");
            AddCentered(builder, "每次只读取一个目标；熔炉运行中也能读炉内成分。", "analyzer_help_4");

            builder.AddSeparator("analyzer_help_sep", 6);
            AddCentered(builder, "双击分析仪本身只会打开这份说明。", "analyzer_help_5");
        }

        // ------------------------------------------------------------------
        // sample report
        // ------------------------------------------------------------------

        private static void RenderSample(CustomUIBuilder builder, GameItem item, SmelterDef cfg)
        {
            string name = string.IsNullOrEmpty(item.name) ? "神镉样品" : item.name;
            builder.AddHeader(name, "analyzer_sample_name");
            CenterLast(builder);

            AddCentered(builder, SampleKind(item, cfg), "analyzer_sample_kind");
            builder.AddSeparator("analyzer_sample_sep", 6);

            CadmiumItems.Composition comp = CadmiumItems.Read(item, cfg);
            AddCompositionTable(builder, comp, "sample");

            builder.AddSeparator("analyzer_sample_sep2", 6);
            AddCentered(builder, "总质量　" + CadmiumItems.Kg(comp.Total), "sample_mass");
            AddCentered(builder, "纯度　" + comp.Purity + "%", "sample_purity");
            AddCentered(builder, "品质 / 等级　" + SampleGrade(item, comp, cfg), "sample_grade");
        }

        /// <summary>Ore quality / ingot grade / slag note for a sample.</summary>
        private static string SampleKind(GameItem item, SmelterDef cfg)
        {
            if (item.IsID(cfg.Ore.Item)) return "神镉矿石";
            if (item.IsID(cfg.Result.Ingot)) return "神镉锭";
            if (item.IsID(cfg.Result.Slag)) return "神镉矿渣 · 可再熔炼";
            return "熔渣废料 · 不可再熔炼";
        }

        private static string SampleGrade(GameItem item, CadmiumItems.Composition comp, SmelterDef cfg)
        {
            if (item.IsID(cfg.Ore.Item)) return CadmiumItems.Label(cfg.Ore.Grades, comp.Purity);
            if (item.IsID(cfg.Result.Ingot)) return CadmiumItems.Label(cfg.Result.Grades, comp.Purity);
            if (item.IsID(cfg.Result.Slag)) return "矿渣";
            return "废料";
        }

        // ------------------------------------------------------------------
        // furnace report
        // ------------------------------------------------------------------

        private static void RenderFurnace(CustomUIBuilder builder, GameItem furnace, MachineDef def)
        {
            SmelterMachineFactory.FurnaceReport report = SmelterMachineFactory.Inspect(furnace, def);
            if (report == null)
            {
                builder.AddWarning("读不到这台熔炉的状态。", "analyzer_furnace_lost");
                CenterLast(builder);
                return;
            }

            builder.AddHeader("模组化熔炉", "analyzer_furnace_name");
            CenterLast(builder);

            AddCentered(builder, "状态：" + FurnaceState(report), "analyzer_furnace_state");
            builder.AddSeparator("analyzer_furnace_sep", 6);

            CadmiumItems.Composition comp = report.Composition;
            if (comp == null || comp.Total <= 0)
            {
                AddCentered(builder, "炉内为空。", "analyzer_furnace_empty");
                return;
            }

            AddCompositionTable(builder, comp, "furnace");

            builder.AddSeparator("analyzer_furnace_sep2", 6);
            AddCentered(builder, "神镉占比　" + comp.Purity + "%", "furnace_purity");
        }

        private static string FurnaceState(SmelterMachineFactory.FurnaceReport report)
        {
            if (report.Running)
                return "运行中 · " + report.TempLabel + " · 进度 " + report.Progress + "/" + report.Target;
            if (report.Pending) return "待出炉";
            return "空闲";
        }

        // ------------------------------------------------------------------
        // shared table
        // ------------------------------------------------------------------

        private static void AddCompositionTable(CustomUIBuilder builder,
            CadmiumItems.Composition comp, string id)
        {
            int total = comp.Total;

            AddRow(builder, "神镉", comp.Cd, total, id + "_cd");
            AddRow(builder, "脉石", comp.Gangue, total, id + "_gangue");
            AddRow(builder, "硫化物", comp.Sulfide, total, id + "_sulfide");
            AddRow(builder, "放射性物质", comp.Radio, total, id + "_radio");
            AddRow(builder, "贵金属元素", comp.Precious, total, id + "_precious");
            AddRow(builder, "配重金属", comp.Metal, total, id + "_metal");
        }

        /// <summary>
        /// One composition line: name and grams are centred, the share stays
        /// right-aligned (the only text that is not centred).
        /// </summary>
        private static void AddRow(CustomUIBuilder builder, string name, int grams, int total, string id)
        {
            builder.BeginRow(8f, TextAnchor.MiddleCenter);

            builder.AddLabel(name, id + "_k");
            Fixed(builder, NameWidth);
            CenterLast(builder);

            builder.AddLabel(grams + " g", id + "_g");
            Fixed(builder, GramWidth);
            CenterLast(builder);

            builder.AddLabel(Percent(grams, total), id + "_p");
            Flexible(builder);
            RightLast(builder);

            builder.End();
        }

        private static string Percent(int grams, int total)
        {
            if (total <= 0) return "0.0%";
            return (grams * 100f / total).ToString("0.0", System.Globalization.CultureInfo.InvariantCulture) + "%";
        }

        // ------------------------------------------------------------------
        // alignment helpers
        // ------------------------------------------------------------------

        private static void AddCentered(CustomUIBuilder builder, string text, string id)
        {
            builder.AddLabel(text, id);
            CenterLast(builder);
        }

        private static void CenterLast(CustomUIBuilder builder)
        {
            try
            {
                if (builder.Last != null && builder.Last.text != null)
                    builder.Last.text.alignment = TextAlignmentOptions.Center;
            }
            catch { }
        }

        private static void RightLast(CustomUIBuilder builder)
        {
            try
            {
                if (builder.Last != null && builder.Last.text != null)
                    builder.Last.text.alignment = TextAlignmentOptions.MidlineRight;
            }
            catch { }
        }

        private static void Fixed(CustomUIBuilder builder, float width)
        {
            try
            {
                if (builder.Last != null) builder.Last.SetFixedWidth(width);
            }
            catch { }
        }

        private static void Flexible(CustomUIBuilder builder)
        {
            try
            {
                if (builder.Last != null) builder.Last.SetFlexible(1f, 0f);
            }
            catch { }
        }

        // ------------------------------------------------------------------
        // item checks
        // ------------------------------------------------------------------

        private static bool IsFurnace(GameItem item)
        {
            return item != null && item.IsID(SmelterId);
        }

        private static bool IsCadmium(GameItem item)
        {
            if (item == null) return false;
            return item.IsID("nk_cadmium_ore")
                   || item.IsID("nk_cadmium_slag")
                   || item.IsID("nk_cadmium_ingot")
                   || item.IsID("nk_cadmium_waste");
        }
    }
}