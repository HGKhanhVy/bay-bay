using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Random = UnityEngine.Random;

namespace BayBay
{
    /// Một lượt vượt ải: dựng vùng trời, thả địch theo đợt, theo dõi mục tiêu, chốt thắng thua đúng một lần.
    public sealed class ExpeditionRun : MonoBehaviour
    {
        public static ExpeditionRun I;
        /// Ải và độ khó đang chọn. Khác null nghĩa là trận kế tiếp là Viễn chinh, kể cả sau khi tải lại sân.
        public static ExpStage Stage; public static int Stars = 1;
        public const float Radius = 370, MidY = 130, Floor = 48, Ceil = 215;

        public string Goal { get; private set; } = "";
        public string Alert { get; private set; } = "";
        public float Clock { get; private set; }
        public float TimeLeft => Mathf.Max(0, Stage.limit - Clock);
        public int Revives { get; private set; }
        public BossController Boss { get; private set; }
        /// Vòng tròn cần giữ (Chiếm cứ điểm); bán kính 0 là không có.
        public Vector4 Zone { get; private set; }
        public bool Loading { get; private set; }

        PlaneController player; Transform root; readonly List<PlaneController> foes = new(); readonly List<FoeTarget> marks = new();
        readonly List<Vector3> isles = new();
        Func<bool?> rule; bool closed; float nextSpawn, nextStorm, nextMeteor, nextJam, nextArmor, nextCall, alertUntil, burnAt;
        int spawned, killed, passed; float held;
        public int Kills => killed;
        public IEnumerable<FoeTarget> Marks => marks.Where(m => m && m.Alive && m.objective);

        float HpK => ExpCatalog.Hp(Stage, Stars); public float DmgK => ExpCatalog.Damage(Stage, Stars);
        int MaxAlive => 2 + Stars / 2 + (Stage.type == ExpType.Elite ? 1 : 0);
        bool Has(ExpMod m) => (Stage.mods & m) != 0;

        void Awake() { I = this; ArenaGrid.FloorY = Floor; ArenaGrid.CeilY = Ceil; }
        void OnDestroy() { if (I == this) I = null; ArenaGrid.FloorY = ArenaGrid.LowY; ArenaGrid.CeilY = ArenaGrid.HighY; }

        // ---------------- Dựng trận ----------------
        public void BuildArena()
        {
            root = BuildIslands(Stage.chapter * 31 + Stage.index, Stage.IsBoss, isles);
        }

        internal static void ClearBattleMap()
        {
            foreach (var n in new[] { "Map", "Bounds" }) { var g = GameObject.Find(n); if (g) g.SetActive(false); }
            var mm = MatchManager.I; mm.blueBase.gameObject.SetActive(false); mm.redBase.gameObject.SetActive(false);
        }

        internal static Transform BuildIslands(int seed, bool boss, List<Vector3> isles)
        {
            ClearBattleMap();
            var root = new GameObject("Expedition").transform; var cfg = MatchManager.I.config; var rnd = new System.Random(seed); float R(float a, float b) => a + (float)rnd.NextDouble() * (b - a);
            Material grass = RaceTrack.Colored(cfg, new Color(.33f, .62f, .3f), .05f), rock = RaceTrack.Colored(cfg, new Color(.5f, .4f, .46f), .04f), water = RaceTrack.Colored(cfg, new Color(.6f, .88f, 1), .7f);
            // Đảo bay quanh rìa, chừa khoảng trống giữa cho trận đánh; trận Boss thì chừa rộng hơn.
            int count = 7; float turn = R(0, 6.28f);
            for (int i = 0; i < count; i++)
            {
                float a = turn + i * Mathf.PI * 2 / count + R(-.15f, .15f), d = boss ? R(285, 330) : R(170, 290), r = R(24, 40); var p = new Vector3(Mathf.Cos(a) * d, R(72, 128), Mathf.Sin(a) * d);
                // Không chặn hành lang bay của tàu vận tải theo trục X.
                if (Mathf.Abs(p.z) < 75) p.z = p.z < 0 ? -95 : 95;
                isles.Add(p); ExpProps.Island(root, p, r, rnd.Next(999), grass, rock, water, true);
            }
            for (int i = 0; i < 12; i++) { float a = i * .52f + R(0, .3f), d = R(470, 780); ExpProps.Island(root, new Vector3(Mathf.Cos(a) * d, R(20, 170), Mathf.Sin(a) * d), R(40, 85), rnd.Next(999), grass, rock, water, false); }
            foreach (var (p, s) in new[] { (new Vector3(0, MidY, Radius + 20), new Vector3(900, 600, 30)), (new Vector3(0, MidY, -Radius - 20), new Vector3(900, 600, 30)), (new Vector3(Radius + 20, MidY, 0), new Vector3(30, 600, 900)), (new Vector3(-Radius - 20, MidY, 0), new Vector3(30, 600, 900)) })
            { var w = new GameObject("Wall") { layer = Damageable.ObstacleLayer }; w.transform.SetParent(root); w.transform.position = p; w.AddComponent<BoxCollider>().size = s; }
            Physics.SyncTransforms();
            return root;
        }

