using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Random = UnityEngine.Random;

namespace BayBay
{
    /// Bộ phận của tàu mẹ: máu riêng, một phần sát thương chuyển vào thân. Hỏng rồi thì đạn trúng tính vào thân.
    public sealed class BossPart : FoeTarget
    {
        public BossController boss; public Transform joint; public string effect; public float share = .6f;
        public override void TakeDamage(float amount, PlaneController source)
        {
            if (!boss || !boss.Alive) return;
            if (!Alive) { boss.TakeDamage(amount, source); return; }
            amount = boss.Filter(this, amount); float before = Hp; base.TakeDamage(amount, source);
            boss.Pour((before - Hp) * share); boss.Flash(joint);
        }
        protected override void Gone() => boss.PartLost(this);
    }

    /// Tàu mẹ Goliath: bay chậm quanh vùng trời, ba giai đoạn theo máu, kỹ năng mở dần theo chương (Docs/Expedition.md mục 8–10).
    public sealed class BossController : Damageable
    {
        public bool Dying { get; private set; }
        public bool Done { get; private set; }
        public int Phase { get; private set; } = 1;
        public string Hint { get; private set; } = "";
        public readonly List<BossPart> Parts = new();
        public bool ShieldUp => shields.Any(s => s && s.Alive);

        ExpeditionRun run; PlaneController prey; ExpStage stage; int stars, form; float dmg, rate;
        readonly BossLoader loader = new(); Transform model; BossMotion motion; float scale, angle, speedK = 1;
        BossPart core, radar, gunL, gunR, laser, bayL, bayR; readonly List<FoeTarget> shields = new(), menders = new();
        Transform shutL, shutR; Vector3 shutL0, shutR0; float open; GameObject bubble; MaterialPropertyBlock block; readonly Dictionary<Transform, float> flash = new();
        LineRenderer aimLine, beamA, beamB; bool ready, casting; float nextGunL, nextGunR, nextSkill, nextShock; int last = -1; Vector3 vel;

        // ---------------- Dựng tàu ----------------
        public void Begin(ExpeditionRun r, PlaneController player, ExpStage s, int st, float hpK, float dmgK, Action<string> done)
        {
            run = r; prey = player; stage = s; stars = st; form = Mathf.Min(s.chapter, 5); dmg = dmgK * new[] { .55f, .75f, 1 }[st - 1]; hpK *= new[] { .75f, .9f, 1 }[st - 1]; rate = ExpCatalog.Rate(st); team = Team.Red; radius = 24;
            maxHp = Hp = 8000 * hpK; block = new MaterialPropertyBlock(); StartCoroutine(Build(hpK, done));
        }

