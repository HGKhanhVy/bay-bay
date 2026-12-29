using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using Random = UnityEngine.Random;

namespace BayBay
{
    /// Luật đua: đếm ngược, thứ hạng, đạo cụ, về đích. Cảnh và sáu tay đua được tạo lúc bắt đầu.
    [DefaultExecutionOrder(-50)]
    public partial class RaceManager : MonoBehaviour
    {
        public static RaceManager I;
        public const int Laps = 2, SceneryLayer = 10;
        const float CloseAfter = 10;
        /// Đua đạo cụ hay đua tốc độ.
        public static bool Items => MatchManager.Mode == GameMode.RaceItem;

        public RaceTrack Track { get; private set; }
        public readonly List<Racer> Racers = new();
        public Racer Me { get; private set; }
        /// Giây kể từ lúc xuất phát; âm là đang đếm ngược.
        public float Clock { get; private set; } = -4;
        public float CloseAt { get; private set; }
        public Racer[] Order { get; private set; }

        class Box { public Transform t; public float s, lat, back; }
        class Peel { public Transform t; public int id, owner; public float s, lat, born; }
        class Shot { public Transform t; public Racer from, to; public float s, lat, age, time, spin = 1.2f; public bool skill; }
        readonly List<Box> boxes = new();
        readonly List<Peel> peels = new();
        readonly List<Shot> shots = new();
        readonly List<(Racer r, float at, Action act)> later = new();
        readonly Dictionary<Racer, RaceBot> bots = new();
        Transform[] ufos;
        Mesh peelMesh; Material yellow, boxMat;
        int nextId; float lastBeep = -9;

        public void Begin(PlaneController[] planes, int me, Func<int, bool> local, Func<int, bool> bot)
        {
            I = this; var cfg = MatchManager.I.config;
            Track = new RaceTrack(); Track.Build(new GameObject("RaceTrack").transform, cfg, Items);
            foreach (var n in new[] { "Map", "Bounds" }) { var g = GameObject.Find(n); if (g) g.SetActive(false); }
            MatchManager.I.blueBase.gameObject.SetActive(false); MatchManager.I.redBase.gameObject.SetActive(false);
            var cam = Camera.main; var cull = new float[32]; cull[SceneryLayer] = 760; cam.layerCullDistances = cull;

            // Chỗ đứng ở vạch xuất phát: mọi máy tính ra giống nhau.
            int[] grid = NetGame.Online ? new[] { 0, 3, 4, 1, 2, 5 } : new[] { 3, 0, 1, 2, 4, 5 };
            for (int i = 0; i < planes.Length; i++)
            {
                var r = new Racer(planes[i], i) { local = local(i), bot = bot(i) }; planes[i].BeginRace(r);
                Racers.Add(r); if (i == me) Me = r;
                r.PlaceOnGrid(grid[i % 6]); bots[r] = new RaceBot(r);
            }
            Order = Racers.OrderByDescending(r => r.total).ToArray(); Rank();
            if (Items) BuildBoxes(cfg);
            yellow = RaceTrack.Colored(cfg, new Color(1, .82f, .1f), .55f);
            ufos = Racers.Select(_ => MakeUfo(cfg)).ToArray();
        }
        void OnDestroy() { if (I == this) I = null; }

        // ---------------- Vòng lặp ----------------
        void Update()
        {
            float dt = Time.deltaTime; var mm = MatchManager.I;
            if (Me == null || dt <= 0) return;
            bool playing = mm.State == MatchState.Playing;
            if (playing) { float was = Clock; Clock += dt; Countdown(was); }
            foreach (var r in Racers)
            {
                if (r.parked) continue;
                if (r.local && (r.bot || r.Finished)) bots[r].Think(dt);
                r.Step(dt, Clock > 0);
            }
            if (Clock > 0)
                for (int i = 0; i < Racers.Count; i++) for (int j = 0; j < Racers.Count; j++)
                    if (i != j && !Racers[i].parked && !Racers[j].parked && Racers[i].local && !Racers[i].Cloaked && !Racers[j].Cloaked) Racers[i].Bump(Racers[j], dt);
            Rank();
            for (int i = later.Count - 1; i >= 0; i--) if (Time.time >= later[i].at) { var l = later[i]; later.RemoveAt(i); l.act(); }
            UpdateItems(dt);
            for (int i = 0; i < ufos.Length; i++)
            {
                ufos[i].gameObject.SetActive(Racers[i].Ufo);
                ufos[i].SetPositionAndRotation(Racers[i].Pos + Vector3.up * (6 + Mathf.Sin(Time.time * 5) * .3f), Quaternion.Euler(0, Time.time * 200, 0));
            }
            if (playing && !NetGame.IsClient) CheckEnd();
        }

