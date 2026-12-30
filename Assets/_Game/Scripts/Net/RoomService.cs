using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Unity.Services.Authentication;
using Unity.Services.Core;
using Unity.Services.Lobbies;
using Unity.Services.Lobbies.Models;
using Unity.Services.Relay;
using Unity.Services.Relay.Models;
using UnityEngine;

namespace BayBay
{
    /// Đổi mã phòng 4 số thành đường nối giữa các máy. Mã được ghi ở Unity Lobby, dữ liệu đi qua Unity Relay.
    public static partial class RoomService
    {
        /// Bật khi kiểm thử: mã phòng là cổng trên chính máy này, không cần dịch vụ của Unity.
#if BAYBAY_LOCAL
        public static bool Local = true;
#else
        public static bool Local;
#endif
        public static string LocalCode = "4321";
        const string CodeKey = "code", RelayKey = "relay", NearRegion = "asia-southeast1";
        static string lobbyId;
        static float nextBeat;

#if UNITY_WEBGL && !UNITY_EDITOR
        const string Protocol = "wss";
#else
        const string Protocol = "dtls";
#endif

        static async Task SignIn()
        {
            if (string.IsNullOrEmpty(Application.cloudProjectId)) throw new Exception("Game chưa được nối với máy chủ phòng.");
            if (UnityServices.State != ServicesInitializationState.Initialized) await UnityServices.InitializeAsync();
            if (!AuthenticationService.Instance.IsSignedIn) await AuthenticationService.Instance.SignInAnonymouslyAsync();
        }

        static async Task<Lobby> Find(string code)
        {
            QueryResponse q = null;
            for (int i = 0; q == null; i++)
            {
                try
                {
                    q = await LobbyService.Instance.QueryLobbiesAsync(new QueryLobbiesOptions
                    {
                        Count = 1,
                        Filters = new List<QueryFilter> { new(QueryFilter.FieldOptions.S1, code, QueryFilter.OpOptions.EQ) }
                    });
                }
                // Unity chỉ cho hỏi khoảng một lần mỗi giây: chờ rồi hỏi lại.
                catch (LobbyServiceException e) when (e.Reason == LobbyExceptionReason.RateLimited && i < 4) { await Awaitable.WaitForSecondsAsync(1.3f + i); }
            }
            return q.Results.Count > 0 ? q.Results[0] : null;
        }

        public static async Task<(NetLink link, string code)> Create(int guests, string queue = "", Func<bool> cancelled = null)
        {
            if (Local) return (NetLink.HostLocal(LocalPort(LocalCode)), LocalCode);
            await SignIn();
            if (cancelled?.Invoke()==true) throw new OperationCanceledException();
            string code = null;
            for (int i = 0; i < 5 && code == null; i++)
            {
                string c = UnityEngine.Random.Range(1000, 10000).ToString();
                if (await Find(c) == null) code = c;
            }
            if (code == null) throw new Exception("Đang quá đông phòng, hãy thử lại sau.");
            // Ưu tiên Singapore cho người chơi ở Việt Nam; để Unity tự chọn thì có thể rơi vào máy chủ rất xa.
            string region = null;
            try
            {
                var regions = await RelayService.Instance.ListRegionsAsync();
                Debug.Log("Relay: " + string.Join(", ", regions.ConvertAll(r => r.Id)));
                if (regions.Exists(r => r.Id == NearRegion)) region = NearRegion;
            }
            catch (RelayServiceException e) { Debug.LogWarning("Relay: " + e.Message); }
            if (cancelled?.Invoke()==true) throw new OperationCanceledException();
            var a = await RelayService.Instance.CreateAllocationAsync(guests, region);
            Debug.Log("Relay chọn: " + a.Region);
            string relay = await RelayService.Instance.GetJoinCodeAsync(a.AllocationId);
            var link = NetLink.HostRelay(a.ToRelayServerData(Protocol));
            try
            {
                var lobby = await LobbyService.Instance.CreateLobbyAsync("Bay Bay " + code, guests + 1, new CreateLobbyOptions
                {
                    Data = new Dictionary<string, DataObject>
                    {
                        [CodeKey] = new(DataObject.VisibilityOptions.Public, code, DataObject.IndexOptions.S1),
                        [RelayKey] = new(DataObject.VisibilityOptions.Public, relay),
                        [QueueKey] = new(DataObject.VisibilityOptions.Public, queue.Length==0 ? "private" : queue, DataObject.IndexOptions.S2)
                    }
                });
                if (cancelled?.Invoke()==true)
                {
                    await LobbyService.Instance.DeleteLobbyAsync(lobby.Id);
                    throw new OperationCanceledException();
                }
                activeLobby = lobby;
                lobbyId = lobby.Id; nextBeat = Time.realtimeSinceStartup + 12;
            }
            catch { link.Dispose(); throw; }
            return (link, code);
        }

        public static async Task<NetLink> Join(string code)
        {
            if (Local) return NetLink.JoinLocal(LocalPort(code));
            await SignIn();
            var lobby = await Find(code);
            if (lobby == null) throw new Exception($"Không có phòng {code}. Hãy kiểm tra lại mã.");
            var a = await RelayService.Instance.JoinAllocationAsync(lobby.Data[RelayKey].Value);
            return NetLink.JoinRelay(a.ToRelayServerData(Protocol));
        }

        static ushort LocalPort(string code) => (ushort)(20000 + int.Parse(code));

        /// Lobby tự biến mất nếu không được nhắc trong 30 giây.
        public static async void Tick()
        {
            if (lobbyId == null || Time.realtimeSinceStartup < nextBeat) return;
            nextBeat = Time.realtimeSinceStartup + 12;
            try { await LobbyService.Instance.SendHeartbeatPingAsync(lobbyId); } catch (Exception e) { Debug.LogWarning("Lobby: " + e.Message); }
        }

        public static async void Close()
        {
            if (lobbyId == null) return;
            string id = lobbyId; lobbyId = null; activeLobby = null;
            try { await LobbyService.Instance.DeleteLobbyAsync(id); } catch (Exception e) { Debug.LogWarning("Lobby: " + e.Message); }
        }

        /// Lỗi của dịch vụ viết lại cho người chơi hiểu.
        public static string Explain(Exception e)
        {
            Debug.LogWarning(e);
            return e switch
            {
                LobbyServiceException { Reason: LobbyExceptionReason.RateLimited } => "Bấm hơi nhanh, chờ vài giây rồi thử lại.",
                RelayServiceException { Reason: RelayExceptionReason.JoinCodeNotFound } => "Phòng này vừa đóng.",
                RequestFailedException => "Không kết nối được máy chủ phòng. Hãy kiểm tra mạng rồi thử lại.",
                _ => e.Message
            };
        }
    }
}
