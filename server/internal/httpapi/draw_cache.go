package httpapi

import (
	"baybay-server/internal/gacha"
	"baybay-server/internal/store"
	"reflect"
	"sync"
	"time"
)

// Never cache player data. The database snapshot supplies the current banner
// on every draw so closing it or changing its rates bypasses validation cache.
type drawCache struct {
	mu     sync.Mutex
	until  time.Time
	planes map[string]store.Aircraft
	valid  map[string]store.GachaBanner
}

func (c *drawCache) rules(tx store.Store, b store.GachaBanner) (map[string]store.Aircraft, bool, error) {
	c.mu.Lock()
	defer c.mu.Unlock()
	if !time.Now().Before(c.until) {
		all, e := tx.ListAircrafts(nil)
		if e != nil {
			return nil, false, e
		}
		catalog := make(map[string]store.Aircraft, len(all))
		for _, p := range all {
			catalog[p.ID] = p
		}
		c.planes = catalog
		c.valid = make(map[string]store.GachaBanner)
		c.until = time.Now().Add(15 * time.Second)
	}
	if prev, ok := c.valid[b.BannerID]; !ok || !reflect.DeepEqual(prev, b) {
		if !gacha.Valid(b, c.planes) {
			return nil, false, nil
		}
		c.valid[b.BannerID] = b
	}
	return c.planes, true, nil
}
