using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Effects;
using System.Windows.Threading;

namespace MbnSmsNext
{
    /// <summary>
    /// 屏幕右下角的通知卡片。
    /// - 同一会话（同一号码）连发多条时合并成一张，显示「共 N 条新消息」；
    /// - 不同会话最多同时显示 4 张，自下而上堆叠，超出的排队；
    /// - 位置用 SetWindowPos 以物理像素贴住任务栏工作区，避免 WPF 的 DIP/像素混算。
    /// </summary>
    public static class NotifyCenter
    {
        private const int MaxVisible = 4;
        private const double CardWidth = 336;
        private const double Gap = 8;
        private const double Margin = 14;
        private const int LifeMs = 6500;

        private static readonly List<NotifyCard> _visible = new List<NotifyCard>();
        private static readonly Queue<NotifyItem> _queue = new Queue<NotifyItem>();

        internal sealed class NotifyItem
        {
            public string Key;
            public string Title;
            public string Body;
            public Action Activated;
        }

        public static bool Enabled = true;

        public static void Show(string key, string title, string body, Action activated)
        {
            if (!Enabled) return;
            if (string.IsNullOrEmpty(key)) key = title;

            // 已经有同一会话的卡片 → 合并，不再新开一张
            foreach (NotifyCard c in _visible)
            {
                if (c.Key == key)
                {
                    c.Merge(body, activated);
                    _visible.Remove(c);
                    _visible.Add(c);   // 挪到末尾 = 最新的贴着任务栏
                    Reflow();
                    return;
                }
            }
            if (_queue.Count > 0)
            {
                // 队列里已有同一会话的，就近合并，避免解冻后又冒出一张
                foreach (NotifyItem it in _queue)
                {
                    if (it.Key == key) { it.Body = body; it.Activated = activated; return; }
                }
            }

            NotifyItem item = new NotifyItem();
            item.Key = key;
            item.Title = title;
            item.Body = body;
            item.Activated = activated;

            if (_visible.Count >= MaxVisible)
            {
                _queue.Enqueue(item);
                while (_queue.Count > 20) { NotifyItem dropped = _queue.Dequeue(); if (dropped.Key == key) break; }
                return;
            }
            Pop(item);
        }

        private static void Pop(NotifyItem item)
        {
            try
            {
                NotifyCard card = new NotifyCard(item, delegate(NotifyCard c) { OnClosed(c); });
                _visible.Add(card);
                card.ShowCard();
                Reflow();
            }
            catch (Exception ex)
            {
                Log.Warn("显示通知卡片失败: " + ex.Message);
            }
        }

        private static void OnClosed(NotifyCard card)
        {
            _visible.Remove(card);
            Reflow();
            if (_visible.Count < MaxVisible && _queue.Count > 0) Pop(_queue.Dequeue());
        }

        /// <summary>
        /// 自下而上排列，最新的一条贴着任务栏。全部用 DIP：SystemParameters.WorkArea 本身就是
        /// DIP（本机 PerMonitorV2 下 1536x920），再按物理像素去算会落在屏幕中间。
        /// </summary>
        private static void Reflow()
        {
            Rect work = SystemParameters.WorkArea;
            double bottom = work.Bottom - Margin;

            for (int i = _visible.Count - 1; i >= 0; i--)
            {
                NotifyCard card = _visible[i];
                card.UpdateLayout();
                double height = card.ActualHeight > 1 ? card.ActualHeight : 82;
                bottom -= height;
                card.Left = work.Right - Margin - CardWidth;
                card.Top = bottom;
                bottom -= Gap;
            }
        }
        private static void ReadScale(Window w, out double scaleX, out double scaleY)
        {
            scaleX = 1.0; scaleY = 1.0;
            try
            {
                DpiScale dpi = VisualTreeHelper.GetDpi(w);
                if (dpi.DpiScaleX > 0.01) scaleX = dpi.DpiScaleX;
                if (dpi.DpiScaleY > 0.01) scaleY = dpi.DpiScaleY;
            }
            catch { }
        }

