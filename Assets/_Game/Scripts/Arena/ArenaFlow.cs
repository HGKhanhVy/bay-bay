using System.Collections;
using System.Linq;
using UnityEngine;

namespace BayBay
{
    internal enum ArenaPhase : byte { Waiting, Picking, Loading, Playing }

    public partial class NetGame
    {
        internal ArenaPhase Phase { get; private set; }
        internal bool Picking => Phase==ArenaPhase.Picking;
        internal int Confirmed => Room.Count(s=>s.Human && s.ready);
        internal int Round => round;
        int round;
        bool localLoaded;
        float loadDeadline;
#if DEVELOPMENT_BUILD || UNITY_EDITOR
        internal float TestLoadDelay;
#endif
        void ResetFlow()
        {
            if (Phase==ArenaPhase.Loading) Time.timeScale=1;
            Phase=ArenaPhase.Waiting;
            MatchedRoom=Searching=localLoaded=false;
            round=0;
        }

        void BeginPicks()
        {
            if (!IsHost || !Arena.Active || Phase!=ArenaPhase.Waiting || (MatchedRoom && Humans!=Seats)) return;
            round++;
            Phase=ArenaPhase.Picking;
            if (MatchedRoom) RoomService.Advertise("closed");
            Busy=Searching=false;
            ClearReady();
            Say("");
            SendRoom();
        }

        void ResumeSearch()
        {
            Searching=Busy=true;
            SearchStarted=Time.unscaledTime;
            RoomService.Advertise(QueueKey);
        }

        internal void LockPlane(int plane)
        {
            if (!Joined || !Picking || Ready || !MatchManager.I.CanFly(plane,true)) return;
            if (IsHost)
            {
                Room[MySeat].plane=plane;
                Room[MySeat].ready=true;
                SendRoom();
            }
            else link.Send(0,Pack(Msg.LockPlane,w=>{
                w.Write(round);
                w.Write((byte)plane);
                w.Write(AuthClient.CurrentProfile?.equipProof??"");
                w.Write((byte)AircraftEvolution.Owned(MatchManager.I.config.planes[plane].name));
            }),true);
        }

        internal void SceneBuilt()
        {
            localLoaded=false;
            loadDeadline=Time.realtimeSinceStartup+90;
            StartCoroutine(ReportLoaded(attempt,round));
        }

        IEnumerator ReportLoaded(int session,int generation)
        {
            // Allow Start and a complete render frame on the newly instantiated map.
            yield return null;
            yield return null;
#if DEVELOPMENT_BUILD || UNITY_EDITOR
            if (TestLoadDelay>0) yield return new WaitForSecondsRealtime(TestLoadDelay);
#endif
            if (session!=attempt || generation!=round || Phase!=ArenaPhase.Loading) yield break;
            localLoaded=true;
            if (IsHost) MarkLoaded(MySeat);
            else link.Send(0,Pack(Msg.Loaded,w=>w.Write(round)),true);
        }

        void MarkLoaded(int seat)
        {
            if (Room[seat].ready) return;
            Room[seat].ready=true;
            SendRoom();
        }

        void CheckLoading()
        {
            if (!MatchManager.I || MatchManager.I.State!=MatchState.Loading) return;
            if (Time.realtimeSinceStartup>loadDeadline) { Leave("Quá thời gian chờ tải trận."); return; }
            if (!IsHost || !localLoaded || Confirmed!=Humans) return;
            link.Broadcast(Pack(Msg.Launch,w=>w.Write(round)),true);
            ReleaseArena();
        }

        void ReleaseArena()
        {
            Phase=ArenaPhase.Playing;
            heard=Time.unscaledTime+10;
            Revision++;
            MatchManager.I.ReleaseArena();
        }
    }

    public partial class MatchManager
    {
        void ArenaBuilt()
        {
            if (NetGame.I.Phase!=ArenaPhase.Loading) { MouseLock.Set(true); return; }
            State=MatchState.Loading;
            Time.timeScale=0;
            MouseLock.Set(false);
            HUD.I.RefreshArenaWait();
            NetGame.I.SceneBuilt();
        }

        internal void ReleaseArena()
        {
            if (State!=MatchState.Loading) return;
            Time.timeScale=1;
            State=MatchState.Playing;
            HUD.I.RefreshArenaWait();
            MouseLock.Set(true);
        }
    }
}
