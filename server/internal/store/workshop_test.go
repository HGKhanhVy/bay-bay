package store

import (
	"encoding/json"
	"os"
	"slices"
	"testing"
	"time"
)

func TestAllUpgradeTracks(t *testing.T) {
	for _, a := range DefaultAircrafts() {
		t.Run(a.ID, func(t *testing.T) {
			limit, price := Limits(a.Rarity)
			d := DrawSnapshot{Profile: PlayerProfile{UserID: "pilot"}}
			give := func(id string, n int) { d.Inventory = append(d.Inventory, InventoryItem{ItemID: id, Qty: n}) }
			for _, id := range append([]string{"stone1", "stone2", "stone3", "stone4", "stone5", "stone6"}, Parts...) {
				for k := 1; k <= 5; k++ {
					give(Material(id, k), 1000)
				}
			}
			give("shard_"+a.ID, price*(1+limit*(limit-1)/2))
			run := func(action, part string, want error) {
				r, err := Work(&d, a, WorkshopOrder{Aircraft: a.ID, Part: part, Action: action})
				if err != want || err == nil && !r.CanPay {
					t.Fatalf("%s %s err=%v costs=%v", action, part, err, r.Costs)
				}
			}
			run("assemble", "", nil)
			for b := 1; b <= limit; b++ {
				if d.Owned[0].Level != b*10-9 || d.Owned[0].Star != b {
					t.Fatal(d.Owned)
				}
				for _, part := range []string{"weapon", "engine", "armor"} {
					for i := 0; i < 9; i++ {
						if b < limit {
							run("promote", "", ErrLocked)
						}
						run("upgrade", part, nil)
					}
					run("upgrade", part, ErrCap)
					if part != "armor" && d.Owned[0].Level != b*10-9 {
						t.Fatal("shared level advanced too early")
					}
				}
				if b < limit {
					for n := 0; n < b; n++ {
						run("copy", "", nil)
					}
					run("promote", "", nil)
				}
			}
			run("promote", "", ErrCap)
			if d.Owned[0].Level != limit*10 || len(d.Owned) != 1 {
				t.Fatal(d.Owned)
			}
			spent := map[string]int{}
			for _, x := range d.Inventory {
				if x.ItemID == "shard_"+a.ID || x.ItemID == "copy_"+a.ID {
					if x.Qty != 0 {
						t.Fatal(x)
					}
					continue
				}
				key := x.ItemID[:len(x.ItemID)-2]
				tier := int(x.ItemID[len(x.ItemID)-1] - '1')
				spent[key] += (1000 - x.Qty) * []int{1, 3, 9, 27, 81}[tier]
			}
			for _, id := range Parts {
				if spent[id] != map[int]int{3: 86, 4: 188, 5: 485}[limit] {
					t.Fatal(spent)
				}
			}
			for i := 1; i <= 6; i++ {
				want := 0
				if i == a.RoleID {
					want = map[int]int{3: 12, 4: 39, 5: 174}[limit]
				}
				if spent["stone"+string(rune('0'+i))] != want {
					t.Fatal(spent)
				}
			}
		})
	}
}

func TestSupply(t *testing.T) {
	var s SupplyProgress
	day := time.Date(2026, 1, 1, 0, 0, 0, 0, time.UTC)
	stock := map[string]int{}
	add := func(id string, n int) { stock[id] += n }
	for i := 0; i < 7; i++ {
		for j := 0; j < 3; j++ {
			now := day.Add(time.Duration(i)*24*time.Hour + time.Duration(j)*time.Hour)
			supplyMatch(&s, WorkshopOrder{Action: "start"}, now, add)
			o := WorkshopOrder{Action: "finish", Match: s.Match}
			if _, e := supplyMatch(&s, o, now, add); e == nil {
				t.Fatal("too early")
			}
			if _, e := supplyMatch(&s, o, now.Add(time.Minute), add); e != nil {
				t.Fatal(e)
			}
			before := stock["engine_1"] + stock["armor_1"] + stock["supply"]
			supplyMatch(&s, o, now.Add(time.Minute), add)
			if stock["engine_1"]+stock["armor_1"]+stock["supply"] != before {
				t.Fatal("replay")
			}
		}
	}
	if stock["engine_1"] != 28 || stock["armor_1"] != 28 || stock["weapon_1"] != 28 || stock["supply"] != 6 || stock["supply_bonus"] != 1 {
		t.Fatal(stock)
	}
	d := DrawSnapshot{Inventory: []InventoryItem{{ItemID: "supply_bonus", Qty: 1}}}
	a := DefaultAircrafts()[0]
	q, e := Work(&d, a, WorkshopOrder{Action: "claim", Aircraft: a.ID})
	if e != nil || !q.CanPay || d.Inventory[0].Qty != 0 || d.Inventory[1].Qty != 16 || d.Inventory[2].Qty != 2 {
		t.Fatal(e, q, d.Inventory)
	}
}

