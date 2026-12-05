using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace Nikke
{
    /// <summary>
    /// Variable-composition cadmium items: ore, slag, ingots and waste.
    ///
    /// A stack of ore is not "one item type": each piece carries its own mass and
    /// impurity split in item tags, so the smelter can reason about grams instead
    /// of item counts. Everything persists with the item (SaveItemNode stores the
    /// tag system), so a half-refined charge survives a reload.
    ///
    /// Composition tags (grams):
    ///   NK_CD_CD_G_INT        cadmium
    ///   NK_CD_GANGUE_G_INT    gangue        (脉石, removed by heat)
    ///   NK_CD_SULFIDE_G_INT   sulfide       (removed by the dung catalyst)
    ///   NK_CD_RADIO_G_INT     radioactive traces   (only the electrode removes these)
    ///   NK_CD_PRECIOUS_G_INT  precious-metal traces (only the electrode removes these)
    ///   NK_CD_METAL_G_INT     ballast metal still in the charge (rust worm)
    ///   NK_CD_MASS_G_INT      total mass (cached for tooltips)
    ///   NK_CD_PURITY_INT      cadmium share, 0..100 (cached)
    /// </summary>
    internal static class CadmiumItems
    {
        public const string CdTag = "NK_CD_CD_G_INT";
        public const string GangueTag = "NK_CD_GANGUE_G_INT";
        public const string SulfideTag = "NK_CD_SULFIDE_G_INT";
        public const string RadioTag = "NK_CD_RADIO_G_INT";
        public const string PreciousTag = "NK_CD_PRECIOUS_G_INT";
        public const string MetalTag = "NK_CD_METAL_G_INT";
        public const string MassTag = "NK_CD_MASS_G_INT";
        public const string PurityTag = "NK_CD_PURITY_INT";

        /// <summary>A charge or an item's composition, all in grams.</summary>
        internal sealed class Composition
        {
            public int Cd;
            public int Gangue;
            public int Sulfide;
            public int Radio;
            public int Precious;
            public int Metal;

            public int Total => Cd + Gangue + Sulfide + Radio + Precious + Metal;

            public int Purity
            {
                get
                {
                    int total = Total;
                    if (total <= 0) return 0;
                    return (int)Math.Round(Cd * 100.0 / total, MidpointRounding.AwayFromZero);
                }
            }

            public Composition Clone() => new Composition
            {
                Cd = Cd,
                Gangue = Gangue,
                Sulfide = Sulfide,
                Radio = Radio,
                Precious = Precious,
                Metal = Metal,
            };

            public void Add(Composition other)
            {
                if (other == null) return;
                Cd += other.Cd;
                Gangue += other.Gangue;
                Sulfide += other.Sulfide;
                Radio += other.Radio;
                Precious += other.Precious;
                Metal += other.Metal;
            }
        }

        // ------------------------------------------------------------------
        // tags
        // ------------------------------------------------------------------

        public static Composition Read(GameItem item, SmelterDef cfg)
        {
            if (item == null) return new Composition();

            int mass = IntTag(item, MassTag, 0);
            if (mass > 0)
            {
                return new Composition
                {
                    Cd = IntTag(item, CdTag, 0),
                    Gangue = IntTag(item, GangueTag, 0),
                    Sulfide = IntTag(item, SulfideTag, 0),
                    Radio = IntTag(item, RadioTag, 0),
                    Precious = IntTag(item, PreciousTag, 0),
                    Metal = IntTag(item, MetalTag, 0),
                };
            }

            // An ore spawned outside the mod's helpers (debug console, another mod)
            // has no tags. Infer a plain piece of ore from its footprint so the
            // furnace still behaves instead of throwing.
            return InferFromShape(item, cfg);
        }

        private static Composition InferFromShape(GameItem item, SmelterDef cfg)
        {
            int width = 1;
            int height = 1;
            try
            {
                if (item.shape != null)
                {
                    width = Math.Max(1, item.shape.width);
                    height = Math.Max(1, item.shape.height);
                }
            }
            catch { }

            int mass = 1000;
            if (cfg != null && cfg.Ore != null && cfg.Ore.Sizes != null)
            {
                foreach (SmelterSizeDef size in cfg.Ore.Sizes)
                {
                    if (size != null && size.Width == width && size.Height == height)
                    {
                        mass = Math.Max(1, size.MassG);
                        break;
                    }
                }
            }

            int contentMin = cfg != null && cfg.Ore != null ? cfg.Ore.ContentMin : 5;
            int contentMax = cfg != null && cfg.Ore != null ? cfg.Ore.ContentMax : 75;
            int content = contentMin + Math.Max(0, (contentMax - contentMin) / 4);
            return FromOreMass(cfg, mass, content);
        }

        public static void Write(GameItem item, Composition comp)
        {
            if (item == null || comp == null) return;
            SetInt(item, CdTag, comp.Cd);
            SetInt(item, GangueTag, comp.Gangue);
            SetInt(item, SulfideTag, comp.Sulfide);
            SetInt(item, RadioTag, comp.Radio);
            SetInt(item, PreciousTag, comp.Precious);
            SetInt(item, MetalTag, comp.Metal);
            SetInt(item, MassTag, comp.Total);
            SetInt(item, PurityTag, comp.Purity);
        }

        /// <summary>Builds the composition of a freshly generated ore lump.</summary>
        public static Composition FromOreMass(SmelterDef cfg, int massG, int contentPct)
        {
            SmelterOreDef ore = cfg != null ? cfg.Ore : null;
            int content = MathfClamp(contentPct,
                ore != null ? ore.ContentMin : 5,
                ore != null ? ore.ContentMax : 75);
            massG = Math.Max(1, massG);

            int cd = massG * content / 100;
            int rest = Math.Max(0, massG - cd);

            int ganguePct = ore != null ? ore.Gangue : 70;
            int sulfidePct = ore != null ? ore.Sulfide : 20;
            int radioPct = ore != null ? ore.Radio : 3;

            int gangue = rest * Math.Max(0, ganguePct) / 100;
            int sulfide = rest * Math.Max(0, sulfidePct) / 100;
            int radio = rest * Math.Max(0, radioPct) / 100;
            int precious = Math.Max(0, rest - gangue - sulfide - radio);

            return new Composition
            {
                Cd = cd,
                Gangue = gangue,
                Sulfide = sulfide,
                Radio = radio,
                Precious = precious,
                Metal = 0,
            };
        }

        // ------------------------------------------------------------------
        // labels / size
        // ------------------------------------------------------------------

        public static string Label(List<SmelterGradeDef> grades, int value)
        {
            if (grades == null || grades.Count == 0) return "";
            foreach (SmelterGradeDef grade in grades)
            {
                if (grade == null) continue;
                if (value >= grade.Min) return grade.Label;
            }
            return grades[grades.Count - 1] != null ? grades[grades.Count - 1].Label : "";
        }

        /// <summary>Picks the smallest size whose mass cap holds this mass.</summary>
        public static SmelterSizeDef SizeFor(List<SmelterSizeDef> sizes, int massG)
        {
            if (sizes == null || sizes.Count == 0) return null;

            foreach (SmelterSizeDef size in sizes)
            {
                if (size == null) continue;
                if (size.MaxMassG > 0 && massG <= size.MaxMassG) return size;
            }

            // All caps missing: fall back to the last entry; all exceeded: last too.
            return sizes[sizes.Count - 1];
        }

        public static string SpriteKey(string baseId, SmelterSizeDef size)
        {
            if (string.IsNullOrEmpty(baseId) || size == null) return baseId;
            if (size.Width <= 1 && size.Height <= 1) return baseId;
            return baseId + "_" + size.Width + "x" + size.Height;
        }

        public static string Kg(int grams)
        {
            return (grams / 1000f).ToString("0.0", CultureInfo.InvariantCulture) + "kg";
        }

        /// <summary>Names of the impurity classes still present, for the furnace UI.</summary>
        public static string DescribeImpurities(Composition comp)
        {
            if (comp == null) return "";
            var parts = new List<string>();
            if (comp.Gangue > 0) parts.Add("脉石");
            if (comp.Sulfide > 0) parts.Add("硫化物");
            if (comp.Radio > 0) parts.Add("放射性");
            if (comp.Precious > 0) parts.Add("贵金属");
            if (comp.Metal > 0) parts.Add("配重金属");
            return string.Join(" / ", parts.ToArray());
        }

        // ------------------------------------------------------------------
        // spawning
        // ------------------------------------------------------------------

        /// <summary>Generates one ore lump of the given size class and content.</summary>
        public static GameItem SpawnOre(SmelterDef cfg, int sizeIndex, int contentPct)
        {
            if (cfg == null || cfg.Ore == null || cfg.Ore.Sizes.Count == 0) return null;
            int index = MathfClamp(sizeIndex, 0, cfg.Ore.Sizes.Count - 1);
            SmelterSizeDef size = cfg.Ore.Sizes[index];
            if (size == null) return null;

            int mass = Math.Max(1, size.MassG);
            Composition comp = FromOreMass(cfg, mass, contentPct);
            GameItem item = Create(cfg.Ore.Item, comp, size);
            if (item == null) return null;

            string quality = Label(cfg.Ore.Grades, contentPct);
            item.name = ItemName(cfg.Ore.Item) + "（" + quality + "·" + Kg(comp.Total) + "）";
            item.shortDescription =
                "一块神镉矿石，重约 " + Kg(comp.Total) + "。品质：" + quality + "。\n"
                + "具体含量需要专用检测工具才能测定。";
            item.flavorText = "外缘区的人管这种带蓝点的石头叫「蓝血」。";
            item.unitValue = Math.Max(1, (long)comp.Cd * Math.Max(0, cfg.OreValuePerKgCd) / 1000);
            item.SetUnitCount(1);
            return item;
        }

        /// <summary>Generates one slag lump from the residue of a failed charge.</summary>
        public static GameItem SpawnSlag(SmelterDef cfg, Composition comp)
        {
            if (cfg == null || cfg.Result == null || string.IsNullOrEmpty(cfg.Result.Slag)) return null;
            if (comp == null) return null;

            SmelterSizeDef size = SizeFor(cfg.Result.Sizes, comp.Total);
            GameItem item = Create(cfg.Result.Slag, comp, size);
            if (item == null) return null;

            item.name = ItemName(cfg.Result.Slag) + "·" + Kg(comp.Total);
            item.shortDescription = "神镉矿渣，还能再进一次熔炉。重约 " + Kg(comp.Total) + "。";
            item.flavorText = "没炼透的石头，炉工都舍不得扔。";
            item.unitValue = Math.Max(1, (long)comp.Total * Math.Max(0, cfg.SlagValuePerKg) / 1000);
            item.SetUnitCount(1);
            return item;
        }

        /// <summary>Generates one cadmium ingot; grade follows the final purity.</summary>
        public static GameItem SpawnIngot(SmelterDef cfg, Composition comp)
        {
            if (cfg == null || cfg.Result == null || string.IsNullOrEmpty(cfg.Result.Ingot)) return null;
            if (comp == null) return null;

            SmelterSizeDef size = SizeFor(cfg.Result.Sizes, comp.Total);
            GameItem item = Create(cfg.Result.Ingot, comp, size);
            if (item == null) return null;

            int purity = comp.Purity;
            string grade = Label(cfg.Result.Grades, purity);
            item.name = ItemName(cfg.Result.Ingot) + "（" + grade + "·" + Kg(comp.Total) + "）";
            item.shortDescription =
                "一块神镉锭，纯度 " + purity + "%。等级：" + grade + "。重约 " + Kg(comp.Total) + "。";
            item.flavorText = "在方舟，这样一块锭能换一条命。";
            item.unitValue = Math.Max(1, (long)comp.Cd * Math.Max(0, cfg.IngotValuePerKgCd) / 1000);
            item.SetUnitCount(1);
            return item;
        }

        /// <summary>Generates the unrecoverable waste slag of a depleted charge.</summary>
        public static GameItem SpawnWaste(SmelterDef cfg, Composition comp)
        {
            if (cfg == null || cfg.Result == null || string.IsNullOrEmpty(cfg.Result.Waste)) return null;
            if (comp == null) return null;

            GameItem item = Create(cfg.Result.Waste, comp, null);
            if (item == null) return null;

            item.name = ItemName(cfg.Result.Waste) + "·" + Kg(comp.Total);
            item.shortDescription = "熔渣废料，神镉含量太低，不能再熔炼。重约 " + Kg(comp.Total) + "。";
            item.flavorText = "炉底刮下来的东西，连拾荒者都不要。";
            item.unitValue = Math.Max(1, cfg.WasteValue);
            item.SetUnitCount(1);
            return item;
        }

        /// <summary>
        /// Creates the item instance and stamps its composition tags, sprite and
        /// footprint. The caller sets name / description / value before placing it.
        /// </summary>
        private static GameItem Create(string itemId, Composition comp, SmelterSizeDef size)
        {
            if (string.IsNullOrEmpty(itemId)) return null;

            GameItem item = ModHelper.SpawnItem(itemId);
            if (item == null || ItemIdProbe.IsPlaceholder(item, itemId))
            {
                if (item != null) item.Destroy();
                return null;
            }

            ModHelper.SetItemOwnerShip(item, true);
            item.SetUnitCount(1);
            Write(item, comp);

            if (size != null)
            {
                string key = SpriteKey(itemId, size);
                if (HasSprite(key))
                {
                    try { item.SetSpriteAndShapeFromMod(Ids.ModId, key); }
                    catch (Exception ex) { Log.Debug("cadmium sprite " + key + ": " + ex.Message); }
                }
            }

            return item;
        }

        private static bool HasSprite(string key)
        {
            if (string.IsNullOrEmpty(key)) return false;
            try
            {
                CustomUIManager ui = CustomUIManager.Instance;
                return ui != null && ui.GetModSprite(Ids.ModId, key, false) != null;
            }
            catch { return false; }
        }

        // ------------------------------------------------------------------
        // small helpers
        // ------------------------------------------------------------------

        public static string ItemName(string itemId)
        {
            if (string.IsNullOrEmpty(itemId)) return "";
            try
            {
                GameItem probe = ModHelper.SpawnItem(itemId);
                if (probe != null)
                {
                    string name = probe.name;
                    probe.Destroy();
                    if (!string.IsNullOrEmpty(name) && !name.Equals(itemId, StringComparison.Ordinal))
                        return name;
                }
            }
            catch { }
            return Loc.ItemDisplayName(itemId);
        }

        private static int IntTag(GameItem item, string tag, int fallback)
        {
            try
            {
                TagState state = item.GetTagReadonly(tag);
                return state == null ? fallback : state.GetInt();
            }
            catch { return fallback; }
        }

        private static void SetInt(GameItem item, string tag, int value)
        {
            try { item.ModifyTag(tag, s => s.Enable().SetInt(value)); }
            catch { }
        }

        private static int MathfClamp(int value, int min, int max)
        {
            if (max < min) return min;
            if (value < min) return min;
            if (value > max) return max;
            return value;
        }
    }
}