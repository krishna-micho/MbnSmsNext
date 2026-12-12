using System;
using System.Collections.Generic;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using Microsoft.Win32;

namespace MbnSmsNext
{
    public sealed class SettingsPage : IShellPage
    {
        private readonly Shell _shell;
        private readonly UserControl _root;
        private readonly AppSettings _s;

        private readonly Button _sysBtn, _lightBtn, _darkBtn;
        private readonly WrapPanel _accentPanel;
        private readonly ComboBox _langBox;
        private readonly ToggleButton _confirm, _enter, _notify, _demo, _quiet, _startup, _verbose, _sound, _import;
        private readonly ComboBox _soundBox;
        private readonly Button _soundTest;
        private readonly Button _closeTray, _closeExit;
        private readonly ComboBox _quietFrom, _quietTo;
        private readonly TextBox _blockBox;
        private readonly Button _blockAdd;
        private readonly StackPanel _blockList;
        private readonly TextBlock _blockEmpty;
        private readonly TextBlock _title, _subtitle;


        private bool _loading;

        public SettingsPage(Shell shell)
        {
            _shell = shell;
            _s = Store.Current.Settings;
            _root = Ui.Load<UserControl>("ui/Settings.xaml");

            _title = Ui.Name<TextBlock>(_root, "Title");
            _subtitle = Ui.Name<TextBlock>(_root, "Subtitle");
            _sysBtn = Ui.Name<Button>(_root, "ThemeSysBtn");
            _lightBtn = Ui.Name<Button>(_root, "ThemeLightBtn");
            _darkBtn = Ui.Name<Button>(_root, "ThemeDarkBtn");
            _accentPanel = Ui.Name<WrapPanel>(_root, "AccentPanel");
            _langBox = Ui.Name<ComboBox>(_root, "LangBox");
            _confirm = Ui.Name<ToggleButton>(_root, "ConfirmToggle");
            _enter = Ui.Name<ToggleButton>(_root, "EnterToggle");
            _notify = Ui.Name<ToggleButton>(_root, "NotifyToggle");
            _closeTray = Ui.Name<Button>(_root, "CloseTrayBtn");
            _closeExit = Ui.Name<Button>(_root, "CloseExitBtn");

            _startup = Ui.Name<ToggleButton>(_root, "StartupToggle");
            _demo = Ui.Name<ToggleButton>(_root, "DemoToggle");
            _quiet = Ui.Name<ToggleButton>(_root, "QuietToggle");
            _verbose = Ui.Name<ToggleButton>(_root, "VerboseToggle");
        _import = Ui.Name<ToggleButton>(_root, "ImportHistoryToggle");
            _quietFrom = Ui.Name<ComboBox>(_root, "QuietFromBox");
            _quietTo = Ui.Name<ComboBox>(_root, "QuietToBox");
            _blockBox = Ui.Name<TextBox>(_root, "BlockBox");
            _blockAdd = Ui.Name<Button>(_root, "BlockAddBtn");
            _blockList = Ui.Name<StackPanel>(_root, "BlockList");
            _blockEmpty = Ui.Name<TextBlock>(_root, "BlockEmpty");
            _sound = Ui.Name<ToggleButton>(_root, "SoundToggle");
            _soundBox = Ui.Name<ComboBox>(_root, "SoundBox");
            _soundTest = Ui.Name<Button>(_root, "SoundTestBtn");
            BuildQuietHours();
            BuildSounds();

            _sysBtn.Click += delegate { SetTheme("System"); };
            _lightBtn.Click += delegate { SetTheme("Light"); };
            _darkBtn.Click += delegate { SetTheme("Dark"); };

            _confirm.Click += delegate { bool v = _confirm.IsChecked == true; if (_loading) return; _s.ConfirmSend = v; Save(); };
            _enter.Click += delegate { bool v = _enter.IsChecked == true; if (_loading) return; _s.SendWithEnter = v; Save(); };
            _notify.Click += delegate { bool v = _notify.IsChecked == true; if (_loading) return; _s.NotifyNewMessage = v; Save(); };
            _closeTray.Click += delegate { if (_loading) return; SetCloseAction("tray"); };
            _closeExit.Click += delegate { if (_loading) return; SetCloseAction("exit"); };

            _startup.Click += delegate
            {
                if (_loading) return;
                bool wanted = _startup.IsChecked == true;
                bool actual = AutoStart.Set(wanted);
                _s.AutoStart = actual;
                Save();
                if (actual != wanted)
                {
                    _shell.Toast(Loc.T("Settings.Title"), Loc.T("Settings.StartupFailed"), DialogKind.Warning);
                }
                else _shell.Toast(Loc.T("Settings.Title"), Loc.T(actual ? "Settings.StartupOn" : "Settings.StartupOff"), DialogKind.Success);
            };
            _demo.Click += delegate { bool v = _demo.IsChecked == true; if (_loading) return; _s.DemoMode = v; Save(); Transport.Current.Refresh(); _shell.UpdateDeviceCard(Transport.Current.Device); };
            _quiet.Click += delegate { if (_loading) return; _s.QuietHours = _quiet.IsChecked == true; Save(); };
            _sound.Click += delegate
            {
                if (_loading) return;
                _s.NotifySound = _sound.IsChecked == true;
                Save();
                if (_s.NotifySound) Sound.Play(Sound.Resolve(_s));
            };
            _soundBox.SelectionChanged += delegate { if (!_loading) OnSoundChanged(); };
            _soundTest.Click += delegate { if (!_loading) Sound.Play(Sound.Resolve(_s)); };
            _verbose.Click += delegate
            {
                if (_loading) return;
                _s.LogVerbose = _verbose.IsChecked == true;
                Log.Verbose = _s.LogVerbose;
                Save();
            };

            _blockAdd.Click += delegate { AddBlocked(); };
            _blockBox.KeyDown += delegate(object s2, System.Windows.Input.KeyEventArgs k)
            {
                if (k.Key == System.Windows.Input.Key.Enter) { AddBlocked(); k.Handled = true; }
            };

            _import.Click += delegate
            {
                if (_loading) return;
                _s.ImportHistory = _import.IsChecked == true;
                Save();
            };
            _quietFrom.SelectionChanged += delegate
            {
                if (_loading || _quietFrom.SelectedIndex < 0) return;
                _s.QuietFrom = _quietFrom.SelectedIndex; Save();
            };
            _quietTo.SelectionChanged += delegate
            {
                if (_loading || _quietTo.SelectedIndex < 0) return;
                _s.QuietTo = _quietTo.SelectedIndex; Save();
            };

            Ui.Name<Button>(_root, "PreviewBtn").Click += delegate
            {
                _shell.Toast(Loc.T("Settings.ToastPreviewTitle"), Loc.T("Settings.ToastPreviewBody"), DialogKind.Info);
            };

            Ui.Name<Button>(_root, "ExportContactsBtn").Click += delegate { ExportContacts(); };
        Ui.Name<Button>(_root, "PurgeDemoBtn").Click += delegate { PurgeDemo(); };
            Ui.Name<Button>(_root, "ExportMessagesBtn").Click += delegate { ExportMessages(); };
            Ui.Name<Button>(_root, "OpenFolderBtn").Click += delegate { AppEnv.OpenInExplorer(AppEnv.DataDir); };
            Ui.Name<Button>(_root, "ResetBtn").Click += delegate { ResetAll(); };

            BuildAccents();
            BuildLanguages();

            ApplyTexts();
            LoadValues();
        }

