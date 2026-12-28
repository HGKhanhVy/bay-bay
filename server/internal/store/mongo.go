package store

import (
	"context"
	"errors"
	"fmt"
	"strings"
	"time"

	"go.mongodb.org/mongo-driver/v2/bson"
	"go.mongodb.org/mongo-driver/v2/mongo"
	"go.mongodb.org/mongo-driver/v2/mongo/options"
)

// MongoStore persists all game entities in normalized MongoDB collections.
type MongoStore struct {
	tx              context.Context
	client          *mongo.Client
	db              *mongo.Database
	users           *mongo.Collection
	aircrafts       *mongo.Collection
	profiles        *mongo.Collection
	playerAircrafts *mongo.Collection
	inventory       *mongo.Collection
	banners         *mongo.Collection
	gachaStates     *mongo.Collection
	gachaLogs       *mongo.Collection
	ledger          *mongo.Collection
}

func NewMongoStore(ctx context.Context, uri, dbName string) (*MongoStore, error) {
	if strings.TrimSpace(dbName) == "" {
		dbName = "baybay"
	}
	client, err := mongo.Connect(options.Client().ApplyURI(uri).SetConnectTimeout(10 * time.Second))
	if err != nil {
		return nil, fmt.Errorf("mongo connect: %w", err)
	}
	pingCtx, cancel := context.WithTimeout(ctx, 10*time.Second)
	defer cancel()
	if err := client.Ping(pingCtx, nil); err != nil {
		_ = client.Disconnect(context.Background())
		return nil, fmt.Errorf("mongo ping: %w", err)
	}

	db := client.Database(dbName)
	ms := &MongoStore{
		client:          client,
		db:              db,
		users:           db.Collection("users"),
		aircrafts:       db.Collection("aircrafts"),
		profiles:        db.Collection("player_profiles"),
		playerAircrafts: db.Collection("player_aircrafts"),
		inventory:       db.Collection("player_inventory"),
		banners:         db.Collection("gacha_banners"),
		gachaStates:     db.Collection("gacha_states"),
		gachaLogs:       db.Collection("gacha_logs"),
		ledger:          db.Collection("currency_ledger"),
	}

	if err := ms.ensureIndexes(ctx); err != nil {
		_ = client.Disconnect(context.Background())
		return nil, err
	}
	return ms, nil
}

func (s *MongoStore) ensureIndexes(ctx context.Context) error {
	c, cancel := context.WithTimeout(ctx, 15*time.Second)
	defer cancel()

	idxJobs := []struct {
		col    *mongo.Collection
		models []mongo.IndexModel
	}{
		{s.users, []mongo.IndexModel{
			{Keys: bson.D{{Key: "id", Value: 1}}, Options: options.Index().SetUnique(true).SetName("uniq_id")},
			{Keys: bson.D{{Key: "emailLower", Value: 1}}, Options: options.Index().SetUnique(true).SetName("uniq_email_lower")},
			{Keys: bson.D{{Key: "displayNameLower", Value: 1}}, Options: options.Index().SetUnique(true).SetName("uniq_name_lower")},
		}},
		{s.aircrafts, []mongo.IndexModel{
			{Keys: bson.D{{Key: "id", Value: 1}}, Options: options.Index().SetUnique(true).SetName("uniq_aircraft_id")},
			{Keys: bson.D{{Key: "rank", Value: 1}, {Key: "id", Value: 1}}, Options: options.Index().SetName("idx_aircraft_rank")},
		}},
		{s.profiles, []mongo.IndexModel{
			{Keys: bson.D{{Key: "equipProof", Value: 1}}, Options: options.Index().SetSparse(true).SetName("idx_equip_proof")},
			{Keys: bson.D{{Key: "userId", Value: 1}}, Options: options.Index().SetUnique(true).SetName("uniq_profile_user")},
		}},
		{s.playerAircrafts, []mongo.IndexModel{
			{Keys: bson.D{{Key: "userId", Value: 1}, {Key: "aircraftId", Value: 1}}, Options: options.Index().SetUnique(true).SetName("uniq_user_aircraft")},
		}},
		{s.inventory, []mongo.IndexModel{
			{Keys: bson.D{{Key: "userId", Value: 1}, {Key: "itemId", Value: 1}}, Options: options.Index().SetUnique(true).SetName("uniq_user_item")},
		}},
		{s.banners, []mongo.IndexModel{
			{Keys: bson.D{{Key: "bannerId", Value: 1}}, Options: options.Index().SetUnique(true).SetName("uniq_banner_id")},
		}},
		{s.gachaStates, []mongo.IndexModel{
			{Keys: bson.D{{Key: "userId", Value: 1}, {Key: "bannerId", Value: 1}}, Options: options.Index().SetUnique(true).SetName("uniq_user_banner")},
		}},
		{s.gachaLogs, []mongo.IndexModel{
			{Keys: bson.D{{Key: "userId", Value: 1}, {Key: "pullGroupId", Value: 1}}, Options: options.Index().SetUnique(true).SetName("uniq_pull_user")},
			{Keys: bson.D{{Key: "userId", Value: 1}, {Key: "createdAt", Value: -1}}, Options: options.Index().SetName("idx_gacha_logs_user")},
		}},
		{s.ledger, []mongo.IndexModel{
			{Keys: bson.D{{Key: "userId", Value: 1}, {Key: "createdAt", Value: -1}}, Options: options.Index().SetName("idx_ledger_user")},
		}},
	}
	for _, j := range idxJobs {
		if _, err := j.col.Indexes().CreateMany(c, j.models); err != nil {
			return fmt.Errorf("index %s: %w", j.col.Name(), err)
		}
	}
	return nil
}

