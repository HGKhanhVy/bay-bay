using System.Collections.Generic;
using UnityEngine;

namespace BayBay
{
    /// Lưới tìm đường A* cho bot. Tự quét collider ở layer Obstacle nên có thể kéo thả vật cản trong scene.
    public class ArenaGrid
    {
        public static ArenaGrid I;
        public const int W = 60;
        public static int H => Rows;
        internal static int Rows = 20;
        internal static float NavigationY = MidY;
        public const float Cell = 16;
        /// Khoảng độ cao bay được.
        public const float LowY = 8, HighY = 64, MidY = 34;
        /// Trần và đáy của trận đang chơi; Viễn chinh nới rộng rồi trả lại.
        public static float FloorY = LowY, CeilY = HighY;
        public const float HalfX = W * Cell / 2;
        public static float HalfZ => H * Cell / 2;

        public const float BaseX = HalfX - 48, SpawnX = BaseX - 50;

        public readonly bool[] blocked = new bool[W * H];
        readonly float[] cost = new float[W * H], g = new float[W * H], f = new float[W * H];
        readonly int[] from = new int[W * H];
        readonly bool[] closed = new bool[W * H];
        readonly List<int> open = new();

        public ArenaGrid() { I = this; Rebuild(); }

        public static Vector3 Center(int i) => new((i % W + .5f) * Cell - HalfX, NavigationY, (i / W + .5f) * Cell - HalfZ);
        public static int Index(Vector3 p) =>
            Mathf.Clamp(Mathf.FloorToInt((p.z + HalfZ) / Cell), 0, H - 1) * W + Mathf.Clamp(Mathf.FloorToInt((p.x + HalfX) / Cell), 0, W - 1);

        public void Rebuild()
        {
            Physics.SyncTransforms();
            for (int i = 0; i < blocked.Length; i++) blocked[i] = Physics.CheckSphere(Center(i), 6, Damageable.ObstacleMask);
            for (int i = 0; i < blocked.Length; i++)
            {
                cost[i] = 0;
                for (int dz = -1; dz <= 1; dz++) for (int dx = -1; dx <= 1; dx++)
                {
                    int x = i % W + dx, z = i / W + dz;
                    if (x < 0 || z < 0 || x >= W || z >= H || blocked[z * W + x]) cost[i] += .25f;
                }
            }
        }

        public static bool Clear(Vector3 a, Vector3 b, float r = 1)
        {
            var d = b - a;
            return !Physics.SphereCast(a, r, d.normalized, out _, d.magnitude, Damageable.ObstacleMask);
        }

        /// Đường đi được viết vào `path`, theo thứ tự từ đích về gốc (lấy phần tử cuối trước).
        public bool FindPath(Vector3 a, Vector3 b, List<Vector3> path)
        {
            path.Clear();
            int s = Nearest(Index(a)), t = Nearest(Index(b));
            if (s < 0 || t < 0) return false;
            for (int i = 0; i < g.Length; i++) { g[i] = float.MaxValue; closed[i] = false; }
            open.Clear(); open.Add(s); g[s] = 0; f[s] = 0; from[s] = -1;
            while (open.Count > 0)
            {
                int bi = 0;
                for (int i = 1; i < open.Count; i++) if (f[open[i]] < f[open[bi]]) bi = i;
                int c = open[bi]; open[bi] = open[^1]; open.RemoveAt(open.Count - 1);
                if (c == t) { for (int n = t; n != s; n = from[n]) path.Add(Center(n)); return true; }
                if (closed[c]) continue;
                closed[c] = true;
                int cx = c % W, cz = c / W;
                for (int dz = -1; dz <= 1; dz++) for (int dx = -1; dx <= 1; dx++)
                {
                    int x = cx + dx, z = cz + dz;
                    if ((dx | dz) == 0 || x < 0 || z < 0 || x >= W || z >= H) continue;
                    int n = z * W + x;
                    if (blocked[n] || closed[n] || blocked[cz * W + x] || blocked[z * W + cx]) continue;
                    float ng = g[c] + (dx != 0 && dz != 0 ? 1.414f : 1) + cost[n];
                    if (ng >= g[n]) continue;
                    g[n] = ng; from[n] = c;
                    f[n] = ng + Vector2.Distance(new Vector2(x, z), new Vector2(t % W, t / W));
                    open.Add(n);
                }
            }
            return false;
        }

        int Nearest(int i)
        {
            if (!blocked[i]) return i;
            int best = -1; float bd = float.MaxValue;
            for (int n = 0; n < blocked.Length; n++)
            {
                if (blocked[n]) continue;
                float d = (Center(n) - Center(i)).sqrMagnitude;
                if (d < bd) { bd = d; best = n; }
            }
            return best;
        }
    }
}