        private void BuildQuietHours()
        {
            List<string> hours = new List<string>();
            for (int h = 0; h < 24; h++) hours.Add(h.ToString("00") + ":00");
            _quietFrom.ItemsSource = hours;
            _quietTo.ItemsSource = hours;
        }

        public FrameworkElement View { get { return _root; } }
        public void OnShown() { LoadValues(); }
        public void RefreshLanguage() { ApplyTexts(); LoadValues(); }

        // -------------------------------------------------------------- texts
        /// <summary>关闭行为：直接写入设置并立即生效（下次关闭窗口照此执行）。</summary>
        // --------------------------------------------------------- blacklist
        private void AddBlocked()
        {
            string raw = (_blockBox.Text ?? "").Trim();
            if (raw.Length == 0) return;
            string norm = Store.NormalizeNumber(raw);
            if (norm.Length < 5)
            {
                _shell.Toast(Loc.T("Settings.Blacklist"), Loc.T("Settings.BlacklistBad"), DialogKind.Warning);
                return;
            }
            if (Store.Current.BlockNumber(norm))
            {
                _shell.Toast(Loc.T("Settings.Blacklist"), Loc.F("Settings.BlacklistAdded", norm), DialogKind.Success);
            }
            else
            {
                _shell.Toast(Loc.T("Settings.Blacklist"), Loc.F("Settings.BlacklistExists", norm), DialogKind.Info);
            }
            _blockBox.Text = "";
            RefreshBlacklist();
            if (_shell.Messages != null) _shell.Messages.UpdateBlockedMarks();
        }

