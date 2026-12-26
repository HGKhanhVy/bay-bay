using UnityEngine;
using UnityEngine.InputSystem;

namespace BayBay
{
    /// Phím khi đua: W ga, Shift (hoặc S) thắng, A/D bẻ lái, K hoặc chuột phải drift, Space tăng tốc (phụt xuất phát, phụt sau drift, xả N2O) hoặc dùng đạo cụ, Q/E kỹ năng, F đổi đạo cụ, R quay lại giữa đường.
    [DefaultExecutionOrder(-60)]
    public class RaceInput : MonoBehaviour
    {
        Racer r; float held;
        void Update()
        {
            var rm = RaceManager.I; var k = Keyboard.current; if (!rm || rm.Me == null) return;
            r = rm.Me; if (r.bot) return;
            if (k == null || !MatchManager.Playing || MatchManager.I.MenuOpen) { r.steer = held = 0; r.gas = r.brake = r.drift = false; return; }
            float want = (k.dKey.isPressed || k.rightArrowKey.isPressed ? 1 : 0) - (k.aKey.isPressed || k.leftArrowKey.isPressed ? 1 : 0);
            held = Mathf.MoveTowards(held, want, (want == 0 || want * held < 0 ? 9 : 5) * Time.deltaTime); r.steer = held;
            r.gas = k.wKey.isPressed || k.upArrowKey.isPressed; r.brake = k.leftShiftKey.isPressed || k.rightShiftKey.isPressed || k.sKey.isPressed || k.downArrowKey.isPressed;
            r.drift = k.kKey.isPressed || Mouse.current != null && Mouse.current.rightButton.isPressed;
            // Một phím Space cho mọi kiểu tăng tốc: đang có nhịp phụt thì phụt trước, không phí bình N2O hay đạo cụ.
            if (k.spaceKey.wasPressedThisFrame && !rm.TryStartBoost(r)) { if (r.MiniReady) r.gasDown = true; else r.use = true; }
            if (k.qKey.wasPressedThisFrame) r.skill[0] = true;
            if (k.eKey.wasPressedThisFrame) r.skill[1] = true;
            if (k.fKey.wasPressedThisFrame) r.swap = true;
            if (k.rKey.wasPressedThisFrame) r.reset = true;
        }
    }
}
