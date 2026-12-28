// Local fixture for -factoryApiTest -delayTest. Run only with the disposable JSON server on 18764.
package main

import (
	"log"
	"net/http"
	"net/http/httputil"
	"net/url"
	"strings"
	"sync/atomic"
	"time"
)

func main() {
	target, _ := url.Parse("http://127.0.0.1:18764")
	p := httputil.NewSingleHostReverseProxy(target)
	var n atomic.Int32
	p.ModifyResponse = func(r *http.Response) error {
		if strings.HasPrefix(r.Request.URL.Path, "/api/gacha/pull") {
			count := n.Add(1)
			log.Printf("request=%d status=%d", count, r.StatusCode)
			if count == 1 {
				time.Sleep(3200 * time.Millisecond)
				r.Body.Close()
				r.Body = http.NoBody
				r.StatusCode = 504
				r.Status = "504 Gateway Timeout"
				r.ContentLength = 0
				r.Header.Del("Content-Length")
				return nil
			}
			time.Sleep(300 * time.Millisecond)
		}
		return nil
	}
	log.Fatal(http.ListenAndServe("127.0.0.1:18765", p))
}
