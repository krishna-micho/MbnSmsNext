using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;

namespace MbnSmsNext
{
    public sealed class MessagesPage : IShellPage
    {
        private readonly Shell _shell;
        private readonly UserControl _root;
        private readonly ListBox _threadList;
        private readonly ListBox _messages;
        private readonly TextBox _search;
        private readonly TextBox _composer;
        private readonly TextBlock _placeholder;
        private readonly TextBlock _counter;
        private readonly Button _sendBtn;
        private readonly Grid _threadPane;
        private readonly StackPanel _emptyState;
        private readonly TextBlock _headerName;
        private readonly TextBlock _headerNumber;
        private readonly Border _headerAvatar;
        private readonly TextBlock _headerInitial;
        private readonly Button _pinBtn;
        private readonly TextBlock _pinGlyph;
        private readonly Button _blockBtn;
        private readonly TextBlock _blockGlyph;
        private readonly Button _muteBtn;
        private readonly TextBlock _muteGlyph;
        private readonly Button _markAllBtn;
        private readonly Button _templateBtn;
        private readonly Button _emptyComposeBtn;

        private readonly ListCollectionView _view;
        private Thread _current;
        private Popup _tplPopup;
        private readonly Grid _searchPanel;
        private readonly ListBox _searchList;
        private readonly TextBlock _searchTitle;
        private readonly TextBlock _searchCount;

        private readonly Button _selectBtn;
        private readonly TextBlock _selectText;
        private readonly Border _batchBar;
        private readonly TextBlock _batchCount;
        private readonly TextBlock _batchAllText;
        private readonly TextBlock _batchCancelText;
        private readonly TextBlock _batchReadText;
        private readonly TextBlock _batchStarText;
        private readonly TextBlock _batchMuteText;
        private readonly TextBlock _batchDeleteText;
        private bool _selecting;
        private bool _suppressOpen;
        private Thread _hovered;
        private const double HoverZone = 50;

        public MessagesPage(Shell shell)
        {
            _shell = shell;
            _root = Ui.Load<UserControl>("ui/Messages.xaml");

            _threadList = (ListBox)_root.FindName("ThreadList");
            _messages = (ListBox)_root.FindName("MessagesList");
            _search = (TextBox)_root.FindName("Search");
            _composer = (TextBox)_root.FindName("Composer");
            _placeholder = (TextBlock)_root.FindName("ComposePlaceholder");
            _counter = (TextBlock)_root.FindName("Counter");
            _sendBtn = (Button)_root.FindName("SendBtn");
            _threadPane = (Grid)_root.FindName("ThreadPane");
            _emptyState = (StackPanel)_root.FindName("EmptyState");
            _headerName = (TextBlock)_root.FindName("HeaderName");
            _headerNumber = (TextBlock)_root.FindName("HeaderNumber");
            _headerAvatar = (Border)_root.FindName("HeaderAvatar");
            _headerInitial = (TextBlock)_root.FindName("HeaderInitial");
            _pinBtn = (Button)_root.FindName("PinBtn");
            _pinGlyph = (TextBlock)_root.FindName("PinGlyph");
            _blockBtn = (Button)_root.FindName("BlockBtn");
            _blockGlyph = (TextBlock)_root.FindName("BlockGlyph");
            _muteBtn = (Button)_root.FindName("MuteBtn");
            _muteGlyph = (TextBlock)_root.FindName("MuteGlyph");
            _markAllBtn = (Button)_root.FindName("MarkAllBtn");
            _templateBtn = (Button)_root.FindName("TemplateBtn");
            _emptyComposeBtn = (Button)_root.FindName("EmptyComposeBtn");
            _searchPanel = (Grid)_root.FindName("SearchPanel");
            _searchList = (ListBox)_root.FindName("SearchList");
            _searchTitle = (TextBlock)_root.FindName("SearchTitle");
            _searchCount = (TextBlock)_root.FindName("SearchCount");
            _selectBtn = (Button)_root.FindName("SelectBtn");
            _selectText = (TextBlock)_root.FindName("SelectText");
            _batchBar = (Border)_root.FindName("BatchBar");
            _batchCount = (TextBlock)_root.FindName("BatchCount");
            _batchAllText = (TextBlock)_root.FindName("BatchAllText");
            _batchCancelText = (TextBlock)_root.FindName("BatchCancelText");
            _batchReadText = (TextBlock)_root.FindName("BatchReadText");
            _batchStarText = (TextBlock)_root.FindName("BatchStarText");
            _batchMuteText = (TextBlock)_root.FindName("BatchMuteText");
            _batchDeleteText = (TextBlock)_root.FindName("BatchDeleteText");

            _view = new ListCollectionView(Store.Current.Threads);
            _view.Filter = FilterThread;
            _threadList.ItemsSource = _view;
            _threadList.SelectionChanged += OnThreadSelected;
            _threadList.PreviewMouseMove += OnThreadHover;
            _threadList.MouseLeave += delegate { ClearHover(); };
            _threadList.AddHandler(Button.ClickEvent, new RoutedEventHandler(OnItemButtonClick));
            _threadList.PreviewMouseRightButtonDown += OnThreadRightClick;
            _threadList.PreviewMouseLeftButtonUp += OnThreadLeftClick;

            _search.TextChanged += delegate
            {
                _view.Refresh();
                UpdateSearch();
            };
            _searchList.SelectionChanged += OnSearchHit;
            _messages.PreviewMouseRightButtonUp += OnMessageRightClick;
            _messages.MouseDoubleClick += OnMessageDoubleClick;
            _composer.TextChanged += delegate { UpdateComposer(); };
            _composer.PreviewKeyDown += OnComposerKey;
            _sendBtn.Click += delegate { SendCurrent(); };

            ((Button)_root.FindName("DeleteBtn")).Click += delegate { DeleteCurrent(); };
            _pinBtn.Click += delegate { TogglePin(); };
            _blockBtn.Click += delegate { ToggleBlock(); };
            _muteBtn.Click += delegate { ToggleMute(); };
            _markAllBtn.Click += delegate
            {
                Store.Current.MarkAllRead();
                _view.Refresh();
                _shell.UpdateBadges();
            };
            _templateBtn.Click += delegate { ShowTemplates(); };
            _emptyComposeBtn.Click += delegate { BeginNewMessage(); };

            _selectBtn.Click += delegate { ToggleSelectMode(); };
            ((Button)_root.FindName("BatchCancel")).Click += delegate { ToggleSelectMode(); };
            ((Button)_root.FindName("BatchAllBtn")).Click += delegate { ToggleSelectAll(); };
            ((Button)_root.FindName("BatchReadBtn")).Click += delegate { BatchMarkRead(); };
            ((Button)_root.FindName("BatchStarBtn")).Click += delegate { BatchStar(); };
            ((Button)_root.FindName("BatchMuteBtn")).Click += delegate { BatchMute(); };
            ((Button)_root.FindName("BatchDeleteBtn")).Click += delegate { BatchDelete(); };

            Store.Current.DataChanged += OnDataChanged;
            Store.Current.MessageAdded += OnMessageAdded;
        }

