using System;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Win32;

namespace Torvi
{
    static class Engine
    {
        public static readonly int Port = PortFromEnv();
        public static readonly string ProxyAddr = "127.0.0.1:" + Port;

        static int PortFromEnv()
        {
            int p;
            return int.TryParse(Environment.GetEnvironmentVariable("TORVI_PORT"), out p) && p > 0 && p < 65536 ? p : 8881;
        }

        static TcpListener listener;
        static readonly Dictionary<string, Tuple<IPAddress[], DateTime>> dnsCache = new Dictionary<string, Tuple<IPAddress[], DateTime>>();

        public static int ActiveConnections;
        public static long BytesTotal;
        public static long ConnectionsTotal;
        public static Action<string> Log = delegate { };

        public static void Start()
        {
            ServicePointManager.SecurityProtocol = (SecurityProtocolType)3072;

            ServicePointManager.DefaultConnectionLimit = 64;
            ServicePointManager.Expect100Continue = false;
            listener = new TcpListener(IPAddress.Loopback, Port);
            listener.Start();
            System.Net.NetworkInformation.NetworkChange.NetworkAddressChanged += (s, e) => ForgetState();
            Task.Run(() => AcceptLoop());
        }

        [DllImport("wininet.dll", SetLastError = true)]
        static extern bool InternetSetOption(IntPtr h, int opt, IntPtr buf, int len);

        const string InetKey = @"Software\Microsoft\Windows\CurrentVersion\Internet Settings";

        public static bool IsSystemProxyOn()
        {
            using (RegistryKey k = Registry.CurrentUser.OpenSubKey(InetKey))
            {
                if (k == null) return false;
                object en = k.GetValue("ProxyEnable"), srv = k.GetValue("ProxyServer");
                return en is int && (int)en == 1 && srv != null && srv.ToString() == ProxyAddr;
            }
        }

        public static void SetSystemProxy(bool on)
        {
            try
            {
                using (RegistryKey k = Registry.CurrentUser.CreateSubKey(InetKey))
                {
                    if (on)
                    {
                        k.SetValue("ProxyServer", ProxyAddr);
                        k.SetValue("ProxyOverride", "<local>;localhost;127.*;10.*;172.16.*;192.168.*;100.*;*.local;*.ts.net");
                        k.SetValue("ProxyEnable", 1, RegistryValueKind.DWord);
                    }
                    else
                    {
                        object cur = k.GetValue("ProxyServer");
                        if (cur != null && cur.ToString() == ProxyAddr) k.SetValue("ProxyEnable", 0, RegistryValueKind.DWord);
                    }
                }
                InternetSetOption(IntPtr.Zero, 39, IntPtr.Zero, 0);
                InternetSetOption(IntPtr.Zero, 37, IntPtr.Zero, 0);
            }
            catch (Exception e) { Log("proxy ayarı: " + e.Message); }
        }

        static async Task AcceptLoop()
        {
            while (true)
            {
                TcpClient c = null;
                try { c = await listener.AcceptTcpClientAsync(); }
                catch (ObjectDisposedException) { return; }
                catch (Exception e) { Log("accept: " + e.Message); }
                if (c == null) { await Task.Delay(50); continue; }
                Task.Run(() => Handle(c));
            }
        }

