using System;
using System.Runtime.InteropServices;
using System.IO;
using System.Reflection;
using System.Threading;
using System.Windows.Media.Imaging;
using Microsoft.Win32;
using WF = System.Windows.Forms;

[assembly: AssemblyTitle("Torvi")]
[assembly: AssemblyProduct("Torvi")]
[assembly: AssemblyDescription("Torvi - open-source DPI bypass proxy")]
[assembly: AssemblyCopyright("Torvi contributors - MIT License")]
[assembly: AssemblyVersion("1.0.0.0")]
[assembly: AssemblyFileVersion("1.0.0.0")]

namespace Torvi
{
    static class Program
    {
        public const string VersionText = "1.0.0";
        const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
        const string SettingsKey = @"Software\Torvi";

        public static bool Enabled { get; private set; }

        static System.Windows.Application app;
        static WF.NotifyIcon tray;
        static SettingsWindow settings;
        static BitmapSource logo;
        static bool exiting, rebuilding;

        [STAThread]
        static int Main(string[] args)
        {
            L.Init();

            if (Array.IndexOf(args, "--cleanup") >= 0) return Conflicts.Cleanup();
            if (Array.IndexOf(args, "--restore-proxy") >= 0) { Engine.SetSystemProxy(false); return 0; }
            if (Array.IndexOf(args, "--uninstall") >= 0) return Uninstall();
            bool startHidden = Array.IndexOf(args, "--tray") >= 0;
            int au = Array.IndexOf(args, "--after-update");
            if (au >= 0 && au + 1 < args.Length)
            {
                int pid;
                if (int.TryParse(args[au + 1], out pid))
                    try { System.Diagnostics.Process.GetProcessById(pid).WaitForExit(10000); } catch { }
            }

            bool created;
            EventWaitHandle showSignal = new EventWaitHandle(false, EventResetMode.AutoReset, "Local\\Torvi_show", out created);
            if (!created) { showSignal.Set(); return 0; }

            WF.Application.EnableVisualStyles();
            CheckConflicts(false);

            try { Engine.Start(); }
            catch
            {
                WF.MessageBox.Show(L.PortBusy, "Torvi", WF.MessageBoxButtons.OK, WF.MessageBoxIcon.Error);
                return 2;
            }

            AppDomain.CurrentDomain.UnhandledException += (s, e) => { try { Engine.SetSystemProxy(false); if (tray != null) tray.Visible = false; } catch { } };
            app = new System.Windows.Application();
            app.DispatcherUnhandledException += (s, e) => { e.Handled = true; };
            app.ShutdownMode = System.Windows.ShutdownMode.OnExplicitShutdown;
            logo = UI.LoadPng(ReadResource("Torvi.logo.png"));

            Updater.Cleanup();
            BuildTray();
            StartMenu.Ensure();
            SetEnabled(ReadSetting("Enabled", 1) == 1);
            SetAutostart(IsAutostart());
            Updater.Available += () => app.Dispatcher.BeginInvoke((Action)(() => { if (settings != null) settings.ShowUpdate(); }));
            System.Windows.Threading.DispatcherTimer upd = new System.Windows.Threading.DispatcherTimer { Interval = TimeSpan.FromSeconds(15) };
            upd.Tick += (s, e) => { upd.Interval = TimeSpan.FromHours(12); if (UpdateCheck && Updater.LatestVersion == null) Updater.Check(); };
            upd.Start();

            Thread waiter = new Thread(() =>
            {
                while (true) { showSignal.WaitOne(); app.Dispatcher.BeginInvoke((Action)ShowSettings); }
            });
            waiter.IsBackground = true;
            waiter.Start();

            app.Exit += (s, e) => Shutdown();
            System.Windows.Threading.DispatcherTimer trim = new System.Windows.Threading.DispatcherTimer { Interval = TimeSpan.FromMinutes(1) };
            trim.Tick += (s, e) => { if (settings == null || !settings.IsVisible) TrimMemory(); };
            trim.Start();
            app.Dispatcher.BeginInvoke((Action)TrimMemory, System.Windows.Threading.DispatcherPriority.ApplicationIdle);
            SystemEvents.UserPreferenceChanged += (s, e) =>
            {
                if (e.Category == UserPreferenceCategory.General || e.Category == UserPreferenceCategory.Color)
                    app.Dispatcher.BeginInvoke((Action)ReloadTheme);
            };
            SystemEvents.SessionEnding += (s, e) => Engine.SetSystemProxy(false);

            if (Array.IndexOf(args, "--menu-preview") >= 0)
                app.Dispatcher.BeginInvoke((Action)(() =>
                {
                    TrayMenu m = new TrayMenu(); m.ShowInTaskbar = true;
                    m.Add("\uE8A7", L.Open, false, ShowSettings);
                    m.Add("\uE711", L.Disable, false, () => { });
                    m.AddSeparator();
                    m.Add("\uE7E8", L.Exit, false, () => { });
                    m.ShowAtCursor();
                }));
            else if (!startHidden) ShowSettings();
            app.Run();
            GC.KeepAlive(showSignal);
            return 0;
        }

