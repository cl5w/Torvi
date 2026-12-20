package main

import (
	"flag"
	"fmt"
	"net"
	"os"
	"os/signal"
	"strings"
	"sync/atomic"
	"syscall"
	"time"

	"torvi/engine"
)

const version = "1.0.0"

var tr = strings.HasPrefix(strings.ToLower(os.Getenv("LANG")), "tr") || strings.HasPrefix(strings.ToLower(os.Getenv("LC_ALL")), "tr")

func msg(trText, enText string) string {
	if tr {
		return trText
	}
	return enText
}

func main() {
	port := flag.Int("port", 8881, msg("proxy bağlantı noktası", "proxy port"))
	noSys := flag.Bool("no-system-proxy", false, msg("sistem proxy ayarına dokunma", "do not change system proxy settings"))
	verbose := flag.Bool("v", false, msg("ayrıntılı günlük", "verbose log"))
	flag.Usage = usage
	flag.Parse()
	addr := fmt.Sprintf("127.0.0.1:%d", *port)

	switch flag.Arg(0) {
	case "", "run":
		run(addr, *port, *noSys, *verbose)
	case "install":
		exitOn(installAutostart(*port))
		fmt.Println(msg("Torvi artık oturum açıldığında otomatik başlayacak.", "Torvi will now start automatically when you sign in."))
	case "uninstall":
		exitOn(uninstallAutostart())
		setSystemProxy(false, *port)
		fmt.Println(msg("Otomatik başlatma kaldırıldı, proxy ayarı geri alındı.", "Autostart removed and proxy settings restored."))
	case "off":
		setSystemProxy(false, *port)
		fmt.Println(msg("Sistem proxy ayarı geri alındı.", "System proxy settings restored."))
	case "status":
		status(addr)
	case "version":
		fmt.Println("Torvi " + version)
	default:
		usage()
		os.Exit(2)
	}
}

func usage() {
	fmt.Fprintf(os.Stderr, "Torvi %s\n\n", version)
	fmt.Fprintln(os.Stderr, msg(`Kullanım:
  torvi              Başlat ve sistem proxy'sini ayarla (Ctrl+C ile kapat)
  torvi install      Oturum açılışında otomatik başlat
  torvi uninstall    Otomatik başlatmayı kaldır
  torvi status       Durumu göster
  torvi off          Sistem proxy ayarını geri al

Seçenekler:`, `Usage:
  torvi              Start and set the system proxy (Ctrl+C to stop)
  torvi install      Start automatically at sign-in
  torvi uninstall    Remove autostart
  torvi status       Show status
  torvi off          Restore system proxy settings

Options:`))
	flag.PrintDefaults()
}

func exitOn(err error) {
	if err != nil {
		fmt.Fprintln(os.Stderr, "Torvi:", err)
		os.Exit(1)
	}
}

func run(addr string, port int, noSys, verbose bool) {
	if found := findConflicts(); len(found) > 0 {
		fmt.Println(msg("Uyarı: Torvi ile çakışabilecek araçlar çalışıyor:", "Warning: tools that may conflict with Torvi are running:"))
		for _, f := range found {
			fmt.Println("  • " + f)
		}
		fmt.Println(msg("Durdurmak için örneğin: sudo systemctl disable --now zapret", "To stop them, for example: sudo systemctl disable --now zapret"))
		fmt.Println()
	}

	s := engine.New(addr)
	if verbose {
		s.Log = func(f string, a ...any) { fmt.Printf(time.Now().Format("15:04:05")+" "+f+"\n", a...) }
	}
	if err := s.Start(); err != nil {
		fmt.Fprintln(os.Stderr, msg("Bağlantı noktası açılamadı: ", "Could not open port: ")+err.Error())
		os.Exit(2)
	}
	if !noSys {
		if err := setSystemProxy(true, port); err != nil {
			fmt.Println(msg("Sistem proxy'si otomatik ayarlanamadı: ", "Could not set the system proxy automatically: ") + err.Error())
			fmt.Println(msg("Uygulamalarda proxy olarak elle şunu girin: ", "Set this as the proxy in your apps manually: ") + addr)
		}
	}
	fmt.Println(msg("Torvi çalışıyor: ", "Torvi is running: ") + addr + msg("  (kapatmak için Ctrl+C)", "  (Ctrl+C to stop)"))

	sig := make(chan os.Signal, 1)
	signal.Notify(sig, os.Interrupt, syscall.SIGTERM)
	tick := time.NewTicker(time.Second)
	isTTY := isTerminal()
	for {
		select {
		case <-sig:
			if !noSys {
				setSystemProxy(false, port)
			}
			s.Close()
			fmt.Println()
			fmt.Println(msg("Torvi kapatıldı, proxy ayarı geri alındı.", "Torvi stopped, proxy settings restored."))
			return
		case <-tick.C:
			if isTTY {
				fmt.Printf("\r  %s: %d   %s: %s      ", msg("Etkin bağlantı", "Active"), atomic.LoadInt64(&s.Stats.Active),
					msg("Aktarılan veri", "Transferred"), formatBytes(atomic.LoadInt64(&s.Stats.Bytes)))
			}
		}
	}
}

func status(addr string) {
	c, err := net.DialTimeout("tcp", addr, time.Second)
	if err == nil {
		c.Close()
		fmt.Println(msg("Torvi çalışıyor: ", "Torvi is running: ") + addr)
	} else {
		fmt.Println(msg("Torvi çalışmıyor.", "Torvi is not running."))
	}
	fmt.Println(msg("Otomatik başlatma: ", "Autostart: ") + yesNo(autostartInstalled()))
}

func yesNo(b bool) string {
	if b {
		return msg("açık", "on")
	}
	return msg("kapalı", "off")
}

func formatBytes(b int64) string {
	u := []string{"B", "KB", "MB", "GB", "TB"}
	v := float64(b)
	i := 0
	for v >= 1024 && i < len(u)-1 {
		v /= 1024
		i++
	}
	if i == 0 {
		return fmt.Sprintf("%.0f %s", v, u[i])
	}
	return fmt.Sprintf("%.1f %s", v, u[i])
}

func isTerminal() bool {
	fi, err := os.Stdout.Stat()
	return err == nil && fi.Mode()&os.ModeCharDevice != 0
}