        public FrameworkElement View { get { return _root; } }

        // ---------------------------------------------------------- lifecycle
        public void OnIncoming(Thread t)
        {
            if (t == null) return;
            if (ReferenceEquals(t, _current))
            {
                Store.Current.MarkRead(t);
                ScrollToEnd();
            }
        }

        public void OnShown()
        {
            ApplyTexts();
            _view.Refresh();
            UpdateEmptyState();
            if (_current != null) ShowThread(_current);
        }

        public void RefreshLanguage()
        {
            ApplyTexts();
            if (_current != null) ShowThread(_current);
            _view.Refresh();
        }

        private void ApplyTexts()
        {
            Ui.SetText(_root, "ListTitle", Loc.T("Msg.Title"));
            Ui.SetText(_root, "EmptyTitle", Loc.T("Msg.EmptyTitle"));
            Ui.SetText(_root, "EmptyBody", Loc.T("Msg.EmptyBody"));
            Ui.SetText(_root, "EmptyComposeText", Loc.T("Nav.NewMessage"));
            Ui.SetText(_root, "SendText", Loc.T("Msg.Send"));
            _placeholder.Text = Loc.T("Msg.ComposePlaceholder");
            _search.Tag = Loc.T("Msg.Search");
            _markAllBtn.ToolTip = Loc.T("Msg.MarkAllRead");
            _batchAllText.Text = Loc.T("Msg.SelectAll");
            _batchCancelText.Text = Loc.T("Common.Cancel");
            _batchReadText.Text = Loc.T("Msg.BatchRead");
            _batchStarText.Text = Loc.T("Msg.BatchStar");
            _batchMuteText.Text = Loc.T("Msg.BatchMute");
            _batchDeleteText.Text = Loc.T("Msg.BatchDelete");
            _selectText.Text = Loc.T(_selecting ? "Msg.SelectDone" : "Msg.Select");
            _pinBtn.ToolTip = Loc.T("Msg.Pin");
            _muteBtn.ToolTip = Loc.T("Msg.Mute");
            ((Button)_root.FindName("DeleteBtn")).ToolTip = Loc.T("Msg.Delete");
            _templateBtn.ToolTip = Loc.T("Msg.Templates");
            UpdateComposer();
        }

        /// <summary>Reload the open conversation (used after batch/menu edits).</summary>
        private void RefreshCurrentThread()
        {
            if (_current == null) return;
            ShowThread(_current);
        }

        private void UpdateEmptyState()
        {
            bool hasSel = _current != null;
            _threadPane.Visibility = hasSel ? Visibility.Visible : Visibility.Collapsed;
            _emptyState.Visibility = hasSel ? Visibility.Collapsed : Visibility.Visible;
            bool anyThreads = Store.Current.Threads.Count > 0;
            _emptyState.Visibility = hasSel ? Visibility.Collapsed : Visibility.Visible;
            Ui.SetText(_root, "EmptyTitle", Loc.T(anyThreads ? "Msg.EmptyTitle" : "Msg.NoThreadsTitle"));
            Ui.SetText(_root, "EmptyBody", Loc.T(anyThreads ? "Msg.EmptyBody" : "Msg.NoThreadsBody"));
        }

        // ------------------------------------------------------------ threads
        private bool FilterThread(object o)
        {
            Thread t = o as Thread;
            if (t == null) return false;
            string q = (_search.Text ?? "").Trim().ToLowerInvariant();
            if (q.Length == 0) return true;
            if (t.DisplayName.ToLowerInvariant().Contains(q)) return true;
            if ((t.Number ?? "").Contains(q)) return true;
            if (t.Snippet.ToLowerInvariant().Contains(q)) return true;
            return false;
        }

        private void OnDataChanged(object sender, EventArgs e)
        {
            _view.Refresh();
            if (_current != null && !Store.Current.Threads.Contains(_current))
            {
                _current = null;
                _messages.ItemsSource = null;
                UpdateEmptyState();
            }
            _shell.UpdateBadges();
        }

        private void OnMessageAdded(object sender, ThreadEventArgs e)
        {
            if (_current != null && ReferenceEquals(e.Thread, _current))
            {
                _root.Dispatcher.BeginInvoke(new Action(delegate
                {
                    ScrollToEnd();
                    if (e.Message != null && !e.Message.IsRead) Store.Current.MarkRead(e.Thread);
                }), DispatcherPriority.Background);
            }
        }

        private void OnThreadSelected(object sender, SelectionChangedEventArgs e)
        {
            Thread t = _threadList.SelectedItem as Thread;
            if (t == null) return;
            if (_suppressOpen)
            {
                _suppressOpen = false;
                _threadList.SelectedItem = null;
                return;
            }
            if (_selecting)
            {
                t.Picked = !t.Picked;
                _threadList.SelectedItem = null;
                UpdateBatchCount();
                return;
            }
            ShowThread(t);
        }

