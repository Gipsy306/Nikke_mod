using System;
using System.Collections.Generic;

namespace Nikke
{
    /// <summary>
    /// Phone contacts owned by the mod.
    ///
    /// The game keeps every reachable number in PlayerStore.PhoneClientDict and
    /// resolves the call dialogue through PhoneClientList.DialogFuncs. Adding an
    /// entry there is enough for the vanilla phone keypad/phone book to work:
    ///
    ///   - until the contact is dialed once its state stays Regular + dialedBefore
    ///     false, so it answers but does not appear in the phone book;
    ///   - building the call dialogue flips dialedBefore, which is exactly what
    ///     ShownInPhoneBook() checks (state 4/5 + dialedBefore).
    ///
    /// Two things are easy to get wrong:
    ///
    ///   1. PhoneClientDict is serialized in the save, DialogFuncs is a static
    ///      dictionary that only exists for the current process. After loading a
    ///      save the contact is already there but its dialogFuncId is not mapped,
    ///      and GetCallDialog() silently returns PhoneDialogList.BugDialog()
    ///      ("If you are seeing this, then there is a bug"). EnsureDialogFunc()
    ///      therefore registers the mapping independently of PlayerStore and runs
    ///      on Init / assets loaded / save loaded / shutter open.
    ///   2. The first call is an intro dialogue; every later call is a service
    ///      shortcut that opens the tech tree directly, without pretending 金 is
    ///      standing at the counter today.
    /// </summary>
    internal static class PhoneSystem
    {
        public const long JinNumber = 666666;

        private const string JinDialogNpc = "nk_jin_phone";
        private const string JinDialogFunc = "nk_jin_phone";
        private const string JinFlag = "nk_jin_card";
        private const string JinCalledFlag = "nk_jin_called";
        private const string JinServiceText = "dlg.nk_jin_phone.service";

        private static bool _funcRegistered;

        /// <summary>
        /// Maps dialogFuncId → builder. Safe to call any number of times and at
        /// any point (it does not touch PlayerStore), which is why boot hooks can
        /// call it before a save exists.
        /// </summary>
        public static void EnsureDialogFunc()
        {
            try
            {
                if (PhoneClientList.DialogFuncs == null) return;
                PhoneClientList.DialogFuncs[JinDialogFunc] = BuildJinDialogue;
                if (!_funcRegistered)
                {
                    _funcRegistered = true;
                    Log.Info("phone: dialog func '" + JinDialogFunc + "' registered");
                }
            }
            catch (Exception ex)
            {
                Log.Warn("phone dialog func: " + ex.Message);
            }
        }

        public static void EnsureJin()
        {
            try
            {
                // Always map the function first: the contact may already be in a
                // loaded save even when PlayerStore is not ready yet.
                EnsureDialogFunc();

                PlayerStore store = PlayerStore.Instance;
                if (store == null || store.PhoneClientDict == null)
                {
                    Log.Debug("phone: PlayerStore not ready");
                    return;
                }

                if (store.PhoneClientDict.TryGetValue(JinNumber, out StorePhoneClient existing) && existing != null)
                {
                    // A save may carry the contact with an empty/stale dialogFuncId
                    // (the field is serialized, our mapping is not). Repair it in
                    // place instead of trusting the saved value.
                    bool repaired = false;
                    string oldFunc = existing.dialogFuncId;
                    if (!string.Equals(existing.dialogFuncId, JinDialogFunc, StringComparison.Ordinal))
                    {
                        existing.dialogFuncId = JinDialogFunc;
                        repaired = true;
                    }
                    if (string.IsNullOrEmpty(existing.locID))
                    {
                        existing.locID = "nk_client_jin";
                        repaired = true;
                    }
                    if (string.IsNullOrEmpty(existing.displayName))
                    {
                        existing.displayName = "金";
                        repaired = true;
                    }
                    if (repaired)
                        Log.Info("phone: repaired '金' contact (dialogFuncId was '" + (oldFunc ?? "") + "')");
                    return;
                }

                var client = new StorePhoneClient
                {
                    displayName = "金",
                    locID = "nk_client_jin",
                    dialogFuncId = JinDialogFunc,
                    phoneState = StorePhoneClient.PhoneState.Regular,
                    dialedBefore = false,
                    cooldownDuration = 0,
                    currentCooldown = 0,
                    alias = new List<string> { "金", "Jin" },
                };

                store.PhoneClientDict[JinNumber] = client;
                Log.Info("phone: registered '金' at " + JinNumber);
            }
            catch (Exception ex)
            {
                Log.Warn("phone register jin: " + ex.Message);
            }
        }

