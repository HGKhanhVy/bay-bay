package store

import (
	"context"
	"errors"
	"fmt"
	"go.mongodb.org/mongo-driver/v2/bson"
	"go.mongodb.org/mongo-driver/v2/mongo"
	"go.mongodb.org/mongo-driver/v2/mongo/options"
	"strings"
	"time"
)

var Parts = []string{"engine", "armor", "weapon"}
var partNames = map[string]string{"engine": "Lõi động cơ", "armor": "Hợp kim giáp", "weapon": "Chip hỏa lực",
	"stone1": "Đá Cuồng Phong", "stone2": "Đá Thiết Thành", "stone3": "Đá Hư Ảnh", "stone4": "Đá Sinh Mệnh", "stone5": "Đá Ưng Nhãn", "stone6": "Đá Hủy Diệt"}

func Material(id string, tier int) string { return fmt.Sprintf("%s_%d", id, tier) }
func workshopName(id string) (string, string) {
	if id == "supply" || id == "supply_bonus" {
		return "Hòm tiếp tế", "supply"
	}
	key, n, _ := strings.Cut(id, "_")
	if name := partNames[key]; name != "" {
		return name + " " + n, "material"
	}
	if key == "shard" {
		return "Mảnh " + n, "shard"
	}
	if key == "copy" {
		return "Bản phụ " + n, "copy"
	}
	return id, "material"
}

type SupplyProgress struct {
	Match     string `json:"match" bson:"match"`
	Started   int64  `json:"started" bson:"started"`
	Day       string `json:"day" bson:"day"`
	Completed int    `json:"completed" bson:"completed"`
	Days      int    `json:"days" bson:"days"`
}

type WorkshopOrder struct {
	Match    string                  `json:"match"`
	Action   string                  `json:"action"`
	Aircraft string                  `json:"aircraft"`
	Part     string                  `json:"part"`
	Tier     int                     `json:"tier"`
	Count    int                     `json:"count"`
	Version  int                     `json:"version"`
	Preview  bool                    `json:"preview"`
	Target   *PlayerAircraftUpgrades `json:"target,omitempty"`
}
type Charge struct {
	Name string `json:"name"`
	Need int    `json:"need"`
	Have int    `json:"have"`
}
type WorkReceipt struct {
	Costs   []Charge                `json:"costs"`
	CanPay  bool                    `json:"canPay"`
	Message string                  `json:"message"`
	Target  *PlayerAircraftUpgrades `json:"target,omitempty"`
}

var ErrStale = errors.New("Kho đã thay đổi. Hãy tải lại Xưởng.")
var ErrInvalidWork = errors.New("Yêu cầu nâng cấp không hợp lệ.")
var ErrNeed = errors.New("Chưa đủ nguyên liệu hoặc bản phụ.")
var ErrCap = errors.New("Bộ phận đã đạt giới hạn bậc hiện tại.")
var ErrLocked = errors.New("Cả ba bộ phận phải đạt trần bậc trước khi đột phá.")

// Costs in each ten-level band, grouped by three consecutive upgrades.
// Each pair is {material tier, quantity}.
var upgrades = [5][3][2]int{
	{{1, 1}, {1, 1}, {1, 1}},
	{{1, 1}, {1, 2}, {2, 1}},
	{{2, 1}, {2, 1}, {2, 2}},
	{{1, 2}, {2, 2}, {3, 1}},
	{{3, 1}, {3, 2}, {4, 1}},
}
var promote = [4][5]int{{2, 1}, {3, 2, 1}, {0, 2, 2, 1}, {0, 0, 3, 1, 1}}
var stones = [4][5]int{{3}, {3, 2}, {0, 3, 2}, {0, 0, 3, 1, 1}}

func upgradePrice(band, level int) [2]int {
	return upgrades[band][(level-1)%10/3]
}

func Limits(r string) (int, int) {
	switch r {
	case "A":
		return 3, 30
	case "S":
		return 4, 50
	case "SSR":
		return 5, 80
	}
	return 0, 0
}

