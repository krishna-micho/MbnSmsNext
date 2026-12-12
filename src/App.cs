using System;
using System.Threading;
using System.Windows;
using System.Windows.Threading;
using Microsoft.Win32;

namespace MbnSmsNext
{
    public static class Program
    {
        public const string MutexName = "MbnSmsNext.SingleInstance";
        public const string EventName = "MbnSmsNext.ShowWindow";
        public static int TestNotify;
        public static string StartPage = "";
        public static int TestMerge;

        public static string ParseString(string[] args, string flag)
        {
            if (args == null) return "";
            int index = Array.IndexOf(args, flag);
            if (index < 0 || index + 1 >= args.Length) return "";
            return args[index + 1];
        }

        private static int ParseCount(string[] args, string flag)
        {
            if (args == null) return 0;
            int index = Array.IndexOf(args, flag);
            if (index < 0 || index + 1 >= args.Length) return 0;
            int value;
            return int.TryParse(args[index + 1], out value) ? value : 0;
        }

        [STAThread]
        public static void Main(string[] args)
        {
            Log.Info("DPI 感知: " + Dpi.Enable() + " / 实际=" + Dpi.Current());
            App.StartHidden = args != null && Array.IndexOf(args, "--tray") >= 0;
#if DEBUG
            App.StartHidden = App.StartHidden || Array.IndexOf(args, "--menu") >= 0 || Array.IndexOf(args, "--test-notify") >= 0;
#endif
            App.ShowTrayMenu = args != null && Array.IndexOf(args, "--menu") >= 0;
            Program.TestNotify = ParseCount(args, "--test-notify");
            Program.TestMerge = args != null && Array.IndexOf(args, "--merge") >= 0 ? 1 : 0;
        Program.StartPage = ParseString(args, "--page");

            if (args != null && args.Length >= 2 && args[0] == "--autostart")
            {
                bool on = string.Equals(args[1], "on", StringComparison.OrdinalIgnoreCase);
                bool now = AutoStart.Set(on);
                Console.WriteLine(now ? "autostart=on" : "autostart=off");
                Console.WriteLine("command=" + AutoStart.Command);
                Environment.Exit(now == on ? 0 : 3);
                return;
            }

            if (args != null && args.Length >= 3 && args[0] == "--send")
            {
                int code = Cli.Send(args[1], args[2]);
                Environment.Exit(code);
                return;
            }

#if DEBUG
            if (args != null && Array.IndexOf(args, "--smsdump") >= 0)
            {
                Cli.DumpSms(30);
                Environment.Exit(0);
                return;
            }
            if (args != null && args.Length >= 2 && args[0] == "--tray-icon")
            {                // 调试图标：把托盘“普通”和“有未读”两帧导出，方便确认闪烁效果
                try
                {
                    System.Drawing.Color accent = System.Drawing.Color.FromArgb(0x00, 0x67, 0xC0);
                    using (System.Drawing.Icon normal = AppIcon.Render(accent))
                    using (System.Drawing.Icon alert = AppIcon.RenderBadge(accent))
                    {
                        normal.ToBitmap().Save(args[1] + "\\tray-normal.png", System.Drawing.Imaging.ImageFormat.Png);
                        alert.ToBitmap().Save(args[1] + "\\tray-alert.png", System.Drawing.Imaging.ImageFormat.Png);
                    }
                    Console.WriteLine("tray icons -> " + args[1]);
                }
                catch (Exception ex) { Console.WriteLine("fail: " + ex.Message); }
                Environment.Exit(0);
                return;
            }

            if (args != null && args.Length >= 1 && args[0] == "--dpi")
            {
                Console.WriteLine(Dpi.Describe());
                Environment.Exit(0);
                return;
            }

            if (args != null && args.Length >= 2 && args[0] == "--write-icon")
            {
                // 用同一份画法生成 app.ico（窗口、任务栏、托盘三处图标保持一致）
                try
                {
                    AppIcon.WriteIco(args[1], AppIcon.Light, null);
                    Console.WriteLine("icon -> " + args[1]);
                }
                catch (Exception ex) { Console.WriteLine("fail: " + ex.Message); }
                Environment.Exit(0);
                return;
            }
#endif

            bool created;
            using (Mutex mutex = new Mutex(true, MutexName, out created))
            {
                if (!created)
                {
                    // ask the running instance to come to front, then exit
                    try
                    {
                        EventWaitHandle ev = EventWaitHandle.OpenExisting(EventName);
                        ev.Set();
                    }
                    catch { }
                    return;
                }

                App app = new App();
                app.Run();
                GC.KeepAlive(mutex);
            }
        }
    }

    /// <summary>Headless helpers so the SMS stack can be exercised from a script.</summary>
    public static class Cli
    {
        public static int DumpSms(int max)
        {
            WinSmsProvider p = WinSmsProvider.TryStart();
            if (p == null)
            {
                Console.WriteLine("no sms device");
                return 2;
            }
            string dump = p.DumpStore(max);
            Console.WriteLine(dump);
            return 0;
        }
        public static int Send(string number, string body)
        {
            Log.Info("CLI 发送: " + Log.Num(number) + " :: " + Log.Body(body));
            WinSmsProvider p = WinSmsProvider.TryStart();
            if (p == null)
            {
                Console.WriteLine("no sms device");
                return 2;
            }
            DeviceInfo info = null;
            p.TryGetDevice(out info);
            if (info != null) Console.WriteLine("device: " + info.Number + " " + info.OperatorName);
            SmsMessage msg = new SmsMessage();
            msg.Body = body;
            msg.Status = "sending";
            bool accepted = p.TrySend(number, body, msg);
            Console.WriteLine("queued=" + accepted);
            for (int i = 0; i < 40; i++)
            {
                System.Threading.Thread.Sleep(250);
                if (msg.Status != null && msg.Status != "sending") break;
            }
            Console.WriteLine("status=" + msg.Status);
            return msg.Status == "sent" ? 0 : 1;
        }
    }

