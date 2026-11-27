using System;
using System.Collections.Generic;

namespace Nikke
{
    /// <summary>
    /// Renders a data-defined dialogue graph (Content/npcs/*.json).
    ///
    /// Localization override convention (optional):
    ///   npc.&lt;npcId&gt;.name              speaker name
    ///   npc.&lt;npcId&gt;.title             subtitle under the name
    ///   dlg.&lt;npcId&gt;.&lt;nodeId&gt;          full node text
    ///   dlg.&lt;npcId&gt;.&lt;nodeId&gt;.c&lt;n&gt;      choice label (n starts at 1)
    ///   dlg.&lt;npcId&gt;.&lt;nodeId&gt;.silent    fallback line for an empty node
    /// If a key is absent the JSON text is used, so you can write first and
    /// translate later.
    ///
    /// A choice with Price &gt; 0 is charged before its effects run; if the player
    /// cannot pay, the choice stays visible and a red line explains why, which is
    /// friendlier than hiding it.
    /// </summary>
    internal static class DialogueWindow
    {
        private static NpcDef _npc;
        private static string _nodeId;
        private static string _notice;
        private static bool _record;

        public static void Open(string npcId, string nodeId = null, bool recordToRecorder = false)
        {
            // "npc.node" is accepted as a single spec so JSON can jump straight to
            // a node ("dialogue": "nk_npc.turnin") without a second window.
            if (string.IsNullOrEmpty(nodeId))
            {
                int dot = npcId == null ? -1 : npcId.IndexOf('.');
                if (dot > 0)
                {
                    nodeId = npcId.Substring(dot + 1);
                    npcId = npcId.Substring(0, dot);
                }
            }

            NpcDef npc = ContentDb.Npc(npcId);
            if (npc == null)
            {
                Log.Warn("dialogue: unknown npc '" + npcId + "'");
                return;
            }

            _notice = null;
            _record = recordToRecorder;
            Render(npc, string.IsNullOrEmpty(nodeId) ? npc.Entry : nodeId);
        }

        public static void Close() => UiKit.Close(Ids.WindowDialogue);

        /// <summary>Re-render the current node (after an effect changed state).</summary>
        public static void Refresh()
        {
            if (_npc == null || string.IsNullOrEmpty(_nodeId)) return;
            Render(_npc, _nodeId, keepNotice: true);
        }

        // ------------------------------------------------------------------

