using System;

namespace Nikke
{
    /// <summary>
    /// Mod entry point.
    ///
    /// Boot order matters (verified against the game's ModLoader):
    ///
    ///   Init
    ///     Mod assets (sprites, CSV, sounds) are NOT loaded yet. Parse content,
    ///     register definitions whose callbacks run later (locations, events,
    ///     upgrades, scenarios) and subscribe to hooks. Never resolve text or
    ///     sprites here.
    ///
    ///   OnModItemDirectoryInit
    ///     Assets are loaded. Safe to build items and machines, which call
    ///     SetSpriteAndShapeFromMod and GetLocalized.
    ///
    ///   OnGameLoadedLate
    ///     A save is live: apply per-run defaults, repair counters.
    ///
    ///   OnHandlingNightlyServicesLate
    ///     Once per night: advance the calendar, let quests advance, cool heat.
    ///
    /// Everything is wrapped in Log.Guard: a broken content file degrades that
    /// one feature, it does not take the store down.
    /// </summary>
    public class NikkeMod : IMod
    {
        public void Init(ModManifest manifest)
        {
            try
            {
                Log.Bind(manifest);
                ModSettings.Init();
                Log.Verbose = ModSettings.VerboseLog;

                Log.Info("Nikke " + manifest.ModVersion + " initializing");

                ContentDb.Load();

                ModHook.OnModItemDirectoryInit += OnItemDirectoryInit;
                ModHook.OnModAssetsLoaded += OnModAssetsLoaded;
                ModHook.OnNewGameStarted += OnNewGameStarted;
                ModHook.OnGameLoadedLate += OnGameLoadedLate;
                ModHook.OnGenerateCustomerVeryEarly += OnGenerateCustomers;
                ModHook.OnHandlingNightlyServicesLate += OnNightlyServices;
                ModHook.OnShutterOpenedLate += OnShutterOpened;

                Log.Guard("locations", LocationSystem.Register);
                Log.Guard("events", EventSystem.Register);
                Log.Guard("scenarios", ScenarioSystem.Register);
                Log.Guard("visitors", VisitorSystem.Register);
                Log.Guard("tooltips", TooltipSystem.Register);
                Log.Guard("phone func", PhoneSystem.EnsureDialogFunc);

                // Research containers may not exist yet at Init; RegisterOnce retries
                // from the later hooks until the game accepts the nodes.
                Log.Guard("upgrades", UpgradeSystem.RegisterOnce);

                if (ModSettings.DebugTools) Log.Guard("debug tools", DevTools.Register);

                Log.Info("initialized");
            }
            catch (Exception ex)
            {
                Log.Error("init failed: " + ex);
            }
        }

        public void OnEnable() => Log.Info("enabled");

        public void OnDisable() => Log.Info("disabled");

        // ------------------------------------------------------------------
        // hooks
        // ------------------------------------------------------------------

        private static void OnItemDirectoryInit(ModItemDirectory directory)
        {
            Log.Guard("item directory init", () =>
            {
                ItemFactory.Register(directory);
                MachineFactory.Register(directory);
            });
        }

        private static void OnModAssetsLoaded(LoadedMod mod)
        {
            // Sprites and CSV are in; this is also a valid point for the research
            // tree if Init was too early for it.
            if (mod == null || !string.Equals(mod.Manifest?.ID, Ids.ModId, StringComparison.OrdinalIgnoreCase)) return;

            // LocalizationSettings only exists once assets are up, so "auto" language
            // detection has to run again here (it may have been a no-op during Init).
            Log.Guard("language", () => Loc.ApplyLanguage(ModSettings.Language));
            Log.Guard("custom types", Types.RegisterDisplayTypes);


            Log.Guard("day stats", DayStats.SyncAfterLoad);
            Log.Guard("phone contact", PhoneSystem.EnsureJinIfMet);
            Log.Guard("upgrades (assets loaded)", UpgradeSystem.RegisterOnce);
        }

        private static void OnNewGameStarted(string scenarioId)
        {
            Log.Guard("new game", () =>
            {
                PlayerState.ResetAll();
                FactionSystem.InitRun();
                Log.Guard("upgrades", UpgradeSystem.RegisterOnce);
                
                QuestSystem.Tick();
                Log.Info("new run started (scenario '" + scenarioId + "')");
            });
        }

        private static void OnGameLoadedLate()
        {
            Log.Guard("game loaded", () =>
            {
                FactionSystem.InitRun();
                Log.Guard("day stats", DayStats.SyncAfterLoad);
                Log.Guard("phone contact", PhoneSystem.EnsureJinIfMet);
                Log.Guard("upgrades", UpgradeSystem.RegisterOnce);
                
                QuestSystem.Tick();
                Log.Info("save loaded (day " + PlayerState.Day + ", night " + PlayerState.Night + ")");
            });
        }

        /// <summary>Each store opening starts a new day: rebase the day counters.</summary>
        private static void OnShutterOpened()
        {
            Log.Guard("day stats", DayStats.OnDayOpened);
            Log.Guard("phone contact", PhoneSystem.EnsureJinIfMet);
        }

        /// <summary>
        /// The first hook where the store, PlayerStore and the loaded phone book are
        /// definitely live. Repairs the mod's phone contact (its dialog function is
        /// a static mapping that is not serialized with the save).
        /// </summary>
        private static void OnGenerateCustomers(StoreClientManager manager)
        {
            Log.Guard("phone contact", PhoneSystem.EnsureJinIfMet);
        }

        private static void OnNightlyServices()
        {
            Log.Guard("nightly services", () =>
            {
                PlayerState.AddNight();

                // Heat cools off if the player keeps a low profile.
                if (PlayerState.Heat > 0 && PlayerState.Night % 3 == 0) PlayerState.AddHeat(-1);

                
                QuestSystem.Tick();
            });
        }
    }
}