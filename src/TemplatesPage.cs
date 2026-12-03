using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace MbnSmsNext
{
    public sealed class TemplatesPage : IShellPage
    {
        private readonly Shell _shell;
        private readonly UserControl _root;
        private readonly ItemsControl _list;
        private readonly TextBlock _title, _count, _emptyTitle, _emptyBody;
        private readonly StackPanel _empty;
        private readonly Button _newBtn;
        private readonly TextBlock _newText;

        public TemplatesPage(Shell shell)
        {
            _shell = shell;
            _root = Ui.Load<UserControl>("ui/Templates.xaml");
            _list = Ui.Name<ItemsControl>(_root, "List");
            _title = Ui.Name<TextBlock>(_root, "Title");
            _count = Ui.Name<TextBlock>(_root, "CountText");
            _emptyTitle = Ui.Name<TextBlock>(_root, "EmptyTitle");
            _emptyBody = Ui.Name<TextBlock>(_root, "EmptyBody");
            _empty = Ui.Name<StackPanel>(_root, "EmptyState");
            _newBtn = Ui.Name<Button>(_root, "NewBtn");
            _newText = Ui.Name<TextBlock>(_root, "NewText");

            _newBtn.Click += delegate { CreateTemplate(); };
            _list.AddHandler(UIElement.PreviewMouseLeftButtonUpEvent,
                new System.Windows.Input.MouseButtonEventHandler(OnItemClick), true);

            ApplyTexts();
            Refresh();
        }

        public FrameworkElement View { get { return _root; } }
        public void OnShown() { Refresh(); }
        public void RefreshLanguage() { ApplyTexts(); Refresh(); }

        private void ApplyTexts()
        {
            _title.Text = Loc.T("Templates.Title");
            _newText.Text = Loc.T("Templates.New");
            _newBtn.ToolTip = Loc.T("Templates.New");
            _emptyTitle.Text = Loc.T("Templates.Empty");
            _emptyBody.Text = Loc.T("Templates.EmptyHint");
            Refresh();
        }

        public void Refresh()
        {
            _list.ItemsSource = null;
            _list.ItemsSource = Store.Current.Templates;
            int n = Store.Current.Templates.Count;
            _count.Text = Loc.F("Templates.Count", n);
            _empty.Visibility = n == 0 ? Visibility.Visible : Visibility.Collapsed;
            _list.Visibility = n == 0 ? Visibility.Collapsed : Visibility.Visible;
        }

        private void OnItemClick(object sender, System.Windows.Input.MouseButtonEventArgs e)
        {
            FrameworkElement fe = e.OriginalSource as FrameworkElement;
            while (fe != null && !(fe is Button)) fe = fe.Parent as FrameworkElement;
            Button btn = fe as Button;
            if (btn == null) return;
            Template t = btn.DataContext as Template;
            if (t == null) return;
            string name = btn.Name;
            if (name == "EditBtn") { EditTemplate(t); e.Handled = true; }
            else if (name == "DelBtn") { DeleteTemplate(t); e.Handled = true; }
            else if (name == "InsertBtn") { InsertTemplate(t); e.Handled = true; }
        }

        private void CreateTemplate()
        {
            string[] result = Dialogs.EditTexts(_shell.Win, Loc.T("Templates.New"),
                new string[] { Loc.T("Templates.Name"), Loc.T("Templates.Body") },
                new string[] { "", "" },
                new bool[] { false, true });
            if (result == null) return;
            if (result[0].Trim().Length == 0 && result[1].Trim().Length == 0) return;
            Template t = new Template();
            t.Id = Store.Current.NewId("t");
            t.Title = result[0].Trim();
            t.Body = result[1].Trim();
            Store.Current.Templates.Add(t);
            Store.Current.SaveNow();
            Refresh();
        }

        private void EditTemplate(Template t)
        {
            if (t == null) return;
            string[] result = Dialogs.EditTexts(_shell.Win, Loc.T("Templates.Edit"),
                new string[] { Loc.T("Templates.Name"), Loc.T("Templates.Body") },
                new string[] { t.Title, t.Body },
                new bool[] { false, true });
            if (result == null) return;
            t.Title = result[0].Trim();
            t.Body = result[1].Trim();
            Store.Current.SaveNow();
            Refresh();
        }

        private void DeleteTemplate(Template t)
        {
            if (t == null) return;
            if (!Dialogs.Confirm(_shell.Win, Loc.T("Templates.DeleteTitle"),
                Loc.F("Templates.DeleteBody", t.Title), Loc.T("Common.Delete"), true)) return;
            Store.Current.Templates.Remove(t);
            Store.Current.SaveNow();
            Refresh();
        }

        private void InsertTemplate(Template t)
        {
            if (t == null) return;
            _shell.SelectPage("messages");
            MessagesPage mp = _shell.Messages;
            if (mp != null) mp.InsertTemplateText(t.Body);
        }
    }
}
