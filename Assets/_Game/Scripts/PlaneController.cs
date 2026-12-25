using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;

namespace BayBay
{
    /// Bay 3D, bắn, kỹ năng và trạng thái của máy bay. Người chơi và bot điều khiển qua cùng các biến input.
    [RequireComponent(typeof(Rigidbody))]
    public partial class PlaneController : Damageable
    {
        public static readonly List<PlaneController> Planes = new();
        const float BoostFactor = 1.75f, BrakeFactor = .42f, MaxPitch = 55, AimCone = 38;

        public PlaneData data;
        public Transform visual;

        // --- Input ---
        [HideInInspector] public Vector2 steer;      // x: quay phải, y: ngóc lên, trong [-1, 1]
        [HideInInspector] public float strafe;       // lướt ngang [-1, 1]
        [HideInInspector] public bool boost, brake, fire;
        [HideInInspector] public Vector3 aimPoint;
        [HideInInspector] public Damageable lockTarget;
        [HideInInspector] public bool assist;        // đang được hỗ trợ ngắm vào lockTarget

        public string DisplayName { get; set; }
        public bool IsPlayer { get; set; }
        public int Kills { get; set; }
        public int Deaths { get; private set; }
        public float DamageDealt { get; set; }
        public float RespawnAt { get; private set; }
        public float Energy { get; private set; } = 1;
        public bool Boosting { get; private set; }
        public float Pitch => pitch;
        public Quaternion Facing => Quaternion.Euler(-pitch, heading, 0);
        public Vector3 Forward => Facing * Vector3.forward;
        public Vector3 Velocity => Remote ? netVel : rb.linearVelocity;
        /// Chỗ ngồi trong phòng (0-5) khi chơi chung.
        public int Slot { get; set; }
        /// Máy bay do máy khác lái: đường bay chép theo gói tin thay vì tự tính.
        public bool Remote { get; private set; }
        public bool Shielded => Time.time < shieldUntil;
        public bool Slowed => Time.time < slowUntil;
        public bool Cloaked => Time.time < cloakUntil;
        public bool Protected => Time.time < protectUntil;
        public bool InCloud { get; private set; }
        public Vector3 WallNormal { get; private set; }
        public float WallTouchedAt { get; private set; } = -9;

        readonly float[] readyAt = new float[2];
        readonly List<Transform> rotors = new(), barrels = new(), muzzles = new(), flames = new();
        readonly List<float> flameSize = new();
        Rigidbody rb;
        Collider col;
        Renderer[] renderers;
        TrailRenderer[] trails;
        SpecialistRig rig;
        Transform wingL, wingR;
        GameObject shieldFx;
        Vector3 spawnPoint, dashDir, contactSum;
        float heading, pitch, yawRate, pitchRate, speed, roll, nose, fold, spin, dashSpin, barrelSpin;
        float nextFire, shieldUntil, slowUntil, cloakUntil, protectUntil, dashUntil, revealUntil, nextBump;
        int muzzleIndex;
        Vector3 netPos, netVel; float netHeading, netPitch, netAt, skillAt = -9;
        bool shown = true, exhausted;

        protected override void Awake()
        {
            maxHp = data.maxHp;
            base.Awake();
            rb = GetComponent<Rigidbody>();
            col = GetComponent<Collider>();
            renderers = visual.GetComponentsInChildren<Renderer>();
            foreach (var t in visual.GetComponentsInChildren<Transform>())
            {
                if (t.name.StartsWith("PropY")) rotors.Add(t);
                if (t.name.StartsWith("Barrels")) barrels.Add(t);
                if (t.name.StartsWith("Muzzle")) muzzles.Add(t);
                if (t.name == "Wing_Left") wingL = t;
                if (t.name == "Wing_Right") wingR = t;
            }
            if (data.skill1.id is SkillId.PhaseShift or SkillId.RepairLink or SkillId.Volley)
                rig = new SpecialistRig(visual);
            if (muzzles.Count == 0) muzzles.Add(visual);
        }

        protected override void OnEnable() { base.OnEnable(); Planes.Add(this); }
        protected override void OnDisable() { base.OnDisable(); Planes.Remove(this); }

