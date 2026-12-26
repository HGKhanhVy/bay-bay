using UnityEngine;
#if UNITY_WEBGL && !UNITY_EDITOR
using System.Runtime.InteropServices;
#endif

namespace BayBay
{
    /// Giữ chuột trong khung game khi đang bay (web: khóa chuột & toàn màn hình; Windows: giới hạn chuột trong cửa sổ). Phím Esc nhả khóa.
    public static class MouseLock
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        [DllImport("__Internal")] static extern int BayBay_PointerLocked();
        [DllImport("__Internal")] static extern void BayBay_Play(int on);
        [DllImport("__Internal")] static extern void BayBay_Fullscreen();
        public const bool Supported = true;
        static void Ask() { Cursor.lockState = CursorLockMode.Locked; BayBay_Play(1); }
        static void Free() { Cursor.lockState = CursorLockMode.None; BayBay_Play(0); }
        /// Gọi ngay trong cú bấm nút.
        public static void Fullscreen() => BayBay_Fullscreen();
        public static bool Locked => BayBay_PointerLocked() != 0;
#else
        public const bool Supported = false;
        public static bool Locked => Cursor.lockState == CursorLockMode.Locked;
        // Không chiến bay tự do cần khóa tâm cửa sổ để xoay chuột 360° (vẫn ở chế độ cửa sổ); Đua chỉ cần giới hạn trong cửa sổ.
        static void Ask() { Cursor.lockState = MatchManager.I && MatchManager.I.Racing ? CursorLockMode.Confined : CursorLockMode.Locked; }
        static void Free() { Cursor.lockState = CursorLockMode.None; }
        public static void Fullscreen() { }
#endif
        static bool held;

        /// Vào lúc điều khiển máy bay thì ẩn và khóa chuột; ở bảng chọn thì trả chuột lại.
        public static void Set(bool playing)
        {
            FlightKeys.SetFlying(playing);
            Cursor.visible = !playing; held = false;
            if (playing) Ask(); else Free();
        }

        /// Gọi mỗi khung hình khi đang bay. Trả về true nếu trình duyệt vừa nhả chuột (Esc, đổi tab).
        public static bool JustLost(bool clicked)
        {
            if (!Supported) return false;
            if (Locked) { held = true; return false; }
            if (held) { held = false; return true; }
            if (clicked) Ask();
            return false;
        }
    }
}
