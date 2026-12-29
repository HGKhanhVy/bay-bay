using System;
using System.IO;
using System.Linq;
using UnityEngine;
using Random = UnityEngine.Random;

namespace BayBay
{
    public enum GameMode : byte { Battle, RaceSpeed, RaceItem }

    public partial class MatchManager
    {
        /// Chế độ đang chọn; trong phòng thì theo chủ phòng.
        public static GameMode Mode = GameMode.Battle;
        public bool Racing { get; private set; }

        void StartRace(int index)
        {
            Selected = index; string[] names = { "Én Xanh", "Hải Âu", "Cú Mèo", "Đại Bàng", "Chim Sẻ" };
            var pool = Enumerable.Range(0, config.planes.Length).Where(i => i != index).OrderBy(_ => Random.value).Prepend(index).ToArray();
            var ps = Enumerable.Range(0, ExpeditionRace.Field).Select(i => Entrant(pool[i % pool.Length], i == 0 ? Team.Blue : Team.Red, i == 0 ? NetGame.PlayerName : names[i - 1], i == 0, i)).ToArray();
            RunRace(ps, 0, _ => true, i => i != 0);
        }

        void BuildRaceRoom()
        {
            var room = NetGame.I.Room; int me = NetGame.I.MySeat;
            Slots = room.Select((s, i) => Entrant(s.plane, i == me ? Team.Blue : Team.Red, s.name, i == me, i, s.form)).ToArray();
            RunRace(Slots, me, i => i == me || NetGame.IsHost && !room[i].Human, i => !room[i].Human);
        }

        PlaneController Entrant(int plane, Team t, string who, bool mine, int slot, int form = 1)
        {
            var p = Instantiate(config.planes[plane].prefab).GetComponent<PlaneController>(); p.Slot = slot;
            p.Setup(t, new Vector3(0, ArenaGrid.MidY, 0), who, mine, form); if (mine) Player = p; return p;
        }

        void RunRace(PlaneController[] ps, int me, Func<int, bool> local, Func<int, bool> bot)
        {
            if (showroom) Destroy(showroom);
            Racing = true; State = MatchState.Playing;
            var g = new GameObject("RaceManager"); g.AddComponent<RaceManager>().Begin(ps, me, local, bot); g.AddComponent<RaceInput>();
            if (ExpeditionRun.Stage != null && !NetGame.Online) g.AddComponent<ExpeditionRace>().Begin();
            HUD.I.OnRaceStart(); MouseLock.Set(true);
        }

        public void EndRace()
        {
            if (State == MatchState.Ended) return;
            MenuOpen = false; State = MatchState.Ended; Time.timeScale = 1; MouseLock.Set(false);
            var rm = RaceManager.I; bool win = rm.Me.Finished && rm.Me.rank == 1;
            Sfx.PlayUI(win || rm.Me.rank <= 3 ? Sfx.Win : Sfx.Lose); HUD.I.OnRaceEnd(win);
        }
    }

    public partial class PlaneController
    {
        Racer racer; float raceMoveYaw;
        /// Hướng camera bám theo: khi drift camera đi theo hướng bay, máy bay xoay ngang trước mắt.
        public Quaternion CamFacing => racer != null ? Quaternion.Euler(-pitch, racer.camYaw, 0) : Facing;

        public void BeginRace(Racer r)
        {
            racer = r; protectUntil = 0; col.enabled = false; rb.interpolation = RigidbodyInterpolation.None; rb.linearVelocity = Vector3.zero; rb.isKinematic = true;
        }

        public void RacePose(Vector3 p, float yaw, float slope, float spinYaw) { transform.position = p; heading = yaw + spinYaw; pitch = slope; }

        /// Động tác của máy bay khi dùng kỹ năng lúc đua.
        public void RaceSkillPose(SkillId id, PlaneController ally)
        {
            switch (id)
            {
                case SkillId.Dash: case SkillId.PhaseShift: flipAxis=false; dashSpin = racer.steer > 0 ? -360 : 360; break;
                case SkillId.Disrupt: rig?.OpenBays(1); break;
                case SkillId.RepairLink: rig?.LaunchDrones(ally, 1.4f); break;
                case SkillId.Sanctuary: rig?.ExpandWings(2.2f); break;
                case SkillId.Volley: rig?.OpenBays(1.6f); rig?.ExpandWings(1.8f); break;
                case SkillId.Apocalypse: rig?.OpenBays(2.4f); rig?.OpenBelly(2.4f); rig?.ExpandWings(2.6f); break;
            }
        }

        void RaceFrame(float dt)
        {
            steer = new Vector2(racer.Spinning ? 0 : racer.steer, 0); strafe = racer.Drifting ? racer.steer * .4f : 0; brake = racer.brake && !racer.Boosted; fire = false;
            Boosting = racer.Boosted; yawRate = Mathf.Clamp(racer.yawRate * 1.3f, -data.turn, data.turn); pitchRate = 0;
            speed = data.speed * BoostFactor * racer.speed / (racer.top * 1.38f) * (racer.Nitro ? 1.35f : 1);
            Animate(dt); shieldFx.SetActive(racer.Shielded); SetShown(!RaceManager.I.HiddenFromMe(racer)); FlightFeedback();
            if (shown && racer.Drifting && Random.value < dt * 40) Fx.Spark(Pos - CamFacing * Vector3.forward * 2 + Vector3.down, racer.Slip > 0 ? new Color(.4f, .9f, 1) : new Color(1, .7f, .3f), 1, 4);
        }
    }