func (s *MongoStore) Backend() string { return "mongodb" }
func (s *MongoStore) DBName() string  { return s.db.Name() }

func (s *MongoStore) Close(ctx context.Context) error {
	return s.client.Disconnect(ctx)
}

func (s *MongoStore) CreateUser(u User) error {
	ctx, cancel := context.WithTimeout(s.baseCtx(), 8*time.Second)
	defer cancel()

	u.EmailLower = strings.ToLower(strings.TrimSpace(u.Email))
	u.DisplayNameLower = strings.ToLower(strings.TrimSpace(u.DisplayName))
	if u.Role == "" {
		u.Role = "player"
	}
	if u.Status == "" {
		u.Status = "active"
	}
	_, err := s.users.InsertOne(ctx, u)
	if err != nil {
		if mongo.IsDuplicateKeyError(err) {
			msg := err.Error()
			if strings.Contains(msg, "uniq_name_lower") || strings.Contains(msg, "displayNameLower") {
				return ErrNameExists
			}
			return ErrEmailExists
		}
		return err
	}
	return s.EnsurePlayerInitialized(u.ID)
}

func (s *MongoStore) FindByLogin(login string) (User, error) {
	ctx, cancel := context.WithTimeout(s.baseCtx(), 8*time.Second)
	defer cancel()
	key := strings.ToLower(strings.TrimSpace(login))
	var u User
	err := s.users.FindOne(ctx, bson.M{"$or": []bson.M{{"emailLower": key}, {"displayNameLower": key}}}).Decode(&u)
	if err != nil {
		if errors.Is(err, mongo.ErrNoDocuments) {
			return User{}, ErrNotFound
		}
		return User{}, err
	}
	return u, nil
}

func (s *MongoStore) FindByID(id string) (User, error) {
	ctx, cancel := context.WithTimeout(s.baseCtx(), 8*time.Second)
	defer cancel()
	var u User
	err := s.users.FindOne(ctx, bson.M{"id": id}).Decode(&u)
	if err != nil {
		if errors.Is(err, mongo.ErrNoDocuments) {
			return User{}, ErrNotFound
		}
		return User{}, err
	}
	return u, nil
}

func (s *MongoStore) TouchLogin(id string, at time.Time) error {
	ctx, cancel := context.WithTimeout(s.baseCtx(), 8*time.Second)
	defer cancel()
	res, err := s.users.UpdateOne(ctx, bson.M{"id": id}, bson.M{"$set": bson.M{"lastLoginAt": at}})
	if err != nil {
		return err
	}
	if res.MatchedCount == 0 {
		return ErrNotFound
	}
	return nil
}

func (s *MongoStore) ListAircraftRoles() ([]AircraftRole, error) {
	ctx, cancel := context.WithTimeout(s.baseCtx(), 8*time.Second)
	defer cancel()
	cur, err := s.db.Collection("aircraft_roles").Find(ctx, bson.M{}, options.Find().SetSort(bson.D{{Key: "sortOrder", Value: 1}, {Key: "_id", Value: 1}}))
	if err != nil {
		return nil, err
	}
	defer cur.Close(ctx)
	out := []AircraftRole{}
	err = cur.All(ctx, &out)
	return out, err
}

func (s *MongoStore) SeedAircrafts(items []Aircraft) error {
	ctx, cancel := context.WithTimeout(s.baseCtx(), 30*time.Second)
	defer cancel()
	upsert := options.UpdateOne().SetUpsert(true)
	for _, r := range DefaultAircraftRoles() {
		if _, err := s.db.Collection("aircraft_roles").UpdateOne(ctx, bson.M{"_id": r.ID}, bson.M{"$setOnInsert": r}, upsert); err != nil {
			return err
		}
	}
	for _, a := range items {
		// Provision missing aircraft without replacing live stats or skills on restart.
		if _, err := s.aircrafts.UpdateOne(ctx, bson.M{"id": a.ID}, bson.M{"$setOnInsert": a}, upsert); err != nil {
			return err
		}
		if a.ID == "OngTho" || a.ID == "Kite" {
			if _, err := s.aircrafts.UpdateOne(ctx, bson.M{"id": a.ID, "rarity": "B"}, bson.M{"$set": bson.M{"rarity": "A"}, "$max": bson.M{"configVersion": a.ConfigVersion}}); err != nil {
				return err
			}
		}
		if _, err := s.aircrafts.UpdateOne(ctx, bson.M{"id": a.ID, "roleId": bson.M{"$in": bson.A{nil, 0}}}, bson.M{"$set": bson.M{"roleId": a.RoleID}, "$max": bson.M{"configVersion": a.ConfigVersion}}); err != nil {
			return err
		}
	}
	return nil
}

