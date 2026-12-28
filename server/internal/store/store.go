package store

import (
	"bytes"
	"crypto/rand"
	"encoding/hex"
	"encoding/json"
	"errors"
	"os"
	"path/filepath"
	"strings"
	"sync"
	"time"
)

var (
	ErrEmailExists = errors.New("Email này đã được đăng ký.")
	ErrNameExists  = errors.New("Tên phi công này đã có người dùng.")
	ErrNotFound    = errors.New("Không tìm thấy dữ liệu.")
)

// User holds account authentication credentials in `users`.
type User struct {
	ID               string    `json:"id" bson:"id"`
	DisplayName      string    `json:"displayName" bson:"displayName"`
	DisplayNameLower string    `json:"-" bson:"displayNameLower"`
	Email            string    `json:"email" bson:"email"`
	EmailLower       string    `json:"-" bson:"emailLower"`
	PasswordHash     string    `json:"passwordHash" bson:"passwordHash"`
	Role             string    `json:"role" bson:"role"`
	Status           string    `json:"status" bson:"status"`
	CreatedAt        time.Time `json:"createdAt" bson:"createdAt"`
	LastLoginAt      time.Time `json:"lastLoginAt" bson:"lastLoginAt"`
}

// PublicUser strips sensitive fields before returning to clients.
type PublicUser struct {
	ID          string    `json:"id"`
	DisplayName string    `json:"displayName"`
	Email       string    `json:"email"`
	CreatedAt   time.Time `json:"createdAt"`
}

func (u User) Public() PublicUser {
	return PublicUser{
		ID:          u.ID,
		DisplayName: u.DisplayName,
		Email:       u.Email,
		CreatedAt:   u.CreatedAt,
	}
}

type Store interface {
	SaveWork(DrawSnapshot, string) error
	Backend() string
	CreateUser(u User) error
	FindByLogin(login string) (User, error)
	FindByID(id string) (User, error)
	TouchLogin(id string, at time.Time) error

	// Catalog
	ListAircraftRoles() ([]AircraftRole, error)
	SeedAircrafts(items []Aircraft) error
	ListAircrafts(rankFilter *int) ([]Aircraft, error)
	GetAircraftByID(id string) (Aircraft, error)
	SeedBanners(items []GachaBanner) error
	ListBanners() ([]GachaBanner, error)
	GetBanner(bannerID string) (GachaBanner, error)

	// Player state (server-authoritative)
	EnsurePlayerInitialized(userID string) error
	GetPlayerProfile(userID string) (PlayerProfile, error)
	ListPlayerAircrafts(userID string) ([]PlayerAircraft, error)
	ListPlayerInventory(userID string) ([]InventoryItem, error)
	ListGachaStates(userID string) ([]GachaState, error)
	GetGachaState(userID, bannerID string) (GachaState, error)
	SetGachaTarget(userID, bannerID, aircraftID string) (GachaState, error)
	EquipAircraft(userID, aircraftID, room string) (PlayerProfile, error)

	VerifyEquip(proof, room, id string) (bool, error)
	AtomicPull(func(Store) error) error
	ReadDraw(userID, bannerID, groupID string) (DrawSnapshot, error)
	ConsumeForPull(snapshot DrawSnapshot, ticketItemID string, ticketQty int, currency string, currencyCost int, refID string) (costType string, costAmount int, err error)
	ApplyPullOutcome(userID, bannerID, obtainedFrom string, newState GachaState, newAircrafts map[string]string, shardsDelta map[string]int, itemDelta map[string]int, bonusGold int, logEntry GachaLog) error
	ListGachaLogs(userID, bannerID string, limit int) ([]GachaLog, error)
}

// JSONStore is a thread-safe in-memory + JSON file store used for offline dev and unit tests.
type JSONStore struct {
	mu   sync.RWMutex
	path string
	snapshot
	aircrafts []Aircraft
}
type snapshot struct {
	Users           []User
	Banners         []GachaBanner
	Profiles        map[string]PlayerProfile
	PlayerAircrafts map[string][]PlayerAircraft
	Inventories     map[string][]InventoryItem
	GachaStates     map[string]map[string]GachaState
	GachaLogs       map[string][]GachaLog
	Ledger          []CurrencyLedgerEntry
}

