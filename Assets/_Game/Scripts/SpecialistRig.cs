using System.Collections.Generic;
using UnityEngine;

namespace BayBay
{
    /// Các khớp cơ khí dùng chung giữa xưởng và trận đấu.
    public class SpecialistRig
    {
        enum Part { Door, Pod, PodLift, BombDoor, Rack, RackLift, Hatch, Array, ArrayLift, Wing, Rail, Segment, Drone, Elevon, BayDoor, Foil, Resonator, Prism, Orbit,
            Eclipse, Vane, Tail, Disc, Halo, CinderHatch, Lever, CinderRack, Furnace,
            Sweep, Talon, Corona, Pavise, Piston, Orrery }
        class Motion { public Transform t; public Part part; public Vector3 pos; public Quaternion rot; public float side; public int index; }

        readonly Transform model;
        readonly List<Motion> motions = new();
        readonly Dictionary<string, Transform> points = new();
        float baysUntil, bellyUntil, wingsUntil, dronesUntil, bays, belly, wings, drones, flight;
        PlaneController ward;
        float folded;
        float portUntil, starboardUntil, port, starboard;

        SpecialistRig(Transform model) => this.model = model;

        /// Trả về null nếu máy bay không có bộ phận nào kiểu này.
        public static SpecialistRig Find(Transform visual, int sweep = 0)
        {
            var rig = new SpecialistRig(visual);
            foreach (var t in visual.GetComponentsInChildren<Transform>(true))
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
                    var n when n.StartsWith("Eclipse") => Part.Eclipse,
                    var n when n.StartsWith("ChoirTail_") => Part.Tail,
                    var n when n.StartsWith("Choir") => Part.Vane,
                    "AegisDisc" => Part.Disc,
                    "AegisHalo" => Part.Halo,
                    var n when n.StartsWith("CinderHatch_") => Part.CinderHatch,
                    var n when n.StartsWith("CinderLever_") => Part.Lever,
                    var n when n.StartsWith("CinderRack_") => Part.CinderRack,
                    "Furnace" => Part.Furnace,
                    "Wing_Left" or "Wing_Right" when sweep>0 => Part.Sweep,
                    var n when n.StartsWith("Talon") => Part.Talon,
                    var n when n.StartsWith("Corona_") => Part.Corona,
                    var n when n.StartsWith("Pavise_") => Part.Pavise,
                    var n when n.StartsWith("Piston") => Part.Piston,
                    var n when n.StartsWith("Orrery_") => Part.Orrery,
                    _ => null
                };
                if (p == null) continue;
                bool left = t.name.EndsWith("Left") || t.name.EndsWith("_L") || t.name.Contains("_L_");
                int index = p switch
                {
                    Part.Wing => t.name["Wing_Plane_".Length] - '1',
                    Part.Sweep => sweep,
                    Part.Talon or Part.Vane => t.name[5]-'0',
                    Part.Piston => t.name[6]-'0',
                    Part.Corona => t.name[7]-'0',
                    _ => 0
                };
                rig.motions.Add(new Motion { t = t, part = p.Value, pos = t.localPosition, rot = t.localRotation, side = left ? -1 : 1, index = index });
            }
            // Keep the trail emitter on the end of the telescoping blade.
            foreach (var m in rig.motions)
                if (m.part == Part.Eclipse && !m.t.name.Contains("Fore") &&
                    rig.points.TryGetValue(m.side < 0 ? "Wing_Trail_L" : "Wing_Trail_R", out var trail))
                    trail.SetParent(m.t, true);
            return rig.motions.Count > 0 ? rig : null;
        }

        public Transform Point(string name) => points.TryGetValue(name, out var t) ? t : model;
        public Vector3 Origin(string name) => points.TryGetValue(name, out var t) ? t.position : model.position;
        public void OpenBays(float time) => baysUntil = Time.time + time;
        public void OpenBelly(float time) => bellyUntil = Time.time + time;
        public void ExpandWings(float time) => wingsUntil = Time.time + time;
        public void GuardPlate(int side,float duration)
        {
            if (side!=1) portUntil=Time.time+duration;
            if (side!=-1) starboardUntil=Time.time+duration;
        }
        /// Drone rời thân, bay kèm máy bay được chữa.
        public void LaunchDrones(PlaneController to, float time) { ward = to; dronesUntil = Time.time + time; }

        // In the workshop there is no ally or world-space orbit target.
        public void PreviewDeployment(bool open)
        {
            float duration = open ? 1 : 0;
            ExpandWings(duration);
            OpenBays(duration);
            OpenBelly(duration);
            Animate(1, 0);
            if (!open)
                foreach (var m in motions) m.t.SetLocalPositionAndRotation(m.pos,m.rot);
            if (open)
                foreach (var m in motions)
                    if (m.part == Part.Drone)
                        m.t.localPosition = m.pos + new Vector3(m.side * 1.677f, 1.996f, .826f);
        }

        public void Animate(float dt, float bank, bool cloaked = false, float fold = 0)
        {
            folded = Mathf.MoveTowards(folded, cloaked && Time.time >= wingsUntil ? 1 : 0, dt * 4);
            float Go(float v, float until, float speed) => Mathf.MoveTowards(v, Time.time < until ? 1 : 0, speed * dt);
            port=Go(port,portUntil,4);
            starboard=Go(starboard,starboardUntil,4);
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
                    case Part.Sweep: y = m.side * m.index * (spread>0 ? Mathf.Max(spread,fold) : fold); break;
                    case Part.Talon:
                        float sweep=Mathf.Max(fold,Mathf.SmoothStep(0,1,(wings-.08f*m.index)/.84f));
                        y=m.side*(17-4*m.index)*sweep;
                        z=m.side*(5+4*m.index)*sweep;
                        break;
                    case Part.Corona:
                        float a=(m.index+.5f)*Mathf.PI/4;
                        float open=19*Mathf.Max(spread,.35f*fold);
                        x=Mathf.Sin(a)*open; y=-Mathf.Cos(a)*open; break;
                    case Part.Pavise: case Part.Piston:
                        float extension=Mathf.Max(spread,m.side<0?port:starboard);
                        if(m.part==Part.Pavise)
                        {
                            p.z+=3.012f*extension; p.y-=1.156f*extension;
                            x=90*Mathf.SmoothStep(0,1,(extension-.22f)/.78f);
                        }
                        else
                        {
                            p.z+=1.48f*(m.index+1)*extension;
                            p.y-=.357f*(m.index+1)*extension;
                        }
                        break;
                    case Part.Orrery: z=m.side*16*drop; break;
                    case Part.Eclipse:
                        int end = m.t.name.Contains("Fore") ? 1 : m.t.name.Contains("Aft") ? -1 : 0;
                        p.x += m.side * (.31f * spread - .42f * folded);
                        p.z += end * .12f * spread;
                        p.y += .09f * spread;
                        y = m.side * end * (12 * spread - 8 * folded);
                        break;
                    case Part.Tail:
                        p.x += m.side * .27f * spread; p.y += .06f * spread;
                        z = m.side * 14 * spread; y = -m.side * 10 * spread; break;
                    case Part.Vane:
                        p.x += m.side * 1.1f * spread;
                        z = m.side * 6 * spread;
                        y = -m.side * (m.index - 1.5f) * 5 * spread; break;
                    case Part.Disc: p.y += .65f * spread; break;
                    case Part.Halo: p.y += 1.45f * spread; y = -35 * spread; break;
                    case Part.CinderHatch: z = -m.side * 79 * door; break;
                    case Part.Lever: x = 51 * slide; break;
                    case Part.CinderRack:
                        // Follow the trunnion through its arc rather than linearly interpolating the ends.
                        float angle = 51 * slide * Mathf.Deg2Rad;
                        p.y += 1.52f * Mathf.Sin(angle) + .20f * (Mathf.Cos(angle) - 1);
                        p.z += 1.52f * (1 - Mathf.Cos(angle)) + .20f * Mathf.Sin(angle);
                        x = -15 * slide; break;
                    case Part.Furnace: p.y += .32f * drop; y = -40 * drop; break;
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
