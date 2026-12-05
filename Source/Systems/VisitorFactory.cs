using System;
using System.Collections.Generic;
using UnityEngine;

namespace Nikke
{
    /// <summary>
    /// Builds a real daytime customer (StoreClient) from a VisitorDef.
    ///
    /// The game ships ten client archetypes in StoreClientFactionSetup (scav,
    /// worker, lower/upper citizen, security, tourist, rev, black market, church,
    /// cartel). Each one wires faction tags, buying rules, speech and pricing; we
    /// reuse them instead of hand-rolling a client, because a half-configured
    /// StoreClient breaks the trade UI in subtle ways.
    ///
    /// On top of the archetype we set: id, name, sprite, intent, budget, an
    /// optional buying filter, and the arrival/leave callbacks. The vanilla
    /// conversation (mainDialogue) is deliberately cleared - the framework opens
    /// its own dialogue window, which is data-defined and localized.
    /// </summary>
    internal static class VisitorFactory
    {
        private static readonly HashSet<string> Kinds =
            new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "regular", "special" };
        private static readonly HashSet<string> Archetypes =
            new HashSet<string>(StringComparer.OrdinalIgnoreCase)
            {
                "scav", "worker", "lower", "upper", "security",
                "tourist", "rev", "blackmarket", "church", "cartel",
            };

        private static readonly HashSet<string> LoggedArchetypes =
            new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        private static readonly HashSet<string> Intents =
            new HashSet<string>(StringComparer.OrdinalIgnoreCase)
            {
                "buy", "sell", "sellNoBuy", "trade", "dialogue", "barter", "wholesale",
            };

        /// <summary>True for the ten archetypes the game itself ships.</summary>
        public static bool IsVanillaArchetype(string value) =>
            !string.IsNullOrEmpty(value) && Archetypes.Contains(value.Trim());

        /// <summary>
        /// True for a vanilla archetype or a content-defined one
        /// (Content/archetypes/*.json, referenced as "basedOn": "&lt;id&gt;").
        /// </summary>
        public static bool IsKnownArchetype(string value)
        {
            if (string.IsNullOrEmpty(value)) return false;
            string key = value.Trim();
            return Archetypes.Contains(key) || ContentDb.Archetype(key) != null;
        }

        public static bool IsKnownIntent(string value) =>
            !string.IsNullOrEmpty(value) && Intents.Contains(value.Trim());

        /// <summary>
        /// Decides the visitor's kind. An explicit "kind" wins; otherwise a visitor
        /// with a dialogue is special and one without is an ordinary shopper. This
        /// keeps old content working without a schema migration.
        /// </summary>
        public static bool IsSpecial(VisitorDef def)
        {
            if (def == null) return false;

            string kind = (def.Kind ?? "").Trim();
            if (kind.Length == 0) return !string.IsNullOrEmpty(def.Dialogue);

            return kind.Equals("special", StringComparison.OrdinalIgnoreCase);
        }

        public static bool IsKnownKind(string value) =>
            string.IsNullOrEmpty(value) || Kinds.Contains(value.Trim());

