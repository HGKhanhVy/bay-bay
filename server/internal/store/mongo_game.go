package store

import (
	"context"
	"errors"
	"time"

	"go.mongodb.org/mongo-driver/v2/bson"
	"go.mongodb.org/mongo-driver/v2/mongo"
	"go.mongodb.org/mongo-driver/v2/mongo/options"
)

func (s *MongoStore) EnsurePlayerInitialized(userID string) error {
	ctx, cancel := context.WithTimeout(s.baseCtx(), 12*time.Second)
	defer cancel()
	now := time.Now().UTC()

	// 1. Player profile (upsert only on insert so existing balances are never overwritten)
	def := NewDefaultPlayerProfile(userID, now)
	res, err := s.profiles.UpdateOne(ctx, bson.M{"userId": userID}, bson.M{"$setOnInsert": def}, options.UpdateOne().SetUpsert(true))
	if err != nil {
		return err
	}
	if res.UpsertedCount > 0 {
		if _, e := s.ledger.InsertMany(ctx, []any{
			CurrencyLedgerEntry{UserID: userID, Currency: "gold", Delta: def.Gold, BalanceAfter: def.Gold, Reason: "starter_bonus", RefID: "init", CreatedAt: now},
			CurrencyLedgerEntry{UserID: userID, Currency: "gem", Delta: def.Gem, BalanceAfter: def.Gem, Reason: "starter_bonus", RefID: "init", CreatedAt: now},
		}); e != nil {
			return e
		}
	}

	// 2. Starter aircrafts (only if player has zero aircrafts yet)
	cnt, err := s.playerAircrafts.CountDocuments(ctx, bson.M{"userId": userID})
	if err != nil {
		return err
	}
	if cnt == 0 {
		for _, id := range DefaultStarterAircraftIDs() {
			pa := PlayerAircraft{
				UserID: userID, AircraftID: id, Level: 1, Star: 1, Upgrades: PlayerAircraftUpgrades{1, 1, 1}, Shards: 0,
				ObtainedAt: now, ObtainedFrom: "starter",
			}
			if _, e := s.playerAircrafts.UpdateOne(ctx, bson.M{"userId": userID, "aircraftId": id}, bson.M{"$setOnInsert": pa}, options.UpdateOne().SetUpsert(true)); e != nil {
				return e
			}
		}
	}

	// 3. Starter inventory tickets (only if player has zero tickets record)
	invCnt, err := s.inventory.CountDocuments(ctx, bson.M{"userId": userID})
	if err != nil {
		return err
	}
	if invCnt == 0 {
		for _, it := range DefaultStarterInventory(userID, now) {
			if _, e := s.inventory.UpdateOne(ctx, bson.M{"userId": userID, "itemId": it.ItemID}, bson.M{"$setOnInsert": it}, options.UpdateOne().SetUpsert(true)); e != nil {
				return e
			}
			if _, e := s.ledger.InsertOne(ctx, CurrencyLedgerEntry{UserID: userID, Currency: it.ItemID, Delta: it.Qty, BalanceAfter: it.Qty, Reason: "starter_bonus", RefID: "init", CreatedAt: now}); e != nil {
				return e
			}
		}
	}

	// 4. Default gacha states for each active banner
	banners, err := s.ListBanners()
	if err != nil {
		return err
	}
	{
		for _, b := range banners {
			gs := GachaState{
				UserID: userID, BannerID: b.BannerID, PityCount: 0, GuaranteedUp: false,
				TargetAircraftID: b.DefaultTargetID, TotalPulls: 0, UpdatedAt: now,
			}
			if _, e := s.gachaStates.UpdateOne(ctx, bson.M{"userId": userID, "bannerId": b.BannerID}, bson.M{"$setOnInsert": gs}, options.UpdateOne().SetUpsert(true)); e != nil {
				return e
			}
		}
	}
	return nil
}

