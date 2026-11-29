using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using UnityEngine;

namespace Nikke.Patches
{
    /// <summary>
    /// Minimal Harmony companion for Nikke.
    ///
    /// Its only job: give the content mod's custom item categories a readable label
    /// in the vanilla UI. The negotiation tablet shows a customer's "interesting
    /// goods" by calling TypeHelper.GetTypeDisplayName(tag), which resolves
    /// "type_&lt;tag&gt;" through the game's Mechanic localization table. A mod tag
    /// such as nk_rapture_part has no entry there, so the lookup falls back to the
    /// raw key and the tag would either show as "type_nk_rapture_part" or be dropped.
    ///
    /// This patch only fills the gap: when a Mechanic lookup for a "type_" key comes
    /// back untranslated, it asks the main mod's own CSV (ModHelper.GetLocalized)
    /// for the text. It never writes into the shared localization table - that path
    /// was reverted in 0.6.3 after being suspected of corrupting global text.
    ///
    /// The patch is applied MANUALLY rather than with [HarmonyPatch] so a vanilla
    /// update that renames one method disables that patch instead of the assembly.
    /// </summary>
    public class NikkePatchesMod : IMod
    {
        private const string HarmonyId = "nikke.patches";

        private static Harmony _harmony;

        public void Init(ModManifest manifest)
        {
            try
            {
                _harmony = new Harmony(HarmonyId);

                int applied = 0;
                applied += TryPatchTypeLabels();
                applied += TryPatchInlineTypeChip();
                applied += TryPatchServedCounter();
                applied += TryPatchDoubleClickOnly();

                Debug.Log("[Nikke.Patches] companion loaded, " + applied + " patch(es) applied");
            }
            catch (Exception ex)
            {
                Debug.LogError("[Nikke.Patches] init failed: " + ex);
            }
        }

        public void OnEnable() => Debug.Log("[Nikke.Patches] enabled");

        public void OnDisable()
        {
            try
            {
                _harmony?.UnpatchAll(HarmonyId);
                _harmony = null;
                Debug.Log("[Nikke.Patches] disabled, patches removed");
            }
            catch (Exception ex)
            {
                Debug.LogWarning("[Nikke.Patches] unpatch failed: " + ex.Message);
            }
        }

        // ------------------------------------------------------------------

        /// <summary>
        /// Patch LocHelper.Get rather than TypeHelper.GetTypeDisplayName: the latter
        /// is a three-instruction wrapper that the JIT is free to inline, which would
        /// bypass the patch at most call sites. Get is the real lookup and is big
        /// enough to stay a call.
        /// </summary>
        private int TryPatchTypeLabels()
        {
            try
            {
                MethodInfo target = AccessTools.Method(
                    typeof(LocHelper),
                    "Get",
                    new[] { typeof(string), typeof(string), typeof(object[]) });

                if (target == null)
                {
                    Debug.LogWarning("[Nikke.Patches] skip: LocHelper.Get(string,string,object[]) not found");
                    return 0;
                }

                MethodInfo postfix = AccessTools.Method(
                    typeof(CompanionPatches), nameof(CompanionPatches.LocalizationGetPostfix));

                _harmony.Patch(target, postfix: new HarmonyMethod(postfix));
                return 1;
            }
            catch (Exception ex)
            {
                Debug.LogWarning("[Nikke.Patches] type label patch failed: " + ex.Message);
                return 0;
            }
        }

        /// <summary>
        /// Doc/image items must open on a double click only. activateDefault keeps the
        /// double-click path alive, but it also feeds two single-click handlers
        /// (ItemDefaultActivateHandler and OnEventRelease -> ClickAction). This prefix
        /// rejects those callers for items tagged nk_double_activate; the context menu
        /// and real double clicks are unaffected.
        /// </summary>
        private int TryPatchDoubleClickOnly()
        {
            try
            {
                MethodInfo target = AccessTools.Method(typeof(GameItem), "ActivateSlotItem", Type.EmptyTypes);
                if (target == null)
                {
                    Debug.LogWarning("[Nikke.Patches] skip: GameItem.ActivateSlotItem not found");
                    return 0;
                }

                MethodInfo prefix = AccessTools.Method(
                    typeof(CompanionPatches), nameof(CompanionPatches.ActivateDoubleClickPrefix));

                _harmony.Patch(target, prefix: new HarmonyMethod(prefix));
                return 1;
            }
            catch (Exception ex)
            {
                Debug.LogWarning("[Nikke.Patches] double-click gate failed: " + ex.Message);
                return 0;
            }
        }

