using System;

namespace Nikke
{
    /// <summary>
    /// Daytime visitors: customers who walk in during business hours.
    ///
    /// The game generates its day queue in StoreClientManager.GenerateClient() and
    /// fires ModHook.OnGenerateCustomer* at fixed points inside it. Subscribing to
    /// the "Early" stage lets us put a visitor at the FRONT of the queue
    /// (AddNextClient) before the vanilla handlers fill the rest of the day, so a
    /// story visitor is the next person through the door.
    ///
    /// Spawn rules are the same data language as everything else: conditions,
    /// chance, earliest day, cooldown, one-time. A visitor never spawns twice on
    /// the same day.
    /// </summary>
    internal static class VisitorSystem
    {
        public static void Register()
        {
            // Two stages, two queue behaviours:
            //   Early    -> append to the day queue (normal band of the day)
            //   VeryLate -> insert at the front, after every vanilla handler has
            //               queued its clients, so "firstOfDay" really is first.
            ModHook.OnGenerateCustomerEarly += manager => OnGenerateCustomers(manager, firstOfDay: false);
            ModHook.OnGenerateCustomerVeryLate += manager => OnGenerateCustomers(manager, firstOfDay: true);

            Log.Info(ContentDb.Visitors.Count + " daytime visitors registered");
        }

        // ------------------------------------------------------------------

        private static void OnGenerateCustomers(StoreClientManager manager, bool firstOfDay)
        {
            if (manager == null || ContentDb.Visitors.Count == 0) return;

            Log.Guard("visitor generation", () =>
            {
                int day = Day();

                foreach (VisitorDef def in ContentDb.Visitors)
                {
                    try
                    {
                        if (def.FirstOfDay != firstOfDay) continue;
                        if (!ShouldVisit(def, manager, day)) continue;

                        StoreClient client = VisitorFactory.Build(def);
                        if (client == null) continue;

                        if (firstOfDay) manager.AddNextClient(client);   // front of the queue
                        else manager.AddClient(client);                  // back of the queue

                        PlayerState.SetCounter(DayKey(def.Id), day + 1);

                        Log.Info("visitor queued: " + def.Id + " (day " + day
                                 + (firstOfDay ? ", first in line)" : ")"));
                    }
                    catch (Exception ex)
                    {
                        Log.Error("visitor " + def.Id + " spawn failed: " + ex.Message);
                    }
                }
            });
        }

        private static bool ShouldVisit(VisitorDef def, StoreClientManager manager, int day)
        {
            if (def == null || string.IsNullOrEmpty(def.Id)) return false;

            // Stored as day + 1 so that 0 reliably means "never visited".
            int last = PlayerState.Counter(DayKey(def.Id)) - 1;

            // At most one visit per visitor per day.
            if (last == day) return false;

            if (def.Once && PlayerState.Flag(MetKey(def.Id))) return false;

            if (day < def.MinDay) return false;

            if (def.CooldownDays > 0 && last >= 0 && day - last < def.CooldownDays) return false;

            // Run-relative schedule: "arrives on the second day, then every N days".
            if (def.StartNight > 0)
            {
                int night = PlayerState.Night;
                if (night < def.StartNight) return false;
                if (def.EveryNights > 1 && (night - def.StartNight) % def.EveryNights != 0) return false;
            }

            if (!Conditions.Ok(def.If)) return false;

            if (IsAlreadyQueued(manager, def.Id)) return false;

            int chance = Math.Max(0, Math.Min(100, def.Chance));
            if (chance < 100 && UnityEngine.Random.Range(0, 100) >= chance) return false;

            return true;
        }

        private static bool IsAlreadyQueued(StoreClientManager manager, string identifier)
        {
            try
            {
                var stack = manager.GetClientStack();
                if (stack == null) return false;

                foreach (StoreClient client in stack)
                {
                    if (client == null) continue;
                    if (string.Equals(client.identifier, identifier, StringComparison.OrdinalIgnoreCase)) return true;
                }
            }
            catch (Exception ex)
            {
                Log.Warn("visitor queue check: " + ex.Message);
            }
            return false;
        }

        // ------------------------------------------------------------------
        // arrival / leave
        // ------------------------------------------------------------------

        internal static void Arrive(VisitorDef def, StoreClient client)
        {
            Log.Guard("visitor arrive " + def.Id, () =>
            {
                // Re-register right before the game displays the client: if SpriteDict
                // was rebuilt between queueing and arrival, this restores the portrait.
                VisitorFactory.EnsurePortrait(client,
                    string.IsNullOrEmpty(def.Sprite) ? def.Id : def.Sprite, def.Pivot);

                PlayerState.SetFlag(MetKey(def.Id), true);
                PlayerState.SetCounter("visitor." + def.Id + ".visits",
                    PlayerState.Counter("visitor." + def.Id + ".visits") + 1);

                Effects.Run(def.OnArrive);

                // Only special customers get the branching window. A regular shopper
                // has already had its one-way speech started by StoreUIManager.
                if (VisitorFactory.IsSpecial(def) && !string.IsNullOrEmpty(def.Dialogue))
                    DialogueWindow.Open(def.Dialogue, null, recordToRecorder: true);

                QuestSystem.Tick();
            });
        }

        internal static void Leave(VisitorDef def)
        {
            if (def == null) return;
            Log.Guard("visitor leave " + def.Id, () =>
            {
                Effects.Run(def.OnLeave);
                QuestSystem.Tick();
            });
        }

        // ------------------------------------------------------------------

        private static int Day()
        {
            try { return StoreStation.GetDayCounter(); }
            catch { return Game.Day(); }
        }

        private static string DayKey(string id) => "visitor." + id + ".day";
        private static string MetKey(string id) => "visitor." + id + ".met";
    }
}