        /// <summary>
        /// True when a special visitor's tree should run through the game's bubble
        /// UI instead of the mod window. Bubbles are the default because the
        /// customer is physically standing at the counter; "window" restores the
        /// old centered window for content that wants a full-page read.
        /// </summary>
        public static bool UsesBubbleDialogue(VisitorDef def)
        {
            if (def == null || string.IsNullOrEmpty(def.Dialogue)) return false;

            string ui = (def.Ui ?? "").Trim();
            return !ui.Equals("window", StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>The upper-body portrait the counter should show for this visitor.</summary>
        internal static Sprite CounterPortrait(VisitorDef def) => LoadCounterPortrait(def);

        public static StoreClient Build(VisitorDef def)
        {
            if (def == null) return null;

            var client = new StoreClient();
            ArchetypeDef custom = ApplyArchetype(client, def.BasedOn);
            ApplyOverrides(client, def);

            client.AddBasicDialog();
            client.CompleteClientCreation(false);

            // CompleteClientCreation picks the item-exposure rule from clientFaction.
            // A custom faction is unknown to it, so it lands on the basic rule; put
            // the baseline's rule back so a Nikke inspects goods like a citizen does.
            if (custom != null && !string.IsNullOrEmpty(custom.Faction))
                client.canClientExposeFeature = ExposureFunc(custom.BasedOn);

            ModHelper.SetClientSource(client, Ids.ModId);
            return client;
        }

        // ------------------------------------------------------------------

        /// <summary>
        /// Resolves "basedOn": a content archetype (Content/archetypes/*.json) is
        /// applied on top of its vanilla baseline, anything else is a vanilla
        /// archetype name.
        /// </summary>
        private static ArchetypeDef ApplyArchetype(StoreClient client, string basedOn)
        {
            string key = (basedOn ?? "lower").Trim();
            ArchetypeDef custom = ContentDb.Archetype(key);
            if (custom != null)
            {
                ApplyVanillaArchetype(client,
                    string.IsNullOrEmpty(custom.BasedOn) ? "lower" : custom.BasedOn);
                ApplyCustomArchetype(client, custom);
                return custom;
            }

            ApplyVanillaArchetype(client, key);
            return null;
        }

        /// <summary>
        /// The item-exposure rule each vanilla archetype gets inside
        /// StoreClient.CompleteClientCreation, keyed by the baseline name.
        /// </summary>
        private static Func<ItemFeature, StoreClient, bool> ExposureFunc(string basedOn)
        {
            switch ((basedOn ?? "").Trim().ToLowerInvariant())
            {
                case "scav": return ClientCanExposeFunc.ScavClientExposeCapacity;
                case "lower":
                case "blackmarket": return ClientCanExposeFunc.LLClientExposeCapacity;
                case "security": return ClientCanExposeFunc.SecClientExposeCapacity;
                case "tourist": return ClientCanExposeFunc.TouristClientExposeCapacity;
                case "upper": return ClientCanExposeFunc.ULClientExposeCapacity;
                case "rev": return ClientCanExposeFunc.RevClientExposeCapacity;
                default: return ClientCanExposeFunc.BasicClientExposeCapacity;
            }
        }

        private static void ApplyVanillaArchetype(StoreClient client, string basedOn)
        {
            switch ((basedOn ?? "lower").Trim().ToLowerInvariant())
            {
                case "scav":
                    StoreClientFactionSetup.InitScav(client);
                    client.spriteName = SpriteDict.GetRandomScavSpriteName();
                    break;

                case "worker":
                    StoreClientFactionSetup.InitWorker(client);
                    client.spriteName = SpriteDict.GetRandomLowerLevelSpriteName();
                    break;

                case "upper":
                    StoreClientFactionSetup.InitUpperLevelCitizen(client);
                    client.spriteName = SpriteDict.GetRandomUpperSpriteName();
                    break;

                case "security":
                    StoreClientFactionSetup.InitSecurity(client);
                    client.spriteName = SpriteDict.GetRandomSecSpriteName();
                    break;

                case "tourist":
                    StoreClientFactionSetup.InitTourist(client);
                    client.spriteName = SpriteDict.GetRandomUpperSpriteName();
                    break;

                case "rev":
                    StoreClientFactionSetup.InitRev(client);
                    client.spriteName = SpriteDict.GetRandomRevSpriteName();
                    break;

                case "blackmarket":
                    StoreClientFactionSetup.InitBlackMarket(client);
                    client.spriteName = SpriteDict.GetRandomShadySpriteName();
                    break;

                case "church":
                    StoreClientFactionSetup.InitChurch(client);
                    client.spriteName = SpriteDict.GetRandomRevSpriteName();
                    break;

                case "cartel":
                    StoreClientFactionSetup.InitCartel(client);
                    client.spriteName = SpriteDict.GetRandomShadySpriteName();
                    break;

                default:
                    StoreClientFactionSetup.InitLowerLevelCitizen(client);
                    client.spriteName = SpriteDict.GetRandomLowerLevelSpriteName();
                    break;
            }
        }

        /// <summary>
        /// Applies the content-defined parts of a custom identity on top of the
        /// vanilla baseline chosen by its "basedOn".
        /// </summary>
        private static void ApplyCustomArchetype(StoreClient client, ArchetypeDef archetype)
        {
            if (!string.IsNullOrEmpty(archetype.Faction))
                client.clientFaction = archetype.Faction.Trim();

            foreach (string tag in archetype.Tags)
                if (!string.IsNullOrEmpty(tag)) client.AddTag(tag.Trim());

            if (archetype.BuyPriceModifier != 0) client.buyPriceModifier = archetype.BuyPriceModifier;
            if (archetype.SellPriceModifier != 0) client.sellPriceModifier = archetype.SellPriceModifier;

            if (!string.IsNullOrEmpty(archetype.BubbleColor))
                client.bubbleColor = archetype.BubbleColor.Trim();

            if (archetype.BuyTags.Count > 0)
            {
                client.clientBuyingTagList.Clear();
                foreach (string tag in archetype.BuyTags)
                    if (!string.IsNullOrEmpty(tag)) client.clientBuyingTagList.Add(tag.Trim());
            }

            if (archetype.BuyIds.Count > 0)
            {
                client.clientBuyingIdList.Clear();
                foreach (string id in archetype.BuyIds)
                    if (!string.IsNullOrEmpty(id)) client.clientBuyingIdList.Add(id.Trim());
            }

            if (LoggedArchetypes.Add(archetype.Id))
                Log.Info("visitor archetype: " + archetype.Id + " (based on " + archetype.BasedOn
                         + ", faction " + (string.IsNullOrEmpty(archetype.Faction) ? "inherit" : archetype.Faction) + ")");
        }

        private static void ApplyOverrides(StoreClient client, VisitorDef def)
        {
            client.identifier = def.Id;

            string name = Loc.Or("visitor." + def.Id + ".name", def.Name);
            if (!string.IsNullOrEmpty(name)) client.displayName = name;

            // Custom appearance: an explicit "sprite" or the visitor id, resolved against
            // the mod's own Sprites. Registration must happen for BOTH cases - a bare
            // spriteName is unknown to SpriteDict and the game swaps in a scavenger.
            string portraitKey = string.IsNullOrEmpty(def.Sprite) ? def.Id : def.Sprite;
            EnsurePortrait(client, portraitKey, def.Pivot, def.Scale, def.PivotY);

            client.clientIntent = ParseIntent(def.Intent);

            int min = Math.Max(0, def.BudgetMin);
            int max = Math.Max(min, def.BudgetMax);
            client.SetClientBudget(min, max - min);

            // Native wholesale. The game computes total + percentage, so a discount
            // is a NEGATIVE percentage: -90 pays 10% (一折).
            if (def.WholesaleDiscount != 0)
            {
                client.isOfferWholesale = true;
                client.wholesaleDiscount = Mathf.Clamp(def.WholesaleDiscount, -99, -1);
            }

            // A visitor with an explicit filter buys only what the chapter says.
            if (def.BuyTags.Count > 0)
            {
                client.clientBuyingTagList.Clear();
                foreach (string tag in def.BuyTags)
                    if (!string.IsNullOrEmpty(tag)) client.clientBuyingTagList.Add(tag);
            }

            if (def.BuyIds.Count > 0)
            {
                client.clientBuyingIdList.Clear();
                foreach (string id in def.BuyIds)
                    if (!string.IsNullOrEmpty(id)) client.clientBuyingIdList.Add(id);
            }

            // "sellNoBuy" must really not buy: the game's SELLNBUY intent will
            // switch to a buying screen when the client's buy lists match a counter
            // item, so clear them unless the author asked for the two-way "trade"
            // intent (which keeps the lists and is documented as buy + sell).
            if (string.Equals((def.Intent ?? "").Trim(), "sellNoBuy", StringComparison.OrdinalIgnoreCase))
            {
                client.clientBuyingTagList.Clear();
                client.clientBuyingIdList.Clear();
            }

            // Reputation on trade: the client's onItemBought fires with the sale
            // value every time the player sells it something. Sum the values and
            // convert them to standing when the deal is accepted. Chained, so a
            // vanilla/archetype callback is not replaced.
            if (!string.IsNullOrEmpty(def.RepFaction) && def.RepPerValue > 0)
            {
                int earned = 0;
                System.Action<GameItem, int> previousBought = client.onItemBought;
                client.onItemBought = (item, value) =>
                {
                    try { previousBought?.Invoke(item, value); }
                    catch (Exception ex) { Log.Debug("visitor onItemBought: " + ex.Message); }
                    if (value > 0) earned += value;
                };

                System.Action previousAccepted = client.onDealAccepted;
                client.onDealAccepted = () =>
                {
                    try { previousAccepted?.Invoke(); }
                    catch (Exception ex) { Log.Debug("visitor onDealAccepted: " + ex.Message); }
                    if (earned <= 0) return;

                    int gain = Math.Max(1, earned / Math.Max(1, def.RepPerValue));
                    PlayerState.AddRep(def.RepFaction, gain);
                    int now = PlayerState.Rep(def.RepFaction);
                    FactionDef faction = ContentDb.Faction(def.RepFaction);
                    string factionName = faction == null || string.IsNullOrEmpty(faction.Name)
                        ? def.RepFaction
                        : faction.Name;
                    Log.Info("visitor " + def.Id + ": " + def.RepFaction + " +" + gain
                             + " (value " + earned + ", now " + now + ")");
                    Toast.Show(factionName + "信任 +" + gain + "（当前 " + now + "）");
                    earned = 0;
                };
            }

            // Track what the visitor earned from selling (stock chancePerEarned) and
// remember one-shot ("once") stock entries after the player buys them.
            if (def.Stock != null && def.Stock.Count > 0)
            {
                System.Action<GameItem, int> previousStockSold = client.onItemSold;
                client.onItemSold = (item, value) =>
                {
                    try { previousStockSold?.Invoke(item, value); }
                    catch (Exception ex) { Log.Debug("visitor onItemSold: " + ex.Message); }

                    if (value > 0)
                        PlayerState.AddCounter(VisitorSystem.EarnedKey(def.Id), value);

                    if (item == null) return;
                    foreach (VisitorStockDef stock in def.Stock)
                    {
                        if (stock == null || !stock.Once) continue;
                        if (!item.IsID(stock.Item)) continue;
                        PlayerState.SetFlag(VisitorSystem.SoldKey(def.Id, stock.Item), true);
                        Log.Info("visitor stock " + def.Id + ": one-shot '" + stock.Item + "' sold");
                    }
                };
            }

            client.dismissable = def.Dismissable;

            // Two kinds of daytime customer:
            //
            //   special -> clear the vanilla speech and let our window do the talking.
            //              StoreUIManager null-checks mainDialogue, so this is safe.
            //   regular -> keep (or replace) mainDialogue. The game plays it as
            //              one-way lines and writes them into the recorder, which is
            //              exactly what an ordinary shopper should do.
            if (IsSpecial(def))
            {
                client.mainDialogue = null;
            }
            else if (def.Speech.Count > 0)
            {
                client.mainDialogue = BuildSpeech(def, client.displayName);
            }

            client.OnArrival = () => VisitorSystem.Arrive(def, client);
            client.OnDismiss = () =>
            {
                SaleRefusal.Detach(client);
                VisitorSystem.Leave(def);
            };
        }

        /// <summary>
        /// Builds a one-way speech chain from VisitorDef.Speech.
        /// The game advances these with a click and records each line; no choices.
        /// </summary>
        private static Dialogue BuildSpeech(VisitorDef def, string speaker)
        {
            Dialogue first = null;
            Dialogue cursor = null;
            Sprite portrait = LoadCounterPortrait(def);

            foreach (string raw in def.Speech)
            {
                string line = Loc.Or(raw, raw);
                if (string.IsNullOrEmpty(line)) continue;

                if (first == null)
                {
                    first = new Dialogue();
                    first.SetText(speaker, Text.Expand(line));
                    if (portrait != null) first.SetPortrait(portrait);
                    cursor = first;
                }
                else
                {
                    cursor = cursor.NextDialogue();
                    cursor.SetText(speaker, Text.Expand(line));
                    if (portrait != null) cursor.SetPortrait(portrait);
                }
            }

            if (first != null)
            {
                first.SetEndAction(() =>
                {
                    Effects.Run(def.OnSpeechEnd);
                    QuestSystem.Tick();
                });
            }
            return first;
        }

        /// <summary>
        /// The counter shows a dialogo portrait, not the walking sprite. Vanilla
        /// clients set one on mainDialogue; ours must too, otherwise the game falls
        /// back to the full-body walk sprite and the character towers over the counter.
        /// Convention: Textures/Items/&lt;visitor id&gt;_portrait.png.
        /// </summary>
        private static Sprite LoadCounterPortrait(VisitorDef def)
        {
            string key = string.IsNullOrEmpty(def.Portrait) ? def.Id + "_portrait" : def.Portrait;

            try
            {
                if (CustomUIManager.Instance == null) return null;
                Sprite sprite = CustomUIManager.Instance.GetModSprite(Ids.ModId, key, true);
                if (sprite == null) Log.Warn("visitor portrait '" + key + "' not found");
                return sprite;
            }
            catch (Exception ex)
            {
                Log.Warn("visitor portrait " + key + ": " + ex.Message);
                return null;
            }
        }

        /// <summary>
        /// Custom client portrait.
        ///
        /// The game resolves a client's appearance through SpriteDict.GetSprite,
        /// which only knows the vanilla dictionary - an unknown key silently falls
        /// back to a random scavenger. Mod art therefore has to be registered into
        /// that dictionary before the client is shown.
        ///
        /// Convention: put the portrait at Textures/Items/&lt;visitor id&gt;.png (or
        /// name it explicitly with "sprite"). The mod loader turns every PNG under
        /// Textures/Items into a Sprite keyed by filename, and GetModSprite hands it
        /// back. No file IO, no extra capability.
        /// </summary>
        internal static bool EnsurePortrait(StoreClient client, string key, string pivot = "center", float scale = 1f, float pivotY = -1f)
        {
            if (string.IsNullOrEmpty(key)) return false;

            try
            {
                if (CustomUIManager.Instance == null)
                {
                    Log.Warn("visitor portrait '" + key + "': CustomUIManager not ready, using the archetype look");
                    return false;
                }

                Sprite sprite = CustomUIManager.Instance.GetModSprite(Ids.ModId, key, true);
                if (sprite == null)
                {
                    // No art shipped under that key: keep the archetype look instead of
                    // letting the game swap in a random scavenger.
                    Log.Warn("visitor portrait '" + key + "' not found under Textures/Items/");
                    return false;
                }

                // Re-slice the same texture to change pivot and/or world size.
                // World size = pixels / PPU, so a 1.25x bigger sprite is PPU/1.25:
                // no second art asset needed for "make it a bit larger".
                bool wantsBottom = !string.IsNullOrEmpty(pivot) && pivot.Equals("bottom", StringComparison.OrdinalIgnoreCase);
                bool customPivot = pivotY >= 0f && pivotY <= 1f;
                float clampedScale = Mathf.Clamp(scale <= 0f ? 1f : scale, 0.05f, 4f);

                // Log the pivot that actually won: "center" alone hides a custom
                // pivotY, which made portrait tuning guesswork.
                string pivotLabel = customPivot
                    ? Mathf.Clamp01(pivotY).ToString("0.00")
                    : wantsBottom ? "bottom" : "center";

                if (customPivot || wantsBottom || !Mathf.Approximately(clampedScale, 1f))
                {
                    Vector2 pivotNorm = customPivot
                        ? new Vector2(0.5f, Mathf.Clamp01(pivotY))
                        : wantsBottom ? new Vector2(0.5f, 0f) : new Vector2(0.5f, 0.5f);
                    Sprite resliced = Sprite.Create(sprite.texture, sprite.rect, pivotNorm,
                        sprite.pixelsPerUnit / clampedScale);
                    if (resliced != null) sprite = resliced;
                }

                SpriteDict dict = SpriteDict.Instance;
                if (dict == null || dict.spriteDictionary == null)
                {
                    Log.Warn("visitor portrait '" + key + "': SpriteDict not ready, using the archetype look");
                    return false;
                }

                dict.spriteDictionary[key] = sprite;
                client.spriteName = key;
                Log.Info("visitor portrait registered: " + key
                         + " (pivot=" + pivotLabel
                         + ", scale=" + clampedScale.ToString("0.00") + ")");
                return true;
            }
            catch (Exception ex)
            {
                Log.Warn("visitor portrait " + key + ": " + ex.Message);
                return false;
            }
        }

        private static StoreClient.ClientIntent ParseIntent(string intent)
        {
            switch ((intent ?? "buy").Trim().ToLowerInvariant())
            {
                case "sell": return StoreClient.ClientIntent.SELL;
                case "sellnobuy": return StoreClient.ClientIntent.SELLNBUY;
                case "trade": return StoreClient.ClientIntent.SELLNBUY;
                case "dialogue": return StoreClient.ClientIntent.DIALOGUE;
                case "barter": return StoreClient.ClientIntent.BARTER;
                case "wholesale": return StoreClient.ClientIntent.WHOLESALE;
                default: return StoreClient.ClientIntent.BUY;
            }
        }
    }
}