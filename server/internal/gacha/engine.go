package gacha

import (
	"crypto/rand"
	"encoding/binary"
	"encoding/hex"
	"math"
	"slices"
	"strconv"

	"baybay-server/internal/store"
)

// randFloat returns a cryptographically uniform float64 in [0, 1).
func randFloat() float64 {
	var b [8]byte
	_, _ = rand.Read(b[:])
	v := binary.LittleEndian.Uint64(b[:]) >> 11
	return float64(v) / math.Exp2(53)
}

func randInt(n int) int {
	if n <= 1 {
		return 0
	}
	var b [8]byte
	_, _ = rand.Read(b[:])
	return int(binary.LittleEndian.Uint64(b[:]) % uint64(n))
}

func NewPullGroupID() string {
	var b [8]byte
	_, _ = rand.Read(b[:])
	return "pull_" + hex.EncodeToString(b[:])
}

// Validate both the displayed targets and every possible prize before charging.
func Valid(b store.GachaBanner, catalog map[string]store.Aircraft) bool {
	if b.Type != "limited" && b.Type != "standard" || b.PityMax < 1 || b.SingleCost < 1 || b.TenCost < 1 ||
		b.RateTop < 0 || b.RateHigh < 0 || b.RateTop+b.RateHigh > .60 || b.UpChance < 0 || b.UpChance > 1 ||
		len(b.TopPool) < 2 || len(b.HighPool) < 2 || !slices.Contains(b.SelectableTargets, b.DefaultTargetID) {
		return false
	}
	top := "S"
	if b.Type == "limited" {
		top = "SSR"
	}
	for _, id := range b.TopPool {
		if catalog[id].Rarity != top {
			return false
		}
	}
	hasA, hasS := false, false
	for _, id := range b.HighPool {
		r := catalog[id].Rarity
		hasA = hasA || r == "A"
		hasS = hasS || r == "S"
		if r != "A" && !(b.Type == "limited" && r == "S") {
			return false
		}
	}
	if !hasA || b.Type == "limited" && !hasS {
		return false
	}
	for _, id := range b.SelectableTargets {
		if !slices.Contains(b.TopPool, id) && !(b.Type == "standard" && slices.Contains(b.HighPool, id)) {
			return false
		}
	}
	return true
}

func pickOther(pool []string, skip string) string {
	choices := make([]string, 0, len(pool))
	for _, id := range pool {
		if id != skip {
			choices = append(choices, id)
		}
	}
	if len(choices) == 0 {
		return skip
	}
	return choices[randInt(len(choices))]
}

func DuplicateGold(rarity string) int {
	switch rarity {
	case "SSR":
		return 800
	case "S":
		return 400
	case "A":
		return 180
	default:
		return 80
	}
}

type PullOutput struct {
	Items      []store.GachaPullItem
	PityBefore int
	PityAfter  int
	NewState   store.GachaState
	TotalGold  int
	// ShardsDelta maps aircraftId -> total shards gained on duplicates.
	ShardsDelta map[string]int
	// NewAircraft maps aircraftId -> rarity for brand new unlocked aircrafts.
	NewAircraft map[string]string
	// ItemDelta maps itemId -> qty gained for stackable materials.
	ItemDelta map[string]int
}

