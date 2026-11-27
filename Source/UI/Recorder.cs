using System;

namespace Nikke
{
    /// <summary>
    /// Writes a line into the store's recorder.
    ///
    /// The game records vanilla dialogues by itself; a custom window does not go
    /// through that path, so special visitors' conversations would be missing from
    /// the recorder. DialogUIManager.UpdateDialogHistory is the same entry point the
    /// game uses, so the line lands in the normal history list.
    ///
    /// Entirely optional: a null manager (main menu, night map) is ignored.
    /// </summary>
    internal static class Recorder
    {
        public static void Line(string text)
        {
            if (string.IsNullOrEmpty(text)) return;

            try
            {
                DialogUIManager ui = DialogUIManager.Instance;
                if (ui == null) return;
                ui.UpdateDialogHistory(text);
            }
            catch (Exception ex)
            {
                // Never let bookkeeping break a conversation.
                Log.Debug("recorder: " + ex.Message);
            }
        }
    }
}