func (s *MongoStore) GetPlayerProfile(userID string) (PlayerProfile, error) {
	ctx, cancel := context.WithTimeout(s.baseCtx(), 8*time.Second)
	defer cancel()
	var p PlayerProfile
	err := s.profiles.FindOne(ctx, bson.M{"userId": userID}).Decode(&p)
	if err != nil {
		if errors.Is(err, mongo.ErrNoDocuments) {
			if err := s.EnsurePlayerInitialized(userID); err != nil {
				return PlayerProfile{}, err
			}
			err = s.profiles.FindOne(ctx, bson.M{"userId": userID}).Decode(&p)
		}
		if err != nil {
			return PlayerProfile{}, err
		}
	}
	return p, nil
}

func (s *MongoStore) ListPlayerAircrafts(userID string) ([]PlayerAircraft, error) {
	ctx, cancel := context.WithTimeout(s.baseCtx(), 8*time.Second)
	defer cancel()
	cur, err := s.playerAircrafts.Find(ctx, bson.M{"userId": userID}, options.Find().SetSort(bson.D{{Key: "aircraftId", Value: 1}}))
	if err != nil {
		return nil, err
	}
	defer cur.Close(ctx)
	var out []PlayerAircraft
	if err := cur.All(ctx, &out); err != nil {
		return nil, err
	}
	if out == nil {
		out = []PlayerAircraft{}
	}
	return out, nil
}

func (s *MongoStore) ListPlayerInventory(userID string) ([]InventoryItem, error) {
	ctx, cancel := context.WithTimeout(s.baseCtx(), 8*time.Second)
	defer cancel()
	cur, err := s.inventory.Find(ctx, bson.M{"userId": userID}, options.Find().SetSort(bson.D{{Key: "category", Value: -1}, {Key: "itemId", Value: 1}}))
	if err != nil {
		return nil, err
	}
	defer cur.Close(ctx)
	var out []InventoryItem
	if err := cur.All(ctx, &out); err != nil {
		return nil, err
	}
	if out == nil {
		out = []InventoryItem{}
	}
	return out, nil
}

func (s *MongoStore) ListGachaStates(userID string) ([]GachaState, error) {
	ctx, cancel := context.WithTimeout(s.baseCtx(), 8*time.Second)
	defer cancel()
	cur, err := s.gachaStates.Find(ctx, bson.M{"userId": userID})
	if err != nil {
		return nil, err
	}
	defer cur.Close(ctx)
	var out []GachaState
	if err := cur.All(ctx, &out); err != nil {
		return nil, err
	}
	if out == nil {
		out = []GachaState{}
	}
	return out, nil
}

func (s *MongoStore) GetGachaState(userID, bannerID string) (GachaState, error) {
	ctx, cancel := context.WithTimeout(s.baseCtx(), 8*time.Second)
	defer cancel()
	var st GachaState
	err := s.gachaStates.FindOne(ctx, bson.M{"userId": userID, "bannerId": bannerID}).Decode(&st)
	if err != nil {
		if errors.Is(err, mongo.ErrNoDocuments) {
			return GachaState{}, ErrNotFound
		}
		return GachaState{}, err
	}
	return st, nil
}

func (s *MongoStore) SetGachaTarget(userID, bannerID, aircraftID string) (GachaState, error) {
	ctx, cancel := context.WithTimeout(s.baseCtx(), 8*time.Second)
	defer cancel()
	now := time.Now().UTC()
	var st GachaState
	err := s.gachaStates.FindOneAndUpdate(
		ctx,
		bson.M{"userId": userID, "bannerId": bannerID},
		bson.M{
			"$set":         bson.M{"targetAircraftId": aircraftID, "updatedAt": now},
			"$setOnInsert": bson.M{"userId": userID, "bannerId": bannerID, "pityCount": 0, "guaranteedUp": false, "totalPulls": 0},
		},
		options.FindOneAndUpdate().SetUpsert(true).SetReturnDocument(options.After),
	).Decode(&st)
	return st, err
}

func (s *MongoStore) EquipAircraft(userID, aircraftID, room string) (PlayerProfile, error) {
	ctx, cancel := context.WithTimeout(s.baseCtx(), 8*time.Second)
	defer cancel()
	cnt, err := s.playerAircrafts.CountDocuments(ctx, bson.M{"userId": userID, "aircraftId": aircraftID})
	if err != nil {
		return PlayerProfile{}, err
	}
	if cnt == 0 {
		return PlayerProfile{}, ErrNotFound
	}
	var p PlayerProfile
	err = s.profiles.FindOneAndUpdate(
		ctx,
		bson.M{"userId": userID},
		bson.M{"$set": bson.M{"selectedAircraftId": aircraftID, "equipProof": newEquipProof(), "equipRoom": room, "proofExpires": time.Now().Add(2 * time.Hour).Unix(), "updatedAt": time.Now().UTC()}},
		options.FindOneAndUpdate().SetReturnDocument(options.After),
	).Decode(&p)
	return p, err
}

