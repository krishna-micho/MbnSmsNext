using System;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;

namespace MbnSmsNext
{
    /// <summary>
    /// Restores the DWM窗口动效（最小化/还原/最大化的系统动画）for our borderless window.
    /// WPF 的 WindowStyle=None 会让窗口丢掉 WS_CAPTION，DWM 于是把它当成无边框弹窗，
    /// 跳过系统的 minimize/restore/maximize 过渡动画。这里把标准边框位补回去
    /// （WindowChrome 的 WM_NCCALCSIZE 钩子仍会吃掉非客户区，视觉不变），
    /// 再显式清掉 DWMWA_TRANSITIONS_FORCEDISABLED，让 DWM 正常做过渡。
    /// </summary>
    internal static class NativeAnim
    {
        private const int GWL_STYLE = -16;
        private const int WS_CAPTION = 0x00C00000;
        private const int WS_THICKFRAME = 0x00040000;
        private const int WS_SYSMENU = 0x00080000;
        private const int WS_MINIMIZEBOX = 0x00020000;
        private const int WS_MAXIMIZEBOX = 0x00010000;

        private const int DWMWA_TRANSITIONS_FORCEDISABLED = 3;

        [DllImport("user32.dll", EntryPoint = "GetWindowLongPtrW", SetLastError = true)]
        private static extern IntPtr GetWindowLongPtr64(IntPtr hWnd, int nIndex);

        [DllImport("user32.dll", EntryPoint = "SetWindowLongPtrW", SetLastError = true)]
        private static extern IntPtr SetWindowLongPtr64(IntPtr hWnd, int nIndex, IntPtr dwNewLong);

        [DllImport("user32.dll", EntryPoint = "GetWindowLongW", SetLastError = true)]
        private static extern int GetWindowLong32(IntPtr hWnd, int nIndex);

        [DllImport("user32.dll", EntryPoint = "SetWindowLongW", SetLastError = true)]
        private static extern int SetWindowLong32(IntPtr hWnd, int nIndex, int dwNewLong);

        [DllImport("dwmapi.dll")]
        private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int value, int size);

        private static IntPtr GetStyle(IntPtr hWnd)
        {
            return IntPtr.Size == 8 ? GetWindowLongPtr64(hWnd, GWL_STYLE)
                                    : new IntPtr(GetWindowLong32(hWnd, GWL_STYLE));
        }

        private static void SetStyle(IntPtr hWnd, IntPtr value)
        {
            if (IntPtr.Size == 8) SetWindowLongPtr64(hWnd, GWL_STYLE, value);
            else SetWindowLong32(hWnd, GWL_STYLE, value.ToInt32());
        }

        public static void Enable(Window window)
        {
            if (window == null) return;
            IntPtr hWnd = new WindowInteropHelper(window).Handle;
            if (hWnd == IntPtr.Zero) return;

            try
            {
                long style = GetStyle(hWnd).ToInt64();
                long wanted = style | WS_CAPTION | WS_THICKFRAME | WS_SYSMENU | WS_MINIMIZEBOX | WS_MAXIMIZEBOX;
                if (wanted != style) SetStyle(hWnd, new IntPtr(wanted));
            }
            catch (Exception ex) { Log.Warn("启用窗口动效(样式)失败: " + ex.Message); }

            try
            {
                int allow = 0;
                DwmSetWindowAttribute(hWnd, DWMWA_TRANSITIONS_FORCEDISABLED, ref allow, sizeof(int));
            }
            catch (Exception ex) { Log.Warn("启用窗口动效(DWM)失败: " + ex.Message); }
        }
    }
}
