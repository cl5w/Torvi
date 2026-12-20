<img src="logo/torvi-1024.png" width="88" align="right" alt="">

# Torvi

Torvi is a small local proxy that gets around SNI-based DPI blocking. It runs entirely on your machine: no remote server, no account, no driver.

[Türkçe](README.tr.md)

## How it works

Most ISP-level blocking inspects the TLS ClientHello and drops or resets the connection when the SNI matches a blocklist. Torvi accepts connections on `127.0.0.1:8881` (HTTP CONNECT and SOCKS5) and, for TLS traffic, splits the ClientHello so that the hostname is spread across separate TCP segments. The server reassembles it normally; a middlebox that looks at single packets does not.

There are four split strategies. If the server resets the connection or does not answer the ClientHello within six seconds, Torvi retries with the next strategy and the next address, and remembers what worked for that host. The cache is cleared when the network changes.

Name resolution goes through DNS over HTTPS (Cloudflare, Google and Quad9, in that order of preference), which avoids DNS-level blocking and poisoned answers.

Torvi does not encrypt or tunnel your traffic. It only changes how the first packets of a TLS connection are sent. Your ISP can still see which IP addresses you connect to.

## Platforms

| Platform | Form | Notes |
| --- | --- | --- |
| Windows 10/11 | `Torvi.exe`, single file, ~140 KB | Sets the system proxy for the current user. Uses .NET Framework 4, which ships with Windows. |
| Linux | `torvi-linux-amd64`, `torvi-linux-arm64` | Command line. Sets the proxy on GNOME and KDE; elsewhere point applications at `127.0.0.1:8881`. |
| Android 5.0+ | APK | Local `VpnService` + tun2socks feeding the same engine; the VPN is local and does not route anything to a remote server. Per-app selection is supported. |

Applications that ignore the system proxy (most games, some launchers) are not affected by Torvi on Windows and Linux.

## Windows

Download `Torvi.exe` from [Releases](../../releases) and run it. Each release lists the SHA-256 of the file; v1.0.0 is on [VirusTotal](https://www.virustotal.com/gui/file/243b13fe14875d29b6e088260f716e1010e6df965e6cb79b531ddaaec340ca2e). No installation is required. On first start Torvi enables itself and sets the per-user system proxy; clicking the ring turns it off and disables the proxy again. Closing the window keeps it in the tray; **Settings → Quit** exits completely and disables the proxy.

If GoodbyeDPI, zapret or a similar tool is running, Torvi lists it and asks before stopping it. Nothing is changed without confirmation, and their files are left in place.

Torvi checks GitHub for a newer release twice a day. When one is available, a link appears under the ring; clicking it downloads the new build, verifies its checksum and signature, and restarts. The check can be turned off in Settings.

To remove Torvi, quit it, run `Torvi.exe --uninstall` once, then delete the file. This removes the startup entry, the Start menu shortcut and `HKCU\Software\Torvi`.

## Linux

```
chmod +x torvi-linux-amd64
./torvi-linux-amd64              run in the foreground (Ctrl+C to stop)
./torvi-linux-amd64 install      start automatically on login
./torvi-linux-amd64 uninstall    remove autostart
./torvi-linux-amd64 off          restore proxy settings
```

`TORVI_STRATEGY=0..3` forces the first strategy, `-v` enables verbose logging. No root access is needed.

## Building

Windows, using the C# compiler that comes with .NET Framework:

```
build.bat
```

Linux engine (Go 1.26 or newer):

```
cd go
CGO_ENABLED=0 GOOS=linux GOARCH=amd64 go build -trimpath -ldflags "-s -w" -o torvi-linux-amd64 ./cmd/torvi
```

Android is built without Gradle; see `android/build.ps1`. It needs Android build-tools 35, platform 35, a JDK 17 and Go.

Release binaries are built by GitHub Actions from tagged commits (`.github/workflows/build.yml`). Each release includes SHA-256 checksums.

## Code signing policy

Free code signing provided by [SignPath.io](https://about.signpath.io), certificate by [SignPath Foundation](https://signpath.org).

Only Windows binaries built by this repository's GitHub Actions workflow from a tagged commit are submitted for signing. Every signing request is approved manually.

| Role | Members |
| --- | --- |
| Committers and reviewers | [cl5w](https://github.com/cl5w) |
| Approvers | [cl5w](https://github.com/cl5w) |

## Privacy

Torvi does not collect, store or send any data about you. Apart from DNS over HTTPS and the update check, it makes no connections of its own; see [PRIVACY.md](PRIVACY.md) for details.

## License

[MIT](LICENSE). The Android build includes [tun2socks](https://github.com/xjasonlyu/tun2socks) (MIT) and its dependencies.