        public void Setup(Team t, Vector3 spawn, string displayName, bool player)
        {
            team = t; DisplayName = displayName; IsPlayer = player; spawnPoint = spawn; name = displayName;
            Fx.Tint(visual, t, true);
            var points = visual.GetComponentsInChildren<Transform>();
            trails = points.Where(p => p.name.StartsWith("Wing_Trail")).Select(p => Fx.Trail(p)).ToArray();
            foreach (var p in points.Where(p => p.name.StartsWith("Engine_Exhaust")))
            {
                flames.Add(Fx.Flame(visual, p.position, t));
                flameSize.Add(p.name.EndsWith("C") ? .95f : p.name.EndsWith("2") ? .4f : .6f);
            }
            renderers = renderers.Concat(flames.Select(f => (Renderer)f.GetComponent<MeshRenderer>())).ToArray();
            shieldFx = Fx.ShieldBubble(transform, t, 10);
            Spawn();
        }

        void Spawn()
        {
            Hp = maxHp; Energy = 1; exhausted = false;
            transform.position = spawnPoint; rb.position = spawnPoint;
            heading = team == Team.Blue ? 90 : -90; pitch = yawRate = pitchRate = 0; speed = data.speed;
            rb.linearVelocity = Forward * speed;
            aimPoint = spawnPoint + Forward * 100;
            protectUntil = Time.time + 2.5f;
            slowUntil = cloakUntil = shieldUntil = dashUntil = revealUntil = 0;
            rig?.Reset();
            col.enabled = true;
            shown = false; SetShown(true);
            foreach (var t in trails) t.Clear();
            netPos = spawnPoint; netVel = Forward * speed; netHeading = heading; netPitch = 0; netAt = Time.time;
        }

        void Update()
        {
            if (racer != null) { RaceFrame(Time.deltaTime); return; }
            if (!Alive)
            {
                if (MatchManager.Playing && !NetGame.IsClient && Time.time >= RespawnAt) Spawn();
                return;
            }
            float dt = Time.deltaTime;
            if (Remote) Follow(dt); else if (MatchManager.Playing) Steer(dt);
            Animate(dt);

            InCloud = CloudZone.Contains(Pos);
            shieldFx.SetActive(Shielded || Protected && Time.time % .3f < .18f);
            var pt = MatchManager.I.Player;
            SetShown(!pt || VisibleTo(pt.team));

            if (fire && MatchManager.Playing && Time.time >= nextFire && (data.skill1.id != SkillId.PhaseShift || Time.time >= dashUntil)) Shoot();
            if (Slowed && Random.value < dt * 20) Fx.Spark(Pos, new Color(.6f, .5f, 1), 1, 3);
        }

        void Steer(float dt)
        {
            steer = Vector2.ClampMagnitude(steer, 1.2f);
            // Bay chậm thì quay đầu gắt hơn.
            float agility = data.turn * (Boosting ? .72f : brake ? 1.3f : 1) * (Slowed ? .7f : 1);
            yawRate = Mathf.Lerp(yawRate, steer.x * agility, 1 - Mathf.Exp(-7 * dt));
            pitchRate = Mathf.Lerp(pitchRate, steer.y * agility * .8f, 1 - Mathf.Exp(-7 * dt));
            heading = Mathf.Repeat(heading + yawRate * dt, 360);
            pitch = Mathf.Clamp(pitch + pitchRate * dt, -MaxPitch, MaxPitch);
            if (Mathf.Abs(steer.y) < .08f) pitch = Mathf.MoveTowards(pitch, 0, 14 * dt);
            // Gần trần hoặc đáy hẻm thì tự ghìm mũi lại.
            float maxP = Mathf.Clamp((ArenaGrid.CeilY - Pos.y) * 4, -8, MaxPitch), minP = Mathf.Clamp((ArenaGrid.FloorY - Pos.y) * 4, -MaxPitch, 8);
            if (pitch > maxP) pitch = Mathf.MoveTowards(pitch, maxP, 190 * dt);
            if (pitch < minP) pitch = Mathf.MoveTowards(pitch, minP, 190 * dt);

            Boosting = boost && !brake && !exhausted && Energy > 0;
            Energy = Mathf.Clamp01(Energy + (Boosting ? -dt / 3.2f : dt / 5));
            if (Energy <= 0) exhausted = true; else if (Energy > .25f) exhausted = false;
            float want = data.speed * (Boosting ? BoostFactor : brake ? BrakeFactor : 1) * (Slowed ? .5f : 1) * (Cloaked ? 1.2f : 1);
            speed = Mathf.MoveTowards(speed, want, data.speed * (speed < want ? 2.2f : 1.8f) * dt);
        }

