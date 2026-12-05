namespace Nikke
{
    /// <summary>
    /// Every identifier this mod hands to the game lives here.
    ///
    /// Rules that keep saves and Workshop updates compatible:
    ///   * item / machine / location ids are permanent once published;
    ///   * an id doubles as the sprite key (Textures/Items/&lt;id&gt;.png) and as
    ///     the localization path segment (item.&lt;id&gt;.name);
    ///   * the "nk_" prefix avoids collisions with vanilla ids and other mods.
    /// </summary>
    internal static class Ids
    {
        // ---- identity ---------------------------------------------------------
        public const string ModId = "nikke";
        public const string DisplayName = "Nikke";
        public const string IdPrefix = "nk_";

        // ---- tags -------------------------------------------------------------
        public const string TagItem = "NIKKE_ITEM";
        public const string TagMachine = "NIKKE_MACHINE";

        // ---- save keys --------------------------------------------------------
        public const string KeyNight = "state.night";
        public const string KeyHeat = "state.heat";
        public const string KeyRep = "state.rep.";         // + faction id
        public const string KeyCounter = "state.counter."; // + counter name
        public const string KeyFlag = "state.flag.";       // + flag name
        public const string KeyQuest = "state.quest.";     // + quest id
        public const string KeyText = "state.text.";       // + string name
        public const string KeyLocVisits = "state.loc.";   // + location id + ".visits"

        // ---- UI window ids ---------------------------------------------------
        public const string WindowDialogue = "nk_dialogue";
        public const string WindowJournal = "nk_journal";
        public const string WindowShop = "nk_shop";
        public const string WindowDocument = "nk_document";
        public const string WindowToast = "nk_toast";
        public const string WindowSurface = "nk_surface";
        public const string WindowImage = "nk_image";
        public const string WindowTech = "nk_tech_tree";
        public const string WindowAnalyzer = "nk_ore_analyzer";
    }
}