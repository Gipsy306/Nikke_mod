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
    /// </summary>
    internal static class PhoneSystem
    {
        public const long JinNumber = 666666;

        private const string JinDialogNpc = "nk_jin_phone";
        private const string JinDialogFunc = "nk_jin_phone";
        private const string JinFlag = "nk_jin_card";

        public static void EnsureJin()
        {
            try
            {
                PlayerStore store = PlayerStore.Instance;
                if (store == null || store.PhoneClientDict == null)
                {
                    Log.Warn("phone: PlayerStore not ready");
                    return;
                }

                if (PhoneClientList.DialogFuncs != null && !PhoneClientList.DialogFuncs.ContainsKey(JinDialogFunc))
                    PhoneClientList.DialogFuncs[JinDialogFunc] = BuildJinDialogue;

                if (store.PhoneClientDict.ContainsKey(JinNumber)) return;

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

        /// <summary>Re-add the contact after loading a save that already has the card.</summary>
        public static void EnsureJinIfMet()
        {
            if (PlayerState.Flag(JinFlag)) EnsureJin();
        }

        private static Dialogue BuildJinDialogue(StorePhoneClient client)
        {
            try
            {
                if (client != null)
                {
                    // First answered call promotes the contact into the phone book.
                    client.dialedBefore = true;
                    client.phoneState = StorePhoneClient.PhoneState.Regular;
                }

                NpcDef npc = ContentDb.Npc(JinDialogNpc);
                if (npc == null)
                {
                    Log.Warn("phone: npc '" + JinDialogNpc + "' not found");
                    return null;
                }

                return BubbleDialogue.Build(npc, null, null);
            }
            catch (Exception ex)
            {
                Log.Error("phone dialogue: " + ex);
                return null;
            }
        }
    }
}