        public void Begin(PlaneController p)
        {
            player = p; Revives = ExpCatalog.Revives(Stage); int goal = ExpCatalog.Goal(Stage, Stars);
            nextStorm = nextMeteor = nextJam = 6; nextCall = 25; nextSpawn = 2.5f;
            switch (Stage.mission)
            {
                case Mission.Destroy: rule = () => Waves(goal, Mathf.Clamp(goal / 4, 2, 2 + Stars)); break;
                case Mission.Survive: rule = () => { Stream(MaxAlive + 1); Goal = $"Sống sót   {Mathf.CeilToInt(TimeLeft)} giây"; return TimeLeft <= 0 ? true : null; }; break;
                case Mission.MiniBoss: Leader(); break;
                case Mission.Escort: Convoy(); break;
                case Mission.Intercept: Raid(goal); break;
                case Mission.Defend: Fort(); break;
                case Mission.Demolish: Radars(goal); break;
                case Mission.Pursuit: Chase(); break;
                case Mission.Rescue: Siege(goal); break;
                case Mission.Capture: Hold(); break;
                case Mission.Boss: Mothership(); break;
            }
        }

        // ---------------- Địch ----------------
        static readonly string[] types = { "XichUng", "CuDem", "SaoBang", "Kite", "CaMap", "UngNhan" };
        static readonly string[] callsigns = { "Quạ Đỏ", "Kền Kền", "Bọ Cạp", "Rắn Lửa", "Sói Xám", "Ong Độc" };
        PlaneData TypeOf(string n) => MatchManager.I.config.planes.FirstOrDefault(d => d.name == n) ?? MatchManager.I.config.planes[0];

        Vector3 Around(float dist)
        {
            for (int i = 0; i < 24; i++)
            {
                float a = Random.value * 6.28f; var p = player.Pos + new Vector3(Mathf.Cos(a) * dist, 0, Mathf.Sin(a) * dist); p.y = Random.Range(Floor + 45, Ceil - 35);
                if (Damageable.Flat(p).magnitude < Radius - 45 && !Physics.CheckSphere(p, 22, Damageable.ObstacleMask)) return p;
            }
            return new Vector3(0, Ceil - 25, 0);
        }

        public PlaneController SpawnFoe(Vector3 pos, float hp = .36f, float dmg = .2f, float speed = .92f, Damageable prey = null, string model = null, string who = null, float scale = 1)
        {
            var d = TypeOf(model ?? types[Random.Range(0, Mathf.Min(types.Length, 2 + Stage.chapter))]);
            var p = Instantiate(d.prefab).GetComponent<PlaneController>(); p.Tune(hp * HpK, dmg * DmgK, speed, ExpCatalog.Rate(Stars));
            p.Setup(Team.Red, pos, who ?? callsigns[spawned % callsigns.Length], false); p.Face((player.Pos - pos).normalized);
            if (scale != 1) { p.transform.localScale = Vector3.one * scale; p.radius *= scale; }
            var b = p.gameObject.AddComponent<PilotBrain>(); b.prey = prey; b.skills = Stage.type == ExpType.Elite; b.aimError = .115f - .022f * Stars;
            if (Has(ExpMod.Armor)) p.Barricade(.3f, 12);
            foes.Add(p); HUD.I.TrackFoe(p); spawned++; Fx.Ring(pos, new Color(1, .4f, .2f), 12, .5f); return p;
        }
        int AliveFoes => foes.Count(f => f && f.Alive);

