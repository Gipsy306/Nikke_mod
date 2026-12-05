using System;
using System.Collections.Generic;

namespace Nikke
{
    /// <summary>
    /// The content database: parses every JSON file once during Init and exposes
    /// typed registries. Load() runs before game assets exist, so it must not
    /// touch sprites or localization; factories that do run later, from
    /// OnModItemDirectoryInit.
    ///
    /// Validation happens here, at load time, not at use time: a dangling quest
    /// stage or a location action pointing at an unknown NPC is reported in the
    /// log the moment the mod starts, with the file name that declared it.
    /// </summary>
    internal static class ContentDb
    {
        public static readonly List<ItemDef> Items = new List<ItemDef>();
        public static readonly List<MachineDef> Machines = new List<MachineDef>();
        public static readonly List<NpcDef> Npcs = new List<NpcDef>();
        public static readonly List<VisitorDef> Visitors = new List<VisitorDef>();
        public static readonly List<LocationDef> Locations = new List<LocationDef>();
        public static readonly List<EventDef> Events = new List<EventDef>();
        public static readonly List<QuestDef> Quests = new List<QuestDef>();
        public static readonly List<CodexDef> Codex = new List<CodexDef>();
        public static readonly List<DocDef> Docs = new List<DocDef>();
        public static readonly List<LootDef> Loot = new List<LootDef>();
        public static readonly List<ShopDef> Shops = new List<ShopDef>();
        public static readonly List<PanelDef> Panels = new List<PanelDef>();
        public static readonly List<UpgradeDef> Upgrades = new List<UpgradeDef>();
        public static readonly List<TechDef> Tech = new List<TechDef>();
        public static readonly List<ScenarioDef> Scenarios = new List<ScenarioDef>();
        public static readonly List<PerkDef> Perks = new List<PerkDef>();
        public static readonly List<FactionDef> Factions = new List<FactionDef>();
        public static readonly List<ArchetypeDef> Archetypes = new List<ArchetypeDef>();

        private static readonly Dictionary<string, ItemDef> ItemIndex = Index<ItemDef>();
        private static readonly Dictionary<string, MachineDef> MachineIndex = Index<MachineDef>();
        private static readonly Dictionary<string, NpcDef> NpcIndex = Index<NpcDef>();
        private static readonly Dictionary<string, VisitorDef> VisitorIndex = Index<VisitorDef>();
        private static readonly Dictionary<string, LocationDef> LocationIndex = Index<LocationDef>();
        private static readonly Dictionary<string, QuestDef> QuestIndex = Index<QuestDef>();
        private static readonly Dictionary<string, LootDef> LootIndex = Index<LootDef>();
        private static readonly Dictionary<string, ShopDef> ShopIndex = Index<ShopDef>();
        private static readonly Dictionary<string, PanelDef> PanelIndex = Index<PanelDef>();
        private static readonly Dictionary<string, TechDef> TechIndex = Index<TechDef>();
        private static readonly Dictionary<string, DocDef> DocIndex = Index<DocDef>();
        private static readonly Dictionary<DocDef, string> DocPaths = new Dictionary<DocDef, string>();
        private static readonly Dictionary<string, FactionDef> FactionIndex = Index<FactionDef>();
        private static readonly Dictionary<string, ArchetypeDef> ArchetypeIndex = Index<ArchetypeDef>();

        public static bool Loaded { get; private set; }

        private static Dictionary<string, T> Index<T>() => new Dictionary<string, T>(StringComparer.OrdinalIgnoreCase);

        // ==================================================================
        // loading
        // ==================================================================

        public static void Load()
        {
            if (Loaded) return;
            Loaded = true;

            Clear();

            LoadInto("items", Items, ItemIndex, d => d.Id, "id");
            LoadInto("machines", Machines, MachineIndex, d => d.Id, "id");
            LoadInto("npcs", Npcs, NpcIndex, d => d.Id, "id");
            LoadInto("visitors", Visitors, VisitorIndex, d => d.Id, "id");
            LoadInto("locations", Locations, LocationIndex, d => d.Id, "id");
            LoadInto("quests", Quests, QuestIndex, d => d.Id, "id");
            LoadInto("loot", Loot, LootIndex, d => d.Table, "table");
            LoadInto("shops", Shops, ShopIndex, d => d.Id, "id");
            LoadInto("panels", Panels, PanelIndex, d => d.Id, "id");
            LoadInto("tech", Tech, TechIndex, d => d.Id, "id");
            LoadInto("docs", Docs, DocIndex, d => d.Id, "id",
                (doc, path) => DocPaths[doc] = path);
            LoadInto("factions", Factions, FactionIndex, d => d.Id, "id");
            LoadInto("archetypes", Archetypes, ArchetypeIndex, d => d.Id, "id");

            LoadList("events", Events);
            LoadList("codex", Codex);
            LoadList("upgrades", Upgrades);
            LoadList("scenarios", Scenarios);
            LoadList("perks", Perks);

            ResolveDocBodies();

            Codex.Sort((a, b) => a.Order != b.Order ? a.Order.CompareTo(b.Order) : string.CompareOrdinal(a.Id, b.Id));

            DiagnoseEmptyLoad();

            Log.Info(Summary());
            ContentValidator.Run();
        }