// The instant Unity preview must agree with the transaction rules for every level.
func TestWorkshopPreview(t *testing.T) {
	raw, err := os.ReadFile("../../../Assets/_Game/Resources/Workshop/RecipePreview.json")
	if err != nil {
		t.Fatal(err)
	}
	var preview struct{ Steps, Parts, Stones []int }
	if err = json.Unmarshal(raw, &preview); err != nil {
		t.Fatal(err)
	}
	var steps, parts, rocks []int
	for _, band := range upgrades {
		for _, price := range band {
			steps = append(steps, price[:]...)
		}
	}
	for i, row := range promote {
		parts = append(parts, row[:]...)
		rocks = append(rocks, stones[i][:]...)
	}
	if !slices.Equal(preview.Steps, steps) || !slices.Equal(preview.Parts, parts) || !slices.Equal(preview.Stones, rocks) {
		t.Fatal("update the workshop price preview to match server recipes")
	}
}

// Every tier must cost exactly the same as the individual upgrade buttons.
func TestQuickUpgradeAllAircraft(t *testing.T) {
	for _, a := range DefaultAircrafts() {
		t.Run(a.ID, func(t *testing.T) {
			maxStar, _ := Limits(a.Rarity)
			for star := 1; star <= maxStar; star++ {
				first, last := star*10-9, star*10
				base := PlayerAircraft{AircraftID: a.ID, Star: star, Level: first, Upgrades: PlayerAircraftUpgrades{Engine: first, Armor: first + 2, Weapon: first + 5}}
				d := DrawSnapshot{Owned: []PlayerAircraft{base}}
				for _, id := range append(slices.Clone(Parts), "stone1", "stone2", "stone3", "stone4", "stone5", "stone6") {
					for tier := 1; tier <= 5; tier++ {
						d.Inventory = append(d.Inventory, InventoryItem{ItemID: Material(id, tier), Qty: 100})
					}
				}
				d.Inventory = append(d.Inventory, InventoryItem{ItemID: "copy_" + a.ID, Qty: 10})
				manual := DrawSnapshot{Owned: []PlayerAircraft{base}, Inventory: slices.Clone(d.Inventory)}
				for _, part := range Parts {
					for {
						q, err := Work(&manual, a, WorkshopOrder{Action: "upgrade", Aircraft: a.ID, Part: part})
						if err == ErrCap {
							break
						}
						if err != nil || !q.CanPay {
							t.Fatal(err)
						}
					}
				}
				target := PlayerAircraftUpgrades{Engine: last, Armor: last, Weapon: last}
				o := WorkshopOrder{Action: "upgradeAll", Aircraft: a.ID, Target: &target}
				q, err := Work(&d, a, o)
				if err != nil || !q.CanPay || q.Target == nil || *q.Target != target || d.Owned[0].Upgrades != target || d.Owned[0].Level != last || d.Owned[0].Star != star {
					t.Fatal(star, err, d.Owned, q)
				}
				if len(q.Costs) != len(d.Dirty) || len(d.Inventory) != len(manual.Inventory) {
					t.Fatal(q.Costs)
				}
				for i, item := range manual.Inventory {
					if item.Qty != d.Inventory[i].Qty {
						t.Fatal(star, item, d.Inventory[i])
					}
				}
				if _, err := Work(&d, a, o); err != ErrCap {
					t.Fatal("continued past cap", star, err)
				}
			}
		})
	}
}

func TestQuickUpgradePartial(t *testing.T) {
	a := Aircraft{ID: "Kite", RoleID: 1, Rarity: "A"}
	d := DrawSnapshot{Owned: []PlayerAircraft{{AircraftID: a.ID, Star: 2, Level: 11,
		Upgrades: PlayerAircraftUpgrades{Engine: 11, Armor: 20, Weapon: 16}}},
		Inventory: []InventoryItem{{ItemID: "engine_1", Qty: 6}, {ItemID: "engine_2", Qty: 30}, {ItemID: "weapon_1", Qty: 2}, {ItemID: "weapon_2", Qty: 2}}}
	o := WorkshopOrder{Action: "upgradeAll", Aircraft: a.ID, Preview: true}
	q, err := Work(&d, a, o)
	want := PlayerAircraftUpgrades{Engine: 15, Armor: 20, Weapon: 19}
	if err != nil || !q.CanPay || *q.Target != want || d.Owned[0].Level != 15 || len(q.Costs) != 3 ||
		q.Costs[0].Need != 5 || q.Costs[0].Have != 6 || d.Inventory[0].Qty != 1 || d.Inventory[1].Qty != 30 || d.Inventory[2].Qty != 0 || d.Inventory[3].Qty != 0 {
		t.Fatal(q, err, d.Inventory, d.Owned)
	}
	q, err = Work(&d, a, o)
	if err != nil || q.CanPay || len(q.Costs) != 2 || len(d.Dirty) != 0 || *q.Target != want {
		t.Fatal(q, err, d.Dirty)
	}
}