        bool? Waves(int goal, int size)
        {
            if (AliveFoes == 0 && spawned < goal && Clock > nextSpawn)
            {
                if (nextSpawn > 0 && spawned > 0 && nextSpawn < Clock - 3) { nextSpawn = Clock + 1.6f; return null; }
                int n = Mathf.Min(size, goal - spawned); for (int i = 0; i < n; i++) SpawnFoe(Around(Random.Range(170, 230)));
                Say($"Đợt địch {Mathf.CeilToInt((float)spawned / size)} / {Mathf.CeilToInt((float)goal / size)}"); nextSpawn = Clock;
            }
            Goal = $"Tiêu diệt phi cơ địch   {Mathf.Min(killed, goal)} / {goal}"; return killed >= goal ? true : null;
        }
        void Stream(int max, Damageable prey = null, float share = .6f)
        {
            if (Clock < nextSpawn || AliveFoes >= max) return;
            nextSpawn = Clock + 2.2f / ExpCatalog.Rate(Stars); SpawnFoe(prey ? Near(prey.Pos, 200) : Around(200), .32f, .17f, .92f, Random.value < share ? prey : null);
        }
        Vector3 Near(Vector3 c, float d) { for (int i = 0; i < 16; i++) { float a = Random.value * 6.28f; var p = c + new Vector3(Mathf.Cos(a) * d, Random.Range(0, 60), Mathf.Sin(a) * d); if (Damageable.Flat(p).magnitude < Radius - 40 && !Physics.CheckSphere(p, 20, Damageable.ObstacleMask)) return p; } return Around(d); }
        void Track(FoeTarget f) { marks.Add(f); }

        // ---------------- Nhiệm vụ ----------------
        void Leader()
        {
            var lead = SpawnFoe(new Vector3(170, MidY + 10, 0), 2, .28f, .72f, null, Stage.chapter % 2 == 0 ? "Anvil" : "ThietGiap", "Chỉ huy " + new[] { "Răng Sắt", "Song Đao", "Cổng Sắt", "Thiết Giáp", "Tay Phải" }[Stage.chapter - 1], 2.7f);
            float volley = 6; nextSpawn = 8;
            rule = () =>
            {
                Goal = $"Hạ {lead.DisplayName}   {Mathf.CeilToInt(100 * lead.Hp / lead.maxHp)}%"; if (!lead.Alive) return true;
                if (AliveFoes < 2 + Stars / 2) Stream(3);
                if (Clock > volley && player.Alive)
                {
                    volley = Clock + 9 / ExpCatalog.Rate(Stars); Say("Tên lửa đang khóa bạn!");
                    for (int i = 0; i < 2 + Stars; i++) HuntMissile.Launch(lead.Pos + Vector3.up * 5, (lead.Forward + Random.insideUnitSphere * .7f + Vector3.up * .5f).normalized, player, 45 * DmgK, 88, 1.15f);
                    Sfx.Play("Rocket", lead.Pos, .7f);
                }
                return null;
            };
        }

        void Convoy()
        {
            var ship = ExpProps.Transport(new Vector3(-250, MidY, 0), Vector3.right, Team.Blue, root, 5200, "Tàu vận tải"); Track(ship); float speed = 540 / (Stage.limit - 70);
            ship.tick = t => t.transform.position += Vector3.right * (speed * Time.deltaTime);
            rule = () =>
            {
                if (!ship || !ship.Alive) return Lose("Tàu vận tải bị bắn hạ");
                Stream(MaxAlive, ship); float k = Mathf.InverseLerp(-250, 290, ship.Pos.x); Goal = $"Tàu vận tải đi được {k * 100:0}%   •   còn {100 * ship.Hp / ship.maxHp:0}% máu"; return k >= 1 ? true : null;
            };
        }

