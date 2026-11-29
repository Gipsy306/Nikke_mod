using System;
using System.Collections.Generic;
using UnityEngine;

namespace Nikke
{
    /// <summary>
    /// Registers every Content/locations/*.json entry as a real after-hours
    /// destination. Arrival, availability, actions and the people standing there
    /// are all data-driven; the panel is built from the same definition.
    ///
    /// The game owns travel, the map, saving and the return trip. We own the
    /// panel and the effects, which is exactly the seam a content mod wants.
    /// </summary>
    internal static class LocationSystem
    {
        private static readonly Dictionary<string, string> Messages =
            new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        /// <summary>Locations entered while their EnterIf failed (shutter closed).</summary>
        private static readonly Dictionary<string, bool> Blocked =
            new Dictionary<string, bool>(StringComparer.OrdinalIgnoreCase);

        private static readonly Dictionary<string, CustomUIBuilder> Builders =
            new Dictionary<string, CustomUIBuilder>(StringComparer.OrdinalIgnoreCase);

        public static void Register()
        {
            foreach (LocationDef def in ContentDb.Locations)
            {
                LocationDef captured = def;
                try
                {
                    DelegateAfterhourLocation location = ModHelper.AddAfterhourLocation(
                        Ids.ModId,
                        captured.Id,
                        () => Loc.LocationName(captured.Id, captured.Name),
                        () => OnArrive(captured),
                        () => OnLeave(captured),
                        builder => BuildPanel(captured, builder),
                        ImageKey(captured),
                        BackgroundKey(captured),
                        string.IsNullOrEmpty(captured.Ambience) ? null : captured.Ambience,
                        () => IsDiscovered(captured),
                        () => IsAvailable(captured));

                    // DelegateAfterhourLocation exposes its flags read-only; the
                    // defaults (bag allowed, no store counters) are what a custom
                    // destination wants. If you need counters, subclass
                    // AfterhourLocation instead and pass it to the other overload.
                    if (captured.Scavenge != null)
                        Log.Info("scavenge location " + captured.Id + ": " + captured.Scavenge.Destinations.Count
                                 + " destination(s), " + captured.Scavenge.Attempts + " searches/day");
                    if (location == null) Log.Warn("location " + captured.Id + ": registration returned null");
                }
                catch (Exception ex)
                {
                    Log.Error("register location " + captured.Id + ": " + ex.Message);
                }
            }

            Log.Info(ContentDb.Locations.Count + " night locations registered");
        }

        /// <summary>
        /// Turns "nk_bg_boiler" into "nikke:nk_bg_boiler".
        ///
        /// MapUIManager.ResolveBackground -> CustomUIManager.GetSprite, which accepts
        /// "modId:spriteKey" and then reads the mod's Textures/Paper sprites. A key
        /// that already carries a ':' is passed through untouched, so vanilla
        /// backgrounds can still be referenced explicitly.
        /// </summary>
        private static string BackgroundKey(LocationDef def)
        {
            if (string.IsNullOrEmpty(def.Background)) return "";
            return def.Background.IndexOf(':') >= 0 ? def.Background : Ids.ModId + ":" + def.Background;
        }

        /// <summary>
        /// Travel-card thumbnail. TransitUI.ResolveImage -> CustomUIManager.GetSprite,
        /// which accepts "modId:spriteKey"; without a key the card shows the literal
        /// "IMAGE PLACEHOLDER" text.
        /// </summary>
        private static string ImageKey(LocationDef def)
        {
            string key = !string.IsNullOrEmpty(def.Image) ? def.Image : def.Background;
            if (string.IsNullOrEmpty(key)) return "";
            return key.IndexOf(':') >= 0 ? key : Ids.ModId + ":" + key;
        }

        private static bool IsDiscovered(LocationDef def) =>
            PlayerState.Flag("discovered." + def.Id) || Conditions.All(def.DiscoverIf);

        /// <summary>Window id the game uses for the after-hours location panel.</summary>
        private const string PanelWindowId = "afterhour_location";

        /// <summary>
        /// Hides the game's location panel while a child UI (the surface search
        /// window) is open. Hide/Show keeps the panel's own Return button intact -
        /// closing it would destroy the only way back to the store.
        /// </summary>
        internal static void HidePanel()
        {
            try
            {
                CustomUIManager ui = CustomUIManager.Instance;
                if (ui == null) return;
                CustomUIWindow window = ui.GetWindow(PanelWindowId);
                if (window != null) window.Hide();
            }
            catch (Exception ex)
            {
                Log.Warn("hide location panel: " + ex.Message);
            }
        }

