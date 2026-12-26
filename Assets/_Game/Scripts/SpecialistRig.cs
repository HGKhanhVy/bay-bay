using System.Collections.Generic;
using UnityEngine;

namespace BayBay
{
    /// Bộ phận chuyển động của Phantom X, Seraph và Inferno: mở khoang vũ khí, bung cánh, thả drone.
    public class SpecialistRig
    {
        enum Part { Door, Pod, PodLift, BombDoor, Rack, RackLift, Hatch, Array, ArrayLift, Wing, Rail, Segment, Drone, Elevon, BayDoor, Foil, Resonator, Prism, Orbit }
        class Motion { public Transform t; public Part part; public Vector3 pos; public Quaternion rot; public float side; public int index; }

        readonly Transform model;
        readonly List<Motion> motions = new();
        readonly Dictionary<string, Transform> points = new();
        float baysUntil, bellyUntil, wingsUntil, dronesUntil, bays, belly, wings, drones, flight;
        PlaneController ward;

        SpecialistRig(Transform model) => this.model = model;

        /// Trả về null nếu máy bay không có bộ phận nào kiểu này.
        public static SpecialistRig Find(Transform visual)
        {
            var rig = new SpecialistRig(visual);
            foreach (var t in visual.GetComponentsInChildren<Transform>())
            {
                rig.points[t.name] = t;
                Part? p = t.name switch
                {
                    var n when n.StartsWith("Missile_Door_") => Part.Door,
                    var n when n.StartsWith("Missile_Pod_") => Part.Pod,
                    var n when n.StartsWith("Pod_Lift_") => Part.PodLift,
                    var n when n.StartsWith("Bomb_Door_") => Part.BombDoor,
                    "Cluster_Bomb_Rack" => Part.Rack,
                    "Cradle_Lift" => Part.RackLift,
                    var n when n.StartsWith("Salvo_Hatch_") => Part.Hatch,
                    "Salvo_Array" => Part.Array,
                    "Salvo_Lift" => Part.ArrayLift,
                    var n when n.StartsWith("Wing_Plane_") => Part.Wing,
                    var n when n.StartsWith("Wing_Rail_") => Part.Rail,
                    var n when n.StartsWith("Wing_Segment_") => Part.Segment,
                    var n when n.StartsWith("Repair_Drone_") => Part.Drone,
                    var n when n.StartsWith("Control_Surface_") => Part.Elevon,
                    var n when n.StartsWith("Weapon_Door_") => Part.BayDoor,
                    var n when n.StartsWith("Foil_") => Part.Foil,
                    var n when n.StartsWith("Resonator_") => Part.Resonator,
                    var n when n.StartsWith("Prism_") => Part.Prism,
                    "Orbit" => Part.Orbit,
                    _ => null
                };
                if (p == null) continue;
                bool left = t.name.EndsWith("Left") || t.name.EndsWith("_L") || t.name.Contains("_L_");
                rig.motions.Add(new Motion { t = t, part = p.Value, pos = t.localPosition, rot = t.localRotation, side = left ? -1 : 1, index = p == Part.Wing ? t.name["Wing_Plane_".Length] - '1' : 0 });
            }
            return rig.motions.Count > 0 ? rig : null;
        }

        public Transform Point(string name) => points.TryGetValue(name, out var t) ? t : model;
        public Vector3 Origin(string name) => points.TryGetValue(name, out var t) ? t.position : model.position;
        public void OpenBays(float time) => baysUntil = Time.time + time;
        public void OpenBelly(float time) => bellyUntil = Time.time + time;
        public void ExpandWings(float time) => wingsUntil = Time.time + time;
        /// Drone rời thân, bay kèm máy bay được chữa.
        public void LaunchDrones(PlaneController to, float time) { ward = to; dronesUntil = Time.time + time; }

        public void Animate(float dt, float bank)
        {
            float Go(float v, float until, float speed) => Mathf.MoveTowards(v, Time.time < until ? 1 : 0, speed * dt);
            bays = Go(bays, baysUntil, 5); belly = Go(belly, bellyUntil, 4); wings = Go(wings, wingsUntil, 3.5f); drones = Go(drones, dronesUntil, 2.5f);
            flight += dt * 160;
            // Cửa mở trước, giàn trượt ra sau.
            float door = Mathf.SmoothStep(0, 1, bays * 2), slide = Mathf.SmoothStep(0, 1, bays * 2 - 1);
            float hatch = Mathf.SmoothStep(0, 1, belly * 2), drop = Mathf.SmoothStep(0, 1, belly * 2 - 1), spread = Mathf.SmoothStep(0, 1, wings);
            foreach (var m in motions)
            {
                Vector3 p = m.pos; float z = 0, x = 0, y = 0;
                switch (m.part)
                {
                    case Part.Foil: z = m.side * (m.t.name.Contains("Fore") ? -1 : 1) * spread * 10; break;
                    case Part.Resonator: p.z += spread * .56f; break;
                    case Part.Prism: y = flight * m.side; p.y += .095f * Mathf.Sin(flight * .024f) + spread * .55f; break;
                    case Part.Orbit: x = spread * 4; break;
                    case Part.Door: z = -m.side * 105 * door; break;
                    case Part.Hatch: z = -m.side * 110 * door; break;
                    case Part.BayDoor: z = m.side * 95 * door; break;
                    case Part.BombDoor: z = m.side * 100 * hatch; break;
                    case Part.Pod: p.y += .95f * slide; break;
                    case Part.PodLift: p.y += .5f * slide; break;
                    case Part.Array: p.y += .7f * slide; break;
                    case Part.ArrayLift: p.y += .35f * slide; break;
                    case Part.Rack: p.y -= .95f * drop; break;
                    case Part.RackLift: p.y -= .5f * drop; break;
                    case Part.Wing: z = m.side * (1 - m.index) * 17 * spread; p.x += m.side * .15f * spread; break;
                    case Part.Segment: p.x += m.side * 1.1f * spread; break;
                    case Part.Rail: p.x += m.side * .55f * spread; break;
                    case Part.Elevon: x = Mathf.Clamp(bank * m.side, -1, 1) * 14; break;
                }
                m.t.localPosition = p; m.t.localRotation = m.rot * Quaternion.Euler(x, y, z);
                if (m.part != Part.Drone || drones <= 0) continue;
                var goal = ward ? ward : null;
                var center = goal ? goal.Pos : model.position;
                var orbit = center + Quaternion.Euler(0, flight + (m.side > 0 ? 180 : 0), 0) * Vector3.forward * 6 + Vector3.up * 2.5f;
                float k = Mathf.SmoothStep(0, 1, drones);
                m.t.position = Vector3.Lerp(m.t.position, orbit, k);
                var look = center - m.t.position;
                if (look.sqrMagnitude > .1f) m.t.rotation = Quaternion.Slerp(m.t.rotation, Quaternion.LookRotation(look), k);
            }
        }
    }
}
