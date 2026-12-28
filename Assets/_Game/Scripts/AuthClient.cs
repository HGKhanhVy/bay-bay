using System;
using System.Collections;
using System.Text;
using UnityEngine;
using UnityEngine.Networking;

namespace BayBay
{
    [Serializable]
    public class AuthUser
    {
        public string id;
        public string displayName;
        public string email;
        public string createdAt;
    }

    [Serializable]
    public class SupplyProgress
    {
        public string match,day;
        public int completed,days;
        public long started;
    }

    [Serializable]
    public class PlayerProfileDTO
    {
        public string userId;
        public int workshopVersion;
        public SupplyProgress supply;
        public int level;
        public int exp;
        public int rp;
        public int gold;
        public int gem;
        public int energy;
        public string selectedAircraftId, equipProof;
        public int checkinDay;
    }

    [Serializable]
    public class UpgradeLevelsDTO
    {
        public int engine, armor, weapon;
    }

    [Serializable]
    public class PlayerAircraftDTO
    {
        public UpgradeLevelsDTO upgrades;
        public string aircraftId;
        public int level;
        public int star;
        public int shards;
        public string obtainedFrom;
    }

    [Serializable]
    public class InventoryItemDTO
    {
        public string itemId;
        public string name;
        public string category;
        public int qty;
    }

    [Serializable]
    public class GachaBannerDTO
    {
        public string bannerId;
        public string title;
        public string type;
        public int pityMax;
        public string costTicketItem;
        public string costCurrency;
        public int singleCost;
        public int tenCost;
        public string defaultTargetId;
        public string[] selectableTargets;
        public long remainingSeconds;
        public float rateTop, rateHigh, upChance;
        public int durationDays, rewardVersion;
        public string[] topPool, highPool;
        public bool active;
    }

    [Serializable]
    public class GachaStateDTO
    {
        public string bannerId;
        public int pityCount;
        public bool guaranteedUp;
        public string targetAircraftId;
        public int totalPulls;
    }

    [Serializable]
    public class GachaPullItemDTO
    {
        public string kind;
        public string aircraftId;
        public string itemId;
        public string name;
        public string rarity;
        public bool isNew;
        public int shardsAdded;
        public int goldAdded;
        public int qtyAdded;
    }

    [Serializable]
    public class GachaLogDTO
    {
        public string pullGroupId;
        public string bannerId;
        public int count;
        public string costType;
        public int costAmount;
        public GachaPullItemDTO[] results;
        public string createdAt;
    }

    [Serializable]
    public class BootstrapResponse
    {
        public int configVersion;
        public AuthUser user;
        public PlayerProfileDTO profile;
        public AircraftCatalogItemDTO[] aircrafts;
        public AircraftRoleDTO[] aircraftRoles;
        public PlayerAircraftDTO[] ownedAircrafts;
        public InventoryItemDTO[] inventory;
        public GachaBannerDTO[] banners;
        public GachaStateDTO[] gachaStates;
        public GachaLogDTO[] recentLogs;
        public string error;
    }

    [Serializable]
    public class GachaPullResponse
    {
        public string createdAt;
        public string pullGroupId;
        public string costType;
        public int costAmount;
        public GachaPullItemDTO[] results;
        public PlayerProfileDTO profile;
        public PlayerAircraftDTO[] ownedAircrafts;
        public InventoryItemDTO[] inventory;
        public GachaStateDTO gachaState;
        public GachaLogDTO[] recentLogs;
        public string error;
    }

    [Serializable]
    class GachaTargetResponse
    {
        public bool ok;
        public GachaStateDTO gachaState;
        public string error;
    }

    [Serializable]
    class AuthResponse
    {
        public string token;
        public long expiresAt;
        public AuthUser user;
        public PlayerProfileDTO profile;
        public string error;
    }

    [Serializable]
    class MeResponse
    {
        public AuthUser user;
        public PlayerProfileDTO profile;
        public string error;
    }