        internal static void ShowPanel()
        {
            try
            {
                CustomUIManager ui = CustomUIManager.Instance;
                if (ui == null) return;
                CustomUIWindow window = ui.GetWindow(PanelWindowId);
                if (window != null) window.Show();
            }
            catch (Exception ex)
            {
                Log.Warn("show location panel: " + ex.Message);
            }
        }

        private static bool IsAvailable(LocationDef def) =>
            PlayerState.Flag("discovered." + def.Id) || Conditions.All(def.AvailableIf);

        private static void OnArrive(LocationDef def)
        {
            Log.Guard("arrive " + def.Id, () =>
            {
                bool allowed = Conditions.Ok(def.EnterIf);
                Blocked[def.Id] = !allowed;

                if (!allowed)
                {
                    // "You are too late": stay at the door, show the reason, and let
                    // the game's Return button take the player back.
                    string reason = Loc.Or("loc." + def.Id + ".blocked", def.EnterBlockedText);
                    Message(def.Id, string.IsNullOrEmpty(reason)
                        ? Loc.Ui("loc.blocked", "You cannot enter right now.")
                        : reason);
                    Log.Info("location " + def.Id + ": entry blocked");
                    return;
                }

                Message(def.Id, null);
                PlayerState.AddLocationVisit(def.Id);
                Effects.Run(def.OnArrive);

                // The stage sprite is assigned by MapUIManager around the same time
                // this runs, so fit immediately and once more a moment later.
                FitStage(def);
                ModHelper.Delay(Ids.ModId, 0.15f, () => FitStage(def));

                QuestSystem.Tick();
            });
        }

        private static void OnLeave(LocationDef def)
        {
            Log.Guard("leave " + def.Id, () =>
            {
                Effects.Run(def.OnLeave);
                ResetStage();
            });
        }

        /// <summary>
        /// Fits the stage background into the camera view.
        ///
        /// MapUIManager.ShowStage drops the sprite on a SpriteRenderer at world
        /// origin with scale 1 and never fits it to the camera. Our backgrounds are
        /// 1920x1080 at 100 PPU (19.2 x 10.8 units), so on any camera whose view is
        /// smaller the edges get cropped. "Contain" (min scale) keeps the whole image
        /// visible; the stage is then centred on the camera.
        /// </summary>
        private static void FitStage(LocationDef def)
        {
            if (string.IsNullOrEmpty(def.Background)) return;

            Log.Guard("fit stage " + def.Id, () =>
            {
                SpriteRenderer stage = FindStage();
                if (stage == null || stage.sprite == null) return;
                FitStageSprite(stage, def.Id);
            });
        }

        /// <summary>
        /// Swaps the stage sprite at runtime (surface destinations) and re-fits it into
        /// the camera view. The sprite may live in Textures/Paper, which GetModSprite
        /// resolves through the mod's PaperSprites dictionary.
        /// </summary>
        internal static void SetStageSprite(string key)
        {
            if (string.IsNullOrEmpty(key)) return;

            Log.Guard("stage sprite " + key, () =>
            {
                CustomUIManager ui = CustomUIManager.Instance;
                if (ui == null) return;

                Sprite sprite = ui.GetModSprite(Ids.ModId, key, false);
                if (sprite == null)
                {
                    Log.Warn("stage sprite '" + key + "' not found under Textures/Paper/");
                    return;
                }

                SpriteRenderer stage = FindStage();
                if (stage == null)
                {
                    Log.Warn("stage sprite '" + key + "': AfterhourStage not found");
                    return;
                }

                stage.sprite = sprite;
                FitStageSprite(stage, key);
            });
        }

        private static void FitStageSprite(SpriteRenderer stage, string label)
        {
            if (stage == null || stage.sprite == null) return;

            Camera camera = FindCamera(stage);
            if (camera == null) return;

            Bounds bounds = stage.sprite.bounds;
            if (bounds.size.x <= 0f || bounds.size.y <= 0f) return;

            float viewHeight = camera.orthographicSize * 2f;
            float viewWidth = viewHeight * camera.aspect;
            float scale = Mathf.Min(viewWidth / bounds.size.x, viewHeight / bounds.size.y);

            stage.transform.localScale = new Vector3(scale, scale, 1f);
            stage.transform.position = new Vector3(camera.transform.position.x, camera.transform.position.y, 0f);

            Log.Debug("stage fit " + label + ": view=" + viewWidth.ToString("0.0") + "x" + viewHeight.ToString("0.0")
                      + " sprite=" + bounds.size.x.ToString("0.0") + "x" + bounds.size.y.ToString("0.0")
                      + " scale=" + scale.ToString("0.000"));
        }