func NewJSONStore(path string) (*JSONStore, error) {
	if err := os.MkdirAll(filepath.Dir(path), 0o755); err != nil {
		return nil, err
	}
	s := &JSONStore{
		path: path,
		snapshot: snapshot{Profiles: map[string]PlayerProfile{},
			PlayerAircrafts: map[string][]PlayerAircraft{},
			Inventories:     map[string][]InventoryItem{},
			GachaStates:     map[string]map[string]GachaState{},
			GachaLogs:       map[string][]GachaLog{}},
	}
	data, err := os.ReadFile(path)
	if err != nil {
		if errors.Is(err, os.ErrNotExist) {
			return s, nil
		}
		return nil, err
	}
	if len(data) > 0 {
		var err error
		if bytes.HasPrefix(bytes.TrimSpace(data), []byte("[")) {
			err = json.Unmarshal(data, &s.Users)
		} else {
			err = json.Unmarshal(data, &s.snapshot)
		}
		if err != nil {
			return nil, err
		}
	}
	return s, nil
}

func (s *JSONStore) Backend() string { return "json" }

func (s *JSONStore) CreateUser(u User) error {
	s.mu.Lock()
	defer s.mu.Unlock()
	emailKey := strings.ToLower(strings.TrimSpace(u.Email))
	nameKey := strings.ToLower(strings.TrimSpace(u.DisplayName))
	for _, existing := range s.Users {
		if strings.ToLower(existing.Email) == emailKey {
			return ErrEmailExists
		}
		if strings.ToLower(existing.DisplayName) == nameKey {
			return ErrNameExists
		}
	}
	u.EmailLower = emailKey
	u.DisplayNameLower = nameKey
	if u.Role == "" {
		u.Role = "player"
	}
	if u.Status == "" {
		u.Status = "active"
	}
	s.Users = append(s.Users, u)
	s.ensureLocked(u.ID)
	if err := s.saveLocked(); err != nil {
		s.Users = s.Users[:len(s.Users)-1]
		delete(s.Profiles, u.ID)
		delete(s.PlayerAircrafts, u.ID)
		delete(s.GachaStates, u.ID)
		delete(s.Inventories, u.ID)
		return err
	}
	return nil
}

func (s *JSONStore) FindByLogin(login string) (User, error) {
	s.mu.RLock()
	defer s.mu.RUnlock()
	key := strings.ToLower(strings.TrimSpace(login))
	for _, u := range s.Users {
		if strings.ToLower(u.Email) == key || strings.ToLower(u.DisplayName) == key {
			return u, nil
		}
	}
	return User{}, ErrNotFound
}

func (s *JSONStore) FindByID(id string) (User, error) {
	s.mu.RLock()
	defer s.mu.RUnlock()
	for _, u := range s.Users {
		if u.ID == id {
			return u, nil
		}
	}
	return User{}, ErrNotFound
}

func (s *JSONStore) TouchLogin(id string, at time.Time) error {
	s.mu.Lock()
	defer s.mu.Unlock()
	for i := range s.Users {
		if s.Users[i].ID == id {
			s.Users[i].LastLoginAt = at
			return s.saveLocked()
		}
	}
	return ErrNotFound
}

func (s *JSONStore) ListAircraftRoles() ([]AircraftRole, error) { return DefaultAircraftRoles(), nil }

func (s *JSONStore) SeedAircrafts(items []Aircraft) error {
	s.mu.Lock()
	defer s.mu.Unlock()
	s.aircrafts = append([]Aircraft(nil), items...)
	return nil
}

func (s *JSONStore) ListAircrafts(rankFilter *int) ([]Aircraft, error) {
	s.mu.RLock()
	defer s.mu.RUnlock()
	out := make([]Aircraft, 0, len(s.aircrafts))
	for _, a := range s.aircrafts {
		if rankFilter != nil && a.Rank != *rankFilter {
			continue
		}
		out = append(out, a)
	}
	return out, nil
}

func (s *JSONStore) GetAircraftByID(id string) (Aircraft, error) {
	s.mu.RLock()
	defer s.mu.RUnlock()
	for _, a := range s.aircrafts {
		if strings.EqualFold(a.ID, id) {
			return a, nil
		}
	}
	return Aircraft{}, ErrNotFound
}

