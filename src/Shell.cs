using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Threading;

namespace MbnSmsNext
{
    public enum DialogKind { Info, Success, Warning, Error }

    public class NavItem : Observable
    {
        public string Key { get; set; }
        public string Glyph { get; set; }
        public string Page { get; set; }

        private string _title;
        public string Title
        {
            get { return _title; }
            set { Set(ref _title, value, "Title"); }
        }

        private int _count;
        public int Count
        {
            get { return _count; }
            set
            {
                if (Set(ref _count, value, "Count"))
                {
                    Raise("BadgeVis");
                    Raise("BadgeText");
                }
            }
        }

        public string BadgeText { get { return _count > 99 ? "99+" : _count.ToString(); } }
        public Visibility BadgeVis { get { return _count > 0 ? Visibility.Visible : Visibility.Collapsed; } }
    }

    public interface IShellPage
    {
        FrameworkElement View { get; }
        void OnShown();
        void RefreshLanguage();
    }

    public sealed class Shell
    {
        public static Shell Current;

        public readonly Window Win;
        private readonly ListBox _nav;
        private readonly ContentControl _pageHost;
        private readonly TextBlock _pageTitle;
        private readonly TextBlock _themeGlyph;
        private readonly TextBlock _maxGlyph;
        private readonly Border _deviceCard;
        private readonly TextBlock _deviceName;
        private readonly TextBlock _deviceState;
        private readonly TextBlock _signalGlyph;
        private readonly Border _toastBox;
        private readonly TextBlock _toastGlyph;
        private readonly TextBlock _toastTitle;
        private readonly TextBlock _toastText;
        private readonly TextBlock _newMessageText;
        private readonly DispatcherTimer _toastTimer;
        private readonly DispatcherTimer _badgeTimer;

        private readonly ObservableCollection<NavItem> _items = new ObservableCollection<NavItem>();
        private readonly Dictionary<string, IShellPage> _pages = new Dictionary<string, IShellPage>();
        private TrayIcon _tray;
        private bool _closingForReal;
        private DeviceInfo _device = new DeviceInfo();

        public Shell()
        {
            Current = this;
            Win = Ui.Load<Window>("ui/Shell.xaml");
            Win.Title = AppEnv.AppName;
            ApplyFlowDirection();

            _nav = (ListBox)Win.FindName("Nav");
            _pageHost = (ContentControl)Win.FindName("PageHost");
            _pageTitle = (TextBlock)Win.FindName("PageTitle");
            _themeGlyph = (TextBlock)Win.FindName("ThemeGlyph");
            _maxGlyph = (TextBlock)Win.FindName("MaxGlyph");
            _deviceCard = (Border)Win.FindName("DeviceCard");
            _deviceName = (TextBlock)Win.FindName("DeviceName");
            _deviceState = (TextBlock)Win.FindName("DeviceState");
            _signalGlyph = (TextBlock)Win.FindName("SignalGlyph");
            _toastBox = (Border)Win.FindName("ToastBox");
            _toastGlyph = (TextBlock)Win.FindName("ToastGlyph");
            _toastTitle = (TextBlock)Win.FindName("ToastTitle");
            _toastText = (TextBlock)Win.FindName("ToastText");
            _newMessageText = (TextBlock)Win.FindName("NewMessageText");
            BrandIconRefresh();
            Win.SourceInitialized += delegate { NativeAnim.Enable(Win); };

            BuildNav();
            WireWindow();
            WireTitleBar();

            Log.Info("shell: wired");
            _toastTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(3.4) };
            _toastTimer.Tick += delegate { _toastTimer.Stop(); HideToast(); };

            _badgeTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(2) };
            _badgeTimer.Tick += delegate { UpdateBadges(); };
            _badgeTimer.Start();

            Loc.Current.LanguageChanged += OnLanguageChanged;
            Theme.Changed += OnThemeChanged;
            ApplyWindowGeometry();
            ApplyTexts();
            ShowPage("messages");
            UpdateBadges();

            Transport.Current.DeviceChanged += OnDeviceChanged;
            Transport.Current.Incoming += OnSmsArrived;
            Transport.Current.Start();

        // 新装/空库：有真实短信通道就不要演示数据；没有通道才播种，便于先熟悉界面。
        Store store = Store.Current;
        if (Transport.Current.UsingRealModem)
        {
            if (store.HasDemoData)
            {
                int th, cs, tp;
                store.PurgeDemoData(out th, out cs, out tp);
                store.Settings.DemoMode = false;
                store.SaveNow();
                Log.Info("检测到真实通道，已移除演示数据");
            }
            store.Settings.DemoMode = false;
            if (store.NeedsFirstSeed) { store.SaveNow(); store.NeedsFirstSeed = false; }
        }
        else if (store.NeedsFirstSeed)
        {
            store.SeedDemo();
            store.NeedsFirstSeed = false;
        }
            System.Threading.ThreadPool.QueueUserWorkItem(delegate { ImportHistory(); });
            UpdateDeviceCard(Transport.Current.Device);