        /// <summary>
        /// A content pack that parses to zero definitions is almost always a
        /// packaging mistake (resource prefix, file folder), not "no content".
        /// Say so loudly instead of printing a peaceful "0 items".
        /// </summary>
        private static void DiagnoseEmptyLoad()
        {
            int total = Items.Count + Machines.Count + Npcs.Count + Visitors.Count + Locations.Count + Quests.Count
                        + Events.Count + Codex.Count + Docs.Count + Loot.Count + Shops.Count
                        + Panels.Count + Upgrades.Count + Scenarios.Count + Perks.Count + Factions.Count
                        + Archetypes.Count + Tech.Count;

            if (total > 0) return;

            List<string> resources = JsonLoader.ContentResources();
            if (resources.Count == 0)
            {
                Log.Error("no embedded Content/*.json resources found in the assembly. "
                          + "Check that Nikke.csproj has "
                          + "<EmbeddedResource Include=\"Content\\**\\*.json\" /> and rebuild.");
                return;
            }

            Log.Error("embedded content files were found but nothing parsed. Files: "
                      + string.Join(", ", resources.ToArray()));
        }

        private static void LoadInto<T>(string folder, List<T> list, Dictionary<string, T> index,
                                        Func<T, string> idOf, string idField, Action<T, string> onLoaded = null)
        {
            foreach (JsonLoader.File<T> file in JsonLoader.LoadFolder<T>(folder))
            {
                foreach (T def in file.Items)
                {
                    if (def == null) continue;
                    string id = idOf(def);
                    if (string.IsNullOrEmpty(id))
                    {
                        Log.Error(file.Path + ": definition without '" + idField + "'");
                        continue;
                    }
                    if (index.ContainsKey(id))
                    {
                        Log.Error(file.Path + ": duplicate " + idField + " '" + id + "'");
                        continue;
                    }
                    index[id] = def;
                    list.Add(def);
                    onLoaded?.Invoke(def, file.Path);
                }
            }
        }

        /// <summary>
        /// Resolves DocDef.BodyFile: a .md next to the doc's JSON (embedded via
        /// Content/**/*.md). Body stays the short/fallback text; a bodyFile lets long
        /// text live in an editable markdown file instead of a JSON string.
        /// </summary>
        private static void ResolveDocBodies()
        {
            foreach (DocDef doc in Docs)
            {
                if (doc == null) continue;
                if (!DocPaths.TryGetValue(doc, out string source)) continue;

                int slash = source.LastIndexOf('/');
                string dir = slash > 0 ? source.Substring(0, slash + 1) : "";
                string fileName = slash >= 0 ? source.Substring(slash + 1) : source;
                int dot = fileName.LastIndexOf('.');
                string baseName = dot > 0 ? fileName.Substring(0, dot) : fileName;

                // 1) explicit bodyFile (relative to this JSON, or / = Content root)
                // 2) automatic: <json name>.md next to the JSON, then <doc id>.md.
                // That way long text just lives next to its JSON with no extra field.
                var candidates = new List<string>();
                if (!string.IsNullOrEmpty(doc.BodyFile))
                {
                    candidates.Add(doc.BodyFile.StartsWith("/", StringComparison.Ordinal)
                        ? doc.BodyFile.TrimStart('/')
                        : dir + doc.BodyFile.Replace('\\', '/').TrimStart('/'));
                }
                else
                {
                    candidates.Add(dir + baseName + ".md");
                    if (!string.Equals(baseName, doc.Id, StringComparison.OrdinalIgnoreCase))
                        candidates.Add(dir + doc.Id + ".md");
                }

                bool explicitFile = !string.IsNullOrEmpty(doc.BodyFile);
                bool loaded = false;
                foreach (string relative in candidates)
                {
                    string text = JsonLoader.ReadContentText(relative);
                    if (string.IsNullOrEmpty(text)) continue;

                    doc.Body = text;
                    loaded = true;
                    Log.Info("doc " + doc.Id + ": body loaded from " + relative + " (" + text.Length + " chars)");
                    break;
                }

                if (!loaded && explicitFile)
                {
                    Log.Error("doc '" + doc.Id + "': bodyFile '" + doc.BodyFile + "' not found (looked for "
                              + string.Join(", ", candidates.ToArray())
                              + "). Check that Content/**/*.md is embedded.");
                }
                else if (!loaded)
                {
                    Log.Debug("doc " + doc.Id + ": no .md next to " + source + ", using inline body");
                }
            }
        }