    public partial class NetGame
    {
        /// Chủ phòng chọn chế độ chơi cho cả phòng.
        public void SetMode(GameMode m)
        {
            if (Joined && (!IsHost || InMatch)) return;
            if (MatchManager.Mode == m) return;
            MatchManager.Mode = m; Revision++;
            if (IsHost) { ClearReady(); SendRoom(); } // đổi chế độ thì mọi người xác nhận lại
        }

        public void SendAct(RaceAct a) { if (link != null && !Rejoining) { if (IsHost) link.Broadcast(Pack(Msg.RaceAct, a.Write), true); else link.Send(0, Pack(Msg.RaceAct, a.Write), true); } }
        public void SendRaceEnd() { if (IsHost) link.Broadcast(Pack(Msg.RaceEnd, RaceManager.I.WriteWorld), true); }

        void RaceTick(MatchManager mm)
        {
            if (mm.State != MatchState.Playing) return;
            if (link.isHost) link.Broadcast(Pack(Msg.RaceWorld, RaceManager.I.WriteWorld), false);
            else if (Time.unscaledTime > heard + 6) Rejoin();
            else link.Send(0, Pack(Msg.RaceMe, RaceManager.I.Me.Write), false);
        }

        void RaceHostReceive(int from, int seat, Msg m, BinaryReader r)
        {
            var rm = RaceManager.I; if (!rm || seat >= rm.Racers.Count) return;
            if (m == Msg.RaceMe) rm.Racers[seat].Read(r);
            else if (m == Msg.RaceAct) { var a = global::BayBay.RaceAct.Read(r); if (a.from != seat) return; rm.Do(a); link.Broadcast(Pack(Msg.RaceAct, a.Write), true, from); }
        }

        void RaceClientReceive(MatchManager mm, Msg m, BinaryReader r)
        {
            var rm = RaceManager.I; if (!rm || mm.State == MatchState.Ended) return;
            if (m == Msg.RaceWorld) { heard = Time.unscaledTime; rm.ReadWorld(r); }
            else if (m == Msg.RaceAct) rm.Do(global::BayBay.RaceAct.Read(r));
            else if (m == Msg.RaceEnd) { rm.ReadWorld(r); rm.Settle(); mm.EndRace(); }
        }

        // ---------------- Nối lại giữa cuộc đua ----------------
        /// Đang mất mạng và tìm đường quay lại; máy bay của mình vẫn bay tiếp.
        public bool Rejoining { get; private set; }
        readonly int token = new System.Random().Next(1, int.MaxValue);
        float heard;
        public void TestCut() { if (link != null) link.TestCut = true; }

        async void Rejoin()
        {
            if (Rejoining) return;
            Rejoining = true; int a = ++attempt; Debug.Log("Mất kết nối, đang nối lại");
            for (int i = 0; i < 6 && Rejoining; i++)
            {
                var old = link; link = null; old?.Dispose();
                if (i > 0) await Awaitable.WaitForSecondsAsync(1.5f);
                if (a != attempt) return;
                try
                {
                    var l = await RoomService.Join(Code);
                    if (a != attempt) { l.Dispose(); return; }
                    Attach(l); await Until(() => !Rejoining || a != attempt || link != l, 8);
                }
                catch (Exception e) { Debug.LogWarning("Nối lại: " + e.Message); }
                if (a != attempt) return;
            }
            if (Rejoining) Leave("Mất kết nối với phòng.");
        }

        static async Awaitable Until(Func<bool> done, float seconds)
        {
            float end = Time.realtimeSinceStartup + seconds;
            while (!done() && Time.realtimeSinceStartup < end) await Awaitable.NextFrameAsync();
        }

        /// Chủ phòng: khách cũ quay lại thì trả chỗ cho họ.
        bool TakeSeatBack(int from, int who)
        {
            int i = who == 0 ? -1 : Array.FindIndex(Room, s => s.token == who); var mm = MatchManager.I;
            if (i < 0 || !InMatch || !mm || !mm.Racing) return false;
            int old = Room[i].peer; Room[i].peer = from; if (old > 0) link.Drop(old);
            RaceManager.I.Racers[i].GiveBack();
            link.Send(from, Pack(Msg.Back, w => { w.Write((byte)i); WriteRoom(w); }), true);
            if (mm.State == MatchState.Ended) link.Send(from, Pack(Msg.RaceEnd, RaceManager.I.WriteWorld), true);
            string t = Room[i].name + " đã quay lại"; HUD.I.Feed(t, Color.white); link.Broadcast(Pack(Msg.Feed, w => w.Write(t)), true);
            return true;
        }
    }
}
