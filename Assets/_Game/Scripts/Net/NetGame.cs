using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;

namespace BayBay
{
    /// Một chỗ ngồi trong phòng. Nửa đầu là đội Xanh, nửa sau là đội Đỏ. peer: -1 là bot, 0 là chủ phòng, còn lại là khách.
    public class Seat
    {
        public int peer = -1, plane;
        public int form = 1; // Cosmetic only. Never used to calculate stats or ownership.
        public string name = "";
        /// Khách đã bấm sẵn sàng. Chủ phòng thì không cần.
        public bool ready;
        public int check;
        public int token;                 // chỉ chủ phòng giữ, để nhận ra khách cũ khi họ nối lại
        public bool Human => peer >= 0;
    }

    /// Phòng chơi chung và đồng bộ trận đấu.
    /// Chủ phòng quyết định máu, kỹ năng trúng ai, thắng thua. Mỗi khách tự tính đường bay của mình nên lái không bị trễ.
    [DefaultExecutionOrder(-200)]
    public partial class NetGame : MonoBehaviour
    {
        public static NetGame I;
        public static bool Online => I && (I.link != null || I.Rejoining);
        public static bool IsClient => Online && (I.Rejoining || !I.link.isHost);
        public static bool IsHost => Online && !I.Rejoining && I.link.isHost;

        const byte Version = 31; // Lobby, draft, loading acknowledgements and release.
        int Seats => Room.Length;
        int Half => Seats / 2;
        const float SendEvery = 1 / 20f;
        enum Msg : byte { Hello, Refuse, Room, Pick, Swap, Start, World, Me, Skill, Kill, Pop, Bump, End, Feed, RaceWorld, RaceMe, RaceAct, RaceEnd, Ready, Back, Name, EquipDenied, LockPlane, Loaded, Launch }

        public string Code { get; private set; } = "";
        public string Status { get; private set; } = "";
        public bool Busy { get; private set; }
        public bool InMatch { get; private set; }
        public Seat[] Room { get; private set; } = NewRoom();
        public int MySeat { get; private set; } = -1;
        public bool Joined => MySeat >= 0;
        public int Humans => Room.Count(s => s.Human);
        /// Tăng lên mỗi khi phòng thay đổi, để giao diện biết mà vẽ lại.
        public int Revision { get; private set; }

        NetLink link;
        float nextSend;
        int attempt;

        static Seat[] NewRoom(int count=6) => Enumerable.Range(0, count).Select(_ => new Seat()).ToArray();