// Work modifies only a private snapshot. A preview never commits it.
func Work(d *DrawSnapshot, a Aircraft, o WorkshopOrder) (WorkReceipt, error) {
	r := WorkReceipt{CanPay: true}
	if d.Profile.WorkshopVersion != o.Version {
		return r, ErrStale
	}
	uid := d.Profile.UserID
	now := time.Now().UTC()
	d.Dirty = map[string]bool{}
	idx := map[string]int{}
	for i, x := range d.Inventory {
		idx[x.ItemID] = i
	}
	change := func(id string, n int) {
		i, ok := idx[id]
		if !ok {
			name, cat := ItemDisplayMeta(id)
			i = len(d.Inventory)
			idx[id] = i
			d.Inventory = append(d.Inventory, InventoryItem{ItemID: id, UserID: uid, Name: name, Category: cat})
		}
		x := &d.Inventory[i]
		if n < 0 {
			name, _ := ItemDisplayMeta(id)
			r.Costs = append(r.Costs, Charge{name, -n, x.Qty})
			if x.Qty < -n {
				r.CanPay = false
				return
			}
		}
		x.Qty += n
		x.UpdatedAt = now
		d.Dirty[id] = true
	}
	if o.Action == "start" || o.Action == "finish" {
		return supplyMatch(&d.Profile.Supply, o, now, change)
	}
	if o.Action == "merge" {
		if partNames[o.Part] == "" || o.Tier < 1 || o.Tier >= 5 || o.Count < 1 || o.Count > 10000 {
			return r, ErrInvalidWork
		}
		change(Material(o.Part, o.Tier), -3*o.Count)
		change(Material(o.Part, o.Tier+1), o.Count)
		r.Message = fmt.Sprintf("+%d %s cấp %d", o.Count, partNames[o.Part], o.Tier+1)
		return r, nil
	}
	limit, cost := Limits(a.Rarity)
	if limit == 0 || o.Aircraft != a.ID || a.RoleID < 1 || a.RoleID > 6 {
		return r, ErrInvalidWork
	}
	if o.Action == "claim" {
		key := "supply"
		amount := 4
		if i, ok := idx["supply_bonus"]; ok && d.Inventory[i].Qty > 0 {
			key = "supply_bonus"
			amount = 16
		}
		change(key, -1)
		change("shard_"+a.ID, amount)
		change(Material(fmt.Sprintf("stone%d", a.RoleID), 1), 2)
		r.Message = fmt.Sprintf("+%d mảnh %s và 2 đá vai trò cấp I", amount, a.Title)
		return r, nil
	}
	var p *PlayerAircraft
	for i := range d.Owned {
		if d.Owned[i].AircraftID == a.ID {
			p = &d.Owned[i]
			break
		}
	}
	if o.Action == "assemble" || o.Action == "copy" {
		if (p == nil) != (o.Action == "assemble") {
			return r, ErrStale
		}
		if p != nil && p.Star >= limit {
			return r, ErrCap
		}
		// Keep historical shards spendable, including before the first new pull.
		if p != nil && p.Shards > 0 {
			change("shard_"+a.ID, p.Shards)
			p.Shards = 0
		}
		change("shard_"+a.ID, -cost)
		if p == nil {
			d.Owned = append(d.Owned, PlayerAircraft{UserID: uid, AircraftID: a.ID, Star: 1, Level: 1, Upgrades: PlayerAircraftUpgrades{1, 1, 1}, ObtainedAt: now, ObtainedFrom: "workshop"})
			r.Message = "Mở khóa " + a.Title
		} else {
			change("copy_"+a.ID, 1)
			r.Message = "+1 bản phụ " + a.Title
		}
		return r, nil
	}
	if p == nil || p.Star < 1 || p.Star > limit {
		return r, ErrInvalidWork
	}
	b := p.Star - 1
	u := &p.Upgrades
	levels := []*int{&u.Engine, &u.Armor, &u.Weapon}
	for _, level := range levels {
		if *level == 0 {
			*level = 1
		}
		if *level < b*10+1 || *level > b*10+10 {
			return r, ErrInvalidWork
		}
	}
	switch o.Action {
	case "upgrade":
		var level *int
		for i, id := range Parts {
			if id == o.Part {
				level = levels[i]
			}
		}
		if level == nil {
			return r, ErrInvalidWork
		}
		if *level == p.Star*10 {
			return r, ErrCap
		}
		price := upgradePrice(b, *level)
		change(Material(o.Part, price[0]), -price[1])
		*level++
		r.Message = fmt.Sprintf("%s lên cấp %d", map[string]string{"engine": "Động cơ", "armor": "Giáp", "weapon": "Vũ khí"}[o.Part], *level)
	case "upgradeAll":
		capLevel := p.Star * 10
		if min(u.Engine, u.Armor, u.Weapon) == capLevel {
			return r, ErrCap
		}
		// Parts use disjoint materials. Stop each track at its first unaffordable
		// step and charge once per tier, so the quote shows the original stock.
		for i, part := range Parts {
			level := levels[i]
			var spent [5]int
			for *level < capLevel {
				price := upgradePrice(b, *level)
				tier, qty := price[0], price[1]
				pos, ok := idx[Material(part, tier)]
				if !ok || d.Inventory[pos].Qty < spent[tier-1]+qty {
					break
				}
				spent[tier-1] += qty
				*level++
			}
			for t, qty := range spent {
				if qty > 0 {
					change(Material(part, t+1), -qty)
				}
			}
		}
		// A pull can add materials between preview and commit without changing
		// the workshop version. Never spend beyond the confirmed quote.
		if !o.Preview && (o.Target == nil || *o.Target != *u) {
			return r, ErrStale
		}
		if len(r.Costs) == 0 {
			// Show what is missing for the next step on each uncapped part.
			for i, level := range levels {
				if *level < capLevel {
					price := upgradePrice(b, *level)
					change(Material(Parts[i], price[0]), -price[1])
				}
			}
		}
		target := *u
		r.Target = &target
		r.Message = "Nâng cấp nhanh • " + a.Title
	case "promote":
		if p.Star == limit {
			return r, ErrCap
		}
		if min(u.Engine, u.Armor, u.Weapon) != p.Star*10 {
			return r, ErrLocked
		}
		for i, n := range promote[b] {
			if n > 0 {
				for _, id := range Parts {
					change(Material(id, i+1), -n)
				}
			}
		}
		for i, n := range stones[b] {
			if n > 0 {
				change(Material(fmt.Sprintf("stone%d", a.RoleID), i+1), -n)
			}
		}
		change("copy_"+a.ID, -p.Star)
		p.Star++
		for _, l := range levels {
			*l++
		}
		r.Message = fmt.Sprintf("%s lên bậc %d", a.Title, p.Star)
	default:
		return r, ErrInvalidWork
	}
	p.Level = min(u.Engine, u.Armor, u.Weapon)
	return r, nil
}

