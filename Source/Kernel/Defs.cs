using System.Collections.Generic;

namespace Nikke
{
    // =====================================================================
    // THE CONTENT FORMAT
    //
    // These plain classes ARE the JSON schema. Field names map to JSON keys
    // case-insensitively ("id", "Id", "ID" all work). Every list is created
    // eagerly so authors can omit optional blocks entirely.
    //
    // Docs/02-内容编写.md documents every field with a working example.
    // Adding a field here is safe: old JSON keeps parsing, missing values use
    // the C# default. Removing or renaming a field breaks published content,
    // so treat this file as a public API.
    // =====================================================================

    // ---------------------------------------------------------------------
    // items
    // ---------------------------------------------------------------------

    internal sealed class ItemDef
    {
        public string Id;
        public string Name;                 // fallback when the CSV is missing
        public string Desc;
        public string Flavor;

        public string Type = "MATERIAL";    // a TypeHelper constant name
        public List<string> ExtraTypes = new List<string>();
        public List<string> Tags = new List<string>();

        public long Value;
        public int Stack = 1;
        public int Contraband;              // 0 = legal, 1..4 = severity
        public bool Important;
        public bool NotForResale;
        public bool Unique;                 // only one may exist (story item)
        public bool Healing;                // clears wounds when activated

        /// <summary>Effects run when the item is activated in the inventory slot.</summary>
        public List<string> OnUse = new List<string>();

        /// <summary>
        /// Document id (Content/docs/*.json) opened when the item is activated -
        /// double-clicking it in a slot. A readable item is NOT consumed, so the
        /// same notebook can be read again and again. OnUse effects still run, but
        /// their usual "destroy after use" behaviour is skipped.
        /// </summary>
        public string Read;

        /// <summary>
        /// Paper sprite key (Textures/Paper/) shown full-size when activated -
        /// documents, business cards, photos. Does not consume the item.
        /// </summary>
        public string ShowImage;

        /// <summary>
        /// Optional module block: turns this item into a real machine module
        /// (MODULE_TAG + type tag + performance/efficiency/quality bonuses), so it
        /// can be inserted into any machine's module bay.
        /// </summary>
        public ModuleSpecDef Module;

        /// <summary>
        /// Marks a module whose stats are not fixed: it sums the
        /// <see cref="TranslatorSource"/> values of the code manuals touching it
        /// in the same module bay. Base stats stay whatever <see cref="Module"/>
        /// says (normally 0).
        /// </summary>
        public bool Translator;

        /// <summary>
        /// Marks an item as a code manual a <see cref="Translator"/> can read.
        /// Stored as item tags so the adjacency scan does not need a definition
        /// lookup; omit the block for ordinary manuals/materials.
        /// </summary>
        public TranslatorSourceDef TranslatorSource;

        /// <summary>
        /// Optional storage block: the item is a container. Double-clicking it opens
        /// a grid window that only accepts the listed items / tags.
        /// </summary>
        public StorageSpecDef Storage;

        /// <summary>
        /// Optional catalyst block: the item can be dropped into a smelter's
        /// catalyst grid. "Kind" must match one of the machine's smelter.catalysts
        /// tags; "Uses" is the number of nights it can work (0 = unlimited).
        /// </summary>
        public CatalystSpecDef Catalyst;

        /// <summary>
        /// Opens the ore composition analyzer window when activated (double click).
        /// The analyzer can read a carried cadmium item and any smelter in the base.
        /// </summary>
        public bool Analyzer;
    }

    internal sealed class StorageSpecDef
    {
        public int Width = 8;
        public int Height = 6;

        /// <summary>Allowed item ids (empty = no id restriction).</summary>
        public List<string> Items = new List<string>();

        /// <summary>Allowed item tags (empty = no tag restriction).</summary>
        public List<string> Tags = new List<string>();
    }

    internal sealed class ModuleSpecDef
    {
        /// <summary>Module type tag: UNIVERSAL (default), HYDROPONIC, ALARM, ...</summary>
        public string Type = "UNIVERSAL";

        public int Performance;
        public int Efficiency;
        public int Quality;
        public int Tier = 1;
    }

    /// <summary>
    /// What one code manual contributes to an adjacent translator. Values are
    /// percentage points and stack once per touching manual (the number of
    /// shared sides does not multiply the bonus).
    /// </summary>
    internal sealed class TranslatorSourceDef
    {
        public int Performance;
        public int Efficiency;
        public int Quality;
    }

    /// <summary>
    /// Turns an item into a furnace catalyst (smelter catalyst grid). The kind tag
    /// is what the machine's smelter.catalysts list matches on, so content can add
    /// a new catalyst without new C#.
    /// </summary>
    internal sealed class CatalystSpecDef
    {
        /// <summary>Catalyst kind tag, e.g. "nk_cat_crystal".</summary>
        public string Kind;