        IEnumerator Build(float hpK, Action<string> done)
        {
            // Trình xem 3D ở menu vừa đóng, chờ nó trả gói cũ rồi mới tải lại.
            yield return null; yield return null;
            yield return loader.Load("Goliath", null);
            if (!loader.Ok) { done("Không tải được mô hình tàu mẹ"); yield break; }
            scale = Mathf.Lerp(.66f, 1, (form - 1) / 4f); transform.position = new Vector3(260, ExpeditionRun.MidY + 6, 0); transform.rotation = Quaternion.Euler(0, -90, 0);
            var g = Instantiate(loader.Source, transform); g.name = "Goliath"; model = g.transform; model.localScale *= scale;
            var parts = g.GetComponentsInChildren<Renderer>(); foreach (var q in parts) { q.sharedMaterial = loader.Skin; q.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; }
            motion = g.AddComponent<BossMotion>(); motion.combat = true;
            var body = gameObject.AddComponent<Rigidbody>(); body.isKinematic = true; body.useGravity = false; gameObject.layer = ObstacleLayer;
            var at = g.GetComponentsInChildren<Transform>().GroupBy(t => t.name).ToDictionary(t => t.Key, t => t.First());
            float coreZ = at.TryGetValue("Core", out var ct) ? ct.localPosition.z : 0;
            foreach (var f in g.GetComponentsInChildren<MeshFilter>())
            {
                if (f.name.StartsWith("Shutter") || f.name.StartsWith("Barrels")) continue;
                var b = f.sharedMesh.bounds;
                // Hộp thân tàu dừng trước lõi để đạn bắn chính diện chạm được vào lõi.
                if (f.name == "Hull") { float front = Mathf.Min(b.max.z, coreZ - 4); b.SetMinMax(b.min, new Vector3(b.max.x, b.max.y, front)); }
                f.gameObject.layer = ObstacleLayer; var c = f.gameObject.AddComponent<BoxCollider>(); c.center = b.center; c.size = Vector3.Scale(b.size, f.name.StartsWith("Bastion") ? new Vector3(.9f, .8f, .96f) : Vector3.one);
            }
            BossPart Part(string joint, string text, string effect, float hp, float r)
            {
                if (!at.TryGetValue(joint, out var t)) { Debug.LogWarning("Boss thiếu khớp " + joint); return null; }
                var p = t.gameObject.AddComponent<BossPart>(); p.Init(text, Team.Red, hp * hpK, r * scale); p.boss = this; p.joint = t; p.effect = effect; Parts.Add(p); return p;
            }
            gunL = Part("Turret_MainL", "Pháo trái", "Pháo trái ngừng bắn", 1200, 9); gunR = Part("Turret_MainR", "Pháo phải", "Pháo phải ngừng bắn", 1200, 9);
            radar = Part("Radar", "Radar", "Tàu mẹ ngắm kém chính xác", 800, 6);
            for (int i = 0; i < 3; i++) Part("Engine_" + i, "Động cơ " + (i + 1), "Tàu mẹ chậm lại", 1000, 9);
            if (form >= 2) laser = Part("Bridge", "Đài laser", "Đòn laser bị vô hiệu", 1600, 12);
            if (form >= 3) { bayL = Part("Hangar_DeckL", "Khoang tàu con trái", "Khoang trái ngừng thả tàu con", 1100, 10); bayR = Part("Hangar_DeckR", "Khoang tàu con phải", "Khoang phải ngừng thả tàu con", 1100, 10); }
            core = Part("Core", "Lõi chính", "", 99999999, 8); if (core) { core.objective = false; core.share = 1; }
            if (at.TryGetValue("Shutter_L", out shutL)) shutL0 = shutL.localPosition; if (at.TryGetValue("Shutter_R", out shutR)) shutR0 = shutR.localPosition;
            aimLine = Line(.5f); beamA = Line(5); beamB = Line(1.8f);
            if (form >= 4) RaiseShields(hpK);
            // Bay từ xa vào vùng trời rồi mới giao chiến.
            for (float t = 0; t < 1; t += Time.deltaTime / 2.4f) { transform.position = new Vector3(Mathf.Lerp(420, 165, 1 - (1 - t) * (1 - t)), ExpeditionRun.MidY + 6, 0); yield return null; }
            Sfx.Play("Rumble", Pos, 1); CameraRig.Shake(.5f); ready = true; nextGunL = Time.time + 1; nextGunR = Time.time + 2; nextSkill = Time.time + 5; done(null);
        }

        LineRenderer Line(float w)
        {
            var l = new GameObject("BossBeam").AddComponent<LineRenderer>(); l.transform.SetParent(transform, false); l.useWorldSpace = true; l.sharedMaterial = MatchManager.I.config.fxLine;
            l.positionCount = 2; l.widthMultiplier = w; l.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; l.enabled = false; return l;
        }
        void Draw(LineRenderer l, Vector3 a, Vector3 b, Color c, float w = -1)
        {
            l.enabled = true; l.SetPosition(0, a); l.SetPosition(1, b); l.startColor = l.endColor = c; if (w > 0) l.widthMultiplier = w;
            block.Clear(); block.SetColor("_Color", c); l.SetPropertyBlock(block);
        }
        protected override void OnDisable() { base.OnDisable(); loader.Dispose(); }