        void Countdown(float was)
        {
            for (int n = -3; n <= 0; n++) if (was < n && Clock >= n && lastBeep < n) { lastBeep = n; Sfx.PlayUI(n == 0 ? "Start" : "Bell"); }
        }

        /// Người chơi bấm ga sát lúc "BAY!" thì được phụt xuất phát.
        public bool TryStartBoost(Racer r)
        {
            if (Mathf.Abs(Clock) > .3f) return false;
            float wait = Mathf.Max(0, -Clock);
            later.Add((r, Time.time + wait + .01f, r.StartBoost)); return true;
        }

        void Rank()
        {
            Array.Sort(Order, (a, b) => a.Finished != b.Finished ? (a.Finished ? -1 : 1) : a.Finished ? a.finish.CompareTo(b.finish) : a.total != b.total ? b.total.CompareTo(a.total) : a.slot.CompareTo(b.slot));
            for (int i = 0; i < Order.Length; i++) Order[i].rank = i + 1;
        }

        void CheckEnd()
        {
            if (ExpeditionRace.I) return;   // ải viễn chinh có điều kiện thắng riêng
            if (CloseAt <= 0 && Order[0].Finished) { CloseAt = Clock + CloseAfter; }
            if (CloseAt > 0 && (Clock >= CloseAt || Racers.All(r => r.Finished))) { NetGame.I?.SendRaceEnd(); MatchManager.I.EndRace(); }
        }

        /// Bot nương theo người chơi một chút để cuộc đua luôn sát nút.
        public float Pace(Racer r)
        {
            if (!r.bot) return 1;
            if (r.Finished) return .8f;
            float target = Racers.Where(o => !o.bot).Select(o => o.total).DefaultIfEmpty(r.total).Max();
            return bots[r].skill * ExpeditionRace.BotPace * (1 + Mathf.Clamp((target - r.total) / 2600, -.055f, .06f));
        }

        public void Boosted(Racer r, bool big)
        {
            var fx=r.plane.Signature;
            if(fx!=null)
            {
                if(!r.plane.Shown || r.Cloaked)return;
                Fx.Wave(fx,r.Pos,r.plane.Facing,big?10:7,.4f,!big);
                if(big && !r.Nitro)Fx.Halo(r.plane.transform,fx.Edge,5,.58f);
                Sfx.Play(big?fx.Boost:fx.Mini,r.Pos,big?.7f:.45f);
                return;
            }
            Fx.Ring(r.Pos, big ? new Color(.4f, .9f, 1) : new Color(1, .7f, .3f), big ? 10 : 7, .35f);
            if(big && !r.Nitro)Fx.Halo(r.plane.transform,Color.cyan,5,.58f);
            Sfx.Play(big ? r.Nitro ? "Nitro" : "Shock" : "Mini", r.Pos, big ? .7f : .45f);
        }


        // ---------------- Đạo cụ ----------------
        public static readonly (string name, string note)[] Info =
        {
            ("", ""), ("Bình N2O", "Tăng tốc mạnh"), ("Tên lửa", "Bắn đối thủ ngay phía trước"), ("Vỏ chuối", "Thả lại phía sau"), ("Nam châm", "Hút mình về phía đối thủ trước mặt"),
            ("Khiên", "Đỡ đòn trong 3 giây"), ("Phun mực", "Che màn hình người bay trước"), ("Sấm sét", "Đánh tất cả người bay trước"), ("UFO", "Làm chậm người dẫn đầu"),
        };
        static Sprite[] icons;
        public static Sprite Icon(RaceItem it)
        {
            icons ??= new Sprite[Info.Length];
            if (it == RaceItem.None) return null;
            if (!icons[(int)it]) { var t = Resources.Load<Texture2D>("RaceItems/" + it); if (t) icons[(int)it] = Sprite.Create(t, new Rect(0, 0, t.width, t.height), Vector2.one * .5f); }
            return icons[(int)it];
        }