        /// <summary>Charges; 0 = unlimited.</summary>
        public int Uses;
    }

    // ---------------------------------------------------------------------
    // machines
    // ---------------------------------------------------------------------

    internal sealed class MachineDef
    {
        public string Id;
        public string Name;
        public string Desc;
        public string Flavor;

        public long Value = 500;
        public int Power = 6;
        public int Speed = 100;
        public int Progress = 300;
        public int InputWidth = 6;
        public int InputHeight = 4;
        public int OutputWidth = 6;
        public int OutputHeight = 3;
        public bool Modules = true;

        /// <summary>Idle sprite key (defaults to the machine id).</summary>
        public string Sprite;

        /// <summary>Sprite shown while a cycle is running (defaults to &lt;id&gt;_on).</summary>
        public string SpriteWorking;

        /// <summary>Sprite shown when a working machine lost power (defaults to &lt;id&gt;_broken).</summary>
        public string SpriteBroken;

        public List<ItemStackDef> Inputs = new List<ItemStackDef>();
        public List<ItemStackDef> Outputs = new List<ItemStackDef>();

        /// <summary>
        /// Optional multi-recipe mode machine. When non-empty, MachineFactory hands
        /// the definition to ModeMachineFactory: the window gets a mode selector,
        /// each mode has its own inputs/outputs and failure rolls, and production is
        /// locked to the mode it started with.
        /// </summary>
        public List<MachineModeDef> Modes = new List<MachineModeDef>();

        /// <summary>
        /// Optional internal essence storage machine (extract from rapture parts,
        /// synthesize core dust, upgrade capacity with ingots). Handled by
        /// EssenceMachineFactory.
        /// </summary>
        public EssenceDef Essence;

        /// <summary>
        /// Optional ore smelter (variable-composition ore, temperature, catalysts,
        /// purity-based results). Handled by SmelterMachineFactory.
        /// </summary>
        public SmelterDef Smelter;

        /// <summary>Global failure product when a mode does not override it.</summary>
        public ItemStackDef FailOutput;

        /// <summary>Extra failure chance (percent) per blackout cycle during one run.</summary>
        public int BlackoutPenalty = 15;

        /// <summary>Cap for the accumulated blackout penalty (percent).</summary>
        public int BlackoutPenaltyMax = 60;

        /// <summary>Upper clamp for any failure chance (percent).</summary>
        public int MaxFailChance = 95;

        /// <summary>Instructions shown in the note slot (falls back to a generated text).</summary>
        public string ManualName;
        public string ManualText;

        /// <summary>Effects fired once per finished cycle (after outputs spawn).</summary>
        public List<string> OnCraft = new List<string>();
    }

    internal sealed class MachineModeDef
    {
        public string Id;
        public string Label;

        public List<ItemStackDef> Inputs = new List<ItemStackDef>();
        public List<ItemStackDef> Outputs = new List<ItemStackDef>();

        /// <summary>Base failure chance in percent.</summary>
        public int BaseFailChance;

        /// <summary>Failure chance never drops below this (percent).</summary>
        public int MinFailChance;

        /// <summary>How much each point of module quality reduces the chance.</summary>
        public int QualityReduction = 1;

        /// <summary>Optional per-mode progress target (0 = MachineDef.Progress).</summary>
        public int Progress;

        /// <summary>Optional per-mode failure product; falls back to MachineDef.FailOutput.</summary>
        public ItemStackDef FailOutput;
    }

    /// <summary>
    /// Internal "essence" storage machine: extract from rapture parts into a capped
    /// tank, synthesize a finished item from the tank + a material, and upgrade the
    /// tank with an ingot. Implemented by EssenceMachineFactory.
    /// </summary>
    internal sealed class EssenceDef
    {
        public int Capacity = 200;
        public int MaxCapacity = 500;

        public string UpgradeItem = "metal_ingot";
        public int UpgradePerItem = 100;

        /// <summary>What can be broken down, and how much essence one unit yields.</summary>
        public List<EssenceExtractDef> Extract = new List<EssenceExtractDef>();

        /// <summary>Extraction per point of module quality: 100 quality / 400 = +25%.</summary>
        public int QualityScale = 400;

        public int SynthesizeCost = 40;
        public string SynthesizeMaterial;
        public string SynthesizeOutput;
        public int SynthesizeCount = 1;

        /// <summary>Optional synthesis progress target (0 = MachineDef.Progress).</summary>
        public int SynthesizeProgress;

        public string LabelExtract = "提取芯尘源质";
        public string LabelSynthesize = "合成芯尘";
    }

    internal sealed class EssenceExtractDef
    {
        public string Item;
        public int Amount = 50;

        /// <summary>Optional progress target for this item (0 = MachineDef.Progress).</summary>
        public int Progress;
    }