        private static void LoadList<T>(string folder, List<T> list)
        {
            foreach (JsonLoader.File<T> file in JsonLoader.LoadFolder<T>(folder))
                foreach (T def in file.Items)
                    if (def != null) list.Add(def);
        }

        private static void Clear()
        {
            Items.Clear(); ItemIndex.Clear();
            Machines.Clear(); MachineIndex.Clear();
            Npcs.Clear(); NpcIndex.Clear();
            Visitors.Clear(); VisitorIndex.Clear();
            Locations.Clear(); LocationIndex.Clear();
            Quests.Clear(); QuestIndex.Clear();
            Loot.Clear(); LootIndex.Clear();
            Shops.Clear(); ShopIndex.Clear();
            Panels.Clear(); PanelIndex.Clear();
            Tech.Clear(); TechIndex.Clear();
            Docs.Clear(); DocIndex.Clear(); DocPaths.Clear();
            Factions.Clear(); FactionIndex.Clear();
            Archetypes.Clear(); ArchetypeIndex.Clear();

            Events.Clear(); Codex.Clear(); Upgrades.Clear(); Scenarios.Clear(); Perks.Clear();
        }

        // ==================================================================
        // lookups
        // ==================================================================

        public static ItemDef Item(string id) => Get(ItemIndex, id);
        public static MachineDef Machine(string id) => Get(MachineIndex, id);
        public static NpcDef Npc(string id) => Get(NpcIndex, id);
        public static VisitorDef Visitor(string id) => Get(VisitorIndex, id);
        public static LocationDef Location(string id) => Get(LocationIndex, id);
        public static QuestDef Quest(string id) => Get(QuestIndex, id);
        public static LootDef LootTable(string id) => Get(LootIndex, id);
        public static ShopDef Shop(string id) => Get(ShopIndex, id);
        public static PanelDef Panel(string id) => Get(PanelIndex, id);
        public static TechDef TechTree(string id) => Get(TechIndex, id);
        public static DocDef Doc(string id) => Get(DocIndex, id);
        public static FactionDef Faction(string id) => Get(FactionIndex, id);
        public static ArchetypeDef Archetype(string id) => Get(ArchetypeIndex, id);

        public static bool HasItem(string id) => Item(id) != null;
        public static bool HasMachine(string id) => Machine(id) != null;

        private static T Get<T>(Dictionary<string, T> index, string id) where T : class
        {
            if (string.IsNullOrEmpty(id)) return null;
            return index.TryGetValue(id, out T value) ? value : null;
        }

        public static List<NpcDef> NpcsAt(string locationId)
        {
            var result = new List<NpcDef>();
            if (string.IsNullOrEmpty(locationId)) return result;
            foreach (NpcDef npc in Npcs)
            {
                if (!string.Equals(npc.Location, locationId, StringComparison.OrdinalIgnoreCase)) continue;
                if (!Conditions.Ok(npc.If)) continue;
                result.Add(npc);
            }
            return result;
        }

        public static List<QuestDef> ActiveQuests()
        {
            var result = new List<QuestDef>();
            foreach (QuestDef quest in Quests)
            {
                int stage = PlayerState.QuestStage(quest.Id);
                if (stage >= 0 && stage < quest.Stages.Count) result.Add(quest);
            }
            return result;
        }

        public static string Summary()
        {
            return "content: "
                   + Items.Count + " items, "
                   + Machines.Count + " machines, "
                   + Npcs.Count + " npcs, "
                   + Visitors.Count + " visitors, "
                   + Locations.Count + " locations, "
                   + Events.Count + " events, "
                   + Quests.Count + " quests, "
                   + Docs.Count + " docs, "
                   + Codex.Count + " codex, "
                   + Shops.Count + " shops, "
                   + Panels.Count + " panels, "
                   + Loot.Count + " loot tables, "
                   + Upgrades.Count + " upgrades, "
                   + Scenarios.Count + " scenarios, "
                   + Perks.Count + " perks, "
                   + Factions.Count + " factions, "
                   + Archetypes.Count + " archetypes, "
                   + Tech.Count + " tech trees";
        }
    }

    /// <summary>
    /// Cross-reference checks run once after loading. It never aborts the mod:
    /// broken content is logged and skipped at use time, so a single typo in one
    /// chapter cannot stop the rest of the mod from working.
    /// </summary>
    internal static class ContentValidator
    {
        private static int _errors;
        private static int _warnings;

        private static readonly List<string> Messages = new List<string>();

        /// <summary>Errors from the most recent Run(), for tooling and diagnostics.</summary>
        public static int LastErrors => _errors;

        /// <summary>Warnings from the most recent Run().</summary>
        public static int LastWarnings => _warnings;

        /// <summary>Human-readable findings from the most recent Run(), in order.</summary>
        public static List<string> LastMessages => Messages;

