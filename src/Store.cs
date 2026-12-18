using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Globalization;
using System.IO;
using System.Text;
using System.Windows.Threading;

namespace MbnSmsNext
{
    public class ThreadEventArgs : EventArgs
    {
        public Thread Thread;
        public SmsMessage Message;
        public ThreadEventArgs(Thread t, SmsMessage m) { Thread = t; Message = m; }
    }

    /// <summary>Application data store: settings, contacts, templates and conversations.</summary>
    public class Store : INotifyPropertyChanged
    {
        public static Store Current { get; private set; }

        public event PropertyChangedEventHandler PropertyChanged;
        public event EventHandler<ThreadEventArgs> MessageAdded;
        public event EventHandler DataChanged;

        public AppSettings Settings { get; set; }
        public ObservableCollection<Thread> Threads { get; private set; }
        public ObservableCollection<Contact> Contacts { get; private set; }
        public ObservableCollection<Template> Templates { get; private set; }

        private DispatcherTimer _saveTimer;
        private bool _dirty;
        private int _nextId = 100;

        static Store()
        {
            Current = new Store();
        }

        private Store()
        {
            Settings = new AppSettings();
            Threads = new ObservableCollection<Thread>();
            Contacts = new ObservableCollection<Contact>();
            Templates = new ObservableCollection<Template>();
        }

        public int TotalUnread
        {
            get
            {
                int n = 0;
                for (int i = 0; i < Threads.Count; i++) n += Threads[i].Unread;
                return n;
            }
        }

        public int MessageCount
        {
            get
            {
                int n = 0;
                for (int i = 0; i < Threads.Count; i++) n += Threads[i].Messages.Count;
                return n;
            }
        }

        private void Raise(string name)
        {
            PropertyChangedEventHandler h = PropertyChanged;
            if (h != null) h(this, new PropertyChangedEventArgs(name));
        }

        private void Touch()
        {
            _dirty = true;
            if (_saveTimer == null)
            {
                _saveTimer = new DispatcherTimer(DispatcherPriority.Background);
                _saveTimer.Interval = TimeSpan.FromMilliseconds(700);
                _saveTimer.Tick += delegate { _saveTimer.Stop(); Save(); };
            }
            _saveTimer.Stop();
            _saveTimer.Start();
        }

        private void RaiseChanged()
        {
            EventHandler h = DataChanged;
            if (h != null) h(this, EventArgs.Empty);
            Raise("TotalUnread");
            Raise("MessageCount");
        }

        // ------------------------------------------------------------- load/save

        /// <summary>当前数据结构版本；升版时在 Load 里做一次备份 + 迁移。</summary>
        public const int CurrentSchema = 2;

        /// <summary>旧版本数据先整体备份一份，再按需补齐字段，避免升级后数据不可回退。</summary>
        private void UpgradeFrom(int schema)
        {
            try
            {
                string backup = AppEnv.DataFile + ".v" + schema + ".bak";
                if (!File.Exists(backup)) File.Copy(AppEnv.DataFile, backup, true);
                Log.Info("数据版本 v" + schema + " -> v" + CurrentSchema + "，已备份 " + Path.GetFileName(backup));
                _dirty = true;
            }
            catch (Exception ex)
            {
                Log.Warn("数据备份失败: " + ex.Message);
            }
        }