    [Serializable]
    class RegisterPayload { public string displayName; public string email; public string password; }
    [Serializable]
    class LoginPayload { public string email; public string password; }
    [Serializable]
    class EquipmentCheck { public string proof, room; }
    [Serializable]
    class GachaTargetPayload { public string bannerId; public string aircraftId; }
    [Serializable]
    class GachaPullPayload { public string bannerId, requestId, targetAircraftId; public int count; }

    /// Kết nối Go Server + MongoDB (server-authoritative). Lưu token khi bật "Ghi nhớ đăng nhập".
    public static class AuthClient
    {
        const string UrlKey = "auth_server_url";
        const string RememberKey = "auth_remember";
        static string endpoint;
        static string TokenKey => ServerUrl=="http://127.0.0.1:8080" ? "auth_token" : "auth_token_"+ServerUrl;
        public static string ServerUrl => endpoint ??= ResolveEndpoint();

        static string ResolveEndpoint()
        {
            string url = Resources.Load<TextAsset>("Data/api_endpoint")?.text?.Trim();
#if UNITY_WEBGL && !UNITY_EDITOR
            if (string.IsNullOrEmpty(url))
            {
                var page = new Uri(Application.absoluteURL);
                url = page.Host == "hgkhanhvy.github.io"
                    ? "https://baybay-34-57-251-132.sslip.io"
                    : page.GetLeftPart(UriPartial.Authority);
            }
#else
            string configured=Environment.GetEnvironmentVariable("BAYBAY_API_URL");
            if(!string.IsNullOrWhiteSpace(configured)) url=configured;
            if(string.IsNullOrEmpty(url)) url=PlayerPrefs.GetString(UrlKey,"http://127.0.0.1:8080");
#endif
            if(!Uri.TryCreate(url.Trim(), UriKind.Absolute,out var uri) ||
                !(uri.Scheme=="https" || uri.Scheme=="http" && uri.IsLoopback) ||
                uri.UserInfo!="" || uri.Query!="" || uri.Fragment!="") return "";
            return uri.AbsoluteUri.TrimEnd('/');
        }

        public static bool Owns(string id) => !LoggedIn ||
            Array.Exists(OwnedAircrafts, p=>p!=null && p.aircraftId==id);
        public static double BootstrapTime {get;private set;}

        public static IEnumerator VerifyEquip(string id,string proof,string room,Action<bool> done)
        {
            string body=JsonUtility.ToJson(new EquipmentCheck{proof=proof,room=room});
            yield return Send("POST","/api/aircrafts/"+Uri.EscapeDataString(id)+"/verify",body,null,
                (ok,text,err)=>done(ok && Parse<EquipmentResult>(text)?.ok==true));
        }
        [Serializable] class EquipmentResult { public bool ok; }

        public static IEnumerator Equip(string id,Action<bool,string> done)
        {
            if (!LoggedIn || !Owns(id)) { done(false,"Phi cơ chưa mở khóa."); yield break; }
            string session=Token;
            yield return Send("POST","/api/aircrafts/"+Uri.EscapeDataString(id) + "/equip?room="+Uri.EscapeDataString(NetGame.I.Code),"{}",session,(ok,text,err)=>{
                if(session!=Token) return;
                var p=ok ? Parse<MeResponse>(text)?.profile : null;
                if(p==null || p.selectedAircraftId!=id){done(false,err);return;}
                CurrentProfile=p;done(true,"");
            });
        }

        public static bool Remember
        {
            get => PlayerPrefs.GetInt(RememberKey, 1) != 0;
            set => PlayerPrefs.SetInt(RememberKey, value ? 1 : 0);
        }