        internal void RefreshBlacklist()
        {
            if (_blockList == null) return;
            _blockList.Children.Clear();
            List<string> list = _s.Blacklist;
            for (int i = 0; i < list.Count; i++)
            {
                string number = list[i];
                Grid row = new Grid();
                row.Margin = new Thickness(0, 0, 0, 6);
                row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

                StackPanel left = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
                TextBlock glyph = new TextBlock();
                glyph.Text = "\uE72E";
                glyph.FontFamily = (System.Windows.Media.FontFamily)Application.Current.Resources["IconFont"];
                glyph.FontSize = 12;
                glyph.Margin = new Thickness(0, 1, 8, 0);
                glyph.VerticalAlignment = VerticalAlignment.Center;
                Ui.Foreground(glyph, "DangerBrush");
                TextBlock label = new TextBlock();
                label.Text = Fmt.ShortNumber(number);
                label.FontSize = 13;
                label.VerticalAlignment = VerticalAlignment.Center;
                Ui.Foreground(label, "TextPrimaryBrush");
                left.Children.Add(glyph);
                left.Children.Add(label);
                Grid.SetColumn(left, 0);
                row.Children.Add(left);

                Button remove = new Button();
                remove.Style = (Style)Application.Current.Resources["IconButton"];
                remove.ToolTip = Loc.T("Settings.BlacklistRemove");
                remove.Tag = number;
                TextBlock rg = new TextBlock();
                rg.Text = "\uE74D";
                rg.FontFamily = (System.Windows.Media.FontFamily)Application.Current.Resources["IconFont"];
                rg.FontSize = 12;
                Ui.Foreground(rg, "TextSecondaryBrush");
                remove.Content = rg;
                remove.Click += delegate(object sender, RoutedEventArgs e)
                {
                    Button b = sender as Button;
                    if (b == null) return;
                    string n = b.Tag as string;
                    if (Store.Current.UnblockNumber(n))
                        _shell.Toast(Loc.T("Settings.Blacklist"), Loc.F("Settings.BlacklistRemoved", Store.NormalizeNumber(n)), DialogKind.Info);
                    RefreshBlacklist();
                    if (_shell.Messages != null) _shell.Messages.UpdateBlockedMarks();
                };
                Grid.SetColumn(remove, 1);
                row.Children.Add(remove);

                _blockList.Children.Add(row);
            }

            _blockEmpty.Text = list.Count == 0 ? Loc.T("Settings.BlacklistEmpty") : "";
            _blockEmpty.Visibility = list.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
        }

        private void SetCloseAction(string action)
        {
            _s.CloseAction = action;
            _s.CloseToTray = action == "tray";
            _s.CloseRemember = true;      // 设置页选了就是明确意愿，不再弹询问
            Save();
            UpdateCloseHint();
            Log.Info("关闭行为设为: " + action);
        }