        void Animate(float dt)
        {
            float k = 1 - Mathf.Exp(-6 * dt);
            roll = Mathf.Lerp(roll, -Mathf.Clamp(yawRate / data.turn, -1, 1) * 62 - strafe * 34, k);
            nose = Mathf.Lerp(nose, -Mathf.Clamp(pitchRate / data.turn, -1, 1) * 18, k);
            fold = Mathf.Lerp(fold, Boosting || Time.time < dashUntil ? 1 : brake ? -.25f : 0, k);
            dashSpin = Mathf.MoveTowards(dashSpin, 0, 760 * dt);
            visual.localRotation = Facing * Quaternion.Euler(nose, 0, roll + dashSpin);
            visual.localPosition = Vector3.up * (Mathf.Sin(Time.time * 2.2f + GetInstanceID() % 7) * .15f);
            rig?.Animate(dt, fold, pitchRate / data.turn);
            if (wingR) wingR.localRotation = Quaternion.Euler(data.wingTilt * fold, data.wingFold * fold, 0);
            if (wingL) wingL.localRotation = Quaternion.Euler(data.wingTilt * fold, -data.wingFold * fold, 0);
            foreach (var r in rotors) r.Rotate(0, 1700 * dt, 0, Space.Self);
            barrelSpin = Mathf.MoveTowards(barrelSpin, fire ? 1500 : 0, 2600 * dt);
            foreach (var b in barrels) b.Rotate(0, 0, barrelSpin * dt, Space.Self);
            float thrust = Mathf.Lerp(.35f, 1.6f, speed / (data.speed * BoostFactor));
            for (int i = 0; i < flames.Count; i++)
            {
                float s = flameSize[i];
                flames[i].localScale = new Vector3(s * .62f, s * .62f, s * 5.2f * thrust * Random.Range(.85f, 1.15f));
            }
            float a = Mathf.Clamp01(Mathf.Abs(yawRate) / data.turn * .7f + Mathf.Abs(strafe) * .4f + (Boosting ? .6f : .08f));
            foreach (var t in trails) t.startColor = new Color(1, .96f, .9f, a);
        }

        void FixedUpdate()
        {
            if (racer != null) return;
            if (!Alive || !MatchManager.Playing) { rb.linearVelocity = Vector3.zero; return; }
            if (Remote) { FollowBody(); return; }
            var v = Time.time < dashUntil ? dashDir * 185 : Forward * speed + Quaternion.Euler(0, heading, 0) * Vector3.right * (strafe * data.speed * .55f);
            PushOffWalls(ref v);
            float y = rb.position.y;
            if (y < ArenaGrid.FloorY && v.y < 4) v.y = 4; else if (y > ArenaGrid.CeilY && v.y > -4) v.y = -4;
            rb.linearVelocity = v;
        }

        // Quệt vách đá: trượt theo vách, mũi tự lệch ra, mất ít máu nếu đâm mạnh.
        void OnCollisionEnter(Collision c) => Scrape(c, true);
        void OnCollisionStay(Collision c) => Scrape(c, false);
        void Scrape(Collision c, bool enter)
        {
            if (!Alive || c.contactCount == 0) return;
            var n = c.GetContact(0).normal; float into = -Vector3.Dot(Forward, n);
            contactSum += n;
            WallNormal = n; WallTouchedAt = Time.time;
            Fx.Spark(c.GetContact(0).point, new Color(1, .7f, .3f), enter ? 8 : 1, 8);
            if (!enter || into < .4f || Time.time < nextBump) return;
            nextBump = Time.time + 1;
            Sfx.Play(Sfx.Heavy, Pos, .5f);
            if (NetGame.IsClient) NetGame.I.Bump(); else TakeDamage(maxHp * .04f, null);
        }

