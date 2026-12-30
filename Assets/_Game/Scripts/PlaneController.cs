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
        public const float SpeedScale = .62f;
        const float BoostFactor = 1.5f, BrakeFactor = .42f, MaxPitch = 55, AimCone = 38;
        public float CruiseSpeed => data.speed * SpeedScale;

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
        public float Heading => heading;
        public float Pitch => pitch;
        public Quaternion Facing => Quaternion.Euler(-pitch, heading, 0);
        public Vector3 Forward => Facing * Vector3.forward;
        public Vector3 Velocity => Remote ? netVel : rb.linearVelocity;
        /// Chỗ ngồi trong phòng (0-5) khi chơi chung.
        public int Slot { get; set; }
        /// Máy bay do máy khác lái: đường bay chép theo gói tin thay vì tự tính.
        public bool Remote { get; private set; }
        public bool Shielded => Time.time < shieldUntil;
        public bool Slowed => Time.time >= lightUntil && Time.time < slowUntil;
        public bool Cloaked => Time.time < cloakUntil;
        public bool Protected => Time.time < protectUntil || Evading;
        public bool InCloud { get; private set; }
        public Vector3 WallNormal { get; private set; }
        public float WallTouchedAt { get; private set; } = -9;

        readonly float[] readyAt = new float[4];
        readonly List<Transform> rotors = new(), barrels = new(), muzzles = new(), flames = new();
        readonly List<float> flameSize = new();
        Rigidbody rb;
        Collider col;
        Renderer[] renderers;
        TrailRenderer[] trails;
        Transform wingL, wingR;
        SpecialistRig rig;
        readonly List<Transform> exhaustPorts = new();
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
            BindVisual();
        }

        void BindVisual(int stage = 1)
        {
            int sweep = AircraftEvolution.Sweep(data.name,stage);
            rotors.Clear(); barrels.Clear(); muzzles.Clear();
            wingL = wingR = null;
            renderers = visual.GetComponentsInChildren<Renderer>();
            foreach (var t in visual.GetComponentsInChildren<Transform>())
            {
                if (t.name.StartsWith("PropY")) rotors.Add(t);
                if (t.name.StartsWith("Barrels")) barrels.Add(t);
                if (t.name.StartsWith("Muzzle")) muzzles.Add(t);
                if (sweep==0 && t.name == "Wing_Left") wingL = t;
                if (sweep==0 && t.name == "Wing_Right") wingR = t;
            }
            if (muzzles.Count == 0) muzzles.Add(visual);
            rig = SpecialistRig.Find(visual, sweep);
        }

        protected override void OnEnable() { base.OnEnable(); Planes.Add(this); }
        protected override void OnDisable() { base.OnDisable(); Planes.Remove(this); }

        PlaneData runtimeData;
        float supportPower=1;
        void OnDestroy(){if(runtimeData) Destroy(runtimeData);}

        public void Setup(Team t, Vector3 spawn, string displayName, bool player, int remoteStar = 1)
        {
            int stage = player ? AircraftEvolution.Owned(data.name) : remoteStar;
            if (AircraftEvolution.Apply(visual, data.name, stage)) BindVisual(stage);
            if(player && !NetGame.Online && AuthClient.LoggedIn)
            {
                var record=System.Array.Find(AuthClient.OwnedAircrafts,a=>a.aircraftId==data.name);
                if(record?.upgrades!=null)
                {
                    var source=data;
                    data=runtimeData=Instantiate(source);
                    data.name=source.name;
                    var stats=new WorkshopStats(record);
                    data.maxHp*=stats.hp;
                    data.turn*=stats.turn;
                    data.speed*=stats.speed;
                    data.damage*=stats.damage;
                    if(data.roleId==4) supportPower=stats.support;
                    maxHp=data.maxHp;
                }
            }
            team = t; ConfigureFlight(); DisplayName = displayName; IsPlayer = player; spawnPoint = spawn; name = displayName;
            if (data.name == "Seraph" && stage >= 4) CameraClearance = 1.65f;
            if (data.name == "Mirage" && stage == 4) CameraClearance = 4.2f;
            Fx.Tint(visual, t, true);
            var points = visual.GetComponentsInChildren<Transform>();
            trails = points.Where(p => p.name.StartsWith("Wing_Trail")).Select(p => Fx.Trail(p)).ToArray();
            foreach (var p in points.Where(p => p.name.StartsWith("Engine_Exhaust")))
            {
                exhaustPorts.Add(p);
                var flame=Fx.Flame(visual, p.position, t);
                flames.Add(flame);
                if(Signature!=null) Fx.PaintJet(flame.GetComponent<Renderer>(),Signature.Core);
                flameSize.Add(p.name.EndsWith("C") ? .95f : p.name.EndsWith("2") ? .4f : .6f);
            }
            renderers = renderers.Concat(flames.Select(f => (Renderer)f.GetComponent<MeshRenderer>())).ToArray();
            shieldFx = Fx.ShieldBubble(transform, t, 10);
            Spawn();
        }

        void Spawn()
        {
            ResetFlightSkills(); ResetCombat();
            Hp = maxHp; Energy = 1; exhausted = false;
            phase=burning=guard=closePass=false;
            transform.position = spawnPoint; rb.position = spawnPoint;
            heading = TrialFlight.Active && IsPlayer ? TrialFlight.Active.Yaw : team == Team.Blue ? 90 : -90;
            pitch = 0;
            yawRate = pitchRate = 0; speed = CruiseSpeed;
            rb.linearVelocity = Forward * speed;
            aimPoint = spawnPoint + Forward * 100;
            protectUntil = Time.time + 2.5f;
            slowUntil = cloakUntil = shieldUntil = dashUntil = 0;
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
            if (MatchManager.Playing) CombatFrame(dt);
            if (Remote) Follow(dt); else if (MatchManager.Playing) Steer(dt);
            Animate(dt);

            InCloud = CloudZone.Contains(Pos);
            shieldFx.SetActive(Shielded || Protected && (!TrialFlight.Active || Evading) && Time.time % .3f < .18f);
            var pt = MatchManager.I.Player;
            SetShown(!pt || VisibleTo(pt.team));
            FlightFeedback();

            if (Jammed) {lockTarget=null;assist=false;}
            if (fire && Time.time>=rollEnd && MatchManager.Playing && Time.time >= nextFire) Shoot();
            if (Slowed && Random.value < dt * 20) Fx.Spark(Pos, new Color(.6f, .5f, 1), 1, 3);
        }

        void Steer(float dt)
        {
            steer = Vector2.ClampMagnitude(steer, 1.2f);
            // Bay chậm thì quay đầu gắt hơn.
            float agility = (Time.time < netUntil ? .65f : 1) * data.turn * (Boosting ? .72f : brake ? 1.3f : 1) * (Slowed ? (data.name=="Anvil"?.79f:.7f) : 1);
            yawRate = Mathf.Lerp(yawRate, steer.x * agility, 1 - Mathf.Exp(-7 * dt));
            pitchRate = Mathf.Lerp(pitchRate, steer.y * agility * .8f, 1 - Mathf.Exp(-7 * dt));
            heading = Mathf.Repeat(heading + yawRate * dt, 360);
            pitch = Mathf.Clamp(pitch + pitchRate * dt, -MaxPitch, MaxPitch);
            if (Mathf.Abs(steer.y) < .08f) pitch = Mathf.MoveTowards(pitch, 0, 14 * dt);
            // Gần trần hoặc đáy hẻm thì tự ghìm mũi lại.
            float maxP = Mathf.Clamp((ArenaGrid.CeilY - Pos.y) * 4, -8, MaxPitch), minP = Mathf.Clamp((ArenaGrid.FloorY - Pos.y) * 4, -MaxPitch, 8);
            if (pitch > maxP) pitch = Mathf.MoveTowards(pitch, maxP, 190 * dt);
            if (pitch < minP) pitch = Mathf.MoveTowards(pitch, minP, 190 * dt);

            Boosting = !Slowed && boost && !brake && !exhausted && Energy > 0;
            Energy = Mathf.Clamp01(Energy + (Boosting ? -dt / 3.2f : dt / 5));
            if (Energy <= 0) exhausted = true; else if (Energy > .25f) exhausted = false;
            float cruise = CruiseSpeed*SpeedBonus;
            float want = (Time.time < lightUntil ? 1.3f : 1) * cruise * (Boosting ? BoostFactor : brake ? BrakeFactor : 1) * (Slowed ? (data.name=="Anvil"?.65f:.5f) : 1) * (Cloaked ? 1.2f : 1);
            speed = Mathf.MoveTowards(speed, want, cruise * (speed < want ? 2.2f : 1.8f) * dt);
        }

        void Animate(float dt)
        {
            float k = 1 - Mathf.Exp(-6 * dt);
            roll = Mathf.Lerp(roll, -Mathf.Clamp(yawRate / data.turn, -1, 1) * 62 - strafe * 34, k);
            nose = Mathf.Lerp(nose, -Mathf.Clamp(pitchRate / data.turn, -1, 1) * 18, k);
            fold = Mathf.Lerp(fold, Boosting || Time.time < dashUntil ? 1 : brake ? -.25f : 0, k);
            dashSpin = Mathf.MoveTowards(dashSpin, 0, 760 * dt);
            visual.localRotation = Facing * Quaternion.Euler(nose, 0, roll + (flipAxis?0:dashSpin)) * Quaternion.Euler(flipAxis?dashSpin:0,0,0);
            visual.localPosition = Vector3.up * (Mathf.Sin(Time.time * 2.2f + GetInstanceID() % 7) * .15f);
            if (wingR) wingR.localRotation = Quaternion.Euler(data.wingTilt * fold, data.wingFold * fold, 0);
            if (wingL) wingL.localRotation = Quaternion.Euler(data.wingTilt * fold, -data.wingFold * fold, 0);
            rig?.Animate(dt, yawRate / data.turn, Cloaked || (racer != null && racer.Cloaked),fold);
            foreach (var r in rotors) r.Rotate(0, 1700 * dt, 0, Space.Self);
            barrelSpin = Mathf.MoveTowards(barrelSpin, fire ? 1500 : 0, 2600 * dt);
            foreach (var b in barrels) b.Rotate(0, 0, barrelSpin * dt, Space.Self);
            float refMax = (racer != null ? data.speed : CruiseSpeed) * BoostFactor;
            float thrust = Mathf.Lerp(.35f, 1.6f, speed / refMax);
            for (int i = 0; i < flames.Count; i++)
            {
                float s = flameSize[i];
                if (CameraClearance > 0)
                {
                    flames[i].position = exhaustPorts[i].position;
                    s *= .56f;
                }
                float radius=s*.62f*(Signature?.Width ?? 1);
                flames[i].localScale = new Vector3(radius, radius, s * 5.2f * (Signature?.Length ?? 1) * thrust * Random.Range(.85f, 1.15f));
            }
        }

        void FixedUpdate()
        {
            if (racer != null) return;
            if (!Alive || !MatchManager.Playing) { rb.linearVelocity = Vector3.zero; return; }
            if (Remote) { FollowBody(); return; }
            var v = Time.time < dashUntil ? dashDir * rushSpeed : Forward * speed + Quaternion.Euler(0, heading, 0) * Vector3.right * (strafe * CruiseSpeed * .55f);
            ApplyImpulse(ref v);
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
            Sfx.Play("Crash", Pos, .5f);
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
            v += n * (CruiseSpeed * .45f);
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
            nextFire = Time.time + data.fireInterval/FireRate;
            float power=PrimaryDamage();
            bool tag=data.name=="PhantomX" && (Cloaked || Time.time<ambushEnd);
            concealed=false; ambushEnd=0;
            Reveal();
            int n = data.alternateMuzzles ? 1 : muzzles.Count;
            for (int i = 0; i < n; i++)
            {
                var origin = muzzles[(data.alternateMuzzles ? muzzleIndex++ : i) % muzzles.Count].position;
                Projectile.Fire(this, team, origin, AimDir(origin), power, data.bulletSpeed + speed, data.range,tag);
                if (shown) { Fx.Flash(origin, exhaust, 1.1f); Fx.Streak(origin,Forward*12,exhaust,.28f,.065f); }
            }
            Sfx.Play(Signature?.Gun ?? (data.damage > 100 ? "Cannon" : data.skill1.id is SkillId.VoidPulse or SkillId.RepairLink ? "Plasma" : Sfx.Shoot), Pos, IsPlayer ? .3f : .2f);
        }

        void Reveal() { revealUntil = Time.time + 1; cloakUntil = 0; protectUntil = 0; }

        // ---------------- Kỹ năng ----------------
        public SkillData Skill(int i) => data.Slot(i);
        public float CooldownLeft(int i) => Mathf.Max(0, (i == 1 && Time.time < returnUntil ? nextSlip : i==3 && Recast ? 0 : readyAt[i]) - Time.time);
        PlaneController MissileTarget => Jammed ? null : lockTarget as PlaneController;

        public bool UseSkill(int i, bool force = false)
        {
            if (!Alive || !MatchManager.Playing || (uint)i>=4 || !force && (!CanCast(i) || CooldownLeft(i) > 0)) return false;
            var s = Skill(i);
            if(i==2 && Time.time<rollEnd && !force)return false;
            Spend(i,s);
            skillAt = Time.time;
            NetGame.I?.OnSkill(this, i);
            var color = GameConfig.TeamColor(team);
            SkillFeedback(s.id);
            switch (s.id)
            {
                case SkillId.Dash:
                    dashDir = (Forward + Quaternion.Euler(0, heading, 0) * Vector3.right * (strafe * 1.4f)).normalized;
                    flipAxis=false; rushSpeed=125; dashUntil = Time.time + .32f; dashSpin = strafe > 0 ? -360 : 360;
                    slowUntil = 0; protectUntil = Mathf.Max(protectUntil, Time.time + .35f);
                    Fx.Ring(Pos, color, 9, .35f);

                    break;
                case SkillId.Missiles:
                    Reveal();
                    for (int m = -1; m <= 1; m++)
                        Projectile.FireMissile(this, Pos, Facing * Quaternion.Euler(-6, m * 24, 0) * Vector3.forward, 95, 120, 330, 8, 2.6f, MissileTarget);

                    break;
                case SkillId.Barrage:
                    Reveal();
                    StartCoroutine(Barrage());
                    break;
                case SkillId.Shield:
                    BarrierFor(maxHp*.25f,5);
                    Fx.Ring(Pos, color, 10, .4f);

                    break;
                case SkillId.BombRun:
                    Reveal();
                    StartCoroutine(BombRun(Pos, AimDir(Pos)));
                    break;
                case SkillId.RailShot:
                    Reveal();
                    StartCoroutine(Rails(1));
                    break;
                case SkillId.Cloak:
                    cloakUntil = Time.time + 4;
                    revealUntil = 0;
                    Fx.Smoke(Pos, new Color(.75f, .7f, 1, .6f), 14, 2);

                    break;
                case SkillId.HealPulse:
                    foreach (var p in Planes)
                        if (p.team == team && p.Alive && Vector3.Distance(p.Pos, Pos) < 90) GiveHealth(p,.22f);
                    Fx.Pulse(Pos, new Color(.35f, 1, .45f), 90, .7f);

                    break;
                case SkillId.Emp:
                    Reveal();
                    foreach (var p in Planes)
                        if (p.team != team && p.Alive && !p.Shielded && !p.Protected && Vector3.Distance(p.Pos, Pos) < 65) p.slowUntil = Time.time + 2.5f;
                    Explode(Pos, 60, 120, team, this);
                    Fx.Pulse(Pos, new Color(.65f, .45f, 1), 65, .55f);

                    break;
                case SkillId.Mines:
                    for (int m = 0; m < 3; m++) Mine.Drop(this, Pos - Forward * 6, Facing * new Vector3((m - 1) * 9, (m % 2 * 2 - 1) * 5, -16));

                    break;
                case SkillId.PhaseShift:
                    dashDir = (Forward + Quaternion.Euler(0, heading, 0) * Vector3.right * (strafe * 1.4f)).normalized;
                    flipAxis=false; rushSpeed=125; dashUntil = Time.time + .32f; dashSpin = strafe > 0 ? -360 : 360;
                    slowUntil = 0; revealUntil = 0; cloakUntil = Time.time + 3.3f;
                    Fx.Ring(Pos, new Color(.6f, .2f, 1), 9, .35f); Fx.Smoke(Pos, new Color(.55f, .3f, 1, .6f), 14, 2);

                    break;
                case SkillId.Disrupt:
                    Reveal(); rig?.OpenBays(1);
                    Disrupt();
                    break;
                case SkillId.RepairLink:
                    StartCoroutine(RepairLink());
                    break;
                case SkillId.Sanctuary:
                    rig?.ExpandWings(5); StartCoroutine(Field(SkillId.Sanctuary,5));
                    foreach (var p in Planes)
                        if (p.team == team && p.Alive && Vector3.Distance(p.Pos, Pos) < 75) { p.slowUntil = 0; p.shieldUntil = Mathf.Max(p.shieldUntil, Time.time + 2); }
                    Fx.Pulse(rig?.Origin("Sanctuary_Origin") ?? Pos, new Color(.45f, 1, .9f), 75, .7f);

                    break;
                case SkillId.Volley:
                    Reveal(); rig?.OpenBays(1.6f); rig?.ExpandWings(1.8f);
                    StartCoroutine(Volley());
                    break;
                case SkillId.Apocalypse:
                    Reveal(); rig?.OpenBays(2.4f); rig?.OpenBelly(2.4f); rig?.ExpandWings(2.6f);
                    StartCoroutine(Apocalypse(Pos, AimDir(Pos)));
                    break;
                default: CastFleet(s.id); break;
            }
            return true;
        }

        /// Quét hình nón trước mũi: phá tàng hình, làm chậm và gây sát thương.
        void Disrupt()
        {
            const float reach = 110; var f = AimDir(Pos); var violet = new Color(.7f, .25f, 1);
            for (int i = All.Count - 1; i >= 0; i--)
            {
                if (i >= All.Count || !All[i].Alive || !All[i].HostileTo(team)) continue;
                var d = All[i]; var v = d.Pos - Pos; float dist = v.magnitude;
                if (dist - d.radius > reach || Vector3.Angle(f, v) > 28 + Mathf.Atan2(d.radius, dist) * Mathf.Rad2Deg) continue;
                if (d is PlaneController p && !p.Protected)
                {
                    p.cloakUntil = 0; p.revealUntil = Time.time + 2;
                    if (!p.Shielded) p.slowUntil = Time.time + 2;
                }
                Fx.Spark(d.Pos, violet, 12, 8);
                d.TakeDamage(150, this);
            }
            for (int i = 1; i <= 4; i++) Fx.Ring(Pos + f * (reach * i / 4), violet, reach * i / 4 * .53f, .2f + i * .08f);
            foreach (var n in new[] { "Disruptor_L", "Disruptor_R" }) { var o = rig?.Origin(n) ?? Pos; Fx.Beam(o, o + f * reach, violet); }

        }

        /// Drone chữa ba đợt, mỗi đợt chọn lại đồng đội yếu nhất ở gần. Không ai cần thì chữa cho mình.
        IEnumerator RepairLink()
        {
            var cyan = new Color(.35f, 1, .85f);
            for (int i = 0; i < 3 && Alive; i++)
            {
                PlaneController weak = this; float low = 1;
                foreach (var p in Planes)
                    if (p != this && p.team == team && p.Alive && p.Hp / p.maxHp < low && Vector3.Distance(p.Pos, Pos) < 100) { weak = p; low = p.Hp / p.maxHp; }
                rig?.LaunchDrones(weak, 1);
                yield return new WaitForSeconds(.35f);
                if (!Alive) yield break;
                if (weak && weak.Alive)
                {
                    if (weak != this && weak.Hp<weak.maxHp && IsPlayer && i==0) Sfx.PlayUI("Assist",.42f);
                    GiveHealth(weak,.1f);
                    foreach (var n in new[] { "Drone_Beam_L", "Drone_Beam_R" }) Fx.Beam(rig?.Origin(n) ?? Pos, weak.Pos, cyan, rig?.Point(n), weak.transform);
                    Fx.Ring(weak.Pos, cyan, 8, .35f);
                    Sfx.Play(Sfx.Heal, weak.Pos, .45f);
                }
                yield return new WaitForSeconds(.45f);
            }
        }

        IEnumerator Volley()
        {
            yield return new WaitForSeconds(.3f);
            for (int i = 0; i < 3 && Alive; i++)
            {
                foreach (var n in new[] { "Missile_Launch_L", "Missile_Launch_R" })
                {
                    var o = rig?.Origin(n) ?? Pos;
                    Projectile.FireMissile(this, o, AimDir(o), 85, 150, 270, 9, 1.2f, MissileTarget);
                }
                Sfx.Play("Rocket", Pos, .52f);
                yield return new WaitForSeconds(.2f);
            }
        }

        IEnumerator Apocalypse(Vector3 origin, Vector3 dir)
        {
            const float r = 22; float reach = 118;
            if (Physics.Raycast(origin, dir, out var wall, reach, ObstacleMask)) reach = wall.distance;
            Vector3 At(int i) => origin + dir * Mathf.Min(reach, 42 + i * 38);
            for (int i = 0; i < 3; i++) Fx.Warning(At(i), r, .75f + i * .28f);
            Sfx.Play("Slam", Pos, .6f);
            yield return new WaitForSeconds(.75f);
            for (int i = 0; i < 3; i++)
            {
                var p = At(i);
                Fx.Explosion(p, 3.2f); Fx.Pulse(p, new Color(1, .5f, .15f), r, .4f);
                Explode(p, r, 180, team, this,true); StartCoroutine(BurnZone(p,r));
                yield return new WaitForSeconds(.28f);
            }
        }

        IEnumerator Barrage(int count=6)
        {
            for (int i = 0; i < count && Alive; i++)
            {
                var spread = new Vector2(Mathf.Lerp(-13,13,(float)i/(count-1)),(i%2==0?1:-1)*2);
                var origin = Pos + Facing * new Vector3(i % 2 == 0 ? 2.2f : -2.2f, .8f, 0);
                Projectile.FireMissile(this, origin, Quaternion.AngleAxis(spread.x, Vector3.up) * Quaternion.AngleAxis(spread.y, Facing * Vector3.right) * AimDir(origin), 48, 150, 260, 6, .9f, MissileTarget,count>6);
                Sfx.Play("Burst", Pos, .4f);
                yield return new WaitForSeconds(.08f);
            }
        }

        IEnumerator BombRun(Vector3 origin, Vector3 dir)
        {
            const float r = 15;
            for (int i = 0; i < 6; i++) Fx.Warning(origin + dir * (32 + i * 20), r, .4f + i * .1f);
            yield return new WaitForSeconds(.35f);
            for (int i = 0; i < 6; i++)
            {
                var p = origin + dir * (32 + i * 20);
                Fx.Explosion(p, 2);
                Explode(p, r, 125, team, this);
                yield return new WaitForSeconds(.09f);
            }
        }

        void RailShot(bool ultimate)
        {
            float len = 420; var a = muzzles[0].position; var f = AimDir(a);
            if (Physics.Raycast(Pos, f, out var wall, len, ObstacleMask))
            {
                len = wall.distance;
                var d = wall.collider.GetComponentInParent<Damageable>();
                if (d && d.HostileTo(team)) if(d is PlaneController victim)victim.Strike(330,this,-f,0,ultimate);else d.TakeDamage(330,this);
            }
            for (int i = All.Count - 1; i >= 0; i--)
            {
                if (i >= All.Count || All[i] is BaseCore || !All[i].Alive || !All[i].HostileTo(team)) continue;
                var p = All[i]; var v = p.Pos - Pos; float t = Vector3.Dot(v, f);
                if (t > 0 && t < len + 2 && (v - f * t).magnitude < p.radius + 2.2f) { if(p is PlaneController victim)victim.Strike(330,this,-f,0,ultimate);else p.TakeDamage(330,this); Fx.Spark(p.Pos, Color.white, 14, 9); }
            }
            Fx.Beam(a, Pos + f * len, GameConfig.TeamColor(team));
            Fx.Spark(Pos + f * len, GameConfig.TeamColor(team), 12, 7);
            Sfx.Play("Crack", Pos, .38f);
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
            Strike(amount,source,source?(source.Pos-Pos).normalized:Vector3.zero);
        }

        internal void Strike(float amount,PlaneController source,Vector3 incoming,float pierce=0,bool ultimate=false)
        {
            if (!Alive || Protected || NetGame.IsClient || !MatchManager.Playing) return;
            amount=Defend(amount,source,incoming,pierce,ultimate);
            base.TakeDamage(amount, source);
            if (IsPlayer) CameraRig.Shake(.15f);
        }

        protected override void Die(PlaneController source)
        {
            Lost(source); Deaths++;
            float respawn = MatchManager.I.config.respawnSeconds + Mathf.Min(7, MatchManager.I.Elapsed / 30);
            RespawnAt = Time.time + respawn;
            Fx.Explosion(Pos, 2.6f, Signature);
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
            speed = Mathf.Min(netVel.magnitude, CruiseSpeed * BoostFactor * 1.2f);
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
            w.Write((sbyte)command); w.Half(heading); w.Half(pitch); w.Half(strafe); w.Write(aimPoint); w.Write(assist); w.Write(MatchManager.I.IdOf(lockTarget));
        }
        public void ReadAim(BinaryReader r)
        {
            command=Mathf.Clamp((int)r.ReadSByte(),-1,2); heading = netHeading = r.Half(); pitch = netPitch = Mathf.Clamp(r.Half(), -89, 89); strafe = Mathf.Clamp(r.Half(), -1, 1);
            aimPoint = r.Vec3(); assist = r.ReadBoolean(); lockTarget = MatchManager.I.ById(r.ReadByte());
            if (assist && lockTarget) aimPoint = PlayerInput.Lead(this, lockTarget);
        }

        /// Máu và trạng thái, chỉ chủ phòng ghi.
        public void WriteState(BinaryWriter w)
        {
            w.Write((byte)Deaths); w.Half(Hp > 0 ? Mathf.Max(Hp, .1f) : 0); w.Write((byte)Kills); w.Half(DamageDealt / 10); w.Half(Charge);w.Half(Barrier);w.Half(Mathf.Max(0,barrierEnd-Time.time));w.Half(Mathf.Max(0,jamEnd-Time.time));w.Half(heat);w.Write(MatchManager.I.IdOf(marked));w.Half(Mathf.Max(0,markEnd-Time.time));
            foreach (float t in new[] { shieldUntil, slowUntil, cloakUntil, protectUntil, netUntil, lightUntil }) w.Half(Mathf.Max(0, t - Time.time));
        }

        public void ReadState(BinaryReader r)
        {
            byte life = r.ReadByte(); float hp = r.Half(); Kills = r.ReadByte(); DamageDealt = r.Half() * 10;
            float meter=r.Half(), armor=r.Half(), ttl=r.Half(), jam=r.Half(), power=r.Half();var mark=MatchManager.I.ById(r.ReadByte()) as PlaneController;float markedFor=r.Half();
            float shield = r.Half(), slow = r.Half(), cloak = r.Half(), protect = r.Half(), tangled = r.Half(), light = r.Half();
            if (life != (byte)Deaths) return;                       // tin bị hạ đi đường riêng, chờ nó tới
            if (!Alive) { if (hp <= 0) return; Spawn(); }
            else if (hp <= 0) return;
            if (hp > Hp + 20) { if (IsPlayer) HUD.I.Popup(Pos, "+" + Mathf.RoundToInt(hp - Hp), new Color(.4f, 1, .5f)); Fx.Spark(Pos, new Color(.35f, 1, .45f), 10, 4); }
            Hp = hp;
            if(!IsPlayer || Time.time>=skillAt+.25f){Charge=meter;barrier=armor;barrierEnd=Time.time+ttl;marked=mark;markEnd=Time.time+markedFor;}
            jamEnd=Time.time+jam;heat=power;
            netUntil = Time.time + tangled; lightUntil = Time.time + light;
            // Kỹ năng vừa bấm có hiệu lực ngay ở máy mình, chưa để chủ phòng ghi đè.
            if (IsPlayer && Time.time < skillAt + .7f) return;
            shieldUntil = Time.time + shield; slowUntil = Time.time + slow; cloakUntil = Time.time + cloak; protectUntil = Time.time + protect;
        }

        public void NetDie(PlaneController killer, float respawnIn)
        {
            if (Alive) { Hp = 0; Die(killer); } else { Deaths++; MatchManager.I.OnPlaneKilled(this, killer); }
            RespawnAt = Time.time + respawnIn;
        }
    }
}