        public static string Token { get; private set; } = "";
        public static AuthUser CurrentUser { get; private set; }
        public static PlayerProfileDTO CurrentProfile { get; private set; }
        public static int CatalogVersion { get; private set; }
        public static AircraftRoleDTO[] CatalogRoles {get;private set;}=Array.Empty<AircraftRoleDTO>();
        public static AircraftCatalogItemDTO[] CatalogAircrafts { get; private set; } = Array.Empty<AircraftCatalogItemDTO>();
        public static PlayerAircraftDTO[] OwnedAircrafts { get; private set; } = Array.Empty<PlayerAircraftDTO>();
        public static InventoryItemDTO[] Inventory { get; private set; } = Array.Empty<InventoryItemDTO>();
        public static GachaBannerDTO[] Banners { get; private set; } = Array.Empty<GachaBannerDTO>();
        public static GachaStateDTO[] GachaStates { get; private set; } = Array.Empty<GachaStateDTO>();
        public static GachaLogDTO[] RecentLogs { get; private set; } = Array.Empty<GachaLogDTO>();

        internal static GachaPullPayload PendingDraw => !HasPending ? null :
            Parse<GachaPullPayload>(PlayerPrefs.GetString("BB_pending_"+ServerUrl+"_"+CurrentUser.id,""));
        public static bool HasPending => LoggedIn && PlayerPrefs.HasKey("BB_pending_"+ServerUrl+"_"+CurrentUser.id);
        public static bool LoggedIn => CurrentUser != null && !string.IsNullOrEmpty(Token);
        public static bool PracticeMode { get; set; }
        public static string SavedToken => PlayerPrefs.GetString(TokenKey, "");

        public static int GetItemQty(string itemId)
        {
            if (Inventory == null) return 0;
            foreach (var it in Inventory) if (it != null && it.itemId == itemId) return it.qty;
            return 0;
        }

        public static GachaBannerDTO GetBanner(string bannerId)
        {
            if (Banners == null) return null;
            foreach (var b in Banners) if (b != null && b.bannerId == bannerId) return b;
            return null;
        }

        public static GachaStateDTO GetGachaState(string bannerId)
        {
            if (GachaStates == null) return null;
            foreach (var s in GachaStates) if (s != null && s.bannerId == bannerId) return s;
            return null;
        }

        public static void UpsertGachaState(GachaStateDTO st)
        {
            if (st == null) return;
            var list = GachaStates ?? Array.Empty<GachaStateDTO>();
            for (int i = 0; i < list.Length; i++)
            {
                if (list[i] != null && list[i].bannerId == st.bannerId) { list[i] = st; return; }
            }
            Array.Resize(ref list, list.Length + 1);
            list[list.Length - 1] = st;
            GachaStates = list;
        }

        public static void LoadSavedToken()
        {
            if (string.IsNullOrEmpty(Token) && Remember)
                Token = SavedToken;
        }

        static void SaveSession(AuthResponse resp)
        {
            Token = resp.token;
            CurrentUser = resp.user;
            if (resp.profile != null) CurrentProfile = resp.profile;
            PracticeMode = false;
            if (Remember) PlayerPrefs.SetString(TokenKey, resp.token);
            else PlayerPrefs.DeleteKey(TokenKey);
            PlayerPrefs.Save();
            if (resp.user != null && !string.IsNullOrEmpty(resp.user.displayName))
                NetGame.PlayerName = resp.user.displayName;
        }

        public static void ClearSession()
        {
            Token = "";
            CurrentUser = null;
            CurrentProfile = null;
            CatalogRoles=Array.Empty<AircraftRoleDTO>();
            CatalogAircrafts=Array.Empty<AircraftCatalogItemDTO>(); CatalogVersion=0;
            OwnedAircrafts = Array.Empty<PlayerAircraftDTO>();
            Inventory = Array.Empty<InventoryItemDTO>();
            Banners = Array.Empty<GachaBannerDTO>();
            GachaStates = Array.Empty<GachaStateDTO>();
            RecentLogs = Array.Empty<GachaLogDTO>();
            PlayerPrefs.DeleteKey(TokenKey);
            PlayerPrefs.Save();
        }