        void Raid(int goal)
        {
            int sent = 0; float next = 3; float gap = (Stage.limit - 75) / goal;
            rule = () =>
            {
                if (sent < goal && Clock > next)
                {
                    next = Clock + gap; float z = new[] { 0, 45, -45 }[sent % 3]; sent++;
                    var s = ExpProps.Transport(new Vector3(310, MidY + (sent % 2) * 26 - 10, z), Vector3.left, Team.Red, root, 1100 * HpK, "Tàu tiếp tế"); Track(s);
                    s.tick = t => { t.transform.position += Vector3.left * (9.5f * Time.deltaTime); if (t.Pos.x < -310) { passed++; marks.Remove(t); Say("Một tàu đã lọt qua phòng tuyến!"); Destroy(t.gameObject); } };
                    s.onDeath = _ => held++; if (sent % 2 == 1) for (int i = 0; i < Mathf.Min(2, MaxAlive - AliveFoes); i++) SpawnFoe(s.Pos + new Vector3(-20, 10, i * 40 - 20), .3f, .17f);
                }
                Goal = $"Bắn hạ tàu tiếp tế   {held:0} / {goal}" + (passed > 0 ? $"   •   lọt {passed}" : "");
                return passed >= 2 ? Lose("Đoàn tàu vượt phòng tuyến") : held + passed >= goal ? true : null;
            };
        }

        void Fort()
        {
            var b = MatchManager.I.blueBase; b.gameObject.SetActive(true); b.transform.position = new Vector3(0, MidY - 6, 0); b.turretDamage = 40;
            rule = () => { Stream(MaxAlive + 1, b, .75f); Goal = $"Giữ căn cứ   {Mathf.CeilToInt(TimeLeft)} giây   •   {100 * b.Hp / b.maxHp:0}% máu"; return TimeLeft <= 0 ? true : null; };
        }

        void Radars(int goal)
        {
            for (int i = 0; i < goal; i++) { var r = ExpProps.Radar(isles[i % isles.Count] + new Vector3(0, 4, 0), root, 900 * HpK); r.onDeath = _ => { killed += 0; held++; Say("Đã phá một trạm radar"); }; Track(r); }
            rule = () => { Stream(MaxAlive); Goal = $"Phá trạm radar   {held:0} / {goal}"; return held >= goal ? true : null; };
        }

        void Chase()
        {
            var run = SpawnFoe(new Vector3(-70, MidY + 10, 30), 2.1f, .2f, 1.02f, null, "SaoBang", "Kẻ đào tẩu"); run.GetComponent<PilotBrain>().runner = true; run.Face(Vector3.right); nextSpawn = 14;
            rule = () => { if (!run.Alive) return true; Stream(1 + Stars); Goal = $"Hạ kẻ đào tẩu   {Mathf.CeilToInt(100 * run.Hp / run.maxHp)}%   •   {Vector3.Distance(run.Pos, player.Pos):0} m"; return null; };
        }

        void Siege(int goal)
        {
            var ally = ExpProps.Transport(new Vector3(110, MidY - 10, 0), Vector3.back, Team.Blue, root, 5600, "Tàu bị vây"); Track(ally); nextSpawn = 1;
            rule = () =>
            {
                if (!ally || !ally.Alive) return Lose("Tàu đồng minh đã bị bắn hạ");
                if (spawned < goal) Stream(Mathf.Min(MaxAlive + 1, goal - killed), ally, .7f);
                Goal = $"Phá vòng vây   {Mathf.Min(killed, goal)} / {goal}   •   tàu còn {100 * ally.Hp / ally.maxHp:0}%"; return killed >= goal ? true : null;
            };
        }

