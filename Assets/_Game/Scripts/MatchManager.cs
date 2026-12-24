using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using Random = UnityEngine.Random;

namespace BayBay
{
    public enum MatchState { Menu, Playing, Paused, Ended }

    /// Vòng đời trận đấu: chọn máy bay -> đấu -> kết quả.
    [DefaultExecutionOrder(-100)]
    public class MatchManager : MonoBehaviour
    {
        public static MatchManager I;
        public static bool Playing => I && I.State == MatchState.Playing;
        static bool autoStart;
        public static int Selected;

        public GameConfig config;
        public BaseCore blueBase, redBase;
        public Transform[] blueSpawns, redSpawns;

        public MatchState State { get; private set; }
        public PlaneController Player { get; private set; }
        public float Elapsed { get; private set; }
        public float TimeLeft => Mathf.Max(0, config.matchSeconds - Elapsed);
        public Team Winner { get; private set; }
        public string EndReason { get; private set; }
        public readonly int[] kills = new int[2];

        /// Sáu máy bay theo chỗ ngồi khi chơi chung; null khi chơi một mình.
        public PlaneController[] Slots { get; private set; }
        /// Chơi chung thì không dừng thời gian được, chỉ mở bảng lựa chọn.
        public bool MenuOpen { get; private set; }

        Crate[] crates; RepairKit[] kits;
        bool started;
        GameObject showroom;
        float showroomYaw = 150;

        public BaseCore BaseOf(Team t) => t == Team.Blue ? blueBase : redBase;

        void Awake()
        {
            I = this;
            Time.timeScale = 1;
            Projectile.ResetPools();
            Physics.IgnoreLayerCollision(Damageable.PlaneLayer, Damageable.PlaneLayer);
            Fx.Init(config, transform);
            Sfx.Init(gameObject);
        }

        void Start()
        {
            new ArenaGrid();
            // Xếp theo vị trí để mọi máy đánh số giống nhau.
            crates = FindObjectsByType<Crate>(FindObjectsSortMode.None).OrderBy(c => c.transform.position.x).ThenBy(c => c.transform.position.z).ToArray();
            kits = FindObjectsByType<RepairKit>(FindObjectsSortMode.None).OrderBy(c => c.transform.position.x).ThenBy(c => c.transform.position.z).ToArray();
            started = true;
            bool go = autoStart; autoStart = false;
            if (go && NetGame.Online && NetGame.I.InMatch) BuildRoom();
            else if (go && !NetGame.Online) StartMatch(Selected);
            else ShowPlane(Selected);
        }

        void OnDestroy() { if (I == this) { I = null; ArenaGrid.I = null; } Time.timeScale = 1; }

        public void ShowPlane(int index)
        {
            Selected = index;
            if (showroom) Destroy(showroom);
            showroom = Instantiate(config.planes[index].prefab.GetComponent<PlaneController>().visual.gameObject, CameraRig.ShowroomPos, Quaternion.identity);
            Fx.Tint(showroom.transform, Team.Blue, true);
        }

        public void StartMatch(int index)
        {
            Selected = index;
            if (showroom) Destroy(showroom);
            State = MatchState.Playing;
            string[] names = { "Én Xanh", "Hải Âu", "Cú Mèo", "Đại Bàng", "Chim Sẻ", "Bồ Câu", "Diều Hâu", "Họa Mi", "Sếu Đỏ" };
            int n = 0;
            foreach (Team t in new[] { Team.Blue, Team.Red })
            {
                var pool = Enumerable.Range(0, config.planes.Length).OrderBy(_ => Random.value).ToList();
                if (t == Team.Blue) { pool.Remove(index); pool.Insert(0, index); }
                var spawns = t == Team.Blue ? blueSpawns : redSpawns;
                for (int i = 0; i < config.teamSize; i++)
                {
                    bool isPlayer = t == Team.Blue && i == 0;
                    var data = config.planes[pool[i % pool.Count]];
                    var p = Instantiate(data.prefab).GetComponent<PlaneController>();
                    p.Setup(t, spawns[i % spawns.Length].position, isPlayer ? "Bạn" : names[n++ % names.Length], isPlayer);
                    if (isPlayer) { Player = p; p.gameObject.AddComponent<PlayerInput>(); }
                    else p.gameObject.AddComponent<BotBrain>().lane = new Vector3(0, ArenaGrid.MidY, (i % 3 - 1) * 88);
                }
            }
            HUD.I.OnMatchStart();
            Cursor.visible = false;
        }

        // ---------------- Chơi chung ----------------
        /// Vào trận theo danh sách phòng; đang ở màn kết quả thì tải lại sân trước.
        public void StartRoom()
        {
            if (started && State == MatchState.Menu) BuildRoom();
            else if (!started) autoStart = true;
            else Restart(true);
        }