        public void Load()
        {
            Threads.Clear();
            Contacts.Clear();
            Templates.Clear();

            bool loaded = false;
            try
            {
                if (File.Exists(AppEnv.DataFile))
                {
                    string text = File.ReadAllText(AppEnv.DataFile, Encoding.UTF8);
                    Json root = Json.Parse(text);
                    int schema = root.GetInt("version", 1);
                    if (schema < CurrentSchema) UpgradeFrom(schema);
                    Settings = AppSettings.FromJson(root.GetObject("settings"));

                    Json cs = root.GetArray("contacts");
                    if (cs != null)
                    {
                        foreach (Json c in cs.Items)
                        {
                            Contacts.Add(new Contact
                            {
                                Id = c.GetString("id", NewId("c")),
                                Name = c.GetString("name", ""),
                                Number = c.GetString("number", ""),
                                Group = c.GetString("group", ""),
                                Notes = c.GetString("notes", ""),
                                Demo = c.GetBool("demo", false)
                            });
                        }
                    }

                    Json ts = root.GetArray("templates");
                    if (ts != null)
                    {
                        foreach (Json t in ts.Items)
                        {
                            Templates.Add(new Template
                            {
                                Id = t.GetString("id", NewId("t")),
                                Title = t.GetString("title", ""),
                                Body = t.GetString("body", ""),
                                Demo = t.GetBool("demo", false)
                            });
                        }
                    }

                    Json ths = root.GetArray("threads");
                    if (ths != null)
                    {
                        foreach (Json th in ths.Items)
                        {
                            Thread t = new Thread();
                            t.Number = th.GetString("number", "");
                            t.Name = th.GetString("name", "");
                            t.Pinned = th.GetBool("pinned", false);
                            t.Muted = th.GetBool("muted", false);
                            t.Unread = th.GetInt("unread", 0);
                            t.Demo = th.GetBool("demo", false);

                            Json ms = th.GetArray("messages");
                            if (ms != null)
                            {
                                foreach (Json m in ms.Items)
                                {
                                    DateTime when;
                                    if (!DateTime.TryParse(m.GetString("time", ""), CultureInfo.InvariantCulture,
                                            DateTimeStyles.RoundtripKind, out when))
                                        when = DateTime.Now;
                                    if (when.Kind == DateTimeKind.Utc) when = when.ToLocalTime();
                                    t.Messages.Add(new SmsMessage
                                    {
                                        Id = m.GetString("id", NewId("m")),
                                        Direction = m.GetString("dir", "in"),
                                        Body = m.GetString("body", ""),
                                        Time = when,
                                        Status = m.GetString("status", "read"),
                                        Sim = m.GetInt("sim", 0),
                                        IsRead = m.GetBool("read", m.GetString("dir", "in") == "out")
                                    });
                                }
                            }
                            t.Updated = t.Messages.Count > 0 ? t.Messages[t.Messages.Count - 1].Time : DateTime.Now.AddDays(-30);
                            Threads.Add(t);
                            t.RefreshDerived();
                        }
                    }
                    loaded = true;
                    Log.Info("数据已加载: 会话 " + Threads.Count + " / 联系人 " + Contacts.Count);
                }
            }
            catch (Exception ex)
            {
                string bak = AppEnv.DataFile + ".bak";
                if (!_triedBackup && File.Exists(bak))
                {
                    _triedBackup = true;
                    try
                    {
                        File.Copy(bak, AppEnv.DataFile, true);
                        Log.Warn("主数据损坏，已从备份恢复");
                        Load();
                        return;
                    }
                    catch (Exception ex2) { Log.Error("备份恢复失败", ex2); }
                }
                Log.Error("数据加载失败，将使用空数据", ex);
                Threads.Clear(); Contacts.Clear(); Templates.Clear();
                loaded = false;
            }

            // 新装/空库不立刻播种：等知道有没有真实短信通道再决定（见 Shell.Initialize）。
            NeedsFirstSeed = !loaded || (Threads.Count == 0 && Contacts.Count == 0 && Templates.Count == 0);

            SortThreads();
            RaiseChanged();
        }

        public void Save()
        {
            if (!_dirty) return;
            Json root = Json.NewObject();
            root.Add("version", (int)2);
            root.Add("settings", Settings.ToJson());

            Json cs = Json.NewArray();
            foreach (Contact c in Contacts)
            {
                Json j = Json.NewObject();
                j.Add("id", c.Id); j.Add("name", c.Name); j.Add("number", c.Number);
                j.Add("group", c.Group); j.Add("notes", c.Notes);
                if (c.Demo) j.Add("demo", true);
                cs.Push(j);
            }
            root.Add("contacts", cs);

            Json ts = Json.NewArray();
            foreach (Template t in Templates)
            {
                Json j = Json.NewObject();
                j.Add("id", t.Id); j.Add("title", t.Title); j.Add("body", t.Body);
                if (t.Demo) j.Add("demo", true);
                ts.Push(j);
            }
            root.Add("templates", ts);

            Json ths = Json.NewArray();
            foreach (Thread t in Threads)
            {
                Json j = Json.NewObject();
                j.Add("number", t.Number);
                j.Add("name", t.Name);
                j.Add("pinned", t.Pinned);
                j.Add("muted", t.Muted);
                j.Add("unread", t.Unread);
                if (t.Demo) j.Add("demo", true);
                Json ms = Json.NewArray();
                foreach (SmsMessage m in t.Messages)
                {
                    Json mj = Json.NewObject();
                    mj.Add("id", m.Id);
                    mj.Add("dir", m.Direction);
                    mj.Add("body", m.Body);
                    mj.Add("time", m.Time.ToString("o", CultureInfo.InvariantCulture));
                    mj.Add("status", m.Status);
                    mj.Add("sim", m.Sim);
                    mj.Add("read", m.IsRead);
                    ms.Push(mj);
                }
                j.Add("messages", ms);
                ths.Push(j);
            }
            root.Add("threads", ths);

            try
            {
                string tmp = AppEnv.DataFile + ".tmp";
                File.WriteAllText(tmp, root.ToJson(true), new UTF8Encoding(false));
                if (File.Exists(AppEnv.DataFile)) File.Replace(tmp, AppEnv.DataFile, AppEnv.DataFile + ".bak");
                else File.Move(tmp, AppEnv.DataFile);
                _dirty = false;
            }
            catch (Exception ex)
            {
                Log.Error("数据保存失败", ex);
            }
        }

