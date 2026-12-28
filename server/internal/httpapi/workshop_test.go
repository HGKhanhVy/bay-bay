package httpapi

import (
	"baybay-server/internal/auth"
	"baybay-server/internal/store"
	"encoding/json"
	"path/filepath"
	"sync"
	"testing"
	"time"
)

func TestWorkshopCommit(t *testing.T) {
	path := filepath.Join(t.TempDir(), "player.json")
	s, err := store.NewJSONStore(path)
	if err != nil {
		t.Fatal(err)
	}
	if err = s.SeedAircrafts(store.DefaultAircrafts()); err != nil {
		t.Fatal(err)
	}
	h := New(s, auth.NewTokenManager([]byte("0123456789abcdef0123456789abcdef"), time.Hour))
	reg := reqJSON(h, "POST", "/api/auth/register", "", map[string]string{"displayName": "Workshop", "email": "ws@example.invalid", "password": "TestOnly123"})
	var u authResp
	if reg.Code != 201 || json.Unmarshal(reg.Body.Bytes(), &u) != nil {
		t.Fatal(reg.Code)
	}
	uid := u.User.ID
	s.Inventories[uid] = []store.InventoryItem{{UserID: uid, ItemID: "weapon_1", Qty: 7}}
	order := store.WorkshopOrder{Aircraft: "Kite", Action: "upgrade", Part: "weapon", Preview: true}
	send := func(o store.WorkshopOrder) int { return reqJSON(h, "POST", "/api/workshop", u.Token, o).Code }
	if send(order) != 200 || s.Inventories[uid][0].Qty != 7 {
		t.Fatal("preview mutated inventory")
	}
	order.Preview = false
	bad := order
	bad.Part = "engine"
	if send(bad) != 400 {
		t.Fatal("missing cost")
	}
	var wg sync.WaitGroup
	codes := make(chan int, 6)
	for i := 0; i < 6; i++ {
		wg.Add(1)
		go func() { defer wg.Done(); codes <- send(order) }()
	}
	wg.Wait()
	close(codes)
	count := 0
	for c := range codes {
		if c == 200 {
			count++
		} else if c != 409 {
			t.Fatal(c)
		}
	}
	if count != 1 {
		t.Fatal(count)
	}
	merge := store.WorkshopOrder{Action: "merge", Part: "weapon", Tier: 1, Count: 2, Version: 1}
	if send(merge) != 200 {
		t.Fatal("merge failed")
	}
	for _, o := range []store.WorkshopOrder{{Action: "merge", Tier: 5, Part: "weapon", Count: 1, Version: 2}, {Action: "merge", Tier: 1, Part: "weapon", Count: -1, Version: 2}, {Action: "merge", Tier: 1, Part: "ticket", Count: 1, Version: 2}, {Action: "promote", Aircraft: "Kite", Version: 2}} {
		if send(o) != 400 {
			t.Fatal(o)
		}
	}
	restored, e := store.NewJSONStore(path)
	if e != nil {
		t.Fatal(e)
	}
	d, e := restored.ReadDraw(uid, "", "")
	if e != nil || d.Profile.WorkshopVersion != 2 || d.Inventory[0].Qty != 0 || d.Inventory[1].Qty != 2 {
		t.Fatal(d, e)
	}
	for _, p := range d.Owned {
		if p.AircraftID == "Kite" && (p.Upgrades.Weapon != 2 || p.Upgrades.Armor != 1 || p.Level != 1) {
			t.Fatal(p)
		}
	}
}

func TestQuickUpgradeCommit(t *testing.T) {
	path := filepath.Join(t.TempDir(), "quick.json")
	s, err := store.NewJSONStore(path)
	if err != nil {
		t.Fatal(err)
	}
	if err = s.SeedAircrafts(store.DefaultAircrafts()); err != nil {
		t.Fatal(err)
	}
	h := New(s, auth.NewTokenManager([]byte("0123456789abcdef0123456789abcdef"), time.Hour))
	reg := reqJSON(h, "POST", "/api/auth/register", "", map[string]string{"displayName": "Quick", "email": "quick@example.invalid", "password": "TestOnly123"})
	var u authResp
	if reg.Code != 201 || json.Unmarshal(reg.Body.Bytes(), &u) != nil {
		t.Fatal(reg.Code)
	}
	uid := u.User.ID
	s.Inventories[uid] = []store.InventoryItem{{UserID: uid, ItemID: "engine_1", Qty: 12}, {UserID: uid, ItemID: "weapon_1", Qty: 3}}
	order := store.WorkshopOrder{Aircraft: "Kite", Action: "upgradeAll", Preview: true}
	send := func(want int) store.WorkReceipt {
		result := reqJSON(h, "POST", "/api/workshop", u.Token, order)
		if result.Code != want {
			t.Fatal(result.Code, result.Body.String())
		}
		var body struct{ Quote store.WorkReceipt }
		if want == 200 && json.Unmarshal(result.Body.Bytes(), &body) != nil {
			t.Fatal(result.Body.String())
		}
		return body.Quote
	}
	q := send(200)
	if q.Target == nil || q.Target.Engine != 10 || q.Target.Weapon != 4 || q.Target.Armor != 1 || s.Inventories[uid][0].Qty != 12 || s.Profiles[uid].WorkshopVersion != 0 {
		t.Fatal(q)
	}
	order.Preview = false
	order.Target = q.Target
	s.Inventories[uid][1].Qty++ // additional material since preview
	send(409)
	if s.Inventories[uid][0].Qty != 12 || s.Profiles[uid].WorkshopVersion != 0 {
		t.Fatal("stale quote spent inventory")
	}
	order.Preview = true
	order.Target = send(200).Target
	order.Preview = false
	send(200)
	send(409)
	order.Version = 1
	send(400)
	restored, err := store.NewJSONStore(path)
	if err != nil {
		t.Fatal(err)
	}
	d, err := restored.ReadDraw(uid, "", "")
	if err != nil || d.Profile.WorkshopVersion != 1 || d.Inventory[0].Qty != 3 || d.Inventory[1].Qty != 0 {
		t.Fatal(err, d.Inventory)
	}
	for _, p := range d.Owned {
		if p.AircraftID == "Kite" && (p.Upgrades != *order.Target || p.Level != 1 || p.Star != 1) {
			t.Fatal(p)
		}
	}
}
