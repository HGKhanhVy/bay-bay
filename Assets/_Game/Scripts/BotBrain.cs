using System.Collections.Generic;
using UnityEngine;

namespace BayBay
{
    /// Bot: bay theo đường A* tới căn cứ địch, bám đuôi khi gặp địch, bổ nhào rồi tách ra, rút về hồi máu khi yếu.
    [RequireComponent(typeof(PlaneController))]
    public class BotBrain : MonoBehaviour
    {
        public float aimError = .05f, reaction = .45f, sight = 190;
        public Vector3 lane;

        PlaneController me;
        readonly List<Vector3> path = new();
        PlaneController target;
        Vector3 goal, error, breakDir, checkPos;
        float nextThink, nextPath, breakUntil, seenAt, jinkUntil, jink, lastHp, orbit, checkAt;
        bool retreating, laneDone, direct;

        void Awake() { me = GetComponent<PlaneController>(); orbit = Random.value * 360; }

        BaseCore Foe => MatchManager.I.BaseOf(me.team == Team.Blue ? Team.Red : Team.Blue);

        void Update()
        {
            if (!MatchManager.Playing || !me.Alive) { me.steer = Vector2.zero; me.strafe = 0; me.fire = me.boost = me.brake = false; laneDone = false; path.Clear(); target = null; breakUntil = 0; return; }
            if (Time.time >= nextThink) { nextThink = Time.time + Random.Range(.2f, .35f); Think(); }
            if (me.Hp < lastHp - 1 && Time.time > jinkUntil + 1.5f) { jinkUntil = Time.time + Random.Range(.5f, 1.1f); jink = Random.value < .5f ? -1 : 1; }
            lastHp = me.Hp;
            Unstick();
            Move();
            AimAndFire();
        }

        /// Kẹt vào góc vách thì thoát về hướng thoáng nhất.
        void Unstick()
        {
            if (Time.time < checkAt) return;
            checkAt = Time.time + 1;
            bool stuck = Vector3.Distance(me.Pos, checkPos) < 11; checkPos = me.Pos;
            if (!stuck || Time.time < breakUntil) return;
            float best = -1;
            for (int a = 0; a < 360; a += 30)
            {
                var d = Quaternion.Euler(0, a, 0) * Vector3.forward;
                float free = Physics.SphereCast(me.Pos, .8f, d, out var h, 90, Damageable.ObstacleMask) ? h.distance : 90;
                if (free > best) { best = free; breakDir = d; }
            }
            breakUntil = Time.time + 1.4f;
        }

        void Think()
        {
            float hp = me.Hp / me.maxHp;
            if (hp < .28f) retreating = true; else if (hp > .85f) retreating = false;

            // Khi đã áp sát căn cứ địch thì ưu tiên bắn căn cứ, chỉ đánh trả địch ở gần.
            bool sieging = !retreating && Vector3.Distance(me.Pos, Foe.Pos) < me.data.range;
            PlaneController best = null; float bs = sieging ? 70 : sight;
            foreach (var p in PlaneController.Planes)
            {
                if (p.team == me.team || !p.Alive || !p.VisibleTo(me.team)) continue;
                float ahead = Vector3.Dot(me.Forward, (p.Pos - me.Pos).normalized);
                float score = Vector3.Distance(p.Pos, me.Pos) * (.6f + .4f * p.Hp / p.maxHp) * (1.35f - .35f * ahead);
                if (p == target) score *= .8f;
                if (score < bs) { bs = score; best = p; }
            }
            if (best != target) { target = best; seenAt = Time.time; }
            me.lockTarget = target;
            error = Random.insideUnitSphere;

            var home = MatchManager.I.BaseOf(me.team).Pos;
            if (retreating)
            {
                orbit += 12;
                goal = home + Quaternion.Euler(0, orbit, 0) * Vector3.forward * 42;
                float bd = Vector3.Distance(me.Pos, home);
                foreach (var r in RepairKit.All)
                {
                    float d = Vector3.Distance(me.Pos, r.transform.position);
                    if (r.Ready && d < bd) { bd = d; goal = r.transform.position; }
                }
            }
            else if (target) goal = target.Pos + target.Velocity * .4f;
            else
            {
                if (!laneDone && Damageable.Flat(me.Pos - lane).magnitude < 45) laneDone = true;
                goal = laneDone ? Foe.Pos + Vector3.up * Mathf.Sin(orbit) * 10 : lane;
            }
            direct = Time.time > me.WallTouchedAt + 1.5f && ArenaGrid.Clear(me.Pos, Vector3.MoveTowards(goal, me.Pos, laneDone && !target && !retreating ? Foe.radius + 6 : 1), 4);
            Skills();
        }