        public static void Run()
        {
            _errors = 0;
            _warnings = 0;
            Messages.Clear();

            ValidateItems();
            ValidateMachines();
            ValidateNpcs();
            ValidateVisitors();
            ValidateArchetypes();
            ValidateLocations();
            ValidateQuests();
            ValidateShops();
            ValidateLoot();
            ValidateTech();

            if (_errors == 0 && _warnings == 0)
                Log.Info("content validation: clean");
            else
                Log.Info("content validation: " + _errors + " error(s), " + _warnings + " warning(s)");
        }

        private static void ValidateItems()
        {
            foreach (ItemDef item in ContentDb.Items)
            {
                if (item.Stack < 1) Warn("item " + item.Id + ": Stack < 1, using 1");
                if (item.Value < 0) Warn("item " + item.Id + ": negative Value");
                if (item.Healing && item.OnUse.Count > 0)
                    Warn("item " + item.Id + ": Healing and OnUse both set; Healing wins");
                if (item.Catalyst != null)
                {
                    if (string.IsNullOrEmpty(item.Catalyst.Kind))
                        Error("item " + item.Id + ": catalyst without 'kind'");
                    if (item.Catalyst.Uses < 0)
                        Warn("item " + item.Id + ": catalyst uses < 0; treating as unlimited");
                }
            }
        }

        private static void ValidateMachines()
        {
            foreach (MachineDef machine in ContentDb.Machines)
            {
                if (machine.Smelter != null)
                {
                    ValidateSmelterMachine(machine);
                    continue;
                }

                if (machine.Essence != null)
                {
                    ValidateEssenceMachine(machine);
                    continue;
                }

                if (machine.Modes != null && machine.Modes.Count > 0)
                {
                    ValidateModeMachine(machine);
                    continue;
                }

                if (machine.Inputs.Count == 0 && machine.Outputs.Count == 0)
                    Warn("machine " + machine.Id + ": no inputs and no outputs");

                foreach (ItemStackDef stack in machine.Inputs)
                    if (ContentDb.Item(stack.Item) == null && ContentDb.Machine(stack.Item) == null)
                        Warn("machine " + machine.Id + ": input '" + stack.Item + "' is not a mod item; assuming a vanilla id");

                foreach (ItemStackDef stack in machine.Outputs)
                    if (ContentDb.Item(stack.Item) == null && ContentDb.Machine(stack.Item) == null)
                        Warn("machine " + machine.Id + ": output '" + stack.Item + "' is not a mod item; assuming a vanilla id");

                if (machine.Progress <= 0) Warn("machine " + machine.Id + ": Progress <= 0");
            }
        }

        /// <summary>Checks a multi-recipe machine: every mode needs inputs and outputs.</summary>
        private static void ValidateModeMachine(MachineDef machine)
        {
            if (machine.Progress <= 0) Warn("machine " + machine.Id + ": Progress <= 0");
            if (machine.FailOutput == null)
                Warn("machine " + machine.Id + ": no failOutput; failed runs will produce nothing");

            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (MachineModeDef mode in machine.Modes)
            {
                if (mode == null) continue;
                if (string.IsNullOrEmpty(mode.Id))
                {
                    Error("machine " + machine.Id + ": mode without 'id'");
                    continue;
                }
                if (!seen.Add(mode.Id))
                    Error("machine " + machine.Id + ": duplicate mode '" + mode.Id + "'");

                if (mode.Inputs.Count == 0) Warn("machine " + machine.Id + " mode " + mode.Id + ": no inputs");
                if (mode.Outputs.Count == 0) Warn("machine " + machine.Id + " mode " + mode.Id + ": no outputs");
                if (mode.BaseFailChance < 0 || mode.BaseFailChance > 100)
                    Warn("machine " + machine.Id + " mode " + mode.Id + ": BaseFailChance is a percentage");
                if (mode.MinFailChance > mode.BaseFailChance)
                    Warn("machine " + machine.Id + " mode " + mode.Id + ": MinFailChance > BaseFailChance");

                foreach (ItemStackDef stack in mode.Inputs)
                    if (ContentDb.Item(stack.Item) == null)
                        Warn("machine " + machine.Id + " mode " + mode.Id + ": input '" + stack.Item + "' is not a mod item; assuming a vanilla id");

                foreach (ItemStackDef stack in mode.Outputs)
                    if (ContentDb.Item(stack.Item) == null)
                        Warn("machine " + machine.Id + " mode " + mode.Id + ": output '" + stack.Item + "' is not a mod item; assuming a vanilla id");
            }
        }