// Roll executes count (1 or 10) authoritative gacha pulls using crypto/rand.
func Roll(
	banner store.GachaBanner,
	state store.GachaState,
	ownedSet map[string]bool,
	catalog map[string]store.Aircraft,
	count int,
) PullOutput {
	out := PullOutput{
		Items:       make([]store.GachaPullItem, 0, count),
		PityBefore:  state.PityCount,
		NewState:    state,
		ShardsDelta: map[string]int{},
		NewAircraft: map[string]string{},
		ItemDelta:   map[string]int{},
	}

	target := banner.Target(state.TargetAircraftID)
	out.NewState.TargetAircraftID = target
	limited := banner.Type == "limited"
	var rankA, rankS []string
	for _, id := range banner.HighPool {
		if catalog[id].Rarity == "A" {
			rankA = append(rankA, id)
		} else {
			rankS = append(rankS, id)
		}
	}
	pick := func(pool []string, full bool) string {
		if !slices.Contains(pool, target) {
			return pool[randInt(len(pool))]
		}
		if len(pool) == 1 {
			return target
		}
		id := target
		if !(limited && full && out.NewState.GuaranteedUp) && randFloat() >= banner.UpChance {
			id = pickOther(pool, target)
		}
		if limited && full {
			out.NewState.GuaranteedUp = id != target
		}
		return id
	}
	for i := 0; i < count; i++ {
		out.NewState.PityCount++
		out.NewState.TotalPulls++
		r := randFloat()
		var item store.GachaPullItem
		fullRate := banner.RateTop + banner.RateHigh
		switch {
		case out.NewState.PityCount >= banner.PityMax || r < banner.RateTop:
			out.NewState.PityCount = 0
			item = makeAircraftItem(pick(banner.TopPool, true), ownedSet, catalog, &out)
		case r < fullRate:
			pool := rankA
			if limited && randFloat() < 23.0/43 {
				pool = rankS
			}
			item = makeAircraftItem(pick(pool, true), ownedSet, catalog, &out)
		case r < fullRate+.40 || out.NewState.MaterialStreak >= 9:
			id := target
			if r < fullRate+.40 {
				x := r - fullRate
				pool := rankA
				if limited {
					if x < .12 {
						pool = banner.TopPool
					} else if x < .28 {
						pool = rankS
					}
				} else if x < .14 {
					pool = banner.TopPool
				}
				id = pick(pool, false)
			}
			a := catalog[id]
			qty := map[string]int{"A": 3, "S": 4, "SSR": 5}[a.Rarity]
			key := "shard_" + id
			out.ItemDelta[key] += qty
			item = store.GachaPullItem{Kind: "shard", AircraftID: id, ItemID: key, Name: "Mảnh " + a.Title, Rarity: a.Rarity, QtyAdded: qty, ShardsAdded: qty}
		default:
			item = makeMaterialItem(limited, catalog[target].RoleID, &out)
		}
		if item.Kind == "material" {
			out.NewState.MaterialStreak++
		} else {
			out.NewState.MaterialStreak = 0
		}
		out.Items = append(out.Items, item)
	}

	out.PityAfter = out.NewState.PityCount
	return out
}

func makeAircraftItem(id string, owned map[string]bool, catalog map[string]store.Aircraft, out *PullOutput) store.GachaPullItem {
	rarity := catalog[id].Rarity
	name := id
	if a, ok := catalog[id]; ok && a.Title != "" {
		name = a.Title
	}
	isNew := !owned[id]
	if isNew {
		owned[id] = true
		out.NewAircraft[id] = rarity
		return store.GachaPullItem{
			Kind:       "aircraft",
			AircraftID: id,
			Name:       name,
			Rarity:     rarity,
			IsNew:      true,
		}
	}
	key := "copy_" + id
	out.ItemDelta[key]++
	g := DuplicateGold(rarity)
	out.TotalGold += g
	return store.GachaPullItem{Kind: "aircraft", AircraftID: id, Name: name, Rarity: rarity, ItemID: key, QtyAdded: 1, GoldAdded: g}
}

func makeMaterialItem(limited bool, role int, out *PullOutput) store.GachaPullItem {
	tier := 1
	if n := randInt(100); n >= 93 {
		tier = 3
	} else if n >= 65 {
		tier = 2
	}
	key := store.Parts[randInt(3)]
	qty := 4
	if randInt(5) == 0 {
		if randInt(2) == 0 {
			role = (role+randInt(5))%6 + 1
		}
		key = "stone" + strconv.Itoa(role)
		qty = 2
	}
	id := store.Material(key, tier)
	gold := 80 + randInt(100)
	if limited {
		gold = 120 + randInt(140)
	}
	name, _ := store.ItemDisplayMeta(id)
	out.ItemDelta[id] += qty
	out.TotalGold += gold
	return store.GachaPullItem{Kind: "material", ItemID: id, Name: name, Rarity: "MATERIAL", QtyAdded: qty, GoldAdded: gold}
}
