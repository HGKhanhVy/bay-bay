using UnityEngine;
#if UNITY_WEBGL && !UNITY_EDITOR
using System.Runtime.InteropServices;
#endif

namespace BayBay
{
    // Cập nhật một lần mỗi khung hình, trước PlayerInput và HUD.
    internal static class FlightPointer
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        enum Mode { Released = -1, Waiting, Locked, Absolute }

        [DllImport("__Internal")] static extern void BayBay_SetFlightPointer(int enabled);
        [DllImport("__Internal")] static extern Mode BayBay_PollFlightPointer(out float dx, out float dy);

        static Mode mode;
        static Vector2 sight;
        static bool blockFire;
        public static bool Waiting => mode == Mode.Waiting;
        public static bool Unavailable => mode == Mode.Absolute;

        public static void SetFlying(bool flying)
        {
            WebGLInput.stickyCursorLock = false;
            mode = Mode.Waiting;
            blockFire = true;
            Recenter();
            BayBay_SetFlightPointer(flying ? 1 : 0);
            // Khi khóa, trình duyệt tự ẩn chuột. Khi chờ nhấp, cần thấy con trỏ.
            Cursor.visible = true;
        }

        public static bool Poll()
        {
            var next = BayBay_PollFlightPointer(out float dx, out float dy);
            if (next == Mode.Released) return false;
            if (mode != next)
            {
                mode = next;
                Recenter();
                blockFire = true;
                Cursor.visible = mode != Mode.Absolute;
            }
            else if (mode == Mode.Locked)
            {
                sight.x = Mathf.Clamp01(sight.x + dx);
                sight.y = Mathf.Clamp01(sight.y + dy);
            }
            return true;
        }

        public static void Recenter() => sight = new Vector2(.5f, .5f);
        public static Vector2 Aim(Vector2 position) => mode == Mode.Locked
            ? new Vector2(sight.x * Screen.width, sight.y * Screen.height) : position;

        // Cú nhấp giành lại chuột không được bắn đạn.
        public static bool Fire(bool pressed)
        {
            if (!pressed) blockFire = false;
            return pressed && !blockFire;
        }
#else
        public static bool Waiting => false;
        public static bool Unavailable => false;
        public static void SetFlying(bool flying) => Cursor.visible = !flying;
        public static bool Poll() => true;
        public static void Recenter() { }
        public static Vector2 Aim(Vector2 position) => position;
        public static bool Fire(bool pressed) => pressed;
#endif
    }
}