        /// Đẩy ra khỏi vách theo tổng các pháp tuyến, nên không mắc kẹt trong khe giữa hai cột đá.
        void PushOffWalls(ref Vector3 v)
        {
            if (contactSum == Vector3.zero) return;
            var n = Flat(contactSum); contactSum = Vector3.zero;
            if (n.sqrMagnitude < .001f) return;
            n.Normalize(); WallNormal = n;
            var f = Flat(Forward).normalized; float into = -Vector3.Dot(f, n);
            if (Vector3.Dot(v, n) < 0) v = Vector3.ProjectOnPlane(v, n);
            v += n * (data.speed * .45f);
            if (into <= 0) return;
            var slide = Vector3.ProjectOnPlane(f, n);
            if (into > .85f) slide += Quaternion.Euler(0, heading, 0) * Vector3.right * (yawRate < 0 ? -.6f : .6f); // đâm thẳng: lệch theo hướng đang bẻ lái
            slide = slide.normalized + n * .5f;
            heading = Mathf.MoveTowardsAngle(heading, Mathf.Atan2(slide.x, slide.z) * Mathf.Rad2Deg, 360 * Time.fixedDeltaTime);
        }

        void SetShown(bool v)
        {
            if (shown == v) return;
            shown = v;
            foreach (var r in renderers) r.enabled = v;
            foreach (var t in trails) { t.emitting = v; if (!v) t.Clear(); }
        }
        public bool Shown => shown && Alive;

        /// Mây và tàng hình che máy bay, trừ khi địch ở sát hoặc máy bay vừa bắn.
        public bool VisibleTo(Team viewer)
        {
            if (viewer == team || Time.time < revealUntil) return true;
            if (!Cloaked && !InCloud) return true;
            float near = Cloaked ? 32 : 48;
            foreach (var p in Planes)
                if (p.team == viewer && p.Alive && (p.Pos - Pos).sqrMagnitude < near * near) return true;
            return false;
        }

        /// Hướng bắn tới điểm ngắm, giới hạn trong hình nón trước mũi.
        Vector3 AimDir(Vector3 origin) => Vector3.RotateTowards(Forward, (aimPoint - origin).normalized, AimCone * Mathf.Deg2Rad, 0);

        void Shoot()
        {
            nextFire = Time.time + data.fireInterval;
            Reveal();
            if (data.skill1.id == SkillId.PhaseShift) rig?.OpenBays(.45f);
            int n = data.alternateMuzzles ? 1 : muzzles.Count;
            for (int i = 0; i < n; i++)
            {
                var origin = muzzles[(data.alternateMuzzles ? muzzleIndex++ : i) % muzzles.Count].position;
                Projectile.Fire(this, team, origin, AimDir(origin), data.damage, data.bulletSpeed + speed, data.range);
                if (shown) Fx.Flash(origin, GameConfig.TeamColor(team), 1.1f);
            }
            Sfx.Play(data.damage > 100 ? Sfx.Heavy : Sfx.Shoot, Pos, IsPlayer ? .3f : .2f);
        }

        void Reveal() { revealUntil = Time.time + 1; cloakUntil = 0; protectUntil = 0; }

        // ---------------- Kỹ năng ----------------
        public SkillData Skill(int i) => i == 0 ? data.skill1 : data.skill2;
        public float CooldownLeft(int i) => Mathf.Max(0, readyAt[i] - Time.time);
        PlaneController MissileTarget => lockTarget as PlaneController;