        void Skills()
        {
            float d = target ? Vector3.Distance(target.Pos, me.Pos) : 999;
            bool los = target && ArenaGrid.Clear(me.Pos, target.Pos);
            bool hitBase = Vector3.Distance(me.Pos, Foe.Pos) < 170 && Ahead(Foe.Pos, .97f);
            for (int i = 0; i < 2; i++)
            {
                if (me.CooldownLeft(i) > 0 || Random.value < .45f) continue;
                bool use = me.Skill(i).id switch
                {
                    SkillId.PhaseShift => (retreating || Time.time < jinkUntil) && d < 145,
                    SkillId.Disrupt => !me.Cloaked && los && d < 105 && Ahead(target.Pos, .87f),
                    SkillId.RepairLink => AllyHurt() || me.Hp < me.maxHp * .68f,
                    SkillId.Sanctuary => d < 115 && !me.Shielded && (AllyHurt() || me.Hp < .72f * me.maxHp),
                    SkillId.Volley => los && d < 195 && Ahead(target.Pos, .88f) || hitBase,
                    SkillId.Apocalypse => los && d < 150 && d > 30 && Ahead(target.Pos, .94f) || hitBase,
                    SkillId.Dash => (retreating && d < 130) || Time.time < jinkUntil,
                    SkillId.Missiles => los && d < 200 && Ahead(target.Pos, .8f),
                    SkillId.Barrage => los && d < 170 && Ahead(target.Pos, .95f) || hitBase,
                    SkillId.Shield => d < 130 && me.Hp < me.maxHp * .7f,
                    SkillId.BombRun => los && d > 25 && d < 130 && Ahead(target.Pos, .985f) || hitBase,
                    SkillId.RailShot => los && d < 320 && Ahead(target.Pos, .95f),
                    SkillId.Cloak => retreating && d < 170,
                    SkillId.HealPulse => me.Hp < me.maxHp * .65f || AllyHurt(),
                    SkillId.Emp => d < 50,
                    SkillId.Mines => target && d < 90 && !Ahead(target.Pos, -.3f),
                    _ => false
                };
                if (!use) continue;
                if (me.Skill(i).id is SkillId.Disrupt or SkillId.Volley or SkillId.Apocalypse)
                    me.aimPoint = hitBase ? Foe.Pos : PlayerInput.Lead(me, target);
                me.UseSkill(i);
            }
        }

        bool Ahead(Vector3 p, float dot) => Vector3.Dot(me.Forward, (p - me.Pos).normalized) > dot;

        bool AllyHurt()
        {
            foreach (var p in PlaneController.Planes)
                if (p != me && p.team == me.team && p.Alive && p.Hp < p.maxHp * .5f && Vector3.Distance(p.Pos, me.Pos) < 90) return true;
            return false;
        }

