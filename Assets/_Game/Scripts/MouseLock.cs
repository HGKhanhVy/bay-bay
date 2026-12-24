using UnityEngine;
#if UNITY_WEBGL && !UNITY_EDITOR
using System.Runtime.InteropServices;
#endif

namespace BayBay
{
    /// Giữ chuột trong khung game khi chơi trên web. Trình duyệt chỉ cho khóa sau một cú bấm, và phím Esc luôn nhả khóa.
    public static class MouseLock
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        [DllImport("__Internal")] static extern int BayBay_PointerLocked();
        [DllImport("__Internal")] static extern void BayBay_LockPointer();
        public const bool Supported = true;
        static void Ask() { Cursor.lockState = CursorLockMode.Locked; BayBay_LockPointer(); }
        public static bool Locked => BayBay_PointerLocked() != 0;
#else
        public const bool Supported = false;
        public static bool Locked => false;
        static void Ask() { }
#endif
        static bool held;

        /// Vào lúc điều khiển máy bay thì ẩn và khóa chuột; ở bảng chọn thì trả chuột lại.
        public static void Set(bool playing)
        {
            Cursor.visible = !playing; held = false;
            if (!Supported) return;
            if (playing) Ask(); else Cursor.lockState = CursorLockMode.None;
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
