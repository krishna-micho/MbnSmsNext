using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Globalization;
using System.Windows.Media;

namespace MbnSmsNext
{
    public class Observable : INotifyPropertyChanged
    {
        public event PropertyChangedEventHandler PropertyChanged;

        protected void Raise(string name)
        {
            PropertyChangedEventHandler h = PropertyChanged;
            if (h != null) h(this, new PropertyChangedEventArgs(name));
        }

        protected bool Set<T>(ref T field, T value, string name)
        {
            if (EqualityComparer<T>.Default.Equals(field, value)) return false;
            field = value;
            Raise(name);
            return true;
        }
    }

    public static class AvatarPalette
    {
        public static readonly string[] Colors = new string[]
        {
            "#0F7B6C", "#8764B8", "#C239B3", "#CA5010", "#498205",
            "#0078D4", "#D13438", "#5D5A58", "#8E562E", "#2D7D9A"
        };

        public static Brush For(string key)
        {
            int h = 0;
            if (!string.IsNullOrEmpty(key))
            {
                for (int i = 0; i < key.Length; i++) h = (h * 31 + key[i]) & 0x7FFFFFFF;
            }
            string hex = Colors[h % Colors.Length];
            SolidColorBrush b = new SolidColorBrush((Color)ColorConverter.ConvertFromString(hex));
            b.Freeze();
            return b;
        }
    }

    public class Contact : Observable
    {
        private string _name = "";
        private string _number = "";
        private string _group = "";
        private string _notes = "";

        public string Id { get; set; }

        public string Name { get { return _name; } set { if (Set(ref _name, value ?? "", "Name")) Raise("Initial"); } }
        public string Number { get { return _number; } set { Set(ref _number, value ?? "", "Number"); } }
        public string Group { get { return _group; } set { Set(ref _group, value ?? "", "Group"); } }

        /// <summary>True for contacts created by the demo seed; purged once a real modem is present.</summary>
        public bool Demo { get; set; }
        public string Notes { get { return _notes; } set { Set(ref _notes, value ?? "", "Notes"); } }

        public string Initial
        {
            get
            {
                string n = string.IsNullOrEmpty(_name) ? _number : _name;
                if (string.IsNullOrEmpty(n)) return "?";
                return n.Substring(0, 1).ToUpperInvariant();
            }
        }

        public Brush AvatarBrush
        {
            get { return AvatarPalette.For(string.IsNullOrEmpty(_name) ? _number : _name); }
        }

        public string Subtitle
        {
            get
            {
                string g = string.IsNullOrEmpty(_group) ? "" : _group + " · ";
                return g + _number;
            }
        }
    }

    public class SmsMessage : Observable
    {
        private string _body = "";
        private string _status = "read";
        private bool _isRead = true;

        public string Id { get; set; }
        public string Direction { get; set; } // "in" | "out"
        public DateTime Time { get; set; }
        public int Sim { get; set; }

        public string Body { get { return _body; } set { Set(ref _body, value ?? "", "Body"); } }

        public string Status
        {
            get { return _status; }
            set { if (Set(ref _status, value, "Status")) { Raise("StatusGlyph"); Raise("StatusText"); Raise("IsFailed"); } }
        }

        public bool IsRead { get { return _isRead; } set { Set(ref _isRead, value, "IsRead"); } }

        public bool IsOut { get { return Direction == "out"; } }

        public bool IsFailed { get { return Status == "failed"; } }

        public string TimeText { get { return Time.ToString("HH:mm", CultureInfo.CurrentCulture); } }

        public string StatusText { get { return Loc.T("Msg.Status." + Status); } }

        public string StatusGlyph
        {
            get
            {
                switch (Status)
                {
                    case "sending": return "\uE823";
                    case "sent": return "\uE73E";
                    case "delivered": return "\uE73E";
                    case "failed": return "\uE783";
                    default: return "\uE73E";
                }
            }
        }

        public int Parts
        {
            get { return SmsPacker.Parts(Body); }
        }

        /// <summary>How many times the user asked to resend after a failure.</summary>
        private int _retries;
        public int Retries { get { return _retries; } set { Set(ref _retries, value, "Retries"); } }

        private string _lastError = "";
        public string LastError
        {
            get { return _lastError; }
            set { if (Set(ref _lastError, value ?? "", "LastError")) Raise("ErrorText"); }
        }

        public bool CanRetry { get { return IsOut && Status == "failed"; } }

