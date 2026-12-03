using System;
using System.IO;
using Microsoft.Win32;

namespace MbnSmsNext
{
    /// <summary>开机自启：写入 HKCU\...\Run，随用户登录启动并直接缩到托盘。</summary>
    public static class AutoStart
    {
        private const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
        private const string ValueName = "MbnSmsNext";

        public static string ExecutablePath
        {
            get
            {
                try
                {
                    string path = System.Reflection.Assembly.GetEntryAssembly() == null
                        ? null
                        : System.Reflection.Assembly.GetEntryAssembly().Location;
                    if (!string.IsNullOrEmpty(path) && File.Exists(path)) return path;
                }
                catch (Exception ex) { Log.Warn("读取程序路径失败: " + ex.Message); }

                string baseDir = AppDomain.CurrentDomain.BaseDirectory;
                string candidate = Path.Combine(baseDir, "MbnSmsNext.exe");
                return candidate;
            }
        }

        public static string Command
        {
            get { return "\"" + ExecutablePath + "\" --tray"; }
        }

        public static bool IsEnabled()
        {
            try
            {
                using (RegistryKey key = Registry.CurrentUser.OpenSubKey(RunKey, false))
                {
                    if (key == null) return false;
                    string value = key.GetValue(ValueName) as string;
                    if (string.IsNullOrEmpty(value)) return false;
                    return value.IndexOf(ExecutablePath, StringComparison.OrdinalIgnoreCase) >= 0;
                }
            }
            catch (Exception ex)
            {
                Log.Warn("读取开机自启动失败: " + ex.Message);
                return false;
            }
        }

        /// <summary>写入或删除自启动项，返回操作后是否处于启用状态。</summary>
        public static bool Set(bool enabled)
        {
            try
            {
                using (RegistryKey key = Registry.CurrentUser.CreateSubKey(RunKey))
                {
                    if (key == null) return IsEnabled();
                    if (enabled) key.SetValue(ValueName, Command, RegistryValueKind.String);
                    else if (key.GetValue(ValueName) != null) key.DeleteValue(ValueName, false);
                }
                Log.Info(enabled ? "已开启开机自启动: " + Command : "已关闭开机自启动");
            }
            catch (Exception ex)
            {
                Log.Error("设置开机自启动失败", ex);
            }
            return IsEnabled();
        }

        /// <summary>让注册表与设置里的开关保持一致。</summary>
        public static void Sync(bool enabled)
        {
            if (IsEnabled() != enabled) Set(enabled);
        }
    }
}