        // ------------------------------------------------- list hover actions
        private void OnThreadHover(object sender, MouseEventArgs e)
        {
            if (_selecting) { ClearHover(); return; }
            ListBoxItem item = Hit<ListBoxItem>(e.OriginalSource as DependencyObject);
            Thread t = item == null ? null : item.DataContext as Thread;
            if (t == null) { ClearHover(); return; }
            if (_hovered != null && !ReferenceEquals(_hovered, t))
            {
                _hovered.HoverLeft = false;
                _hovered.HoverRight = false;
            }
            _hovered = t;
            Point p = e.GetPosition(item);
            double w = item.ActualWidth;
            t.HoverLeft = p.X <= HoverZone;
            t.HoverRight = w > 0 && p.X >= w - HoverZone;
        }

#if DEBUG
        // 仅供界面自测：--ui-hover / --ui-select
        public void DebugHoverFirst(bool left)
        {
            List<Thread> all = VisibleThreads();
            Log.Info("ui-demo hover: threads=" + all.Count + " left=" + left);
            if (all.Count == 0) return;
            for (int i = 0; i < all.Count; i++) { all[i].HoverLeft = false; all[i].HoverRight = false; }
            if (left) all[0].HoverLeft = true; else all[0].HoverRight = true;
            Log.Info("ui-demo hover set " + all[0].Number + " L=" + all[0].HoverLeft + " R=" + all[0].HoverRight);
            _root.Dispatcher.BeginInvoke(new Action(delegate
            {
                ListBoxItem item = _threadList.ItemContainerGenerator.ContainerFromIndex(0) as ListBoxItem;
                if (item == null) { Log.Info("ui-demo: 容器为空"); return; }
                ContentPresenter cp = FindDescendant<ContentPresenter>(item);
                Button star = cp == null ? null : cp.ContentTemplate.FindName("HoverStar", cp) as Button;
                Button del = cp == null ? null : cp.ContentTemplate.FindName("HoverDelete", cp) as Button;
                Log.Info("ui-demo: item=" + item.ActualWidth + " star=" + (star == null ? "null" : star.Visibility.ToString())
                    + " del=" + (del == null ? "null" : del.Visibility.ToString()));
            }), DispatcherPriority.Loaded);
        }

        public void DebugSelectMode(int picked)
        {
            if (!_selecting) ToggleSelectMode();
            List<Thread> all = VisibleThreads();
            for (int i = 0; i < all.Count && i < picked; i++) all[i].Picked = true;
            UpdateBatchCount();
        }
#endif

        private void ClearHover()
        {
            if (_hovered == null) return;
            _hovered.HoverLeft = false;
            _hovered.HoverRight = false;
            _hovered = null;
        }

        private void OnItemButtonClick(object sender, RoutedEventArgs e)
        {
            Button btn = e.OriginalSource as Button;
            if (btn == null) return;
            Thread t = btn.DataContext as Thread;
            if (t == null) return;
            e.Handled = true;
            _suppressOpen = true;
            _threadList.SelectedItem = null;
            if (btn.Name == "HoverStar") { StarThread(t); }
            else if (btn.Name == "HoverDelete") { DeleteThread(t); }
            ClearHover();
        }

        private void StarThread(Thread t)
        {
            if (t == null) return;
            t.Pinned = !t.Pinned;
            Store.Current.SortThreads();
            _view.Refresh();
            _shell.Toast(t.DisplayName, Loc.T(t.Pinned ? "Msg.Pin" : "Msg.Unpin"), DialogKind.Info);
        }

        private void DeleteThread(Thread t)
        {
            if (t == null) return;
            if (!Dialogs.Confirm(_shell.Win, Loc.T("Msg.DeleteTitle"),
                    Loc.F("Msg.DeleteBody", t.DisplayName), Loc.T("Common.Delete"), true))
                return;
            if (ReferenceEquals(t, _current))
            {
                _current = null;
                _messages.ItemsSource = null;
                UpdateEmptyState();
            }
            Store.Current.DeleteThread(t);
            _view.Refresh();
            _shell.UpdateBadges();
        }

        // ------------------------------------------------------ thread menu
        private void OnThreadRightClick(object sender, System.Windows.Input.MouseButtonEventArgs e)
        {
            if (_selecting) return;
            System.Windows.DependencyObject src = e.OriginalSource as System.Windows.DependencyObject;
            ListBoxItem item = null;
            while (src != null && !ReferenceEquals(src, _threadList))
            {
                item = src as ListBoxItem;
                if (item != null) break;
                src = System.Windows.Media.VisualTreeHelper.GetParent(src);
            }
            Thread t = item == null ? null : item.DataContext as Thread;
            if (t == null) return;
            e.Handled = true;
            _threadList.SelectedItem = t;
            ContextMenu menu = BuildThreadMenu(t);
            menu.PlacementTarget = _threadList;
            menu.Placement = System.Windows.Controls.Primitives.PlacementMode.MousePoint;
            menu.IsOpen = true;
        }

        /// <summary>Left click opens the row even when it is already the selected one.</summary>
        private void OnThreadLeftClick(object sender, System.Windows.Input.MouseButtonEventArgs e)
        {
            if (_selecting) return;
            Thread t = ThreadUnder(e.OriginalSource);
            if (t == null || ReferenceEquals(t, _current)) return;
            _threadList.SelectedItem = t;
            ShowThread(t);
        }

        private Thread ThreadUnder(object source)
        {
            System.Windows.DependencyObject src = source as System.Windows.DependencyObject;
            while (src != null && !ReferenceEquals(src, _threadList))
            {
                ListBoxItem item = src as ListBoxItem;
                if (item != null) return item.DataContext as Thread;
                src = System.Windows.Media.VisualTreeHelper.GetParent(src);
            }
            return null;
        }

