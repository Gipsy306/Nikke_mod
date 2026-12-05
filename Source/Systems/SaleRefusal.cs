using System;
using System.Collections.Generic;

namespace Nikke
{
    /// <summary>
    /// Per-visitor "I will not buy that back" rule.
    ///
    /// Content declares items (ids and/or tags) the customer refuses when the
    /// player puts them on the selling counter, plus the line to say. Detection
    /// uses the game's own item callbacks: GameItem.OnAddedToWeightedArea /
    /// OnAddedToClientArea invoke StoreClient.onItemAddedToCounters, and
    /// PlayerStore.AddedItemToWeightedArea runs that BEFORE it decides what the
    /// item is worth (OnWeightedAreaChanged -> PlacedItemForSelling), so the block
    /// is already in place when the negotiation logic looks at the client.
    ///
    /// Blocking works with the vanilla rules instead of fighting them: the client's
    /// buy lists are emptied while a refused item sits on the counter, so
    /// IsClientBuyingThisItem() is false for everything and
    /// PlayerStore.SellItemFromTable() cannot complete. The lists are restored the
    /// moment the refused item leaves the counter, so the shop behaves normally
    /// again. isRegularSellDisable additionally greys out the "buy all" button that
    /// BuildSelling() would otherwise keep active.
    /// </summary>
    internal static class SaleRefusal
    {
        private sealed class State
        {
            public VisitorDef Def;
            public StoreClient Client;
            public List<string> SavedTags;
            public List<string> SavedIds;
            public bool Blocked;
            public bool LineShown;

            /// <summary>Refused items currently on the selling counter.</summary>
            public readonly List<GameItem> Placed = new List<GameItem>();
        }

        private static readonly Dictionary<StoreClient, State> States =
            new Dictionary<StoreClient, State>();

        /// <summary>Arms the rule for one visitor. No-op when nothing is configured.</summary>
        public static void Attach(StoreClient client, VisitorDef def)
        {
            if (client == null || def == null) return;
            if (def.RefuseSaleIds.Count == 0 && def.RefuseSaleTags.Count == 0
                && def.RefuseSaleTypes.Count == 0) return;

            try
            {
                var state = new State { Def = def, Client = client };
                States[client] = state;

                // Chain whatever the archetype installed: vanilla uses these
                // callbacks for tourist/variety behaviour and must keep working.
                Action<GameItem> previousAdded = client.onItemAddedToCounters;
                client.onItemAddedToCounters = item =>
                {
                    SafeRun(previousAdded, item);
                    OnAdded(state, item);
                };

                Action<GameItem> previousRemoved = client.onItemRemovedToCounters;
                client.onItemRemovedToCounters = item =>
                {
                    SafeRun(previousRemoved, item);
                    OnRemoved(state, item);
                };

                Log.Info("sale refusal armed: " + def.Id + " (" + Rule(def) + ")");
            }
            catch (Exception ex)
            {
                Log.Warn("sale refusal " + def.Id + ": " + ex.Message);
            }
        }

        /// <summary>Releases the rule (client dismissed / replaced).</summary>
        public static void Detach(StoreClient client)
        {
            if (client == null) return;
            try
            {
                if (States.TryGetValue(client, out State state))
                {
                    Unblock(state);
                    States.Remove(client);
                }
            }
            catch (Exception ex)
            {
                Log.Debug("sale refusal detach: " + ex.Message);
            }
        }

        // ------------------------------------------------------------------

        private static void OnAdded(State state, GameItem item)
        {
            if (state == null) return;

            try
            {
                // Safety net: an item can leave the table without a removal event
                // (destroyed, moved by another system). Drop anything that is no
                // longer being offered before deciding whether we are still blocked.
                Prune(state);
                if (item == null) return;

                if (!string.IsNullOrEmpty(state.Def.RefuseSaleIf)
                    && !Conditions.Ok(state.Def.RefuseSaleIf)) return;

                if (!Refuses(state.Def, item)) return;
                if (!IsOnSellingTable(item)) return;
                if (state.Placed.Contains(item)) return;

                state.Placed.Add(item);
                Log.Info("sale refusal: " + state.Def.Id + " refuses " + item.identifier);

                if (!state.Blocked) Block(state);

                if (!state.LineShown)
                {
                    state.LineShown = true;
                    Say(state.Def);
                }
            }
            catch (Exception ex)
            {
                Log.Warn("sale refusal item: " + ex.Message);
            }
        }

        /// <summary>Drops refused items that are no longer on the selling table.</summary>
        private static void Prune(State state)
        {
            for (int i = state.Placed.Count - 1; i >= 0; i--)
            {
                GameItem placed = state.Placed[i];
                if (placed == null || !IsOnSellingTable(placed)) state.Placed.RemoveAt(i);
            }

            if (state.Placed.Count == 0 && state.Blocked) Unblock(state);
        }

        private static void OnRemoved(State state, GameItem item)
        {
            if (state == null || item == null) return;

            try
            {
                if (!state.Placed.Remove(item)) return;
                Log.Info("sale refusal: refused item left the counter (" + state.Placed.Count + " left)");

                if (state.Placed.Count == 0) Unblock(state);
            }
            catch (Exception ex)
            {
                Log.Warn("sale refusal removal: " + ex.Message);
            }
        }

