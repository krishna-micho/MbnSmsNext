using System;
using System.IO;
using System.Text;

namespace MbnSmsNext
{
    public static class AppEnv
    {
        public const string AppName = "MbnSms Next";
        public const string Version = "2.0.10";
        public const string AppId = "MbnSmsNext";

        public static string BaseDir
        {
            get { return AppDomain.CurrentDomain.BaseDirectory.TrimEnd('\\'); }
        }

        public static string DataDir
        {
            get
            {
                string dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), AppId);
                Directory.CreateDirectory(dir);
                return dir;
            }
        }

        public static string DataFile { get { return Path.Combine(DataDir, "data.json"); } }

        public static string LogDir
        {
            get
            {
                string dir = Path.Combine(DataDir, "logs");
                Directory.CreateDirectory(dir);
                return dir;
            }
        }

        public static bool IsWindows11 { get { return Environment.OSVersion.Version.Build >= 22000; } }

        public static void OpenInExplorer(string path)
        {
            try { System.Diagnostics.Process.Start("explorer.exe", "\"" + path + "\""); }
            catch (Exception ex) { Log.Warn("打开资源管理器失败: " + ex.Message); }
        }
    }

    public static class Log
    {
        private static readonly object Gate = new object();

        /// <summary>诊断模式：为 true 时日志记录完整号码与短信正文。</summary>
        public static bool Verbose;

        /// <summary>号码脱敏：诊断关闭时只保留首尾，避免日志泄漏他人号码。</summary>
        public static string Num(string value)
        {
            if (Verbose || string.IsNullOrEmpty(value)) return value;
            string digits = value.Trim();
            if (digits.Length <= 5) return "***";
            return digits.Substring(0, 3) + new string('*', Math.Max(3, digits.Length - 6)) + digits.Substring(digits.Length - 3);
        }

        /// <summary>正文脱敏：诊断关闭时只记录长度。</summary>
        public static string Body(string body)
        {
            if (Verbose) return Ui.Trim(body, 60);
            int n = string.IsNullOrEmpty(body) ? 0 : body.Length;
            return "<" + n + " 字>";
        }

        public static void Info(string msg) { Write("INFO", msg); }
        public static void Warn(string msg) { Write("WARN", msg); }
        public static void Error(string msg) { Write("ERROR", msg); }
        public static void Error(string msg, Exception ex)
        {
            Write("ERROR", msg + Environment.NewLine + (ex == null ? "" : ex.ToString()));
        }

        private static void Write(string level, string msg)
        {
            try
            {
                lock (Gate)
                {
                    string file = Path.Combine(AppEnv.LogDir, "app.log");
                    if (File.Exists(file) && new FileInfo(file).Length > 2 * 1024 * 1024)
                        File.Copy(file, file + ".1", true);
                    File.AppendAllText(file,
                        string.Format(System.Globalization.CultureInfo.InvariantCulture, "{0:yyyy-MM-dd HH:mm:ss.fff} [{1}] {2}{3}", DateTime.Now, level, msg, Environment.NewLine),
                        new UTF8Encoding(false));
                }
            }
            catch { /* logging must never break the app */ }
            System.Diagnostics.Debug.WriteLine(level + " " + msg);
        }
    }
}