        /// <summary>刷新「关闭窗口时行为」这一行的标题、说明与选中态。</summary>
        private void UpdateCloseHint()
        {
            try
            {
                SetText("RowClose", "Settings.CloseBehavior");
                SetText("RowCloseHint", "Settings.CloseBehaviorHint");
                _closeTray.Content = Loc.T("Settings.CloseTray");
                _closeExit.Content = Loc.T("Settings.CloseExit");

                bool exit = Store.Current.Settings.CloseAction == "exit";
                Style selected = (Style)Application.Current.Resources["PrimaryButton"];
                Style normal = (Style)Application.Current.Resources["SecondaryButton"];
                if (exit)
                {
                    _closeExit.Style = selected;
                    _closeExit.Foreground = Brushes.White;
                    _closeTray.Style = normal;
                    _closeTray.ClearValue(Control.ForegroundProperty);
                }
                else
                {
                    _closeTray.Style = selected;
                    _closeTray.Foreground = Brushes.White;
                    _closeExit.Style = normal;
                    _closeExit.ClearValue(Control.ForegroundProperty);
                }
            }
            catch (Exception ex) { Log.Warn("刷新关闭行为失败: " + ex.Message); }
        }
        private void ApplyTexts()
        {
            _title.Text = Loc.T("Settings.Title");
            _subtitle.Text = Loc.T("Settings.Subtitle");

            SetText("SecAppearance", "Settings.Appearance");
            SetText("RowTheme", "Settings.Theme");
            SetText("RowThemeHint", "Settings.ThemeHint");
            SetText("RowAccent", "Settings.Accent");
            SetText("RowAccentHint", "Settings.AccentHint");
            SetText("RowLang", "Settings.Language");
            SetText("RowLangHint", "Settings.LanguageHint");

            SetText("SecMessaging", "Settings.Messaging");
            SetText("RowConfirm", "Settings.ConfirmSend");
            SetText("RowConfirmHint", "Settings.ConfirmSendHint");
            SetText("RowEnter", "Settings.SendWithEnter");
            SetText("RowEnterHint", "Settings.SendWithEnterHint");
            SetText("RowNotify", "Settings.Notifications");
            SetText("RowNotifyHint", "Settings.NotificationsHint");
            SetText("RowPreview", "Settings.ToastPreview");
            SetText("RowPreviewHint", "Settings.ToastPreviewHint");
            SetText("RowSound", "Settings.Sound");
            SetText("RowSoundHint", "Settings.SoundHint");
            _soundTest.Content = Loc.T("Settings.SoundTest");
            int keep = _soundBox.SelectedIndex;
            BuildSounds();
            _soundBox.SelectedIndex = keep;

            SetText("SecTray", "Settings.Tray");
            SetText("RowMin", "Settings.MinimizeToTray");
            SetText("RowMinHint", "Settings.MinimizeToTrayHint");

            UpdateCloseHint();
            SetText("RowImportHistory", "Settings.ImportHistory");
            SetText("RowImportHistoryHint", "Settings.ImportHistoryHint");
            SetText("RowVerbose", "Settings.LogTitle");
            SetText("RowVerboseHint", "Settings.LogHint");
            SetText("RowDemo", "Settings.DemoMode");
            SetText("RowDemoHint", "Settings.DemoHint");

            SetText("SecBlocklist", "Settings.Blacklist");
            SetText("RowBlocklistHint", "Settings.BlacklistHint");
            _blockAdd.Content = Loc.T("Settings.BlacklistAdd");
            _blockBox.Tag = Loc.T("Settings.BlacklistPlaceholder");

            SetText("SecData", "Settings.Data");
            SetText("DataPathLabel", "Settings.DataPath");
            SetText("SecAbout", "Settings.About");
            SetText("AboutText", "Settings.AboutText");
            SetText("AboutRepo", "Settings.AboutRepo");
            SetText("AboutCredit", "Settings.AboutCredit");
            SetText("VersionText", "Settings.AboutLicense");
            SetText("VersionText", "Settings.Version");

            Ui.Name<Button>(_root, "PreviewBtn").Content = Loc.T("Settings.ToastPreview");
            Ui.Name<Button>(_root, "ExportContactsBtn").Content = Loc.T("Settings.ExportContacts");
            SetText("RowPurgeDemo", "Settings.PurgeDemo");
            SetText("RowPurgeDemoHint", "Settings.PurgeDemoHint");
            Button purgeBtn = Ui.Name<Button>(_root, "PurgeDemoBtn");
            if (purgeBtn != null)
            {
                purgeBtn.Content = Loc.T("Settings.PurgeDemoButton");
                purgeBtn.IsEnabled = Store.Current.HasDemoData;
            }
            Ui.Name<Button>(_root, "ExportMessagesBtn").Content = Loc.T("Settings.ExportMessages");
            Ui.Name<Button>(_root, "OpenFolderBtn").Content = Loc.T("Settings.OpenDataFolder");
            Ui.Name<Button>(_root, "ResetBtn").Content = Loc.T("Settings.Reset");

            _sysBtn.Content = Loc.T("Theme.System");
            _lightBtn.Content = Loc.T("Theme.Light");
            _darkBtn.Content = Loc.T("Theme.Dark");

            Ui.Name<TextBlock>(_root, "DataPathText").Text = AppEnv.DataFile;
            Ui.Name<TextBlock>(_root, "VersionText").Text = Loc.F("Settings.Version", AppEnv.Version);
            Ui.Name<TextBlock>(_root, "AboutName").Text = "MbnSms Next";
            _langBox.ItemsSource = null;
            List<LangItem> items = new List<LangItem>();
            foreach (string code in Loc.Supported) items.Add(new LangItem(code, Loc.Current.DisplayNameOf(code)));
            _langBox.ItemsSource = items;
            _langBox.DisplayMemberPath = "Label";
            _langBox.SelectedIndex = Math.Max(0, Array.IndexOf(Loc.Supported, Loc.Current.Language));
            _langBox.SelectionChanged -= OnLangChanged;
            _langBox.SelectionChanged += OnLangChanged;
        }

