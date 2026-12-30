using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using Random = UnityEngine.Random;

namespace BayBay
{
    public enum MatchState { Menu, Playing, Paused, Ended, Loading }

    /// Vòng đời trận đấu: chọn máy bay -> đấu -> kết quả.
    [DefaultExecutionOrder(-100)]
    public partial class MatchManager : MonoBehaviour
    {
        public static MatchManager I;
        public static bool InFlight => I && I.State is MatchState.Playing or MatchState.Paused;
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

        /// Máy bay theo chỗ ngồi khi chơi chung; null khi chơi một mình.
        public PlaneController[] Slots { get; private set; }
        /// Chơi chung thì không dừng thời gian được, chỉ mở bảng lựa chọn.
        public bool MenuOpen { get; private set; }

        Crate[] crates; RepairKit[] kits;
        bool started, showroomVisible = true;
        float lostAt = -9;
        GameObject showroom;
        float showroomYaw = 150, showroomTilt, spinVel = -AutoSpin, heldAt = -9;
        bool dragging;
        const float AutoSpin = 26;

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
            ArenaGrid.NavigationY = ArenaGrid.MidY;
            ArenaGrid.Rows = 20;
            ArenaGrid.FloorY = ArenaGrid.LowY;
            ArenaGrid.CeilY = ArenaGrid.HighY;
            new ArenaGrid();
            // Xếp theo vị trí để mọi máy đánh số giống nhau.
            crates = FindObjectsByType<Crate>(FindObjectsSortMode.None).OrderBy(c => c.transform.position.x).ThenBy(c => c.transform.position.z).ToArray();
            kits = FindObjectsByType<RepairKit>(FindObjectsSortMode.None).OrderBy(c => c.transform.position.x).ThenBy(c => c.transform.position.z).ToArray();
            started = true;
            bool go = autoStart; autoStart = false;
            if (go && NetGame.Online && NetGame.I.InMatch) BuildRoom();
            else if (go && !NetGame.Online) StartMatch(Selected);
            else { MouseLock.Set(false); ShowPlane(Selected); }
        }

        void OnDestroy()
        {
            if (I != this) return;
            MouseLock.Set(false);
            I = null; ArenaGrid.I = null; Time.timeScale = 1;
        }

#if UNITY_WEBGL && !UNITY_EDITOR
        void OnApplicationFocus(bool focused)
        {
            if (!focused && State == MatchState.Playing && !MenuOpen)
                TogglePause();
        }
#else
        void OnApplicationFocus(bool focused)
        {
            if (State != MatchState.Playing || MenuOpen) return;
            MouseLock.Set(focused);
        }
#endif

        public void ShowPlane(int index, bool previewOnly=false)
        {
            if(!previewOnly) Selected = index;
            if (showroom) Destroy(showroom);
            showroom = Instantiate(config.planes[index].prefab.GetComponent<PlaneController>().visual.gameObject, CameraRig.ShowroomPos, Quaternion.identity);
            string id = config.planes[index].name;
            AircraftEvolution.Apply(showroom.transform, id, AircraftEvolution.Owned(id));
            ShowroomRadius = Reach(showroom);
            Fx.Tint(showroom.transform, Team.Blue, true);
            showroom.SetActive(showroomVisible);
        }

        public float ShowroomRadius { get; private set; } = 5;

        /// Điểm xa tâm nhất của mẫu máy bay, để camera chừa đủ chỗ khi xoay.
        static float Reach(GameObject model)
        {
            float far = 0; var center = model.transform.position;
            foreach (var f in model.GetComponentsInChildren<MeshFilter>())
            {
                if (!f.sharedMesh) continue;
                var b = f.sharedMesh.bounds;
                for (int i = 0; i < 8; i++)
                {
                    var corner = b.center + Vector3.Scale(b.extents, new Vector3((i & 1) * 2 - 1, (i & 2) - 1, (i & 4) / 2 - 1));
                    far = Mathf.Max(far, Vector3.Distance(center, f.transform.TransformPoint(corner)));
                }
            }
            return Mathf.Max(1, far);
        }

        public void SetShowroomVisible(bool on)
        {
            showroomVisible = on;
            if (showroom) showroom.SetActive(on);
        }

        public bool CanFly(int i,bool online=false)
        {
            if((uint)i>=config.planes.Length)return false;
            string id=config.planes[i].name;
            if(AuthClient.LoggedIn)return AuthClient.Owns(id);
            if(!online && !NetGame.I.Joined)return true;
            return Starter(id);
        }
        public static bool Starter(string id)
        {
            return System.Array.Exists(AircraftCatalogSync.ActiveItems,p=>p.id==id && p.poolTags!=null && System.Array.IndexOf(p.poolTags,"starter")>=0);
        }
        public void PrepareRoom()
        {
            if(CanFly(Selected,true))return;
            for(int i=0;i<config.planes.Length;i++)if(CanFly(i,true)){ShowPlane(i);return;}
        }

