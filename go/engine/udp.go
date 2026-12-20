package engine

import (
	"context"
	"encoding/binary"
	"errors"
	"net"
	"sync"
	"sync/atomic"
	"time"
)

var errUDP = errors.New("udp associate")

func (s *Server) udpAssociate(ctrl net.Conn) {
	host, _, _ := net.SplitHostPort(ctrl.LocalAddr().String())
	relay, err := net.ListenUDP("udp", &net.UDPAddr{IP: net.ParseIP(host)})
	if err != nil {
		ctrl.Write([]byte{5, 1, 0, 1, 0, 0, 0, 0, 0, 0})
		return
	}
	defer relay.Close()

	la := relay.LocalAddr().(*net.UDPAddr)
	reply := []byte{5, 0, 0, 1}
	ip4 := la.IP.To4()
	if ip4 == nil {
		ip4 = net.IPv4(127, 0, 0, 1).To4()
	}
	reply = append(reply, ip4...)
	reply = binary.BigEndian.AppendUint16(reply, uint16(la.Port))
	if _, err := ctrl.Write(reply); err != nil {
		return
	}

	out, err := net.ListenUDP("udp", nil)
	if err != nil {
		return
	}
	defer out.Close()

	var mu sync.Mutex
	var client *net.UDPAddr

	go func() {
		b := make([]byte, 1)
		ctrl.Read(b)
		relay.Close()
		out.Close()
	}()

	go func() {
		buf := make([]byte, 65535)
		for {
			n, from, err := out.ReadFromUDP(buf)
			if err != nil {
				return
			}
			mu.Lock()
			c := client
			mu.Unlock()
			if c == nil {
				continue
			}
			pkt := socksUDPHeader(from.IP, from.Port)
			pkt = append(pkt, buf[:n]...)
			relay.WriteToUDP(pkt, c)
			atomic.AddInt64(&s.Stats.Bytes, int64(n))
		}
	}()

	buf := make([]byte, 65535)
	for {
		relay.SetReadDeadline(time.Now().Add(2 * time.Minute))
		n, from, err := relay.ReadFromUDP(buf)
		if err != nil {
			return
		}
		mu.Lock()
		client = from
		mu.Unlock()

		dstHost, dstPort, payload, ok := parseSocksUDP(buf[:n])
		if !ok {
			continue
		}
		atomic.AddInt64(&s.Stats.Bytes, int64(len(payload)))

		if dstPort == 53 {
			q := append([]byte(nil), payload...)
			srcIP, srcPort := dstHost, dstPort
			go func() {
				ctx, cancel := context.WithTimeout(context.Background(), 6*time.Second)
				defer cancel()
				ans := emptyAAAA(q)
				if ans == nil {
					var err error
					ans, err = s.res.Exchange(ctx, q)
					if err != nil {
						return
					}
				}
				ip := net.ParseIP(srcIP)
				if ip == nil {
					ip = net.IPv4zero
				}
				pkt := socksUDPHeader(ip, srcPort)
				pkt = append(pkt, ans...)
				relay.WriteToUDP(pkt, from)
			}()
			continue
		}

		if dstPort == 443 {
			continue
		}
		ip := net.ParseIP(dstHost)
		if ip == nil {
			ctx, cancel := context.WithTimeout(context.Background(), 5*time.Second)
			ips, err := s.res.Resolve(ctx, dstHost)
			cancel()
			if err != nil || len(ips) == 0 {
				continue
			}
			ip = ips[0]
		}
		out.WriteToUDP(payload, &net.UDPAddr{IP: ip, Port: dstPort})
	}
}

func socksUDPHeader(ip net.IP, port int) []byte {
	h := []byte{0, 0, 0}
	if v4 := ip.To4(); v4 != nil {
		h = append(h, 1)
		h = append(h, v4...)
	} else {
		h = append(h, 4)
		h = append(h, ip.To16()...)
	}
	return binary.BigEndian.AppendUint16(h, uint16(port))
}

func parseSocksUDP(b []byte) (string, int, []byte, bool) {
	if len(b) < 10 || b[2] != 0 {
		return "", 0, nil, false
	}
	p := 4
	var host string
	switch b[3] {
	case 1:
		host = net.IP(b[p : p+4]).String()
		p += 4
	case 4:
		if len(b) < p+16+2 {
			return "", 0, nil, false
		}
		host = net.IP(b[p : p+16]).String()
		p += 16
	case 3:
		l := int(b[p])
		p++
		if len(b) < p+l+2 {
			return "", 0, nil, false
		}
		host = string(b[p : p+l])
		p += l
	default:
		return "", 0, nil, false
	}
	if len(b) < p+2 {
		return "", 0, nil, false
	}
	port := int(binary.BigEndian.Uint16(b[p : p+2]))
	return host, port, b[p+2:], true
}

func emptyAAAA(q []byte) []byte {
	if len(q) < 12 || binary.BigEndian.Uint16(q[4:6]) != 1 {
		return nil
	}
	p := 12
	for p < len(q) && q[p] != 0 {
		p += int(q[p]) + 1
	}
	p++
	if p+4 > len(q) || binary.BigEndian.Uint16(q[p:p+2]) != 28 {
		return nil
	}
	r := append([]byte(nil), q[:p+4]...)
	r[2] = 0x80 | (q[2] & 0x01)
	r[3] = 0x80
	binary.BigEndian.PutUint16(r[6:8], 0)
	binary.BigEndian.PutUint16(r[8:10], 0)
	binary.BigEndian.PutUint16(r[10:12], 0)
	return r
}