        void RaiseShields(float hpK)
        {
            foreach (int s in new[] { -1, 1 })
            {
                var p = ExpProps.Pod("Máy tạo khiên", transform, new Vector3(s * 52, 16, -10) * scale, 1000 * hpK, 9, new Color(1, .45f, .15f));
                p.onDeath = _ => { run.Say(ShieldUp ? "Đã phá một máy tạo khiên" : "KHIÊN ĐÃ VỠ, tấn công thân tàu!"); }; shields.Add(p);
            }
            bubble = Fx.ShieldBubble(transform, Team.Red, 160 * scale); bubble.SetActive(true);
        }
        public IEnumerable<FoeTarget> Extras => shields.Concat(menders).Where(s => s && s.Alive);

        // ---------------- Nhận đòn ----------------
        /// Khiên chặn phần lớn sát thương; lõi chỉ mềm khi giáp đã mở.
        public float Filter(BossPart p, float amount) => amount * (ShieldUp ? .12f : 1) * (p == core ? Phase >= 3 ? 1.7f : .3f : 1);
        public override void TakeDamage(float amount, PlaneController source) { if (ready && !Dying) base.TakeDamage(amount * .5f * (ShieldUp ? .12f : 1), source); }
        /// Phần sát thương chuyển từ bộ phận vào thân, không tính hai lần vào thành tích.
        public void Pour(float amount) { if (!Alive || !ready || amount <= 0) return; Hp = Mathf.Max(0, Hp - amount); if (Hp <= 0) Die(null); }
        public void Flash(Transform t) => flash[t] = 1;

        public void PartLost(BossPart p)
        {
            motion.Kill(p.joint); run.Say($"{p.label.ToUpperInvariant()} BỊ PHÁ   •   {p.effect}"); CameraRig.Shake(.4f); Sfx.Play(Sfx.Boom, p.Pos, .9f);
            foreach (var r in p.joint.GetComponentsInChildren<Renderer>()) if (r is MeshRenderer && r.GetComponentInParent<BossPart>() == p) { block.Clear(); block.SetColor("_BaseColor", new Color(.2f, .18f, .2f)); block.SetFloat("_Glow", 0); r.SetPropertyBlock(block); }
            if (p.label.StartsWith("Động cơ")) speedK -= .27f;
        }

        // ---------------- Hành vi ----------------
        void Update()
        {
            float dt = Time.deltaTime; if (dt <= 0) return;
            foreach (var t in flash.Keys.ToArray())
            {
                float v = flash[t] = Mathf.Max(0, flash[t] - dt * 6); if (t.TryGetComponent<Renderer>(out var r)) { r.GetPropertyBlock(block); block.SetFloat("_Flash", v * .35f); r.SetPropertyBlock(block); }
                if (v <= 0) flash.Remove(t);
            }
            if (!ready || Dying || !MatchManager.Playing) return;
            Fly(dt); Phases(); open = Mathf.MoveTowards(open, Phase >= 3 ? 1 : 0, dt / 1.5f);
            if (shutL) shutL.localPosition = shutL0 + Vector3.right * (Mathf.Sign(shutL0.x) * 7 * open); if (shutR) shutR.localPosition = shutR0 + Vector3.right * (Mathf.Sign(shutR0.x) * 7 * open);
            if (bubble) { bubble.SetActive(ShieldUp); }
            foreach (var p in Parts) if (p && !p.Alive && Random.value < dt * 5) Fx.Smoke(p.Pos + Random.insideUnitSphere * 4, new Color(.12f, .1f, .13f, .6f), 1, 5);
            Hint = ShieldUp ? "Phá hai máy tạo khiên ở hai bên tàu" : menders.Any(m => m && m.Alive) ? "Bắn drone sửa chữa, tàu mẹ đang hồi máu" : Phase >= 3 ? "Lõi đã lộ, bắn thẳng vào mũi tàu" : "Phá pháo, radar và động cơ để làm yếu tàu mẹ";
            bool see = prey.Alive && prey.VisibleTo(Team.Red);
            Gun(gunL, "Barrels_MainL", see, ref nextGunL); Gun(gunR, "Barrels_MainR", see, ref nextGunR);
            foreach (var m in menders) if (m && m.Alive) { Heal(maxHp * .0028f * dt); if (Random.value < dt * 2) Fx.Beam(m.Pos, Pos, new Color(.4f, 1, .5f)); }
            if (!see) return;
            float near = Vector3.Distance(prey.Pos, Closest(prey.Pos)); if (near < 20 && Time.time > nextShock) { nextShock = Time.time + 11 / rate; StartCoroutine(Shock()); }
            if (!casting && Time.time > nextSkill) StartCoroutine(Cast());
        }
        void Heal(float v) { if (Alive) Hp = Mathf.Min(Hp + v, maxHp * (Phase == 1 ? 1 : Phase == 2 ? .7f : .35f)); }