        static async Task Handle(TcpClient client)
        {
            TcpClient remote = null;
            Interlocked.Increment(ref ActiveConnections);
            Interlocked.Increment(ref ConnectionsTotal);
            try
            {
                client.NoDelay = true;
                NetworkStream cs = client.GetStream();
                byte[] first = new byte[1];
                if (await WithTimeout(cs.ReadAsync(first, 0, 1), 30000) != 1) return;

                string host; int port; byte[] pending = null; bool socks = first[0] == 5;
                if (socks)
                {
                    byte[] nm = await ReadExact(cs, 1);
                    await ReadExact(cs, nm[0]);
                    await cs.WriteAsync(new byte[] { 5, 0 }, 0, 2);
                    byte[] req = await ReadExact(cs, 4);
                    if (req[1] != 1) { await cs.WriteAsync(new byte[] { 5, 7, 0, 1, 0, 0, 0, 0, 0, 0 }, 0, 10); return; }
                    if (req[3] == 1) host = new IPAddress(await ReadExact(cs, 4)).ToString();
                    else if (req[3] == 4) host = new IPAddress(await ReadExact(cs, 16)).ToString();
                    else { byte[] l = await ReadExact(cs, 1); host = Encoding.ASCII.GetString(await ReadExact(cs, l[0])); }
                    byte[] p = await ReadExact(cs, 2);
                    port = (p[0] << 8) | p[1];
                }
                else
                {
                    string head = await ReadHeader(cs, first[0]);
                    string[] lines = head.Split(new[] { "\r\n" }, StringSplitOptions.None);
                    string[] parts = lines[0].Split(' ');
                    if (parts.Length < 3) return;
                    if (parts[0].ToUpperInvariant() == "CONNECT")
                    {
                        SplitHostPort(parts[1], 443, out host, out port);
                    }
                    else
                    {
                        Uri u;
                        if (!Uri.TryCreate(parts[1], UriKind.Absolute, out u)) return;
                        host = u.Host; port = u.Port;
                        StringBuilder sb = new StringBuilder();
                        sb.Append(parts[0]).Append(' ').Append(u.PathAndQuery).Append(' ').Append(parts[2]).Append("\r\n");
                        for (int i = 1; i < lines.Length; i++)
                        {
                            if (lines[i].StartsWith("Proxy-", StringComparison.OrdinalIgnoreCase)) continue;
                            sb.Append(lines[i]).Append("\r\n");
                        }
                        pending = Encoding.ASCII.GetBytes(sb.ToString().TrimEnd('\r', '\n') + "\r\n\r\n");
                    }
                }

                IPAddress[] ips = await Resolve(host);

                if (socks) await cs.WriteAsync(new byte[] { 5, 0, 0, 1, 0, 0, 0, 0, 0, 0 }, 0, 10);
                else if (pending == null)
                {
                    byte[] ok = Encoding.ASCII.GetBytes("HTTP/1.1 200 Connection established\r\n\r\n");
                    await cs.WriteAsync(ok, 0, ok.Length);
                }

                if (pending != null)
                {
                    remote = await Dial(ips, port, 0);
                    await SendHttpSplit(remote.GetStream(), pending);
                }
                else
                {
                    byte[] head5 = await WithTimeout(ReadExact(cs, 5), 15000);
                    if (head5[0] != 0x16)
                    {
                        remote = await Dial(ips, port, 0);
                        await remote.GetStream().WriteAsync(head5, 0, 5);
                    }
                    else
                    {
                        int recLen = (head5[3] << 8) | head5[4];
                        if (recLen > 16384) recLen = 16384;
                        byte[] hello = new byte[5 + recLen];
                        Buffer.BlockCopy(head5, 0, hello, 0, 5);
                        byte[] body = await WithTimeout(ReadExact(cs, recLen), 15000);
                        Buffer.BlockCopy(body, 0, hello, 5, recLen);
                        remote = await ConnectTls(host, ips, port, hello, cs);
                        if (remote == null) return;
                    }
                }

                NetworkStream rs = remote.GetStream();
                Task a = Pipe(cs, rs);
                Task b = Pipe(rs, cs);
                await Task.WhenAny(a, b);
            }
            catch (Exception e) { Log("hata: " + e.Message); }
            finally
            {
                Interlocked.Decrement(ref ActiveConnections);
                try { client.Close(); } catch { }
                try { if (remote != null) remote.Close(); } catch { }
            }
        }

        const int StrategyCount = 4;
        static readonly Dictionary<string, int> preferred = new Dictionary<string, int>();
        static readonly int forcedStrategy = ParseStrategy(Environment.GetEnvironmentVariable("TORVI_STRATEGY"));