        /// <summary>
        /// Count a customer as "served today" when they leave the counter after a
        /// deal or a conversation. The content mod reads this counter in its
        /// `servedtoday` condition; writing it from the patch keeps the number tied
        /// to real departures instead of the day's queue length.
        /// </summary>
        private int TryPatchServedCounter()
        {
            try
            {
                MethodInfo target = AccessTools.Method(
                    typeof(PlayerStore),
                    "DismissCurrentClient",
                    new[] { typeof(bool), typeof(bool), typeof(bool) });

                if (target == null)
                {
                    Debug.LogWarning("[Nikke.Patches] skip: PlayerStore.DismissCurrentClient not found");
                    return 0;
                }

                MethodInfo prefix = AccessTools.Method(
                    typeof(CompanionPatches), nameof(CompanionPatches.DismissPrefix));

                _harmony.Patch(target, prefix: new HarmonyMethod(prefix));
                return 1;
            }
            catch (Exception ex)
            {
                Debug.LogWarning("[Nikke.Patches] served counter patch failed: " + ex.Message);
                return 0;
            }
        }

        /// <summary>
        /// Draw the content tag as one more type chip on the item's type row, e.g.
        /// "[材料] [稀有] [莱彻零件]" instead of a separate line at the bottom.
        ///
        /// The vanilla builder loops over GameItem.GetGameItemType() and appends one
        /// " [name]" chip per entry, then closes the line. So the patch temporarily
        /// appends the tag to that list, calls the original method, and removes it
        /// again - the persistent item data is never changed.
        /// </summary>
        private int TryPatchInlineTypeChip()
        {
            try
            {
                MethodInfo target = AccessTools.Method(
                    typeof(CommonTooltipHelper),
                    "CreateItemTypeTooltip",
                    new[] { typeof(RichTextBuilder), typeof(GameItem) });

                if (target == null)
                {
                    Debug.LogWarning("[Nikke.Patches] skip: CommonTooltipHelper.CreateItemTypeTooltip not found");
                    return 0;
                }

                MethodInfo prefix = AccessTools.Method(
                    typeof(CompanionPatches), nameof(CompanionPatches.ItemTypeTooltipPrefix));

                _harmony.Patch(target, prefix: new HarmonyMethod(prefix));
                return 1;
            }
            catch (Exception ex)
            {
                Debug.LogWarning("[Nikke.Patches] inline type chip patch failed: " + ex.Message);
                return 0;
            }
        }
    }

    /// <summary>
    /// Patch body. Every patch keeps its own try/catch: a patch that throws on a
    /// vanilla update is how a mod takes the whole store down.
    /// </summary>
    internal static class CompanionPatches
    {
        private const string MechanicTable = "Mechanic";
        private const string TypePrefix = "type_";
        private const string CustomTypePrefix = "type_nk_";
        private const string ClientNameTable = "ClientName";
        private const string ClientNamePrefix = "nk_";
        private const string DoubleClickTag = "nk_double_activate";
        private static float _lastActivateTime;
        private static string _lastActivateId = "";
        private const string ModId = "nikke";
        private const string TooltipTag = "nk_rapture_part";
        private const string ServedCountKey = "state.counter.served_today";
        private const string ServedDayKey = "state.counter.served_day";

        /// <summary>Guards the recursive call we make into the patched method.</summary>
        private static bool _renderingTypeRow;

        internal static void LocalizationGetPostfix(string __0, string __1, ref string __result)
        {
            try
            {
                if (string.IsNullOrEmpty(__1)) return;

                // Mechanic: our custom item categories (type_nk_*).
                // ClientName: phone-book / customer names (nk_client_*).
                // Asking ModHelper about vanilla keys would log a missing-key warning
                // for every lookup, so only this mod's namespace is considered.
                string csvKey = null;
                if (string.Equals(__0, MechanicTable, StringComparison.OrdinalIgnoreCase))
                {
                    if (__1.StartsWith(CustomTypePrefix, StringComparison.OrdinalIgnoreCase)) csvKey = __1;
                }
                else if (string.Equals(__0, ClientNameTable, StringComparison.OrdinalIgnoreCase))
                {
                    if (__1.StartsWith(ClientNamePrefix, StringComparison.OrdinalIgnoreCase)) csvKey = "client." + __1;
                }

                if (csvKey == null) return;

                string label = ModHelper.GetLocalized(ModId, csvKey, null);
                if (string.IsNullOrEmpty(label)) return;
                if (string.Equals(label, csvKey, StringComparison.Ordinal)) return;
                if (string.Equals(label, __result, StringComparison.Ordinal)) return;

                __result = label;
            }
            catch (Exception ex)
            {
                Debug.LogWarning("[Nikke.Patches] localization patch: " + ex.Message);
            }
        }

