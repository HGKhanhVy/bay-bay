package gacha

import (
	"baybay-server/internal/store"
	"bytes"
	"os"
	"testing"
	"time"
)

func TestBanners(t *testing.T) {
	client, e := os.ReadFile("../../../Assets/_Game/Resources/Data/banners.json")
	server, err := os.ReadFile("../store/banners.json")
	if e != nil || err != nil || !bytes.Equal(bytes.ReplaceAll(client, []byte{13}, nil), bytes.ReplaceAll(server, []byte{13}, nil)) {
		t.Fatal("client and server defaults differ")
	}
	now := time.Now().UTC()
	catalog := map[string]store.Aircraft{}
	for _, p := range store.DefaultAircrafts() {
		catalog[p.ID] = p
	}
	for _, b := range store.DefaultBanners(now) {
		if !Valid(b, catalog) || !b.Open(now) || b.Open(b.EndAt) || b.Open(b.StartAt.Add(-time.Second)) {
			t.Fatal(b.BannerID)
		}
		for _, target := range b.SelectableTargets {
			st := store.GachaState{TargetAircraftID: target, PityCount: b.PityMax - 1}
			b.UpChance = 0
			out := Roll(b, st, map[string]bool{}, catalog, 1)
			want := "S"
			if b.Type == "limited" {
				want = "SSR"
			}
			if out.Items[0].Rarity != want || out.PityAfter != 0 || out.Items[0].AircraftID == target {
				t.Fatal(target)
			}
			if b.Type == "limited" {
				st = out.NewState
				st.PityCount = b.PityMax - 1
				if !st.GuaranteedUp || Roll(b, st, map[string]bool{}, catalog, 1).Items[0].AircraftID != target {
					t.Fatal("guaranteed UP")
				}
			}
			b.RateTop = 0
			b.RateHigh = 0
			batch := Roll(b, store.GachaState{}, map[string]bool{}, catalog, 10)
			if batch.NewState.MaterialStreak >= 10 || batch.PityAfter != 10 {
				t.Fatal("x10 shard guarantee")
			}
		}
	}
}

func TestWorkshopRewards(t *testing.T) {
	c := map[string]store.Aircraft{}
	owned := map[string]bool{}
	for _, p := range store.DefaultAircrafts() {
		c[p.ID] = p
		owned[p.ID] = true
	}
	for _, b := range store.DefaultBanners(time.Now()) {
		st := store.GachaState{}
		seen := map[string]int{}
		for i := 0; i < 3000; i++ {
			out := Roll(b, st, owned, c, 1)
			st = out.NewState
			item := out.Items[0]
			seen[item.Kind]++
			if st.MaterialStreak > 9 || out.ItemDelta[item.ItemID] != item.QtyAdded || item.QtyAdded == 0 {
				t.Fatal(st, item)
			}
			if item.Kind == "material" {
				if last := item.ItemID[len(item.ItemID)-1]; last < '1' || last > '3' {
					t.Fatal(item)
				}
			}
			if item.Kind == "aircraft" && (item.ShardsAdded != 0 || item.ItemID != "copy_"+item.AircraftID) {
				t.Fatal(item)
			}
			if item.Kind == "shard" && (item.ItemID != "shard_"+item.AircraftID || out.PityAfter == 0) {
				t.Fatal(item)
			}
		}
		if len(seen) != 3 {
			t.Fatal(seen)
		}
	}
}
