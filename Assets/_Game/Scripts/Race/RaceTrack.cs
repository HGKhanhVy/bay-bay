using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace BayBay
{
    /// Đường đua khép kín trong hẻm núi. Dựng bằng code từ các điểm uốn nên mọi máy giống hệt nhau.
    /// Vị trí trên đường gồm: s (quãng đường từ vạch xuất phát) và lat (lệch phải so với tim đường).
    public class RaceTrack
    {
        public const float Half = 24, RoadDrop = 5.5f;
        const float Step = 4, StartAt = 150;
        // x, z, độ cao
        static readonly Vector3[] Knots =
        {
            new(-260, -340, 34), new(-60, -345, 34), new(140, -335, 38), new(320, -300, 46), new(420, -190, 52), new(385, -70, 50), new(270, -25, 44), new(150, -70, 36),
            new(40, -150, 30), new(-80, -140, 30), new(-120, -30, 36), new(-40, 65, 44), new(110, 95, 52), new(270, 110, 58), new(385, 180, 58), new(390, 300, 50),
            new(280, 365, 42), new(140, 320, 36), new(20, 235, 34), new(-110, 235, 36), new(-190, 330, 42), new(-310, 350, 48), new(-400, 265, 50), new(-400, 140, 46),
            new(-310, 60, 40), new(-270, -50, 36), new(-345, -140, 34), new(-400, -250, 34), new(-350, -325, 34),
        };

        public readonly float Length;
        public readonly int N;
        readonly float step;
        readonly Vector3[] pos, fwd;   // fwd nằm ngang
        readonly float[] bend, slope;  // độ/đơn vị (dương là cua phải), độ dốc (độ)
        public readonly float[] Pads, BoxRows;

        public RaceTrack()
        {
            var raw = new List<Vector3>(); int n = Knots.Length;
            for (int i = 0; i < n; i++) for (int k = 0; k < 100; k++)
            {
                Vector3 a = Knots[(i + n - 1) % n], b = Knots[i], c = Knots[(i + 1) % n], d = Knots[(i + 2) % n]; float t = k / 100f;
                var p = .5f * (2 * b + (c - a) * t + (2 * a - 5 * b + 4 * c - d) * (t * t) + (3 * b - a - 3 * c + d) * (t * t * t));
                raw.Add(new Vector3(p.x, p.z, p.y));
            }
            var at = new float[raw.Count + 1];
            for (int i = 0; i < raw.Count; i++) at[i + 1] = at[i] + Damageable.Flat(raw[(i + 1) % raw.Count] - raw[i]).magnitude;
            Length = at[^1]; N = Mathf.RoundToInt(Length / Step); step = Length / N;
            pos = new Vector3[N]; fwd = new Vector3[N]; bend = new float[N]; slope = new float[N];
            for (int i = 0; i < N; i++)
            {
                float s = Mathf.Repeat(i * step + StartAt, Length); int j = System.Array.BinarySearch(at, s); if (j < 0) j = ~j - 1; j = Mathf.Clamp(j, 0, raw.Count - 1);
                pos[i] = Vector3.Lerp(raw[j], raw[(j + 1) % raw.Count], Mathf.InverseLerp(at[j], at[j + 1], s));
            }
            for (int i = 0; i < N; i++)
            {
                var d = pos[(i + 1) % N] - pos[(i + N - 1) % N];
                fwd[i] = Damageable.Flat(d).normalized; slope[i] = Mathf.Atan2(d.y, Damageable.Flat(d).magnitude) * Mathf.Rad2Deg;
            }
            for (int i = 0; i < N; i++) bend[i] = Vector3.SignedAngle(fwd[(i + N - 3) % N], fwd[(i + 3) % N], Vector3.up) / (6 * step);
            Pads = new[] { .075f, .27f, .47f, .66f, .90f }.Select(f => f * Length).ToArray();
            BoxRows = new[] { .045f, .17f, .30f, .43f, .56f, .70f, .84f }.Select(f => f * Length).ToArray();
        }

        // ---------------- Tra cứu ----------------
        (int, int, float) Cell(float s) { float f = Mathf.Repeat(s, Length) / step; int i = (int)f % N; return (i, (i + 1) % N, f - Mathf.Floor(f)); }
        public Vector3 Forward(float s) { var (a, b, t) = Cell(s); return Vector3.Lerp(fwd[a], fwd[b], t).normalized; }
        public static Vector3 RightOf(Vector3 f) => new(f.z, 0, -f.x);
        public Vector3 Point(float s, float lat, float up = 0) { var (a, b, t) = Cell(s); return Vector3.Lerp(pos[a], pos[b], t) + RightOf(Forward(s)) * lat + Vector3.up * up; }
        public float Yaw(float s) { var f = Forward(s); return Mathf.Atan2(f.x, f.z) * Mathf.Rad2Deg; }
        public float Slope(float s) { var (a, b, t) = Cell(s); return Mathf.Lerp(slope[a], slope[b], t); }
        /// Độ cong trung bình trong đoạn [s, s + len].
        public float Bend(float s, float len) { float sum = 0; for (int i = 0; i < 5; i++) sum += bend[Cell(s + len * i / 4).Item1]; return sum / 5; }

        /// Chiếu một điểm lên đường, tìm quanh vị trí cũ.
        public void Project(Vector3 p, ref float s, out float lat)
        {
            int c = Cell(s).Item1, best = c; float bd = float.MaxValue;
            for (int k = -8; k <= 8; k++)
            {
                int i = (c + k + N) % N; float d = Damageable.Flat(pos[i] - p).sqrMagnitude;
                if (d < bd) { bd = d; best = i; }
            }
            float ns = Mathf.Repeat(best * step + Mathf.Clamp(Vector3.Dot(p - pos[best], fwd[best]), -step, step), Length);
            float ds = Mathf.Repeat(ns - s + Length / 2, Length) - Length / 2;
            s += ds; // s không quấn vòng: giữ tổng quãng đường
            lat = Vector3.Dot(Damageable.Flat(p - Point(s, 0)), RightOf(Forward(s)));
        }

        float Clearance(Vector3 p) { float m = float.MaxValue; foreach (var q in pos) m = Mathf.Min(m, Damageable.Flat(q - p).sqrMagnitude); return Mathf.Sqrt(m); }

        // ---------------- Dựng cảnh ----------------
        public void Build(Transform root, GameConfig cfg, bool items)
        {
            // Mượn khối đá và vòm đá của sân đấu rồi tắt sân đi.
            var map = GameObject.Find("Map"); var rocks = new List<GameObject>(); GameObject arch = null;
            if (map)
            {
                foreach (var g in map.transform.Cast<Transform>().Where(t => t.name.StartsWith("Rock_")).GroupBy(t => t.name[..6])) rocks.Add(g.First().gameObject);
                arch = map.transform.Cast<Transform>().FirstOrDefault(t => t.name == "Arch")?.gameObject;
            }
            var rnd = new System.Random(11); float R(float a, float b) => a + (float)rnd.NextDouble() * (b - a);
            void Rock(Vector3 p, float w, float h)
            {
                if (rocks.Count == 0 || Clearance(p) < Half + 8.5f * w) return;
                var g = Object.Instantiate(rocks[rnd.Next(rocks.Count)], root); foreach (var c in g.GetComponentsInChildren<Collider>()) Object.Destroy(c);
                p.y = 0; g.transform.SetPositionAndRotation(p, Quaternion.Euler(0, R(0, 360), 0)); g.transform.localScale = new Vector3(w, h, w);
                foreach (var t in g.GetComponentsInChildren<Transform>()) t.gameObject.layer = RaceManager.SceneryLayer;
            }
            foreach (int side in new[] { -1, 1 })
            {
                var last = Vector3.one * 9999; float far = 0;
                for (float s = 0; s < Length; s += 2)
                {
                    var p = Point(s, side * (Half + 10.5f)); 
                    if (Damageable.Flat(p - last).magnitude < 15.5f) continue;
                    last = p; float h = R(.95f, 1.2f) + (p.y - 34) / 110; Rock(p + new Vector3(R(-1, 1), 0, R(-1, 1)), 1.12f, h);
                    if ((far += 15) > 32) { far = 0; Rock(Point(s, side * (Half + R(34, 42))), 1.7f, h * R(1.25f, 1.6f)); }
                }
            }
            if (arch) foreach (var f in new[] { .14f, .36f, .52f, .63f, .78f })
            {
                float s = f * Length; var g = Object.Instantiate(arch, root); g.transform.SetPositionAndRotation(Point(s, 0, 46), Quaternion.Euler(0, Yaw(s), 0)); g.transform.localScale = Vector3.one * 1.25f;
            }

            var road = new Material(Resources.Load<Shader>("RaceRoad"));
            Strip("Road", root, road, 0, Length, N, s => (-Half, Half), (s, right) => new Color(Mathf.Clamp(bend[Cell(s).Item1] / 1.2f, -1, 1) * .5f + .5f, 0, 0, 1), true, -RoadDrop);
            var pad = new Material(road); pad.SetFloat("_Pad", 1); pad.renderQueue = road.renderQueue + 1;
            foreach (var s in Pads) Strip("Pad", root, pad, s, s + PadLength, 6, _ => (PadLat(s) - PadHalf, PadLat(s) + PadHalf), (_, _) => Color.white, false, -RoadDrop + .3f);
            var line = cfg.fxLine;
            Strip("RailL", root, line, 0, Length, N, _ => (-Half, -Half), (_, _) => new Color(.3f, .85f, 1, .9f), true, -RoadDrop, 1.6f);
            Strip("RailR", root, line, 0, Length, N, _ => (Half, Half), (_, _) => new Color(1, .5f, .2f, .9f), true, -RoadDrop, 1.6f);

            // Cổng xuất phát và các cổng sáng dọc đường
            for (int i = 0; i < 12; i++)
            {
                float s = i * Length / 12; var g = new GameObject("Gate").transform; g.SetParent(root); g.SetPositionAndRotation(Point(s, 0), Quaternion.Euler(0, Yaw(s), 0));
                float top = i == 0 ? 22 : 17, w = i == 0 ? 1.6f : .7f; var m = i % 2 == 0 ? cfg.glowBlue : cfg.glowRed;
                foreach (int side in new[] { -1, 1 }) Cube(g, new Vector3(side * (Half + 1), (top - RoadDrop) / 2, 0), new Vector3(w, top + RoadDrop, w), m);
                Cube(g, new Vector3(0, top, 0), new Vector3(Half * 2 + 3, w, w), m);
                if (i == 0) for (int c = 0; c < 20; c++) for (int r = 0; r < 2; r++) Cube(g, new Vector3((c - 9.5f) * 2.4f, top - 2.4f - r * 2.4f, 0), new Vector3(2.4f, 2.4f, .6f), (c + r) % 2 == 0 ? cfg.teamBlue : White(cfg));
            }
        }

        public const float PadLength = 26, PadHalf = 5.5f;
        /// Dải tăng tốc nằm lệch về phía trong khúc cua sắp tới.
        public float PadLat(float s) => Mathf.Clamp(Bend(s + 40, 160) * 40, -11, 11);

        static Material white;
        public static Material Colored(GameConfig cfg, Color c, float glow)
        {
            var m = new Material(cfg.teamBlue); m.SetColor("_BaseColor", c); m.SetColor("_Emission", c * glow); return m;
        }
        static Material White(GameConfig cfg) => white ? white : white = Colored(cfg, Color.white, .3f);

        public static GameObject Cube(Transform parent, Vector3 p, Vector3 size, Material m, PrimitiveType type = PrimitiveType.Cube)
        {
            var g = GameObject.CreatePrimitive(type); Object.Destroy(g.GetComponent<Collider>()); g.transform.SetParent(parent, false);
            g.transform.localPosition = p; g.transform.localScale = size; var r = g.GetComponent<Renderer>(); r.sharedMaterial = m; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return g;
        }

        /// Dải lưới chạy theo đường, uv.y là quãng đường. tall > 0 thì dựng đứng thay vì nằm ngang.
        void Strip(string name, Transform root, Material m, float s0, float s1, int seg, System.Func<float, (float, float)> edge, System.Func<float, bool, Color> color, bool lookup, float up, float tall = 0)
        {
            var v = new Vector3[(seg + 1) * 2]; var uv = new Vector2[v.Length]; var nn = new Vector3[v.Length]; var col = new Color[v.Length]; var tri = new int[seg * 6];
            for (int i = 0; i <= seg; i++)
            {
                float s = Mathf.Lerp(s0, s1, i / (float)seg); var (a, b) = edge(s);
                for (int k = 0; k < 2; k++)
                {
                    int j = i * 2 + k; v[j] = Point(s, k == 0 ? a : b, up + (tall > 0 ? k * tall * 2 - tall * .5f : 0)); nn[j] = Vector3.up;
                    uv[j] = tall > 0 ? new Vector2(s, k) : new Vector2(k, s - (lookup ? 0 : s0)); col[j] = color(s, k == 1);
                }
                if (i < seg) { int j = i * 2, t = i * 6; tri[t] = j; tri[t + 1] = j + 2; tri[t + 2] = j + 1; tri[t + 3] = j + 1; tri[t + 4] = j + 2; tri[t + 5] = j + 3; }
            }
            var mesh = new Mesh { name = name, vertices = v, uv = uv, normals = nn, colors = col, triangles = tri }; mesh.RecalculateBounds();
            var g = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer)); g.transform.SetParent(root); g.GetComponent<MeshFilter>().sharedMesh = mesh;
            var r = g.GetComponent<MeshRenderer>(); r.sharedMaterial = m; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }
    }
}
