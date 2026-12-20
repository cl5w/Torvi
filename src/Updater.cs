using System;
using System.Diagnostics;
using System.IO;
using System.Net;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Text.RegularExpressions;
using System.Threading.Tasks;

namespace Torvi
{
    static class Updater
    {
        public const string Repo = "cl5w/Torvi";
        public static string ReleasesPage { get { return "https://github.com/" + Repo + "/releases/latest"; } }

        public static string LatestVersion { get; private set; }
        static string exeUrl, shaUrl;
        public static event Action Available = delegate { };

        static string ApiUrl
        {
            get
            {
                string o = Environment.GetEnvironmentVariable("TORVI_UPDATE_URL");
                return string.IsNullOrEmpty(o) ? "https://api.github.com/repos/" + Repo + "/releases/latest" : o;
            }
        }

        static HttpWebRequest Request(string url)
        {
            HttpWebRequest r = (HttpWebRequest)WebRequest.Create(url);
            r.UserAgent = "Torvi/" + Program.VersionText;
            r.Timeout = 20000; r.ReadWriteTimeout = 30000;
            r.AllowAutoRedirect = true;
            if (r.RequestUri.IsLoopback) r.Proxy = null;
            else r.Proxy = new WebProxy("http://" + Engine.ProxyAddr);
            return r;
        }

        static async Task<string> GetText(string url)
        {
            HttpWebRequest r = Request(url);
            r.Accept = "application/vnd.github+json";
            using (WebResponse resp = await r.GetResponseAsync())
            using (StreamReader sr = new StreamReader(resp.GetResponseStream()))
                return await sr.ReadToEndAsync();
        }

        public static async Task Check()
        {
            try
            {
                string json = await GetText(ApiUrl);
                Match tag = Regex.Match(json, "\"tag_name\"\\s*:\\s*\"v?([0-9.]+)\"");
                Match exe = Regex.Match(json, "\"browser_download_url\"\\s*:\\s*\"([^\"]+/Torvi\\.exe)\"");
                Match sha = Regex.Match(json, "\"browser_download_url\"\\s*:\\s*\"([^\"]+/Torvi\\.exe\\.sha256)\"");
                if (!tag.Success || !exe.Success || !sha.Success) return;
                Version latest, current;
                if (!Version.TryParse(tag.Groups[1].Value, out latest) || !Version.TryParse(Program.VersionText, out current)) return;
                if (latest <= current) return;
                LatestVersion = tag.Groups[1].Value;
                exeUrl = exe.Groups[1].Value; shaUrl = sha.Groups[1].Value;
                Available();
            }
            catch (Exception e) { Engine.Log("güncelleme denetimi: " + e.Message); }
        }

        public static async Task Install()
        {
            string self = Assembly.GetExecutingAssembly().Location;
            string dir = Path.GetDirectoryName(self);
            string fresh = Path.Combine(dir, "Torvi.exe.new"), old = Path.Combine(dir, "Torvi.exe.old");

            string shaText = await GetText(shaUrl);
            Match m = Regex.Match(shaText, "[0-9a-fA-F]{64}");
            if (!m.Success) throw new InvalidDataException("SHA-256");

            HttpWebRequest r = Request(exeUrl);
            using (WebResponse resp = await r.GetResponseAsync())
            using (Stream src = resp.GetResponseStream())
            using (FileStream dst = File.Create(fresh))
                await src.CopyToAsync(dst);

            string got;
            using (SHA256 h = SHA256.Create())
            using (FileStream f = File.OpenRead(fresh))
                got = BitConverter.ToString(h.ComputeHash(f)).Replace("-", "");
            if (!string.Equals(got, m.Value, StringComparison.OrdinalIgnoreCase)) { File.Delete(fresh); throw new InvalidDataException("SHA-256"); }

            string mine = Signer(self);
            if (mine != null && (!Trusted(fresh) || Signer(fresh) != mine)) { File.Delete(fresh); throw new InvalidDataException("Authenticode"); }

            if (File.Exists(old)) File.Delete(old);
            File.Move(self, old);
            try { File.Move(fresh, self); }
            catch { File.Move(old, self); throw; }
            Process.Start(self, "--after-update " + Process.GetCurrentProcess().Id);
        }

        public static void Cleanup()
        {
            try
            {
                string old = Path.Combine(Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location), "Torvi.exe.old");
                if (File.Exists(old)) File.Delete(old);
            }
            catch { }
        }

        static string Signer(string path)
        {
            try { return new X509Certificate2(X509Certificate.CreateFromSignedFile(path)).Subject; }
            catch { return null; }
        }

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        struct FileInfo
        {
            public int cbStruct; public string path; public IntPtr hFile; public IntPtr known;
        }

        [StructLayout(LayoutKind.Sequential)]
        struct TrustData
        {
            public int cbStruct; public IntPtr policy; public IntPtr sip; public int ui; public int revocation;
            public int choice; public IntPtr file; public int action; public IntPtr state; public IntPtr url;
            public int prov; public int context; public IntPtr sig;
        }

        [DllImport("wintrust.dll", CharSet = CharSet.Unicode)]
        static extern int WinVerifyTrust(IntPtr hwnd, [MarshalAs(UnmanagedType.LPStruct)] Guid action, ref TrustData data);

        static bool Trusted(string path)
        {
            FileInfo fi = new FileInfo { cbStruct = Marshal.SizeOf(typeof(FileInfo)), path = path };
            IntPtr pfi = Marshal.AllocHGlobal(fi.cbStruct);
            try
            {
                Marshal.StructureToPtr(fi, pfi, false);
                TrustData td = new TrustData { cbStruct = Marshal.SizeOf(typeof(TrustData)), ui = 2, choice = 1, file = pfi, action = 0, prov = 0x10 };
                int rc = WinVerifyTrust(new IntPtr(-1), new Guid("00AAC56B-CD44-11d0-8CC2-00C04FC295EE"), ref td);
                td.action = 2;
                WinVerifyTrust(new IntPtr(-1), new Guid("00AAC56B-CD44-11d0-8CC2-00C04FC295EE"), ref td);
                return rc == 0;
            }
            finally { Marshal.FreeHGlobal(pfi); }
        }
    }
}
