using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Effects;

namespace MbnSmsNext
{
    public sealed class SmsDraft
    {
        public string Number = "";
        public string Name = "";
        public string Body = "";
    }

    public class ModalWindow : Window
    {
        public readonly StackPanel Body;
        public readonly StackPanel Footer;
        public readonly TextBlock TitleText;
        private bool _confirmed;

        public ModalWindow(string title, double width)
        {
            WindowStyle = WindowStyle.None;
            AllowsTransparency = true;
            Background = Brushes.Transparent;
            ResizeMode = ResizeMode.NoResize;
            ShowInTaskbar = false;
            WindowStartupLocation = WindowStartupLocation.CenterOwner;
            SizeToContent = SizeToContent.Height;
            Width = width;
            FontFamily = (FontFamily)Application.Current.Resources["UiFont"];
            FontSize = 13.5;
            UseLayoutRounding = true;
            TextOptions.SetTextFormattingMode(this, TextFormattingMode.Ideal);

            Border card = new Border();
            card.Style = (Style)Application.Current.Resources["Card"];
            card.Margin = new Thickness(16);
            card.CornerRadius = new CornerRadius(10);
            Ui.Background(card, "SurfaceBrush");
            Ui.BorderBrush(card, "CardBorderBrush");
            card.Effect = new DropShadowEffect { BlurRadius = 22, ShadowDepth = 3, Direction = 270, Opacity = 0.28, Color = Colors.Black };

            Grid g = new Grid();
            g.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            g.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            g.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

            Grid header = new Grid();
            header.Height = 46;
            header.Margin = new Thickness(18, 0, 8, 0);
            header.Background = Brushes.Transparent;
            header.MouseLeftButtonDown += delegate { try { DragMove(); } catch { } };

            TitleText = new TextBlock();
            TitleText.Text = title;
            TitleText.FontSize = 15;
            TitleText.FontWeight = FontWeights.SemiBold;
            Ui.Foreground(TitleText, "TextPrimaryBrush");
            TitleText.VerticalAlignment = VerticalAlignment.Center;
            header.Children.Add(TitleText);

            Button close = new Button();
            close.Style = (Style)Application.Current.Resources["CaptionButton"];
            close.Width = 34;
            close.Height = 30;
            close.HorizontalAlignment = HorizontalAlignment.Right;
            close.VerticalAlignment = VerticalAlignment.Center;
            TextBlock cg = new TextBlock();
            cg.Text = "\uE8BB";
            cg.FontFamily = (FontFamily)Application.Current.Resources["IconFont"];
            cg.FontSize = 10;
            Ui.Foreground(cg, "TextPrimaryBrush");
            close.Content = cg;
            close.Click += delegate { Close(); };
            header.Children.Add(close);
            Grid.SetRow(header, 0);
            g.Children.Add(header);

            Body = new StackPanel();
            Body.Margin = new Thickness(18, 0, 18, 4);
            Grid.SetRow(Body, 1);
            g.Children.Add(Body);

            Footer = new StackPanel();
            Footer.Orientation = Orientation.Horizontal;
            Footer.HorizontalAlignment = HorizontalAlignment.Right;
            Footer.Margin = new Thickness(18, 14, 18, 16);
            Grid.SetRow(Footer, 2);
            g.Children.Add(Footer);

            card.Child = g;
            Content = card;

            PreviewKeyDown += delegate(object s, KeyEventArgs e)
            {
                if (e.Key == Key.Escape) { _confirmed = false; Close(); }
            };
            Opacity = 0;
            Loaded += delegate
            {
                BeginAnimation(OpacityProperty, new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(130)));
            };
        }

        public bool IsConfirmed { get { return _confirmed; } }

        public Button AddButton(string text, bool primary, bool danger, bool isDefault)
        {
            Button b = new Button();
            b.Style = (Style)Application.Current.Resources[primary ? "PrimaryButton" : "SecondaryButton"];
            b.Content = text;
            b.MinWidth = 88;
            b.Height = 34;
            b.Margin = new Thickness(8, 0, 0, 0);
            b.IsDefault = isDefault;
            if (danger)
            {
                Ui.Background(b, "DangerBrush");
                Ui.BorderBrush(b, "DangerBrush");
                b.Foreground = Brushes.White;
            }
            Footer.Children.Add(b);
            return b;
        }

        public void Confirm() { _confirmed = true; Close(); }

