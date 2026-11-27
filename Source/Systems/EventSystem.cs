using System;
using System.Collections.Generic;

namespace Nikke
{
    /// <summary>
    /// Night events, registered through the game's after-hours event system,
    /// which owns scheduling, saving and the map display.
    ///
    /// Events are modifiers, not scripts: an event declares a duration, a daily
    /// chance, and (location, key, value) modifiers. Your panels and shops read
    /// them back with ModHelper.GetAfterhourModifier, so pressure in the
    /// Undercroft can raise prices without a single line of patch code.
    /// </summary>
    internal static class EventSystem
    {
        public static void Register()
        {
            foreach (EventDef def in ContentDb.Events)
            {
                EventDef captured = def;
                try
                {
                    var effects = new List<AfterhourEffect>();
                    for (int i = 0; i < captured.Modifiers.Count; i++)
                    {
                        EventModifierDef modifier = captured.Modifiers[i];
                        int index = i;
                        effects.Add(ModHelper.AfterhourEffect(
                            () => Loc.Or("event." + captured.Id + ".mod." + index, modifier.Text),
                            modifier.Key,
                            modifier.Value,
                            Polarity(modifier.Polarity)));
                    }

                    ModHelper.AddAfterhourEvent(
                        Ids.ModId,
                        captured.Id,
                        captured.Location,
                        () => Loc.Or("event." + captured.Id + ".title", captured.Title),
                        Math.Max(1, captured.Duration),
                        () => Text.Expand(Loc.Or("event." + captured.Id + ".desc", captured.Desc)),
                        effects,
                        captured.Chance,
                        Tone(captured.Tone),
                        string.IsNullOrEmpty(captured.If) ? (Func<bool>)null : () => Conditions.Ok(captured.If),
                        () => Log.Guard("event start " + captured.Id, () => Effects.Run(captured.OnStart)),
                        () => Log.Guard("event end " + captured.Id, () => Effects.Run(captured.OnEnd)),
                        null,
                        captured.ClosesLocation);
                }
                catch (Exception ex)
                {
                    Log.Error("register event " + captured.Id + ": " + ex.Message);
                }
            }

            Log.Info(ContentDb.Events.Count + " night events registered");
        }

        /// <summary>Current modifier for a location key, or 1.0 when nothing is active.</summary>
        public static float Modifier(string locationId, string key)
        {
            try
            {
                float value = ModHelper.GetAfterhourModifier(locationId, key);
                return value == 0f ? 1f : value;
            }
            catch
            {
                return 1f;
            }
        }

        private static AfterhourEventTone Tone(string tone)
        {
            switch ((tone ?? "").ToLowerInvariant())
            {
                case "good": return AfterhourEventTone.Good;
                case "bad": return AfterhourEventTone.Bad;
                default: return AfterhourEventTone.Mixed;
            }
        }

        private static AfterhourEffectPolarity Polarity(string polarity)
        {
            switch ((polarity ?? "").ToLowerInvariant())
            {
                case "good": return AfterhourEffectPolarity.Good;
                case "bad": return AfterhourEffectPolarity.Bad;
                default: return AfterhourEffectPolarity.Neutral;
            }
        }
    }
}