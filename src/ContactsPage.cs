using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Media;
using Microsoft.Win32;

namespace MbnSmsNext
{
    public sealed class ContactsPage : IShellPage
    {
        private readonly Shell _shell;
        private readonly UserControl _root;
        private readonly ListBox _list;
        private readonly TextBox _search;
        private readonly TextBlock _searchHint;
        private readonly TextBlock _title;
        private readonly TextBlock _count;
        private readonly TextBlock _emptyTitle;
        private readonly TextBlock _emptyBody;
        private readonly StackPanel _empty;
        private readonly Button _clear;
        private readonly Button _newBtn, _importBtn, _exportBtn;
        private readonly TextBlock _newText, _importText, _exportText;
        private ListCollectionView _view;

        public ContactsPage(Shell shell)
        {
            _shell = shell;
            _root = Ui.Load<UserControl>("ui/Contacts.xaml");
            _list = Ui.Name<ListBox>(_root, "ContactList");
            _search = Ui.Name<TextBox>(_root, "Search");
            _searchHint = Ui.Name<TextBlock>(_root, "SearchHint");
            _title = Ui.Name<TextBlock>(_root, "Title");
            _count = Ui.Name<TextBlock>(_root, "CountText");
            _emptyTitle = Ui.Name<TextBlock>(_root, "EmptyTitle");
            _emptyBody = Ui.Name<TextBlock>(_root, "EmptyBody");
            _empty = Ui.Name<StackPanel>(_root, "EmptyState");
            _clear = Ui.Name<Button>(_root, "ClearBtn");
            _newBtn = Ui.Name<Button>(_root, "NewBtn");
            _importBtn = Ui.Name<Button>(_root, "ImportBtn");
            _exportBtn = Ui.Name<Button>(_root, "ExportBtn");
            _newText = Ui.Name<TextBlock>(_root, "NewText");
            _importText = Ui.Name<TextBlock>(_root, "ImportText");
            _exportText = Ui.Name<TextBlock>(_root, "ExportText");

            _view = new ListCollectionView(Store.Current.Contacts);
            _view.Filter = FilterContact;
            _list.ItemsSource = _view;

            _search.TextChanged += OnSearchChanged;
            _clear.Click += delegate { _search.Text = ""; _search.Focus(); };
            _newBtn.Click += delegate { CreateContact(); };
            _importBtn.Click += delegate { Import(); };
            _exportBtn.Click += delegate { Export(); };

            _list.AddHandler(UIElement.PreviewMouseLeftButtonUpEvent,
                new System.Windows.Input.MouseButtonEventHandler(OnItemClick), true);
            _list.MouseDoubleClick += delegate { EditContact(_list.SelectedItem as Contact); };

            ApplyTexts();
            Refresh();
        }

        public FrameworkElement View { get { return _root; } }

        public void OnShown()
        {
            Refresh();
            _search.Focus();
        }

        public void RefreshLanguage() { ApplyTexts(); Refresh(); }

        private void ApplyTexts()
        {
            _title.Text = Loc.T("Contacts.Title");
            _newText.Text = Loc.T("Contacts.New");
            _importText.Text = Loc.T("Contacts.Import");
            _exportText.Text = Loc.T("Contacts.Export");
            _searchHint.Text = Loc.T("Contacts.Search");
            _emptyTitle.Text = Loc.T("Contacts.Empty");
            _emptyBody.Text = Loc.T("Contacts.EmptyHint");
            _newBtn.ToolTip = Loc.T("Contacts.New");
            _importBtn.ToolTip = Loc.T("Contacts.Import");
            _exportBtn.ToolTip = Loc.T("Contacts.Export");
            Refresh();
        }

        public void Refresh()
        {
            if (_view != null) _view.Refresh();
            int total = Store.Current.Contacts.Count;
            int shown = CountVisible();
            _count.Text = shown == total
                ? Loc.F("Contacts.Count", total)
                : Loc.F("Contacts.CountFiltered", shown, total);
            bool none = total == 0;
            _empty.Visibility = none ? Visibility.Visible : Visibility.Collapsed;
            _list.Visibility = none ? Visibility.Collapsed : Visibility.Visible;
        }

        private int CountVisible()
        {
            int n = 0;
            foreach (Contact c in Store.Current.Contacts) if (FilterContact(c)) n++;
            return n;
        }

        private bool FilterContact(object item)
        {
            Contact c = item as Contact;
            if (c == null) return false;
            string q = _search == null ? "" : (_search.Text ?? "").Trim();
            if (q.Length == 0) return true;
            string hay = (c.Name ?? "") + " " + (c.Number ?? "") + " " + (c.Group ?? "") + " " + (c.Notes ?? "");
            return hay.IndexOf(q, StringComparison.CurrentCultureIgnoreCase) >= 0;
        }

        private void OnSearchChanged(object sender, TextChangedEventArgs e)
        {
            _searchHint.Visibility = string.IsNullOrEmpty(_search.Text) ? Visibility.Visible : Visibility.Collapsed;
            _clear.Visibility = string.IsNullOrEmpty(_search.Text) ? Visibility.Collapsed : Visibility.Visible;
            Refresh();
        }