        void Move()
        {
            me.boost = me.brake = false; me.strafe = Time.time < jinkUntil ? jink : 0;
            Vector3 dir;
            float foeDist = Vector3.Distance(me.Pos, Foe.Pos);
            if (Time.time < breakUntil) { dir = breakDir; me.boost = true; }
            else if (!retreating && target && Vector3.Distance(target.Pos, me.Pos) < 26) { Break(target.Pos, 1.1f); dir = breakDir; }
            else if (!retreating && foeDist < 62) { Break(Foe.Pos, 2.1f); dir = breakDir; }
            else
            {
                if (direct) { dir = goal - me.Pos; path.Clear(); nextPath = 0; }
                else
                {
                    if (Time.time >= nextPath) { nextPath = Time.time + Random.Range(.6f, .9f); ArenaGrid.I.FindPath(me.Pos, goal, path); }
                    while (path.Count > 1 && Damageable.Flat(path[^1] - me.Pos).magnitude < 15) path.RemoveAt(path.Count - 1);
                    // Nhìn trước vài ô để bay mượt thay vì gãy khúc.
                    int look = path.Count - 1;
                    for (int i = 0; i < 4 && look > 0 && ArenaGrid.Clear(me.Pos, path[look - 1], 4.5f); i++) look--;
                    var next = path.Count > 0 ? path[look] : goal;
                    next.y = Mathf.Lerp(me.Pos.y, goal.y, .4f);
                    dir = next - me.Pos;
                }
                me.boost = (retreating || !target && foeDist > 260) && me.Energy > .4f;
            }

            // Tách khỏi đồng đội để không dính chùm.
            dir.Normalize();
            foreach (var p in PlaneController.Planes)
            {
                if (p == me || p.team != me.team || !p.Alive) continue;
                var away = me.Pos - p.Pos;
                if (away.sqrMagnitude < 14 * 14) dir += away.normalized * .5f;
            }
            if (Time.time < me.WallTouchedAt + .45f) dir = (me.WallNormal * 1.2f + Vector3.ProjectOnPlane(dir, me.WallNormal)).normalized; // vừa chạm vách: rời ra trước đã
            else Avoid(ref dir);

            var local = Quaternion.Inverse(Quaternion.Euler(0, me.Facing.eulerAngles.y, 0)) * dir;
            float yaw = Mathf.Atan2(local.x, local.z) * Mathf.Rad2Deg, pit = Mathf.Asin(Mathf.Clamp(dir.normalized.y, -1, 1)) * Mathf.Rad2Deg - me.Pitch;
            me.steer = new Vector2(Mathf.Clamp(yaw / 28, -1, 1), Mathf.Clamp(pit / 22, -1, 1));
            if (Mathf.Abs(yaw) > 70) { me.brake = true; me.boost = false; }
        }

        void Break(Vector3 from, float time)
        {
            var side = Vector3.Cross(Vector3.up, me.Forward).normalized * (Random.value < .5f ? -1 : 1);
            breakDir = (me.Forward * .35f + side + Vector3.up * Random.Range(-.35f, .45f)).normalized;
            if (Vector3.Dot(breakDir, (from - me.Pos).normalized) > .5f) breakDir = (side - me.Forward * .2f).normalized;
            breakUntil = Time.time + time;
        }

        void Avoid(ref Vector3 dir)
        {
            float look = 30 + me.Velocity.magnitude * .55f;
            if (!Physics.SphereCast(me.Pos, 4, me.Forward, out var hit, look, Damageable.ObstacleMask)) return;
            float best = hit.distance; Vector3 pick = Vector3.zero;
            foreach (int a in new[] { 35, -35, 70, -70, 110, -110 })
            {
                var d = Quaternion.Euler(0, a, 0) * Damageable.Flat(me.Forward).normalized;
                float free = Physics.SphereCast(me.Pos, 3.5f, d, out var h, look, Damageable.ObstacleMask) ? h.distance : look;
                free += Vector3.Dot(d, dir) * 14; // nghiêng về phía cần đi
                if (free > best + 4) { best = free; pick = d; }
            }
            if (pick == Vector3.zero) return;
            float urgent = 1 - hit.distance / look;
            dir = Vector3.Slerp(dir.normalized, pick, Mathf.Clamp01(.35f + urgent));
            if (hit.distance < 24) { me.brake = true; me.boost = false; }
        }

        void AimAndFire()
        {
            me.fire = false;
            if (me.Cloaked && me.Skill(0).id == SkillId.PhaseShift) return;
            if (target && target.Alive)
            {
                float d = Vector3.Distance(target.Pos, me.Pos);
                me.aimPoint = PlayerInput.Lead(me, target) + error * (d * aimError + 1);
                me.fire = d < me.data.range * .9f && Time.time > seenAt + reaction && Ahead(target.Pos, .9f) && ArenaGrid.Clear(me.Pos, target.Pos);
                if (me.fire) return;
            }
            float bd = Vector3.Distance(Foe.Pos, me.Pos) - Foe.radius;
            if (bd < me.data.range * .9f && Ahead(Foe.Pos, .85f) && ArenaGrid.Clear(me.Pos, Vector3.MoveTowards(Foe.Pos, me.Pos, Foe.radius + 3))) { me.aimPoint = Foe.Pos + error * 4; me.fire = true; }
        }
    }
}