    // ---------------------------------------------------------------------
    // modular smelter (ore → metal)
    // ---------------------------------------------------------------------

    /// <summary>
    /// The modular smelter: charges of cadmium ore / slag plus optional ballast,
    /// refined over several nights at a chosen temperature. Impurities are removed
    /// by heat and by catalysts; the result depends on the final cadmium share.
    ///
    /// All numbers live here so balancing a furnace never means a rebuild.
    /// </summary>
    internal sealed class SmelterDef
    {
        public int CatalystWidth = 4;
        public int CatalystHeight = 6;

        /// <summary>A charge (one furnace load) must weigh this much.</summary>
        public int MinMassG = 5000;
        public int MaxMassG = 10000;

        /// <summary>Progress needed to finish; each night adds the temperature's progress.</summary>
        public int ProgressTarget = 10;

        /// <summary>Share of the gangue removed so far that flows back on a blackout.</summary>
        public int BlackoutGangueRefund = 20;

        /// <summary>Temperature settings; index 0 is the default selection.</summary>
        public List<SmelterTempDef> Temps = new List<SmelterTempDef>();

        public SmelterOreDef Ore = new SmelterOreDef();

        /// <summary>Item ids that can be charged (their tags carry the composition).</summary>
        public List<string> Smeltable = new List<string>();

        /// <summary>Items that only add weight (metal ballast), removed later by catalysts.</summary>
        public List<SmelterBallastDef> Ballast = new List<SmelterBallastDef>();

        public SmelterResultDef Result = new SmelterResultDef();

        public List<SmelterCatalystDef> Catalysts = new List<SmelterCatalystDef>();

        // value tuning (per kg; cadmium-based for ore and ingots)
        public int OreValuePerKgCd = 500;
        public int IngotValuePerKgCd = 1200;
        public int SlagValuePerKg = 10;
        public int WasteValue = 2;
    }

    internal sealed class SmelterTempDef
    {
        public string Id;
        public string Label;

        /// <summary>Power drawn per night at this temperature.</summary>
        public int Power = 45;

        /// <summary>Progress added per night.</summary>
        public int Progress = 2;

        /// <summary>Percent of the remaining gangue removed per night by heat alone.</summary>
        public int Gangue = 15;
    }

    /// <summary>One physical size class of ore / slag / ingot (mass in grams).</summary>
    internal sealed class SmelterSizeDef
    {
        public int Width = 1;
        public int Height = 1;

        /// <summary>Fixed mass for generated ore (grams).</summary>
        public int MassG = 1000;

        /// <summary>Upper mass bound when choosing a size for a smelting result.</summary>
        public int MaxMassG;
    }

    internal sealed class SmelterOreDef
    {
        public string Item;
        public int ContentMin = 5;
        public int ContentMax = 75;

        /// <summary>Impurity split (percent of the non-cadmium mass).</summary>
        public int Gangue = 70;
        public int Sulfide = 20;
        public int Radio = 3;
        public int Precious = 7;

        public List<SmelterSizeDef> Sizes = new List<SmelterSizeDef>();

        /// <summary>Content thresholds, best first: 优质 / 准优质 / 良品 / 低劣.</summary>
        public List<SmelterGradeDef> Grades = new List<SmelterGradeDef>();
    }

    internal sealed class SmelterBallastDef
    {
        public string Item;
        public int MassG = 1000;
    }

    internal sealed class SmelterResultDef
    {
        public string Ingot;
        public string Slag;
        public string Waste;

        /// <summary>Cadmium share (percent) needed for an ingot / for slag.</summary>
        public int IngotMin = 85;
        public int SlagMin = 25;

        /// <summary>Mass → item size (MaxMassG upper bounds, ascending).</summary>
        public List<SmelterSizeDef> Sizes = new List<SmelterSizeDef>();

        /// <summary>Purity thresholds for ingot grades, best first.</summary>
        public List<SmelterGradeDef> Grades = new List<SmelterGradeDef>();
    }

    internal sealed class SmelterGradeDef
    {
        public string Label;
        public int Min;
    }

    internal sealed class SmelterCatalystDef
    {
        public string Tag;

        /// <summary>gangue / sulfide / metal / purity.</summary>
        public string Mode;

        /// <summary>Effect per temperature, same order as SmelterDef.Temps (percent).</summary>
        public List<int> Values = new List<int>();

        /// <summary>One-line explanation shown on the catalyst item while it is in the grid.</summary>
        public string Text;

        public int ValueAt(int index)
        {
            if (Values == null || Values.Count == 0) return 0;
            if (index < 0) index = 0;
            if (index >= Values.Count) index = Values.Count - 1;
            return Values[index];
        }
    }

    internal sealed class ItemStackDef
    {
        public string Item;
        public int Count = 1;
    }