        private sealed class SoundItem
        {
            public string Id { get; set; }
            public string Label { get; set; }
            public SoundItem(string id, string label) { Id = id; Label = label; }
            public override string ToString() { return Label; }
        }

        private void BuildSounds()
        {
            List<SoundItem> items = new List<SoundItem>();
            foreach (KeyValuePair<string, string> kv in Sound.Available())
                items.Add(new SoundItem(kv.Key, Path.GetFileNameWithoutExtension(kv.Value)));
            items.Add(new SoundItem(Sound.Custom, Loc.T("Settings.SoundCustom")));
            _soundBox.ItemsSource = items;
            _soundBox.DisplayMemberPath = "Label";
        }

        private void SelectSoundItem()
        {
            List<SoundItem> items = _soundBox.ItemsSource as List<SoundItem>;
            if (items == null) return;
            string id = string.IsNullOrEmpty(_s.SoundName) ? "default" : _s.SoundName;
            int idx = items.FindIndex(delegate (SoundItem it) { return string.Equals(it.Id, id, StringComparison.OrdinalIgnoreCase); });
            if (idx < 0) idx = 0;
            _soundBox.SelectedIndex = idx;
        }

        /// <summary>Picking "custom" asks for a .wav; cancelling falls back to the previous choice.</summary>
        private void OnSoundChanged()
        {
            SoundItem item = _soundBox.SelectedItem as SoundItem;
            if (item == null) return;
            if (!string.Equals(item.Id, Sound.Custom, StringComparison.OrdinalIgnoreCase))
            {
                _s.SoundName = item.Id;
                Save();
                Sound.Play(Sound.Resolve(_s));
                return;
            }

            OpenFileDialog dlg = new OpenFileDialog();
            dlg.Title = Loc.T("Settings.SoundPickTitle");
            dlg.Filter = "WAV (*.wav)|*.wav";
            dlg.CheckFileExists = true;
            bool? ok = dlg.ShowDialog(_shell.OwnerWindow);
            if (ok != true || string.IsNullOrEmpty(dlg.FileName))
            {
                _loading = true;
                try { SelectSoundItem(); } finally { _loading = false; }
                return;
            }
            if (!Sound.IsPlayable(dlg.FileName))
            {
                _shell.Toast(Loc.T("Settings.Title"), Loc.T("Settings.SoundBadFile"), DialogKind.Warning);
                _loading = true;
                try { SelectSoundItem(); } finally { _loading = false; }
                return;
            }
            _s.SoundName = Sound.Custom;
            _s.SoundPath = dlg.FileName;
            Save();
            Sound.Play(dlg.FileName);
        }
        private void SetText(string name, string key)
        {
            TextBlock tb = _root.FindName(name) as TextBlock;
            if (tb != null) tb.Text = Loc.T(key);
        }