        public bool UseSkill(int i, bool force = false)
        {
            if (!Alive || !MatchManager.Playing || !force && CooldownLeft(i) > 0) return false;
            var s = Skill(i);
            readyAt[i] = Time.time + s.cooldown; skillAt = Time.time;
            NetGame.I?.OnSkill(this, i);
            var color = GameConfig.TeamColor(team);
            switch (s.id)
            {
                case SkillId.PhaseShift:
                    slowUntil = revealUntil = 0;
                    dashDir = (Forward + Facing * Vector3.right * strafe).normalized;
                    dashUntil = Time.time + .2f;
                    cloakUntil = Time.time + 3;
                    Fx.Smoke(Pos, new Color(.7f, .35f, 1, .6f), 10, 2);
                    Sfx.Play(Sfx.Dash, Pos, .55f);
                    break;
                case SkillId.Disrupt:
                    Reveal();
                    rig?.OpenBays(.8f);
                    Disrupt(AimDir(Pos));
                    break;
                case SkillId.RepairLink:
                    rig?.LaunchDrones(2.4f);
                    StartCoroutine(RepairLink());
                    break;
                case SkillId.Sanctuary:
                    rig?.ExpandWings(2);
                    foreach (var ally in Planes)
                    {
                        if (!ally.Alive || ally.team != team || (ally.Pos - Pos).sqrMagnitude > 75 * 75) continue;
                        ally.slowUntil = 0;
                        ally.shieldUntil = Mathf.Max(ally.shieldUntil, Time.time + 2);
                        Fx.Ring(ally.Pos, color, 6, .4f);
                    }
                    Fx.Pulse(Pos, new Color(.4f, 1, .92f), 75, .7f);
                    Sfx.Play(Sfx.Heal, Pos, .65f);
                    break;
                case SkillId.Volley:
                    Reveal();
                    rig?.OpenBays(1.25f);
                    StartCoroutine(Volley());
                    break;
                case SkillId.Apocalypse:
                    Reveal();
                    rig?.ExpandWings(2);
                    rig?.OpenBays(2, true);
                    StartCoroutine(Apocalypse(Pos, AimDir(Pos)));
                    break;
                case SkillId.Dash:
                    dashDir = (Forward + Quaternion.Euler(0, heading, 0) * Vector3.right * (strafe * 1.4f)).normalized;
                    dashUntil = Time.time + .32f; dashSpin = strafe > 0 ? -360 : 360;
                    slowUntil = 0; protectUntil = Mathf.Max(protectUntil, Time.time + .35f);
                    Fx.Ring(Pos, color, 9, .35f);
                    Sfx.Play(Sfx.Dash, Pos, .6f);
                    break;
                case SkillId.Missiles:
                    Reveal();
                    for (int m = -1; m <= 1; m++)
                        Projectile.FireMissile(this, Pos, Facing * Quaternion.Euler(-6, m * 24, 0) * Vector3.forward, 95, 120, 330, 8, 2.6f, MissileTarget);
                    Sfx.Play(Sfx.Heavy, Pos, .6f);
                    break;
                case SkillId.Barrage:
                    Reveal();
                    StartCoroutine(Barrage());
                    break;
                case SkillId.Shield:
                    shieldUntil = Time.time + 3.5f;
                    Fx.Ring(Pos, color, 10, .4f);
                    Sfx.Play(Sfx.Heal, Pos, .5f);
                    break;
                case SkillId.BombRun:
                    Reveal();
                    StartCoroutine(BombRun(Pos, AimDir(Pos)));
                    break;
                case SkillId.RailShot:
                    Reveal();
                    RailShot();
                    break;
                case SkillId.Cloak:
                    cloakUntil = Time.time + 5;
                    revealUntil = 0;
                    Fx.Smoke(Pos, new Color(.75f, .7f, 1, .6f), 14, 2);
                    Sfx.Play(Sfx.Dash, Pos, .5f);
                    break;
                case SkillId.HealPulse:
                    foreach (var p in Planes)
                        if (p.team == team && p.Alive && Vector3.Distance(p.Pos, Pos) < 90) p.Heal(p.maxHp * .28f);
                    Fx.Pulse(Pos, new Color(.35f, 1, .45f), 90, .7f);
                    Sfx.Play(Sfx.Heal, Pos, .7f);
                    break;
                case SkillId.Emp:
                    Reveal();
                    foreach (var p in Planes)
                        if (p.team != team && p.Alive && !p.Shielded && !p.Protected && Vector3.Distance(p.Pos, Pos) < 65) p.slowUntil = Time.time + 2.5f;
                    Explode(Pos, 60, 120, team, this);
                    Fx.Pulse(Pos, new Color(.65f, .45f, 1), 65, .55f);
                    Sfx.Play(Sfx.Laser, Pos, .7f);
                    break;
                case SkillId.Mines:
                    for (int m = 0; m < 4; m++) Mine.Drop(this, Pos - Forward * 6, Facing * new Vector3((m - 1.5f) * 9, (m % 2 * 2 - 1) * 5, -16));
                    Sfx.Play(Sfx.Heavy, Pos, .5f);
                    break;
            }
            return true;
        }