        private static void Render(NpcDef npc, string nodeId, bool keepNotice = false)
        {
            DialogueNodeDef node = Node(npc, nodeId, out int variant);
            if (node == null)
            {
                Log.Warn("dialogue: " + npc.Id + " has no node '" + nodeId + "'");
                UiKit.Close(Ids.WindowDialogue);
                return;
            }

            if (!Conditions.All(node.If))
            {
                UiKit.Close(Ids.WindowDialogue);
                return;
            }

            _npc = npc;
            _nodeId = nodeId;
            if (!keepNotice) _notice = null;

            // Variant nodes share an id but need distinct localization keys, otherwise
            // the "first meeting" and "meeting again" texts overwrite each other in
            // the CSV. The first variant keeps the plain key; later ones get .v2, .v3.
            string baseKey = "dlg." + npc.Id + "." + node.Id + (variant > 0 ? ".v" + (variant + 1) : "");

            Effects.Run(node.OnEnter);

            string speaker = Loc.NpcName(npc.Id, npc.Name ?? npc.Id);
            string title = Loc.NpcTitle(npc.Id, npc.Title);
            string header = string.IsNullOrEmpty(title) ? speaker : speaker + " - " + title;

            CustomUIBuilder builder = UiKit.Open(Ids.WindowDialogue, header, 720f, 600f);
            if (builder == null) return;

            builder.AddHeader(header, "dlg_speaker");
            builder.AddSeparator("dlg_sep", 6);

            builder.BeginScrollFlexible(UiTheme.H(280f));
            string body = Loc.Or(baseKey, node.Text);
            if (string.IsNullOrEmpty(body))
                body = Loc.Or(baseKey + ".silent", "...");
            builder.Paragraph(Text.Expand(body), "dlg_text");
            builder.End();

            // Special customers are recorded like vanilla conversations.
            if (_record) Recorder.Line(speaker + ": " + Text.Expand(body));

            builder.AddSeparator("dlg_sep2", 6);

            if (!string.IsNullOrEmpty(_notice))
                builder.AddWarning(_notice, "dlg_notice");

            int shown = 0;
            for (int i = 0; i < node.Choices.Count; i++)
            {
                DialogueChoiceDef choice = node.Choices[i];
                if (!Visible(npc, node, i, choice)) continue;

                int captured = i;
                string label = Loc.Or(baseKey + ".c" + (i + 1), choice.Text);
                if (choice.Price > 0) label += "  (" + choice.Price + ")";

                builder.AddButton(Text.Expand(label), () => Pick(npc, node, captured), "dlg_choice_" + (i + 1));
                shown++;
            }

            if (shown == 0)
            {
                // Content bug, but never trap the player in an empty window.
                builder.AddLabel(Loc.Ui("dialogue.silence", "..."), "dlg_silence");
            }

            builder.BeginRow(6f, UnityEngine.TextAnchor.MiddleCenter);
            if (!string.IsNullOrEmpty(npc.Shop) && ContentDb.Shop(npc.Shop) != null)
            {
                string shopId = npc.Shop;
                builder.AddButton(Loc.Ui("dialogue.trade", "Trade"), () => ShopWindow.Open(shopId), "dlg_trade");
            }
            builder.AddCloseButton(Close, "dlg_close");
            builder.End();

            builder.ShowScaled();
        }

        private static bool Visible(NpcDef npc, DialogueNodeDef node, int index, DialogueChoiceDef choice)
        {
            if (choice == null) return false;
            if (choice.Once && PlayerState.Flag(OnceKey(npc, node, index, choice))) return false;
            return Conditions.All(choice.If);
        }

        private static void Pick(NpcDef npc, DialogueNodeDef node, int index)
        {
            if (index < 0 || index >= node.Choices.Count) return;
            DialogueChoiceDef choice = node.Choices[index];

            if (choice.Price > 0 && !Game.Spend(choice.Price))
            {
                _notice = Loc.Ui("dialogue.no_credits", "Not enough credits.");
                Render(npc, node.Id, keepNotice: true);
                return;
            }

            try
            {
                if (choice.Once) PlayerState.SetFlag(OnceKey(npc, node, index, choice), true);
                Effects.Run(choice.Effects);

                // A choice often satisfies the next quest stage's condition; let the
                // journal reflect it immediately instead of waiting for nightfall.
                QuestSystem.Tick();
            }
            catch (Exception ex)
            {
                Log.Error("dialogue choice " + npc.Id + "/" + node.Id + ": " + ex.Message);
            }

            if (string.IsNullOrEmpty(choice.Next))
            {
                Close();
                return;
            }

            Render(npc, choice.Next);
        }

        private static string OnceKey(NpcDef npc, DialogueNodeDef node, int index, DialogueChoiceDef choice)
        {
            string key = string.IsNullOrEmpty(choice.Key) ? index.ToString() : choice.Key;
            return "dlg.once." + npc.Id + "." + node.Id + "." + key;
        }

        /// <summary>
        /// Finds a node by id. Content may declare several nodes with the same id
        /// when they are mutually exclusive variants (e.g. a first meeting and a
        /// repeat visit); the first one whose If passes wins. If none passes, the
        /// first match is returned so the caller can close the window instead of
        /// silently doing nothing.
        ///
        /// <paramref name="variant"/> is the ordinal among same-id nodes (0 = first),
        /// used to build a distinct localization key for each variant.
        /// </summary>
        private static DialogueNodeDef Node(NpcDef npc, string nodeId, out int variant)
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