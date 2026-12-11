using System;
using System.IO;
using System.Reflection;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;
using Drawing = System.Drawing;
using WinForms = System.Windows.Forms;

namespace MbnSmsNext
{
public sealed class TrayIcon : IDisposable
    {
        private readonly WinForms.NotifyIcon _ni;
        private readonly Drawing.Icon _normal;
        private Drawing.Icon _alert;
        private DispatcherTimer _flash;
        private int _flashCount;
        private bool _alertShown;

        /// <summary>托盘图标颜色跟随主题：深色底用亮蓝，浅色底用 Win11 蓝。</summary>
        private static Drawing.Color Accent()
        {
            return Theme.IsDark ? AppIcon.Dark : AppIcon.Light;
        }

        public event EventHandler Activated;
        public event EventHandler MenuRequested;

        public TrayIcon(string title)
        {
            _normal = AppIcon.Render(Accent());
            _ni = new WinForms.NotifyIcon();
            _ni.Icon = _normal;
            _ni.Text = title.Length > 60 ? title.Substring(0, 60) : title;
            _ni.Visible = false;
            _ni.MouseDoubleClick += delegate { if (Activated != null) Activated(this, EventArgs.Empty); };
            _ni.MouseUp += delegate(object s, WinForms.MouseEventArgs e)
            {
                if (e.Button == WinForms.MouseButtons.Right && MenuRequested != null) MenuRequested(this, EventArgs.Empty);
            };
        }

        public void Show() { _ni.Visible = true; }

        public void UpdateTooltip(string text)
        {
            if (text == null) return;
            _ni.Text = text.Length > 60 ? text.Substring(0, 60) : text;
        }

        /// <summary>Windows notification balloon; silently ignored when notifications are off.</summary>
        public void ShowBalloon(string title, string text)
        {
            try
            {
                _ni.BalloonTipTitle = title == null ? "" : title;
                _ni.BalloonTipText = text == null ? "" : text;
                _ni.BalloonTipIcon = WinForms.ToolTipIcon.Info;
                _ni.ShowBalloonTip(6000);
            }
            catch (Exception ex)
            {
                Log.Warn("托盘气泡失败: " + ex.Message);
            }
        }

        public void Flash()
        {
            try
            {
                if (_alert == null) _alert = AppIcon.RenderBadge(Accent());
                _flashCount = 0;
                if (_flash == null)
                {
                    _flash = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(520) };
                    _flash.Tick += delegate
                    {
                        _flashCount++;
                        _alertShown = !_alertShown;
                        _ni.Icon = _alertShown ? _alert : _normal;
                        // 一直闪到用户看消息为止，最多 2 分钟，避免长期占用视觉
                        if (_flashCount > 230) StopFlash();
                    };
                }
                _flash.Stop();
                _flash.Start();
                Log.Info("托盘图标开始闪烁");
            }
            catch (Exception ex) { Log.Warn("托盘闪烁失败: " + ex.Message); }
        }

        /// <summary>停止闪烁并恢复普通图标。</summary>
        public void StopFlash()
        {
            try
            {
                if (_flashCount > 0) Log.Info("托盘图标停止闪烁");
                if (_flash != null) _flash.Stop();
                _flashCount = 0;
                _alertShown = false;
                _ni.Icon = _normal;
            }
            catch { }
        }

