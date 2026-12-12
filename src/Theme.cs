using System;
using System.Collections.Generic;
using System.Windows.Media;

namespace MbnSmsNext
{
    public class AppSettings
    {
        public string Language = "zh-CN";
        public string Theme = "System";        // System | Light | Dark
        public string Accent = "blue";         // preset id
        public bool NotifyNewMessage = true;
        public bool NotifySound = true;
        public bool MinimizeToTray = true;
        public bool CloseToTray = false;
        public bool CloseRemember = false;
        public bool LogVerbose = false;
        public string CloseAction = "";
        public bool ConfirmSend = false;
        public bool SendWithEnter = false;     // Enter sends, Shift+Enter newline
        public bool DemoMode = true;           // simulated modem when no device is present
        public bool ImportHistory = true;      // pull the messages already stored on the modem
        public bool AutoStart = false;
        public bool ShowPreviewInToast = true;
        public bool QuietHours = false;        // silence toasts / balloons inside the window
        public int QuietFrom = 23;             // local hour, inclusive
        public int QuietTo = 7;                // local hour, exclusive (wraps midnight)
        public string SoundName = "default";     // built-in preset id, or "custom"
        public string SoundPath = "";           // absolute path when SoundName == "custom"
        public string SmsDeviceId = "";        // preferred WinRT SMS device, empty = default
        public List<string> Blacklist = new List<string>();

        /// <summary>Module-store records already imported, so restarting does not duplicate history.</summary>
        public List<string> ImportedIds = new List<string>();
        public double WindowWidth = 1180;
        public double WindowHeight = 760;

        public static AppSettings FromJson(Json j)
        {
            AppSettings s = new AppSettings();
            if (j == null) return s;
            s.Language = j.GetString("language", s.Language);
            s.Theme = j.GetString("theme", s.Theme);
            s.Accent = j.GetString("accent", s.Accent);
            s.NotifyNewMessage = j.GetBool("notify", s.NotifyNewMessage);
            s.NotifySound = j.GetBool("sound", s.NotifySound);
            s.MinimizeToTray = j.GetBool("minimizeToTray", s.MinimizeToTray);
            s.CloseToTray = j.GetBool("closeToTray", s.CloseToTray);
            s.CloseRemember = j.GetBool("closeRemember", s.CloseRemember);
            s.LogVerbose = j.GetBool("logVerbose", s.LogVerbose);
            s.CloseAction = j.GetString("closeAction", s.CloseAction);
            s.ConfirmSend = j.GetBool("confirmSend", s.ConfirmSend);
            s.SendWithEnter = j.GetBool("sendWithEnter", s.SendWithEnter);
            s.DemoMode = j.GetBool("demoMode", s.DemoMode);
            s.AutoStart = j.GetBool("autoStart", s.AutoStart);
            s.ShowPreviewInToast = j.GetBool("toastPreview", s.ShowPreviewInToast);
            s.QuietHours = j.GetBool("quietHours", s.QuietHours);
            s.QuietFrom = j.GetInt("quietFrom", s.QuietFrom);
            s.QuietTo = j.GetInt("quietTo", s.QuietTo);
            s.SoundName = j.GetString("soundName", s.SoundName);
            s.SoundPath = j.GetString("soundPath", s.SoundPath);
            s.ImportHistory = j.GetBool("importHistory", s.ImportHistory);
            s.SmsDeviceId = j.GetString("smsDevice", s.SmsDeviceId);
            Json ids = j.GetArray("importedIds");
            if (ids != null) foreach (Json e in ids.Items) { string v = e.StringValue; if (!string.IsNullOrEmpty(v)) s.ImportedIds.Add(v); }
            Json bl = j.GetArray("blacklist");
            if (bl != null) foreach (Json e in bl.Items) { string v = e.StringValue; if (!string.IsNullOrEmpty(v)) s.Blacklist.Add(v); }
            s.WindowWidth = j.GetInt("windowWidth", (int)s.WindowWidth);
            s.WindowHeight = j.GetInt("windowHeight", (int)s.WindowHeight);
            return s;
        }

