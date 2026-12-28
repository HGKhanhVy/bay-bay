package httpapi

import (
	"encoding/json"
	"errors"
	"net/http"
	"os"
	"strconv"
	"strings"
	"time"

	"baybay-server/internal/auth"
	"baybay-server/internal/store"
)

const maxBodyBytes = 64 * 1024

type API struct {
	draws  drawCache
	store  store.Store
	tokens *auth.TokenManager
}

func New(st store.Store, tokens *auth.TokenManager) http.Handler {
	a := &API{store: st, tokens: tokens}
	mux := http.NewServeMux()
	mux.HandleFunc("GET /api/health", a.handleHealth)
	mux.HandleFunc("POST /api/auth/register", a.handleRegister)
	mux.HandleFunc("POST /api/auth/login", a.handleLogin)
	mux.HandleFunc("GET /api/auth/me", a.handleMe)
	mux.HandleFunc("POST /api/auth/logout", a.handleLogout)

	// Catalog
	mux.HandleFunc("GET /api/aircraft-roles", a.handleRoles)
	mux.HandleFunc("GET /api/aircrafts", a.handleListAircrafts)
	mux.HandleFunc("GET /api/aircrafts/{id}", a.handleGetAircraft)

	// Server-authoritative player state & Gacha
	mux.HandleFunc("GET /api/bootstrap", a.handleBootstrap)
	mux.HandleFunc("POST /api/aircrafts/{id}/equip", a.handleEquipAircraft)
	mux.HandleFunc("POST /api/aircrafts/{id}/verify", a.handleVerifyEquip)
	mux.HandleFunc("POST /api/gacha/target", a.handleSetGachaTarget)
	mux.HandleFunc("POST /api/workshop", a.handleWorkshop)
	mux.HandleFunc("POST /api/gacha/pull", a.handleGachaPull)
	mux.HandleFunc("GET /api/gacha/history", a.handleGachaHistory)
	return cors(mux)
}

func cors(next http.Handler) http.Handler {
	allowedOrigin := os.Getenv("BAYBAY_ORIGIN")
	if allowedOrigin == "" {
		allowedOrigin = "*"
	}
	return http.HandlerFunc(func(w http.ResponseWriter, r *http.Request) {
		w.Header().Set("Access-Control-Allow-Origin", allowedOrigin)
		w.Header().Set("Access-Control-Allow-Methods", "GET, POST, PUT, OPTIONS")
		w.Header().Set("Access-Control-Allow-Headers", "Content-Type, Authorization")
		if r.Method == http.MethodOptions {
			w.WriteHeader(http.StatusNoContent)
			return
		}
		next.ServeHTTP(w, r)
	})
}

type registerReq struct {
	DisplayName string `json:"displayName"`
	Email       string `json:"email"`
	Password    string `json:"password"`
}

type loginReq struct {
	Email    string `json:"email"`
	Login    string `json:"login"`
	Password string `json:"password"`
}

type authResp struct {
	Token     string              `json:"token"`
	ExpiresAt int64               `json:"expiresAt"`
	User      store.PublicUser    `json:"user"`
	Profile   store.PlayerProfile `json:"profile"`
}

func (a *API) handleHealth(w http.ResponseWriter, r *http.Request) {
	writeJSON(w, http.StatusOK, map[string]any{
		"ok":            true,
		"service":       "bay-bay-server",
		"revision":      os.Getenv("BAYBAY_REVISION"),
		"version":       "3.0",
		"configVersion": store.CatalogVersion(),
		"db":            a.store.Backend(),
	})
}

