using System.Collections.Generic;
using UnityEngine;

namespace BayBay
{
    /// Mọi thứ có máu: máy bay, căn cứ, thùng hàng.
    public abstract class Damageable : MonoBehaviour
    {
        public static readonly List<Damageable> All = new();
        public const int ObstacleLayer = 8;
        public const int PlaneLayer = 9;
        public const int ObstacleMask = 1 << ObstacleLayer;

        public Team team;
        public float maxHp = 100;
        public float radius = 1;
        public float Hp { get; protected set; }
        public bool Alive => Hp > 0;
        public Vector3 Pos => transform.position;
        public virtual bool Neutral => false;

        protected virtual void Awake() => Hp = maxHp;
        protected virtual void OnEnable() => All.Add(this);
        protected virtual void OnDisable() => All.Remove(this);

        public bool HostileTo(Team t) => Neutral || team != t;

        public virtual void TakeDamage(float amount, PlaneController source)
        {
            if (!Alive || amount <= 0 || !MatchManager.Playing || NetGame.IsClient) return; // khách chờ chủ phòng báo máu
            amount = Mathf.Min(amount, Hp);
            if (NetGame.IsHost) NetGame.I.OnDamage(this, source, amount);
            Hp -= amount;
            if (source) source.DamageDealt += amount;
            if (source && source.IsPlayer) FlightOverlay.Hit();
            if (HUD.I && source && source.IsPlayer) HUD.I.Popup(Pos, Mathf.RoundToInt(amount).ToString(), new Color(1, .9f, .35f));
            else if (HUD.I && this is PlaneController { IsPlayer: true }) HUD.I.Popup(Pos, "-" + Mathf.RoundToInt(amount), new Color(1, .35f, .3f));
            if (Hp <= 0) Die(source);
        }

        protected abstract void Die(PlaneController source);

        /// Gây sát thương vùng lên phe địch của `team`.
        public static void Explode(Vector3 pos, float radius, float damage, Team team, PlaneController source,bool ultimate=false)
        {
            for (int i = All.Count - 1; i >= 0; i--)
            {
                if (i >= All.Count) continue;
                var d = All[i];
                if (d.Alive && d.HostileTo(team) && Vector3.Distance(d.Pos, pos) < radius + d.radius)
                {
                    if(d is PlaneController p)p.Strike(damage,source,(pos-p.Pos).normalized,0,ultimate);
                    else d.TakeDamage(damage,source);
                }
            }
        }

        public static Vector3 Flat(Vector3 v) { v.y = 0; return v; }
    }
}