        Vector3 Closest(Vector3 p) { var l = transform.InverseTransformPoint(p); var h = new Vector3(34, 20, 70) * scale; return transform.TransformPoint(new Vector3(Mathf.Clamp(l.x, -h.x, h.x), Mathf.Clamp(l.y, -h.y, h.y), Mathf.Clamp(l.z, -h.z, h.z))); }

        bool aiming; // đang nạp pháo tận diệt: ngừng bay vòng, xoay mũi về người chơi
        void Fly(float dt)
        {
            float v = 11 * Mathf.Max(.2f, speedK) * (Phase >= 3 ? 1.25f : 1); angle += v / 165 * dt;
            var want = new Vector3(Mathf.Cos(angle) * 165, ExpeditionRun.MidY + 6 + Mathf.Sin(angle * 1.7f) * 22, Mathf.Sin(angle) * 120);
            if (!aiming) transform.position = Vector3.SmoothDamp(transform.position, want, ref vel, 2.5f, 40);
            // Nửa thời gian bay ngang khoe mạn tàu, giai đoạn cuối quay mũi (lõi) về phía người chơi.
            var ahead = new Vector3(-Mathf.Sin(angle), 0, Mathf.Cos(angle)); if (aiming || Phase >= 3) ahead = Flat(prey.Pos - Pos).normalized;
            if (ahead.sqrMagnitude > .1f) transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(ahead), (aiming ? 16 : 11) * Mathf.Max(.45f, speedK) * dt);
        }

        void Phases()
        {
            float k = Hp / maxHp;
            if (Phase == 1 && k <= .7f) { Phase = 2; run.Say("GIAI ĐOẠN 2   •   Giáp hông mở"); Roar(); if (form >= 3) for (int i = 0; i < 2; i++) Mender(i); }
            else if (Phase == 2 && k <= .35f) { Phase = 3; run.Say("GIAI ĐOẠN 3   •   LÕI ĐÃ LỘ RA"); Roar(); }
            else if (Phase == 3 && k <= .15f && stage.type == ExpType.Elite) { Phase = 4; rate *= 1.35f; run.Say("CUỒNG NỘ   •   Tàu mẹ bắn nhanh hơn"); Roar(); }
        }
        void Roar() { Fx.Pulse(Pos, new Color(1, .4f, .15f), 90, 1); Sfx.Play("Rumble", Pos, 1); CameraRig.Shake(.6f); nextSkill = Time.time + 2; }

        void Mender(int i)
        {
            var d = ExpProps.Pod("Drone sửa chữa", null, Vector3.zero, 320 * ExpCatalog.Hp(stage, stars), 4, new Color(.35f, 1, .5f)); float a = i * Mathf.PI;
            d.tick = t => { a += Time.deltaTime * .7f; t.transform.position = Pos + transform.rotation * new Vector3(Mathf.Cos(a) * 60, 26 + Mathf.Sin(a * 2) * 8, Mathf.Sin(a) * 60) * scale; }; d.transform.position = Pos + Vector3.up * 30; menders.Add(d);
        }

