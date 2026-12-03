using System;
using System.Runtime.InteropServices;
using System.Windows;

namespace MbnSmsNext
{
    /// <summary>
    /// 进程级 DPI 感知。清单里已经写了 PerMonitorV2，但 .NET Framework 在部分机器上
    /// 仍会回退到「不感知」，导致 GetMonitorInfo / GetCursorPos 返回被放大 125% 的假坐标，
    /// 通知卡片就会落在屏幕中间而不是右下角。这里在 Main 里显式再要一次，失败也无害。
    /// </summary>
    public static class Dpi
    {
        private const int PerMonitorV2 = -4;
        private const int PerMonitor = -3;
        private const int SystemAware = -2;

        [DllImport("user32.dll")]
        private static extern bool SetProcessDpiAwarenessContext(IntPtr value);

        [DllImport("user32.dll")]
        private static extern bool SetProcessDPIAware();

        [DllImport("user32.dll")]
        private static extern IntPtr GetThreadDpiAwarenessContext();

        [DllImport("user32.dll")]
        private static extern int GetAwarenessFromDpiAwarenessContext(IntPtr value);

        [DllImport("user32.dll")]
        private static extern uint GetDpiForWindow(IntPtr hwnd);

        /// <summary>返回被采纳的感知级别描述，供日志/诊断使用。</summary>
        public static string Enable()
        {
            string applied = "unknown";
            try
            {
                if (SetProcessDpiAwarenessContext(new IntPtr(PerMonitorV2))) applied = "PerMonitorV2";
                else if (SetProcessDpiAwarenessContext(new IntPtr(PerMonitor))) applied = "PerMonitor";
                else if (SetProcessDpiAwarenessContext(new IntPtr(SystemAware))) applied = "System";
                else if (SetProcessDPIAware()) applied = "System(legacy)";
                else applied = "unchanged(" + Current() + ")";
            }
            catch (Exception ex)
            {
                applied = "failed(" + ex.Message + ")";
            }
            return applied;
        }

        public static string Current()
        {
            try
            {
                int awareness = GetAwarenessFromDpiAwarenessContext(GetThreadDpiAwarenessContext());
                switch (awareness)
                {
                    case 0: return "unaware";
                    case 1: return "system";
                    case 2: return "per-monitor";
                    default: return "level" + awareness;
                }
            }
            catch { return "?"; }
        }

        public static uint WindowDpi(IntPtr hwnd)
        {
            try { return hwnd == IntPtr.Zero ? 0 : GetDpiForWindow(hwnd); }
            catch { return 0; }
        }

        /// <summary>诊断输出：把关键坐标系都打出来，方便一眼看出是否被虚拟化。</summary>
        public static string Describe()
        {
            string text = "dpi: awareness=" + Current();
            text += " workAreaDIP=" + SystemParameters.WorkArea;
            try
            {
                POINT cursor;
                if (GetCursorPos(out cursor)) text += " cursor=" + cursor.X + "," + cursor.Y;
                IntPtr monitor = MonitorFromPoint(cursor, 2 /*NEAREST*/);
                MONITORINFO info = new MONITORINFO();
                info.cbSize = Marshal.SizeOf(typeof(MONITORINFO));
                if (GetMonitorInfo(monitor, ref info))
                    text += " monitorPx=" + info.rcMonitor.Right + "x" + info.rcMonitor.Bottom
                          + " workPx=" + info.rcWork.Right + "x" + info.rcWork.Bottom;
            }
            catch { }
            return text;
        }

        [DllImport("user32.dll")]
        private static extern bool GetCursorPos(out POINT point);

        [DllImport("user32.dll")]
        private static extern IntPtr MonitorFromPoint(POINT point, uint flags);

        [DllImport("user32.dll")]
        private static extern bool GetMonitorInfo(IntPtr monitor, ref MONITORINFO info);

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
    }
}