        private ContextMenu BuildThreadMenu(Thread t)
        {
            ContextMenu menu = new ContextMenu();
            Contact known = Store.Current.FindContact(t.Number);

            MenuItem contact = new MenuItem();
            contact.Header = known == null ? Loc.T("Contacts.New") : Loc.T("Contacts.Edit");
            contact.Click += delegate { EditThreadContact(t, known); };
            menu.Items.Add(contact);

            MenuItem copy = new MenuItem();
            copy.Header = Loc.T("Msg.CopyNumber");
            copy.Click += delegate
            {
                try { Clipboard.SetText(t.Number ?? ""); _shell.Toast(Loc.T("Common.Copied"), t.Number, DialogKind.Success); }
                catch { }
            };
            menu.Items.Add(copy);
            menu.Items.Add(new Separator());

            bool hasUnread = false;
            for (int i = 0; i < t.Messages.Count; i++) if (!t.Messages[i].IsRead) { hasUnread = true; break; }
            MenuItem read = new MenuItem();
            read.Header = hasUnread ? Loc.T("Msg.MarkRead") : Loc.T("Msg.MarkUnread");
            read.Click += delegate
            {
                bool markRead = !hasUnread;
                for (int i = 0; i < t.Messages.Count; i++) t.Messages[i].IsRead = markRead;
                t.Unread = markRead ? 0 : t.Messages.Count;
                Store.Current.SaveNow();
                _view.Refresh();
                _shell.UpdateBadges();
                if (ReferenceEquals(t, _current)) RefreshCurrentThread();
            };
            menu.Items.Add(read);

            MenuItem pin = new MenuItem();
            pin.Header = t.Pinned ? Loc.T("Msg.Unpin") : Loc.T("Msg.Pin");
            pin.Click += delegate
            {
                t.Pinned = !t.Pinned;
                Store.Current.SortThreads();
                Store.Current.SaveNow();
                _view.Refresh();
                if (ReferenceEquals(t, _current)) TogglePinGlyph();
            };
            menu.Items.Add(pin);

            MenuItem mute = new MenuItem();
            mute.Header = t.Muted ? Loc.T("Msg.Unmute") : Loc.T("Msg.Mute");
            mute.Click += delegate
            {
                t.Muted = !t.Muted;
                Store.Current.SaveNow();
                _view.Refresh();
                if (ReferenceEquals(t, _current)) ToggleMuteGlyph();
            };
            menu.Items.Add(mute);
            menu.Items.Add(new Separator());

            bool blocked = Store.Current.IsBlocked(t.Number);
            MenuItem block = new MenuItem();
            block.Header = blocked ? Loc.T("Msg.Unblock") : Loc.T("Msg.Block");
            block.Click += delegate
            {
                if (blocked) Store.Current.UnblockNumber(t.Number);
                else Store.Current.BlockNumber(t.Number);
                UpdateBlockedMarks();
                _view.Refresh();
                if (ReferenceEquals(t, _current)) RefreshBlockState(t);
                _shell.Toast(blocked ? Loc.T("Msg.Unblock") : Loc.T("Msg.Block"),
                    Loc.F(blocked ? "Msg.UnblockedBody" : "Msg.BlockedBody", t.DisplayName), DialogKind.Info);
            };
            menu.Items.Add(block);

            MenuItem export = new MenuItem();
            export.Header = Loc.T("Msg.ExportThread");
            export.Click += delegate { ExportThread(t); };
            menu.Items.Add(export);
            menu.Items.Add(new Separator());

            MenuItem del = new MenuItem();
            del.Header = Loc.T("Msg.Delete");
            del.Click += delegate { DeleteThread(t); };
            menu.Items.Add(del);
            return menu;
        }

        private void TogglePinGlyph()
        {
            if (_current == null) return;
            Ui.Foreground(_pinGlyph, _current.Pinned ? "AccentBrush" : "TextSecondaryBrush");
        }

        private void ToggleMuteGlyph()
        {
            if (_current == null) return;
            Ui.Foreground(_muteGlyph, _current.Muted ? "AccentBrush" : "TextSecondaryBrush");
        }

        private void EditThreadContact(Thread t, Contact known)
        {
            string[] values = known == null
                ? new string[] { "", t.Number ?? "", "", "" }
                : new string[] { known.Name, known.Number, known.Group, known.Notes };
            string[] result = Dialogs.EditTexts(_shell.Win,
                known == null ? Loc.T("Contacts.New") : Loc.T("Contacts.Edit"),
                new string[] { Loc.T("Contacts.Name"), Loc.T("Contacts.Number"), Loc.T("Contacts.Group"), Loc.T("Contacts.Notes") },
                values, new bool[] { false, false, false, true });
            if (result == null) return;
            Contact c = known;
            if (c == null)
            {
                c = new Contact();
                c.Id = Store.Current.NewId("c");
                Store.Current.Contacts.Add(c);
            }
            c.Name = result[0].Trim();
            c.Number = result[1].Trim();
            c.Group = result[2].Trim();
            c.Notes = result[3].Trim();
            t.Name = c.Name;
            Store.Current.SaveNow();
            _view.Refresh();
            _shell.Toast(known == null ? Loc.T("Contacts.New") : Loc.T("Contacts.Edit"),
                c.Name.Length > 0 ? c.Name : c.Number, DialogKind.Success);
        }

