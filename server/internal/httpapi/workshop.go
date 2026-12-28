package httpapi

import (
	"baybay-server/internal/store"
	"net/http"
)

func (a *API) handleWorkshop(w http.ResponseWriter, r *http.Request) {
	u, code, msg := a.authenticate(r)
	if code != 0 {
		writeErr(w, code, msg)
		return
	}
	var o store.WorkshopOrder
	if readJSON(w, r, &o) != nil {
		writeErr(w, 400, "Yêu cầu không hợp lệ.")
		return
	}
	var reply map[string]any
	run := func(tx store.Store) error {
		var plane store.Aircraft
		var err error
		if o.Action != "merge" && o.Action != "start" && o.Action != "finish" {
			plane, err = tx.GetAircraftByID(o.Aircraft)
			if err != nil {
				return err
			}
		} else {
			o.Aircraft = ""
		}
		d, err := tx.ReadDraw(u.ID, "", "")
		if err != nil {
			return err
		}
		quote, err := store.Work(&d, plane, o)
		if err != nil {
			return err
		}
		reply = map[string]any{"quote": quote}
		if o.Preview {
			return nil
		}
		if !quote.CanPay {
			return store.ErrNeed
		}
		if err = tx.SaveWork(d, o.Aircraft); err != nil {
			return err
		}
		d.Profile.WorkshopVersion++
		reply["profile"] = d.Profile
		reply["ownedAircrafts"] = d.Owned
		reply["inventory"] = d.Inventory
		return nil
	}
	var err error
	if o.Preview {
		err = run(a.store)
	} else {
		err = a.store.AtomicPull(run)
	}
	switch err {
	case nil:
		writeJSON(w, 200, reply)
	case store.ErrInvalidWork, store.ErrCap, store.ErrNeed, store.ErrLocked:
		writeErr(w, 400, err.Error())
	case store.ErrNotFound:
		writeErr(w, 400, "Không tìm thấy phi cơ.")
	case store.ErrStale:
		writeErr(w, 409, err.Error())
	default:
		writeErr(w, 503, "Không xác nhận được giao dịch. Vui lòng đồng bộ lại kho.")
	}
}