        public Json ToJson()
        {
            Json j = Json.NewObject();
            j.Add("language", Language);
            j.Add("theme", Theme);
            j.Add("accent", Accent);
            j.Add("notify", NotifyNewMessage);
            j.Add("sound", NotifySound);
            j.Add("minimizeToTray", MinimizeToTray);
            j.Add("closeToTray", CloseToTray);
            j.Add("closeRemember", CloseRemember);
            j.Add("logVerbose", LogVerbose);
            j.Add("closeAction", CloseAction);
            j.Add("confirmSend", ConfirmSend);
            j.Add("sendWithEnter", SendWithEnter);
            j.Add("demoMode", DemoMode);
            j.Add("autoStart", AutoStart);
            j.Add("toastPreview", ShowPreviewInToast);
            j.Add("quietHours", QuietHours);
            j.Add("quietFrom", QuietFrom);
            j.Add("quietTo", QuietTo);
            j.Add("soundName", SoundName);
            j.Add("soundPath", SoundPath);
            j.Add("smsDevice", SmsDeviceId);
            Json blOut = Json.NewArray();
            foreach (string n in Blacklist) blOut.Push(Json.Str(n));
            j.Add("blacklist", blOut);
            Json idsOut = Json.NewArray();
            foreach (string k in ImportedIds) idsOut.Push(Json.Str(k));
            j.Add("importedIds", idsOut);
            j.Add("importHistory", ImportHistory);
            j.Add("windowWidth", (int)WindowWidth);
            j.Add("windowHeight", (int)WindowHeight);
            return j;
        }
    }

    public class AccentPreset
    {
        public string Id;
        public string Light;
        public string Dark;
        public string NameKey;

        public AccentPreset(string id, string light, string dark)
        {
            Id = id; Light = light; Dark = dark; NameKey = "Accent." + id;
        }
    }

    /// <summary>Applies light/dark palettes and accent colours to application resources.</summary>
    public static class Theme
    {
        public static readonly AccentPreset[] Presets = new AccentPreset[]
        {
            new AccentPreset("blue",    "#0067C0", "#4CC2FF"),
            new AccentPreset("teal",    "#038387", "#4CC2C4"),
            new AccentPreset("green",   "#0F7B0F", "#6CCB5F"),
            new AccentPreset("purple",  "#8764B8", "#B69BE3"),
            new AccentPreset("magenta", "#C239B3", "#E879D9"),
            new AccentPreset("orange",  "#CA5010", "#F7A24D"),
            new AccentPreset("red",     "#C42B1C", "#FF99A4"),
        };

        public static bool IsDark { get; private set; }
        public static event EventHandler Changed;

        public static AccentPreset Preset(string id)
        {
            for (int i = 0; i < Presets.Length; i++) if (Presets[i].Id == id) return Presets[i];
            return Presets[0];
        }

        public static bool SystemUsesDark()
        {
            try
            {
                object v = Microsoft.Win32.Registry.GetValue(
                    @"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Themes\Personalize",
                    "AppsUseLightTheme", 1);
                return Convert.ToInt32(v) == 0;
            }
            catch { return false; }
        }

        public static void Apply(AppSettings s)
        {
            bool dark = s.Theme == "Dark" || (s.Theme == "System" && SystemUsesDark());
            IsDark = dark;
            ApplyPalette(dark, Preset(s.Accent));
            EventHandler h = Changed;
            if (h != null) h(null, EventArgs.Empty);
        }

