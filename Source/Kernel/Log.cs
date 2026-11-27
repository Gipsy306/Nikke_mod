using System;

namespace Nikke
{
    /// <summary>
    /// Null-safe wrapper around the game's ModLog. The framework never lets an
    /// exception escape into the game loop: subsystems run their work through
    /// Guard() so a broken content file cannot take the store down with it.
    /// </summary>
    internal static class Log
    {
        private static ModLog _log;
        private static string _prefix = "[Lantern] ";

        public static bool Verbose;

        public static void Bind(ModManifest manifest, string prefix = null)
        {
            try
            {
                _log = manifest == null ? null : new ModLog(manifest);
            }
            catch
            {
                _log = null;
            }

            if (!string.IsNullOrEmpty(prefix)) _prefix = prefix;
        }

        public static void Info(object message)
        {
            try { _log?.Log(_prefix + message); } catch { }
        }

        public static void Debug(object message)
        {
            if (!Verbose) return;
            Info(message);
        }

        public static void Warn(object message)
        {
            try { _log?.Warning(_prefix + message); } catch { }
        }

        public static void Error(object message)
        {
            try { _log?.Error(_prefix + message); } catch { }
        }

        /// <summary>Run a unit of work, logging instead of throwing into the game.</summary>
        public static void Guard(string what, Action action)
        {
            try
            {
                action();
            }
            catch (Exception ex)
            {
                Error(what + " failed: " + ex);
            }
        }

        public static T Guard<T>(string what, Func<T> action, T fallback = default)
        {
            try
            {
                return action();
            }
            catch (Exception ex)
            {
                Error(what + " failed: " + ex);
                return fallback;
            }
        }
    }
}