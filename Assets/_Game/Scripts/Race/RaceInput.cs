using UnityEngine;
using UnityEngine.InputSystem;

namespace BayBay
{
    /// Phím khi đua: W ga, S phanh, A/D bẻ lái, Shift, K hoặc chuột phải drift, W hoặc Space phụt xuất phát và sau drift, Space xả N2O hoặc dùng đạo cụ, Q/E kỹ năng, F đổi đạo cụ, R quay lại giữa đường.
    [DefaultExecutionOrder(-60)]
    public class RaceInput : MonoBehaviour
    {
        Racer r; float held;
        void Update()
        {
            var rm = RaceManager.I; var k = FlightKeys.Read(); if (!rm || rm.Me == null) return;
            r = rm.Me; if (r.bot) return;
            if (!FlightKeys.Enabled || !MatchManager.Playing || MatchManager.I.MenuOpen)
            {
                r.steer = held = 0;
                r.gas = r.brake = r.drift = r.gasDown = r.use = r.swap = r.reset = false;
                r.skill[0] = r.skill[1] = r.skill[2] = r.skill[3] = false;
                return;
            }
            float want = (k.Held(Key.D) || k.Held(Key.RightArrow) ? 1 : 0) - (k.Held(Key.A) || k.Held(Key.LeftArrow) ? 1 : 0);
            held = Mathf.MoveTowards(held, want, (want == 0 || want * held < 0 ? 9 : 5) * Time.deltaTime); r.steer = held;
            r.gas = k.Held(Key.W) || k.Held(Key.UpArrow); r.brake = k.Held(Key.S) || k.Held(Key.DownArrow);
            r.drift = k.Held(Key.LeftShift) || k.Held(Key.RightShift) || k.Held(Key.K) ||
                      (Mouse.current != null && Mouse.current.rightButton.isPressed);
            bool space = k.Pressed(Key.Space);
            if ((k.Pressed(Key.W) || space) && !rm.TryStartBoost(r))
            {
                r.gasDown = true;
                r.use = space;
            }
            if (k.Pressed(Key.Q)) r.skill[0] = true;
            if (k.Pressed(Key.E)) r.skill[1] = true;
            if (k.Pressed(Key.C)) { r.plane.command=want!=0?(int)want:r.brake?2:0; r.skill[2]=true; }
            if (k.Pressed(Key.V)) r.skill[3]=true;
            if (k.Pressed(Key.F)) r.swap = true;
            if (k.Pressed(Key.R)) r.reset = true;
        }
    }
}