        public void Dispose()
        {
            try
            {
                if (_flash != null) _flash.Stop();
                _ni.Visible = false;
                _ni.Dispose();
            }
            catch { }
        }
    }

    public static class TrayMenu
    {
        private static Window _win;
        private static DateTime _openedAt;

        public static void Show(Shell shell)
        {
            if (_win != null) { _win.Close(); return; }

            Window w = new Window();
            w.WindowStyle = WindowStyle.None;
            w.AllowsTransparency = true;
            w.Background = System.Windows.Media.Brushes.Transparent;
            w.ShowInTaskbar = false;
            w.Topmost = true;
            w.ShowActivated = true;
            w.SizeToContent = SizeToContent.WidthAndHeight;
            w.ResizeMode = ResizeMode.NoResize;

            Border card = new Border();
            card.Style = (Style)Application.Current.Resources["Card"];
            card.Padding = new Thickness(6);
            card.MinWidth = 210;
            card.Effect = new System.Windows.Media.Effects.DropShadowEffect
            {
                BlurRadius = 18, ShadowDepth = 2, Direction = 270, Opacity = 0.3, Color = System.Windows.Media.Colors.Black
            };

            StackPanel sp = new StackPanel();
            sp.Children.Add(MenuItem("\uE80F", Loc.T("Tray.Show"), delegate { shell.ShowFromTray(); Close(); }));
            sp.Children.Add(MenuItem("\uE70F", Loc.T("Nav.NewMessage"), delegate { shell.ShowFromTray(); shell.OpenNewMessage(); Close(); }));
            sp.Children.Add(MenuItem("\uE8A1", Loc.T("Msg.MarkAllRead"), delegate { Store.Current.MarkAllRead(); shell.UpdateBadges(); Close(); }));
            bool soundOn = Store.Current.Settings.NotifySound;
            sp.Children.Add(MenuItem(soundOn ? "\uE767" : "\uE74F",
                Loc.T(soundOn ? "Tray.MuteSound" : "Tray.UnmuteSound"),
                delegate
                {
                    Store.Current.Settings.NotifySound = !soundOn;
                    Store.Current.SaveNow();
                    shell.Toast(Loc.T("Settings.Title"),
                        Loc.T(!soundOn ? "Tray.MutedToast" : "Tray.UnmutedToast"), DialogKind.Success);
                    shell.RefreshSoundSetting();
                    Close();
                }));
            sp.Children.Add(new Border
            {
                Height = 1,
                Margin = new Thickness(8, 5, 8, 5),
                Background = Ui.Res("DividerBrush")
            });
            sp.Children.Add(MenuItem("\uE8BB", Loc.T("Tray.Exit"), delegate { Close(); shell.ExitApp(); }));
            card.Child = sp;
            w.Content = card;

            w.Deactivated += delegate { Close(); };
            w.Loaded += delegate
            {
                // 尺寸要到布局完成后才有效（SizeToContent 时 Width/Height 仍是 NaN），
                // 鼠标位置是物理像素而 Window.Left/Top 是 DIP，必须按当前 DPI 换算。
                w.UpdateLayout();
                double width = w.ActualWidth > 1 ? w.ActualWidth : 230;
                double height = w.ActualHeight > 1 ? w.ActualHeight : 200;

                Drawing.Point cursor = WinForms.Cursor.Position;
                DpiScale dpi = VisualTreeHelper.GetDpi(w);
                double scaleX = dpi.DpiScaleX > 0.01 ? dpi.DpiScaleX : 1.0;
                double scaleY = dpi.DpiScaleY > 0.01 ? dpi.DpiScaleY : 1.0;
                double mouseX = cursor.X / scaleX;
                double mouseY = cursor.Y / scaleY;

                Rect work = SystemParameters.WorkArea;
                double left = mouseX - width - 8;
                if (left < work.Left) left = mouseX + 8;
                if (left + width > work.Right) left = work.Right - width;
                if (left < work.Left) left = work.Left;

                double top = mouseY - height - 8;
                if (top < work.Top) top = mouseY + 8;
                if (top + height > work.Bottom) top = work.Bottom - height;
                if (top < work.Top) top = work.Top;

                Log.Info("托盘菜单位置: cursor=" + cursor.X + "," + cursor.Y + " dpi=" + scaleX.ToString("0.##") + "," + scaleY.ToString("0.##") + " size=" + width.ToString("0.#") + "x" + height.ToString("0.#") + " -> " + left.ToString("0.#") + "," + top.ToString("0.#"));
                w.Left = left;
                w.Top = top;
                w.Activate();
            };

            _win = w;
            _openedAt = DateTime.Now;
            w.Show();
        }

        private static void Close()
        {
            if (_win == null) return;
            Window w = _win;
            _win = null;
            try { w.Close(); } catch { }
        }

        private static Button MenuItem(string glyph, string text, Action click)
        {
            Button b = new Button();
            b.Style = (Style)Application.Current.Resources["SubtleButton"];
            b.HorizontalContentAlignment = HorizontalAlignment.Left;
            b.HorizontalAlignment = HorizontalAlignment.Stretch;
            b.Height = 34;
            b.Padding = new Thickness(10, 0, 12, 0);
            b.FontSize = 13;
            b.Content = BuildRow(glyph, text);
            b.Click += delegate { try { click(); } catch (Exception ex) { Log.Error("菜单操作失败", ex); } };
            return b;
        }

        private static object BuildRow(string glyph, string text)
        {
            Grid g = new Grid();
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(24) });
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            TextBlock ic = new TextBlock();
            ic.Text = glyph;
            ic.FontFamily = (System.Windows.Media.FontFamily)Application.Current.Resources["IconFont"];
            ic.FontSize = 14;
            ic.VerticalAlignment = VerticalAlignment.Center;
            Ui.Foreground(ic, "TextSecondaryBrush");
            Grid.SetColumn(ic, 0);
            g.Children.Add(ic);
            TextBlock tx = new TextBlock();
            tx.Text = text;
            tx.FontSize = 13;
            Ui.Foreground(tx, "TextPrimaryBrush");
            tx.VerticalAlignment = VerticalAlignment.Center;
            Grid.SetColumn(tx, 1);
            g.Children.Add(tx);
            return g;
        }
    }
}