        public static string PlayerName
        {
            get { var n = PlayerPrefs.GetString("name", ""); if (n == "") PlayerPrefs.SetString("name", n = "Phi công " + UnityEngine.Random.Range(10, 100)); return n; }
            set => PlayerPrefs.SetString("name", Clean(value));
        }
        static string Clean(string s)
        {
            s = new string((s ?? "").Where(c => !char.IsControl(c) && c != '<' && c != '>').ToArray()).Trim();
            return s.Length > 14 ? s[..14] : s == "" ? "Phi công" : s;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Boot() { I = new GameObject("NetGame").AddComponent<NetGame>(); DontDestroyOnLoad(I.gameObject); }

        void OnApplicationQuit() => Close();
        void OnDestroy() { if (I == this) { Close(); I = null; } }

        void Say(string s) { Status = s; Revision++; }

        // ---------------- Tạo, vào và rời phòng ----------------
        public void Create() => Create(default);
        internal async void Create(ArenaRules rules)
        {
            if (Busy || Online) return;
            Busy = true; int a = ++attempt; Say("Đang tạo phòng...");
            try
            {
                var (l, code) = await RoomService.Create(rules.Capacity - 1, cancelled:()=>a!=attempt);
                if (a != attempt) { l.Dispose(); return; }
                BecomeHost(rules,l,code);
                Say("");
            }
            catch (Exception e) { if (a == attempt) Say(RoomService.Explain(e)); }
            finally { if (a == attempt) { Busy = false; Revision++; } }
        }

        public async void Join(string code)
        {
            if (Busy || Online) return;
            code = (code ?? "").Trim();
            if (code.Length != 4 || !code.All(char.IsDigit)) { Say("Mã phòng gồm 4 số."); return; }
            Busy = true; int a = ++attempt; Say($"Đang vào phòng {code}...");
            try
            {
                // Đôi khi đường truyền không mở được: chờ một lúc rồi tự thử lại.
                for (int i = 0; i < 3; i++)
                {
                    var l = await RoomService.Join(code);
                    if (a != attempt) { l.Dispose(); return; }
                    Attach(l); Code = code;
                    await Until(() => Joined || a != attempt || link != l, 8);
                    if (Joined || a != attempt) return;
                    link = null; l.Dispose(); Say($"Đang vào phòng {code}, thử lại lần {i + 2}...");
                }
                Close(); Say("Không vào được phòng. Hãy thử lại.");
            }
            catch (Exception e) { if (a == attempt) { Busy = false; Say(RoomService.Explain(e)); } }
        }

        void Attach(NetLink l)
        {
            link = l; link.Connected = OnConnected; link.Disconnected = OnDisconnected;
            link.Received = (id, data) =>
            {
                try { Receive(id, data); }
                catch (InvalidDataException) { if (!l.isHost) Leave("Cấu hình phòng không hợp lệ."); }
                catch (EndOfStreamException) { Debug.LogWarning($"Gói tin hỏng từ {id}"); }
            };
        }

        void Close() { ResetFlow(); attempt++; Rejoining = false; Busy = false; var l = link; link = null; l?.Dispose(); RoomService.Close(); Arena = default; Field = default; Room = NewRoom(); MySeat = -1; Code = ""; InMatch = false; Revision++; }

        /// Rời phòng và về màn chọn máy bay.
        public void Leave(string why = "")
        {
            if (Arena.Active) HUD.ReturnFromArena();
            Close(); Say(why);
            var mm = MatchManager.I;
            if (mm && mm.State != MatchState.Menu) mm.Restart(false);
        }

        void OnConnected(int id)
        {
            if(!link.isHost && !Rejoining)MatchManager.I.PrepareRoom();
            if (!link.isHost) link.Send(0, Pack(Msg.Hello, w => { w.Write(Version); w.Write(PlayerName); w.Write((byte)MatchManager.Selected); w.Write(token); w.Write(QueueKey); }), true);
        }

        void OnDisconnected(int id)
        {
            if (Rejoining || !link.isHost && !Joined && Busy) { var l = link; link = null; l?.Dispose(); return; } // vòng thử lại sẽ lo tiếp
            if (!link.isHost && MatchedRoom && (Searching || Picking))
            {
                // Another pilot cancelled while hosting. Enter the same queue again.
                var rules=Arena;
                Close();
                FindMatch(rules);
                return;
            }
            if (!link.isHost && InMatch && MatchManager.I && MatchManager.I.Racing && MatchManager.I.State == MatchState.Playing) { Rejoin(); return; }
            if (!link.isHost) { Leave(Joined ? "Mất kết nối với chủ phòng." : Status.StartsWith("Đang") ? "Không vào được phòng. Hãy thử lại." : Status); return; }
            int i = Array.FindIndex(Room, s => s.peer == id);
            if (i < 0) return;
            string name = Room[i].name;
            Room[i].peer = -1; Room[i].ready = false; Room[i].check++;
            if (Phase==ArenaPhase.Loading) { Leave("Một người chơi đã mất kết nối khi tải trận."); return; }
            if (Phase==ArenaPhase.Picking)
            {
                ClearReady();
                Phase=ArenaPhase.Waiting;
                if (MatchedRoom) ResumeSearch();
            }
            var mm = MatchManager.I;
            if (InMatch && mm && mm.Slots != null)
            {
                mm.HandToBot(i);
                string s = name + " đã rời, bot bay thay"; HUD.I.Feed(s, Color.white); link.Broadcast(Pack(Msg.Feed, w => w.Write(s)), true);
            }
            SendRoom();
        }

        // ---------------- Phòng chờ ----------------
        public void Pick(int plane)
        {
            if (!Joined || InMatch || (Arena.Active && (!Picking || Ready)) || !MatchManager.I.CanFly(plane,true)) return;
            if (IsHost) { Room[MySeat].plane = plane; SendRoom(); }
            else link.Send(0, Pack(Msg.Pick, w => w.Write((byte)plane)), true);
        }
        /// Đổi tên ngay trong phòng, cả phòng thấy tên mới.
        public void Rename(string name)
        {
            PlayerName = name;
            if (!Joined || InMatch || Room[MySeat].name == PlayerName) return;
            if (IsHost) { Room[MySeat].name = PlayerName; SendRoom(); }
            else link.Send(0, Pack(Msg.Name, w => w.Write(PlayerName)), true);
        }
        public void Swap() { if (!Joined || InMatch || Picking || Searching) return; if (IsHost) DoSwap(0); else link.Send(0, Pack(Msg.Swap), true); }

        // ---------------- Sẵn sàng ----------------
        public bool Ready => Joined && Room[MySeat].ready;
        public int Guests => Room.Count(s => s.peer > 0);
        public int ReadyGuests => Room.Count(s => s.peer > 0 && s.ready);
        /// Mọi khách đã sẵn sàng; phòng chỉ có chủ phòng thì bắt đầu với bot luôn được.
        public bool AllReady => ReadyGuests == Guests;
        public void SetReady(bool v)
        {
            if(!Joined || !IsClient || InMatch || Picking || Searching)return;
            if (Arena.Active) { link.Send(0,Pack(Msg.Ready,w=>w.Write(v)),true); return; }
            string proof=AuthClient.CurrentProfile?.equipProof??"";
            link.Send(0,Pack(Msg.Ready,w=>{
                w.Write(v);
                if(!v) return;
                w.Write(proof);
                w.Write((byte)AircraftEvolution.Owned(MatchManager.I.config.planes[Room[MySeat].plane].name));
            }),true);
        }
        void CheckReady(Seat seat,bool ready,string proof)
        {
            int check=++seat.check;
            seat.ready=false;
            string id=MatchManager.I.config.planes[seat.plane].name;
            if(!ready || MatchManager.Starter(id)){seat.ready=ready;SendRoom();return;}
            int peer=seat.peer;
            void Complete(bool ok)
            {
                if(!IsHost || InMatch || !Room.Contains(seat) || seat.peer!=peer || seat.check!=check)return;
                seat.ready=ok;
                SendRoom();
                if(!ok)link.Send(peer,Pack(Msg.EquipDenied,w=>{}),true);
            }
            if(proof.Length!=48){Complete(false);return;}
            StartCoroutine(AuthClient.VerifyEquip(id,proof,Code,Complete));
        }
        void ClearReady() { foreach (var s in Room) { s.ready = false; s.check++; } }

        void DoSwap(int peer)
        {
            int a = Array.FindIndex(Room, s => s.peer == peer); if (a < 0) return;
            int from = a < Half ? Half : 0;
            for (int b = from; b < from + Half; b++)
                if (!Room[b].Human) { (Room[a], Room[b]) = (Room[b], Room[a]); SendRoom(); return; }
        }

        void SendRoom()
        {
            MySeat = Array.FindIndex(Room, s => s.peer == 0);
            Revision++;
            for (int i = 0; i < Seats; i++) if (Room[i].peer > 0) { int seat = i; link.Send(Room[i].peer, Pack(Msg.Room, w => { w.Write((byte)seat); w.Write(InMatch); WriteRoom(w); }), true); }
        }
        void WriteRoom(BinaryWriter w)
        {
            w.Write((byte)MatchManager.Mode);
            Arena.Write(w);
            w.Write((byte)Field);
            w.Write((byte)Phase); w.Write(MatchedRoom); w.Write(round);
            foreach (var s in Room) { w.Write((short)s.peer); w.Write((byte)s.plane); w.Write(s.name); w.Write(s.ready); }
            foreach (var s in Room) w.Write((byte)s.form);
        }

        static int ReadForm(BinaryReader r, int plane)
        {
            if (r.BaseStream.Position >= r.BaseStream.Length) return 1;
            return AircraftEvolution.Stage(MatchManager.I.config.planes[plane].name, r.ReadByte());
        }

        void ReadRoom(BinaryReader r)
        {
            var mode = (GameMode)r.ReadByte();
            var rules = ArenaRules.Read(r);
            var field = (ArenaField)r.ReadByte();
            var phase=(ArenaPhase)r.ReadByte();
            bool random=r.ReadBoolean();
            int generation=r.ReadInt32();
            if ((byte)phase>3 || (random && !rules.Active) || (byte)mode>2 || (byte)field>3 || (rules.Active && rules.Racing!=(mode!=GameMode.Battle)) ||
                MySeat<0 || MySeat>=rules.Capacity)
                throw new InvalidDataException("Invalid room");
            MatchManager.Mode = mode;
            Arena = rules;
            Field = field;
            Phase=phase;
            round=generation;
            MatchedRoom=random;
            Searching=random && phase==ArenaPhase.Waiting;
            Busy=Searching;
            if (Room.Length != rules.Capacity) Room = NewRoom(rules.Capacity);
            foreach (var s in Room) { s.peer = r.ReadInt16(); s.plane = PlaneIndex(r.ReadByte()); s.name = Clean(r.ReadString()); s.ready = r.ReadBoolean(); }
            foreach (var s in Room) s.form = ReadForm(r, s.plane);
            Revision++;
        }
        static int PlaneIndex(int i) => Mathf.Clamp(i, 0, MatchManager.I ? MatchManager.I.config.planes.Length - 1 : 10);

        /// Chủ phòng bấm bắt đầu: chỗ trống giao cho bot rồi cả phòng cùng vào trận.
        public void StartMatch()
        {
            if (!IsHost || InMatch || !AllReady || Searching || Picking || MatchedRoom) return;
            if (Arena.Active) { BeginPicks(); return; }
            LaunchRoom();
        }

        void LaunchRoom()
        {
            if (!IsHost || InMatch || !MatchManager.I.CanFly(Room[MySeat].plane,true)) return;
            if (Arena.Active)
            {
                if (!Picking || !AllReady || !Ready || (MatchedRoom && Humans!=Seats)) return;
                Phase=ArenaPhase.Loading;
                ClearReady();
            }
            string[] names = { "Én Xanh", "Hải Âu", "Cú Mèo", "Đại Bàng", "Chim Sẻ", "Bồ Câu", "Diều Hâu", "Họa Mi", "Sếu Đỏ" };
            RollArena();
            int n = 0; int planes = MatchManager.I.config.planes.Length;
            for (int i = 0; i < Seats; i++)
            {
                if (Room[i].Human) continue;
                var used = Enumerable.Range(i / Half * Half, Half).Where(k => k < i || Room[k].Human).Select(k => Room[k].plane).ToList();
                Room[i].plane = Enumerable.Range(0, planes).Where(k => !used.Contains(k)).OrderBy(_ => UnityEngine.Random.value).First();
                Room[i].name = names[n++];
            }
            foreach (var s in Room)
            {
                if (!s.Human) s.form = 1;
                else if (s.peer == 0) s.form = AircraftEvolution.Owned(MatchManager.I.config.planes[s.plane].name);
            }
            InMatch = true;
            for (int i = 0; i < Seats; i++) if (Room[i].peer > 0) { int seat = i; link.Send(Room[i].peer, Pack(Msg.Start, w => { w.Write((byte)seat); WriteRoom(w); }), true); }
            MatchManager.I.StartRoom();
        }

        /// Hết trận, quay lại phòng chờ (không mất kết nối).
        public void BackToRoom()
        {
            if (MatchedRoom) { Leave(); return; }
            if (IsHost) { InMatch = false; Phase=ArenaPhase.Waiting; ClearReady(); for (int i = 0; i < Seats; i++) if (!Room[i].Human) Room[i].name = ""; SendRoom(); }
            MatchManager.I.Restart(false);
        }

        // ---------------- Vòng lặp ----------------
        void Update()
        {
            if (link == null) return;
            link.Tick();
            if (link == null) return;
            RoomService.Tick();
            if (Phase==ArenaPhase.Loading) { CheckLoading(); return; }
            if (Picking && IsHost && Ready && AllReady) { LaunchRoom(); return; }
            var mm = MatchManager.I;
            if (!InMatch || !mm || mm.Slots == null || Time.unscaledTime < nextSend) return;
            nextSend = Time.unscaledTime + SendEvery;
            if (mm.Racing) { RaceTick(mm); return; }
            if (link.isHost) { if (mm.State == MatchState.Playing) link.Broadcast(Pack(Msg.World, mm.WriteWorld), false); }
            else if (mm.State == MatchState.Playing && mm.Player && mm.Player.Alive) link.Send(0, Pack(Msg.Me, mm.Player.WriteMotion), false);
        }

        // ---------------- Sự kiện trong trận ----------------
        static byte Id(PlaneController p) => p ? (byte)p.Slot : (byte)255;

        public void OnSkill(PlaneController p, int i)
        {
            if (!Online) return;
            void Body(BinaryWriter w) { w.Write((byte)p.Slot); w.Write((byte)i); p.WriteAim(w); }
            if (IsClient) { if (p.IsPlayer) link.Send(0, Pack(Msg.Skill, Body), true); }
            else link.Broadcast(Pack(Msg.Skill, Body), true, Room[p.Slot].peer);
        }
        public void OnKill(PlaneController victim, PlaneController killer) { if (IsHost) link.Broadcast(Pack(Msg.Kill, w => { w.Write(Id(victim)); w.Write(Id(killer)); w.Write(victim.RespawnAt - Time.time); }), true); }
        public void OnEnd(Team winner, string reason) { if (IsHost) link.Broadcast(Pack(Msg.End, w => { w.Write((byte)winner); w.Write(reason); MatchManager.I.WriteWorld(w); }), true); }
        public void Bump() { if (IsClient) link.Send(0, Pack(Msg.Bump), true); }

        /// Số sát thương bay lên màn hình của người bắn và người trúng đạn ở máy khác.
        public void OnDamage(Damageable victim, PlaneController source, float amount)
        {
            if (!IsHost || amount < 1) return;
            if (source && Room[source.Slot].peer > 0) Pop(Room[source.Slot].peer, victim.Pos, amount);
            if (victim is PlaneController v && Room[v.Slot].peer > 0) Pop(Room[v.Slot].peer, v.Pos, -amount);
        }
        void Pop(int peer, Vector3 pos, float amount) => link.Send(peer, Pack(Msg.Pop, w => { w.Write(pos); w.Write(amount); }), false);

        // ---------------- Nhận gói ----------------
        static byte[] Pack(Msg m, Action<BinaryWriter> body = null)
        {
            using var s = new MemoryStream(256); using var w = new BinaryWriter(s);
            w.Write((byte)m); body?.Invoke(w); w.Flush();
            return s.ToArray();
        }

        void Receive(int from, byte[] data)
        {
            using var r = new BinaryReader(new MemoryStream(data));
            var m = (Msg)r.ReadByte();
            if (link.isHost) HostReceive(from, m, r); else ClientReceive(m, r);
        }

        void HostReceive(int from, Msg m, BinaryReader r)
        {
            int seat = Array.FindIndex(Room, s => s.peer == from);
            if (m == Msg.Hello)
            {
                if (seat >= 0) return;
                byte version = r.ReadByte(); string name = Clean(r.ReadString()); int plane = PlaneIndex(r.ReadByte()); int who = version == Version ? r.ReadInt32() : 0;
                if (version==Version && Phase!=ArenaPhase.Loading && TakeSeatBack(from, who)) return;
                string requested=version==Version?r.ReadString():"";
                // Xếp vào đội đang ít người hơn.
                int blue = Room.Take(Half).Count(s => s.Human), red = Room.Skip(Half).Count(s => s.Human);
                int free = Array.FindIndex(Room, blue <= red ? 0 : Half, s => !s.Human);
                if (free < 0) free = Array.FindIndex(Room, s => !s.Human);
                string no = version != Version ? "Hai máy đang dùng hai phiên bản game khác nhau. Hãy cập nhật game." : requested!=QueueKey || Picking ? "Phòng đã khóa." : InMatch ? "Phòng đang trong trận, chờ hết trận rồi vào lại." : free < 0 ? $"Phòng đã đủ {Seats} người." : null;
                if (no != null) { link.Send(from, Pack(Msg.Refuse, w => w.Write(no)), true); return; }
                Room[free].peer = from; Room[free].name = name; Room[free].plane = plane; Room[free].ready = false; Room[free].token = who;
                Sfx.PlayUI(Sfx.Click);
                if (Searching && Humans==Seats) BeginPicks();
                else SendRoom();
                return;
            }
            if (seat < 0) return;
            if (Phase==ArenaPhase.Loading)
            {
                if (m==Msg.Loaded && r.ReadInt32()==round) MarkLoaded(seat);
                return;
            }
            var mm = MatchManager.I;
            if (InMatch && mm && mm.Racing && m is Msg.RaceMe or Msg.RaceAct) { RaceHostReceive(from, seat, m, r); return; }
            var p = InMatch && mm && !mm.Racing && mm.Slots != null ? mm.Slots[seat] : null;
            switch (m)
            {
                case Msg.Pick: if (!InMatch && (!Arena.Active || (Picking && !Room[seat].ready))) { Room[seat].check++; Room[seat].ready=false; Room[seat].plane = PlaneIndex(r.ReadByte()); SendRoom(); } break;
                case Msg.Name: if (!InMatch) { Room[seat].name = Clean(r.ReadString()); SendRoom(); } break;
                case Msg.Swap: if (!InMatch && !Picking && !Searching) DoSwap(from); break;
                case Msg.LockPlane:
                    if (Picking && !Room[seat].ready && r.ReadInt32()==round)
                    {
                        var member=Room[seat];
                        member.plane=PlaneIndex(r.ReadByte());
                        string receipt=r.ReadString();
                        member.form=ReadForm(r,member.plane);
                        CheckReady(member,true,receipt);
                    }
                    break;
                case Msg.Ready:
                    if (InMatch || Picking || Searching) break;
                    bool ready = r.ReadBoolean();
                    if (Arena.Active) { Room[seat].ready=ready; SendRoom(); break; }
                    string proof = ready ? r.ReadString() : "";
                    Room[seat].form = ready ? ReadForm(r, Room[seat].plane) : 1;
                    CheckReady(Room[seat], ready, proof);
                    break;
                case Msg.Me: if (p) p.ReadMotion(r, true); break;
                case Msg.Bump: if (p) p.TakeDamage(p.maxHp * .04f, null); break;
                case Msg.Skill:
                    r.ReadByte(); int i = r.ReadByte();
                    if (!p || i>=4 || !p.CanCast(i) || p.CooldownLeft(i) > .15f) break;
                    p.ReadAim(r); p.UseSkill(i, true);
                    break;
            }
        }

        void ClientReceive(Msg m, BinaryReader r)
        {
            var mm = MatchManager.I;
            switch (m)
            {
                case Msg.Refuse:
                    if (Searching && !Joined) { DropCandidate(); return; }
                    Leave(r.ReadString()); return;
                case Msg.Launch:
                    if (Phase==ArenaPhase.Loading && r.ReadInt32()==round && localLoaded) ReleaseArena();
                    return;
                case Msg.Back: MySeat = r.ReadByte(); ReadRoom(r); Rejoining = false; heard = Time.unscaledTime; Debug.Log("Đã nối lại"); return;
                case Msg.EquipDenied: HUD.I.EquipDenied();return;
                case Msg.Room when Rejoining: // cuộc đua đã xong, cả phòng đang ở phòng chờ
                    Rejoining = InMatch = false; MySeat = r.ReadByte(); r.ReadBoolean(); ReadRoom(r); mm.Restart(false); return;
                case Msg.Room: MySeat = r.ReadByte(); InMatch = r.ReadBoolean() && InMatch; Busy = false; Status = ""; ReadRoom(r); return;
                case Msg.Start: MySeat = r.ReadByte(); ReadRoom(r); InMatch = true; heard = Time.unscaledTime + 10; mm.StartRoom(); return;
            }
            if (!InMatch || !mm || mm.Slots == null || Phase==ArenaPhase.Loading) return;
            if (mm.Racing && m != Msg.Feed) { RaceClientReceive(mm, m, r); return; }
            PlaneController At(int i) => i < Seats ? mm.Slots[i] : null;
            switch (m)
            {
                case Msg.World: if (mm.State == MatchState.Playing) mm.ReadWorld(r); break;
                case Msg.Skill: { var p = At(r.ReadByte()); int i = r.ReadByte(); if (i<4 && p && !p.IsPlayer) { p.ReadAim(r); p.UseSkill(i, true); } break; }
                case Msg.Kill: { var v = At(r.ReadByte()); var k = At(r.ReadByte()); if (v) v.NetDie(k, r.ReadSingle()); break; }
                case Msg.Pop:
                {
                    var pos = new Vector3(r.ReadSingle(), r.ReadSingle(), r.ReadSingle()); float a = r.ReadSingle();
                    HUD.I.Popup(pos, Mathf.RoundToInt(a).ToString(), a > 0 ? new Color(1, .9f, .35f) : new Color(1, .35f, .3f));
                    if (a < 0) CameraRig.Shake(.15f); else if (a>0) FlightOverlay.Hit();
                    break;
                }
                case Msg.End: { var w = (Team)r.ReadByte(); string why = r.ReadString(); mm.ReadWorld(r); mm.End(w, why, true); break; }
                case Msg.Feed: HUD.I.Feed(r.ReadString(), Color.white); break;
            }
        }
    }

    public static class NetIO
    {
        public static void Write(this BinaryWriter w, Vector3 v) { w.Write(v.x); w.Write(v.y); w.Write(v.z); }
        public static void Half(this BinaryWriter w, float f) => w.Write(Mathf.FloatToHalf(f));
        public static void Half(this BinaryWriter w, Vector3 v) { w.Half(v.x); w.Half(v.y); w.Half(v.z); }
        public static float Half(this BinaryReader r) { float f = Mathf.HalfToFloat(r.ReadUInt16()); return float.IsFinite(f) ? f : 0; }
        public static Vector3 Half3(this BinaryReader r) => new(r.Half(), r.Half(), r.Half());
        public static Vector3 Vec3(this BinaryReader r) { var v = new Vector3(r.ReadSingle(), r.ReadSingle(), r.ReadSingle()); return float.IsFinite(v.x + v.y + v.z) ? v : Vector3.zero; }
    }
}
