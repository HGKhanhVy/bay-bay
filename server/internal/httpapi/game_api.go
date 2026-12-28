package httpapi

import (
	"errors"
	"log"
	"net/http"
	"regexp"
	"slices"
	"strconv"
	"strings"
	"time"

	"baybay-server/internal/gacha"
	"baybay-server/internal/store"
)

type bannerDTO struct {
	store.GachaBanner
	RemainingSeconds int64 `json:"remainingSeconds"`
}

func toBannerDTOs(items []store.GachaBanner) []bannerDTO {
	now := time.Now().UTC()
	out := make([]bannerDTO, 0, len(items))
	for _, b := range items {
		rem := int64(b.EndAt.Sub(now).Seconds())
		b.Active = b.Open(now)
		if rem < 0 {
			rem = 0
		}
		out = append(out, bannerDTO{GachaBanner: b, RemainingSeconds: rem})
	}
	return out
}

func (a *API) handleBootstrap(w http.ResponseWriter, r *http.Request) {
	u, code, msg := a.authenticate(r)
	if code != 0 {
		writeErr(w, code, msg)
		return
	}
	if err := a.store.EnsurePlayerInitialized(u.ID); err != nil {
		writeErr(w, http.StatusInternalServerError, "Không thể khởi tạo hồ sơ người chơi.")
		return
	}
	profile, err := a.store.GetPlayerProfile(u.ID)
	if err != nil {
		writeErr(w, http.StatusInternalServerError, "Không thể tải hồ sơ.")
		return
	}
	roles, err := a.store.ListAircraftRoles()
	if err != nil {
		writeErr(w, 500, "Không thể tải vai trò phi cơ.")
		return
	}
	aircrafts, err := a.store.ListAircrafts(nil)
	if err != nil {
		writeErr(w, 500, "Không thể tải dữ liệu nhà máy.")
		return
	}
	owned, err := a.store.ListPlayerAircrafts(u.ID)
	if err != nil {
		writeErr(w, 500, "Không thể tải dữ liệu nhà máy.")
		return
	}
	inv, err := a.store.ListPlayerInventory(u.ID)
	if err != nil {
		writeErr(w, 500, "Không thể tải dữ liệu nhà máy.")
		return
	}
	banners, err := a.store.ListBanners()
	if err != nil {
		writeErr(w, 500, "Không thể tải dữ liệu nhà máy.")
		return
	}
	states, err := a.store.ListGachaStates(u.ID)
	if err != nil {
		writeErr(w, 500, "Không thể tải dữ liệu nhà máy.")
		return
	}
	logs, err := a.store.ListGachaLogs(u.ID, "", 12)
	if err != nil {
		writeErr(w, 500, "Không thể tải dữ liệu nhà máy.")
		return
	}

	writeJSON(w, http.StatusOK, map[string]any{
		"configVersion":  store.CatalogVersion(),
		"user":           u.Public(),
		"profile":        profile,
		"aircraftRoles":  roles,
		"aircrafts":      aircrafts,
		"ownedAircrafts": owned,
		"inventory":      inv,
		"banners":        toBannerDTOs(banners),
		"gachaStates":    states,
		"recentLogs":     logs,
	})
}

func (a *API) handleEquipAircraft(w http.ResponseWriter, r *http.Request) {
	u, code, msg := a.authenticate(r)
	if code != 0 {
		writeErr(w, code, msg)
		return
	}
	id := strings.TrimSpace(r.PathValue("id"))
	room := r.URL.Query().Get("room")
	if len(room) > 64 {
		writeErr(w, 400, "Mã phòng không hợp lệ.")
		return
	}
	p, err := a.store.EquipAircraft(u.ID, id, room)
	if err != nil {
		if errors.Is(err, store.ErrNotFound) {
			writeErr(w, http.StatusBadRequest, "Bạn chưa sở hữu chiến cơ này.")
			return
		}
		writeErr(w, http.StatusInternalServerError, "Không thể trang bị chiến cơ.")
		return
	}
	writeJSON(w, http.StatusOK, map[string]any{"ok": true, "profile": p})
}