    /// <summary>One stack of goods a selling visitor puts on the outside counter.</summary>
    internal sealed class VisitorStockDef
    {
        public string Item;
        public int Count = 1;

        /// <summary>Random count range, inclusive; used when CountMax > 0.</summary>
        public int CountMin;
        public int CountMax;

        /// <summary>Base chance (0..100) that this visitor brings the item on a visit.</summary>
        public int Chance = 100;

        /// <summary>Added chance per previous visit of this same visitor.</summary>
        public int ChancePerVisit;

        /// <summary>Added chance per point of the visitor's RepFaction standing.</summary>
        public int ChancePerRep;

        /// <summary>Added chance per 100 credits this visitor has earned from selling.</summary>
        public int ChancePerEarned;

        /// <summary>Extra chance while ChanceIf holds.</summary>
        public string ChanceIf;
        public int ChanceBonus;

        /// <summary>Upper clamp for the rolled chance (0 = 100).</summary>
        public int MaxChance = 100;

        /// <summary>Once it has been bought, this entry never appears again.</summary>
        public bool Once;

        /// <summary>Multiplier applied to the item's unitValue (0.1 = 一折).</summary>
        public float PriceFactor = 1f;
    }

    // ---------------------------------------------------------------------
    // people / places
    // ---------------------------------------------------------------------

    internal sealed class NpcDef
    {
        public string Id;
        public string Name;
        public string Title;                // shown under the name
        public string Location;             // night location id; EMPTY = daytime-only NPC
        public string Entry = "intro";
        public string If;                   // optional: only visible when true

        /// <summary>Items this person always has for sale (opens the shop window).</summary>
        public string Shop;

        public List<DialogueNodeDef> Nodes = new List<DialogueNodeDef>();
    }

    // ---------------------------------------------------------------------
    // daytime visitors
    // ---------------------------------------------------------------------

    /// <summary>
    /// A custom customer identity ("阵营身份"): Nikke troops, a faction of your own,
    /// a guild of couriers. The game only ships ten hard-coded archetypes
    /// (StoreClientFactionSetup.Init*), so this lets content describe a new one
    /// without C#: pick a vanilla archetype as the engine baseline, then override
    /// the faction string, tags, buying rules, price modifiers and bubble colour.
    ///
    /// Visitors point at it with "basedOn": "&lt;archetype id&gt;".
    /// </summary>
    internal sealed class ArchetypeDef
    {
        public string Id;

        /// <summary>Human label, used by logs/tooling (not shown in game).</summary>
        public string Name;

        /// <summary>
        /// Vanilla archetype to build on: scav|worker|lower|upper|security|tourist|
        /// rev|blackmarket|church|cartel. Keeps faction tags and engine expectations
        /// sane while the overrides below take over the parts that matter.
        /// </summary>
        public string BasedOn = "lower";

        /// <summary>
        /// Engine faction id. Empty = keep the baseline's (FACTION_LOWER_LEVEL for
        /// "lower"). A custom id (FACTION_NIKKE) is safe: the vanilla reputation
        /// tracker simply ignores factions it does not know.
        /// </summary>
        public string Faction;

        /// <summary>Extra tags, e.g. NIKKE, SPEAKS_INFORMAL, SPEAKS_FORMAL.</summary>
        public List<string> Tags = new List<string>();

        /// <summary>Default buying filter; a visitor's own buyTags/buyIds still win.</summary>
        public List<string> BuyTags = new List<string>();
        public List<string> BuyIds = new List<string>();

        /// <summary>
        /// Value of the vanilla "discount" item feature attached to whatever this
        /// client is buying (0 = no change). The base game only reads this one; the
        /// sign and magnitude are the feature's own convention, so test with small values.
        /// </summary>
        public int BuyPriceModifier;
        /// <summary>
        /// Reserved: the base game declares this field but has no reader for it
        /// (verified against the assembly), so it currently changes nothing.
        /// </summary>
        public int SellPriceModifier;

        /// <summary>Optional bubble tint, e.g. "#7fd4ff".</summary>
        public string BubbleColor;
    }

    /// <summary>
    /// A customer who walks into the store during business hours. Unlike an
    /// NpcDef (a night-location fixture), a visitor is a real StoreClient: the
    /// game gives it a body, a budget and the normal trade interaction, and the
    /// framework adds a conversation.
    ///
    /// "basedOn" picks a vanilla client archetype so the visitor behaves sanely
    /// (what it buys, how it haggles, which sounds it makes). "dialogue" points at
    /// an NpcDef whose tree opens when the visitor reaches the counter.
    /// </summary>
    internal sealed class VisitorDef
    {
        public string Id;
        public string Name;                 // display name fallback
        public string BasedOn = "lower";    // scav|worker|lower|upper|security|tourist|rev|blackmarket|church|cartel
        public string Intent = "buy";       // buy|sell|sellNoBuy|dialogue|barter|wholesale

