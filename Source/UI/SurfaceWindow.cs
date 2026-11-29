using System;
using UnityEngine;

namespace Nikke
{
    /// <summary>
    /// The surface search panel: opened by the elevator's destination buttons, it
    /// owns the Search action, the stamina readout and the result line, plus an
    /// explicit "return to the elevator" button.
    ///
    /// Why a separate window: rebuilding the game's after-hours panel destroys its
    /// own Return button, which stranded the player. This window is ours, so it can
    /// be rebuilt freely, and the game panel behind it keeps its Return.
    /// </summary>
    internal static class SurfaceWindow
    {
        private static LocationDef _location;
        private static ScavengeDestinationDef _destination;
        private static string _message = "";

        public static void Open(LocationDef location, ScavengeDestinationDef destination)
        {
            if (location == null || location.Scavenge == null || destination == null) return;

            _location = location;
            _destination = destination;
            _message = "";

            // The elevator panel steps aside while the search window is up; hiding
            // (not closing) keeps its Return button alive for when we come back.
            LocationSystem.HidePanel();
            LocationSystem.SetStageSprite(destination.Background);
            Render();
        }

        public static void Close()
        {
            UiKit.Close(Ids.WindowSurface);

            _location = null;
            _destination = null;
            _message = "";

            // One elevator trip per night: returning from the surface goes straight
            // back to the Outer Rims (the game's own leave path, which also handles
            // the items left in the ground stash) instead of reopening the elevator.
            try
            {
                ModHelper.ReturnFromAfterhour(true);
            }
            catch (Exception ex)
            {
                Log.Warn("surface return: " + ex.Message);
            }
        }

        // ------------------------------------------------------------------

        private static void Render()
        {
            if (_location == null || _destination == null) return;

            ScavengeDef scav = _location.Scavenge;
            string title = string.IsNullOrEmpty(_destination.Label) ? _destination.Id : _destination.Label;

            CustomUIBuilder builder = UiKit.Open(Ids.WindowSurface, title, 560f, 420f);
            if (builder == null) return;

            // Only our Return button may close this window.
            UiKit.HideCloseButton(builder, Ids.WindowSurface);

            builder.AddLabel("目的地：" + title, "surface_destination");
            builder.AddSeparator("surface_sep", 6);

            builder.AddLabel("体力：" + SurfaceScavenging.UsedToday(_location) + " / "
                             + Math.Max(1, scav.Attempts), "surface_stamina");

            if (SurfaceScavenging.InjuredToday && string.IsNullOrEmpty(_message))
                builder.AddWarning("你身上有伤，今天无法继续搜索。", "surface_injured");

            if (!string.IsNullOrEmpty(_message))
                builder.AddWarning(_message, "surface_message");

            builder.AddSeparator("surface_sep2", 6);

            builder.BeginRow(6f, TextAnchor.MiddleCenter);
            builder.AddButton("搜索", OnSearch, "surface_search");
            builder.AddButton("返回外缘区", Close, "surface_return");
            builder.End();

            builder.ShowScaled();
        }

        private static void OnSearch()
        {
            try
            {
                _message = SurfaceScavenging.Search(_location, _destination);
            }
            catch (Exception ex)
            {
                Log.Error("surface search: " + ex);
                _message = "搜索时出了点问题。";
            }

            Render();
        }
    }
}