        /// <summary>一行「文字 + 开关」，用于对话框里的可选项。</summary>
        public ToggleButton AddToggle(string text, bool value)
        {
            Grid row = new Grid();
            row.Margin = new Thickness(0, 10, 0, 2);

            TextBlock label = new TextBlock();
            label.Text = text;
            label.FontSize = 13;
            label.VerticalAlignment = VerticalAlignment.Center;
            label.TextWrapping = TextWrapping.Wrap;
            label.Margin = new Thickness(0, 0, 12, 0);
            Ui.Foreground(label, "TextPrimaryBrush");
            row.Children.Add(label);

            ToggleButton toggle = new ToggleButton();
            toggle.Style = (Style)Application.Current.Resources["ToggleSwitch"];
            toggle.IsChecked = value;
            toggle.HorizontalAlignment = HorizontalAlignment.Right;
            toggle.VerticalAlignment = VerticalAlignment.Center;
            row.Children.Add(toggle);

            Body.Children.Add(row);
            return toggle;
        }

        public TextBox AddField(string label, string value, bool multiline, double height)
        {
            AddLabel(label);
            TextBox tb = new TextBox();
            tb.Text = value ?? "";
            tb.AcceptsReturn = multiline;
            tb.TextWrapping = multiline ? TextWrapping.Wrap : TextWrapping.NoWrap;
            tb.VerticalContentAlignment = multiline ? VerticalAlignment.Top : VerticalAlignment.Center;
            tb.VerticalScrollBarVisibility = multiline ? ScrollBarVisibility.Auto : ScrollBarVisibility.Disabled;
            if (multiline) { tb.MinHeight = height; tb.MaxHeight = height * 2; }
            else tb.Height = 34;
            tb.Padding = new Thickness(10, 7, 10, 7);
            Body.Children.Add(tb);
            return tb;
        }

        public TextBlock AddLabel(string text)
        {
            TextBlock lb = new TextBlock();
            lb.Text = text;
            lb.FontSize = 12.5;
            lb.TextWrapping = TextWrapping.Wrap;
            lb.LineHeight = 19;
            Ui.Foreground(lb, "TextSecondaryBrush");
            lb.Margin = new Thickness(0, Body.Children.Count == 0 ? 2 : 12, 0, 6);
            Body.Children.Add(lb);
            return lb;
        }