        private static void Block(State state)
        {
            StoreClient client = state.Client;

            if (state.SavedTags == null)
            {
                state.SavedTags = new List<string>(client.clientBuyingTagList);
                state.SavedIds = new List<string>(client.clientBuyingIdList);
            }

            client.clientBuyingTagList.Clear();
            client.clientBuyingIdList.Clear();
            client.isRegularSellDisable = true;
            state.Blocked = true;

            Log.Info("sale refusal: trade blocked until the refused item is put back");
        }

        private static void Unblock(State state)
        {
            if (state == null) return;

            StoreClient client = state.Client;
            if (client != null && state.Blocked)
            {
                client.clientBuyingTagList.Clear();
                client.clientBuyingIdList.Clear();

                if (state.SavedTags != null) client.clientBuyingTagList.AddRange(state.SavedTags);
                if (state.SavedIds != null) client.clientBuyingIdList.AddRange(state.SavedIds);

                client.isRegularSellDisable = false;
                Log.Info("sale refusal: trade unblocked");
            }

            state.Blocked = false;
            state.Placed.Clear();
            state.LineShown = false;
        }

        /// <summary>Shows the refusal line in the customer's own bubble.</summary>
        private static void Say(VisitorDef def)
        {
            try
            {
                DialogUIManager ui = DialogUIManager.Instance;
                if (ui == null) return;

                string line = Loc.Or(def.RefuseSaleText, def.RefuseSaleText);
                if (string.IsNullOrEmpty(line))
                    line = "I am not buying that back.";

                var dialogue = new Dialogue();
                dialogue.SetText("", Text.Expand(line));
                // Vanilla interruption lines use priority 4: they must not stomp a
                // story conversation that is already running.
                dialogue.priority = 4;

                // Forced: the player is mid-negotiation (often with a bubble still
                // up), and the reason for the refusal has to be visible. A normal
                // start would be dropped by the priority guard.
                bool started = ui.StartDialogue(dialogue, true);
                if (!started)
                    Log.Warn("sale refusal: the refusal line could not be displayed "
                             + "(another dialogue is active)");
            }
            catch (Exception ex)
            {
                Log.Warn("sale refusal line: " + ex.Message);
            }
        }

        private static bool Refuses(VisitorDef def, GameItem item)
        {
            string id = item.identifier;
            if (!string.IsNullOrEmpty(id))
            {
                foreach (string refuse in def.RefuseSaleIds)
                {
                    if (string.IsNullOrEmpty(refuse)) continue;
                    if (string.Equals(refuse.Trim(), id, StringComparison.OrdinalIgnoreCase)) return true;
                }
            }

            foreach (string tag in def.RefuseSaleTags)
            {
                if (string.IsNullOrEmpty(tag)) continue;
                try
                {
                    if (item.IsTag(tag.Trim())) return true;
                }
                catch { }
            }

            // Type rule with an exemption list: "refuse MODULE unless nk_module".
            foreach (string type in def.RefuseSaleTypes)
            {
                if (string.IsNullOrEmpty(type)) continue;
                try
                {
                    if (!item.IsGameItemType(type.Trim())) continue;
                }
                catch { continue; }

                bool exempt = false;
                foreach (string tag in def.RefuseSaleUnlessTags)
                {
                    if (string.IsNullOrEmpty(tag)) continue;
                    try { if (item.IsTag(tag.Trim())) { exempt = true; break; } }
                    catch { }
                }
                if (!exempt)
                {
                    foreach (string unlessId in def.RefuseSaleUnlessIds)
                    {
                        if (string.IsNullOrEmpty(unlessId)) continue;
                        try { if (item.IsID(unlessId.Trim())) { exempt = true; break; } }
                        catch { }
                    }
                }
                if (!exempt) return true;
            }

            return false;
        }

        /// <summary>
        /// True when the item is the one being negotiated, or is sitting on the
        /// player-side counter where the game builds the sale. The front (customer)
        /// counter also fires onItemAddedToCounters - that is where quest rewards
        /// land - and must not count as "offered for sale".
        /// </summary>
        private static bool IsOnSellingTable(GameItem item)
        {
            try
            {
                PlayerStore store = PlayerStore.Instance;
                if (store != null && ReferenceEquals(store.currentNegociatedItem, item)) return true;

                EmporiumEntry entry = EmporiumEntry.Instance;
                if (entry == null) return false;

                GameGridInventory back = entry.backInvinvElement;
                return back != null && ReferenceEquals(item.parentInventory, back);
            }
            catch
            {
                return false;
            }
        }

        private static void SafeRun(Action<GameItem> action, GameItem item)
        {
            if (action == null) return;
            try { action(item); }
            catch (Exception ex) { Log.Debug("sale refusal: previous counter callback failed: " + ex.Message); }
        }

        private static string Rule(VisitorDef def)
        {
            string ids = def.RefuseSaleIds.Count == 0 ? "" : "ids=" + string.Join(",", def.RefuseSaleIds.ToArray());
            string tags = def.RefuseSaleTags.Count == 0 ? "" : "tags=" + string.Join(",", def.RefuseSaleTags.ToArray());
            string types = def.RefuseSaleTypes.Count == 0 ? "" : "types=" + string.Join(",", def.RefuseSaleTypes.ToArray());
            string unless = def.RefuseSaleUnlessTags.Count == 0 ? "" : "unless=" + string.Join(",", def.RefuseSaleUnlessTags.ToArray());
            string unlessIds = def.RefuseSaleUnlessIds.Count == 0 ? "" : "unlessIds=" + string.Join(",", def.RefuseSaleUnlessIds.ToArray());
            return (ids + " " + tags + " " + types + " " + unless + " " + unlessIds).Trim();
        }
    }
}