        // ---------------------------------------------------------------- helpers

        public void SaveNow()
        {
            if (_saveTimer != null) _saveTimer.Stop();
            _dirty = true;   // 设置项改动不会标脏，强制落盘
            Save();
        }

        public string NewId(string prefix)
        {
            _nextId++;
            return prefix + DateTime.Now.ToString("yyMMddHHmmss") + _nextId.ToString("x");
        }

        public Contact FindContact(string number)
        {
            if (string.IsNullOrEmpty(number)) return null;
            string a = NormalizeNumber(number);
            for (int i = 0; i < Contacts.Count; i++)
            {
                if (NormalizeNumber(Contacts[i].Number) == a) return Contacts[i];
            }
            return null;
        }

        public static string NormalizeNumber(string number)
        {
            if (number == null) return "";
            StringBuilder sb = new StringBuilder();
            for (int i = 0; i < number.Length; i++)
            {
                char c = number[i];
                if (char.IsDigit(c)) sb.Append(c);
                else if (c == '+' && sb.Length == 0) sb.Append(c);
            }
            return sb.ToString();
        }

        /// <summary>黑名单：命中后该号码的来信只入库，不提醒、不计未读。</summary>
        public bool IsBlocked(string number)
        {
            string n = NormalizeNumber(number);
            if (string.IsNullOrEmpty(n)) return false;
            List<string> list = Settings.Blacklist;
            if (list == null) return false;
            string bare = Stripped(n);
            for (int i = 0; i < list.Count; i++)
            {
                string e = Stripped(NormalizeNumber(list[i]));
                if (e.Length == 0) continue;
                if (e == bare) return true;
                if (e.Length >= 7 && bare.Length >= e.Length && bare.EndsWith(e, StringComparison.Ordinal)) return true;
            }
            return false;
        }

        private static string Stripped(string digits)
        {
            if (string.IsNullOrEmpty(digits)) return "";
            return digits.StartsWith("+") ? digits.Substring(1) : digits;
        }

        /// <summary>加入黑名单，返回 false 表示本来就在里面。</summary>
        public bool BlockNumber(string number)
        {
            string n = NormalizeNumber(number);
            if (string.IsNullOrEmpty(n)) return false;
            if (IsBlocked(n)) return false;
            Settings.Blacklist.Add(n);
            SaveNow();
            return true;
        }

        public bool UnblockNumber(string number)
        {
            string n = NormalizeNumber(number);
            List<string> list = Settings.Blacklist;
            for (int i = list.Count - 1; i >= 0; i--)
            {
                if (Stripped(NormalizeNumber(list[i])) == Stripped(n)) { list.RemoveAt(i); SaveNow(); return true; }
            }
            return false;
        }

        public string NameFor(string number)
        {
            Contact c = FindContact(number);
            return c != null && !string.IsNullOrEmpty(c.Name) ? c.Name : number;
        }