        /// <summary>光标所在显示器的工作区（物理像素），任务栏在底部/侧边都自动扣除。</summary>
        private static RECT WorkArea(double scaleX, double scaleY)
        {
            try
            {
                POINT pt;
                GetCursorPos(out pt);
                IntPtr mon = MonitorFromPoint(pt, MONITOR_DEFAULTTONEAREST);
                MONITORINFO mi = new MONITORINFO();
                mi.cbSize = Marshal.SizeOf(typeof(MONITORINFO));
                if (mon != IntPtr.Zero && GetMonitorInfo(mon, ref mi)) return mi.rcWork;
            }
            catch { }

            Rect wa = SystemParameters.WorkArea;
            RECT fallback = new RECT();
            fallback.Left = (int)Math.Round(wa.Left * scaleX);
            fallback.Top = (int)Math.Round(wa.Top * scaleY);
            fallback.Right = (int)Math.Round(wa.Right * scaleX);
            fallback.Bottom = (int)Math.Round(wa.Bottom * scaleY);
            return fallback;
        }

        public static void Clear()
        {
            _queue.Clear();
            List<NotifyCard> copy = new List<NotifyCard>(_visible);
            foreach (NotifyCard c in copy) c.Dismiss(true);
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct POINT { public int X; public int Y; }

        [StructLayout(LayoutKind.Sequential)]
        private struct RECT { public int Left; public int Top; public int Right; public int Bottom; }

        [StructLayout(LayoutKind.Sequential)]
        private struct MONITORINFO
        {
            public int cbSize;
            public RECT rcMonitor;
            public RECT rcWork;
            public int dwFlags;
        }

        private const uint MONITOR_DEFAULTTONEAREST = 2;
        private const uint SWP_NOSIZE = 0x0001;
        private const uint SWP_NOZORDER = 0x0004;
        private const uint SWP_NOACTIVATE = 0x0010;
        private const uint SWP_NOSENDCHANGING = 0x0400;

        [DllImport("user32.dll")] private static extern bool GetCursorPos(out POINT p);
        [DllImport("user32.dll")] private static extern IntPtr MonitorFromPoint(POINT pt, uint flags);
        [DllImport("user32.dll")] private static extern bool GetMonitorInfo(IntPtr hMon, ref MONITORINFO mi);
        [DllImport("user32.dll")] private static extern bool SetWindowPos(IntPtr h, IntPtr after, int x, int y, int cx, int cy, uint flags);
    }

    internal sealed class NotifyCard : Window
    {
        private readonly Action<NotifyCard> _closed;
        private readonly DispatcherTimer _timer;
        private readonly TranslateTransform _offset = new TranslateTransform();
        private readonly string _title;
        private readonly TextBlock _titleBlock;
        private readonly TextBlock _bodyBlock;
        private string _lastBody;
        private Action _activated;
        private int _count = 1;
        private bool _closing;
        private bool _hover;
        private bool _placed;

        public string Key { get; private set; }