        /// <summary>
        /// "regular" = an ordinary shopper: it talks AT you through the game's own
        /// one-way speech (goods, motives), never opens a conversation window.
        /// "special" = a story customer: the framework opens its branching dialogue.
        /// Empty means "special when a dialogue is set, regular otherwise".
        /// </summary>
        public string Kind;

        public string Dialogue;             // special: NpcDef id opened on arrival

        /// <summary>
        /// How a special visitor's dialogue is drawn:
        ///   "bubbles" (default) = the game's own speech bubbles, choices underneath
        ///                         the customer's bubble - keeps the portrait and
        ///                         both counters visible.
        ///   "window"            = the framework's 720x600 window (night-NPC look).
        /// Regular visitors ignore this; their one-way lines are always bubbles.
        /// </summary>
        public string Ui;

        /// <summary>
        /// regular: optional custom one-way lines (localization keys or plain text).
        /// Empty = keep the archetype's own speech, which already introduces goods.
        /// </summary>
        public List<string> Speech = new List<string>();

        public string Sprite;               // sprite key; defaults to the visitor id

        /// <summary>
        /// "center" (default, what the mod loader produces) or "bottom" (feet on the
        /// ground). Vanilla customer sprites may use a bottom pivot; the debug action
        /// "dump customer sprites" prints the real pivot.
        /// </summary>
        public string Pivot = "center";

        /// <summary>World-size multiplier for the counter sprite (1 = as authored).</summary>
        public float Scale = 1f;

        /// <summary>
        /// Normalised pivot Y (0 = bottom, 1 = top); -1 = use Pivot instead.
        /// Put it on the head row to enlarge downward while the head stays put:
        /// pivotY = (canvasHeight - headY) / canvasHeight.
        /// </summary>
        public float PivotY = -1f;
        public bool FirstOfDay;             // jump the queue and arrive before anyone else

        /// <summary>
        /// Upper-body portrait shown in the counter dialogue. Defaults to
        /// "&lt;id&gt;_portrait"; the walking sprite stays the full-body &lt;id&gt;.png.
        /// Vanilla clients use a dialogue portrait, which is why a full-body walk
        /// sprite looks wrong at the counter.
        /// </summary>
        public string Portrait;

        public string If;                   // spawn condition
        public int Chance = 100;            // percent, rolled once per day
        public int MinDay;                  // earliest absolute day (StoreStation.GetDayCounter)
        public int CooldownDays;            // 0 = can return every day
        public bool Once;                   // never again after the first visit

        /// <summary>
        /// Run-relative schedule, for "arrives on day 2, then every 2 days".
        /// Night 0 is the first night after this mod started counting. 0 = unused.
        /// Coexists with MinDay/CooldownDays; both must pass.
        /// </summary>
        public int StartNight;
        public int EveryNights;

        public int BudgetMin = 200;
        public int BudgetMax = 200;

        /// <summary>
        /// Wholesale discount as a NEGATIVE percentage (-90 = pay 10%, i.e. 一折). 0 = no
        /// wholesale. This is the vanilla mechanic: the negotiation panel shows
        /// "批发优惠: N%" and an "accept wholesale" button that buys every item the
        /// visitor put on the counter in one go.
        /// </summary>
        public int WholesaleDiscount;

        /// <summary>
        /// Effects run when a regular visitor's one-way speech ends. Use it to open
        /// a shop after the greeting, e.g. "open:shop,nk_my_shop".
        /// </summary>
        public List<string> OnSpeechEnd = new List<string>();

        /// <summary>
        /// Goods a SELLING visitor brings. They are placed on the FRONT counter
        /// (outside, the customer's side) as non-owned items, which is exactly what
        /// the vanilla negotiation UI lists for a "selling" client. The counter's
        /// grid limits how much fits, so count is capped by shape, not by the table.
        ///
        /// PriceFactor scales each item's unitValue: 0.1 = one tenth (一折).
        /// </summary>
        public List<VisitorStockDef> Stock = new List<VisitorStockDef>();

        /// <summary>Restrict what this visitor will buy. Empty = archetype default.</summary>
        public List<string> BuyTags = new List<string>();
        public List<string> BuyIds = new List<string>();

        /// <summary>
        /// Faction that gains standing when this visitor buys from the player
        /// (e.g. "nk_black_queen"). Empty = no reputation change.
        /// </summary>
        public string RepFaction;

        /// <summary>Credits of sold goods per +1 standing (100 = one point per 100).</summary>
        public int RepPerValue = 100;

        public bool Dismissable = true;

        /// <summary>
        /// Item ids this visitor refuses to buy when the player puts them on the
        /// selling counter (e.g. the customer will not buy back a gift). While such
        /// an item stays on the counter the trade stays blocked and the visitor says
        /// <see cref="RefuseSaleText"/>; putting the item back unblocks it.
        /// </summary>
        public List<string> RefuseSaleIds = new List<string>();