        static int ParseStrategy(string s)
        {
            int v;
            return int.TryParse(s, out v) && v >= 0 && v < StrategyCount ? v : 0;
        }

        static int PreferredFor(string host)
        {
            lock (preferred) { int v; return preferred.TryGetValue(host, out v) ? v : forcedStrategy; }
        }

        public static void ForgetState()
        {
            lock (preferred) preferred.Clear();
            lock (dnsCache) dnsCache.Clear();
        }

        static async Task<T> WithTimeout<T>(Task<T> t, int ms)
        {
            if (await Task.WhenAny(t, Task.Delay(ms)) != t) throw new TimeoutException("zaman aşımı");
            return await t;
        }

        static async Task<TcpClient> Dial(IPAddress[] ips, int port, int offset)
        {
            Exception last = null;
            for (int i = 0; i < ips.Length; i++)
            {
                IPAddress ip = ips[(i + offset) % ips.Length];
                TcpClient t = new TcpClient(ip.AddressFamily);
                t.NoDelay = true;
                try
                {
                    Task conn = t.ConnectAsync(ip, port);
                    if (await Task.WhenAny(conn, Task.Delay(8000)) != conn) throw new TimeoutException("bağlantı zaman aşımı");
                    await conn;
                    return t;
                }
                catch (Exception e) { last = e; t.Close(); }
            }
            throw last ?? new IOException("bağlanılamadı");
        }

        static async Task<TcpClient> ConnectTls(string host, IPAddress[] ips, int port, byte[] hello, NetworkStream cs)
        {
            int start = PreferredFor(host);
            for (int i = 0; i < StrategyCount; i++)
            {
                int st = (start + i) % StrategyCount;
                TcpClient t;
                try { t = await Dial(ips, port, i); }
                catch (Exception e)
                {
                    Log(host + ": " + e.Message);
                    lock (dnsCache) dnsCache.Remove(host);
                    return null;
                }
                try
                {
                    NetworkStream ts = t.GetStream();
                    await SendHello(ts, hello, st);
                    byte[] resp = new byte[16384];
                    int n = await WithTimeout(ts.ReadAsync(resp, 0, resp.Length), 6000);
                    if (n <= 0) throw new IOException("bağlantı kapandı");
                    lock (preferred) preferred[host] = st;
                    await cs.WriteAsync(resp, 0, n);
                    Interlocked.Add(ref BytesTotal, n);
                    return t;
                }
                catch (Exception e)
                {
                    Log(host + ": yöntem " + st + " tutmadı (" + e.Message + ")");
                    t.Close();
                }
            }
            lock (dnsCache) dnsCache.Remove(host);
            lock (preferred) preferred.Remove(host);
            return null;
        }

        static byte[] Rec(byte[] hello, int off, int len)
        {
            byte[] r = new byte[5 + len];
            r[0] = hello[0]; r[1] = hello[1]; r[2] = hello[2];
            r[3] = (byte)(len >> 8); r[4] = (byte)len;
            Buffer.BlockCopy(hello, 5 + off, r, 5, len);
            return r;
        }

        static ArraySegment<byte> Seg(byte[] b, int off, int len) { return new ArraySegment<byte>(b, off, len); }

        static async Task WriteParts(NetworkStream s, List<ArraySegment<byte>> parts, int pause)
        {
            for (int i = 0; i < parts.Count; i++)
            {
                if (parts[i].Count == 0) continue;
                await s.WriteAsync(parts[i].Array, parts[i].Offset, parts[i].Count);
                await s.FlushAsync();
                if (i < parts.Count - 1 && (pause > 0 || i == 0)) await Task.Delay(Math.Max(pause, 5));
            }
        }