        void BuildRoom()
        {
            if (showroom) Destroy(showroom);
            State = MatchState.Playing;
            var room = NetGame.I.Room; Slots = new PlaneController[room.Length];
            for (int i = 0; i < room.Length; i++)
            {
                var t = i < 3 ? Team.Blue : Team.Red; bool mine = i == NetGame.I.MySeat;
                var p = Slots[i] = Instantiate(config.planes[room[i].plane].prefab).GetComponent<PlaneController>();
                p.Slot = i;
                p.Setup(t, (t == Team.Blue ? blueSpawns : redSpawns)[i % 3].position, room[i].name, mine);
                if (mine) { Player = p; p.gameObject.AddComponent<PlayerInput>(); }
                else if (NetGame.IsHost && !room[i].Human) AddBot(p, i);
                else p.MakeRemote();
            }
            HUD.I.OnMatchStart();
            Cursor.visible = false;
        }

        static void AddBot(PlaneController p, int i) => p.gameObject.AddComponent<BotBrain>().lane = new Vector3(0, ArenaGrid.MidY, (i % 3 - 1) * 88);
        /// Người chơi rời trận: bot lái tiếp chiếc máy bay đó.
        public void HandToBot(int i) { Slots[i].MakeLocal(); AddBot(Slots[i], i); }

        /// Đánh số mục tiêu để gửi qua mạng: máy bay 0-5, căn cứ 10-11, thùng từ 20.
        public byte IdOf(Damageable d)
        {
            if (!d) return 255;
            if (d is PlaneController p) return (byte)p.Slot;
            if (d is BaseCore) return (byte)(d == blueBase ? 10 : 11);
            int i = Array.IndexOf(crates, d); return i < 0 ? (byte)255 : (byte)(20 + i);
        }
        public Damageable ById(byte id)
        {
            if (Slots != null && id < Slots.Length) return Slots[id];
            if (id == 10) return blueBase;
            if (id == 11) return redBase;
            return id >= 20 && id - 20 < crates.Length ? crates[id - 20] : null;
        }

        public void WriteWorld(BinaryWriter w)
        {
            w.Write(Elapsed); w.Half(blueBase.Hp); w.Half(redBase.Hp);
            ulong c = 0; for (int i = 0; i < crates.Length; i++) if (crates[i].Alive) c |= 1ul << i;
            ulong k = 0; for (int i = 0; i < kits.Length; i++) if (kits[i].Ready) k |= 1ul << i;
            w.Write(c); w.Write(k);
            foreach (var p in Slots) { p.WriteState(w); p.WriteMotion(w); }
        }

        public void ReadWorld(BinaryReader r)
        {
            float t = r.ReadSingle(); if (Mathf.Abs(t - Elapsed) > .3f) Elapsed = t;
            blueBase.NetSet(r.Half()); redBase.NetSet(r.Half());
            ulong c = r.ReadUInt64(), k = r.ReadUInt64();
            for (int i = 0; i < crates.Length; i++) crates[i].NetSet((c >> i & 1) != 0);
            for (int i = 0; i < kits.Length; i++) kits[i].NetSet((k >> i & 1) != 0);
            foreach (var p in Slots) { p.ReadState(r); p.ReadMotion(r, false); }
        }

        void Update()
        {
            var k = Keyboard.current;
            if (k != null && k.escapeKey.wasPressedThisFrame) TogglePause();
            if (State == MatchState.Menu && showroom)
                showroom.transform.SetPositionAndRotation(CameraRig.ShowroomPos + Vector3.up * (Mathf.Sin(Time.time * 1.6f) * .3f),
                    Quaternion.Euler(0, showroomYaw += 26 * Time.deltaTime, Mathf.Sin(Time.time * 1.3f) * 10));
            if (State != MatchState.Playing) return;
            Elapsed += Time.deltaTime;
            if (TimeLeft > 0) return;
            float b = blueBase.Hp / blueBase.maxHp, r = redBase.Hp / redBase.maxHp;
            bool blue = Mathf.Abs(b - r) > .001f ? b > r : kills[0] >= kills[1];
            End(blue ? Team.Blue : Team.Red, "Hết giờ");
        }

        public void OnPlaneKilled(PlaneController victim, PlaneController killer)
        {
            kills[victim.team == Team.Blue ? 1 : 0]++;
            if (killer) killer.Kills++;
            NetGame.I?.OnKill(victim, killer);
            HUD.I.Feed((killer ? killer.DisplayName : "Căn cứ") + "  hạ  " + victim.DisplayName, GameConfig.TeamColor(victim.team == Team.Blue ? Team.Red : Team.Blue));
        }

        public void End(Team winner, string reason, bool fromHost = false)
        {
            if (State == MatchState.Ended || NetGame.IsClient && !fromHost) return;
            MenuOpen = false;
            Cursor.visible = true; State = MatchState.Ended; Winner = winner; EndReason = reason;
            NetGame.I?.OnEnd(winner, reason);
            bool win = Player && Player.team == winner;
            Sfx.PlayUI(win ? Sfx.Win : Sfx.Lose);
            HUD.I.OnMatchEnd(win);
        }

        public void TogglePause()
        {
            if (NetGame.Online) { if (State == MatchState.Playing) { MenuOpen = !MenuOpen; Cursor.visible = MenuOpen; } return; }
            if (State == MatchState.Playing) { State = MatchState.Paused; Time.timeScale = 0; Cursor.visible = true; }
            else if (State == MatchState.Paused) { State = MatchState.Playing; Time.timeScale = 1; Cursor.visible = false; }
        }

        public void Restart(bool samePlane)
        {
            autoStart = samePlane; Cursor.visible = true;
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }
    }
}
