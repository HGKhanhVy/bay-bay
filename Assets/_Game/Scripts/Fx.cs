using System.Collections;
using UnityEngine;

namespace BayBay
{
    /// Hiệu ứng hình ảnh. Hạt dùng chung vài ParticleSystem (Emit) nên không cần pool.
    public class Fx : MonoBehaviour
    {
        const float K = 2.6f; // tỉ lệ hạt theo kích thước thế giới
        static Fx I;
        static GameConfig cfg;
        static Mesh flameMesh;
        ParticleSystem glow, smoke;

        public static void Init(GameConfig config, Transform parent)
        {
            cfg = config;
            I = new GameObject("Fx").AddComponent<Fx>();
            I.transform.SetParent(parent);
            I.glow = I.Create("Glow", config.fxGlow, 1, 0);
            I.smoke = I.Create("Smoke", config.fxSmoke, .4f, 1.6f);
        }

        ParticleSystem Create(string n, Material mat, float s0, float s1)
        {
            var go = new GameObject(n); go.transform.SetParent(transform);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var m = ps.main; m.simulationSpace = ParticleSystemSimulationSpace.World; m.maxParticles = 3000; m.playOnAwake = false;
            var e = ps.emission; e.enabled = false;
            var sh = ps.shape; sh.enabled = false;
            var sz = ps.sizeOverLifetime; sz.enabled = true; sz.size = new ParticleSystem.MinMaxCurve(1, AnimationCurve.EaseInOut(0, s0, 1, s1));
            var c = ps.colorOverLifetime; c.enabled = true;
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) }, new[] { new GradientAlphaKey(1, 0), new GradientAlphaKey(.8f, .4f), new GradientAlphaKey(0, 1) });
            c.color = g;
            var l = ps.limitVelocityOverLifetime; l.enabled = true; l.limit = 0; l.dampen = .08f;
            var r = go.GetComponent<ParticleSystemRenderer>(); r.sharedMaterial = mat; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return ps;
        }

        static void Emit(ParticleSystem ps, Vector3 pos, Vector3 vel, Color c, float size, float life) =>
            ps.Emit(new ParticleSystem.EmitParams { position = pos, velocity = vel * K, startColor = c, startSize = size * K, startLifetime = life, rotation = Random.value * 360 }, 1);

        public static void Flash(Vector3 pos, Color c, float size) => Emit(I.glow, pos, Vector3.zero, c, size, .08f);

        public static void Spark(Vector3 pos, Color c, int count, float speed)
        {
            for (int i = 0; i < count; i++) Emit(I.glow, pos, Random.onUnitSphere * (speed * Random.Range(.4f, 1)), c, Random.Range(.25f, .55f), Random.Range(.2f, .45f));
        }

        public static void Smoke(Vector3 pos, Color c, int count, float size)
        {
            for (int i = 0; i < count; i++) Emit(I.smoke, pos + Random.insideUnitSphere * size * .4f * K, Random.insideUnitSphere * size * 1.5f, c, size * Random.Range(.6f, 1.2f), Random.Range(.4f, .9f));
        }

        public static void Explosion(Vector3 pos, float size)
        {
            Emit(I.glow, pos, Vector3.zero, new Color(1, .85f, .5f), size * 5, .18f);
            for (int i = 0; i < 12; i++) Emit(I.glow, pos, Random.onUnitSphere * size * 5, new Color(1, Random.Range(.3f, .7f), .1f), size * Random.Range(.7f, 1.4f), Random.Range(.25f, .5f));
            Smoke(pos, new Color(.25f, .24f, .27f, .7f), 9, size * 1.3f);
            Ring(pos, new Color(1, .7f, .3f), size * 7, .35f);
            Sfx.Play(Sfx.Boom, pos, Mathf.Clamp(size * .5f, .3f, 1));
        }

        // ---------------- Hình phẳng ----------------
        // Có thể được gọi từ callback vật lý nên không dùng DestroyImmediate.
        static void NoCollider(GameObject g) { var c = g.GetComponent<Collider>(); c.enabled = false; Destroy(c); }

        static GameObject Quad(string n, Material mat)
        {
            var q = GameObject.CreatePrimitive(PrimitiveType.Quad); q.name = n;
            NoCollider(q);
            var r = q.GetComponent<Renderer>(); r.material = mat; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            q.transform.rotation = Quaternion.Euler(90, 0, 0);
            return q;
        }

        public static void Ring(Vector3 pos, Color c, float radius, float time)
        {
            var q = Quad("Ring", cfg.fxRing); q.transform.SetParent(I.transform); q.transform.position = pos; q.transform.rotation = Camera.main.transform.rotation;
            I.StartCoroutine(I.Animate(q.GetComponent<Renderer>(), c, time, t => q.transform.localScale = Vector3.one * (radius * 2 * Mathf.Sqrt(t))));
        }

        /// Mặt cầu năng lượng nở ra (hồi máu, EMP).
        public static void Pulse(Vector3 pos, Color c, float radius, float time)
        {
            var b = ShieldBubble(I.transform, Team.Blue, 1); b.transform.position = pos; b.SetActive(true);
            I.StartCoroutine(I.Animate(b.GetComponent<Renderer>(), c, time, t => b.transform.localScale = Vector3.one * (radius * 2 * Mathf.Sqrt(t))));
        }

        /// Luồng phụt động cơ.
        public static Transform Flame(Transform parent, Vector3 worldPos, Team t)
        {
            if (!flameMesh)
            {
                // Hình giọt nhọn dần về sau
                var prof = new[] { (0f, .7f), (.08f, 1f), (.3f, .8f), (.62f, .38f), (1f, .02f) }; const int n = 10;
                var v = new Vector3[prof.Length * n]; var tris = new System.Collections.Generic.List<int>();
                for (int i = 0; i < prof.Length; i++) for (int j = 0; j < n; j++)
                {
                    float a = j * Mathf.PI * 2 / n; v[i * n + j] = new Vector3(Mathf.Cos(a) * prof[i].Item2, Mathf.Sin(a) * prof[i].Item2, -prof[i].Item1);
                    if (i == prof.Length - 1) continue;
                    int p = i * n + j, q = i * n + (j + 1) % n; tris.AddRange(new[] { p, p + n, q, q, p + n, q + n });
                }
                flameMesh = new Mesh { name = "Flame", vertices = v, triangles = tris.ToArray() }; flameMesh.RecalculateNormals(); flameMesh.RecalculateBounds();
            }
            var s = new GameObject("Flame", typeof(MeshFilter), typeof(MeshRenderer)); s.GetComponent<MeshFilter>().sharedMesh = flameMesh;
            s.transform.SetParent(parent, false); s.transform.position = worldPos;
            s.GetComponent<Renderer>().sharedMaterial = cfg.GlowMat(t);
            return s.transform;
        }

        public static void Beam(Vector3 a, Vector3 b, Color c)
        {
            var lr = new GameObject("Beam").AddComponent<LineRenderer>(); lr.transform.SetParent(I.transform);
            lr.material = cfg.fxLine; lr.positionCount = 2; lr.SetPosition(0, a); lr.SetPosition(1, b);
            I.StartCoroutine(I.Animate(lr, c, .35f, t => lr.widthMultiplier = 5 * (1 - t)));
        }

        IEnumerator Animate(Renderer r, Color c, float time, System.Action<float> step)
        {
            var m = r.material;
            for (float t = 0; t < 1; t += Time.deltaTime / time)
            {
                step(Mathf.Max(.01f, t)); m.color = new Color(c.r, c.g, c.b, c.a * (1 - t * t));
                yield return null;
            }
            Destroy(m); Destroy(r.gameObject);
        }

        public static TrailRenderer Trail(Transform point)
        {
            var tr = new GameObject("Trail").AddComponent<TrailRenderer>();
            tr.transform.SetParent(point, false);
            tr.sharedMaterial = cfg.fxLine; tr.time = .75f; tr.startWidth = .4f; tr.endWidth = .1f; tr.minVertexDistance = .8f;
            tr.startColor = new Color(1, .96f, .9f, .1f); tr.endColor = new Color(1, .9f, .8f, 0);
            tr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return tr;
        }

        public static GameObject ShieldBubble(Transform parent, Team t, float size)
        {
            var s = GameObject.CreatePrimitive(PrimitiveType.Sphere); s.name = "Shield"; NoCollider(s);
            s.transform.SetParent(parent, false); s.transform.localScale = Vector3.one * size;
            var r = s.GetComponent<Renderer>(); r.material = cfg.fxGlow; r.material.SetFloat("_Mode", 3); r.material.color = GameConfig.TeamColor(t);
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            s.SetActive(false);
            return s;
        }

        /// Đổi vật liệu "Team" của model sang màu phe.
        public static void Tint(Transform root, Team t, bool glowToo = false)
        {
            foreach (var r in root.GetComponentsInChildren<MeshRenderer>(true))
            {
                var m = r.sharedMaterials;
                for (int i = 0; i < m.Length; i++)
                {
                    if (!m[i]) continue;
                    if (m[i].name.StartsWith("Team")) m[i] = cfg.TeamMat(t);
                    else if (glowToo && m[i].name.StartsWith("Glow")) m[i] = cfg.GlowMat(t);
                }
                r.sharedMaterials = m;
            }
        }
    }
}
