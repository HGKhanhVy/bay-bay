package store

import (
	_ "embed"
	"encoding/json"
	"errors"
	"slices"
	"time"
)

var ErrInsufficientFunds = errors.New("Không đủ vé hoặc tiền tệ để thực hiện.")

// PlayerProfile tracks player progression, currencies, and equipped aircraft in `player_profiles`.
type PlayerProfile struct {
	Supply             SupplyProgress `json:"supply" bson:"supply"`
	WorkshopVersion    int            `json:"workshopVersion" bson:"workshopVersion"`
	EquipProof         string         `json:"equipProof,omitempty" bson:"equipProof,omitempty"`
	EquipRoom          string         `json:"equipRoom,omitempty" bson:"equipRoom,omitempty"`
	ProofExpires       int64          `json:"proofExpires,omitempty" bson:"proofExpires,omitempty"`
	UserID             string         `json:"userId" bson:"userId"`
	Level              int            `json:"level" bson:"level"`
	Exp                int            `json:"exp" bson:"exp"`
	RP                 int            `json:"rp" bson:"rp"`
	Gold               int            `json:"gold" bson:"gold"`
	Gem                int            `json:"gem" bson:"gem"`
	Energy             int            `json:"energy" bson:"energy"`
	EnergyUpdatedAt    time.Time      `json:"energyUpdatedAt" bson:"energyUpdatedAt"`
	SelectedAircraftID string         `json:"selectedAircraftId" bson:"selectedAircraftId"`
	CheckinDay         int            `json:"checkinDay" bson:"checkinDay"`
	LastCheckinAt      time.Time      `json:"lastCheckinAt" bson:"lastCheckinAt"`
	UpdatedAt          time.Time      `json:"updatedAt" bson:"updatedAt"`
}

func NewDefaultPlayerProfile(userID string, now time.Time) PlayerProfile {
	return PlayerProfile{
		UserID:             userID,
		Level:              1,
		Exp:                0,
		RP:                 1000,
		Gold:               25694,
		Gem:                620,
		Energy:             105,
		EnergyUpdatedAt:    now,
		SelectedAircraftID: "XichUng",
		CheckinDay:         0,
		UpdatedAt:          now,
	}
}

// PlayerAircraftUpgrades stores upgrade tiers per aircraft subsystem.
type PlayerAircraftUpgrades struct {
	Engine int `json:"engine" bson:"engine"`
	Weapon int `json:"weapon" bson:"weapon"`
	Armor  int `json:"armor" bson:"armor"`
}

// PlayerAircraft stores one owned aircraft instance per (userId, aircraftId) in `player_aircrafts`.
type PlayerAircraft struct {
	UserID       string                 `json:"userId" bson:"userId"`
	AircraftID   string                 `json:"aircraftId" bson:"aircraftId"`
	Level        int                    `json:"level" bson:"level"`
	Star         int                    `json:"star" bson:"star"`
	Shards       int                    `json:"shards" bson:"shards"`
	Upgrades     PlayerAircraftUpgrades `json:"upgrades" bson:"upgrades"`
	EquippedSkin string                 `json:"equippedSkin" bson:"equippedSkin"`
	ObtainedAt   time.Time              `json:"obtainedAt" bson:"obtainedAt"`
	ObtainedFrom string                 `json:"obtainedFrom" bson:"obtainedFrom"`
}

// InventoryItem stores stackable tickets and materials per (userId, itemId) in `player_inventory`.
type InventoryItem struct {
	UserID    string    `json:"userId" bson:"userId"`
	ItemID    string    `json:"itemId" bson:"itemId"`
	Name      string    `json:"name" bson:"name"`
	Category  string    `json:"category" bson:"category"`
	Qty       int       `json:"qty" bson:"qty"`
	UpdatedAt time.Time `json:"updatedAt" bson:"updatedAt"`
}

// GachaBanner stores server-configurable banner definitions in `gacha_banners`.
type GachaBanner struct {
	RewardVersion     int       `json:"rewardVersion" bson:"rewardVersion"`
	TopPool           []string  `json:"topPool" bson:"topPool"`
	HighPool          []string  `json:"highPool" bson:"highPool"`
	DurationDays      int       `json:"durationDays" bson:"durationDays"`
	BannerID          string    `json:"bannerId" bson:"bannerId"`
	Title             string    `json:"title" bson:"title"`
	Type              string    `json:"type" bson:"type"` // "standard" | "limited"
	PityMax           int       `json:"pityMax" bson:"pityMax"`
	CostTicketItem    string    `json:"costTicketItem" bson:"costTicketItem"`
	CostCurrency      string    `json:"costCurrency" bson:"costCurrency"` // "gold" | "gem"
	SingleCost        int       `json:"singleCost" bson:"singleCost"`
	TenCost           int       `json:"tenCost" bson:"tenCost"`
	RateTop           float64   `json:"rateTop" bson:"rateTop"`
	RateHigh          float64   `json:"rateHigh" bson:"rateHigh"`
	UpChance          float64   `json:"upChance" bson:"upChance"`
	SelectableTargets []string  `json:"selectableTargets" bson:"selectableTargets"`
	DefaultTargetID   string    `json:"defaultTargetId" bson:"defaultTargetId"`
	StartAt           time.Time `json:"startAt" bson:"startAt"`
	EndAt             time.Time `json:"endAt" bson:"endAt"`
	Active            bool      `json:"active" bson:"active"`
}