        /// <summary>Same rule, matched against item tags instead of ids.</summary>
        public List<string> RefuseSaleTags = new List<string>();

        /// <summary>
        /// Refuse by game item type (e.g. "MODULE"). Combined with
        /// RefuseSaleUnlessTags: a module carrying "nk_module" is exempt, so the
        /// customer only takes her own advanced modules and turns down old ones.
        /// </summary>
        public List<string> RefuseSaleTypes = new List<string>();

        /// <summary>Tags that exempt an item from RefuseSaleTypes.</summary>
        public List<string> RefuseSaleUnlessTags = new List<string>();

        /// <summary>Item ids that also exempt from RefuseSaleTypes (old saves lack new tags).</summary>
        public List<string> RefuseSaleUnlessIds = new List<string>();

        /// <summary>Localization key (or raw text) shown when a refused item is offered.</summary>
        public string RefuseSaleText;

        /// <summary>
        /// Optional condition for the refusal: it only applies while this is true.
        /// Use it when the customer should refuse only after a specific event, e.g.
        /// "flag:nk_ow_picked_a" - nothing was handed over on the other branch.
        /// </summary>
        public string RefuseSaleIf;

        public List<string> OnArrive = new List<string>();
        public List<string> OnLeave = new List<string>();
    }

    internal sealed class DialogueNodeDef
    {
        public string Id;
        public string Text;
        public List<string> If = new List<string>();
        public List<string> OnEnter = new List<string>();
        public List<DialogueChoiceDef> Choices = new List<DialogueChoiceDef>();

        /// <summary>
        /// Bubble mode only: when this is a terminal node (no choices), the visitor
        /// walks out right after the line instead of waiting to be dismissed. Use it
        /// on the last line of a "they came, said their piece, left" visit.
        /// </summary>
        public bool Leave;
    }

    internal sealed class DialogueChoiceDef
    {
        public string Text;
        public string Next;                 // null/empty = close the window
        public List<string> If = new List<string>();
        public List<string> Effects = new List<string>();
        public bool Once;                   // hide after being chosen once
        public int Price;                   // > 0: charges credits first

        /// <summary>
        /// Stable identity for the "Once" flag. Defaults to the choice's index,
        /// which shifts when you reorder choices - set it for content you may
        /// edit after release so a save keeps hiding the right line.
        /// </summary>
        public string Key;
    }

    internal sealed class LocationDef
    {
        public string Id;
        public string Name;
        public string Header;
        public string Desc;

        public List<string> DiscoverIf = new List<string>();  // empty = always
        public List<string> AvailableIf = new List<string>();
        public List<string> OnArrive = new List<string>();
        public List<string> OnLeave = new List<string>();

        /// <summary>
        /// Condition for actually getting inside. When it fails, arriving still shows
        /// the location panel, but with <see cref="EnterBlockedText"/> and nothing else
        /// (only the game's Return button). Empty = always allowed.
        /// </summary>
        public string EnterIf;

        /// <summary>Localization key (or raw text) shown when <see cref="EnterIf"/> fails.</summary>
        public string EnterBlockedText;

        /// <summary>
        /// Optional surface-scavenging block. When present the location panel gets
        /// destination buttons and a Search action instead of the generic action list.
        /// </summary>
        public ScavengeDef Scavenge;

        public string Ambience;             // optional Sounds/ key

        /// <summary>
        /// Stage background. Bare key resolves to this mod's Textures/Paper/&lt;key&gt;.png
        /// (the framework prefixes "nikke:"); a key containing ':' is used verbatim.
        /// Leave empty to keep the vanilla black stage.
        /// </summary>
        public string Background;

        /// <summary>
        /// Thumbnail shown on the night-map travel card. Bare key resolves to this
        /// mod's Textures/Paper/&lt;key&gt;. Leave empty to fall back to Background,
        /// which works but is a full-screen image squeezed into the card.
        /// </summary>
        public string Image;

        public List<LocationActionDef> Actions = new List<LocationActionDef>();
    }

    internal sealed class LocationActionDef
    {
        public string Label;
        public string If;                   // single condition string
        public int Price;                   // 0 = free
        public string Shop;                 // open a shop instead of running effects
        public string Dialogue;             // open a dialogue instead
        public string Doc;                  // open a readable document
        public string Panel;                // open a custom panel (PanelDef)
        public List<string> Effects = new List<string>();
    }

    // ---------------------------------------------------------------------
    // narrative systems
    // ---------------------------------------------------------------------

    internal sealed class QuestDef
    {
        public string Id;
        public string Title;
        public string Summary;
        public List<QuestStageDef> Stages = new List<QuestStageDef>();
    }