// ConsumeForPull atomically checks and deducts tickets first, or falls back to gold/gem.
func (s *MongoStore) ConsumeForPull(snapshot DrawSnapshot, ticketItemID string, ticketQty int, currency string, currencyCost int, refID string) (string, int, error) {
	userID := snapshot.Profile.UserID
	ctx, cancel := context.WithTimeout(s.baseCtx(), 10*time.Second)
	defer cancel()
	now := time.Now().UTC()

	// The server already read the balance in this transaction. If it
	// covers the ticket cost, still use the guarded atomic deduction.
	for _, item := range snapshot.Inventory {
		if item.ItemID != ticketItemID || item.Qty < ticketQty {
			continue
		}
		var invAfter InventoryItem
		err := s.inventory.FindOneAndUpdate(ctx,
			bson.M{"userId": userID, "itemId": ticketItemID, "qty": bson.M{"$gte": ticketQty}},
			bson.M{"$inc": bson.M{"qty": -ticketQty}, "$set": bson.M{"updatedAt": now}},
			options.FindOneAndUpdate().SetReturnDocument(options.After),
		).Decode(&invAfter)
		if err != nil {
			return "", 0, err
		}
		_, err = s.ledger.InsertOne(ctx, CurrencyLedgerEntry{
			UserID: userID, Currency: ticketItemID, Delta: -ticketQty, BalanceAfter: invAfter.Qty,
			Reason: "gacha_pull", RefID: refID, CreatedAt: now,
		})
		return ticketItemID, ticketQty, err
	}
	// 2. Fallback to atomic currency deduction ("gold" or "gem")
	if currency != "gold" && currency != "gem" {
		return "", 0, ErrInsufficientFunds
	}
	var pAfter PlayerProfile
	err := s.profiles.FindOneAndUpdate(
		ctx,
		bson.M{"userId": userID, currency: bson.M{"$gte": currencyCost}},
		bson.M{"$inc": bson.M{currency: -currencyCost}, "$set": bson.M{"updatedAt": now}},
		options.FindOneAndUpdate().SetReturnDocument(options.After),
	).Decode(&pAfter)
	if err != nil {
		if errors.Is(err, mongo.ErrNoDocuments) {
			return "", 0, ErrInsufficientFunds
		}
		return "", 0, err
	}
	bal := pAfter.Gold
	if currency == "gem" {
		bal = pAfter.Gem
	}
	if _, e := s.ledger.InsertOne(ctx, CurrencyLedgerEntry{
		UserID: userID, Currency: currency, Delta: -currencyCost, BalanceAfter: bal,
		Reason: "gacha_pull", RefID: refID, CreatedAt: now,
	}); e != nil {
		return "", 0, e
	}
	return currency, currencyCost, nil
}

