using UnityEngine;

namespace BayBay
{
    /// Căn cứ: có trụ súng tự vệ, hồi máu cho đồng minh ở gần. Mất căn cứ là thua.
    public class BaseCore : Damageable
    {
        public float turretRange = 150, turretDamage = 65, turretInterval = .7f, bulletSpeed = 190, healRadius = 80, healPerSecond = .1f;
        public Transform crystal;
        float nextShot, lastWarn = -99;

        void Start()
        {
            maxHp = Hp = MatchManager.I.config.baseHp;
            Fx.Tint(transform, team, true);
        }

        void Update()
        {
            if (!Alive) return;
            crystal.Rotate(0, 70 * Time.deltaTime, 0, Space.World);
            if (!MatchManager.Playing) return;
            PlaneController target = null; float best = turretRange * turretRange;
            foreach (var p in PlaneController.Planes)
            {
                if (!p.Alive) continue;
                float d = (p.Pos - Pos).sqrMagnitude;
                if (p.team == team) { if (d < healRadius * healRadius) p.Heal(p.maxHp * healPerSecond * Time.deltaTime); }
                else if (d < best && p.VisibleTo(team)) { best = d; target = p; }
            }
            if (target && Time.time >= nextShot)
            {
                nextShot = Time.time + turretInterval;
                var dir = (target.Pos + target.Velocity * (Mathf.Sqrt(best) / bulletSpeed) + Random.insideUnitSphere * 3 - Pos).normalized;
                Projectile.Fire(null, team, Pos + dir * 17, dir, turretDamage, bulletSpeed, turretRange + 20);
                Fx.Flash(Pos + dir * 18, GameConfig.TeamColor(team), 2);
                Sfx.Play(Sfx.Heavy, Pos, .4f);
            }
        }

        public override void TakeDamage(float amount, PlaneController source)
        {
            base.TakeDamage(amount, source);
            if (!NetGame.IsClient) Warn();
        }

        /// Khách chép máu căn cứ từ chủ phòng.
        public void NetSet(float hp)
        {
            if (!Alive) return;
            bool hit = hp < Hp - 1;
            Hp = hp;
            if (hp <= 0) Die(null); else if (hit) Warn();
        }

        void Warn()
        {
            var p = MatchManager.I.Player;
            if (Alive && p && p.team == team && Time.time > lastWarn + 12) { lastWarn = Time.time; HUD.I.Feed("Căn cứ đang bị tấn công!", new Color(1, .8f, .2f)); }
        }

        protected override void Die(PlaneController source)
        {
            for (int i = 0; i < 8; i++) Fx.Explosion(Pos + Random.insideUnitSphere * 14, 5);
            CameraRig.Shake(1);
            crystal.gameObject.SetActive(false);
            MatchManager.I.End(team == Team.Blue ? Team.Red : Team.Blue, "Căn cứ bị phá hủy");
        }
    }
}