        private sealed class LangItem
        {
            public string Code { get; set; }
            public string Label { get; set; }
            public LangItem(string code, string label) { Code = code; Label = label; }
            public override string ToString() { return Label; }
        }

        private void OnLangChanged(object sender, SelectionChangedEventArgs e)
        {
            if (_loading) return;
            LangItem li = _langBox.SelectedItem as LangItem;
            if (li == null) return;
            if (li.Code == Loc.Current.Language) return;
            _s.Language = li.Code;
            Store.Current.SaveNow();
            Loc.Current.SetLanguage(li.Code);
        }

        private void LoadValues()
        {
            _loading = true;
            try
            {
                _confirm.IsChecked = _s.ConfirmSend;
                _enter.IsChecked = _s.SendWithEnter;
                _notify.IsChecked = _s.NotifyNewMessage;


                UpdateCloseHint();
                _startup.IsChecked = AutoStart.IsEnabled();
                _demo.IsChecked = _s.DemoMode;
                _quiet.IsChecked = _s.QuietHours;
                _sound.IsChecked = _s.NotifySound;
                SelectSoundItem();
                _import.IsChecked = _s.ImportHistory;
            _verbose.IsChecked = _s.LogVerbose;
                _quietFrom.SelectedIndex = Math.Max(0, Math.Min(23, _s.QuietFrom));
                _quietTo.SelectedIndex = Math.Max(0, Math.Min(23, _s.QuietTo));
                StyleThemeButtons();
                MarkAccent();
                _langBox.SelectedIndex = Math.Max(0, Array.IndexOf(Loc.Supported, Loc.Current.Language));
            }
            finally
            {

            _loading = false;
            RefreshBlacklist();
            }
        }

        // ------------------------------------------------------------- theme
        private void SetTheme(string mode)
        {
            _s.Theme = mode;
            Theme.Apply(_s);
            Store.Current.SaveNow();
            StyleThemeButtons();
            _shell.OnThemeOrLanguageChanged();
            _shell.Toast(Loc.T("Theme.Title"), Loc.T("Theme." + mode), DialogKind.Info);
        }

        private void StyleThemeButtons()
        {
            ApplySegment(_sysBtn, _s.Theme == "System");
            ApplySegment(_lightBtn, _s.Theme == "Light");
            ApplySegment(_darkBtn, _s.Theme == "Dark");
        }

        private void ApplySegment(Button b, bool selected)
        {
            b.Style = (Style)_root.FindResource(selected ? "PrimaryButton" : "SecondaryButton");
        }

