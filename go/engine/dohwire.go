package engine

import (
	"bytes"
	"context"
	"errors"
	"io"
	"net/http"
)

var dohWireServers = []string{
	"https://1.1.1.1/dns-query",
	"https://8.8.8.8/dns-query",
	"https://9.9.9.9/dns-query",
}

func (r *resolver) Exchange(ctx context.Context, query []byte) ([]byte, error) {
	if len(query) < 12 {
		return nil, errors.New("geçersiz DNS sorgusu")
	}
	id := []byte{query[0], query[1]}
	q := append([]byte(nil), query...)
	q[0], q[1] = 0, 0
	for _, srv := range dohWireServers {
		req, err := http.NewRequestWithContext(ctx, "POST", srv, bytes.NewReader(q))
		if err != nil {
			continue
		}
		req.Header.Set("Content-Type", "application/dns-message")
		req.Header.Set("Accept", "application/dns-message")
		resp, err := r.client.Do(req)
		if err != nil {
			continue
		}
		body, err := io.ReadAll(io.LimitReader(resp.Body, 65535))
		resp.Body.Close()
		if err != nil || resp.StatusCode != 200 || len(body) < 12 {
			continue
		}
		body[0], body[1] = id[0], id[1]
		return body, nil
	}
	return nil, errors.New("DNS sunucularına ulaşılamadı")
}