    internal sealed class QuestStageDef
    {
        public string Text;
        public string If;                   // completion condition; empty = manual
        public List<string> Objectives = new List<string>();
        public List<string> OnEnter = new List<string>();
    }

    internal sealed class CodexDef
    {
        public string Id;
        public string Category = "World";
        public string Title;
        public string Body;
        public string Unlock = "always";
        public int Order;
    }

    internal sealed class DocDef
    {
        public string Id;
        public string Title;
        public string Subtitle;
        public string Body;                 // "\\n" for line breaks
        /// <summary>Optional .md next to this doc JSON; loaded at startup and used as Body.</summary>
        public string BodyFile;
        public string Footer;
        public string Unlock = "always";
    }

    // ---------------------------------------------------------------------
    // economy / progression
    // ---------------------------------------------------------------------

    internal sealed class ShopDef
    {
        public string Id;
        public string Title;
        public string Desc;
        public float Markup = 1.2f;

        /// <summary>What the shop buys from the player: a Loot-table style tag filter.</summary>
        public List<string> BuysTags = new List<string>();
        public float SellRate = 0.5f;

        public List<ShopEntryDef> Items = new List<ShopEntryDef>();
    }

    internal sealed class ShopEntryDef
    {
        public string Item;
        public int Price;                   // 0 = derive from unitValue * markup
        public int Stock = -1;              // -1 = unlimited
    }

    internal sealed class EventDef
    {
        public string Id;
        public string Location;
        public string Title;
        public string Desc;
        public int Duration = 1;
        public float Chance = 10f;
        public string Tone = "Mixed";       // Good | Bad | Mixed
        public string If;
        public List<string> OnStart = new List<string>();
        public List<string> OnEnd = new List<string>();
        public List<EventModifierDef> Modifiers = new List<EventModifierDef>();
        public bool ClosesLocation;
    }

    internal sealed class EventModifierDef
    {
        public string Text;
        public string Key = "price";
        public float Value;
        public string Polarity = "Bad";     // Neutral | Good | Bad
    }

    internal sealed class LootDef
    {
        public string Table;
        public List<LootEntryDef> Entries = new List<LootEntryDef>();
    }

    internal sealed class LootEntryDef
    {
        public string Item;
        public float Weight = 1f;
        public int Count = 1;
    }

    internal sealed class UpgradeDef
    {
        public string Id;
        public int Cost;
        public string Title;
        public string Subtitle;
        public string Desc;
        public string Tab = "Nikke";
        public string Icon;
        public List<string> Prerequisites = new List<string>();
        public int Cooldown;
        public bool Recommended;
        public List<string> OnUnlock = new List<string>();
    }

    /// <summary>
    /// A mod-owned research tree (Content/tech/*.json).
    ///
    /// This is deliberately separate from <see cref="UpgradeDef"/>: that one
    /// registers into the vanilla 王尔德 network, whose window shows and spends
    /// the vanilla wild-favor currency. Our tree has its own window, its own
    /// favor counter (state.counter.favor) and its own unlock flags, so it never
    /// touches the vanilla progression or its lore.
    /// </summary>
    internal sealed class TechDef
    {
        public string Id;
        public string Title;
        public string Subtitle;
        public string Desc;
        public string Icon;

        /// <summary>
        /// Optional layout: tabs -> sections -> nodes. Empty = legacy layout
        /// (one "基础" tab, one section per node category, first one featured).
        /// </summary>
        public List<TechTabDef> Tabs = new List<TechTabDef>();

        public List<TechNodeDef> Nodes = new List<TechNodeDef>();
    }

    /// <summary>
    /// One tab in the custom tech window. A tab is a top-level view (the
    /// vanilla "基础"); its sections are the category plates under it.
    /// </summary>
    internal sealed class TechTabDef
    {
        public string Id;
        public string Title;
        public List<TechSectionDef> Sections = new List<TechSectionDef>();
    }

    /// <summary>
    /// One plate inside a tab. "featured" spans the full width (the vanilla
    /// "推荐" row); "compact" is a fixed-width multi-column plate that packs
    /// side by side with other compact plates.
    /// </summary>
    internal sealed class TechSectionDef
    {
        public string Id;
        public string Title;

        /// <summary>"featured" or "compact".</summary>
        public string Style = "compact";

        /// <summary>0 = auto (featured: fill width; compact: 3).</summary>
        public int Columns;

        /// <summary>Select every node in this category when Nodes is empty.</summary>
        public string Category;

        /// <summary>Optional hex tint for the plate background, e.g. "#2a2438".</summary>
        public string Tint;

        /// <summary>Explicit node ids, in display order. Takes priority over Category.</summary>
        public List<string> Nodes = new List<string>();
    }

    internal sealed class TechNodeDef
    {
        public string Id;

        /// <summary>Group header in the window ("电梯", "通讯", ...).</summary>
        public string Category = "默认";