        private void BuildAccents()
        {
            _accentPanel.Children.Clear();
            foreach (AccentPreset p in Theme.Presets)
            {
                Button b = new Button();
                b.Width = 26;
                b.Height = 26;
                b.Margin = new Thickness(6, 0, 0, 0);
                b.Cursor = System.Windows.Input.Cursors.Hand;
                b.Tag = p.Id;
                b.ToolTip = Loc.T(p.NameKey);
                b.Style = (Style)_root.FindResource("IconButton");
                Border outer = new Border();
                outer.Width = 18;
                outer.Height = 18;
                outer.CornerRadius = new CornerRadius(9);
                outer.BorderThickness = new Thickness(2);
                outer.BorderBrush = Brushes.Transparent;
                outer.Background = new SolidColorBrush(Theme.Parse(Theme.IsDark ? p.Light : p.Dark));
                b.Content = outer;
                string id = p.Id;
                b.Click += delegate { SetAccent(id); };
                _accentPanel.Children.Add(b);
            }
        }

        private void SetAccent(string id)
        {
            _s.Accent = id;
            Theme.Apply(_s);
            Store.Current.SaveNow();
            MarkAccent();
            _shell.OnThemeOrLanguageChanged();
        }

        private void MarkAccent()
        {
            foreach (UIElement el in _accentPanel.Children)
            {
                Button b = el as Button;
                if (b == null) continue;
                Border outer = b.Content as Border;
                if (outer == null) continue;
                bool on = (string)b.Tag == _s.Accent;
                outer.BorderBrush = on ? Ui.Res("TextPrimaryBrush") : Brushes.Transparent;
            }
        }

        // -------------------------------------------------------------- misc
        private void Save()
        {
            Store.Current.SaveNow();
            _shell.Toast(Loc.T("Settings.Title"), Loc.T("Settings.Saved"), DialogKind.Success);
        }

        private void BuildLanguages()
        {
        }

        private void PurgeDemo()
        {
            int th, cs, tp;
            Store.Current.PurgeDemoData(out th, out cs, out tp);
            if (th + cs + tp == 0)
            {
                _shell.Toast(Loc.T("Settings.Title"), Loc.T("Settings.PurgeDemoNone"), DialogKind.Success);
            }
            else
            {
                _shell.Toast(Loc.T("Settings.Title"),
                    Loc.F("Settings.PurgeDemoDone", cs.ToString(), th.ToString(), tp.ToString()), DialogKind.Success);
                _shell.UpdateBadges();
            }
            ApplyTexts();
        }
        private void ExportContacts()
        {
            SaveFileDialog dlg = new SaveFileDialog();
            dlg.Filter = "CSV (*.csv)|*.csv";
            dlg.FileName = "contacts.csv";
            if (dlg.ShowDialog(_shell.Win) != true) return;
            try { Store.Current.ExportContactsCsv(dlg.FileName); _shell.Toast(Loc.T("Contacts.Export"), Loc.F("Settings.Exported", dlg.FileName), DialogKind.Success); }
            catch (Exception ex) { _shell.Toast(Loc.T("Err.Title"), ex.Message, DialogKind.Error); }
        }

        private void ExportMessages()
        {
            SaveFileDialog dlg = new SaveFileDialog();
            dlg.Filter = "CSV (*.csv)|*.csv";
            dlg.FileName = "messages.csv";
            if (dlg.ShowDialog(_shell.Win) != true) return;
            try { Store.Current.ExportMessagesCsv(dlg.FileName); _shell.Toast(Loc.T("Msg.Title"), Loc.F("Settings.Exported", dlg.FileName), DialogKind.Success); }
            catch (Exception ex) { _shell.Toast(Loc.T("Err.Title"), ex.Message, DialogKind.Error); }
        }

        private void ResetAll()
        {
            if (!Dialogs.Confirm(_shell.Win, Loc.T("Settings.ResetTitle"), Loc.T("Settings.ResetBody"),
                Loc.T("Settings.Reset"), true)) return;
            Store.Current.Settings = new AppSettings();
            Theme.Apply(Store.Current.Settings);
            Store.Current.SaveNow();
            LoadValues();
            _shell.OnThemeOrLanguageChanged();
            _shell.Toast(Loc.T("Settings.Title"), Loc.T("Settings.Defaults"), DialogKind.Info);
        }
    }
}