        /// <summary>
        /// The stage is a GameObject named "AfterhourStage" created by MapUIManager.
        /// Looking it up by name avoids depending on a private field; the reflection
        /// path stays as a fallback in case the name changes.
        /// </summary>
        private static SpriteRenderer FindStage()
        {
            try
            {
                GameObject stageObject = GameObject.Find("AfterhourStage");
                if (stageObject != null)
                {
                    SpriteRenderer renderer = stageObject.GetComponent<SpriteRenderer>();
                    if (renderer != null) return renderer;
                }
            }
            catch { }

            try
            {
                MapUIManager map = MapUIManager.Instance;
                return map == null ? null : ModReflect.Get(map, "stage") as SpriteRenderer;
            }
            catch
            {
                return null;
            }
        }

        /// <summary>
        /// Picks the camera that actually renders the stage: the night map may use its
        /// own camera, so Camera.main is only a preference, not a guarantee.
        /// </summary>
        private static Camera FindCamera(SpriteRenderer stage)
        {
            try
            {
                int layerMask = 1 << stage.gameObject.layer;

                Camera main = Camera.main;
                if (main != null && main.orthographic && (main.cullingMask & layerMask) != 0)
                    return main;

                foreach (Camera candidate in Camera.allCameras)
                {
                    if (candidate == null || !candidate.orthographic) continue;
                    if ((candidate.cullingMask & layerMask) == 0) continue;
                    return candidate;
                }

                // Last resort: keep the previous behaviour rather than not fitting.
                if (main != null && main.orthographic) return main;
                foreach (Camera candidate in Camera.allCameras)
                    if (candidate != null && candidate.orthographic) return candidate;
            }
            catch { }

            return null;
        }

        /// <summary>
        /// Restores the shared stage transform so vanilla backgrounds are not stuck
        /// with our fit scale.
        /// </summary>
        private static void ResetStage()
        {
            Log.Guard("reset stage", () =>
            {
                SpriteRenderer stage = FindStage();
                if (stage == null) return;

                stage.transform.localScale = Vector3.one;
                stage.transform.position = Vector3.zero;
            });
        }

        // ------------------------------------------------------------------
        // panel
        // ------------------------------------------------------------------