        static async Task SendHello(NetworkStream s, byte[] hello, int st)
        {
            int payloadLen = hello.Length - 5;
            int sni = FindSni(hello, hello.Length);
            int cut = sni > 0 ? sni - 5 + 2 : payloadLen / 2;
            if (cut <= 0 || cut >= payloadLen) cut = 1;
            List<ArraySegment<byte>> parts = new List<ArraySegment<byte>>();

            if (st == 0)
            {
                byte[] r1 = Rec(hello, 0, cut), r2 = Rec(hello, cut, payloadLen - cut);
                parts.Add(Seg(r1, 0, 1)); parts.Add(Seg(r1, 1, r1.Length - 1)); parts.Add(Seg(r2, 0, r2.Length));
                await WriteParts(s, parts, 5);
            }
            else if (st == 1)
            {
                int at = 5 + cut;
                parts.Add(Seg(hello, 0, 1)); parts.Add(Seg(hello, 1, at - 1)); parts.Add(Seg(hello, at, hello.Length - at));
                await WriteParts(s, parts, 5);
            }
            else if (st == 2)
            {
                int from = Math.Max(1, cut - 2), to = Math.Min(payloadLen, cut + 24);
                MemoryStream all = new MemoryStream();
                byte[] r = Rec(hello, 0, from); all.Write(r, 0, r.Length);
                for (int i = from; i < to; i += 4) { r = Rec(hello, i, Math.Min(4, to - i)); all.Write(r, 0, r.Length); }
                if (payloadLen > to) { r = Rec(hello, to, payloadLen - to); all.Write(r, 0, r.Length); }
                byte[] b = all.ToArray();
                parts.Add(Seg(b, 0, 1)); parts.Add(Seg(b, 1, b.Length - 1));
                await WriteParts(s, parts, 5);
            }
            else
            {
                int n = Math.Min(hello.Length, 5 + cut + 8);
                for (int i = 0; i < n; i++) parts.Add(Seg(hello, i, 1));
                parts.Add(Seg(hello, n, hello.Length - n));
                await WriteParts(s, parts, 0);
            }
        }

        static async Task SendHttpSplit(NetworkStream rs, byte[] req)
        {
            string s = Encoding.ASCII.GetString(req);
            int h = s.IndexOf("\r\nHost:", StringComparison.OrdinalIgnoreCase);
            int cut = h >= 0 ? h + 8 : Math.Min(2, req.Length);
            await rs.WriteAsync(req, 0, cut); await rs.FlushAsync(); await Task.Delay(5);
            await rs.WriteAsync(req, cut, req.Length - cut); await rs.FlushAsync();
        }

        static int FindSni(byte[] b, int len)
        {
            try
            {
                int p = 5;
                if (b[p] != 1) return -1;
                p += 4;
                p += 2 + 32;
                p += 1 + b[p];
                p += 2 + ((b[p] << 8) | b[p + 1]);
                p += 1 + b[p];
                int extEnd = p + 2 + ((b[p] << 8) | b[p + 1]);
                p += 2;
                while (p + 4 <= extEnd && p + 4 <= len)
                {
                    int type = (b[p] << 8) | b[p + 1];
                    int elen = (b[p + 2] << 8) | b[p + 3];
                    if (type == 0) return p + 4 + 5;
                    p += 4 + elen;
                }
            }
            catch { }
            return -1;
        }

        static async Task Pipe(Stream from, Stream to)
        {
            byte[] buf = new byte[16384];
            try
            {
                int n;
                while ((n = await from.ReadAsync(buf, 0, buf.Length)) > 0)
                {
                    await to.WriteAsync(buf, 0, n);
                    Interlocked.Add(ref BytesTotal, n);
                }
            }
            catch { }
        }

        static async Task<byte[]> ReadExact(Stream s, int n)
        {
            byte[] b = new byte[n]; int got = 0;
            while (got < n) { int r = await s.ReadAsync(b, got, n - got); if (r <= 0) throw new IOException("baglanti kapandi"); got += r; }
            return b;
        }

