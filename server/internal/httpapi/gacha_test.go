package httpapi

import (
	"baybay-server/internal/auth"
	"baybay-server/internal/store"
	"context"
	"encoding/json"
	"errors"
	"go.mongodb.org/mongo-driver/v2/bson"
	"go.mongodb.org/mongo-driver/v2/mongo"
	"go.mongodb.org/mongo-driver/v2/mongo/options"
	"net"
	"os"
	"os/exec"
	"path/filepath"
	"reflect"
	"sync"
	"testing"
	"time"
)

func exercisePull(t *testing.T, s store.Store) string {
	t.Helper()
	now := time.Now().UTC()
	b := store.DefaultBanners(now)
	if err := s.SeedAircrafts(store.DefaultAircrafts()); err != nil {
		t.Fatal(err)
	}
	if err := s.SeedBanners(b); err != nil {
		t.Fatal(err)
	}
	h := New(s, auth.NewTokenManager([]byte("0123456789abcdef0123456789abcdef"), time.Hour))
	r := reqJSON(h, "POST", "/api/auth/register", "", map[string]string{"displayName": "TestPilot", "email": "test@example.invalid", "password": "TestOnly123"})
	var user authResp
	if r.Code != 201 || json.Unmarshal(r.Body.Bytes(), &user) != nil {
		t.Fatal(r.Code)
	}
	uid := user.User.ID
	for banner, target := range map[string]string{"std_s1": "Seraph", "lim_s1": "Mirage"} {
		bad := reqJSON(h, "POST", "/api/gacha/target", user.Token, map[string]string{"bannerId": banner, "aircraftId": target})
		if bad.Code != 400 {
			t.Fatal("invalid target accepted", target)
		}
	}
	if _, e := s.SetGachaTarget(uid, "lim_s1", "Seraph"); e != nil {
		t.Fatal(e)
	}
	pilot, e := s.EquipAircraft(uid, "Kite", "12345")
	if e != nil {
		t.Fatal(e)
	}
	for _, pair := range [][2]string{{"Kite", "12345"}, {"Kite", "99999"}, {"Inferno", "12345"}} {
		check := reqJSON(h, "POST", "/api/aircrafts/"+pair[0]+"/verify", "", map[string]string{"room": pair[1], "proof": pilot.EquipProof})
		if (check.Code == 200) != (pair[0] == "Kite" && pair[1] == "12345") {
			t.Fatal(pair, check.Code)
		}
	}
	aborted := errors.New("rollback")
	err := s.AtomicPull(func(tx store.Store) error {
		snapshot, e := tx.ReadDraw(uid, "std_s1", "rollback")
		if e != nil {
			return e
		}
		if _, _, e := tx.ConsumeForPull(snapshot, "ticket_std", 10, "gold", 2700, "rollback"); e != nil {
			return e
		}
		return aborted
	})
	if !errors.Is(err, aborted) {
		t.Fatal(err)
	}
	const n = 6
	var wg sync.WaitGroup
	for i := 0; i < n; i++ {
		wg.Add(1)
		go func() {
			defer wg.Done()
			res := reqJSON(h, "POST", "/api/gacha/pull", user.Token, map[string]any{"bannerId": "std_s1", "requestId": "same_request", "count": 10})
			if res.Code != 200 {
				t.Errorf("draw failed %d %s", res.Code, res.Body.String())
			}
		}()
	}
	wg.Wait()
	if x := reqJSON(h, "POST", "/api/gacha/pull", user.Token, map[string]any{"bannerId": "lim_s1", "requestId": "same_request", "count": 1}); x.Code != 400 {
		t.Fatal("conflicting replay")
	}
	assertSaved(t, s, uid)
	return uid
}
func assertSaved(t *testing.T, s store.Store, uid string) {
	logs, e := s.ListGachaLogs(uid, "", 12)
	if e != nil || len(logs) != 1 || len(logs[0].Results) != 10 {
		t.Fatal("lost or duplicate log", e, len(logs))
	}
	st, e := s.GetGachaState(uid, "std_s1")
	if e != nil || st.TotalPulls != 10 {
		t.Fatal(st, e)
	}
	st, e = s.GetGachaState(uid, "lim_s1")
	if e != nil || st.TargetAircraftID != "Seraph" {
		t.Fatal(st, e)
	}
	p, e := s.GetPlayerProfile(uid)
	if e != nil || p.SelectedAircraftID != "Kite" {
		t.Fatal(p, e)
	}
	inv, e := s.ListPlayerInventory(uid)
	if e != nil {
		t.Fatal(e)
	}
	for _, it := range inv {
		if it.ItemID == "ticket_std" && it.Qty == 2 {
			return
		}
	}
	t.Fatal("ticket balance", inv)
}
func TestJSONAtomicRestart(t *testing.T) {
	path := filepath.Join(t.TempDir(), "users.json")
	s, err := store.NewJSONStore(path)
	if err != nil {
		t.Fatal(err)
	}
	id := exercisePull(t, s)
	before, _ := s.GetBanner("lim_s1")
	s, err = store.NewJSONStore(path)
	if err != nil {
		t.Fatal(err)
	}
	if err = s.SeedBanners(store.DefaultBanners(time.Now().Add(48 * time.Hour))); err != nil {
		t.Fatal(err)
	}
	after, _ := s.GetBanner("lim_s1")
	if !before.EndAt.Equal(after.EndAt) {
		t.Fatal("season reset")
	}
	assertSaved(t, s, id)
	if err := s.SeedAircrafts(store.DefaultAircrafts()); err != nil {
		t.Fatal(err)
	}
	checkCompact(t, s)
}
func TestTemporaryMongoPull(t *testing.T) {
	if os.Getenv("BAYBAY_TEMP_REPLICA") != "1" {
		t.Skip("requires disposable local replica")
	}
	// Start an isolated replica on an ephemeral loopback port. No production settings are loaded.
	l, err := net.Listen("tcp", "127.0.0.1:0")
	if err != nil {
		t.Fatal(err)
	}
	host := l.Addr().String()
	_, port, _ := net.SplitHostPort(host)
	l.Close()
	tmp := t.TempDir()
	cmd := exec.Command("mongod", "--port", port, "--dbpath", tmp, "--bind_ip", "127.0.0.1", "--replSet", "baybayQA", "--wiredTigerCacheSizeGB", "0.25", "--logpath", filepath.Join(tmp, "server.log"))
	if err = cmd.Start(); err != nil {
		t.Fatal(err)
	}
	defer func() { cmd.Process.Kill(); cmd.Wait() }()
	ctx, cancel := context.WithTimeout(context.Background(), 35*time.Second)
	defer cancel()
	client, e := mongo.Connect(options.Client().ApplyURI("mongodb://" + host + "/?directConnection=true"))
	if e != nil {
		t.Fatal(e)
	}
	defer client.Disconnect(ctx)
	config := bson.M{"_id": "baybayQA", "members": bson.A{bson.M{"_id": 0, "host": host}}}
	if e = client.Database("admin").RunCommand(ctx, bson.D{{Key: "replSetInitiate", Value: config}}).Err(); e != nil {
		t.Fatal(e)
	}
	s, e := store.NewMongoStore(ctx, "mongodb://"+host+"/?replicaSet=baybayQA", "baybay_test")
	if e != nil {
		t.Fatal(e)
	}
	defer s.Close(ctx)
	uid := exercisePull(t, s)
	checkCompact(t, s)
	// Exercise the workshop on a disposable replica, including legacy profiles.
	db := client.Database("baybay_test")
	if _, err := db.Collection("player_profiles").UpdateOne(ctx, bson.M{"userId": uid}, bson.M{"$unset": bson.M{"workshopVersion": ""}}); err != nil {
		t.Fatal(err)
	}
	if _, err := db.Collection("player_inventory").UpdateOne(ctx, bson.M{"userId": uid, "itemId": "armor_1"}, bson.M{"$set": bson.M{"qty": 3}}, options.UpdateOne().SetUpsert(true)); err != nil {
		t.Fatal(err)
	}
	exercise := func(tx store.Store) error {
		d, e := tx.ReadDraw(uid, "", "")
		if e != nil {
			return e
		}
		a, e := tx.GetAircraftByID("Kite")
		if e != nil {
			return e
		}
		q, e := store.Work(&d, a, store.WorkshopOrder{Aircraft: a.ID, Action: "upgrade", Part: "armor"})
		if e != nil {
			return e
		}
		if !q.CanPay {
			return store.ErrNeed
		}
		return tx.SaveWork(d, a.ID)
	}
	if e = s.AtomicPull(exercise); e != nil {
		t.Fatal(e)
	}
	if e = s.AtomicPull(exercise); !errors.Is(e, store.ErrStale) {
		t.Fatal("stale", e)
	}
	after, e := s.ReadDraw(uid, "", "")
	if e != nil || after.Profile.WorkshopVersion != 1 {
		t.Fatal(e)
	}
	for _, x := range after.Inventory {
		if x.ItemID == "armor_1" && x.Qty != 2 {
			t.Fatal(x)
		}
	}
	for _, p := range after.Owned {
		if p.AircraftID == "Kite" && p.Upgrades.Armor != 2 {
			t.Fatal(p)
		}
	}
}