        /// <summary>
        /// Re-add after loading a save that already has the card. The contact itself
        /// is serialized, but its dialog function is not, so this must also run when
        /// the number is present even if our flag was lost.
        /// </summary>
        public static void EnsureJinIfMet()
        {
            // Always map the function first. The hooks that call this can run before
            // PlayerStore/mod data exist, and a throw there used to skip the mapping.
            EnsureDialogFunc();

            try
            {
                bool hasContact = false;
                PlayerStore store = PlayerStore.Instance;
                if (store != null && store.PhoneClientDict != null)
                    hasContact = store.PhoneClientDict.ContainsKey(JinNumber);

                if (hasContact || PlayerState.Flag(JinFlag)) EnsureJin();
            }
            catch (Exception ex)
            {
                // Early hooks (before the save is live) are allowed to fail here;
                // the next hook or the shutter opening will retry.
                Log.Debug("phone ensure jin (early hook): " + ex.Message);
            }
        }

        /// <summary>Debug: forget that 金 was ever called, so the intro can be re-tested.</summary>
        public static void ResetForTesting()
        {
            PlayerState.SetFlag(JinCalledFlag, false);
            try
            {
                PlayerStore store = PlayerStore.Instance;
                if (store != null && store.PhoneClientDict != null
                    && store.PhoneClientDict.TryGetValue(JinNumber, out StorePhoneClient client)
                    && client != null)
                {
                    client.dialedBefore = false;
                }
            }
            catch (Exception ex)
            {
                Log.Warn("phone reset: " + ex.Message);
            }
        }

        private static Dialogue BuildJinDialogue(StorePhoneClient client)
        {
            try
            {
                if (client != null)
                {
                    // Old saves already heard the intro even though they predate the
                    // mod flag; carry that over so they go straight to the service line.
                    if (client.dialedBefore) PlayerState.SetFlag(JinCalledFlag, true);

                    client.dialedBefore = true;
                    client.phoneState = StorePhoneClient.PhoneState.Regular;
                }

                NpcDef npc = ContentDb.Npc(JinDialogNpc);
                if (npc == null)
                {
                    Log.Warn("phone: npc '" + JinDialogNpc + "' not found");
                    return BuildServiceDialogue();
                }

                // Both branches live in nk_jin_phone: the entry node "intro" has two
                // conditional variants (first call vs. service). The intro variant's
                // onEnter sets nk_jin_called, so the next call picks the service one.
                Dialogue dialogue = BubbleDialogue.Build(npc, null, null, null,
                    Loc.Or("client.nk_client_jin", "金"));
                return dialogue ?? BuildServiceDialogue();
            }
            catch (Exception ex)
            {
                Log.Error("phone dialogue: " + ex);
                return BuildServiceDialogue();
            }
        }

        /// <summary>
        /// The service shortcut: one line, and the tech tree opens as the line is
        /// shown. 金 does not need to be on today's schedule for this to work.
        /// </summary>
        private static Dialogue BuildServiceDialogue()
        {
            var dialogue = new Dialogue();
            dialogue.SetText(Loc.Or("client.nk_client_jin", "金"),
                Loc.Or(JinServiceText, "……技术清单还是那份。自己看。"));
            dialogue.SetStartAction(() =>
                Log.Guard("phone tech", () => TechWindow.Open("nk_tech_tree")));
            return dialogue;
        }
    }
}