        /// <summary>Old builds kept "+86..." and "86..." apart; fold such pairs into one thread.</summary>
        public void MergeDuplicateThreads()
        {
            bool merged = false;
            for (int i = Threads.Count - 1; i >= 0; i--)
            {
                Thread b = Threads[i];
                string key = Normalize(b.Number);
                if (key.Length == 0) continue;
                for (int j = 0; j < i; j++)
                {
                    Thread a = Threads[j];
                    if (Normalize(a.Number) != key) continue;
                    for (int k = 0; k < b.Messages.Count; k++) a.Messages.Add(b.Messages[k]);
                    System.Collections.Generic.List<SmsMessage> sorted =
                        new System.Collections.Generic.List<SmsMessage>(a.Messages);
                    sorted.Sort(delegate(SmsMessage x, SmsMessage y) { return x.Time.CompareTo(y.Time); });
                    a.Messages.Clear();
                    for (int s = 0; s < sorted.Count; s++) a.Messages.Add(sorted[s]);
                    if (b.Unread > a.Unread) a.Unread = b.Unread;
                    a.Pinned = a.Pinned || b.Pinned;
                    a.Muted = a.Muted || b.Muted;
                    if (a.Updated < b.Updated) a.Updated = b.Updated;
                    Threads.RemoveAt(i);
                    merged = true;
                    break;
                }
            }
            if (merged) { SortThreads(); Touch(); Log.Info("已合并重复会话"); }
        }

        public Thread FindThread(string number)
        {
            string n = NormalizeNumber(number);
            for (int i = 0; i < Threads.Count; i++)
                if (NormalizeNumber(Threads[i].Number) == n) return Threads[i];
            return null;
        }

        public Thread GetOrCreateThread(string number)
        {
            Thread t = FindThread(number);
            if (t != null) return t;
            t = new Thread();
            t.Number = number;
            t.Name = NameFor(number);
            t.Updated = DateTime.Now;
            Threads.Add(t);
            SortThreads();
            Touch();
            RaiseChanged();
            return t;
        }

        public SmsMessage Send(Thread thread, string body, int sim)
        {
            SmsMessage m = new SmsMessage();
            m.Id = NewId("m");
            m.Direction = "out";
            m.Body = body;
            m.Time = DateTime.Now;
            m.Status = "sending";
            m.Sim = sim;
            m.IsRead = true;
            thread.Messages.Add(m);
            thread.Touch();
            if (string.IsNullOrEmpty(thread.Name) || thread.Name == thread.Number) thread.Name = NameFor(thread.Number);
            SortThreads();
            Touch();
            RaiseChanged();
            return m;
        }

        public SmsMessage Receive(string number, string body, int sim)
        {
            return Receive(number, body, sim, DateTime.Now);
        }

        /// <summary>Normalizes a phone number so +86 / 86 / 11-digit forms compare equal.</summary>
        public static string Normalize(string number)
        {
            if (number == null) return "";
            StringBuilder sb = new StringBuilder(number.Length);
            for (int i = 0; i < number.Length; i++)
            {
                char c = number[i];
                if (c >= '0' && c <= '9') sb.Append(c);
                else if (c == '+' && sb.Length == 0) sb.Append(c);
            }
            string s = sb.ToString();
            if (s.StartsWith("+86")) s = s.Substring(3);
            else if (s.StartsWith("86") && s.Length > 11) s = s.Substring(2);
            if (s.StartsWith("+")) s = s.Substring(1);
            return s;
        }

        /// <summary>True when the same text already landed for this number within the window.</summary>
        public bool HasRecent(string number, string body, DateTime when, int seconds)
        {
            string key = Normalize(number);
            for (int i = 0; i < Threads.Count; i++)
            {
                Thread th = Threads[i];
                if (Normalize(th.Number) != key) continue;
                for (int k = th.Messages.Count - 1; k >= 0; k--)
                {
                    SmsMessage m = th.Messages[k];
                    if (m.Body != body) continue;
                    if (Math.Abs((m.Time - when).TotalSeconds) <= seconds) return true;
                    if (m.Time < when.AddSeconds(-seconds)) break;
                }
            }
            return false;
        }