type targetReq struct {
	BannerID   string `json:"bannerId"`
	AircraftID string `json:"aircraftId"`
}

func (a *API) handleSetGachaTarget(w http.ResponseWriter, r *http.Request) {
	u, code, msg := a.authenticate(r)
	if code != 0 {
		writeErr(w, code, msg)
		return
	}
	var req targetReq
	if err := readJSON(w, r, &req); err != nil {
		writeErr(w, http.StatusBadRequest, "Dữ liệu không hợp lệ.")
		return
	}
	banner, err := a.store.GetBanner(strings.TrimSpace(req.BannerID))
	if err != nil {
		writeErr(w, http.StatusNotFound, "Không tìm thấy bể Gacha.")
		return
	}
	if !banner.Open(time.Now()) || !slices.Contains(banner.SelectableTargets, req.AircraftID) {
		writeErr(w, http.StatusBadRequest, "Chiến cơ này không thuộc bể mục tiêu.")
		return
	}
	st, err := a.store.SetGachaTarget(u.ID, banner.BannerID, req.AircraftID)
	if err != nil {
		writeErr(w, http.StatusInternalServerError, "Không thể cập nhật mục tiêu.")
		return
	}
	writeJSON(w, http.StatusOK, map[string]any{"ok": true, "gachaState": st})
}

var requestKey = regexp.MustCompile("^[a-zA-Z0-9_-]{8,80}$")

type pullReq struct {
	RequestID string `json:"requestId"`
	TargetID  string `json:"targetAircraftId"`
	BannerID  string `json:"bannerId"`
	Count     int    `json:"count"`
}

func (a *API) handleGachaPull(w http.ResponseWriter, r *http.Request) {
	start := time.Now()
	var readTime, chargeTime, writeTime, replyTime time.Duration
	attempts := 0
	replay := false
	u, code, msg := a.authenticate(r)
	authTime := time.Since(start)
	if code != 0 {
		writeErr(w, code, msg)
		return
	}
	var req pullReq
	if err := readJSON(w, r, &req); err != nil {
		writeErr(w, http.StatusBadRequest, "Dữ liệu không hợp lệ.")
		return
	}
	if req.Count != 1 && req.Count != 10 {
		writeErr(w, http.StatusBadRequest, "Số lần quay chỉ nhận 1 hoặc 10.")
		return
	}
	if !requestKey.MatchString(req.RequestID) {
		writeErr(w, 400, "Thiếu mã giao dịch. Cập nhật game để quay.")
		return
	}
	group := "pull_" + req.RequestID
	compact := r.URL.Query().Get("compact") == "1"
	var response map[string]any
	invalid := errors.New("Bể quay hoặc mục tiêu đã thay đổi. Hãy tải lại nhà máy.")
	conflict := errors.New("Mã giao dịch đã được sử dụng.")
	err := a.store.AtomicPull(func(tx store.Store) error {
		attempts++
		t := time.Now()
		d, e := tx.ReadDraw(u.ID, req.BannerID, group)
		if e != nil {
			return e
		}
		entry := d.Receipt
		replay = entry.PullGroupID != ""
		if replay {
			readTime += time.Since(t)
			if entry.BannerID != req.BannerID || entry.Count != req.Count {
				return conflict
			}
		} else {
			b, state := d.Banner, d.State
			if !b.Open(time.Now()) || state.UserID != u.ID || state.BannerID != b.BannerID {
				return invalid
			}
			if req.TargetID != "" && req.TargetID != b.Target(state.TargetAircraftID) {
				return invalid
			}
			have := map[string]bool{}
			for _, p := range d.Owned {
				have[p.AircraftID] = true
			}
			catalog, valid, e := a.draws.rules(tx, b)
			if e != nil {
				return e
			}
			if !valid || !b.Open(time.Now()) {
				return invalid
			}
			readTime += time.Since(t)
			t = time.Now()
			cost := b.SingleCost
			if req.Count == 10 {
				cost = b.TenCost
			}
			kind, amount, e := tx.ConsumeForPull(d, b.CostTicketItem, req.Count, b.CostCurrency, cost, group)
			if e != nil {
				return e
			}
			chargeTime += time.Since(t)
			t = time.Now()
			result := gacha.Roll(b, state, have, catalog, req.Count)
			origin := "gacha_std"
			if b.Type == "limited" {
				origin = "gacha_lim"
			}
			entry = store.GachaLog{PullGroupID: group, UserID: u.ID, BannerID: b.BannerID, Count: req.Count, CostType: kind, CostAmount: amount, PityBefore: result.PityBefore, PityAfter: result.PityAfter, Results: result.Items, CreatedAt: time.Now().UTC()}
			if e = tx.ApplyPullOutcome(u.ID, b.BannerID, origin, result.NewState, result.NewAircraft, result.ShardsDelta, result.ItemDelta, result.TotalGold, entry); e != nil {
				return e
			}
			writeTime += time.Since(t)
			t = time.Now()
			d, e = tx.ReadDraw(u.ID, req.BannerID, "")
			if e != nil {
				return e
			}
		}
		response = map[string]any{"pullGroupId": group, "costType": entry.CostType, "costAmount": entry.CostAmount, "results": entry.Results, "profile": d.Profile, "ownedAircrafts": d.Owned, "inventory": d.Inventory, "gachaState": d.State}
		if compact && !replay {
			response["createdAt"] = entry.CreatedAt
		} else {
			logs, e := tx.ListGachaLogs(u.ID, "", 12)
			if e != nil {
				return e
			}
			response["recentLogs"] = logs
		}
		if !replay {
			replyTime += time.Since(t)
		}
		return nil
	})
	log.Printf("gacha count=%d ok=%t replay=%t attempts=%d auth=%s read=%s charge=%s rollWrite=%s snapshot=%s total=%s", req.Count, err == nil, replay, attempts, authTime, readTime, chargeTime, writeTime, replyTime, time.Since(start))
	if err != nil {
		switch err {
		case invalid, conflict, store.ErrInsufficientFunds:
			writeErr(w, 400, err.Error())
		default:
			writeErr(w, 503, "Chưa xác nhận giao dịch. Hãy thử lại để kiểm tra cùng lượt quay.")
		}
		return
	}
	writeJSON(w, http.StatusOK, response)
}