        private static void BuildPanel(LocationDef def, CustomUIBuilder builder)
        {
            if (builder == null) return;
            Builders[def.Id] = builder;

            // The game creates the after-hours panel with its default (small) size.
            // Growing it here is what stops the description and the action list from
            // being squeezed; the values also respect the UiTheme window scale.
            try
            {
                builder.SetSize(UiTheme.W(640f), UiTheme.H(640f));
                builder.Center();
            }
            catch (Exception ex)
            {
                Log.Warn("location panel size: " + ex.Message);
            }

            // The after-hours panel must not be closable: closing it leaves the
            // player at the location with no panel and no way back to the store.
            // The game's own Return button (appended after BuildPanel) stays.
            UiKit.HideCloseButton(builder, def.Id);

            string name = Loc.LocationName(def.Id, def.Name);
            string title = Loc.Or("loc." + def.Id + ".header", def.Header ?? name);
            string desc = Loc.LocationDesc(def.Id, def.Desc);

            builder.AddHeader(title, "loc_header");
            if (!string.IsNullOrEmpty(desc)) builder.Paragraph(Text.Expand(desc), "loc_desc");
            builder.AddSeparator("loc_sep", 6);

            // Blocked entry: only the reason and the game's Return button.
            bool blocked;
            if (Blocked.TryGetValue(def.Id, out blocked) && blocked)
            {
                string reason = Message(def.Id, null);
                if (!string.IsNullOrEmpty(reason))
                    builder.AddWarning(Text.Expand(reason), "loc_blocked");
                UiKit.ApplyFontScale(builder);
                ScheduleDockReturn(def.Id);
                return;
            }

            builder.AddLabel(Loc.Ui("common.credits", "Credits") + ": " + Game.Cash(), "loc_credits");
            builder.AddLabel(Loc.Ui("status.night", "Nights") + ": " + PlayerState.Night
                             + "    " + Loc.Ui("common.heat", "Heat") + ": " + PlayerState.Heat, "loc_state");

            string message = Message(def.Id, null);
            if (!string.IsNullOrEmpty(message))
                builder.AddWarning(Text.Expand(message), "loc_message");

            // Scavenging hubs only hand out destinations; the search UI is a window
            // of our own (SurfaceWindow), so this panel is never rebuilt and the
            // game's Return button survives.
            if (def.Scavenge != null)
            {
                builder.AddSeparator("loc_sep2", 6);

                if (SurfaceScavenging.ElevatorUsedToday)
                {
                    builder.AddWarning("今晚电梯已经送你去过地面了。剩下的时间只够守在店里。",
                        "loc_elevator_used");
                    UiKit.ApplyFontScale(builder);
                    ScheduleDockReturn(def.Id);
                    return;
                }

                builder.AddLabel("选择目的地：", "loc_scav_prompt");

                foreach (ScavengeDestinationDef destination in def.Scavenge.Destinations)
                {
                    if (destination == null || string.IsNullOrEmpty(destination.Id)) continue;

                    ScavengeDestinationDef captured = destination;
                    bool locked = SurfaceScavenging.IsLocked(captured);
                    string label = Loc.Or("scav.dest." + captured.Id, captured.Label ?? captured.Id);
                    string tooltip = string.IsNullOrEmpty(captured.Desc) ? "" : captured.Desc;
                    if (locked) tooltip = string.IsNullOrEmpty(tooltip) ? "尚未解锁。" : tooltip + "\n（尚未解锁）";

                    builder.BeginRow(8f, TextAnchor.MiddleCenter);

                    Sprite thumb = Thumbnail(captured.Thumb);
                    if (thumb != null)
                    {
                        builder.AddImage(thumb, 120f, 68f, "loc_thumb_" + captured.Id);
                        if (!string.IsNullOrEmpty(tooltip)) builder.WithTooltip(tooltip);
                    }

                    builder.AddButton(
                        locked ? label + "（未解锁）" : label,
                        () => OpenDestination(def, captured, locked),
                        "loc_scav_go_" + captured.Id);
                    if (!string.IsNullOrEmpty(tooltip)) builder.WithTooltip(tooltip);

                    builder.End();
                }

                UiKit.ApplyFontScale(builder);
                ScheduleDockReturn(def.Id);
                return;
            }

            builder.AddSeparator("loc_sep2", 6);

            // Scroll only the long part (people + actions). The header and the
            // navigation row stay fixed, and the game's own Return button is appended
            // after BuildPanel, so it never ends up inside our scroll area.
            builder.BeginScrollFlexible(UiTheme.H(360f));

            // ---- people -------------------------------------------------------
            List<NpcDef> npcs = ContentDb.NpcsAt(def.Id);
            if (npcs.Count > 0)
            {
                builder.AddHeader(Loc.Ui("loc.people", "People"), "loc_people_header");
                for (int i = 0; i < npcs.Count; i++)
                {
                    NpcDef npc = npcs[i];
                    string label = Loc.NpcName(npc.Id, npc.Name);
                    string role = Loc.NpcTitle(npc.Id, npc.Title);
                    if (!string.IsNullOrEmpty(role)) label += " - " + role;

                    string npcId = npc.Id;
                    builder.AddButton(label, () => DialogueWindow.Open(npcId), "loc_npc_" + i);
                }
                builder.AddSeparator("loc_sep3", 6);
            }

            // ---- actions ------------------------------------------------------
            int actions = 0;
            for (int i = 0; i < def.Actions.Count; i++)
            {
                LocationActionDef action = def.Actions[i];
                if (!Conditions.Ok(action.If)) continue;

                string label = Loc.Or("loc." + def.Id + ".action." + i, action.Label);
                if (action.Price > 0) label += "  (" + action.Price + ")";

                LocationActionDef captured = action;
                builder.AddButton(Text.Expand(label), () => RunAction(def, captured), "loc_action_" + i);
                actions++;
            }

            if (actions > 0) builder.AddSeparator("loc_sep4", 6);
            builder.End();

            // ---- chapter-wide navigation -------------------------------------
            // A destination that has neither people nor actions is a place you only
            // look at for now: keep the panel to the game's Return button.
            if (npcs.Count > 0 || actions > 0)
            {
                builder.BeginRow(6f, UnityEngine.TextAnchor.MiddleCenter);
                builder.AddButton(Loc.Ui("journal.open", "Journal"), () => JournalWindow.Open(), "loc_journal");
                builder.End();
            }

            // The location panel is shown by the game, not by us, so the font pass
            // happens here rather than in a Show helper.
            UiKit.ApplyFontScale(builder);
            ScheduleDockReturn(def.Id);
        }