func (s *JSONStore) SaveWork(d DrawSnapshot, aircraft string) error {
	s.mu.Lock()
	defer s.mu.Unlock()
	uid := d.Profile.UserID
	p := s.Profiles[uid]
	if p.WorkshopVersion != d.Profile.WorkshopVersion {
		return ErrStale
	}
	p.Supply = d.Profile.Supply
	p.WorkshopVersion++
	p.UpdatedAt = time.Now().UTC()
	s.Profiles[uid] = p
	s.Inventories[uid] = d.Inventory
	s.PlayerAircrafts[uid] = d.Owned
	return nil
}

func (s *MongoStore) SaveWork(d DrawSnapshot, aircraft string) error {
	ctx, cancel := context.WithTimeout(s.baseCtx(), 10*time.Second)
	defer cancel()
	uid := d.Profile.UserID
	filter := bson.M{"userId": uid, "workshopVersion": d.Profile.WorkshopVersion}
	if d.Profile.WorkshopVersion == 0 {
		filter["workshopVersion"] = bson.M{"$in": bson.A{0, nil}}
	}
	result, err := s.profiles.UpdateOne(ctx, filter, bson.M{"$inc": bson.M{"workshopVersion": 1}, "$set": bson.M{"updatedAt": time.Now().UTC(), "supply": d.Profile.Supply}})
	if err != nil {
		return err
	}
	if result.MatchedCount != 1 {
		return ErrStale
	}
	for _, p := range d.Owned {
		if p.AircraftID == aircraft {
			_, err = s.playerAircrafts.UpdateOne(ctx, bson.M{"userId": uid, "aircraftId": aircraft}, bson.M{"$set": p}, options.UpdateOne().SetUpsert(true))
			if err != nil {
				return err
			}
			break
		}
	}
	models := []mongo.WriteModel{}
	for _, x := range d.Inventory {
		if !d.Dirty[x.ItemID] {
			continue
		}
		models = append(models, mongo.NewUpdateOneModel().SetFilter(bson.M{"userId": uid, "itemId": x.ItemID}).SetUpdate(bson.M{"$set": x}).SetUpsert(true))
	}
	if len(models) == 0 {
		return nil
	}
	_, err = s.inventory.BulkWrite(ctx, models)
	return err
}

// Unity reports end-of-match locally. Limit rewards to one timed session at
// a time and three results per Vietnam day. No client-supplied quantities.
func supplyMatch(s *SupplyProgress, o WorkshopOrder, now time.Time, change func(string, int)) (WorkReceipt, error) {
	day := now.In(time.FixedZone("ICT", 7*3600)).Format("2006-01-02")
	if day != s.Day {
		s.Day = day
		s.Completed = 0
	}
	r := WorkReceipt{CanPay: true}
	if s.Completed >= 3 {
		r.Message = "Đã nhận đủ tiếp tế hôm nay"
		return r, nil
	}
	if o.Action == "start" {
		s.Match = newEquipProof()
		s.Started = now.Unix()
		return r, nil
	}
	elapsed := now.Unix() - s.Started
	if s.Match == "" || s.Match != o.Match || elapsed < 45 || elapsed > 7200 {
		return r, ErrInvalidWork
	}
	s.Match = ""
	s.Started = 0
	s.Completed++
	switch s.Completed {
	case 1:
		change("engine_1", 4)
		r.Message = "+4 Lõi động cơ I"
	case 2:
		change("armor_1", 4)
		change("weapon_1", 4)
		r.Message = "+4 Hợp kim giáp I  •  +4 Chip hỏa lực I"
	case 3:
		s.Days = (s.Days + 1) % 7
		key := "supply"
		if s.Days == 0 {
			key = "supply_bonus"
		}
		change(key, 1)
		r.Message = "+1 Hòm tiếp tế   •   Chọn phi cơ trong Xưởng để nhận mảnh"
	}
	return r, nil
}