        public static IEnumerator Register(string displayName, string email, string password, Action<bool, string> done)
        {
            var body = JsonUtility.ToJson(new RegisterPayload { displayName = displayName, email = email, password = password });
            yield return Send("POST", "/api/auth/register", body, null, (ok, text, err) =>
            {
                if (!ok) { done?.Invoke(false, err); return; }
                var resp = Parse<AuthResponse>(text);
                if (resp == null || string.IsNullOrEmpty(resp.token))
                {
                    done?.Invoke(false, resp?.error ?? "Phản hồi không hợp lệ từ server.");
                    return;
                }
                SaveSession(resp);
                done?.Invoke(true, "Đăng ký thành công!");
            });
        }

        public static IEnumerator Login(string emailOrName, string password, Action<bool, string> done)
        {
            var body = JsonUtility.ToJson(new LoginPayload { email = emailOrName, password = password });
            yield return Send("POST", "/api/auth/login", body, null, (ok, text, err) =>
            {
                if (!ok) { done?.Invoke(false, err); return; }
                var resp = Parse<AuthResponse>(text);
                if (resp == null || string.IsNullOrEmpty(resp.token))
                {
                    done?.Invoke(false, resp?.error ?? "Phản hồi không hợp lệ từ server.");
                    return;
                }
                SaveSession(resp);
                done?.Invoke(true, "Đăng nhập thành công!");
            });
        }

        public static IEnumerator CheckSession(Action<bool> done)
        {
            LoadSavedToken();
            if (string.IsNullOrEmpty(Token)) { done?.Invoke(false); yield break; }
            yield return Send("GET", "/api/auth/me", null, Token, (ok, text, _) =>
            {
                if (!ok) { ClearSession(); done?.Invoke(false); return; }
                var resp = Parse<MeResponse>(text);
                if (resp?.user == null) { ClearSession(); done?.Invoke(false); return; }
                CurrentUser = resp.user;
                if (resp.profile != null) CurrentProfile = resp.profile;
                PracticeMode = false;
                if (!string.IsNullOrEmpty(resp.user.displayName)) NetGame.PlayerName = resp.user.displayName;
                done?.Invoke(true);
            });
        }

        [Serializable] public class WorkOrder
        {
            public string action, aircraft, part, match;
            public int version, tier, count;
            public UpgradeLevelsDTO target;
            public bool preview;
        }
        [Serializable] public class Cost { public string name; public int need, have; }
        [Serializable] public class Quote { public UpgradeLevelsDTO target; public Cost[] costs; public bool canPay; public string message; }
        [Serializable] class WorkResponse
        {
            public Quote quote;
            public PlayerProfileDTO profile;
            public PlayerAircraftDTO[] ownedAircrafts;
            public InventoryItemDTO[] inventory;
        }
        public static IEnumerator Workshop(WorkOrder order, Action<Quote,string> done)
        {
            if(!LoggedIn || CurrentProfile==null || HasPending)
            {
                done(null,HasPending?"Hãy xác nhận lượt quay còn chờ trong Nhà máy.":"Đăng nhập để sử dụng Xưởng chế tạo.");
                yield break;
            }
            bool sync=false;
            string session=Token, error="";
            yield return Send("POST","/api/workshop",JsonUtility.ToJson(order),session,(ok,text,err)=>{
                var result=ok?Parse<WorkResponse>(text):null;
                if(result?.quote==null || !order.preview && (result.profile==null || result.inventory==null || result.ownedAircrafts==null))
                {
                    error=string.IsNullOrEmpty(err)?"Không nhận được dữ liệu Xưởng.":err;
                    sync=true;
                    return;
                }
                if(!order.preview)
                {
                    CurrentProfile=result.profile;
                    OwnedAircrafts=result.ownedAircrafts;
                    Inventory=result.inventory;
                }
                done(result.quote,null);
            });
            if(sync)
            {
                if(session==Token && LoggedIn) yield return FetchBootstrap((ok,msg)=>{});
                done(null,error);
            }
        }