        void Hold()
        {
            Zone = new Vector4(0, MidY, 0, 62); Fx.Pulse(Zone, new Color(.3f, .8f, 1), 62, 1.2f); float pulse = 0;
            rule = () =>
            {
                Stream(MaxAlive); bool inside = player.Alive && Vector3.Distance(player.Pos, Zone) < Zone.w; if (inside) held += Time.deltaTime;
                if (Clock > pulse) { pulse = Clock + 1.6f; Fx.Ring(Zone, inside ? new Color(.35f, 1, .55f) : new Color(.3f, .7f, 1), Zone.w, 1.6f); }
                Goal = $"{(inside ? "Đang chiếm" : "Bay vào vùng trời được đánh dấu")}   {held:0} / {Stage.goal} giây"; return held >= Stage.goal ? true : null;
            };
        }

        void Mothership()
        {
            Loading = true; Goal = "Tàu mẹ đang tới...";
            Boss = new GameObject("Mothership").AddComponent<BossController>();
            Boss.Begin(this, player, Stage, Stars, HpK, DmgK, error => { Loading = false; if (error != null) Finish(false, error); else Say(ExpCatalog.Forms[Stage.chapter - 1].ToUpperInvariant() + " XUẤT HIỆN"); });
            rule = () => { if (Loading) { Clock = 0; return null; } Goal = Boss.Hint; return Boss.Done ? true : null; };
        }
        bool? Lose(string why) { Finish(false, why); return null; }

        // ---------------- Vòng lặp ----------------
        public void Say(string s) { Alert = s; alertUntil = Time.time + 2.6f; }

        void Update()
        {
            if (Time.time > alertUntil) Alert = "";
            if (closed || rule == null || !MatchManager.Playing) return;
            Clock += Time.deltaTime; foes.RemoveAll(f => !f); marks.RemoveAll(m => !m);
            var done = rule(); if (closed) return;
            if (done == true) { Finish(true, "Hoàn thành mục tiêu"); return; }
            if (!Loading && TimeLeft <= 0 && !(Boss && Boss.Dying)) { Finish(false, Stage.mission == Mission.Pursuit ? "Mục tiêu đã trốn thoát" : "Hết giờ"); return; }
            if (!Loading) Hazards();
        }

        void Hazards()
        {
            if (!player.Alive) return; float now = Clock;
            if (Has(ExpMod.Meteor) && now > nextMeteor)
            {
                nextMeteor = now + 5.5f / ExpCatalog.Rate(Stars);
                for (int i = 0; i < 3; i++) StartCoroutine(Strike(player.Pos + player.Velocity * 1.5f + Random.insideUnitSphere * (i == 0 ? 6 : 45), 15, 1.5f, 130 * DmgK, false));
            }
            if (Has(ExpMod.Storm) && now > nextStorm) { nextStorm = now + 7 / ExpCatalog.Rate(Stars); StartCoroutine(Strike(player.Pos + player.Velocity * 1.4f, 20, 1.4f, 70 * DmgK, true)); }
            if (Has(ExpMod.Jam) && now > nextJam) { nextJam = now + 16; player.Jam(3.5f); Say("Nhiễu radar: mất khóa mục tiêu"); }
            if (Has(ExpMod.Armor) && now > nextArmor) { nextArmor = now + 9; foreach (var f in foes) if (f && f.Alive) f.Barricade(.22f, 8); }
            if (Has(ExpMod.Reinforce) && now > nextCall && Stage.mission != Mission.Destroy) { nextCall = now + 28; Say("Địch gọi tiếp viện!"); for (int i = 0; i < 2 && AliveFoes < 5; i++) SpawnFoe(Around(210), .3f, .17f); }
            if (Has(ExpMod.Rage)) foreach (var f in foes) if (f && f.Alive && f.Hp < f.maxHp * .4f) f.Enrage();
            if (Has(ExpMod.NoFly) && Damageable.Flat(player.Pos).magnitude > 250 && Time.time > burnAt) { burnAt = Time.time + .5f; Say("Đang ở vùng cấm bay, quay vào trong!"); player.Strike(player.maxHp * .035f, null, Vector3.zero); }
        }