        /// <summary>Checks the internal-tank machine configuration.</summary>
        private static void ValidateEssenceMachine(MachineDef machine)
        {
            EssenceDef cfg = machine.Essence;
            if (cfg == null) return;

            if (machine.Progress <= 0) Warn("machine " + machine.Id + ": Progress <= 0");
            if (cfg.Capacity <= 0) Error("machine " + machine.Id + ": essence capacity <= 0");
            if (cfg.MaxCapacity < cfg.Capacity)
                Warn("machine " + machine.Id + ": maxCapacity < capacity");
            if (cfg.UpgradePerItem <= 0) Warn("machine " + machine.Id + ": upgradePerItem <= 0");
            if (string.IsNullOrEmpty(cfg.UpgradeItem))
                Warn("machine " + machine.Id + ": no upgradeItem");
            else if (ContentDb.Item(cfg.UpgradeItem) == null)
                Warn("machine " + machine.Id + ": upgradeItem '" + cfg.UpgradeItem + "' is not a mod item; assuming a vanilla id");

            if (cfg.Extract.Count == 0) Warn("machine " + machine.Id + ": no extract entries");
            foreach (EssenceExtractDef entry in cfg.Extract)
            {
                if (entry == null || string.IsNullOrEmpty(entry.Item))
                {
                    Error("machine " + machine.Id + ": extract entry without item");
                    continue;
                }
                if (entry.Amount <= 0) Warn("machine " + machine.Id + ": extract amount <= 0");
                if (ContentDb.Item(entry.Item) == null)
                    Warn("machine " + machine.Id + ": extract '" + entry.Item + "' is not a mod item; assuming a vanilla id");
            }

            if (cfg.SynthesizeCost <= 0) Warn("machine " + machine.Id + ": synthesizeCost <= 0");
            if (string.IsNullOrEmpty(cfg.SynthesizeMaterial))
                Warn("machine " + machine.Id + ": no synthesizeMaterial");
            else if (ContentDb.Item(cfg.SynthesizeMaterial) == null)
                Warn("machine " + machine.Id + ": synthesizeMaterial is not a mod item");

            if (string.IsNullOrEmpty(cfg.SynthesizeOutput))
                Error("machine " + machine.Id + ": no synthesizeOutput");
            else if (ContentDb.Item(cfg.SynthesizeOutput) == null)
                Warn("machine " + machine.Id + ": synthesizeOutput is not a mod item");

            if (cfg.SynthesizeCount <= 0) Warn("machine " + machine.Id + ": synthesizeCount <= 0");
            if (cfg.QualityScale <= 0) Warn("machine " + machine.Id + ": qualityScale <= 0");
        }

