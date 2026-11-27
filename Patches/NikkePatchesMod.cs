using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using HarmonyLib;
using UnityEngine;

namespace Nikke.Patches
{
    /// <summary>
    /// The companion mod's IMod entry point. It lives in a SEPARATE assembly on
    /// purpose: Harmony requires the DynamicCode capability, and a capability
    /// means a trust prompt. Keeping the patches out of Lantern.dll is what lets
    /// the content framework load silently for every player.
    ///
    /// Patches are applied MANUALLY (not via [HarmonyPatch] attributes) so a
    /// vanilla update that renames one method only disables that one patch
    /// instead of failing the whole assembly. That is the single most important
    /// robustness decision in this file.
    ///
    /// Build with build.ps1 next to this file, or:
    ///   dotnet build Lantern.Patches.csproj -c Release
    /// </summary>
    public class NikkePatchesMod : IMod
    {
        private const string HarmonyId = "nikke.patches";

        private static Harmony _harmony;
        private static string _logPath;

        public void Init(ModManifest manifest)
        {
            try
            {
                string dataFolder = ModHelper.GetModDataFolder(manifest.ID);
                System.IO.Directory.CreateDirectory(dataFolder);
                _logPath = Path.Combine(dataFolder, "visits.log");

                _harmony = new Harmony(HarmonyId);

                int applied = 0;
                applied += TryPatchArrive();
                applied += TryPatchSelling();

                Log("companion loaded, " + applied + " patch(es) applied");
            }
            catch (Exception ex)
            {
                Debug.LogError("[Nikke.Patches] init failed: " + ex);
            }
        }

        public void OnEnable() => Log("enabled");

        public void OnDisable()
        {
            try
            {
                _harmony?.UnpatchAll(HarmonyId);
                _harmony = null;
                Log("disabled, patches removed");
            }
            catch (Exception ex)
            {
                Debug.LogWarning("[Nikke.Patches] unpatch failed: " + ex.Message);
            }
        }

        // ------------------------------------------------------------------
        // patch registration
        // ------------------------------------------------------------------

        /// <summary>Observer: record every after-hours arrival.</summary>
        private int TryPatchArrive()
        {
            try
            {
                MethodInfo target = AccessTools.Method(typeof(AfterhourLocation), nameof(AfterhourLocation.Arrive));
                if (target == null)
                {
                    Log("skip: AfterhourLocation.Arrive not found in this game build");
                    return 0;
                }

                MethodInfo postfix = AccessTools.Method(typeof(CompanionPatches), nameof(CompanionPatches.ArrivePostfix));
                _harmony.Patch(target, postfix: new HarmonyMethod(postfix));
                return 1;
            }
            catch (Exception ex)
            {
                Log("arrive patch failed: " + ex.Message);
                return 0;
            }
        }

        /// <summary>Veto: refuse to put Lantern items on the vanilla selling table during a surge.</summary>
        private int TryPatchSelling()
        {
            try
            {
                // Explicit signature: this method has several overloads, and matching
                // the wrong one silently changes behaviour.
                MethodInfo target = AccessTools.Method(
                    typeof(PlayerStore),
                    nameof(PlayerStore.TryAddDirectSellingItemToTable),
                    new[] { typeof(string), typeof(bool), typeof(bool), typeof(bool), typeof(int) });

                if (target == null)
                {
                    Log("skip: TryAddDirectSellingItemToTable(string,...) not found in this game build");
                    return 0;
                }

                MethodInfo prefix = AccessTools.Method(typeof(CompanionPatches), nameof(CompanionPatches.SellingPrefix));
                _harmony.Patch(target, prefix: new HarmonyMethod(prefix));
                return 1;
            }
            catch (Exception ex)
            {
                Log("selling patch failed: " + ex.Message);
                return 0;
            }
        }

        // ------------------------------------------------------------------

        internal static void Log(string message)
        {
            try
            {
                if (!string.IsNullOrEmpty(_logPath))
                    File.AppendAllText(_logPath, DateTime.Now.ToString("s") + "  " + message + Environment.NewLine);
            }
            catch
            {
                // A logging failure must never break gameplay.
            }
        }
    }

    /// <summary>
    /// Patch bodies. Keep the try/catch shape: a patch that throws on a vanilla
    /// update is how a mod takes the whole store down.
    /// </summary>
    internal static class CompanionPatches
    {
        internal static void ArrivePostfix(AfterhourLocation __instance)
        {
            try
            {
                if (__instance == null) return;
                NikkePatchesMod.Log("arrive " + __instance.Id);
            }
            catch (Exception ex)
            {
                Debug.LogWarning("[Nikke.Patches] arrive patch: " + ex.Message);
            }
        }

        internal static bool SellingPrefix(ref string identifier)
        {
            try
            {
                if (string.IsNullOrEmpty(identifier)) return true;

                // Example rule: refuse to put a Lantern item on the vanilla selling
                // table while the Undercroft's water price is surging.
                if (identifier.StartsWith("lt_", StringComparison.OrdinalIgnoreCase)
                    && ModHelper.GetAfterhourModifier("lt_pumphouse", "price") > 1.2f)
                {
                    NikkePatchesMod.Log("veto selling " + identifier + " during a surge");
                    return false;
                }
            }
            catch (Exception ex)
            {
                Debug.LogWarning("[Nikke.Patches] selling patch: " + ex.Message);
            }

            return true;
        }
    }
}