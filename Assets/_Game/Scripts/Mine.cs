using UnityEngine;

namespace BayBay
{
    /// Thủy lôi thả sau đuôi: nổ khi địch bay tới gần, tự hủy sau 14 giây.
    public class Mine : MonoBehaviour
    {
        PlaneController owner; Team team;
        Vector3 vel; float born; bool ultimate;

        public static void Drop(PlaneController owner, Vector3 pos, Vector3 vel,bool ult=false)
        {
            var g = GameObject.CreatePrimitive(PrimitiveType.Sphere); DestroyImmediate(g.GetComponent<Collider>()); g.name = "Mine";
            g.GetComponent<Renderer>().sharedMaterial = MatchManager.I.config.GlowMat(owner.team);
            g.transform.position = pos;
            var m = g.AddComponent<Mine>(); m.ultimate=ult;m.owner = owner; m.team = owner.team; m.vel = vel; m.born = Time.time;
        }

        void Update()
        {
            vel = Vector3.Lerp(vel, Vector3.zero, 1 - Mathf.Exp(-3 * Time.deltaTime));
            transform.position += vel * Time.deltaTime;
            float age = Time.time - born;
            transform.localScale = Vector3.one * (1.5f + Mathf.Sin(age * 9) * .35f);
            if (age > 14) { Destroy(gameObject); return; }
            if (age < .6f) return;
            foreach (var p in PlaneController.Planes)
            {
                if (p.team == team || !p.Alive || (p.Pos - transform.position).sqrMagnitude > 13 * 13) continue;
                Fx.Explosion(transform.position, 2);
                Damageable.Explode(transform.position, 18, 170, team, owner,ultimate);
                Destroy(gameObject);
                return;
            }
        }
    }
}