        /// Pháo chính: tháp xoay theo người chơi, bắn loạt bốn viên có đón đầu.
        void Gun(BossPart gun, string barrelName, bool see, ref float next)
        {
            if (!gun || !gun.Alive) return;
            var joint = gun.joint; var barrel = joint.Find(barrelName); var to = see ? prey.Pos - joint.position : transform.forward;
            var l = joint.parent.InverseTransformDirection(to.normalized); float yaw = Mathf.Atan2(l.x, l.z) * Mathf.Rad2Deg, up = Mathf.Asin(Mathf.Clamp(l.y, -1, 1)) * Mathf.Rad2Deg;
            joint.localRotation = Quaternion.RotateTowards(joint.localRotation, Quaternion.Euler(0, yaw, 0), 70 * Time.deltaTime);
            if (barrel) barrel.localRotation = Quaternion.RotateTowards(barrel.localRotation, Quaternion.Euler(-Mathf.Clamp(up, -12, 60), 0, 0), 60 * Time.deltaTime);
            if (!see || Time.time < next || to.magnitude > 420) return;
            next = Time.time + 2.6f / rate; StartCoroutine(Burst(gun, barrel ? barrel : joint));
        }
        IEnumerator Burst(BossPart gun, Transform barrel)
        {
            bool blind = !radar || !radar.Alive;
            for (int i = 0; i < 4 && gun && gun.Alive && prey.Alive && !Dying; i++)
            {
                var from = barrel.position + barrel.forward * 15 * scale + barrel.right * ((i % 2 * 2 - 1) * 1.8f * scale); const float v = 150;
                var aim = prey.Pos + prey.Velocity * (Vector3.Distance(prey.Pos, from) / v * (blind ? .5f : .9f)) + Random.insideUnitSphere * (blind ? 16 : 6);
                Projectile.Fire(null, Team.Red, from, (aim - from).normalized, 20 * dmg, v, 440); Fx.Flash(from, new Color(1, .6f, .2f), 5); Sfx.Play(Sfx.Heavy, from, .45f);
                yield return new WaitForSeconds(.16f);
            }
        }

        // ---------------- Kỹ năng ----------------
        IEnumerator Cast()
        {
            casting = true; var pool = new List<int> { 0, 1 };
            if (laser && laser.Alive && Phase >= (form == 2 ? 1 : 2)) pool.Add(2);
            if ((bayL && bayL.Alive || bayR && bayR.Alive) && PlaneController.Planes.Count(p => p.team == Team.Red && p.Alive) < 2 + stars / 2) pool.Add(3);
            if (Phase >= 3) { pool.Add(4); if (form >= 5) pool.Add(5); }
            int k; do k = pool[Random.Range(0, pool.Count)]; while (k == last && pool.Count > 1); last = k;
            yield return k switch { 0 => Missiles(), 1 => Rings(), 2 => Sweep(), 3 => Launch(), 4 => Rain(), _ => Doom() };
            casting = false; nextSkill = Time.time + (Phase >= 3 ? 2.6f : 4) / rate;
        }

        IEnumerator Missiles()
        {
            run.Say("TÊN LỬA ĐANG KHÓA BẠN"); Sfx.PlayUI("Incoming"); yield return new WaitForSeconds(.7f);
            int n = 3 + stars + (Phase >= 2 ? 2 : 0);
            for (int i = 0; i < n && !Dying; i++)
            {
                var o = Pos + transform.rotation * new Vector3((i % 2 * 2 - 1) * 23, 18, -20) * scale; HuntMissile.Launch(o, (Vector3.up + transform.right * (i % 2 * 2 - 1) * .6f).normalized, prey, 50 * dmg, 92, 1.1f);
                Sfx.Play("Rocket", o, .6f); yield return new WaitForSeconds(.22f);
            }
        }