        public static bool UpdateCheck
        {
            get { return ReadSetting("UpdateCheck", 1) == 1; }
            set { WriteSetting("UpdateCheck", value ? 1 : 0); }
        }

        public static async void RunUpdate()
        {
            try
            {
                await Updater.Install();
                exiting = true;
                if (tray != null) { tray.Visible = false; tray.Dispose(); tray = null; }
                Environment.Exit(0);
            }
            catch (Exception e)
            {
                Engine.Log("güncelleme: " + e.Message);
                if (settings != null) settings.UpdateFailed();
                if (WF.MessageBox.Show(L.UpdateFail, "Torvi", WF.MessageBoxButtons.YesNo, WF.MessageBoxIcon.Warning) == WF.DialogResult.Yes)
                    try { System.Diagnostics.Process.Start(Updater.ReleasesPage); } catch { }
            }
        }

        static int Uninstall()
        {
            Engine.SetSystemProxy(false);
            try { using (RegistryKey k = Registry.CurrentUser.OpenSubKey(RunKey, true)) if (k != null) k.DeleteValue("Torvi", false); } catch { }
            try { Registry.CurrentUser.DeleteSubKeyTree(SettingsKey, false); } catch { }
            try { File.Delete(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Programs), "Torvi.lnk")); } catch { }
            WF.MessageBox.Show(L.Uninstalled, "Torvi", WF.MessageBoxButtons.OK, WF.MessageBoxIcon.Information);
            return 0;
        }

        public static void SetEnabled(bool on)
        {
            Enabled = on;
            Engine.SetSystemProxy(on);
            WriteSetting("Enabled", on ? 1 : 0);
            tray.Text = "Torvi — " + (on ? L.On : L.Off);
            if (settings != null) settings.SetEnabled(on);
        }

        public static void ShowSettings()
        {
            if (settings == null)
            {
                settings = new SettingsWindow(logo);
                settings.Closing += (s, e) =>
                {
                    if (exiting || rebuilding) return;
                    e.Cancel = true;
                    settings.Hide();
                    TrimMemory();
                };
            }
            settings.SetEnabled(Enabled);
            settings.SetAutostart(IsAutostart());
            if (Updater.LatestVersion != null) settings.ShowUpdate();
            settings.Show();
            if (settings.WindowState == System.Windows.WindowState.Minimized) settings.WindowState = System.Windows.WindowState.Normal;
            settings.Activate();
        }

        static void ReloadTheme()
        {
            bool wasDark = Theme.Dark;
            Theme.Load();
            if (Theme.Dark == wasDark) return;
            bool settingsOpen = settings != null && settings.IsVisible;
            rebuilding = true;
            if (settings != null) { settings.Close(); settings = null; }
            rebuilding = false;
            if (settingsOpen) ShowSettings();
        }

        public static void CheckConflicts(bool manual)
        {
            var found = Conflicts.Find();
            if (found.Count == 0)
            {
                if (manual) WF.MessageBox.Show(L.NoConflicts, "Torvi", WF.MessageBoxButtons.OK, WF.MessageBoxIcon.Information);
                return;
            }
            string list = "•  " + string.Join("\n•  ", found.ToArray());
            WF.DialogResult r = WF.MessageBox.Show(string.Format(L.ConflictBody, list), "Torvi — " + L.ConflictTitle,
                WF.MessageBoxButtons.YesNo, WF.MessageBoxIcon.Warning, WF.MessageBoxDefaultButton.Button1);
            if (r != WF.DialogResult.Yes) return;
            bool ok = Conflicts.RunElevatedCleanup();
            WF.MessageBox.Show(ok ? L.ConflictDone : L.ConflictFail, "Torvi",
                WF.MessageBoxButtons.OK, ok ? WF.MessageBoxIcon.Information : WF.MessageBoxIcon.Warning);
        }

        public static bool IsAutostart()
        {
            using (RegistryKey k = Registry.CurrentUser.OpenSubKey(RunKey))
                return k != null && k.GetValue("Torvi") != null;
        }

        public static void SetAutostart(bool on)
        {
            using (RegistryKey k = Registry.CurrentUser.CreateSubKey(RunKey))
            {
                if (on) k.SetValue("Torvi", "\"" + Assembly.GetExecutingAssembly().Location + "\" --tray");
                else k.DeleteValue("Torvi", false);
            }
            if (settings != null) settings.SetAutostart(on);
        }

        static void BuildTray()
        {
            tray = new WF.NotifyIcon();
            try { using (MemoryStream ms = new MemoryStream(ReadResource("Torvi.ico"))) tray.Icon = new System.Drawing.Icon(ms, WF.SystemInformation.SmallIconSize); }
            catch { tray.Icon = System.Drawing.SystemIcons.Application; }
            tray.Visible = true;
            tray.MouseClick += (s, e) =>
            {
                if (e.Button != WF.MouseButtons.Left) return;
                if (settings != null && settings.IsVisible && settings.IsActive) settings.Hide(); else ShowSettings();
            };

            tray.MouseUp += (s, e) =>
            {
                if (e.Button != WF.MouseButtons.Right) return;
                TrayMenu m = new TrayMenu();
                m.Add("\uE8A7", L.Open, false, ShowSettings);
                m.Add(Enabled ? "\uE711" : "\uEA18", Enabled ? L.Disable : L.Enable, false, () => SetEnabled(!Enabled));
                m.AddSeparator();
                m.Add("\uE7E8", L.Exit, false, ExitNow);
                m.ShowAtCursor();
            };       }

        static void Shutdown()
        {
            if (tray != null) { tray.Visible = false; tray.Dispose(); tray = null; }

            Thread t = new Thread(() => Engine.SetSystemProxy(false)); t.IsBackground = true; t.Start();
            t.Join(1500);
        }

        public static void ExitNow()
        {
            exiting = true;
            Shutdown();
            Environment.Exit(0);
        }

        [DllImport("kernel32.dll")] static extern bool SetProcessWorkingSetSize(IntPtr p, IntPtr min, IntPtr max);

        public static void TrimMemory()
        {
            GC.Collect(); GC.WaitForPendingFinalizers(); GC.Collect();
            try { SetProcessWorkingSetSize(System.Diagnostics.Process.GetCurrentProcess().Handle, (IntPtr)(-1), (IntPtr)(-1)); } catch { }
        }

        static int ReadSetting(string name, int def)
        {
            using (RegistryKey k = Registry.CurrentUser.OpenSubKey(SettingsKey))
            {
                object v = k == null ? null : k.GetValue(name);
                return v is int ? (int)v : def;
            }
        }

        static void WriteSetting(string name, int value)
        {
            using (RegistryKey k = Registry.CurrentUser.CreateSubKey(SettingsKey)) k.SetValue(name, value, RegistryValueKind.DWord);
        }

        public static byte[] ReadResource(string name)
        {
            using (Stream s = Assembly.GetExecutingAssembly().GetManifestResourceStream(name))
            {
                if (s == null) return null;
                using (MemoryStream m = new MemoryStream()) { s.CopyTo(m); return m.ToArray(); }
            }
        }
    }
}