        void BuildBoxes(GameConfig cfg)
        {
            var root = new GameObject("Boxes").transform; boxMat = RaceTrack.Colored(cfg, new Color(.55f, .3f, 1), .7f); var edge = RaceTrack.Colored(cfg, new Color(1, .8f, .3f), 1.2f);
            foreach (var s in Track.BoxRows) for (int k = -2; k <= 2; k++)
            {
                var g = new GameObject("ItemBox").transform; g.SetParent(root); g.position = Track.Point(s, k * 8.5f);
                RaceTrack.Cube(g, Vector3.zero, Vector3.one * 2.7f, boxMat);
                foreach (var (a, b) in new[] { (0, 1), (1, 2), (2, 0) }) foreach (int u in new[] { -1, 1 }) foreach (int v in new[] { -1, 1 })
                {
                    var p = Vector3.zero; p[a] = u * 1.4f; p[b] = v * 1.4f; var z = Vector3.one * .3f; z[3 - a - b] = 3.1f; RaceTrack.Cube(g, p, z, edge);
                }
                boxes.Add(new Box { t = g, s = s, lat = k * 8.5f });
            }
        }

        /// Người dẫn đầu hay nhận đồ phòng thủ, người bay sau hay nhận đồ tấn công.
        RaceItem Roll(Racer r)
        {
            float back = (r.rank - 1f) / Mathf.Max(1, Racers.Count - 1);
            var w = new[]
            {
                (RaceItem.N2O, 1.6f), (RaceItem.Missile, r.rank == 1 ? 0 : 1.7f), (RaceItem.Banana, Mathf.Lerp(2.4f, .6f, back)), (RaceItem.Magnet, r.rank == 1 ? 0 : 1.2f),
                (RaceItem.Shield, Mathf.Lerp(2.2f, .6f, back)), (RaceItem.Ink, r.rank == 1 ? 0 : .8f), (RaceItem.Lightning, r.rank < 4 ? 0 : .8f), (RaceItem.Ufo, r.rank == 1 ? .2f : .9f),
            };
            float x = Random.value * w.Sum(e => e.Item2);
            foreach (var (it, p) in w) if ((x -= p) < 0) return it;
            return RaceItem.N2O;
        }

        /// Đua cá nhân: ai cũng là đối thủ.
        static bool Foe(Racer a, Racer b) => a != b && !b.Finished;

        /// Bấm Space: đua tốc độ thì xả N2O, đua đạo cụ thì dùng món đầu tiên.
        public void Use(Racer r)
        {
            if (!Items) { if (r.nitros > 0 && !r.Nitro) { r.nitros--; r.StartNitro(); } return; }
            var it = r.items[0]; if (it == RaceItem.None || r.Finished) return;
            int mask = 0; var ahead = Racers.Where(o => Foe(r, o) && o.total > r.total).OrderBy(o => o.total).ToArray();
            switch (it)
            {
                case RaceItem.Missile: case RaceItem.Magnet:
                    var t = ahead.FirstOrDefault(o => !o.Cloaked); if (t == null || t.total - r.total > 420) { Tell(r, "Chưa có đối thủ ở gần phía trước"); return; }
                    mask = 1 << t.slot; break;
                case RaceItem.Ink: case RaceItem.Lightning:
                    if (ahead.Length == 0) { Tell(r, "Không có đối thủ phía trước"); return; }
                    foreach (var o in ahead) mask |= 1 << o.slot; break;
                case RaceItem.Ufo:
                    var first = Order.FirstOrDefault(o => Foe(r, o)); if (first == null) return;
                    mask = 1 << first.slot; break;
            }
            r.PopItem();
            var a = new RaceAct { from = (byte)r.slot, item = (byte)it, mask = (byte)mask, id = nextId++ * 8 + r.slot, s = r.total, lat = r.lat };
            Do(a); NetGame.I?.SendAct(a);
        }

