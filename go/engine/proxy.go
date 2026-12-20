package engine

import (
	"bufio"
	"context"
	"encoding/binary"
	"errors"
	"fmt"
	"io"
	"net"
	"net/http"
	"os"
	"strconv"
	"strings"
	"sync"
	"sync/atomic"
	"time"
)

type Stats struct {
	Active int64
	Total  int64
	Bytes  int64
}

type Server struct {
	Addr  string
	Log   func(format string, args ...any)
	Stats Stats

	res *resolver
	ln  net.Listener

	mu        sync.Mutex
	preferred map[string]Strategy
}

func New(addr string) *Server {
	return &Server{Addr: addr, Log: func(string, ...any) {}, res: newResolver(), preferred: map[string]Strategy{}}
}

func (s *Server) Start() error {
	ln, err := net.Listen("tcp", s.Addr)
	if err != nil {
		return err
	}
	s.ln = ln
	go func() {
		for {
			c, err := ln.Accept()
			if err != nil {
				return
			}
			go s.handle(c)
		}
	}()
	return nil
}

func (s *Server) Close() error {
	if s.ln != nil {
		return s.ln.Close()
	}
	return nil
}

func (s *Server) handle(client net.Conn) {
	atomic.AddInt64(&s.Stats.Active, 1)
	atomic.AddInt64(&s.Stats.Total, 1)
	defer atomic.AddInt64(&s.Stats.Active, -1)
	defer client.Close()

	br := bufio.NewReader(client)
	first, err := br.Peek(1)
	if err != nil {
		return
	}
	var host string
	var port int
	var plainReq []byte
	if first[0] == 5 {
		host, port, err = socksHandshake(br, client)
		if err == errUDP {
			s.udpAssociate(client)
			return
		}
	} else {
		host, port, plainReq, err = httpHandshake(br, client)
	}
	if err != nil {
		return
	}

	ctx, cancel := context.WithTimeout(context.Background(), 10*time.Second)
	ips, err := s.res.Resolve(ctx, host)
	cancel()
	if err != nil {
		s.Log("dns %s: %v", host, err)
		return
	}

	if plainReq != nil {
		remote, err := dial(ips, port)
		if err != nil {
			return
		}
		defer remote.Close()
		cut := strings.Index(string(plainReq), "\r\nHost:")
		if cut < 0 {
			cut = 1
		} else {
			cut += 8
		}
		writeParts(remote, plainReq[:cut], plainReq[cut:])
		s.relay(client, br, remote, nil)
		return
	}

	client.SetReadDeadline(time.Now().Add(15 * time.Second))
	hello, err := readTLSRecord(br)
	client.SetReadDeadline(time.Time{})
	if err != nil || len(hello) == 0 {
		return
	}
	if hello[0] != 0x16 {
		remote, err := dial(ips, port)
		if err != nil {
			return
		}
		defer remote.Close()
		remote.Write(hello)
		s.relay(client, br, remote, nil)
		return
	}

	start := s.preferredFor(host)
	for i := 0; i < int(strategyCount); i++ {
		st := Strategy((int(start) + i) % int(strategyCount))
		remote, err := dial(ips, port)
		if err != nil {
			return
		}
		if err := sendHello(remote, hello, st); err != nil {
			remote.Close()
			continue
		}
		remote.SetReadDeadline(time.Now().Add(6 * time.Second))
		firstResp := make([]byte, 16384)
		n, err := remote.Read(firstResp)
		remote.SetReadDeadline(time.Time{})
		if err != nil || n == 0 {
			s.Log("%s: %s yöntemi tutmadı (%v)", host, st, err)
			remote.Close()
			continue
		}
		s.setPreferred(host, st)
		if _, err := client.Write(firstResp[:n]); err != nil {
			remote.Close()
			return
		}
		atomic.AddInt64(&s.Stats.Bytes, int64(n))
		s.relay(client, br, remote, nil)
		remote.Close()
		return
	}
	s.Log("%s: hiçbir yöntem tutmadı", host)
}

func (s *Server) preferredFor(host string) Strategy {
	s.mu.Lock()
	defer s.mu.Unlock()
	if st, ok := s.preferred[host]; ok {
		return st
	}

	if v, err := strconv.Atoi(os.Getenv("TORVI_STRATEGY")); err == nil && v >= 0 && v < int(strategyCount) {
		return Strategy(v)
	}
	return SplitRecordAndTCP
}

func (s *Server) setPreferred(host string, st Strategy) {
	s.mu.Lock()
	s.preferred[host] = st
	s.mu.Unlock()
}