// Exercise the current Unity payload, lost-response recovery, payment
// fallback, and a rejected draw with both storage backends.
func checkCompact(t *testing.T, s store.Store) {
	t.Helper()
	h := New(s, auth.NewTokenManager([]byte("0123456789abcdef0123456789abcdef"), time.Hour))
	r := reqJSON(h, "POST", "/api/auth/register", "", map[string]string{"displayName": "QuickPilot", "email": "quick@example.invalid", "password": "TestOnly123"})
	var user authResp
	if r.Code != 201 || json.Unmarshal(r.Body.Bytes(), &user) != nil {
		t.Fatal(r.Code)
	}
	type response struct {
		Results    []store.GachaPullItem
		CostType   string
		Inventory  []store.InventoryItem
		Profile    store.PlayerProfile
		GachaState store.GachaState
		RecentLogs []store.GachaLog
	}
	draw := func(id, banner string, n, status int) response {
		r := reqJSON(h, "POST", "/api/gacha/pull?compact=1", user.Token, map[string]any{"requestId": id, "count": n, "bannerId": banner})
		var d response
		if r.Code != status || json.Unmarshal(r.Body.Bytes(), &d) != nil {
			t.Fatal(r.Code, r.Body.String())
		}
		return d
	}
	d := draw("draw_once", "std_s1", 1, 200)
	if len(d.Results) != 1 || d.RecentLogs != nil || d.CostType != "ticket_std" || d.GachaState.TotalPulls != 1 {
		t.Fatal("bad compact response")
	}
	x := draw("draw_batch", "std_s1", 10, 200)
	if len(x.Results) != 10 || x.RecentLogs != nil || x.GachaState.TotalPulls != 11 {
		t.Fatal("wrong x10 state")
	}
	y := draw("draw_batch", "std_s1", 10, 200)
	if len(y.RecentLogs) != 2 || !reflect.DeepEqual(x.Results, y.Results) || !reflect.DeepEqual(x.Inventory, y.Inventory) || !reflect.DeepEqual(x.Profile, y.Profile) {
		t.Fatal("replayed draw changed rewards")
	}
	z := draw("draw_currency", "std_s1", 10, 200)
	if z.CostType != "gold" || z.GachaState.TotalPulls != 21 {
		t.Fatal("unexpected currency charge")
	}
	draw("draw_rejected", "lim_s1", 10, 400)
	history, err := s.ListGachaLogs(user.User.ID, "", 12)
	if err != nil || len(history) != 3 {
		t.Fatal("rejected draw saved", err)
	}
}

func TestDrawCacheRechecksBanner(t *testing.T) {
	s, e := store.NewJSONStore(filepath.Join(t.TempDir(), "draw.json"))
	if e != nil {
		t.Fatal(e)
	}
	if e = s.SeedAircrafts(store.DefaultAircrafts()); e != nil {
		t.Fatal(e)
	}
	var c drawCache
	b := store.DefaultBanners(time.Now())[0]
	if _, ok, e := c.rules(s, b); !ok || e != nil {
		t.Fatal(e)
	}
	b.SingleCost = 0
	if _, ok, _ := c.rules(s, b); ok {
		t.Fatal("changed banner not revalidated")
	}
	c.until = time.Time{}
	if _, ok, e := c.rules(s, store.DefaultBanners(time.Now())[0]); !ok || e != nil || !c.until.After(time.Now()) {
		t.Fatal("cache not refreshed", e)
	}
}