        static void Tell(Racer r, string s) { if (r.plane.IsPlayer && !r.bot) HUD.I.RaceToast(s); }

        /// Thực hiện một đạo cụ trên máy này. Chỉ máy đang lái nạn nhân mới quyết định trúng hay không.
        public void Do(RaceAct a)
        {
            if (a.item == RaceAct.TakePeel) { RemovePeel(a.id); return; }
            if (a.from >= Racers.Count) return;
            if (a.item >= RaceAct.Skill && a.item < RaceAct.TakePeel) { DoSkill(a); return; }
            if (a.item >= Info.Length) return;
            var r = Racers[a.from]; var it = (RaceItem)a.item; var hit = Racers.Where(o => (a.mask >> o.slot & 1) != 0).ToArray();
            if (it is RaceItem.Missile or RaceItem.Ink or RaceItem.Lightning or RaceItem.Ufo or RaceItem.Magnet)
                HUD.I.Feed($"{r.plane.DisplayName}  dùng  {Info[a.item].name}", GameConfig.TeamColor(r.plane.team));
            if (it is RaceItem.Magnet or RaceItem.Ufo) hit = hit.Where(o => !o.plane.Intercept()).ToArray();
            if (it == RaceItem.Magnet && hit.Length == 0) return;
            switch (it)
            {
                case RaceItem.N2O: if (r.local) r.StartNitro(); break;
                case RaceItem.Shield: if (r.local) r.StartShield(); Sfx.Play("Shield", r.Pos, .5f); break;
                case RaceItem.Magnet:
                    if (r.local) r.StartMagnet();
                    foreach (var o in hit) { if (o.local) o.Drag(); Fx.Beam(r.Pos, o.Pos, new Color(1, .4f, .9f)); }
                    Sfx.Play("Magnet", r.Pos, .4f); break;
                case RaceItem.Missile:
                    foreach (var o in hit)
                    {
                        var g = Instantiate(MatchManager.I.config.missileModel).transform; g.localScale = Vector3.one * 2.2f;
                        shots.Add(new Shot { t = g, from = r, to = o, s = r.total, lat = r.lat, time = Mathf.Clamp((o.total - r.total) / 130, .7f, 2.6f) });
                        if (o == Me) Sfx.PlayUI("Incoming");
                        if (o == Me) HUD.I.RaceToast("Tên lửa đang bám theo bạn!");
                    }
                    Sfx.Play("Rocket", r.Pos, .6f); break;
                case RaceItem.Banana: DropPeel(a); break;
                case RaceItem.Ink:
                    Sfx.Play("Ink",r.Pos,.65f);
                    foreach (var o in hit) { if (o.local) o.Ink(); Fx.Smoke(o.Pos, new Color(.05f, .02f, .1f, .8f), 10, 2); }
                    break;
                case RaceItem.Lightning:
                    foreach (var o in hit)
                    {
                        var v = o; if (o == Me) HUD.I.RaceToast("Sấm sét sắp đánh xuống!");
                        later.Add((v, Time.time + .7f, () => { Fx.Beam(v.Pos + Vector3.up * 70, v.Pos, new Color(.7f, .85f, 1)); Fx.Flash(v.Pos, new Color(.7f, .85f, 1), 12); Sfx.Play("Thunder", v.Pos, .8f); Strike(v, 1.5f); }));
                    }
                    break;
                case RaceItem.Ufo: Sfx.Play("Ufo",r.Pos,.65f); foreach (var o in hit) { if (o.local) o.Abduct(); if (o == Me) HUD.I.RaceToast("UFO đang kéo bạn chậm lại!"); } break;
            }
        }

        void Strike(Racer v, float time)
        {
            if (!v.local || v.Finished) return;
            bool shield = v.Shielded;
            if (!v.Spin(time) && shield) { Tell(v, "Khiên đã đỡ đòn"); Fx.Ring(v.Pos, Color.white, 9, .3f); }
        }

