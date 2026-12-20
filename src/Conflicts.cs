using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.ServiceProcess;
using System.Text.RegularExpressions;

namespace Torvi
{
    static class Conflicts
    {
        static readonly Regex ServicePattern = new Regex("goodbyedpi|zapret|winws|windivert|byedpi|ciadpi|spoofdpi|clawdpi", RegexOptions.IgnoreCase);
        static readonly string[] ProcessNames = { "goodbyedpi", "winws", "winws2", "ciadpi", "byedpi", "spoofdpi", "ClawDPI" };

        static IEnumerable<ServiceController> MatchingServices()
        {
            List<ServiceController> all = new List<ServiceController>();
            try { all.AddRange(ServiceController.GetServices()); } catch { }
            try { all.AddRange(ServiceController.GetDevices()); } catch { }
            foreach (ServiceController s in all)
                if (ServicePattern.IsMatch(s.ServiceName) || ServicePattern.IsMatch(s.DisplayName)) yield return s;
        }

        public static List<string> Find()
        {
            List<string> found = new List<string>();
            foreach (ServiceController s in MatchingServices())
            {
                string label = s.DisplayName == s.ServiceName ? s.ServiceName : s.DisplayName + " (" + s.ServiceName + ")";
                if (!found.Contains(label)) found.Add(label);
            }
            int me = Process.GetCurrentProcess().Id;
            foreach (string n in ProcessNames)
                foreach (Process p in Process.GetProcessesByName(n))
                {
                    if (p.Id == me) continue;
                    string label = p.ProcessName + ".exe";
                    if (!found.Contains(label)) found.Add(label);
                }
            return found;
        }

        public static int Cleanup()
        {
            int errors = 0;
            List<ServiceController> services = new List<ServiceController>(MatchingServices());

            services.Sort((a, b) => (a.ServiceType & ServiceType.KernelDriver) - (b.ServiceType & ServiceType.KernelDriver));
            foreach (ServiceController s in services)
            {
                try
                {
                    if (s.Status != ServiceControllerStatus.Stopped)
                    {
                        s.Stop();
                        s.WaitForStatus(ServiceControllerStatus.Stopped, TimeSpan.FromSeconds(10));
                    }
                }
                catch { }
                KillProcesses();
                if (RunSc("delete \"" + s.ServiceName + "\"") != 0) errors++;
            }
            KillProcesses();
            return errors == 0 ? 0 : 1;
        }

        static void KillProcesses()
        {
            int me = Process.GetCurrentProcess().Id;
            foreach (string n in ProcessNames)
                foreach (Process p in Process.GetProcessesByName(n))
                {
                    if (p.Id == me) continue;
                    try { p.Kill(); p.WaitForExit(3000); } catch { }
                }
        }

        static int RunSc(string args)
        {
            try
            {
                ProcessStartInfo psi = new ProcessStartInfo("sc.exe", args);
                psi.CreateNoWindow = true; psi.UseShellExecute = false;
                using (Process p = Process.Start(psi)) { p.WaitForExit(10000); return p.ExitCode == 1072 ? 0 : p.ExitCode; }
            }
            catch { return -1; }
        }

        public static bool RunElevatedCleanup()
        {
            try
            {
                ProcessStartInfo psi = new ProcessStartInfo(Process.GetCurrentProcess().MainModule.FileName, "--cleanup");
                psi.Verb = "runas"; psi.UseShellExecute = true;
                using (Process p = Process.Start(psi)) { p.WaitForExit(60000); return p.ExitCode == 0; }
            }
            catch { return false; }
        }
    }
}