        private static void ApplyPalette(bool dark, AccentPreset preset)
        {
            string accentHex = dark ? preset.Dark : preset.Light;
            Color accent = Parse(accentHex);

            // surface colours
            Set("AppBgBrush", dark ? "#1C1C1C" : "#F3F3F3");
            Set("SurfaceBrush", dark ? "#242424" : "#FAFAFA");
            Set("CardBrush", dark ? "#2C2C2C" : "#FFFFFF");
            Set("CardHoverBrush", dark ? "#323232" : "#F7F7F7");
            Set("CardBorderBrush", dark ? "#3A3A3A" : "#E3E3E3");
            Set("DividerBrush", dark ? "#363636" : "#EAEAEA");
            Set("TextPrimaryBrush", dark ? "#FFFFFF" : "#1A1A1A");
            Set("TextSecondaryBrush", dark ? "#C5C5C5" : "#5E5E5E");
            Set("TextTertiaryBrush", dark ? "#9A9A9A" : "#8A8A8A");
            Set("ControlBgBrush", dark ? "#2E2E2E" : "#FFFFFF");
            Set("ControlBorderBrush", dark ? "#424242" : "#D4D4D4");
            Set("ControlHoverBrush", dark ? "#353535" : "#F2F2F2");
            Set("ControlPressedBrush", dark ? "#3C3C3C" : "#E8E8E8");
            Set("InputBgBrush", dark ? "#2A2A2A" : "#FFFFFF");
            Set("BubbleInBrush", dark ? "#2E2E2E" : "#FFFFFF");
            Set("BubbleInBorderBrush", dark ? "#3C3C3C" : "#E9E9E9");
            Set("TitleBarHoverBrush", dark ? "#2A2A2A" : "#E9E9E9");
            Set("TitleBarPressedBrush", dark ? "#333333" : "#DEDEDE");
            Set("DangerBrush", dark ? "#FF99A4" : "#C42B1C");
            Set("SuccessBrush", dark ? "#6CCB5F" : "#0F7B0F");
            Set("WarningBrush", dark ? "#F7A24D" : "#B8560A");
            Set("SelectedNavBrush", dark ? "#3A3A3A" : "#E8E8E8");
            Set("HoverNavBrush", dark ? "#2F2F2F" : "#EDEDED");
            Set("ScrollThumbBrush", dark ? "#4DFFFFFF" : "#33000000");
            Set("ScrollThumbHoverBrush", dark ? "#8CFFFFFF" : "#66000000");
            Set("WindowBorderBrush", dark ? "#1F1F1F" : "#D8D8D8");
            Set("OverlayBrush", dark ? "#66000000" : "#4D000000");
            Set("ToastBrush", dark ? "#2E2E2E" : "#FFFFFF");

            // accent family
            SetBrush("AccentBrush", accent);
            SetBrush("AccentHoverBrush", Mix(accent, dark ? Colors.White : Colors.Black, dark ? 0.12 : 0.06));
            SetBrush("AccentPressedBrush", Mix(accent, dark ? Colors.White : Colors.Black, dark ? 0.22 : 0.14));
            SetBrush("AccentSubtleBrush", WithAlpha(accent, dark ? (byte)0x28 : (byte)0x1C));
            bool lightOnAccent = Luminance(accent) < 0.55;
            SetBrush("OnAccentBrush", lightOnAccent ? Colors.White : Color.FromRgb(0x10, 0x1C, 0x2A));
            SetBrush("BubbleOutBrush", accent);
            SetBrush("BubbleOutTextBrush", lightOnAccent ? Colors.White : Color.FromRgb(0x0B, 0x18, 0x26));
        }

        private static void Set(string key, string hex)
        {
            SetBrush(key, (Color)ColorConverter.ConvertFromString(hex));
        }

        private static void SetBrush(string key, Color c)
        {
            SolidColorBrush b = new SolidColorBrush(c);
            b.Freeze();
            if (System.Windows.Application.Current != null)
                System.Windows.Application.Current.Resources[key] = b;
        }

        public static Color Parse(string hex)
        {
            return (Color)ColorConverter.ConvertFromString(hex);
        }

        public static Color Mix(Color a, Color b, double t)
        {
            return Color.FromArgb(a.A,
                (byte)Math.Round(a.R + (b.R - a.R) * t),
                (byte)Math.Round(a.G + (b.G - a.G) * t),
                (byte)Math.Round(a.B + (b.B - a.B) * t));
        }

        public static Color WithAlpha(Color c, byte a)
        {
            return Color.FromArgb(a, c.R, c.G, c.B);
        }

        public static double Luminance(Color c)
        {
            return (0.2126 * c.R + 0.7152 * c.G + 0.0722 * c.B) / 255.0;
        }
    }
}