        /// Vòng đạn năng lượng có hai khe hở để lách.
        IEnumerator Rings()
        {
            run.Say("VÒNG ĐẠN NĂNG LƯỢNG   •   lách qua khe hở"); Fx.Halo(core ? core.joint : transform, new Color(1, .5f, .1f), 26 * scale, .9f); yield return new WaitForSeconds(.9f);
            for (int w = 0; w < (Phase >= 2 ? 4 : 3) && !Dying; w++)
            {
                var axis = (prey.Pos - Pos).normalized; var side = Vector3.Cross(Vector3.up, axis).normalized; var up = Vector3.Cross(axis, side); int gap = Random.Range(0, 24);
                for (int i = 0; i < 24; i++)
                {
                    if ((i - gap + 24) % 12 < 3) continue; float a = i * Mathf.PI / 12; var spread = side * Mathf.Cos(a) + up * Mathf.Sin(a);
                    Projectile.FireOrb(Team.Red, Pos + axis * 30 * scale + spread * 10, (axis + spread * .16f).normalized, 42 * dmg, 74, 430); if (i % 3 == 0) Projectile.FireOrb(Team.Red, Pos + axis * 30 * scale, (axis + spread * .05f).normalized, 42 * dmg, 74, 430);
                }
                Sfx.Play("Plasma", Pos, .8f); yield return new WaitForSeconds(.85f / rate);
            }
        }

        /// Đường đỏ báo trước, rồi tia quét ngang qua chỗ người chơi vừa đứng.
        IEnumerator Sweep()
        {
            run.Say("LASER ĐANG NẠP   •   đổi độ cao để né"); Sfx.Play("Slam", Pos, .7f); Vector3 O() => laser.joint.position + Vector3.up * 14 * scale; float dir = Random.value < .5f ? -1 : 1;
            var aim = (prey.Pos - O()).normalized;
            for (float t = 0; t < 1.5f && laser.Alive && !Dying; t += Time.deltaTime) { if (t < 1) aim = (prey.Pos - O()).normalized; Draw(aimLine, O(), O() + Quaternion.AngleAxis(-24 * dir, Vector3.up) * aim * 420, new Color(1, .12f, .08f, .5f + .4f * Mathf.Sin(t * 30)), .9f); yield return null; }
            aimLine.enabled = false; float tick = 0; Sfx.Play("Crack", Pos, .8f);
            for (float t = 0; t < 1.7f && laser.Alive && !Dying; t += Time.deltaTime)
            {
                var d = Quaternion.AngleAxis(Mathf.Lerp(-24, 24, t / 1.7f) * dir, Vector3.up) * aim; Beam(O(), O() + d * 420, 5, new Color(1, .25f, .1f));
                if (Time.time > tick && Touch(O(), d, 420, 4)) { tick = Time.time + .15f; prey.Strike(62 * dmg, null, -d); }
                yield return null;
            }
            beamA.enabled = beamB.enabled = false;
        }
        void Beam(Vector3 a, Vector3 b, float w, Color c) { float j = 1 + Mathf.Sin(Time.time * 60) * .12f; Draw(beamA, a, b, c, w * j); Draw(beamB, a, b, new Color(1, .95f, .8f), w * .38f * j); }
        bool Touch(Vector3 o, Vector3 d, float len, float r) { if (!prey.Alive) return false; float t = Vector3.Dot(prey.Pos - o, d); return t > 0 && t < len && Vector3.Distance(prey.Pos, o + d * t) < r + prey.radius; }

        IEnumerator Launch()
        {
            run.Say("TÀU CON XUẤT KÍCH"); yield return new WaitForSeconds(.6f);
            foreach (var bay in new[] { bayL, bayR })
            {
                if (!bay || !bay.Alive || Dying) continue; var p = bay.Pos + transform.forward * 20 * scale + Vector3.up * 14;
                run.SpawnFoe(p, .2f, .15f, .95f, null, "Kite", "Tàu con", .8f); Sfx.Play("Door", p, .8f); yield return new WaitForSeconds(.5f);
            }
        }

        IEnumerator Rain()
        {
            run.Say("MƯA TÊN LỬA   •   rời khỏi vùng đỏ");
            for (int w = 0; w < 3 && !Dying; w++)
            {
                for (int i = 0; i < 4 + stars; i++) StartCoroutine(run.Strike(prey.Pos + prey.Velocity * 1.4f + (i == 0 ? Vector3.zero : Random.insideUnitSphere * 48), 14, 1.5f, 105 * dmg, false));
                yield return new WaitForSeconds(1.1f);
            }
        }