        public SmsMessage Receive(string number, string body, int sim, DateTime when)
        {
            if (HasRecent(number, body, when, 90))
            {
                Log.Info("忽略重复来信 " + Log.Num(number) + " :: " + Log.Body(body));
                return null;
            }
            Thread t = GetOrCreateThread(number);
            SmsMessage m = new SmsMessage();
            m.Id = NewId("m");
            m.Direction = "in";
            m.Body = body;
            m.Time = DateTime.Now;
            m.Status = "received";
            m.Sim = sim;
            m.IsRead = false;
            m.Time = when;
            t.Messages.Add(m);
            t.Unread = t.Unread + 1;
            if (string.IsNullOrEmpty(t.Name) || t.Name == t.Number) t.Name = NameFor(t.Number);
            t.Touch();
            SortThreads();
            Touch();
            RaiseChanged();

            EventHandler<ThreadEventArgs> h = MessageAdded;
            if (h != null) h(this, new ThreadEventArgs(t, m));
            return m;
        }

        public SmsMessage AddIncomingHistory(Thread t, string body, DateTime when, int sim)
        {
            SmsMessage m = new SmsMessage();
            m.Id = NewId("m");
            m.Direction = "in";
            m.Body = body;
            m.Time = when;
            m.Status = "received";
            m.Sim = sim;
            m.IsRead = true;
            t.Messages.Add(m);
            return m;
        }

        public SmsMessage AddOutgoingHistory(Thread t, string body, DateTime when, int sim)
        {
            SmsMessage m = new SmsMessage();
            m.Id = NewId("m");
            m.Direction = "out";
            m.Body = body;
            m.Time = when;
            m.Status = "sent";
            m.Sim = sim;
            m.IsRead = true;
            t.Messages.Add(m);
            t.Touch();
            return m;
        }

        /// <summary>Persists a status change made by the transport thread.</summary>
        public void UpdateMessage(SmsMessage message)
        {
            if (message == null) return;
            Thread owner = null;
            for (int i = 0; i < Threads.Count && owner == null; i++)
            {
                Thread th = Threads[i];
                for (int k = 0; k < th.Messages.Count; k++)
                {
                    if (!ReferenceEquals(th.Messages[k], message) && th.Messages[k].Id != message.Id) continue;
                    owner = th;
                    break;
                }
            }
            if (owner != null) owner.Touch();
            Touch();
            RaiseChanged();
        }

        public void DeleteThread(Thread t)
        {
            Threads.Remove(t);
            Touch();
            RaiseChanged();
        }

        public void MarkRead(Thread t)
        {
            if (t.Unread == 0) return;
            t.Unread = 0;
            for (int i = 0; i < t.Messages.Count; i++) t.Messages[i].IsRead = true;
            Touch();
            RaiseChanged();
        }

        public void MarkAllRead()
        {
            for (int i = 0; i < Threads.Count; i++) Threads[i].Unread = 0;
            Touch();
            RaiseChanged();
        }

        public void SortThreads()
        {
            List<Thread> sorted = new List<Thread>(Threads);
            sorted.Sort(delegate(Thread a, Thread b)
            {
                if (a.Pinned != b.Pinned) return a.Pinned ? -1 : 1;
                return b.Updated.CompareTo(a.Updated);
            });
            // keep the ObservableCollection in sync without resetting when already ordered
            bool same = sorted.Count == Threads.Count;
            if (same)
            {
                for (int i = 0; i < sorted.Count; i++) if (!ReferenceEquals(sorted[i], Threads[i])) { same = false; break; }
            }
            if (same) return;
            for (int i = 0; i < sorted.Count; i++)
            {
                int cur = Threads.IndexOf(sorted[i]);
                if (cur != i) Threads.Move(cur, i);
            }
        }

        // ------------------------------------------------------------------- csv

        public void ExportContactsCsv(string path)
        {
            StringBuilder sb = new StringBuilder();
            sb.AppendLine("name;number;group;notes");
            foreach (Contact c in Contacts)
            {
                sb.AppendLine(string.Join(";", new string[]
                {
                    CsvEscape(c.Name), CsvEscape(c.Number), CsvEscape(c.Group), CsvEscape(c.Notes)
                }));
            }
            File.WriteAllText(path, sb.ToString(), new UTF8Encoding(true));
        }

