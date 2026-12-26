using UnityEngine;

namespace BayBay
{
    /// Camera bám sau đuôi máy bay, trễ nhẹ theo hướng quay.
    [RequireComponent(typeof(Camera))]
    public class CameraRig : MonoBehaviour
    {
        public static readonly Vector3 ShowroomPos = new(-150, 34, 0);
        public float distance = 13, height = 3.9f, lag = 4.5f, fov = 62, boostFov = 74;
        static float shake;
        Camera cam;
        Quaternion rot = Quaternion.Euler(0, 90, 0);
        Vector3 anchor;
        float dist, tilt;
        bool wasAlive;

        public static void Shake(float amount) => shake = Mathf.Min(1, shake + amount);
        void Awake() { shake = 0; cam = GetComponent<Camera>(); dist = distance; }

        void LateUpdate()
        {
            var mm = MatchManager.I; float dt = Time.deltaTime;
            if (mm.State == MatchState.Menu)
            {
                cam.fieldOfView = 40;
                transform.position = ShowroomPos + new Vector3(-16, 4.5f, 1.5f);
                transform.LookAt(ShowroomPos + new Vector3(0, -.6f, 1.5f));
                return;
            }
            var p = mm.Player;
            if (!p) return;
            if (p.Alive)
            {
                bool lookAim = !mm.Racing && PlayerInput.Active;
                var goal = lookAim ? Quaternion.Euler(-PlayerInput.AimPitch, PlayerInput.AimYaw, 0) : p.CamFacing;
                if (!wasAlive) rot = goal;
                anchor = p.transform.position;
                // Không chiến: bám trực tiếp theo hướng chuột để tâm ngắm không bị trôi khỏi mục tiêu.
                rot = Quaternion.Slerp(rot, goal, 1 - Mathf.Exp(-(lookAim ? 22 : lag) * dt));
                float wantTilt = PlayerInput.FreeLooking ? 0 : -p.steer.x * (lookAim ? 5 : 7);
                tilt = Mathf.Lerp(tilt, wantTilt, 1 - Mathf.Exp(-6 * dt));
                float k = 1 - Mathf.Exp(-3.5f * dt);
                bool finish=mm.Racing && RaceManager.I && RaceManager.I.Me.Finished;
                // Keep long tails and tilted wings in frame when braking.
                float clearance = p.CameraClearance * (p.brake ? 1 : .52f);
                dist = Mathf.Lerp(dist, distance + clearance + (finish ? 4 : p.Boosting ? 2.5f : p.brake ? -3 : 0), k);
                cam.fieldOfView = Mathf.Lerp(cam.fieldOfView, finish ? 52 : p.Boosting ? boostFov : fov, k);
            }
            else rot = Quaternion.Euler(12, rot.eulerAngles.y + 14 * dt, 0); // bị hạ: lượn quanh chỗ rơi
            wasAlive = p.Alive;

            var up = rot * Vector3.up; var want = anchor - rot * Vector3.forward * dist * (p.Alive ? 1 : 2.2f) + up * height;
            var d = want - anchor;
            if (Physics.SphereCast(anchor, 1, d.normalized, out var hit, d.magnitude, Damageable.ObstacleMask)) want = anchor + d.normalized * Mathf.Max(3, hit.distance);
            shake = Mathf.MoveTowards(shake, 0, dt * 2);
            transform.SetPositionAndRotation(want + Random.insideUnitSphere * (shake * .8f), rot * Quaternion.Euler(0, 0, tilt));
        }
    }
}
