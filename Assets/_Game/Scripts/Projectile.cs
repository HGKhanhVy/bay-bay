using System.Collections.Generic;
using UnityEngine;

namespace BayBay
{
    /// Đạn và tên lửa. Dùng SphereCast để không xuyên tường khi bay nhanh; có pool để tránh rác bộ nhớ.
    public class Projectile : MonoBehaviour
    {
        static readonly Stack<Projectile> bulletPool = new(), missilePool = new();
        static readonly RaycastHit[] hits = new RaycastHit[16];

        PlaneController owner, target;
        Team team;
        Renderer body;
        Vector3 dir;
        float damage, speed, left, blast, turn;
        bool missile,mark,ultimate;
        float pierce;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        public static void ResetPools() { bulletPool.Clear(); missilePool.Clear(); }

        public static void Fire(PlaneController owner, Team team, Vector3 pos, Vector3 dir, float damage, float speed, float range,bool tag=false,float penetration=0,float orb=0)
        {
            var p = Get(bulletPool, false);
            p.mark=tag;p.pierce=penetration;
            p.Init(owner, team, pos, dir, damage, speed, range, 0);
            p.transform.localScale = damage > 100 ? new Vector3(.62f, .62f, 9) : new Vector3(.4f, .4f, 5);
            p.body.sharedMaterial = MatchManager.I.config.GlowMat(team);
            if(owner && owner.Signature!=null)
            {
                p.transform.localScale=owner.Signature.Bolt;
                Fx.PaintJet(p.body,Color.Lerp(GameConfig.TeamColor(team),owner.Signature.Core,.56f));
            }
            else p.body.SetPropertyBlock(null);
            if(orb>0) p.transform.localScale=Vector3.one*orb;
        }

        /// Cầu năng lượng bay chậm của tàu mẹ, to để dễ nhìn mà né.
        public static void FireOrb(Team team, Vector3 pos, Vector3 dir, float damage, float speed, float range)
        {
            Fire(null, team, pos, dir, damage, speed, range, false, 0, 3.4f);
        }

        public static void FireMissile(PlaneController owner, Vector3 pos, Vector3 dir, float damage, float speed, float range, float blast, float turn, PlaneController target,bool fromUlt=false)
        {
            var p = Get(missilePool, true);
            p.Init(owner, owner.team, pos, dir, damage, speed, range, blast);
            p.ultimate=fromUlt; p.turn = turn; p.target = target; p.transform.localScale = Vector3.one * 2.6f;
            Fx.Tint(p.transform, owner.team);
        }

        static Projectile Get(Stack<Projectile> pool, bool missile)
        {
            if (pool.Count > 0) { var r = pool.Pop(); r.gameObject.SetActive(true); return r; }
            GameObject go;
            if (missile) go = Instantiate(MatchManager.I.config.missileModel);
            else { go = GameObject.CreatePrimitive(PrimitiveType.Sphere); DestroyImmediate(go.GetComponent<Collider>()); }
            var p = go.AddComponent<Projectile>();
            p.missile = missile;
            p.body = go.GetComponentInChildren<Renderer>();
            p.body.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return p;
        }

        void Init(PlaneController o, Team t, Vector3 pos, Vector3 d, float dmg, float spd, float range, float bl)
        {
            lostLock=false;owner = o; team = t; dir = d.normalized; damage = dmg; speed = spd; left = range; blast = bl; target = null;
            transform.SetPositionAndRotation(pos, Quaternion.LookRotation(dir));
        }

        void Update()
        {
            if (missile) Home();
            float step = Mathf.Min(speed * Time.deltaTime, left);
            int n = Physics.SphereCastNonAlloc(transform.position, missile ? .8f : 1, dir, hits, step);
            Damageable best = null; float bestDist = float.MaxValue; bool hit = false;
            for (int i = 0; i < n; i++)
            {
                var d = hits[i].collider.GetComponentInParent<Damageable>();
                if (d && !d.HostileTo(team)) continue;
                if (hits[i].distance < bestDist) { bestDist = hits[i].distance; best = d; hit = true; }
            }
            if (hit)
            {
                transform.position += dir * bestDist;
                Impact(best);
                return;
            }
            transform.position += dir * step;
            left -= step;
            if (missile) Fx.Flash(transform.position-dir,Color.yellow,.85f);
            if (missile) Fx.Smoke(transform.position - dir * 1.5f, new Color(.95f, .85f, .85f, .5f), 1, .6f);
            if (left <= 0) { if (missile) Impact(null); else Release(); }
        }

        bool lostLock;
        void Home()
        {
            if(lostLock || owner && owner.Jammed || target && target.Evading){lostLock=true;target=null;return;}
            if (!target || !target.Alive || !target.VisibleTo(team))
            {
                target = null; float best = 170 * 170;
                foreach (var p in PlaneController.Planes)
                {
                    if (p.team == team || p.Evading || !p.Alive || !p.VisibleTo(team)) continue;
                    var v = p.Pos - transform.position;
                    if (v.sqrMagnitude < best && Vector3.Dot(v.normalized, dir) > .5f) { best = v.sqrMagnitude; target = p; }
                }
            }
            if (!target) return;
            if (target.Decoy) { dir = Vector3.RotateTowards(dir, (target.Decoy.Pos - transform.position).normalized, turn * Time.deltaTime, 0); return; }
            if (target.IsPlayer && (target.Pos-transform.position).sqrMagnitude<10000) Sfx.PlayUI("Incoming");
            dir = Vector3.RotateTowards(dir, (target.Pos - transform.position).normalized, turn * Time.deltaTime, 0);
            transform.rotation = Quaternion.LookRotation(dir);
        }

        void Impact(Damageable d)
        {
            var pos = transform.position;
            if (d is EchoTarget) { d.TakeDamage(1,owner); Release(); return; }
            if (blast > 0)
            {
                Fx.Explosion(pos, 1);
                Damageable.Explode(pos, blast, damage, team, owner,ultimate);
            }
            else
            {
                if (d is PlaneController victim)
                {
                    if(mark && owner && !victim.Protected)owner.Mark(victim);
                    victim.Strike(damage,owner,-dir,pierce);
                }
                else if (d) d.TakeDamage(damage, owner);
                var fx=owner ? owner.Signature : null;
                Fx.Spark(pos, fx?.Edge ?? GameConfig.TeamColor(team), 6, 6);
                Sfx.Play(fx?.Hit ?? Sfx.Hit, pos, .25f);
            }
            Release();
        }

        void Release() { gameObject.SetActive(false); (missile ? missilePool : bulletPool).Push(this); }
    }
}
