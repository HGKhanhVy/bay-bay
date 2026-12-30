using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace BayBay
{
    /// Chuột xoay trực tiếp hướng nhìn (Direct Mouse-Aim), máy bay tự bám theo tâm giữa màn hình.
    /// Tab / chuột giữa: ghim đổi mục tiêu; giữ Alt: nhìn tự do mà không đổi hướng bay; W/Shift tăng tốc, S phanh, A/D lướt ngang; chuột trái bắn; Q/chuột phải và E kỹ năng, C né/đỡ, Space tuyệt kỹ.
    [RequireComponent(typeof(PlaneController))]
    public class PlayerInput : MonoBehaviour
    {
        /// Vị trí tâm ngắm trên màn hình (pixel) — luôn nằm cố định giữa màn hình.
        public static Vector2 Reticle { get; private set; }
        public static bool Active { get; private set; }
        public static float AimYaw { get; private set; }
        public static float AimPitch { get; private set; }
        public static bool FreeLooking { get; private set; }
        public static bool Pinned { get; private set; }
        public static float Sensitivity { get => PlayerPrefs.GetFloat("mouse_sens", 1f); set => PlayerPrefs.SetFloat("mouse_sens", Mathf.Clamp(value, .25f, 3f)); }

        const float LockAngle = 12, AssistAngle = 7, PinnedAssistAngle = 10;
        const float BaseSens = .14f, MaxAimPitch = 58, MaxFreeYaw = 115;

        PlaneController plane;
        Damageable pinnedTarget;
        float ready, flightYaw, flightPitch;
        bool wasFreeLook;

        void Awake()
        {
            plane = GetComponent<PlaneController>();
            Reticle = new Vector2(Screen.width, Screen.height) * .5f;
        }

        void OnDisable()
        {
            Active = false; FreeLooking = false; Pinned = false; ready = 0;
        }

        void Update()
        {
            var k = FlightKeys.Read(); var m = Mouse.current;
            var screen = new Vector2(Screen.width, Screen.height);
            Reticle = screen * .5f;

            if (!FlightKeys.Enabled || m == null || !MatchManager.Playing || MatchManager.I.MenuOpen || !plane.Alive)
            {
                Active = false; FreeLooking = false; Pinned = false; wasFreeLook = false; pinnedTarget = null;
                plane.steer = Vector2.zero; plane.strafe = 0; plane.fire = plane.boost = plane.brake = false; plane.lockTarget = null; plane.assist = false; ready = 0;
                return;
            }

            // Read the WebGL key buffer only once per frame, including free-flight shortcuts.
            if (TrialFlight.Active) TrialFlight.Active.HandleInput(k, plane);
            bool fresh = ready == 0;
            // Vừa xuất kích hoặc vừa thoát tạm dừng: đồng bộ hướng nhìn với mũi máy bay để không giật.
            if (fresh)
            {
                AimYaw = flightYaw = plane.Heading;
                AimPitch = flightPitch = plane.Pitch;
                pinnedTarget = null; wasFreeLook = false;
            }
            Active = true;
            ready = Mathf.MoveTowards(ready, 1, Time.deltaTime * 2.5f);

            // Chuyển đổi chế độ nhìn tự do (giữ Alt): giữ nguyên đường bay hiện tại khi xoay camera quan sát.
            FreeLooking = k.Held(Key.LeftAlt) || k.Held(Key.RightAlt);
            if (FreeLooking && !wasFreeLook) { flightYaw = AimYaw; flightPitch = AimPitch; }
            wasFreeLook = FreeLooking;

            // Xoay hướng nhìn trực tiếp theo độ dịch chuột (delta).
            var delta = m.delta.ReadValue();
            float sens = BaseSens * Sensitivity;
            if (FreeLooking)
            {
                float off = Mathf.Clamp(Mathf.DeltaAngle(flightYaw, AimYaw) + delta.x * sens, -MaxFreeYaw, MaxFreeYaw);
                AimYaw = Mathf.Repeat(flightYaw + off, 360);
                AimPitch = Mathf.Clamp(AimPitch + delta.y * sens, -MaxAimPitch, MaxAimPitch);
            }
            else
            {
                AimYaw = Mathf.Repeat(AimYaw + delta.x * sens, 360);
                AimPitch = Mathf.Clamp(AimPitch + delta.y * sens, -MaxAimPitch, MaxAimPitch);
                // Sát trần/đáy hẻm thì kéo nhẹ hướng nhìn vào trong khoảng bay được.
                float maxP = Mathf.Clamp((ArenaGrid.CeilY - plane.Pos.y) * 4, -8, MaxAimPitch);
                float minP = Mathf.Clamp((ArenaGrid.FloorY - plane.Pos.y) * 4, -MaxAimPitch, 8);
                if (AimPitch > maxP) AimPitch = Mathf.MoveTowards(AimPitch, maxP, 120 * Time.deltaTime);
                if (AimPitch < minP) AimPitch = Mathf.MoveTowards(AimPitch, minP, 120 * Time.deltaTime);
                flightYaw = AimYaw;
                flightPitch = AimPitch;
            }

            // Máy bay tự nghiêng cánh & bẻ lái mượt theo hướng bay mục tiêu. Buông chuột = bay thẳng.
            float targetYaw = FreeLooking ? flightYaw : AimYaw;
            float targetPitch = FreeLooking ? flightPitch : AimPitch;
            float dy = Mathf.DeltaAngle(plane.Heading, targetYaw);
            float dp = targetPitch - plane.Pitch;
            plane.steer = new Vector2(Mathf.Clamp(dy / 24f, -1f, 1f), Mathf.Clamp(dp / 18f, -1f, 1f)) * (ready * ready);

            plane.strafe = (k.Held(Key.D) || k.Held(Key.RightArrow) ? 1 : 0) - (k.Held(Key.A) || k.Held(Key.LeftArrow) ? 1 : 0);
            plane.boost = k.Held(Key.W) || k.Held(Key.UpArrow) || k.Held(Key.LeftShift);
            plane.brake = k.Held(Key.S) || k.Held(Key.DownArrow);

            // Khóa mục tiêu bằng tâm giữa màn hình hoặc ghim thủ công bằng Tab / chuột giữa.
            var ray = Camera.main.ScreenPointToRay(Reticle);
            if (k.Pressed(Key.Tab) || m.middleButton.wasPressedThisFrame) pinnedTarget = CycleTarget(ray);
            if (pinnedTarget && !ValidTarget(pinnedTarget, plane.data.range + 140)) pinnedTarget = null;
            Pinned = pinnedTarget;

            if (pinnedTarget)
            {
                plane.lockTarget = pinnedTarget;
                float a = AngleTo(ray, pinnedTarget);
                plane.assist = a < PinnedAssistAngle && ArenaGrid.Clear(plane.Pos, Vector3.MoveTowards(pinnedTarget.Pos, plane.Pos, pinnedTarget.radius + 3));
            }
            else
            {
                plane.lockTarget = FindLock(ray, out float angle);
                plane.assist = plane.lockTarget && angle < AssistAngle;
            }

            if(plane.Jammed){plane.assist=false;plane.lockTarget=pinnedTarget=null;Pinned=false;}
            plane.aimPoint = plane.assist ? Lead(plane, plane.lockTarget) : ray.GetPoint(plane.data.range);

            plane.fire = m.leftButton.isPressed;
            if (k.Pressed(Key.Q) || m.rightButton.wasPressedThisFrame) plane.UseSkill(0);
            if (k.Pressed(Key.E)) plane.UseSkill(1);
            if (k.Pressed(Key.C))
            {
                plane.command=plane.strafe!=0 ? (int)plane.strafe : plane.brake ? 2 : 0;
                plane.UseSkill(2);
            }
            if (k.Pressed(Key.Space)) plane.UseSkill(3);
        }

        /// Điểm đón đầu mục tiêu đang bay.
        public static Vector3 Lead(PlaneController me, Damageable t)
        {
            if (t is not PlaneController p) return t.Pos;
            float time = Vector3.Distance(t.Pos, me.Pos) / (me.data.bulletSpeed + me.CruiseSpeed);
            return t.Pos + p.Velocity * time;
        }

        bool ValidTarget(Damageable d, float maxDist) =>
            d && d.Alive && d.HostileTo(plane.team)
            && (d is not PlaneController p || !p.Decoy && p.VisibleTo(plane.team))
            && Vector3.Distance(d.Pos, plane.Pos) <= maxDist;

        static float AngleTo(Ray ray, Damageable d)
        {
            var to = d.Pos - ray.origin;
            float dist = Mathf.Max(.01f, to.magnitude);
            return Mathf.Max(0, Vector3.Angle(ray.direction, to) - Mathf.Atan(d.radius / dist) * Mathf.Rad2Deg);
        }

        Damageable CycleTarget(Ray ray)
        {
            var list = new List<(Damageable d, float score)>();
            foreach (var d in Damageable.All)
            {
                if (d is not PlaneController && d is not EchoTarget && d is not FoeTarget || !ValidTarget(d, plane.data.range + 120)) continue;
                float a = AngleTo(ray, d);
                if (a > 75) continue;
                list.Add((d, a));
            }
            if (list.Count == 0) return null;
            list.Sort((x, y) => x.score.CompareTo(y.score));
            int cur = list.FindIndex(x => x.d == pinnedTarget);
            return list[(cur + 1) % list.Count].d;
        }

        Damageable FindLock(Ray ray, out float angle)
        {
            Damageable best = null; angle = LockAngle; float bestScore = LockAngle;
            foreach (var d in Damageable.All)
            {
                if (!ValidTarget(d, plane.data.range + 60)) continue;
                float a = AngleTo(ray, d);
                if (d == plane.lockTarget) a *= .7f;             // giữ khóa cũ cho đỡ nhảy
                float score = d is PlaneController ? a : a + 3;  // ưu tiên máy bay
                if (score >= bestScore || !ArenaGrid.Clear(plane.Pos, Vector3.MoveTowards(d.Pos, plane.Pos, d.radius + 3))) continue;
                bestScore = score; angle = a; best = d;
            }
            return best;
        }
    }
}