        private static void RunAction(LocationDef location, LocationActionDef action)
        {
            Log.Guard("location action " + location.Id, () =>
            {
                if (action.Price > 0 && !Game.Spend(action.Price))
                {
                    // No panel rebuild: rebuilding the game's after-hours panel would
                    // delete its Return button and strand the player.
                    Toast.Show(Loc.Ui("common.no_credits", "Not enough credits."));
                    return;
                }

                if (!string.IsNullOrEmpty(action.Shop)) { ShopWindow.Open(action.Shop); return; }
                if (!string.IsNullOrEmpty(action.Dialogue)) { DialogueWindow.Open(action.Dialogue); return; }
                if (!string.IsNullOrEmpty(action.Doc)) { Documents.Open(action.Doc); return; }
                if (!string.IsNullOrEmpty(action.Panel)) { PanelWindow.Open(action.Panel); return; }

                Effects.Run(action.Effects);
                QuestSystem.Tick();
            });
        }

        private static Sprite Thumbnail(string key)
        {
            if (string.IsNullOrEmpty(key)) return null;
            try
            {
                CustomUIManager ui = CustomUIManager.Instance;
                return ui == null ? null : ui.GetModSprite(Ids.ModId, key, true);
            }
            catch (Exception ex)
            {
                Log.Debug("location thumbnail " + key + ": " + ex.Message);
                return null;
            }
        }

        private static void OpenDestination(LocationDef def, ScavengeDestinationDef destination, bool locked)
        {
            if (locked)
            {
                Toast.Show("这个地点还没有解锁。");
                return;
            }

            // One elevator trip per night: remember it before the panel goes away.
            SurfaceScavenging.MarkElevatorUsed();
            SurfaceWindow.Open(def, destination);
        }

        /// <summary>The game appends its Return button after BuildPanel; dock it bottom-right.</summary>
        private static void ScheduleDockReturn(string locationId)
        {
            ModHelper.Delay(Ids.ModId, 0.1f, () => DockReturnButton(locationId));
        }

        private static void DockReturnButton(string locationId)
        {
            try
            {
                CustomUIManager ui = CustomUIManager.Instance;
                if (ui == null) return;

                CustomUIWindow window = ui.GetWindow(PanelWindowId);
                if (window == null) return;

                RectTransform root = window.Rect;
                if (root == null) return;

                string label = null;
                try { label = LocHelper.GetLocalizedUI("afterhour_return_action", System.Array.Empty<object>()); }
                catch { }

                Transform target = null;
                foreach (UnityEngine.UI.Button button in root.GetComponentsInChildren<UnityEngine.UI.Button>(true))
                {
                    if (button == null) continue;
                    TMPro.TextMeshProUGUI text = button.GetComponentInChildren<TMPro.TextMeshProUGUI>(true);
                    if (text == null || string.IsNullOrEmpty(text.text)) continue;
                    if (!string.IsNullOrEmpty(label) && text.text.Trim() != label.Trim()) continue;
                    target = button.transform;
                    break;
                }

                if (target == null && window.ContentRoot != null && window.ContentRoot.childCount > 0)
                    target = window.ContentRoot.GetChild(window.ContentRoot.childCount - 1);

                RectTransform rect = target as RectTransform;
                if (rect == null) return;

                rect.SetParent(root, false);
                rect.anchorMin = new Vector2(1f, 0f);
                rect.anchorMax = new Vector2(1f, 0f);
                rect.pivot = new Vector2(1f, 0f);
                rect.anchoredPosition = new Vector2(-16f, 16f);
                rect.SetAsLastSibling();

                Log.Info("location " + locationId + ": return button docked bottom-right");
            }
            catch (Exception ex)
            {
                Log.Warn("dock return button: " + ex.Message);
            }
        }

        private static void Rebuild(LocationDef def)
        {
            if (!Builders.TryGetValue(def.Id, out CustomUIBuilder builder)) return;
            UiKit.Rebuild(builder, next => BuildPanel(def, next));
        }

        /// <summary>Set (value != null) or read the transient line shown in a location panel.</summary>
        public static string Message(string id, string value)
        {
            if (value != null) Messages[id] = value;
            return Messages.TryGetValue(id, out string message) ? message : "";
        }

        /// <summary>Force a panel refresh after an external effect changed state.</summary>
        public static void Refresh(string locationId)
        {
            if (ContentDb.Location(locationId) is LocationDef def) Rebuild(def);
        }
    }
}