        void Disrupt(Vector3 direction)
        {
            var violet = new Color(.77f, .4f, 1);
            Fx.Beam(Pos, Pos + direction * 110, violet);
            Fx.Ring(Pos + direction * 40, violet, 18, .38f);
            foreach (var p in Planes)
            {
                if (!p.Alive || p.team == team || p.Protected) continue;
                Vector3 delta = p.Pos - Pos;
                if (delta.sqrMagnitude > 110 * 110 || Vector3.Dot(delta.normalized, direction) < .9f || !ArenaGrid.Clear(Pos, p.Pos)) continue;
                p.cloakUntil = 0;
                p.revealUntil = Mathf.Max(p.revealUntil, Time.time + 2);
                if (!p.Shielded) p.slowUntil = Mathf.Max(p.slowUntil, Time.time + 2);
                Fx.Beam(Pos, p.Pos, violet);
                p.TakeDamage(150, this);
            }
            Sfx.Play(Sfx.Laser, Pos, .65f);
        }

        // Chọn lại sau mỗi nhịp để drone chuyển sang đồng đội khác khi đã hồi đầy.
        IEnumerator RepairLink()
        {
            var cyan = new Color(.4f, 1, .9f);
            yield return new WaitForSeconds(.35f);
            for (int i = 0; i < 3 && Alive && MatchManager.Playing; i++)
            {
                PlaneController best = null;
                foreach (var p in Planes)
                {
                    if (p == this || p.team != team || !p.Alive || p.Hp >= p.maxHp || (p.Pos - Pos).sqrMagnitude > 100 * 100) continue;
                    if (!best || p.Hp / p.maxHp < best.Hp / best.maxHp) best = p;
                }
                if (!best) best = this;
                best.Heal(best.maxHp * .1f);
                Fx.Beam(rig?.Origin("Drone_Beam_L") ?? Pos, best.Pos, cyan);
                Fx.Beam(rig?.Origin("Drone_Beam_R") ?? Pos, best.Pos, cyan);
                Fx.Ring(best.Pos, cyan, 6, .38f);
                Sfx.Play(Sfx.Heal, best.Pos, .38f);
                yield return new WaitForSeconds(.8f);
            }
        }

        IEnumerator Volley()
        {
            yield return new WaitForSeconds(.36f);
            for (int i = 0; i < 3 && Alive && MatchManager.Playing; i++)
            {
                for (int side = -1; side <= 1; side += 2)
                {
                    var start = rig?.Origin(side < 0 ? "Missile_Launch_L" : "Missile_Launch_R") ?? Pos;
                    var dir = Quaternion.AngleAxis(side * (9 - 3 * i), Facing * Vector3.up) * AimDir(start);
                    Projectile.FireMissile(this, start, dir, 62, 145, 280, 9, 1.35f, MissileTarget);
                    Fx.Flash(start, new Color(1, .55f, .14f), 2);
                }
                Sfx.Play(Sfx.Heavy, Pos, .45f);
                yield return new WaitForSeconds(.22f);
            }
        }

        IEnumerator Apocalypse(Vector3 origin, Vector3 dir)
        {
            var amber = new Color(1, .43f, .07f);
            // Dừng chuỗi ở vách hoặc mặt căn cứ đầu tiên.
            float reach = Physics.Raycast(origin, dir, out var wall, 144, ObstacleMask) ? wall.distance : 144;
            for (int i = 0; i < 3; i++)
            {
                float distance = Mathf.Min(48 + 48 * i, reach);
                Fx.Ring(origin + dir * distance, amber, 27, .7f + i * .18f);
                if (distance >= reach) break;
            }
            yield return new WaitForSeconds(.7f);
            for (int i = 0; i < 3 && MatchManager.Playing; i++)
            {
                float distance = Mathf.Min(48 + 48 * i, reach);
                var point = origin + dir * distance;
                Fx.Explosion(point, 2.6f);
                Explode(point, 27, 180, team, this);
                if (distance >= reach) break;
                yield return new WaitForSeconds(.18f);
            }
        }

        IEnumerator Barrage()
        {
            for (int i = 0; i < 10 && Alive; i++)
            {
                var spread = Random.insideUnitCircle * 7;
                var origin = Pos + Facing * new Vector3(i % 2 == 0 ? 2.2f : -2.2f, .8f, 0);
                Projectile.FireMissile(this, origin, Quaternion.AngleAxis(spread.x, Vector3.up) * Quaternion.AngleAxis(spread.y, Facing * Vector3.right) * AimDir(origin), 48, 150, 260, 6, .9f, MissileTarget);
                Sfx.Play(Sfx.Shoot, Pos, .4f);
                yield return new WaitForSeconds(.08f);
            }
        }

