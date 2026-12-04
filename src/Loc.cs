using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Text;

namespace MbnSmsNext
{
    /// <summary>Localisation dictionary with live switching support.</summary>
    public class Loc : INotifyPropertyChanged
    {
        public static Loc Current { get; private set; }

        public static readonly string[] Supported = new string[]
        {
            "zh-CN", "zh-TW", "en-US", "ru-RU",
            "fr-FR", "de-DE", "es-ES", "it-IT", "ja-JP", "ko-KR", "ar-SA"
        };

        // Display names live in code so every language file does not need to repeat them all.
        private static readonly string[] NativeNames = new string[]
        {
            "\u7B80\u4F53\u4E2D\u6587", "\u7E41\u9AD4\u4E2D\u6587", "English", "\u0420\u0443\u0441\u0441\u043A\u0438\u0439",
            "Fran\u00E7ais", "Deutsch", "Espa\u00F1ol", "Italiano", "\u65E5\u672C\u8A9E", "\uD55C\uAD6D\uC5B4", "\u0627\u0644\u0639\u0631\u0628\u064A\u0629"
        };

        private Dictionary<string, string> _map = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        private string _language = "zh-CN";

        public event PropertyChangedEventHandler PropertyChanged;
        public event EventHandler LanguageChanged;

        static Loc()
        {
            Current = new Loc();
        }

        public string Language { get { return _language; } }

        public string this[string key]
        {
            get
            {
                string v;
                if (_map.TryGetValue(key, out v)) return v;
                return key;
            }
        }

        /// <summary>Translate with fallback chain: current language -> zh-CN -> key.</summary>
        public static string T(string key)
        {
            return Current[key];
        }

        public static string F(string key, params object[] args)
        {
            try { return string.Format(CultureInfo.CurrentCulture, Current[key], args); }
            catch { return Current[key]; }
        }

        public void SetLanguage(string code)
        {
            if (string.IsNullOrEmpty(code)) code = "zh-CN";
            if (Array.IndexOf(Supported, code) < 0) code = "zh-CN";
            _language = code;

            Dictionary<string, string> map = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            LoadInto(map, "zh-CN");
            if (code != "zh-CN") LoadInto(map, code);

            // user override next to the executable: Lang\<code>.json
            string dir = Path.Combine(AppEnv.BaseDir, "Lang");
            string file = Path.Combine(dir, code + ".json");
            if (File.Exists(file))
            {
                try
                {
                    Json j = Json.Parse(File.ReadAllText(file, Encoding.UTF8));
                    foreach (KeyValuePair<string, Json> kv in j.Props) map[kv.Key] = kv.Value.StringValue;
                }
                catch (Exception ex) { Log.Warn("语言覆盖文件读取失败: " + ex.Message); }
            }

            _map = map;
            CultureInfo ci = CultureInfo.GetCultureInfo(code);
            CultureInfo.DefaultThreadCurrentCulture = ci;
            CultureInfo.DefaultThreadCurrentUICulture = ci;
            Raise("Item[]");

            EventHandler h = LanguageChanged;
            if (h != null) h(this, EventArgs.Empty);
        }

        private static void LoadInto(Dictionary<string, string> map, string code)
        {
            Assembly asm = Assembly.GetExecutingAssembly();
            string name = "lang." + code + ".json";
            using (Stream s = asm.GetManifestResourceStream(name))
            {
                if (s == null) { Log.Warn("缺少语言资源: " + name); return; }
                using (StreamReader r = new StreamReader(s, Encoding.UTF8))
                {
                    Json j = Json.Parse(r.ReadToEnd());
                    if (j.Kind != JsonKind.Object) return;
                    foreach (KeyValuePair<string, Json> kv in j.Props)
                    {
                        if (kv.Value.Kind == JsonKind.String) map[kv.Key] = kv.Value.StringValue;
                    }
                }
            }
        }

        private void Raise(string name)
        {
            PropertyChangedEventHandler h = PropertyChanged;
            if (h != null) h(this, new PropertyChangedEventArgs(name));
        }

        public string DisplayNameOf(string code)
        {
            int i = Array.IndexOf(Supported, code);
            if (i >= 0 && i < NativeNames.Length) return NativeNames[i];
            return code;
        }

        /// <summary>True for right-to-left languages, currently Arabic.</summary>
        public bool IsRtl { get { return string.Equals(_language, "ar-SA", StringComparison.OrdinalIgnoreCase); } }
    }
}