        public int ImportContactsCsv(string path)
        {
            string[] lines = File.ReadAllLines(path, Encoding.UTF8);
            int added = 0;
            for (int i = 0; i < lines.Length; i++)
            {
                string line = lines[i];
                if (string.IsNullOrWhiteSpace(line)) continue;
                if (i == 0 && line.IndexOf("number", StringComparison.OrdinalIgnoreCase) >= 0 &&
                    line.IndexOf("name", StringComparison.OrdinalIgnoreCase) >= 0) continue;

                string[] parts = line.Split(';');
                string name, number, group = "", notes = "";
                if (parts.Length >= 6)
                {
                    // MbnSms format: display;first;middle;family;phone;group;notes
                    name = parts[1].Trim();
                    if (name.Length == 0) name = (parts[2] + " " + parts[4]).Trim();
                    number = parts[5].Trim();
                    group = parts[6].Trim();
                    if (parts.Length > 7) notes = parts[7].Trim();
                }
                else if (parts.Length >= 2)
                {
                    name = parts[0].Trim();
                    number = parts[1].Trim();
                    if (parts.Length > 2) group = parts[2].Trim();
                    if (parts.Length > 3) notes = parts[3].Trim();
                }
                else continue;

                if (string.IsNullOrEmpty(number)) continue;
                Contact existing = FindContact(number);
                if (existing != null) { existing.Name = name; existing.Group = group; continue; }
                Contacts.Add(new Contact
                {
                    Id = NewId("c"),
                    Name = name,
                    Number = number,
                    Group = group,
                    Notes = notes
                });
                added++;
            }
            Touch();
            RaiseChanged();
            return added;
        }

        public void ExportMessagesCsv(string path)
        {
            StringBuilder sb = new StringBuilder();
            sb.AppendLine("time;direction;number;name;status;sim;body");
            foreach (Thread t in Threads)
            {
                foreach (SmsMessage m in t.Messages)
                {
                    sb.AppendLine(string.Join(";", new string[]
                    {
                        m.Time.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture),
                        m.IsOut ? "out" : "in",
                        CsvEscape(t.Number),
                        CsvEscape(t.DisplayName),
                        m.Status,
                        m.Sim.ToString(),
                        CsvEscape(m.Body)
                    }));
                }
            }
            File.WriteAllText(path, sb.ToString(), new UTF8Encoding(true));
        }

        private static string CsvEscape(string s)
        {
            if (s == null) return "";
            s = s.Replace("\r", " ").Replace("\n", " ");
            if (s.IndexOf(';') >= 0 || s.IndexOf('"') >= 0) return "\"" + s.Replace("\"", "\"\"") + "\"";
            return s;
        }

        // ------------------------------------------------------------------ demo

        /// <summary>True when the data file was missing or empty — the caller decides whether to seed demo content.</summary>
        public bool NeedsFirstSeed { get; set; }
        private bool _triedBackup;

        /// <summary>True when anything still carries the demo flag.</summary>
        // ------------------------------------------------------- demo signatures
        // Old builds seeded the same fixtures without the demo flag, so recognise
        // them by content. Only exact matches are treated as demo data.

        private static readonly string[] SeedNumbers = {
            "+8613800138000", "+8613922446688", "+8618677889900", "+79012234455", "10086", "+8613755662211"
        };

        private static readonly string[,] SeedContacts = {
            { "林晓", "+86 138 0013 8000" },
            { "陈可", "+86 139 2244 6688" },
            { "Li Wei", "+86 186 7788 9900" },
            { "Anna Petrova", "+7 901 223 4455" },
            { "10086", "10086" },
            { "快递小哥", "+86 137 5566 2211" }
        };

        private static readonly string[,] SeedTemplates = {
            { "会议提醒", "您好，提醒您今天 15:00 的项目会议，会议室 B-302。如无法参加请提前告知，谢谢。" },
            { "验证码转发", "验证码已收到，稍后处理。" },
            { "已到家", "我已经到家了，路上一切顺利，勿念。" }
        };

        private static readonly string[] SeedBodies = {
            "今天降温了，出门记得加件外套。",
            "顺便把伞带上，下午可能有雨。",
            "好的，我出门前看一下天气。",
            "嗯嗯，晚上回来吃饭吗？",
            "我炖了汤 🍲",
            "明天的评审材料我发你邮箱了，麻烦看一下第 3 页的接口时序。",
            "收到，我今晚过一遍，有问题直接标注在文档里。",
            "好，辛苦。",
            "【中国移动】您本月已使用流量 12.4GB，剩余 7.6GB。回复 CXLL 查询详情。",
            "Hi! The parcel arrived this morning, everything looks good. Thank you!",
            "Great, glad to hear it. Let me know if anything is missing.",
            "合同盖章版已寄出，单号 SF1234567890，预计后天送达。"
        };