func (s *MongoStore) ApplyPullOutcome(userID, bannerID, obtainedFrom string, newState GachaState, newAircrafts map[string]string, shardsDelta map[string]int, itemDelta map[string]int, bonusGold int, logEntry GachaLog) error {
	ctx, cancel := context.WithTimeout(s.baseCtx(), 15*time.Second)
	defer cancel()
	now := time.Now().UTC()

	// 1. Update gacha state
	newState.UpdatedAt = now
	if _, err := s.gachaStates.UpdateOne(
		ctx,
		bson.M{"userId": userID, "bannerId": bannerID},
		bson.M{"$set": newState},
		options.UpdateOne().SetUpsert(true),
	); err != nil {
		return err
	}

	// Every transaction writes this profile, including zero-gold ticket draws,
	// serializing concurrent draws on different banners for the same pilot.
	var pAfter PlayerProfile
	err := s.profiles.FindOneAndUpdate(ctx, bson.M{"userId": userID},
		bson.M{"$inc": bson.M{"gold": bonusGold, "drawVersion": 1}, "$set": bson.M{"updatedAt": now}},
		options.FindOneAndUpdate().SetReturnDocument(options.After)).Decode(&pAfter)
	if err != nil {
		return err
	}
	if bonusGold > 0 {
		if _, e := s.ledger.InsertOne(ctx, CurrencyLedgerEntry{UserID: userID, Currency: "gold", Delta: bonusGold, BalanceAfter: pAfter.Gold, Reason: "gacha_reward", RefID: logEntry.PullGroupID, CreatedAt: now}); e != nil {
			return e
		}
	}
	// Apply inserts before shards. A single x10 may contain the same
	// previously unowned aircraft more than once.
	var aircraft, items []mongo.WriteModel
	for id := range newAircrafts {
		pa := PlayerAircraft{UserID: userID, AircraftID: id, Level: 1, Star: 1, Upgrades: PlayerAircraftUpgrades{1, 1, 1}, ObtainedAt: now, ObtainedFrom: obtainedFrom}
		aircraft = append(aircraft, mongo.NewUpdateOneModel().
			SetFilter(bson.M{"userId": userID, "aircraftId": id}).
			SetUpdate(bson.M{"$setOnInsert": pa}).SetUpsert(true))
	}
	for id, sh := range shardsDelta {
		if sh > 0 {
			aircraft = append(aircraft, mongo.NewUpdateOneModel().SetFilter(bson.M{"userId": userID, "aircraftId": id}).SetUpdate(bson.M{"$inc": bson.M{"shards": sh}}))
		}
	}
	if len(aircraft) > 0 {
		r, e := s.playerAircrafts.BulkWrite(ctx, aircraft, options.BulkWrite().SetOrdered(true))
		if e != nil {
			return e
		}
		if r.UpsertedCount != int64(len(newAircrafts)) || r.UpsertedCount+r.MatchedCount != int64(len(aircraft)) {
			return ErrNotFound
		}
	}
	for id, qty := range itemDelta {
		if qty <= 0 {
			continue
		}
		name, cat := ItemDisplayMeta(id)
		items = append(items, mongo.NewUpdateOneModel().SetFilter(bson.M{"userId": userID, "itemId": id}).SetUpdate(bson.M{
			"$inc": bson.M{"qty": qty}, "$set": bson.M{"updatedAt": now}, "$setOnInsert": bson.M{"name": name, "category": cat},
		}).SetUpsert(true))
	}
	if len(items) > 0 {
		if _, e := s.inventory.BulkWrite(ctx, items); e != nil {
			return e
		}
	}
	// Append the immutable receipt last.
	if _, err = s.gachaLogs.InsertOne(ctx, logEntry); err != nil {
		return err
	}
	return nil
}

func (s *MongoStore) ListGachaLogs(userID, bannerID string, limit int) ([]GachaLog, error) {
	ctx, cancel := context.WithTimeout(s.baseCtx(), 8*time.Second)
	defer cancel()
	if limit <= 0 || limit > 50 {
		limit = 20
	}
	filter := bson.M{"userId": userID}
	if bannerID != "" {
		filter["bannerId"] = bannerID
	}
	cur, err := s.gachaLogs.Find(ctx, filter, options.Find().SetSort(bson.D{{Key: "createdAt", Value: -1}}).SetLimit(int64(limit)))
	if err != nil {
		return nil, err
	}
	defer cur.Close(ctx)
	var out []GachaLog
	if err := cur.All(ctx, &out); err != nil {
		return nil, err
	}
	if out == nil {
		out = []GachaLog{}
	}
	return out, nil
}

func (s *MongoStore) VerifyEquip(proof, room, id string) (bool, error) {
	ctx, cancel := context.WithTimeout(s.baseCtx(), 6*time.Second)
	defer cancel()
	err := s.profiles.FindOne(ctx, bson.M{"equipProof": proof, "equipRoom": room, "selectedAircraftId": id, "proofExpires": bson.M{"$gt": time.Now().Unix()}}).Err()
	if errors.Is(err, mongo.ErrNoDocuments) {
		return false, nil
	}
	return err == nil, err
}
