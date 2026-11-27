using System;

namespace Nikke
{
    /// <summary>
    /// Content/upgrades/*.json -> the game's research tree. This is the
    /// progression spine for machines: cheap entry nodes, gated later ones, and
    /// every node can run effects on unlock (reveal a location, grant an item,
    /// set a flag that a dialogue or a machine checks).
    /// </summary>
    internal static class UpgradeSystem
    {
        public const string Tab = "Nikke";

        private static bool _registered;
        private static bool _retryLogged;

        /// <summary>
        /// Registers the research nodes once per process, but only counts the
        /// attempt as done when at least one node was accepted.
        ///
        /// Why: the game's NetworkUpgrade containers are built at different points
        /// than mod Init, and registering too early throws a NullReferenceException
        /// (the node then silently never appears). Init / assets-loaded / save-loaded
        /// all call this, so whichever point is late enough wins.
        ///
        /// Logging stays quiet on purpose: with no Content/upgrades/*.json there is
        /// nothing to wait for, so the retry loop is pointless and every hook used
        /// to print "0 / 0 research upgrades registered" plus a warning. The
        /// failure warning is also printed once, not once per hook.
        /// </summary>
        public static void RegisterOnce()
        {
            if (_registered) return;

            if (ContentDb.Upgrades.Count == 0)
            {
                Log.Debug("no research upgrades in content; research registration skipped");
                _registered = true;
                return;
            }

            if (Register())
            {
                _registered = true;
                return;
            }

            if (_retryLogged)
            {
                Log.Debug("research upgrades still not accepted; retrying on the next hook");
                return;
            }

            _retryLogged = true;
            Log.Warn("research upgrades not accepted yet; will retry on the next hook");
        }

        /// <summary>Returns true when at least one node registered successfully.</summary>
        public static bool Register()
        {
            int accepted = 0;

            // A tab of our own keeps the chapter's research out of the vanilla
            // trees. The label is localized so it reads correctly in any locale.
            try
            {
                ModHelper.SetNetworkTabLabel(Tab, () => Loc.Ui("research.tab", "Nikke"));
            }
            catch (Exception ex)
            {
                Log.Warn("research tab label: " + ex.Message);
            }

            foreach (UpgradeDef def in ContentDb.Upgrades)
            {
                UpgradeDef captured = def;
                try
                {
                    ModHelper.AddNetworkUpgrade(
                        Ids.ModId,
                        captured.Id,
                        Math.Max(0, captured.Cost),
                        // Localization is NOT loaded yet during Init, so anything read
                        // eagerly here would freeze as the fallback text. The subtitle
                        // therefore goes through the lazy subtitleLabel callback.
                        null,
                        () => Loc.Or("upgrade." + captured.Id + ".title", captured.Title),
                        () => Text.Expand(Loc.Or("upgrade." + captured.Id + ".desc", captured.Desc)),
                        () => Log.Guard("upgrade unlock " + captured.Id, () => Effects.Run(captured.OnUnlock)),
                        string.IsNullOrEmpty(captured.Tab) ? Tab : captured.Tab,
                        captured.Icon ?? "",
                        captured.Prerequisites.ToArray(),
                        Math.Max(0, captured.Cooldown),
                        () => Loc.Or("upgrade." + captured.Id + ".subtitle", captured.Subtitle ?? ""),
                        null,
                        captured.Recommended);
                    accepted++;
                }
                catch (Exception ex)
                {
                    Log.Error("register upgrade " + captured.Id + ": " + ex.Message);
                }
            }

            string summary = accepted + " / " + ContentDb.Upgrades.Count + " research upgrades registered";
            if (accepted > 0) Log.Info(summary);
            else Log.Debug(summary);
            return accepted > 0;
        }

        public static bool Unlocked(string id) => Game.UpgradeUnlocked(id);
    }

    /// <summary>
    /// Starting scenarios and perks: alternative openings for the chapter. A
    /// scenario can grant starting items and run effects when a run begins, which
    /// is how a large mod makes "start elsewhere" possible without
    /// touching the vanilla new-game flow.
    /// </summary>
    internal static class ScenarioSystem
    {
        public static void Register()
        {
            foreach (ScenarioDef def in ContentDb.Scenarios)
            {
                ScenarioDef captured = def;
                try
                {
                    Func<string>[] startWith = new Func<string>[captured.StartWith.Count];
                    for (int i = 0; i < startWith.Length; i++)
                    {
                        string itemId = captured.StartWith[i];
                        startWith[i] = () => itemId;
                    }

                    ModHelper.AddStartingScenario(
                        Ids.ModId,
                        captured.Id,
                        () => Loc.Or("scenario." + captured.Id + ".title", captured.Title),
                        () => Text.Expand(Loc.Or("scenario." + captured.Id + ".desc", captured.Desc)),
                        startWith,
                        () => Log.Guard("scenario start " + captured.Id, () =>
                        {
                            foreach (string itemId in captured.StartWith) Inventory.Give(itemId, 1);
                            Effects.Run(captured.OnStart);
                        }),
                        captured.Icon ?? "",
                        string.IsNullOrEmpty(captured.Tag)
                            ? null
                            : (Func<string>)(() => Loc.Or("scenario." + captured.Id + ".tag", captured.Tag)),
                        Tone(captured.TagTone),
                        captured.SkipIntro,
                        false);
                }
                catch (Exception ex)
                {
                    Log.Error("register scenario " + captured.Id + ": " + ex.Message);
                }
            }

            foreach (PerkDef def in ContentDb.Perks)
            {
                PerkDef captured = def;
                try
                {
                    ModHelper.AddStartingPerk(
                        Ids.ModId,
                        captured.Id,
                        Math.Max(0, captured.Cost),
                        PerkType(captured.Type),
                        () => Loc.Or("perk." + captured.Id + ".name", captured.Name),
                        () => Text.Expand(Loc.Or("perk." + captured.Id + ".desc", captured.Desc)),
                        captured.Icon ?? "",
                        captured.Incompatible.ToArray(),
                        captured.ExtraSlots,
                        captured.MindEditable);
                }
                catch (Exception ex)
                {
                    Log.Error("register perk " + captured.Id + ": " + ex.Message);
                }
            }

            Log.Info(ContentDb.Scenarios.Count + " scenarios, " + ContentDb.Perks.Count + " perks registered");
        }

        private static StartingScenario.TagTone Tone(string tone)
        {
            switch ((tone ?? "").ToLowerInvariant())
            {
                case "danger": return StartingScenario.TagTone.Danger;
                case "warning": return StartingScenario.TagTone.Warning;
                default: return StartingScenario.TagTone.Positive;
            }
        }

        private static StartingPerk.StartingPerkType PerkType(string type)
        {
            switch ((type ?? "").ToUpperInvariant())
            {
                case "NEGATIVE": return StartingPerk.StartingPerkType.NEGATIVE;
                case "NEUTRAL": return StartingPerk.StartingPerkType.NEUTRAL;
                default: return StartingPerk.StartingPerkType.POSITIVE;
            }
        }
    }

    /// <summary>Applies starting faction standing once per run.</summary>
    internal static class FactionSystem
    {
        public static void InitRun()
        {
            foreach (FactionDef faction in ContentDb.Factions)
            {
                if (PlayerState.Counter("faction_init." + faction.Id) != 0) continue;
                PlayerState.SetRep(faction.Id, faction.Start);
                PlayerState.SetCounter("faction_init." + faction.Id, 1);
            }
        }
    }
}