// GachaState stores per-user per-banner pity state in `gacha_states`.
type GachaState struct {
	MaterialStreak   int       `json:"materialStreak" bson:"materialStreak"`
	UserID           string    `json:"userId" bson:"userId"`
	BannerID         string    `json:"bannerId" bson:"bannerId"`
	PityCount        int       `json:"pityCount" bson:"pityCount"`
	GuaranteedUp     bool      `json:"guaranteedUp" bson:"guaranteedUp"`
	TargetAircraftID string    `json:"targetAircraftId" bson:"targetAircraftId"`
	TotalPulls       int       `json:"totalPulls" bson:"totalPulls"`
	UpdatedAt        time.Time `json:"updatedAt" bson:"updatedAt"`
}

// GachaPullItem represents a single rolled reward returned to the client and archived in `gacha_logs`.
type GachaPullItem struct {
	Kind        string `json:"kind" bson:"kind"` // "aircraft" | "material"
	AircraftID  string `json:"aircraftId,omitempty" bson:"aircraftId,omitempty"`
	ItemID      string `json:"itemId,omitempty" bson:"itemId,omitempty"`
	Name        string `json:"name" bson:"name"`
	Rarity      string `json:"rarity" bson:"rarity"` // "SSR" | "S" | "A" | "B" | "MATERIAL"
	IsNew       bool   `json:"isNew" bson:"isNew"`
	ShardsAdded int    `json:"shardsAdded" bson:"shardsAdded"`
	GoldAdded   int    `json:"goldAdded" bson:"goldAdded"`
	QtyAdded    int    `json:"qtyAdded" bson:"qtyAdded"`
}

// GachaLog stores an immutable pull history record in `gacha_logs`.
type GachaLog struct {
	PullGroupID string          `json:"pullGroupId" bson:"pullGroupId"`
	UserID      string          `json:"userId" bson:"userId"`
	BannerID    string          `json:"bannerId" bson:"bannerId"`
	Count       int             `json:"count" bson:"count"`
	CostType    string          `json:"costType" bson:"costType"` // "ticket_std" | "ticket_lim" | "gold" | "gem"
	CostAmount  int             `json:"costAmount" bson:"costAmount"`
	PityBefore  int             `json:"pityBefore" bson:"pityBefore"`
	PityAfter   int             `json:"pityAfter" bson:"pityAfter"`
	Results     []GachaPullItem `json:"results" bson:"results"`
	CreatedAt   time.Time       `json:"createdAt" bson:"createdAt"`
}

// CurrencyLedgerEntry provides an immutable audit trail in `currency_ledger`.
type CurrencyLedgerEntry struct {
	UserID       string    `json:"userId" bson:"userId"`
	Currency     string    `json:"currency" bson:"currency"` // "gold" | "gem" | "ticket_std" | "ticket_lim"
	Delta        int       `json:"delta" bson:"delta"`
	BalanceAfter int       `json:"balanceAfter" bson:"balanceAfter"`
	Reason       string    `json:"reason" bson:"reason"`
	RefID        string    `json:"refId" bson:"refId"`
	CreatedAt    time.Time `json:"createdAt" bson:"createdAt"`
}

//go:embed banners.json
var bannerJSON []byte

func DefaultBanners(now time.Time) []GachaBanner {
	var cfg struct{ Banners []GachaBanner }
	if err := json.Unmarshal(bannerJSON, &cfg); err != nil {
		panic(err)
	}
	for i := range cfg.Banners {
		b := &cfg.Banners[i]
		b.StartAt = now.Add(-24 * time.Hour)
		b.EndAt = now.AddDate(0, 0, b.DurationDays)
	}
	return cfg.Banners
}

func (b GachaBanner) Open(now time.Time) bool {
	return b.Active && !now.Before(b.StartAt) && now.Before(b.EndAt)
}
func (b GachaBanner) Target(id string) string {
	if slices.Contains(b.SelectableTargets, id) {
		return id
	}
	return b.DefaultTargetID
}

func DefaultStarterAircraftIDs() []string {
	return []string{"XichUng", "OngTho", "Kite"}
}

func ItemDisplayMeta(itemID string) (name, category string) {
	switch itemID {
	case "ticket_std":
		return "Vé Phi Cơ Thường", "ticket"
	case "ticket_lim":
		return "Vé Phi Cơ Siêu Hạn", "ticket"
	case "alloy_core":
		return "Mảnh Hợp kim", "material"
	case "plasma_core":
		return "Lõi Plasma", "material"
	case "steel_plate":
		return "Thép Hàng Không", "material"
	case "engine_part":
		return "Linh kiện Động cơ", "material"
	case "fuel_pack":
		return "Nhiên liệu Bay", "consumable"
	default:
		return workshopName(itemID)
	}
}

func DefaultStarterInventory(userID string, now time.Time) []InventoryItem {
	return []InventoryItem{
		{UserID: userID, ItemID: "ticket_std", Name: "Vé Phi Cơ Thường", Category: "ticket", Qty: 12, UpdatedAt: now},
		{UserID: userID, ItemID: "ticket_lim", Name: "Vé Phi Cơ Siêu Hạn", Category: "ticket", Qty: 4, UpdatedAt: now},
	}
}