        void DropPeel(RaceAct a)
        {
            var g = new GameObject("Banana", typeof(MeshFilter), typeof(MeshRenderer)); g.GetComponent<MeshFilter>().sharedMesh = peelMesh ? peelMesh : peelMesh = BananaMesh(); g.GetComponent<MeshRenderer>().sharedMaterial = yellow;
            float s = a.s - 9; g.transform.position = Track.Point(s, a.lat); g.transform.localScale = Vector3.one * 2.3f;
            peels.Add(new Peel { t = g.transform, id = a.id, owner = a.from, s = s, lat = a.lat, born = Time.time });
            Sfx.Play("Mine", g.transform.position, .8f);
        }
        void RemovePeel(int id) { int i = peels.FindIndex(p => p.id == id); if (i < 0) return; Fx.Spark(peels[i].t.position, new Color(1, .85f, .2f), 10, 7); Destroy(peels[i].t.gameObject); peels.RemoveAt(i); }

        float Along(float a, float b) => Mathf.Repeat(a - b + Track.Length / 2, Track.Length) - Track.Length / 2;

        void UpdateItems(float dt)
        {
            foreach (var b in boxes)
            {
                bool on = Time.time >= b.back; if (b.t.gameObject.activeSelf != on) b.t.gameObject.SetActive(on);
                if (!on) continue;
                b.t.Rotate(40 * dt, 90 * dt, 0);
                foreach (var r in Racers)
                {
                    if (Mathf.Abs(Along(r.total, b.s)) > 4.5f || Mathf.Abs(r.lat - b.lat) > 4.6f) continue;
                    b.back = Time.time + 2.5f; Fx.Spark(b.t.position, new Color(1, .8f, .3f), 12, 8);
                    if (r.local && !r.Finished) { r.Give(Roll(r)); if (r == Me) { Sfx.PlayUI("Pickup"); Fx.Halo(r.plane.transform,Color.yellow,5,.36f); } }
                    break;
                }
            }
            for (int i = peels.Count - 1; i >= 0; i--)
            {
                var p = peels[i]; p.t.Rotate(0, 120 * dt, 0);
                if (Time.time > p.born + 60) { RemovePeel(p.id); continue; }
                foreach (var r in Racers)
                {
                    if (!r.local || r.Finished || r.slot == p.owner && Time.time < p.born + 1.5f || Mathf.Abs(Along(r.total, p.s)) > 4 || Mathf.Abs(r.lat - p.lat) > 4.4f) continue;
                    var a = new RaceAct { from = (byte)r.slot, item = RaceAct.TakePeel, id = p.id }; RemovePeel(p.id); NetGame.I?.SendAct(a); Strike(r, 1.5f); break;
                }
            }
            for (int i = shots.Count - 1; i >= 0; i--)
            {
                var m = shots[i]; m.age += dt; float k = Mathf.Clamp01(m.age / m.time);
                var p = Track.Point(Mathf.Lerp(m.s, m.to.total, k), Mathf.Lerp(m.lat, m.to.lat, k * k), Mathf.Sin(k * Mathf.PI) * 4 - 1);
                var d = p - m.t.position; if (m.age > dt * 2 && d.sqrMagnitude > .001f) m.t.rotation = Quaternion.LookRotation(d); m.t.position = p;
                Fx.Smoke(p, new Color(.9f, .85f, .9f, .5f), 1, .5f);
                Fx.Flash(p,Color.yellow,.84f);
                if (k < 1) continue;
                Fx.Explosion(p, m.skill ? 1.2f : 1.6f);
                if (m.to.plane.Intercept()) { Destroy(m.t.gameObject); shots.RemoveAt(i); continue; }
                if (m.to.Cloaked && m.to.local) Tell(m.to, "Tàng hình: tên lửa mất dấu"); else if (m.skill) Hurt(m.to, m.spin); else Strike(m.to, m.spin); Destroy(m.t.gameObject); shots.RemoveAt(i);
            }
        }
        /// Vỏ chuối gần nhất phía trước, để bot né.
        public bool PeelAhead(Racer r, out float peelLat)
        {
            peelLat = 0; foreach (var p in peels) { float d = Along(p.s, r.total); if (d > 4 && d < 70 && Mathf.Abs(p.lat - r.lat) < 7) { peelLat = p.lat; return true; } }
            return false;
        }

