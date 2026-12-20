package main

import (
	"errors"
	"fmt"
	"os"
	"os/exec"
	"path/filepath"
	"strconv"
	"strings"
)

func has(cmd string) bool { _, err := exec.LookPath(cmd); return err == nil }

func runQuiet(name string, args ...string) error {
	return exec.Command(name, args...).Run()
}

func setSystemProxy(on bool, port int) error {
	p := strconv.Itoa(port)
	done := false
	var errs []string

	if has("gsettings") {
		var err error
		if on {
			for _, kind := range []string{"http", "https"} {
				runQuiet("gsettings", "set", "org.gnome.system.proxy."+kind, "host", "127.0.0.1")
				runQuiet("gsettings", "set", "org.gnome.system.proxy."+kind, "port", p)
			}
			runQuiet("gsettings", "set", "org.gnome.system.proxy", "ignore-hosts", "['localhost', '127.0.0.0/8', '::1', '10.0.0.0/8', '172.16.0.0/12', '192.168.0.0/16', '100.64.0.0/10']")
			err = runQuiet("gsettings", "set", "org.gnome.system.proxy", "mode", "manual")
		} else {
			err = runQuiet("gsettings", "set", "org.gnome.system.proxy", "mode", "none")
		}
		if err == nil {
			done = true
		} else {
			errs = append(errs, "gsettings: "+err.Error())
		}
	}

	for _, kw := range []string{"kwriteconfig6", "kwriteconfig5"} {
		if !has(kw) {
			continue
		}
		set := func(key, val string) error {
			return runQuiet(kw, "--file", "kioslaverc", "--group", "Proxy Settings", "--key", key, val)
		}
		var err error
		if on {
			set("httpProxy", "http://127.0.0.1 "+p)
			set("httpsProxy", "http://127.0.0.1 "+p)
			set("NoProxyFor", "localhost,127.0.0.1,::1")
			err = set("ProxyType", "1")
		} else {
			err = set("ProxyType", "0")
		}
		if err == nil {
			done = true
			runQuiet("dbus-send", "--type=signal", "/KIO/Scheduler", "org.kde.KIO.Scheduler.reparseSlaveConfiguration", "string:")
		} else {
			errs = append(errs, kw+": "+err.Error())
		}
		break
	}

	if !done {
		if len(errs) > 0 {
			return errors.New(strings.Join(errs, "; "))
		}
		return errors.New(msg("desteklenen masaüstü bulunamadı (GNOME veya KDE)", "no supported desktop found (GNOME or KDE)"))
	}
	return nil
}

func serviceFile() string {
	cfg, _ := os.UserConfigDir()
	return filepath.Join(cfg, "systemd", "user", "torvi.service")
}

func desktopFile() string {
	cfg, _ := os.UserConfigDir()
	return filepath.Join(cfg, "autostart", "torvi.desktop")
}

func installAutostart(port int) error {
	exe, err := os.Executable()
	if err != nil {
		return err
	}
	exe, _ = filepath.EvalSymlinks(exe)
	if has("systemctl") && runQuiet("systemctl", "--user", "show-environment") == nil {
		unit := fmt.Sprintf(`[Unit]
Description=Torvi - DPI bypass proxy
After=graphical-session.target network-online.target

[Service]
ExecStart=%q -port %d
ExecStop=%q off -port %d
Restart=on-failure
RestartSec=3

[Install]
WantedBy=default.target
`, exe, port, exe, port)
		if err := os.MkdirAll(filepath.Dir(serviceFile()), 0o755); err != nil {
			return err
		}
		if err := os.WriteFile(serviceFile(), []byte(unit), 0o644); err != nil {
			return err
		}
		runQuiet("systemctl", "--user", "daemon-reload")
		return runQuiet("systemctl", "--user", "enable", "--now", "torvi.service")
	}

	entry := fmt.Sprintf("[Desktop Entry]\nType=Application\nName=Torvi\nExec=%q -port %d\nX-GNOME-Autostart-enabled=true\nNoDisplay=true\n", exe, port)
	if err := os.MkdirAll(filepath.Dir(desktopFile()), 0o755); err != nil {
		return err
	}
	return os.WriteFile(desktopFile(), []byte(entry), 0o644)
}

func uninstallAutostart() error {
	if _, err := os.Stat(serviceFile()); err == nil {
		runQuiet("systemctl", "--user", "disable", "--now", "torvi.service")
		os.Remove(serviceFile())
		runQuiet("systemctl", "--user", "daemon-reload")
	}
	os.Remove(desktopFile())
	return nil
}

func autostartInstalled() bool {
	if _, err := os.Stat(serviceFile()); err == nil {
		return true
	}
	_, err := os.Stat(desktopFile())
	return err == nil
}

func findConflicts() []string {
	names := map[string]string{"nfqws": "zapret (nfqws)", "nfqws2": "zapret2 (nfqws2)", "tpws": "zapret (tpws)",
		"ciadpi": "ByeDPI", "byedpi": "ByeDPI", "spoofdpi": "SpoofDPI", "goodbyedpi": "GoodbyeDPI"}
	seen := map[string]bool{}
	var out []string
	entries, _ := os.ReadDir("/proc")
	for _, e := range entries {
		if _, err := strconv.Atoi(e.Name()); err != nil {
			continue
		}
		b, err := os.ReadFile(filepath.Join("/proc", e.Name(), "comm"))
		if err != nil {
			continue
		}
		if label, ok := names[strings.TrimSpace(string(b))]; ok && !seen[label] {
			seen[label] = true
			out = append(out, label)
		}
	}
	return out
}