        public static IEnumerator FetchBootstrap(Action<bool, string> done)
        {
            if (string.IsNullOrEmpty(Token)) { done?.Invoke(false, "Chưa đăng nhập."); yield break; }
            yield return Send("GET", "/api/bootstrap", null, Token, (ok, text, err) =>
            {
                if (!ok) { done?.Invoke(false, err); return; }
                var resp = Parse<BootstrapResponse>(text);
                if (resp?.profile==null || resp.ownedAircrafts==null || resp.ownedAircrafts.Length==0 || resp.aircrafts==null || resp.banners==null) { done?.Invoke(false, "Dữ liệu bootstrap không hợp lệ."); return; }
                if (resp.user != null) CurrentUser = resp.user;
                if (resp.profile != null) CurrentProfile = resp.profile;
                CatalogVersion = resp.configVersion;
                CatalogRoles=resp.aircraftRoles ?? Array.Empty<AircraftRoleDTO>();
                CatalogAircrafts = resp.aircrafts ?? Array.Empty<AircraftCatalogItemDTO>();
                OwnedAircrafts = resp.ownedAircrafts ?? Array.Empty<PlayerAircraftDTO>();
                Inventory = resp.inventory ?? Array.Empty<InventoryItemDTO>();
                BootstrapTime=Time.realtimeSinceStartupAsDouble;
                Banners = resp.banners ?? Array.Empty<GachaBannerDTO>();
                GachaStates = resp.gachaStates ?? Array.Empty<GachaStateDTO>();
                RecentLogs = resp.recentLogs ?? Array.Empty<GachaLogDTO>();
                done?.Invoke(true, "");
            });
        }

        public static IEnumerator SetGachaTarget(string bannerId, string aircraftId, Action<bool, string> done)
        {
            if (string.IsNullOrEmpty(Token)) { done?.Invoke(false, "Chưa đăng nhập."); yield break; }
            var body = JsonUtility.ToJson(new GachaTargetPayload { bannerId = bannerId, aircraftId = aircraftId });
            yield return Send("POST", "/api/gacha/target", body, Token, (ok, text, err) =>
            {
                if (!ok) { done?.Invoke(false, err); return; }
                var resp = Parse<GachaTargetResponse>(text);
                if(resp?.gachaState==null){done?.Invoke(false,"Mục tiêu chưa được xác nhận.");return;}
                UpsertGachaState(resp.gachaState);
                done?.Invoke(true, "");
            });
        }

