using System.Collections;
using UnityEngine;

namespace BayBay
{
    /// Hiệu ứng hình ảnh. Hạt dùng chung vài ParticleSystem (Emit) nên không cần pool.
    public partial class Fx : MonoBehaviour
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
            I.Prepare();
            I.smoke = I.Create("Smoke", config.fxSmoke, .4f, 1.6f);
        }

        ParticleSystem Create(string n, Material mat, float s0, float s1)
        {
            var go = new GameObject(n); go.transform.SetParent(transform);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var m = ps.main; m.simulationSpace = ParticleSystemSimulationSpace.World; m.maxParticles = 1800; m.playOnAwake = false;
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
            ps.Emit(new ParticleSystem.EmitParams { position = pos, velocity = vel * K, startColor = c, startSize = size * K, startLifetime = life, rotation = Sample(0,360) }, 1);

        public static void Flash(Vector3 pos, Color c, float size) => Emit(I.glow, pos, Vector3.zero, c, size, .08f);

        public static void Spark(Vector3 pos, Color c, int count, float speed)
        {
            for (int i = 0; i < (Sfx.Quality == 0 ? (count+1)/2 : count); i++) Emit(I.glow, pos, Scatter() * (speed * Sample(.4f, 1)), c, Sample(.25f, .55f), Sample(.2f, .45f));
        }

        public static void Smoke(Vector3 pos, Color c, int count, float size)
        {
            for (int i = 0; i < (Sfx.Quality == 0 ? (count+1)/2 : count); i++) Emit(I.smoke, pos + Scatter()*Sample(0,1) * size * .4f * K, Scatter()*Sample(0,1) * size * 1.5f, c, size * Sample(.6f, 1.2f), Sample(.4f, .9f));
        }

        public static void Explosion(Vector3 pos, float size) => Explosion(pos,size,null);

        internal static void Explosion(Vector3 pos, float size, AircraftFX fx)
        {
            if(fx!=null)
            {
                Wave(fx,pos,I.eye.transform.rotation,size*6,.62f);
                Spark(pos,fx.Edge,19,22);
            }
            Emit(I.glow, pos, Vector3.zero, fx?.Core ?? new Color(1, .85f, .5f), size * 5, .18f);
            for (int i = 0; i < 12; i++) Emit(I.glow, pos, Scatter() * size * 5, new Color(1, Sample(.3f, .7f), .1f), size * Sample(.7f, 1.4f), Sample(.25f, .5f));
            Smoke(pos, new Color(.25f, .24f, .27f, .7f), 9, size * 1.3f);
            Ring(pos, fx?.Edge ?? new Color(1, .7f, .3f), size * 7, .35f);
            Fireball(pos,size);
            Sfx.Play(fx?.Break ?? (size < 1.8f ? "Burst" : Sfx.Boom), pos, Mathf.Clamp(size * .5f, .3f, 1));
        }

        MaterialPropertyBlock jetTint;
        internal static void PaintJet(Renderer renderer, Color c)
        {
            var jetTint=I.jetTint ??= new MaterialPropertyBlock();
            jetTint.SetColor("_BaseColor",c);
            jetTint.SetColor("_Emission",c*2.1f);
            renderer.SetPropertyBlock(jetTint);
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

        public static TrailRenderer Trail(Transform point)
        {
            var tr = new GameObject("Trail").AddComponent<TrailRenderer>();
            tr.transform.SetParent(point, false);
            tr.sharedMaterial = cfg.fxLine; tr.time = .75f; tr.startWidth = .4f; tr.endWidth = .1f; tr.minVertexDistance = .8f;
            tr.startColor = new Color(1, .96f, .9f, .1f); tr.endColor = new Color(1, .9f, .8f, 0);
            tr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return tr;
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
