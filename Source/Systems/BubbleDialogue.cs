using System;
using System.Collections.Generic;
using UnityEngine;

namespace Nikke
{
    /// <summary>
    /// Plays a data-defined dialogue tree through the GAME's own bubble UI
    /// (DialogUIManager + DialogChoiceBubble), instead of the 720x600 mod window.
    ///
    /// Why: a special daytime customer is already standing at the counter with a
    /// speech bubble. A big centered window covers the customer and the counters.
    /// The vanilla system shows the customer's line in their own bubble and puts
    /// the choices in small bubbles underneath it, which is exactly what a
    /// conversation with someone standing in front of you should look like. The
    /// regular-visitor speech chain (VisitorFactory.BuildSpeech) already uses this
    /// path, so only the graph construction is new here.
    ///
    /// Mapping
    ///   NpcDef node          -> one Dialogue (title "" = customer bubble)
    ///   node.Text            -> the bubble text
    ///   node.OnEnter         -> startAction (runs when the line is displayed)
    ///   node.Choices[i]      -> a choice bubble
    ///   choice.Text          -> the choice bubble label AND the player's echo line
    ///   choice.Next          -> the customer's reply node (chained after the echo)
    ///   choice.If / Once     -> hidden when it does not apply
    ///   choice.Price > 0     -> the bubble is greyed out until the player can pay
    ///
    /// Two vanilla quirks are worked around here:
    ///
    /// 1. Dialogue.AddChoice() silently adds NOTHING when the first argument (the
    ///    GameItem a vanilla choice is attached to) is null, so text-only choices
    ///    are appended to Dialogue.choices directly. The UI path only needs
    ///    choices.Count (DialogUIManager.IsChoice) and Item2/Item3, and HasChoices()
    ///    - which does read Item1 - is used only by the story event handler.
    /// 2. The choice bubble's text comes from the NEXT dialogue's plain text and
    ///    that dialogue is played right after clicking, so the label doubles as the
    ///    player's own line. It reads like a chat log ("我选择A" -> customer replies),
    ///    which is the only shape the native API exposes.
    /// </summary>
    internal static class BubbleDialogue
    {
        /// <summary>Guards against content that chains nodes into a loop.</summary>
        private const int MaxDepth = 24;

        /// <summary>
        /// Builds the graph for a visitor's dialogue. Returns null when the entry
        /// node does not apply right now (its If fails), in which case the visitor
        /// simply walks in without a conversation.
        /// </summary>
        public static Dialogue Build(NpcDef npc, string nodeId, Sprite portrait, Action onLeave = null,
                                     string speaker = null)
        {
            if (npc == null)
            {
                Log.Warn("bubble dialogue: no npc definition");
                return null;
            }

            string entry = string.IsNullOrEmpty(nodeId) ? npc.Entry : nodeId;
            DialogueNodeDef node = Select(npc, entry, out int variant);
            if (node == null || !Conditions.All(node.If)) return null;

            var cache = new Dictionary<string, Dialogue>(StringComparer.OrdinalIgnoreCase);
            return Node(npc, node, variant, portrait, cache, 0, onLeave, speaker);
        }

        // ------------------------------------------------------------------