        public static IEnumerator PullGacha(string bannerId, int count, Action<bool, GachaPullResponse, string> done)
        {
            if (string.IsNullOrEmpty(Token)) { done?.Invoke(false, null, "Chưa đăng nhập."); yield break; }
            string session=Token;
            string key="BB_pending_"+ServerUrl+"_"+CurrentUser.id;
            string body=PlayerPrefs.GetString(key,"");
            if (body.Length>0)
            {
                var pending=Parse<GachaPullPayload>(body);
                if(pending==null || string.IsNullOrEmpty(pending.requestId)){done(false,null,"Không đọc được mã lượt quay. Vui lòng kiểm tra lịch sử."); yield break;}
                if(pending.bannerId!=bannerId || pending.count!=count)
                {
                    done(false,null,$"Xác nhận lại lượt {(pending.bannerId=="lim_s1"?"siêu hạn":"thường")} ×{pending.count} trước.");
                    yield break;
                }
            }
            else
            {
                body=JsonUtility.ToJson(new GachaPullPayload{bannerId=bannerId,count=count,
                    requestId=Guid.NewGuid().ToString("N"), targetAircraftId=GetGachaState(bannerId)?.targetAircraftId});
                PlayerPrefs.SetString(key,body); PlayerPrefs.Save();
            }
            void ClearPending(){PlayerPrefs.DeleteKey(key);PlayerPrefs.Save();}
            var expectedGroup="pull_"+Parse<GachaPullPayload>(body).requestId;
            yield return Send("POST", "/api/gacha/pull?compact=1", body, Token, (ok, text, err) =>
            {
                if(session!=Token){done(false,null,"Phiên đã thay đổi.");return;}
                if (!ok) { done?.Invoke(false, null, err); return; }
                var resp = Parse<GachaPullResponse>(text);
                if (resp?.results == null || resp.pullGroupId!=expectedGroup || resp.gachaState?.bannerId!=bannerId || Array.Exists(resp.results,it=>it==null) || resp.inventory==null || resp.results.Length!=count || resp.profile==null || resp.ownedAircrafts==null || resp.gachaState==null) { done?.Invoke(false, null, "Phản hồi Gacha không hợp lệ."); return; }
                if (resp.profile != null) CurrentProfile = resp.profile;
                if (resp.ownedAircrafts != null) OwnedAircrafts = resp.ownedAircrafts;
                if (resp.inventory != null) Inventory = resp.inventory;
                if (resp.gachaState != null) UpsertGachaState(resp.gachaState);
                if (resp.recentLogs != null) RecentLogs = resp.recentLogs;
                else if(!Array.Exists(RecentLogs, x=>x?.pullGroupId==resp.pullGroupId))
                {
                    var logs=new GachaLogDTO[Math.Min(12,RecentLogs.Length+1)];
                    Array.Copy(RecentLogs,0,logs,1,logs.Length-1);
                    logs[0]=new GachaLogDTO{pullGroupId=resp.pullGroupId, bannerId=bannerId, count=count,
                        costType=resp.costType,costAmount=resp.costAmount,results=resp.results,createdAt=resp.createdAt};
                    RecentLogs=logs;
                }
                ClearPending();
                done?.Invoke(true, resp, "");
            },ClearPending);
        }

        public static IEnumerator Logout(Action done)
        {
            string tok = Token;
            ClearSession();
            if (!string.IsNullOrEmpty(tok))
                yield return Send("POST", "/api/auth/logout", "{}", tok, (_, __, ___) => { });
            done?.Invoke();
        }

        static T Parse<T>(string body) where T:class
        {
            try { return JsonUtility.FromJson<T>(body); }
            catch(ArgumentException){return null;}
        }

        static IEnumerator Send(string method, string path, string jsonBody, string bearer, Action<bool, string, string> cb, Action rejected=null)
        {
            if (ServerUrl==""){cb(false,"","Địa chỉ API không hợp lệ.");yield break;}
            using var req = new UnityWebRequest(ServerUrl + path, method);
            if (!string.IsNullOrEmpty(jsonBody))
            {
                req.uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(jsonBody));
                req.SetRequestHeader("Content-Type", "application/json");
            }
            if (!string.IsNullOrEmpty(bearer))
                req.SetRequestHeader("Authorization", "Bearer " + bearer);
            req.downloadHandler = new DownloadHandlerBuffer();
            req.timeout = path.StartsWith("/api/gacha/pull",StringComparison.Ordinal)?22:12;
            yield return req.SendWebRequest();

            if(!string.IsNullOrEmpty(bearer) && bearer!=Token && path!="/api/auth/logout"){cb(false,"","Phiên đã thay đổi."); yield break;}
            string body = req.downloadHandler?.text ?? "";
            if (req.result == UnityWebRequest.Result.Success)
            {
                cb?.Invoke(true, body, "");
                yield break;
            }
            string msg = TryParseError(body);
            if(req.responseCode==400 && !string.IsNullOrEmpty(msg)) rejected?.Invoke();
            if (string.IsNullOrEmpty(msg))
                msg = req.responseCode == 0 ? "Không kết nối được server (chạy server Go hoặc chọn Chế độ Luyện tập)." : $"Lỗi kết nối ({req.responseCode}).";
            cb?.Invoke(false, body, msg);
        }

        static string TryParseError(string json)
        {
            if (string.IsNullOrEmpty(json)) return "";
            try { return JsonUtility.FromJson<AuthResponse>(json)?.error ?? ""; }
            catch { return ""; }
        }
    }
}