        public string Title;
        public string Subtitle;
        public string Desc;

        /// <summary>Sprite key: Textures/Paper/&lt;key&gt;.png or Textures/Items/&lt;key&gt;.png.</summary>
        public string Icon;

        /// <summary>Total price; paid from our favor first, then credits (like the vanilla window).</summary>
        public int Cost;

        /// <summary>Sort key inside a category (lower first; ties keep file order).</summary>
        public int Order;

        public bool Recommended;

        /// <summary>Node ids that must be unlocked first.</summary>
        public List<string> Requires = new List<string>();

        /// <summary>
        /// Extra condition that must hold before the node can be bought (e.g.
        /// "rep:nk_black_queen>=30"). Empty = no extra gate.
        /// </summary>
        public string RequireIf;

        /// <summary>Player-facing text for RequireIf; defaults to a generic message.</summary>
        public string RequireText;

        /// <summary>Effects run once, when the node is bought.</summary>
        public List<string> Effects = new List<string>();
    }

    internal sealed class ScenarioDef
    {
        public string Id;
        public string Title;
        public string Desc;
        public string Tag;
        public string TagTone = "Positive";
        public string Icon;
        public bool SkipIntro;
        public List<string> StartWith = new List<string>();
        public List<string> OnStart = new List<string>();
    }

    internal sealed class PerkDef
    {
        public string Id;
        public string Name;
        public string Desc;
        public int Cost = 1;
        public string Type = "POSITIVE";    // POSITIVE | NEGATIVE | NEUTRAL
        public string Icon;
        public List<string> Incompatible = new List<string>();
        public int ExtraSlots;
        public bool MindEditable = true;
    }

    internal sealed class FactionDef
    {
        public string Id;
        public string Name;
        public string Desc;
        public int Start;                   // starting standing, default 0
        public string Color;                // optional hex, reserved for UI
    }

    // ---------------------------------------------------------------------
    // surface scavenging
    // ---------------------------------------------------------------------

    /// <summary>
    /// Destinations the player can scavenge after taking the elevator up, plus the
    /// stamina/danger rules shared by all of them.
    /// </summary>

    internal sealed class ScavengeDef
    {
        /// <summary>Searches allowed per day (resets when the day changes).</summary>
        public int Attempts = 6;

        /// <summary>Injury chance (percent) on the first search of the day.</summary>
        public int InjuryChance = 10;

        /// <summary>Added to the injury chance for each search already done today.</summary>
        public int InjuryChancePerUse = 7;

        /// <summary>Percent of injuries that are major instead of minor.</summary>
        public int MajorInjuryShare = 20;

        public List<ScavengeDestinationDef> Destinations = new List<ScavengeDestinationDef>();
    }

    internal sealed class ScavengeDestinationDef
    {
        public string Id;
        public string Label;

        /// <summary>Paper sprite key (Textures/Paper/) used as the stage background.</summary>
        public string Background;

        /// <summary>Paper sprite key for the elevator travel card.</summary>
        public string Thumb;

        /// <summary>Short hover description shown on the destination card.</summary>
        public string Desc;

        /// <summary>Locked destinations are listed but cannot be entered yet.</summary>
        public bool Locked;

        /// <summary>Optional condition that unlocks the destination (false = locked).</summary>
        public string UnlockIf;

        /// <summary>Message templates; {where} {item} {count} are replaced.</summary>
        public string FindText = "在{where}发现了{item}×{count}";
        public string NothingText = "什么也没有找到。";

        /// <summary>Percent chance a search finds nothing (rolled after injuries).</summary>
        public int NothingChance = 25;

        public List<ScavengeLootDef> Loot = new List<ScavengeLootDef>();
    }

    internal sealed class ScavengeLootDef
    {
        public string Item;
        public int Weight = 10;
        public int Min = 1;
        public int Max = 1;
    }

    // ---------------------------------------------------------------------
    // declarative panels
    // ---------------------------------------------------------------------

    /// <summary>
    /// Optional fully data-driven window. Use it for simple read-only screens
    /// (price boards, ledgers, dossiers); write a C# window when you need
    /// behaviour that JSON cannot express. Both can coexist.
    /// </summary>
    internal sealed class PanelDef
    {
        public string Id;
        public string Title;
        public string Subtitle;
        public string If;                   // whole panel visible only when true
        public float Width = 620f;
        public float Height = 520f;
        public List<PanelRowDef> Rows = new List<PanelRowDef>();
    }

    internal sealed class PanelRowDef
    {
        /// <summary>text | header | label | button | bar | sep | item</summary>
        public string Kind = "label";
        public string Text;
        public string If;
        public string Effect;               // button: effect string to run
        public string Item;                 // item row: item id
        public float Value = -1f;           // bar: 0..1 (negative = derive from Text)
        public string Condition;            // bar: condition to evaluate as a ratio
    }
}