using System;

namespace Nikke
{
    /// <summary>A small, self-closing toast used for feedback ("+3 brine").</summary>
    internal static class Toast
    {
        private static int _counter;

        public static void Show(string text)
        {
            if (string.IsNullOrEmpty(text)) return;
            if (!UiKit.Available) return;

            try
            {
                int n = ++_counter;
                string id = Ids.WindowToast + "_" + n;

                CustomUIBuilder builder = UiKit.Open(id, "", 380f, 80f);
                if (builder == null) return;

                builder.AddLabel(Text.Expand(text), "toast_text");
                builder.SetDraggable(false);
                builder.SetCloseOnEscape(true);
                builder.ShowScaled();

                ModHelper.Delay(Ids.ModId, 3.5f, () => UiKit.Close(id));
            }
            catch (Exception ex)
            {
                Log.Warn("toast: " + ex.Message);
            }
        }
    }
}