using System.Collections.Generic;
using UnityEngine;

namespace BayBay
{
    /// Tái tạo chuyển động từ pivot Blender. Các giá trị dịch là mét trong model, trước scale của prefab.
    sealed class SpecialistRig
    {
        readonly Dictionary<string, Transform> points = new();
        readonly List<Part> parts = new();
        readonly Transform visual;
        float baysUntil, bellyUntil, wingsUntil, dronesUntil;
        float bays, belly, wings, drones, flight;

        enum Motion { Door, Pod, PodLift, BombDoor, Rack, RackLift, Hatch, Array, ArrayLift, Wing, Drone, Rail, Segment, Bay, Elevon }

        readonly struct Part
        {
            public readonly Transform node;
            public readonly Vector3 rest;
            public readonly Motion motion;
            public readonly int side, stage;

            public Part(Transform t, Motion kind, int sign, int index = 0)
            {
                node = t; rest = t.localPosition; motion = kind; side = sign; stage = index;
            }
        }

        public SpecialistRig(Transform model)
        {
            visual = model;
            foreach (var t in model.GetComponentsInChildren<Transform>())
            {
                points[t.name] = t;
                if (t.name.StartsWith("Wing_Rail_"))
                    parts.Add(new Part(t, Motion.Rail, t.name.StartsWith("Wing_Rail_L") ? -1 : 1));
            }
            void Add(string name, Motion motion, int side = 0, int stage = 0)
            {
                if (points.TryGetValue(name, out var t)) parts.Add(new Part(t, motion, side, stage));
            }
            for (int s = -1; s <= 1; s += 2)
            {
                string side = s < 0 ? "Left" : "Right", tag = s < 0 ? "L" : "R";
                Add("Weapon_Door_" + side, Motion.Bay, s);
                Add("Control_Surface_" + side, Motion.Elevon, s);
                Add("Repair_Drone_" + side, Motion.Drone, s);
                Add("Wing_Segment_" + tag, Motion.Segment, s);
                Add("Missile_Door_" + side, Motion.Door, s);
                Add("Missile_Pod_" + side, Motion.Pod, s);
                Add("Pod_Lift_" + tag, Motion.PodLift, s);
                Add("Bomb_Door_" + side, Motion.BombDoor, s);
                Add("Salvo_Hatch_" + tag, Motion.Hatch, s);
                for (int j = 0; j < 3; j++) Add($"Wing_Plane_{j+1}_{tag}", Motion.Wing, s, j);
            }
            Add("Cluster_Bomb_Rack", Motion.Rack);
            Add("Cradle_Lift", Motion.RackLift);
            Add("Salvo_Array", Motion.Array);
            Add("Salvo_Lift", Motion.ArrayLift);
        }

        public Vector3 Origin(string name) => points.TryGetValue(name, out var t) ? t.position : visual.position;
        public void Reset()
        {
            baysUntil = bellyUntil = wingsUntil = dronesUntil = 0;
            bays = belly = wings = drones = flight = 0;
            Animate(0, 0, 0);
        }

        public void OpenBays(float seconds, bool all = false)
        {
            baysUntil = Mathf.Max(baysUntil, Time.time + seconds);
            if (all) bellyUntil = Time.time + seconds;
        }

        public void LaunchDrones(float seconds) => dronesUntil = Time.time + seconds;
        public void ExpandWings(float seconds) => wingsUntil = Time.time + seconds;

        public void Animate(float dt, float fold, float pitch)
        {
            float Slide(float amount, float until) => Mathf.MoveTowards(amount, Time.time < until ? 1 : 0, dt * 3.5f);
            bays = Slide(bays, baysUntil);
            belly = Slide(belly, bellyUntil);
            drones = Slide(drones, dronesUntil);
            wings = Slide(wings, wingsUntil);
            flight = Mathf.MoveTowards(flight, Mathf.Max(wings, .55f * (1 - Mathf.Clamp01(fold))), dt * 2);
            // Bản lề mở trước khi bệ nâng lên. Đóng theo thứ tự ngược.
            float pod = Mathf.Clamp01(2 * bays - 1), rack = Mathf.Clamp01(2 * belly - 1);
            foreach (var part in parts)
            {
                var t = part.node; int s = part.side, j = part.stage;
                switch (part.motion)
                {
                    case Motion.Bay: t.localRotation = Quaternion.Euler(0, 0, 84 * s * bays); break;
                    case Motion.Elevon: t.localRotation = Quaternion.Euler(-16 * Mathf.Clamp(pitch, -1, 1), 0, 0); break;
                    case Motion.Drone: t.localPosition = part.rest + new Vector3(s * 1.677f, 1.996f, .826f) * drones; break;
                    case Motion.Segment:
                        t.localRotation = Quaternion.Euler(14 * wings, 0, 0);
                        goto case Motion.Rail;
                    case Motion.Rail: t.localPosition = part.rest + Vector3.right * (s * 1.402f * wings); break;
                    case Motion.Wing: t.localPosition = part.rest + new Vector3(s * (1.704f + 1.907f * j), 0, -.811f * (j + 1)) * flight; break;
                    case Motion.Door: t.localRotation = Quaternion.Euler(0, 0, -s * 107 * Mathf.Min(1, 2 * bays)); break;
                    case Motion.Pod:
                        t.localPosition = part.rest + Vector3.up * (.61712f * pod);
                        t.localRotation = Quaternion.Euler(-24 * pod, 0, 0);
                        break;
                    case Motion.PodLift: t.localScale = Vector3.one + Vector3.up * (.61712f / .259f * pod); break;
                    case Motion.BombDoor: t.localRotation = Quaternion.Euler(0, 0, s * 95 * Mathf.Min(1, 2 * belly)); break;
                    case Motion.Rack: t.localPosition = part.rest + Vector3.down * (1.126f * rack); break;
                    case Motion.RackLift: t.localScale = Vector3.one + Vector3.up * (1.126f / .12f * rack); break;
                    case Motion.Hatch: t.localRotation = Quaternion.Euler(0, 0, -s * 105 * Mathf.Min(1, 2 * belly)); break;
                    case Motion.Array: t.localPosition = part.rest + Vector3.up * (.613f * rack); break;
                    case Motion.ArrayLift: t.localScale = Vector3.one + Vector3.up * (.613f / .06f * rack); break;
                }
            }
        }
    }
}