func (s *JSONStore) SeedBanners(items []GachaBanner) error {
	s.mu.Lock()
	defer s.mu.Unlock()
	for _, b := range items {
		found := false
		for i, existing := range s.Banners {
			if b.BannerID == existing.BannerID {
				found = true
				if existing.RewardVersion < b.RewardVersion {
					existing.RewardVersion = b.RewardVersion
					existing.RateTop = b.RateTop
					existing.RateHigh = b.RateHigh
					existing.HighPool = b.HighPool
					existing.SelectableTargets = b.SelectableTargets
					s.Banners[i] = existing
				}
				if len(existing.TopPool) == 0 {
					b.StartAt = existing.StartAt
					b.EndAt = existing.EndAt
					b.Active = existing.Active
					s.Banners[i] = b
				}
				break
			}
		}
		if !found {
			s.Banners = append(s.Banners, b)
		}
	}
	return s.saveLocked()
}

func (s *JSONStore) ListBanners() ([]GachaBanner, error) {
	s.mu.RLock()
	defer s.mu.RUnlock()
	return append([]GachaBanner(nil), s.Banners...), nil
}

func (s *JSONStore) GetBanner(bannerID string) (GachaBanner, error) {
	s.mu.RLock()
	defer s.mu.RUnlock()
	for _, b := range s.Banners {
		if b.BannerID == bannerID {
			return b, nil
		}
	}
	return GachaBanner{}, ErrNotFound
}

func (s *JSONStore) ensureLocked(userID string) {
	now := time.Now().UTC()
	if _, ok := s.Profiles[userID]; !ok {
		s.Profiles[userID] = NewDefaultPlayerProfile(userID, now)
	}
	if _, ok := s.PlayerAircrafts[userID]; !ok {
		var list []PlayerAircraft
		for _, id := range DefaultStarterAircraftIDs() {
			list = append(list, PlayerAircraft{
				UserID: userID, AircraftID: id, Level: 1, Star: 1, Upgrades: PlayerAircraftUpgrades{1, 1, 1}, ObtainedAt: now, ObtainedFrom: "starter",
			})
		}
		s.PlayerAircrafts[userID] = list
	}
	if _, ok := s.Inventories[userID]; !ok {
		s.Inventories[userID] = DefaultStarterInventory(userID, now)
	}
	if _, ok := s.GachaStates[userID]; !ok {
		s.GachaStates[userID] = map[string]GachaState{}
	}
	for _, b := range s.Banners {
		if st, ok := s.GachaStates[userID][b.BannerID]; ok {
			st.TargetAircraftID = b.Target(st.TargetAircraftID)
			s.GachaStates[userID][b.BannerID] = st
		} else {
			s.GachaStates[userID][b.BannerID] = GachaState{
				UserID: userID, BannerID: b.BannerID, TargetAircraftID: b.DefaultTargetID, UpdatedAt: now,
			}
		}
	}
}

func (s *JSONStore) EnsurePlayerInitialized(userID string) error {
	s.mu.Lock()
	defer s.mu.Unlock()
	s.ensureLocked(userID)
	return nil
}

func (s *JSONStore) GetPlayerProfile(userID string) (PlayerProfile, error) {
	s.mu.Lock()
	defer s.mu.Unlock()
	s.ensureLocked(userID)
	return s.Profiles[userID], nil
}

func (s *JSONStore) ListPlayerAircrafts(userID string) ([]PlayerAircraft, error) {
	s.mu.Lock()
	defer s.mu.Unlock()
	s.ensureLocked(userID)
	return append([]PlayerAircraft(nil), s.PlayerAircrafts[userID]...), nil
}

func (s *JSONStore) ListPlayerInventory(userID string) ([]InventoryItem, error) {
	s.mu.Lock()
	defer s.mu.Unlock()
	s.ensureLocked(userID)
	return append([]InventoryItem(nil), s.Inventories[userID]...), nil
}

func (s *JSONStore) ListGachaStates(userID string) ([]GachaState, error) {
	s.mu.Lock()
	defer s.mu.Unlock()
	s.ensureLocked(userID)
	out := make([]GachaState, 0, len(s.GachaStates[userID]))
	for _, st := range s.GachaStates[userID] {
		out = append(out, st)
	}
	return out, nil
}

func (s *JSONStore) GetGachaState(userID, bannerID string) (GachaState, error) {
	s.mu.Lock()
	defer s.mu.Unlock()
	s.ensureLocked(userID)
	st, ok := s.GachaStates[userID][bannerID]
	if !ok {
		return GachaState{}, ErrNotFound
	}
	return st, nil
}