        /// <summary>
        /// A customer counts as "served today" when they leave the counter after a
        /// deal or a conversation. Runs before DismissCurrentClient clears the
        /// current client, so the flags are still readable.
        /// </summary>
        internal static void DismissPrefix()
        {
            try
            {
                PlayerStore store = PlayerStore.Instance;
                if (store == null) return;

                StoreClientInstance instance = store.currentClientInstance;
                if (instance == null) return;

                StoreClient client = instance.GetClientBlueprint();
                if (client == null) return;

                bool served = client.isBusinessComplete
                              || client.isMainDialogueStarted
                              || client.isIntroduced
                              || client.acceptDealDialoguePlayed;
                if (!served) return;

                int day = StoreStation.GetDayCounter();
                int storedDay = ModHelper.GetModDataInt(ModId, ServedDayKey, -1);
                int count = storedDay == day ? ModHelper.GetModDataInt(ModId, ServedCountKey, 0) : 0;

                ModHelper.SetModDataInt(ModId, ServedDayKey, day);
                ModHelper.SetModDataInt(ModId, ServedCountKey, count + 1);
            }
            catch (Exception ex)
            {
                Debug.LogWarning("[Nikke.Patches] served counter: " + ex.Message);
            }
        }

        /// <summary>
        /// Renders the type row ourselves for items carrying the content tag: the
        /// tag is appended to the item's type list for the duration of the vanilla
        /// call, so the chip lands inside "[材料] [稀有] ..." with the normal type
        /// colour, and the list is restored immediately afterwards.
        /// </summary>
        internal static bool ItemTypeTooltipPrefix(RichTextBuilder builder, GameItem item)
        {
            // Our own nested call: let the vanilla body run and render the row.
            if (_renderingTypeRow) return true;

            try
            {
                if (builder == null || item == null) return true;
                if (!item.IsTag(TooltipTag)) return true;

                List<string> types = item.GetGameItemType();
                if (types == null || types.Contains(TooltipTag)) return true;

                _renderingTypeRow = true;
                types.Add(TooltipTag);
                try
                {
                    CommonTooltipHelper.CreateItemTypeTooltip(builder, item);
                }
                finally
                {
                    types.Remove(TooltipTag);
                }

                return false;   // the row is already built, skip the original call
            }
            catch (Exception ex)
            {
                Debug.LogWarning("[Nikke.Patches] inline type chip: " + ex.Message);
                return true;
            }
            finally
            {
                _renderingTypeRow = false;
            }
        }

        /// <summary>
        /// Blocks ActivateSlotItem when it comes from a single-click handler and the
        /// item opted into double-click-only activation.
        /// </summary>
        internal static bool ActivateDoubleClickPrefix(GameItem __instance)
        {
            try
            {
                if (__instance == null) return true;
                if (!__instance.IsTag(DoubleClickTag)) return true;

                var stack = new System.Diagnostics.StackTrace();
                bool doubleClick = false;
                bool singleClick = false;

                for (int i = 0; i < stack.FrameCount; i++)
                {
                    string name = stack.GetFrame(i)?.GetMethod()?.Name;
                    if (string.IsNullOrEmpty(name)) continue;

                    if (name == "DoubleClickAction") doubleClick = true;
                    else if (name == "OnEventRelease" || name == "OnEventPress") singleClick = true;
                }

                bool allow;
                if (doubleClick) allow = true;
                else if (singleClick)
                {
                    // Some grids (the counters) never call DoubleClickAction: every
                    // click arrives through a single-click handler. Treat two quick
                    // clicks on the same item as a double click so those grids work.
                    string id = __instance.identifier ?? "";
                    float now = Time.unscaledTime;
                    bool second = now - _lastActivateTime <= 0.35f
                                  && string.Equals(id, _lastActivateId, StringComparison.Ordinal);

                    _lastActivateTime = now;
                    _lastActivateId = id;
                    allow = second;
                }
                else allow = true;

                // Visible in Player.log so a "nothing happens" report can be diagnosed.
                Debug.Log("[Nikke.Patches] activate gate " + __instance.identifier
                          + " dbl=" + doubleClick + " sgl=" + singleClick + " allow=" + allow);
                return allow;
            }
            catch (Exception ex)
            {
                Debug.LogWarning("[Nikke.Patches] activate gate: " + ex.Message);
                return true;
            }
        }
    }
}