func (a *API) handleRegister(w http.ResponseWriter, r *http.Request) {
	var req registerReq
	if err := readJSON(w, r, &req); err != nil {
		writeErr(w, http.StatusBadRequest, "Dữ liệu gửi lên không hợp lệ.")
		return
	}
	name, err := auth.CleanDisplayName(req.DisplayName)
	if err != nil {
		writeErr(w, http.StatusBadRequest, err.Error())
		return
	}
	email, err := auth.NormalizeEmail(req.Email)
	if err != nil {
		writeErr(w, http.StatusBadRequest, err.Error())
		return
	}
	if err := auth.ValidatePassword(req.Password); err != nil {
		writeErr(w, http.StatusBadRequest, err.Error())
		return
	}
	hash, err := auth.HashPassword(req.Password)
	if err != nil {
		writeErr(w, http.StatusInternalServerError, "Không thể tạo tài khoản lúc này.")
		return
	}
	id, err := auth.NewID()
	if err != nil {
		writeErr(w, http.StatusInternalServerError, "Không thể tạo tài khoản lúc này.")
		return
	}
	now := time.Now().UTC()
	u := store.User{
		ID:           id,
		DisplayName:  name,
		Email:        email,
		PasswordHash: hash,
		Role:         "player",
		Status:       "active",
		CreatedAt:    now,
		LastLoginAt:  now,
	}
	if err := a.store.CreateUser(u); err != nil {
		if errors.Is(err, store.ErrEmailExists) || errors.Is(err, store.ErrNameExists) {
			writeErr(w, http.StatusConflict, err.Error())
			return
		}
		writeErr(w, http.StatusInternalServerError, "Lỗi lưu tài khoản.")
		return
	}
	if e := a.store.EnsurePlayerInitialized(u.ID); e != nil {
		writeErr(w, 503, "Không thể khởi tạo kho.")
		return
	}
	profile, e := a.store.GetPlayerProfile(u.ID)
	if e != nil {
		writeErr(w, 503, "Không thể tải hồ sơ.")
		return
	}
	tok, exp, err := a.tokens.Issue(u.ID, u.DisplayName)
	if err != nil {
		writeErr(w, http.StatusInternalServerError, "Không thể tạo phiên đăng nhập.")
		return
	}
	writeJSON(w, http.StatusCreated, authResp{Token: tok, ExpiresAt: exp, User: u.Public(), Profile: profile})
}

func (a *API) handleLogin(w http.ResponseWriter, r *http.Request) {
	var req loginReq
	if err := readJSON(w, r, &req); err != nil {
		writeErr(w, http.StatusBadRequest, "Dữ liệu gửi lên không hợp lệ.")
		return
	}
	login := strings.TrimSpace(req.Email)
	if login == "" {
		login = strings.TrimSpace(req.Login)
	}
	if login == "" || req.Password == "" {
		writeErr(w, http.StatusBadRequest, "Vui lòng nhập tài khoản và mật khẩu.")
		return
	}
	u, err := a.store.FindByLogin(login)
	if err != nil || !auth.VerifyPassword(req.Password, u.PasswordHash) {
		writeErr(w, http.StatusUnauthorized, "Sai email/tên đăng nhập hoặc mật khẩu.")
		return
	}
	_ = a.store.TouchLogin(u.ID, time.Now().UTC())
	if e := a.store.EnsurePlayerInitialized(u.ID); e != nil {
		writeErr(w, 503, "Không thể khởi tạo kho.")
		return
	}
	profile, e := a.store.GetPlayerProfile(u.ID)
	if e != nil {
		writeErr(w, 503, "Không thể tải hồ sơ.")
		return
	}
	tok, exp, err := a.tokens.Issue(u.ID, u.DisplayName)
	if err != nil {
		writeErr(w, http.StatusInternalServerError, "Không thể tạo phiên đăng nhập.")
		return
	}
	writeJSON(w, http.StatusOK, authResp{Token: tok, ExpiresAt: exp, User: u.Public(), Profile: profile})
}

func (a *API) authenticate(r *http.Request) (store.User, int, string) {
	raw := strings.TrimSpace(r.Header.Get("Authorization"))
	tok, ok := strings.CutPrefix(raw, "Bearer ")
	if !ok || strings.TrimSpace(tok) == "" {
		return store.User{}, http.StatusUnauthorized, "Chưa đăng nhập."
	}
	claims, err := a.tokens.Verify(tok)
	if err != nil {
		return store.User{}, http.StatusUnauthorized, err.Error()
	}
	u, err := a.store.FindByID(claims.UserID)
	if err != nil {
		return store.User{}, http.StatusUnauthorized, "Tài khoản không còn tồn tại."
	}
	return u, 0, ""
}

