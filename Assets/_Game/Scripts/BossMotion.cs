using System.Collections.Generic;
using UnityEngine;

namespace BayBay
{
    /// Chuyển động chờ của tàu mẹ, dựa trên tên khớp đặt trong Blender (BlenderSource/fleet_*.py). Gắn vào gốc mô hình là chạy.
    public sealed class BossMotion : MonoBehaviour
    {
        enum Kind { Swing, Spin, Slide, Bob, Flicker, Glow }
        struct Track
        {
            public Kind kind; public Transform t; public Renderer r; public Quaternion rot; public Vector3 pos, axis;
            public float amp, speed, phase, side;   // side: 0 dao động hai phía, 1 chỉ mở ra rồi khép lại
        }
        readonly List<Track> tracks = new();
        static readonly int GlowId = Shader.PropertyToID("_Glow");
        MaterialPropertyBlock block;
        Vector3 home; float clock;
        /// Trong trận: tháp pháo, nòng và cửa lõi do BossController điều khiển.
        public bool combat;
        /// Bộ phận đã bị phá thì đứng yên và tắt sáng.
        public void Kill(Transform joint) => tracks.RemoveAll(k => k.t == joint || k.t.IsChildOf(joint));

        // Blender (X ngang, Y mũi, Z lên) sang Unity: đổi chỗ Y và Z
        static Vector3 B(float x, float y, float z) => new Vector3(x, z, y).normalized;
        static readonly Vector3 Up = B(0, 0, 1), Pitch = B(-1, 0, 0), Roll = B(0, 1, 0);

        void Start()
        {
            block = new MaterialPropertyBlock();
            home = transform.localPosition;
            foreach (var t in GetComponentsInChildren<Transform>()) if (t != transform) Bind(t);
        }

        void Add(Kind k, Transform t, Vector3 axis, float amp, float period, float phase = 0, float side = 0) =>
            tracks.Add(new Track { kind = k, t = t, r = t.GetComponent<Renderer>(), rot = t.localRotation, pos = t.localPosition, axis = axis, amp = amp, speed = Mathf.PI * 2 / period, phase = phase, side = side });

        void Bind(Transform t)
        {
            var p = t.name.Split('_'); string kind = p[0], tag = p.Length > 1 ? p[1] : "";
            // Mốc Weak_, FX_, Muzzle_... là con rỗng, không có lưới
            if (!t.GetComponent<Renderer>() || combat && (kind == "Turret" || kind == "Barrels" || kind == "Shutter")) return;
            float s = tag.StartsWith("L") ? 1 : -1, n = tag.Length > 0 && char.IsDigit(tag[^1]) ? tag[^1] - '0' : 0;
            float seed = (t.localPosition.x * .13f + t.localPosition.z * .07f) % 6.28f;
            var pos = t.localPosition; var outward = new Vector3(pos.x, 0, pos.z).normalized;
            switch (kind)
            {
                case "Radar": Add(Kind.Spin, t, Up, 55, 1); break;
                case "Halo": Add(Kind.Spin, t, Up, 24, 1); Add(Kind.Glow, t, Up, .3f, 3); break;
                case "Turret": Add(Kind.Swing, t, Up, 20, 7 + n, seed); break;
                case "Barrels": Add(Kind.Swing, t, Pitch, 9, 5, seed, 1); break;
                case "Crane": Add(Kind.Swing, t, Up, 38, 14); break;
                case "Shutter": Add(Kind.Slide, t, new Vector3(Mathf.Sign(pos.x), 0, 0), 2.6f, 6, 0, 1); break;
                case "Gill": Add(Kind.Slide, t, new Vector3(Mathf.Sign(pos.x) * .5f, 1, 0).normalized, 1.6f, 5, -n * .7f, 1); Add(Kind.Glow, t, Up, .5f, 5, -n * .7f); break;
                case "Fin": Add(Kind.Swing, t, Roll, 11 * s, 5); break;
                case "Fluke": Add(Kind.Swing, t, Roll, -10 * s, 5, -1.2f); break;
                case "Neck": Add(Kind.Swing, t, Pitch, 6, 6, tag == "M" ? 0 : s * 1.6f); if (tag != "M") Add(Kind.Swing, t, Roll, 5 * s, 8, s); break;
                case "Head": Add(Kind.Swing, t, Up, 13, 5.5f, tag == "M" ? 0 : s * 2.1f); Add(Kind.Glow, t, Up, .5f, 2.4f, s); break;
                case "Spire": Add(Kind.Swing, t, Up, 8, 10, seed); break;
                case "Arc": Add(Kind.Flicker, t, Up, .3f, 1, seed); break;
                case "Shield": Add(Kind.Slide, t, outward, 5, 7, seed * .5f, 1); Add(Kind.Glow, t, Up, .5f, 3.5f, seed); break;
                case "Petal": Add(Kind.Swing, t, Vector3.Cross(Vector3.up, outward), -10, 7, seed * .3f, 1); break;
                case "Bay": Add(Kind.Glow, t, Up, .5f, 3, seed); break;
                case "Arm":
                    float gait = (tag[0] == 'L' ? 0 : Mathf.PI) + n * 1.5f; int link = p.Length > 2 ? p[2][0] - '0' : 0;
                    Add(Kind.Swing, t, Roll, new[] { -8f, 11f, -10f }[link] * s, 6, gait - link * .8f); if (link == 0) Add(Kind.Swing, t, Up, 6, 6, gait + 1.5f); break;
                case "Ring":   // hai vành trước quay trọn vòng, vành sau có nan xuyên thân nên chỉ lắc
                    var ax = n == 0 ? RingAxis(14, 8) : n == 1 ? RingAxis(-4, -12) : RingAxis(10, 3);
                    if (n < 2) Add(Kind.Spin, t, ax, n == 0 ? 26 : -18, 1); else Add(Kind.Swing, t, ax, 24, 12);
                    Add(Kind.Glow, t, Up, .4f, 4, n * 2); break;
                case "Furnace": Add(Kind.Glow, t, Up, .6f, 1.7f, n * 2); break;
                case "Engine": Add(Kind.Glow, t, Up, .35f, .9f, seed); break;
                case "Lift": Add(Kind.Glow, t, Up, .3f, 2, seed); break;
                case "Wing": Add(Kind.Swing, t, Roll, 8 * s, 5.5f, -n * .55f); break;
                case "Accretion": Add(Kind.Spin, t, B(0, .3256f, .9455f), 32, 1); break;
                case "Rocks": Add(Kind.Spin, t, B(0, .3256f, .9455f), 9, 1); break;
                case "Keel": Add(Kind.Slide, t, Vector3.down, 5, 8, 0, 1); break;
                case "Rail": Add(Kind.Slide, t, new Vector3(Mathf.Sign(pos.x), 0, 0), 1.4f, 4, 0, 1); Add(Kind.Glow, t, Up, .5f, 2); break;
                case "Beam": Add(Kind.Glow, t, Up, .6f, .8f); break;
                case "Drum": Add(Kind.Spin, t, Pitch, 38, 1); Add(Kind.Glow, t, Up, .3f, 1.3f, seed); break;
                case "Radiator": Add(Kind.Swing, t, Roll, 10 * s, 9); break;
                case "Claw": Add(Kind.Swing, t, Roll, 7 * s, 6, tag.EndsWith("B") ? -.8f : 0); break;
                case "Island": Add(Kind.Bob, t, Vector3.up, 1.6f, 6, n * 1.3f + s); break;
                case "Core": Core(t); break;
            }
        }