        private static bool IsSeedContact(Contact c)
        {
            if (c == null) return false;
            if (c.Demo) return true;
            string number = NormalizeNumber(c.Number);
            for (int i = 0; i < SeedContacts.GetLength(0); i++)
            {
                if (c.Name == SeedContacts[i, 0] && number == NormalizeNumber(SeedContacts[i, 1])) return true;
            }
            return false;
        }

        private static bool IsSeedTemplate(Template t)
        {
            if (t == null) return false;
            if (t.Demo) return true;
            for (int i = 0; i < SeedTemplates.GetLength(0); i++)
            {
                if (t.Title == SeedTemplates[i, 0] && t.Body == SeedTemplates[i, 1]) return true;
            }
            return false;
        }

        /// <summary>
        /// A conversation counts as seeded only when its number is one of the fixtures
        /// and every single message matches a fixture body — any real message keeps it.
        /// </summary>
        private static bool IsSeedThread(Thread t)
        {
            if (t == null) return false;
            if (t.Demo) return true;
            if (t.Messages.Count == 0) return false;
            string number = NormalizeNumber(t.Number);
            bool known = false;
            for (int i = 0; i < SeedNumbers.Length; i++)
            {
                if (number == SeedNumbers[i]) { known = true; break; }
            }
            if (!known) return false;
            for (int i = 0; i < t.Messages.Count; i++)
            {
                string body = t.Messages[i].Body ?? "";
                bool hit = false;
                for (int k = 0; k < SeedBodies.Length; k++)
                {
                    if (body == SeedBodies[k]) { hit = true; break; }
                }
                if (!hit) return false;
            }
            return true;
        }

        /// <summary>True when anything still looks like seeded demo content.</summary>
        public bool HasDemoData
        {
            get
            {
                for (int i = 0; i < Threads.Count; i++) if (IsSeedThread(Threads[i])) return true;
                for (int i = 0; i < Contacts.Count; i++) if (IsSeedContact(Contacts[i])) return true;
                for (int i = 0; i < Templates.Count; i++) if (IsSeedTemplate(Templates[i])) return true;
                return false;
            }
        }

