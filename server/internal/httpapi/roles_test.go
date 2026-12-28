package httpapi

import (
	"baybay-server/internal/store"
	"encoding/json"
	"os"
	"reflect"
	"strconv"
	"testing"
)

func TestRoleFilters(t *testing.T) {
	h := newTestServer(t)
	r := reqJSON(h, "GET", "/api/aircraft-roles", "", nil)
	var list struct{ AircraftRoles []store.AircraftRole }
	if r.Code != 200 || json.Unmarshal(r.Body.Bytes(), &list) != nil || len(list.AircraftRoles) != 6 {
		t.Fatal("missing roles")
	}
	expected := [][]string{{"XichUng", "Kite"}, {"ThietGiap", "CaMap", "Anvil"}, {"BoNgua", "CuDem", "PhantomX"}, {"OngTho", "Mirage", "Seraph"}, {"UngNhan"}, {"SaoBang", "Inferno"}}
	for index, names := range expected {
		id := index + 1
		if list.AircraftRoles[index].ID != id {
			t.Fatal("role order")
		}
		r = reqJSON(h, "GET", "/api/aircrafts?roleId="+strconv.Itoa(id), "", nil)
		var result struct{ Aircrafts []store.Aircraft }
		if r.Code != 200 || json.Unmarshal(r.Body.Bytes(), &result) != nil || len(result.Aircrafts) != len(names) {
			t.Fatal("wrong count", id)
		}
		actual := map[string]int{}
		for _, item := range result.Aircrafts {
			actual[item.ID] = item.RoleID
		}
		for _, name := range names {
			if actual[name] != id {
				t.Fatal("role mismatch", name, id)
			}
		}
	}
	if reqJSON(h, "GET", "/api/aircrafts?roleId=7", "", nil).Code != 400 {
		t.Fatal("invalid role accepted")
	}
	local, e := os.ReadFile("../../../Assets/_Game/Resources/Data/aircrafts_catalog.json")
	if e != nil {
		t.Fatal(e)
	}
	api, e := os.ReadFile("../store/aircrafts_catalog.json")
	if e != nil {
		t.Fatal(e)
	}
	var a, b any
	if json.Unmarshal(local, &a) != nil || json.Unmarshal(api, &b) != nil || !reflect.DeepEqual(a, b) {
		t.Fatal("Unity and server catalogs differ")
	}
}
