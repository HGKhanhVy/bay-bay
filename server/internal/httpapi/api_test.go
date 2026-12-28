package httpapi

import (
	"bytes"
	"encoding/json"
	"net/http"
	"net/http/httptest"
	"path/filepath"
	"testing"
	"time"

	"baybay-server/internal/auth"
	"baybay-server/internal/store"
)

func newTestServer(t *testing.T) http.Handler {
	t.Helper()
	st, err := store.NewJSONStore(filepath.Join(t.TempDir(), "users.json"))
	if err != nil {
		t.Fatal(err)
	}
	if err := st.SeedAircrafts(store.DefaultAircrafts()); err != nil {
		t.Fatal(err)
	}
	if err := st.SeedBanners(store.DefaultBanners(time.Now().UTC())); err != nil {
		t.Fatal(err)
	}
	toks := auth.NewTokenManager([]byte("0123456789abcdef0123456789abcdef"), time.Hour)
	return New(st, toks)
}

func reqJSON(h http.Handler, method, path, token string, body any) *httptest.ResponseRecorder {
	var r *bytes.Reader
	if body != nil {
		b, _ := json.Marshal(body)
		r = bytes.NewReader(b)
	} else {
		r = bytes.NewReader(nil)
	}
	req := httptest.NewRequest(method, path, r)
	req.Header.Set("Content-Type", "application/json")
	if token != "" {
		req.Header.Set("Authorization", "Bearer "+token)
	}
	rec := httptest.NewRecorder()
	h.ServeHTTP(rec, req)
	return rec
}