        IEnumerator BombRun(Vector3 origin, Vector3 dir)
        {
            const float r = 15;
            for (int i = 0; i < 6; i++) Fx.Ring(origin + dir * (32 + i * 20), new Color(1, .5f, .1f), r, .4f + i * .1f);
            yield return new WaitForSeconds(.35f);
            for (int i = 0; i < 6; i++)
            {
                var p = origin + dir * (32 + i * 20);
                Fx.Explosion(p, 2);
                Explode(p, r, 125, team, this);
                yield return new WaitForSeconds(.09f);
            }
        }

        void RailShot()
        {
            float len = 420; var a = muzzles[0].position; var f = AimDir(a);
            if (Physics.Raycast(Pos, f, out var wall, len, ObstacleMask))
            {
                len = wall.distance;
                var d = wall.collider.GetComponentInParent<Damageable>();
                if (d && d.HostileTo(team)) d.TakeDamage(330, this);
            }
            for (int i = All.Count - 1; i >= 0; i--)
            {
                if (i >= All.Count || All[i] is BaseCore || !All[i].Alive || !All[i].HostileTo(team)) continue;
                var p = All[i]; var v = p.Pos - Pos; float t = Vector3.Dot(v, f);
                if (t > 0 && t < len + 2 && (v - f * t).magnitude < p.radius + 2.2f) { p.TakeDamage(330, this); Fx.Spark(p.Pos, Color.white, 14, 9); }
            }
            Fx.Beam(a, Pos + f * len, GameConfig.TeamColor(team));
            Fx.Spark(Pos + f * len, GameConfig.TeamColor(team), 12, 7);
            Sfx.Play(Sfx.Laser, Pos, .8f);
        }

        public void Heal(float amount)
        {
            if (!Alive || Hp >= maxHp || NetGame.IsClient) return;
            amount = Mathf.Min(amount, maxHp - Hp);
            Hp += amount;
            if (IsPlayer && amount > 20) HUD.I.Popup(Pos, "+" + Mathf.RoundToInt(amount), new Color(.4f, 1, .5f));
            if (amount > 20) Fx.Spark(Pos, new Color(.35f, 1, .45f), 10, 4);
        }

        public override void TakeDamage(float amount, PlaneController source)
        {
            if (Protected || NetGame.IsClient) return;
            if (Shielded) amount *= .25f;
            base.TakeDamage(amount, source);
            if (IsPlayer) CameraRig.Shake(.15f);
        }

        protected override void Die(PlaneController source)
        {
            Deaths++;
            float respawn = MatchManager.I.config.respawnSeconds + Mathf.Min(7, MatchManager.I.Elapsed / 30);
            RespawnAt = Time.time + respawn;
            Fx.Explosion(Pos, 2.6f);
            shieldFx.SetActive(false);
            SetShown(false);
            col.enabled = false;
            steer = Vector2.zero; strafe = 0; fire = boost = brake = Boosting = false;
            MatchManager.I.OnPlaneKilled(this, source);
        }

        // ---------------- Đồng bộ qua mạng ----------------
        public void MakeRemote() { Remote = true; col.isTrigger = true; }
        public void MakeLocal() { Remote = false; col.isTrigger = false; }

        /// Vị trí đoán ở thời điểm này, dựa trên gói tin gần nhất.
        Vector3 Predicted => netPos + netVel * Mathf.Min(Time.time - netAt, .35f);

        void Follow(float dt)
        {
            float k = 1 - Mathf.Exp(-14 * dt);
            heading = Mathf.LerpAngle(heading, netHeading, k); pitch = Mathf.Lerp(pitch, netPitch, k);
            speed = Mathf.Min(netVel.magnitude, data.speed * BoostFactor * 1.2f);
            if (assist && lockTarget) aimPoint = PlayerInput.Lead(this, lockTarget);
        }

        void FollowBody()
        {
            var off = Predicted - rb.position;
            if (off.sqrMagnitude > 45 * 45) { rb.position = transform.position = Predicted; foreach (var t in trails) t.Clear(); off = Vector3.zero; }
            rb.linearVelocity = (Time.time - netAt < .35f ? netVel : Vector3.zero) + off * 9;
        }

