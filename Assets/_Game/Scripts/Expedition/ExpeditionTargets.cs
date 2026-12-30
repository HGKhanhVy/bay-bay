using System;
using UnityEngine;

namespace BayBay
{
    /// Mục tiêu PvE không phải phi cơ: trạm radar, tàu vận tải, drone, máy tạo khiên, bộ phận Boss.
    public class FoeTarget : Damageable
    {
        public string label = ""; public bool objective = true;
        public Action<FoeTarget> onDeath, tick;
        public float blast = 3;

        public static FoeTarget Make(GameObject g, string label, Team team, float hp, float radius, bool solid)
        {
            var f = g.AddComponent<FoeTarget>(); f.Init(label, team, hp, radius);
            g.layer = solid ? ObstacleLayer : PlaneLayer;
            var c = g.AddComponent<SphereCollider>(); c.radius = radius; c.isTrigger = !solid;
            return f;
        }
        public void Init(string text, Team t, float hp, float r) { label = text; team = t; maxHp = Hp = hp; radius = r; }
        public void Repair(float amount) { if (Alive) Hp = Mathf.Min(maxHp, Hp + amount); }
        protected virtual void Update() { if (Alive && MatchManager.Playing) tick?.Invoke(this); }
        protected override void Die(PlaneController source)
        {
            Fx.Explosion(Pos, blast); onDeath?.Invoke(this); Gone();
        }
        protected virtual void Gone() => Destroy(gameObject);
    }

    /// Tên lửa của tàu mẹ: bám theo có giới hạn góc quay, bắn hạ được, trúng vật cản thì nổ.
    public sealed class HuntMissile : FoeTarget
    {
        PlaneController prey; float damage, speed, turn, until;
        internal Action OnCover;
        public static HuntMissile Launch(Vector3 pos, Vector3 dir, PlaneController prey, float damage, float speed, float turn)
        {
            var g = Instantiate(MatchManager.I.config.missileModel, pos, Quaternion.LookRotation(dir)); g.name = "HuntMissile"; g.transform.localScale = Vector3.one * 3.4f;
            Fx.Tint(g.transform, Team.Red); g.layer = PlaneLayer;
            var c = g.AddComponent<SphereCollider>(); c.radius = 1.1f; c.isTrigger = true;
            var m = g.AddComponent<HuntMissile>(); m.Init("Tên lửa", Team.Red, 40, 3); m.objective = false; m.blast = 1;
            m.prey = prey; m.damage = damage; m.speed = speed; m.turn = turn; m.until = Time.time + 6.5f;
            return m;
        }
        protected override void Update()
        {
            if (!Alive || !MatchManager.InFlight) { if (Alive) Destroy(gameObject); return; }
            if(OnCover!=null && (!prey || !prey.Alive || Physics.Linecast(Pos,prey.Pos,ObstacleMask)))
            {
                if(prey && prey.Alive) OnCover();
                Fx.Spark(Pos,new Color(1,.65f,.2f),12,9);
                Destroy(gameObject);return;
            }
            float dt = Time.deltaTime; var goal = prey && prey.Alive && !prey.Evading ? prey.Decoy ? prey.Decoy.Pos : prey.Pos : Pos + transform.forward * 50;
            var dir = Vector3.RotateTowards(transform.forward, (goal - Pos).normalized, turn * dt, 0); float step = speed * dt;
            if (prey && prey.IsPlayer && (prey.Pos - Pos).sqrMagnitude < 9000 && Time.frameCount % 12 == 0) Sfx.PlayUI("Incoming", .3f);
            bool near = prey && prey.Alive && (prey.Pos - Pos).magnitude < prey.radius + 3.5f;
            // Vừa rời bệ phóng thì bỏ qua thân tàu mẹ.
            bool wall = (OnCover!=null || Time.time > until - 5.7f) && Physics.Raycast(Pos, dir, step + 1, ObstacleMask);
            transform.SetPositionAndRotation(Pos + dir * step, Quaternion.LookRotation(dir));
            Fx.Smoke(Pos - dir * 2, new Color(.95f, .75f, .7f, .5f), 1, .8f); Fx.Flash(Pos - dir, new Color(1, .6f, .2f), 1.4f);
            if (!near && !wall && Time.time < until) return;
            Fx.Explosion(Pos, 1.3f); Explode(Pos, 9, damage, Team.Red, null); Destroy(gameObject);
        }
    }

    /// Dựng các mục tiêu bằng khối đơn giản cùng chất liệu toon của game.
    public static class ExpProps
    {
        static Material Mat(Color c, float glow = .1f) => RaceTrack.Colored(MatchManager.I.config, c, glow);
        static Color Accent(Team t) => t == Team.Blue ? new Color(.2f, .65f, 1) : new Color(1, .3f, .15f);