func TestServerAuthoritativeFlow(t *testing.T) {
	h := newTestServer(t)

	// Health
	rec := reqJSON(h, http.MethodGet, "/api/health", "", nil)
	if rec.Code != http.StatusOK {
		t.Fatalf("health expected 200, got %d", rec.Code)
	}

	// Register
	rec = reqJSON(h, http.MethodPost, "/api/auth/register", "", map[string]string{
		"displayName": "PhiCongVN",
		"email":       "Pilot@BayBay.VN",
		"password":    "secret123",
	})
	if rec.Code != http.StatusCreated {
		t.Fatalf("register expected 201, got %d body=%s", rec.Code, rec.Body.String())
	}
	var reg authResp
	if err := json.Unmarshal(rec.Body.Bytes(), &reg); err != nil {
		t.Fatal(err)
	}
	if reg.Token == "" || reg.Profile.Gold <= 0 {
		t.Fatalf("unexpected register resp: %+v", reg)
	}

	// Duplicates & validation
	if r := reqJSON(h, http.MethodPost, "/api/auth/register", "", map[string]string{"displayName": "Other", "email": "pilot@baybay.vn", "password": "secret123"}); r.Code != http.StatusConflict {
		t.Fatalf("dup email expected 409, got %d", r.Code)
	}
	if r := reqJSON(h, http.MethodPost, "/api/auth/register", "", map[string]string{"displayName": "phicongvn", "email": "other@baybay.vn", "password": "secret123"}); r.Code != http.StatusConflict {
		t.Fatalf("dup name expected 409, got %d", r.Code)
	}
	if r := reqJSON(h, http.MethodPost, "/api/auth/login", "", map[string]string{"email": "PhiCongVN", "password": "secret123"}); r.Code != http.StatusOK {
		t.Fatalf("login by name expected 200, got %d", r.Code)
	}
	if r := reqJSON(h, http.MethodPost, "/api/auth/login", "", map[string]string{"email": "pilot@baybay.vn", "password": "wrong"}); r.Code != http.StatusUnauthorized {
		t.Fatalf("wrong pw expected 401, got %d", r.Code)
	}

	// Bootstrap
	rec = reqJSON(h, http.MethodGet, "/api/bootstrap", reg.Token, nil)
	if rec.Code != http.StatusOK {
		t.Fatalf("bootstrap expected 200, got %d body=%s", rec.Code, rec.Body.String())
	}
	var boot struct {
		AircraftRoles  []store.AircraftRole   `json:"aircraftRoles"`
		Aircrafts      []store.Aircraft       `json:"aircrafts"`
		OwnedAircrafts []store.PlayerAircraft `json:"ownedAircrafts"`
		Inventory      []store.InventoryItem  `json:"inventory"`
		Banners        []bannerDTO            `json:"banners"`
		GachaStates    []store.GachaState     `json:"gachaStates"`
	}
	if err := json.Unmarshal(rec.Body.Bytes(), &boot); err != nil {
		t.Fatal(err)
	}
	if len(boot.AircraftRoles) != 6 || len(boot.Aircrafts) != 14 || len(boot.OwnedAircrafts) != 3 || len(boot.Banners) != 2 || len(boot.Inventory) != 2 {
		t.Fatalf("unexpected bootstrap counts: ac=%d owned=%d banners=%d inv=%d", len(boot.Aircrafts), len(boot.OwnedAircrafts), len(boot.Banners), len(boot.Inventory))
	}

	// Set target aircraft
	if r := reqJSON(h, http.MethodPost, "/api/gacha/target", reg.Token, map[string]string{"bannerId": "lim_s1", "aircraftId": "PhantomX"}); r.Code != http.StatusOK {
		t.Fatalf("set target expected 200, got %d body=%s", r.Code, r.Body.String())
	}
	// Reject invalid target outside banner
	if r := reqJSON(h, http.MethodPost, "/api/gacha/target", reg.Token, map[string]string{"bannerId": "lim_s1", "aircraftId": "UngNhan"}); r.Code != http.StatusBadRequest {
		t.Fatalf("invalid target expected 400, got %d", r.Code)
	}

	// Pull 10 on standard (uses 10 of 12 starter ticket_std)
	rec = reqJSON(h, http.MethodPost, "/api/gacha/pull", reg.Token, map[string]any{"bannerId": "std_s1", "count": 10, "requestId": "test_draw_10"})
	if rec.Code != http.StatusOK {
		t.Fatalf("pull 10 expected 200, got %d body=%s", rec.Code, rec.Body.String())
	}
	var pullResp struct {
		CostType   string                `json:"costType"`
		CostAmount int                   `json:"costAmount"`
		Results    []store.GachaPullItem `json:"results"`
		GachaState store.GachaState      `json:"gachaState"`
	}
	if err := json.Unmarshal(rec.Body.Bytes(), &pullResp); err != nil {
		t.Fatal(err)
	}
	if pullResp.CostType != "ticket_std" || pullResp.CostAmount != 10 || len(pullResp.Results) != 10 || pullResp.GachaState.TotalPulls != 10 {
		t.Fatalf("unexpected pull result: %+v", pullResp)
	}

	// History
	if r := reqJSON(h, http.MethodGet, "/api/gacha/history?bannerId=std_s1", reg.Token, nil); r.Code != http.StatusOK {
		t.Fatalf("history expected 200, got %d", r.Code)
	}

	// Equip owned vs unowned
	if r := reqJSON(h, http.MethodPost, "/api/aircrafts/OngTho/equip", reg.Token, nil); r.Code != http.StatusOK {
		t.Fatalf("equip owned expected 200, got %d", r.Code)
	}
	if r := reqJSON(h, http.MethodPost, "/api/aircrafts/Inferno/equip", reg.Token, nil); r.Code != http.StatusBadRequest {
		t.Fatalf("equip unowned expected 400, got %d", r.Code)
	}

	// Ensure insecure PUT /api/profile is gone (404/405)
	if r := reqJSON(h, http.MethodPut, "/api/profile", reg.Token, map[string]any{"gold": 999999}); r.Code != http.StatusNotFound && r.Code != http.StatusMethodNotAllowed {
		t.Fatalf("PUT /api/profile should be removed, got %d", r.Code)
	}

	// Rank filter check
	if r := reqJSON(h, http.MethodGet, "/api/aircrafts?rank=0", "", nil); r.Code != http.StatusOK {
		t.Fatalf("rank=0 expected 200, got %d", r.Code)
	}
	if r := reqJSON(h, http.MethodGet, "/api/aircrafts?rank=1", "", nil); r.Code != http.StatusOK {
		t.Fatalf("rank=1 expected 200, got %d", r.Code)
	}
}
