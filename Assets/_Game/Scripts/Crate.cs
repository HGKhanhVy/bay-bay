using UnityEngine;

namespace BayBay
{
    /// Thùng tiếp tế lơ lửng: bắn vỡ thì người bắn được hồi máu.
    public class Crate : Damageable
    {
        public float healFraction = .25f, respawnSeconds = 40;
        public override bool Neutral => true;
        Vector3 home; float backAt;
        protected override void Awake() { base.Awake(); home = transform.position; }
        void Update()
        {
            if (!Alive && !NetGame.IsClient && Time.time > backAt) { Hp = maxHp; Show(true); }
            transform.SetPositionAndRotation(home + Vector3.up * (Mathf.Sin(Time.time * 1.2f + home.x) * 1.5f), Quaternion.Euler(12, Time.time * 25 + home.z, 8));
        }
        /// Khách chép trạng thái còn/vỡ từ chủ phòng.
        public void NetSet(bool alive)
        {
            if (alive == Alive) return;
            Hp = alive ? maxHp : 0;
            if (alive) Show(true); else Die(null);
        }
        void Show(bool v) { foreach (var r in GetComponentsInChildren<Renderer>()) r.enabled = v; GetComponent<Collider>().enabled = v; }
        protected override void Die(PlaneController source)
        {
            Fx.Explosion(Pos, 1.8f);
            if (source) source.Heal(source.maxHp * healFraction);
            backAt = Time.time + respawnSeconds;
            Show(false);
        }
    }
}