        private static Dialogue Node(
            NpcDef npc,
            DialogueNodeDef node,
            int variant,
            Sprite portrait,
            Dictionary<string, Dialogue> cache,
            int depth,
            Action onLeave,
            string speaker = null)
        {
            string key = npc.Id + "/" + node.Id + "#" + variant;
            if (cache.TryGetValue(key, out Dialogue cached)) return cached;
            if (depth > MaxDepth)
            {
                Log.Warn("bubble dialogue " + key + ": chain deeper than " + MaxDepth + ", stopping");
                return null;
            }

            // Register before filling in, so a choice that loops back to this node
            // reuses the instance instead of recursing forever.
            var dialogue = new Dialogue();
            cache[key] = dialogue;

            string baseKey = "dlg." + npc.Id + "." + node.Id + (variant > 0 ? ".v" + (variant + 1) : "");

            string body = Loc.Or(baseKey, node.Text);
            if (string.IsNullOrEmpty(body)) body = Loc.Or(baseKey + ".silent", "...");

            dialogue.SetText(speaker ?? "", Text.Expand(body));
            if (portrait != null) dialogue.SetPortrait(portrait);

            if (node.OnEnter != null && node.OnEnter.Count > 0)
                dialogue.SetStartAction(() => Effects.Run(node.OnEnter));

            // The scene ships a fixed number of choice bubbles; asking for more
            // would index past the end of DialogUIManager.dialogChoiceBubbles.
            int capacity = ChoiceBubbleCapacity();
            int shown = 0;

            for (int i = 0; i < node.Choices.Count; i++)
            {
                DialogueChoiceDef choice = node.Choices[i];
                if (choice == null) continue;
                if (!ChoiceVisible(npc, node, i, choice)) continue;

                if (shown >= capacity)
                {
                    Log.Warn("bubble dialogue " + npc.Id + "/" + node.Id + ": only " + capacity
                             + " choice bubble(s) exist, '" + choice.Text + "' was dropped");
                    break;
                }

                string label = Loc.Or(baseKey + ".c" + (i + 1), choice.Text);
                if (string.IsNullOrEmpty(label)) label = "...";
                if (choice.Price > 0) label += "  (" + choice.Price + ")";

                // The echo is what the player says after clicking, and its text is
                // also the bubble label (see the class comment).
                var echo = new Dialogue();
                echo.SetText("PLAYER", Text.Expand(label));
                if (portrait != null) echo.SetPortrait(portrait);

                if (!string.IsNullOrEmpty(choice.Next))
                {
                    DialogueNodeDef next = Select(npc, choice.Next, out int nextVariant);
                    if (next != null && Conditions.All(next.If))
                    {
                        Dialogue reply = Node(npc, next, nextVariant, portrait, cache, depth + 1, onLeave, speaker);
                        if (reply != null) echo.SetNextDialogue(reply);
                    }
                    else
                    {
                        Log.Warn("bubble dialogue: choice '" + choice.Text + "' points at unknown node '"
                                 + choice.Next + "' in " + npc.Id + "/" + node.Id);
                    }
                }

                int captured = i;
                DialogueChoiceDef capturedChoice = choice;

                // Conditions are checked again at click time by the game through
                // this callback (IsChoiceEnabledAt -> next.IsDisabled), so a bubble
                // greys out instead of lying.
                Func<bool> enabled = () =>
                    Conditions.All(capturedChoice.If)
                    && (capturedChoice.Price <= 0 || Game.Cash() >= capturedChoice.Price);
                echo.isDisabledFunc = d => !enabled();

                // Text-only choice: see quirk 1 in the class comment.
                dialogue.choices.Add(
                    new ValueTuple<GameItem, Dialogue, Action>(null, echo,
                        () => Pick(npc, node, capturedChoice, captured)));
                shown++;
            }

            // A terminal node with "leave": true sends the customer out right after the
            // line. Vanilla story dialogues do exactly this from their last line's
            // endAction (DismissCurrentClient(false, true, true)), so this is the
            // data-driven version of that pattern.
            if (node.Leave && shown == 0)
            {
                dialogue.endActionDelay = 2f;
                dialogue.SetEndAction(() =>
                {
                    if (onLeave != null) onLeave();
                });
            }

            return dialogue;
        }

        /// <summary>How many choice bubbles the store's dialogue UI can show.</summary>
        private static int ChoiceBubbleCapacity()
        {
            try
            {
                DialogUIManager ui = DialogUIManager.Instance;
                if (ui != null && ui.dialogChoiceBubbles != null && ui.dialogChoiceBubbles.Count > 0)
                    return ui.dialogChoiceBubbles.Count;
            }
            catch (Exception ex)
            {
                Log.Debug("bubble dialogue: cannot read choice bubble count: " + ex.Message);
            }

            return 3;
        }

        private static bool ChoiceVisible(NpcDef npc, DialogueNodeDef node, int index, DialogueChoiceDef choice)
        {
            if (choice.Once && PlayerState.Flag(OnceKey(node, index, choice))) return false;
            return Conditions.All(choice.If);
        }

        private static void Pick(NpcDef npc, DialogueNodeDef node, DialogueChoiceDef choice, int index)
        {
            try
            {
                // The bubble was only clickable when the player could afford it; this
                // second check covers a wallet that changed while the bubble was up.
                if (choice.Price > 0 && !Game.Spend(choice.Price))
                {
                    Log.Warn("bubble dialogue: cannot pay " + choice.Price + " for '" + choice.Text + "'");
                    return;
                }

                if (choice.Once) PlayerState.SetFlag(OnceKey(node, index, choice), true);

                Effects.Run(choice.Effects);
                QuestSystem.Tick();
            }
            catch (Exception ex)
            {
                Log.Error("bubble dialogue choice " + npc.Id + "/" + node.Id + ": " + ex.Message);
            }
        }

        private static string OnceKey(DialogueNodeDef node, int index, DialogueChoiceDef choice)
        {
            string key = string.IsNullOrEmpty(choice.Key) ? index.ToString() : choice.Key;
            return "dlg.once." + node.Id + "." + key;
        }

        /// <summary>
        /// Same variant rule as DialogueWindow: several nodes may share an id, and
        /// the first one whose If passes wins (so "first meeting" and "day two" are
        /// two <c>intro</c> nodes with different conditions).
        /// </summary>
        private static DialogueNodeDef Select(NpcDef npc, string nodeId, out int variant)
        {
            DialogueNodeDef fallback = null;
            int index = 0;
            int fallbackIndex = 0;

            foreach (DialogueNodeDef node in npc.Nodes)
            {
                if (!string.Equals(node.Id, nodeId, StringComparison.OrdinalIgnoreCase)) continue;

                if (fallback == null)
                {
                    fallback = node;
                    fallbackIndex = index;
                }

                if (Conditions.All(node.If))
                {
                    variant = index;
                    return node;
                }

                index++;
            }

            variant = fallbackIndex;
            return fallback;
        }
    }
}