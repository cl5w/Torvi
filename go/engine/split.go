package engine

import (
	"net"
	"time"
)

type Strategy int

const (
	SplitRecordAndTCP Strategy = iota
	SplitTCPOnly
	SplitManyRecords
	SplitTinySegments
	strategyCount
)

func (s Strategy) String() string {
	return [...]string{"record+tcp", "tcp", "many-records", "tiny-segments"}[s]
}

func findSNI(b []byte) int {
	defer func() { recover() }()
	if len(b) < 6 || b[0] != 0x16 || b[5] != 1 {
		return -1
	}
	p := 5 + 4 + 2 + 32
	p += 1 + int(b[p])
	p += 2 + (int(b[p])<<8 | int(b[p+1]))
	p += 1 + int(b[p])
	extEnd := p + 2 + (int(b[p])<<8 | int(b[p+1]))
	p += 2
	for p+4 <= extEnd && p+4 <= len(b) {
		typ := int(b[p])<<8 | int(b[p+1])
		l := int(b[p+2])<<8 | int(b[p+3])
		if typ == 0 {
			return p + 4 + 5
		}
		p += 4 + l
	}
	return -1
}

func record(hdr []byte, payload []byte) []byte {
	out := make([]byte, 5+len(payload))
	copy(out, hdr[:3])
	out[3] = byte(len(payload) >> 8)
	out[4] = byte(len(payload))
	copy(out[5:], payload)
	return out
}

func writeParts(c net.Conn, parts ...[]byte) error {
	for i, p := range parts {
		if len(p) == 0 {
			continue
		}
		if _, err := c.Write(p); err != nil {
			return err
		}
		if i < len(parts)-1 {
			time.Sleep(5 * time.Millisecond)
		}
	}
	return nil
}

func sendHello(c net.Conn, hello []byte, s Strategy) error {
	if tc, ok := c.(*net.TCPConn); ok {
		tc.SetNoDelay(true)
	}
	payload := hello[5:]
	sni := findSNI(hello)
	cut := len(payload) / 2
	if sni > 0 {
		cut = sni - 5 + 2
	}
	if cut <= 0 || cut >= len(payload) {
		cut = 1
	}

	switch s {
	case SplitRecordAndTCP:
		r1 := record(hello, payload[:cut])
		r2 := record(hello, payload[cut:])
		return writeParts(c, r1[:1], r1[1:], r2)

	case SplitTCPOnly:
		at := 5 + cut
		return writeParts(c, hello[:1], hello[1:at], hello[at:])

	case SplitManyRecords:

		start, end := cut-2, cut+24
		if start < 1 {
			start = 1
		}
		if end > len(payload) {
			end = len(payload)
		}
		parts := [][]byte{record(hello, payload[:start])}
		for i := start; i < end; i += 4 {
			j := i + 4
			if j > end {
				j = end
			}
			parts = append(parts, record(hello, payload[i:j]))
		}
		parts = append(parts, record(hello, payload[end:]))
		var all []byte
		for _, p := range parts {
			all = append(all, p...)
		}
		return writeParts(c, all[:1], all[1:])

	case SplitTinySegments:
		n := 5 + cut + 8
		if n > len(hello) {
			n = len(hello)
		}
		var parts [][]byte
		for i := 0; i < n; i++ {
			parts = append(parts, hello[i:i+1])
		}
		parts = append(parts, hello[n:])
		return writeParts(c, parts...)
	}
	_, err := c.Write(hello)
	return err
}
