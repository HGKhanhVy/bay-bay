using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace BayBay
{
    /// Luật PvE đặt trên cuộc đua sẵn có: vẫn cách bay, drift, N2O và đạo cụ của RaceManager, chỉ thay điều kiện thắng.
    [DefaultExecutionOrder(-40)]
    public sealed class ExpeditionRace : MonoBehaviour
    {
        public static ExpeditionRace I;
        public string Goal { get; private set; } = "";
        public string Alert { get; private set; } = "";
        public float Limit { get; private set; }
        static ExpStage Stage => ExpeditionRun.Stage;
        static int Stars => ExpeditionRun.Stars;

        /// Số tay đua lúc xuất phát theo nhiệm vụ.
        public static int Field => Stage == null || Stage.mission is Mission.RaceWin or Mission.RaceItems or Mission.RaceSurvive ? 6 : Stage.mission == Mission.RaceChase ? 2 : 1;
        /// Bot nhanh hay chậm theo độ khó và chương.
        public static float BotPace => !I ? 1 : (Stage.mission == Mission.RaceChase ? new[] { .86f, .9f, .94f } : new[] { .93f, .97f, 1.01f })[Stars - 1] + (Stage.chapter - 1) * .004f;

        RaceManager rm; Racer me; int goal; int count; bool closed, wasDrift; float driftAt, alertUntil, front, nextFx;
        class Orb { public Transform t; public float s, lat, back; }
        class Gate { public Transform t; public float s, gap, sway, phase; public bool done; public Transform l, r; }
        readonly List<Orb> orbs = new(); readonly List<Gate> gates = new(); readonly HashSet<Racer> outs = new();
        float nextCut, lead; int cuts; Transform wall;
        // Tàu mẹ
        BossLoader loader; Transform boss; float bossS, bossSpeed, nextShot; int engines = 3, power; const int Need = 5;
        public string BossText => boss ? $"ĐỘNG CƠ {engines}/3   •   NẠP {power}/{Need}" : "";
        public float BossGap => boss ? bossS - me.total : 0;

        void Awake() => I = this;
        void OnDestroy() { if (I == this) I = null; loader?.Dispose(); }
        public bool Out(Racer r) => outs.Contains(r);
        void Say(string s) { Alert = s; alertUntil = Time.time + 2.4f; }

        public void Begin()
        {
            rm = RaceManager.I; me = rm.Me; goal = ExpCatalog.Goal(Stage, Stars); var cfg = MatchManager.I.config; float all = rm.Track.Length * RaceManager.Laps, par = all / me.top;
            switch (Stage.mission)
            {
                case Mission.RaceTime: Limit = par * new[] { 1.32f, 1.2f, 1.11f }[Stars - 1]; break;
                case Mission.RaceGates: Limit = par * 1.6f; BuildGates(); break;
                case Mission.RaceDrift: Limit = par * 1.7f; break;
                case Mission.RaceEnergy: Limit = par * 1.6f; BuildOrbs(goal + 14 - Stars * 3); break;
                case Mission.RaceSurvive: nextCut = rm.Track.Length * .6f; break;
                case Mission.RaceChase: var o = rm.Racers.First(r => r != me); o.total += 240; break;
                case Mission.RaceEscape: front = -170; wall = RaceTrack.Cube(null, Vector3.zero, new Vector3(RaceTrack.Half * 2 + 6, 46, 5), RaceTrack.Colored(cfg, new Color(1, .16f, .1f), 1.5f)).transform; break;
                case Mission.RaceBoss: Limit = par * new[] { 1.55f, 1.4f, 1.28f }[Stars - 1]; BuildOrbs(44); StartCoroutine(Summon()); break;
            }
        }

        // ---------------- Vật thể trên đường ----------------
        void BuildOrbs(int n)
        {
            var mat = RaceTrack.Colored(MatchManager.I.config, new Color(.25f, 1, .85f), 2); float len = rm.Track.Length;
            for (int i = 0; i < n; i++) { float s = (i + 1.5f) * len / (n + 1), lat = Mathf.Sin(i * 1.9f) * 13; var t = RaceTrack.Cube(transform, rm.Track.Point(s, lat), Vector3.one * 3.2f, mat, PrimitiveType.Sphere).transform; orbs.Add(new Orb { t = t, s = s, lat = lat }); }
        }
        void TakeOrbs()
        {
            foreach (var o in orbs)
            {
                bool on = Time.time >= o.back; if (o.t.gameObject.activeSelf != on) o.t.gameObject.SetActive(on); if (!on) continue;
                o.t.localScale = Vector3.one * (3.2f + Mathf.Sin(Time.time * 5 + o.s) * .4f); if (Mathf.Abs(Along(me.total, o.s)) > 6 || Mathf.Abs(me.lat - o.lat) > 6) continue;
                o.back = Time.time + 9; count++; Fx.Spark(o.t.position, new Color(.3f, 1, .85f), 12, 9); Sfx.PlayUI("Pickup", .5f);
                if (Stage.mission == Mission.RaceBoss && ++power >= Need && engines > 0 && boss) { power = 0; StartCoroutine(Hit()); }
            }
        }

        void BuildGates()
        {
            var cfg = MatchManager.I.config; int n = 7 + Stage.chapter; var red = RaceTrack.Colored(cfg, new Color(1, .12f, .1f), 2);
            for (int i = 0; i < n; i++)
            {
                float s = (i + 1) * rm.Track.Length / (n + 1); var g = new GameObject("LaserGate").transform; g.SetParent(transform); g.SetPositionAndRotation(rm.Track.Point(s, 0), Quaternion.Euler(0, rm.Track.Yaw(s), 0));
                var gate = new Gate { t = g, s = s, gap = 17 - Stars * 1.8f, sway = 4 + Stage.chapter + Stars, phase = i * 1.7f };
                Transform Side() { var h = new GameObject("Side").transform; h.SetParent(g, false); for (int k = 0; k < 4; k++) RaceTrack.Cube(h, new Vector3(0, k * 4.5f - 5, 0), new Vector3(1, .7f, .7f), red); return h; }
                gate.l = Side(); gate.r = Side(); gates.Add(gate);
            }
        }
        void MoveGates()
        {
            foreach (var g in gates)
            {
                float mid = Mathf.Sin(Time.time * .8f + g.phase) * g.sway, a = mid - g.gap / 2, b = mid + g.gap / 2;
                g.l.localPosition = new Vector3((a - RaceTrack.Half) / 2, 0, 0); g.l.localScale = new Vector3(a + RaceTrack.Half, 1, 1); g.r.localPosition = new Vector3((b + RaceTrack.Half) / 2, 0, 0); g.r.localScale = new Vector3(RaceTrack.Half - b, 1, 1);
                float d = Along(me.total, g.s); if (d < -20) g.done = false; if (g.done || Mathf.Abs(d) > 3) continue; g.done = true;
                if (me.lat > a && me.lat < b || me.Cloaked) { Fx.Ring(me.Pos, new Color(.3f, 1, .6f), 9, .3f); continue; }
                count++; me.Spin(.9f); Fx.Explosion(me.Pos, 1.2f); Say("Chạm cổng laser!");
            }
        }
        float Along(float a, float b) => Mathf.Repeat(a - b + rm.Track.Length / 2, rm.Track.Length) - rm.Track.Length / 2;

        // ---------------- Luật ----------------
        void Update()
        {
            if (Time.time > alertUntil) Alert = "";
            if (closed || me == null || !MatchManager.Playing) return;
            float dt = Time.deltaTime, c = Mathf.Max(0, rm.Clock); bool home = me.Finished; TakeOrbs(); MoveGates();
            string left = Limit > 0 ? $"   •   còn {Mathf.CeilToInt(Mathf.Max(0, Limit - c))} giây" : "";
            switch (Stage.mission)
            {
                case Mission.RaceWin: Goal = "Về đích ở hạng 1"; if (home) End(me.rank == 1, $"Về đích hạng {me.rank}"); else if (rm.Racers.Any(r => r.Finished)) End(false, "Đối thủ đã về đích trước"); break;
                case Mission.RaceItems: Goal = goal == 1 ? "Về đích ở hạng 1" : $"Về đích trong top {goal}"; if (home) End(me.rank <= goal, $"Về đích hạng {me.rank}"); else if (rm.Racers.Count(r => r.Finished) >= goal) End(false, "Đối thủ đã chiếm hết hạng thắng"); break;
                case Mission.RaceTime: Goal = "Về đích trước hạn" + left; if (home) End(true, "Về đích kịp giờ"); break;
                case Mission.RaceGates: Goal = $"Chạm laser {count} / {goal}" + left; if (count >= goal) End(false, "Chạm cổng laser quá nhiều"); else if (home) End(true, $"Vượt mê cung, chạm {count} lần"); break;
                case Mission.RaceEnergy: Goal = $"Năng lượng {count} / {goal}" + left; if (count >= goal) End(true, "Thu đủ năng lượng"); else if (home) End(false, "Về đích khi chưa đủ năng lượng"); break;
                case Mission.RaceDrift: Drifts(); Goal = $"Drift thành công {count} / {goal}" + left; if (count >= goal) End(true, "Drift điêu luyện"); else if (home) End(false, "Về đích khi chưa đủ số lần drift"); break;
                case Mission.RaceChase: var o = rm.Racers.First(r => r != me); Goal = $"Bắt kịp mục tiêu   •   cách {Mathf.Max(0, o.total - me.total):0} m"; if (me.total >= o.total && rm.Clock > 1) End(true, "Đã bắt kịp mục tiêu"); else if (o.Finished) End(false, "Mục tiêu đã chạy thoát"); break;
                case Mission.RaceSurvive: Survive(home); break;
                case Mission.RaceEscape: Escape(dt, home); break;
                case Mission.RaceBoss: Mothership(dt, home); Goal = (engines > 0 ? $"Nhặt năng lượng phá động cơ   •   còn {engines}" : "Động cơ đã tắt, vượt qua tàu mẹ!") + left; break;
            }
            if (!closed && Limit > 0 && c > Limit) End(false, "Hết giờ");
        }

        /// Tính một lần drift khi giữ trượt đủ 0,8 giây rồi thả ra.
        void Drifts()
        {
            if (me.Drifting && !wasDrift) driftAt = Time.time;
            if (!me.Drifting && wasDrift && Time.time - driftAt > .8f && !me.Spinning) { count++; Sfx.PlayUI("Pickup", .6f); Say($"DRIFT ĐẸP   {count}/{goal}"); }
            wasDrift = me.Drifting;
        }

        void Survive(bool home)
        {
            var alive = rm.Racers.Where(r => !outs.Contains(r)).OrderBy(r => r.total).ToList(); float first = alive[^1].total;
            Goal = $"Trạm loại {Mathf.Min(cuts + 1, 5)} / 5   •   còn {Mathf.Max(0, nextCut - first):0} m   •   còn {alive.Count} tay đua";
            if (home) { End(true, "Trụ lại tới vạch đích"); return; }
            if (first < nextCut) return;
            cuts++; nextCut += rm.Track.Length * .3f; var last = alive[0]; if (last == me) { End(false, "Bay chót khi qua trạm loại"); return; }
            outs.Add(last); last.parked = true; Fx.Explosion(last.Pos, 2); last.plane.gameObject.SetActive(false); last.total = -9999 + cuts; Say(last.plane.DisplayName + " bị loại"); if (alive.Count <= 2) End(true, "Người sống sót cuối cùng");
        }

        void Escape(float dt, bool home)
        {
            if (rm.Clock > 0) front += (me.top * new[] { .82f, .88f, .93f }[Stars - 1] + Mathf.Max(0, me.total - front - 190) * .25f) * dt;
            wall.SetPositionAndRotation(rm.Track.Point(front, 0, 8), Quaternion.Euler(0, rm.Track.Yaw(front), 0)); float gap = me.total - front;
            if (Time.time > nextFx) { nextFx = Time.time + .16f; Fx.Explosion(rm.Track.Point(front + 4, Random.Range(-22f, 22f), Random.Range(-4f, 14f)), 2.2f); }
            Goal = $"Vùng sụp đổ cách bạn {Mathf.Max(0, gap):0} m"; if (gap < 70) Say("NÓ ĐANG ĐUỔI KỊP!");
            if (home) End(true, "Thoát khỏi vùng trời sụp đổ"); else if (gap < 3) End(false, "Bị vùng sụp đổ nuốt chửng");
        }

        // ---------------- Tàu mẹ trên đường đua ----------------
        IEnumerator Summon()
        {
            loader = new BossLoader(); yield return loader.Load("Goliath", null); if (!loader.Ok) { End(false, "Không tải được mô hình tàu mẹ"); yield break; }
            boss = Instantiate(loader.Source).transform; boss.name = "Goliath"; foreach (var r in boss.GetComponentsInChildren<Renderer>()) { r.sharedMaterial = loader.Skin; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; }
            var hold = new GameObject("RaceBoss").transform; boss.SetParent(hold, false); boss.gameObject.AddComponent<BossMotion>(); hold.localScale = Vector3.one * .42f; boss = hold; bossS = 190; bossSpeed = me.top; nextShot = 7;
        }

        void Mothership(float dt, bool home)
        {
            if (!boss) return;
            // Còn động cơ thì tàu mẹ giữ khoảng cách trong tầm nhìn phía trước; mỗi động cơ hỏng thì gần thêm.
            float want = engines > 0 ? me.speed + Mathf.Clamp((95 + engines * 22 - (bossS - me.total)) * .6f, -45, 30) : me.top * .55f;
            if (rm.Clock > 0) { bossSpeed = Mathf.MoveTowards(bossSpeed, want, 22 * dt); bossS += bossSpeed * dt; }
            boss.position = Vector3.Lerp(boss.position, rm.Track.Point(bossS, 0, 25), 1 - Mathf.Exp(-5 * dt)); boss.rotation = Quaternion.Slerp(boss.rotation, Quaternion.Euler(0, rm.Track.Yaw(bossS), 0), 1 - Mathf.Exp(-3 * dt));
            if (engines < 3 && Random.value < dt * 12) Fx.Smoke(boss.position + Random.insideUnitSphere * 8, new Color(.12f, .1f, .13f, .6f), 1, 4);
            if (engines <= 0 && me.total > bossS + 12) { End(true, "Đã vượt qua tàu mẹ"); return; }
            if (home) { End(false, "Về đích khi chưa vượt được tàu mẹ"); return; }
            if (rm.Clock < nextShot || bossS - me.total > 420) return;
            nextShot = rm.Clock + 4.6f / ExpCatalog.Rate(Stars) - Stage.chapter * .2f; StartCoroutine(Bomb(Mathf.Clamp(me.lat, -16, 16))); if (Stars >= 2) StartCoroutine(Bomb(Mathf.Clamp(me.lat + (Random.value < .5f ? -15 : 15), -18, 18)));
        }
        /// Tên lửa của tàu mẹ rơi xuống làn người chơi đang bay, có vòng đỏ báo trước.
        IEnumerator Bomb(float lat)
        {
            const float wait = 1.5f; float s = me.total + me.speed * wait + 6; var p = rm.Track.Point(s, lat); Fx.Warning(p, 10, wait); if (boss) Fx.Streak(boss.position, (p - boss.position) / wait, new Color(1, .6f, .2f), 2.4f, wait); Sfx.Play("Rocket", me.Pos, .4f);
            yield return new WaitForSeconds(wait); if (!MatchManager.InFlight) yield break; Fx.Explosion(p, 2.4f);
            if (Mathf.Abs(Along(me.total, s)) < 13 && Mathf.Abs(me.lat - lat) < 9 && !me.Cloaked && me.Spin(1)) Say("Trúng tên lửa của tàu mẹ!");
        }
        IEnumerator Hit()
        {
            Fx.Beam(me.Pos, boss.position, new Color(.3f, 1, .85f), me.plane.transform, boss); Sfx.PlayUI("Shock", .8f); yield return new WaitForSeconds(.35f);
            engines--; Fx.Explosion(boss.position, 6); CameraRig.Shake(.5f); Say(engines > 0 ? $"PHÁ ĐỘNG CƠ!   Còn {engines}" : "TÀU MẸ MẤT TỐC ĐỘ, VƯỢT LÊN!");
        }

        void End(bool win, string why) { if (closed) return; closed = true; MatchManager.I.EndExpedition(win, why); }
    }
}