func (a *API) handleMe(w http.ResponseWriter, r *http.Request) {
	u, code, msg := a.authenticate(r)
	if code != 0 {
		writeErr(w, code, msg)
		return
	}
	if e := a.store.EnsurePlayerInitialized(u.ID); e != nil {
		writeErr(w, 503, "Không thể khởi tạo kho.")
		return
	}
	profile, e := a.store.GetPlayerProfile(u.ID)
	if e != nil {
		writeErr(w, 503, "Không thể tải hồ sơ.")
		return
	}
	writeJSON(w, http.StatusOK, map[string]any{"user": u.Public(), "profile": profile})
}

func (a *API) handleLogout(w http.ResponseWriter, r *http.Request) {
	writeJSON(w, http.StatusOK, map[string]any{"ok": true})
}

func (a *API) handleRoles(w http.ResponseWriter, r *http.Request) {
	roles, err := a.store.ListAircraftRoles()
	if err != nil {
		writeErr(w, 500, "Không thể tải vai trò phi cơ.")
		return
	}
	writeJSON(w, 200, map[string]any{"aircraftRoles": roles, "configVersion": store.CatalogVersion()})
}

func (a *API) handleListAircrafts(w http.ResponseWriter, r *http.Request) {
	var rankPtr *int
	if raw := strings.TrimSpace(r.URL.Query().Get("rank")); raw != "" {
		v, err := strconv.Atoi(raw)
		if err != nil || (v != 0 && v != 1) {
			writeErr(w, http.StatusBadRequest, "Tham số rank chỉ nhận 0 hoặc 1.")
			return
		}
		rankPtr = &v
	}
	roles, err := a.store.ListAircraftRoles()
	if err != nil {
		writeErr(w, 500, "Không thể tải vai trò phi cơ.")
		return
	}
	items, err := a.store.ListAircrafts(rankPtr)
	if err != nil {
		writeErr(w, http.StatusInternalServerError, "Không thể tải danh sách chiến cơ.")
		return
	}
	if raw := strings.TrimSpace(r.URL.Query().Get("roleId")); raw != "" {
		id, e := strconv.Atoi(raw)
		valid := false
		for _, role := range roles {
			if role.ID == id {
				valid = true
				break
			}
		}
		if e != nil || !valid {
			writeErr(w, 400, "Vai trò không hợp lệ.")
			return
		}
		matches := make([]store.Aircraft, 0, len(items))
		for _, item := range items {
			if item.RoleID == id {
				matches = append(matches, item)
			}
		}
		items = matches
	}
	writeJSON(w, http.StatusOK, map[string]any{
		"aircraftRoles": roles,
		"configVersion": store.CatalogVersion(),
		"count":         len(items),
		"aircrafts":     items,
	})
}

func (a *API) handleGetAircraft(w http.ResponseWriter, r *http.Request) {
	id := strings.TrimSpace(r.PathValue("id"))
	item, err := a.store.GetAircraftByID(id)
	if err != nil {
		if errors.Is(err, store.ErrNotFound) {
			writeErr(w, http.StatusNotFound, "Không tìm thấy chiến cơ.")
			return
		}
		writeErr(w, http.StatusInternalServerError, "Không thể tải thông tin chiến cơ.")
		return
	}
	writeJSON(w, http.StatusOK, map[string]any{"aircraft": item})
}

func readJSON(w http.ResponseWriter, r *http.Request, dst any) error {
	r.Body = http.MaxBytesReader(w, r.Body, maxBodyBytes)
	dec := json.NewDecoder(r.Body)
	dec.DisallowUnknownFields()
	return dec.Decode(dst)
}

func writeErr(w http.ResponseWriter, code int, msg string) {
	writeJSON(w, code, map[string]string{"error": msg})
}

func writeJSON(w http.ResponseWriter, code int, v any) {
	w.Header().Set("Content-Type", "application/json; charset=utf-8")
	w.WriteHeader(code)
	_ = json.NewEncoder(w).Encode(v)
}
