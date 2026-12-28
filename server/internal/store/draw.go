package store

import (
	"context"
	"go.mongodb.org/mongo-driver/v2/bson"
	"go.mongodb.org/mongo-driver/v2/mongo"
	"time"
)

// DrawSnapshot always belongs to the current transaction. Only an initial
// read needs the request receipt and live banner, even for a closed season.
type DrawSnapshot struct {
	Dirty     map[string]bool  `bson:"-" json:"-"`
	Profile   PlayerProfile    `bson:"profile"`
	Owned     []PlayerAircraft `bson:"owned"`
	Inventory []InventoryItem  `bson:"inventory"`
	State     GachaState       `bson:"state"`
	Receipt   GachaLog         `bson:"receipt"`
	Banner    GachaBanner      `bson:"banner"`
}

func (s *MongoStore) ReadDraw(uid, banner, group string) (DrawSnapshot, error) {
	ctx, cancel := context.WithTimeout(s.baseCtx(), 8*time.Second)
	defer cancel()
	var out DrawSnapshot
	pipe := mongo.Pipeline{
		{{Key: "$match", Value: bson.M{"userId": uid}}},
		{{Key: "$project", Value: bson.M{"profile": "$$ROOT", "_id": 0}}},
	}
	// Constant equality predicates use the same user-scoped indexes as the
	// individual reads. The driver cannot parallelize commands on a session.
	join := func(c *mongo.Collection, field string, where bson.M, order bson.D) {
		stages := mongo.Pipeline{{{Key: "$match", Value: where}}}
		if order != nil {
			stages = append(stages, bson.D{{Key: "$sort", Value: order}})
		}
		pipe = append(pipe, bson.D{{Key: "$lookup", Value: bson.M{"from": c.Name(), "pipeline": stages, "as": field}}})
		if order == nil {
			pipe = append(pipe, bson.D{{Key: "$set", Value: bson.M{field: bson.M{"$arrayElemAt": bson.A{"$" + field, 0}}}}})
		}
	}
	join(s.playerAircrafts, "owned", bson.M{"userId": uid}, bson.D{{Key: "aircraftId", Value: 1}})
	join(s.inventory, "inventory", bson.M{"userId": uid}, bson.D{{Key: "category", Value: -1}, {Key: "itemId", Value: 1}})
	join(s.gachaStates, "state", bson.M{"userId": uid, "bannerId": banner}, nil)
	if group != "" {
		join(s.gachaLogs, "receipt", bson.M{"userId": uid, "pullGroupId": group}, nil)
		join(s.banners, "banner", bson.M{"bannerId": banner}, nil)
	}
	cur, err := s.profiles.Aggregate(ctx, pipe)
	if err != nil {
		return out, err
	}
	defer cur.Close(ctx)
	if !cur.Next(ctx) {
		if cur.Err() != nil {
			return out, cur.Err()
		}
		return out, ErrNotFound
	}
	err = cur.Decode(&out)
	return out, err
}

func (s *JSONStore) ReadDraw(uid, banner, group string) (DrawSnapshot, error) {
	s.mu.Lock()
	defer s.mu.Unlock()
	s.ensureLocked(uid)
	d := DrawSnapshot{Profile: s.Profiles[uid], Owned: append([]PlayerAircraft{}, s.PlayerAircrafts[uid]...), Inventory: append([]InventoryItem{}, s.Inventories[uid]...), State: s.GachaStates[uid][banner]}
	if group != "" {
		for _, b := range s.Banners {
			if b.BannerID == banner {
				d.Banner = b
				break
			}
		}
		for _, l := range s.GachaLogs[uid] {
			if l.PullGroupID == group {
				d.Receipt = l
				break
			}
		}
	}
	return d, nil
}
