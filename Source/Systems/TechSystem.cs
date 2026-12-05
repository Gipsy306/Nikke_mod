using System;
using System.Collections.Generic;

namespace Nikke
{
    /// <summary>
    /// The mod's own research tree (Content/tech/*.json).
    ///
    /// Deliberately separate from the vanilla network:
    ///   * unlock state is a mod flag (state.flag.tech.&lt;node id&gt;), not a
    ///     NetworkUpgrade, so it never appears in 王尔德的人脉网络;
    ///   * the currency is our own favor counter (state.counter.favor), shown in
    ///     our own window; the vanilla window's favor belongs to 王尔德;
    ///   * a purchase pays from our favor first, then credits, which mirrors the
    ///     vanilla window's feel without borrowing its lore.
    ///
    /// Favor income is intentionally not hard-coded: content grants it with the
    /// "favor:+N" effect (and the debug panel has a +100 button) until the
    /// chapter's economy is designed.
    /// </summary>
    internal static class TechSystem
    {
        /// <summary>Save key: state.counter.favor. Renaming it breaks saves.</summary>
        public const string FavorCounter = "favor";

        private const string NodeFlagPrefix = "tech.";

        public static int Favor()
        {
            return PlayerState.Counter(FavorCounter);
        }

        public static void AddFavor(int delta)
        {
            if (delta == 0) return;
            PlayerState.SetCounter(FavorCounter, Math.Max(0, Favor() + delta));
            Log.Debug("favor " + (delta > 0 ? "+" : "") + delta + " -> " + Favor());
        }

        public static bool Unlocked(TechNodeDef node)
        {
            return node != null && !string.IsNullOrEmpty(node.Id)
                   && PlayerState.Flag(NodeFlagPrefix + node.Id);
        }

        public static TechNodeDef Node(TechDef tree, string nodeId)
        {
            if (tree == null || string.IsNullOrEmpty(nodeId)) return null;
            foreach (TechNodeDef node in tree.Nodes)
                if (node != null && string.Equals(node.Id, nodeId, StringComparison.OrdinalIgnoreCase))
                    return node;
            return null;
        }

        /// <summary>Display title, localized when a CSV entry exists.</summary>
        public static string Title(TechNodeDef node)
        {
            if (node == null) return "";
            return Loc.Or("tech." + node.Id + ".title", node.Title ?? node.Id);
        }

        public static string Description(TechNodeDef node)
        {
            if (node == null) return "";
            return Text.Expand(Loc.Or("tech." + node.Id + ".desc", node.Desc ?? ""));
        }

        /// <summary>First missing prerequisite, or null when every requirement is met.</summary>
        public static TechNodeDef FirstMissing(TechDef tree, TechNodeDef node)
        {
            if (node == null) return null;
            foreach (string requirement in node.Requires)
            {
                TechNodeDef prerequisite = Node(tree, requirement);
                if (prerequisite == null) continue;             // validator already reported it
                if (!Unlocked(prerequisite)) return prerequisite;
            }
            return null;
        }

        public static bool CanBuy(TechDef tree, TechNodeDef node, out string reason)
        {
            reason = null;

            if (node == null)
            {
                reason = Loc.Ui("tech.unknown", "没有这个节点。");
                return false;
            }

            if (Unlocked(node))
            {
                reason = Loc.Ui("tech.already", "已经解锁。");
                return false;
            }

            TechNodeDef missing = FirstMissing(tree, node);
            if (missing != null)
            {
                reason = string.Format(Loc.Ui("tech.requires", "需要先解锁：{0}"), Title(missing));
                return false;
            }

            if (!string.IsNullOrEmpty(node.RequireIf) && !Conditions.Ok(node.RequireIf))
            {
                reason = string.IsNullOrEmpty(node.RequireText)
                    ? Loc.Ui("tech.blocked", "条件未满足。")
                    : node.RequireText;
                return false;
            }

            if (Favor() + Game.Cash() < Math.Max(0, node.Cost))
            {
                reason = Loc.Ui("tech.poor", "信用点和恩惠都不够。");
                return false;
            }

            return true;
        }

        /// <summary>
        /// Buys one node: spend favor first, then credits, then set the unlock flag
        /// and run the node's effects. Returns false and fills <paramref name="message"/>
        /// when the purchase is not allowed.
        /// </summary>
        public static bool Buy(TechDef tree, TechNodeDef node, out string message)
        {
            if (!CanBuy(tree, node, out message)) return false;

            int cost = Math.Max(0, node.Cost);
            int favorPaid = Math.Min(Favor(), cost);
            int creditsPaid = cost - favorPaid;

            try
            {
                if (favorPaid > 0) AddFavor(-favorPaid);
                if (creditsPaid > 0 && !Game.Spend(creditsPaid))
                {
                    // The affordability check already passed; refund favor before
                    // reporting so a race with another spend cannot eat it.
                    if (favorPaid > 0) AddFavor(favorPaid);
                    message = Loc.Ui("tech.poor", "信用点和恩惠都不够。");
                    return false;
                }

                PlayerState.SetFlag(NodeFlagPrefix + node.Id, true);
                Log.Info("tech unlocked: " + node.Id + " (cost " + cost
                         + ", favor " + favorPaid + ", credits " + creditsPaid + ")");

                Effects.Run(node.Effects);
                message = Loc.Ui("tech.bought", "解锁成功。");
                return true;
            }
            catch (Exception ex)
            {
                Log.Error("tech buy " + node.Id + ": " + ex);
                message = Loc.Ui("tech.failed", "解锁失败。");
                return false;
            }
        }

        /// <summary>Debug helper: forget every tech node (not the favor balance).</summary>
        public static void ResetForTesting()
        {
            Log.Guard("reset tech", () =>
            {
                List<string> keys = ModHelper.GetModDataKeys(Ids.ModId);
                if (keys == null) return;
                foreach (string key in keys.ToArray())
                {
                    if (string.IsNullOrEmpty(key)) continue;
                    if (!key.StartsWith(Ids.KeyFlag + NodeFlagPrefix, StringComparison.Ordinal)) continue;
                    try { ModHelper.RemoveModData(Ids.ModId, key); } catch { }
                }
            });
        }
    }
}