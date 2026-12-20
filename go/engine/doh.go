package engine

import (
	"context"
	"crypto/tls"
	"encoding/json"
	"errors"
	"net"
	"net/http"
	"net/url"
	"sync"
	"time"
)

var dohServers = []string{
	"https://1.1.1.1/dns-query",
	"https://8.8.8.8/resolve",
	"https://9.9.9.9:5053/dns-query",
}

type cacheEntry struct {
	ips     []net.IP
	expires time.Time
}

type resolver struct {
	mu     sync.Mutex
	cache  map[string]cacheEntry
	client *http.Client
}

func newResolver() *resolver {
	tr := &http.Transport{
		Proxy:               nil,
		TLSClientConfig:     &tls.Config{MinVersion: tls.VersionTLS12},
		MaxIdleConnsPerHost: 4,
		IdleConnTimeout:     60 * time.Second,
	}
	return &resolver{cache: map[string]cacheEntry{}, client: &http.Client{Transport: tr, Timeout: 5 * time.Second}}
}

type dohAnswer struct {
	Answer []struct {
		Type int    `json:"type"`
		Data string `json:"data"`
		TTL  int    `json:"TTL"`
	} `json:"Answer"`
}

func (r *resolver) Resolve(ctx context.Context, host string) ([]net.IP, error) {
	if ip := net.ParseIP(host); ip != nil {
		return []net.IP{ip}, nil
	}
	r.mu.Lock()
	if e, ok := r.cache[host]; ok && time.Now().Before(e.expires) {
		r.mu.Unlock()
		return e.ips, nil
	}
	r.mu.Unlock()

	for _, srv := range dohServers {
		req, _ := http.NewRequestWithContext(ctx, "GET", srv+"?type=A&name="+url.QueryEscape(host), nil)
		req.Header.Set("Accept", "application/dns-json")
		resp, err := r.client.Do(req)
		if err != nil {
			continue
		}
		var a dohAnswer
		err = json.NewDecoder(resp.Body).Decode(&a)
		resp.Body.Close()
		if err != nil {
			continue
		}
		var ips []net.IP
		ttl := 600
		for _, ans := range a.Answer {
			if ans.Type == 1 {
				if ip := net.ParseIP(ans.Data); ip != nil {
					ips = append(ips, ip)
					if ans.TTL > 0 && ans.TTL < ttl {
						ttl = ans.TTL
					}
				}
			}
		}
		if len(ips) > 0 {
			if ttl < 60 {
				ttl = 60
			}
			r.mu.Lock()
			r.cache[host] = cacheEntry{ips, time.Now().Add(time.Duration(ttl) * time.Second)}
			r.mu.Unlock()
			return ips, nil
		}
	}

	addrs, err := net.DefaultResolver.LookupIPAddr(ctx, host)
	if err != nil {
		return nil, err
	}
	if len(addrs) == 0 {
		return nil, errors.New("adres bulunamadı")
	}
	out := make([]net.IP, 0, len(addrs))
	for _, a := range addrs {
		out = append(out, a.IP)
	}
	return out, nil
}