        static Mesh BananaMesh()
        {
            const int n = 9, m = 6; var v = new Vector3[n * m]; var t = new List<int>();
            for (int i = 0; i < n; i++)
            {
                float u = i / (n - 1f), a = Mathf.Lerp(-1.15f, 1.15f, u), r = .34f * Mathf.Sqrt(Mathf.Max(.03f, 1 - Mathf.Pow(u * 2 - 1, 2)));
                var c = new Vector3(Mathf.Sin(a), 1 - Mathf.Cos(a), 0) * 1.2f; var o = new Vector3(-Mathf.Sin(a), Mathf.Cos(a), 0);
                for (int j = 0; j < m; j++)
                {
                    float b = j * Mathf.PI * 2 / m; v[i * m + j] = c + (o * Mathf.Cos(b) + Vector3.forward * Mathf.Sin(b)) * r;
                    if (i < n - 1) { int p = i * m + j, q = i * m + (j + 1) % m; t.AddRange(new[] { p, q, p + m, q, q + m, p + m }); }
                }
            }
            var mesh = new Mesh { name = "Banana", vertices = v, triangles = t.ToArray() }; mesh.RecalculateNormals(); mesh.RecalculateBounds(); return mesh;
        }

        static Transform MakeUfo(GameConfig cfg)
        {
            var g = new GameObject("Ufo").transform; var body = RaceTrack.Colored(cfg, new Color(.7f, .75f, .85f), .1f); var glow = RaceTrack.Colored(cfg, new Color(.3f, 1, .5f), 1.5f);
            RaceTrack.Cube(g, Vector3.zero, new Vector3(6, 1.1f, 6), body, PrimitiveType.Sphere); RaceTrack.Cube(g, Vector3.up * .6f, new Vector3(2.6f, 2, 2.6f), glow, PrimitiveType.Sphere);
            for (int i = 0; i < 6; i++) { float a = i * Mathf.PI / 3; RaceTrack.Cube(g, new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * 2.7f, Vector3.one * .6f, glow, PrimitiveType.Sphere); }
            g.gameObject.SetActive(false); return g;
        }

        // ---------------- Mạng ----------------
        /// Kết quả cuối theo chủ phòng.
        public void Settle() { foreach (var r in Racers) r.Settle(); Rank(); }
        public void WriteWorld(BinaryWriter w) { w.Write(Clock); w.Write(CloseAt); foreach (var r in Racers) r.Write(w); }
        public void ReadWorld(BinaryReader r)
        {
            float c = r.ReadSingle(), e = r.ReadSingle(); if (!float.IsFinite(c) || !float.IsFinite(e)) return;
            if (Mathf.Abs(c - Clock) > .15f && !Me.Finished) Clock = c;
            CloseAt = e; foreach (var o in Racers) o.Read(r);
        }
    }

    /// Một lần dùng đạo cụ, gửi cho mọi máy trong phòng.
    public struct RaceAct
    {
        public const byte TakePeel = 200, Skill = 100;
        public byte from, item, mask; public int id; public float s, lat;
        public void Write(BinaryWriter w) { w.Write(from); w.Write(item); w.Write(mask); w.Write(id); w.Write(s); w.Write(lat); }
        public static RaceAct Read(BinaryReader r)
        {
            var a = new RaceAct { from = r.ReadByte(), item = r.ReadByte(), mask = r.ReadByte(), id = r.ReadInt32(), s = r.ReadSingle(), lat = r.ReadSingle() };
            if (!float.IsFinite(a.s)) a.s = 0; if (!float.IsFinite(a.lat)) a.lat = 0; a.lat = Mathf.Clamp(a.lat, -RaceTrack.Half, RaceTrack.Half); return a;
        }
    }