        public void StartMatch(int index)
        {
            if(!CanFly(index))return;
            if (ExpeditionRun.Stage != null && !NetGame.Online) { StartExpedition(index); return; }
            if (Mode != GameMode.Battle) { StartRace(index); return; }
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
                    p.Setup(t, spawns[i % spawns.Length].position, isPlayer ? NetGame.PlayerName : names[n++ % names.Length], isPlayer);
                    if (isPlayer) { Player = p; p.gameObject.AddComponent<PlayerInput>(); }
                    else p.gameObject.AddComponent<BotBrain>().lane = new Vector3(0, ArenaGrid.MidY, (i % 3 - 1) * 88);
                }
            }
            HUD.I.OnMatchStart();
            MouseLock.Set(true);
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
            var net=NetGame.I;
            if(!net.Joined || !CanFly(net.Room[net.MySeat].plane,true)){net.Leave("Phi cơ chưa mở khóa.");return;}
            if (Mode != GameMode.Battle) { BuildRaceRoom(); return; }
            SetupArena(net);
            if (showroom) Destroy(showroom);
            State = MatchState.Playing;
            var room = NetGame.I.Room; Slots = new PlaneController[room.Length];
            for (int i = 0; i < room.Length; i++)
            {
                int teamSize=room.Length/2;
                var t = i < teamSize ? Team.Blue : Team.Red; bool mine = i == NetGame.I.MySeat;
                var p = Slots[i] = Instantiate(config.planes[room[i].plane].prefab).GetComponent<PlaneController>();
                p.Slot = i;
                p.Setup(t, SeatSpawn(t,i % teamSize), room[i].name, mine, room[i].form);
                if (mine) { Player = p; p.gameObject.AddComponent<PlayerInput>(); }
                else if (NetGame.IsHost && !room[i].Human) AddBot(p, i);
                else p.MakeRemote();
            }
            HUD.I.OnMatchStart();
            ArenaBuilt();
        }

        static void AddBot(PlaneController p, int i) => p.gameObject.AddComponent<BotBrain>().lane = new Vector3(0, ArenaGrid.NavigationY, (i % 3 - 1) * 88);
        /// Người chơi rời trận: bot lái tiếp chiếc máy bay đó.
        public void HandToBot(int i) { if (Racing) { RaceManager.I.Racers[i].TakeOver(); return; } Slots[i].MakeLocal(); AddBot(Slots[i], i); }

        /// Đánh số mục tiêu để gửi qua mạng: máy bay 0-9, căn cứ 10-11, thùng từ 20.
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
            w.Write(Elapsed); w.Write(kills[0]); w.Write(kills[1]); w.Half(blueBase.Hp); w.Half(redBase.Hp);
            ulong c = 0; for (int i = 0; i < crates.Length; i++) if (crates[i].Alive) c |= 1ul << i;
            ulong k = 0; for (int i = 0; i < kits.Length; i++) if (kits[i].Ready) k |= 1ul << i;
            w.Write(c); w.Write(k);
            foreach (var p in Slots) { p.WriteState(w); p.WriteMotion(w); }
        }

        public void ReadWorld(BinaryReader r)
        {
            float t = r.ReadSingle(); if (Mathf.Abs(t - Elapsed) > .3f) Elapsed = t;
            kills[0] = r.ReadInt32(); kills[1] = r.ReadInt32();
            float blue=r.Half(), red=r.Half();
            if (!Deathmatch) { blueBase.NetSet(blue); redBase.NetSet(red); }
            ulong c = r.ReadUInt64(), k = r.ReadUInt64();
            for (int i = 0; i < crates.Length; i++) crates[i].NetSet((c >> i & 1) != 0);
            for (int i = 0; i < kits.Length; i++) kits[i].NetSet((k >> i & 1) != 0);
            foreach (var p in Slots) { p.ReadState(r); p.ReadMotion(r, false); }
        }

        void Update()
        {
            var k = Keyboard.current;
            bool flying = State == MatchState.Playing && !MenuOpen;
            if (flying && MouseLock.JustLost(Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame)) { TogglePause(); lostAt = Time.unscaledTime; }
            // Trên web, Esc vừa nhả chuột vừa có thể được gửi tới game: chỉ tính một lần.
            else if (k != null && k.escapeKey.wasPressedThisFrame && Time.unscaledTime > lostAt + .4f) TogglePause();
            if (State == MatchState.Menu && showroom && showroom.activeSelf) SpinShowroom();
            if (State != MatchState.Playing || Racing || ExpeditionRun.I || TrialFlight.Active) return;
            Elapsed += Time.deltaTime;
            CheckTimeResult();
        }

        /// Màn chọn máy bay: kéo chuột (hoặc ngón tay) để xoay; thả ra thì quay theo đà rồi trở lại tự xoay.
        void SpinShowroom()
        {
            var m = Pointer.current; float dt = Time.deltaTime;
            if (m != null && m.press.wasPressedThisFrame) dragging = !EventSystem.current || !EventSystem.current.IsPointerOverGameObject();
            if (m == null || !m.press.isPressed) dragging = false;
            if (dragging)
            {
                var d = m.delta.ReadValue() * (220f / Screen.height); // kéo hết chiều cao màn hình là 220 độ
                showroomYaw -= d.x; showroomTilt = Mathf.Clamp(showroomTilt + d.y, -80, 80);
                spinVel = Mathf.Lerp(spinVel, d.x / Mathf.Max(dt, .001f), 1 - Mathf.Exp(-14 * dt));
                heldAt = Time.time;
            }
            else
            {
                bool idle = Time.time > heldAt + 2.5f;
                spinVel = Mathf.Lerp(spinVel, idle ? -AutoSpin : 0, 1 - Mathf.Exp(-(idle ? 1.5f : 2.5f) * dt));
                showroomYaw -= Mathf.Clamp(spinVel, -500, 500) * dt;
                if (idle) showroomTilt = Mathf.Lerp(showroomTilt, 0, 1 - Mathf.Exp(-1.2f * dt));
            }
            // Đang được xem kỹ thì bớt chòng chành.
            sway = Mathf.MoveTowards(sway, Time.time > heldAt + 2.5f ? 1 : 0, dt * 2);
            var tilt = Quaternion.AngleAxis(showroomTilt, Camera.main.transform.right);
            showroom.transform.SetPositionAndRotation(CameraRig.ShowroomPos + Vector3.up * (Mathf.Sin(Time.time * 1.6f) * .3f),
                tilt * Quaternion.Euler(0, showroomYaw, Mathf.Sin(Time.time * 1.3f) * 10 * sway));
        }
        float sway = 1;

        public void OnPlaneKilled(PlaneController victim, PlaneController killer)
        {
            if (TrialFlight.Active) return;
            if (!NetGame.IsClient)
            {
                kills[victim.team == Team.Blue ? 1 : 0]++;
                if (killer) killer.Kills++;
            }
            if (ExpeditionRun.I) ExpeditionRun.I.OnKill(victim);
            Sfx.Kill(victim,killer);
            NetGame.I?.OnKill(victim, killer);
            HUD.I.Feed((killer ? killer.DisplayName : ExpeditionRun.I && victim.team == Team.Blue ? ExpeditionRun.I.Boss ? "Tàu mẹ" : "Địch" : "Căn cứ") + "  hạ  " + victim.DisplayName, GameConfig.TeamColor(victim.team == Team.Blue ? Team.Red : Team.Blue));
        }

        public void End(Team winner, string reason, bool fromHost = false)
        {
            if (State == MatchState.Ended || NetGame.IsClient && !fromHost) return;
            if (ExpeditionRun.I) { ExpeditionRun.I.Finish(false, reason); return; }
            MenuOpen = false;
            MouseLock.Set(false); State = MatchState.Ended; Winner = winner; EndReason = reason;
            NetGame.I?.OnEnd(winner, reason);
            bool win = Player && Player.team == winner;
            Sfx.PlayUI(win ? Sfx.Win : Sfx.Lose);
            HUD.I.OnMatchEnd(win);
        }

        public void TogglePause()
        {
            if (NetGame.Online) { if (State == MatchState.Playing) { MenuOpen = !MenuOpen; MouseLock.Set(!MenuOpen); } return; }
            if (State == MatchState.Playing) { State = MatchState.Paused; Time.timeScale = 0; MouseLock.Set(false); }
            else if (State == MatchState.Paused) { State = MatchState.Playing; Time.timeScale = 1; MouseLock.Set(true); }
        }

        public void Restart(bool samePlane)
        {
            if (TrialFlight.Active) { TrialFlight.ReturnToMaps = true; samePlane = false; }
            autoStart = samePlane; MouseLock.Set(false);
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }
    }
}