func (s *JSONStore) SetGachaTarget(userID, bannerID, aircraftID string) (GachaState, error) {
	s.mu.Lock()
	defer s.mu.Unlock()
	s.ensureLocked(userID)
	st := s.GachaStates[userID][bannerID]
	old := st
	st.UserID = userID
	st.BannerID = bannerID
	st.TargetAircraftID = aircraftID
	st.UpdatedAt = time.Now().UTC()
	s.GachaStates[userID][bannerID] = st
	if err := s.saveLocked(); err != nil {
		s.GachaStates[userID][bannerID] = old
		return GachaState{}, err
	}
	return st, nil
}

func (s *JSONStore) EquipAircraft(userID, aircraftID, room string) (PlayerProfile, error) {
	s.mu.Lock()
	defer s.mu.Unlock()
	s.ensureLocked(userID)
	owned := false
	for _, pa := range s.PlayerAircrafts[userID] {
		if pa.AircraftID == aircraftID {
			owned = true
			break
		}
	}
	if !owned {
		return PlayerProfile{}, ErrNotFound
	}
	p := s.Profiles[userID]
	old := p
	p.SelectedAircraftID = aircraftID
	p.EquipProof, p.EquipRoom, p.ProofExpires = newEquipProof(), room, time.Now().Add(2*time.Hour).Unix()
	p.UpdatedAt = time.Now().UTC()
	s.Profiles[userID] = p
	if err := s.saveLocked(); err != nil {
		s.Profiles[userID] = old
		return PlayerProfile{}, err
	}
	return p, nil
}

func (s *JSONStore) ConsumeForPull(snapshot DrawSnapshot, ticketItemID string, ticketQty int, currency string, currencyCost int, refID string) (string, int, error) {
	userID := snapshot.Profile.UserID
	s.mu.Lock()
	defer s.mu.Unlock()
	s.ensureLocked(userID)
	now := time.Now().UTC()
	inv := s.Inventories[userID]
	for i := range inv {
		if inv[i].ItemID == ticketItemID && inv[i].Qty >= ticketQty {
			inv[i].Qty -= ticketQty
			inv[i].UpdatedAt = now
			s.Inventories[userID] = inv
			s.Ledger = append(s.Ledger, CurrencyLedgerEntry{UserID: userID, Currency: ticketItemID, Delta: -ticketQty, BalanceAfter: inv[i].Qty, Reason: "gacha_pull", RefID: refID, CreatedAt: now})
			return ticketItemID, ticketQty, nil
		}
	}
	p := s.Profiles[userID]
	if currency == "gold" && p.Gold >= currencyCost {
		p.Gold -= currencyCost
		p.UpdatedAt = now
		s.Profiles[userID] = p
		s.Ledger = append(s.Ledger, CurrencyLedgerEntry{UserID: userID, Currency: "gold", Delta: -currencyCost, BalanceAfter: p.Gold, Reason: "gacha_pull", RefID: refID, CreatedAt: now})
		return "gold", currencyCost, nil
	}
	if currency == "gem" && p.Gem >= currencyCost {
		p.Gem -= currencyCost
		p.UpdatedAt = now
		s.Profiles[userID] = p
		s.Ledger = append(s.Ledger, CurrencyLedgerEntry{UserID: userID, Currency: "gem", Delta: -currencyCost, BalanceAfter: p.Gem, Reason: "gacha_pull", RefID: refID, CreatedAt: now})
		return "gem", currencyCost, nil
	}
	return "", 0, ErrInsufficientFunds
}