        /// <summary>Delete every seeded demo contact/conversation/template; real data is never touched.</summary>
        public void PurgeDemoData(out int threads, out int contacts, out int templates)
        {
            threads = 0; contacts = 0; templates = 0;
            for (int i = Threads.Count - 1; i >= 0; i--)
            {
                if (!IsSeedThread(Threads[i])) continue;
                Threads.RemoveAt(i); threads++;
            }
            for (int i = Contacts.Count - 1; i >= 0; i--)
            {
                if (!IsSeedContact(Contacts[i])) continue;
                Contacts.RemoveAt(i); contacts++;
            }
            for (int i = Templates.Count - 1; i >= 0; i--)
            {
                if (!IsSeedTemplate(Templates[i])) continue;
                Templates.RemoveAt(i); templates++;
            }
            if (threads + contacts + templates > 0)
            {
                Log.Info("清除演示数据: 会话 " + threads + " / 联系人 " + contacts + " / 模板 " + templates);
                _dirty = true;
                Save();
                RaiseChanged();
            }
        }
        public void SeedDemo()
        {
            Log.Info("写入演示数据");
            Settings.DemoMode = true;

            Contacts.Add(new Contact { Demo = true, Id = NewId("c"), Name = "林晓", Number = "+86 138 0013 8000", Group = "家人", Notes = "常用联系人" });
            Contacts.Add(new Contact { Demo = true, Id = NewId("c"), Name = "陈可", Number = "+86 139 2244 6688", Group = "同事", Notes = "项目对接" });
            Contacts.Add(new Contact { Demo = true, Id = NewId("c"), Name = "Li Wei", Number = "+86 186 7788 9900", Group = "客户", Notes = "" });
            Contacts.Add(new Contact { Demo = true, Id = NewId("c"), Name = "Anna Petrova", Number = "+7 901 223 4455", Group = "海外", Notes = "" });
            Contacts.Add(new Contact { Demo = true, Id = NewId("c"), Name = "10086", Number = "10086", Group = "服务", Notes = "运营商客服" });
            Contacts.Add(new Contact { Demo = true, Id = NewId("c"), Name = "快递小哥", Number = "+86 137 5566 2211", Group = "", Notes = "" });

            Templates.Add(new Template { Demo = true, Id = NewId("t"), Title = "会议提醒", Body = "您好，提醒您今天 15:00 的项目会议，会议室 B-302。如无法参加请提前告知，谢谢。" });
            Templates.Add(new Template { Demo = true, Id = NewId("t"), Title = "验证码转发", Body = "验证码已收到，稍后处理。" });
            Templates.Add(new Template { Demo = true, Id = NewId("t"), Title = "已到家", Body = "我已经到家了，路上一切顺利，勿念。" });

            DateTime now = DateTime.Now;
            Thread t1 = new Thread { Demo = true, Number = "+86 138 0013 8000", Name = "林晓", Pinned = true, Unread = 2 };
            AddIncomingHistory(t1, "今天降温了，出门记得加件外套。", now.AddHours(-3).AddMinutes(-12), 0);
            AddIncomingHistory(t1, "顺便把伞带上，下午可能有雨。", now.AddHours(-3).AddMinutes(-10), 0);
            t1.Messages.Add(OutgoingFor("好的，我出门前看一下天气。", now.AddHours(-3).AddMinutes(-4)));
            AddIncomingHistory(t1, "嗯嗯，晚上回来吃饭吗？", now.AddHours(-1).AddMinutes(-20), 0);
            AddIncomingHistory(t1, "我炖了汤 🍲", now.AddHours(-1).AddMinutes(-18), 0);
            Threads.Add(t1);

            Thread t2 = new Thread { Demo = true, Number = "+86 139 2244 6688", Name = "陈可", Unread = 0 };
            AddIncomingHistory(t2, "明天的评审材料我发你邮箱了，麻烦看一下第 3 页的接口时序。", now.AddDays(-1).AddHours(-2), 0);
            t2.Messages.Add(OutgoingFor("收到，我今晚过一遍，有问题直接标注在文档里。", now.AddDays(-1).AddHours(-2).AddMinutes(6)));
            AddIncomingHistory(t2, "好，辛苦。", now.AddDays(-1).AddHours(-2).AddMinutes(8), 0);
            Threads.Add(t2);

            Thread t3 = new Thread { Demo = true, Number = "10086", Name = "10086", Unread = 0 };
            AddIncomingHistory(t3, "【中国移动】您本月已使用流量 12.4GB，剩余 7.6GB。回复 CXLL 查询详情。", now.AddDays(-2).AddHours(-5), 0);
            Threads.Add(t3);

            Thread t4 = new Thread { Demo = true, Number = "+7 901 223 4455", Name = "Anna Petrova", Unread = 0 };
            AddIncomingHistory(t4, "Hi! The parcel arrived this morning, everything looks good. Thank you!", now.AddDays(-4), 1);
            t4.Messages.Add(OutgoingFor("Great, glad to hear it. Let me know if anything is missing.", now.AddDays(-4).AddMinutes(20), 1));
            Threads.Add(t4);

            Thread t5 = new Thread { Demo = true, Number = "+86 186 7788 9900", Name = "Li Wei", Unread = 0 };
            AddIncomingHistory(t5, "合同盖章版已寄出，单号 SF1234567890，预计后天送达。", now.AddDays(-6), 0);
            Threads.Add(t5);

            // fix unread flags on seeded incoming messages
            foreach (Thread t in Threads)
            {
                int unread = t.Unread;
                for (int i = t.Messages.Count - 1; i >= 0 && unread > 0; i--)
                {
                    if (!t.Messages[i].IsOut) { t.Messages[i].IsRead = false; unread--; }
                }
                t.Touch();
            }

            _dirty = true;
            Save();
        }

        private SmsMessage OutgoingFor(string body, DateTime when)
        {
            return OutgoingFor(body, when, 0);
        }

        private SmsMessage OutgoingFor(string body, DateTime when, int sim)
        {
            SmsMessage m = new SmsMessage();
            m.Id = NewId("m");
            m.Direction = "out";
            m.Body = body;
            m.Time = when;
            m.Status = "delivered";
            m.Sim = sim;
            m.IsRead = true;
            return m;
        }
    }
}