func (a *API) handleGachaHistory(w http.ResponseWriter, r *http.Request) {
	u, code, msg := a.authenticate(r)
	if code != 0 {
		writeErr(w, code, msg)
		return
	}
	bannerID := strings.TrimSpace(r.URL.Query().Get("bannerId"))
	limit := 20
	if raw := strings.TrimSpace(r.URL.Query().Get("limit")); raw != "" {
		if n, err := strconv.Atoi(raw); err == nil && n > 0 && n <= 50 {
			limit = n
		}
	}
	logs, err := a.store.ListGachaLogs(u.ID, bannerID, limit)
	if err != nil {
		writeErr(w, http.StatusInternalServerError, "Không thể tải lịch sử quay.")
		return
	}
	writeJSON(w, http.StatusOK, map[string]any{"logs": logs})
}

// The host receives a short-lived receipt, never another player's login token.
func (a *API) handleVerifyEquip(w http.ResponseWriter, r *http.Request) {
	var req struct {
		Proof string `json:"proof"`
		Room  string `json:"room"`
	}
	if readJSON(w, r, &req) != nil || len(req.Proof) != 48 || len(req.Room) == 0 || len(req.Room) > 64 {
		writeErr(w, 400, "Thiếu xác nhận trang bị.")
		return
	}
	ok, e := a.store.VerifyEquip(req.Proof, req.Room, r.PathValue("id"))
	if e != nil {
		writeErr(w, 503, "Không thể kiểm tra trang bị.")
		return
	}
	if !ok {
		writeErr(w, 403, "Trang bị chưa được xác nhận.")
		return
	}
	writeJSON(w, 200, map[string]bool{"ok": true})
}