        private void ExportThread(Thread t)
        {
            try
            {
                string dir = System.IO.Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), "MbnSmsNext");
                System.IO.Directory.CreateDirectory(dir);
                string safe = (t.Number ?? "unknown").Replace("+", "").Replace(" ", "");
                string path = System.IO.Path.Combine(dir, safe + "-" + DateTime.Now.ToString("yyyyMMdd-HHmmss") + ".txt");
                System.Text.StringBuilder sb = new System.Text.StringBuilder();
                sb.AppendLine("# " + (t.DisplayName ?? "") + " " + (t.Number ?? ""));
                for (int i = 0; i < t.Messages.Count; i++)
                {
                    SmsMessage m = t.Messages[i];
                    sb.AppendLine("[" + m.Time.ToString("yyyy-MM-dd HH:mm:ss") + "] "
                        + (m.Direction == "out" ? ">> " : "<< ") + (m.Body ?? ""));
                }
                System.IO.File.WriteAllText(path, sb.ToString(), System.Text.Encoding.UTF8);
                _shell.Toast(Loc.T("Msg.Exported"), path, DialogKind.Success);
            }
            catch (Exception ex)
            {
                _shell.Toast(Loc.T("Msg.ExportThread"), ex.Message, DialogKind.Error);
            }
        }

        // ------------------------------------------------------ select mode
        private void ToggleSelectMode()
        {
            _selecting = !_selecting;
            if (!_selecting) ClearHover();
            _batchBar.Visibility = _selecting ? Visibility.Visible : Visibility.Collapsed;
            _selectText.Text = Loc.T(_selecting ? "Msg.SelectDone" : "Msg.Select");
            foreach (object o in _view)
            {
                Thread t = o as Thread;
                if (t == null) continue;
                t.ShowPick = _selecting;
                t.Picked = false;
                t.HoverLeft = false;
                t.HoverRight = false;
            }
            if (_selecting)
            {
                _suppressOpen = true;
                _threadList.SelectedItem = null;
                _suppressOpen = false;
            }
            UpdateBatchCount();
        }

        private void ToggleSelectAll()
        {
            List<Thread> all = VisibleThreads();
            bool allPicked = all.Count > 0;
            for (int i = 0; i < all.Count; i++) { if (!all[i].Picked) { allPicked = false; break; } }
            for (int i = 0; i < all.Count; i++) all[i].Picked = !allPicked;
            UpdateBatchCount();
        }

        private List<Thread> VisibleThreads()
        {
            List<Thread> list = new List<Thread>();
            foreach (object o in _view)
            {
                Thread t = o as Thread;
                if (t != null) list.Add(t);
            }
            return list;
        }

        private List<Thread> PickedThreads()
        {
            List<Thread> list = new List<Thread>();
            foreach (object o in _view)
            {
                Thread t = o as Thread;
                if (t != null && t.Picked) list.Add(t);
            }
            return list;
        }

        private void UpdateBatchCount()
        {
            if (!_selecting) return;
            int n = PickedThreads().Count;
            _batchCount.Text = Loc.F("Msg.BatchCount", n);
            List<Thread> all = VisibleThreads();
            bool allPicked = all.Count > 0 && n == all.Count;
            _batchAllText.Text = Loc.T(allPicked ? "Msg.SelectNone" : "Msg.SelectAll");
        }

        private void BatchMarkRead()
        {
            List<Thread> picked = PickedThreads();
            if (picked.Count == 0) return;
            for (int i = 0; i < picked.Count; i++) Store.Current.MarkRead(picked[i]);
            _view.Refresh();
            _shell.UpdateBadges();
            _shell.Toast(Loc.T("Msg.BatchRead"), Loc.F("Msg.BatchDone", picked.Count), DialogKind.Success);
            UpdateBatchCount();
        }

        private void BatchStar()
        {
            List<Thread> picked = PickedThreads();
            if (picked.Count == 0) return;
            bool anyUnstarred = false;
            for (int i = 0; i < picked.Count; i++) { if (!picked[i].Pinned) { anyUnstarred = true; break; } }
            for (int i = 0; i < picked.Count; i++) picked[i].Pinned = anyUnstarred;
            Store.Current.SortThreads();
            _view.Refresh();
            _shell.Toast(Loc.T(anyUnstarred ? "Msg.BatchStar" : "Msg.BatchUnstar"),
                Loc.F("Msg.BatchDone", picked.Count), DialogKind.Info);
            UpdateBatchCount();
        }

        private void BatchMute()
        {
            List<Thread> picked = PickedThreads();
            if (picked.Count == 0) return;
            bool anyUnmuted = false;
            for (int i = 0; i < picked.Count; i++) { if (!picked[i].Muted) { anyUnmuted = true; break; } }
            for (int i = 0; i < picked.Count; i++) picked[i].Muted = anyUnmuted;
            _view.Refresh();
            _shell.Toast(Loc.T(anyUnmuted ? "Msg.BatchMute" : "Msg.BatchUnmute"),
                Loc.F("Msg.BatchDone", picked.Count), DialogKind.Info);
            UpdateBatchCount();
        }

        private void BatchDelete()
        {
            List<Thread> picked = PickedThreads();
            if (picked.Count == 0) return;
            if (!Dialogs.Confirm(_shell.Win, Loc.T("Msg.BatchDeleteTitle"),
                    Loc.F("Msg.BatchDeleteBody", picked.Count), Loc.T("Common.Delete"), true))
                return;
            for (int i = 0; i < picked.Count; i++)
            {
                if (ReferenceEquals(picked[i], _current))
                {
                    _current = null;
                    _messages.ItemsSource = null;
                }
                Store.Current.DeleteThread(picked[i]);
            }
            UpdateEmptyState();
            _view.Refresh();
            _shell.UpdateBadges();
            ToggleSelectMode();
            _shell.Toast(Loc.T("Msg.BatchDelete"), Loc.F("Msg.BatchDone", picked.Count), DialogKind.Success);
        }


        public void SelectThread(Thread t)
        {
            if (t == null) return;
            _shell.SelectPage("messages");
            _view.Refresh();
            _threadList.SelectedItem = t;
            ShowThread(t);
        }

        private void ShowThread(Thread t)
        {
            _current = t;
            _headerName.Text = t.DisplayName;
            _headerNumber.Text = Fmt.ShortNumber(t.Number);
            _headerAvatar.Background = t.AvatarBrush;
            _headerInitial.Text = t.Initial;
            _pinGlyph.Text = t.Pinned ? "\uE735" : "\uE734";
            Ui.Foreground(_pinGlyph, t.Pinned ? "AccentBrush" : "TextTertiaryBrush");
            Ui.Foreground(_muteGlyph, t.Muted ? "AccentBrush" : "TextSecondaryBrush");
            _threadList.SelectedItem = t;

            ListCollectionView mv = new ListCollectionView(t.Messages);
            mv.GroupDescriptions.Add(new PropertyGroupDescription("DayKey"));
            mv.SortDescriptions.Add(new SortDescription("Time", ListSortDirection.Ascending));
            _messages.ItemsSource = mv;

            Store.Current.MarkRead(t);
            _view.Refresh();
            UpdateEmptyState();
            UpdateComposer();
            ScrollToEnd();
            _root.Dispatcher.BeginInvoke(new Action(ScrollToEnd), DispatcherPriority.Loaded);
            _composer.Focus();
            _shell.UpdateBadges();
        }

        private void ScrollToEnd()
        {
            ScrollViewer sv = FindScroll(_messages);
            if (sv != null) sv.ScrollToVerticalOffset(sv.ScrollableHeight);
        }

        private static ScrollViewer FindScroll(DependencyObject d)
        {
            if (d == null) return null;
            ScrollViewer s = d as ScrollViewer;
            if (s != null) return s;
            int n = VisualTreeHelper.GetChildrenCount(d);
            for (int i = 0; i < n; i++)
            {
                ScrollViewer r = FindScroll(VisualTreeHelper.GetChild(d, i));
                if (r != null) return r;
            }
            return null;
        }

        // ----------------------------------------------------------- actions
        private void TogglePin()
        {
            if (_current == null) return;
            _current.Pinned = !_current.Pinned;
            Ui.Foreground(_pinGlyph, _current.Pinned ? "AccentBrush" : "TextSecondaryBrush");
            Store.Current.SortThreads();
            _view.Refresh();
        }

        /// <summary>Re-evaluate the blacklist for every conversation (cheap; called after settings change).</summary>
        internal void UpdateBlockedMarks()
        {
            for (int i = 0; i < Store.Current.Threads.Count; i++)
            {
                Thread t = Store.Current.Threads[i];
                t.Blocked = Store.Current.IsBlocked(t.Number);
            }
        }

        private void RefreshBlockState(Thread t)
        {
            bool blocked = t != null && Store.Current.IsBlocked(t.Number);
            if (t != null) t.Blocked = blocked;
            _blockGlyph.Text = blocked ? "\uE72E" : "\uE8F8";
            Ui.Foreground(_blockGlyph, blocked ? "DangerBrush" : "TextSecondaryBrush");
            _blockBtn.ToolTip = blocked ? Loc.T("Msg.Unblock") : Loc.T("Msg.Block");
        }

        private void ToggleBlock()
        {
            if (_current == null) return;
            Thread t = _current;
            bool blocked = Store.Current.IsBlocked(t.Number);
            if (blocked) Store.Current.UnblockNumber(t.Number);
            else Store.Current.BlockNumber(t.Number);
            RefreshBlockState(t);
            _shell.Toast(blocked ? Loc.T("Msg.Unblock") : Loc.T("Msg.Block"),
                Loc.F(blocked ? "Msg.UnblockedBody" : "Msg.BlockedBody", t.DisplayName), DialogKind.Info);
            UpdateBlockedMarks();
        }

        private void ToggleMute()
        {
            if (_current == null) return;
            _current.Muted = !_current.Muted;
            Ui.Foreground(_muteGlyph, _current.Muted ? "AccentBrush" : "TextSecondaryBrush");
            _shell.Toast(Loc.T("Msg.Mute"), _current.DisplayName, DialogKind.Info);
        }

        private void DeleteCurrent()
        {
            if (_current == null) return;
            Thread t = _current;
            if (!Dialogs.Confirm(_shell.Win, Loc.T("Msg.DeleteTitle"),
                    Loc.F("Msg.DeleteBody", t.DisplayName), Loc.T("Common.Delete"), true))
                return;
            Store.Current.DeleteThread(t);
            _current = null;
            _messages.ItemsSource = null;
            UpdateEmptyState();
            _view.Refresh();
            _shell.UpdateBadges();
        }

        // ---------------------------------------------------------- composer
        private void UpdateComposer()
        {
            string text = _composer.Text ?? "";
            _placeholder.Visibility = text.Length == 0 ? Visibility.Visible : Visibility.Collapsed;
            int parts = SmsPacker.Parts(text);
            _counter.Text = text.Length == 0 ? Loc.F("Msg.CounterZero", parts) : Loc.F("Msg.Counter", text.Length, parts);
            Ui.Foreground(_counter, parts > 8 ? "DangerBrush" : "TextTertiaryBrush");
            _sendBtn.IsEnabled = text.Trim().Length > 0 && _current != null;
        }

        private void OnComposerKey(object sender, KeyEventArgs e)
        {
            if (e.Key != Key.Enter) return;
            bool ctrl = (Keyboard.Modifiers & ModifierKeys.Control) == ModifierKeys.Control;
            bool shift = (Keyboard.Modifiers & ModifierKeys.Shift) == ModifierKeys.Shift;
            bool sendWithEnter = Store.Current.Settings.SendWithEnter;
            if (shift) return;
            if ((sendWithEnter && !ctrl) || (!sendWithEnter && ctrl))
            {
                e.Handled = true;
                SendCurrent();
            }
        }

        private void SendCurrent()
        {
            if (_current == null) return;
            string text = (_composer.Text ?? "").Trim();
            if (text.Length == 0) return;
            if (Store.Current.Settings.ConfirmSend &&
                !Dialogs.Confirm(_shell.Win, Loc.T("Msg.Send"), Loc.F("Msg.ConfirmBody", text), Loc.T("Msg.Send"), false))
                return;

            Thread t = _current;
            SmsMessage m = Store.Current.Send(t, text, 1);
            _composer.Clear();
            _composer.Focus();
            if (Transport.Current.UsingRealModem)
            {
                if (m.Status != "sending") m.Status = "sending";
            }
            else
            {
                SimulateDelivery(m);
            }
            ScrollToEnd();
            _shell.UpdateBadges();
            Transport.Current.Send(t.Number, text, m);
        }

        private void SimulateDelivery(SmsMessage m)
        {
            DispatcherTimer t1 = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(700) };
            t1.Tick += delegate
            {
                t1.Stop();
                if (m.Status == "sending") m.Status = "sent";
                DispatcherTimer t2 = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(900) };
                t2.Tick += delegate
                {
                    t2.Stop();
                    if (m.Status == "sent") m.Status = "delivered";
                };
                t2.Start();
            };
            t1.Start();
        }

        // ------------------------------------------------------ global search
        private void UpdateSearch()
        {
            string q = (_search.Text ?? "").Trim();
            bool active = q.Length > 0;
            _searchPanel.Visibility = active ? Visibility.Visible : Visibility.Collapsed;
            if (!active)
            {
                _searchList.ItemsSource = null;
                return;
            }
            List<SearchHit> hits = new List<SearchHit>();
            for (int i = 0; i < Store.Current.Threads.Count; i++)
            {
                Thread th = Store.Current.Threads[i];
                for (int k = th.Messages.Count - 1; k >= 0; k--)
                {
                    if (hits.Count >= 300) break;
                    SmsMessage m = th.Messages[k];
                    if (string.IsNullOrEmpty(m.Body)) continue;
                    if (m.Body.IndexOf(q, StringComparison.CurrentCultureIgnoreCase) < 0) continue;
                    SearchHit hit = new SearchHit();
                    hit.Peer = th.DisplayName;
                    hit.Snippet = Snippet(m.Body, q);
                    hit.When = Fmt.Short(m.Time);
                    hit.Thread = th;
                    hit.Message = m;
                    hit.Glyph = m.IsOut ? "\uE724" : "\uE8BD";
                    hits.Add(hit);
                }
            }
            _searchList.ItemsSource = hits;
            _searchCount.Text = Loc.F("Search.Count", hits.Count, q);
        }

        private static string Snippet(string body, string q)
        {
            int at = body.IndexOf(q, StringComparison.CurrentCultureIgnoreCase);
            if (at < 0) return Ui.Trim(body, 60);
            int from = Math.Max(0, at - 18);
            int len = Math.Min(body.Length - from, q.Length + 48);
            string s = body.Substring(from, len).Replace("\r", " ").Replace("\n", " ");
            return (from > 0 ? "…" : "") + s + (from + len < body.Length ? "…" : "");
        }

        private void OnSearchHit(object sender, SelectionChangedEventArgs e)
        {
            SearchHit hit = _searchList.SelectedItem as SearchHit;
            if (hit == null || hit.Thread == null) return;
            _searchList.SelectedItem = null;
            _search.Text = "";
            ShowThread(hit.Thread);
            SmsMessage target = hit.Message;
            if (target != null)
            {
                _messages.ScrollIntoView(target);
                _messages.SelectedItem = target;
            }
        }

        // ------------------------------------------------------ bubble actions
        private static T Hit<T>(DependencyObject start) where T : DependencyObject
        {
            DependencyObject d = start;
            while (d != null && !(d is T)) d = VisualTreeHelper.GetParent(d);
            return d as T;
        }

