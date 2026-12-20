package main

import (
	"flag"
	"fmt"
	"net"
	"os"
	"os/signal"
	"strconv"
	"sync/atomic"
	"syscall"
	"time"

	t2s "github.com/xjasonlyu/tun2socks/v2/engine"

	"torvi/engine"
)

func main() {
	port := flag.Int("port", 10808, "")
	sock := flag.String("sock", "", "")
	flag.Parse()

	addr := "127.0.0.1:" + strconv.Itoa(*port)
	s := engine.New(addr)
	if err := s.Start(); err != nil {
		fmt.Println("E", err)
		os.Exit(2)
	}

	os.Remove(*sock)
	ln, err := net.ListenUnix("unix", &net.UnixAddr{Name: *sock, Net: "unix"})
	if err != nil {
		fmt.Println("E", err)
		os.Exit(2)
	}
	defer os.Remove(*sock)

	go func() {
		running := false
		for {
			c, err := ln.AcceptUnix()
			if err != nil {
				return
			}
			fd, err := recvFD(c)
			c.Close()
			if err != nil {
				fmt.Println("E", err)
				continue
			}
			if running {
				t2s.Stop()
			}
			t2s.Insert(&t2s.Key{
				Device:     "fd://" + strconv.Itoa(fd),
				Proxy:      "socks5://" + addr,
				MTU:        1500,
				LogLevel:   "silent",
				UDPTimeout: time.Minute,
			})
			t2s.Start()
			running = true
			fmt.Println("R")
		}
	}()

	sig := make(chan os.Signal, 1)
	signal.Notify(sig, os.Interrupt, syscall.SIGTERM)
	tick := time.NewTicker(time.Second)
	for {
		select {
		case <-sig:
			ln.Close()
			return
		case <-tick.C:
			fmt.Printf("S %d %d\n", atomic.LoadInt64(&s.Stats.Active), atomic.LoadInt64(&s.Stats.Bytes))
		}
	}
}

func recvFD(c *net.UnixConn) (int, error) {
	buf := make([]byte, 16)
	oob := make([]byte, syscall.CmsgSpace(4*4))
	c.SetReadDeadline(time.Now().Add(10 * time.Second))
	_, oobn, _, _, err := c.ReadMsgUnix(buf, oob)
	if err != nil {
		return -1, err
	}
	msgs, err := syscall.ParseSocketControlMessage(oob[:oobn])
	if err != nil {
		return -1, err
	}
	for _, m := range msgs {
		fds, err := syscall.ParseUnixRights(&m)
		if err == nil && len(fds) > 0 {
			return fds[0], nil
		}
	}
	return -1, fmt.Errorf("tünel bulunamadı")
}