        private void OnItemClick(object sender, System.Windows.Input.MouseButtonEventArgs e)
        {
            FrameworkElement fe = e.OriginalSource as FrameworkElement;
            while (fe != null && !(fe is Button)) fe = fe.Parent as FrameworkElement;
            Button btn = fe as Button;
            if (btn == null) return;
            FrameworkElement itemRoot = btn;
            while (itemRoot != null && !(itemRoot is ListBoxItem)) itemRoot = VisualTreeHelper.GetParent(itemRoot) as FrameworkElement;
            ListBoxItem lbi = itemRoot as ListBoxItem;
            Contact c = (lbi != null ? lbi.DataContext : btn.DataContext) as Contact;
            if (c == null) return;
            string name = btn.Name;
            if (name == "EditBtn") { EditContact(c); e.Handled = true; }
            else if (name == "DelBtn") { DeleteContact(c); e.Handled = true; }
            else if (name == "MsgBtn") { MessageContact(c); e.Handled = true; }
        }

        private void CreateContact()
        {
            string[] values = new string[] { "", "", "", "" };
            string[] result = Dialogs.EditTexts(_shell.Win, Loc.T("Contacts.New"),
                new string[] { Loc.T("Contacts.Name"), Loc.T("Contacts.Number"), Loc.T("Contacts.Group"), Loc.T("Contacts.Notes") },
                values,
                new bool[] { false, false, false, true });
            if (result == null) return;
            Contact c = new Contact();
            c.Id = Store.Current.NewId("c");
            c.Name = result[0].Trim();
            c.Number = result[1].Trim();
            c.Group = result[2].Trim();
            c.Notes = result[3].Trim();
            if (c.Name.Length == 0 && c.Number.Length == 0) return;
            Store.Current.Contacts.Add(c);
            Store.Current.SaveNow();
            Refresh();
            _list.SelectedItem = c;
            _shell.Toast(Loc.T("Contacts.New"), c.Name, DialogKind.Success);
        }

        private void EditContact(Contact c)
        {
            if (c == null) return;
            string[] result = Dialogs.EditTexts(_shell.Win, Loc.T("Contacts.Edit"),
                new string[] { Loc.T("Contacts.Name"), Loc.T("Contacts.Number"), Loc.T("Contacts.Group"), Loc.T("Contacts.Notes") },
                new string[] { c.Name, c.Number, c.Group, c.Notes },
                new bool[] { false, false, false, true });
            if (result == null) return;
            c.Name = result[0].Trim();
            c.Number = result[1].Trim();
            c.Group = result[2].Trim();
            c.Notes = result[3].Trim();
            Store.Current.SaveNow();
            Refresh();
        }

        private void DeleteContact(Contact c)
        {
            if (c == null) return;
            if (!Dialogs.Confirm(_shell.Win, Loc.T("Contacts.DeleteTitle"),
                Loc.F("Contacts.DeleteBody", string.IsNullOrEmpty(c.Name) ? c.Number : c.Name),
                Loc.T("Common.Delete"), true)) return;
            Store.Current.Contacts.Remove(c);
            Store.Current.SaveNow();
            Refresh();
        }

        private void MessageContact(Contact c)
        {
            if (c == null) return;
            Thread t = Store.Current.GetOrCreateThread(c.Number);
            if (!string.IsNullOrEmpty(c.Name)) t.Name = c.Name;
            Store.Current.SaveNow();
            _shell.SelectPage("messages");
            _shell.OpenThread(t);
        }

        private void Import()
        {
            OpenFileDialog dlg = new OpenFileDialog();
            dlg.Filter = "CSV (*.csv)|*.csv|" + Loc.T("Common.AllFiles") + " (*.*)|*.*";
            dlg.Title = Loc.T("Contacts.Import");
            if (dlg.ShowDialog(_shell.Win) != true) return;
            try
            {
                int n = Store.Current.ImportContactsCsv(dlg.FileName);
                Store.Current.SaveNow();
                Refresh();
                _shell.Toast(Loc.T("Contacts.Import"), n > 0 ? Loc.F("Contacts.ImportDone", n) : Loc.T("Contacts.ImportEmpty"),
                    n > 0 ? DialogKind.Success : DialogKind.Warning);
            }
            catch (Exception ex)
            {
                Log.Error("导入联系人失败", ex);
                _shell.Toast(Loc.T("Err.Title"), ex.Message, DialogKind.Error);
            }
        }

        private void Export()
        {
            SaveFileDialog dlg = new SaveFileDialog();
            dlg.Filter = "CSV (*.csv)|*.csv";
            dlg.FileName = "contacts.csv";
            dlg.Title = Loc.T("Contacts.Export");
            if (dlg.ShowDialog(_shell.Win) != true) return;
            try
            {
                Store.Current.ExportContactsCsv(dlg.FileName);
                _shell.Toast(Loc.T("Contacts.Export"), Loc.F("Settings.Exported", dlg.FileName), DialogKind.Success);
            }
            catch (Exception ex)
            {
                Log.Error("导出联系人失败", ex);
                _shell.Toast(Loc.T("Err.Title"), ex.Message, DialogKind.Error);
            }
        }

        public void FocusSearch()
        {
            _search.Focus();
            _search.SelectAll();
        }
    }
}
