# Privacy

Torvi has no telemetry, analytics or crash reporting. It does not create an account and does not keep logs on disk.

Torvi makes two kinds of connections on its own.

DNS over HTTPS queries, sent when an application asks Torvi to connect to a hostname:

- `https://1.1.1.1` (Cloudflare)
- `https://8.8.8.8` (Google)
- `https://9.9.9.9` (Quad9)

These queries contain the hostname being resolved, as any DNS query would. The providers' own privacy policies apply to them.

On Windows, an update check: shortly after start and then every 12 hours, Torvi requests `https://api.github.com/repos/cl5w/Torvi/releases/latest`. The request carries only a `User-Agent: Torvi/<version>` header. If a newer version exists, nothing is downloaded until you click the update link; the file is then fetched from GitHub and checked against the published SHA-256 checksum (and, for signed builds, against the Authenticode signature of the running copy) before it replaces the old one. The check can be turned off in Settings. GitHub's privacy statement applies to these requests.

All other traffic goes directly from your device to the server the application asked for. Torvi does not send it anywhere else and does not read its contents beyond the TLS ClientHello needed to split it.

Settings are stored locally: on Windows in `HKCU\Software\Torvi`, on Android in the app's private storage.

On Windows, `Torvi.exe --uninstall` removes everything Torvi created.
