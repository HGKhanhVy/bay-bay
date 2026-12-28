// Package main checks the approved role map. Writes require an explicit -apply.
package main

import (
	"context"
	"errors"
	"flag"
	"fmt"
	"os"
	"reflect"
	"strings"
	"time"

	"baybay-server/internal/envload"
	"baybay-server/internal/store"
	"go.mongodb.org/mongo-driver/v2/bson"
	"go.mongodb.org/mongo-driver/v2/mongo"
	"go.mongodb.org/mongo-driver/v2/mongo/options"
)

type snapshot struct {
	roles  map[int]store.AircraftRole
	planes map[string]bson.M
}

func inspect(ctx context.Context, db *mongo.Database) (snapshot, error) {
	s := snapshot{map[int]store.AircraftRole{}, map[string]bson.M{}}
	for _, name := range []string{"aircraft_roles", "aircrafts"} {
		cur, err := db.Collection(name).Find(ctx, bson.M{})
		if err != nil {
			return s, err
		}
		defer cur.Close(ctx)
		for cur.Next(ctx) {
			if name == "aircraft_roles" {
				var role store.AircraftRole
				if err := cur.Decode(&role); err != nil {
					return s, err
				}
				s.roles[role.ID] = role
			} else {
				var a bson.M
				if err := cur.Decode(&a); err != nil {
					return s, err
				}
				id, ok := a["id"].(string)
				if !ok || s.planes[id] != nil {
					return s, errors.New("unexpected aircraft key")
				}
				s.planes[id] = a
			}
		}
		if cur.Err() != nil {
			return s, cur.Err()
		}
	}
	if len(s.planes) != 14 || len(s.roles) > 6 {
		return s, errors.New("unexpected catalog size")
	}
	for _, a := range store.DefaultAircrafts() {
		plane, ok := s.planes[a.ID]
		if !ok {
			return s, errors.New("missing aircraft")
		}
		if v := plane["roleId"]; v != nil && fmt.Sprint(v) != "0" && fmt.Sprint(v) != fmt.Sprint(a.RoleID) {
			return s, errors.New("role conflict")
		}
	}
	for _, r := range store.DefaultAircraftRoles() {
		if existing, ok := s.roles[r.ID]; ok && existing != r {
			return s, errors.New("role definition conflict")
		}
	}
	for key := range s.roles {
		if key < 1 || key > 6 {
			return s, errors.New("unexpected role key")
		}
	}
	return s, nil
}
func (s snapshot) report() int {
	ok := 0
	for _, a := range store.DefaultAircrafts() {
		id := s.planes[a.ID]["roleId"]
		fmt.Printf("%s: %v -> %d\n", a.ID, id, a.RoleID)
		if fmt.Sprint(id) == fmt.Sprint(a.RoleID) {
			ok++
		}
	}
	fmt.Printf("roles=%d matched=%d/14\n", len(s.roles), ok)
	return ok
}
func update(ctx context.Context, db *mongo.Database) error {
	old, err := inspect(ctx, db)
	if err != nil {
		return err
	}
	for _, r := range store.DefaultAircraftRoles() {
		if _, ok := old.roles[r.ID]; !ok {
			if _, e := db.Collection("aircraft_roles").InsertOne(ctx, r); e != nil {
				return e
			}
		}
	}
	for _, a := range store.DefaultAircrafts() {
		res, e := db.Collection("aircrafts").UpdateOne(ctx, bson.M{"id": a.ID}, bson.M{"$set": bson.M{"roleId": a.RoleID}, "$max": bson.M{"configVersion": a.ConfigVersion}})
		if e != nil {
			return e
		}
		if res.MatchedCount != 1 {
			return errors.New("aircraft missing")
		}
	}
	next, e := inspect(ctx, db)
	if e != nil {
		return e
	}
	if len(next.roles) != 6 {
		return errors.New("incomplete role set")
	}
	for _, a := range store.DefaultAircrafts() {
		before, after := old.planes[a.ID], next.planes[a.ID]
		if fmt.Sprint(after["roleId"]) != fmt.Sprint(a.RoleID) {
			return errors.New("wrong roleId")
		}
		for _, k := range []string{"roleId", "configVersion"} {
			delete(before, k)
			delete(after, k)
		}
		if !reflect.DeepEqual(before, after) {
			return errors.New("unexpected field change")
		}
	}
	return nil
}
func run(apply bool) error {
	if e := envload.LoadFile(".env"); e != nil {
		return e
	}
	uri := strings.TrimSpace(os.Getenv("MONGODB_URI"))
	if uri == "" {
		return errors.New("no uri")
	}
	name := strings.TrimSpace(os.Getenv("MONGODB_DB"))
	if name == "" {
		name = "baybay"
	}
	c, err := mongo.Connect(options.Client().ApplyURI(uri).SetServerSelectionTimeout(10 * time.Second))
	if err != nil {
		return err
	}
	defer c.Disconnect(context.Background())
	ctx, cancel := context.WithTimeout(context.Background(), 45*time.Second)
	defer cancel()
	db := c.Database(name)
	s, err := inspect(ctx, db)
	if err != nil {
		return err
	}
	if !apply {
		s.report()
		return nil
	}
	session, err := c.StartSession()
	if err != nil {
		return err
	}
	defer session.EndSession(ctx)
	_, err = session.WithTransaction(ctx, func(tx context.Context) (any, error) { return nil, update(tx, db) })
	if err != nil {
		return err
	}
	final, err := inspect(ctx, db)
	if err != nil {
		return err
	}
	if final.report() != 14 || len(final.roles) != 6 {
		return errors.New("incomplete commit")
	}
	fmt.Println("verified all 6 definitions and all 14 aircraft. All non-role gameplay fields preserved.")
	return nil
}
func main() {
	apply := flag.Bool("apply", false, "commit the checked migration")
	flag.Parse()
	if err := run(*apply); err != nil {
		fmt.Printf("role check failed (%T)", err)
		var cmd mongo.CommandError
		if errors.As(err, &cmd) {
			fmt.Printf(" mongo code=%d", cmd.Code)
		}
		fmt.Println()
		os.Exit(1)
	}
}