        public static FoeTarget Radar(Vector3 pos, Transform root, float hp)
        {
            var g = new GameObject("Radar"); g.transform.SetParent(root); g.transform.position = pos + Vector3.up * 11;
            Material steel = Mat(new Color(.32f, .35f, .45f)), dark = Mat(new Color(.14f, .15f, .22f)), glow = Mat(Accent(Team.Red), 1.6f);
            RaceTrack.Cube(g.transform, new Vector3(0, -9, 0), new Vector3(15, 4, 15), dark); RaceTrack.Cube(g.transform, new Vector3(0, -3, 0), new Vector3(6, 6, 6), steel, PrimitiveType.Cylinder);
            for (int i = 0; i < 4; i++) RaceTrack.Cube(g.transform, Quaternion.Euler(0, i * 90, 0) * new Vector3(0, -7, 6.4f), new Vector3(5, 2, 1), glow);
            var head = new GameObject("Head").transform; head.SetParent(g.transform, false); head.localPosition = Vector3.up * 5;
            var dish = RaceTrack.Cube(head, new Vector3(0, 2, 2), new Vector3(14, 14, 3), steel, PrimitiveType.Sphere).transform; dish.localRotation = Quaternion.Euler(-25, 0, 0);
            RaceTrack.Cube(head, new Vector3(0, 4, 6), Vector3.one * 2.4f, glow, PrimitiveType.Sphere); RaceTrack.Cube(head, new Vector3(0, 3, 4), new Vector3(.8f, .8f, 6), dark);
            var f = FoeTarget.Make(g, "Trạm radar", Team.Red, hp, 9, true); f.blast = 5; f.tick = _ => head.Rotate(0, 45 * Time.deltaTime, 0);
            return f;
        }

        /// Tàu vận tải dài khoảng 34 m, mũi hướng +Z.
        public static FoeTarget Transport(Vector3 pos, Vector3 dir, Team t, Transform root, float hp, string label)
        {
            var g = new GameObject("Transport"); g.transform.SetParent(root); g.transform.SetPositionAndRotation(pos, Quaternion.LookRotation(dir));
            Material hull = Mat(new Color(.62f, .65f, .74f)), dark = Mat(new Color(.18f, .2f, .3f)), paint = Mat(Accent(t), .25f), glow = Mat(Accent(t), 1.8f), window = Mat(new Color(1, .82f, .35f), 1.3f);
            RaceTrack.Cube(g.transform, Vector3.zero, new Vector3(9, 6, 26), hull); RaceTrack.Cube(g.transform, new Vector3(0, -.5f, 15), new Vector3(7, 4.4f, 7), hull); RaceTrack.Cube(g.transform, new Vector3(0, -3.6f, -1), new Vector3(6, 2, 24), dark);
            RaceTrack.Cube(g.transform, new Vector3(0, 4.2f, 9), new Vector3(5, 3, 5), hull); RaceTrack.Cube(g.transform, new Vector3(0, 4.6f, 11.6f), new Vector3(4.2f, 1.2f, .4f), window);
            for (int i = 0; i < 3; i++) foreach (int s in new[] { -1, 1 }) RaceTrack.Cube(g.transform, new Vector3(s * 2.2f, 4.1f, 2.5f - i * 6), new Vector3(3.8f, 2.6f, 5.2f), i % 2 == 0 ? paint : dark);
            foreach (int s in new[] { -1, 1 })
            {
                RaceTrack.Cube(g.transform, new Vector3(s * 8, 1, -3), new Vector3(9, .8f, 9), paint); RaceTrack.Cube(g.transform, new Vector3(s * 11.5f, 1, -4), new Vector3(3.6f, 3.6f, 12), dark);
                RaceTrack.Cube(g.transform, new Vector3(s * 11.5f, 1, -10.4f), new Vector3(2.6f, 2.6f, 1.2f), glow, PrimitiveType.Sphere);
            }
            RaceTrack.Cube(g.transform, new Vector3(0, 6, -11), new Vector3(1, 7, 5), paint);
            var f = FoeTarget.Make(g, label, t, hp, 9, false); f.blast = 5; return f;
        }

        public static FoeTarget Pod(string label, Transform parent, Vector3 local, float hp, float size, Color c)
        {
            var g = new GameObject(label); g.transform.SetParent(parent, false); g.transform.localPosition = local;
            Material dark = Mat(new Color(.16f, .17f, .24f)), glow = Mat(c, 1.8f);
            RaceTrack.Cube(g.transform, Vector3.zero, Vector3.one * size, glow, PrimitiveType.Sphere);
            for (int i = 0; i < 4; i++) { var b = RaceTrack.Cube(g.transform, Quaternion.Euler(0, 0, i * 90) * new Vector3(size * .72f, 0, 0), new Vector3(size * .3f, size * .9f, size * .5f), dark); b.transform.localRotation = Quaternion.Euler(0, 0, i * 90); }
            var f = FoeTarget.Make(g, label, Team.Red, hp, size * .9f, false); f.blast = 2; return f;
        }