        /// <summary>Checks the modular smelter configuration.</summary>
        private static void ValidateSmelterMachine(MachineDef machine)
        {
            SmelterDef cfg = machine.Smelter;
            if (cfg == null) return;

            if (machine.Progress <= 0) Warn("machine " + machine.Id + ": Progress <= 0");
            if (cfg.MinMassG <= 0 || cfg.MaxMassG <= cfg.MinMassG)
                Error("machine " + machine.Id + ": smelter mass range is invalid");
            if (cfg.ProgressTarget <= 0) Error("machine " + machine.Id + ": smelter progressTarget <= 0");

            if (cfg.Temps.Count == 0)
                Error("machine " + machine.Id + ": smelter has no temperatures");
            foreach (SmelterTempDef temp in cfg.Temps)
            {
                if (temp == null || string.IsNullOrEmpty(temp.Label))
                    Warn("machine " + machine.Id + ": smelter temperature without label");
                if (temp != null && temp.Progress <= 0)
                    Warn("machine " + machine.Id + ": smelter temperature '" + temp.Id + "' progress <= 0");
            }

            if (cfg.Ore == null)
            {
                Error("machine " + machine.Id + ": smelter has no ore block");
                return;
            }

            if (string.IsNullOrEmpty(cfg.Ore.Item))
                Error("machine " + machine.Id + ": smelter ore.item is empty");
            else if (ContentDb.Item(cfg.Ore.Item) == null)
                Warn("machine " + machine.Id + ": smelter ore '" + cfg.Ore.Item + "' is not a mod item");

            if (cfg.Ore.ContentMin < 0 || cfg.Ore.ContentMax > 100 || cfg.Ore.ContentMax <= cfg.Ore.ContentMin)
                Error("machine " + machine.Id + ": smelter ore content range is invalid");
            if (cfg.Ore.Sizes.Count == 0) Error("machine " + machine.Id + ": smelter ore has no sizes");
            if (cfg.Ore.Grades.Count == 0) Warn("machine " + machine.Id + ": smelter ore has no quality grades");

            int impurity = cfg.Ore.Gangue + cfg.Ore.Sulfide + cfg.Ore.Radio + cfg.Ore.Precious;
            if (impurity <= 0 || impurity > 100)
                Warn("machine " + machine.Id + ": smelter impurity split should add up to 100 (" + impurity + ")");

            foreach (string id in cfg.Smeltable)
                if (ContentDb.Item(id) == null)
                    Warn("machine " + machine.Id + ": smeltable '" + id + "' is not a mod item");

            if (cfg.Smeltable.Count == 0) Warn("machine " + machine.Id + ": smelter has no smeltable items");

            foreach (SmelterBallastDef ballast in cfg.Ballast)
            {
                if (ballast == null || string.IsNullOrEmpty(ballast.Item))
                {
                    Error("machine " + machine.Id + ": smelter ballast without item");
                    continue;
                }
                if (ballast.MassG <= 0) Warn("machine " + machine.Id + ": ballast mass <= 0");
                if (ContentDb.Item(ballast.Item) == null)
                    Warn("machine " + machine.Id + ": ballast '" + ballast.Item + "' is not a mod item; assuming a vanilla id");
            }

            SmelterResultDef result = cfg.Result;
            if (result == null)
            {
                Error("machine " + machine.Id + ": smelter has no result block");
                return;
            }

            if (string.IsNullOrEmpty(result.Ingot)) Error("machine " + machine.Id + ": smelter result.ingot is empty");
            else if (ContentDb.Item(result.Ingot) == null) Warn("machine " + machine.Id + ": result ingot is not a mod item");
            if (string.IsNullOrEmpty(result.Slag)) Error("machine " + machine.Id + ": smelter result.slag is empty");
            else if (ContentDb.Item(result.Slag) == null) Warn("machine " + machine.Id + ": result slag is not a mod item");
            if (string.IsNullOrEmpty(result.Waste)) Error("machine " + machine.Id + ": smelter result.waste is empty");
            else if (ContentDb.Item(result.Waste) == null) Warn("machine " + machine.Id + ": result waste is not a mod item");

            if (result.IngotMin > 100 || result.SlagMin < 0 || result.SlagMin >= result.IngotMin)
                Error("machine " + machine.Id + ": smelter result thresholds are invalid");
            if (result.Sizes.Count == 0) Warn("machine " + machine.Id + ": smelter result has no sizes");
            if (result.Grades.Count == 0) Warn("machine " + machine.Id + ": smelter result has no grades");

            if (cfg.Catalysts.Count == 0) Warn("machine " + machine.Id + ": smelter has no catalysts");
            foreach (SmelterCatalystDef catalyst in cfg.Catalysts)
            {
                if (catalyst == null || string.IsNullOrEmpty(catalyst.Tag))
                {
                    Error("machine " + machine.Id + ": smelter catalyst without tag");
                    continue;
                }

                string mode = (catalyst.Mode ?? "").ToLowerInvariant();
                if (mode != "gangue" && mode != "sulfide" && mode != "metal"
                    && mode != "purity" && mode != "power")
                    Warn("machine " + machine.Id + ": catalyst '" + catalyst.Tag + "' has unknown mode '" + catalyst.Mode + "'");

                if (catalyst.Values.Count == 0)
                    Warn("machine " + machine.Id + ": catalyst '" + catalyst.Tag + "' has no per-temperature values");
            }
        }

        private static void ValidateNpcs()
        {
            foreach (NpcDef npc in ContentDb.Npcs)
            {
                // An empty location means "daytime-only": the NPC has a dialogue
                // tree but never appears on the night map. Visitors reference these.
                if (!string.IsNullOrEmpty(npc.Location) && ContentDb.Location(npc.Location) == null)
                    Error("npc " + npc.Id + ": unknown location '" + npc.Location + "'");

                if (string.IsNullOrEmpty(npc.Entry))
                    Error("npc " + npc.Id + ": no Entry node");

                var ids = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                foreach (DialogueNodeDef node in npc.Nodes)
                {
                    if (string.IsNullOrEmpty(node.Id)) { Error("npc " + npc.Id + ": node without id"); continue; }
                    if (!seen.Add(node.Id))
                        Warn("npc " + npc.Id + ": duplicate node '" + node.Id + "' treated as a conditional variant");
                    ids.Add(node.Id);
                }

                if (!ids.Contains(npc.Entry)) Error("npc " + npc.Id + ": Entry '" + npc.Entry + "' does not exist");

                foreach (DialogueNodeDef node in npc.Nodes)
                {
                    foreach (DialogueChoiceDef choice in node.Choices)
                    {
                        if (string.IsNullOrEmpty(choice.Next)) continue;
                        if (!ids.Contains(choice.Next))
                            Error("npc " + npc.Id + ": node '" + node.Id + "' -> unknown node '" + choice.Next + "'");
                    }
                }

                if (!string.IsNullOrEmpty(npc.Shop) && ContentDb.Shop(npc.Shop) == null)
                    Error("npc " + npc.Id + ": unknown shop '" + npc.Shop + "'");
            }
        }