        /// Đánh dấu một vùng rồi mới nổ.
        public System.Collections.IEnumerator Strike(Vector3 p, float r, float wait, float damage, bool bolt)
        {
            p.y = Mathf.Clamp(p.y, Floor, Ceil); Fx.Warning(p, r, wait);
            yield return new WaitForSeconds(wait); if (!MatchManager.InFlight) yield break;
            if (bolt) { Fx.Beam(p + Vector3.up * 140, p, new Color(.75f, .8f, 1)); Fx.Flash(p, new Color(.8f, .85f, 1), 14); Sfx.Play("Thunder", p, .6f); if (player.Alive && Vector3.Distance(player.Pos, p) < r) player.Jam(2.5f); }
            else { Fx.Streak(p + Vector3.up * 60, Vector3.down * 90, new Color(1, .6f, .3f), 2, .5f); Fx.Explosion(p, 3); }
            Damageable.Explode(p, r, damage, Team.Red, null);
        }

        public void OnKill(PlaneController victim)
        {
            if (victim == player)
            {
                if (Revives <= 0) { player.HoldRespawn(float.MaxValue); Finish(false, "Hết lượt hồi sinh"); return; }
                Revives--; player.HoldRespawn(Time.time + 4); return;
            }
            victim.HoldRespawn(float.MaxValue); killed++; Destroy(victim.gameObject, 1.5f);
        }

        public void Finish(bool win, string reason)
        {
            if (closed) return; closed = true; StopAllCoroutines(); MatchManager.I.EndExpedition(win, reason);
        }
    }

    public partial class MatchManager
    {
        /// Kết quả ải vừa xong, cho màn tổng kết.
        public static (bool win, int before, int after) ExpResult { get; private set; }

        void StartExpedition(int index)
        {
            var s = ExpeditionRun.Stage; Selected = index;
            if (s.IsRace) { StartRace(index); return; }
            if (showroom) Destroy(showroom);
            State = MatchState.Playing;
            var run = new GameObject("ExpeditionRun").AddComponent<ExpeditionRun>(); run.BuildArena();
            Player = Instantiate(config.planes[index].prefab).GetComponent<PlaneController>();
            var at = s.mission is Mission.Defend or Mission.Escort ? new Vector3(-215, ExpeditionRun.MidY + 14, 34) : new Vector3(-215, ExpeditionRun.MidY, 0);
            Player.Setup(Team.Blue, at, NetGame.PlayerName, true); Player.gameObject.AddComponent<PlayerInput>();
            HUD.I.OnExpeditionStart(run); run.Begin(Player); MouseLock.Set(true);
        }

        public void EndExpedition(bool win, string reason)
        {
            if (State == MatchState.Ended) return;
            var s = ExpeditionRun.Stage; int before = ExpProgress.Best(s); if (win) ExpProgress.Record(s, ExpeditionRun.Stars);
            ExpResult = (win, before, ExpProgress.Best(s));
            MenuOpen = false; Time.timeScale = 1; MouseLock.Set(false); State = MatchState.Ended; Winner = win ? Team.Blue : Team.Red; EndReason = reason;
            Sfx.PlayUI(win ? Sfx.Win : Sfx.Lose); HUD.I.OnExpeditionEnd();
        }
    }

    public partial class PlaneController
    {
        /// Đổi chỉ số riêng cho PvE trên bản sao, không đụng dữ liệu PvP. Gọi trước Setup.
        public void Tune(float hp, float dmg, float speedK, float rate)
        {
            var source = data; data = runtimeData = Instantiate(source); data.name = source.name;
            data.maxHp *= hp; data.damage *= dmg; data.speed *= speedK; data.fireInterval /= rate; maxHp = data.maxHp;
        }
        public void Face(Vector3 dir) { heading = Mathf.Atan2(dir.x, dir.z) * Mathf.Rad2Deg; protectUntil = 0; rb.linearVelocity = Forward * speed; }
        public void HoldRespawn(float at) => RespawnAt = at;
        public void Jam(float t) => jamEnd = Mathf.Max(jamEnd, Time.time + t);
        public void Barricade(float share, float t) => BarrierFor(maxHp * share, t);
        public void Enrage() { speedEnd = burstEnd = Time.time + .5f; }
        public void Shove(Vector3 dir, float t) { push = dir.normalized; pushTime = t; }
    }
}