        // ---------------- Quần đảo bầu trời ----------------
        public static void Island(Transform root, Vector3 top, float r, int seed, Material grass, Material rock, Material water, bool solid)
        {
            var rnd = new System.Random(seed); float R(float a, float b) => a + (float)rnd.NextDouble() * (b - a);
            const int n = 16; float[] ring = { .55f, 1, .93f, .7f, .42f, .16f }, y = { .07f, 0, -.16f, -.5f, -.95f, -1.45f };
            var pts = new Vector3[ring.Length, n]; var edge = new float[n]; for (int j = 0; j < n; j++) edge[j] = R(.78f, 1.12f);
            for (int i = 0; i < ring.Length; i++) for (int j = 0; j < n; j++)
            {
                float a = (j + (i > 1 ? R(-.25f, .25f) : 0)) * Mathf.PI * 2 / n, q = r * ring[i] * Mathf.Lerp(1, edge[j], i == 0 ? .5f : 1) * (i > 1 ? R(.85f, 1.1f) : 1);
                pts[i, j] = new Vector3(Mathf.Cos(a) * q, y[i] * r * (i > 1 ? R(.85f, 1.15f) : 1), Mathf.Sin(a) * q);
            }
            // Mỗi mặt có đỉnh riêng để giữ nét gãy của đá.
            var v = new System.Collections.Generic.List<Vector3>(); var tris = new[] { new System.Collections.Generic.List<int>(), new System.Collections.Generic.List<int>() };
            void Tri(int m, Vector3 a, Vector3 b, Vector3 c) { tris[m].Add(v.Count); tris[m].Add(v.Count + 1); tris[m].Add(v.Count + 2); v.Add(a); v.Add(b); v.Add(c); }
            Vector3 cap = Vector3.up * r * .1f, tip = Vector3.down * r * 1.75f;
            for (int j = 0; j < n; j++)
            {
                int k = (j + 1) % n; Tri(0, cap, pts[0, k], pts[0, j]);
                for (int i = 0; i < ring.Length - 1; i++) { int m = i == 0 ? 0 : 1; Tri(m, pts[i, j], pts[i, k], pts[i + 1, j]); Tri(m, pts[i, k], pts[i + 1, k], pts[i + 1, j]); }
                Tri(1, pts[ring.Length - 1, j], pts[ring.Length - 1, k], tip);
            }
            var mesh = new Mesh { name = "Island" }; mesh.SetVertices(v); mesh.subMeshCount = 2; mesh.SetTriangles(tris[0], 0); mesh.SetTriangles(tris[1], 1); mesh.RecalculateNormals(); mesh.RecalculateBounds();
            var g = new GameObject("Island", typeof(MeshFilter), typeof(MeshRenderer)); g.transform.SetParent(root); g.transform.position = top;
            g.GetComponent<MeshFilter>().sharedMesh = mesh; var mr = g.GetComponent<MeshRenderer>(); mr.sharedMaterials = new[] { grass, rock }; mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            if (solid) { g.layer = Damageable.ObstacleLayer; g.AddComponent<MeshCollider>().sharedMesh = mesh; }
            int trees = Mathf.RoundToInt(r / 5);
            for (int i = 0; i < trees; i++)
            {
                float a = R(0, 6.28f), q = r * R(.35f, .72f), h = R(4, 8); var p = new Vector3(Mathf.Cos(a) * q, r * .05f, Mathf.Sin(a) * q);
                RaceTrack.Cube(g.transform, p + Vector3.up * h * .3f, new Vector3(h * .16f, h * .35f, h * .16f), rock, PrimitiveType.Cylinder); RaceTrack.Cube(g.transform, p + Vector3.up * h * .95f, new Vector3(h * .75f, h, h * .75f), grass, PrimitiveType.Sphere);
            }
            if (seed % 2 != 0) return;
            float wa = R(0, 6.28f); var wp = new Vector3(Mathf.Cos(wa), 0, Mathf.Sin(wa)) * r * .98f;
            var fall = RaceTrack.Cube(g.transform, wp + Vector3.down * r * .75f, new Vector3(r * .2f, r * 1.5f, r * .05f), water).transform; fall.localRotation = Quaternion.LookRotation(wp);
        }
    }
}
