package store

import (
	_ "embed"
	"encoding/json"
	"time"
)

//go:embed aircrafts_catalog.json
var embeddedCatalogJSON []byte

// AircraftSkill defines one structured skill slot (skill1, skill2, maneuver, ultimate).
type AircraftSkill struct {
	Slot        string  `json:"slot" bson:"slot"`
	ID          int     `json:"id" bson:"id"`
	IDName      string  `json:"idName" bson:"idName"`
	Title       string  `json:"title" bson:"title"`
	Description string  `json:"description" bson:"description"`
	Cooldown    float64 `json:"cooldown" bson:"cooldown"`
}

// AircraftGrowth holds per-level and per-star scaling factors.
type AircraftGrowth struct {
	HPPerLevel     float64 `json:"hpPerLevel" bson:"hpPerLevel"`
	DamagePerLevel float64 `json:"damagePerLevel" bson:"damagePerLevel"`
	StarMultiplier float64 `json:"starMultiplier" bson:"starMultiplier"`
}

// Aircraft represents a full playable fighter jet record in MongoDB (`aircrafts`)
// and offline JSON (`aircrafts_catalog.json`).
// Rank: 0 = chiến cơ tên tiếng Việt (8 chiếc), 1 = các chiếc còn lại (6 chiếc).
type Aircraft struct {
	RoleID           int             `json:"roleId" bson:"roleId"`
	ID               string          `json:"id" bson:"id"`
	Title            string          `json:"title" bson:"title"`
	Rank             int             `json:"rank" bson:"rank"`
	Rarity           string          `json:"rarity" bson:"rarity"`
	IsLimited        bool            `json:"isLimited" bson:"isLimited"`
	PoolTags         []string        `json:"poolTags" bson:"poolTags"`
	Role             string          `json:"role" bson:"role"`
	AirRole          string          `json:"airRole" bson:"airRole"`
	Grade            string          `json:"grade" bson:"grade"`
	Description      string          `json:"description" bson:"description"`
	Passive          string          `json:"passive" bson:"passive"`
	Trait            string          `json:"trait" bson:"trait"`
	MaxHP            float64         `json:"maxHp" bson:"maxHp"`
	Speed            float64         `json:"speed" bson:"speed"`
	Turn             float64         `json:"turn" bson:"turn"`
	Damage           float64         `json:"damage" bson:"damage"`
	FireInterval     float64         `json:"fireInterval" bson:"fireInterval"`
	BulletSpeed      float64         `json:"bulletSpeed" bson:"bulletSpeed"`
	Range            float64         `json:"range" bson:"range"`
	AlternateMuzzles bool            `json:"alternateMuzzles" bson:"alternateMuzzles"`
	Salvos           int             `json:"salvos" bson:"salvos"`
	Skill1           string          `json:"skill1" bson:"skill1"`
	Skill2           string          `json:"skill2" bson:"skill2"`
	Skills           []AircraftSkill `json:"skills" bson:"skills"`
	Growth           AircraftGrowth  `json:"growth" bson:"growth"`
	ConfigVersion    int             `json:"configVersion" bson:"configVersion"`
	UpdatedAt        time.Time       `json:"updatedAt" bson:"updatedAt"`
}

type AircraftRole struct {
	ID          int    `json:"id" bson:"_id"`
	Code        string `json:"code" bson:"code"`
	Name        string `json:"name" bson:"name"`
	Description string `json:"description" bson:"description"`
	Color       string `json:"color" bson:"color"`
	Icon        string `json:"icon" bson:"icon"`
	SortOrder   int    `json:"sortOrder" bson:"sortOrder"`
	Active      bool   `json:"active" bson:"active"`
}

func DefaultAircraftRoles() []AircraftRole {
	return append([]AircraftRole(nil), loadedCatalog.Roles...)
}

type embeddedCatalogFile struct {
	Roles         []AircraftRole `json:"aircraftRoles"`
	ConfigVersion int            `json:"configVersion"`
	Aircrafts     []Aircraft     `json:"aircrafts"`
}

var loadedCatalog = mustLoadCatalog()

func mustLoadCatalog() embeddedCatalogFile {
	var c embeddedCatalogFile
	if err := json.Unmarshal(embeddedCatalogJSON, &c); err != nil {
		panic("invalid embedded aircrafts_catalog.json: " + err.Error())
	}
	return c
}

func CatalogVersion() int { return loadedCatalog.ConfigVersion }

func DefaultAircrafts() []Aircraft {
	now := time.Now().UTC()
	out := make([]Aircraft, len(loadedCatalog.Aircrafts))
	for i, a := range loadedCatalog.Aircrafts {
		a.ConfigVersion = loadedCatalog.ConfigVersion
		a.UpdatedAt = now
		out[i] = a
	}
	return out
}