func (s *Server) relay(client net.Conn, br *bufio.Reader, remote net.Conn, _ []byte) {
	done := make(chan struct{}, 2)
	go func() { s.copyCount(remote, br); done <- struct{}{} }()
	go func() { s.copyCount(client, remote); done <- struct{}{} }()
	<-done
}

func (s *Server) copyCount(dst io.Writer, src io.Reader) {
	buf := make([]byte, 64*1024)
	for {
		n, err := src.Read(buf)
		if n > 0 {
			if _, werr := dst.Write(buf[:n]); werr != nil {
				return
			}
			atomic.AddInt64(&s.Stats.Bytes, int64(n))
		}
		if err != nil {
			return
		}
	}
}

func dial(ips []net.IP, port int) (net.Conn, error) {
	var last error
	for _, ip := range ips {
		c, err := net.DialTimeout("tcp", net.JoinHostPort(ip.String(), strconv.Itoa(port)), 8*time.Second)
		if err == nil {
			return c, nil
		}
		last = err
	}
	if last == nil {
		last = errors.New("adres yok")
	}
	return nil, last
}

func readTLSRecord(br *bufio.Reader) ([]byte, error) {
	hdr, err := br.Peek(5)
	if err != nil {
		return nil, err
	}
	if hdr[0] != 0x16 {
		n := br.Buffered()
		b := make([]byte, n)
		_, err := io.ReadFull(br, b)
		return b, err
	}
	l := int(binary.BigEndian.Uint16(hdr[3:5]))
	if l > 16384 {
		l = 16384
	}
	b := make([]byte, 5+l)
	_, err = io.ReadFull(br, b)
	return b, err
}

func httpHandshake(br *bufio.Reader, client net.Conn) (string, int, []byte, error) {
	req, err := http.ReadRequest(br)
	if err != nil {
		return "", 0, nil, err
	}
	if req.Method == http.MethodConnect {
		host, ps, err := net.SplitHostPort(req.Host)
		if err != nil {
			host, ps = req.Host, "443"
		}
		port, _ := strconv.Atoi(ps)
		_, err = client.Write([]byte("HTTP/1.1 200 Connection established\r\n\r\n"))
		return host, port, nil, err
	}

	host := req.URL.Hostname()
	port := 80
	if p := req.URL.Port(); p != "" {
		port, _ = strconv.Atoi(p)
	}
	req.RequestURI = ""
	req.Header.Del("Proxy-Connection")
	req.Header.Del("Proxy-Authorization")
	var sb strings.Builder
	fmt.Fprintf(&sb, "%s %s HTTP/1.1\r\nHost: %s\r\n", req.Method, req.URL.RequestURI(), req.Host)
	req.Header.Write(&sb)
	sb.WriteString("\r\n")
	out := []byte(sb.String())
	if req.Body != nil && req.ContentLength > 0 {
		body, _ := io.ReadAll(io.LimitReader(req.Body, req.ContentLength))
		out = append(out, body...)
	}
	return host, port, out, nil
}

func socksHandshake(br *bufio.Reader, client net.Conn) (string, int, error) {
	hdr := make([]byte, 2)
	if _, err := io.ReadFull(br, hdr); err != nil {
		return "", 0, err
	}
	if _, err := io.ReadFull(br, make([]byte, hdr[1])); err != nil {
		return "", 0, err
	}
	client.Write([]byte{5, 0})
	req := make([]byte, 4)
	if _, err := io.ReadFull(br, req); err != nil {
		return "", 0, err
	}
	if req[1] != 1 && req[1] != 3 {
		client.Write([]byte{5, 7, 0, 1, 0, 0, 0, 0, 0, 0})
		return "", 0, errors.New("desteklenmeyen SOCKS komutu")
	}
	var host string
	switch req[3] {
	case 1:
		b := make([]byte, 4)
		io.ReadFull(br, b)
		host = net.IP(b).String()
	case 4:
		b := make([]byte, 16)
		io.ReadFull(br, b)
		host = net.IP(b).String()
	default:
		l := make([]byte, 1)
		io.ReadFull(br, l)
		b := make([]byte, l[0])
		io.ReadFull(br, b)
		host = string(b)
	}
	p := make([]byte, 2)
	if _, err := io.ReadFull(br, p); err != nil {
		return "", 0, err
	}
	if req[1] == 3 {
		return host, int(binary.BigEndian.Uint16(p)), errUDP
	}
	client.Write([]byte{5, 0, 0, 1, 0, 0, 0, 0, 0, 0})
	return host, int(binary.BigEndian.Uint16(p)), nil
}