    /// Tay đua máy: nhìn trước khúc cua, drift, xả N2O ở đoạn thẳng, dùng đạo cụ sau vài giây.
    public class RaceBot
    {
        readonly Racer r; public readonly float skill; readonly float lane; float useAt = -1, skillAt, wobble, tapAt = -1; bool started;
        public RaceBot(Racer r) { this.r = r; var rnd = new System.Random(r.slot * 71 + r.plane.data.name.Length * 13 + Environment.TickCount); skill = Mathf.Lerp(.95f, 1, (float)rnd.NextDouble()); lane = Mathf.Lerp(-11, 11, (float)rnd.NextDouble()); wobble = (float)rnd.NextDouble() * 9; }

        public void Think(float dt)
        {
            var rm = RaceManager.I; var tr = rm.Track;
            r.gas = true; r.brake = false; r.gasDown = false; r.use = false;
            if (!started && rm.Clock > 0) { started = true; if (r.bot && !r.Finished && Random.value < .45f) r.StartBoost(); }
            float look = 14 + r.speed * .32f, curve = tr.Bend(r.total + 6, r.speed * .75f);
            // Ép vào phía trong khúc cua, đoạn thẳng thì về làn của mình.
            float want = Mathf.Clamp(lane * (1 - Mathf.Clamp01(Mathf.Abs(curve) * 2)) + curve * 13, -11, 11) + Mathf.Sin(Time.time * .6f + wobble) * 2;
            if (rm.PeelAhead(r, out float peel) && Mathf.Sin(wobble * 7) > -.4f) want = peel + (r.lat >= peel ? 9 : -9);
            var goal = tr.Point(r.total + look, Mathf.Clamp(want, -17, 17)); var d = goal - tr.Point(r.total, r.lat);
            float aim = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg, errMove = Mathf.DeltaAngle(r.move, aim), errNose = Mathf.DeltaAngle(r.heading, aim);
            float need = Mathf.Abs(curve) * r.speed; // độ/giây cần quay
            if (r.Drifting) { r.drift = need > r.turn * .5f || Mathf.Abs(errMove) > 9; r.steer = Mathf.Clamp(errMove / 16 - Mathf.Clamp(r.Slip / 90, -.7f, .7f), -1, 1); }
            else { r.drift = need > r.turn * .82f && Mathf.Sign(errNose) == Mathf.Sign(curve) && Mathf.Abs(errNose) > 3; r.steer = Mathf.Clamp(errNose / 9, -1, 1); if (r.drift) r.steer = Mathf.Sign(curve); }
            // Đã sát vách phía trong thì thôi drift, lái ra.
            if (Mathf.Abs(r.lat) > 14 && Mathf.DeltaAngle(tr.Yaw(r.total), r.move) * r.lat > 0) { if (r.lat * curve > 0) r.drift = false; r.steer = Mathf.Clamp(errNose / 9, -1, 1); }
            if (r.Inked) r.steer = Mathf.Clamp(r.steer + Mathf.Sin(Time.time * 5 + wobble) * .5f, -1, 1);
            if (r.MiniReady && tapAt < 0) tapAt = Time.time + (Random.value < .7f ? .15f : 9);
            if (!r.MiniReady) tapAt = -1; else if (Time.time > tapAt) { r.gasDown = true; tapAt = Time.time + 9; }

            for (int i = 0; i < 4; i++) r.skill[i] = false;
            if (Time.time > skillAt && !r.Finished && rm.Clock > 0) { skillAt = Time.time + Random.Range(.5f, 1.3f); int i = Random.Range(0, 4);
                if (Random.value < .5f && rm.WantsSkill(r, i))
                {
                    if(i==2)r.plane.command=r.plane.data.airRole==AirRole.Tank?2:r.lat>0?-1:1;
                    r.skill[i]=true;
                } }

            bool has = RaceManager.Items ? r.items[0] != RaceItem.None : r.nitros > 0;
            if (!has || r.Finished) { useAt = -1; return; }
            if (useAt < 0) useAt = Time.time + Random.Range(.6f, RaceManager.Items ? 4.5f : 2.5f);
            bool fast = !RaceManager.Items || r.items[0] is RaceItem.N2O or RaceItem.Magnet;
            if (Time.time > useAt && (!fast || Mathf.Abs(tr.Bend(r.total, r.speed * 1.6f)) < .35f && !r.Drifting)) { r.use = true; useAt = -1; }
        }
    }
}
