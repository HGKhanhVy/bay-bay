using UnityEngine;
using UnityEngine.InputSystem;

namespace BayBay
{
    /// Chuột lái và ngắm; W/Shift tăng tốc, S phanh, A/D lướt ngang; chuột trái bắn; Q/chuột phải và E/Space dùng kỹ năng.
    [RequireComponent(typeof(PlaneController))]
    public class PlayerInput : MonoBehaviour
    {
        /// Vị trí tâm ngắm trên màn hình (pixel).
        public static Vector2 Reticle { get; private set; }
        const float LockAngle = 11, AssistAngle = 4.5f;
        PlaneController plane;
        float ready;
        void Awake() => plane = GetComponent<PlaneController>();

        void Update()
        {
            var k = Keyboard.current; var m = Mouse.current;
            if (k == null || m == null || !MatchManager.Playing || MatchManager.I.MenuOpen || !plane.Alive)
            {
                plane.steer = Vector2.zero; plane.strafe = 0; plane.fire = plane.boost = plane.brake = false; plane.lockTarget = null; ready = 0;
                return;
            }
            bool fresh = ready == 0;
            // Vừa xuất kích thì nhận lái từ từ, để chuột còn ở nút bấm không làm máy bay chúi mũi.
            ready = Mathf.MoveTowards(ready, 1, Time.deltaTime * .9f);
            var screen = new Vector2(Screen.width, Screen.height);
            if (MouseLock.Locked)
            {
                // Chuột bị khóa thì vị trí đứng yên, tâm ngắm đi theo quãng di chuột. Vừa xuất kích thì về giữa màn hình.
                if (fresh) Reticle = screen * .5f;
                Reticle = Vector2.Min(Vector2.Max(Reticle + m.delta.ReadValue(), Vector2.zero), screen);
            }
            else Reticle = m.position.ReadValue();
            if (Reticle == Vector2.zero) Reticle = new Vector2(Screen.width, Screen.height) * .5f; // chuột chưa di chuyển lần nào
            var v = (Reticle - new Vector2(Screen.width, Screen.height) * .5f) / (Screen.height * .46f);
            float mag = Mathf.Clamp01((v.magnitude - .05f) / .95f);
            plane.steer = v.normalized * (Mathf.Pow(mag, 1.25f) * ready * ready);
            plane.strafe = (k.dKey.isPressed || k.rightArrowKey.isPressed ? 1 : 0) - (k.aKey.isPressed || k.leftArrowKey.isPressed ? 1 : 0);
            plane.boost = k.wKey.isPressed || k.upArrowKey.isPressed || k.leftShiftKey.isPressed;
            plane.brake = k.sKey.isPressed || k.downArrowKey.isPressed;

            var ray = Camera.main.ScreenPointToRay(Reticle);
            plane.lockTarget = FindLock(ray, out float angle);
            plane.aimPoint = ray.GetPoint(plane.data.range);
            plane.assist = plane.lockTarget && angle < AssistAngle;
            if (plane.assist) plane.aimPoint = Lead(plane, plane.lockTarget);

            plane.fire = m.leftButton.isPressed;
            if (k.qKey.wasPressedThisFrame || m.rightButton.wasPressedThisFrame) plane.UseSkill(0);
            if (k.eKey.wasPressedThisFrame || k.spaceKey.wasPressedThisFrame) plane.UseSkill(1);
        }

        /// Điểm đón đầu mục tiêu đang bay.
        public static Vector3 Lead(PlaneController me, Damageable t)
        {
            if (t is not PlaneController p) return t.Pos;
            float time = Vector3.Distance(t.Pos, me.Pos) / (me.data.bulletSpeed + me.data.speed);
            return t.Pos + p.Velocity * time;
        }

        Damageable FindLock(Ray ray, out float angle)
        {
            Damageable best = null; angle = LockAngle; float bestScore = LockAngle;
            foreach (var d in Damageable.All)
            {
                if (!d.Alive || !d.HostileTo(plane.team) || d is PlaneController p && !p.VisibleTo(plane.team)) continue;
                var to = d.Pos - ray.origin; float dist = to.magnitude;
                if (dist > plane.data.range + 60) continue;
                float a = Mathf.Max(0, Vector3.Angle(ray.direction, to) - Mathf.Atan(d.radius / dist) * Mathf.Rad2Deg);
                if (d == plane.lockTarget) a *= .7f;             // giữ khóa cũ cho đỡ nhảy
                float score = d is PlaneController ? a : a + 3;  // ưu tiên máy bay
                if (score >= bestScore || !ArenaGrid.Clear(plane.Pos, Vector3.MoveTowards(d.Pos, plane.Pos, d.radius + 3))) continue;
                bestScore = score; angle = a; best = d;
            }
            return best;
        }
    }
}