        public string ErrorText
        {
            get { return string.IsNullOrEmpty(LastError) ? Loc.T("Msg.Status.failed") : LastError; }
        }

        /// <summary>Marks the bubble as accepted by the transport (queued, not yet confirmed).</summary>
        public void MarkSending()
        {
            LastError = "";
            Status = "sending";
        }

        public string DayKey { get { return Fmt.DayLabel(Time); } }
    }

    public class Thread : Observable
    {
        private string _name = "";
        private int _unread;
        private bool _pinned;
        private bool _muted;
        private DateTime _updated;

        public Thread()
        {
            Messages = new ObservableCollection<SmsMessage>();
        }

        public string Number { get; set; }

        /// <summary>True for conversations created by the demo seed.</summary>
        public bool Demo { get; set; }

        private bool _blocked;

        /// <summary>Transient: number is in the blacklist (not persisted on the thread).</summary>
        public bool Blocked
        {
            get { return _blocked; }
            set { if (Set(ref _blocked, value, "Blocked")) { Raise("BlockedMark"); } }
        }

        public string BlockedMark { get { return _blocked ? "\uE72E" : ""; } }
        public ObservableCollection<SmsMessage> Messages { get; private set; }

        public string Name
        {
            get { return _name; }
            set { if (Set(ref _name, value ?? "", "Name")) { Raise("DisplayName"); Raise("Initial"); Raise("AvatarBrush"); } }
        }

        public int Unread
        {
            get { return _unread; }
            set { if (Set(ref _unread, value, "Unread")) { Raise("HasUnread"); Raise("UnreadText"); } }
        }

        public bool HasUnread { get { return _unread > 0; } }
        public string UnreadText { get { return _unread > 99 ? "99+" : _unread.ToString(); } }

        public bool Pinned { get { return _pinned; } set { if (Set(ref _pinned, value, "Pinned")) { Raise("PinGlyph"); Raise("StarGlyph"); } } }
        public bool Muted { get { return _muted; } set { Set(ref _muted, value, "Muted"); } }

        // 列表交互用的瞬时状态（不写入数据文件）
        private bool _hoverLeft;
        private bool _hoverRight;
        private bool _showPick;
        private bool _picked;

        public bool HoverLeft { get { return _hoverLeft; } set { Set(ref _hoverLeft, value, "HoverLeft"); } }
        public bool HoverRight { get { return _hoverRight; } set { Set(ref _hoverRight, value, "HoverRight"); } }
        public bool ShowPick { get { return _showPick; } set { Set(ref _showPick, value, "ShowPick"); } }
        public bool Picked { get { return _picked; } set { Set(ref _picked, value, "Picked"); } }
        public string StarGlyph { get { return _pinned ? "\uE735" : "\uE734"; } }

        public DateTime Updated { get { return _updated; } set { if (Set(ref _updated, value, "Updated")) Raise("UpdatedText"); } }

        public string DisplayName { get { return string.IsNullOrEmpty(_name) ? Number : _name; } }
        public string Initial
        {
            get
            {
                string n = DisplayName;
                if (string.IsNullOrEmpty(n)) return "?";
                return n.Substring(0, 1).ToUpperInvariant();
            }
        }
        public Brush AvatarBrush { get { return AvatarPalette.For(Number); } }

        public SmsMessage Last
        {
            get { return Messages.Count == 0 ? null : Messages[Messages.Count - 1]; }
        }

        public string Snippet
        {
            get
            {
                SmsMessage m = Last;
                if (m == null) return "";
                string b = (m.Body ?? "").Replace("\r", " ").Replace("\n", " ");
                return m.IsOut ? Loc.T("Msg.You") + "：" + b : b;
            }
        }

        public string UpdatedText { get { return Fmt.Short(Updated); } }

        public string PinGlyph { get { return _pinned ? "\uE840" : ""; } }

        public void Touch()
        {
            Raise("Snippet");
            Raise("Last");
            if (Messages.Count > 0) Updated = Messages[Messages.Count - 1].Time;
            else Updated = DateTime.Now;
        }

        public void RefreshDerived()
        {
            Raise("Snippet");
            Raise("UpdatedText");
            Raise("DisplayName");
            Raise("Initial");
            Raise("AvatarBrush");
        }
    }

    public class Template : Observable
    {
        private string _title = "";
        private string _body = "";

        public string Id { get; set; }

