using System;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;

namespace MbnSmsNext
{
    /// <summary>
    /// 无边框窗口（WindowStyle=None + WindowChrome）最大化时会按“屏幕 + 边框”算尺寸，
    /// 结果超出工作区、内容被裁切，系统动效也走形。这里接管 WM_GETMINMAXINFO，
    /// 把最大化尺寸严格夹到当前显示器的 rcWork（物理像素），
    /// 并同步最小跟踪尺寸，保证拖动缩放的下限与 XAML 的 MinWidth/MinHeight 一致。
    /// </summary>
    internal static class WindowFix
    {
        private const int WM_GETMINMAXINFO = 0x0024;
        private const uint MONITOR_DEFAULTTONEAREST = 2;

        [StructLayout(LayoutKind.Sequential)]
        private struct POINT { public int X; public int Y; }

        [StructLayout(LayoutKind.Sequential)]
        private struct MINMAXINFO
        {
            public POINT ptReserved;
            public POINT ptMaxSize;
            public POINT ptMaxPosition;
            public POINT ptMinTrackSize;
            public POINT ptMaxTrackSize;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct RECT { public int Left, Top, Right, Bottom; }

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        private struct MONITORINFO
        {
            public int cbSize;
            public RECT rcMonitor;
            public RECT rcWork;
            public uint dwFlags;
        }

        [DllImport("user32.dll")]
        private static extern IntPtr MonitorFromWindow(IntPtr hwnd, uint flags);

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern bool GetMonitorInfo(IntPtr monitor, ref MONITORINFO info);


        // 最大化时窗口会被系统按“工作区 + 边框厚度”放大，边缘被裁掉几像素；
        // 这里按真实差值给根视觉加内边距，保证内容正好落在工作区内。
        public static void ApplyMaximizePadding(Window window)
        {
            if (window == null || window.Content == null) return;
            FrameworkElement root = window.Content as FrameworkElement;
            if (root == null) return;

            if (window.WindowState != WindowState.Maximized)
            {
                Thickness cur = root.Margin;
                if (cur.Left != 0 || cur.Top != 0 || cur.Right != 0 || cur.Bottom != 0)
                    root.Margin = new Thickness(0);
                return;
            }

            try
            {
                IntPtr hwnd = new WindowInteropHelper(window).Handle;
                if (hwnd == IntPtr.Zero) return;

                RECT wr;
                if (!GetWindowRect(hwnd, out wr)) return;

                IntPtr monitor = MonitorFromWindow(hwnd, MONITOR_DEFAULTTONEAREST);
                MONITORINFO mi = new MONITORINFO();
                mi.cbSize = Marshal.SizeOf(typeof(MONITORINFO));
                if (monitor == IntPtr.Zero || !GetMonitorInfo(monitor, ref mi)) return;

                int padL = mi.rcWork.Left - wr.Left;
                int padT = mi.rcWork.Top - wr.Top;
                int padR = wr.Right - mi.rcWork.Right;
                int padB = wr.Bottom - mi.rcWork.Bottom;
                if (padL < 0) padL = 0;
                if (padT < 0) padT = 0;
                if (padR < 0) padR = 0;
                if (padB < 0) padB = 0;

                double scale = 1.0;
                HwndSource src = HwndSource.FromHwnd(hwnd);
                if (src != null && src.CompositionTarget != null)
                    scale = src.CompositionTarget.TransformToDevice.M11;
                if (scale <= 0) scale = 1.0;
                root.Margin = new Thickness(padL / scale, padT / scale, padR / scale, padB / scale);
            }
            catch (Exception ex) { Log.Warn("最大化内边距修正失败: " + ex.Message); }
        }

        [DllImport("user32.dll")]
        private static extern bool GetWindowRect(IntPtr hWnd, out RECT rect);

        private static void ApplyMaximizeBounds(IntPtr hwnd, IntPtr lParam, Window window)
        {
            MINMAXINFO mmi = (MINMAXINFO)Marshal.PtrToStructure(lParam, typeof(MINMAXINFO));

            IntPtr monitor = MonitorFromWindow(hwnd, MONITOR_DEFAULTTONEAREST);
            MONITORINFO mi = new MONITORINFO();
            mi.cbSize = Marshal.SizeOf(typeof(MONITORINFO));
            if (monitor != IntPtr.Zero && GetMonitorInfo(monitor, ref mi))
            {
                mmi.ptMaxPosition.X = mi.rcWork.Left - mi.rcMonitor.Left;
                mmi.ptMaxPosition.Y = mi.rcWork.Top - mi.rcMonitor.Top;
                mmi.ptMaxSize.X = mi.rcWork.Right - mi.rcWork.Left;
                mmi.ptMaxSize.Y = mi.rcWork.Bottom - mi.rcWork.Top;
            }

            // XAML 里的 MinWidth/MinHeight 是 DIP，这里换算成物理像素作为拖拽下限。
            double scale = 1.0;
            try
            {
                HwndSource src = HwndSource.FromHwnd(hwnd);
                if (src != null && src.CompositionTarget != null)
                    scale = src.CompositionTarget.TransformToDevice.M11;
            }
            catch { }
            int minW = (int)Math.Round(window.MinWidth * scale);
            int minH = (int)Math.Round(window.MinHeight * scale);
            if (minW > 0) mmi.ptMinTrackSize.X = minW;
            if (minH > 0) mmi.ptMinTrackSize.Y = minH;

            Marshal.StructureToPtr(mmi, lParam, false);
        }
    }
}
