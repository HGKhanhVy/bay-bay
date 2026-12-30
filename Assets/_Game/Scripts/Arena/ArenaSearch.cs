using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Unity.Services.Lobbies;
using Unity.Services.Lobbies.Models;
using UnityEngine;

namespace BayBay
{
    public static partial class RoomService
    {
        const string QueueKey = "arena";
        static Lobby activeLobby;

#if DEVELOPMENT_BUILD || UNITY_EDITOR
        internal static string TestQueue;
#endif
        // Only a single pilot may move to another lobby. Earlier lobbies win
        // simultaneous searches so two hosts cannot join each other in a cycle.
        internal static async Task<string> FindOpponent(string key, HashSet<string> rejected)
        {
#if DEVELOPMENT_BUILD || UNITY_EDITOR
            if (Local) return TestQueue==key && !rejected.Contains(LocalCode) ? LocalCode : null;
#endif
            await SignIn();
            var own = activeLobby;
            var page = await LobbyService.Instance.QueryLobbiesAsync(new QueryLobbiesOptions
            {
                Count=40,
                Filters = new List<QueryFilter> { new(QueryFilter.FieldOptions.S2,key,QueryFilter.OpOptions.EQ) }
            });
            return page.Results
                .Where(l=>l.Data!=null && l.Data.ContainsKey(CodeKey) && l.Data.ContainsKey(RelayKey)
                    && !rejected.Contains(l.Data[CodeKey].Value)
                    && (own==null || l.Created<own.Created || (l.Created==own.Created && string.CompareOrdinal(l.Id,own.Id)<0)))
                .OrderBy(l=>l.Created).ThenBy(l=>l.Id,StringComparer.Ordinal)
                .Select(l=>l.Data[CodeKey].Value).FirstOrDefault();
        }

        internal static async void Advertise(string value)
        {
            var own=activeLobby;
            if (own==null) return;
            try
            {
                // Retain the room code for the existing race reconnect path.
                await LobbyService.Instance.UpdateLobbyAsync(own.Id,new UpdateLobbyOptions {
                    Data=new Dictionary<string,DataObject> {
                        [QueueKey]=new(DataObject.VisibilityOptions.Public,value,DataObject.IndexOptions.S2)
                    }
                });
            }
            catch(Exception ex) { Debug.LogWarning("Đóng ghép cặp: "+ex.Message); }
        }
    }

    public partial class NetGame
    {
        internal bool Searching { get; private set; }
        internal bool MatchedRoom { get; private set; }
        internal float SearchStarted { get; private set; }
        internal string QueueKeyFor(ArenaRules rules) => $"bb{Version}_{rules.Size}_{(rules.Deathmatch?1:0)}_{(int)rules.Race}";
        string QueueKey => MatchedRoom ? QueueKeyFor(Arena) : "";

        void BecomeHost(ArenaRules rules,NetLink connection,string code)
        {
            Arena=rules;
            Field=default;
            if (rules.Active) MatchManager.Mode = rules.Racing
                ? rules.Race == RaceChoice.Items ? GameMode.RaceItem : GameMode.RaceSpeed
                : GameMode.Battle;
            Attach(connection);
            Code=code;
            Room=NewRoom(rules.Capacity);
            MySeat=0;
            MatchManager.I.PrepareRoom();
            Room[0].peer=0;
            Room[0].name=PlayerName;
            Room[0].plane=MatchManager.Selected;
            Revision++;
        }

        void DropCandidate()
        {
            var old=link;
            link=null;
            old?.Dispose();
            RoomService.Close();
            MySeat=-1;
            Code="";
            Room=NewRoom(Arena.Capacity);
            Revision++;
        }

        internal async void FindMatch(ArenaRules rules)
        {
            if (!rules.Active || Online || Busy || Searching) return;
            int search=++attempt;
            Arena=rules;
            Searching=MatchedRoom=Busy=true;
            SearchStarted=Time.unscaledTime;
            Say("Đang ghép cặp...");
            bool Cancelled()=>search!=attempt || !Searching;
            var rejected=new HashSet<string>();
            float resetRejected=Time.unscaledTime+20;
            int failures=0;
            while (!Cancelled())
            {
                try
                {
                    if (link==null || (IsHost && Humans<=1))
                    {
                        if (Time.unscaledTime>resetRejected) { rejected.Clear(); resetRejected=Time.unscaledTime+20; }
                        string target=await RoomService.FindOpponent(QueueKey,rejected);
                        if (Cancelled()) return;
                        if (Humans<=1 && target!=null)
                        {
                            DropCandidate();
                            rejected.Add(target);
                            var peer=await RoomService.Join(target);
                            if (Cancelled()) { peer.Dispose(); return; }
                            Attach(peer);
                            Code=target;
                            await Until(()=>Cancelled() || Joined || link!=peer,10);
                            if (Cancelled()) return;
                            if (!Joined) DropCandidate();
                        }
                        else if (link==null)
                        {
                            // Unity limits query frequency. Create also queries for a free code.
                            if (!RoomService.Local) await Awaitable.WaitForSecondsAsync(1.25f);
                            if (Cancelled()) return;
                            var (connection,code)=await RoomService.Create(rules.Capacity-1,QueueKey,Cancelled);
                            if (Cancelled()) { connection.Dispose(); return; }
                            BecomeHost(rules,connection,code);
                        }
                    }
                    failures=0;
                }
                catch(Exception ex)
                {
                    if (Cancelled()) return;
                    if (++failures>=4) { Leave(RoomService.Explain(ex)); return; }
                    Debug.LogWarning("Thử lại ghép cặp: "+ex.Message);
                }
                if (!Cancelled()) await Awaitable.WaitForSecondsAsync(2.5f+UnityEngine.Random.value);
            }
        }
    }
}