        public void AddHint(string text)
        {
            TextBlock tb = new TextBlock();
            tb.Text = text;
            tb.FontSize = 11.5;
            tb.TextWrapping = TextWrapping.Wrap;
            Ui.Foreground(tb, "TextTertiaryBrush");
            tb.Margin = new Thickness(0, 8, 0, 0);
            Body.Children.Add(tb);
        }
    }

    public static class Dialogs
    {
        public static bool Confirm(Window owner, string title, string message, string okText, bool danger)
        {
            ModalWindow w = new ModalWindow(title, 420);
            TextBlock t = new TextBlock();
            t.Text = message;
            t.TextWrapping = TextWrapping.Wrap;
            Ui.Foreground(t, "TextSecondaryBrush");
            t.Margin = new Thickness(0, 4, 0, 0);
            w.Body.Children.Add(t);

            Button cancel = w.AddButton(Loc.T("Common.Cancel"), false, false, false);
            cancel.Click += delegate { w.Close(); };
            Button ok = w.AddButton(okText, !danger, danger, true);
            ok.Click += delegate { w.Confirm(); };

            w.Owner = owner;
            w.ShowDialog();
            return w.IsConfirmed;
        }

        public static string[] EditTexts(Window owner, string title, string[] labels, string[] values, bool[] multiline)
        {
            ModalWindow w = new ModalWindow(title, 470);
            TextBox[] boxes = new TextBox[labels.Length];
            for (int i = 0; i < labels.Length; i++)
                boxes[i] = w.AddField(labels[i], values[i], multiline[i], 84);

            Button cancel = w.AddButton(Loc.T("Common.Cancel"), false, false, false);
            cancel.Click += delegate { w.Close(); };
            Button ok = w.AddButton(Loc.T("Common.Save"), true, false, true);
            ok.Click += delegate { w.Confirm(); };

            w.Owner = owner;
            w.ShowDialog();
            if (!w.IsConfirmed) return null;
            string[] result = new string[boxes.Length];
            for (int i = 0; i < boxes.Length; i++) result[i] = boxes[i].Text;
            return result;
        }

        /// <summary>Read-only viewer for a long text (double click on a bubble).</summary>
        /// <summary>
        /// 关闭窗口时的三选一：归入通知栏 / 退出程序，并可勾选「记住我的选择」。
        /// 返回 "tray"/"exit"；返回 null 表示用户取消了关闭（Esc 或右上角 ✕）。
        /// </summary>
        public static string CloseChoice(Window owner)
        {
            string result = null;

            ModalWindow w = new ModalWindow(Loc.T("Close.Title"), 470);
            if (owner != null) w.Owner = owner;
            w.AddLabel(Loc.T("Close.Body"));
            w.AddHint(Loc.T("Close.Hint"));

            Button tray = w.AddButton(Loc.T("Close.ToTray"), true, false, true);
            Button quit = w.AddButton(Loc.T("Close.Exit"), false, true, false);

            tray.Click += delegate { result = "tray"; w.Close(); };
            quit.Click += delegate { result = "exit"; w.Close(); };

            w.ShowDialog();
            return result;
        }
        public static void Text(Window owner, string title, string body)
        {
            ModalWindow w = new ModalWindow(title, 560);
            TextBox box = w.AddField("", body == null ? "" : body, true, 260);
            box.IsReadOnly = true;
            box.Background = Brushes.Transparent;
            box.BorderThickness = new Thickness(0);
            box.TextWrapping = TextWrapping.Wrap;
            box.VerticalScrollBarVisibility = ScrollBarVisibility.Auto;
            w.AddButton(Loc.T("Common.Close"), false, false, true);
            w.ShowDialog();
        }

        public static SmsDraft NewMessage(Window owner)
        {
            return NewMessage(owner, "", "");
        }

        public static SmsDraft NewMessage(Window owner, string to, string text)
        {
            ModalWindow w = new ModalWindow(Loc.T("Nav.NewMessage"), 480);
            TextBox number = w.AddField(Loc.T("Msg.Recipient"), to == null ? "" : to, false, 0);

            ListBox suggest = new ListBox();
            suggest.DisplayMemberPath = "Display";
            suggest.Focusable = false;
            suggest.IsTabStop = false;
            suggest.MaxHeight = 132;
            suggest.Margin = new Thickness(0, 6, 0, 0);
            suggest.Background = Brushes.Transparent;
            suggest.BorderThickness = new Thickness(0);
            suggest.Visibility = Visibility.Collapsed;
            w.Body.Children.Add(suggest);

            TextBox bodyBox = w.AddField(Loc.T("Msg.Body"), "", true, 92);

            number.TextChanged += delegate
            {
                string q = (number.Text ?? "").Trim();
                List<Contact> hits = new List<Contact>();
                if (q.Length > 0)
                {
                    foreach (Contact c in Store.Current.Contacts)
                    {
                        if (c.Name.ToLowerInvariant().Contains(q.ToLowerInvariant()) || (c.Number ?? "").Contains(q))
                            hits.Add(c);
                    }
                }
                suggest.ItemsSource = hits;
                suggest.Visibility = hits.Count > 0 ? Visibility.Visible : Visibility.Collapsed;
            };

            suggest.SelectionChanged += delegate
            {
                Contact c = suggest.SelectedItem as Contact;
                if (c != null)
                {
                    number.Text = c.Number;
                    number.CaretIndex = number.Text.Length;
                    suggest.Visibility = Visibility.Collapsed;
                    bodyBox.Focus();
                }
            };

            Button cancelBtn = w.AddButton(Loc.T("Common.Cancel"), false, false, false);
            cancelBtn.Click += delegate { w.Close(); };
            Button send = w.AddButton(Loc.T("Msg.Send"), true, false, true);
            send.Click += delegate
            {
                if (string.IsNullOrWhiteSpace(number.Text)) { number.Focus(); return; }
                w.Confirm();
            };
            w.Loaded += delegate { number.Focus(); };
            w.Body.Dispatcher.BeginInvoke(new Action(delegate { number.Focus(); }), System.Windows.Threading.DispatcherPriority.Input);
            w.Owner = owner;
            w.ShowDialog();
            if (!w.IsConfirmed) return null;

            SmsDraft d = new SmsDraft();
            d.Number = number.Text.Trim();
            d.Body = bodyBox.Text.Trim();
            Contact found = Store.Current.FindContact(d.Number);
            if (found != null) d.Name = found.Name;
            return d;
        }
    }
}
