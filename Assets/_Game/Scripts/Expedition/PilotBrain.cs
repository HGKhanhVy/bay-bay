using UnityEngine;

namespace BayBay
{
    /// Phi công máy cho Viễn chinh: bay tự do trong vùng trời mở, không cần lưới tìm đường như BotBrain. Kiểm thử tự động cũng dùng để lái phe ta.
    [RequireComponent(typeof(PlaneController))]
    public sealed class PilotBrain : MonoBehaviour
    {
        /// Mục tiêu ưu tiên (căn cứ, tàu vận tải); hết thì quay sang phi cơ địch gần nhất.
        public Damageable prey;
        /// Mục tiêu truy kích: chỉ bay vòng tránh né, không đánh.
        public bool runner;
        public bool skills;
        public Vector3? hold;
        public float aimError = .06f, sight = 420, weave = 1;

        PlaneController me; Damageable target; Vector3 error, breakDir, way;
        float nextThink, breakUntil, burstAt, castAt, flank;

        void Awake() { me = GetComponent<PlaneController>(); flank = Random.Range(-1f, 1f); castAt = Time.time + Random.Range(5f, 10f); burstAt = Time.time + Random.value * 3; }

        void Update()
        {
            if (!MatchManager.Playing || !me.Alive) { me.steer = Vector2.zero; me.strafe = 0; me.fire = me.boost = me.brake = false; target = null; return; }
            if (Time.time >= nextThink) { nextThink = Time.time + Random.Range(.2f, .35f); Think(); }
            Move(); Shoot();
        }

        void Think()
        {
            error = Random.insideUnitSphere; var last = target; target = null;
            if (runner) return;
            if (prey && prey.Alive) { target = prey; me.lockTarget = target; return; }
            float best = sight;
            foreach (var d in Damageable.All)
            {
                if (!d.Alive || !d.HostileTo(me.team) || d is EchoTarget or BossController || d is PlaneController p && !p.VisibleTo(me.team)) continue;
                float s = Vector3.Distance(d.Pos, me.Pos) * (1.3f - .3f * Vector3.Dot(me.Forward, (d.Pos - me.Pos).normalized));
                if (d == last) s *= .6f;   // đang đánh ai thì theo tới cùng
                if (s < best) { best = s; target = d; }
            }
            if (!target) foreach (var d in Damageable.All) if (d is BossController && d.Alive && d.HostileTo(me.team)) target = d;
            me.lockTarget = target;
            if (!skills || !target || Time.time < castAt) return;
            float dist = Vector3.Distance(target.Pos, me.Pos);
            if (dist > 170 || Vector3.Dot(me.Forward, (target.Pos - me.Pos).normalized) < .9f) return;
            me.aimPoint = target.Pos; castAt = Time.time + Random.Range(9f, 14f); me.UseSkill(Random.Range(0, 2));
        }

        void Move()
        {
            Vector3 dir; me.boost = me.brake = false; me.strafe = 0;
            var centre = Vector3.up * ExpeditionRun.MidY;
            if (runner)
            {
                if (way == Vector3.zero || Vector3.Distance(way, me.Pos) < 45) { float a = Mathf.Atan2(me.Pos.z, me.Pos.x) + Random.Range(.5f, 1.1f); float r = Random.Range(150, 280); way = new Vector3(Mathf.Cos(a) * r, ExpeditionRun.MidY + Random.Range(-40, 50), Mathf.Sin(a) * r); }
                dir = way - me.Pos; var hunter = MatchManager.I.Player;
                me.boost = hunter && Vector3.Distance(hunter.Pos, me.Pos) < 90 && me.Energy > .3f; me.strafe = Mathf.Sin(Time.time * 1.7f) * .8f;
            }
            else if (Time.time < breakUntil) { dir = breakDir; me.boost = me.Energy > .5f; }
            else if (hold is { } h) dir = Vector3.Distance(h, me.Pos) > 26 ? h - me.Pos : Quaternion.Euler(0, 60, 0) * me.Forward;
            else if (target)
            {
                var v = target.Pos - me.Pos; float gap = v.magnitude - target.radius;
                if (gap < 34)
                {
                    var side = Vector3.Cross(Vector3.up, v).normalized * (flank >= 0 ? 1 : -1);
                    breakDir = (side - v.normalized * .25f + Vector3.up * Random.Range(-.3f, .5f)).normalized; breakUntil = Time.time + Random.Range(1.6f, 2.6f); flank = -flank; dir = breakDir;
                }
                else dir = v + Vector3.Cross(Vector3.up, v).normalized * (flank * Mathf.Min(gap * .35f, 60) * weave);
            }
            else dir = centre - me.Pos + Quaternion.Euler(0, Time.time * 20 + flank * 180, 0) * Vector3.forward * 120;

            var flat = Damageable.Flat(me.Pos); if (flat.magnitude > ExpeditionRun.Radius - 50 && Vector3.Dot(flat, dir) > 0) dir = centre - me.Pos;
            dir.Normalize();
            foreach (var p in PlaneController.Planes) if (p != me && p.team == me.team && p.Alive && (me.Pos - p.Pos).sqrMagnitude < 18 * 18) dir += (me.Pos - p.Pos).normalized * .6f;
            if (Time.time < me.WallTouchedAt + .5f) dir = (me.WallNormal * 1.3f + Vector3.up * .3f).normalized; else Avoid(ref dir);

            var local = Quaternion.Inverse(Quaternion.Euler(0, me.Heading, 0)) * dir;
            float yaw = Mathf.Atan2(local.x, local.z) * Mathf.Rad2Deg, pit = Mathf.Asin(Mathf.Clamp(dir.normalized.y, -1, 1)) * Mathf.Rad2Deg - me.Pitch;
            me.steer = new Vector2(Mathf.Clamp(yaw / 28, -1, 1), Mathf.Clamp(pit / 22, -1, 1));
            if (Mathf.Abs(yaw) > 80) { me.brake = true; me.boost = false; }
        }

        static readonly Vector3[] probes = { new(45, 0), new(-45, 0), new(0, 40), new(0, -40), new(85, 10), new(-85, 10) };
        void Avoid(ref Vector3 dir)
        {
            float look = 34 + me.Velocity.magnitude;
            if (!Physics.SphereCast(me.Pos, 4, me.Forward, out var hit, look, Damageable.ObstacleMask)) return;
            float best = hit.distance; var pick = Vector3.zero;
            foreach (var a in probes)
            {
                var d = Quaternion.Euler(-a.y, me.Heading + a.x, 0) * Vector3.forward;
                float free = (Physics.SphereCast(me.Pos, 3.5f, d, out var o, look, Damageable.ObstacleMask) ? o.distance : look) + Vector3.Dot(d, dir) * 14;
                if (free > best + 4) { best = free; pick = d; }
            }
            if (pick != Vector3.zero) dir = Vector3.Slerp(dir.normalized, pick, Mathf.Clamp01(1.35f - hit.distance / look));
        }

        void Shoot()
        {
            me.fire = false; if (!target || !target.Alive || runner) return;
            // Phe địch bắn theo loạt để người chơi có nhịp phản công.
            if (me.team == Team.Red && Mathf.Repeat(Time.time - burstAt, 2.8f) > 1.5f) return;
            float d = Vector3.Distance(target.Pos, me.Pos) - target.radius;
            me.assist = false; me.aimPoint = PlayerInput.Lead(me, target is PlaneController { Decoy: not null } q ? q.Decoy : target) + error * (d * aimError + .5f);
            me.fire = d < me.data.range * .85f && Vector3.Dot(me.Forward, (target.Pos - me.Pos).normalized) > .9f;
        }
    }
}
