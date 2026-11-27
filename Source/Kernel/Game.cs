using System;

namespace Nikke
{
    /// <summary>Thin, null-safe helpers over PlayerStore and global game state.</summary>
    internal static class Game
    {
        public static int Cash()
        {
            try { return PlayerStore.Instance == null ? 0 : PlayerStore.Instance.playerCash; }
            catch { return 0; }
        }

        public static string PlayerName()
        {
            try { return PlayerStore.Instance == null ? "" : PlayerStore.Instance.playerName; }
            catch { return ""; }
        }

        public static string StoreName()
        {
            try { return PlayerStore.Instance == null ? "" : PlayerStore.Instance.storeName; }
            catch { return ""; }
        }

        public static int Day()
        {
            try { return StoreDate.GetDateToday().day; }
            catch { return 0; }
        }

        /// <summary>True when the player had enough credits; always charges exactly once.</summary>
        public static bool Spend(int amount)
        {
            if (amount <= 0) return true;
            try
            {
                PlayerStore store = PlayerStore.Instance;
                if (store == null) return false;
                if (store.playerCash < amount) return false;
                ModHelper.AddCredit(-amount, true);
                return true;
            }
            catch (Exception ex)
            {
                Log.Warn("spend " + amount + ": " + ex.Message);
                return false;
            }
        }

        public static void Earn(int amount, bool playSound = true)
        {
            if (amount <= 0) return;
            try { ModHelper.AddCredit(amount, playSound); }
            catch (Exception ex) { Log.Warn("earn " + amount + ": " + ex.Message); }
        }

        public static bool UpgradeUnlocked(string id)
        {
            try { return !string.IsNullOrEmpty(id) && ModHelper.IsNetworkUpgradeUnlocked(id); }
            catch { return false; }
        }

        public static void Heal()
        {
            Log.Guard("heal", () =>
            {
                PlayerStore store = PlayerStore.Instance;
                if (store == null || store.healthData == null) return;
                store.healthData.woundState = 0;
                store.healthData.isWoundStable = true;
                store.healthData.isWoundedFresh = false;
            });
        }

        public static bool Wounded()
        {
            try
            {
                PlayerStore store = PlayerStore.Instance;
                if (store == null || store.healthData == null) return false;
                return store.healthData.woundState > 0
                       || store.healthData.isWoundStable == false
                       || store.healthData.isWoundedFresh;
            }
            catch
            {
                return false;
            }
        }

        public static bool OutsideStore()
        {
            try { return ModHelper.IsOutsideStore(); }
            catch { return false; }
        }

        public static string CurrentLocation()
        {
            try { return ModHelper.GetCurrentAfterhourLocationId(); }
            catch { return null; }
        }
    }
}