#if DEBUG
        private static T FindDescendant<T>(DependencyObject start) where T : DependencyObject
        {
            if (start == null) return null;
            int n = VisualTreeHelper.GetChildrenCount(start);
            for (int i = 0; i < n; i++)
            {
                DependencyObject c = VisualTreeHelper.GetChild(start, i);
                if (c is T) return c as T;
                T r = FindDescendant<T>(c);
                if (r != null) return r;
            }
            return null;
        }
#endif

        private SmsMessage MessageAt(Point point)
        {
            ListBoxItem item = Hit<ListBoxItem>(_messages.InputHitTest(point) as DependencyObject);
            return item == null ? null : item.DataContext as SmsMessage;
        }

        private void OnMessageRightClick(object sender, MouseButtonEventArgs e)
        {
            SmsMessage m = MessageAt(e.GetPosition(_messages));
            if (m == null) return;
            e.Handled = true;
            ShowMessageMenu(m);
        }

        private void OnMessageDoubleClick(object sender, MouseButtonEventArgs e)
        {
            SmsMessage m = MessageAt(e.GetPosition(_messages));
            if (m == null) return;
            e.Handled = true;
            if (m.CanRetry) RetryMessage(m);
            else ExpandMessage(m);
        }

        private void ShowMessageMenu(SmsMessage m)
        {
            ContextMenu menu = new ContextMenu();
            MenuItem copy = new MenuItem();
            copy.Header = Loc.T("Msg.Action.Copy");
            copy.Click += delegate { CopyMessage(m); };
            menu.Items.Add(copy);

            MenuItem expand = new MenuItem();
            expand.Header = Loc.T("Msg.Action.Expand");
            expand.Click += delegate { ExpandMessage(m); };
            menu.Items.Add(expand);

            MenuItem forward = new MenuItem();
            forward.Header = Loc.T("Msg.Action.Forward");
            forward.Click += delegate { ForwardMessage(m); };
            menu.Items.Add(forward);

            if (m.CanRetry)
            {
                menu.Items.Add(new Separator());
                MenuItem retry = new MenuItem();
                retry.Header = Loc.T("Msg.Action.Retry");
                retry.Click += delegate { RetryMessage(m); };
                menu.Items.Add(retry);
            }
            menu.PlacementTarget = _messages;
            menu.IsOpen = true;
        }

        private void CopyMessage(SmsMessage m)
        {
            try
            {
                Clipboard.SetText(m.Body ?? "");
                _shell.Toast(Loc.T("Common.Copied"), Ui.Trim(m.Body, 60), DialogKind.Success);
            }
            catch (Exception ex)
            {
                Log.Warn("复制失败: " + ex.Message);
            }
        }

        private void ExpandMessage(SmsMessage m)
        {
            Dialogs.Text(_shell.Win, Loc.T("Msg.Action.Expand"), m.Body);
        }

        private void ForwardMessage(SmsMessage m)
        {
            Thread owner = _current;
            if (owner == null) return;
            SmsDraft draft = Dialogs.NewMessage(_shell.Win, "", m.Body);
            if (draft == null) return;
            Thread target = Store.Current.GetOrCreateThread(draft.Number);
            SmsMessage sent = Store.Current.Send(target, draft.Body, 1);
            if (!Transport.Current.UsingRealModem) SimulateDelivery(sent);
            Transport.Current.Send(target.Number, draft.Body, sent);
            _shell.OpenThread(target);
        }

        private void RetryMessage(SmsMessage m)
        {
            Thread owner = null;
            for (int i = 0; i < Store.Current.Threads.Count && owner == null; i++)
            {
                Thread th = Store.Current.Threads[i];
                for (int k = 0; k < th.Messages.Count; k++)
                {
                    if (ReferenceEquals(th.Messages[k], m) || th.Messages[k].Id == m.Id) { owner = th; break; }
                }
            }
            if (owner == null) return;
            m.Retries = m.Retries + 1;
            m.MarkSending();
            Store.Current.UpdateMessage(m);
            if (!Transport.Current.UsingRealModem) SimulateDelivery(m);
            Transport.Current.Send(owner.Number, m.Body, m);
        }

        public void FocusSearch()
        {
            _search.Focus();
            _search.SelectAll();
        }

        public void BeginNewMessage()
        {
            SmsDraft d = Dialogs.NewMessage(_shell.Win);
            if (d == null) return;
            Thread t = Store.Current.GetOrCreateThread(d.Number);
            if (!string.IsNullOrEmpty(d.Name)) t.Name = d.Name;
            SelectThread(t);
            if (!string.IsNullOrEmpty(d.Body))
            {
                _composer.Text = d.Body;
                _composer.CaretIndex = _composer.Text.Length;
                SendCurrent();
            }
        }

        // --------------------------------------------------------- templates

        public void InsertTemplateText(string body)
        {
            if (string.IsNullOrEmpty(body)) return;
            string cur = _composer.Text ?? "";
            _composer.Text = cur.Length == 0 ? body : (cur.EndsWith("\n") ? cur + body : cur + "\n" + body);
            _composer.CaretIndex = _composer.Text.Length;
            _composer.Focus();
            UpdateComposer();
        }
        private void ShowTemplates()
        {
            if (_tplPopup != null && _tplPopup.IsOpen) { _tplPopup.IsOpen = false; return; }

            Popup p = new Popup();
            p.PlacementTarget = _templateBtn;
            p.Placement = PlacementMode.Top;
            p.StaysOpen = false;
            p.AllowsTransparency = true;
            p.VerticalOffset = -6;

            Border card = new Border();
            card.Style = (Style)Application.Current.Resources["Card"];
            card.Padding = new Thickness(6);
            card.MinWidth = 280;
            card.MaxWidth = 360;
            card.Effect = new System.Windows.Media.Effects.DropShadowEffect
            {
                BlurRadius = 16, ShadowDepth = 2, Direction = 270, Opacity = 0.25, Color = Colors.Black
            };

            StackPanel sp = new StackPanel();
            TextBlock head = new TextBlock();
            head.Text = Loc.T("Msg.Templates");
            head.FontSize = 11;
            Ui.Foreground(head, "TextTertiaryBrush");
            head.Margin = new Thickness(10, 6, 10, 6);
            sp.Children.Add(head);

            ScrollViewer sv = new ScrollViewer();
            sv.MaxHeight = 280;
            sv.VerticalScrollBarVisibility = ScrollBarVisibility.Auto;
            StackPanel inner = new StackPanel();
            if (Store.Current.Templates.Count == 0)
            {
                TextBlock none = new TextBlock();
                none.Text = Loc.T("Msg.NoTemplates");
                none.FontSize = 12;
                none.Margin = new Thickness(10, 4, 10, 10);
                Ui.Foreground(none, "TextTertiaryBrush");
                inner.Children.Add(none);
            }
            foreach (Template tpl in Store.Current.Templates)
            {
                Template t = tpl;
                Button b = new Button();
                b.Style = (Style)Application.Current.Resources["SubtleButton"];
                b.HorizontalContentAlignment = HorizontalAlignment.Left;
                b.HorizontalAlignment = HorizontalAlignment.Stretch;
                b.Padding = new Thickness(10, 6, 10, 6);
                StackPanel row = new StackPanel();
                TextBlock tt = new TextBlock();
                tt.Text = t.Title;
                tt.FontSize = 12.5;
                tt.FontWeight = FontWeights.SemiBold;
                TextBlock tb = new TextBlock();
                tb.Text = t.Preview;
                tb.FontSize = 11.5;
                tb.TextTrimming = TextTrimming.CharacterEllipsis;
                Ui.Foreground(tb, "TextTertiaryBrush");
                tb.Margin = new Thickness(0, 2, 0, 0);
                row.Children.Add(tt);
                row.Children.Add(tb);
                b.Content = row;
                b.Click += delegate
                {
                    _composer.Text = t.Body;
                    _composer.CaretIndex = _composer.Text.Length;
                    _composer.Focus();
                    p.IsOpen = false;
                };
                inner.Children.Add(b);
            }
            sv.Content = inner;
            sp.Children.Add(sv);
            card.Child = sp;
            p.Child = card;
            _tplPopup = p;
            p.IsOpen = true;
        }
    }

    /// <summary>One hit of the cross-conversation body search.</summary>
    public sealed class SearchHit
    {
        public string Glyph { get; set; }
        public string Peer { get; set; }
        public string Snippet { get; set; }
        public string When { get; set; }
        public Thread Thread { get; set; }
        public SmsMessage Message { get; set; }

        public SearchHit() { Glyph = "\uE8BD"; }
    }}