        /// <summary>True for templates created by the demo seed.</summary>
        public bool Demo { get; set; }
        public string Title { get { return _title; } set { Set(ref _title, value ?? "", "Title"); } }
        public string Body { get { return _body; } set { Set(ref _body, value ?? "", "Body"); } }
        public string Preview
        {
            get
            {
                string b = (_body ?? "").Replace("\r", " ").Replace("\n", " ");
                return b.Length > 90 ? b.Substring(0, 90) + "…" : b;
            }
        }
    }

    public class DeviceInfo : Observable
    {
        private string _name = "";
        private string _operatorName = "";
        private string _number = "";
        private string _registration = "";
        private string _networkType = "";
        private string _imei = "";
        private string _imsi = "";
        private int _signal;
        private bool _available;
        private bool _roaming;
        private string _providerId = "";

        private string _manufacturer = "";
        private string _model = "";
        private bool _demo;
        private bool _connected;

        public string Manufacturer { get { return _manufacturer; } set { Set(ref _manufacturer, value, "Manufacturer"); } }
        public string Model { get { return _model; } set { Set(ref _model, value, "Model"); } }
        public bool Demo { get { return _demo; } set { Set(ref _demo, value, "Demo"); } }
        public bool Connected { get { return _connected; } set { Set(ref _connected, value, "Connected"); } }

        public string Name { get { return _name; } set { Set(ref _name, value, "Name"); } }
        public string OperatorName { get { return _operatorName; } set { Set(ref _operatorName, value, "OperatorName"); } }
        public string Number { get { return _number; } set { Set(ref _number, value, "Number"); } }
        public string Registration { get { return _registration; } set { Set(ref _registration, value, "Registration"); } }
        public string NetworkType { get { return _networkType; } set { Set(ref _networkType, value, "NetworkType"); } }
        public string Imei { get { return _imei; } set { Set(ref _imei, value, "Imei"); } }
        public string Imsi { get { return _imsi; } set { Set(ref _imsi, value, "Imsi"); } }
        public int Signal { get { return _signal; } set { if (Set(ref _signal, value, "Signal")) { Raise("SignalText"); } } }
        public bool Available { get { return _available; } set { Set(ref _available, value, "Available"); } }
        public bool Roaming { get { return _roaming; } set { Set(ref _roaming, value, "Roaming"); } }
        public string ProviderId { get { return _providerId; } set { Set(ref _providerId, value, "ProviderId"); } }

        public string SignalText { get { return _signal + "/5"; } }

        public string SignalGlyph
        {
            get
            {
                // full-bar glyph with a fill indicator is drawn in XAML; this is the fallback text icon
                if (_signal >= 4) return "\uE874";
                if (_signal >= 2) return "\uE873";
                return "\uE872";
            }
        }
    }

    public static class Fmt
    {
        public static string Short(DateTime t)
        {
            DateTime now = DateTime.Now;
            if (t.Date == now.Date) return t.ToString("HH:mm");
            if (t.Date == now.Date.AddDays(-1)) return Loc.T("Time.Yesterday");
            if ((now.Date - t.Date).TotalDays < 7) return Loc.T("Time.Week." + ((int)t.DayOfWeek));
            if (t.Year == now.Year) return t.ToString("MM-dd");
            return t.ToString("yyyy-MM-dd");
        }

        public static string Full(DateTime t)
        {
            return t.ToString("yyyy-MM-dd HH:mm:ss");
        }

        public static string DayLabel(DateTime t)
        {
            DateTime now = DateTime.Now;
            if (t.Date == now.Date) return Loc.T("Time.Today");
            if (t.Date == now.Date.AddDays(-1)) return Loc.T("Time.Yesterday");
            if (t.Year == now.Year) return t.ToString("M月d日", CultureInfo.CurrentCulture);
            return t.ToString("yyyy年M月d日", CultureInfo.CurrentCulture);
        }

        public static string ShortNumber(string number)
        {
            if (string.IsNullOrEmpty(number)) return "";
            string n = number.Replace(" ", "").Replace("-", "");
            string result = n.Length > 13 ? n.Substring(0, 3) + " " + n.Substring(3, 3) + " " + n.Substring(6) : number.Trim();
            return Isolate(result);
        }

        /// <summary>Wrap a run in LTR isolates so "+86..." keeps its order inside RTL text.</summary>
        public static string Isolate(string value)
        {
            if (string.IsNullOrEmpty(value)) return value;
            if (!Loc.Current.IsRtl) return value;
            return "\u202A" + value + "\u202C";
        }
    }
}