            // 托盘常驻：随时可右键菜单，收消息能闪图标，不依赖“最小化到托盘”
            SetupTray();
            Win.Activated += delegate { StopTrayFlash(); };

            PersistSettingsOnce();
            Messages.UpdateBlockedMarks();
            Log.Info("shell: init-done");
            if (!string.IsNullOrEmpty(Program.StartPage)) ShowPage(Program.StartPage);
            Win.Closing += OnClosing;
            Win.Closed += OnClosed;
            Win.StateChanged += delegate
            {
                _maxGlyph.Text = Win.WindowState == WindowState.Maximized ? "\uE923" : "\uE922";
                WindowFix.ApplyMaximizePadding(Win);
            };
        }

        // ------------------------------------------------------------- setup
        private void BuildNav()
        {
            _items.Add(new NavItem { Key = "Nav.Messages", Glyph = "\uE8BD", Page = "messages" });
            _items.Add(new NavItem { Key = "Nav.Contacts", Glyph = "\uE77B", Page = "contacts" });
            _items.Add(new NavItem { Key = "Nav.Templates", Glyph = "\uE8A4", Page = "templates" });
            _items.Add(new NavItem { Key = "Nav.Device", Glyph = "\uE8EA", Page = "device" });
            _items.Add(new NavItem { Key = "Nav.Settings", Glyph = "\uE713", Page = "settings" });
            _nav.ItemsSource = _items;
            if (!string.IsNullOrEmpty(Program.StartPage)) ShowPage(Program.StartPage);
            _nav.SelectionChanged += delegate
            {
                NavItem it = _nav.SelectedItem as NavItem;
                if (it != null) ShowPage(it.Page);
            };
            _nav.SelectedIndex = 0;
        }

        private void WireWindow()
        {
            Win.PreviewKeyDown += delegate(object s, KeyEventArgs e)
            {
                if (Keyboard.Modifiers == ModifierKeys.Control)
                {
                    if (e.Key == Key.N) { OpenNewMessage(); e.Handled = true; }
                    else if (e.Key == Key.F) { FocusSearch(); e.Handled = true; }
                    else if (e.Key >= Key.D1 && e.Key <= Key.D5)
                    {
                        _nav.SelectedIndex = e.Key - Key.D1;
                        e.Handled = true;
                    }
                }
            };
        }

        private void WireTitleBar()
        {
            FrameworkElement bar = (FrameworkElement)Win.FindName("TitleBar");
            bar.MouseLeftButtonDown += delegate(object s, MouseButtonEventArgs e)
            {
                if (Ui.Ancestor<Button>(e.OriginalSource as DependencyObject) != null) return;
                if (e.ClickCount == 2) ToggleMaximize();
                else { try { Win.DragMove(); } catch { } }
            };

            ((Button)Win.FindName("MinBtn")).Click += delegate
            {
                // 最小化固定收进任务栏（不进托盘、不隐藏）
                Win.WindowState = WindowState.Minimized;
            };
            ((Button)Win.FindName("MaxBtn")).Click += delegate { ToggleMaximize(); };
            ((Button)Win.FindName("CloseBtn")).Click += delegate { Win.Close(); };
            ((Button)Win.FindName("ThemeBtn")).Click += delegate { CycleTheme(); };
            ((Button)Win.FindName("NewMessageBtn")).Click += delegate { OpenNewMessage(); };
            _deviceCard.MouseLeftButtonUp += delegate { SelectPage("device"); };
        }

        private void ApplyWindowGeometry()
        {
            AppSettings s = Store.Current.Settings;
            double w = s.WindowWidth, h = s.WindowHeight;
            Win.Width = Math.Max(w, Win.MinWidth);
            Win.Height = Math.Max(h, Win.MinHeight);
            Rect wa = SystemParameters.WorkArea;
            if (Win.Width > wa.Width * 1.05) Win.Width = wa.Width;
            if (Win.Height > wa.Height * 1.05) Win.Height = wa.Height;
        }


        public void OnThemeOrLanguageChanged()
        {
            ApplyFlowDirection();
            ApplyTexts();
            foreach (System.Collections.Generic.KeyValuePair<string, IShellPage> kv in _pages)
            {
                try { kv.Value.RefreshLanguage(); }
                catch (Exception ex) { Log.Warn("刷新页面失败: " + kv.Key + " / " + ex.Message); }
            }
            UpdateBadges();
            Transport.Current.Refresh();
            UpdateDeviceCard(Transport.Current.Device);
        }
        /// <summary>Arabic reads right to left; every other language stays left to right.</summary>
        private void ApplyFlowDirection()
        {
            FlowDirection dir = Loc.Current.IsRtl ? FlowDirection.RightToLeft : FlowDirection.LeftToRight;
            FrameworkElement root = Win.Content as FrameworkElement;
            if (root == null) return;
            if (root.FlowDirection != dir) root.FlowDirection = dir;
            // Keep phone numbers, counters and dates in European digits even in Arabic.
            System.Windows.Media.NumberSubstitution.SetSubstitution(root,
                dir == FlowDirection.RightToLeft ? System.Windows.Media.NumberSubstitutionMethod.European
                                                 : System.Windows.Media.NumberSubstitutionMethod.Context);
        }
        public void ToggleMaximize()
        {
            Win.WindowState = Win.WindowState == WindowState.Maximized ? WindowState.Normal : WindowState.Maximized;
        }

        // ------------------------------------------------------------ theme
        private void CycleTheme()
        {
            AppSettings s = Store.Current.Settings;
            s.Theme = s.Theme == "System" ? "Light" : s.Theme == "Light" ? "Dark" : "System";
            Theme.Apply(s);
            Store.Current.SaveNow();
            Toast(Loc.T("Theme.Title"), Loc.T("Theme." + s.Theme), DialogKind.Info);
        }

        private void OnThemeChanged(object sender, EventArgs e)
        {
            string m = Store.Current.Settings.Theme;
            _themeGlyph.Text = m == "Dark" ? "\uE708" : m == "Light" ? "\uE706" : "\uE7E8";
        }

        private void OnLanguageChanged(object sender, EventArgs e)
        {
            ApplyTexts();
            foreach (IShellPage p in _pages.Values) p.RefreshLanguage();
        }

        /// <summary>标题栏图标与托盘、app.ico 用同一份画法，保证三处一致。</summary>
        private void BrandIconRefresh()
        {
            try
            {
                Image img = Win.FindName("BrandIcon") as Image;
                if (img == null) return;
                img.Source = AppIcon.Image(44, Theme.IsDark ? AppIcon.Dark : AppIcon.Light, false);
            }
            catch (Exception ex) { Log.Warn("生成标题栏图标失败: " + ex.Message); }
        }

        private void ApplyTexts()
        {
            foreach (NavItem it in _items) it.Title = Loc.T(it.Key);
            _newMessageText.Text = Loc.T("Nav.NewMessage");
            UpdateDeviceCard(_device);
            NavItem sel = _nav.SelectedItem as NavItem;
            if (sel != null) _pageTitle.Text = Loc.T(sel.Key);
        }

        // ------------------------------------------------------------ pages
        public void SelectPage(string key)
        {
            foreach (NavItem it in _items)
            {
                if (it.Page == key) { _nav.SelectedItem = it; return; }
            }
        }

        private IShellPage CreatePage(string key)
        {
            switch (key)
            {
                case "messages": return new MessagesPage(this);
                case "contacts": return new ContactsPage(this);
                case "templates": return new TemplatesPage(this);
                case "device": return new DevicePage(this);
                case "settings": return new SettingsPage(this);
            }
            return new PlaceholderPage(Loc.T("Nav.Messages"));
        }

        private void OnDeviceChanged(object sender, DeviceInfo d)
        {
            UpdateDeviceCard(d);
        }
        public void Show() { Win.Show(); }

        public void Activate() { Win.Activate(); }

        public void ShowPage(string key)
        {
            if (key == null) return;
            IShellPage page;
            if (!_pages.TryGetValue(key, out page))
            {
                try
                {
                    page = CreatePage(key);
                }
                catch (Exception ex)
                {
                    Log.Error("页面创建失败: " + key, ex);
                    page = new PlaceholderPage(key + ": " + ex.Message);
                }
                _pages[key] = page;
                _pageHost.Content = page.View;
            }
            _pageHost.Content = page.View;
            NavItem it = _nav.SelectedItem as NavItem;
            if (it != null && it.Page == key) _pageTitle.Text = Loc.T(it.Key);
            else
            {
                foreach (NavItem n in _items)
                    if (n.Page == key) { _pageTitle.Text = Loc.T(n.Key); break; }
            }
            page.OnShown();
            if (!_pages.ContainsKey(key)) _pages[key] = page;

            UIElement v = page.View;
            v.BeginAnimation(UIElement.OpacityProperty, null);
            v.Opacity = 0;
            DoubleAnimation fade = new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(140));
            v.BeginAnimation(UIElement.OpacityProperty, fade);
        }

        public MessagesPage Messages
        {
            get
            {
                IShellPage p;
                if (_pages.TryGetValue("messages", out p)) return p as MessagesPage;
                ShowPage("messages");
                _pages.TryGetValue("messages", out p);
                return p as MessagesPage;
            }
        }

        public void OpenNewMessage()
        {
            MessagesPage mp = Messages;
            if (mp != null) mp.BeginNewMessage();
        }

        public void OpenThread(Thread t)
        {
            MessagesPage mp = Messages;
            if (mp != null) mp.SelectThread(t);
        }

        private void FocusSearch()
        {
            MessagesPage mp = Messages;
            if (mp != null) mp.FocusSearch();
        }

        // ------------------------------------------------------------ state
        public void UpdateBadges()
        {
            int unread = Store.Current.TotalUnread;
            foreach (NavItem it in _items)
            {
                if (it.Page == "messages") it.Count = unread;
            }
        }

        public void UpdateDeviceCard(DeviceInfo d)
        {
            _device = d;
            if (d == null) return;
            string name = string.IsNullOrEmpty(d.Manufacturer) ? Loc.T("Device.Unknown") : d.Manufacturer;
            _deviceName.Text = Fmt.Isolate(string.IsNullOrEmpty(d.Name) ? name : d.Name);
            string state = d.Demo ? Loc.T("Device.DemoMode")
                : d.Connected ? (string.IsNullOrEmpty(d.OperatorName) ? Loc.T("Device.Ready") : d.OperatorName)
                : Loc.T("Device.NoDevice");
            _deviceState.Text = state;
            _signalGlyph.Text = d.Connected ? "\uE874" : "\uE9F3";
            Ui.Foreground(_signalGlyph, d.Connected ? "SuccessBrush" : "TextTertiaryBrush");
        }

        // ------------------------------------------------------------ tray
        public void SetupTray()
        {
            if (_tray != null) return;
            _tray = new TrayIcon(AppEnv.AppName);
            _tray.Activated += delegate { ShowFromTray(); };
            _tray.MenuRequested += delegate { ShowTrayMenu(); };
            _tray.UpdateTooltip(AppEnv.AppName);
            _tray.Show();
            Application.Current.Exit += delegate { DisposeTray(); };
            Application.Current.SessionEnding += delegate { DisposeTray(); };
            AppDomain.CurrentDomain.ProcessExit += delegate { DisposeTray(); };
        }

        private void DisposeTray()
        {
            try { if (_tray != null) { _tray.Dispose(); _tray = null; } } catch { }
        }

        private void ShowTrayMenu()
        {
            TrayMenu.Show(this);
        }

        public void HideToTray(bool tip)
        {
            Win.Hide();
            SetupTray();
            if (tip) Toast(Loc.T("Tray.Minimized"), Loc.T("Tray.MinimizedBody"), DialogKind.Info);
        }

        public void ShowFromTray()
        {
            Win.Show();
            if (Win.WindowState == WindowState.Minimized) Win.WindowState = WindowState.Normal;
            Win.Activate();
            Win.Topmost = true;
            Win.Topmost = false;
        }

        private void OnClosing(object sender, CancelEventArgs e)
        {
            if (_closingForReal) return;
            AppSettings s = Store.Current.Settings;

            // 设置里选过行为 → 直接照做
            if (!string.IsNullOrEmpty(s.CloseAction))
            {
                if (s.CloseAction == "exit") { ExitAppCore(); return; }
                e.Cancel = true;
                HideToTray(true);
                return;
            }

            // 还没选过 → 首次询问一次（选择即记住）
            e.Cancel = true;
            string choice = Dialogs.CloseChoice(Win);
            if (choice == null) return;

            s.CloseAction = choice;
            s.CloseToTray = choice == "tray";
            s.CloseRemember = true;
            Store.Current.SaveNow();
            Log.Info("关闭窗口选择: " + choice);

            if (choice == "exit") ExitAppCore();
            else HideToTray(true);
        }

        private void ExitAppCore()
        {
            PersistGeometry();
            Store.Current.SaveNow();
            _closingForReal = true;
            if (_tray != null) { _tray.Dispose(); _tray = null; }
            Application.Current.Shutdown();
        }

        public void ExitApp()
        {
            ExitAppCore();
        }

        private void PersistGeometry()
        {
            AppSettings s = Store.Current.Settings;
            if (Win.WindowState == WindowState.Normal)
            {
                s.WindowWidth = Win.Width;
                s.WindowHeight = Win.Height;
            }
            else
            {
                s.WindowWidth = Win.RestoreBounds.Width;
                s.WindowHeight = Win.RestoreBounds.Height;
            }
        }

        private void OnClosed(object sender, EventArgs e)
        {
            Loc.Current.LanguageChanged -= OnLanguageChanged;
            Theme.Changed -= OnThemeChanged;
        }

        // ------------------------------------------------------------ toast
        public void Toast(string title, string text, DialogKind kind)
        {
            if (Win == null) return;
            _toastTitle.Text = title ?? "";
            _toastText.Text = text ?? "";
            _toastGlyph.Text = kind == DialogKind.Error ? "\uEA39"
                : kind == DialogKind.Warning ? "\uE7BA"
                : kind == DialogKind.Success ? "\uE930" : "\uE946";
            Ui.Foreground(_toastGlyph, kind == DialogKind.Error ? "DangerBrush"
                : kind == DialogKind.Warning ? "WarningBrush"
                : kind == DialogKind.Success ? "SuccessBrush" : "AccentBrush");

            _toastBox.Visibility = Visibility.Visible;
            _toastBox.BeginAnimation(UIElement.OpacityProperty, null);
            DoubleAnimation fade = new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(160));
            _toastBox.BeginAnimation(UIElement.OpacityProperty, fade);
            _toastTimer.Stop();
            _toastTimer.Start();
        }

        private void HideToast()
        {
            DoubleAnimation fade = new DoubleAnimation(1, 0, TimeSpan.FromMilliseconds(220));
            fade.Completed += delegate { _toastBox.Visibility = Visibility.Collapsed; };
            _toastBox.BeginAnimation(UIElement.OpacityProperty, fade);
        }

        public Window OwnerWindow { get { return Win; } }

        private void OnSmsArrived(object sender, IncomingSms e)
        {
            if (e == null || string.IsNullOrEmpty(e.From))
            {
                Log.Info("忽略没有发件号码的来信");
                return;
            }
            if (Win == null) return;
            Win.Dispatcher.BeginInvoke(new Action(delegate
            {
                try
                {
                    // Long SMS arrive as back-to-back records (sometimes with a segment index,
                    // sometimes without); glue the continuation onto the previous bubble.
                    {
                        Thread prevThread = Store.Current.FindThread(e.From);
                        if (prevThread != null && prevThread.Messages.Count > 0)
                        {
                            SmsMessage last = prevThread.Messages[prevThread.Messages.Count - 1];
                            bool continuation = e.PartTotal > 1 && e.PartIndex > 1;
                            if (!continuation)
                                continuation = Math.Abs((e.Time - last.Time).TotalSeconds) <= 8
                                    && (last.Body ?? "").Length >= 60
                                    && !EndsSentence(last.Body);
                            if (last.Direction == "in" && continuation)
                            {
                                last.Body = (last.Body ?? "") + e.Body;
                                last.Time = e.Time;
                                Store.Current.SaveNow();
                                Log.Info("长短信拼接: " + e.From + " 新增 " + (e.Body ?? "").Length + " 字");
                                if (Store.Current.IsBlocked(e.From))
                                {
                                    last.IsRead = true;
                                    if (prevThread.Unread > 0) prevThread.Unread = 0;
                                    UpdateBadges();
                                    Messages.OnIncoming(prevThread);
                                    return;
                                }
                                UpdateBadges();
                                NotifyIncoming(prevThread, last);
                                Messages.OnIncoming(prevThread);
                                return;
                            }
                        }
                    }

                    SmsMessage added = Store.Current.Receive(e.From, e.Body, 1, e.Time);
                    if (added == null) return;
                    Thread t = Store.Current.FindThread(e.From);
                    if (t == null) return;
                    // 黑名单：照常入库，但不弹通知、不闪托盘、不计未读
                    if (Store.Current.IsBlocked(e.From))
                    {
                        added.IsRead = true;
                        if (t.Unread > 0) t.Unread = 0;
                        UpdateBadges();
                        Messages.OnIncoming(t);
                        Log.Info("黑名单来信已静默");
                        return;
                    }

                    UpdateBadges();
                    NotifyIncoming(t, t.Messages[t.Messages.Count - 1]);
                    Messages.OnIncoming(t);
                }
                catch (Exception ex)
                {
                    Log.Warn("处理收到的短信失败: " + ex.Message);
                }
            }));
        }

        /// <summary>Pulls whatever the modem already stored so the list is not empty on first run.</summary>
        /// <summary>Strip formatting noise so "+86 138-0013-8000" and "+8613800138000" share one thread.</summary>
        internal static string CleanNumber(string value)
        {
            if (string.IsNullOrEmpty(value)) return "";
            string s = value.Trim();
            System.Text.StringBuilder sb = new System.Text.StringBuilder(s.Length);
            for (int i = 0; i < s.Length; i++)
            {
                char c = s[i];
                if (c >= '0' && c <= '9') sb.Append(c);
                else if (c == '+' && sb.Length == 0) sb.Append(c);
            }
            return sb.ToString();
        }
        /// <summary>Writes the settings file once at startup so newly added keys exist on disk.</summary>
        private static bool _persisted;
        private static void PersistSettingsOnce()
        {
            if (_persisted) return;
            _persisted = true;
            try { Store.Current.SaveNow(); }
            catch (Exception ex) { Log.Warn("写入设置失败: " + ex.Message); }
        }
        private void ImportHistory()
        {
            if (!Store.Current.Settings.ImportHistory) { Log.Info("导入历史: 已在设置中关闭"); return; }
            System.Collections.Generic.List<IncomingSms> list;
            try
            {
                list = Transport.Current.ReadHistory(SmsImportLimit);
            }
            catch (Exception ex)
            {
                Log.Warn("读取历史短信失败: " + ex.Message);
                return;
            }
            Log.Info("导入历史: 读到 " + (list == null ? 0 : list.Count) + " 条");
            if (list == null || list.Count == 0) return;
            Win.Dispatcher.BeginInvoke(new Action(delegate
            {
                int added = 0, skipped = 0;
                AppSettings st = Store.Current.Settings;
                System.Collections.Generic.HashSet<string> known =
                    new System.Collections.Generic.HashSet<string>(st.ImportedIds);
                bool keysChanged = false;

                System.Collections.Generic.List<IncomingSms> merged = MergeSegments(list);
                for (int d = 0; Log.Verbose && d < merged.Count; d++)
                {
                    IncomingSms dd = merged[d];
                    Log.Info("导入明细[" + d + "]: peer=" + (string.IsNullOrEmpty(dd.From) ? dd.To : dd.From)
                        + " id=" + dd.ModuleId + " tk=" + dd.TimeKnown + " t=" + dd.Time.ToString("MM-dd HH:mm:ss")
                        + " len=" + (dd.Body == null ? 0 : dd.Body.Length) + " ref=" + dd.PartRef + "/" + dd.PartTotal
                        + " body=" + (dd.Body == null ? "" : dd.Body.Substring(0, Math.Min(18, dd.Body.Length))));
                }
                // The modem renumbers its records and shifts timestamps between boots, so
                // neither can identify a message. Identity = (peer, direction, body) plus
                // the occurrence index of that body inside this import batch.
                System.Collections.Generic.Dictionary<string, int> existing =
                    new System.Collections.Generic.Dictionary<string, int>();
                foreach (Thread th in Store.Current.Threads)
                {
                    string tn = CleanNumber(th.Number);
                    foreach (SmsMessage sm in th.Messages)
                    {
                        string ck = ContentKey(tn, sm.IsOut, sm.Body);
                        int n; existing.TryGetValue(ck, out n); existing[ck] = n + 1;
                    }
                }
                System.Collections.Generic.Dictionary<string, int> batch =
                    new System.Collections.Generic.Dictionary<string, int>();
                for (int i = 0; i < merged.Count; i++)
                {
                    IncomingSms item = merged[i];
                    string peer = CleanNumber(string.IsNullOrEmpty(item.From) ? item.To : item.From);
                    if (!IsUsableNumber(peer) || string.IsNullOrEmpty(item.Body)) continue;
                    bool outgoing = string.IsNullOrEmpty(item.From);

                    string ck = ContentKey(peer, outgoing, item.Body);
                    int occ; batch.TryGetValue(ck, out occ); occ++; batch[ck] = occ;
                    string key = ck + "|" + occ;
                    if (known.Contains(key)) { skipped++; continue; }
                    int have; existing.TryGetValue(ck, out have);
                    if (occ <= have) { known.Add(key); keysChanged = true; skipped++; continue; }

                    Thread th = Store.Current.GetOrCreateThread(peer);
                    if (outgoing) Store.Current.AddOutgoingHistory(th, item.Body, item.Time, 1);
                    else Store.Current.AddIncomingHistory(th, item.Body, item.Time, 1);
                    known.Add(key); keysChanged = true; added++;
                }
                if (keysChanged)
                {
                    st.ImportedIds.Clear();
                    st.ImportedIds.AddRange(known);
                    if (st.ImportedIds.Count > ImportIdLimit)
                        st.ImportedIds.RemoveRange(0, st.ImportedIds.Count - ImportIdLimit);
                    Store.Current.SaveNow();
                }

                Log.Info("导入历史: 写入 " + added + " 条，跳过 " + skipped + " 条");
                if (added > 0)
                {
                    UpdateBadges();
                    Log.Info("已导入模组历史短信 " + added + " 条");
                }
            }));
        }

        private const int ImportIdLimit = 1200;

        /// <summary>Identity of a message body, independent of modem ids and timestamps.</summary>
        private static string ContentKey(string peer, bool outgoing, string body)
        {
            return peer + "|" + (outgoing ? "o" : "i") + "|" + StableHash(body ?? "").ToString("X8");
        }
        /// <summary>FNV-1a, stable across processes (string.GetHashCode is not).</summary>
        private static uint StableHash(string text)
        {
            uint hash = 2166136261;
            if (text != null)
                for (int i = 0; i < text.Length; i++)
                {
                    hash ^= text[i];
                    hash *= 16777619;
                }
            return hash;
        }

        /// <summary>
        /// Modems hand long SMS back as separate records. When the segments carry no reference
        /// number we stitch them by peer + short gap + non-terminated ending.
        /// </summary>
        private static System.Collections.Generic.List<IncomingSms> MergeSegments(
            System.Collections.Generic.List<IncomingSms> raw)
        {
            System.Collections.Generic.List<IncomingSms> ordered =
                new System.Collections.Generic.List<IncomingSms>(raw);
            ordered.Sort(delegate(IncomingSms a, IncomingSms b) { return a.Time.CompareTo(b.Time); });

            System.Collections.Generic.List<IncomingSms> result =
                new System.Collections.Generic.List<IncomingSms>();
            System.Collections.Generic.Dictionary<string, IncomingSms> refHead =
                new System.Collections.Generic.Dictionary<string, IncomingSms>();

            IncomingSms open = null;
            System.Text.StringBuilder buf = null;

            Action flush = delegate
            {
                if (open == null) return;
                if (buf != null && buf.Length > 0) open.Body = buf.ToString();
                result.Add(open);
                open = null; buf = null;
            };

            for (int i = 0; i < ordered.Count; i++)
            {
                IncomingSms item = ordered[i];
                if (item == null || string.IsNullOrEmpty(item.Body)) continue;
                string peer = CleanNumber(string.IsNullOrEmpty(item.From) ? item.To : item.From);
                if (!IsUsableNumber(peer)) continue;

                // Segments that expose a reference id: group them.
                if (item.PartTotal > 1 && item.PartRef >= 0)
                {
                    string key = peer + "|" + item.PartRef.ToString() + "|" + (string.IsNullOrEmpty(item.From) ? "o" : "i");
                    IncomingSms h;
                    if (!refHead.TryGetValue(key, out h))
                    {
                        h = item;
                        h.Body = "";
                        refHead[key] = h;
                        result.Add(h);
                    }
                    h.Body = (h.Body ?? "") + item.Body;
                    continue;
                }

                bool sameOpen = open != null
                    && open.TimeKnown && item.TimeKnown
                    && (DateTime.Now - item.Time).TotalMinutes > 10
                    && (DateTime.Now - open.Time).TotalMinutes > 10
                    && CleanNumber(string.IsNullOrEmpty(open.From) ? open.To : open.From) == peer
                    && string.IsNullOrEmpty(open.From) == string.IsNullOrEmpty(item.From)
                    && (item.Time - open.Time).TotalSeconds <= 10
                    && buf != null && buf.Length >= 60
                    && !EndsSentence(buf.ToString());

                if (sameOpen)
                {
                    buf.Append(item.Body);
                    continue;
                }

                flush();
                open = item;
                buf = new System.Text.StringBuilder(item.Body ?? "");
            }

            flush();
            return result;
        }

        private static bool EndsSentence(string text)
        {
            if (string.IsNullOrEmpty(text)) return true;
            char c = text[text.Length - 1];
            return "。！？!?.;；…）)】”\"'".IndexOf(c) >= 0;
        }
        private const int SmsImportLimit = 200;

        /// <summary>Short codes like 10086 are fine; all-zero placeholders and stray digits are not.</summary>
        internal static bool IsUsableNumber(string number)
        {
            if (string.IsNullOrEmpty(number)) return false;
            string digits = number.TrimStart('+');
            if (digits.Length < 5) return false;
            string trimmed = digits.Trim('0');
            if (trimmed.Length == 0) return false;
            return true;
        }
        /// <summary>True when the local clock sits inside the quiet window (wraps midnight).</summary>
        public bool InQuietHours()
        {
            AppSettings s = Store.Current.Settings;
            if (!s.QuietHours) return false;
            int hour = DateTime.Now.Hour;
            int from = s.QuietFrom;
            int to = s.QuietTo;
            if (from == to) return false;
            return from < to ? (hour >= from && hour < to) : (hour >= from || hour < to);
        }

        [System.Runtime.InteropServices.DllImport("user32.dll")]
        private static extern bool FlashWindowEx(ref FLASHWINFO info);

        [System.Runtime.InteropServices.StructLayout(System.Runtime.InteropServices.LayoutKind.Sequential)]
        private struct FLASHWINFO
        {
            public int cbSize;
            public IntPtr hwnd;
            public int dwFlags;
            public int uCount;
            public int dwTimeout;
        }

        /// <summary>Blinks the taskbar button until the window gets focus.</summary>
        public void FlashTaskbar()
        {
            try
            {
                if (Win.IsActive) return;
                FLASHWINFO info = new FLASHWINFO();
                info.cbSize = System.Runtime.InteropServices.Marshal.SizeOf(typeof(FLASHWINFO));
                info.hwnd = new System.Windows.Interop.WindowInteropHelper(Win).Handle;
                info.dwFlags = 0x2 | 0xC;   // FLASHW_TRAY | FLASHW_TIMERNOFG
                info.uCount = 6;
                info.dwTimeout = 0;
                FlashWindowEx(ref info);
            }
            catch (Exception ex)
            {
                Log.Warn("任务栏闪烁失败: " + ex.Message);
            }
        }

        public void NotifyIncoming(Thread t, SmsMessage m)
        {
            UpdateBadges();
            if (!Store.Current.Settings.NotifyNewMessage) return;
            if (t.Muted) return;

            string body = Store.Current.Settings.ShowPreviewInToast
                ? (string.IsNullOrEmpty(m.Body) ? Loc.T("Notify.NewMessage") : m.Body)
                : Loc.T("Notify.NewMessage");

            // 托盘图标闪一下（底部/右侧任务栏都适用），直到窗口被激活或全部已读
            if (_tray != null) _tray.Flash();

            // 提示音：免打扰时段不响，其余时候跟通知同步
            if (!InQuietHours()) Sound.PlayConfigured();

            if (InQuietHours())
            {
                // 免打扰：角标照常计数，但不弹系统通知
                Log.Info("免打扰时段，跳过系统通知");
                return;
            }

            Thread owner = t;
            SmsMessage message = m;
            Toasts.Show(t.Number, t.DisplayName, body,
                delegate
                {
                    ShowFromTray();
                    if (owner != null) OpenThread(owner);
                    if (message != null) message.IsRead = true;
                });
        }

        /// <summary>托盘气泡兜底（系统通知不可用时使用）。</summary>
        public void TrayBalloon(string title, string text)
        {
            if (_tray != null) _tray.ShowBalloon(title, text);
        }

        /// <summary>Re-sync the settings page after the tray menu toggled the sound switch.</summary>
        public void RefreshSoundSetting()
        {
            try
            {
                IShellPage page;
                if (_pages != null && _pages.TryGetValue("settings", out page) && page != null) page.RefreshLanguage();
            }
            catch (Exception ex) { Log.Warn("刷新提示音设置失败: " + ex.Message); }
        }
        /// <summary>开始托盘图标闪烁（供测试与外部触发）。</summary>
        public void StartTrayFlash() { if (_tray != null) _tray.Flash(); }

        /// <summary>用户回到窗口或全部已读时，停止托盘图标闪烁。</summary>
        public void StopTrayFlash()
        {
            if (_tray != null) _tray.StopFlash();
        }
    }

    public sealed class PlaceholderPage : IShellPage
    {
        private readonly Grid _root;
        public PlaceholderPage(string text)
        {
            _root = new Grid();
            TextBlock tb = new TextBlock();
            tb.Text = text;
            tb.HorizontalAlignment = HorizontalAlignment.Center;
            tb.VerticalAlignment = VerticalAlignment.Center;
            tb.FontSize = 15;
            Ui.Foreground(tb, "TextTertiaryBrush");
            _root.Children.Add(tb);
        }
        public FrameworkElement View { get { return _root; } }
        public void OnShown() { }
        public void RefreshLanguage() { }
    }
}