    public class App : Application
    {
        public static Shell MainShell;
        /// <summary>--tray 启动：直接驻留托盘，不弹主窗口。</summary>
        public static bool StartHidden;
        /// <summary>调试：启动后直接在鼠标位置弹出托盘菜单（用于验证菜单位置）。</summary>
        public static bool ShowTrayMenu;

        protected override void OnStartup(StartupEventArgs e)
        {
            base.OnStartup(e);
            Log.Info("启动 " + AppEnv.AppName + " " + AppEnv.Version + " / " + Environment.OSVersion.VersionString);

            DispatcherUnhandledException += OnDispatcherException;
            AppDomain.CurrentDomain.UnhandledException += delegate(object s, UnhandledExceptionEventArgs a)
            {
                Log.Error("未处理异常", a.ExceptionObject as Exception);
            };

            ShutdownMode = ShutdownMode.OnExplicitShutdown;

            try
            {
                Resources["Loc"] = Loc.Current;
                Ui.Init();
                Store.Current.Load();
            Store.Current.MergeDuplicateThreads();
            Log.Verbose = Store.Current.Settings.LogVerbose;
                Loc.Current.SetLanguage(Store.Current.Settings.Language);
                Theme.Apply(Store.Current.Settings);

                SystemEvents.UserPreferenceChanged += delegate(object s, UserPreferenceChangedEventArgs a)
                {
                    if (a.Category == UserPreferenceCategory.General && Store.Current.Settings.Theme == "System")
                        Dispatcher.BeginInvoke(new Action(delegate { Theme.Apply(Store.Current.Settings); if (MainShell != null) MainShell.OnThemeOrLanguageChanged(); }));
                };

                MainShell = new Shell();
                if (!StartHidden) MainShell.Show();
                // 以注册表真实状态为准：用户或安装脚本建过的自启项不会被静默删掉
                Store.Current.Settings.AutoStart = AutoStart.IsEnabled();

                if (Program.TestNotify > 0)
                {
                    // 演练真实路径：托盘图标闪烁 + 右下角通知 + 点击回到窗口
                    MainShell.StartTrayFlash();
                    for (int i = 0; i < Program.TestNotify; i++)
                    {
                        // TestMerge=1 时全部用同一个 key，用来验证「按会话合并」
                        string key = Program.TestMerge == 1 ? "test-merge" : "t" + i;
                        Toasts.Show(key, Loc.F("Notify.TestSender", i + 1),
                            Loc.F("Notify.TestBody", i + 1),
                            delegate { MainShell.ShowFromTray(); });
                    }
                }

                if (ShowTrayMenu)
                {
                    Dispatcher.BeginInvoke(new Action(delegate { TrayMenu.Show(MainShell); }));
                }

#if DEBUG
                string[] cmd = Environment.GetCommandLineArgs();
                if (Array.IndexOf(cmd, "--ui-hover") >= 0 || Array.IndexOf(cmd, "--ui-hover-l") >= 0
                    || Array.IndexOf(cmd, "--ui-select") >= 0)
                {
                    bool hoverLeft = Array.IndexOf(cmd, "--ui-hover-l") >= 0;
                    bool select = Array.IndexOf(cmd, "--ui-select") >= 0;
                    Dispatcher.BeginInvoke(new Action(delegate
                    {
                        MainShell.SelectPage("messages");
                        if (select) { MainShell.Messages.DebugSelectMode(2); }
                        else { MainShell.Messages.DebugHoverFirst(hoverLeft); }
                    }), DispatcherPriority.Loaded);
                }
#endif

                System.Threading.Thread listener = new System.Threading.Thread(ListenForSecondInstance);
                listener.IsBackground = true;
                listener.Name = "single-instance-listener";
                listener.Start();
            }
            catch (Exception ex)
            {
                Log.Error("启动失败", ex);
                MessageBox.Show("启动失败：" + ex.Message + Environment.NewLine + Environment.NewLine +
                                "日志: " + AppEnv.LogDir, AppEnv.AppName, MessageBoxButton.OK, MessageBoxImage.Error);
                Shutdown(1);
            }
        }

        private static void ListenForSecondInstance()
        {
            try
            {
                EventWaitHandle ev = new EventWaitHandle(false, EventResetMode.AutoReset, Program.EventName);
                while (true)
                {
                    ev.WaitOne();
                    Application.Current.Dispatcher.BeginInvoke(new Action(delegate
                    {
                        if (MainShell != null) MainShell.ShowFromTray();
                    }));
                }
            }
            catch { }
        }

        private void OnDispatcherException(object sender, DispatcherUnhandledExceptionEventArgs e)
        {
            Log.Error("界面异常", e.Exception);
            e.Handled = true;
            if (MainShell != null)
            {
                MainShell.Toast(Loc.T("Err.Title"), e.Exception.Message, DialogKind.Error);
            }
        }

        protected override void OnExit(ExitEventArgs e)
        {
            try { Store.Current.Save(); } catch { }
            Log.Info("退出");
            base.OnExit(e);
        }
    }
}