        /// Đường bay và cò súng. Khách gửi máy bay của mình, chủ phòng gửi cả sáu chiếc.
        public void WriteMotion(BinaryWriter w)
        {
            w.Write((byte)Deaths);
            w.Write((byte)((Boosting ? 1 : 0) | (brake ? 2 : 0) | (fire ? 4 : 0) | (assist ? 8 : 0)));
            w.Write(Remote ? Predicted : Pos); w.Half(Velocity);
            w.Half(heading); w.Half(pitch); w.Half(yawRate); w.Half(pitchRate); w.Half(strafe);
            w.Half(aimPoint); w.Write(MatchManager.I.IdOf(lockTarget));
        }

        public void ReadMotion(BinaryReader r, bool needAlive)
        {
            byte life = r.ReadByte(), f = r.ReadByte();
            var p = r.Vec3(); var v = r.Half3();
            float h = r.Half(), pi = r.Half(), yr = r.Half(), pr = r.Half(), st = r.Half(); var aim = r.Half3(); var target = MatchManager.I.ById(r.ReadByte());
            // Gói của mạng trước đó tới trễ thì bỏ.
            if (!Remote || life != (byte)Deaths || needAlive && !Alive) return;
            Boosting = (f & 1) != 0; brake = (f & 2) != 0; fire = (f & 4) != 0; assist = (f & 8) != 0;
            netPos = p; netVel = v; netHeading = h; netPitch = Mathf.Clamp(pi, -89, 89); netAt = Time.time;
            yawRate = yr; pitchRate = pr; strafe = Mathf.Clamp(st, -1, 1); aimPoint = aim; lockTarget = target;
        }

        public void WriteAim(BinaryWriter w)
        {
            w.Half(heading); w.Half(pitch); w.Half(strafe); w.Write(aimPoint); w.Write(assist); w.Write(MatchManager.I.IdOf(lockTarget));
        }
        public void ReadAim(BinaryReader r)
        {
            heading = netHeading = r.Half(); pitch = netPitch = Mathf.Clamp(r.Half(), -89, 89); strafe = Mathf.Clamp(r.Half(), -1, 1);
            aimPoint = r.Vec3(); assist = r.ReadBoolean(); lockTarget = MatchManager.I.ById(r.ReadByte());
            if (assist && lockTarget) aimPoint = PlayerInput.Lead(this, lockTarget);
        }

        /// Máu và trạng thái, chỉ chủ phòng ghi.
        public void WriteState(BinaryWriter w)
        {
            w.Write((byte)Deaths); w.Half(Hp > 0 ? Mathf.Max(Hp, .1f) : 0); w.Write((byte)Kills); w.Half(DamageDealt / 10);
            foreach (float t in new[] { shieldUntil, slowUntil, cloakUntil, protectUntil, revealUntil }) w.Half(Mathf.Max(0, t - Time.time));
        }

        public void ReadState(BinaryReader r)
        {
            byte life = r.ReadByte(); float hp = r.Half(); Kills = r.ReadByte(); DamageDealt = r.Half() * 10;
            float shield = r.Half(), slow = r.Half(), cloak = r.Half(), protect = r.Half(), reveal = r.Half();
            if (life != (byte)Deaths) return;                       // tin bị hạ đi đường riêng, chờ nó tới
            if (!Alive) { if (hp <= 0) return; Spawn(); }
            else if (hp <= 0) return;
            if (hp > Hp + 20) { if (IsPlayer) HUD.I.Popup(Pos, "+" + Mathf.RoundToInt(hp - Hp), new Color(.4f, 1, .5f)); Fx.Spark(Pos, new Color(.35f, 1, .45f), 10, 4); }
            Hp = hp;
            // Kỹ năng vừa bấm có hiệu lực ngay ở máy mình, chưa để chủ phòng ghi đè.
            if (IsPlayer && Time.time < skillAt + .7f) return;
            shieldUntil = Time.time + shield; slowUntil = Time.time + slow; cloakUntil = Time.time + cloak; protectUntil = Time.time + protect; revealUntil = Time.time + reveal;
        }

        public void NetDie(PlaneController killer, float respawnIn)
        {
            if (Alive) { Hp = 0; Die(killer); } else { Deaths++; MatchManager.I.OnPlaneKilled(this, killer); }
            RespawnAt = Time.time + respawnIn;
        }
    }
}