        static async Task<string> ReadHeader(Stream s, byte firstByte)
        {
            List<byte> data = new List<byte>(); data.Add(firstByte);
            byte[] one = new byte[1];
            while (data.Count < 65536)
            {
                if (await s.ReadAsync(one, 0, 1) != 1) break;
                data.Add(one[0]);
                int c = data.Count;
                if (c >= 4 && data[c - 4] == 13 && data[c - 3] == 10 && data[c - 2] == 13 && data[c - 1] == 10) break;
            }
            return Encoding.ASCII.GetString(data.ToArray());
        }

        static void SplitHostPort(string s, int def, out string host, out int port)
        {
            port = def; host = s;
            if (s.StartsWith("["))
            {
                int e = s.IndexOf(']');
                host = s.Substring(1, e - 1);
                if (e + 2 < s.Length) port = int.Parse(s.Substring(e + 2));
                return;
            }
            int i = s.LastIndexOf(':');
            if (i > 0 && s.IndexOf(':') == i) { host = s.Substring(0, i); port = int.Parse(s.Substring(i + 1)); }
        }

        static readonly string[] DohServers = {
            "https://1.1.1.1/dns-query?type=A&name=",
            "https://8.8.8.8/resolve?type=A&name=",
            "https://9.9.9.9:5053/dns-query?type=A&name="
        };

        static async Task<IPAddress[]> Resolve(string host)
        {
            IPAddress ip;
            if (IPAddress.TryParse(host, out ip)) return new[] { ip };
            Tuple<IPAddress[], DateTime> stale = null;
            lock (dnsCache)
            {
                Tuple<IPAddress[], DateTime> c;
                if (dnsCache.TryGetValue(host, out c))
                {
                    if (c.Item2 > DateTime.UtcNow) return c.Item1;
                    stale = c;
                }
            }
            foreach (string srv in DohServers)
            {
                try
                {
                    HttpWebRequest req = (HttpWebRequest)WebRequest.Create(srv + Uri.EscapeDataString(host));
                    req.Proxy = null;
                    req.Accept = "application/dns-json";
                    req.Timeout = 4000; req.ReadWriteTimeout = 4000;

                    Task<WebResponse> rt = req.GetResponseAsync();
                    if (await Task.WhenAny(rt, Task.Delay(4000)) != rt) { req.Abort(); throw new TimeoutException("zaman aşımı"); }
                    using (WebResponse resp = await rt)
                    using (StreamReader sr = new StreamReader(resp.GetResponseStream()))
                    {
                        Task<string> jt = sr.ReadToEndAsync();
                        if (await Task.WhenAny(jt, Task.Delay(4000)) != jt) { req.Abort(); throw new TimeoutException("zaman aşımı"); }
                        string json = await jt;
                        List<IPAddress> list = new List<IPAddress>();
                        foreach (Match m in Regex.Matches(json, "\"type\"\\s*:\\s*1\\s*,[^}]*?\"data\"\\s*:\\s*\"([0-9.]+)\""))
                            list.Add(IPAddress.Parse(m.Groups[1].Value));
                        if (list.Count > 0)
                        {
                            IPAddress[] arr = list.ToArray();
                            lock (dnsCache) dnsCache[host] = Tuple.Create(arr, DateTime.UtcNow.AddMinutes(10));
                            return arr;
                        }
                    }
                }
                catch (Exception e) { Log("DoH " + srv + ": " + e.Message); }
            }

            if (stale != null) return stale.Item1;
            Task<IPAddress[]> st = Dns.GetHostAddressesAsync(host);
            if (await Task.WhenAny(st, Task.Delay(5000)) != st) throw new TimeoutException("DNS zaman aşımı");
            List<IPAddress> ok = new List<IPAddress>();
            foreach (IPAddress a in await st)
                if (a.ToString() != "195.175.254.2" && !a.Equals(IPAddress.Any)) ok.Add(a);
            if (ok.Count == 0) throw new IOException("DNS engellendi: " + host);
            return ok.ToArray();
        }
    }
}
