using System;

namespace Nikke
{
    /// <summary>
    /// "How many customers did we serve today" - the counter night locations gate on.
    ///
    /// Counting used to diff RunStats.customersServed, but that number is bumped by
    /// PlayerStore.GetNextClient, i.e. it already includes people still walking to
    /// the counter (a full queue blocked the elevator before anyone was served).
    ///
    /// The companion layer now increments this counter when a customer actually
    /// LEAVES the counter after business or dialogue. The value lives in the mod's
    /// own save data, stamped with the day so it resets cleanly.
    ///
    /// The counter is written by nikke_patches (CompanionPatches.DismissPrefix). When
    /// the companion is not installed the number simply stays 0 and gates that use
    /// `servedtoday` let the player through.
    /// </summary>
    internal static class DayStats
    {
        internal const string CountKey = "served_today";
        internal const string DayKey = "served_day";

        /// <summary>Called when the store opens: a new day starts at 0 served.</summary>
        public static void OnDayOpened()
        {
            try
            {
                int day = StoreStation.GetDayCounter();
                PlayerState.SetCounter(DayKey, day);
                PlayerState.SetCounter(CountKey, 0);
                Log.Debug("day stats: reset served counter on day " + day);
            }
            catch (Exception ex)
            {
                Log.Warn("day stats: " + ex.Message);
            }
        }

        /// <summary>After loading a save, rebase if the stored day is not the current one.</summary>
        public static void SyncAfterLoad()
        {
            try
            {
                int day = StoreStation.GetDayCounter();
                if (PlayerState.Counter(DayKey) == day) return;
                OnDayOpened();
            }
            catch (Exception ex)
            {
                Log.Warn("day stats sync: " + ex.Message);
            }
        }

        /// <summary>Customers who left after business/dialogue today.</summary>
        public static int ServedToday
        {
            get
            {
                try
                {
                    if (PlayerState.Counter(DayKey) != StoreStation.GetDayCounter()) return 0;
                    return PlayerState.Counter(CountKey);
                }
                catch
                {
                    return 0;
                }
            }
        }

        /// <summary>Debug/testing hook: pretend N customers were served today.</summary>
        public static void SetServedToday(int value)
        {
            try
            {
                PlayerState.SetCounter(DayKey, StoreStation.GetDayCounter());
                PlayerState.SetCounter(CountKey, Math.Max(0, value));
            }
            catch (Exception ex)
            {
                Log.Warn("day stats set: " + ex.Message);
            }
        }
    }
}