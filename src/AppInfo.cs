using System;
using System.IO;
using System.Reflection;

[assembly: AssemblyCompany("Torvi")]
[assembly: AssemblyInformationalVersion("1.0.0")]

namespace Torvi
{
    static class StartMenu
    {

        public static void Ensure()
        {
            try
            {
                string exe = Assembly.GetExecutingAssembly().Location;
                string dir = Environment.GetFolderPath(Environment.SpecialFolder.Programs);
                string lnk = Path.Combine(dir, "Torvi.lnk");
                Type t = Type.GetTypeFromProgID("WScript.Shell");
                if (t == null) return;
                object shell = Activator.CreateInstance(t);
                object sc = t.InvokeMember("CreateShortcut", BindingFlags.InvokeMethod, null, shell, new object[] { lnk });
                Type st = sc.GetType();
                string cur = st.InvokeMember("TargetPath", BindingFlags.GetProperty, null, sc, null) as string;
                if (File.Exists(lnk) && string.Equals(cur, exe, StringComparison.OrdinalIgnoreCase)
                    && File.GetLastWriteTimeUtc(lnk) >= File.GetLastWriteTimeUtc(exe)) return;
                st.InvokeMember("TargetPath", BindingFlags.SetProperty, null, sc, new object[] { exe });
                st.InvokeMember("WorkingDirectory", BindingFlags.SetProperty, null, sc, new object[] { Path.GetDirectoryName(exe) });
                st.InvokeMember("IconLocation", BindingFlags.SetProperty, null, sc, new object[] { exe + ",0" });
                st.InvokeMember("Description", BindingFlags.SetProperty, null, sc, new object[] { "Torvi" });
                st.InvokeMember("Save", BindingFlags.InvokeMethod, null, sc, null);
                SHChangeNotify(0x2000, 0x0005, lnk, null);
                SHChangeNotify(0x08000000, 0, null, null);
            }
            catch { }
        }

        [System.Runtime.InteropServices.DllImport("shell32.dll", CharSet = System.Runtime.InteropServices.CharSet.Unicode)]
        static extern void SHChangeNotify(int e, int f, string a, string b);
    }
}
