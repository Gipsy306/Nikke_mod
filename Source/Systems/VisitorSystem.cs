using System;
using UnityEngine;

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
                    string.IsNullOrEmpty(def.Sprite) ? def.Id : def.Sprite, def.Pivot, def.Scale, def.PivotY);

                PlayerState.SetFlag(MetKey(def.Id), true);
                PlayerState.SetCounter("visitor." + def.Id + ".visits",
                    PlayerState.Counter("visitor." + def.Id + ".visits") + 1);

                // Selling visitors put their goods on the outside counter before the
                // game opens the vanilla negotiation UI.
                PlaceStock(def);

                // Selling/refusal rules: a visitor can refuse specific goods (the
                // item it just gave you, for example) and block the trade until the
                // player takes them back.
                SaleRefusal.Attach(client, def);

                Effects.Run(def.OnArrive);

                // Special customers get a branching conversation. By default it runs
                // through the game's own bubble UI: the customer's line appears in
                // their speech bubble and the choices sit underneath it, so the
                // portrait and the counters stay visible. "ui": "window" keeps the
                // old centered window for content that wants a full-page read.
                if (VisitorFactory.IsSpecial(def) && !string.IsNullOrEmpty(def.Dialogue))
                {
                    if (VisitorFactory.UsesBubbleDialogue(def))
                    {
                        NpcDef npc = ContentDb.Npc(def.Dialogue);
                        Dialogue dialogue = BubbleDialogue.Build(npc, null, VisitorFactory.CounterPortrait(def),
                            () => LeaveAfterLine(def, client));
                        if (dialogue != null)
                        {
                            // StoreUIManager starts mainDialogue 0.25s after OnArrival,
                            // so assigning it here is in time and needs no direct call
                            // into the dialogue manager.
                            client.mainDialogue = dialogue;
                            Log.Info("visitor dialogue (bubbles): " + def.Id + " -> " + def.Dialogue);
                        }
                        else
                        {
                            Log.Warn("visitor dialogue (bubbles): " + def.Dialogue
                                     + " has no applicable entry node for " + def.Id);
                        }
                    }
                    else
                    {
                        DialogueWindow.Open(def.Dialogue, null, recordToRecorder: true);
                    }
                }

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

        /// <summary>
        /// Sends a visitor away from their own last line (dialogue node "leave": true).
        /// Vanilla story dialogues dismiss the client from their final endAction, and
        /// dismissing through PlayerStore runs the same path as the bell: the leave
        /// animation, OnDismiss, and the non-owned goods cleanup.
        /// </summary>
        private static void LeaveAfterLine(VisitorDef def, StoreClient client)
        {
            Log.Guard("visitor auto leave " + def.Id, () =>
            {
                PlayerStore store = PlayerStore.Instance;
                if (store == null || store.currentClientInstance == null) return;

                // The store may have moved on (next customer called, day ended).
                if (!ReferenceEquals(store.currentClientInstance.GetClientBlueprint(), client)) return;

                Log.Info("visitor leaves after dialogue: " + def.Id);
                store.DismissCurrentClient(false, true, true);
            });
        }

        /// <summary>
        /// Puts a selling visitor's stock on the OUTSIDE (front) counter as
        /// non-owned items. Falls back to the back counter when the outside grid is
        /// full, so a large shipment is not silently lost.
        /// </summary>
        private static void PlaceStock(VisitorDef def)
        {
            if (def.Stock == null || def.Stock.Count == 0) return;

            Log.Guard("visitor stock " + def.Id, () =>
            {
                int placed = 0;
                int rejected = 0;

                foreach (VisitorStockDef stack in def.Stock)
                {
                    if (stack == null || string.IsNullOrEmpty(stack.Item)) continue;

                    // One-shot entries disappear forever after the player buys one.
                    if (stack.Once && PlayerState.Flag(SoldKey(def.Id, stack.Item)))
                    {
                        Log.Info("visitor stock " + def.Id + ": '" + stack.Item + "' already sold (once)");
                        continue;
                    }

                    int chance = StockChance(def, stack);
                    if (chance < 100 && UnityEngine.Random.Range(0, 100) >= chance)
                    {
                        Log.Info("visitor stock " + def.Id + ": '" + stack.Item + "' not carried this visit ("
                                 + chance + "%)");
                        continue;
                    }

                    // Count can be a fixed number or an inclusive random range.
                    int count = StockCount(stack);
                    if (count <= 0) continue;

                    int placedHere = 0;
                    for (int i = 0; i < count; i++)
                    {
                        GameItem item = ModHelper.SpawnItem(stack.Item);
                        if (item == null)
                        {
                            Log.Warn("visitor stock " + def.Id + ": unknown item '" + stack.Item + "'");
                            break;
                        }

                        item.SetUnitCount(1);

                        if (!Mathf.Approximately(stack.PriceFactor, 1f))
                        {
                            long value = (long)Math.Round(item.unitValue * Mathf.Max(0f, stack.PriceFactor));
                            item.unitValue = value;
                        }

                        ModHelper.SetItemOwnerShip(item, false);

                        // Stock belongs on the outside counter, where the customer's
                        // goods are shown. Only overflow goes to the back counter.
                        ModHelper.MoveItemToFrontCounter(item);

                        if (item.parentInventory == null)
                        {
                            ModHelper.MoveItemToBackCounter(item);
                            if (item.parentInventory != null)
                                Log.Info("visitor stock " + def.Id + ": '" + stack.Item + "' placed on back counter");
                        }

                        // If neither grid accepted it, drop it instead of leaving an orphan.
                        if (item.parentInventory == null)
                        {
                            Log.Warn("visitor stock " + def.Id + ": no room for '" + stack.Item + "'");
                            item.Destroy();
                            rejected++;
                            break;
                        }

                        placed++;
                        placedHere++;
                    }

                    Log.Info("visitor stock " + def.Id + ": " + stack.Item + " x" + placedHere);
                }

                Log.Info("visitor stock " + def.Id + ": placed " + placed
                         + (rejected > 0 ? ", rejected " + rejected : ""));
            });
        }

        // ------------------------------------------------------------------
        // stock chances / counts
        // ------------------------------------------------------------------

        /// <summary>Save key: total credits this visitor has earned from selling.</summary>
        public static string EarnedKey(string visitorId) => "visitor." + visitorId + ".earned";

        /// <summary>Save key: this visitor's one-shot stock entry has been bought.</summary>
        public static string SoldKey(string visitorId, string itemId) =>
            "visitor." + visitorId + ".stock." + itemId + ".sold";

        private static int StockCount(VisitorStockDef stack)
        {
            if (stack.CountMax > 0)
            {
                int min = Mathf.Max(0, Mathf.Min(stack.CountMin, stack.CountMax));
                int max = Mathf.Max(min, stack.CountMax);
                return UnityEngine.Random.Range(min, max + 1);
            }

            return Mathf.Max(1, stack.Count);
        }

        /// <summary>
        /// Rolls the carry chance from the entry's base plus its modifiers:
        /// previous visits, the visitor's faction standing, credits it has earned
        /// from selling, and an optional condition bonus. Clamped to MaxChance.
        /// </summary>
        private static int StockChance(VisitorDef def, VisitorStockDef stack)
        {
            int chance = Mathf.Max(0, stack.Chance);

            int visits = Mathf.Max(0, PlayerState.Counter("visitor." + def.Id + ".visits") - 1);
            chance += stack.ChancePerVisit * visits;

            if (!string.IsNullOrEmpty(def.RepFaction))
                chance += stack.ChancePerRep * PlayerState.Rep(def.RepFaction);

            chance += stack.ChancePerEarned * (PlayerState.Counter(EarnedKey(def.Id)) / 100);

            if (!string.IsNullOrEmpty(stack.ChanceIf) && Conditions.Ok(stack.ChanceIf))
                chance += stack.ChanceBonus;

            int max = stack.MaxChance <= 0 ? 100 : Mathf.Clamp(stack.MaxChance, 0, 100);
            return Mathf.Clamp(chance, 0, max);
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