        private static void ValidateVisitors()
        {
            foreach (VisitorDef visitor in ContentDb.Visitors)
            {
                if (!VisitorFactory.IsKnownArchetype(visitor.BasedOn))
                    Error("visitor " + visitor.Id + ": unknown basedOn '" + visitor.BasedOn + "'");

                if (!VisitorFactory.IsKnownIntent(visitor.Intent))
                    Error("visitor " + visitor.Id + ": unknown intent '" + visitor.Intent + "'");

                if (!VisitorFactory.IsKnownKind(visitor.Kind))
                    Error("visitor " + visitor.Id + ": unknown kind '" + visitor.Kind + "' (regular|special)");

                if (!string.IsNullOrEmpty(visitor.Pivot) &&
                    !visitor.Pivot.Equals("center", StringComparison.OrdinalIgnoreCase) &&
                    !visitor.Pivot.Equals("bottom", StringComparison.OrdinalIgnoreCase))
                    Error("visitor " + visitor.Id + ": pivot must be 'center' or 'bottom'");

                bool special = VisitorFactory.IsSpecial(visitor);
                if (special && string.IsNullOrEmpty(visitor.Dialogue))
                    Error("visitor " + visitor.Id + ": special visitor needs a 'dialogue' npc");

                if (!special && !string.IsNullOrEmpty(visitor.Dialogue))
                    Warn("visitor " + visitor.Id + ": regular visitor ignores 'dialogue'; use kind=special");

                if (!special && visitor.Speech.Count == 0)
                    Warn("visitor " + visitor.Id + ": regular visitor has no speech, archetype lines are used");

                if (visitor.Chance < 0 || visitor.Chance > 100)
                    Warn("visitor " + visitor.Id + ": Chance is a percentage (0-100), clamping");

                if (visitor.BudgetMax < visitor.BudgetMin)
                    Warn("visitor " + visitor.Id + ": BudgetMax < BudgetMin, swapping");

                if (!string.IsNullOrEmpty(visitor.RepFaction))
                {
                    if (ContentDb.Faction(visitor.RepFaction) == null)
                        Warn("visitor " + visitor.Id + ": repFaction '" + visitor.RepFaction
                             + "' is not a mod faction");
                    if (visitor.RepPerValue <= 0)
                        Warn("visitor " + visitor.Id + ": repPerValue <= 0, reputation gain disabled");
                }

                foreach (VisitorStockDef stock in visitor.Stock)
                {
                    if (stock == null || string.IsNullOrEmpty(stock.Item))
                    {
                        Error("visitor " + visitor.Id + ": stock entry without item");
                        continue;
                    }

                    if (ContentDb.Item(stock.Item) == null && ContentDb.Machine(stock.Item) == null)
                        Warn("visitor " + visitor.Id + ": stock '" + stock.Item
                             + "' is not a mod item; assuming a vanilla id");
                    if (stock.Chance < 0 || stock.Chance > 100)
                        Warn("visitor " + visitor.Id + " stock " + stock.Item + ": Chance is 0-100");
                    if (stock.MaxChance < 0 || stock.MaxChance > 100)
                        Warn("visitor " + visitor.Id + " stock " + stock.Item + ": MaxChance is 0-100");
                    if (stock.CountMax > 0 && stock.CountMax < stock.CountMin)
                        Warn("visitor " + visitor.Id + " stock " + stock.Item + ": CountMax < CountMin");
                    if (stock.CountMin < 0 || stock.CountMax < 0 || stock.Count < 0)
                        Warn("visitor " + visitor.Id + " stock " + stock.Item + ": negative count");
                }

                if (!string.IsNullOrEmpty(visitor.Dialogue))
                {
                    NpcDef npc = ContentDb.Npc(visitor.Dialogue);
                    if (npc == null) Error("visitor " + visitor.Id + ": unknown dialogue npc '" + visitor.Dialogue + "'");
                    else if (string.IsNullOrEmpty(npc.Location) && npc.Nodes.Count == 0)
                        Error("visitor " + visitor.Id + ": dialogue npc '" + npc.Id + "' has no nodes");
                }

                if (string.IsNullOrEmpty(visitor.Dialogue) && string.IsNullOrEmpty(visitor.Name))
                    Warn("visitor " + visitor.Id + ": no name and no dialogue, it will look generic");
            }
        }

        private static void ValidateArchetypes()
        {
            foreach (ArchetypeDef archetype in ContentDb.Archetypes)
            {
                if (string.IsNullOrEmpty(archetype.Id))
                {
                    Error("archetype without 'id'");
                    continue;
                }

                if (VisitorFactory.IsVanillaArchetype(archetype.Id))
                    Warn("archetype " + archetype.Id + ": shadows the vanilla archetype of the same name");

                if (!VisitorFactory.IsVanillaArchetype(archetype.BasedOn))
                    Error("archetype " + archetype.Id + ": basedOn must be a vanilla archetype, got '"
                          + archetype.BasedOn + "'");

                if (archetype.BuyTags.Count == 0 && archetype.BuyIds.Count == 0)
                    Warn("archetype " + archetype.Id + ": no buyTags/buyIds, the baseline's buying rules apply");
            }
        }