func (s *MongoStore) ListAircrafts(rankFilter *int) ([]Aircraft, error) {
	ctx, cancel := context.WithTimeout(s.baseCtx(), 8*time.Second)
	defer cancel()
	filter := bson.M{}
	if rankFilter != nil {
		filter["rank"] = *rankFilter
	}
	cur, err := s.aircrafts.Find(ctx, filter, options.Find().SetSort(bson.D{{Key: "rank", Value: 1}, {Key: "id", Value: 1}}))
	if err != nil {
		return nil, err
	}
	defer cur.Close(ctx)
	var out []Aircraft
	if err := cur.All(ctx, &out); err != nil {
		return nil, err
	}
	if out == nil {
		out = []Aircraft{}
	}
	return out, nil
}

func (s *MongoStore) GetAircraftByID(id string) (Aircraft, error) {
	ctx, cancel := context.WithTimeout(s.baseCtx(), 8*time.Second)
	defer cancel()
	var a Aircraft
	err := s.aircrafts.FindOne(ctx, bson.M{"id": id}).Decode(&a)
	if err != nil {
		if errors.Is(err, mongo.ErrNoDocuments) {
			return Aircraft{}, ErrNotFound
		}
		return Aircraft{}, err
	}
	return a, nil
}

func (s *MongoStore) SeedBanners(items []GachaBanner) error {
	ctx, cancel := context.WithTimeout(s.baseCtx(), 10*time.Second)
	defer cancel()
	for _, b := range items {
		if _, err := s.banners.UpdateOne(ctx, bson.M{"bannerId": b.BannerID}, bson.M{"$setOnInsert": b}, options.UpdateOne().SetUpsert(true)); err != nil {
			return err
		}
		// One-time migration of the legacy pools. Preserve prices, rates and season dates.
		if _, err := s.banners.UpdateOne(ctx, bson.M{"bannerId": b.BannerID, "topPool": bson.M{"$exists": false}}, bson.M{"$set": bson.M{"topPool": b.TopPool, "highPool": b.HighPool, "selectableTargets": b.SelectableTargets, "defaultTargetId": b.DefaultTargetID}}); err != nil {
			return err
		}
		if _, err := s.banners.UpdateOne(ctx, bson.M{"bannerId": b.BannerID, "rewardVersion": bson.M{"$in": bson.A{nil, 0}}}, bson.M{"$set": bson.M{"rateTop": b.RateTop, "rateHigh": b.RateHigh, "highPool": b.HighPool, "selectableTargets": b.SelectableTargets, "rewardVersion": b.RewardVersion}}); err != nil {
			return err
		}
		current, e := s.GetBanner(b.BannerID)
		if e != nil {
			return e
		}
		if _, err := s.gachaStates.UpdateMany(ctx, bson.M{"bannerId": b.BannerID, "targetAircraftId": bson.M{"$nin": current.SelectableTargets}}, bson.M{"$set": bson.M{"targetAircraftId": current.DefaultTargetID}}); err != nil {
			return err
		}

	}
	return nil
}

func (s *MongoStore) ListBanners() ([]GachaBanner, error) {
	ctx, cancel := context.WithTimeout(s.baseCtx(), 8*time.Second)
	defer cancel()
	cur, err := s.banners.Find(ctx, bson.M{"active": true}, options.Find().SetSort(bson.D{{Key: "type", Value: -1}}))
	if err != nil {
		return nil, err
	}
	defer cur.Close(ctx)
	var out []GachaBanner
	if err := cur.All(ctx, &out); err != nil {
		return nil, err
	}
	if out == nil {
		out = []GachaBanner{}
	}
	return out, nil
}

func (s *MongoStore) GetBanner(bannerID string) (GachaBanner, error) {
	ctx, cancel := context.WithTimeout(s.baseCtx(), 8*time.Second)
	defer cancel()
	var b GachaBanner
	err := s.banners.FindOne(ctx, bson.M{"bannerId": bannerID}).Decode(&b)
	if err != nil {
		if errors.Is(err, mongo.ErrNoDocuments) {
			return GachaBanner{}, ErrNotFound
		}
		return GachaBanner{}, err
	}
	return b, nil
}

func (s *MongoStore) baseCtx() context.Context {
	if s.tx != nil {
		return s.tx
	}
	return context.Background()
}

func (s *MongoStore) AtomicPull(fn func(Store) error) error {
	ctx, cancel := context.WithTimeout(context.Background(), 15*time.Second)
	defer cancel()
	session, err := s.client.StartSession()
	if err != nil {
		return err
	}
	defer session.EndSession(context.Background())
	_, err = session.WithTransaction(ctx, func(sc context.Context) (any, error) {
		tx := *s
		tx.tx = sc
		return nil, fn(&tx)
	})
	return err
}