        public NotifyCard(NotifyCenter.NotifyItem item, Action<NotifyCard> closed)
        {
            Key = item.Key;
            _title = item.Title;
            _lastBody = item.Body;
            _activated = item.Activated;
            _closed = closed;

            WindowStyle = WindowStyle.None;
            AllowsTransparency = true;
            Background = null;
            ResizeMode = ResizeMode.NoResize;
            ShowInTaskbar = false;
            Topmost = true;
            ShowActivated = false;
            SizeToContent = SizeToContent.Height;
            Width = 336;
            FontFamily = (FontFamily)Application.Current.Resources["UiFont"];
            Cursor = Cursors.Hand;
            RenderTransform = _offset;

            Border root = new Border();
            root.CornerRadius = new CornerRadius(9);
            root.BorderThickness = new Thickness(1);
            root.Padding = new Thickness(13, 11, 11, 12);
            root.Effect = new DropShadowEffect { BlurRadius = 18, ShadowDepth = 2, Opacity = 0.32, Color = Colors.Black };
            Ui.Background(root, "CardBrush");
            Ui.BorderBrush(root, "CardBorderBrush");

            Grid grid = new Grid();
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            Border icon = new Border();
            icon.Width = 30;
            icon.Height = 30;
            icon.CornerRadius = new CornerRadius(8);
            icon.VerticalAlignment = VerticalAlignment.Top;
            icon.Margin = new Thickness(0, 1, 11, 0);
            Ui.Background(icon, "AccentSubtleBrush");
            TextBlock glyph = new TextBlock();
            glyph.Text = "\uE8BD";
            glyph.FontFamily = (FontFamily)Application.Current.Resources["IconFont"];
            glyph.FontSize = 14;
            glyph.HorizontalAlignment = HorizontalAlignment.Center;
            glyph.VerticalAlignment = VerticalAlignment.Center;
            Ui.Foreground(glyph, "AccentBrush");
            icon.Child = glyph;
            Grid.SetColumn(icon, 0);
            grid.Children.Add(icon);

            StackPanel text = new StackPanel();
            _titleBlock = new TextBlock();
            _titleBlock.Text = _title;
            _titleBlock.FontSize = 12.5;
            _titleBlock.FontWeight = FontWeights.SemiBold;
            _titleBlock.TextTrimming = TextTrimming.CharacterEllipsis;
            Ui.Foreground(_titleBlock, "TextPrimaryBrush");
            text.Children.Add(_titleBlock);

            _bodyBlock = new TextBlock();
            _bodyBlock.FontSize = 12;
            _bodyBlock.Margin = new Thickness(0, 3, 0, 0);
            _bodyBlock.TextWrapping = TextWrapping.Wrap;
            _bodyBlock.MaxHeight = 34;
            _bodyBlock.TextTrimming = TextTrimming.CharacterEllipsis;
            Ui.Foreground(_bodyBlock, "TextSecondaryBrush");
            text.Children.Add(_bodyBlock);
            Grid.SetColumn(text, 1);
            grid.Children.Add(text);

            TextBlock close = new TextBlock();
            close.Text = "\uE711";
            close.FontFamily = (FontFamily)Application.Current.Resources["IconFont"];
            close.FontSize = 10;
            close.Margin = new Thickness(8, 2, 0, 0);
            close.VerticalAlignment = VerticalAlignment.Top;
            close.Cursor = Cursors.Hand;
            close.Opacity = 0.55;
            Ui.Foreground(close, "TextTertiaryBrush");
            close.MouseLeftButtonUp += delegate(object s, MouseButtonEventArgs e)
            {
                e.Handled = true;
                Dismiss(false);
            };
            Grid.SetColumn(close, 2);
            grid.Children.Add(close);

            root.Child = grid;
            Content = root;

            ApplyTexts();

            MouseEnter += delegate { _hover = true; };
            MouseLeave += delegate { _hover = false; };
            MouseLeftButtonUp += delegate { OpenFromCard(); };

            _timer = new DispatcherTimer();
            _timer.Interval = TimeSpan.FromMilliseconds(6500);
            _timer.Tick += delegate
            {
                if (_hover) return;
                _timer.Stop();
                Dismiss(false);
            };

            Loaded += delegate
            {
                _placed = true;
                _timer.Start();
            };
        }

        private void ApplyTexts()
        {
            _titleBlock.Text = _title;
            _bodyBlock.Text = _count > 1
                ? Loc.F("Notify.Merged", _count, _lastBody)
                : _lastBody;
        }

        /// <summary>同一会话又来一条：计数 +1，正文换成最新那条。</summary>
        public void Merge(string body, Action activated)
        {
            _count++;
            _lastBody = body;
            if (activated != null) _activated = activated;
            ApplyTexts();
            _timer.Stop();
            _timer.Start();
            // 轻微弹一下，提示内容有更新
            DoubleAnimation bump = new DoubleAnimation(1.0, 0.55, TimeSpan.FromMilliseconds(110))
            { AutoReverse = true };
            BeginAnimation(OpacityProperty, bump);
        }

        public void ShowCard()
        {
            Opacity = 0;
            _offset.Y = 14;
            Show();
            BeginAnimation(OpacityProperty, new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(160)));
            _offset.BeginAnimation(TranslateTransform.YProperty,
                new DoubleAnimation(14, 0, TimeSpan.FromMilliseconds(190))
                { EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut } });
            _timer.Stop();
            _timer.Start();
        }

        public void Reposition(double left, double top)
        {
            if (!_placed) { Left = left; Top = top; }
        }

        private void OpenFromCard()
        {
            Action act = _activated;
            Dismiss(false);
            if (act != null)
            {
                try { act(); } catch (Exception ex) { Log.Warn("通知点击处理失败: " + ex.Message); }
            }
        }

        public void Dismiss(bool instant)
        {
            if (_closing) return;
            _closing = true;
            _timer.Stop();
            if (instant)
            {
                Close();
                if (_closed != null) _closed(this);
                return;
            }
            DoubleAnimation fade = new DoubleAnimation(Opacity, 0, TimeSpan.FromMilliseconds(140));
            fade.Completed += delegate
            {
                try { Close(); } catch { }
                if (_closed != null) _closed(this);
            };
            BeginAnimation(OpacityProperty, fade);
        }
    }
}
