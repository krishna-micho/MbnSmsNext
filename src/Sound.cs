using System;
using System.Collections.Generic;
using System.IO;
using System.Media;

namespace MbnSmsNext
{
    /// <summary>Notification sounds: pick a Windows .wav or a file the user chose.</summary>
    public static class Sound
    {
        /// <summary>Short id used in settings for the built-in choices.</summary>
        public const string Custom = "custom";

        private static readonly Dictionary<string, string> Cache = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        private static SoundPlayer _player;
        private static string _loadedPath;

        /// <summary>Candidate files for a preset, most preferred first.</summary>
        private static string[] Candidates(string name)
        {
            switch (name)
            {
                case "messaging":
                    return new string[] { "Windows Notify Messaging.wav", "Windows Notify Email.wav", "notify.wav", "Windows Ding.wav" };
                case "calendar":
                    return new string[] { "Windows Notify Calendar.wav", "Windows Notify.wav", "Windows Ding.wav" };
                case "email":
                    return new string[] { "Windows Notify Email.wav", "Windows Notify.wav", "notify.wav" };
                case "ding":
                    return new string[] { "Windows Ding.wav", "ding.wav", "Windows Notify.wav" };
                case "chimes":
                    return new string[] { "chimes.wav", "Windows Notify.wav" };
                case "tada":
                    return new string[] { "tada.wav", "Windows Notify.wav" };
                default:
                    return new string[] { "Windows Notify System Generic.wav", "Windows Notify.wav", "notify.wav", "Windows Ding.wav", "ding.wav" };
            }
        }

        /// <summary>Absolute path of a built-in sound, or null when nothing matched.</summary>
        public static string ResolveBuiltIn(string name)
        {
            string hit;
            if (Cache.TryGetValue(name ?? "", out hit)) return hit;
            string dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), "Media");
            string found = null;
            foreach (string file in Candidates(name))
            {
                string full = Path.Combine(dir, file);
                if (File.Exists(full)) { found = full; break; }
            }
            Cache[name ?? ""] = found;
            return found;
        }

        /// <summary>All built-in choices that exist on this machine, as (id, file name).</summary>
        public static List<KeyValuePair<string, string>> Available()
        {
            List<KeyValuePair<string, string>> list = new List<KeyValuePair<string, string>>();
            string[] ids = new string[] { "default", "messaging", "calendar", "email", "ding", "chimes", "tada" };
            List<string> used = new List<string>();
            foreach (string id in ids)
            {
                string path = ResolveBuiltIn(id);
                if (string.IsNullOrEmpty(path)) continue;
                string file = Path.GetFileNameWithoutExtension(path);
                if (used.Contains(file)) continue;
                used.Add(file);
                list.Add(new KeyValuePair<string, string>(id, Path.GetFileName(path)));
            }
            return list;
        }

        /// <summary>Path that should be played for the current settings.</summary>
        public static string Resolve(AppSettings s)
        {
            if (s == null) return ResolveBuiltIn("default");
            if (string.Equals(s.SoundName, Custom, StringComparison.OrdinalIgnoreCase))
            {
                if (!string.IsNullOrEmpty(s.SoundPath) && File.Exists(s.SoundPath)) return s.SoundPath;
                return ResolveBuiltIn("default");
            }
            return ResolveBuiltIn(s.SoundName);
        }

        /// <summary>Play the configured sound; failures never bubble up.</summary>
        public static void PlayConfigured()
        {
            AppSettings s = Store.Current == null ? null : Store.Current.Settings;
            if (s != null && !s.NotifySound) return;
            Play(Resolve(s));
        }

        public static void Play(string path)
        {
            if (string.IsNullOrEmpty(path) || !File.Exists(path)) return;
            try
            {
                if (_player == null || !string.Equals(_loadedPath, path, StringComparison.OrdinalIgnoreCase))
                {
                    _player = new SoundPlayer(path);
                    _loadedPath = path;
                }
                _player.Play();
                Log.Info("播放提示音: " + Path.GetFileName(path));
            }
            catch (Exception ex)
            {
                Log.Warn("播放提示音失败: " + ex.Message);
            }
        }

        /// <summary>True when the file looks like a playable wav.</summary>
        public static bool IsPlayable(string path)
        {
            if (string.IsNullOrEmpty(path) || !File.Exists(path)) return false;
            if (!path.EndsWith(".wav", StringComparison.OrdinalIgnoreCase)) return false;
            try
            {
                using (FileStream fs = File.OpenRead(path))
                {
                    byte[] head = new byte[12];
                    if (fs.Read(head, 0, 12) < 12) return false;
                    return head[0] == 'R' && head[1] == 'I' && head[2] == 'F' && head[3] == 'F'
                        && head[8] == 'W' && head[9] == 'A' && head[10] == 'V' && head[11] == 'E';
                }
            }
            catch { return false; }
        }
    }
}