        private static void ValidateLocations()
        {
            foreach (LocationDef location in ContentDb.Locations)
            {
                foreach (LocationActionDef action in location.Actions)
                {
                    if (!string.IsNullOrEmpty(action.Dialogue))
                    {
                        // Dialogue targets may be an NPC id (its entry node) or an NPC node.
                        bool known = ContentDb.Npc(action.Dialogue) != null || NpcHasNode(action.Dialogue);
                        if (!known) Error("location " + location.Id + ": unknown dialogue '" + action.Dialogue + "'");
                    }
                    if (!string.IsNullOrEmpty(action.Shop) && ContentDb.Shop(action.Shop) == null)
                        Error("location " + location.Id + ": unknown shop '" + action.Shop + "'");
                    if (!string.IsNullOrEmpty(action.Doc) && ContentDb.Doc(action.Doc) == null)
                        Error("location " + location.Id + ": unknown doc '" + action.Doc + "'");
                    if (!string.IsNullOrEmpty(action.Panel) && ContentDb.Panel(action.Panel) == null)
                        Error("location " + location.Id + ": unknown panel '" + action.Panel + "'");
                    if (string.IsNullOrEmpty(action.Label)) Warn("location " + location.Id + ": action without label");
                }
            }
        }

        private static bool NpcHasNode(string npcId)
        {
            foreach (NpcDef npc in ContentDb.Npcs)
                foreach (DialogueNodeDef node in npc.Nodes)
                    if (string.Equals(npc.Id + "." + node.Id, npcId, StringComparison.OrdinalIgnoreCase)) return true;
            return false;
        }

        private static void ValidateQuests()
        {
            foreach (QuestDef quest in ContentDb.Quests)
            {
                if (quest.Stages.Count == 0)
                    Error("quest " + quest.Id + ": no stages");

                for (int i = 0; i < quest.Stages.Count; i++)
                {
                    QuestStageDef stage = quest.Stages[i];
                    if (string.IsNullOrEmpty(stage.Text))
                        Warn("quest " + quest.Id + ": stage " + i + " has no text");
                }
            }
        }

        private static void ValidateShops()
        {
            foreach (ShopDef shop in ContentDb.Shops)
            {
                foreach (ShopEntryDef entry in shop.Items)
                    if (ContentDb.Item(entry.Item) == null)
                        Warn("shop " + shop.Id + ": '" + entry.Item + "' is not a mod item; assuming a vanilla id");
            }
        }

        private static void ValidateLoot()
        {
            foreach (LootDef table in ContentDb.Loot)
            {
                if (table.Entries.Count == 0) Warn("loot " + table.Table + ": no entries");
                foreach (LootEntryDef entry in table.Entries)
                    if (ContentDb.Item(entry.Item) == null)
                        Warn("loot " + table.Table + ": '" + entry.Item + "' is not a mod item; assuming a vanilla id");
            }
        }

        private static void ValidateTech()
        {
            var nodeIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var all = new List<TechNodeDef>();

            foreach (TechDef tree in ContentDb.Tech)
            {
                if (tree.Nodes.Count == 0) Warn("tech " + tree.Id + ": no nodes");

                foreach (TechNodeDef node in tree.Nodes)
                {
                    if (string.IsNullOrEmpty(node.Id))
                    {
                        Error("tech " + tree.Id + ": node without 'id'");
                        continue;
                    }

                    if (!nodeIds.Add(node.Id))
                        Error("tech " + tree.Id + ": duplicate node id '" + node.Id + "'");
                    if (node.Cost < 0) Warn("tech " + node.Id + ": negative Cost");
                    if (string.IsNullOrEmpty(node.Title)) Warn("tech " + node.Id + ": no Title");
                    if (!string.IsNullOrEmpty(node.RequireIf) && string.IsNullOrEmpty(node.RequireText))
                        Warn("tech " + node.Id + ": RequireIf without RequireText");

                    all.Add(node);
                }
            }

            foreach (TechNodeDef node in all)
            {
                foreach (string requirement in node.Requires)
                {
                    if (string.Equals(requirement, node.Id, StringComparison.OrdinalIgnoreCase))
                        Error("tech " + node.Id + ": requires itself");
                    else if (!nodeIds.Contains(requirement))
                        Error("tech " + node.Id + ": unknown requires '" + requirement + "'");
                }
            }
        }

        private static void Error(string message)
        {
            _errors++;
            Messages.Add("ERROR   " + message);
            Log.Error("content: " + message);
        }

        private static void Warn(string message)
        {
            _warnings++;
            Messages.Add("warning " + message);
            Log.Warn("content: " + message);
        }
    }
}