        void Core(Transform t)
        {
            Add(Kind.Glow, t, Up, .45f, 2.6f);
            // Pha lê Omega và lõi Eclipse nằm giữa khung, xoay được; các lõi khác gắn liền thân
            if (t.parent && t.parent.name == "Throne") { Add(Kind.Spin, t, Up, 40, 1); Add(Kind.Bob, t, Vector3.up, 1.1f, 4); }
            else if (name.StartsWith("Eclipse")) Add(Kind.Spin, t, Up, 36, 1);
        }

        static Vector3 RingAxis(float yaw, float tilt)
        {
            float a = yaw * Mathf.Deg2Rad, b = tilt * Mathf.Deg2Rad;
            return B(-Mathf.Sin(a) * Mathf.Cos(b), Mathf.Cos(a) * Mathf.Cos(b), Mathf.Sin(b));
        }

        void Update()
        {
            clock += Time.unscaledDeltaTime;
            transform.localPosition = home + Vector3.up * (Mathf.Sin(clock * .9f) * 1.6f);
            transform.localRotation = Quaternion.Euler(Mathf.Sin(clock * .55f) * .8f, 0, Mathf.Sin(clock * .7f) * 1.2f);
            Transform last = null; var turn = Quaternion.identity; var move = Vector3.zero;
            // Các chuyển động của cùng một khớp nằm liền nhau nên cộng dồn được
            for (int i = 0; i < tracks.Count; i++)
            {
                var k = tracks[i];
                if (k.t != last) { last = k.t; turn = Quaternion.identity; move = Vector3.zero; }
                float w = Mathf.Sin(clock * k.speed + k.phase); if (k.side > 0) w = Mathf.SmoothStep(0, 1, w * .5f + .5f);
                switch (k.kind)
                {
                    case Kind.Swing: turn = Quaternion.AngleAxis(k.amp * w, k.axis) * turn; k.t.localRotation = turn * k.rot; break;
                    case Kind.Spin: turn = Quaternion.AngleAxis(k.amp * clock, k.axis) * turn; k.t.localRotation = turn * k.rot; break;
                    case Kind.Slide: case Kind.Bob: move += k.axis * (k.amp * w); k.t.localPosition = k.pos + move; break;
                    case Kind.Flicker:
                        float f = Mathf.PerlinNoise(clock * 9, k.phase);
                        k.t.localScale = new Vector3(1 + (f - .5f) * k.amp, f < .24f ? .02f : .8f + f * .4f, 1 + (f - .5f) * k.amp);
                        k.t.localRotation = Quaternion.AngleAxis(Mathf.Floor(clock * 7 + k.phase) % 2 * 180, Up) * k.rot; break;
                    case Kind.Glow: k.r.GetPropertyBlock(block); block.SetFloat(GlowId, 1.8f * (1 + k.amp * w)); k.r.SetPropertyBlock(block); break;
                }
            }
        }
    }
}