func (s *JSONStore) ApplyPullOutcome(userID, bannerID, obtainedFrom string, newState GachaState, newAircrafts map[string]string, shardsDelta map[string]int, itemDelta map[string]int, bonusGold int, logEntry GachaLog) error {
	s.mu.Lock()
	defer s.mu.Unlock()
	s.ensureLocked(userID)
	now := time.Now().UTC()

	newState.UpdatedAt = now
	s.GachaStates[userID][bannerID] = newState

	list := s.PlayerAircrafts[userID]
	for id := range newAircrafts {
		list = append(list, PlayerAircraft{UserID: userID, AircraftID: id, Level: 1, Star: 1, Upgrades: PlayerAircraftUpgrades{1, 1, 1}, ObtainedAt: now, ObtainedFrom: obtainedFrom})
	}
	for id, sh := range shardsDelta {
		for i := range list {
			if list[i].AircraftID == id {
				list[i].Shards += sh
				break
			}
		}
	}
	s.PlayerAircrafts[userID] = list

	inv := s.Inventories[userID]
	for itemID, qty := range itemDelta {
		found := false
		for i := range inv {
			if inv[i].ItemID == itemID {
				inv[i].Qty += qty
				inv[i].UpdatedAt = now
				found = true
				break
			}
		}
		if !found {
			nm, cat := ItemDisplayMeta(itemID)
			inv = append(inv, InventoryItem{UserID: userID, ItemID: itemID, Name: nm, Category: cat, Qty: qty, UpdatedAt: now})
		}
	}
	s.Inventories[userID] = inv

	if bonusGold > 0 {
		p := s.Profiles[userID]
		p.Gold += bonusGold
		p.UpdatedAt = now
		s.Profiles[userID] = p
		s.Ledger = append(s.Ledger, CurrencyLedgerEntry{UserID: userID, Currency: "gold", Delta: bonusGold, BalanceAfter: p.Gold, Reason: "gacha_reward", RefID: logEntry.PullGroupID, CreatedAt: now})
	}
	s.GachaLogs[userID] = append([]GachaLog{logEntry}, s.GachaLogs[userID]...)
	return nil
}

func (s *JSONStore) ListGachaLogs(userID, bannerID string, limit int) ([]GachaLog, error) {
	s.mu.RLock()
	defer s.mu.RUnlock()
	if limit <= 0 {
		limit = 20
	}
	var out []GachaLog
	for _, lg := range s.GachaLogs[userID] {
		if bannerID != "" && lg.BannerID != bannerID {
			continue
		}
		out = append(out, lg)
		if len(out) >= limit {
			break
		}
	}
	if out == nil {
		out = []GachaLog{}
	}
	return out, nil
}

func (s *JSONStore) saveLocked() error {
	raw, err := json.Marshal(s.snapshot)
	if err != nil {
		return err
	}
	f, err := os.CreateTemp(filepath.Dir(s.path), "users-*.tmp")
	if err != nil {
		return err
	}
	defer os.Remove(f.Name())
	if _, err = f.Write(raw); err == nil {
		err = f.Sync()
	}
	closeErr := f.Close()
	if err != nil {
		return err
	}
	if closeErr != nil {
		return closeErr
	}
	return os.Rename(f.Name(), s.path)
}

// LoadOrCreateSecret reads a persisted signing key or generates a new random 32-byte key.
func LoadOrCreateSecret(path string) ([]byte, error) {
	if raw, err := os.ReadFile(path); err == nil {
		if key, err := hex.DecodeString(strings.TrimSpace(string(raw))); err == nil && len(key) >= 32 {
			return key, nil
		}
	}
	if err := os.MkdirAll(filepath.Dir(path), 0o755); err != nil {
		return nil, err
	}
	key := make([]byte, 32)
	if _, err := rand.Read(key); err != nil {
		return nil, err
	}
	if err := os.WriteFile(path, []byte(hex.EncodeToString(key)), 0o600); err != nil {
		return nil, err
	}
	return key, nil
}

// Execute on an isolated copy. Readers see either the previous state or the
// complete durable commit, even if a write fails after charging the ticket.
func (s *JSONStore) AtomicPull(fn func(Store) error) error {
	s.mu.Lock()
	defer s.mu.Unlock()
	raw, err := json.Marshal(s.snapshot)
	if err != nil {
		return err
	}
	draft := &JSONStore{path: s.path, aircrafts: s.aircrafts}
	if err = json.Unmarshal(raw, &draft.snapshot); err != nil {
		return err
	}
	if err = fn(draft); err != nil {
		return err
	}
	if err = draft.saveLocked(); err != nil {
		return err
	}
	s.snapshot = draft.snapshot
	return nil
}

func newEquipProof() string {
	var buf [24]byte
	rand.Read(buf[:])
	return hex.EncodeToString(buf[:])
}
func (s *JSONStore) VerifyEquip(proof, room, id string) (bool, error) {
	s.mu.RLock()
	defer s.mu.RUnlock()
	for _, p := range s.Profiles {
		if p.EquipProof == proof && p.SelectedAircraftID == id && p.EquipRoom == room && p.ProofExpires > time.Now().Unix() {
			return true, nil
		}
	}
	return false, nil
}