        /// Chiêu cuối của Overlord: nạp lâu, tia khổng lồ bắn thẳng theo mũi tàu.
        IEnumerator Doom()
        {
            run.Say("PHÁO TẬN DIỆT   •   TRÁNH KHỎI MŨI TÀU"); aiming = true; Sfx.Play("Rumble", Pos, 1); Vector3 O() => core.joint.position + transform.forward * 6 * scale; Vector3 aim = transform.forward;
            for (float t = 0; t < 3.6f && !Dying; t += Time.deltaTime)
            {
                if (t < 2.8f) aim = Vector3.RotateTowards(transform.forward, (prey.Pos - O()).normalized, .3f, 0);
                Draw(aimLine, O(), O() + aim * 480, new Color(1, .3f, .05f, .22f + .14f * Mathf.Sin(t * 25)), Mathf.Lerp(2, 24, t / 3.6f)); if (Random.value < Time.deltaTime * 20) Fx.Flash(O(), new Color(1, .7f, .3f), 10 + t * 8); yield return null;
            }
            aimLine.enabled = false; Sfx.Play(Sfx.Boom, Pos, 1); CameraRig.Shake(1); bool hit = false;
            for (float t = 0; t < 1.3f && !Dying; t += Time.deltaTime) { Beam(O(), O() + aim * 480, 22 * (1 - t * .3f), new Color(1, .45f, .1f)); if (!hit && Touch(O(), aim, 480, 11)) { hit = true; prey.Strike(prey.maxHp * .75f, null, -aim); } yield return null; }
            beamA.enabled = beamB.enabled = false; aiming = false;
        }

        IEnumerator Shock()
        {
            Fx.Halo(transform, new Color(1, .5f, .2f), 60 * scale, .8f); yield return new WaitForSeconds(.8f); if (Dying) yield break;
            Fx.Pulse(Pos, new Color(1, .55f, .2f), 95 * scale, .7f); Sfx.Play("Shock", Pos, .9f);
            if (prey.Alive && Vector3.Distance(prey.Pos, Closest(prey.Pos)) < 26) { prey.Shove(prey.Pos - Pos, .45f); prey.Strike(50 * dmg, null, (Pos - prey.Pos).normalized); }
        }

        // ---------------- Kết thúc ----------------
        protected override void Die(PlaneController source)
        {
            if (Dying) return; Hp = 0; Dying = true; StopAllCoroutines(); aimLine.enabled = beamA.enabled = beamB.enabled = false; if (bubble) bubble.SetActive(false);
            foreach (var m in shields.Concat(menders)) if (m) Destroy(m.gameObject);
            foreach (var p in PlaneController.Planes) if (p.team == Team.Red && p.Alive) p.HoldRespawn(float.MaxValue);
            StartCoroutine(Fall());
        }
        IEnumerator Fall()
        {
            Hint = "Tàu mẹ đang rơi!"; run.Say("TÀU MẸ BỊ HẠ"); Time.timeScale = Mathf.Min(Time.timeScale, 1);
            foreach (var p in Parts) if (p && p != core) { Fx.Explosion(p.Pos, 5); Sfx.Play(Sfx.Boom, p.Pos, .7f); yield return new WaitForSeconds(.22f); }
            float fall = 0; for (float t = 0; t < 2.6f; t += Time.deltaTime)
            {
                fall += 14 * Time.deltaTime; transform.position += Vector3.down * (fall * Time.deltaTime); transform.rotation *= Quaternion.Euler(6 * Time.deltaTime, 0, 9 * Time.deltaTime);
                if (Random.value < Time.deltaTime * 9) Fx.Explosion(Pos + transform.rotation * new Vector3(Random.Range(-30, 30), Random.Range(-8, 14), Random.Range(-60, 40)) * scale, 4); yield return null;
            }
            for (int i = 0; i < 5; i++) Fx.Explosion(Pos + Random.insideUnitSphere * 26 * scale, 9); Fx.Pulse(Pos, new Color(1, .7f, .3f), 150, 1); CameraRig.Shake(1); model.gameObject.SetActive(false);
            yield return new WaitForSeconds(1); Done = true;
        }
    }
}
